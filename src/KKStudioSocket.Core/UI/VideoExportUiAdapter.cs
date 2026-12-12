using System;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Native VideoExport window lifecycle only; no recording, capture or output operations.
    internal sealed class VideoExportUiAdapter : IUiAdapter
    {
        public string Id {get{return "videoExport";}}
        private const string Guid="com.joan6694.illusionplugins.videoexport";
#if KK
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private static void Demand(bool ok,string code,string message){if(!ok)throw new UiCommandException(code,message);}
        private static FieldInfo Field(Type type,string name,Type expected,BindingFlags flags)
        {
            var f=type.GetField(name,flags);
            Demand(f!=null&&(expected==null||f.FieldType==expected),"unsupported_layout","Unexpected VideoExport field "+name);
            return f;
        }
        private sealed class Window
        {
            internal object instance;
            internal Type type;
            internal PropertyInfo show;
            internal object toggled;
            internal PropertyInfo toggleValue;
            internal bool Open{get{return (bool)show.GetValue(null,null);}}
            internal bool Toolbar{get{return (bool)toggleValue.GetValue(toggled,null);}}
            internal bool Recording{get{return (bool)Field(type,"_isRecording",typeof(bool),I).GetValue(instance);}}
            internal bool Generating{get{return (bool)Field(type,"_generatingVideo",typeof(bool),I).GetValue(instance);}}
            internal bool Armed{get{return (bool)Field(type,"_startOnNextClick",typeof(bool),I).GetValue(instance);}}
            internal RectTransform Background{get{return (RectTransform)Field(type,"_imguiBackground",typeof(RectTransform),S).GetValue(null);}}
        }
        private static Window Resolve()
        {
            Assembly video,screen;
            VideoExportCompatibilityUiAdapter.RequireReviewedPair(out video,out screen);
            var info=Chainloader.PluginInfos[Guid];
            var t=video.GetType("VideoExport.VideoExport",false);
            Demand(t!=null&&info.Instance.GetType()==t,"unsupported_layout","Unexpected VideoExport instance");
            var show=t.GetProperty("ShowUI",S);
            Demand(show!=null&&show.PropertyType==typeof(bool)&&show.GetGetMethod()!=null&&show.GetSetMethod()!=null&&
                show.GetIndexParameters().Length==0,"unsupported_layout","Expected public native ShowUI property");
            var field=Field(t,"_toolbarButton",null,S);
            Demand(field.FieldType.FullName=="KKAPI.Studio.UI.Toolbars.SimpleToolbarToggle","unsupported_layout","Unexpected toolbar type");
            var toolbar=field.GetValue(null);
            Demand(toolbar!=null,"plugin_not_ready","VideoExport toolbar not initialized");
            var toggle=field.FieldType.GetProperty("Toggled",BindingFlags.Instance|BindingFlags.Public);
            Demand(toggle!=null&&toggle.GetIndexParameters().Length==0,"unsupported_layout","Expected native toolbar subject");
            var subject=toggle.GetValue(toolbar,null);
            Demand(subject!=null,"plugin_not_ready","VideoExport toolbar subject not initialized");
            var value=subject.GetType().GetProperty("Value",BindingFlags.Instance|BindingFlags.Public);
            Demand(value!=null&&value.PropertyType==typeof(bool)&&value.GetIndexParameters().Length==0,"unsupported_layout","Expected toolbar boolean readback");
            return new Window{instance=info.Instance,type=t,show=show,toggled=subject,toggleValue=value};
        }
        private static T Read<T>(Window w,string name)
        {
            return (T)Field(w.type,name,typeof(T),I).GetValue(w.instance);
        }
        private static void Write<T>(Window w,string name,T value)
        {
            Field(w.type,name,typeof(T),I).SetValue(w.instance,value);
            Demand(object.Equals(Read<T>(w,name),value),"unexpected_readback","Capture field did not retain value");
        }
        private static int[] Presets(Window w)
        {
            var values=Read<int[]>(w,"_presetFps");
            Demand(values!=null&&values.Length==5&&values[0]==12&&values[1]==24&&values[2]==30&&values[3]==60&&values[4]==120,
                "unsupported_layout","Unexpected capture FPS presets");
            return (int[])values.Clone();
        }
        private static object CaptureState(Window w)
        {
            int fps=Read<int>(w,"_fps"),export=Read<int>(w,"_exportFps");
            var panel=w.Background;
            return new{open=w.Open,expanded=Read<bool>(w,"_showCaptureSection"),fps,exportFps=export,
                sameAsCapture=Read<bool>(w,"_exportFpsSameAsCapture"),presets=Presets(w),
                backgroundActive=panel!=null&&panel.gameObject.activeInHierarchy,
                backgroundHeight=panel==null?0f:panel.rect.height};
        }
        private static object Capture(Window w,UiCommand cmd)
        {
            if(cmd.action=="captureState")return CaptureState(w);
            Demand(w.Open&&w.Toolbar&&w.Background!=null&&w.Background.gameObject.activeInHierarchy,
                "control_disabled","Open VideoExport window first");
            Demand(!w.Recording&&!w.Generating&&!w.Armed,"control_disabled","VideoExport is busy or armed");
            if(cmd.action=="setCaptureExpanded")
            {
                Demand(cmd.value.HasValue,"invalid_value","Expected explicit boolean");
                Write(w,"_showCaptureSection",cmd.value.Value);
                return CaptureState(w);
            }
            Demand(Read<bool>(w,"_showCaptureSection"),"control_disabled","Expand Capture Settings first");
            int fps=Read<int>(w,"_fps"),export=Read<int>(w,"_exportFps");
            bool same=Read<bool>(w,"_exportFpsSameAsCapture");
            Demand(fps>=1&&fps<=10000&&export>=1&&export<=fps&&(!same||export==fps),
                "unexpected_readback","Wait for native capture FPS state to settle");
            if(cmd.action=="setExportFpsSame")
            {
                Demand(cmd.value.HasValue,"invalid_value","Expected explicit boolean");
                Write(w,"_exportFpsSameAsCapture",cmd.value.Value);
            }
            else
            {
                Demand(cmd.number.HasValue&&!double.IsNaN(cmd.number.Value)&&!double.IsInfinity(cmd.number.Value)&&
                    Math.Floor(cmd.number.Value)==cmd.number.Value&&cmd.number.Value>=1&&cmd.number.Value<=10000,
                    "invalid_value","Expected integral FPS in 1..10000");
                int wanted=(int)cmd.number.Value;
                if(cmd.action=="setCaptureFps")
                    Write(w,"_fps",wanted);
                else
                {
                    Demand(!same,"control_disabled","Disable Same As Capture before editing export FPS");
                    Demand(wanted<=fps,"invalid_value","Export FPS cannot exceed capture FPS");
                    Write(w,"_exportFps",wanted);
                }
            }
            // WindowCaptureSection performs the native dependent export-FPS update/clamp on OnGUI.
            return CaptureState(w);
        }
        private static object State(Window w)
        {
            var panel=w.Background;
            return new{open=w.Open,toolbar=w.Toolbar,backgroundPresent=panel!=null,
                backgroundActive=panel!=null&&panel.gameObject.activeInHierarchy,
                recording=w.Recording,generating=w.Generating,armed=w.Armed};
        }
#endif
        public object Describe()
        {
#if KK
            try{Resolve();return new{id=Id,guid=Guid,available=true,actions=new[]{"state","open","close","captureState","setCaptureExpanded","setCaptureFps","setExportFpsSame","setExportFps"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
#else
            return new{id=Id,guid=Guid,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            if(cmd.action=="captureState"||cmd.action=="setCaptureExpanded"||cmd.action=="setCaptureFps"||
                cmd.action=="setExportFpsSame"||cmd.action=="setExportFps")return Capture(Resolve(),cmd);
            if(cmd.action!="state"&&cmd.action!="open"&&cmd.action!="close")
                throw new UiCommandException("unknown_action","Expected state, open or close");
            var w=Resolve();
            if(cmd.action=="state")return State(w);
            Demand(!w.Recording&&!w.Generating&&!w.Armed,"control_disabled","VideoExport is busy or armed");
            Demand(w.Open==w.Toolbar,"unexpected_readback","Toolbar and native window disagree");
            bool wanted=cmd.action=="open";
            if(w.Open!=wanted)w.show.SetValue(null,wanted,null);
            Demand(w.Open==wanted&&w.Toolbar==wanted,"unexpected_readback","Native window or toolbar did not update");
            return State(w);
#else
            throw new UiCommandException("unsupported_game","KK reviewed binaries only");
#endif
        }
    }
}