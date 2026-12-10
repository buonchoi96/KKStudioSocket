using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        private const string MapPanelMvid="24b68f41-fe8c-4fca-8a8e-43730a27bc25";
        private sealed class MapPanelContext
        {
            public StudioScene scene;
            public object info;
            public global::Studio.MapCtrl ctrl;
            public Button button;
            public Toggle option;
            public GameObject root;
            public GameObject[] options;
            public int staleOptions;
        }
        private static MapPanelContext ReadMapPanel()
        {
            var scene=Field(Field(Studio(),"m_WorkspaceCtrl"),"studioScene") as StudioScene;
            if(scene==null||!scene.gameObject.activeInHierarchy)
                throw new UiCommandException("window_closed","Exact native StudioScene unavailable");
            var info=Field(scene,"mapInfo");
            var ctrl=Field(info,"mapCtrl") as global::Studio.MapCtrl;
            var button=Field(info,"button") as Button;
            var map=global::Studio.Map.Instance;
            var raw=((IList)Field(map,"lstOption")).Cast<GameObject>().ToArray();
            var options=raw.Where(x=>x!=null).ToArray();
            int stale=raw.Length-options.Length;
            // Native clear can retain destroyed Unity references. Report them only
            // with no loaded map; never treat them as live option controls.
            if(ctrl==null||button==null||options.Select(x=>x.GetInstanceID()).Distinct().Count()!=options.Length||
                (map.mapRoot==null?(map.no!=-1||options.Length!=0):stale!=0))
                throw new UiCommandException("unsupported_layout","Native map panel or option identity missing");
            return new MapPanelContext{scene=scene,info=info,ctrl=ctrl,button=button,option=Field(ctrl,"toggleOption") as Toggle,root=map.mapRoot,options=options,staleOptions=stale};
        }
        private static bool MapActive(MapPanelContext p){return (bool)Field(p.info,"m_Active");}
        private static bool MapUnpatched(Type t,string name,params Type[] args)
        {
            var m=t.GetMethod(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,args,null);
            if(m==null||m.Module.ModuleVersionId!=new Guid(MapPanelMvid))return false;
            var h=Harmony.GetPatchInfo(m);
            return h==null||h.Prefixes.Count+h.Postfixes.Count+h.Transpilers.Count+h.Finalizers.Count==0;
        }
        private static bool MapExactEvent(UnityEventBase e,Component target,string name,Type[] args,int? staticIndex=null)
        {
            if(e==null||target==null)return false;
            var raw=(IList)Field(Field(e,"m_Calls"),"m_RuntimeCalls");
            if(e.GetPersistentEventCount()==0)
            {
                if(staticIndex.HasValue||raw.Count!=1)return false;
                var cb=Field(raw[0],"Delegate") as Delegate;
                if(cb==null||cb.GetInvocationList().Length!=1)return false;
                return ReferenceEquals(cb.Target,target)&&cb.Method.DeclaringType==target.GetType()&&cb.Method.Name==name&&
                    cb.Method.GetParameters().Select(x=>x.ParameterType).SequenceEqual(args);
            }
            if(raw.Count!=0||e.GetPersistentEventCount()!=1||e.GetPersistentTarget(0)!=target||e.GetPersistentMethodName(0)!=name)return false;
            var calls=(IList)Field(Field(e,"m_PersistentCalls"),"m_Calls");
            var mode=Field(calls[0],"m_Mode").ToString();
            if(staticIndex.HasValue)return mode=="Int"&&(int)Field(Field(calls[0],"m_Arguments"),"m_IntArgument")==staticIndex.Value;
            return mode=="EventDefined"||(args.Length==0&&mode=="Void");
        }
        private static bool MapPanelBound(MapPanelContext p){return MapExactEvent(p.button.onClick,p.scene,"OnClickMap",Type.EmptyTypes);}
        private static bool MapOptionBound(MapPanelContext p)
        {
            return p.option!=null&&(MapExactEvent(p.option.onValueChanged,p.ctrl,"<Awake>m__3",new[]{typeof(bool)})||
                MapExactEvent(p.option.onValueChanged,p.ctrl,"OnValueChangedOption",new[]{typeof(bool)}));
        }
        private static bool MapOptionObjectsExact(MapPanelContext p)
        {
            return p.root!=null&&p.options.Length>0&&p.options.All(x=>x.transform.IsChildOf(p.root.transform));
        }
        private static string MapInputText(Selectable b)
        {
            if(b==null||b.GetType().FullName!="TMPro.TMP_InputField")throw new UiCommandException("unsupported_layout","Native TMP map input type mismatch");
            return (string)b.GetType().GetProperty("text").GetValue(b,null);
        }
        private static UnityEventBase MapInputEvent(Selectable b)
        {
            return b.GetType().GetProperty("onEndEdit").GetValue(b,null) as UnityEventBase;
        }
        private static float[] MapVector(Vector3 v){return new[]{v.x,v.y,v.z};}
        private static object MapPanelState(MapPanelContext p)
        {
            var model=Studio().sceneInfo;
            var pos=((Array)Field(p.ctrl,"inputPos")).Cast<Selectable>().ToArray();
            var rot=((Array)Field(p.ctrl,"inputRot")).Cast<Selectable>().ToArray();
            var sun=(Button[])Field(p.ctrl,"buttonSunLight");
            bool exact=MapOptionObjectsExact(p);
            // Map.Reserve ID 23 records the exact children of its resolved
            // pool_mob group. Read that actual common parent, not a guessed label.
            var parents=p.options.Select(x=>x.transform.parent).Distinct().ToArray();
            var pool=model.map==23&&exact&&parents.Length==1&&parents[0]!=null&&
                parents[0].IsChildOf(p.root.transform)?parents[0]:null;
            var autoHide=pool==null?null:pool.GetComponents<Behaviour>().FirstOrDefault(x=>x!=null&&x.GetType().Name=="MobAutoHideComponent");
            return new{map=model.map,loadedId=global::Studio.Map.Instance.no,active=MapActive(p),
                panelVisible=p.ctrl.gameObject.activeInHierarchy,panelSelf=p.ctrl.gameObject.activeSelf,
                button=new{row=p.button.GetInstanceID(),enabled=Enabled(p.button),bound=MapPanelBound(p),green=p.button.image.color==Color.green},
                option=p.option==null?null:new{row=p.option.GetInstanceID(),enabled=Enabled(p.option),bound=MapOptionBound(p),ui=p.option.isOn,model=model.mapOption,
                    count=p.options.Length,staleCount=p.staleOptions,activeCount=p.options.Count(x=>x.activeSelf),hierarchyActiveCount=p.options.Count(x=>x.activeInHierarchy),
                    exactChildren=exact,consistent=exact&&p.option.isOn==model.mapOption&&p.options.All(x=>x.activeSelf==model.mapOption)},
                pool=pool==null?null:new{name=pool.name,children=pool.childCount,autoHidePresent=autoHide!=null,autoHideEnabled=autoHide!=null&&autoHide.enabled,
                    exactOptions=p.options.SequenceEqual(Enumerable.Range(0,pool.childCount).Select(i=>pool.GetChild(i).gameObject))},
                position=MapVector(model.caMap.pos),rotation=MapVector(model.caMap.rot),
                actualPosition=p.root==null?null:MapVector(p.root.transform.localPosition),
                actualRotation=p.root==null?null:MapVector(p.root.transform.localEulerAngles),
                inputs=pos.Select((b,i)=>new{kind="pos",axis=i,row=b.GetInstanceID(),text=MapInputText(b),enabled=Enabled(b),bound=MapExactEvent(MapInputEvent(b),p.ctrl,"OnEndEditPos",new[]{typeof(int)},i)})
                    .Concat(rot.Select((b,i)=>new{kind="rot",axis=i,row=b.GetInstanceID(),text=MapInputText(b),enabled=Enabled(b),bound=MapExactEvent(MapInputEvent(b),p.ctrl,"OnEndEditRot",new[]{typeof(int)},i)})).ToArray(),
                dragControls=MapDragControls(p),undoCompatible=MapUndoPushCompatible(),sun=model.sunLightType,sunRuntime=MapSunRuntimeState(model.sunLightType),sunButtons=sun.Select((b,i)=>new{index=i,row=b.GetInstanceID(),enabled=Enabled(b),green=b.image.color==Color.green,
                    bound=MapExactEvent(b.onClick,p.ctrl,"<Awake>m__"+i,Type.EmptyTypes)}).ToArray()};
        }
        private static void ConfirmMapPanel(UiCommand cmd,MapPanelContext p)
        {
            var m=global::Studio.Map.Instance;
            if(cmd.number!=Studio().sceneInfo.map||m.no!=Studio().sceneInfo.map||m.no<0||p.root==null||
                cmd.objectIds==null||!Studio().dicObjectCtrl.Keys.OrderBy(x=>x).SequenceEqual(cmd.objectIds.OrderBy(x=>x)))
                throw new UiCommandException("selection_mismatch","Confirm exact loaded map ID and complete current scene object IDs");
        }
        private static object SetMapPanel(UiCommand cmd)
        {
            var p=ReadMapPanel();ConfirmMapPanel(cmd,p);
            bool prior=MapActive(p);
            if(!cmd.value.HasValue||cmd.row!=p.button.GetInstanceID()||cmd.parentId!=(prior?1:0)||prior!=p.ctrl.gameObject.activeSelf||
                p.button.image.color!=(prior?Color.green:Color.white))
                throw new UiCommandException("selection_mismatch","Confirm exact native map panel row and current active flag");
            if(!MapPanelBound(p)||!MapUnpatched(typeof(StudioScene),"OnClickMap")||
                !MapUnpatched(p.info.GetType(),"set_active",typeof(bool))||!MapUnpatched(p.info.GetType(),"Update")||
                !MapUnpatched(typeof(global::Studio.MapCtrl),"set_active",typeof(bool))||!MapUnpatched(typeof(global::Studio.MapCtrl),"UpdateUI"))
                throw new UiCommandException("unsupported_layout","Exact unmodified native map panel callback required");
            Demand(Enabled(p.button));
            if(prior!=cmd.value.Value)p.button.onClick.Invoke();
            if(MapActive(p)!=cmd.value.Value||p.ctrl.gameObject.activeSelf!=cmd.value.Value||
                p.ctrl.gameObject.activeInHierarchy!=cmd.value.Value||p.button.image.color!=(cmd.value.Value?Color.green:Color.white))
                throw new UiCommandException("unexpected_readback","Native map panel visibility mismatch");
            return MapPanelState(p);
        }
        private static object SetMapOption(UiCommand cmd)
        {
            var p=ReadMapPanel();ConfirmMapPanel(cmd,p);
            var prior=Studio().sceneInfo.mapOption;
            if(!cmd.value.HasValue||p.option==null||cmd.row!=p.option.GetInstanceID()||cmd.parentId!=(prior?1:0)||
                !MapActive(p)||p.option.isOn!=prior)
                throw new UiCommandException("selection_mismatch","Confirm exact native option toggle and current model flag");
            if(!MapOptionObjectsExact(p)||p.options.Any(x=>x.activeSelf!=prior)||!MapOptionBound(p)||
                !MapUnpatched(typeof(global::Studio.MapCtrl),"OnValueChangedOption",typeof(bool))||
                !MapUnpatched(typeof(global::Studio.Map),"set_visibleOption",typeof(bool)))
                throw new UiCommandException("unsupported_layout","Exact native map option objects and callback required");
            Demand(Enabled(p.option));
            if(prior!=cmd.value.Value)p.option.isOn=cmd.value.Value;
            if(p.option.isOn!=cmd.value.Value||Studio().sceneInfo.mapOption!=cmd.value.Value||p.options.Any(x=>x.activeSelf!=cmd.value.Value))
                throw new UiCommandException("unexpected_readback","Native map option UI/model/child visibility mismatch");
            return MapPanelState(ReadMapPanel());
        }
#endif
    }
}
