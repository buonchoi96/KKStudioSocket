using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KKStudioSocket.UI
{
    // Version-specific guards for startup callbacks before their native dependencies are ready.
    // Install in Awake, before the first normal Update; do not catch healthy callback exceptions.
    internal static class StudioStartupReadinessFix
    {
#if KK
        private const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static FieldInfo _pause, _interval, _hasFocus, _unfocusTime;
        private static FieldInfo _hovered, _displayed, _hoverStart;
        private static bool _autosaveReported, _tooltipReported;

        private static FieldInfo RequireField(Type owner, string name, BindingFlags flags, Type type)
        {
            var f=owner.GetField(name,flags);
            if(f==null||f.FieldType!=type)throw new InvalidOperationException("Unexpected native field "+name);
            return f;
        }
        private static MethodInfo RequireMethod(Type owner,string name,BindingFlags flags,Type[] args)
        {
            var m=owner.GetMethod(name,flags,null,args,null);
            if(m==null||m.ReturnType!=typeof(void))throw new InvalidOperationException("Unexpected native callback "+name);
            return m;
        }
        private static void InstallAutosave()
        {
            PluginInfo info;
            if(!Chainloader.PluginInfos.TryGetValue("com.deathweasel.bepinex.autosave",out info)||info.Instance==null)return;
            var t=info.Instance.GetType();
            if(t.FullName!="KK_Plugins.Autosave"||t.Assembly.GetName().Name!="KK_Autosave"||
                t.Assembly.GetName().Version!=new Version(3,0,0,0))return;
            _pause=RequireField(t,"<PauseInBackground>k__BackingField",S,typeof(ConfigEntry<bool>));
            _interval=RequireField(t,"<AutosaveInterval>k__BackingField",S,typeof(ConfigEntry<int>));
            _hasFocus=RequireField(t,"_hasFocus",I,typeof(bool));
            _unfocusTime=RequireField(t,"_unfocusTime",I,typeof(float));
            var method=RequireMethod(t,"OnApplicationFocus",I,new[]{typeof(bool)});
            new Harmony("KKStudioSocket.AutosaveStartup").Patch(method,prefix:new HarmonyMethod(typeof(StudioStartupReadinessFix).GetMethod("AutosavePrefix",S)));
            KKStudioSocketPlugin.Logger.LogInfo("Installed Autosave 3.0 pre-config focus guard");
        }
        private static bool AutosavePrefix(object __instance,bool __0)
        {
            if((bool)_hasFocus.GetValue(__instance)==__0||
                (_pause.GetValue(null)!=null&&_interval.GetValue(null)!=null))return true;
            // Preserve the native focus state; the timer itself has not been initialized.
            _hasFocus.SetValue(__instance,__0);
            if(!__0)_unfocusTime.SetValue(__instance,Time.realtimeSinceStartup);
            if(!_autosaveReported)
            {
                _autosaveReported=true;
                KKStudioSocketPlugin.Logger.LogInfo("Handled Autosave focus before config initialization");
            }
            return false;
        }
        private static void InstallTooltips()
        {
            var a=typeof(KKAPI.KoikatuAPI).Assembly;
            if(a.GetName().Name!="KKAPI"||a.GetName().Version!=new Version(1,48,1,0))return;
            var t=a.GetType("KKAPI.Utilities.GlobalTooltips");
            var tooltip=t==null?null:t.GetNestedType("Tooltip",BindingFlags.Public|BindingFlags.NonPublic);
            if(tooltip==null)throw new InvalidOperationException("Unexpected native tooltip ABI");
            _hovered=RequireField(t,"_previouslyHovered",S,tooltip);
            _displayed=RequireField(t,"_currentlyDisplayed",S,tooltip);
            _hoverStart=RequireField(t,"_hoverStartTime",S,typeof(float));
            var method=RequireMethod(t,"UpdateTooltipSelection",S,Type.EmptyTypes);
            new Harmony("KKStudioSocket.TooltipStartup").Patch(method,prefix:new HarmonyMethod(typeof(StudioStartupReadinessFix).GetMethod("TooltipPrefix",S)));
            KKStudioSocketPlugin.Logger.LogInfo("Installed KKAPI 1.48.1 missing-input-module tooltip guard");
        }
        private static bool TooltipPrefix()
        {
            var current=EventSystem.current;
            if(current==null||current.currentInputModule!=null)return true;
            // No native pointer module exists yet. Match the normal no-hover transition.
            if(_hovered.GetValue(null)!=null)
            {
                _hovered.SetValue(null,null);
                _hoverStart.SetValue(null,Time.realtimeSinceStartup);
            }
            _displayed.SetValue(null,null);
            if(!_tooltipReported)
            {
                _tooltipReported=true;
                KKStudioSocketPlugin.Logger.LogInfo("Skipped KKAPI tooltip selection without input module");
            }
            return false;
        }
#endif
        internal static void Install()
        {
#if KK
            if(KKAPI.KoikatuAPI.GetCurrentGameMode()!=KKAPI.GameMode.Studio)return;
            try{InstallAutosave();}
            catch(Exception e){KKStudioSocketPlugin.Logger.LogWarning("Autosave startup guard unavailable: "+e.GetBaseException().Message);}
            try{InstallTooltips();}
            catch(Exception e){KKStudioSocketPlugin.Logger.LogWarning("Tooltip startup guard unavailable: "+e.GetBaseException().Message);}
#endif
        }
    }
}
