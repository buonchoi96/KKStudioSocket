using System;
using System.Collections;
using System.Linq;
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
        private static readonly string[] IKNames={"body","rightLeg","leftLeg","rightHand","leftHand"};
        private static bool ExactIKToggle(Toggle toggle,object owner,string method)
        {
            if(toggle==null)return false;
            var calls=(IList)Field(Field(toggle.onValueChanged,"m_Calls"),"m_RuntimeCalls");int count=0;
            foreach(var call in calls)
            {
                if(call==null||!call.GetType().IsGenericType||call.GetType().GetGenericTypeDefinition().FullName!="UnityEngine.Events.InvokableCall`1")continue;
                var d=Field(call,"Delegate") as Delegate;
                if(d!=null)count+=d.GetInvocationList().Count(x=>object.ReferenceEquals(x.Target,owner)&&x.Method.Name==method&&x.Method.GetParameters().Length==1&&x.Method.GetParameters()[0].ParameterType==typeof(bool));
            }
            return count==1;
        }
        private static object IKOwner(MPCharCtrl ctrl,bool active)
        {
            var owner=Field(ctrl,"ikInfo");Require(owner!=null,"unsupported_layout","Native IK owner missing");
            if(active)Require((int)Field(ctrl,"select")==1 && (int)Field(ctrl,"kinematic")==1 && ((GameObject)Field(owner,"objRoot")).activeInHierarchy && object.ReferenceEquals(Field(owner,"<ociChar>k__BackingField"),Field(ctrl,"m_OCIChar")) && !(bool)Field(owner,"<isUpdateInfo>k__BackingField"),"window_closed","Open native IK panel for exact selected character");
            return owner;
        }
        private static object OpenIKPanel(MPCharCtrl ctrl,UiCommand cmd)
        {
            var k=(Button[])Field(ctrl,"buttonKinematic");Require((int)Field(ctrl,"select")==1&&k!=null&&k.Length>1&&cmd.row==1&&cmd.number==(int)Field(ctrl,"kinematic"),"selection_mismatch","Use exact current kinematic row and IK row 1");
            Require(Enabled(k[1])&&KinematicBinding(k[1],ctrl,1),"control_disabled","Native IK panel unavailable");
            if((int)Field(ctrl,"kinematic")!=1)k[1].onClick.Invoke();
            Require((int)Field(ctrl,"kinematic")==1&&Green(k[1]),"unexpected_readback","Native IK panel selection differs");return IKState(ctrl);
        }
        private static object IKState(MPCharCtrl ctrl)
        {
            var owner=IKOwner(ctrl,true);var o=(OCIChar)Field(ctrl,"m_OCIChar");var flags=o.oiCharInfo.activeIK;var groups=(Toggle[])Field(owner,"array");var function=(Toggle)Field(owner,"toggleFunction");var all=(Toggle)Field(owner,"toggleAll");
            Require(flags.Length==5&&groups.Length==5&&function!=null&&all!=null&&groups.All(x=>x!=null),"unsupported_layout","Native IK toggle layout differs");
            return new{objectId=o.objectInfo.dicKey,modelKey=PoseModelKey(CapturePoseModel(o)),enabled=o.oiCharInfo.enableIK,flags=flags.ToArray(),consistent=function.isOn==o.oiCharInfo.enableIK&&groups.Select((x,i)=>x.isOn==flags[i]).All(x=>x)&&all.isOn==flags.Any(x=>x),
                toggles=new[]{function,all}.Concat(groups).Select((t,i)=>new{option=i==0?"function":i==1?"all":IKNames[i-2],row=t.GetInstanceID(),value=t.isOn,bound=ExactIKToggle(t,owner,i==0?"OnChangeValueFunction":i==1?"OnValueChangedAll":"<Init>m__"+(i-2)),enabled=t.gameObject.activeInHierarchy&&t.IsInteractable()}).ToArray()};
        }
        private static object SetIKToggle(MPCharCtrl ctrl,UiCommand cmd)
        {
            var owner=IKOwner(ctrl,true);var o=(OCIChar)Field(ctrl,"m_OCIChar");var before=CapturePoseModel(o);var flags=o.oiCharInfo.activeIK.ToArray();bool old=o.oiCharInfo.enableIK;
            Require(cmd.itemKey==PoseModelKey(before)&&cmd.value.HasValue,"target_changed","Confirm exact current native model key and desired toggle state");
            var groups=(Toggle[])Field(owner,"array");var function=(Toggle)Field(owner,"toggleFunction");var all=(Toggle)Field(owner,"toggleAll");int index=Array.IndexOf(IKNames,cmd.option);bool isFunction=cmd.option=="function",isAll=cmd.option=="all";
            Require(groups.Length==5&&flags.Length==5&&(isFunction||isAll||index>=0),"invalid_value","Use function, all or one native IK group");
            var t=isFunction?function:isAll?all:groups[index];string method=isFunction?"OnChangeValueFunction":isAll?"OnValueChangedAll":"<Init>m__"+index;
            Require(t!=null&&cmd.row==t.GetInstanceID()&&cmd.number==(t.isOn?1:0)&&ExactIKToggle(t,owner,method),"selection_mismatch","Confirm exact observed native IK toggle and previous value");
            Require(t.gameObject.activeInHierarchy&&t.IsInteractable(),"control_disabled","Native IK toggle unavailable");
            Require(function.isOn==old&&groups.Select((x,i)=>x.isOn==flags[i]).All(x=>x)&&all.isOn==flags.Any(x=>x),"unsupported_state","Native IK UI and model differ");
            if(isAll && cmd.value.Value && t.isOn && !flags.All(x=>x))throw new UiCommandException("unsupported_state","Native master is an any-group indicator; switch it off before enabling all groups");
            if(t.isOn!=cmd.value.Value)t.isOn=cmd.value.Value;
            if(isAll)for(int i=0;i<flags.Length;i++)flags[i]=cmd.value.Value;else if(!isFunction)flags[index]=cmd.value.Value;
            Require(o.oiCharInfo.enableIK==(isFunction?cmd.value.Value:old)&&o.oiCharInfo.activeIK.SequenceEqual(flags)&&function.isOn==o.oiCharInfo.enableIK&&groups.Select((x,i)=>x.isOn==flags[i]).All(x=>x)&&all.isOn==flags.Any(x=>x),"unexpected_readback","Native IK toggle readback differs");
            return IKState(ctrl);
        }
#endif
    }
}
