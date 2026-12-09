using System;
using System.Globalization;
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
        private static AnimeControl AnimationOwner(MPCharCtrl ctrl)
        {
            var owner=Field(ctrl,"animeControl") as AnimeControl;
            Require(owner!=null && owner.gameObject.activeInHierarchy && (int)Field(ctrl,"select")==2 && object.ReferenceEquals(Field(owner,"m_ObjectCtrlInfo"),Field(ctrl,"m_OCIChar")) && !(bool)Field(owner,"isUpdateInfo"),"window_closed","Open exact native Animation panel");return owner;
        }
        private static object OpenAnimationPanel(MPCharCtrl ctrl,UiCommand cmd)
        {
            var entries=RootEntries(ctrl);Require(entries.Length>2 && cmd.row==2 && cmd.number==(int)Field(ctrl,"select"),"selection_mismatch","Use current native root and Animation row 2");
            var b=(Button)Field(entries.GetValue(2),"button");Require(Enabled(b)&&RootBinding(b,ctrl,2),"control_disabled","Native Animation root unavailable");
            if((int)Field(ctrl,"select")!=2)b.onClick.Invoke();Require((int)Field(ctrl,"select")==2&&Green(b),"unexpected_readback","Native Animation root selection differs");return AnimationSpeedState(ctrl);
        }
        private static bool AnimationInputBinding(InputField input,AnimeControl owner)
        {
            if(input==null)return false;var calls=(System.Collections.IList)Field(Field(input.onEndEdit,"m_Calls"),"m_RuntimeCalls");int count=0;
            foreach(var call in calls)
            {
                if(call==null||!call.GetType().IsGenericType||call.GetType().GetGenericTypeDefinition().FullName!="UnityEngine.Events.InvokableCall`1")continue;
                var d=Field(call,"Delegate") as Delegate;if(d==null)continue;
                foreach(var x in d.GetInvocationList())if(object.ReferenceEquals(x.Target,owner)&&x.Method.Name=="OnEndEditSpeed"&&x.Method.GetParameters().Length==1&&x.Method.GetParameters()[0].ParameterType==typeof(string))count++;
            }
            return count==1;
        }
        private static Animator NativeBodyAnimator(OCIChar o)
        {
            var anime=Field(o,"charAnimeCtrl");var a=Field(anime,"animator") as Animator;Require(a!=null,"unsupported_state","Native character animator unavailable");return a;
        }
        private static object AnimationSpeedState(MPCharCtrl ctrl)
        {
            var owner=AnimationOwner(ctrl);var o=(OCIChar)Field(ctrl,"m_OCIChar");var input=(InputField)Field(owner,"inputSpeed");var slider=(Slider)Field(owner,"sliderSpeed");var a=NativeBodyAnimator(o);
            Require(input!=null&&slider!=null,"unsupported_layout","Native animation speed controls missing");float speed=o.animeSpeed;
            return new{objectId=o.objectInfo.dicKey,row=input.GetInstanceID(),bound=AnimationInputBinding(input,owner),enabled=input.gameObject.activeInHierarchy&&input.IsInteractable(),speed,slider=slider.value,animatorSpeed=a.speed,normalizedTime=CapturePoseModel(o).Time,consistent=Math.Abs(speed-slider.value)<0.001f&&Math.Abs(speed-a.speed)<0.001f};
        }
        private static object SetAnimationSpeed(MPCharCtrl ctrl,UiCommand cmd)
        {
            var owner=AnimationOwner(ctrl);var o=(OCIChar)Field(ctrl,"m_OCIChar");var input=(InputField)Field(owner,"inputSpeed");var slider=(Slider)Field(owner,"sliderSpeed");var a=NativeBodyAnimator(o);
            Require(input!=null&&slider!=null&&cmd.row==input.GetInstanceID()&&AnimationInputBinding(input,owner)&&cmd.number.HasValue&&Math.Abs(cmd.number.Value-o.animeSpeed)<0.001,"selection_mismatch","Confirm exact live speed input and previous model speed");
            Require(input.gameObject.activeInHierarchy&&input.IsInteractable()&&Math.Abs(slider.value-o.animeSpeed)<0.001f&&Math.Abs(a.speed-o.animeSpeed)<0.001f,"control_disabled","Native speed input unavailable or inconsistent");
            Require(cmd.destination.HasValue&&!double.IsNaN(cmd.destination.Value)&&!double.IsInfinity(cmd.destination.Value)&&cmd.destination.Value>=0&&cmd.destination.Value<=3,"invalid_value","Use native speed in [0,3]");float value=(float)cmd.destination.Value;
            if(Math.Abs(value-o.animeSpeed)>=0.001f)input.onEndEdit.Invoke(value.ToString("R",CultureInfo.CurrentCulture));
            Require(Math.Abs(o.animeSpeed-value)<0.001f&&Math.Abs(slider.value-value)<0.001f&&Math.Abs(a.speed-value)<0.001f,"unexpected_readback","Native animation speed model/slider/animator differs");return AnimationSpeedState(ctrl);
        }
#endif
    }
}
