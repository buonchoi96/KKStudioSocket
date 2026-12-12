using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeOptionUiAdapter
    {
#if KK
        private static global::Studio.OCIItem DragItem(UiCommand cmd)
        {
            var studio=global::Studio.Studio.Instance;var mgr=global::Studio.GuideObjectManager.Instance;
            global::Studio.ObjectCtrlInfo o;
            if(!cmd.objectId.HasValue||!studio.dicObjectCtrl.TryGetValue(cmd.objectId.Value,out o))throw new UiCommandException("invalid_value","Use exact live item ID");
            var item=o as global::Studio.OCIItem;
            if(item==null||item.itemInfo.group!=0||item.itemInfo.category!=0||item.itemInfo.no!=1||item.treeNodeObject.childCount!=0||item.treeNodeObject.parent!=null||item.guideObject==null||!item.objectItem.activeInHierarchy)
                throw new UiCommandException("unsupported_object","Selected visible root stock leaf cube required");
            var tree=studio.treeNodeCtrl.selectObjectCtrl.ToArray();var guides=mgr.selectObjects??new global::Studio.GuideObject[0];var dict=mgr.selectObjectDictionary;
            if(tree.Length!=1||!object.ReferenceEquals(tree[0],o)||guides.Length!=1||!object.ReferenceEquals(guides[0],o.guideObject)||dict.Count!=1||!dict.ContainsKey(o.objectInfo.dicKey)||!object.ReferenceEquals(dict[o.objectInfo.dicKey],o.objectInfo.changeAmount))
                throw new UiCommandException("selection_mismatch","Require exact sole tree/guide/change amount owner");
            return item;
        }
        private static global::Studio.GuideBase[] DragControls(global::Studio.OCIItem o)
        {
            var a=Field(o.guideObject,"guide") as global::Studio.GuideBase[];
            if(a==null||a.Length>32||a.Any(x=>x==null))throw new UiCommandException("unsupported_layout","Native guide controls unavailable");return a;
        }
        private static string DragKind(global::Studio.GuideBase b){return b is global::Studio.GuideMove?"move":b is global::Studio.GuideScale?"scale":"other";}
        private static bool DragAvailable(global::Studio.GuideBase b)
        {
            var col=Field(b,"collider") as Collider;return b.isActiveAndEnabled&&col!=null&&col.enabled&&b.gameObject.activeInHierarchy;
        }
        private static bool DragIdle(global::Studio.OCIItem o)
        {
            return global::Studio.GuideObjectManager.Instance.operationTarget==null&&DragControls(o).All(b=>!(bool)Field(b,"<isDrag>k__BackingField"));
        }
        private static float[] DragVector(Vector3 v){return new[]{v.x,v.y,v.z};}
        private static object DragContext(UiCommand cmd)
        {
            var o=DragItem(cmd);var a=DragControls(o);var mgr=global::Studio.GuideObjectManager.Instance;var model=o.objectInfo.changeAmount;
            return new{objectId=o.objectInfo.dicKey,mode=mgr.mode,idle=DragIdle(o),axis=global::Studio.Studio.Instance.workInfo.visibleAxis,speed=global::Studio.Studio.optionSystem.manipuleteSpeed,
                snap=global::Studio.Studio.optionSystem.snap,scaleEnabled=o.guideObject.enableScale,position=DragVector(model.pos),scale=DragVector(model.scale),rotation=DragVector(model.rot),world=DragVector(o.objectItem.transform.position),localScale=DragVector(o.objectItem.transform.localScale),
                controls=a.Where(b=>DragKind(b)!="other").Select(b=>new{row=b.GetInstanceID(),kind=DragKind(b),axis=Convert.ToInt32(Field(b,"axis")),enabled=DragAvailable(b),name=b.name,componentEnabled=b.enabled,hierarchyActive=b.gameObject.activeInHierarchy,colliderPresent=Field(b,"collider") is Collider,colliderEnabled=(Field(b,"collider") as Collider)!=null&&((Collider)Field(b,"collider")).enabled,bound=object.ReferenceEquals(Field(b,"<guideObject>k__BackingField"),o.guideObject)}).ToArray()};
        }
        private static object DragPatchReport(MethodBase m)
        {
            if(m==null)return new{available=false};
            var p=HarmonyLib.Harmony.GetPatchInfo(m);
            Func<HarmonyLib.Patch,string> key=x=>x.owner+":"+x.PatchMethod.DeclaringType.FullName+"::"+x.PatchMethod.Name;
            return new{available=true,method=m.DeclaringType.FullName+"::"+m.Name,
                prefixes=p==null?new string[0]:p.Prefixes.Select(key).ToArray(),postfixes=p==null?new string[0]:p.Postfixes.Select(key).ToArray(),
                transpilers=p==null?new string[0]:p.Transpilers.Select(key).ToArray(),finalizers=p==null?new string[0]:p.Finalizers.Select(key).ToArray()};
        }
        private static object GuideDragAbi(UiCommand cmd)
        {
            var o=DragItem(cmd);var a=DragControls(o);var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            var ms=new System.Collections.Generic.List<MethodBase>{typeof(StudioScene).GetMethod("OnClickMode",flags,null,new[]{typeof(int)},null),typeof(global::Studio.GuideObjectManager).GetProperty("mode").GetSetMethod()};
            foreach(var t in new[]{typeof(global::Studio.GuideBase),typeof(global::Studio.GuideMove),typeof(global::Studio.GuideScale)})
            {
                foreach(var n in new[]{"OnInitializePotentialDrag","OnBeginDrag","OnDrag","OnEndDrag"})
                {var m=t.GetMethod(n,flags,null,new[]{typeof(PointerEventData)},null);if(m!=null&&!ms.Contains(m))ms.Add(m);}
                if(t!=typeof(global::Studio.GuideBase))ms.Add(t.GetMethod("AxisMove",flags,null,t==typeof(global::Studio.GuideMove)?new[]{typeof(Vector2),typeof(bool).MakeByRefType()}:new[]{typeof(Vector2)},null));
            }
            var catalog=global::Studio.Info.Instance.dicItemLoadInfo;
            // Catalog metadata only; no asset is instantiated or declared stock by this diagnostic.
            var scaleCandidates=catalog.Where(g=>g.Key>=0&&g.Key<100).OrderBy(g=>g.Key)
                .SelectMany(g=>g.Value.OrderBy(c=>c.Key).SelectMany(c=>c.Value.OrderBy(i=>i.Key)
                .Where(i=>i.Key>=0&&i.Key<10000&&i.Value.isScale).Select(i=>new{group=g.Key,category=c.Key,itemId=i.Key,
                    name=i.Value.name,manifest=i.Value.manifest,bundlePath=i.Value.bundlePath,fileName=i.Value.fileName}))).Take(24).ToArray();
            return new{objectId=o.objectInfo.dicKey,methods=ms.Select(DragPatchReport).ToArray(),scaleCandidates,moveCallbacks=a.OfType<global::Studio.GuideMove>().Select(b=>new{row=b.GetInstanceID(),drag=DragDelegate(Field(b,"onDragAction") as Delegate),end=DragDelegate(Field(b,"onEndDragAction") as Delegate)}).ToArray()};
        }
        private static string[] DragDelegate(Delegate d){return d==null?new string[0]:d.GetInvocationList().Select(x=>x.Method.DeclaringType.FullName+"::"+x.Method.Name).ToArray();}
        // Installed KK ABI audited in single-agent-rev67-guide-installed-il.txt.
        // Keep all patches active; accept only the enumerated callbacks and exact modules.
        private const string DragExtraType="StudioExtraMoveAxis.StudioExtraMoveAxisPlugin";
        private const string DragExtraMvid="aa527322-0531-4bd7-921f-6956eb24a82f";
        private const string DragKeyType="StudioKeybinds.StudioKeybinds";
        private const string DragKeyMvid="85138efa-518c-41f9-85d7-c439ebdfa0c8";
        private const string DragKkusMvid="ff124b89-f861-41f6-977d-21d281cab80d";
        private const string DragKkusR2261Mvid="2b7a2674-dc51-41e5-99e6-f1de94e514e6";
        private const BindingFlags DragStatic=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;

        private static Type DragPluginType(string name,string mvid)
        {
            var matches=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(name,false)).Where(t=>t!=null).ToArray();
            if(matches.Length==0)return null;
            if(matches.Length!=1||matches[0].Module.ModuleVersionId!=new Guid(mvid))
                throw new UiCommandException("unsupported_layout","Unreviewed guide plugin module: "+name);
            return matches[0];
        }
        private static object DragStaticField(Type t,string name)
        {
            var f=t==null?null:t.GetField(name,DragStatic);
            if(f==null)throw new UiCommandException("unsupported_layout","Missing guide plugin state: "+name);
            return f.GetValue(null);
        }
        private static bool DragExtraIdle(global::Studio.GuideBase control)
        {
            var t=DragPluginType(DragExtraType,DragExtraMvid);
            if(t==null)return true;
            var hooks=t.GetNestedType("Hooks",BindingFlags.Public|BindingFlags.NonPublic);
            foreach(var name in new[]{"_customDragActive","_extraGizmoDragActive","_rightDragActive","_extraGizmoShiftRollMode"})
                if(!object.Equals(DragStaticField(t,name),false))return false;
            if(!object.Equals(DragStaticField(hooks,"_locked"),false)||DragStaticField(t,"_rotationUndoSource")!=null)return false;
            if(control==null)return true;
            var root=DragStaticField(t,"_gizmoRoot") as GameObject;
            if(root!=null&&(control.transform.IsChildOf(root.transform)))return false;
            // Installed hook skips its constrained-rotation branch for native x/y/z handles.
            return new[]{"x","y","z"}.Contains(control.name.ToLowerInvariant());
        }
        private static bool DragSnapInactive()
        {
            var t=DragPluginType(DragKeyType,DragKeyMvid);
            if(t==null)return !Input.GetKey(KeyCode.V);
            var m=t.GetMethod("IsSnap",DragStatic,null,new[]{typeof(int)},null);
            if(m==null||m.ReturnType!=typeof(bool)||HasPatches(m))return false;
            return !(bool)m.Invoke(null,new object[]{118});
        }
        private static bool DragPatchMatches(HarmonyLib.Patch p,string owner,string type,string name,string mvid)
        {
            var m=p.PatchMethod;
            return p.owner==owner&&m!=null&&m.DeclaringType!=null&&m.DeclaringType.FullName==type&&
                m.Name==name&&m.Module.ModuleVersionId==new Guid(mvid);
        }
        private static bool KnownGuidePatches(MethodBase m)
        {
            if(m==null)return false;
            if(m.Module.ModuleVersionId!=new Guid("24b68f41-fe8c-4fca-8a8e-43730a27bc25"))return false;
            var p=HarmonyLib.Harmony.GetPatchInfo(m);
            if(p==null||p.Prefixes.Count+p.Postfixes.Count+p.Transpilers.Count+p.Finalizers.Count==0)return true;
            if(p.Finalizers.Count!=0)return false;
            string key=m.DeclaringType.FullName+"::"+m.Name;
            if(key=="Studio.GuideObjectManager::set_mode"||key=="Studio.GuideBase::OnBeginDrag"||
                key=="Studio.GuideBase::OnDrag"||key=="Studio.GuideBase::OnEndDrag")
            {
                string prefix=key.EndsWith("set_mode")?"SetModeHook":key.EndsWith("OnBeginDrag")?"OnBeginDragHook":
                    key.EndsWith("OnEndDrag")?"OnEndDragHook":"OnDragBaseHook";
                bool end=prefix=="OnEndDragHook";
                return p.Transpilers.Count==0&&p.Prefixes.Count==1&&p.Postfixes.Count==(end?1:0)&&
                    DragPatchMatches(p.Prefixes[0],"StudioExtraMoveAxis",DragExtraType+"+Hooks",prefix,DragExtraMvid)&&
                    (!end||DragPatchMatches(p.Postfixes[0],"StudioExtraMoveAxis",DragExtraType+"+Hooks","ConstrainedDragEnd",DragExtraMvid));
            }
            if(p.Prefixes.Count!=0||p.Postfixes.Count!=0||p.Transpilers.Count!=1)return false;
            var transpiler=p.Transpilers[0];
            if(key=="Studio.GuideScale::OnDrag")
                return DragPatchMatches(transpiler,"com.joan6694.illusionplugins.kkus","HSUS.Features.ImprovedTransformOperations+GuideScale_OnDrag_Patches","Transpiler",DragKkusMvid)
                    || DragPatchMatches(transpiler,"com.joan6694.illusionplugins.kkus","HSUS.Features.ImprovedTransformOperations+GuideScale_OnDrag_Patches","Transpiler",DragKkusR2261Mvid);
            if(key=="Studio.GuideMove::AxisMove")
            {
                // The installed Harmony compatibility shim wraps this exact transpiler.
                var pm=transpiler.PatchMethod;
                return DragPluginType(DragKeyType,DragKeyMvid)!=null&&transpiler.owner=="org.njaecha.plugins.studiokeybinds"&&
                    pm!=null&&pm.DeclaringType!=null&&pm.DeclaringType.FullName.StartsWith("DMD<>?",StringComparison.Ordinal)&&
                    pm.Name=="TranspilerWrapper<StudioKeybinds.GuideMovePatch::Transpiler>";
            }
            return false;
        }

        private static object SetGuideMode(UiCommand cmd)
        {
            var o=DragItem(cmd);var mgr=global::Studio.GuideObjectManager.Instance;
            if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<0||cmd.number.Value>2||cmd.row!=mgr.mode)
                throw new UiCommandException("selection_mismatch","Confirm current native mode and desired 0/1/2");
            Demand(DragIdle(o)&&!ModalBusy()&&!Palette().visible&&!Input.GetMouseButton(0)&&!Input.GetMouseButton(1)&&!Input.GetMouseButton(2)&&DragExtraIdle(null));
            if(mgr.mode==(int)cmd.number.Value)return DragContext(cmd);
            var scene=AxisScene();var m=typeof(StudioScene).GetMethod("OnClickMode",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{typeof(int)},null);
            var setter=typeof(global::Studio.GuideObjectManager).GetProperty("mode").GetSetMethod();
            if(!KnownGuidePatches(m)||!KnownGuidePatches(setter))throw new UiCommandException("unsupported_layout","Known native mode callback required");
            if(mgr.mode!=(int)cmd.number.Value)m.Invoke(scene,new object[]{(int)cmd.number.Value});
            if(mgr.mode!=(int)cmd.number.Value)throw new UiCommandException("unexpected_readback","Native mode mismatch");return DragContext(cmd);
        }
        private static object DragAxis(UiCommand cmd)
        {
            var o=DragItem(cmd);var mgr=global::Studio.GuideObjectManager.Instance;var model=o.objectInfo.changeAmount;
            if(!cmd.value.HasValue||!cmd.value.Value||cmd.vector==null||cmd.vector.Length!=2||cmd.vector.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||Math.Abs(x)>12f)||cmd.vector.All(x=>x==0)||!cmd.number.HasValue||!Near((float)cmd.number.Value,global::Studio.Studio.optionSystem.manipuleteSpeed))
                throw new UiCommandException("invalid_value","Confirm observed speed and bounded nonzero native delta");
            var matches=DragControls(o).Where(b=>b.GetInstanceID()==cmd.row&&DragKind(b)==cmd.option).ToArray();
            if(matches.Length!=1)throw new UiCommandException("selection_mismatch","Use exact discovered guide row");
            var b0=matches[0];var axis=Convert.ToInt32(Field(b0,"axis"));
            Demand(axis>=0&&axis<=2&&mgr.mode==(cmd.option=="move"?0:2)&&DragIdle(o)&&DragAvailable(b0)&&object.ReferenceEquals(Field(b0,"<guideObject>k__BackingField"),o.guideObject)&&global::Studio.Studio.Instance.workInfo.visibleAxis&&!ModalBusy()&&!Palette().visible&&!Input.GetMouseButton(0)&&!Input.GetMouseButton(1)&&!Input.GetMouseButton(2)&&DragExtraIdle(b0)&&DragSnapInactive());
            var t=b0.GetType();if(t!=typeof(global::Studio.GuideMove)&&t!=typeof(global::Studio.GuideScale))throw new UiCommandException("unsupported_layout","Exact native guide type required");
            var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;var names=new[]{"OnInitializePotentialDrag","OnBeginDrag","OnDrag","OnEndDrag"};
            var methods=names.Select(n=>t.GetMethod(n,flags,null,new[]{typeof(PointerEventData)},null)).ToArray();
            var axisMethod=t.GetMethod("AxisMove",flags,null,cmd.option=="move"?new[]{typeof(Vector2),typeof(bool).MakeByRefType()}:new[]{typeof(Vector2)},null);
            var baseMethods=new[]{"OnBeginDrag","OnDrag","OnEndDrag"}.Select(n=>typeof(global::Studio.GuideBase).GetMethod(n,flags,null,new[]{typeof(PointerEventData)},null)).ToArray();
            if(!KnownGuidePatches(axisMethod)||methods.Concat(baseMethods).Any(m=>!KnownGuidePatches(m)))throw new UiCommandException("unsupported_layout","Exact audited native drag callback ABI required");
            if(b0 is global::Studio.GuideMove&&(DragDelegate(Field(b0,"onDragAction") as Delegate).Length!=0||DragDelegate(Field(b0,"onEndDragAction") as Delegate).Length!=0))throw new UiCommandException("unsupported_layout","Unexpected guide move delegates");
            if(EventSystem.current==null)throw new UiCommandException("unsupported_state","Native EventSystem unavailable");
            bool snap=cmd.action=="snapGuideAxis";
            var guide=snap?SnapControl(cmd,o):null;
            float expectedSnap=snap?SnapPreflight(cmd,o,guide,axisMethod):0f;
            int snapCalls=0;
            var pos=model.pos;var scale=model.scale;var rot=model.rot;
            var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,pressPosition=Vector2.zero,position=new Vector2(cmd.vector[0],cmd.vector[1]),delta=new Vector2(cmd.vector[0],cmd.vector[1]),pointerDrag=b0.gameObject};
            bool began=false;
            try
            {
                methods[0].Invoke(b0,new object[]{data});methods[1].Invoke(b0,new object[]{data});began=true;
                if(!object.ReferenceEquals(mgr.operationTarget,o.guideObject)||!(bool)Field(b0,"<isDrag>k__BackingField"))throw new UiCommandException("unexpected_readback","Native drag did not acquire exact target");
                if(snap)snapCalls=InvokeSnap(guide,axisMethod,()=>methods[2].Invoke(b0,new object[]{data}));
                else methods[2].Invoke(b0,new object[]{data});
            }
            finally{if(began)methods[3].Invoke(b0,new object[]{data});}
            if(!DragIdle(o)||!DragExtraIdle(b0)||model.rot!=rot||(cmd.option=="move"?model.scale!=scale:model.pos!=pos))throw new UiCommandException("unexpected_readback","Native drag changed unrelated state or retained ownership");
            if(snap)
            {
                var delta=model.pos-pos;var expected=Vector3.zero;expected[axis]=expectedSnap;
                if((delta-expected).sqrMagnitude>1e-6f||snapCalls!=1)
                    throw new UiCommandException("unexpected_readback","Native snap delta mismatch: actual="+delta+" expected="+expected);
                return new{state=DragContext(cmd),positionDelta=DragVector(delta),scaleDelta=DragVector(model.scale-scale),
                    expectedStep=expectedSnap,snapPredicateCalls=snapCalls,scopedHookRemoved=true};
            }
            return new{state=DragContext(cmd),positionDelta=DragVector(model.pos-pos),scaleDelta=DragVector(model.scale-scale)};
        }
#endif
    }
}
