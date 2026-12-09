using System;
using System.Linq;
using System.Collections;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using Studio;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed class StudioCustomMaskingUiAdapter : IUiAdapter
    {
        private const string Guid="com.deathweasel.bepinex.studiocustommasking";
        private const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        public string Id {get{return "studioCustomMasking";}}
        private static Type Plugin()
        {
            PluginInfo p;
            if(!Chainloader.PluginInfos.TryGetValue(Guid,out p)||p.Instance==null)
                throw new UiCommandException("plugin_not_loaded","Studio Custom Masking unavailable");
            if(p.Instance.GetType().FullName!="KK_Plugins.StudioCustomMasking.StudioCustomMasking"||p.Metadata.Version.ToString()!="1.2")
                throw new UiCommandException("unsupported_version","Expected Studio Custom Masking 1.2");
            if(!p.Instance.enabled)throw new UiCommandException("plugin_disabled","Plugin disabled");
            return p.Instance.GetType();
        }
        private static object Controller(Type t)
        {
            var p=t.GetProperty("SceneControllerInstance",S);
            var c=p==null?null:p.GetValue(null,null);
            if(c==null||Studio.Studio.Instance==null||Camera.main==null)
                throw new UiCommandException("plugin_not_ready","Native masking controller not ready");
            return c;
        }
        private static IDictionary Folders(object c)
        {
            var f=c.GetType().GetField("MaskingFolders",I);
            var d=f==null?null:f.GetValue(c) as IDictionary;
            if(d==null)throw new UiCommandException("unsupported_layout","Missing native mask registry");
            return d;
        }
        private static ConfigEntry<T> Entry<T>(Type t,string n)
        {
            var p=t.GetProperty(n,S);var e=p==null?null:p.GetValue(null,null) as ConfigEntry<T>;
            if(e==null)throw new UiCommandException("unsupported_layout","Native masking config missing");
            return e;
        }
        private static object Call(object o,string n,Type[] ts,params object[] args)
        {
            var m=o.GetType().GetMethod(n,I,null,ts,null);
            if(m==null)throw new UiCommandException("unsupported_layout","Missing native mask method "+n);
            return m.Invoke(o,args);
        }
        private static float[] V(Vector3 v){return new[]{v.x,v.y,v.z};}
        private static float[] C(Color v){return new[]{v.r,v.g,v.b,v.a};}
        private static OCIFolder Find(object c,int? id)
        {
            var d=Folders(c);
            var f=id.HasValue&&d.Contains(id.Value)?d[id.Value] as OCIFolder:null;
            ObjectCtrlInfo o;
            if(f==null||f.objectItem==null||f.treeNodeObject==null||
                !Studio.Studio.Instance.dicObjectCtrl.TryGetValue(id.Value,out o)||o!=f)
                throw new UiCommandException("mask_not_found","Expected current native mask ID");
            return f;
        }
        internal static bool IsNativeMask(OCIFolder f)
        {
            if(f==null||f.objectItem==null||f.treeNodeObject==null||f.objectItem.layer!=11||
                f.objectItem.GetComponent<BoxCollider>()==null||!f.guideObject.enableScale)return false;
            try{return ReferenceEquals(Find(Controller(Plugin()),f.objectInfo.dicKey),f);}
            catch(UiCommandException){return false;}
        }
        private static object Row(OCIFolder f)
        {
            var s=Studio.Studio.Instance;ObjectCtrlInfo parent;
            var node=f.treeNodeObject.parent;
            var b=f.objectItem.GetComponent<BoxCollider>();
            var tf=f.objectItem.transform;
            return new{objectId=f.objectInfo.dicKey,name=f.treeNodeObject.textName,parentId=node!=null&&s.dicInfo.TryGetValue(node,out parent)?(int?)parent.objectInfo.dicKey:null,
                parentVisible=node==null?(bool?)null:node.visible,selected=s.treeNodeCtrl.selectNodes.Contains(f.treeNodeObject),
                layer=f.objectItem.layer,collider=b!=null,colliderEnabled=b!=null&&b.enabled,active=f.objectItem.activeInHierarchy,
                size=b==null?null:V(b.size),center=b==null?null:V(b.center),worldPosition=V(tf.position),worldScale=V(tf.lossyScale),
                scaleEnabled=f.guideObject.enableScale};
        }
        private static object State(Type t,object c)
        {
            var f=t.GetField("HideLines",S);
            var draw=t.Assembly.GetType("KK_Plugins.StudioCustomMasking.DrawColliderLines");
            var active=draw!=null?Camera.main.gameObject.GetComponent(draw) as Behaviour:null;
            var parent=Call(c,"GetNonMaskingTreeNodeObject",Type.EmptyTypes) as TreeNodeObject;
            ObjectCtrlInfo o;
            return new{total=Folders(c).Count,addToSelected=Entry<bool>(t,"AddNewMaskToSelected").Value,
                colliderColor=C(Entry<Color>(t,"ColliderColor").Value),hideLines=f!=null&&(bool)f.GetValue(null),lineRenderer=active!=null&&active.isActiveAndEnabled,
                cameraPosition=V(Camera.main.transform.position), cameraControlPosition=V(Studio.Studio.Instance.cameraCtrl.transform.position), candidateParentId=parent!=null&&Studio.Studio.Instance.dicInfo.TryGetValue(parent,out o)?(int?)o.objectInfo.dicKey:null};
        }
        public object Describe()
        {
            try{Controller(Plugin());return new{id=Id,guid=Guid,available=true,actions=new[]{"state","masks","read","select","create","setAddToSelected","setColliderColor"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
        }
        public object Execute(UiCommand cmd)
        {
            var t=Plugin();var c=Controller(t);var s=Studio.Studio.Instance;
            if(cmd.action=="state")return State(t,c);
            if(cmd.action=="masks")
            {
                var ids=Folders(c).Keys.Cast<int>().OrderBy(x=>x).ToArray();
                return new{total=ids.Length,items=ids.Skip(cmd.offset).Take(cmd.limit).Select(id=>Row(Find(c,id))).ToArray()};
            }
            if(cmd.action=="setAddToSelected")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Boolean required");
                Entry<bool>(t,"AddNewMaskToSelected").Value=cmd.value.Value;return State(t,c);
            }
            if(cmd.action=="setColliderColor")
            {
                if(cmd.vector==null||cmd.vector.Length!=4||cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||v<0||v>1))
                    throw new UiCommandException("invalid_value","Expected RGBA 0..1");
                Entry<Color>(t,"ColliderColor").Value=new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],cmd.vector[3]);return State(t,c);
            }
            if(cmd.action=="create")
            {
                // Native button clears UndoRedoManager; caller must explicitly acknowledge.
                if(cmd.value!=true)throw new UiCommandException("confirmation_required","Native create clears scene undo history; pass value:true");
                var tree=s.treeNodeCtrl;
                if(tree.selectNodes.Any(n=>n==null||n.imageSelect==null))
                    throw new UiCommandException("selection_not_ready","Native tree not ready");
                var candidate=Entry<bool>(t,"AddNewMaskToSelected").Value?Call(c,"GetNonMaskingTreeNodeObject",Type.EmptyTypes) as TreeNodeObject:null;
                ObjectCtrlInfo parent;
                int? actual=candidate!=null&&s.dicInfo.TryGetValue(candidate,out parent)?(int?)parent.objectInfo.dicKey:null;
                if(actual!=cmd.parentId)throw new UiCommandException("selection_mismatch","Expected exact native candidate parentId or omitted for root");
                var before=Folders(c).Keys.Cast<int>().ToArray();
                Call(c,"CreateMaskingFolder",Type.EmptyTypes);
                var ids=Folders(c).Keys.Cast<int>().Except(before).ToArray();
                if(ids.Length!=1)throw new UiCommandException("unexpected_readback","Native mask creation failed");
                var f=Find(c,ids[0]);
                if(f.treeNodeObject.parent!=candidate||f.objectItem.GetComponent<BoxCollider>()==null)
                    throw new UiCommandException("unexpected_readback","Native collider or parent mismatch");
                return Row(f);
            }
            var mask=Find(c,cmd.objectId);
            if(cmd.action=="select")NativeLightingUiAdapter.Select(mask);
            else if(cmd.action!="read")throw new UiCommandException("unknown_action","Unknown native mask action");
            return Row(mask);
        }
    }
}
