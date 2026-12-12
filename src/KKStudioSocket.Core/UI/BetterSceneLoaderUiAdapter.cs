using System;
using System.Reflection;
using System.IO;
using System.Security.Cryptography;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Reviewed native controls; scene operations are restricted to disposable fixtures.
    internal sealed partial class BetterSceneLoaderUiAdapter : IUiAdapter
    {
        public string Id {get{return "betterSceneLoader";}}
        private const string Guid="keelhauled.bettersceneloader";
#if KK
        private const string ReviewedHash="6A1BF2A1540586E5E88C42BFCEE476DEE5A475697400CACE4CF11192B4717510";
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private static Assembly verified;
        private static void Demand(bool condition,string code,string message)
        {
            if(!condition)throw new UiCommandException(code,message);
        }
        private static object GetField(Type t,object obj,string name,Type expected,BindingFlags flags)
        {
            var f=t.GetField(name,flags);
            Demand(f!=null&&(expected==null||f.FieldType==expected),"unsupported_layout","Unexpected scene loader field "+name);
            return f.GetValue(obj);
        }
        private sealed class Window
        {
            internal object Grid;
            internal Type GridBase,PluginType;
            internal Canvas Canvas;
            internal Image Panel;
            internal Button CloseButton;
            internal object Subject;
            internal PropertyInfo Value;
            internal MethodInfo Next;
            internal bool Open {get{return Canvas.gameObject.activeSelf;}}
            internal bool Toolbar {get{return (bool)Value.GetValue(Subject,null);}}
        }
        private static Window Resolve()
        {
            Demand(Chainloader.PluginInfos.ContainsKey(Guid),"plugin_not_loaded","BetterSceneLoader not installed");
            var info=Chainloader.PluginInfos[Guid];
            var instance=info.Instance;
            Demand(instance!=null&&info.Metadata.Version.ToString()=="1.1.1.1","unsupported_layout","Unreviewed BetterSceneLoader version");
            var t=instance.GetType();var a=t.Assembly;
            Demand(t.FullName=="BetterSceneLoader.BetterSceneLoader"&&a.GetName().Name=="BetterSceneLoader.Koikatu",
                "unsupported_layout","Unexpected scene loader type");
            if(verified!=a)
            {
                string hash;
                using(var fs=File.OpenRead(a.Location))
                using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(fs)).Replace("-","");
                Demand(hash==ReviewedHash,"unsupported_layout","Unreviewed BetterSceneLoader assembly hash");
                verified=a;
            }
            var baseType=a.GetType("BetterSceneLoader.ImageGrid",false);
            var gridType=a.GetType("BetterSceneLoader.SceneGrid",false);
            Demand(baseType!=null&&gridType!=null&&gridType.BaseType==baseType,"unsupported_layout","Unexpected grid types");
            var grid=GetField(t,null,"sceneLoaderUI",baseType,S);
            Demand(grid!=null&&grid.GetType()==gridType,"plugin_not_ready","Native scene grid unavailable");
            var canvas=(Canvas)GetField(baseType,grid,"UISystem",typeof(Canvas),I);
            var panel=(Image)GetField(baseType,grid,"mainPanel",typeof(Image),I);
            Demand(canvas!=null&&panel!=null&&canvas.name=="BetterSceneLoaderCanvas"&&panel.transform.IsChildOf(canvas.transform),
                "plugin_not_ready","Native canvas not initialized");
            var buttonTransform=panel.transform.Find("Draggable/CloseButton");
            var close=buttonTransform==null?null:buttonTransform.GetComponent<Button>();
            Demand(close!=null,"unsupported_layout","Native close button missing");
            var toolbar=GetField(gridType,grid,"toolbarToggle",null,I);
            Demand(toolbar!=null&&toolbar.GetType().FullName=="KKAPI.Studio.UI.Toolbars.SimpleToolbarToggle",
                "plugin_not_ready","Native toolbar not initialized");
            var toggle=toolbar.GetType().GetProperty("Toggled",BindingFlags.Public|BindingFlags.Instance);
            Demand(toggle!=null,"unsupported_layout","Missing native toolbar state");
            var subject=toggle.GetValue(toolbar,null);
            Demand(subject!=null,"plugin_not_ready","Native toolbar subject unavailable");
            var value=subject.GetType().GetProperty("Value",BindingFlags.Public|BindingFlags.Instance);
            var next=subject.GetType().GetMethod("OnNext",BindingFlags.Public|BindingFlags.Instance,null,new[]{typeof(bool)},null);
            Demand(value!=null&&value.PropertyType==typeof(bool)&&next!=null&&next.ReturnType==typeof(void),
                "unsupported_layout","Unexpected native toolbar subject");
            return new Window{Grid=grid,GridBase=baseType,PluginType=t,Canvas=canvas,Panel=panel,CloseButton=close,Subject=subject,Value=value,Next=next};
        }
        private static object State(Window w)
        {
            return new{open=w.Open,toolbar=w.Toolbar,active=w.Canvas.gameObject.activeInHierarchy,
                closeEnabled=w.CloseButton.gameObject.activeInHierarchy&&w.CloseButton.IsInteractable(),
                canvas=w.Canvas.name,panelWidth=w.Panel.rectTransform.rect.width,panelHeight=w.Panel.rectTransform.rect.height};
        }
#endif
        public object Describe()
        {
#if KK
            try{Resolve();return new{id=Id,guid=Guid,available=true,actions=new[]{"state","open","close","closeButton","configState","setConfig","setAutoClose","fixtureState","selectFixtureCategory","restoreFixtureCategory","setFixtureSort","refreshFixture","hoverFixtureRow","loadFixture","importFixture","requestFixtureDelete","resolveFixtureDelete","fixtureScrollState","setFixtureScroll","fixtureFilterState","openFixtureFilter","setFixtureFilter","clearFixtureFilter","closeFixtureFilter","fixtureDragState","dragFixtureHeader","fixtureSaveState","saveFixture","openFixtureFolder"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,reason=e.Message};}
#else
            return new{id=Id,guid=Guid,available=false,reason="KK reviewed binary only"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            var w=Resolve();
            if(cmd.action=="state")return State(w);
            if(cmd.action=="configState"||cmd.action=="setConfig"||cmd.action=="setAutoClose")return Config(w,cmd);
            if(cmd.action=="fixtureState"||cmd.action=="selectFixtureCategory"||cmd.action=="restoreFixtureCategory"||cmd.action=="setFixtureSort"||cmd.action=="refreshFixture"||cmd.action=="hoverFixtureRow"||cmd.action=="fixtureScrollState"||cmd.action=="setFixtureScroll")return Fixture(w,cmd);
            if(cmd.action=="fixtureFilterState"||cmd.action=="openFixtureFilter"||cmd.action=="setFixtureFilter"||cmd.action=="clearFixtureFilter"||cmd.action=="closeFixtureFilter")return Filter(w,FixturePath(w),cmd);
            if(cmd.action=="fixtureDragState"||cmd.action=="dragFixtureHeader")return Drag(w,FixturePath(w),cmd);
            if(cmd.action=="fixtureSaveState"||cmd.action=="saveFixture"||cmd.action=="openFixtureFolder")return HeaderAction(w,FixturePath(w),cmd);
            if(cmd.action=="loadFixture"||cmd.action=="importFixture"||cmd.action=="requestFixtureDelete"||cmd.action=="resolveFixtureDelete")return FixtureAction(w,FixturePath(w),cmd);
            Demand(w.Open==w.Toolbar,"unexpected_readback","Toolbar and canvas disagree");
            if(cmd.action=="open"||cmd.action=="close")
            {
                bool target=cmd.action=="open";
                if(w.Open!=target)w.Next.Invoke(w.Subject,new object[]{target});
                Demand(w.Open==target&&w.Toolbar==target,"unexpected_readback","Native window or toolbar did not update");
            }
            else if(cmd.action=="closeButton")
            {
                Demand(w.Open&&w.CloseButton.gameObject.activeInHierarchy&&w.CloseButton.IsInteractable(),
                    "control_disabled","Native close button not interactable");
                w.CloseButton.onClick.Invoke();
                Demand(!w.Open&&!w.Toolbar,"unexpected_readback","Native close callback did not close canvas and toolbar");
            }
            else throw new UiCommandException("unknown_action","Unsupported BetterSceneLoader action");
            return State(w);
#else
            throw new UiCommandException("unsupported_game","KK reviewed binary only");
#endif
        }
    }
}
