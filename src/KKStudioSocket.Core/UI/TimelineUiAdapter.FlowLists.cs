using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using KKStudioSocket.Models.Requests;
using UnityEngine;

namespace KKStudioSocket.UI
{
    internal sealed partial class TimelineUiAdapter
    {
        private const string FlowListHookId="KKStudioSocket.FlowListObservation";
        private const int FlowListCount=20;
        private static Behaviour _flowListOwner;
        private static PropertyInfo _flowListWindow;
        private static Rect _flowListInitialRect,_flowListObservedRect;
        private static Rect? _flowListBaselineRect;
        private static Vector2 _flowListInitialLabels,_flowListInitialVariables,_flowListOrigin;
        private static int _flowListGeometryFrame=-1,_flowListHot;
        private static bool _flowListPrepared;
        private static MethodInfo[] _flowListMethods=new MethodInfo[0];
        private static FlowListObservation _flowListDrawing;
        private static FlowListObservation _flowLabels,_flowVariables;
        private sealed class FlowListObservation
        {
            internal string Axis;
            internal int Frame=-1,Calls;
            internal Rect Viewport,Content;
            internal Vector2 ScreenOrigin,Returned,Stored;
            internal readonly List<string> Rows=new List<string>();
            internal readonly List<string> Visible=new List<string>();
            internal bool Error;
        }
        private static string FlowListName(string axis,int index)
        {
            return "KKStudioSocket_Flow_"+axis+"_"+(char)('A'+index);
        }
        private static bool IsFlowListFixtureName(string name)
        {
            return _flowExecMode=="lists"&&_flowListPrepared&&Enumerable.Range(0,FlowListCount)
                .Any(i=>name==FlowListName("Label",i)||name==FlowListName("Var",i));
        }
        private static Rect FlowListRect()
        {
            return (Rect)_flowListWindow.GetValue(_flowListOwner,null);
        }
        private static Vector2 FlowListPosition(string axis)
        {
            return (Vector2)ReadField(_flowListOwner,axis=="labels"?"_labelScrollView":"_variableScrollView");
        }
        private static void FlowListPrepare(Behaviour prior)
        {
            FlowDemand(Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_FLOW_LISTS")=="1"&&prior!=null&&!_flowListPrepared,
                "control_disabled","Expected reviewed disposable Flow list fixture");
            var t=prior.GetType();
            var prop=t.GetProperty("WindowRect",BindingFlags.Instance|BindingFlags.Public);
            FlowDemand(prop!=null&&prop.PropertyType==typeof(Rect)&&prop.CanRead&&prop.CanWrite&&
                prop.DeclaringType.Assembly.GetName().Version.ToString()=="1.48.1.0",
                "unsupported_layout","Expected reviewed KKAPI window property");
            _flowListOwner=prior;_flowListWindow=prop;
            _flowListInitialRect=FlowListRect();
            _flowListInitialLabels=FlowListPosition("labels");_flowListInitialVariables=FlowListPosition("variables");
            _flowListPrepared=true;
            _flowListBaselineRect=null;
        }
        private static void FlowListCreate(object m,BaseUnityPlugin p)
        {
            for(int i=0;i<FlowListCount;i++)
                FlowExecEdit(m,p,(i+1)*.08f,"MakeLabel",FlowListName("Label",i));
            for(int i=0;i<FlowListCount;i++)
                FlowExecEdit(m,p,1.8f+(i+1)*.08f,"SetValueToVariable",FlowListName("Var",i),"0");
            var time=FlowExecKeys.Keys.Max();var key=FlowExecKeys[time];
            FlowExecSelect(m,PairArray(m,time,key));Call(m,"UseCurrentValue");
            var editor=FlowEditor(p);
            FlowDemand(ReferenceEquals(editor,_flowListOwner)&&editor.isActiveAndEnabled&&
                ReferenceEquals(ReadField(editor,"_currentCommand"),ReadField(key,"value")),
                "unexpected_readback","Native list editor did not bind the last exact key");
            WriteField(editor,"_showHelp",false);
            EnsureFlowListHooks(editor);
            WriteField(editor,"_labelScrollView",Vector2.zero);WriteField(editor,"_variableScrollView",Vector2.zero);
        }
        private static void EnsureFlowListHooks(Behaviour editor)
        {
            var t=editor.GetType();var inst=BindingFlags.Instance|BindingFlags.NonPublic;
            var draw=t.GetMethod("DrawContents",inst,null,Type.EmptyTypes,null);
            var labels=t.GetMethod("DrawLabelList",inst,null,Type.EmptyTypes,null);
            var variables=t.GetMethod("DrawVariableList",inst,null,Type.EmptyTypes,null);
            var gui=typeof(GUI).GetMethod("BeginScrollView",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,null,
                new[]{typeof(Rect),typeof(Vector2),typeof(Rect),typeof(bool),typeof(bool),typeof(GUIStyle),typeof(GUIStyle),typeof(GUIStyle)},null);
            var row=typeof(GUILayout).GetMethod("TextField",new[]{typeof(string),typeof(GUIStyle),typeof(GUILayoutOption[])});
            FlowDemand(draw!=null&&labels!=null&&variables!=null&&gui!=null&&gui.ReturnType==typeof(Vector2)&&row!=null&&row.ReturnType==typeof(string),
                "unsupported_layout","Expected exact native IMGUI window, scroll and row methods");
            _flowListMethods=new[]{draw,labels,variables,gui,row};
            var harmony=new Harmony(FlowListHookId);var adapter=typeof(TimelineUiAdapter);var flags=BindingFlags.Static|BindingFlags.NonPublic;
            Func<string,HarmonyMethod> method=name=>new HarmonyMethod(adapter.GetMethod(name,flags));
            try
            {
                harmony.Patch(draw,prefix:method("ObserveFlowWindow"));
                harmony.Patch(labels,prefix:method("ObserveFlowLabels"),postfix:method("ObserveFlowListEnd"));
                harmony.Patch(variables,prefix:method("ObserveFlowVariables"),postfix:method("ObserveFlowListEnd"));
                harmony.Patch(gui,prefix:method("ObserveFlowScrollBegin"),postfix:method("ObserveFlowScrollEnd"));
                harmony.Patch(row,postfix:method("ObserveFlowRow"));
            }
            catch
            {
                RemoveFlowListHooks();
                throw new UiCommandException("unsupported_layout","Native Flow IMGUI observation hook unavailable");
            }
        }
        private static void RemoveFlowListHooks()
        {
            if(_flowListMethods.Length>0)
            {
                var harmony=new Harmony(FlowListHookId);
                foreach(var method in _flowListMethods)harmony.Unpatch(method,HarmonyPatchType.All,FlowListHookId);
            }
            _flowListMethods=new MethodInfo[0];_flowListDrawing=null;_flowLabels=null;_flowVariables=null;
            _flowListGeometryFrame=-1;
        }
        private static void FlowListRestore(Behaviour editor)
        {
            RemoveFlowListHooks();
            if(!_flowListPrepared)return;
            FlowDemand(ReferenceEquals(editor,_flowListOwner),"unexpected_readback","Flow list editor changed before cleanup");
            _flowListWindow.SetValue(editor,_flowListInitialRect,null);
            WriteField(editor,"_labelScrollView",_flowListInitialLabels);WriteField(editor,"_variableScrollView",_flowListInitialVariables);
            FlowDemand(FlowListRect()==_flowListInitialRect&&FlowListPosition("labels")==_flowListInitialLabels&&
                FlowListPosition("variables")==_flowListInitialVariables,"unexpected_readback","Flow list geometry/scroll cleanup mismatch");
            _flowListPrepared=false;_flowListOwner=null;_flowListWindow=null;_flowListBaselineRect=null;
        }
        private static bool IsFlowListRepaint(object instance)
        {
            return _flowListPrepared&&ReferenceEquals(instance,_flowListOwner)&&Event.current!=null&&Event.current.type==EventType.Repaint;
        }
        private static void ObserveFlowWindow(object __instance)
        {
            if(!IsFlowListRepaint(__instance))return;
            try
            {
                _flowListObservedRect=FlowListRect();_flowListOrigin=GUIUtility.GUIToScreenPoint(Vector2.zero);
                _flowListHot=GUIUtility.hotControl;_flowListGeometryFrame=Time.frameCount;
            }
            catch{_flowListGeometryFrame=-1;}
        }
        private static void ObserveFlowLabels(object __instance)
        {
            BeginFlowList(__instance,"labels");
        }
        private static void ObserveFlowVariables(object __instance)
        {
            BeginFlowList(__instance,"variables");
        }
        private static void BeginFlowList(object instance,string axis)
        {
            if(!IsFlowListRepaint(instance))return;
            _flowListDrawing=new FlowListObservation{Axis=axis,Frame=Time.frameCount};
        }
        private static void ObserveFlowScrollBegin(Rect __0,Rect __2)
        {
            var o=_flowListDrawing;if(o==null)return;
            try
            {
                o.Calls++;o.Viewport=__0;o.Content=__2;
                o.ScreenOrigin=GUIUtility.GUIToScreenPoint(__0.position);
            }
            catch{o.Error=true;}
        }
        private static void ObserveFlowScrollEnd(Vector2 __result)
        {
            if(_flowListDrawing!=null)_flowListDrawing.Returned=__result;
        }
        private static void ObserveFlowRow(string __0)
        {
            var o=_flowListDrawing;if(o==null||o.Calls!=1)return;
            try
            {
                var axis=o.Axis=="labels"?"Label":"Var";
                var name=Enumerable.Range(0,FlowListCount).Select(i=>FlowListName(axis,i)).FirstOrDefault(n=>__0!=null&&__0.Contains(n));
                if(name==null){o.Error=true;return;}
                var rect=GUILayoutUtility.GetLastRect();
                var top=GUIUtility.GUIToScreenPoint(rect.position);
                var bottom=GUIUtility.GUIToScreenPoint(new Vector2(rect.xMax,rect.yMax));
                o.Rows.Add(name);
                if(top.y<o.ScreenOrigin.y+o.Viewport.height-.5f&&bottom.y>o.ScreenOrigin.y+.5f)o.Visible.Add(name);
            }
            catch{o.Error=true;}
        }
        private static void ObserveFlowListEnd(object __instance)
        {
            var o=_flowListDrawing;if(o==null||!IsFlowListRepaint(__instance))return;
            _flowListDrawing=null;
            try{o.Stored=FlowListPosition(o.Axis);}catch{o.Error=true;}
            if(o.Axis=="labels")_flowLabels=o;else _flowVariables=o;
        }
        private static bool FlowListFresh(FlowListObservation o)
        {
            return o!=null&&!o.Error&&o.Calls==1&&Time.frameCount-o.Frame<=60&&o.Rows.Count==FlowListCount&&
                o.Rows.Distinct().Count()==FlowListCount&&o.Viewport.height>0&&o.Content.height>0&&
                (o.Returned-o.Stored).sqrMagnitude<.01f&&(FlowListPosition(o.Axis)-o.Stored).sqrMagnitude<.01f;
        }
        private static object FlowListRead(FlowListObservation o)
        {
            if(o==null)return null;
            return new {fresh=FlowListFresh(o),frame=o.Frame,calls=o.Calls,error=o.Error,rows=o.Rows.ToArray(),visible=o.Visible.ToArray(),
                viewport=new[]{o.Viewport.width,o.Viewport.height},content=new[]{o.Content.width,o.Content.height},
                overflow=Math.Max(0,o.Content.height-o.Viewport.height),scroll=new[]{o.Stored.x,o.Stored.y}};
        }
        private static object FlowListState()
        {
            var rect=FlowListRect();
            bool geometry=_flowListGeometryFrame>=0&&Time.frameCount-_flowListGeometryFrame<=60&&rect==_flowListObservedRect;
            if(geometry&&FlowListFresh(_flowLabels)&&FlowListFresh(_flowVariables)&&!_flowListBaselineRect.HasValue)_flowListBaselineRect=rect;
            return new {geometry,frame=_flowListGeometryFrame,rect=new[]{rect.x,rect.y,rect.width,rect.height},
                screen=new[]{Screen.width,Screen.height},origin=new[]{_flowListOrigin.x,_flowListOrigin.y},
                labels=FlowListRead(_flowLabels),variables=FlowListRead(_flowVariables)};
        }
        private static object FlowListAction(BaseUnityPlugin p,UiCommand cmd)
        {
            var editor=FlowEditor(p);
            FlowDemand(_flowExecMode=="lists"&&_flowListPrepared&&ReferenceEquals(editor,_flowListOwner)&&editor.isActiveAndEnabled&&
                !(bool)ReadField(editor,"_showHelp")&&FlowExecKeys.Count==2*FlowListCount,
                "control_disabled","Expected exact open native list fixture");
            if(cmd.action=="flowListState")return FlowListState();
            var before=FlowListRect();
            FlowDemand(_flowListGeometryFrame>=0&&Time.frameCount-_flowListGeometryFrame<=60&&before==_flowListObservedRect&&_flowListHot==0,
                "control_disabled","Wait for native Repaint without active capture");
            if(cmd.action=="setFlowListScroll")
            {
                FlowDemand(cmd.category=="labels"||cmd.category=="variables","invalid_value","Expected labels or variables");
                FlowDemand(cmd.number==0||cmd.number==1,"invalid_value","Expected endpoint 0 or 1");
                var o=cmd.category=="labels"?_flowLabels:_flowVariables;
                FlowDemand(FlowListFresh(o)&&o.Content.height>o.Viewport.height+1&&o.Content.width<=o.Viewport.width+.5f,
                    "control_disabled","Require real vertical overflow without horizontal overflow");
                var target=new Vector2(0,cmd.number==0?0:o.Content.height-o.Viewport.height);
                WriteField(editor,cmd.category=="labels"?"_labelScrollView":"_variableScrollView",target);
                if(cmd.category=="labels")_flowLabels=null;else _flowVariables=null;
            }
            else
            {
                var v=cmd.vector;
                FlowDemand(v!=null&&v.Length==4&&v.All(n=>!float.IsNaN(n)&&!float.IsInfinity(n)),"invalid_value","Expected four finite rect components");
                var target=new Rect(v[0],v[1],v[2],v[3]);
                // Native defaults can start partly outside the screen. Only the exact observed baseline can be restored there.
                if(cmd.category=="restore")
                    FlowDemand(_flowListBaselineRect.HasValue&&target==_flowListBaselineRect.Value,"invalid_value","Only the exact native fixture baseline may be restored");
                else FlowDemand(cmd.category==null&&v[0]>=0&&v[1]>=0&&v[2]>=350&&v[3]>=350&&v[0]+v[2]<=Screen.width&&v[1]+v[3]<=Screen.height,
                    "invalid_value","Expected finite in-screen fixture rect of at least 350 pixels");
                _flowListWindow.SetValue(editor,target,null);
                _flowListGeometryFrame=-1;_flowLabels=null;_flowVariables=null;
            }
            return FlowListState();
        }
    }
}
