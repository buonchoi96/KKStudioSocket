using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using KKStudioSocket.Models.Requests;
using UnityEngine;
using UnityEngine.UI;
using Studio;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeSceneUiAdapter
    {
#if KK
        private const string TimestampSaveHarmonyId="KKStudioSocket.NativeScene.TimestampSave";
        private static readonly Guid TimestampSaveMvid=new Guid("24b68f41-fe8c-4fca-8a8e-43730a27bc25");
        private sealed class TimestampTransaction
        {
            public SceneInfo scene;
            public string stage,target,name,temporary;
            public int calls;
            public bool result;
        }
        [ThreadStatic] private static TimestampTransaction timestampTransaction;

        private static MethodInfo TimestampMethod(Type t,string method,params Type[] parameters)
        {
            var m=t.GetMethod(method,I|BindingFlags.DeclaredOnly,null,parameters,null);
            if(m==null||m.Module.ModuleVersionId!=TimestampSaveMvid)
                throw new UiCommandException("unsupported_layout","Unreviewed native scene save ABI: "+method);
            return m;
        }
        private static IEnumerable<KeyValuePair<string,Patch>> TimestampPatches(MethodInfo m)
        {
            var p=Harmony.GetPatchInfo(m);
            if(p==null)yield break;
            foreach(var x in p.Prefixes)yield return new KeyValuePair<string,Patch>("prefix",x);
            foreach(var x in p.Postfixes)yield return new KeyValuePair<string,Patch>("postfix",x);
            foreach(var x in p.Transpilers)yield return new KeyValuePair<string,Patch>("transpiler",x);
            foreach(var x in p.Finalizers)yield return new KeyValuePair<string,Patch>("finalizer",x);
        }
        private static bool TimestampPatchShape(KeyValuePair<string,Patch> entry,string kind,string mvid,string type,string name,Type returns,int argc)
        {
            var m=entry.Value.PatchMethod;
            return entry.Key==kind&&m!=null&&m.IsStatic&&m.Module.ModuleVersionId==new Guid(mvid)&&
                m.DeclaringType.FullName==type&&m.Name==name&&m.ReturnType==returns&&m.GetParameters().Length==argc;
        }
        private static bool TimestampPatchAllowed(MethodInfo original,KeyValuePair<string,Patch> entry)
        {
            if(original.DeclaringType==typeof(SystemButtonCtrl)&&original.Name=="OnClickSave")
                return TimestampPatchShape(entry,"prefix","c1a13c5c-42cd-4c3e-b570-507859b212ee","IllusionFixes.StudioOptimizations","FixSaveButtonSpam",typeof(bool),0)||
                    TimestampPatchShape(entry,"prefix","e15bee72-c724-4370-8ca0-b98b8bc4d764","KK_Plugins.StudioCustomMasking.Hooks","OnClickSave",typeof(void),0);
            if(original.DeclaringType!=typeof(SceneInfo)||original.Name!="Save")return false;
            return TimestampPatchShape(entry,"prefix","963401c4-065c-425a-a4d2-ecddb5510313","BrowserFolders.Studio.SceneFolders+Hooks","SavePrefix",typeof(void),1)||
                TimestampPatchShape(entry,"prefix","caf8630c-01ab-412c-80af-e5d808050703","StudioSceneInitialCameraPlugin.StudioSceneInitialCamera+Hooks","Studio_SceneInfo_Save_Prefix",typeof(void),2)||
                TimestampPatchShape(entry,"postfix","caf8630c-01ab-412c-80af-e5d808050703","StudioSceneInitialCameraPlugin.StudioSceneInitialCamera+Hooks","Studio_SceneInfo_Save_Postfix",typeof(void),2)||
                TimestampPatchShape(entry,"transpiler","b3d37f9d-9f5c-463a-a3bd-f55db044488d","ExtensibleSaveFormat.ExtendedSave+Hooks","SceneInfoSaveTranspiler",typeof(IEnumerable<CodeInstruction>),1)||
                TimestampPatchShape(entry,"transpiler","10408681-455e-47c0-8e7e-3318b9738183","ExtensibleSaveFormat.ExtendedSave+Hooks","SceneInfoSaveTranspiler",typeof(IEnumerable<CodeInstruction>),1)||
                TimestampPatchShape(entry,"prefix","5de8995b-8cfb-4285-b4b6-0f8b86e665fa","Sideloader.AutoResolver.UniversalAutoResolver+Hooks","SavePrefix",typeof(void),0)||
                TimestampPatchShape(entry,"prefix","be90ecca-2146-4f28-9977-beb93d5476c1","Sideloader.AutoResolver.UniversalAutoResolver+Hooks","SavePrefix",typeof(void),0)||
                TimestampPatchShape(entry,"postfix","5de8995b-8cfb-4285-b4b6-0f8b86e665fa","Sideloader.AutoResolver.UniversalAutoResolver+Hooks","SavePostfix",typeof(void),0)||
                TimestampPatchShape(entry,"postfix","be90ecca-2146-4f28-9977-beb93d5476c1","Sideloader.AutoResolver.UniversalAutoResolver+Hooks","SavePostfix",typeof(void),0);
        }
        private static Button[] TimestampButtons(SystemButtonCtrl menu)
        {
            return Resources.FindObjectsOfTypeAll<Button>().Where(b=>b!=null&&b.gameObject.scene.IsValid()&&
                Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Count(i=>b.onClick.GetPersistentTarget(i)==menu&&
                    b.onClick.GetPersistentMethodName(i)=="OnClickSave")==1).ToArray();
        }
        internal static object TimestampSaveState(bool fixture=false)
        {
            var studio=Instance();var menu=fixture?studio.systemButtonCtrl:SystemMenu();
            if(menu==null||!menu.gameObject.scene.IsValid())throw new UiCommandException("plugin_not_ready","Native SystemButtonCtrl unavailable");
            var methods=new[]{TimestampMethod(typeof(SystemButtonCtrl),"OnClickSave"),
                TimestampMethod(typeof(global::Studio.Studio),"SaveScene"),
                TimestampMethod(typeof(SceneInfo),"Save",typeof(string))};
            var buttons=TimestampButtons(menu);
            return new{buttons=buttons.Select(b=>new{row=b.GetInstanceID(),name=b.name,visible=b.gameObject.activeInHierarchy,
                    enabled=b.gameObject.activeInHierarchy&&b.IsInteractable()}).ToArray(),
                paletteVisible=studio.colorPalette.visible,
                methods=methods.Select(m=>new{type=m.DeclaringType.FullName,method=m.Name,
                    patches=TimestampPatches(m).Select(p=>new{kind=p.Key,owner=p.Value.owner,
                        method=p.Value.PatchMethod.DeclaringType.FullName+"."+p.Value.PatchMethod.Name,
                        mvid=p.Value.PatchMethod.Module.ModuleVersionId.ToString(),allowed=TimestampPatchAllowed(m,p)}).ToArray()}).ToArray()};
        }
        private static IEnumerable<CodeInstruction> TimestampSaveTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var list=instructions.ToList();
            var original=TimestampMethod(typeof(SceneInfo),"Save",typeof(string));
            var matches=list.Where(x=>x.opcode==OpCodes.Callvirt&&Equals(x.operand,original)).ToArray();
            if(matches.Length!=1)throw new InvalidOperationException("Native SaveScene serializer call shape changed");
            matches[0].opcode=OpCodes.Call;
            matches[0].operand=typeof(NativeSceneUiAdapter).GetMethod("TimestampSerialize",S);
            return list;
        }
        private static bool TimestampSerialize(SceneInfo scene,string originalPath)
        {
            var t=timestampTransaction;
            if(t==null)return scene.Save(originalPath);
            if(++t.calls!=1||!ReferenceEquals(scene,t.scene))
                throw new UiCommandException("unsupported_layout","Native timestamp save transaction identity mismatch");
            var full=Normalize(originalPath);var name=Path.GetFileName(full);
            DateTime stamp;
            if(!string.Equals(Path.GetDirectoryName(full),Root(),StringComparison.OrdinalIgnoreCase)||
                !DateTime.TryParseExact(name,"yyyy_MMdd_HHmm_ss_fff'.png'",CultureInfo.InvariantCulture,DateTimeStyles.None,out stamp)||
                Math.Abs((DateTime.Now-stamp).TotalSeconds)>10)
                throw new UiCommandException("unsupported_layout","Unexpected native timestamp filename");
            t.name=name;t.temporary=Path.Combine(t.stage,name);
            var final=Path.Combine(t.target,name);
            if(!OrdinaryPath(t.stage)||!OrdinaryDirectory(t.target)||Directory.GetFileSystemEntries(t.stage).Length!=0||
                File.Exists(final)||Directory.Exists(final)||File.Exists(t.temporary)||Directory.Exists(t.temporary))
                throw new UiCommandException("file_exists","Refusing to overwrite native timestamp destination");
            t.result=scene.Save(t.temporary);
            return t.result;
        }
        internal object TimestampSaveFixture(UiCommand cmd,string path,Action callback)
        {
            if(callback==null)throw new UiCommandException("control_disabled","Native fixture callback required");
            if(_saveNoticePending)SaveNotificationState();
            return TimestampSave(cmd,callback,path);
        }
        private object TimestampSave(UiCommand cmd,Action fixtureCallback=null,string fixtureTarget=null)
        {
            if(cmd.value!=true)throw new UiCommandException("confirmation_required","Pass value:true for native timestamped save");
            if(Busy()||Loaded("StudioSceneLoad"))throw new UiCommandException("control_disabled","Close native modal/browser first");
            var studio=Instance();var menu=fixtureCallback==null?SystemMenu():studio.systemButtonCtrl;var palette=studio.colorPalette;
            if(menu==null||!menu.gameObject.scene.IsValid())throw new UiCommandException("plugin_not_ready","Native SystemButtonCtrl unavailable");
            if(palette==null||Manager.Scene.Instance==null)throw new UiCommandException("plugin_not_ready","Native palette/notification unavailable");
            if(cmd.option!=(palette.visible?"palette-open":"palette-closed"))
                throw new UiCommandException("selection_mismatch","Confirm observed palette-open or palette-closed");
            if(fixtureCallback==null)
            {
                var buttons=TimestampButtons(menu);
                if(buttons.Length!=1||cmd.row!=buttons[0].GetInstanceID())
                    throw new UiCommandException("selection_mismatch","Confirm exact native Save button row");
                if(!buttons[0].gameObject.activeInHierarchy||!buttons[0].IsInteractable())
                    throw new UiCommandException("control_disabled","Native Save button not interactable");
            }
            else if(_saveNoticePending||_operationPending||_deleteToken!=null||
                string.IsNullOrEmpty(fixtureTarget)||!OrdinaryDirectory(fixtureTarget)||
                !string.Equals(Path.GetDirectoryName(fixtureTarget),Root(),StringComparison.OrdinalIgnoreCase)||
                !System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(fixtureTarget),"^KKStudioSocket_Fixture_[0-9a-f]{32}$"))
                throw new UiCommandException("control_disabled","Expected idle scoped scene fixture");
            var ids=studio.dicObjectCtrl.Keys.OrderBy(x=>x).ToArray();
            if(cmd.objectIds==null||!cmd.objectIds.OrderBy(x=>x).SequenceEqual(ids))
                throw new UiCommandException("selection_mismatch","Pass complete current scene objectIds");
            var target=fixtureCallback!=null?fixtureTarget:(cmd.itemKey=="root"?Root():Folders().FirstOrDefault(x=>FolderKey(x)==cmd.itemKey));
            if(target==null||!OrdinaryDirectory(target))throw new UiCommandException("folder_not_found","Use root or discovered direct child folder key");
            var callback=TimestampMethod(typeof(SystemButtonCtrl),"OnClickSave");
            var saveScene=TimestampMethod(typeof(global::Studio.Studio),"SaveScene");
            var serialize=TimestampMethod(typeof(SceneInfo),"Save",typeof(string));
            if(timestampTransaction!=null||new[]{callback,saveScene,serialize}.Any(m=>TimestampPatches(m).Any(p=>!TimestampPatchAllowed(m,p))))
                throw new UiCommandException("unsupported_layout","Unreviewed native scene save patch set; inspect timestampSaveState");
            var sprite=Field(menu,"spriteSave") as Sprite;
            if(sprite==null)throw new UiCommandException("unsupported_layout","Native save notification sprite unavailable");
            var stageParent=Path.GetDirectoryName(Root());
            if(!OrdinaryPath(stageParent))throw new UiCommandException("unsupported_folder","Ordinary same-volume studio staging parent required");
            var stage=Path.Combine(stageParent,"KKStudioSocket_Stage_"+Guid.NewGuid().ToString("N"));
            if(Directory.Exists(stage)||File.Exists(stage))throw new UiCommandException("file_exists","Staging directory already exists");
            Directory.CreateDirectory(stage);
            if(!OrdinaryPath(stage)||Directory.GetFileSystemEntries(stage).Length!=0)
                throw new UiCommandException("unsupported_folder","Staging directory must be new and ordinary");
            var t=new TimestampTransaction{scene=studio.sceneInfo,stage=stage,target=target};
            var harmony=new Harmony(TimestampSaveHarmonyId);
            bool paletteBefore=palette.visible;
            try
            {
                var transpiler=typeof(NativeSceneUiAdapter).GetMethod("TimestampSaveTranspiler",S);
                harmony.Patch(saveScene,transpiler:new HarmonyMethod(transpiler));
                var active=TimestampPatches(saveScene).ToArray();
                if(active.Length!=1||active[0].Key!="transpiler"||active[0].Value.owner!=TimestampSaveHarmonyId||
                    active[0].Value.PatchMethod!=transpiler)
                    throw new UiCommandException("unsupported_layout","Scoped timestamp save hook not installed exactly");
                timestampTransaction=t;
                if(fixtureCallback==null)callback.Invoke(menu,null);else fixtureCallback();
                if(t.calls!=1||!t.result||t.temporary==null||!File.Exists(t.temporary)||palette.visible)
                    throw new UiCommandException("unexpected_readback","Native save callback, palette, or serializer readback mismatch");
                var info=new FileInfo(t.temporary);
                if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.Length<=8||
                    Directory.GetFileSystemEntries(stage).Length!=1||!SceneHeader(t.temporary))
                    throw new UiCommandException("save_failed","Unexpected native serializer output; staging evidence preserved");
                if(global::Studio.NotificationScene.spriteMessage!=sprite||global::Studio.NotificationScene.waitTime!=1f)
                    throw new UiCommandException("unexpected_readback","Native save notification request mismatch");
                _saveNoticeSprite=sprite;_saveNoticePending=true;_saveNoticeSeen=false;
                _saveNoticeDeadline=Time.realtimeSinceStartup+15f;
            }
            finally
            {
                timestampTransaction=null;
                if(TimestampPatches(saveScene).Any(p=>p.Value.owner==TimestampSaveHarmonyId))
                    harmony.Unpatch(saveScene,HarmonyPatchType.Transpiler,TimestampSaveHarmonyId);
                if(TimestampPatches(saveScene).Any())
                    throw new UiCommandException("unexpected_readback","Scoped save hook cleanup mismatch");
                if(t.calls==0&&Directory.Exists(stage)&&OrdinaryPath(stage)&&Directory.GetFileSystemEntries(stage).Length==0)
                    Directory.Delete(stage,false);
            }
            var hash=FileHash(t.temporary);var bytes=new FileInfo(t.temporary).Length;
            var publishedName=fixtureCallback==null?t.name:"KKStudioSocket_"+Guid.NewGuid().ToString("N")+".png";
            var destination=Path.Combine(target,publishedName);
            if(!OrdinaryDirectory(target)||!OrdinaryPath(stage))throw new UiCommandException("unsupported_folder","Destination changed during save");
            File.Move(t.temporary,destination);
            Directory.Delete(stage,false);
            if(!File.Exists(destination)||new FileInfo(destination).Length!=bytes||FileHash(destination)!=hash)
                throw new UiCommandException("unexpected_readback","Published timestamped scene differs from staging");
            return new{name=publishedName,folderKey=FolderKey(target),itemKey=SceneKey(destination),sha256=hash,bytes,
                objectCount=ids.Length,nativeSaveCalls=t.calls,paletteBefore,paletteVisible=palette.visible,
                notificationRequested=true,scopedHookRemoved=true};
        }
#endif
    }
}
