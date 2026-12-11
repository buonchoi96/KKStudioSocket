using System;
using System.Linq;
using System.Reflection;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeRouteUiAdapter
    {
#if KK
        private static bool Near(float a,float b){return Math.Abs(a-b)<.001f;}
        private static float[] Rgba(Color c){return new[]{c.r,c.g,c.b,c.a};}
        private static float[] Rgba32(Color32 c){return new[]{c.r/255f,c.g/255f,c.b/255f,c.a/255f};}
        private static bool SameRgb(Color a,Color b,float eps=.001f){return Math.Abs(a.r-b.r)<=eps&&Math.Abs(a.g-b.g)<=eps&&Math.Abs(a.b-b.b)<=eps;}
        private static object Prop(object o,string name)
        {
            if(o==null)return null;
            var p=o.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            if(p==null)throw new UiCommandException("unsupported_layout","Missing native property "+name);
            return p.GetValue(o,null);
        }
        private static Selectable TMP(object o)
        {
            var v=o as Selectable;
            if(v==null||v.GetType().FullName!="TMPro.TMP_InputField")throw new UiCommandException("unsupported_layout","Native TMP input missing");
            return v;
        }
        private static string TextOf(Selectable v){return (string)Prop(v,"text");}
        private static void Submit(Selectable v,string text)
        {
            var p=v.GetType().GetProperty("text");
            var e=Prop(v,"onEndEdit") as UnityEvent<string>;
            if(p==null||e==null)throw new UiCommandException("unsupported_layout","Native TMP end-edit event missing");
            p.SetValue(v,text,null);e.Invoke(TextOf(v));
        }
        private static bool Sole(global::Studio.ObjectCtrlInfo o){var a=Studio().treeNodeCtrl.selectNodes;return a.Length==1&&a[0]==o.treeNodeObject;}
        private static global::Studio.MPRouteCtrl RequireRouteMenu(global::Studio.OCIRoute r)
        {
            var m=SelectedMenu(r);
            if(m==null||!Sole(r))throw new UiCommandException("selection_mismatch","Select exactly this route in Manipulate");
            return m;
        }
        private static Toggle[] Toggles(object o,string field,int count)
        {
            var a=(Toggle[])Field(Field(o,field),"toggle");
            if(a==null||a.Length!=count||a.Any(x=>x==null))throw new UiCommandException("unsupported_layout","Native route toggle array mismatch");
            return a;
        }
        private static object[] ChoiceRows(Toggle[] a){return a.Select((x,i)=>(object)new{row=i,value=x.isOn,enabled=Enabled(x),name=x.gameObject.name}).ToArray();}
        private static void Choose(UiCommand cmd,Toggle[] a,int current)
        {
            if(cmd.row!=current)throw new UiCommandException("selection_mismatch","Use current native choice row");
            if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<0||cmd.number.Value>=a.Length)
                throw new UiCommandException("invalid_value","Use discovered choice row");
            var target=(int)cmd.number.Value;Demand(Enabled(a[target]));a[target].isOn=true;
            if(!a[target].isOn||a.Count(x=>x.isOn)!=1)throw new UiCommandException("unexpected_readback","Native choice UI mismatch");
        }
        private static bool? LineActive(global::Studio.OCIRoute r)
        {
            var line=Field(r,"line");return line==null?(bool?)null:(bool)Prop(line,"active");
        }
        // SetColor updates vertex colors, not VectorLine.color (the default color).
        private static Color32[] LineColors(global::Studio.OCIRoute r)
        {
            var line=Field(r,"line");if(line==null)return new Color32[0];
            var colors=Field(line,"m_lineColors") as Color32[];
            var count=(int)Field(line,"m_vertexCount");
            if(colors==null||count<0||count>colors.Length)throw new UiCommandException("unsupported_layout","Native VectorLine vertex color layout mismatch");
            return colors.Take(count).ToArray();
        }
        private static Color? LineColor(global::Studio.OCIRoute r)
        {
            var a=LineColors(r);return a.Length==0?(Color?)null:(Color)a[0];
        }
        private static object EditState(global::Studio.OCIRoute r)
        {
            var m=RequireRouteMenu(r);
            var name=TMP(Field(m,"inputName"));var loop=(Toggle)Field(m,"toggleLoop");var vis=(Toggle)Field(m,"toggleLine");var b=(Button)Field(m,"buttonColor");
            var colors=LineColors(r);var lc=colors.Length==0?(Color?)null:(Color)colors[0];var active=LineActive(r);
            return new{objectId=r.objectInfo.dicKey,name=r.routeInfo.name,treeName=r.treeNodeObject.textName,inputName=TextOf(name),nameEnabled=Enabled(name),
                loop=r.routeInfo.loop,loopToggle=loop.isOn,loopEnabled=Enabled(loop),visibleLine=r.routeInfo.visibleLine,lineToggle=vis.isOn,lineEnabled=Enabled(vis),
                lineActive=active,expectedActive=r.routeInfo.visibleLine&&r.treeNodeObject.visible,
                orient=(int)r.routeInfo.orient,orientation=r.routeInfo.orient.ToString(),orientChoices=ChoiceRows(Toggles(m,"toggleOrient",3)),
                color=Rgba(r.routeInfo.color),swatch=Rgba(b.image.color),renderColor=lc.HasValue?Rgba(lc.Value):null,renderColorCount=colors.Length,renderColorMatches=colors.Length>0&&colors.All(c=>SameRgb((Color)c,r.routeInfo.color,.005f)),colorEnabled=Enabled(b),playing=r.isPlay};
        }
        // Explicit read-only diagnostic: a source-mapped callback need not have a live UI binding.
        private static object RoutePlayBinding(global::Studio.OCIRoute r)
        {
            var owner=RequireRouteMenu(r);
            var matches=new System.Collections.Generic.List<object>();
            int toggles=0,buttons=0,loopBindings=0,lineBindings=0,playBindings=0;
            Action<Selectable,UnityEventBase> inspect=(control,evt)=>{
                var calls=(System.Collections.IList)Field(Field(evt,"m_Calls"),"m_RuntimeCalls");
                Action<string,string> record=(method,kind)=>{
                    if(method=="OnValueChangedPlay")playBindings++;
                    if(method=="OnValueChangedLoop")loopBindings++;
                    if(method=="OnValueChangedLine")lineBindings++;
                    matches.Add(new{row=control.GetInstanceID(),name=control.gameObject.name,
                        control=control.GetType().Name,method,kind,active=control.gameObject.activeInHierarchy,enabled=Enabled(control)});
                };
                for(int i=0;i<evt.GetPersistentEventCount();i++)
                    if(evt.GetPersistentTarget(i)==owner)record(evt.GetPersistentMethodName(i),"persistent");
                foreach(var call in calls)
                {
                    if(call==null||call.GetType().FullName==null||!call.GetType().FullName.StartsWith("UnityEngine.Events.InvokableCall",StringComparison.Ordinal))continue;
                    var handler=Field(call,"Delegate") as Delegate;
                    if(handler==null)continue;
                    foreach(var d in handler.GetInvocationList())
                        if(ReferenceEquals(d.Target,owner))record(d.Method.Name,"runtime");
                }
            };
            foreach(var t in Resources.FindObjectsOfTypeAll<Toggle>().Where(x=>x!=null&&x.gameObject.scene.IsValid()&&x.gameObject.scene.isLoaded))
            {toggles++;inspect(t,t.onValueChanged);}
            foreach(var b in Resources.FindObjectsOfTypeAll<Button>().Where(x=>x!=null&&x.gameObject.scene.IsValid()&&x.gameObject.scene.isLoaded))
            {buttons++;inspect(b,b.onClick);}
            return new{objectId=r.objectInfo.dicKey,toggles,buttons,loopBindings,lineBindings,playBindings,
                matches=matches.ToArray(),scope="loaded scene Toggle and Button events targeting selected MPRouteCtrl"};
        }

        private static object Edit(global::Studio.OCIRoute r,UiCommand cmd)
        {
            var m=RequireRouteMenu(r);Demand(!r.isPlay);
            if(cmd.action=="setName")
            {
                if(string.IsNullOrEmpty(cmd.name)||cmd.name.Length>128||cmd.name.Any(char.IsControl))throw new UiCommandException("invalid_value","Use nonempty route name up to 128 characters");
                var i=TMP(Field(m,"inputName"));Demand(Enabled(i));Submit(i,cmd.name);
                if(r.routeInfo.name!=cmd.name||r.treeNodeObject.textName!=cmd.name||TextOf(i)!=cmd.name)throw new UiCommandException("unexpected_readback","Native route name mismatch");
            }
            else if(cmd.action=="setOrient")
            {
                Choose(cmd,Toggles(m,"toggleOrient",3),(int)r.routeInfo.orient);
                if((int)r.routeInfo.orient!=(int)cmd.number.Value)throw new UiCommandException("unexpected_readback","Native route orientation mismatch");
            }
            else
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit route boolean required");
                bool loop=cmd.action=="setLoop";var t=(Toggle)Field(m,loop?"toggleLoop":"toggleLine");
                Demand(Enabled(t));t.isOn=cmd.value.Value;
                if(t.isOn!=cmd.value.Value||(loop?r.routeInfo.loop:r.routeInfo.visibleLine)!=cmd.value.Value)
                    throw new UiCommandException("unexpected_readback","Native route toggle mismatch");
                var a=LineActive(r);
                if(!loop&&a.HasValue&&a.Value!=(r.routeInfo.visibleLine&&r.treeNodeObject.visible))
                    throw new UiCommandException("unexpected_readback","Native route line visibility mismatch");
            }
            return EditState(r);
        }

        private string _colorToken;
        private global::Studio.OCIRoute _colorRoute;
        private global::Studio.ColorPalette _palette;
        private Action<Color> _callback;
        private static global::Studio.ColorPalette Palette(){return Studio().colorPalette;}
        private static object Sample(global::Studio.ColorPalette p){return Field(p,"sampleColor");}
        private static Action<Color> Callback(global::Studio.ColorPalette p){return Field(Sample(p),"actUpdateColor") as Action<Color>;}
        private static bool CanvasOpen(global::Studio.ColorPalette p){return p.isOpen&&((CanvasGroup)Field(p,"cgWindow")).interactable;}
        private static bool Matches(global::Studio.OCIRoute r,global::Studio.MPRouteCtrl m,Action<Color> cb)
        {
            if(cb==null||cb.GetInvocationList().Length!=1||cb.Target==null||cb.Method.Name!="<>m__0"||
                cb.Target.GetType().FullName!="Studio.MPRouteCtrl+<OnClickColor>c__AnonStorey0")return false;
            if(!object.ReferenceEquals(Field(cb.Target,"$this"),m))return false;
            var a=Field(cb.Target,"array") as System.Collections.Generic.List<global::Studio.OCIRoute>;
            return a!=null&&a.Count>0&&a.All(x=>object.ReferenceEquals(x,r));
        }
        private void Forget(){_colorToken=null;_colorRoute=null;_palette=null;_callback=null;}
        private bool Owned(global::Studio.OCIRoute r)
        {
            var p=Palette();var m=SelectedMenu(r);
            if(_colorToken==null||!p.visible||p!=_palette||m==null||!Sole(r)||!object.ReferenceEquals(r,_colorRoute)||
                !object.ReferenceEquals(Callback(p),_callback)||!Matches(r,m,_callback)){Forget();return false;}
            return true;
        }
        private object PaletteState(global::Studio.OCIRoute r)
        {
            var p=Palette();var owned=Owned(r);
            return new{visible=p.visible,canvasOpen=p.isOpen,canvasInteractable=CanvasOpen(p),owned,token=owned?_colorToken:null,sample=p.visible?Rgba(((Image)Field(Sample(p),"image")).color):null};
        }
        private object OpenColor(global::Studio.OCIRoute r)
        {
            var m=RequireRouteMenu(r);var b=(Button)Field(m,"buttonColor");var p=Palette();
            Demand(!r.isPlay&&!p.visible&&!p.isOpen&&(bool)Field(p,"_outsideVisible")&&Enabled(b));
            Forget();b.onClick.Invoke();var cb=Callback(p);
            if(!p.visible||!Matches(r,m,cb))throw new UiCommandException("unexpected_readback","Native route palette captured selection mismatch");
            if(!CanvasOpen(p)){p.visible=false;throw new UiCommandException("unexpected_readback","Native route palette canvas not open");}
            _palette=p;_callback=cb;_colorRoute=r;_colorToken=Guid.NewGuid().ToString("N");return PaletteState(r);
        }
        private object ChangeColor(global::Studio.OCIRoute r,UiCommand cmd)
        {
            var p=Palette();
            if(!Owned(r)||cmd.itemKey!=_colorToken)throw new UiCommandException("selection_mismatch","Use exact current route palette token");
            if(cmd.action=="closeColor")
            {
                p.visible=false;if(p.visible||p.isOpen||Callback(p)!=null)throw new UiCommandException("unexpected_readback","Native palette not closed");
                Forget();return PaletteState(r);
            }
            Demand(!r.isPlay&&CanvasOpen(p));
            if(cmd.vector==null||cmd.vector.Length!=3||cmd.vector.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||x<0||x>1))
                throw new UiCommandException("invalid_value","Use exactly three finite RGB channels in [0,1]");
            var old=r.routeInfo.color;var v=new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],old.a);
            var sample=Sample(p);var method=sample.GetType().GetMethod("UpdatePresetsColor",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{typeof(Color)},null);
            if(method==null)throw new UiCommandException("unsupported_layout","Native palette update missing");
            method.Invoke(sample,new object[]{v});
            var b=(Button)Field(RequireRouteMenu(r),"buttonColor");var actual=LineColor(r);
            if(!Owned(r)||!SameRgb(r.routeInfo.color,v)||!Near(r.routeInfo.color.a,old.a)||!SameRgb(b.image.color,v)||
                !SameRgb(((Image)Field(sample,"image")).color,v)||(actual.HasValue&&LineColors(r).Any(c=>!SameRgb((Color)c,v,.005f))))
                throw new UiCommandException("unexpected_readback","Native route color mismatch");
            return EditState(r);
        }
#endif
    }
}
