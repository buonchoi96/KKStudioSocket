using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using Studio;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Invoke one native complete gesture, not a synthetic mouse or persistent gesture.
    internal sealed class StudioAddonLiteUiAdapter : IUiAdapter
    {
        private const string Guid = "keelhauled.studioaddonlite";
        private const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        public string Id { get { return "studioAddonLite"; } }
        private object _lastCommand;
        private string _historyToken;
        private GuideObject _historyGuide;
        private Vector3[] _before,_after;
        private static object HistoryTop(string stack)
        {
            var o=UndoRedoManager.Instance;
            var s=F(o,stack).GetValue(o);
            var count=s.GetType().GetProperty("Count").GetValue(s,null);
            return (int)count==0?null:s.GetType().GetMethod("Peek").Invoke(s,null);
        }
        private static Vector3[] Snapshot(GuideObject g){return new[]{g.changeAmount.pos,g.changeAmount.rot,g.changeAmount.scale};}
        private static bool Match(Vector3[] a,Vector3[] b)
        {
            return a!=null&&b!=null&&Vector3.Distance(a[0],b[0])<.001f&&Quaternion.Angle(Quaternion.Euler(a[1]),Quaternion.Euler(b[1]))<.1f&&Vector3.Distance(a[2],b[2])<.001f;
        }
        private object History(GuideObject g,UiCommand cmd,bool redo)
        {
            if(g!=_historyGuide||_lastCommand==null||cmd.itemKey!=_historyToken||
                !ReferenceEquals(HistoryTop(redo?"redo":"undo"),_lastCommand)||
                !Match(Snapshot(g),redo?_before:_after))
                throw new UiCommandException("history_mismatch","Only exact last native gesture can be undone or redone");
            if(redo)UndoRedoManager.Instance.Redo();else UndoRedoManager.Instance.Undo();
            if(!Match(Snapshot(g),redo?_after:_before))
                throw new UiCommandException("unexpected_readback","Native history transform mismatch");
            return Result(g,cmd);
        }
        private object Result(GuideObject g,UiCommand cmd)
        {
            return new {objectId=cmd.objectId.Value,pos=V(g.changeAmount.pos),rot=V(g.changeAmount.rot),scale=V(g.changeAmount.scale),
                worldPosition=V(g.transformTarget.position),localRotation=V(g.transformTarget.localEulerAngles),localScale=V(g.transformTarget.localScale),
                canUndo=UndoRedoManager.Instance.CanUndo,canRedo=UndoRedoManager.Instance.CanRedo,historyToken=_historyToken};
        }
        private static BaseUnityPlugin Plugin()
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid,out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded","StudioAddonLite unavailable");
            if (info.Instance.GetType().FullName != "StudioAddonLite.Koikatu.StudioAddonLite" || info.Metadata.Version.ToString() != "1.1.1.1")
                throw new UiCommandException("unsupported_version","Expected StudioAddonLite 1.1.1.1");
            if (!info.Instance.enabled) throw new UiCommandException("plugin_disabled","Plugin disabled");
            return info.Instance;
        }
        private static object Manager(BaseUnityPlugin p)
        {
            var t = p.GetType().Assembly.GetType("StudioAddonLite.Koikatu.ObjMoveRotAssistMgr");
            var c = t == null ? null : p.gameObject.GetComponent(t) as Behaviour;
            if (c == null || !c.enabled) throw new UiCommandException("plugin_not_ready","Gesture manager unavailable");
            return c;
        }
        private static FieldInfo F(object o,string n)
        {
            var f=o.GetType().GetField(n,I);
            if(f==null) throw new UiCommandException("unsupported_layout","Missing native field "+n);
            return f;
        }
        private static object Call(object o,string n,Type[] ts,params object[] args)
        {
            var m=o.GetType().GetMethod(n,I,null,ts,null);
            if(m==null) throw new UiCommandException("unsupported_layout","Missing native method "+n);
            return m.Invoke(o,args);
        }
        private static float Ratio(BaseUnityPlugin p,string n)
        {
            var prop=p.GetType().GetProperty(n,S);
            var entry=prop==null?null:prop.GetValue(null,null) as ConfigEntry<float>;
            if(entry==null) throw new UiCommandException("unsupported_layout","Native ratio unavailable");
            return entry.Value;
        }
        public object Describe()
        {
            try{Manager(Plugin());return new{id=Id,guid=Guid,available=true,actions=new[]{"state","select","move","rotateLocal","rotateWorld","scale","undoGesture","redoGesture","config","setRatio","resetRatio","setShortcut","resetShortcut","selectMany","moveMany","rotateLocalMany","rotateWorldMany","scaleMany","undoMany","redoMany"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
        }
        private static object State(BaseUnityPlugin p,object m)
        {
            var gm=GuideObjectManager.Instance;
            return new { gesture=F(m,"mode").GetValue(m).ToString(), mode=gm.mode,
                selectedIds=(gm.selectObjects??new GuideObject[0]).Where(g=>g!=null).Select(g=>g.dicKey).ToArray(),
                moveRatio=Ratio(p,"MOVE_RATIO"),rotateRatio=Ratio(p,"ROTATE_RATIO"),scaleRatio=Ratio(p,"SCALE_RATIO"),
                speed=Studio.Studio.optionSystem.manipuleteSpeed,
                canUndo=UndoRedoManager.Instance.CanUndo,canRedo=UndoRedoManager.Instance.CanRedo };
        }
        private static Studio.OCIItem Item(UiCommand cmd)
        {
            Studio.ObjectCtrlInfo o;
            if(!cmd.objectId.HasValue || !Studio.Studio.Instance.dicObjectCtrl.TryGetValue(cmd.objectId.Value,out o))
                throw new UiCommandException("object_not_found","Use exact root ID");
            var item=o as Studio.OCIItem;
            if(item==null || item.treeNodeObject==null || item.treeNodeObject.parent!=null || item.guideObject==null ||
                item.guideObject.transformTarget==null || item.itemInfo.group!=0 || item.itemInfo.category!=0 || item.itemInfo.no!=1)
                throw new UiCommandException("unsupported_object","Independent stock cube required for gesture fixture");
            return item;
        }
        private static float[] V(Vector3 v){return new[]{v.x,v.y,v.z};}
        private static readonly string[] RatioNames={"MOVE_RATIO","ROTATE_RATIO","SCALE_RATIO"};
        private static readonly string[][] ShortcutGroups={
            new[]{"KEY_OBJ_MOVE_XZ","KEY_OBJ_MOVE_Y"},
            new[]{"KEY_OBJ_ROT_X","KEY_OBJ_ROT_Y","KEY_OBJ_ROT_Z","KEY_OBJ_ROT_X_2","KEY_OBJ_ROT_Y_2","KEY_OBJ_ROT_Z_2"},
            new[]{"KEY_OBJ_SCALE_ALL","KEY_OBJ_SCALE_X","KEY_OBJ_SCALE_Y","KEY_OBJ_SCALE_Z"}};
        private static ConfigEntry<float> RatioEntry(BaseUnityPlugin p,string name)
        {
            if(!RatioNames.Contains(name))throw new UiCommandException("invalid_value","Unknown ratio");
            return GeBoSceneUi.Entry<float>(p.GetType(),name);
        }
        private static AcceptableValueRange<float> Range(ConfigEntry<float> e)
        {
            var range=e.Description.AcceptableValues as AcceptableValueRange<float>;
            if(range==null)throw new UiCommandException("unsupported_layout","Native ratio range unavailable");
            return range;
        }
        private static object RotationKey(object m,string name)
        {
            var t=m.GetType().GetNestedType("KEY",BindingFlags.Public|BindingFlags.NonPublic);
            if(t==null||!ShortcutGroups[1].Contains(name))throw new UiCommandException("unsupported_layout","Native rotation key unavailable");
            var key=Enum.Parse(t,name.Substring(4));
            if(!((IDictionary)F(m,"rotationKeys").GetValue(m)).Contains(key))
                throw new UiCommandException("unsupported_layout","Native cached rotation key missing");
            return key;
        }
        private static object Config(BaseUnityPlugin p,object m)
        {
            var ratios=RatioNames.Select(name=>{
                var e=RatioEntry(p,name);var r=Range(e);
                return new{name,value=e.Value,defaultValue=(float)e.DefaultValue,minimum=r.MinValue,maximum=r.MaxValue};
            }).ToArray();
            var cache=(IDictionary)F(m,"rotationKeys").GetValue(m);
            return new{ratios,shortcuts=ShortcutGroups.SelectMany((group,i)=>group.Select(name=>{
                var e=GeBoSceneUi.Entry<KeyboardShortcut>(p.GetType(),name);
                return new{name,mode=i==0?"move":i==1?"rotate":"scale",value=e.Value.Serialize(),defaultValue=((KeyboardShortcut)e.DefaultValue).Serialize(),
                    cached=i==1?((KeyboardShortcut)cache[RotationKey(m,name)]).Serialize():null};
            })).ToArray()};
        }
        private static object Configure(BaseUnityPlugin p,object m,UiCommand cmd)
        {
            if(cmd.action=="setRatio"||cmd.action=="resetRatio")
            {
                var e=RatioEntry(p,cmd.name);var r=Range(e);
                var v=cmd.action=="resetRatio"?(double)(float)e.DefaultValue:cmd.number??double.NaN;
                if(double.IsNaN(v)||double.IsInfinity(v)||v<r.MinValue||v>r.MaxValue)
                    throw new UiCommandException("invalid_value","Expected native ratio range");
                e.Value=(float)v;
                if(e.Value!=(float)v)throw new UiCommandException("unexpected_readback","Native ratio mismatch");
            }
            else
            {
                var group=ShortcutGroups.FirstOrDefault(g=>g.Contains(cmd.name));
                if(group==null)throw new UiCommandException("invalid_value","Unknown shortcut");
                var e=GeBoSceneUi.Entry<KeyboardShortcut>(p.GetType(),cmd.name);
                var cache=(IDictionary)F(m,"rotationKeys").GetValue(m);
                var key=group==ShortcutGroups[1]?RotationKey(m,cmd.name):null;
                if(cmd.action=="resetShortcut")
                {
                    var d=(KeyboardShortcut)e.DefaultValue;
                    if(d.MainKey!=KeyCode.None&&group.Where(n=>n!=cmd.name).Any(n=>GeBoSceneUi.Entry<KeyboardShortcut>(p.GetType(),n).Value.Equals(d)))
                        throw new UiCommandException("shortcut_conflict","Default conflicts with another shortcut in this native mode");
                }
                GeBoSceneUi.SetConfig(p.GetType(),new UiCommand{action=cmd.action=="resetShortcut"?"resetConfig":"setConfig",name=cmd.name,option=cmd.option},new string[0],group);
                // Rotation shortcuts are cached by the native gesture manager on construction.
                // Update this exact existing enum-key entry so config takes effect without restart.
                if(key!=null)
                {
                    cache[key]=e.Value;
                    if(!((KeyboardShortcut)cache[key]).Equals(e.Value))
                        throw new UiCommandException("unexpected_readback","Native rotation shortcut cache mismatch");
                }
            }
            return Config(p,m);
        }
        private GuideObject[] _multiGuides;
        private Vector3[][] _multiBefore,_multiAfter;
        private object _multiCommand;
        private string _multiToken;
        private static Studio.OCIItem[] MultiItems(UiCommand cmd)
        {
            if(cmd.objectIds==null||cmd.objectIds.Length<2||cmd.objectIds.Length>32||
                cmd.objectIds.Distinct().Count()!=cmd.objectIds.Length)
                throw new UiCommandException("invalid_value","Expected 2..32 distinct stock cube objectIds");
            var items=cmd.objectIds.Select(id=>Item(new UiCommand{objectId=id})).ToArray();
            if(items.Any(i=>i.treeNodeObject.childCount!=0))
                throw new UiCommandException("unsupported_object","Expected independent stock leaf cubes");
            return items;
        }
        private static GuideObject[] ExactGuides(Studio.OCIItem[] items)
        {
            var guides=items.Select(i=>i.guideObject).ToArray();
            var selected=GuideObjectManager.Instance.selectObjects;
            var objects=Studio.Studio.GetSelectObjectCtrl();
            if(selected==null||selected.Length!=guides.Length||guides.Any(g=>!selected.Contains(g))||
                objects.Length!=items.Length||items.Any(i=>!objects.Contains(i)))
                throw new UiCommandException("selection_mismatch","Select exact stock cube set first");
            return guides;
        }
        private object MultiResult(Studio.OCIItem[] items)
        {
            return new{historyToken=_multiToken,canUndo=UndoRedoManager.Instance.CanUndo,canRedo=UndoRedoManager.Instance.CanRedo,
                items=items.Select(i=>{
                    var g=i.guideObject;return new{objectId=i.objectInfo.dicKey,pos=V(g.changeAmount.pos),rot=V(g.changeAmount.rot),scale=V(g.changeAmount.scale),
                        worldPosition=V(g.transformTarget.position),localRotation=V(g.transformTarget.localEulerAngles),localScale=V(g.transformTarget.localScale)};
                }).ToArray()};
        }
        private object MultiHistory(Studio.OCIItem[] items,GuideObject[] guides,UiCommand cmd,bool redo)
        {
            if(_multiGuides==null||_multiCommand==null||cmd.itemKey!=_multiToken||
                guides.Length!=_multiGuides.Length||guides.Any(g=>Array.IndexOf(_multiGuides,g)<0)||
                !ReferenceEquals(HistoryTop(redo?"redo":"undo"),_multiCommand))
                throw new UiCommandException("history_mismatch","Only exact last multi-root gesture may be undone or redone");
            var expected=redo?_multiBefore:_multiAfter;
            if(guides.Any(g=>!Match(Snapshot(g),expected[Array.IndexOf(_multiGuides,g)])))
                throw new UiCommandException("history_mismatch","Native gesture transform changed");
            if(redo)UndoRedoManager.Instance.Redo();else UndoRedoManager.Instance.Undo();
            expected=redo?_multiAfter:_multiBefore;
            if(guides.Any(g=>!Match(Snapshot(g),expected[Array.IndexOf(_multiGuides,g)])))
                throw new UiCommandException("unexpected_readback","Native multi-root history mismatch");
            return MultiResult(items);
        }
        private object MultiGesture(BaseUnityPlugin p,object m,UiCommand cmd)
        {
            var items=MultiItems(cmd);
            if(cmd.action=="selectMany")
            {
                new NativeWorkspaceUiAdapter().Execute(new UiCommand{action="select",objectIds=cmd.objectIds});
                ExactGuides(items);
                return State(p,m);
            }
            var guides=ExactGuides(items);
            if(cmd.action=="undoMany"||cmd.action=="redoMany")return MultiHistory(items,guides,cmd,cmd.action=="redoMany");
            if(cmd.vector==null||cmd.vector.Length!=3||cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||Mathf.Abs(v)>1)||cmd.vector.All(v=>v==0))
                throw new UiCommandException("invalid_value","Expected nonzero normalized gesture vector -1..1");
            var delta=new Vector3(cmd.vector[0],cmd.vector[1],cmd.vector[2]);
            string collect,old,apply,finish;GuideObject pivot=null;
            switch(cmd.action)
            {
                case "moveMany":
                    if(guides.Any(g=>!g.enablePos))throw new UiCommandException("control_disabled","Position disabled");
                    if(delta.y!=0&&(delta.x!=0||delta.z!=0))throw new UiCommandException("invalid_value","Use Y or XZ gesture");
                    collect="CollectOldPos";old="oldPos";apply="Move";finish="FinishMove";break;
                case "rotateLocalMany":case "rotateWorldMany":
                    if(guides.Any(g=>!g.enableRot))throw new UiCommandException("control_disabled","Rotation disabled");
                    if(cmd.vector.Count(v=>v!=0)>1)throw new UiCommandException("invalid_value","Use single rotation axis");
                    if(cmd.action=="rotateWorldMany")
                    {
                        if(guides.Any(g=>!g.enablePos))throw new UiCommandException("control_disabled","World pivot requires position and rotation");
                        var item=items.FirstOrDefault(i=>i.objectInfo.dicKey==cmd.objectId);
                        if(item==null)throw new UiCommandException("selection_mismatch","Use exact pivot objectId in selected set");
                        pivot=item.guideObject;
                    }
                    collect="CollectOldRot";old="oldRot";apply=pivot==null?"Rotate":"Rotate2";finish="FinishRotate";break;
                case "scaleMany":
                    if(guides.Any(g=>!g.enableScale||!g.enableRot))throw new UiCommandException("control_disabled","Scale disabled");
                    if(cmd.vector.Count(v=>v!=0)>1&&!(delta.x==delta.y&&delta.y==delta.z))
                        throw new UiCommandException("invalid_value","Use single axis or uniform scale");
                    float f=Studio.Studio.optionSystem.manipuleteSpeed*Ratio(p,"SCALE_RATIO");
                    if(guides.Any(g=>g.changeAmount.scale.x*(1+delta.x*f)<=.001f||g.changeAmount.scale.y*(1+delta.y*f)<=.001f||g.changeAmount.scale.z*(1+delta.z*f)<=.001f))
                        throw new UiCommandException("invalid_value","All scales must stay positive");
                    collect="CollectOldScale";old="oldScale";apply="Scale";finish="FinishScale";break;
                default:throw new UiCommandException("unknown_action","Unknown multi-root gesture");
            }
            // Pre-resolve all native methods before changing any native state.
            var collectMethod=m.GetType().GetMethod(collect,I,null,Type.EmptyTypes,null);
            var applyMethod=m.GetType().GetMethod(apply,I,null,pivot==null?new[]{typeof(Vector3)}:new[]{typeof(Vector3),typeof(float)},null);
            var finishMethod=m.GetType().GetMethod(finish,I,null,Type.EmptyTypes,null);
            if(collectMethod==null||applyMethod==null||finishMethod==null)throw new UiCommandException("unsupported_layout","Native gesture ABI changed");
            ConstructorInfo compound=null;
            if(pivot!=null)
            {
                var t=m.GetType().GetNestedType("MoveRotEqualsCommand",BindingFlags.Public|BindingFlags.NonPublic);
                compound=t==null?null:t.GetConstructor(I,null,new[]{typeof(GuideCommand.EqualsInfo[]),typeof(GuideCommand.EqualsInfo[])},null);
                if(compound==null||!typeof(ICommand).IsAssignableFrom(t))
                    throw new UiCommandException("unsupported_layout","Native compound move/rotate history unavailable");
            }
            var oldField=F(m,old);var targets=F(m,"targets");var first=F(m,"firstTarget");var oldPos=F(m,"oldPos");
            var previousOld=oldField.GetValue(m);var previousTargets=targets.GetValue(m);var previousFirst=first.GetValue(m);var previousPos=oldPos.GetValue(m);
            var before=guides.Select(Snapshot).ToArray();var previousCommand=HistoryTop("undo");
            try
            {
                if(pivot!=null)oldPos.SetValue(m,Call(m,"CollectOldPos",Type.EmptyTypes));
                oldField.SetValue(m,collectMethod.Invoke(m,null));
                var actualTargets=(IDictionary)targets.GetValue(m);
                if(actualTargets.Count!=guides.Length||guides.Any(g=>!actualTargets.Contains(g.dicKey)||!ReferenceEquals(actualTargets[g.dicKey],g)))
                    throw new UiCommandException("selection_mismatch","Native gesture target collection differs");
                if(pivot!=null)
                {
                    first.SetValue(m,pivot);
                    var axis=delta.x!=0?Vector3.right:delta.y!=0?Vector3.up:Vector3.forward;
                    float amount=delta.x!=0?delta.x:delta.y!=0?delta.y:delta.z;
                    applyMethod.Invoke(m,new object[]{axis,amount});
                    // Native FinishRotate records rotation only. Use the plugin's existing
                    // compound command for the position changes produced by Rotate2.
                    var pos=guides.Select((g,i)=>new GuideCommand.EqualsInfo{dicKey=g.dicKey,oldValue=before[i][0],newValue=g.changeAmount.pos}).ToArray();
                    var rot=guides.Select((g,i)=>new GuideCommand.EqualsInfo{dicKey=g.dicKey,oldValue=before[i][1],newValue=g.changeAmount.rot}).ToArray();
                    UndoRedoManager.Instance.Push((ICommand)compound.Invoke(new object[]{pos,rot}));
                }
                else
                {
                    applyMethod.Invoke(m,new object[]{delta});finishMethod.Invoke(m,null);
                }
            }
            finally{oldField.SetValue(m,previousOld);targets.SetValue(m,previousTargets);first.SetValue(m,previousFirst);oldPos.SetValue(m,previousPos);}
            var top=HistoryTop("undo");
            if(top==null||ReferenceEquals(top,previousCommand))throw new UiCommandException("unexpected_readback","Native multi-root history not recorded");
            _multiGuides=guides;_multiBefore=before;_multiAfter=guides.Select(Snapshot).ToArray();_multiCommand=top;_multiToken=System.Guid.NewGuid().ToString("N");
            return MultiResult(items);
        }
        public object Execute(UiCommand cmd)
        {
            var p=Plugin();var m=Manager(p);
            if(cmd.action=="state")return State(p,m);
            if(F(m,"mode").GetValue(m).ToString()!="NONE")throw new UiCommandException("control_disabled","A native gesture is already active");
            if(cmd.action=="config")return Config(p,m);
            if(cmd.action=="setRatio"||cmd.action=="resetRatio"||cmd.action=="setShortcut"||cmd.action=="resetShortcut")return Configure(p,m,cmd);
            if(cmd.action.EndsWith("Many",StringComparison.Ordinal))return MultiGesture(p,m,cmd);
            var item=Item(cmd);
            if(cmd.action=="select")
            {
                var tree=Studio.Studio.Instance.m_TreeNodeCtrl;
                if(item.treeNodeObject.imageSelect==null || tree.selectNodes.Any(n=>n==null || n.imageSelect==null))
                    throw new UiCommandException("selection_not_ready","Native tree unavailable");
                tree.SelectSingle(item.treeNodeObject,false);
                return State(p,m);
            }
            var g=item.guideObject;var gm=GuideObjectManager.Instance;
            if(gm.selectObjects==null || gm.selectObjects.Length!=1 || gm.selectObjects[0]!=g ||
                Studio.Studio.GetSelectObjectCtrl().Length!=1 || Studio.Studio.GetSelectObjectCtrl()[0]!=item)
                throw new UiCommandException("selection_mismatch","Select exact stock cube first");
            if(cmd.action=="undoGesture"||cmd.action=="redoGesture")return History(g,cmd,cmd.action=="redoGesture");
            if(cmd.vector==null || cmd.vector.Length!=3 || cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||Mathf.Abs(v)>1))
                throw new UiCommandException("invalid_value","Normalized gesture vector components must be -1..1");
            var delta=new Vector3(cmd.vector[0],cmd.vector[1],cmd.vector[2]);
            string collect,old,apply,finish;
            switch(cmd.action)
            {
                case "move":
                    if(!g.enablePos)throw new UiCommandException("control_disabled","Position disabled");
                    if(delta.y!=0 && (delta.x!=0||delta.z!=0))throw new UiCommandException("invalid_value","Use Y or XZ gesture");
                    collect="CollectOldPos";old="oldPos";apply="Move";finish="FinishMove";break;
                case "rotateLocal": case "rotateWorld":
                    if(!g.enableRot)throw new UiCommandException("control_disabled","Rotation disabled");
                    if(cmd.vector.Count(v=>v!=0)>1)throw new UiCommandException("invalid_value","Use single rotation axis");
                    collect="CollectOldRot";old="oldRot";apply=cmd.action=="rotateWorld"?"Rotate2":"Rotate";finish="FinishRotate";break;
                case "scale":
                    if(!g.enableScale || !g.enableRot)throw new UiCommandException("control_disabled","Scale disabled");
                    if(cmd.vector.Count(v=>v!=0)>1 && !(delta.x==delta.y && delta.y==delta.z))
                        throw new UiCommandException("invalid_value","Use single axis or uniform scale");
                    var scale=g.changeAmount.scale;
                    float f=Studio.Studio.optionSystem.manipuleteSpeed*Ratio(p,"SCALE_RATIO");
                    if(scale.x*(1+delta.x*f)<=.001f||scale.y*(1+delta.y*f)<=.001f||scale.z*(1+delta.z*f)<=.001f)
                        throw new UiCommandException("invalid_value","Scale must stay positive");
                    collect="CollectOldScale";old="oldScale";apply="Scale";finish="FinishScale";break;
                default:throw new UiCommandException("unknown_action","Unknown native gesture");
            }
            // Pre-resolve required fields/methods before altering any native gesture state.
            var oldField=F(m,old);var targets=F(m,"targets");var first=F(m,"firstTarget");
            var prevOld=oldField.GetValue(m);var prevTargets=targets.GetValue(m);var prevFirst=first.GetValue(m);
            var prior=Snapshot(g);var previousCommand=HistoryTop("undo");
            try
            {
                oldField.SetValue(m,Call(m,collect,Type.EmptyTypes));
                if(apply=="Rotate2")
                {
                    first.SetValue(m,g);
                    Vector3 axis=delta.x!=0?Vector3.right:delta.y!=0?Vector3.up:Vector3.forward;
                    float amount=delta.x!=0?delta.x:delta.y!=0?delta.y:delta.z;
                    Call(m,apply,new[]{typeof(Vector3),typeof(float)},axis,amount);
                }
                else Call(m,apply,new[]{typeof(Vector3)},delta);
                Call(m,finish,Type.EmptyTypes);
            }
            finally {oldField.SetValue(m,prevOld);targets.SetValue(m,prevTargets);first.SetValue(m,prevFirst);}
            var top=HistoryTop("undo");
            if(top==null||ReferenceEquals(top,previousCommand))
                throw new UiCommandException("unexpected_readback","Native gesture history not recorded");
            _lastCommand=top;_historyGuide=g;_before=prior;_after=Snapshot(g);_historyToken=System.Guid.NewGuid().ToString("N");
            return Result(g,cmd);
        }
    }
}
