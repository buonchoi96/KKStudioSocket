using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KKStudioSocket.UI
{
    internal sealed partial class BetterSceneLoaderUiAdapter
    {
#if KK
        private static bool SceneBusy()
        {
            return StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress||
                SceneManager.GetSceneByName("StudioExit").isLoaded||
                SceneManager.GetSceneByName("StudioCheck").isLoaded||
                SceneManager.GetSceneByName("StudioNotification").isLoaded||
                SceneManager.GetSceneByName("StudioSceneLoad").isLoaded;
        }
        private static void RequireFixtureScene(UiCommand cmd)
        {
            Demand(!SceneBusy(),"control_disabled","Native scene operation is busy");
            var studio=Studio.Studio.Instance;
            Demand(studio!=null&&studio.sceneInfo!=null&&studio.dicObjectCtrl!=null&&
                studio.sceneInfo.map==-1&&string.IsNullOrEmpty(studio.sceneInfo.background)&&
                string.IsNullOrEmpty(studio.sceneInfo.frame),"control_disabled","Expected disposable empty environment");
            var ids=studio.dicObjectCtrl.Keys.OrderBy(x=>x).ToArray();
            Demand(ids.Length<=8&&cmd.objectIds!=null&&cmd.objectIds.OrderBy(x=>x).SequenceEqual(ids),
                "selection_mismatch","Pass exact current fixture object IDs");
            foreach(var id in ids)
            {
                var item=studio.dicObjectCtrl[id] as Studio.OCIItem;
                Demand(item!=null&&item.itemInfo.group==0&&item.itemInfo.category==0&&item.itemInfo.no==1&&
                    item.treeNodeObject!=null&&item.treeNodeObject.parent==null&&item.treeNodeObject.childCount==0,
                    "control_disabled","Expected stock root Cube fixtures only");
            }
        }
        private static string SelectedFixture(Window w,string path,UiCommand cmd)
        {
            Ready(w,path);
            var files=FixtureFiles(path);
            var rows=Rows(Container(w,path));
            Demand(rows.Count==files.Length&&cmd.row.HasValue&&cmd.row.Value>=0&&cmd.row.Value<rows.Count,
                "selection_mismatch","Exact active fixture row required");
            Demand(!string.IsNullOrEmpty(cmd.itemKey)&&OwnedFile.IsMatch(cmd.itemKey)&&
                !string.IsNullOrEmpty(cmd.name)&&Regex.IsMatch(cmd.name,"^[A-F0-9]{64}$"),
                "invalid_value","Expected fixture filename and SHA256");
            var wanted=Path.Combine(path,cmd.itemKey);
            var file=Array.Find(files,f=>SamePath(f.FullName,wanted));
            Demand(file!=null,"selection_mismatch","Fixture file is absent");
            var selected=GetField(w.GridBase,w.Grid,"currentPath",typeof(string),I) as string;
            var button=GetField(w.GridBase,w.Grid,"currentButton",typeof(Button),I) as Button;
            Demand(SamePath(selected,wanted)&&button==rows[cmd.row.Value]&&button.gameObject.activeInHierarchy&&
                GridField<Image>(w,"optionspanel").transform.parent==button.transform&&
                GridField<Image>(w,"optionspanel").gameObject.activeInHierarchy,
                "selection_mismatch","Hover exact native fixture row before operating");
            string sha;
            using(var fs=file.OpenRead())using(var hasher=SHA256.Create())sha=BitConverter.ToString(hasher.ComputeHash(fs)).Replace("-","");
            Demand(sha==cmd.name,"target_changed","Fixture file content changed");
            Demand(NativeSceneUiAdapter.SceneHeader(wanted),"scene_not_valid","Native scene header is invalid");
            return wanted;
        }
        private static Button OptionButton(Window w,string name)
        {
            var t=GridField<Image>(w,"optionspanel").transform.Find(name);
            var button=t==null?null:t.GetComponent<Button>();
            Demand(button!=null&&button.gameObject.activeInHierarchy&&button.IsInteractable(),
                "control_disabled","Native fixture option unavailable");
            return button;
        }
        private static object FixtureAction(Window w,string path,UiCommand cmd)
        {
            Demand(cmd.value==true,"confirmation_required","Pass value:true for explicit fixture action");
            RequireFixtureScene(cmd);
            string selected=SelectedFixture(w,path,cmd);
            var confirm=GridField<Image>(w,"confirmpanel");
            var button=GetField(w.GridBase,w.Grid,"currentButton",typeof(Button),I) as Button;
            if(cmd.action=="resolveFixtureDelete")
            {
                Demand(confirm.gameObject.activeInHierarchy&&confirm.transform.parent==button.transform&&
                    Setting<bool>(w,"ConfirmDelete").Value,"control_disabled","No active owned delete confirmation");
                Demand(cmd.option=="yes"||cmd.option=="no","invalid_value","Expected yes or no");
                var choice=GridField<Button>(w,cmd.option=="yes"?"yesbutton":"nobutton");
                Demand(choice.gameObject.activeInHierarchy&&choice.IsInteractable()&&choice.transform.parent==confirm.transform,
                    "control_disabled","Native confirmation button unavailable");
                choice.onClick.Invoke();
                Demand(!confirm.gameObject.activeSelf,"unexpected_readback","Native confirmation did not close");
                if(cmd.option=="yes")
                    Demand(!File.Exists(selected)&&!button.gameObject.activeSelf,"unexpected_readback","Native delete did not remove fixture");
                else Demand(File.Exists(selected)&&button.gameObject.activeSelf,"unexpected_readback","Native cancel changed fixture");
            }
            else
            {
                Demand(!confirm.gameObject.activeInHierarchy,"control_disabled","Resolve existing native confirmation first");
                if(cmd.action=="requestFixtureDelete")
                {
                    Demand(Setting<bool>(w,"ConfirmDelete").Value,"control_disabled","Enable explicit native delete confirmation first");
                    OptionButton(w,"DeleteButton").onClick.Invoke();
                    Demand(confirm.gameObject.activeInHierarchy&&confirm.transform.parent==button.transform&&File.Exists(selected),
                        "unexpected_readback","Native delete confirmation did not open");
                }
                else if(cmd.action=="loadFixture")
                    OptionButton(w,"LoadButton").onClick.Invoke();
                else if(cmd.action=="importFixture")
                    OptionButton(w,"ImportButton").onClick.Invoke();
                else throw new UiCommandException("unknown_action","Unsupported fixture operation");
            }
            return FixtureState(w,path);
        }
#endif
    }
}
