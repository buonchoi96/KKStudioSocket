using System;
using System.Linq;
using System.Reflection;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeOptionUiAdapter : IUiAdapter
    {
        public string Id {get{return "nativeOption";}}
#if KK
        private static object Field(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var f=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
                if(f!=null)return f.GetValue(o);
            }
            throw new UiCommandException("unsupported_layout","Missing native Option field "+name);
        }
        private static global::Studio.OptionCtrl Menu()
        {
            var m=Resources.FindObjectsOfTypeAll<global::Studio.OptionCtrl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy).ToArray();
            if(m.Length!=1)throw new UiCommandException("window_closed","Open native System Option panel first");
            return m[0];
        }
        private static bool Enabled(Selectable b){return b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable();}
        private static bool Loaded(string name){return SceneManager.GetSceneByName(name).isLoaded;}
        private static bool ModalBusy(){return Loaded("StudioCheck")||Loaded("StudioExit")||Loaded("StudioNotification")||Loaded("StudioSceneLoad")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress;}
        private static void Demand(bool ok){if(!ok)throw new UiCommandException("control_disabled","Native Option control not interactable");}
        private static bool Near(float a,float b){return Math.Abs(a-b)<.001f;}
        private sealed class Scalar
        {
            public string id,field,model,render;
            public Scalar(string id,string field,string model,string render){this.id=id;this.field=field;this.model=model;this.render=render;}
        }
        private static readonly Scalar[] Scalars={
            new Scalar("cameraX","inputCameraX","cameraSpeedY","yRotSpeed"),
            new Scalar("cameraY","inputCameraY","cameraSpeedX","xRotSpeed"),
            new Scalar("cameraSpeed","inputCameraSpeed","cameraSpeed","rateAddSpeed"),
            new Scalar("size","_inputSize","manipulateSize",null),
            new Scalar("speed","inputSpeed","manipuleteSpeed",null)
        };
        private static Slider SliderOf(global::Studio.OptionCtrl c,Scalar s){return (Slider)Field(Field(c,s.field),"slider");}
        private static Selectable InputOf(global::Studio.OptionCtrl c,Scalar s)
        {
            var v=Field(Field(c,s.field),"input") as Selectable;
            if(v==null||v.GetType().FullName!="TMPro.TMP_InputField")throw new UiCommandException("unsupported_layout","Native TMP input type mismatch");
            return v;
        }
        private static string InputText(Selectable input){return (string)input.GetType().GetProperty("text").GetValue(input,null);}
        private static void Submit(Selectable input,float value)
        {
            var t=input.GetType();
            var p=t.GetProperty("text");
            var e=t.GetProperty("onEndEdit").GetValue(input,null) as UnityEvent<string>;
            if(p==null||e==null)throw new UiCommandException("unsupported_layout","Native TMP input event missing");
            p.SetValue(input,value.ToString("R",CultureInfo.CurrentCulture),null);
            e.Invoke(InputText(input));
        }
        private static float Model(Scalar s){return (float)Field(global::Studio.Studio.optionSystem,s.model);}
        private static float? Render(global::Studio.OptionCtrl c,Scalar s){return s.render==null?(float?)null:(float)Field(Field(c,"cameraControl"),s.render);}
        private static object ScalarState(global::Studio.OptionCtrl c,Scalar s)
        {
            var b=SliderOf(c,s);var i=InputOf(c,s);
            return new{id=s.id,value=b.value,text=InputText(i),min=b.minValue,max=b.maxValue,wholeNumbers=b.wholeNumbers,
                model=Model(s),runtime=Render(c,s),sliderEnabled=Enabled(b),inputEnabled=Enabled(i)};
        }
        private static object SetScalar(global::Studio.OptionCtrl c,UiCommand cmd)
        {
            var s=Scalars.FirstOrDefault(x=>x.id==cmd.name);
            if(s==null)throw new UiCommandException("unknown_control","Use discovered Option scalar");
            var b=SliderOf(c,s);var i=InputOf(c,s);
            if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||cmd.number.Value<b.minValue||cmd.number.Value>b.maxValue||
                (b.wholeNumbers&&cmd.number.Value!=Math.Floor(cmd.number.Value)))
                throw new UiCommandException("invalid_value","Use finite number in native slider bounds");
            float v=(float)cmd.number.Value;
            if(cmd.action=="setSlider"){Demand(Enabled(b));b.value=v;}
            else{Demand(Enabled(i));Submit(i,v);}
            var r=Render(c,s);
            if(!Near(v,b.value)||!Near(v,Model(s))||(r.HasValue&&!Near(v,r.Value)))
                throw new UiCommandException("unexpected_readback","Native Option UI/model/runtime mismatch");
            return ScalarState(c,s);
        }
        private static object GuideScale(UiCommand cmd)
        {
            global::Studio.ObjectCtrlInfo o;
            var studio=global::Studio.Studio.Instance;
            if(!cmd.objectId.HasValue||!studio.dicObjectCtrl.TryGetValue(cmd.objectId.Value,out o)||o.guideObject==null)
                throw new UiCommandException("invalid_value","Use exact live scene object ID with guide");
            var g=o.guideObject;
            var roots=(GameObject[])Field(g,"roots");
            if(roots==null||roots.Length<3||roots.Take(3).Any(x=>x==null))
                throw new UiCommandException("unsupported_layout","Native guide roots missing");
            var rate=(float)Field(g,"m_ScaleRate");
            var rot=(float)Field(g,"m_ScaleRot");
            var select=(float)Field(g,"m_ScaleSelect");
            var size=global::Studio.Studio.optionSystem.manipulateSize;
            var a=new[]{roots[0],roots[1],roots[2],(GameObject)Field(g,"objectSelect"),(GameObject)Field(g,"m_objCenter")};
            if(a.Any(x=>x==null))throw new UiCommandException("unsupported_layout","Native guide scale objects missing");
            var actual=a.Select(x=>x.transform.localScale).ToArray();
            var expected=new[]{rate*size,15f*rate*1.1f*rot*size,rate*size,rate*select*size,.01f*rate*size};
            return new{objectId=cmd.objectId.Value,model=size,rate,scaleRot=rot,scaleSelect=select,
                scales=actual.Select(v=>new[]{v.x,v.y,v.z}).ToArray(),expected,
                matches=actual.Select((v,i)=>Near(v.x,expected[i])&&Near(v.y,expected[i])&&Near(v.z,expected[i])).All(x=>x)};
        }
        private sealed class Choice
        {
            public string id,field,model;public int count;public bool boolean,invert;
            public Choice(string id,string field,string model,int count,bool boolean=false,bool invert=false)
            {this.id=id;this.field=field;this.model=model;this.count=count;this.boolean=boolean;this.invert=invert;}
        }
        private static readonly Choice[] Choices={
            new Choice("initialPosition","toggleInitialPosition","initialPosition",2),
            new Choice("selectedState","toggleSelectedState","selectedState",2),
            new Choice("autoHide","toggleAutoHide","autoHide",2,true),
            new Choice("autoSelect","toggleAutoSelect","autoSelect",2,true,true),
            new Choice("snap","toggleSnap","snap",3)
        };
        private static Toggle[] Toggles(global::Studio.OptionCtrl c,Choice g)
        {
            var a=(Toggle[])Field(c,g.field);
            if(a==null||a.Length!=g.count||a.Any(x=>x==null))throw new UiCommandException("unsupported_layout","Native Option choice layout mismatch");
            return a;
        }
        private static int Selected(Choice g)
        {
            var v=Field(global::Studio.Studio.optionSystem,g.model);
            return g.boolean?(((bool)v)^g.invert?1:0):(int)v;
        }
        private static int Mask(global::Studio.OptionCtrl c){return ((Camera)Field(Field(c,"cameraControl"),"m_SubCamera")).cullingMask;}
        private static int ExpectedMask()
        {
            var names=new System.Collections.Generic.List<string>();
            if(global::Studio.Studio.Instance.workInfo.visibleAxis)
            {
                if(global::Studio.Studio.optionSystem.selectedState==0)names.Add("Studio/Col");
                names.Add("Studio/Select");
            }
            names.Add("Studio/Route");
            return LayerMask.GetMask(names.ToArray());
        }
        private static object ChoiceState(global::Studio.OptionCtrl c,Choice g)
        {
            var a=Toggles(c,g);
            return new{id=g.id,row=Selected(g),model=Field(global::Studio.Studio.optionSystem,g.model),options=a.Select((t,i)=>new{row=i,name=t.gameObject.name,value=t.isOn,enabled=Enabled(t)}).ToArray(),
                mask=g.id=="selectedState"?(int?)Mask(c):null,expectedMask=g.id=="selectedState"?(int?)ExpectedMask():null};
        }
        private static object SetChoice(global::Studio.OptionCtrl c,UiCommand cmd)
        {
            var g=Choices.FirstOrDefault(x=>x.id==cmd.name);
            if(g==null)throw new UiCommandException("unknown_control","Use discovered Option choice");
            var a=Toggles(c,g);
            if(cmd.row!=Selected(g))throw new UiCommandException("selection_mismatch","Use current native choice row");
            if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<0||cmd.number.Value>=a.Length)
                throw new UiCommandException("invalid_value","Use discovered native choice row");
            var target=(int)cmd.number.Value;
            Demand(Enabled(a[target]));
            if(target!=Selected(g))a[target].isOn=true;
            if(Selected(g)!=target||a.Where(x=>x.isOn).Count()!=1||!a[target].isOn||
                (g.id=="selectedState"&&Mask(c)!=ExpectedMask()))
                throw new UiCommandException("unexpected_readback","Native Option selection/model mismatch");
            return ChoiceState(c,g);
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=global::Studio.Studio.Instance!=null,actions=new[]{"scalars","choices","guideScale","guideDragContext","guideDragAbi","guideSnapState","setGuideMode","dragGuideAxis","snapGuideAxis","setSlider","setInput","setChoice","sections","setSection","routeWidth","setRouteSlider","setRouteInput","nestedChoices","setNestedChoice","fkLine","setFKLine","startFKLineObservation","fkLineObservation","fkLineContext","setAxis","fkColors","fkItemCatalog","fkItemGuides","fkCharacterGuides","fkPalette","openFKColor","setFKColor","closeFKColor"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            if(cmd.action=="fkLineContext")return FKLineContext();
            if(cmd.action=="setAxis"){Demand(!ModalBusy()&&!Palette().visible);return SetAxis(cmd);}
            if(cmd.action=="fkLineObservation")return ReadLineObservation(cmd);
            if(cmd.action=="startFKLineObservation"){Demand(!ModalBusy());return StartLineObservation(cmd);}
            if(cmd.action=="guideDragContext")return DragContext(cmd);
            if(cmd.action=="guideDragAbi")return GuideDragAbi(cmd);
            if(cmd.action=="setGuideMode")return SetGuideMode(cmd);
            if(cmd.action=="guideSnapState")return GuideSnapState(cmd);
            if(cmd.action=="dragGuideAxis"||cmd.action=="snapGuideAxis")return DragAxis(cmd);
            var c=Menu();
            if(cmd.action=="scalars")return Scalars.Select(s=>ScalarState(c,s)).ToArray();
            if(cmd.action=="choices")return Choices.Select(g=>ChoiceState(c,g)).ToArray();
            if(cmd.action=="guideScale")return GuideScale(cmd);
            if(cmd.action=="sections")return Sections.Select(id=>SectionState(c,id)).ToArray();
            if(cmd.action=="routeWidth")return RouteWidthState(c);
            if(cmd.action=="nestedChoices")return new[]{"routeLimit","startupLoad"}.Select(id=>NestedChoice(c,id)).ToArray();
            if(cmd.action=="fkLine")return FKLine(c);
            if(cmd.action=="fkColors")return Enumerable.Range(0,FKColors.Length).Select(i=>ColorState(c,i)).ToArray();
            if(cmd.action=="fkPalette")return FKPalette(c);
            if(cmd.action=="fkItemCatalog")return FKItemCatalog(cmd);
            if(cmd.action=="fkItemGuides")return FKItemGuides(cmd);
            if(cmd.action=="fkCharacterGuides")return FKCharacterGuides(cmd);
            Demand(!ModalBusy());
            if(cmd.action=="openFKColor")return OpenFK(c,cmd);
            if(cmd.action=="setFKColor"||cmd.action=="closeFKColor")return UpdateFK(c,cmd);
            Demand(!Palette().visible);
            if(cmd.action=="setSection")return SetSection(c,cmd);
            if(cmd.action=="setRouteSlider"||cmd.action=="setRouteInput")return SetWidth(c,cmd);
            if(cmd.action=="setNestedChoice")return SetNestedChoice(c,cmd);
            if(cmd.action=="setFKLine")return SetFKLine(c,cmd);
            if(cmd.action=="setSlider"||cmd.action=="setInput")return SetScalar(c,cmd);
            if(cmd.action=="setChoice")return SetChoice(c,cmd);
            throw new UiCommandException("unknown_action","Unknown native Option action");
#else
            throw new UiCommandException("unsupported_game","Native Option adapter is verified for KK only");
#endif
        }
    }
}
