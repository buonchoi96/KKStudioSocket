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
        private static bool ExactButton(Button b, object owner, string method)
        {
            return RuntimeDelegates(b).Count(d => object.ReferenceEquals(d.Target, owner) && d.Method.Name == method && d.Method.GetParameters().Length == 0) == 1;
        }
        private static bool ExactName(InputField input, object owner)
        {
            if (input == null) return false;
            var calls = (IList)Field(Field(input.onEndEdit, "m_Calls"), "m_RuntimeCalls");
            int n = 0;
            foreach (var call in calls)
            {
                if (call == null || !call.GetType().IsGenericType || call.GetType().GetGenericTypeDefinition().FullName != "UnityEngine.Events.InvokableCall`1") continue;
                var d = Field(call, "Delegate") as Delegate;
                if (d != null) n += d.GetInvocationList().Count(x => object.ReferenceEquals(x.Target, owner) && x.Method.Name == "OnEndEditName" && x.Method.GetParameters().Length == 1 && x.Method.GetParameters()[0].ParameterType == typeof(string));
            }
            return n == 1;
        }
        private static VoiceControl VoiceOwner(MPCharCtrl ctrl, bool active)
        {
            var v = Field(ctrl, "voiceControl") as VoiceControl;
            Require(v != null, "unsupported_layout", "Native Voice owner unavailable");
            if (active) Require(v.gameObject.activeInHierarchy && (int)Field(ctrl, "select") == 3 && object.ReferenceEquals(Field(v, "m_OCIChar"), Field(ctrl, "m_OCIChar")), "window_closed", "Open exact native Voice root");
            return v;
        }
        private static MonoBehaviour RegistrationOwner(MPCharCtrl ctrl, string option, bool active)
        {
            MonoBehaviour r;
            if (option == "voice") r = Field(VoiceOwner(ctrl, active), "voiceRegistrationList") as VoiceRegistrationList;
            else if (option == "pose") r = Field(Field(ctrl, "poseInfo"), "pauseRegistrationList") as PauseRegistrationList;
            else throw new UiCommandException("invalid_value", "Use voice or pose");
            Require(r != null, "unsupported_layout", "Native registration owner missing");
            if (active) Require(r.gameObject.activeInHierarchy && (option == "voice" || ((int)Field(ctrl,"select") == 1 && (int)Field(ctrl,"kinematic") == 7)) && object.ReferenceEquals(Field(r, option == "voice" ? "<ociChar>k__BackingField" : "m_OCIChar"), Field(ctrl,"m_OCIChar")), "window_closed", "Open exact registration window for selected character");
            return r;
        }
        private static bool KinematicBinding(Button b, MPCharCtrl ctrl, int row)
        {
            if (b == null) return false;
            var e = b.onClick;
            var calls = (IList)Field(Field(e, "m_PersistentCalls"), "m_Calls");
            int n=0;
            for(int i=0;i<e.GetPersistentEventCount();i++)
                if(e.GetPersistentTarget(i)==ctrl && e.GetPersistentMethodName(i)=="OnClickKinematic" && Field(calls[i],"m_Mode").ToString()=="Int" && (int)Field(Field(calls[i],"m_Arguments"),"m_IntArgument")==row)n++;
            return n==1;
        }
        private static object RegistrationRoots(MPCharCtrl ctrl)
        {
            var entries=RootEntries(ctrl);
            var k=(Button[])Field(ctrl,"buttonKinematic");
            Require(entries.Length>3 && k!=null && k.Length>7,"unsupported_layout","Native registration root layout differs");
            return new { selected=(int)Field(ctrl,"select"),kinematic=(int)Field(ctrl,"kinematic"),voiceRow=3,poseRootRow=1,poseRow=7,
                voiceActive=VoiceOwner(ctrl,false).gameObject.activeInHierarchy,voiceRegistrationActive=RegistrationOwner(ctrl,"voice",false).gameObject.activeInHierarchy,poseActive=RegistrationOwner(ctrl,"pose",false).gameObject.activeInHierarchy,
                rootButtons=new[]{1,3}.Select(i=>{var b=(Button)Field(entries.GetValue(i),"button");return new{row=i,bound=RootBinding(b,ctrl,i),enabled=Enabled(b)};}).ToArray(),poseBound=KinematicBinding(k[7],ctrl,7),poseEnabled=Enabled(k[7])};
        }
        private static object OpenRegistrationRoot(MPCharCtrl ctrl,UiCommand cmd)
        {
            Require(cmd.option=="voice" || cmd.option=="pose","invalid_value","Use voice or pose");
            int row=cmd.option=="voice"?3:1;var e=RootEntries(ctrl);
            Require(e.Length>row && cmd.row==row && cmd.number==(int)Field(ctrl,"select"),"selection_mismatch","Use observed current root and exact registration root");
            var b=(Button)Field(e.GetValue(row),"button");
            Require(Enabled(b)&&RootBinding(b,ctrl,row),"control_disabled","Native registration root unavailable");
            if((int)Field(ctrl,"select")!=row)b.onClick.Invoke();
            Require((int)Field(ctrl,"select")==row && Green(b)&&((GameObject)Field(e.GetValue(row),"root")).activeInHierarchy,"unexpected_readback","Native registration root mismatch");
            if(row==3)VoiceOwner(ctrl,true);
            return RegistrationRoots(ctrl);
        }
        private static object OpenPoseRegistration(MPCharCtrl ctrl,UiCommand cmd)
        {
            var k=(Button[])Field(ctrl,"buttonKinematic");
            Require((int)Field(ctrl,"select")==1 && k!=null && k.Length>7 && cmd.row==7 && cmd.number==(int)Field(ctrl,"kinematic"),"selection_mismatch","Use exact current kinematic row and pose row");
            Require(Enabled(k[7]) && KinematicBinding(k[7],ctrl,7),"control_disabled","Native Pose button unavailable");
            if((int)Field(ctrl,"kinematic")!=7)k[7].onClick.Invoke();
            Require((int)Field(ctrl,"kinematic")==7 && Green(k[7]),"unexpected_readback","Native pose selection differs");
            return RegistrationState(ctrl,"pose");
        }
        private static object VoiceState(MPCharCtrl ctrl)
        {
            var v=VoiceOwner(ctrl,true);var o=(OCIChar)Field(ctrl,"m_OCIChar");
            var bottom=(GameObject)Field(v,"objBeneath");var expansion=(Button)Field(v,"buttonExpansion");var repeat=(Button)Field(v,"buttonRepeat");
            var es=(Sprite[])Field(v,"spriteExpansion");var rs=(Sprite[])Field(v,"spriteRepeat");int r=(int)o.voiceRepeat;
            Require(bottom!=null && expansion!=null && expansion.image!=null && repeat!=null && repeat.image!=null && es!=null && es.Length==2 && rs!=null && r>=0 && r<rs.Length,"unsupported_layout","Native voice state layout differs");
            return new{objectId=o.objectInfo.dicKey,expanded=bottom.activeSelf,expansionSpriteMatches=expansion.image.sprite==es[bottom.activeSelf?1:0],repeat=r,repeatCount=rs.Length,repeatSpriteMatches=repeat.image.sprite==rs[r],registrationActive=RegistrationOwner(ctrl,"voice",false).gameObject.activeInHierarchy,rowCount=((IList)Field(v,"listNode")).Count,selected=(int)Field(v,"select"),
                buttons=new[]{"Expansion","Repeat","Save","Play","Stop","PlayAll","StopAll","DeleteAll"}.Select(n=>{var b=(Button)Field(v,"button"+n);return new{option=n.ToLowerInvariant(),row=b==null?0:b.GetInstanceID(),bound=ExactButton(b,v,"OnClick"+n),enabled=Enabled(b)};}).ToArray()};
        }
        private static object ChangeVoice(MPCharCtrl ctrl,UiCommand cmd)
        {
            var v=VoiceOwner(ctrl,true);var o=(OCIChar)Field(ctrl,"m_OCIChar");string method;bool invoke;
            if(cmd.option=="expansion") {method="Expansion";Require(cmd.value.HasValue && cmd.number==(((GameObject)Field(v,"objBeneath")).activeSelf?1:0),"selection_mismatch","Use current expansion state");invoke=cmd.value.Value!=((GameObject)Field(v,"objBeneath")).activeSelf;}
            else if(cmd.option=="repeat") {method="Repeat";Require(cmd.number==(int)o.voiceRepeat && cmd.value==true,"selection_mismatch","Confirm current repeat index and one native cycle");invoke=true;}
            else if(cmd.option=="registration") {method="Save";Require(cmd.value.HasValue && cmd.number==(RegistrationOwner(ctrl,"voice",false).gameObject.activeSelf?1:0),"selection_mismatch","Use current registration visibility");invoke=cmd.value.Value!=RegistrationOwner(ctrl,"voice",false).gameObject.activeSelf;}
            else throw new UiCommandException("invalid_value","Use expansion, repeat or registration");
            var b=(Button)Field(v,"button"+method);
            Require(b!=null && cmd.row==b.GetInstanceID() && ExactButton(b,v,"OnClick"+method),"selection_mismatch","Use exact native button row");
            Require(Enabled(b),"control_disabled","Native voice button unavailable");int old=(int)o.voiceRepeat;
            if(invoke)b.onClick.Invoke();
            if(method=="Expansion")Require(((GameObject)Field(v,"objBeneath")).activeSelf==cmd.value.Value && b.image.sprite==((Sprite[])Field(v,"spriteExpansion"))[cmd.value.Value?1:0],"unexpected_readback","Voice expansion differs");
            if(method=="Repeat")Require((int)o.voiceRepeat==(old+1)%Enum.GetNames(typeof(VoiceCtrl.Repeat)).Length && b.image.sprite==((Sprite[])Field(v,"spriteRepeat"))[(int)o.voiceRepeat],"unexpected_readback","Voice repeat differs");
            if(method=="Save") {Require(RegistrationOwner(ctrl,"voice",false).gameObject.activeInHierarchy==cmd.value.Value,"unexpected_readback","Voice registration visibility differs");if(cmd.value.Value)RegistrationOwner(ctrl,"voice",true);}
            return VoiceState(ctrl);
        }
        private static bool RegistrationCloseEnabled(Button button,Component owner,string option)
        {
            if(button==null||owner==null||!owner.gameObject.activeInHierarchy)return false;
            if(Enabled(button))return ExactButton(button,owner,"OnClickClose");
            if(option!="pose"||owner.GetType()!=typeof(PauseRegistrationList)||!button.IsInteractable()||
                button.onClick.GetPersistentEventCount()!=0)return false;
            var calls=(IList)Field(Field(button.onClick,"m_Calls"),"m_RuntimeCalls");
            var delegates=RuntimeDelegates(button).ToArray();
            if(calls.Count!=1||delegates.Length!=1)return false;
            var d=delegates[0];
            if(!ReferenceEquals(d.Target,owner)||d.Method.DeclaringType!=typeof(PauseRegistrationList)||
                d.Method.Name!="OnClickClose"||d.Method.GetParameters().Length!=0||
                d.Method.Module.ModuleVersionId!=new Guid("24b68f41-fe8c-4fca-8a8e-43730a27bc25"))return false;
            var patches=HarmonyLib.Harmony.GetPatchInfo(d.Method);
            return patches==null||patches.Prefixes.Count+patches.Postfixes.Count+patches.Transpilers.Count+patches.Finalizers.Count==0;
        }
        private static object RegistrationState(MPCharCtrl ctrl,string option)
        {
            var r=RegistrationOwner(ctrl,option,true);var input=(InputField)Field(r,"inputName");var paths=(IList)Field(r,"listPath");var rows=(IDictionary)Field(r,"dicNode");
            Require(input!=null && paths!=null && rows!=null,"unsupported_layout","Native registration controls unavailable");
            return new{option,objectId=((OCIChar)Field(ctrl,"m_OCIChar")).objectInfo.dicKey,active=r.gameObject.activeInHierarchy,rowCount=paths.Count,nodeCount=rows.Count,selected=(int)Field(r,"select"),name=input.text,nameRow=input.GetInstanceID(),nameBound=ExactName(input,r),nameEnabled=input.gameObject.activeInHierarchy && input.IsInteractable(),
                buttons=(option=="voice"?new[]{"Close","Save","Load","Import","Delete"}:new[]{"Close","Save","Load","Delete"}).Select(n=>{var b=(Button)Field(r,"button"+n);return new{option=n.ToLowerInvariant(),row=b==null?0:b.GetInstanceID(),bound=ExactButton(b,r,"OnClick"+n),enabled=Enabled(b),active=b!=null&&b.gameObject.activeInHierarchy,interactable=b!=null&&b.IsInteractable(),apiEnabled=n=="Close"?RegistrationCloseEnabled(b,r,option):Enabled(b)};}).ToArray()};
        }
        private static object SetRegistrationName(MPCharCtrl ctrl,UiCommand cmd)
        {
            var r=RegistrationOwner(ctrl,cmd.option,true);var input=(InputField)Field(r,"inputName");
            Require(input!=null && cmd.row==input.GetInstanceID() && cmd.search==input.text && cmd.name!=null && cmd.name.Length<=80 && !cmd.name.Any(char.IsControl),"selection_mismatch","Use exact input row/current text and bounded desired name");
            Require(input.gameObject.activeInHierarchy && input.IsInteractable() && ExactName(input,r),"control_disabled","Native registration input unavailable");
            input.text=cmd.name;input.onEndEdit.Invoke(input.text);
            Require(input.text==cmd.name && ((Button)Field(r,"buttonSave")).interactable==!string.IsNullOrEmpty(cmd.name),"unexpected_readback","Native registration name/save availability differs");return RegistrationState(ctrl,cmd.option);
        }
        private static object CloseRegistration(MPCharCtrl ctrl,UiCommand cmd)
        {
            var r=RegistrationOwner(ctrl,cmd.option,true);var b=(Button)Field(r,"buttonClose");
            Require(b!=null && cmd.row==b.GetInstanceID() && cmd.value==true && ExactButton(b,r,"OnClickClose"),"selection_mismatch","Confirm exact native Close button");
            Require(RegistrationCloseEnabled(b,r,cmd.option),"control_disabled","Native registration Close unavailable");b.onClick.Invoke();
            Require(!r.gameObject.activeSelf && !r.gameObject.activeInHierarchy,"unexpected_readback","Native registration remained open");return RegistrationRoots(ctrl);
        }
#endif
    }
}
