using System;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class VideoExportUiAdapter
    {
#if KK
        // An explicitly enabled, bounded primitive-scene fixture; not a general capture permission.
        private static string fixtureRoot, originalFrames, originalOutput;
        private static bool fixtureOwnsRecording;
        private static string fixtureRecordingStamp;
        private static string FixtureRoot()
        {
            var value=Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VIDEOEXPORT_TEST_ROOT");
            Demand(!string.IsNullOrEmpty(value)&&Path.IsPathRooted(value),"control_disabled","No disposable recording fixture configured");
            string root=Path.GetFullPath(value).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            Demand(Path.GetFileName(root).StartsWith("kkss-videoexport-fixture-",StringComparison.Ordinal)&&Directory.Exists(root),
                "control_disabled","Expected existing disposable fixture root");
            for(var d=new DirectoryInfo(root);d!=null;d=d.Parent)
                Demand((d.Attributes&FileAttributes.ReparsePoint)==0,"control_disabled","Fixture path must not traverse reparse points");
            foreach(var name in new[]{"frames","output"})
            {
                string path=Path.Combine(root,name);
                Demand(Directory.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,
                    "control_disabled","Expected fixture-only output directories");
            }
            return root;
        }
        private static ConfigEntry<string> FolderEntry(Window w,string field)
        {
            var entry=(ConfigEntry<string>)Field(w.type,field,typeof(ConfigEntry<string>),I).GetValue(w.instance);
            Demand(entry!=null&&!string.IsNullOrEmpty(entry.Value),"unsupported_layout","Missing native folder configuration");
            return entry;
        }
        private static void FixtureScene(UiCommand cmd)
        {
            var s=Studio.Studio.Instance;
            Demand(s!=null&&s.sceneInfo!=null&&s.dicObjectCtrl!=null&&s.dicObjectCtrl.Count==1&&
                cmd.objectId.HasValue&&s.dicObjectCtrl.ContainsKey(cmd.objectId.Value),"control_disabled","Expected one owned primitive object");
            var item=s.dicObjectCtrl[cmd.objectId.Value] as Studio.OCIItem;
            Demand(item!=null&&item.itemInfo.group==0&&item.itemInfo.category==0&&item.itemInfo.no==1&&
                item.treeNodeObject!=null&&item.treeNodeObject.parent==null&&item.treeNodeObject.childCount==0,
                "control_disabled","Expected isolated stock Cube");
            Demand(s.sceneInfo.map==-1&&string.IsNullOrEmpty(s.sceneInfo.background)&&string.IsNullOrEmpty(s.sceneInfo.frame),
                "control_disabled","Expected empty map/background/frame");
        }
        private static object FixtureCameraState(UiCommand cmd)
        {
            FixtureScene(cmd);
            var item=(Studio.OCIItem)Studio.Studio.Instance.dicObjectCtrl[cmd.objectId.Value];
            var renderers=item.objectItem.GetComponentsInChildren<Renderer>(true);
            var camera=Camera.main;
            Demand(camera!=null&&renderers.Length==1,"control_disabled","Expected one fixture renderer and native camera");
            var r=renderers[0];var b=r.bounds;var v=camera.WorldToViewportPoint(b.center);
            return new{cameraName=camera.name,cameraEnabled=camera.enabled,cameraPosition=new[]{camera.transform.position.x,camera.transform.position.y,camera.transform.position.z},
                cameraRotation=new[]{camera.transform.eulerAngles.x,camera.transform.eulerAngles.y,camera.transform.eulerAngles.z},
                viewport=new[]{v.x,v.y,v.z},center=new[]{b.center.x,b.center.y,b.center.z},size=new[]{b.size.x,b.size.y,b.size.z},
                rendererEnabled=r.enabled,rendererVisible=r.isVisible,active=r.gameObject.activeInHierarchy,layer=r.gameObject.layer,
                cullingMask=camera.cullingMask,near=camera.nearClipPlane,far=camera.farClipPlane};
        }
        private static MethodInfo RecordingMethod(Window w,string name)
        {
            var m=w.type.GetMethod(name,I,null,Type.EmptyTypes,null);
            Demand(m!=null&&m.IsPublic&&m.ReturnType==typeof(void),"unsupported_layout","Unexpected native recording method");
            return m;
        }
        private static object RecordingState(Window w)
        {
            var camera=Camera.main;
            if(!w.Recording){fixtureOwnsRecording=false;fixtureRecordingStamp=null;}
            bool owned=fixtureOwnsRecording&&w.Recording&&fixtureRecordingStamp!=null&&
                fixtureRecordingStamp==Read<string>(w,"_tempDateTime");
            return new{open=w.Open,recording=w.Recording,generating=w.Generating,armed=w.Armed,
                fixtureConfigured=fixtureRoot!=null,fixtureOwnsRecording=owned,
                frame=Read<int>(w,"_currentRecordingFrame"),frameLimit=Read<int>(w,"_recordingFrameLimit"),
                recordingTime=Read<double>(w,"_currentRecordingTime"),
                progress=Read<float>(w,"_progressBarPercentage"),
                stopRequested=Read<bool>(w,"_breakRecording"),
                autoGenerate=Read<bool>(w,"_autoGenerateVideo"),captureFramerate=Time.captureFramerate,
                targetFramerate=Application.targetFrameRate,vSync=QualitySettings.vSyncCount,
                cameraTarget=camera!=null&&camera.targetTexture!=null?camera.targetTexture.GetInstanceID():0};
        }
        private static void PreflightRecording(Window w,UiCommand cmd)
        {
            RequireWindow(w);FixtureScene(cmd);
            string root=FixtureRoot();
            Demand(fixtureRoot==root&&FolderEntry(w,"_globalFramesFolder").Value==Path.Combine(root,"frames")&&
                FolderEntry(w,"_outputFolder").Value==Path.Combine(root,"output"),"control_disabled","Configure owned output first");
            Demand(Directory.GetFileSystemEntries(Path.Combine(root,"frames")).Length==0&&
                Directory.GetFileSystemEntries(Path.Combine(root,"output")).Length==0,
                "control_disabled","Fixture output directories must be empty before start");
            Demand(!Read<bool>(w,"_breakRecording")&&!Read<bool>(w,"_closeWhenDone")&&
                !Read<bool>(w,"_parallelScreenshotEncoding")&&!Read<bool>(w,"_includeAudio"),
                "control_disabled","Expected idle bounded fixture with audio and Close Studio disabled");
            Demand(Read<bool>(w,"_limitDuration")&&EnumName(w,DurationField(w))=="Frames",
                "control_disabled","Expected finite Frames duration");
            float count=Read<float>(w,"_limitDurationNumber");
            int fps=Read<int>(w,"_fps"),export=Read<int>(w,"_exportFps");
            Demand(count>=1&&count<=60&&Math.Floor(count)==count&&fps>=12&&fps<=60&&fps==export,
                "control_disabled","Fixture supports 1..60 frames and equal 12..60 FPS");
            var dyn=Field(w.type,"_selectedUpdateDynamicBones",null,I);
            Demand(dyn.FieldType.FullName=="VideoExport.VideoExport+UpdateDynamicBonesType"&&
                EnumName(w,dyn)=="Default","control_disabled","Require default dynamic bone policy");
            var source=SelectedSource(w);
            Demand(source.GetType().FullName=="VideoExport.ScreenshotPlugins.Builtin"&&
                (SourceEnumValue(source,BuiltinMode(source))=="Normal"||SourceEnumValue(source,BuiltinMode(source))=="Immediate")&&
                SourceEnumValue(source,BuiltinFormat(source))=="PNG"&&
                (float)Field(source.GetType(),"_scaleFactor",typeof(float),I).GetValue(source)==1f,
                "control_disabled","Fixture requires Built-in PNG at 1x");
            var item=(Studio.OCIItem)Studio.Studio.Instance.dicObjectCtrl[cmd.objectId.Value];
            var renderers=item.objectItem.GetComponentsInChildren<Renderer>(true);
            var camera=Camera.main;
            Demand(camera!=null&&camera.enabled&&renderers.Length==1,"control_disabled","Expected enabled camera and one fixture renderer");
            var r=renderers[0];var viewport=camera.WorldToViewportPoint(r.bounds.center);
            Demand(r.enabled&&r.gameObject.activeInHierarchy&&r.isVisible&&
                (camera.cullingMask&(1<<r.gameObject.layer))!=0&&viewport.x>0&&viewport.x<1&&viewport.y>0&&viewport.y<1&&
                viewport.z>camera.nearClipPlane&&viewport.z<camera.farClipPlane,
                "control_disabled","Frame the visible primitive inside the native camera before recording");
            var size=SourceSize(w);
            Demand(size.x<=1920&&size.y<=1080&&Camera.main!=null,
                "control_disabled","Fixture resolution or camera is unsupported");
            if(Read<bool>(w,"_autoGenerateVideo"))
            {
                Demand(EnumName(w,FormatField(w))=="MP4","control_disabled","Fixture video supports only MP4");
                var mp4=Mp4Extension(w);
                Demand(SourceEnumValue(mp4,Mp4Enum(mp4,"_codec","Codec",Mp4Codecs))=="H264"&&
                    !(bool)Field(mp4.GetType(),"_hwAccel",typeof(bool),I).GetValue(mp4)&&
                    SourceEnumValue(null,RotationField(mp4))=="None","control_disabled","Fixture requires software H264 without rotation");
                Demand(!Read<bool>(w,"_resize")||(Read<int>(w,"_resizeX")==640&&Read<int>(w,"_resizeY")==360),
                    "control_disabled","Fixture resize must be 640x360 or disabled");
            }
            RecordingMethod(w,"RecordVideo");RecordingMethod(w,"StopRecording");
        }
        private static object Recording(Window w,UiCommand cmd)
        {
            if(cmd.action=="recordingState")return RecordingState(w);
            if(cmd.action=="fixtureCameraState"){FixtureRoot();return FixtureCameraState(cmd);}
            if(cmd.action=="configureFixtureOutput")
            {
                RequireWindow(w);FixtureScene(cmd);
                Demand(fixtureRoot==null,"control_disabled","Fixture is already configured");
                string root=FixtureRoot();
                var frames=FolderEntry(w,"_globalFramesFolder");var output=FolderEntry(w,"_outputFolder");
                Demand(Directory.GetFileSystemEntries(Path.Combine(root,"frames")).Length==0&&
                    Directory.GetFileSystemEntries(Path.Combine(root,"output")).Length==0,"control_disabled","Fixture directories must be empty");
                originalFrames=frames.Value;originalOutput=output.Value;
                try
                {
                    frames.Value=Path.Combine(root,"frames");
                    output.Value=Path.Combine(root,"output");
                    Demand(frames.Value==Path.Combine(root,"frames")&&output.Value==Path.Combine(root,"output"),
                        "unexpected_readback","Native output configuration mismatch");
                    fixtureRoot=root;
                }
                catch
                {
                    frames.Value=originalFrames;output.Value=originalOutput;
                    originalFrames=originalOutput=null;throw;
                }
            }
            else if(cmd.action=="restoreFixtureOutput")
            {
                RequireWindow(w);
                Demand(fixtureRoot!=null,"control_disabled","No configured fixture");
                var frames=FolderEntry(w,"_globalFramesFolder");var output=FolderEntry(w,"_outputFolder");
                Demand(frames.Value==Path.Combine(fixtureRoot,"frames")&&output.Value==Path.Combine(fixtureRoot,"output"),
                    "unexpected_readback","Native fixture output changed unexpectedly");
                frames.Value=originalFrames;output.Value=originalOutput;
                Demand(frames.Value==originalFrames&&output.Value==originalOutput,"unexpected_readback","Original output restoration failed");
                fixtureRoot=originalFrames=originalOutput=null;
                fixtureOwnsRecording=false;fixtureRecordingStamp=null;
            }
            else if(cmd.action=="startFixtureRecording")
            {
                PreflightRecording(w,cmd);
                fixtureOwnsRecording=true;
                try
                {
                    RecordingMethod(w,"RecordVideo").Invoke(w.instance,null);
                    Demand(w.Recording,"unexpected_readback","Native recording did not start");
                    fixtureRecordingStamp=Read<string>(w,"_tempDateTime");
                    Demand(!string.IsNullOrEmpty(fixtureRecordingStamp),"unexpected_readback","Native recording identity missing");
                }
                catch{if(!w.Recording)fixtureOwnsRecording=false;throw;}
            }
            else
            {
                Demand(fixtureRoot!=null&&fixtureOwnsRecording&&w.Recording&&!w.Generating&&fixtureRecordingStamp!=null&&
                    fixtureRecordingStamp==Read<string>(w,"_tempDateTime"),
                    "control_disabled","No active owned fixture recording to stop");
                RecordingMethod(w,"StopRecording").Invoke(w.instance,null);
                Demand(Read<bool>(w,"_breakRecording"),"unexpected_readback","Native stop flag was not set");
            }
            return RecordingState(w);
        }
#endif
    }
}
