using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeOptionUiAdapter
    {
#if KK
        private const string SnapHarmonyId="KKStudioSocket.NativeOption.GuideSnap";
        private const string SnapKeyOwner="org.njaecha.plugins.studiokeybinds";
        private static readonly float[] SnapSteps={.01f,.1f,1f};
        private sealed class SnapTransaction
        {
            public global::Studio.GuideMove guide;
            public int calls;
        }
        [ThreadStatic] private static SnapTransaction snapTransaction;

        private static MethodInfo SnapKeyMethod()
        {
            var t=DragPluginType(DragKeyType,DragKeyMvid);
            var m=t==null?null:t.GetMethod("IsSnap",DragStatic,null,new[]{typeof(int)},null);
            if(m==null||m.ReturnType!=typeof(bool)||!m.IsStatic||HasPatches(m))
                throw new UiCommandException("unsupported_layout","Exact unmodified StudioKeybinds snap predicate required");
            return m;
        }
        private static MethodInfo SnapAxisMethod()
        {
            return typeof(global::Studio.GuideMove).GetMethod("AxisMove",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,
                null,new[]{typeof(Vector2),typeof(bool).MakeByRefType()},null);
        }
        private static bool SnapPatchSet(MethodInfo axis)
        {
            if(!KnownGuidePatches(axis))return false;
            var p=Harmony.GetPatchInfo(axis);
            return p!=null&&p.Transpilers.Count==1&&p.Transpilers[0].owner==SnapKeyOwner;
        }
        private static global::Studio.GuideMove SnapControl(UiCommand cmd,global::Studio.OCIItem item)
        {
            var a=DragControls(item).OfType<global::Studio.GuideMove>().Where(x=>x.GetInstanceID()==cmd.row).ToArray();
            if(a.Length!=1||a[0].GetType()!=typeof(global::Studio.GuideMove))
                throw new UiCommandException("selection_mismatch","Use exact discovered native move handle row");
            var axis=Convert.ToInt32(Field(a[0],"axis"));
            if(axis<0||axis>2)throw new UiCommandException("unsupported_layout","Snap requires an X/Y/Z axis");
            return a[0];
        }
        private static object GuideSnapState(UiCommand cmd)
        {
            var item=DragItem(cmd);var guide=SnapControl(cmd,item);
            int row=global::Studio.Studio.optionSystem.snap;
            return new{objectId=item.objectInfo.dicKey,handle=guide.GetInstanceID(),row,
                step=row>=0&&row<SnapSteps.Length?(float?)SnapSteps[row]:null,
                ready=(bool)Field(guide,"isSnap"),axis=Convert.ToInt32(Field(guide,"axis")),
                enabled=DragAvailable(guide),idle=DragIdle(item),patchCompatible=SnapPatchSet(SnapAxisMethod())};
        }
        private static float SnapPreflight(UiCommand cmd,global::Studio.OCIItem item,global::Studio.GuideMove guide,MethodInfo axisMethod)
        {
            int row=global::Studio.Studio.optionSystem.snap;
            if(cmd.option!="move"||cmd.parentId!=row||row<0||row>=SnapSteps.Length)
                throw new UiCommandException("selection_mismatch","Confirm current native snap option row in parentId");
            if(!SnapPatchSet(axisMethod)||snapTransaction!=null)
                throw new UiCommandException("unsupported_layout","Exact audited StudioKeybinds AxisMove transpiler required");
            SnapKeyMethod();
            Demand((bool)Field(guide,"isSnap"));
            var model=item.objectInfo.changeAmount;
            if(model.rot.sqrMagnitude>1e-8f||(model.scale-Vector3.one).sqrMagnitude>1e-8f)
                throw new UiCommandException("unsupported_object","Snap verification requires unrotated unit-scale root stock cube");
            var getter=typeof(global::Studio.GuideMove).GetMethod("get_camera",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            if(getter==null||getter.Module.ModuleVersionId!=axisMethod.Module.ModuleVersionId||getter.ReturnType!=typeof(Camera)||HasPatches(getter))
                throw new UiCommandException("unsupported_layout","Exact native move camera getter required");
            var camera=getter.Invoke(guide,null) as Camera;
            if(camera==null)throw new UiCommandException("unsupported_state","Native guide camera missing");
            var projected=camera.transform.TransformVector(cmd.vector[0]*.005f,cmd.vector[1]*.005f,0f);
            int axis=Convert.ToInt32(Field(guide,"axis"));
            if(Math.Abs(projected[axis])<1e-6f)
                throw new UiCommandException("invalid_value","Delta must project nonzero on the exact native snap axis");
            return projected[axis]>0f?SnapSteps[row]:-SnapSteps[row];
        }
        private static IEnumerable<CodeInstruction> SnapTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var list=instructions.ToList();var key=SnapKeyMethod();
            var calls=list.Where(x=>x.opcode==OpCodes.Call&&Equals(x.operand,key)).ToArray();
            if(calls.Length!=1||calls[0].labels.Count!=0||calls[0].blocks.Count!=0)
                throw new InvalidOperationException("Expected a single exact unlabelled StudioKeybinds snap call site");
            int i=list.IndexOf(calls[0]);
            list.Insert(i,new CodeInstruction(OpCodes.Ldarg_0));
            calls[0].operand=typeof(NativeOptionUiAdapter).GetMethod("SnapPredicate",DragStatic);
            return list;
        }
        private static bool SnapPredicate(int key,global::Studio.GuideMove guide)
        {
            var txn=snapTransaction;
            if(txn==null)return (bool)SnapKeyMethod().Invoke(null,new object[]{key});
            if(key!=118||!ReferenceEquals(guide,txn.guide)||++txn.calls!=1)
                throw new UiCommandException("unexpected_readback","Scoped native snap predicate identity mismatch");
            return true;
        }
        private static int InvokeSnap(global::Studio.GuideMove guide,MethodInfo axisMethod,Action invoke)
        {
            var txn=new SnapTransaction{guide=guide};
            var harmony=new Harmony(SnapHarmonyId);
            var original=Harmony.GetPatchInfo(axisMethod);
            if(!SnapPatchSet(axisMethod))throw new UiCommandException("unsupported_layout","Unexpected snap patch inventory");
            var transpiler=typeof(NativeOptionUiAdapter).GetMethod("SnapTranspiler",DragStatic);
            try
            {
                var patch=new HarmonyMethod(transpiler){priority=Priority.Last,after=new[]{SnapKeyOwner}};
                harmony.Patch(axisMethod,transpiler:patch);
                var active=Harmony.GetPatchInfo(axisMethod);
                if(active==null||active.Prefixes.Count!=0||active.Postfixes.Count!=0||active.Finalizers.Count!=0||
                    active.Transpilers.Count!=2||!active.Transpilers.Any(x=>x.owner==SnapKeyOwner&&x.PatchMethod==original.Transpilers[0].PatchMethod)||
                    !active.Transpilers.Any(x=>x.owner==SnapHarmonyId&&x.PatchMethod==transpiler))
                    throw new UiCommandException("unsupported_layout","Scoped snap hook not installed exactly");
                snapTransaction=txn;
                invoke();
                if(txn.calls!=1|| (bool)Field(guide,"isSnap"))
                    throw new UiCommandException("unexpected_readback","Native snap branch did not consume the ready flag");
                return txn.calls;
            }
            finally
            {
                snapTransaction=null;
                var p=Harmony.GetPatchInfo(axisMethod);
                if(p!=null&&p.Transpilers.Any(x=>x.owner==SnapHarmonyId))
                    harmony.Unpatch(axisMethod,HarmonyPatchType.Transpiler,SnapHarmonyId);
                if(!SnapPatchSet(axisMethod))
                    throw new UiCommandException("unexpected_readback","Scoped snap hook cleanup mismatch");
            }
        }
#endif
    }
}
