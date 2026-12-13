using System;
using System.Linq;
using System.Collections;
using HarmonyLib;
using System.Reflection;
using System.Globalization;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.UI;
using Studio;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Native spot-light panel; use exact live scene identities.
    internal sealed class LightManagerUiAdapter : IUiAdapter
    {
        private const string Guid="keelhauled.lightmanager";
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        public string Id {get{return "lightManager";}}
        private static bool _persistenceFixInstalled;
        internal static void InstallPersistenceFix()
        {
            if(_persistenceFixInstalled)return;
            PluginInfo info;
            if(!Chainloader.PluginInfos.TryGetValue(Guid,out info)||info.Instance==null||
                info.Metadata.Version.ToString()!="1.0.2.1"||info.Instance.GetType().FullName!="LightManager.Koikatu.LightManagerPlugin")return;
            try
            {
                var type=info.Instance.GetType().Assembly.GetType("LightManager.Koikatu.SceneDataController");
                var method=type==null?null:type.GetMethod("OnSceneSave",I,null,Type.EmptyTypes,null);
                if(method==null||method.DeclaringType!=type)throw new InvalidOperationException("Unexpected Light Manager scene save ABI");
                var postfix=typeof(LightManagerUiAdapter).GetMethod("ClearStaleSavedLights",BindingFlags.Static|BindingFlags.NonPublic);
                new Harmony("KKStudioSocket.LightManagerPersistence").Patch(method,postfix:new HarmonyMethod(postfix));
                _persistenceFixInstalled=true;
                KKStudioSocketPlugin.Logger.LogInfo("Installed Light Manager 1.0.2.1 empty-save compatibility fix");
            }
            catch(Exception e){KKStudioSocketPlugin.Logger.LogWarning("Light Manager persistence fix unavailable: "+e.GetBaseException().Message);}
        }
        private static void ClearStaleSavedLights(object __instance)
        {
            // Match the pinned upstream OnSceneSave predicate, without touching valid live trackers or other keys.
            try
            {
                var type=__instance.GetType();var baseType=type.BaseType;
                var id=baseType.GetProperty("ExtendedDataId",I);
                if(id==null||(string)id.GetValue(__instance,null)!=Guid||Studio.Studio.Instance==null)return;
                var trackerType=type.Assembly.GetType("LightManager.Core.TrackTransform");
                var targetKey=trackerType==null?null:trackerType.GetField("targetKey",I);
                if(targetKey==null||targetKey.FieldType!=typeof(int))return;
                var objects=Studio.Studio.Instance.dicObjectCtrl;
                foreach(var light in objects.Values.OfType<OCILight>())
                {
                    if(light.light==null)return;
                    var tracker=light.light.gameObject.GetComponent(trackerType);
                    if(tracker!=null&&objects.ContainsKey((int)targetKey.GetValue(tracker)))return;
                }
                var get=baseType.GetMethod("GetExtendedData",I,null,Type.EmptyTypes,null);
                if(get==null)return;
                var data=get.Invoke(__instance,null);if(data==null)return;
                var field=data.GetType().GetField("data",I);
                var records=field==null?null:field.GetValue(data) as IDictionary;
                if(records==null||!records.Contains("SavedLights"))return;
                var set=baseType.GetMethod("SetExtendedData",I,null,new[]{data.GetType()},null);
                if(set==null)return;
                records.Remove("SavedLights");
                set.Invoke(__instance,new[]{records.Count==0?null:data});
                KKStudioSocketPlugin.Logger.LogInfo("Cleared stale Light Manager SavedLights record");
            }
            catch(Exception e){KKStudioSocketPlugin.Logger.LogWarning("Light Manager empty-save fix failed: "+e.GetBaseException().Message);}
        }

        private static BaseUnityPlugin Plugin()
        {
            PluginInfo p;
            if(!Chainloader.PluginInfos.TryGetValue(Guid,out p)||p.Instance==null)
                throw new UiCommandException("plugin_not_loaded","Light Manager unavailable");
            if(p.Instance.GetType().FullName!="LightManager.Koikatu.LightManagerPlugin"||p.Metadata.Version.ToString()!="1.0.2.1")
                throw new UiCommandException("unsupported_version","Expected Light Manager 1.0.2.1");
            if(!p.Instance.enabled)throw new UiCommandException("plugin_disabled","Plugin disabled");
            return p.Instance;
        }
        private static object Field(object o,string n)
        {
            var f=o.GetType().GetField(n,I);
            if(f==null)throw new UiCommandException("unsupported_layout","Missing native field "+n);
            return f.GetValue(o);
        }
        private static object Manager(BaseUnityPlugin p)
        {
            var t=p.GetType().Assembly.GetType("LightManager.Koikatu.LightManager");
            var m=t==null?null:p.gameObject.GetComponent(t) as Behaviour;
            if(m==null||!m.isActiveAndEnabled||Field(m,"mainPanel")==null||Field(m,"speedField")==null||Field(m,"targetText")==null)
                throw new UiCommandException("plugin_not_ready","Native light manager panel unavailable");
            return m;
        }
        private static Component Tracker(BaseUnityPlugin p,OCILight l)
        {
            var type=p.GetType().Assembly.GetType("LightManager.Core.TrackTransform");
            if(type==null)throw new UiCommandException("unsupported_layout","Native tracker type unavailable");
            return l.light.gameObject.GetComponent(type);
        }
        private static object Read(BaseUnityPlugin p,object m,OCILight l)
        {
            var tr=Tracker(p,l);
            var target=tr==null?null:(Transform)Field(tr,"target");
            var light=l.light.transform;var delta=target==null?Vector3.zero:target.position-light.position;
            var direction=delta.sqrMagnitude>0.000001f?delta.normalized:Vector3.zero;
            ObjectCtrlInfo targetObject;
            bool targetBound=tr!=null&&target!=null&&Studio.Studio.Instance.dicObjectCtrl.TryGetValue((int)Field(tr,"targetKey"),out targetObject)&&
                targetObject is OCIChar&&((OCIChar)targetObject).charInfo!=null&&((OCIChar)targetObject).charInfo.objBody!=null&&
                ((OCIChar)targetObject).charInfo.objBody.transform==target;
            return new{objectId=l.objectInfo.dicKey,kind=l.lightType.ToString(),selected=Studio.Studio.Instance.treeNodeCtrl.selectObjectCtrl.Contains(l),
                panelVisible=((Image)Field(m,"mainPanel")).gameObject.activeInHierarchy,targetText=((Text)Field(m,"targetText")).text,
                speedText=((InputField)Field(m,"speedField")).text,tracking=tr!=null,targetId=tr==null?(int?)null:(int)Field(tr,"targetKey"),
                targetAlive=target!=null,targetBound,rotationSpeed=tr==null?(float?)null:(float)Field(tr,"rotationSpeed"),
                lightPosition=new[]{light.position.x,light.position.y,light.position.z},forward=new[]{light.forward.x,light.forward.y,light.forward.z},
                targetPosition=target==null?null:new[]{target.position.x,target.position.y,target.position.z},
                alignment=target==null||delta.sqrMagnitude<=0.000001f?(float?)null:Vector3.Dot(light.forward,direction)};
        }
        private static void Apply(object m)
        {
            var method=m.GetType().GetMethod("SetTargetsForSelected",I,null,new[]{typeof(Text)},null);
            if(method==null)throw new UiCommandException("unsupported_layout","Native Apply method missing");
            method.Invoke(m,new[]{Field(m,"targetText")});
        }
        private static float Speed(UiCommand cmd)
        {
            if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||cmd.number.Value<0||cmd.number.Value>30)
                throw new UiCommandException("invalid_value","Rotation speed 0..30 required");
            return (float)cmd.number.Value;
        }
        public object Describe()
        {
            try{Manager(Plugin());return new{id=Id,guid=Guid,available=true,actions=new[]{"state","select","read","setSpeed","applyTarget","clearTarget"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
        }
        public object Execute(UiCommand cmd)
        {
            var p=Plugin();var m=Manager(p);var studio=Studio.Studio.Instance;var tree=studio.treeNodeCtrl;
            if(cmd.action=="state")return new{panelVisible=((Image)Field(m,"mainPanel")).gameObject.activeInHierarchy,
                targetText=((Text)Field(m,"targetText")).text,speedText=((InputField)Field(m,"speedField")).text,
                selectedIds=tree.selectObjectCtrl.Select(o=>o.objectInfo.dicKey).ToArray()};
            var l=NativeLightingUiAdapter.Find(cmd.objectId);
            if(cmd.action=="read")return Read(p,m,l);
            if(l.lightType!=LightType.Spot)throw new UiCommandException("unsupported_object","Light Manager requires a spot light");
            if(cmd.action=="select"){NativeLightingUiAdapter.Select(l);NativeLightingUiAdapter.OpenManipulate();return Read(p,m,l);}
            var selected=tree.selectObjectCtrl;
            if(cmd.action=="applyTarget")
            {
                ObjectCtrlInfo o;
                if(!cmd.parentId.HasValue||!studio.dicObjectCtrl.TryGetValue(cmd.parentId.Value,out o)||!(o is OCIChar))
                    throw new UiCommandException("object_not_found","Expected existing native target object");
                if(selected.Length!=2||!selected.Contains(l)||!selected.Contains(o))
                    throw new UiCommandException("selection_mismatch","Select exactly the requested spot light and target first");
                var target=(OCIChar)o;
                if(target.charInfo==null||target.charInfo.objBody==null)
                    throw new UiCommandException("selection_not_ready","Target transform unavailable");
                float? requested=cmd.number.HasValue?(float?)Speed(cmd):null;
                if(requested.HasValue)((InputField)Field(m,"speedField")).text=requested.Value.ToString(CultureInfo.CurrentCulture);
                Apply(m);
                var tr=Tracker(p,l);
                if(tr==null||(int)Field(tr,"targetKey")!=cmd.parentId.Value||(Transform)Field(tr,"target")!=target.charInfo.objBody.transform||
                    (requested.HasValue&&Math.Abs((float)Field(tr,"rotationSpeed")-requested.Value)>.0001f))
                    throw new UiCommandException("unexpected_readback","Native tracker mismatch");
                return Read(p,m,l);
            }
            if(selected.Length!=1||selected[0]!=l)throw new UiCommandException("selection_mismatch","Select exact spot light first");
            if(cmd.action=="clearTarget")
            {
                Apply(m);
                if(Tracker(p,l)!=null)throw new UiCommandException("unexpected_readback","Native tracker remains");
            }
            else if(cmd.action=="setSpeed")
            {
                var tr=Tracker(p,l);
                if(tr==null)throw new UiCommandException("control_disabled","Spot light has no native tracker");
                var n=Speed(cmd);var field=(InputField)Field(m,"speedField");
                field.text=n.ToString(CultureInfo.CurrentCulture);field.onEndEdit.Invoke(field.text);
                if(Math.Abs((float)Field(tr,"rotationSpeed")-n)>.0001)
                    throw new UiCommandException("unexpected_readback","Native tracker speed mismatch");
            }
            else throw new UiCommandException("unknown_action","Unknown native light manager action");
            return Read(p,m,l);
        }
    }
}
