using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeConfigUiAdapter
    {
#if KK
        private string _colorToken,_colorId;
        private global::Studio.ColorPalette _colorPalette;
        private global::Studio.ConfigCtrl _colorOwner;
        private Action<Color> _colorCallback;
        private static bool IsColorAction(string action){return new[]{"colorState","paletteState","openColor","setColor","closeColor"}.Contains(action);}
        private static bool IsMob(string id)
        {
            if(id=="background")return false;
            if(id=="mob")return true;
            throw new UiCommandException("unknown_control","Use background or mob");
        }
        private static global::Studio.ColorPalette Palette(){return global::Studio.Studio.Instance.colorPalette;}
        private static object Sample(global::Studio.ColorPalette p){return Field(p,"sampleColor");}
        private static Action<Color> Callback(global::Studio.ColorPalette p){return Field(Sample(p),"actUpdateColor") as Action<Color>;}
        private static Button ButtonOf(global::Studio.ConfigCtrl c,bool mob){return (Button)Field(c,mob?"buttonMobColor":"buttonColor");}
        private static Color ModelColor(bool mob){return mob?Manager.Config.AddData.mobColor:Manager.Config.EtcData.BackColor;}
        private static Renderer[] MobRenderers()
        {
            var m=global::Studio.Map.Instance;
            var r=m==null?null:Field(m,"mobRenderers") as Renderer[];
            return r==null?new Renderer[0]:r.Where(x=>x!=null).ToArray();
        }
        private static Color[] RenderColors(bool mob)
        {
            if(!mob)
            {
                var cam=Camera.main;
                return cam==null?new Color[0]:new[]{cam.backgroundColor};
            }
            var key=global::ChaShader._Color;
            return MobRenderers().Select(r=>{
                var block=new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                var v=block.GetVector(key);return new Color(v.x,v.y,v.z,v.w);
            }).ToArray();
        }
        // Native Map.ReflectMobColor uses SetColor, whose GetVector readback may
        // differ from the input color in the active Unity color space. Calibrate
        // on an isolated block, never by copying a value from the live renderer.
        private static Color ExpectedRenderColor(bool mob,Color input)
        {
            if(!mob)return input;
            var block=new MaterialPropertyBlock();
            block.SetColor(global::ChaShader._Color,input);
            var v=block.GetVector(global::ChaShader._Color);
            return new Color(v.x,v.y,v.z,v.w);
        }
        private static float[] Rgba(Color v){return new[]{v.r,v.g,v.b,v.a};}
        private static bool Near(float a,float b){return Math.Abs(a-b)<.001f;}
        private static bool Same(Color a,Color b,bool alpha){return Near(a.r,b.r)&&Near(a.g,b.g)&&Near(a.b,b.b)&&(!alpha||Near(a.a,b.a));}
        private static object ColorState(global::Studio.ConfigCtrl c,string id)
        {
            bool mob=IsMob(id);
            var b=ButtonOf(c,mob);var model=ModelColor(mob);var colors=RenderColors(mob);var expected=ExpectedRenderColor(mob,model);
            return new{id,model=Rgba(model),swatch=Rgba(b.image.color),render=colors.Take(10).Select(Rgba).ToArray(),rendererCount=colors.Length,
                renderExpected=Rgba(expected),renderVerified=colors.Length>0&&colors.All(v=>Same(v,expected,true)),enabled=Enabled(b),alphaEditable=mob};
        }
        private static bool Matches(global::Studio.ConfigCtrl c,string id,Action<Color> cb)
        {
            return cb!=null&&cb.GetInvocationList().Length==1&&object.ReferenceEquals(cb.Target,c)&&cb.Method.Name==(IsMob(id)?"OnValueChangeMobColor":"OnValueChangeColor");
        }
        private static bool CanvasOpen(global::Studio.ColorPalette p){return p.isOpen&&((CanvasGroup)Field(p,"cgWindow")).interactable;}
        private void ForgetColor(){_colorToken=null;_colorId=null;_colorPalette=null;_colorOwner=null;_colorCallback=null;}
        private bool Owns(global::Studio.ConfigCtrl c,global::Studio.ColorPalette p)
        {
            if(_colorToken==null||!p.visible||p!=_colorPalette||c!=_colorOwner||!object.ReferenceEquals(Callback(p),_colorCallback)||!Matches(c,_colorId,_colorCallback))
            {ForgetColor();return false;}
            return true;
        }
        private object PaletteState(global::Studio.ConfigCtrl c)
        {
            var p=Palette();bool owned=Owns(c,p);
            return new{visible=p.visible,canvasOpen=p.isOpen,canvasInteractable=CanvasOpen(p),owned,id=owned?_colorId:null,token=owned?_colorToken:null,
                sample=p.visible?Rgba(((Image)Field(Sample(p),"image")).color):null};
        }
        private object OpenColor(global::Studio.ConfigCtrl c,UiCommand cmd)
        {
            var p=Palette();bool mob=IsMob(cmd.name);var b=ButtonOf(c,mob);
            Demand(!p.visible&&!p.isOpen&&(bool)Field(p,"_outsideVisible")&&Enabled(b));
            ForgetColor();b.onClick.Invoke();
            var cb=Callback(p);
            if(!p.visible||!Matches(c,cmd.name,cb))throw new UiCommandException("unexpected_readback","Native Config palette owner mismatch");
            if(!CanvasOpen(p)){p.visible=false;throw new UiCommandException("unexpected_readback","Native Config palette canvas not open");}
            _colorOwner=c;_colorPalette=p;_colorCallback=cb;_colorId=cmd.name;_colorToken=Guid.NewGuid().ToString("N");
            return PaletteState(c);
        }
        private object ChangeColor(global::Studio.ConfigCtrl c,UiCommand cmd)
        {
            var p=Palette();if(!Owns(c,p)||cmd.itemKey!=_colorToken)throw new UiCommandException("selection_mismatch","Use exact current native Config palette token");
            if(cmd.action=="closeColor")
            {
                p.visible=false;if(p.visible||p.isOpen||Callback(p)!=null)throw new UiCommandException("unexpected_readback","Native Config palette not closed");
                ForgetColor();return PaletteState(c);
            }
            if(cmd.name!=_colorId)throw new UiCommandException("selection_mismatch","Palette belongs to another Config color control");
            bool mob=IsMob(cmd.name);
            Demand(CanvasOpen(p)&&Enabled(ButtonOf(c,mob)));
            if(cmd.vector==null||cmd.vector.Length!=(mob?4:3)||cmd.vector.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||x<0f||x>1f))
                throw new UiCommandException("invalid_value","Use finite RGB or RGBA channels within [0,1] as specified by native alpha support");
            // Without an actual renderer, a write cannot establish runtime parity.
            if(RenderColors(mob).Length==0)throw new UiCommandException("unsupported_layout","No native renderer available for color readback");
            var old=ModelColor(mob);var v=new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],mob?cmd.vector[3]:old.a);
            var sample=Sample(p);
            var m=sample.GetType().GetMethod("UpdatePresetsColor",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(Color)},null);
            if(m==null)throw new UiCommandException("unsupported_layout","Native color update missing");
            m.Invoke(sample,new object[]{v});
            var colors=RenderColors(mob);var expected=ExpectedRenderColor(mob,v);
            if(!Owns(c,p)||!Same(ModelColor(mob),v,true)||!Same(ButtonOf(c,mob).image.color,v,true)||!Same(((Image)Field(sample,"image")).color,v,mob)||
                colors.Length==0||colors.Any(r=>!Same(r,expected,true)))
                throw new UiCommandException("unexpected_readback","Native Config palette UI/model/render mismatch: requested="+v+" model="+ModelColor(mob)+" swatch="+ButtonOf(c,mob).image.color+" sample="+((Image)Field(sample,"image")).color+" expectedRender="+expected+" firstRender="+(colors.Length==0?"none":colors[0].ToString()));
            return ColorState(c,cmd.name);
        }
        private object ExecuteColor(global::Studio.ConfigCtrl c,UiCommand cmd)
        {
            if(cmd.action=="colorState")return ColorState(c,cmd.name);
            if(cmd.action=="paletteState")return PaletteState(c);
            Demand(!Loaded("StudioCheck")&&!Loaded("StudioExit")&&!Loaded("StudioNotification")&&!Loaded("StudioSceneLoad")&&
                !KKAPI.Studio.SaveLoad.StudioSaveLoadApi.LoadInProgress&&!KKAPI.Studio.SaveLoad.StudioSaveLoadApi.ImportInProgress);
            if(cmd.action=="openColor")return OpenColor(c,cmd);
            return ChangeColor(c,cmd);
        }
#endif
    }
}
