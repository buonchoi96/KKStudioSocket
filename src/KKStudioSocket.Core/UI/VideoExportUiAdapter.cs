using System;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Native VideoExport window lifecycle only; no recording, capture or output operations.
    internal sealed partial class VideoExportUiAdapter : IUiAdapter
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
        private static void RequireWindow(Window w)
        {
            Demand(w.Open&&w.Toolbar&&w.Background!=null&&w.Background.gameObject.activeInHierarchy,
                "control_disabled","Open VideoExport window first");
            Demand(!w.Recording&&!w.Generating&&!w.Armed,"control_disabled","VideoExport is busy or armed");
        }
        private static bool Bool(UiCommand cmd)
        {
            Demand(cmd.value.HasValue,"invalid_value","Expected explicit boolean");
            return cmd.value.Value;
        }
        private static int Integer(double? value,int max)
        {
            Demand(value.HasValue&&!double.IsNaN(value.Value)&&!double.IsInfinity(value.Value)&&
                value.Value>=1&&value.Value<=max&&Math.Floor(value.Value)==value.Value,
                "invalid_value","Expected positive integral value within reviewed bounds");
            return (int)value.Value;
        }
        private static FieldInfo EnumField(Window w,string name,string fullName,string[] names)
        {
            var f=Field(w.type,name,null,I);
            Demand(f.FieldType.IsEnum&&f.FieldType.FullName==fullName&&Enum.GetUnderlyingType(f.FieldType)==typeof(int)&&
                string.Join("|",Enum.GetNames(f.FieldType))==string.Join("|",names),
                "unsupported_layout","Unexpected enum layout "+name);
            return f;
        }
        private static string EnumName(Window w,FieldInfo f)
        {
            var result=Enum.GetName(f.FieldType,f.GetValue(w.instance));
            Demand(result!=null,"unexpected_readback","Undefined native enum");
            return result;
        }
        private static void SetEnum(Window w,FieldInfo f,string name)
        {
            Demand(name!=null&&Array.IndexOf(Enum.GetNames(f.FieldType),name)>=0,"invalid_value","Expected exact named option");
            var wanted=Enum.Parse(f.FieldType,name,false);
            f.SetValue(w.instance,wanted);
            Demand(object.Equals(f.GetValue(w.instance),wanted),"unexpected_readback","Native enum write mismatch");
        }
        private static readonly string[] DurationModes={"Frames","Seconds","Animation","Timeline"};
        private static FieldInfo DurationField(Window w)
        {
            return EnumField(w,"_selectedLimitDuration","VideoExport.VideoExport+LimitDurationType",DurationModes);
        }
        private static object DurationState(Window w)
        {
            var mode=EnumName(w,DurationField(w));
            float count=Read<float>(w,"_limitDurationNumber");
            int fps=Read<int>(w,"_fps");
            bool enabled=Read<bool>(w,"_limitDuration");
            Demand(!float.IsNaN(count)&&!float.IsInfinity(count)&&fps>0,"unexpected_readback","Invalid native duration state");
            return new{open=w.Open,expanded=Read<bool>(w,"_showCaptureSection"),enabled,mode,count,fps,
                seconds=mode=="Frames"?(double?)count/fps:mode=="Seconds"?(double?)count:null,
                frames=mode=="Seconds"?(double?)count*fps:mode=="Frames"?(double?)count:null,
                modes=new[]{"Frames","Seconds"},animationAvailable=Read<Animator>(w,"_currentAnimator")!=null,
                timelineAvailable=Read<bool>(w,"_timelinePresent"),
                backgroundHeight=w.Background==null?0f:w.Background.rect.height};
        }
        private static object Duration(Window w,UiCommand cmd)
        {
            if(cmd.action=="durationState")return DurationState(w);
            RequireWindow(w);
            Demand(Read<bool>(w,"_showCaptureSection"),"control_disabled","Expand Capture Settings first");
            // Validate the reviewed layout before changing a field. An unsupported
            // duration mode can be disabled but must not be enabled through this API.
            DurationState(w);
            if(cmd.action=="setLimitDuration")
            {
                bool wanted=Bool(cmd);
                string mode=EnumName(w,DurationField(w));
                Demand(!wanted||mode=="Frames"||mode=="Seconds","control_disabled","Unsupported duration mode");
                Write(w,"_limitDuration",wanted);
            }
            else
            {
                Demand(Read<bool>(w,"_limitDuration"),"control_disabled","Enable Limit By first");
                var field=DurationField(w);
                if(cmd.action=="setDurationMode")
                {
                    Demand(cmd.option=="Frames"||cmd.option=="Seconds","invalid_value","Only reviewed Frames and Seconds modes");
                    SetEnum(w,field,cmd.option);
                }
                else
                {
                    var mode=EnumName(w,field);
                    Demand(mode=="Frames"||mode=="Seconds","control_disabled","Select reviewed Frames or Seconds mode");
                    float count;
                    if(mode=="Frames")count=Integer(cmd.number,1000000);
                    else
                    {
                        Demand(cmd.number.HasValue&&!double.IsNaN(cmd.number.Value)&&!double.IsInfinity(cmd.number.Value)&&
                            cmd.number.Value>=.001&&cmd.number.Value<=10000&&
                            Math.Abs(Math.Round(cmd.number.Value,3)-cmd.number.Value)<.0000001,
                            "invalid_value","Seconds must be 0.001..10000 with at most three decimals");
                        count=(float)cmd.number.Value;
                    }
                    Write(w,"_limitDurationNumber",count);
                }
            }
            return DurationState(w);
        }
        private static System.Collections.IList SourceList(Window w)
        {
            var field=Field(w.type,"_screenshotPlugins",null,I);
            var list=field.GetValue(w.instance) as System.Collections.IList;
            Demand(list!=null&&list.Count>0&&list.Count<=8,"plugin_not_ready","Capture source list not initialized");
            return list;
        }
        private static bool ReviewedSource(object plugin,Window w)
        {
            if(plugin==null||plugin.GetType().Assembly!=w.type.Assembly)return false;
            string name=plugin.GetType().FullName;
            return name=="VideoExport.ScreenshotPlugins.ScreencapPlugin"||name=="VideoExport.ScreenshotPlugins.Builtin";
        }
        private static object SourceProperty(object plugin,Window w,string name,Type expected)
        {
            Demand(ReviewedSource(plugin,w),"unsupported_layout","Unreviewed capture source");
            var p=plugin.GetType().GetProperty(name,I);
            Demand(p!=null&&(expected==null||p.PropertyType==expected)&&p.GetIndexParameters().Length==0&&
                p.GetGetMethod()!=null,"unsupported_layout","Missing capture source property "+name);
            return p.GetValue(plugin,null);
        }
        private static Vector2 SourceSize(Window w)
        {
            var list=SourceList(w);int index=Read<int>(w,"_selectedPlugin");
            Demand(index>=0&&index<list.Count,"unexpected_readback","Invalid capture source index");
            var size=(Vector2)SourceProperty(list[index],w,"currentSize",typeof(Vector2));
            Demand(size.x>=1&&size.y>=1&&!float.IsInfinity(size.x)&&!float.IsInfinity(size.y),
                "unexpected_readback","Invalid native capture dimensions");
            return size;
        }
        private static object SourceState(Window w)
        {
            var list=SourceList(w);int selected=Read<int>(w,"_selectedPlugin");
            Demand(selected>=0&&selected<list.Count,"unexpected_readback","Invalid capture source index");
            var rows=new System.Collections.Generic.List<object>();
            for(int i=0;i<list.Count;i++)
            {
                var p=list[i];
                bool reviewed=ReviewedSource(p,w);
                rows.Add(new{index=i,type=p==null?null:p.GetType().FullName,reviewed,
                    name=reviewed?(string)SourceProperty(p,w,"name",typeof(string)):null});
            }
            var plugin=list[selected];
            bool known=ReviewedSource(plugin,w);
            var size=known?SourceSize(w):Vector2.zero;
            return new{open=w.Open,expanded=Read<bool>(w,"_showCaptureSection"),selected,items=rows.ToArray(),
                width=known?(float?)size.x:null,height=known?(float?)size.y:null,
                format=known?SourceProperty(plugin,w,"imageFormat",null).ToString():null,
                extension=known?(string)SourceProperty(plugin,w,"extension",typeof(string)):null};
        }
        private static object Source(Window w,UiCommand cmd)
        {
            if(cmd.action=="sourceState")return SourceState(w);
            RequireWindow(w);
            Demand(Read<bool>(w,"_showCaptureSection"),"control_disabled","Expand Capture Settings first");
            var list=SourceList(w);int selected=Read<int>(w,"_selectedPlugin");
            Demand(selected>=0&&selected<list.Count&&ReviewedSource(list[selected],w),"control_disabled","Current source must be reviewed");
            Demand(cmd.row.HasValue&&cmd.row.Value>=0&&cmd.row.Value<list.Count,"invalid_value","Expected live source row");
            var target=list[cmd.row.Value];
            Demand(ReviewedSource(target,w)&&target.GetType().FullName==cmd.option,"invalid_value","Expected exact reviewed source row and type");
            // Verify the target getter layout before switching the live selection.
            SourceProperty(target,w,"currentSize",typeof(Vector2));
            SourceProperty(target,w,"imageFormat",null);
            SourceProperty(target,w,"extension",typeof(string));
            Write(w,"_selectedPlugin",cmd.row.Value);
            return SourceState(w);
        }
        private static readonly string[] Formats={"MP4","WEBM","GIF","MOV","WEBP","AVIF","MKV"};
        private static FieldInfo FormatField(Window w)
        {
            var field=EnumField(w,"_selectedExtension","VideoExport.VideoExtensions.ExtensionsType",Formats);
            var names=Read<string[]>(w,"_extensionsNames");
            var list=Field(w.type,"_extensions",null,I).GetValue(w.instance) as System.Collections.IList;
            Demand(names!=null&&string.Join("|",names)==string.Join("|",Formats)&&list!=null&&list.Count==Formats.Length,
                "unsupported_layout","Unexpected native format list");
            for(int i=0;i<Formats.Length;i++)
                Demand(list[i]!=null&&list[i].GetType().Assembly==w.type.Assembly&&
                    string.Equals(list[i].GetType().Name,Formats[i]+"Extension",StringComparison.OrdinalIgnoreCase),
                    "unsupported_layout","Unexpected native extension implementation");
            return field;
        }
        private static object VideoState(Window w)
        {
            var size=SourceSize(w);
            return new{open=w.Open,expanded=Read<bool>(w,"_showVideoSection"),autoGenerate=Read<bool>(w,"_autoGenerateVideo"),
                resize=Read<bool>(w,"_resize"),width=Read<int>(w,"_resizeX"),height=Read<int>(w,"_resizeY"),
                sourceWidth=size.x,sourceHeight=size.y,format=EnumName(w,FormatField(w)),formats=Formats,
                screenWidth=Screen.width,screenHeight=Screen.height,
                backgroundHeight=w.Background==null?0f:w.Background.rect.height};
        }
        private static object Video(Window w,UiCommand cmd)
        {
            if(cmd.action=="videoState")return VideoState(w);
            RequireWindow(w);
            // Reject unsupported source/format layouts before any field mutation.
            VideoState(w);
            if(cmd.action=="setVideoExpanded")Write(w,"_showVideoSection",Bool(cmd));
            else
            {
                Demand(Read<bool>(w,"_showVideoSection"),"control_disabled","Expand Video Settings first");
                if(cmd.action=="setAutoGenerate")Write(w,"_autoGenerateVideo",Bool(cmd));
                else
                {
                    Demand(Read<bool>(w,"_autoGenerateVideo"),"control_disabled","Enable Create Video first");
                    if(cmd.action=="setResize")Write(w,"_resize",Bool(cmd));
                    else if(cmd.action=="setVideoFormat")SetEnum(w,FormatField(w),cmd.option);
                    else
                    {
                        Demand(Read<bool>(w,"_resize"),"control_disabled","Enable Resize first");
                        var size=SourceSize(w);
                        if(cmd.action=="resetResize")
                        {
                            // Native Default button sets screen dimensions then OnGUI clamps against capture size.
                            Write(w,"_resizeX",Screen.width);
                            Write(w,"_resizeY",Screen.height);
                        }
                        else
                        {
                            int x=Integer(cmd.number,(int)size.x),y=Integer(cmd.destination,(int)size.y);
                            Write(w,"_resizeX",x);Write(w,"_resizeY",y);
                        }
                    }
                }
            }
            return VideoState(w);
        }
        private static object OtherState(Window w)
        {
            return new{open=w.Open,expanded=Read<bool>(w,"_showOtherSection"),tooltips=Read<bool>(w,"_showTooltips"),
                closeWhenDone=Read<bool>(w,"_closeWhenDone"),backgroundHeight=w.Background==null?0f:w.Background.rect.height};
        }
        private static object Other(Window w,UiCommand cmd)
        {
            if(cmd.action=="otherState")return OtherState(w);
            RequireWindow(w);
            if(cmd.action=="setOtherExpanded")Write(w,"_showOtherSection",Bool(cmd));
            else
            {
                Demand(Read<bool>(w,"_showOtherSection"),"control_disabled","Expand Other Settings first");
                // Do not expose Close Studio or arm/record controls.
                Write(w,"_showTooltips",Bool(cmd));
            }
            return OtherState(w);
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
            try{Resolve();return new{id=Id,guid=Guid,available=true,actions=new[]{"state","open","close","captureState","setCaptureExpanded","setCaptureFps","setExportFpsSame","setExportFps","durationState","setLimitDuration","setDurationMode","setDurationCount","sourceState","setSource","videoState","setVideoExpanded","setAutoGenerate","setResize","setVideoFormat","setResizeDimensions","resetResize","otherState","setOtherExpanded","setTooltips","sourceSettingsState","setBuiltinMultiplier","setBuiltinMode","setBuiltinFormat","setScreencapMode","setScreencapStereo","mp4State","setMp4Codec","setMp4Preset","setMp4Quality","setMp4Hardware","setMp4VendorFolded","setMp4Vendor","setMp4Rotation","formatSettingsState","setFormatSetting","audioState","setAudioExpanded","setIncludeAudio","recordingState","fixtureCameraState","configureFixtureOutput","restoreFixtureOutput","startFixtureRecording","stopFixtureRecording"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
#else
            return new{id=Id,guid=Guid,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            if(cmd.action=="recordingState"||cmd.action=="fixtureCameraState"||cmd.action=="configureFixtureOutput"||cmd.action=="restoreFixtureOutput"||cmd.action=="startFixtureRecording"||cmd.action=="stopFixtureRecording")return Recording(Resolve(),cmd);
            if(cmd.action=="audioState"||cmd.action=="setAudioExpanded"||cmd.action=="setIncludeAudio")return Audio(Resolve(),cmd);
            if(cmd.action=="formatSettingsState"||cmd.action=="setFormatSetting")return FormatSettings(Resolve(),cmd);
            if(cmd.action=="mp4State"||cmd.action=="setMp4Codec"||cmd.action=="setMp4Preset"||cmd.action=="setMp4Quality"||cmd.action=="setMp4Hardware"||cmd.action=="setMp4VendorFolded"||cmd.action=="setMp4Vendor"||cmd.action=="setMp4Rotation")return Mp4(Resolve(),cmd);
            if(cmd.action=="sourceSettingsState"||cmd.action=="setBuiltinMultiplier"||cmd.action=="setBuiltinMode"||cmd.action=="setBuiltinFormat"||cmd.action=="setScreencapMode"||cmd.action=="setScreencapStereo")return SourceSettings(Resolve(),cmd);
            if(cmd.action=="sourceState"||cmd.action=="setSource")return Source(Resolve(),cmd);
            if(cmd.action=="videoState"||cmd.action=="setVideoExpanded"||cmd.action=="setAutoGenerate"||cmd.action=="setResize"||cmd.action=="setVideoFormat"||cmd.action=="setResizeDimensions"||cmd.action=="resetResize")return Video(Resolve(),cmd);
            if(cmd.action=="otherState"||cmd.action=="setOtherExpanded"||cmd.action=="setTooltips")return Other(Resolve(),cmd);
            if(cmd.action=="durationState"||cmd.action=="setLimitDuration"||cmd.action=="setDurationMode"||cmd.action=="setDurationCount")return Duration(Resolve(),cmd);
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