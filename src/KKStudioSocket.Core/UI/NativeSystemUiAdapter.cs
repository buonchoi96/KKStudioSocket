using System;
using System.Linq;
using System.Reflection;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;
using Studio;

namespace KKStudioSocket.UI
{
    // Explicitly mapped native System panels and effects.
    internal sealed partial class NativeSystemUiAdapter : IUiAdapter
    {
        public string Id {get{return "nativeSystem";}}
#if KK
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private static object Field(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var f=t.GetField(name,I);
                if(f!=null)return f.GetValue(o);
            }
            throw new UiCommandException("unsupported_layout","Missing native field "+name);
        }
        private static object Call(object o,string name,params object[] args)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var m=t.GetMethod(name,I,null,args.Select(a=>a.GetType()).ToArray(),null);
                if(m!=null)return m.Invoke(o,args);
            }
            throw new UiCommandException("unsupported_layout","Missing native callback "+name);
        }
        private static bool Loaded(string scene){return SceneManager.GetSceneByName(scene).isLoaded;}
        private static bool Busy(){return Loaded("StudioCheck")||Loaded("StudioNotification")||Loaded("StudioSceneLoad")||Loaded("StudioExit")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress;}
        private static global::Studio.Studio Instance()
        {
            var s=global::Studio.Studio.Instance;
            if(s==null||s.sceneInfo==null)throw new UiCommandException("plugin_not_ready","Studio not ready");
            return s;
        }
        private static SystemButtonCtrl Menu()
        {
            var ms=Resources.FindObjectsOfTypeAll<SystemButtonCtrl>().Where(m=>m!=null&&m.gameObject.activeInHierarchy).ToArray();
            if(ms.Length!=1)throw new UiCommandException("window_closed","Open native System tab first");
            return ms[0];
        }
        private static Array Panels(SystemButtonCtrl m)
        {
            var a=Field(m,"commonInfo") as Array;
            if(a==null||a.Length==0)throw new UiCommandException("unsupported_layout","System panels missing");
            return a;
        }
        private static CanvasGroup Group(object panel){return (CanvasGroup)Field(panel,"group");}
        private static Button ButtonOf(object panel){return (Button)Field(panel,"button");}
        private static bool Enabled(Selectable s){return s!=null&&s.gameObject.activeInHierarchy&&s.IsInteractable();}
        private static int Selected(SystemButtonCtrl m){return (int)Field(m,"select");}
        private static int EffectPanel(SystemButtonCtrl m,object effect)
        {
            var button=ButtonOf(effect);var a=Panels(m);
            var indexes=Enumerable.Range(0,a.Length).Where(i=>button.transform.IsChildOf(Group(a.GetValue(i)).transform)).ToArray();
            if(indexes.Length!=1)throw new UiCommandException("unsupported_layout","Cannot identify native effect parent panel");
            return indexes[0];
        }
        private static object PanelState(SystemButtonCtrl m)
        {
            var a=Panels(m);int selected=Selected(m);
            int effects=EffectPanel(m,Field(m,"bloomInfo"));
            return new{selected,effectsPanel=effects,panels=Enumerable.Range(0,a.Length).Select(i=>{
                var p=a.GetValue(i);var g=Group(p);var b=ButtonOf(p);
                return new{row=i,name=b.gameObject.name,selected=i==selected,visible=g.gameObject.activeInHierarchy&&g.alpha>0f,
                    interactable=g.interactable,buttonEnabled=Enabled(b),group=g.gameObject.name};
            }).ToArray()};
        }
        private sealed class Effect
        {
            public string id,controller,component,enabledModel;
            public Scalar[] scalars;
            public Effect(string id,string controller,string component,string enabledModel,params Scalar[] scalars)
            {this.id=id;this.controller=controller;this.component=component;this.enabledModel=enabledModel;this.scalars=scalars;}
        }
        private sealed class Scalar
        {
            public string id,field,model,render;
            public float inputMin,inputMax;
            public Scalar(string id,string field,string model,string render,float inputMin,float inputMax){this.id=id;this.field=field;this.model=model;this.render=render;this.inputMin=inputMin;this.inputMax=inputMax;}
        }
        private static readonly Effect[] Effects={
            new Effect("bloom","bloomInfo","bloomAndFlares","enableBloom",
                new Scalar("intensity","icIntensity","bloomIntensity","bloomIntensity",0f,5f),
                new Scalar("threshold","icThreshold","bloomThreshold","bloomThreshold",0.5f,1f),
                new Scalar("blur","icBlur","bloomBlur","sepBlurSpread",0.1f,10f)),
            new Effect("dof","dofInfo","depthOfField","enableDepth",
                new Scalar("focalSize","icFocalSize","depthFocalSize","focalSize",0f,2f),
                new Scalar("aperture","icAperture","depthAperture","aperture",0f,1f)),
            new Effect("fog","fogInfo","globalFog","enableFog",
                new Scalar("height","icHeight","fogHeight","height",0f,50f),
                new Scalar("startDistance","icStartDistance","fogStartDistance","startDistance",0f,50f)),
            new Effect("vignette","vignetteInfo","vignetteAndChromaticAberration","enableVignette"),
            new Effect("ace","amplifyColorEffectInfo","amplifyColorEffect",null,
                new Scalar("blend","icBlend","aceBlend","BlendAmount",0f,1f)),
            new Effect("aoe","amplifyOcculusionEffectInfo","amplifyOcclusionEffect","enableAOE",
                new Scalar("radius","icRadius","aoeRadius","Radius",0f,1f)),
            new Effect("sun","sunShaftsInfo","_sunShafts","enableSunShafts"),
            new Effect("etc","etcInfo",null,null,
                new Scalar("ambientShadow","icAmbientShadow","ambientShadowG","_ambientshadowG",0f,1f),
                new Scalar("lineColor","icLineColor","lineColorG","_LineColorG",0f,1f),
                new Scalar("lineWidth","icLineWidth","lineWidthG","_linewidthG",0f,1f)),
            new Effect("selfShadow","selfShadowInfo",null,"enableShadow")
        };

        private static Effect FindEffect(string id)
        {
            var e=Effects.FirstOrDefault(x=>x.id==id);
            if(e==null)throw new UiCommandException("unknown_effect","Use a discovered effect name");
            return e;
        }
        private static bool Expanded(object o){return ((GameObject)Field(o,"obj")).activeSelf;}
        private static object ScalarState(object c,Behaviour r,Scalar s)
        {
            var combo=Field(c,s.field);var slider=(Slider)Field(combo,"slider");
            var input=(InputField)Field(combo,"input");var reset=(Button)Field(combo,"buttonDefault");
            return new{id=s.id,value=slider.value,text=input.text,min=Math.Max(slider.minValue,s.inputMin),max=Math.Min(slider.maxValue,s.inputMax),sliderMin=slider.minValue,sliderMax=slider.maxValue,
                model=Convert.ToSingle(Field(Instance().sceneInfo,s.model)),render=ReadScalar(r,s),defaultValue=ConfiguredDefault(s),
                sliderEnabled=Enabled(slider),inputEnabled=Enabled(input),resetEnabled=Enabled(reset),wholeNumbers=slider.wholeNumbers};
        }
        private static object EffectState(SystemButtonCtrl m,Effect e)
        {
            var c=Field(m,e.controller);var r=e.component==null?null:(Behaviour)Field(m,e.component);
            if(e.component!=null&&r==null)throw new UiCommandException("plugin_not_ready","Native effect component unavailable");
            var toggle=e.enabledModel==null?null:(Toggle)Field(c,"toggleEnable");
            return new{id=e.id,panel=EffectPanel(m,c),expanded=Expanded(c),expandEnabled=Enabled(ButtonOf(c)),
                visible=((GameObject)Field(c,"obj")).activeInHierarchy,
                toggle=toggle==null?null:new{value=toggle.isOn,model=(bool)Field(Instance().sceneInfo,e.enabledModel),render=ToggleRender(e,r),enabled=Enabled(toggle)},
                scalars=e.scalars.Select(s=>ScalarState(c,r,s)).ToArray()};
        }
        private static void Demand(bool ok){if(!ok)throw new UiCommandException("control_disabled","Native control not interactable");}
        private static bool Near(float a,float b){return Math.Abs(a-b)<0.001f;}
        private static float Number(UiCommand cmd,Slider slider,Scalar sc)
        {
            if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||
                cmd.number.Value<Math.Max(slider.minValue,sc.inputMin)||cmd.number.Value>Math.Min(slider.maxValue,sc.inputMax)||
                (slider.wholeNumbers&&Math.Floor(cmd.number.Value)!=cmd.number.Value))
                throw new UiCommandException("invalid_value","Number must be within native slider and input callback range");
            return (float)cmd.number.Value;
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=global::Studio.Studio.Instance!=null,actions=new[]{"panels","setPanel","effects","effectState","setExpanded","setToggle","setSlider","setInput","reset","colorState","paletteState","openColor","setColor","closeColor","dropdown","setDropdown","casterState","setCaster","diagnosticToggles"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            Instance();
            var m=Menu();
            if(cmd.action=="panels")return PanelState(m);
            if(cmd.action=="effects")return Effects.Select(e=>EffectState(m,e)).ToArray();
            if(cmd.action=="effectState")return EffectState(m,FindEffect(cmd.name));
            if(IsExtraAction(cmd.action))return ExecuteExtra(m,cmd);
            Demand(!Busy());
            Demand(!Instance().colorPalette.visible);
            if(cmd.action=="setPanel")
            {
                var panels=Panels(m);int selected=Selected(m);
                if(cmd.row!=selected)throw new UiCommandException("selection_mismatch","Use currently selected panel row");
                if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<-1||cmd.number.Value>=panels.Length)
                    throw new UiCommandException("invalid_value","Use discovered panel row or -1");
                int target=(int)cmd.number.Value;
                if(target!=selected)
                {
                    int click=target==-1?selected:target;
                    Demand(click>=0&&Enabled(ButtonOf(panels.GetValue(click))));
                    Call(m,"OnClickSelect",click);
                }
                if(Selected(m)!=target)throw new UiCommandException("unexpected_readback","Native panel selection mismatch");
                return PanelState(m);
            }
            var e0=FindEffect(cmd.name);var c=Field(m,e0.controller);
            var r=e0.component==null?null:(Behaviour)Field(m,e0.component);
            Demand(Selected(m)==EffectPanel(m,c)&&Group(Panels(m).GetValue(Selected(m))).interactable);
            if(cmd.action=="setExpanded")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit expanded boolean required");
                Demand(Enabled(ButtonOf(c)));
                if(Expanded(c)!=cmd.value.Value)ButtonOf(c).onClick.Invoke();
                if(Expanded(c)!=cmd.value.Value)throw new UiCommandException("unexpected_readback","Native expansion mismatch");
                return EffectState(m,e0);
            }
            Demand(Expanded(c)&&((GameObject)Field(c,"obj")).activeInHierarchy);
            if(cmd.action=="setToggle")
            {
                if(e0.enabledModel==null)throw new UiCommandException("unknown_control","Toggle not mapped for this effect");
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit toggle boolean required");
                var t=(Toggle)Field(c,"toggleEnable");Demand(Enabled(t));
                if(e0.id=="aoe"||e0.id=="selfShadow")ApplyCorrectedToggle(m,e0,c,r,t,cmd.value.Value);
                else t.isOn=cmd.value.Value;
                if(t.isOn!=cmd.value.Value||(bool)Field(Instance().sceneInfo,e0.enabledModel)!=cmd.value.Value||ToggleRender(e0,r)!=cmd.value.Value)
                    throw new UiCommandException("unexpected_readback","Native toggle model/render mismatch");
                return EffectState(m,e0);
            }
            var sc=e0.scalars.FirstOrDefault(s=>s.id==cmd.option);
            if(sc==null)throw new UiCommandException("unknown_control","Use discovered scalar option");
            var combo=Field(c,sc.field);var slider=(Slider)Field(combo,"slider");var input=(InputField)Field(combo,"input");
            if(cmd.action=="setSlider"||cmd.action=="setInput")
            {
                var v=Number(cmd,slider,sc);
                if(cmd.action=="setSlider"){Demand(Enabled(slider));slider.value=v;}
                else{Demand(Enabled(input));input.text=v.ToString("R",CultureInfo.CurrentCulture);if(e0.id=="ace"||e0.id=="aoe")input.onEndEdit.Invoke(input.text);}
                if(!Near(Convert.ToSingle(Field(Instance().sceneInfo,sc.model)),v)||!Near(ReadScalar(r,sc),v)||!Near(slider.value,v))
                    throw new UiCommandException("unexpected_readback",string.Format(CultureInfo.InvariantCulture,"{0}.{1}: requested {2}, model {3}, render {4}, slider {5}, slider bounds [{6},{7}]",e0.id,sc.id,v,Field(Instance().sceneInfo,sc.model),ReadScalar(r,sc),slider.value,slider.minValue,slider.maxValue));
            }
            else if(cmd.action=="reset")
            {
                var b=(Button)Field(combo,"buttonDefault");Demand(Enabled(b));var configured=ConfiguredDefault(sc);b.onClick.Invoke();
                var v=Convert.ToSingle(Field(Instance().sceneInfo,sc.model));
                if(!Near(slider.value,v)||!Near(ReadScalar(r,sc),v)||(configured.HasValue&&!Near(configured.Value,v)))
                    throw new UiCommandException("unexpected_readback","Native reset model/render mismatch");
            }
            else throw new UiCommandException("unknown_action","Unknown native System action");
            return EffectState(m,e0);
#else
            throw new UiCommandException("unsupported_game","Native System adapter is verified for KK only");
#endif
        }
    }
}
