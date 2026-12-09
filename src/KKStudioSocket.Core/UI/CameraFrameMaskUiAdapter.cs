using System;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // CameraFrameMask exposes a native frame masking operation rather than a window.
    internal sealed class CameraFrameMaskUiAdapter : IUiAdapter
    {
        private const string Guid="keelhauled.cameraframemask";
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        private const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        public string Id {get{return "cameraFrameMask";}}
        private static object Field(object o,string n)
        {
            var f=o.GetType().GetField(n,I);
            if(f==null)throw new UiCommandException("unsupported_layout","Missing mask field "+n);
            return f.GetValue(o);
        }
        private static Type Plugin()
        {
            BepInEx.PluginInfo info;
            if(!Chainloader.PluginInfos.TryGetValue(Guid,out info)||info.Instance==null)
                throw new UiCommandException("plugin_not_loaded","CameraFrameMask unavailable");
            var t=info.Instance.GetType();
            if(t.FullName!="CameraFrameMask.Koikatu.CameraFrameMask"||info.Metadata.Version.ToString()!="1.1.1.1")
                throw new UiCommandException("unsupported_version","Expected CameraFrameMask 1.1.1.1");
            if(!info.Instance.enabled)throw new UiCommandException("plugin_disabled","Plugin disabled");
            return t;
        }
        private static Behaviour Mask(Type t)
        {
            var f=t.GetField("maskComponent",S);
            var m=f==null?null:f.GetValue(null) as Behaviour;
            if(m==null||Camera.main==null||m.gameObject!=Camera.main.gameObject||!m.isActiveAndEnabled)
                throw new UiCommandException("plugin_not_ready","Main camera mask not ready");
            var last=Field(m,"lastFrame") as RenderTexture;
            if(last==null||!last.IsCreated())throw new UiCommandException("plugin_not_ready","Native frame cache not initialized");
            return m;
        }
        private static object State(Behaviour m)
        {
            var last=(RenderTexture)Field(m,"lastFrame");
            return new{remaining=(int)Field(m,"count"),active=m.isActiveAndEnabled,
                width=last.width,height=last.height,cameraId=Camera.main.GetInstanceID(),frame=Time.frameCount};
        }
        public object Describe()
        {
            try{Mask(Plugin());return new{id=Id,guid=Guid,available=true,actions=new[]{"state","mask"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
        }
        public object Execute(UiCommand cmd)
        {
            var t=Plugin();var m=Mask(t);
            if(cmd.action=="state")return State(m);
            if(cmd.action!="mask")throw new UiCommandException("unknown_action","Expected state or mask");
            if(!cmd.number.HasValue||cmd.number.Value<1||cmd.number.Value>30||cmd.number.Value!=Math.Floor(cmd.number.Value))
                throw new UiCommandException("invalid_value","Expected 1..30 frames");
            int count=(int)cmd.number.Value,prior=(int)Field(m,"count");
            var method=t.GetMethod("MaskFrames",S,null,new[]{typeof(int)},null);
            if(method==null)throw new UiCommandException("unsupported_layout","Native MaskFrames missing");
            method.Invoke(null,new object[]{count});
            if((int)Field(m,"count")!=Math.Max(prior,count))
                throw new UiCommandException("unexpected_readback","Native mask request not applied");
            return State(m);
        }
    }
}
