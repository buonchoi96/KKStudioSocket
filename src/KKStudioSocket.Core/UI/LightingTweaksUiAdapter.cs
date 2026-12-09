using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Automatic scene-load utility, not a separate UI window.
    internal sealed class LightingTweaksUiAdapter : IUiAdapter
    {
        private const string Guid="com.deathweasel.bepinex.lightingtweaks";
        public string Id {get{return "lightingTweaks";}}
        private static BaseUnityPlugin Plugin()
        {
            PluginInfo p;
            if(!Chainloader.PluginInfos.TryGetValue(Guid,out p)||p.Instance==null)
                throw new UiCommandException("plugin_not_loaded","Lighting Tweaks unavailable");
            if(p.Instance.GetType().FullName!="KK_Plugins.LightingTweaks"||p.Metadata.Version.ToString()!="1.1")
                throw new UiCommandException("unsupported_version","Expected Lighting Tweaks 1.1");
            if(!p.Instance.enabled)throw new UiCommandException("plugin_disabled","Plugin disabled");
            return p.Instance;
        }
        private static Light[] Lights(){return UnityEngine.Object.FindObjectsOfType<Light>().Where(l=>l!=null).OrderBy(l=>l.GetInstanceID()).ToArray();}
        private static object Row(Light l)
        {
            return new{id=l.GetInstanceID(),name=l.name,kind=l.type.ToString(),enabled=l.enabled,
                renderMode=l.renderMode.ToString(),shadowResolution=l.shadowCustomResolution,shadowBias=l.shadowBias,shadowStrength=l.shadowStrength,
                charaDirectional=l.name=="Directional Chara"};
        }
        public object Describe()
        {
            try{Plugin();return new{id=Id,guid=Guid,available=true,actions=new[]{"state","lights","reapply"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
        }
        public object Execute(UiCommand cmd)
        {
            var p=Plugin();
            if(cmd.action=="reapply")
            {
                if(cmd.value!=true)throw new UiCommandException("confirmation_required","Explicit value:true required for all active scene lights");
                var method=p.GetType().GetMethod("TweakLighting",BindingFlags.Instance|BindingFlags.NonPublic,null,Type.EmptyTypes,null);
                if(method==null)throw new UiCommandException("unsupported_layout","Native lighting tweak method missing");
                method.Invoke(p,null);
            }
            else if(cmd.action!="state"&&cmd.action!="lights")throw new UiCommandException("unknown_action","Expected state, lights or reapply");
            var a=Lights();
            if(cmd.action=="lights")return new{total=a.Length,items=a.Skip(cmd.offset).Take(cmd.limit).Select(Row).ToArray()};
            return new{total=a.Length,forcePixel=a.Count(l=>l.renderMode==LightRenderMode.ForcePixel),
                directionalChara=a.Where(l=>l.name=="Directional Chara").Select(Row).ToArray()};
        }
    }
}
