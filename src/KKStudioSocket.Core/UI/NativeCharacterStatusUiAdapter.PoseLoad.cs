using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using HarmonyLib;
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
        // Only a complete, verified native save from this runtime is eligible for extended-data load.
        // No client-provided trust flag or persisted trust cache.
        private sealed class TrustedPoseSave
        {
            public string Path,Hash,ModelKey;
            public OCIChar Owner;
        }
        private static readonly List<TrustedPoseSave> trustedPoseSaves=new List<TrustedPoseSave>();
        private static void RememberPoseSave(string path,string hash,string modelKey,OCIChar owner)
        {
            trustedPoseSaves.RemoveAll(x=>x.Path.Equals(path,StringComparison.OrdinalIgnoreCase));
            if(trustedPoseSaves.Count>=128)trustedPoseSaves.RemoveAt(0);
            trustedPoseSaves.Add(new TrustedPoseSave{Path=path,Hash=hash,ModelKey=modelKey,Owner=owner});
        }
        private static void RequirePoseLoadAbi(Type plugin)
        {
            var load=typeof(global::Studio.PauseCtrl).GetMethod("Load",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,new[]{typeof(OCIChar),typeof(string)},null);
            Require(load!=null,"unsupported_layout","Native pose Load missing");var patch=Harmony.GetPatchInfo(load);
            Require(patch!=null && patch.Prefixes.Count==3 && patch.Postfixes.Count==0 && patch.Transpilers.Count==0 && patch.Finalizers.Count==0,"unsupported_layout","Unknown native pose Load patch set");
            Require(patch.Prefixes.Count(p=>p.PatchMethod.DeclaringType.FullName==PoseHooksType && p.PatchMethod.DeclaringType.Assembly==plugin.Assembly && p.PatchMethod.Name=="PauseCtrl_Load")==1 && patch.Prefixes.Count(p=>p.PatchMethod.DeclaringType.FullName=="ExtensibleSaveFormat.ExtendedSave+Hooks" && p.PatchMethod.Name=="PauseCtrl_Load")==1 && patch.Prefixes.Count(p=>p.PatchMethod.DeclaringType.FullName=="CameraFrameMask.Koikatu.CameraFrameMask" && p.PatchMethod.Name=="MaskFramesPatch")==1,"unsupported_layout","Unknown native pose Load callbacks");
            var t=typeof(global::Studio.PauseCtrl).GetNestedType("FileInfo",BindingFlags.Public|BindingFlags.NonPublic);
            var fileLoad=t==null?null:t.GetMethod("Load",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(BinaryReader),typeof(int)},null);
            var apply=t==null?null:t.GetMethod("Apply",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(OCIChar)},null);
            Require(fileLoad!=null && apply!=null,"unsupported_layout","Native pose deserialize/apply ABI missing");
            var ext=Harmony.GetPatchInfo(fileLoad);var fix=Harmony.GetPatchInfo(apply);
            Require(ext!=null && ext.Prefixes.Count==0 && ext.Postfixes.Count==1 && ext.Transpilers.Count==0 && ext.Finalizers.Count==0 && ext.Postfixes[0].PatchMethod.DeclaringType.FullName=="ExtensibleSaveFormat.ExtendedSave+Hooks" && ext.Postfixes[0].PatchMethod.Name=="PauseCtrl_FileInfo_Load","unsupported_layout","Unknown pose deserialization patch set");
            Require(fix!=null && fix.Prefixes.Count==1 && fix.Postfixes.Count==1 && fix.Transpilers.Count==0 && fix.Finalizers.Count==0 && fix.Prefixes[0].PatchMethod.DeclaringType.FullName=="IllusionFixes.PoseLoad+Hooks" && fix.Prefixes[0].PatchMethod.Name=="PauseCtrl_FileInfo_Apply" && fix.Postfixes[0].PatchMethod.DeclaringType.FullName=="KK_Plugins.FKIK+Hooks" && fix.Postfixes[0].PatchMethod.Name=="Apply","unsupported_layout","Unknown pose Apply patch set");
        }
        private static void RequirePoseClickLoadAbi()
        {
            var m=typeof(global::Studio.PauseRegistrationList).GetMethod("OnClickLoad",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,Type.EmptyTypes,null);
            Require(m!=null,"unsupported_layout","Native pose Load button callback missing");var p=Harmony.GetPatchInfo(m);
            Require(p!=null && p.Prefixes.Count==0 && p.Postfixes.Count==1 && p.Transpilers.Count==0 && p.Finalizers.Count==0 && p.Postfixes[0].PatchMethod.DeclaringType.FullName=="CharaStateX.Koikatu.AnimationPatch" && p.Postfixes[0].PatchMethod.Name=="PoseLoadPatch","unsupported_layout","Unknown pose Load button patch set");
        }
        private static object PosePatchReport(MethodBase method)
        {
            var p=method==null?null:Harmony.GetPatchInfo(method);
            Func<Patch,string> label=x=>x.PatchMethod.DeclaringType.FullName+"::"+x.PatchMethod.Name+"@"+x.owner;
            return new{prefix=p==null?new string[0]:p.Prefixes.Select(label).ToArray(),postfix=p==null?new string[0]:p.Postfixes.Select(label).ToArray(),transpiler=p==null?new string[0]:p.Transpilers.Select(label).ToArray(),finalizer=p==null?new string[0]:p.Finalizers.Select(label).ToArray()};
        }
        private static bool PoseLoadTrialEnabled()
        {
            return Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_POSE_LOAD")=="1" && (Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_CARD_FIXTURE_ID")??"").StartsWith("KKStudioSocket_Fixture_",StringComparison.Ordinal);
        }
        private static string PoseDifference(PoseModelSnapshot a,PoseModelSnapshot b)
        {
            Func<Dictionary<int,float[]>,Dictionary<int,float[]>,int> count=(x,y)=>x.Count(k=>!y.ContainsKey(k.Key)||!k.Value.SequenceEqual(y[k.Key]))+y.Keys.Count(k=>!x.ContainsKey(k));
            return "anime="+a.Anime.SequenceEqual(b.Anime)+",ikFlags="+a.IK.SequenceEqual(b.IK)+",fkFlags="+a.FK.SequenceEqual(b.FK)+",expression="+a.Expression.SequenceEqual(b.Expression)+",ikDiff="+count(a.IKValues,b.IKValues)+",fkDiff="+count(a.FKValues,b.FKValues)+",timeDelta="+Math.Abs(a.Time-b.Time).ToString("R",System.Globalization.CultureInfo.InvariantCulture);
        }
        private static object PoseLoadAbi(MPCharCtrl ctrl)
        {
            RegistrationOwner(ctrl,"pose",true);var plugin=PoseToolsPluginType();bool supported=false;
            try{if(plugin!=null){RequirePoseLoadAbi(plugin);RequirePoseClickLoadAbi();supported=true;}}catch(UiCommandException){}
            var t=typeof(global::Studio.PauseCtrl).GetNestedType("FileInfo",BindingFlags.Public|BindingFlags.NonPublic);
            return new{supported,trialEnabled=PoseLoadTrialEnabled(),clickLoad=PosePatchReport(typeof(global::Studio.PauseRegistrationList).GetMethod("OnClickLoad",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,Type.EmptyTypes,null)),load=PosePatchReport(typeof(global::Studio.PauseCtrl).GetMethod("Load",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,new[]{typeof(OCIChar),typeof(string)},null)),fileLoad=PosePatchReport(t.GetMethod("Load",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(BinaryReader),typeof(int)},null)),apply=PosePatchReport(t.GetMethod("Apply",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(OCIChar)},null))};
        }
        private static bool PoseAnimeAvailable(int[] ids)
        {
            var info=global::Studio.Info.Instance;var groups=info==null?null:Field(info,"dicAnimeLoadInfo") as IDictionary;
            var categories=groups==null?null:groups[ids[0]] as IDictionary;var items=categories==null?null:categories[ids[1]] as IDictionary;
            return items!=null && items.Contains(ids[2]) && items[ids[2]]!=null;
        }
        private sealed class PendingPoseReadback
        {
            public string Token,OldKey,ExpectedKey,Hash;
            public OCIChar Owner;
            public RegistrationTarget Target;
            public PoseModelSnapshot Expected;
            public int Frame,ExtensionBytes;
            public float Start;
        }
        private static PendingPoseReadback pendingPoseReadback;
        private static object PoseLoadReadback(MPCharCtrl ctrl,UiCommand cmd)
        {
            var p=pendingPoseReadback;Require(p!=null&&cmd.itemKey==p.Token&&object.ReferenceEquals(Field(ctrl,"m_OCIChar"),p.Owner),"selection_mismatch","Use exact pending pose load ticket and character");
            try
            {
                Require(SameRegistrationTarget(p.Target,SelectedRegistration(ctrl,"pose")),"target_changed","Native selected pose changed before readback");
                Require(p.Owner.animeSpeed==0f&&NativeBodyAnimator(p.Owner).speed==0f,"target_changed","Native animation must stay paused until readback");
                var actual=CapturePoseModel(p.Owner);var key=PoseModelKey(actual);int frames=UnityEngine.Time.frameCount-p.Frame;float delta=Math.Abs(actual.Time-p.Expected.Time);
                if(frames>=2&&key==p.ExpectedKey&&delta<=0.001f)
                {
                    pendingPoseReadback=null;return new{pending=false,verified=true,previousModelKey=p.OldKey,modelKey=key,changed=p.OldKey!=key,sha256=p.Hash,extensionBytes=p.ExtensionBytes,frames,timeDelta=delta};
                }
                if(frames>=60||UnityEngine.Time.realtimeSinceStartup-p.Start>5f)throw new UiCommandException("unexpected_readback","Native pose post-frame readback differs: "+PoseDifference(p.Expected,actual));
                return new{pending=true,verified=false,token=p.Token,frames,timeDelta=delta};
            }
            catch{pendingPoseReadback=null;throw;}
        }
        private static object LoadPoseRegistration(MPCharCtrl ctrl,UiCommand cmd)
        {
            Require(PoseLoadTrialEnabled(),"unsupported_control","Pose Load mutation is not verified; available only in explicit runner trial");Require(cmd.option=="pose","invalid_value","Use pose registration");var plugin=PoseToolsPluginType();Require(plugin!=null,"unsupported_control","Known PoseTools Load ABI required");RequirePoseLoadAbi(plugin);RequirePoseClickLoadAbi();
            Require(!UnityEngine.Input.GetKey(UnityEngine.KeyCode.LeftControl) && !UnityEngine.Input.GetKey(UnityEngine.KeyCode.RightControl),"busy","Release Ctrl to avoid pose conversion");RequirePoseClickLoadAbi();var t=ConfirmRegistrationTarget(ctrl,cmd,"Load");var o=(OCIChar)Field(ctrl,"m_OCIChar");Require(GuideObjectManager.Instance.selectObjectKey.SequenceEqual(new[]{o.objectInfo.dicKey}),"selection_mismatch","Exact single guide key required for CharaStateX Load postfix");var before=CapturePoseModel(o);
            Require(o.animeSpeed==0f&&NativeBodyAnimator(o).speed==0f,"unsupported_state","Pause native animation speed before exact pose load verification");
            Require(pendingPoseReadback==null||UnityEngine.Time.realtimeSinceStartup-pendingPoseReadback.Start>5f,"busy","Finish pending native pose readback first");pendingPoseReadback=null;
            string oldKey=PoseModelKey(before);Require(cmd.search==oldKey,"target_changed","Confirm current native target pose model key");
            var trusted=trustedPoseSaves.SingleOrDefault(x=>x.Path.Equals(t.Path,StringComparison.OrdinalIgnoreCase) && x.Hash==t.Hash && object.ReferenceEquals(x.Owner,o));
            Require(trusted!=null,"unsupported_file","Only exact native pose saves verified by this adapter in this runtime on this character can be loaded");
            PoseModelSnapshot expected;int extensionBytes;
            using(var stream=new FileStream(t.Path,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                Require(RegistrationHash(stream)==trusted.Hash,"target_changed","Native saved pose changed");
                bool png=Path.GetExtension(t.Path).Equals(".png",StringComparison.OrdinalIgnoreCase);
                expected=ReadPoseModel(stream,png,t.Name,o.oiCharInfo.sex,out extensionBytes);
                Require(PoseModelKey(expected)==trusted.ModelKey && extensionBytes>0 && extensionBytes<=65536,"unsupported_file","Verified native pose payload differs");
                Require(expected.Anime.SequenceEqual(before.Anime) && PoseAnimeAvailable(expected.Anime),"unsupported_state","Same available native animation required for verified pose load");
                Require(expected.IKValues.Keys.OrderBy(x=>x).SequenceEqual(before.IKValues.Keys.OrderBy(x=>x)) && expected.FKValues.Keys.OrderBy(x=>x).SequenceEqual(before.FKValues.Keys.OrderBy(x=>x)),"unsupported_state","Native pose rig keys differ");
                ((Button)Field(t.Owner,"buttonLoad")).onClick.Invoke();
                var after=CapturePoseModel(o);
                Require(PoseModelKey(after)==trusted.ModelKey,"unexpected_readback","Native loaded base model differs; re-query actual state: "+PoseDifference(expected,after));
                Require(SameRegistrationTarget(t,SelectedRegistration(ctrl,"pose")),"unexpected_readback","Native selected pose changed during Load");
            }
            pendingPoseReadback=new PendingPoseReadback{Token=Guid.NewGuid().ToString("N"),OldKey=oldKey,ExpectedKey=trusted.ModelKey,Hash=t.Hash,Owner=o,Target=t,Expected=expected,Frame=UnityEngine.Time.frameCount,Start=UnityEngine.Time.realtimeSinceStartup,ExtensionBytes=extensionBytes};
            return new{pending=true,verified=false,token=pendingPoseReadback.Token,previousModelKey=oldKey,expectedModelKey=trusted.ModelKey};
        }
#endif
    }
}
