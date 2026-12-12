using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using BepInEx.Bootstrap;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // A narrowly qualified, read-only ABI diagnostic. No capture or live configuration changes.
    internal sealed class VideoExportCompatibilityUiAdapter : IUiAdapter
    {
        public string Id {get{return "videoExportCompatibility";}}
#if KK
        private const string VideoGuid="com.joan6694.illusionplugins.videoexport";
        private const string ScreenGuid="com.bepis.bepinex.screenshotmanager";
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private const string OldVideo="31E7DBCE4FC87A280AD1016586786E886F4D357E174E7D6954544E8B70677BC9";
        private const string NewVideo="6C272456190971344081AF0EAC8E9B9A18CC44D5599EB7D6E19EC3E2B82C69BA";
        private const string OfficialVideo212="36853A2840666FDCB09B5F2D338D78872331E3CE49BF0091D94AD88D4EFE07CB";
        private const string OldScreen="8AEFD603EFE78FE6B9D1020375F35370204D9E639BAD5C1F50EC02A8D0C21049";
        private const string NewScreen="FEB403EC5E720C11619836DA6F5F98D6994CD5CEBC8277E495F1500E6A310A2F";
        private static void Demand(bool ok,string code,string message){if(!ok)throw new UiCommandException(code,message);}
        private static Assembly Loaded(string guid)
        {
            BepInEx.PluginInfo info;
            Demand(Chainloader.PluginInfos.TryGetValue(guid,out info)&&info!=null&&info.Instance!=null&&info.Instance.enabled,
                "plugin_not_ready","Required plugin instance not ready");
            return info.Instance.GetType().Assembly;
        }
        private static string Hash(Assembly a)
        {
            using(var stream=File.OpenRead(a.Location))using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
        }
        private static object Config(Type t,string name)
        {
            var p=t.GetProperty(name,S);
            Demand(p!=null&&p.GetIndexParameters().Length==0&&p.GetGetMethod(true)!=null,"unsupported_layout","Missing exact Screencap config getter");
            var entry=p.GetValue(null,null);
            Demand(entry!=null,"plugin_not_ready","Screencap config not initialized");
            var v=entry.GetType().GetProperty("Value",BindingFlags.Instance|BindingFlags.Public);
            Demand(v!=null&&v.GetIndexParameters().Length==0,"unsupported_layout","Missing config Value getter");
            return v.GetValue(entry,null);
        }
        internal static bool RequireReviewedPair(out Assembly video,out Assembly screen)
        {
            video=Loaded(VideoGuid);screen=Loaded(ScreenGuid);
            var vh=Hash(video);var sh=Hash(screen);
            bool old=vh==OldVideo&&sh==OldScreen,updated=(vh==NewVideo||vh==OfficialVideo212)&&sh==NewScreen;
            Demand(old||updated,"unsupported_version","Exact reviewed VideoExport/Screencap pair required");
            return old;
        }
        private static object Probe()
        {
            Assembly video,screen;
            bool old=RequireReviewedPair(out video,out screen);
            var t=video.GetType("VideoExport.ScreenshotPlugins.ScreencapPlugin",false);
            var provider=screen.GetType("Screencap.ScreenshotManager",false);
            Demand(t!=null&&provider!=null,"unsupported_layout","Expected exact types");
            var ctor=t.GetConstructor(I,null,Type.EmptyTypes,null);
            var mode=t.GetField("_captureType",I);var stereo=t.GetField("_in3d",I);var size=t.GetProperty("currentSize",I);
            Demand(ctor!=null&&mode!=null&&mode.FieldType.IsEnum&&stereo!=null&&stereo.FieldType==typeof(bool)&&
                size!=null&&size.PropertyType==typeof(Vector2)&&size.GetGetMethod(true)!=null&&size.GetIndexParameters().Length==0,
                "unsupported_layout","Expected reviewed managed size getter layout");
            Demand(Enum.GetNames(mode.FieldType).SequenceEqual(new[]{"Normal","ThreeHundredSixty"})&&
                Convert.ToInt32(Enum.Parse(mode.FieldType,"ThreeHundredSixty"))==1,"unsupported_layout","Unexpected capture modes");
            var raw=Config(provider,"Resolution360");
            Demand(old?raw is int:raw.GetType().FullName=="Screencap.Resolution360Size"&&Enum.GetUnderlyingType(raw.GetType())==typeof(int),
                "unsupported_layout","Unexpected resolution configuration type");
            int res=Convert.ToInt32(raw);
            int x=Convert.ToInt32(Config(provider,"ResolutionX")),y=Convert.ToInt32(Config(provider,"ResolutionY"));
            bool half=(bool)Config(provider,"is180");
            float separation=Convert.ToSingle(Config(provider,"ImageSeparationOffset"));
            Demand(res>0&&x>0&&y>0,"plugin_not_ready","Invalid current resolution");
            // Constructor has only Object::.ctor on both reviewed binaries. No Init, OnGUI, capture, or live instance mutation.
            var isolated=ctor.Invoke(new object[0]);
            var rows=new System.Collections.Generic.List<object>();
            foreach(int m in new[]{0,1})foreach(bool s in new[]{false,true})
            {
                mode.SetValue(isolated,Enum.ToObject(mode.FieldType,m));stereo.SetValue(isolated,s);
                var actual=(Vector2)size.GetValue(isolated,null);
                float expectedX=m==0?(s?(x-(int)(x*separation))*2:x):(half?res/2f:res)*(s?2:1);
                float expectedY=m==0?y:Mathf.FloorToInt(res/2f);
                Demand(Math.Abs(actual.x-expectedX)<.01f&&Math.Abs(actual.y-expectedY)<.01f,
                    "unexpected_readback","Native currentSize differs from reviewed semantics");
                rows.Add(new{mode=m,stereo=s,width=actual.x,height=actual.y});
            }
            Demand(Convert.ToInt32(Config(provider,"Resolution360"))==res&&Convert.ToInt32(Config(provider,"ResolutionX"))==x&&
                Convert.ToInt32(Config(provider,"ResolutionY"))==y&&(bool)Config(provider,"is180")==half&&
                Convert.ToSingle(Config(provider,"ImageSeparationOffset"))==separation,"unexpected_readback","Live config changed");
            return new{pair=old?"baseline":"r21.2-compatible",videoVersion=video.GetName().Version.ToString(),
                screenVersion=screen.GetName().Version.ToString(),resolution360=res,resolutionType=raw.GetType().FullName,
                resolutionX=x,resolutionY=y,is180=half,separation,rows=rows.ToArray(),isolated=true,configUnchanged=true};
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=Chainloader.PluginInfos.ContainsKey(VideoGuid)&&Chainloader.PluginInfos.ContainsKey(ScreenGuid),actions=new[]{"probe"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            if(cmd.action!="probe")throw new UiCommandException("unknown_action","Expected read-only probe");
            return Probe();
#else
            throw new UiCommandException("unsupported_game","KK reviewed binaries only");
#endif
        }
    }
}