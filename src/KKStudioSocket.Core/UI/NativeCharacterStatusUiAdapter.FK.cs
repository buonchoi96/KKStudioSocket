using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;
#if KK
using Studio;
#endif
namespace KKStudioSocket.UI
{
    internal sealed partial class NativeCharacterStatusUiAdapter
    {
#if KK
        private static readonly string[] FKNames={"hair","neck","breast","body","rightHand","leftHand","skirt"};
        private static readonly int[] FKMasks={128,256,512,1,32,64,1024};
        private static object FKOwner(MPCharCtrl ctrl)
        {
            var owner=Field(ctrl,"fkInfo");Require(owner!=null&& (int)Field(ctrl,"select")==1 && (int)Field(ctrl,"kinematic")==0 && ((GameObject)Field(owner,"objRoot")).activeInHierarchy && object.ReferenceEquals(Field(owner,"<ociChar>k__BackingField"),Field(ctrl,"m_OCIChar")) && !(bool)Field(owner,"<isUpdateInfo>k__BackingField"),"window_closed","Open exact native FK panel");return owner;
        }
        private static object OpenFKPanel(MPCharCtrl ctrl,UiCommand cmd)
        {
            var k=(Button[])Field(ctrl,"buttonKinematic");Require((int)Field(ctrl,"select")==1&&k!=null&&k.Length>0&&cmd.row==0&&cmd.number==(int)Field(ctrl,"kinematic"),"selection_mismatch","Use exact current kinematic row and FK row 0");
            Require(Enabled(k[0])&&KinematicBinding(k[0],ctrl,0),"control_disabled","Native FK panel unavailable");if((int)Field(ctrl,"kinematic")!=0)k[0].onClick.Invoke();Require((int)Field(ctrl,"kinematic")==0&&Green(k[0]),"unexpected_readback","Native FK panel selection differs");return FKState(ctrl);
        }
        private static void FKAbi()
        {
            var field=typeof(FKCtrl).GetField("parts",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);var parts=field==null?null:field.GetValue(null) as Array;
            Require(parts!=null&&parts.Cast<object>().Select(Convert.ToInt32).SequenceEqual(FKMasks),"unsupported_layout","Native FK masks differ");
        }
        private static MethodInfo FKKinematicMethod()
        {
            return typeof(OCIChar).GetMethod("ActiveKinematicMode",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(OICharInfo.KinematicMode),typeof(bool),typeof(bool)},null);
        }
        private static bool FKKinematicAbi(OCIChar o)
        {
            var m=FKKinematicMethod();if(m==null)return false;
            var p=Harmony.GetPatchInfo(m);if(p==null)return true;
            var pre=new[]{"CameraFrameMask.Koikatu.CameraFrameMask::MaskFramesPatch","KK_Plugins.FKIK+Hooks::ActiveKinematicModePrefix"};
            var post=new[]{"Stiletto.Stiletto::OCIChar_ActiveKinematicModeHook","KKABMX.Core.KKABMX_Core+Hooks::ActiveKinematicModePost","KK_Plugins.FKIK+Hooks::ActiveKinematicModePostfix"};
            Func<Patch,string> key=x=>x.PatchMethod.DeclaringType.FullName+"::"+x.PatchMethod.Name;
            if(p.Transpilers.Count!=0||p.Finalizers.Count!=0||!p.Prefixes.Select(key).OrderBy(x=>x).SequenceEqual(pre.OrderBy(x=>x))||!p.Postfixes.Select(key).OrderBy(x=>x).SequenceEqual(post.OrderBy(x=>x)))return false;
            // Stiletto refreshes all registered heel controllers. Reject foreign owners rather than affect unrelated characters.
            var st=p.Postfixes.Single(x=>key(x)==post[0]).PatchMethod.DeclaringType.Assembly.GetType("Stiletto.StilettoContext");
            var count=st==null?null:st.GetProperty("Count",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            var list=st==null?null:st.GetProperty("HeelInfos",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            if(count==null||list==null)return false;
            var entries=list.GetValue(null,null) as IEnumerable;if(entries==null)return false;
            var snapshot=entries.Cast<object>().ToArray();
            return snapshot.Length==Convert.ToInt32(count.GetValue(null,null))&&snapshot.All(x=>x!=null&&object.ReferenceEquals(Field(x,"chaControl"),o.charInfo));
        }
        private static object FKState(MPCharCtrl ctrl)
        {
            FKAbi();var owner=FKOwner(ctrl);var o=(OCIChar)Field(ctrl,"m_OCIChar");var flags=o.oiCharInfo.activeFK;var groups=(Toggle[])Field(owner,"array");var function=(Toggle)Field(owner,"toggleFunction");var visible=(Toggle)Field(owner,"toggleVisible");var fk=(Behaviour)Field(o,"fkCtrl");
            Require(flags.Length==7&&groups.Length==7&&groups.All(x=>x!=null)&&function!=null&&visible!=null&&fk!=null,"unsupported_layout","Native FK toggle layout differs");
            var bones=(IList)Field(o,"listBones");var summary=Enumerable.Range(0,7).Select(i=>{var a=bones.Cast<object>().Where(b=>{var p=b.GetType().GetProperty("boneGroup");return p!=null&&(Convert.ToInt32(p.GetValue(b,null))&FKMasks[i])!=0;}).ToArray();return new{option=FKNames[i],total=a.Length,active=a.Count(b=>(bool)b.GetType().GetProperty("active").GetValue(b,null))};}).ToArray();
            return new{objectId=o.objectInfo.dicKey,modelKey=PoseModelKey(CapturePoseModel(o)),enabled=o.oiCharInfo.enableFK,ikEnabled=o.oiCharInfo.enableIK,controllerEnabled=fk.enabled,flags=flags.ToArray(),consistent=fk.enabled==o.oiCharInfo.enableFK&&function.isOn==o.oiCharInfo.enableFK&&groups.Select((t,i)=>t.isOn==flags[i]).All(x=>x),kinematicAbi=FKKinematicAbi(o),kinematicPatches=PosePatchReport(FKKinematicMethod()),groups=summary,visibilityControl=new{row=visible.GetInstanceID(),enabled=visible.gameObject.activeInHierarchy&&visible.IsInteractable(),value=visible.isOn},toggles=new[]{function}.Concat(groups).Select((t,i)=>new{option=i==0?"function":FKNames[i-1],row=t.GetInstanceID(),value=t.isOn,bound=ExactIKToggle(t,owner,i==0?"OnChangeValueFunction":"<Init>m__"+(i-1)),enabled=t.gameObject.activeInHierarchy&&t.IsInteractable()}).ToArray()};
        }
        private static object SetFKToggle(MPCharCtrl ctrl,UiCommand cmd)
        {
            FKAbi();var owner=FKOwner(ctrl);var o=(OCIChar)Field(ctrl,"m_OCIChar");var before=CapturePoseModel(o);var flags=o.oiCharInfo.activeFK.ToArray();var ik=o.oiCharInfo.activeIK.ToArray();bool old=o.oiCharInfo.enableFK;
            Require(cmd.itemKey==PoseModelKey(before)&&cmd.value.HasValue,"target_changed","Confirm exact current native model key and desired toggle state");
            var groups=(Toggle[])Field(owner,"array");var function=(Toggle)Field(owner,"toggleFunction");var fk=(Behaviour)Field(o,"fkCtrl");int index=Array.IndexOf(FKNames,cmd.option);bool isFunction=cmd.option=="function";
            Require(flags.Length==7&&groups.Length==7&&(isFunction||index>=0),"invalid_value","Use function or one native FK group");var t=isFunction?function:groups[index];
            Require(t!=null&&cmd.row==t.GetInstanceID()&&cmd.number==(t.isOn?1:0)&&ExactIKToggle(t,owner,isFunction?"OnChangeValueFunction":"<Init>m__"+index),"selection_mismatch","Confirm exact observed FK toggle and previous value");
            Require(t.gameObject.activeInHierarchy&&t.IsInteractable(),"control_disabled","Native FK toggle unavailable");
            Require(!o.oiCharInfo.enableIK&&FKKinematicAbi(o)&&fk!=null&&fk.enabled==old&&function.isOn==old&&groups.Select((x,i)=>x.isOn==flags[i]).All(x=>x),"unsupported_state","FK requires known ABI, consistent native flags and inactive IK");
            if(t.isOn!=cmd.value.Value)t.isOn=cmd.value.Value;if(!isFunction)flags[index]=cmd.value.Value;
            Require(o.oiCharInfo.enableFK==(isFunction?cmd.value.Value:old)&&fk.enabled==o.oiCharInfo.enableFK&&!o.oiCharInfo.enableIK&&o.oiCharInfo.activeIK.SequenceEqual(ik)&&o.oiCharInfo.activeFK.SequenceEqual(flags)&&function.isOn==o.oiCharInfo.enableFK&&groups.Select((x,i)=>x.isOn==flags[i]).All(x=>x),"unexpected_readback","Native FK toggle readback differs");return FKState(ctrl);
        }
#endif
    }
}
