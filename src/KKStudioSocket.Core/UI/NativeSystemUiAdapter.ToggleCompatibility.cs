using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Studio;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeSystemUiAdapter
    {
#if KK
        private static bool ToggleRender(Effect effect,Behaviour renderer)
        {
            if(effect.id=="selfShadow")return QualitySettings.GetQualityLevel()%2==0;
            if(renderer==null)throw new UiCommandException("plugin_not_ready","Native effect renderer unavailable");
            return renderer.enabled;
        }

        private static MethodInfo ReviewedToggleMethod(Type type,string name,params Type[] parameters)
        {
            var method=type.GetMethod(name,I,null,parameters,null);
            if(method==null||method.Module.ModuleVersionId!=new Guid("24b68f41-fe8c-4fca-8a8e-43730a27bc25"))
                throw new UiCommandException("unsupported_layout","Unreviewed native effect ABI: "+name);
            var patches=HarmonyLib.Harmony.GetPatchInfo(method);
            if(patches!=null&&(patches.Prefixes.Count+patches.Postfixes.Count+patches.Transpilers.Count+patches.Finalizers.Count!=0))
                throw new UiCommandException("unsupported_layout","Unreviewed native effect patch: "+name);
            return method;
        }

        // Installed KK callbacks are inconsistent with their own persistence fields.
        // Apply the precise SceneInfo field through the native UpdateInfo lifecycle instead.
        private static void ApplyCorrectedToggle(SystemButtonCtrl menu,Effect effect,object controller,Behaviour renderer,Toggle toggle,bool requested)
        {
            bool aoe=effect.id=="aoe";
            if(!aoe&&effect.id!="selfShadow")throw new UiCommandException("unknown_control","No reviewed toggle correction");
            var type=controller.GetType();
            string expected="Studio.SystemButtonCtrl+"+(aoe?"AmplifyOcculusionEffectInfo":"SelfShadowInfo");
            if(type.FullName!=expected)throw new UiCommandException("unsupported_layout","Unexpected native effect controller");
            var refresh=ReviewedToggleMethod(type,"UpdateInfo");
            ReviewedToggleMethod(type,"OnValueChangedEnable",typeof(bool));
            ReviewedToggleMethod(type.BaseType,"UpdateInfo");
            ReviewedToggleMethod(type.BaseType,"set_isUpdateInfo",typeof(bool));
            if(!aoe)ReviewedToggleMethod(type,"Set",typeof(bool));
            var scene=Instance().sceneInfo;
            var field=scene.GetType().GetField(effect.enabledModel,I);
            if(field==null||field.FieldType!=typeof(bool)||field.Module.ModuleVersionId!=refresh.Module.ModuleVersionId)
                throw new UiCommandException("unsupported_layout","Unexpected native effect persistence field");
            bool before=(bool)field.GetValue(scene);
            int quality=QualitySettings.GetQualityLevel();
            bool vignette=(bool)Field(scene,"enableVignette");
            var vignetteRenderer=(Behaviour)Field(menu,"vignetteAndChromaticAberration");
            if(vignetteRenderer==null)throw new UiCommandException("plugin_not_ready","Vignette renderer unavailable");
            bool vignetteEnabled=vignetteRenderer.enabled;
            float radius=aoe?Convert.ToSingle(Field(scene,"aoeRadius")):0f;
            Color tint=aoe?(Color)Field(scene,"aoeColor"):Color.clear;
            if(toggle.isOn!=before||ToggleRender(effect,renderer)!=before)
                throw new UiCommandException("unexpected_readback","Native effect state diverged before mutation");
            if(aoe&&(!Near(Convert.ToSingle(Field(renderer,"Radius")),radius)||(Color)Field(renderer,"Tint")!=tint))
                throw new UiCommandException("unexpected_readback","AOE parameters diverged before refresh");
            if(!aoe&&(quality<0||quality/2*2+1>=QualitySettings.names.Length))
                throw new UiCommandException("unsupported_state","Native shadow quality pair unavailable");
            if(before==requested)return;
            int expectedQuality=aoe?quality:quality/2*2+(requested?0:1);
            try
            {
                field.SetValue(scene,requested);
                refresh.Invoke(controller,null);
                if(toggle.isOn!=requested||(bool)field.GetValue(scene)!=requested||ToggleRender(effect,renderer)!=requested||
                    QualitySettings.GetQualityLevel()!=expectedQuality||(bool)Field(scene,"enableVignette")!=vignette||
                    vignetteRenderer.enabled!=vignetteEnabled||
                    (aoe&&(!Near(Convert.ToSingle(Field(scene,"aoeRadius")),radius)||!Near(Convert.ToSingle(Field(renderer,"Radius")),radius)||
                    (Color)Field(scene,"aoeColor")!=tint||(Color)Field(renderer,"Tint")!=tint)))
                    throw new UiCommandException("unexpected_readback","Corrected native effect readback mismatch");
            }
            catch
            {
                field.SetValue(scene,before);
                refresh.Invoke(controller,null);
                throw;
            }
        }
#endif
    }
}
