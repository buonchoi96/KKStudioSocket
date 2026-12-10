using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeOptionUiAdapter
    {
#if KK
        private static readonly string[] Sections={"charaFKColor","itemFKColor","routeSystem","etc"};
        private static readonly string[] FKColors={"hair","neck","breast","body","rightHand","leftHand","skirt","item"};
        private static object Section(global::Studio.OptionCtrl c,string id)
        {
            if(!Sections.Contains(id))throw new UiCommandException("unknown_control","Use discovered Option section");
            return Field(c,id);
        }
        private static GameObject SectionRoot(object s){return (GameObject)Field(s,"root");}
        private static Button SectionButton(object s){return (Button)Field(s,"button");}
        private static object SectionState(global::Studio.OptionCtrl c,string id)
        {
            var s=Section(c,id);var r=SectionRoot(s);
            var b=SectionButton(s);
            return new{id,expanded=r.activeSelf,visible=r.activeInHierarchy,enabled=Enabled(b),apiEnabled=b!=null&&b.IsInteractable()&&b.onClick!=null,buttonActive=b!=null&&b.gameObject.activeInHierarchy};
        }
        private static object SetSection(global::Studio.OptionCtrl c,UiCommand cmd)
        {
            var s=Section(c,cmd.name);var b=SectionButton(s);
            if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit expanded boolean required");
            if(b==null||!b.IsInteractable()||b.onClick==null)throw new UiCommandException("control_disabled","Native Option section event is unavailable");
            if(SectionRoot(s).activeSelf!=cmd.value.Value)b.onClick.Invoke();
            if(SectionRoot(s).activeSelf!=cmd.value.Value)throw new UiCommandException("unexpected_readback","Native Option section expansion mismatch");
            return SectionState(c,cmd.name);
        }
        private static object WidthCombo(global::Studio.OptionCtrl c){return Field(Section(c,"routeSystem"),"inputWidth");}
        private static Slider WidthSlider(global::Studio.OptionCtrl c){return (Slider)Field(WidthCombo(c),"slider");}
        private static Selectable WidthInput(global::Studio.OptionCtrl c)
        {
            var v=Field(WidthCombo(c),"input") as Selectable;
            if(v==null||v.GetType().FullName!="TMPro.TMP_InputField")throw new UiCommandException("unsupported_layout","Native route TMP input type mismatch");
            return v;
        }
        private static float Width(){return (float)Field(global::Studio.Studio.optionSystem,"_routeLineWidth");}
        private static float? LineWidth(global::Studio.OCIRoute r)
        {
            var line=Field(r,"line");
            if(line==null)return null;
            var prop=line.GetType().GetProperty("lineWidth");
            if(prop==null||prop.PropertyType!=typeof(float))throw new UiCommandException("unsupported_layout","Native VectorLine width missing");
            return (float)prop.GetValue(line,null);
        }
        private static object RouteWidthState(global::Studio.OptionCtrl c)
        {
            var b=WidthSlider(c);var i=WidthInput(c);var model=Width();
            var routes=global::Studio.Studio.Instance.dicObjectCtrl.Values.OfType<global::Studio.OCIRoute>().ToArray();
            var widths=routes.Select(r=>new{objectId=r.objectInfo.dicKey,points=r.listPoint.Count,width=LineWidth(r)}).ToArray();
            return new{value=b.value,text=InputText(i),model,min=b.minValue,max=b.maxValue,wholeNumbers=b.wholeNumbers,
                sliderEnabled=Enabled(b),inputEnabled=Enabled(i),expectedWidth=model*16f,routeCount=widths.Length,
                renderedCount=widths.Count(x=>x.width.HasValue),renderMatches=widths.Where(x=>x.width.HasValue).All(x=>Near(x.width.Value,model*16f)),routes=widths.Take(20).ToArray()};
        }
        private static object SetWidth(global::Studio.OptionCtrl c,UiCommand cmd)
        {
            var b=WidthSlider(c);var i=WidthInput(c);
            if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||cmd.number.Value<b.minValue||cmd.number.Value>b.maxValue||
                (b.wholeNumbers&&cmd.number.Value!=Math.Floor(cmd.number.Value)))throw new UiCommandException("invalid_value","Use finite number within native route width bounds");
            float v=(float)cmd.number.Value;
            if(cmd.action=="setRouteSlider"){Demand(Enabled(b));b.value=v;}
            else{Demand(Enabled(i));Submit(i,v);}
            if(!Near(v,b.value)||!Near(v,Width())||global::Studio.Studio.Instance.dicObjectCtrl.Values.OfType<global::Studio.OCIRoute>().Any(r=>{var w=LineWidth(r);return w.HasValue&&!Near(w.Value,v*16f);}))
                throw new UiCommandException("unexpected_readback","Native route width UI/model/VectorLine mismatch");
            return RouteWidthState(c);
        }
        private static Toggle[] NestedToggles(global::Studio.OptionCtrl c,string id)
        {
            var a=(Toggle[])Field(Section(c,id=="routeLimit"?"routeSystem":"etc"),id=="routeLimit"?"toggleLimit":"toggleStartup");
            if(a==null||a.Length!=2||a.Any(x=>x==null))throw new UiCommandException("unsupported_layout","Native Option nested choice layout mismatch");
            return a;
        }
        private static int NestedRow(string id)
        {
            if(id!="routeLimit"&&id!="startupLoad")throw new UiCommandException("unknown_control","Use routeLimit or startupLoad");
            return (id=="routeLimit"?global::Studio.Studio.optionSystem.routePointLimit:global::Studio.Studio.optionSystem.startupLoad)?0:1;
        }
        private static object NestedChoice(global::Studio.OptionCtrl c,string id)
        {
            var row=NestedRow(id);var a=NestedToggles(c,id);
            return new{id,row,options=a.Select((x,i)=>new{row=i,name=x.gameObject.name,value=x.isOn,enabled=Enabled(x)}).ToArray()};
        }
        private static object SetNestedChoice(global::Studio.OptionCtrl c,UiCommand cmd)
        {
            var row=NestedRow(cmd.name);var a=NestedToggles(c,cmd.name);
            if(cmd.row!=row)throw new UiCommandException("selection_mismatch","Use current native nested choice row");
            if(!cmd.number.HasValue||(cmd.number.Value!=0&&cmd.number.Value!=1))throw new UiCommandException("invalid_value","Use discovered row 0 or 1");
            int target=(int)cmd.number.Value;
            Demand(Enabled(a[target]));if(target!=row)a[target].isOn=true;
            if(NestedRow(cmd.name)!=target||!a[target].isOn||a.Count(x=>x.isOn)!=1)throw new UiCommandException("unexpected_readback","Native nested choice mismatch");
            return NestedChoice(c,cmd.name);
        }
        private static object FKLine(global::Studio.OptionCtrl c)
        {
            var t=(Toggle)Field(Section(c,"charaFKColor"),"toggleLine");
            return new{model=global::Studio.Studio.optionSystem.lineFK,toggle=t.isOn,enabled=Enabled(t)};
        }
        private static object SetFKLine(global::Studio.OptionCtrl c,UiCommand cmd)
        {
            var t=(Toggle)Field(Section(c,"charaFKColor"),"toggleLine");
            if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit FK line boolean required");
            Demand(Enabled(t));t.isOn=cmd.value.Value;
            if(t.isOn!=cmd.value.Value||global::Studio.Studio.optionSystem.lineFK!=cmd.value.Value)
                throw new UiCommandException("unexpected_readback","Native FK line UI/model mismatch");
            return FKLine(c);
        }

        private static int ColorIndex(string id)
        {
            var i=Array.IndexOf(FKColors,id);
            if(i<0)throw new UiCommandException("unknown_control","Use discovered FK color ID");
            return i;
        }
        private static object ColorController(global::Studio.OptionCtrl c,int i){return Section(c,i==7?"itemFKColor":"charaFKColor");}
        private static Button ColorButton(global::Studio.OptionCtrl c,int i)
        {
            var s=ColorController(c,i);
            if(i==7)return (Button)Field(s,"buttonColor");
            var a=(Button[])Field(s,"buttons");
            if(a==null||a.Length!=7||a[i]==null)throw new UiCommandException("unsupported_layout","Native FK palette button layout mismatch");
            return a[i];
        }
        private static Color ColorModel(int i){return i==7?global::Studio.Studio.optionSystem.colorFKItem:global::Studio.Studio.optionSystem.GetFKColor(i);}
        private static float[] Rgba(Color c){return new[]{c.r,c.g,c.b,c.a};}
        private static bool SameRgb(Color a,Color b){return Near(a.r,b.r)&&Near(a.g,b.g)&&Near(a.b,b.b);}
        private static object ColorState(global::Studio.OptionCtrl c,int i)
        {
            var b=ColorButton(c,i);
            return new{id=FKColors[i],index=i,model=Rgba(ColorModel(i)),swatch=Rgba(b.image.color),enabled=Enabled(b),alphaEditable=false};
        }
        private static void FKPage(UiCommand cmd)
        {
            if(cmd.offset<0||cmd.limit<1||cmd.limit>200)throw new UiCommandException("invalid_value","Use FK pagination up to 200 rows");
        }
        private static bool SameRgba(Color a,Color b){return SameRgb(a,b)&&Near(a.a,b.a);}
        private static readonly int[] FKPartMasks={128,256,512,1,32,64,1024};
        private sealed class FKGuideRow
        {
            public int boneId,group,guideId;
            public float[] normal,highlight,render,emission;
            public bool normalMatches,highlightMatches,renderMatches,emissionMatches,matches;
        }
        private static FKGuideRow ReadFKGuide(object bone,int group)
        {
            var guide=Field(bone,"<guideObject>k__BackingField") as global::Studio.GuideObject;
            var select=guide==null?null:guide.guideSelect;
            var row=new FKGuideRow{boneId=(int)Field(bone,"<boneID>k__BackingField"),group=group,guideId=guide==null?0:guide.GetInstanceID()};
            if(select==null)return row;
            var model=ColorModel(group);var expected=new Color(model.r*.75f,model.g*.75f,model.b*.75f,.25f);
            var expectedHighlight=new Color(model.r,model.g,model.b,1f);
            var normal=(Color)Field(select,"colorNormal");var highlight=(Color)Field(select,"colorHighlighted");
            var renderer=Field(select,"renderer") as Renderer;var material=renderer==null?null:renderer.sharedMaterial;
            row.normal=Rgba(normal);row.highlight=Rgba(highlight);row.normalMatches=SameRgba(normal,expected);row.highlightMatches=SameRgba(highlight,expectedHighlight);
            if(material!=null){row.render=Rgba(material.color);row.renderMatches=SameRgba(material.color,expected);row.emissionMatches=!material.HasProperty("_EmissionColor");if(!row.emissionMatches){var emission=material.GetColor("_EmissionColor");row.emission=Rgba(emission);row.emissionMatches=SameRgba(emission,expected);}}
            row.matches=row.normalMatches&&row.highlightMatches&&row.renderMatches&&row.emissionMatches;return row;
        }
        private static object FKCharacterGuides(UiCommand cmd)
        {
            FKPage(cmd);global::Studio.ObjectCtrlInfo o;
            if(!cmd.objectId.HasValue||!global::Studio.Studio.Instance.dicObjectCtrl.TryGetValue(cmd.objectId.Value,out o)||!(o is global::Studio.OCIChar))throw new UiCommandException("invalid_value","Use exact live character object ID");
            int filter=string.IsNullOrEmpty(cmd.option)?-1:Array.IndexOf(FKColors,cmd.option);if(!string.IsNullOrEmpty(cmd.option)&&(filter<0||filter>6))throw new UiCommandException("invalid_value","Use a native character FK group");
            var parts=typeof(global::Studio.FKCtrl).GetField("parts",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            var native=parts==null?null:parts.GetValue(null) as Array;if(native==null||!native.Cast<object>().Select(Convert.ToInt32).SequenceEqual(FKPartMasks))throw new UiCommandException("unsupported_layout","Native FK group masks differ");
            var bones=Field(o,"listBones") as System.Collections.IList;if(bones==null)throw new UiCommandException("unsupported_layout","Native FK bones missing");
            var rows=bones.Cast<object>().Select(b=>{var p=b.GetType().GetProperty("boneGroup",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);if(p==null)throw new UiCommandException("unsupported_layout","Native FK group getter missing");int mask=Convert.ToInt32(p.GetValue(b,null));int group=Array.FindIndex(FKPartMasks,x=>(x&mask)!=0);return new{bone=b,group};}).ToArray();
            var guides=rows.Where(x=>x.group>=0).Select(x=>ReadFKGuide(x.bone,x.group)).ToArray();var page=guides.Where(x=>filter<0||x.group==filter).ToArray();
            var groups=Enumerable.Range(0,7).Select(i=>{var g=guides.Where(x=>x.group==i).ToArray();return new{id=FKColors[i],total=g.Length,normalMatches=g.Count(x=>x.normalMatches),highlightMatches=g.Count(x=>x.highlightMatches),renderMatches=g.Count(x=>x.renderMatches),emissionMatches=g.Count(x=>x.emissionMatches),matches=g.Count(x=>x.matches),model=Rgba(ColorModel(i))};}).ToArray();
            return new{objectId=cmd.objectId.Value,total=bones.Count,mapped=guides.Length,unmapped=bones.Count-guides.Length,matched=page.Length,groups,items=page.Skip(cmd.offset).Take(cmd.limit).ToArray()};
        }
        private static object FKItemCatalog(UiCommand cmd)
        {
            FKPage(cmd);if(!string.IsNullOrEmpty(cmd.option)&&cmd.option!="provenance"&&cmd.option!="resolvedProvenance")throw new UiCommandException("invalid_value","Use default compact catalog, provenance or resolvedProvenance option");var entries=global::Studio.Info.Instance.dicItemLoadInfo.OrderBy(g=>g.Key).SelectMany(g=>g.Value.OrderBy(c=>c.Key).SelectMany(c=>c.Value.OrderBy(i=>i.Key)
                .Where(i=>i.Value.bones!=null&&i.Value.bones.Count>0).Select(i=>new{group=g.Key,category=c.Key,itemId=i.Key,name=i.Value.name,bones=i.Value.bones.Count})));
            if(!string.IsNullOrEmpty(cmd.search))entries=entries.Where(x=>x.name.IndexOf(cmd.search,StringComparison.OrdinalIgnoreCase)>=0);
            var rows=entries.ToArray();var page=rows.Skip(cmd.offset).Take(cmd.limit).ToArray();
            if(cmd.option=="provenance")return new{total=rows.Length,items=page.Select(x=>{var info=global::Studio.Info.Instance.dicItemLoadInfo[x.group][x.category][x.itemId];return new{x.group,x.category,x.itemId,x.name,x.bones,manifest=info.manifest,bundlePath=info.bundlePath,fileName=info.fileName};}).ToArray()};
            if(cmd.option=="resolvedProvenance")
            {
                var resolver=FKItemResolver();
                return new{total=rows.Length,items=page.Select(x=>{
                    var info=global::Studio.Info.Instance.dicItemLoadInfo[x.group][x.category][x.itemId];
                    return new{x.group,x.category,x.itemId,x.name,x.bones,manifest=info.manifest,bundlePath=info.bundlePath,fileName=info.fileName,
                        resolutions=FKItemResolutions(resolver,x.itemId)};
                }).ToArray()};
            }
            return new{total=rows.Length,items=page};
        }
        private static object FKItemGuides(UiCommand cmd)
        {
            FKPage(cmd);global::Studio.ObjectCtrlInfo o;
            if(!cmd.objectId.HasValue||!global::Studio.Studio.Instance.dicObjectCtrl.TryGetValue(cmd.objectId.Value,out o)||!(o is global::Studio.OCIItem))
                throw new UiCommandException("invalid_value","Use exact live item object ID");
            var bones=(System.Collections.IList)Field(o,"listBones");
            var colors=(bones==null?new object[0]:bones.Cast<object>().ToArray()).Select(b=>ReadFKGuide(b,7)).ToArray();
            return new{objectId=cmd.objectId.Value,total=colors.Length,renderVerified=colors.Length>0&&colors.All(x=>x.matches),items=colors.Skip(cmd.offset).Take(cmd.limit).ToArray()};
        }
        private string _fkToken;
        private int _fkIndex=-1;
        private global::Studio.ColorPalette _fkPalette;
        private Action<Color> _fkCallback;
        private static global::Studio.ColorPalette Palette(){return global::Studio.Studio.Instance.colorPalette;}
        private static object Sample(global::Studio.ColorPalette p){return Field(p,"sampleColor");}
        private static Action<Color> Callback(global::Studio.ColorPalette p){return Field(Sample(p),"actUpdateColor") as Action<Color>;}
        private static bool Matches(global::Studio.OptionCtrl c,int i,Action<Color> cb)
        {
            if(cb==null||cb.GetInvocationList().Length!=1||cb.Target==null)return false;
            var owner=ColorController(c,i);
            if(i==7)return object.ReferenceEquals(cb.Target,owner)&&cb.Method.Name=="SetColor";
            return cb.Method.Name=="<>m__0"&&cb.Target.GetType().FullName=="Studio.OptionCtrl+CharaFKColor+<OnClickColor>c__AnonStorey1"&&
                object.ReferenceEquals(Field(cb.Target,"$this"),owner)&&(int)Field(cb.Target,"_idx")==i;
        }
        private void ForgetFK(){_fkToken=null;_fkIndex=-1;_fkPalette=null;_fkCallback=null;}
        private bool OwnsFK(global::Studio.OptionCtrl c,global::Studio.ColorPalette p)
        {
            if(_fkToken==null||!p.visible||p!=_fkPalette||!object.ReferenceEquals(Callback(p),_fkCallback)||!Matches(c,_fkIndex,_fkCallback)){ForgetFK();return false;}
            return true;
        }
        private static bool CanvasOpen(global::Studio.ColorPalette p){return p.isOpen&&((CanvasGroup)Field(p,"cgWindow")).interactable;}
        private object FKPalette(global::Studio.OptionCtrl c)
        {
            var p=Palette();var owned=OwnsFK(c,p);
            return new{visible=p.visible,canvasOpen=p.isOpen,canvasInteractable=CanvasOpen(p),owned,token=owned?_fkToken:null,id=owned?FKColors[_fkIndex]:null,
                sample=p.visible?Rgba(((Image)Field(Sample(p),"image")).color):null};
        }
        private object OpenFK(global::Studio.OptionCtrl c,UiCommand cmd)
        {
            int i=ColorIndex(cmd.name);var p=Palette();var b=ColorButton(c,i);
            Demand(!p.visible&&!p.isOpen&&(bool)Field(p,"_outsideVisible")&&Enabled(b));
            ForgetFK();b.onClick.Invoke();
            var cb=Callback(p);
            if(!p.visible||!Matches(c,i,cb))throw new UiCommandException("unexpected_readback","Native FK palette owner/index mismatch");
            if(!CanvasOpen(p)){p.visible=false;throw new UiCommandException("unexpected_readback","Native FK palette canvas not open");}
            _fkPalette=p;_fkCallback=cb;_fkIndex=i;_fkToken=Guid.NewGuid().ToString("N");
            return FKPalette(c);
        }
        private object UpdateFK(global::Studio.OptionCtrl c,UiCommand cmd)
        {
            var p=Palette();
            if(!OwnsFK(c,p)||cmd.itemKey!=_fkToken)throw new UiCommandException("selection_mismatch","Use exact current FK palette token");
            if(cmd.action=="closeFKColor")
            {
                p.visible=false;if(p.visible||p.isOpen||Callback(p)!=null)throw new UiCommandException("unexpected_readback","Native FK palette did not close");
                ForgetFK();return FKPalette(c);
            }
            int i=ColorIndex(cmd.name);
            if(i!=_fkIndex)throw new UiCommandException("selection_mismatch","Native FK palette belongs to another indexed control");
            Demand(CanvasOpen(p)&&Enabled(ColorButton(c,i)));
            if(cmd.vector==null||cmd.vector.Length!=3||cmd.vector.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||x<0f||x>1f))
                throw new UiCommandException("invalid_value","Use exactly three finite RGB channels in [0,1]");
            var old=ColorModel(i);var v=new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],old.a);
            var sample=Sample(p);var m=sample.GetType().GetMethod("UpdatePresetsColor",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(Color)},null);
            if(m==null)throw new UiCommandException("unsupported_layout","Native palette update missing");
            m.Invoke(sample,new object[]{v});
            if(!OwnsFK(c,p)||!SameRgb(ColorModel(i),v)||!Near(ColorModel(i).a,old.a)||!SameRgb(ColorButton(c,i).image.color,v)||!SameRgb(((Image)Field(sample,"image")).color,v))
                throw new UiCommandException("unexpected_readback","Native FK palette UI/model/sample mismatch");
            return ColorState(c,i);
        }
#endif
    }
}
