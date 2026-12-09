using System;
using System.Linq;
using System.Reflection;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Global character light in the native System Light panel, not selected OCI lights.
    internal sealed class NativeCameraLightUiAdapter : IUiAdapter
    {
        public string Id {get{return "nativeCameraLight";}}
#if KK
        private static object Field(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var f=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
                if(f!=null)return f.GetValue(o);
            }
            throw new UiCommandException("unsupported_layout","Missing native CameraLight field "+name);
        }
        private static object Call(object o,string name,params object[] args)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var m=t.GetMethod(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly,null,args.Select(a=>a.GetType()).ToArray(),null);
                if(m!=null)return m.Invoke(o,args);
            }
            throw new UiCommandException("unsupported_layout","Missing native palette method "+name);
        }
        private static object Calc()
        {
            var m=Resources.FindObjectsOfTypeAll<global::Studio.CameraLightCtrl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy).ToArray();
            if(m.Length!=1)throw new UiCommandException("window_closed","Open native System Light panel first");
            return Field(m[0],"lightChara");
        }
        private static object Model(){return Field(global::Studio.Studio.Instance.sceneInfo,"charaLight");}
        private static bool Enabled(Selectable b){return b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable();}
        private static bool Loaded(string name){return SceneManager.GetSceneByName(name).isLoaded;}
        private static bool Busy(){return Loaded("StudioCheck")||Loaded("StudioExit")||Loaded("StudioNotification")||Loaded("StudioSceneLoad")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress;}
        private static void Demand(bool ok){if(!ok)throw new UiCommandException("control_disabled","Native CameraLight control not interactable");}
        private static bool Near(float a,float b){return Math.Abs(a-b)<.001f;}
        private static Light LightOf(object c){return (Light)Field(c,"light");}
        private static float[] Rot(){var a=(float[])Field(Model(),"rot");if(a.Length!=2)throw new UiCommandException("unsupported_layout","Native character light rotation length");return a;}
        private static Quaternion Rotation(object c){return ((Transform)Field(c,"transRoot")).localRotation;}
        private static bool RotationMatches(object c){var a=Rot();return Quaternion.Angle(Rotation(c),Quaternion.Euler(a[0],a[1],0f))<.1f;}
        private static float[] Rgba(Color c){return new[]{c.r,c.g,c.b,c.a};}
        private static bool SameRgb(Color a,Color b){return Near(a.r,b.r)&&Near(a.g,b.g)&&Near(a.b,b.b);}
        private static Color ModelColor(){return (Color)Field(Model(),"color");}
        private static bool ModelShadow(){return (bool)Field(Model(),"shadow");}
        private static float ModelIntensity(){return (float)Field(Model(),"intensity");}
        private static Button ColorButton(object c){return (Button)Field(c,"buttonColor");}
        private sealed class Control
        {
            public string id;public int axis;public Slider slider;public InputField input;public Button reset;
            public float Min{get{return Math.Max(slider.minValue,axis<0?.1f:0f);}}
            public float Max{get{return Math.Min(slider.maxValue,axis<0?2f:359f);}}
            public float Value{get{return axis<0?ModelIntensity():Rot()[axis];}}
        }
        private static Control[] Controls(object c)
        {
            var s=(Slider[])Field(c,"sliderAxis");var i=(InputField[])Field(c,"inputAxis");var b=(Button[])Field(c,"buttonAxis");
            if(s.Length!=2||i.Length!=2||b.Length!=2)throw new UiCommandException("unsupported_layout","Native character light axis layout mismatch");
            return new[]{new Control{id="intensity",axis=-1,slider=(Slider)Field(c,"sliderIntensity"),input=(InputField)Field(c,"inputIntensity"),reset=(Button)Field(c,"buttonIntensity")},
                new Control{id="x",axis=0,slider=s[0],input=i[0],reset=b[0]},
                new Control{id="y",axis=1,slider=s[1],input=i[1],reset=b[1]}};
        }
        private static object ControlState(Control c)
        {
            return new{id=c.id,value=c.slider.value,model=c.Value,text=c.input.text,min=c.Min,max=c.Max,sliderMin=c.slider.minValue,sliderMax=c.slider.maxValue,
                wholeNumbers=c.slider.wholeNumbers,sliderEnabled=Enabled(c.slider),inputEnabled=Enabled(c.input),resetEnabled=Enabled(c.reset)};
        }
        private static object State(object c)
        {
            var l=LightOf(c);var q=Rotation(c);var t=(Toggle)Field(c,"toggleShadow");
            return new{controls=Controls(c).Select(ControlState).ToArray(),color=Rgba(ModelColor()),renderColor=Rgba(l.color),swatch=Rgba(ColorButton(c).image.color),colorEnabled=Enabled(ColorButton(c)),
                shadow=ModelShadow(),shadowToggle=t.isOn,shadowEnabled=Enabled(t),renderShadow=l.shadows.ToString(),
                renderIntensity=l.intensity,rotation=Rot().ToArray(),quaternion=new[]{q.x,q.y,q.z,q.w},rotationMatches=RotationMatches(c),lightEnabled=l.enabled};
        }
        private static void VerifyScalar(object c,Control s,float v)
        {
            if(!Near(s.Value,v)||!Near(s.slider.value,v)||(s.axis<0?!Near(LightOf(c).intensity,v):!RotationMatches(c)))
                throw new UiCommandException("unexpected_readback","Native character light UI/model/render mismatch");
        }
        private static object SetScalar(object c,UiCommand cmd)
        {
            var s=Controls(c).FirstOrDefault(x=>x.id==cmd.name);
            if(s==null)throw new UiCommandException("unknown_control","Use discovered character light control");
            float v;
            if(cmd.action=="reset"){Demand(Enabled(s.reset));v=s.axis<0?1f:0f;s.reset.onClick.Invoke();}
            else
            {
                if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||cmd.number.Value<s.Min||cmd.number.Value>s.Max||
                    (s.slider.wholeNumbers&&cmd.number.Value!=Math.Floor(cmd.number.Value)))
                    throw new UiCommandException("invalid_value","Use finite number within native light bounds");
                v=(float)cmd.number.Value;
                if(cmd.action=="setSlider"){Demand(Enabled(s.slider));s.slider.value=v;}
                else{Demand(Enabled(s.input));s.input.text=v.ToString("R",CultureInfo.CurrentCulture);s.input.onEndEdit.Invoke(s.input.text);}
            }
            VerifyScalar(c,s,v);return State(c);
        }

        private string _token;
        private global::Studio.ColorPalette _palette;
        private Action<Color> _callback;
        private object _owner;
        private static global::Studio.ColorPalette Palette(){return global::Studio.Studio.Instance.colorPalette;}
        private static object Sample(global::Studio.ColorPalette p){return Field(p,"sampleColor");}
        private static Action<Color> Callback(global::Studio.ColorPalette p){return Field(Sample(p),"actUpdateColor") as Action<Color>;}
        private static bool Matches(object c,Action<Color> cb){return cb!=null&&cb.GetInvocationList().Length==1&&object.ReferenceEquals(cb.Target,c)&&cb.Method.Name=="OnValueChangeColor";}
        private void Clear(){_token=null;_palette=null;_callback=null;_owner=null;}
        private bool Owned(object c,global::Studio.ColorPalette p)
        {
            if(_token==null||!p.visible||p!=_palette||!object.ReferenceEquals(c,_owner)||!object.ReferenceEquals(Callback(p),_callback)||!Matches(c,_callback)){Clear();return false;}
            return true;
        }
        private static bool OpenCanvas(global::Studio.ColorPalette p){return p.isOpen&&((CanvasGroup)Field(p,"cgWindow")).interactable;}
        private object PaletteState(object c)
        {
            var p=Palette();var owned=Owned(c,p);
            return new{visible=p.visible,canvasOpen=p.isOpen,canvasInteractable=OpenCanvas(p),owned,token=owned?_token:null,sample=p.visible?Rgba(((Image)Field(Sample(p),"image")).color):null};
        }
        private object OpenColor(object c)
        {
            var p=Palette();Demand(!p.visible&&!p.isOpen&&(bool)Field(p,"_outsideVisible")&&Enabled(ColorButton(c)));
            Clear();ColorButton(c).onClick.Invoke();
            var cb=Callback(p);
            if(!p.visible||!Matches(c,cb))throw new UiCommandException("unexpected_readback","Native character light palette owner mismatch");
            if(!OpenCanvas(p)){p.visible=false;throw new UiCommandException("unexpected_readback","Native palette canvas not open");}
            _owner=c;_palette=p;_callback=cb;_token=Guid.NewGuid().ToString("N");
            return PaletteState(c);
        }
        private object UpdateColor(object c,UiCommand cmd)
        {
            var p=Palette();
            if(!Owned(c,p)||cmd.itemKey!=_token)throw new UiCommandException("selection_mismatch","Use exact current character light palette token");
            if(cmd.action=="closeColor")
            {
                p.visible=false;if(p.visible||p.isOpen||Callback(p)!=null)throw new UiCommandException("unexpected_readback","Native palette not closed");
                Clear();return PaletteState(c);
            }
            Demand(OpenCanvas(p)&&Enabled(ColorButton(c)));
            if(cmd.vector==null||cmd.vector.Length!=3||cmd.vector.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||x<0f||x>1f))
                throw new UiCommandException("invalid_value","Use exactly three finite RGB channels in [0,1]");
            var old=ModelColor();var v=new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],old.a);
            Call(Sample(p),"UpdatePresetsColor",v);
            if(!Owned(c,p)||!SameRgb(ModelColor(),v)||!SameRgb(LightOf(c).color,v)||!SameRgb(ColorButton(c).image.color,v)||!SameRgb(((Image)Field(Sample(p),"image")).color,v)||!Near(ModelColor().a,old.a))
                throw new UiCommandException("unexpected_readback","Native character light color UI/model/render mismatch");
            return State(c);
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=global::Studio.Studio.Instance!=null,actions=new[]{"state","setSlider","setInput","reset","setShadow","paletteState","openColor","setColor","closeColor"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            var c=Calc();
            if(cmd.action=="state")return State(c);
            if(cmd.action=="paletteState")return PaletteState(c);
            Demand(!Busy());
            if(cmd.action=="openColor")return OpenColor(c);
            if(cmd.action=="setColor"||cmd.action=="closeColor")return UpdateColor(c,cmd);
            Demand(!Palette().visible);
            if(cmd.action=="setSlider"||cmd.action=="setInput"||cmd.action=="reset")return SetScalar(c,cmd);
            if(cmd.action=="setShadow")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit shadow boolean required");
                var t=(Toggle)Field(c,"toggleShadow");Demand(Enabled(t));t.isOn=cmd.value.Value;
                if(t.isOn!=cmd.value.Value||ModelShadow()!=cmd.value.Value||LightOf(c).shadows!=(cmd.value.Value?LightShadows.Soft:LightShadows.None))
                    throw new UiCommandException("unexpected_readback","Native character light shadow mismatch");
                return State(c);
            }
            throw new UiCommandException("unknown_action","Unknown native CameraLight action");
#else
            throw new UiCommandException("unsupported_game","Native CameraLight adapter is verified for KK only");
#endif
        }
    }
}
