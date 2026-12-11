using System;
using System.Linq;
using System.Reflection;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;
using Studio;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeSystemUiAdapter
    {
#if KK
        private static int ShaderKey(string name)
        {
            var p=typeof(ChaShader).GetProperty(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            if(p==null)throw new UiCommandException("unsupported_layout","Missing native shader property "+name);
            return (int)p.GetValue(null,null);
        }
        private static float? ConfiguredDefault(Scalar s)
        {
            string field=s.model=="ambientShadowG"?"shadowDepth":s.model=="lineColorG"?"lineDepth":s.model=="lineWidthG"?"lineWidth":null;
            return field==null?(float?)null:Convert.ToSingle(Field(Manager.Config.EtcData,field));
        }
        private static float ReadScalar(Behaviour r,Scalar s)
        {
            if(r!=null)return Convert.ToSingle(Field(r,s.render));
            var key=ShaderKey(s.render);
            return s.id=="lineWidth"?Shader.GetGlobalFloat(key):1f-Shader.GetGlobalColor(key).a;
        }
        private sealed class ColorControl
        {
            public string effect,id,button,model,render,callback;
            public ColorControl(string effect,string id,string button,string model,string render,string callback)
            {this.effect=effect;this.id=id;this.button=button;this.model=model;this.render=render;this.callback=callback;}
        }
        private static readonly ColorControl[] Colors={
            new ColorControl("aoe","tint","buttonColor","aoeColor","Tint","<OnClickColor>m__0"),
            new ColorControl("fog","color","buttonColor","fogColor","fogColor","SetColor"),
            new ColorControl("sun","thresholdColor","buttonThresholdColor","sunThresholdColor","sunThreshold","<OnClickThresholdColor>m__0"),
            new ColorControl("sun","shaftsColor","buttonShaftsColor","sunColor","sunColor","SetShaftsColor"),
            new ColorControl("etc","ambientColor","buttonAmbientShadow","ambientShadow","_ambientshadowG","<OnClickAmbientShadow>m__2")
        };
        private string _paletteToken;
        private ColorPalette _paletteInstance;
        private Action<Color> _paletteCallback;
        private ColorControl _paletteControl;
        private static ColorControl FindColor(UiCommand cmd)
        {
            var c=Colors.FirstOrDefault(x=>x.effect==cmd.name&&x.id==cmd.option);
            if(c==null)throw new UiCommandException("unknown_control","Use mapped native color effect and option");
            return c;
        }
        private static object Controller(SystemButtonCtrl m,string id){return Field(m,FindEffect(id).controller);}
        private static Button ColorButton(SystemButtonCtrl m,ColorControl c){return (Button)Field(Controller(m,c.effect),c.button);}
        private static Color ModelColor(ColorControl c){return (Color)Field(Instance().sceneInfo,c.model);}
        private static Color RenderColor(SystemButtonCtrl m,ColorControl c)
        {
            if(c.effect=="fog")return RenderSettings.fogColor;
            if(c.effect=="etc")return Shader.GetGlobalColor(ShaderKey(c.render));
            return (Color)Field(Field(m,FindEffect(c.effect).component),c.render);
        }
        private static float[] Rgba(Color c){return new[]{c.r,c.g,c.b,c.a};}
        private static bool SameRgb(Color a,Color b){return Near(a.r,b.r)&&Near(a.g,b.g)&&Near(a.b,b.b);}
        private static object ColorState(SystemButtonCtrl m,ColorControl c)
        {
            var b=ColorButton(m,c);
            return new{effect=c.effect,id=c.id,model=Rgba(ModelColor(c)),render=Rgba(RenderColor(m,c)),swatch=Rgba(b.image.color),enabled=Enabled(b),alphaEditable=false};
        }
        private static object Sample(ColorPalette p){return Field(p,"sampleColor");}
        private static Action<Color> Callback(ColorPalette p){return Field(Sample(p),"actUpdateColor") as Action<Color>;}
        private static bool Matches(SystemButtonCtrl m,ColorControl c,Action<Color> callback)
        {
            return callback!=null&&callback.GetInvocationList().Length==1&&
                object.ReferenceEquals(callback.Target,Controller(m,c.effect))&&callback.Method.Name==c.callback;
        }
        private void ForgetPalette(){_paletteToken=null;_paletteInstance=null;_paletteCallback=null;_paletteControl=null;}
        private bool OwnedPalette(SystemButtonCtrl m,ColorPalette p)
        {
            if(_paletteToken==null||!p.visible||p!=_paletteInstance||!object.ReferenceEquals(Callback(p),_paletteCallback)||
                !Matches(m,_paletteControl,_paletteCallback)){ForgetPalette();return false;}
            return true;
        }
        private object PaletteState(SystemButtonCtrl m)
        {
            var p=Instance().colorPalette;bool owned=OwnedPalette(m,p);
            var cg=(CanvasGroup)Field(p,"cgWindow");
            return new{visible=p.visible,canvasOpen=p.isOpen,canvasAlpha=cg.alpha,canvasInteractable=cg.interactable,outsideVisible=(bool)Field(p,"_outsideVisible"),closeEnabled=Enabled((Button)Field(p,"btnClose")),owned,token=owned?_paletteToken:null,effect=owned?_paletteControl.effect:null,
                option=owned?_paletteControl.id:null,callback=owned?_paletteCallback.Method.Name:null,
                sample=p.visible?Rgba(((Image)Field(Sample(p),"image")).color):null};
        }
        private static void DemandEffect(SystemButtonCtrl m,string id)
        {
            var c=Controller(m,id);
            int panel=EffectPanel(m,c);
            Demand(Selected(m)==panel&&Group(Panels(m).GetValue(panel)).interactable&&Expanded(c)&&((GameObject)Field(c,"obj")).activeInHierarchy);
        }
        private object OpenColor(SystemButtonCtrl m,UiCommand cmd)
        {
            var c=FindColor(cmd);var p=Instance().colorPalette;
            DemandEffect(m,c.effect);Demand(!p.visible&&!p.isOpen&&(bool)Field(p,"_outsideVisible")&&Enabled(ColorButton(m,c)));
            ForgetPalette();
            ColorButton(m,c).onClick.Invoke();
            var cb=Callback(p);
            if(!p.visible||!Matches(m,c,cb))throw new UiCommandException("unexpected_readback","Native palette callback target does not match mapped color control");
            if(!p.isOpen||!((CanvasGroup)Field(p,"cgWindow")).interactable){p.visible=false;throw new UiCommandException("unexpected_readback","Native palette canvas did not open");}
            _paletteInstance=p;_paletteCallback=cb;_paletteControl=c;_paletteToken=Guid.NewGuid().ToString("N");
            return PaletteState(m);
        }
        private object UpdateColor(SystemButtonCtrl m,UiCommand cmd)
        {
            var p=Instance().colorPalette;
            if(!OwnedPalette(m,p)||cmd.itemKey!=_paletteToken)
                throw new UiCommandException("selection_mismatch","Use exact current native color palette token");
            if(cmd.action=="closeColor")
            {
                // The native color-button close branch uses the reactive property. Avoid localized title matching.
                p.visible=false;
                if(p.visible||p.isOpen||Callback(p)!=null)throw new UiCommandException("unexpected_readback","Native palette did not close and clear callback");
                ForgetPalette();return PaletteState(m);
            }
            var c=FindColor(cmd);
            if(c!=_paletteControl)throw new UiCommandException("selection_mismatch","Native color palette belongs to another effect/control");
            DemandEffect(m,c.effect);
            if(cmd.vector==null||cmd.vector.Length!=3||cmd.vector.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||x<0f||x>1f))
                throw new UiCommandException("invalid_value","Use exactly three finite RGB channels in [0,1]; alpha is disabled");
            var old=ModelColor(c);var v=new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],old.a);
            // The native preset update synchronizes both picker controls and invokes the exact stored callback.
            Call(Sample(p),"UpdatePresetsColor",v);
            if(!OwnedPalette(m,p)||!SameRgb(ModelColor(c),v)||!SameRgb(RenderColor(m,c),v)||
                !SameRgb(ColorButton(m,c).image.color,v)||!SameRgb(((Image)Field(Sample(p),"image")).color,v)||
                !Near(ModelColor(c).a,old.a))
                throw new UiCommandException("unexpected_readback","Native palette UI/model/render readback mismatch");
            return ColorState(m,c);
        }

        private static Dropdown DropdownFor(SystemButtonCtrl m,string effect)
        {
            if(effect=="ace")return (Dropdown)Field(Controller(m,"ace"),"dropdownLut");
            if(effect=="etc")return (Dropdown)Field(Controller(m,"etc"),"dropdownRamp");
            throw new UiCommandException("unknown_control","Dropdown is ace LUT or etc Ramp");
        }
        private static int[] DropdownIds(SystemButtonCtrl m,string effect,Dropdown d)
        {
            if(effect=="etc")
            {
                var ids=((IEnumerable)Field(Controller(m,"etc"),"lstID")).Cast<int>().ToArray();
                if(ids.Length!=d.options.Count)throw new UiCommandException("unsupported_layout","Native Ramp list/option mismatch");
                return ids;
            }
            // Native ACE callback passes the dropdown row directly to SetACE.
            var keys=global::Studio.Info.Instance.dicFilterLoadInfo.Keys.ToArray();
            if(keys.Length!=d.options.Count||!Enumerable.Range(0,d.options.Count).SequenceEqual(keys))
                throw new UiCommandException("unsupported_layout","Native ACE filter keys do not match dropdown order");
            return keys;
        }
        private static Texture DropdownTexture(SystemButtonCtrl m,string effect)
        {
            if(effect=="etc")return Shader.GetGlobalTexture(ShaderKey("_RampG"));
            return Field(Field(m,"amplifyColorEffect"),"LutTexture") as Texture;
        }
        private static object DropdownState(SystemButtonCtrl m,UiCommand cmd)
        {
            var d=DropdownFor(m,cmd.name);var ids=DropdownIds(m,cmd.name,d);
            var tex=DropdownTexture(m,cmd.name);
            int model=(int)Field(Instance().sceneInfo,cmd.name=="ace"?"aceNo":"rampG");
            return new{effect=cmd.name,row=d.value,model,enabled=Enabled(d),total=ids.Length,
                texture=tex==null?null:new{name=tex.name,instanceId=tex.GetInstanceID(),width=tex.width,height=tex.height},
                items=Enumerable.Range(0,ids.Length).Skip(cmd.offset).Take(cmd.limit).Select(i=>new{row=i,id=ids[i],name=d.options[i].text}).ToArray()};
        }
        private static object SetDropdown(SystemButtonCtrl m,UiCommand cmd)
        {
            var d=DropdownFor(m,cmd.name);var ids=DropdownIds(m,cmd.name,d);
            DemandEffect(m,cmd.name);Demand(Enabled(d));
            if(cmd.row!=d.value)throw new UiCommandException("selection_mismatch","Use the current native dropdown row");
            if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<0||cmd.number.Value>=ids.Length)
                throw new UiCommandException("invalid_value","Use a discovered native option row");
            int target=(int)cmd.number.Value;
            d.value=target;
            int model=(int)Field(Instance().sceneInfo,cmd.name=="ace"?"aceNo":"rampG");
            var tex=DropdownTexture(m,cmd.name);
            if(d.value!=target||model!=ids[target]||tex==null)
                throw new UiCommandException("unexpected_readback","Native dropdown model/texture mismatch");
            if(cmd.name=="etc"&&!object.ReferenceEquals(tex,Field(Controller(m,"etc"),"texRamp")))
                throw new UiCommandException("unexpected_readback","Native global Ramp texture differs from loaded texture");
            if(cmd.name=="ace")
            {
                var info=global::Studio.Info.Instance.dicFilterLoadInfo[ids[target]];
                // SetACE loads the exact asset file from the native dictionary.
                string expected=info.fileName;
                if(!string.Equals(tex.name,expected,StringComparison.OrdinalIgnoreCase))
                    throw new UiCommandException("unexpected_readback","Native ACE texture name "+tex.name+" differs from catalog asset "+expected);
            }
            return DropdownState(m,cmd);
        }
        private static object CasterState(SystemButtonCtrl m)
        {
            var c=Controller(m,"sun");var selector=Field(c,"selectorCaster");
            var g=GuideObjectManager.Instance.selectObject;
            var render=Field(Field(m,"_sunShafts"),"sunTransform") as Transform;
            int model=(int)Field(Instance().sceneInfo,"sunCaster");
            ObjectCtrlInfo o;Instance().dicObjectCtrl.TryGetValue(model,out o);
            var item=o as OCIItem;
            return new{model,selectedGuide=g==null?-1:g.dicKey,mapDependent=global::Studio.Map.Instance.isSunLightInfo,
                renderMatches=item==null?render==null:render==item.objectItem.transform,
                renderInstance=render==null?0:render.GetInstanceID(),label=(string)Call(selector,"get_text"),enabled=Enabled((Button)Field(selector,"_button"))};
        }
        private static object SetCaster(SystemButtonCtrl m,UiCommand cmd)
        {
            DemandEffect(m,"sun");Demand(!global::Studio.Map.Instance.isSunLightInfo);
            var c=Controller(m,"sun");var selector=Field(c,"selectorCaster");var b=(Button)Field(selector,"_button");
            Demand(Enabled(b));
            var g=GuideObjectManager.Instance.selectObject;
            int id=g==null?-1:g.dicKey;
            if(cmd.objectId!=id)throw new UiCommandException("selection_mismatch","Use current exact selected guide ID, or -1 for none");
            ObjectCtrlInfo o=null;
            if(id!=-1&&(!Instance().dicObjectCtrl.TryGetValue(id,out o)||!(o is OCIItem)))
                throw new UiCommandException("unsupported_object","Native Sun caster requires an item or no selection");
            b.onClick.Invoke();
            var render=Field(Field(m,"_sunShafts"),"sunTransform") as Transform;
            if((int)Field(Instance().sceneInfo,"sunCaster")!=id||
                (o==null?render!=null:render!=((OCIItem)o).objectItem.transform))
                throw new UiCommandException("unexpected_readback","Native Sun caster model/transform mismatch");
            return CasterState(m);
        }
        private static object FaceToggleDiagnostic(object owner,string suffix,string model)
        {
            var toggle=(Toggle)Field(owner,"toggleFace"+suffix);
            string callback="OnValueChangedFace"+suffix;
            var evt=toggle.onValueChanged;
            int persistent=0,runtime=0;
            for(int i=0;i<evt.GetPersistentEventCount();i++)
                if(ReferenceEquals(evt.GetPersistentTarget(i),owner)&&evt.GetPersistentMethodName(i)==callback)persistent++;
            var calls=(IList)Field(Field(evt,"m_Calls"),"m_RuntimeCalls");
            foreach(var call in calls)
            {
                if(call==null||!call.GetType().IsGenericType||call.GetType().GetGenericTypeDefinition().FullName!="UnityEngine.Events.InvokableCall`1")continue;
                var d=Field(call,"Delegate") as Delegate;
                if(d!=null)runtime+=d.GetInvocationList().Count(x=>ReferenceEquals(x.Target,owner)&&x.Method.Name==callback&&
                    x.Method.DeclaringType==owner.GetType()&&x.Method.GetParameters().Length==1&&x.Method.GetParameters()[0].ParameterType==typeof(bool));
            }
            bool reviewedNoOp=false;
            try
            {
                var method=ReviewedToggleMethod(owner.GetType(),"SetFace"+suffix);
                ReviewedToggleMethod(owner.GetType(),callback,typeof(bool));
                var body=method.GetMethodBody();var il=body==null?null:body.GetILAsByteArray();
                reviewedNoOp=il!=null&&il.Length==1&&il[0]==0x2a;
            }
            catch(UiCommandException){}catch(InvalidOperationException){}catch(NotSupportedException){}
            return new{ui=toggle.isOn,model=(bool)Field(Instance().sceneInfo,model),active=toggle.gameObject.activeInHierarchy,
                interactable=toggle.IsInteractable(),enabled=Enabled(toggle),persistentBindings=persistent,runtimeBindings=runtime,
                reviewedRenderNoOp=reviewedNoOp,apiEnabled=false,reason=reviewedNoOp?"native_render_noop":"unqualified_render_behavior"};
        }
        private static object DiagnosticToggles(SystemButtonCtrl m)
        {
            var aoe=Controller(m,"aoe");var self=Field(m,"selfShadowInfo");var etc=Controller(m,"etc");
            return new{
                aoe=new{ui=((Toggle)Field(aoe,"toggleEnable")).isOn,model=(bool)Field(Instance().sceneInfo,"enableAOE"),vignetteModel=(bool)Field(Instance().sceneInfo,"enableVignette"),render=((Behaviour)Field(m,"amplifyOcclusionEffect")).enabled},
                selfShadow=new{ui=((Toggle)Field(self,"toggleEnable")).isOn,model=(bool)Field(Instance().sceneInfo,"enableShadow"),quality=QualitySettings.GetQualityLevel()},
                faceNormal=FaceToggleDiagnostic(etc,"Normal","faceNormal"),
                faceShadow=FaceToggleDiagnostic(etc,"Shadow","faceShadow")
            };
        }
        private static bool IsExtraAction(string action)
        {
            return new[]{"colorState","paletteState","openColor","setColor","closeColor","dropdown","setDropdown","casterState","setCaster","diagnosticToggles"}.Contains(action);
        }
        private object ExecuteExtra(SystemButtonCtrl m,UiCommand cmd)
        {
            if(cmd.action=="colorState")return ColorState(m,FindColor(cmd));
            if(cmd.action=="paletteState")return PaletteState(m);
            if(cmd.action=="dropdown")return DropdownState(m,cmd);
            if(cmd.action=="casterState")return CasterState(m);
            if(cmd.action=="diagnosticToggles")return DiagnosticToggles(m);
            Demand(!Busy());
            if(cmd.action=="openColor")return OpenColor(m,cmd);
            if(cmd.action=="setColor"||cmd.action=="closeColor")return UpdateColor(m,cmd);
            Demand(!Instance().colorPalette.visible);
            if(cmd.action=="setDropdown")return SetDropdown(m,cmd);
            if(cmd.action=="setCaster")return SetCaster(m,cmd);
            throw new UiCommandException("unknown_action","Unknown native System extra action");
        }
#endif
    }
}
