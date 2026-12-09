using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using Studio;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Native light creation and manipulate panel controls. Never accept asset paths.
    internal sealed class NativeLightingUiAdapter : IUiAdapter
    {
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        public string Id {get{return "nativeLighting";}}
        private static Studio.Studio StudioInstance()
        {
            var s=Studio.Studio.Instance;
            if(s==null||s.treeNodeCtrl==null||Info.Instance==null)
                throw new UiCommandException("plugin_not_ready","Studio lighting unavailable");
            return s;
        }
        public object Describe()
        {
            try{StudioInstance();return new{id=Id,available=true,actions=new[]{"catalog","lights","create","select","state","read","set","reset"}};}
            catch(UiCommandException e){return new{id=Id,available=false,code=e.Code};}
        }
        internal static OCILight Find(int? id)
        {
            ObjectCtrlInfo o;
            var s=StudioInstance();
            if(!id.HasValue||!s.dicObjectCtrl.TryGetValue(id.Value,out o)||!(o is OCILight))
                throw new UiCommandException("object_not_found","Use current native light objectId");
            var l=(OCILight)o;
            if(l.light==null||l.treeNodeObject==null||l.guideObject==null)
                throw new UiCommandException("selection_not_ready","Native light not initialized");
            return l;
        }
        internal static void Select(ObjectCtrlInfo o)
        {
            var tree=StudioInstance().m_TreeNodeCtrl;
            if(o.treeNodeObject==null||o.treeNodeObject.imageSelect==null||tree.selectNodes.Any(n=>n==null||n.imageSelect==null))
                throw new UiCommandException("selection_not_ready","Native tree not ready");
            tree.SelectSingle(o.treeNodeObject,false);
        }
        internal static void OpenManipulate()
        {
            var s=StudioInstance();
            var candidates=Resources.FindObjectsOfTypeAll<RootButtonCtrl>().Where(r=>r!=null&&r.gameObject.activeInHierarchy).ToArray();
            if(candidates.Length!=1)throw new UiCommandException("selection_not_ready","Native root menu not ready");
            var root=candidates[0];var manipulate=Field(root,"manipulate");
            var entries=Field(root,"ciArray") as Array;
            if(entries==null)throw new UiCommandException("unsupported_layout","Native root menu unavailable");
            int index=Array.IndexOf(entries,manipulate);
            if(index<0)throw new UiCommandException("unsupported_layout","Native manipulate tab missing");
            if(root.select!=index)Call(root,"OnClick",new[]{typeof(int)},index);
            if(root.select!=index||!s.manipulatePanelCtrl.active)
                throw new UiCommandException("unexpected_readback","Native manipulate tab did not open");
        }
        private static MPLightCtrl Panel(OCILight l,bool required)
        {
            var panels=Resources.FindObjectsOfTypeAll<MPLightCtrl>().Where(p=>p!=null&&p.active&&p.gameObject.activeInHierarchy&&p.ociLight==l).ToArray();
            if(panels.Length==1)return panels[0];
            if(required)throw new UiCommandException("control_disabled","Select exact light and open native manipulate panel");
            return null;
        }
        private static object Field(object o,string n)
        {
            var f=o.GetType().GetField(n,I);
            if(f==null)throw new UiCommandException("unsupported_layout","Missing native field "+n);
            return f.GetValue(o);
        }
        private static void Call(object o,string n,Type[] ts,params object[] args)
        {
            var m=o.GetType().GetMethod(n,I,null,ts,null);
            if(m==null)throw new UiCommandException("unsupported_layout","Missing native method "+n);
            m.Invoke(o,args);
        }
        private static float[] C(Color c){return new[]{c.r,c.g,c.b,c.a};}
        private static object Read(OCILight l)
        {
            var a=l.light;var i=l.lightInfo;var s=StudioInstance();
            return new {objectId=l.objectInfo.dicKey,assetId=i.no,name=l.treeNodeObject.textName,kind=a.type.ToString(),target=l.lightTarget.ToString(),
                selected=s.treeNodeCtrl.selectObjectCtrl.Contains(l),enabled=a.enabled,intensity=a.intensity,range=a.range,spotAngle=a.spotAngle,
                color=C(a.color),shadows=a.shadows.ToString(),renderMode=a.renderMode.ToString(),
                visible=l.treeNodeObject.visible,guideVisible=l.guideObject.visible,
                saved=new{enabled=i.enable,intensity=i.intensity,range=i.range,spotAngle=i.spotAngle,color=C(i.color),shadow=i.shadow,drawTarget=i.drawTarget}};
        }
        private static object Scalar(MPLightCtrl p,string n)
        {
            var v=Field(p,n);var slider=Field(v,"slider") as Slider;var input=Field(v,"inputField") as InputField;
            return new{visible=slider!=null&&slider.gameObject.activeInHierarchy,min=slider==null?0:slider.minValue,max=slider==null?0:slider.maxValue,
                number=slider==null?0:slider.value,text=input==null?null:input.text};
        }
        private static object State(OCILight l)
        {
            var p=Panel(l,false);
            return new{light=Read(l),panelVisible=p!=null,controls=p==null?null:new{intensity=Scalar(p,"viIntensity"),range=Scalar(p,"viRange"),spotAngle=Scalar(p,"viSpotAngle"),
                enabled=((Toggle)Field(p,"toggleVisible")).isOn,drawTarget=((Toggle)Field(p,"toggleTarget")).isOn,shadow=((Toggle)Field(p,"toggleShadow")).isOn,
                color=C(((Image)Field(p,"imageSample")).color)}};
        }
        private static float Number(UiCommand c,float min,float max)
        {
            if(!c.number.HasValue||double.IsNaN(c.number.Value)||double.IsInfinity(c.number.Value)||c.number.Value<min||c.number.Value>max)
                throw new UiCommandException("invalid_value","Value outside native slider bounds");
            return (float)c.number.Value;
        }
        public object Execute(UiCommand cmd)
        {
            var s=StudioInstance();
            if(cmd.action=="catalog")
            {
                var a=Info.Instance.dicLightLoadInfo.OrderBy(k=>k.Key).ToArray();
                return new{total=a.Length,items=a.Skip(cmd.offset).Take(cmd.limit).Select(k=>new{assetId=k.Key,target=k.Value.target.ToString(),name=k.Value.name}).ToArray()};
            }
            if(cmd.action=="lights")
            {
                var a=s.dicObjectCtrl.Values.OfType<OCILight>().Where(l=>l.light!=null).OrderBy(l=>l.objectInfo.dicKey).ToArray();
                return new{total=a.Length,items=a.Skip(cmd.offset).Take(cmd.limit).Select(Read).ToArray()};
            }
            if(cmd.action=="create")
            {
                int id=(int)Number(cmd,0,10000);
                if(cmd.number.Value!=id||!Info.Instance.dicLightLoadInfo.ContainsKey(id))
                    throw new UiCommandException("asset_not_found","Expected exact native light catalog ID");
                var l=AddObjectLight.Add(id);
                if(l==null||l.light==null)throw new UiCommandException("unexpected_readback","Native light creation failed");
                return Read(l);
            }
            var light=Find(cmd.objectId);
            if(cmd.action=="read")return Read(light);
            if(cmd.action=="state")return State(light);
            if(cmd.action=="select"){Select(light);OpenManipulate();return State(light);}
            if(cmd.action!="set"&&cmd.action!="reset")throw new UiCommandException("unknown_action","Unknown native light action");
            if(s.treeNodeCtrl.selectObjectCtrl.Length!=1||s.treeNodeCtrl.selectObjectCtrl[0]!=light)
                throw new UiCommandException("selection_mismatch","Select exactly one native light first");
            var panel=Panel(light,true);
            if(cmd.option=="color")
            {
                if(cmd.action=="reset")throw new UiCommandException("invalid_value","No native color reset control");
                if(cmd.vector==null||cmd.vector.Length!=4||cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||v<0||v>1))
                    throw new UiCommandException("invalid_value","Expected RGBA 0..1");
                Call(panel,"OnValueChangeColor",new[]{typeof(Color)},new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],cmd.vector[3]));
            }
            else if(new[]{"enabled","drawTarget","shadow"}.Contains(cmd.option))
            {
                if(cmd.action=="reset"||!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean set");
                var toggle=(Toggle)Field(panel,cmd.option=="enabled"?"toggleVisible":cmd.option=="drawTarget"?"toggleTarget":"toggleShadow");
                if(!toggle.isActiveAndEnabled||!toggle.interactable)throw new UiCommandException("control_disabled","Native toggle unavailable");
                toggle.isOn=cmd.value.Value;
            }
            else
            {
                string field;
                switch(cmd.option)
                {
                    case "intensity":field="viIntensity";break;
                    case "range":field="viRange";break;
                    case "spotAngle":field="viSpotAngle";break;
                    default:throw new UiCommandException("invalid_value","Unknown light property");
                }
                var info=Field(panel,field);var slider=(Slider)Field(info,"slider");
                if(!slider.isActiveAndEnabled||!slider.interactable)
                    throw new UiCommandException("control_disabled","Native slider not available for this light type");
                if(cmd.action=="reset")
                {
                    var button=(Button)Field(info,"button");
                    if(!button.isActiveAndEnabled||!button.interactable)throw new UiCommandException("control_disabled","Native reset button unavailable");
                    button.onClick.Invoke();
                }
                else slider.value=Number(cmd,slider.minValue,slider.maxValue);
            }
            return State(light);
        }
    }
}
