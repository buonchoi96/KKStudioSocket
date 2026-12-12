using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class BetterSceneLoaderUiAdapter
    {
#if KK
        private static readonly Regex FixtureName=new Regex("^KKStudioSocket_Fixture_[0-9a-f]{32}$");
        private static readonly Regex OwnedFile=new Regex("^KKStudioSocket_[0-9a-f]{32}[.]png$");
        private static string FixturePath(Window w)
        {
            string env=Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE");
            Demand(!string.IsNullOrEmpty(env)&&Path.IsPathRooted(env),"control_disabled","No disposable scene loader fixture configured");
            string path=Path.GetFullPath(env).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            string nativeRoot=Path.GetFullPath(GridField<string>(w,"defaultPath")).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            string expectedRoot=Path.GetFullPath(Path.Combine(BepInEx.Paths.GameRootPath,@"UserData\Studio\scene")).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            Demand(string.Equals(nativeRoot,expectedRoot,StringComparison.OrdinalIgnoreCase)&&
                string.Equals(Path.GetDirectoryName(path),nativeRoot,StringComparison.OrdinalIgnoreCase)&&
                FixtureName.IsMatch(Path.GetFileName(path))&&Directory.Exists(path),
                "control_disabled","Expected runner-owned direct scene fixture directory");
            for(var d=new DirectoryInfo(path);d!=null;d=d.Parent)
                Demand((d.Attributes&FileAttributes.ReparsePoint)==0,"control_disabled","Fixture must not traverse reparse points");
            return path;
        }
        private static FileInfo[] FixtureFiles(string path)
        {
            var d=new DirectoryInfo(path);
            Demand(d.GetDirectories().Length==0,"control_disabled","Unexpected fixture subdirectory");
            var files=d.GetFiles();
            Demand(files.Length<=32,"control_disabled","Fixture contains too many entries");
            foreach(var f in files)
                Demand(OwnedFile.IsMatch(f.Name)&&(f.Attributes&FileAttributes.ReparsePoint)==0&&f.Length>8&&f.Length<=16*1024*1024,
                    "control_disabled","Unexpected fixture entry");
            return files;
        }
        private static bool SamePath(string a,string b)
        {
            return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
        }
        private static int Loading(Window w)
        {
            var type=w.PluginType.Assembly.GetType("BetterSceneLoader.LoadingIcon",false);
            Demand(type!=null,"unsupported_layout","Native loading type unavailable");
            return (int)GetField(type,null,"loadingCount",typeof(int),S);
        }
        private static Dropdown Categories(Window w){return GridField<Dropdown>(w,"category");}
        private static Dropdown Sorting(Window w){return GridField<Dropdown>(w,"sorting");}
        private static string CurrentFolder(Window w){return GridField<string>(w,"currentCategoryFolder");}
        private static int CategoryIndex(Window w,string path,string label)
        {
            var categories=Categories(w);
            var folders=GetField(w.GridBase,w.Grid,"CategoryFolders",null,I) as IDictionary;
            Demand(folders!=null&&folders.Contains(label)&&SamePath(folders[label] as string,path),
                "control_disabled","Exact fixture category is unavailable");
            int index=-1;
            for(int i=0;i<categories.options.Count;i++)
                if(categories.options[i].text==label)
                {
                    Demand(index<0,"unsupported_layout","Duplicate category label");
                    index=i;
                }
            Demand(index>=0,"control_disabled","Fixture category is not in the native dropdown");
            return index;
        }
        private static Image Container(Window w,string path)
        {
            var cache=GetField(w.GridBase,w.Grid,"sceneCache",null,I) as IDictionary;
            Demand(cache!=null,"unsupported_layout","Native scene cache unavailable");
            string actual=CurrentFolder(w);
            Demand(SamePath(actual,path),"control_disabled","Fixture category not selected");
            if(!cache.Contains(actual))return null;
            var entry=cache[actual];
            Demand(entry!=null&&entry.GetType().FullName=="BetterSceneLoader.ImageGrid+CategoryData",
                "unsupported_layout","Unexpected native category data");
            var image=(Image)GetField(entry.GetType(),entry,"Container",typeof(Image),I);
            Demand(image!=null&&image.transform.parent==GridField<ScrollRect>(w,"imagelist").content,
                "unexpected_readback","Native grid container mismatch");
            return image;
        }
        private static List<Button> Rows(Image container)
        {
            var rows=new List<Button>();
            if(container==null)return rows;
            for(int i=0;i<container.transform.childCount;i++)
            {
                var child=container.transform.GetChild(i);
                if(child.name!="ImageButton"||!child.gameObject.activeSelf)continue;
                var button=child.GetComponent<Button>();
                Demand(button!=null&&button.GetComponent<Image>()!=null,"unsupported_layout","Native scene row missing");
                rows.Add(button);
            }
            return rows;
        }
        private static object FixtureState(Window w,string path)
        {
            var selected=SamePath(CurrentFolder(w),path);
            var files=FixtureFiles(path);
            var container=selected?Container(w,path):null;
            var rows=Rows(container);
            int columns=0;
            if(container!=null)
            {
                var layoutType=w.PluginType.Assembly.GetType("BetterSceneLoader.AutoGridLayout",false);
                Demand(layoutType!=null,"unsupported_layout","Native layout type unavailable");
                var layout=container.GetComponent(layoutType);
                Demand(layout!=null,"unexpected_readback","Native grid layout unavailable");
                columns=(int)GetField(layoutType,layout,"m_Column",typeof(int),I);
            }
            var sort=Sorting(w);
            int loading=Loading(w);
            string current=GetField(w.GridBase,w.Grid,"currentPath",typeof(string),I) as string;
            bool ownedSelection=selected&&!string.IsNullOrEmpty(current)&&SamePath(Path.GetDirectoryName(current),path)&&
                OwnedFile.IsMatch(Path.GetFileName(current));
            return new{open=w.Open,selected,busy=SceneBusy(),rootSelected=SamePath(CurrentFolder(w),GridField<string>(w,"defaultPath")),
                loading,fileCount=files.Length,rowCount=rows.Count,gridActive=container!=null&&container.gameObject.activeInHierarchy,
                columns,sort=selected&&sort.value>=0&&sort.value<sort.options.Count?sort.options[sort.value].text:null,
                selectedName=ownedSelection?Path.GetFileName(current):null,
                optionsVisible=selected&&GridField<Image>(w,"optionspanel").gameObject.activeInHierarchy,
                confirmationVisible=selected&&GridField<Image>(w,"confirmpanel").gameObject.activeInHierarchy,
                infoVisible=selected&&GridField<Image>(w,"infopanel").gameObject.activeInHierarchy};
        }
        private static void Ready(Window w,string path)
        {
            RequireOpen(w);
            Demand(SamePath(CurrentFolder(w),path),"control_disabled","Select the owned fixture category first");
            var container=Container(w,path);
            Demand(Loading(w)==0&&container!=null&&container.gameObject.activeInHierarchy,
                "plugin_not_ready","Native fixture grid is still loading");
        }
        private static object ScrollState(Window w,string path)
        {
            Ready(w,path);
            var scroll=GridField<ScrollRect>(w,"imagelist");
            Demand(scroll.content!=null&&scroll.viewport!=null&&scroll.vertical&&scroll.isActiveAndEnabled,
                "control_disabled","Native fixture scroll is unavailable");
            float content=scroll.content.rect.height,viewport=scroll.viewport.rect.height;
            return new{position=scroll.verticalNormalizedPosition,contentY=scroll.content.anchoredPosition.y,
                contentHeight=content,viewportHeight=viewport,scrollable=content>viewport+1f,
                rowCount=Rows(Container(w,path)).Count};
        }
        private static object Scroll(Window w,string path,UiCommand cmd)
        {
            var state=ScrollState(w,path);
            if(cmd.action=="fixtureScrollState")return state;
            var scroll=GridField<ScrollRect>(w,"imagelist");
            float value=(float)Number(cmd,0,1);
            Demand(scroll.content.rect.height>scroll.viewport.rect.height+1f,
                "control_disabled","Native fixture has no scrollable content");
            scroll.StopMovement();
            scroll.verticalNormalizedPosition=value;
            Demand(Math.Abs(scroll.verticalNormalizedPosition-value)<.02f,
                "unexpected_readback","Native normalized scroll position did not update");
            return ScrollState(w,path);
        }
        private static object Fixture(Window w,UiCommand cmd)
        {
            string path=FixturePath(w);
            var files=FixtureFiles(path);
            if(cmd.action=="fixtureState")return FixtureState(w,path);
            if(cmd.action=="fixtureScrollState"||cmd.action=="setFixtureScroll")return Scroll(w,path,cmd);
            RequireOpen(w);
            if(cmd.action=="selectFixtureCategory"||cmd.action=="restoreFixtureCategory")
            {
                string root=GridField<string>(w,"defaultPath");
                Demand(Loading(w)==0,"plugin_not_ready","Wait for native category loading");
                bool select=cmd.action=="selectFixtureCategory";
                Demand(SamePath(CurrentFolder(w),root)||SamePath(CurrentFolder(w),path),
                    "control_disabled","Unexpected current category; no user category changes");
                string target=select?path:root;
                var dd=Categories(w);
                int index=CategoryIndex(w,target,select?Path.GetFileName(path):"/");
                Demand(dd.IsInteractable()&&dd.gameObject.activeInHierarchy,"control_disabled","Category dropdown unavailable");
                dd.value=index;
                Demand(dd.value==index&&SamePath(CurrentFolder(w),target),"unexpected_readback","Native category did not change");
            }
            else
            {
                Ready(w,path);
                if(cmd.action=="setFixtureSort")
                {
                    var dd=Sorting(w);
                    var names=new[]{"DateDescending","DateAscending","SizeDescending","SizeAscending"};
                    int index=Array.IndexOf(names,cmd.option);
                    Demand(index>=0&&dd.options.Count==names.Length,"invalid_value","Unknown native sort option");
                    for(int i=0;i<names.Length;i++)Demand(dd.options[i].text==names[i],"unsupported_layout","Native sorting options mismatch");
                    Demand(dd.IsInteractable()&&dd.gameObject.activeInHierarchy,"control_disabled","Sort dropdown unavailable");
                    dd.value=index;
                    Demand(dd.value==index,"unexpected_readback","Native sort value mismatch");
                }
                else if(cmd.action=="refreshFixture")
                {
                    var t=w.Panel.transform.Find("Draggable/RefreshButton");
                    var b=t==null?null:t.GetComponent<Button>();
                    Demand(b!=null&&b.IsInteractable()&&b.gameObject.activeInHierarchy,"control_disabled","Native Refresh button unavailable");
                    b.onClick.Invoke();
                    Demand(SamePath(CurrentFolder(w),path),"unexpected_readback","Refresh changed fixture category");
                }
                else if(cmd.action=="hoverFixtureRow")
                {
                    var rows=Rows(Container(w,path));
                    Demand(rows.Count==files.Length&&cmd.row.HasValue&&cmd.row.Value>=0&&cmd.row.Value<rows.Count,
                        "control_disabled","Expected complete native fixture grid and valid row");
                    Demand(!string.IsNullOrEmpty(cmd.itemKey)&&OwnedFile.IsMatch(cmd.itemKey)&&
                        !string.IsNullOrEmpty(cmd.name)&&Regex.IsMatch(cmd.name,"^[A-F0-9]{64}$"),"invalid_value","Expected exact fixture filename and SHA256");
                    string wanted=Path.Combine(path,cmd.itemKey);
                    FileInfo file=Array.Find(files,f=>SamePath(f.FullName,wanted));
                    Demand(file!=null,"control_disabled","Expected fixture file is absent");
                    string hash;
                    using(var fs=file.OpenRead())using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(fs)).Replace("-","");
                    Demand(hash==cmd.name,"selection_mismatch","Fixture file hash mismatch");
                    var row=rows[cmd.row.Value];
                    Demand(row.gameObject.activeInHierarchy&&row.IsInteractable()&&EventSystem.current!=null,
                        "control_disabled","Native fixture row unavailable");
                    var data=new PointerEventData(EventSystem.current);
                    ExecuteEvents.Execute(row.gameObject,data,ExecuteEvents.pointerEnterHandler);
                    string selectedPath=GetField(w.GridBase,w.Grid,"currentPath",typeof(string),I) as string;
                    var selectedButton=GetField(w.GridBase,w.Grid,"currentButton",typeof(Button),I) as Button;
                    Demand(SamePath(selectedPath,wanted)&&selectedButton==row&&
                        GridField<Image>(w,"optionspanel").transform.parent==row.transform&&
                        GridField<Image>(w,"infopanel").transform.parent==row.transform,
                        "selection_mismatch","Native row did not resolve to the expected fixture");
                }
                else throw new UiCommandException("unknown_action","Unsupported fixture action");
            }
            return FixtureState(w,path);
        }
#endif
    }
}
