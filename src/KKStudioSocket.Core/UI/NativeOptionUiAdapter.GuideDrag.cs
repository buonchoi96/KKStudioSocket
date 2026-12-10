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
                snap=global::Studio.Studio.optionSystem.snap,position=DragVector(model.pos),scale=DragVector(model.scale),rotation=DragVector(model.rot),world=DragVector(o.objectItem.transform.position),localScale=DragVector(o.objectItem.transform.localScale),
                controls=a.Where(b=>DragKind(b)!="other").Select(b=>new{row=b.GetInstanceID(),kind=DragKind(b),axis=Convert.ToInt32(Field(b,"axis")),enabled=DragAvailable(b),bound=object.ReferenceEquals(Field(b,"<guideObject>k__BackingField"),o.guideObject)}).ToArray()};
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
            return new{objectId=o.objectInfo.dicKey,methods=ms.Select(DragPatchReport).ToArray(),moveCallbacks=a.OfType<global::Studio.GuideMove>().Select(b=>new{row=b.GetInstanceID(),drag=DragDelegate(Field(b,"onDragAction") as Delegate),end=DragDelegate(Field(b,"onEndDragAction") as Delegate)}).ToArray()};
        }
        private static string[] DragDelegate(Delegate d){return d==null?new string[0]:d.GetInvocationList().Select(x=>x.Method.DeclaringType.FullName+"::"+x.Method.Name).ToArray();}
        private static object SetGuideMode(UiCommand cmd)
        {
            var o=DragItem(cmd);var mgr=global::Studio.GuideObjectManager.Instance;
            if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<0||cmd.number.Value>2||cmd.row!=mgr.mode)
                throw new UiCommandException("selection_mismatch","Confirm current native mode and desired 0/1/2");
            Demand(DragIdle(o)&&!ModalBusy()&&!Palette().visible);
            if(mgr.mode==(int)cmd.number.Value)return DragContext(cmd);
            var scene=AxisScene();var m=typeof(StudioScene).GetMethod("OnClickMode",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{typeof(int)},null);
            var setter=typeof(global::Studio.GuideObjectManager).GetProperty("mode").GetSetMethod();
            if(m==null||setter==null||HasPatches(m)||HasPatches(setter))throw new UiCommandException("unsupported_layout","Known native mode callback required");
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
            Demand(axis>=0&&axis<=2&&mgr.mode==(cmd.option=="move"?0:2)&&DragIdle(o)&&DragAvailable(b0)&&object.ReferenceEquals(Field(b0,"<guideObject>k__BackingField"),o.guideObject)&&global::Studio.Studio.Instance.workInfo.visibleAxis&&!ModalBusy()&&!Palette().visible&&!Input.GetKey(KeyCode.V)&&!Input.GetMouseButton(0));
            var t=b0.GetType();if(t!=typeof(global::Studio.GuideMove)&&t!=typeof(global::Studio.GuideScale))throw new UiCommandException("unsupported_layout","Exact native guide type required");
            var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;var names=new[]{"OnInitializePotentialDrag","OnBeginDrag","OnDrag","OnEndDrag"};
            var methods=names.Select(n=>t.GetMethod(n,flags,null,new[]{typeof(PointerEventData)},null)).ToArray();
            var axisMethod=t.GetMethod("AxisMove",flags,null,cmd.option=="move"?new[]{typeof(Vector2),typeof(bool).MakeByRefType()}:new[]{typeof(Vector2)},null);
            var baseMethods=new[]{"OnBeginDrag","OnDrag","OnEndDrag"}.Select(n=>typeof(global::Studio.GuideBase).GetMethod(n,flags,null,new[]{typeof(PointerEventData)},null)).ToArray();
            if(axisMethod==null||HasPatches(axisMethod)||methods.Concat(baseMethods).Any(m=>m==null||HasPatches(m)))throw new UiCommandException("unsupported_layout","Exact unpatched native drag callbacks required");
            if(EventSystem.current==null)throw new UiCommandException("unsupported_state","Native EventSystem unavailable");
            var pos=model.pos;var scale=model.scale;var rot=model.rot;
            var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,pressPosition=Vector2.zero,position=new Vector2(cmd.vector[0],cmd.vector[1]),delta=new Vector2(cmd.vector[0],cmd.vector[1]),pointerDrag=b0.gameObject};
            bool began=false;
            try
            {
                methods[0].Invoke(b0,new object[]{data});methods[1].Invoke(b0,new object[]{data});began=true;
                if(!object.ReferenceEquals(mgr.operationTarget,o.guideObject)||!(bool)Field(b0,"<isDrag>k__BackingField"))throw new UiCommandException("unexpected_readback","Native drag did not acquire exact target");
                methods[2].Invoke(b0,new object[]{data});
            }
            finally{if(began)methods[3].Invoke(b0,new object[]{data});}
            if(!DragIdle(o)||model.rot!=rot||(cmd.option=="move"?model.scale!=scale:model.pos!=pos))throw new UiCommandException("unexpected_readback","Native drag changed unrelated state or retained ownership");
            return new{state=DragContext(cmd),positionDelta=DragVector(model.pos-pos),scaleDelta=DragVector(model.scale-scale)};
        }
#endif
    }
}
