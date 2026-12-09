using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KKAPI.Studio.SaveLoad;
using Studio;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Fixed ABI helpers for two version-pinned GeBo plugins; not a generic reflection endpoint.
    internal static class GeBoSceneUi
    {
        internal const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        internal const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        internal static BaseUnityPlugin Plugin(string guid,string version,string typeName)
        {
            PluginInfo info;
            if(!Chainloader.PluginInfos.TryGetValue(guid,out info)||info.Instance==null)
                throw new UiCommandException("plugin_not_loaded","Native plugin not loaded");
            if(info.Metadata.Version.ToString()!=version||info.Instance.GetType().FullName!=typeName)
                throw new UiCommandException("unsupported_version","Expected "+version);
            if(!info.Instance.enabled)throw new UiCommandException("plugin_disabled","Native plugin disabled");
            return info.Instance;
        }
        internal static FieldInfo FieldInfo(Type t,string name,BindingFlags flags)
        {
            var f=t.GetField(name,flags);
            if(f==null)throw new UiCommandException("unsupported_layout","Missing native field "+name);
            return f;
        }
        internal static object Field(object o,string name){return FieldInfo(o.GetType(),name,I).GetValue(o);}
        internal static object StaticField(Type t,string name){return FieldInfo(t,name,S).GetValue(null);}
        internal static object Prop(Type t,object o,string name)
        {
            var p=t.GetProperty(name,o==null?S:I);
            if(p==null||p.GetGetMethod(true)==null)throw new UiCommandException("unsupported_layout","Missing native getter "+name);
            return p.GetValue(o,null);
        }
        internal static object Call(Type t,object o,string name,Type[] signature,params object[] args)
        {
            var m=t.GetMethod(name,o==null?S:I,null,signature,null);
            if(m==null)throw new UiCommandException("unsupported_layout","Missing native method "+name);
            return m.Invoke(o,args);
        }
        internal static ConfigEntry<T> Entry<T>(Type t,string name)
        {
            var e=Prop(t,null,name) as ConfigEntry<T>;
            if(e==null)throw new UiCommandException("plugin_not_ready","Native config unavailable: "+name);
            return e;
        }
        internal static object[] Config(Type t,string[] booleans,string[] shortcuts)
        {
            return booleans.Select(n=>{
                var e=Entry<bool>(t,n);
                return (object)new{name=n,kind="bool",value=e.Value,defaultValue=(bool)e.DefaultValue};
            }).Concat(shortcuts.Select(n=>{
                var e=Entry<KeyboardShortcut>(t,n);
                return (object)new{name=n,kind="shortcut",value=e.Value.Serialize(),defaultValue=((KeyboardShortcut)e.DefaultValue).Serialize()};
            })).ToArray();
        }
        internal static void SetConfig(Type t,UiCommand cmd,string[] booleans,string[] shortcuts)
        {
            if(booleans.Contains(cmd.name))
            {
                var e=Entry<bool>(t,cmd.name);
                if(cmd.action=="resetConfig")e.Value=(bool)e.DefaultValue;
                else if(cmd.value.HasValue)e.Value=cmd.value.Value;
                else throw new UiCommandException("invalid_value","Expected boolean");
            }
            else if(shortcuts.Contains(cmd.name))
            {
                var e=Entry<KeyboardShortcut>(t,cmd.name);
                if(cmd.action=="resetConfig")e.Value=(KeyboardShortcut)e.DefaultValue;
                else
                {
                    // Accept only exact named keyboard keys; no numeric enum parsing or arbitrary string conversion.
                    if(string.IsNullOrEmpty(cmd.option)||cmd.option.Length>100)
                        throw new UiCommandException("invalid_value","Use KeyCode names separated by +");
                    var parts=cmd.option.Split('+').Select(k=>k.Trim()).ToArray();
                    var keyNames=Enum.GetNames(typeof(KeyCode));
                    if(parts.Length<1||parts.Length>4||parts.Any(k=>!keyNames.Contains(k)))
                        throw new UiCommandException("invalid_value","Unknown keyboard key or too many modifiers");
                    var keys=parts.Select(k=>(KeyCode)Enum.Parse(typeof(KeyCode),k,false)).ToArray();
                    if(keys.Distinct().Count()!=keys.Length||keys.Skip(1).Any(k=>k==KeyCode.None)||
                       (keys[0]==KeyCode.None&&keys.Length!=1))
                        throw new UiCommandException("invalid_value","Invalid shortcut key combination");
                    // Restrict modifiers to standard keyboard modifier keys.
                    var modifiers=new[]{KeyCode.LeftShift,KeyCode.RightShift,KeyCode.LeftControl,KeyCode.RightControl,KeyCode.LeftAlt,KeyCode.RightAlt};
                    if(keys.Skip(1).Any(k=>!modifiers.Contains(k)))throw new UiCommandException("invalid_value","Expected Shift/Ctrl/Alt modifiers");
                    var value=new KeyboardShortcut(keys[0],keys.Skip(1).ToArray());
                    if(keys[0]!=KeyCode.None&&shortcuts.Where(n=>n!=cmd.name).Any(n=>Entry<KeyboardShortcut>(t,n).Value.Equals(value)))
                        throw new UiCommandException("shortcut_conflict","Another shortcut in this plugin uses that combination");
                    e.Value=value;
                    if(!e.Value.Equals(value))throw new UiCommandException("unexpected_readback","Native shortcut value mismatch");
                }
            }
            else throw new UiCommandException("invalid_value","Unknown native setting name");
        }
        internal static int Integer(double? n,int min,int max)
        {
            if(!n.HasValue||double.IsNaN(n.Value)||double.IsInfinity(n.Value)||n.Value<min||n.Value>max||Math.Floor(n.Value)!=n.Value)
                throw new UiCommandException("invalid_value","Expected bounded integer");
            return (int)n.Value;
        }
        internal static float[] V(Vector3 p){return new[]{p.x,p.y,p.z};}
        internal static object CameraData(Studio.CameraControl.CameraData d)
        {
            if(d==null)return null;
            return new{pos=V(d.pos),rot=V(d.rotate),distance=V(d.distance),fov=d.parse};
        }
    }

    internal sealed class StudioInitialCameraUiAdapter : IUiAdapter
    {
        private const string Guid="com.gebo.BepInEx.StudioSceneInitialCamera";
        private static readonly string[] Booleans={"Enabled","SaveInitialCameraConfig","CreateStudioCameraObjectConfig","PreserveCameraDuringAutosaveConfig"};
        private static readonly string[] Shortcuts={"SelectInitialCameraShortcut","SelectPreviousInitialCameraShortcut","SelectNextInitialCameraShortcut"};
        public string Id{get{return "studioInitialCamera";}}
        private static BaseUnityPlugin Plugin(){return GeBoSceneUi.Plugin(Guid,"0.7.0.1","StudioSceneInitialCameraPlugin.StudioSceneInitialCamera");}
        private static object Controller(Type t)
        {
            var c=GeBoSceneUi.Call(t,null,"GetController",Type.EmptyTypes);
            if(c==null||Studio.Studio.Instance==null||Studio.Studio.Instance.cameraCtrl==null)
                throw new UiCommandException("plugin_not_ready","Native initial camera controller not ready");
            return c;
        }
        private static IList Backups(object c)
        {
            var list=GeBoSceneUi.Field(c,"_initialCameraDataBackup") as IList;
            if(list==null)throw new UiCommandException("unsupported_layout","Native backup list missing");
            return list;
        }
        private static int Offset(object c){return (int)GeBoSceneUi.Field(c,"_initialCameraDataIndexOffset");}
        private static bool Flag(object c,string name){return (bool)GeBoSceneUi.Prop(c.GetType(),c,name);}
        private static bool Pending(object c){return Flag(c,"InitialCameraSavePending");}
        private static object State(Type t,object c)
        {
            var list=Backups(c);var s=Studio.Studio.Instance;
            var initial=GeBoSceneUi.Prop(c.GetType(),c,"InitialCamera") as OCICamera;
            return new{count=list.Count,indexOffset=Offset(c),ready=Flag(c,"InitialCameraReady"),pending=Pending(c),
                enabled=GeBoSceneUi.Entry<bool>(t,"Enabled").Value,saveInitialCamera=(bool)GeBoSceneUi.Prop(t,null,"SaveInitialCamera"),
                createStudioCameraObject=(bool)GeBoSceneUi.Prop(t,null,"CreateStudioCameraObject"),
                preserveDuringAutosave=(bool)GeBoSceneUi.Prop(t,null,"PreserveCameraDuringAutosave"),
                cameraObjectId=initial==null?(int?)null:initial.objectInfo.dicKey,
                current=GeBoSceneUi.CameraData(s.cameraCtrl.Export()),saved=GeBoSceneUi.CameraData(s.sceneInfo.cameraSaveData),
                backup=GeBoSceneUi.CameraData(GeBoSceneUi.Prop(c.GetType(),c,"CurrentInitialCameraDataBackup") as Studio.CameraControl.CameraData)};
        }
        public object Describe()
        {
            try{Controller(Plugin().GetType());return new{id=Id,guid=Guid,available=true,actions=new[]{"state","config","setConfig","resetConfig","history","selectInitial","selectPrevious","selectNext"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
        }
        public object Execute(UiCommand cmd)
        {
            var p=Plugin();var t=p.GetType();var c=Controller(t);
            if(cmd.action=="state")return State(t,c);
            if(cmd.action=="config")return GeBoSceneUi.Config(t,Booleans,Shortcuts);
            if(cmd.action=="setConfig"||cmd.action=="resetConfig")
            {
                GeBoSceneUi.SetConfig(t,cmd,Booleans,Shortcuts);
                // Enabled itself is not wired to SettingChanged in this version.
                // Reuse the native configuration refresh rather than changing cached flags.
                if(Booleans.Contains(cmd.name))GeBoSceneUi.Call(t,p,"UpdateConfiguration",new[]{typeof(object),typeof(EventArgs)},p,EventArgs.Empty);
                return GeBoSceneUi.Config(t,Booleans,Shortcuts);
            }
            var list=Backups(c);var index=Offset(c);
            if(cmd.action=="history")
                return new{total=list.Count,indexOffset=index,items=list.Cast<Studio.CameraControl.CameraData>().Select((d,i)=>new{index=i,offset=list.Count-i-1,data=GeBoSceneUi.CameraData(d)}).Skip(cmd.offset).Take(cmd.limit).ToArray()};
            if(cmd.action!="selectInitial"&&cmd.action!="selectPrevious"&&cmd.action!="selectNext")
                throw new UiCommandException("unknown_action","Unknown initial camera action");
            if(!GeBoSceneUi.Entry<bool>(t,"Enabled").Value||Pending(c))
                throw new UiCommandException("control_disabled","Initial camera disabled or native capture pending");
            if(cmd.row!=index||cmd.number!=list.Count)
                throw new UiCommandException("selection_mismatch","Use current history offset as row and count as number");
            if(list.Count==0||index<0||index>=list.Count)throw new UiCommandException("control_disabled","No saved initial camera history");
            bool store=cmd.action!="selectInitial";
            int next=index+(cmd.action=="selectPrevious"?1:cmd.action=="selectNext"?-1:0);
            if(next<0||next>=list.Count)throw new UiCommandException("history_boundary","No further initial camera backup");
            var selected=(Studio.CameraControl.CameraData)list[list.Count-next-1];
            if(selected==null)throw new UiCommandException("selection_not_ready","Native camera backup missing");
            if(store)
            {
                // Native shortcut handler changes only the offset before calling SelectInitialCamera(true).
                GeBoSceneUi.FieldInfo(c.GetType(),"_initialCameraDataIndexOffset",GeBoSceneUi.I).SetValue(c,next);
            }
            try{GeBoSceneUi.Call(c.GetType(),c,"SelectInitialCamera",new[]{typeof(bool)},store);}
            catch{GeBoSceneUi.FieldInfo(c.GetType(),"_initialCameraDataIndexOffset",GeBoSceneUi.I).SetValue(c,index);throw;}
            var actual=Studio.Studio.Instance.cameraCtrl.Export();
            if((actual.pos-selected.pos).sqrMagnitude>.0001f||(actual.rotate-selected.rotate).sqrMagnitude>.0001f||
                (actual.distance-selected.distance).sqrMagnitude>.0001f||Math.Abs(actual.parse-selected.parse)>.001f)
                throw new UiCommandException("unexpected_readback","Native initial camera import mismatch");
            return State(t,c);
        }
    }

    internal sealed class StudioSceneNavigationUiAdapter : IUiAdapter
    {
        private const string Guid="com.gebo.BepInEx.StudioSceneNavigation";
        private static readonly string[] Booleans={"NotificationSoundsEnabled","TrackLastLoadedSceneEnabled","RestoreLoaderPage"};
        private static readonly string[] Shortcuts={"NavigateNextSceneShortcut","NavigatePrevSceneShortcut","ReloadCurrentSceneShortcut"};
        public string Id{get{return "studioSceneNavigation";}}
        private static bool _resumeFixInstalled;
        private static bool _resumeFixReported;
        internal static void InstallResumeFix()
        {
            if(_resumeFixInstalled)return;
            try
            {
                var t=Plugin().GetType();
                var m=t.GetMethod("GetLastLoadedScene",GeBoSceneUi.I,null,new[]{typeof(string)},null);
                if(m==null||m.ReturnType!=typeof(string))throw new InvalidOperationException("Unexpected navigation fallback ABI");
                var prefix=typeof(StudioSceneNavigationUiAdapter).GetMethod("NormalizeNativeFallback",BindingFlags.Static|BindingFlags.NonPublic);
                new Harmony("KKStudioSocket.GeBoNavigationFallback").Patch(m,prefix:new HarmonyMethod(prefix));
                _resumeFixInstalled=true;
                KKStudioSocketPlugin.Logger.LogInfo("Installed StudioSceneNavigation 1.0.3.0 rooted-fallback compatibility fix");
            }
            catch(Exception e){KKStudioSocketPlugin.Logger.LogWarning("Navigation fallback fix unavailable: "+e.GetBaseException().Message);}
        }
        private static void NormalizeNativeFallback(object __instance,ref string __0)
        {
            // GetLastLoadedScene concatenates folder + fallback. The native default is an
            // absolute ScenePaths entry, so pass its leaf name only when it is a verified
            // existing member of this exact native folder. Real tracked history is untouched.
            try
            {
                var t=__instance.GetType();var paths=Paths(t);
                var candidate=string.IsNullOrEmpty(__0)?paths.FirstOrDefault():__0;
                if(string.IsNullOrEmpty(candidate)||!Path.IsPathRooted(candidate)||!File.Exists(candidate))return;
                var folder=(string)GeBoSceneUi.StaticField(t,"_currentSceneFolder");
                if(string.IsNullOrEmpty(folder)||!Normalize(Path.GetDirectoryName(candidate)).Equals(Normalize(folder),StringComparison.OrdinalIgnoreCase)||
                    !paths.Any(p=>Normalize(p).Equals(Normalize(candidate),StringComparison.OrdinalIgnoreCase)))return;
                __0=Path.GetFileName(candidate);
                if(!_resumeFixReported)
                {
                    _resumeFixReported=true;
                    KKStudioSocketPlugin.Logger.LogInfo("Normalized rooted StudioSceneNavigation fallback from native scene list");
                }
            }
            catch(ArgumentException){}
            catch(IOException){}
            catch(UiCommandException){}
        }
        private static BaseUnityPlugin Plugin(){return GeBoSceneUi.Plugin(Guid,"1.0.3.0","StudioSceneNavigationPlugin.StudioSceneNavigation");}
        private static string[] Paths(Type t)
        {
            var list=GeBoSceneUi.Prop(t,null,"ScenePaths") as IEnumerable<string>;
            if(list==null)throw new UiCommandException("unsupported_layout","Native scene path list unavailable");
            return list.ToArray();
        }
        private static SceneLoadScene Browser(Type t)
        {
            var browser=GeBoSceneUi.StaticField(t,"_sceneLoadScene") as SceneLoadScene;
            return browser!=null&&browser.gameObject.activeInHierarchy?browser:null;
        }
        private static object FolderTree()
        {
            var p=GeBoSceneUi.Plugin("marco.FolderBrowser","4.0.2","BrowserFolders.BrowserFoldersPlugin");
            var t=p.GetType().Assembly.GetType("BrowserFolders.Studio.SceneFolders");
            if(t==null)throw new UiCommandException("unsupported_layout","Native BrowserFolders scene tree unavailable");
            var tree=GeBoSceneUi.StaticField(t,"_folderTreeView");
            if(tree==null)throw new UiCommandException("plugin_not_ready","Native folder tree not ready");
            return tree;
        }
        private static string Normalize(string path){return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
        private static string Root(object tree){return Normalize((string)GeBoSceneUi.Prop(tree.GetType(),tree,"DefaultPath"));}
        private static bool SafeWithin(string root,string path)
        {
            if(!Directory.Exists(root)||!path.Equals(root,StringComparison.OrdinalIgnoreCase)&&
                !path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return false;
            var d=new DirectoryInfo(path);
            while(d!=null)
            {
                if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)return false;
                if(d.FullName.TrimEnd(Path.DirectorySeparatorChar).Equals(root,StringComparison.OrdinalIgnoreCase))return true;
                d=d.Parent;
            }
            return false;
        }
        private static string Key(string value)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","");
        }
        private static string FolderKey(string path){return Key(Normalize(path).ToUpperInvariant());}
        private static string SceneKey(string path)
        {
            var f=new FileInfo(path);
            if(!f.Exists||(f.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            return Key(Normalize(f.FullName).ToUpperInvariant()+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks);
        }
        private static string CurrentFolder(object tree)
        {
            var raw=(string)GeBoSceneUi.Prop(tree.GetType(),tree,"CurrentFolder");
            var current=string.IsNullOrEmpty(raw)?Root(tree):Normalize(raw);
            if(!SafeWithin(Root(tree),current))throw new UiCommandException("unsupported_folder","Current folder is outside the ordinary scene root or is a reparse point");
            return current;
        }
        private static string[] Children(string root,string current)
        {
            return Directory.GetDirectories(current).Select(Normalize).Where(p=>SafeWithin(root,p)).OrderBy(p=>p,StringComparer.OrdinalIgnoreCase).ToArray();
        }
        private static object Folders(UiCommand cmd)
        {
            var tree=FolderTree();var root=Root(tree);var current=CurrentFolder(tree);var children=Children(root,current);
            bool atRoot=current.Equals(root,StringComparison.OrdinalIgnoreCase);
            var parent=atRoot?null:Directory.GetParent(current);
            var depth=atRoot?0:current.Substring(root.Length+1).Split(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Length;
            var items=children.Skip(cmd.offset).Take(cmd.limit).Select(p=>new{name=Path.GetFileName(p),itemKey=FolderKey(p)}).ToArray();
            return new{currentKey=FolderKey(current),atRoot,depth,
                parentKey=parent==null?null:FolderKey(parent.FullName),
                name=Path.GetFileName(current),total=children.Length,items,
                nextOffset=(long)cmd.offset+items.Length<children.Length?(int?)(cmd.offset+items.Length):null};
        }
        private static void SetFolder(UiCommand cmd)
        {
            var tree=FolderTree();var root=Root(tree);var current=CurrentFolder(tree);
            if(cmd.name!=FolderKey(current))throw new UiCommandException("selection_mismatch","Use exact current folder key as name");
            string target;
            if(cmd.itemKey=="root")target=root;
            else if(cmd.itemKey=="parent")target=current.Equals(root,StringComparison.OrdinalIgnoreCase)?root:Directory.GetParent(current).FullName;
            else target=Children(root,current).FirstOrDefault(p=>FolderKey(p)==cmd.itemKey);
            if(target==null||!SafeWithin(root,target))throw new UiCommandException("folder_not_found","Use a discovered ordinary child folder or root/parent");
            var property=tree.GetType().GetProperty("CurrentFolder",GeBoSceneUi.I);
            if(property==null||!property.CanWrite)throw new UiCommandException("unsupported_layout","Native folder setter unavailable");
            property.SetValue(tree,target,null);
            if(!CurrentFolder(tree).Equals(target,StringComparison.OrdinalIgnoreCase))
                throw new UiCommandException("unexpected_readback","Native folder mismatch");
        }
        private static object Scenes(Type t,UiCommand cmd)
        {
            var paths=Paths(t);
            return new{total=paths.Length,items=paths.Select((path,i)=>new{row=i,page=i/12,name=Path.GetFileName(path),itemKey=SceneKey(path)}).Skip(cmd.offset).Take(cmd.limit).ToArray()};
        }
        private static object Navigate(BaseUnityPlugin p,UiCommand cmd)
        {
            if(cmd.value!=true)throw new UiCommandException("confirmation_required","Native navigation replaces the current scene; pass value:true");
            if(Browser(p.GetType())!=null||SceneManager.GetSceneByName("StudioSceneLoad").isLoaded)
                throw new UiCommandException("browser_open","Close the native scene browser and wait for its scene to unload before navigation");
            var t=p.GetType();var paths=Paths(t);
            int current=(int)GeBoSceneUi.Call(t,p,"GetCurrentPathIndex",Type.EmptyTypes);
            if(cmd.row!=current)throw new UiCommandException("selection_mismatch","Use exact current scene index as row");
            int delta;string target;
            if(cmd.option=="resume")
            {
                if(current!=-1)throw new UiCommandException("selection_mismatch","Resume only when current index is unknown");
                var args=new object[]{null};
                if(!(bool)GeBoSceneUi.Call(t,p,"TryGetLastLoadedScene",new[]{typeof(string).MakeByRefType()},args))
                    throw new UiCommandException("scene_not_found","Native resume candidate unavailable");
                target=args[0] as string;delta=0;
                if(string.IsNullOrEmpty(target)||!paths.Any(x=>Normalize(x).Equals(Normalize(target),StringComparison.OrdinalIgnoreCase)))
                    throw new UiCommandException("scene_not_found","Resume candidate not in current native list");
            }
            else
            {
                if(current<0||current>=paths.Length)throw new UiCommandException("selection_mismatch","Resume current folder first");
                switch(cmd.option){case "next":delta=1;break;case "previous":delta=-1;break;case "reload":delta=0;break;
                    default:throw new UiCommandException("invalid_value","Expected next, previous, reload or resume");}
                var i=current-delta;
                if(i<0||i>=paths.Length)throw new UiCommandException("history_boundary","No further scene in that direction");
                target=paths[i];
            }
            var key=SceneKey(target);
            if(key==null||key!=cmd.itemKey)throw new UiCommandException("selection_mismatch","Use exact current target scene key");
            var tree=FolderTree();var root=Root(tree);var directory=Normalize(Path.GetDirectoryName(target));
            if(!SafeWithin(root,directory)||!directory.Equals(CurrentFolder(tree),StringComparison.OrdinalIgnoreCase))
                throw new UiCommandException("unsupported_folder","Target not in current ordinary scene folder");
            var pub=t.GetNestedType("Public",BindingFlags.Public|BindingFlags.NonPublic);
            if(pub==null||!(bool)GeBoSceneUi.Call(pub,null,"IsSceneMaybeValid",new[]{typeof(string)},target))
                throw new UiCommandException("scene_not_valid","Native validity check rejected target; no silent skip");
            GeBoSceneUi.Call(t,p,"NavigateScene",new[]{typeof(int)},delta);
            return State(p);
        }
        private static Canvas PreviewCanvas(SceneLoadScene browser)
        {
            var canvas=GeBoSceneUi.Field(browser,"canvasWork") as Canvas;
            if(canvas==null)throw new UiCommandException("unsupported_layout","Native preview canvas unavailable");
            return canvas;
        }
        private static ThumbnailNode[] NativeThumbnails(SceneLoadScene browser)
        {
            var nodes=GeBoSceneUi.Field(browser,"buttonThumbnail") as ThumbnailNode[];
            if(nodes==null||nodes.Length!=12||nodes.Any(n=>n==null))
                throw new UiCommandException("unsupported_layout","Expected twelve native thumbnail nodes");
            return nodes;
        }
        private static string[] NativePaths(SceneLoadScene browser,Type t)
        {
            var list=GeBoSceneUi.Field(browser,"listPath") as IEnumerable<string>;
            if(list==null)throw new UiCommandException("unsupported_layout","Native thumbnail path list missing");
            var result=list.ToArray();var paths=Paths(t);
            if(result.Length!=paths.Length||!result.Select(Normalize).SequenceEqual(paths.Select(Normalize),StringComparer.OrdinalIgnoreCase))
                throw new UiCommandException("selection_mismatch","Native browser and navigation lists differ");
            return result;
        }
        private static object Preview(BaseUnityPlugin p,SceneLoadScene browser)
        {
            var paths=NativePaths(browser,p.GetType());var page=(int)GeBoSceneUi.StaticField(typeof(SceneLoadScene),"page");
            var selected=(int)GeBoSceneUi.Field(browser,"select");
            var canvas=PreviewCanvas(browser);var group=GeBoSceneUi.Field(browser,"canvasGroupWork") as CanvasGroup;
            var image=GeBoSceneUi.Field(browser,"imageThumbnail") as RawImage;
            if(group==null||image==null)throw new UiCommandException("unsupported_layout","Native preview controls missing");
            bool visible=canvas.enabled&&canvas.gameObject.activeInHierarchy;
            var nodes=NativeThumbnails(browser);var slot=selected-page*12;
            var texture=image.texture;
            bool exact=visible&&selected>=0&&selected<paths.Length&&slot>=0&&slot<nodes.Length&&texture!=null&&texture==nodes[slot].texture;
            return new{visible,selectedRow=selected,page,exact,interactable=visible&&group.interactable,
                itemKey=exact?SceneKey(paths[selected]):null,
                textureId=texture==null?(int?)null:texture.GetInstanceID(),width=texture==null?(int?)null:texture.width,height=texture==null?(int?)null:texture.height,
                loadEnabled=visible&&((Button)GeBoSceneUi.Field(browser,"buttonLoad")).IsInteractable(),
                importEnabled=visible&&((Button)GeBoSceneUi.Field(browser,"buttonImport")).IsInteractable(),
                cancelEnabled=visible&&((Button)GeBoSceneUi.Field(browser,"buttonCancel")).IsInteractable()};
        }
        private static object SelectThumbnail(BaseUnityPlugin p,SceneLoadScene browser,UiCommand cmd)
        {
            if(PreviewCanvas(browser).enabled)throw new UiCommandException("preview_open","Cancel the current preview before selecting another");
            var paths=NativePaths(browser,p.GetType());var page=(int)GeBoSceneUi.StaticField(typeof(SceneLoadScene),"page");
            int row=cmd.row??-1,slot=row-page*12;
            if(slot<0||slot>=12||row<0||row>=paths.Length)throw new UiCommandException("target_not_found","Use exact current page row");
            var path=paths[row];var key=SceneKey(path);
            if(key==null||key!=cmd.itemKey)throw new UiCommandException("selection_mismatch","Thumbnail identity changed");
            var nodes=NativeThumbnails(browser);var node=nodes[slot];
            if(!node.interactable||node.button==null||!node.button.IsInteractable()||!node.gameObject.activeInHierarchy||node.texture==null)
                throw new UiCommandException("control_disabled","Native thumbnail unavailable");
            GeBoSceneUi.Call(typeof(SceneLoadScene),browser,"OnClickThumbnail",new[]{typeof(int)},slot);
            var image=(RawImage)GeBoSceneUi.Field(browser,"imageThumbnail");
            if(!PreviewCanvas(browser).enabled||((int)GeBoSceneUi.Field(browser,"select"))!=row||image.texture!=node.texture)
                throw new UiCommandException("unexpected_readback","Native preview readback mismatch");
            return Preview(p,browser);
        }
        private static object CancelThumbnail(BaseUnityPlugin p,SceneLoadScene browser,UiCommand cmd)
        {
            var paths=NativePaths(browser,p.GetType());var row=(int)GeBoSceneUi.Field(browser,"select");
            if(!PreviewCanvas(browser).enabled)throw new UiCommandException("window_closed","No active native preview");
            if(row<0||row>=paths.Length||cmd.row!=row||cmd.itemKey!=SceneKey(paths[row]))
                throw new UiCommandException("selection_mismatch","Use exact selected preview row/key");
            GeBoSceneUi.Call(typeof(SceneLoadScene),browser,"OnClickCancel",Type.EmptyTypes);
            if(PreviewCanvas(browser).enabled)throw new UiCommandException("unexpected_readback","Native preview did not close");
            return Preview(p,browser);
        }
        private static bool _previewPending;
        private static string _previewOperation;
        private static string _previewResult;
        private static string _previewTargetKey;
        private static int _previewLoadedObjects;
        private static object Operation()
        {
            return new{pending=_previewPending,operation=_previewOperation,result=_previewResult,itemKey=_previewTargetKey,loadedObjects=_previewLoadedObjects};
        }
        private static bool NativeLoadBusy(BaseUnityPlugin p)
        {
            return (bool)GeBoSceneUi.Field(p,"_navigationInProgress")||(bool)GeBoSceneUi.StaticField(p.GetType(),"_externalLoadInProgress")||
                StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress||SceneManager.GetSceneByName("StudioNotification").isLoaded;
        }
        private static object BeginPreviewOperation(BaseUnityPlugin p,SceneLoadScene browser,UiCommand cmd)
        {
            if(cmd.option!="load"&&cmd.option!="import")throw new UiCommandException("invalid_value","Expected load or import");
            if(cmd.value!=true)throw new UiCommandException("confirmation_required","Native scene load replaces or import adds objects; pass value:true");
            var paths=NativePaths(browser,p.GetType());var row=(int)GeBoSceneUi.Field(browser,"select");
            var page=(int)GeBoSceneUi.StaticField(typeof(SceneLoadScene),"page");var slot=row-page*12;
            if(!PreviewCanvas(browser).enabled||row<0||row>=paths.Length||slot<0||slot>=12)
                throw new UiCommandException("selection_mismatch","Open exact native thumbnail preview first");
            var target=paths[row];var key=SceneKey(target);
            var group=(CanvasGroup)GeBoSceneUi.Field(browser,"canvasGroupWork");
            var image=(RawImage)GeBoSceneUi.Field(browser,"imageThumbnail");
            var node=NativeThumbnails(browser)[slot];
            if(cmd.row!=row||key==null||cmd.itemKey!=key||!group.interactable||image.texture==null||image.texture!=node.texture)
                throw new UiCommandException("selection_mismatch","Native preview identity changed");
            var button=(Button)GeBoSceneUi.Field(browser,cmd.option=="load"?"buttonLoad":"buttonImport");
            if(button==null||!button.IsInteractable())throw new UiCommandException("control_disabled","Native preview action disabled");
            var tree=FolderTree();var directory=Normalize(Path.GetDirectoryName(target));
            if(!SafeWithin(Root(tree),directory)||!directory.Equals(CurrentFolder(tree),StringComparison.OrdinalIgnoreCase))
                throw new UiCommandException("unsupported_folder","Target not in current ordinary scene folder");
            var pub=p.GetType().GetNestedType("Public",BindingFlags.Public|BindingFlags.NonPublic);
            if(pub==null||!(bool)GeBoSceneUi.Call(pub,null,"IsSceneMaybeValid",new[]{typeof(string)},target))
                throw new UiCommandException("scene_not_valid","Native validity check rejected target");
            // The stock preview click wrapper creates an additive notification. Close the
            // browser first and invoke the same native Studio load/import APIs after unload.
            // This is a deliberate lifecycle-safe alternative to the UI button wrapper.
            _previewPending=true;_previewOperation=cmd.option;_previewResult="pending";_previewTargetKey=key;_previewLoadedObjects=0;
            try
            {
                GeBoSceneUi.Call(typeof(SceneLoadScene),browser,"OnClickCancel",Type.EmptyTypes);
                GeBoSceneUi.Call(typeof(SceneLoadScene),browser,"OnClickClose",Type.EmptyTypes);
                p.StartCoroutine(ExecutePreviewOperation(p,target,key,cmd.option));
            }
            catch
            {
                _previewPending=false;_previewResult="failed";throw;
            }
            return Operation();
        }
        private static IEnumerator ExecutePreviewOperation(BaseUnityPlugin p,string target,string key,string action)
        {
            bool observed=false;
            EventHandler<SceneLoadEventArgs> handler=(sender,args)=>{
                if(args.Operation==(action=="load"?SceneOperationKind.Load:SceneOperationKind.Import))
                {observed=true;_previewLoadedObjects=args.LoadedObjects.Count;}
            };
            StudioSaveLoadApi.SceneLoad+=handler;
            try
            {
                float deadline=Time.realtimeSinceStartup+10f;
                yield return null;
                while(SceneManager.GetSceneByName("StudioSceneLoad").isLoaded||NativeLoadBusy(p))
                {
                    if(Time.realtimeSinceStartup>=deadline){_previewResult="loader_timeout";yield break;}
                    yield return null;
                }
                // Revalidate after the asynchronous native browser unload.
                if(SceneKey(target)!=key||Studio.Studio.Instance==null){_previewResult="target_changed";yield break;}
                if(action=="load")yield return Studio.Studio.Instance.LoadSceneCoroutine(target);
                else if(!Studio.Studio.Instance.ImportScene(target)){_previewResult="native_failed";yield break;}
                deadline=Time.realtimeSinceStartup+10f;
                while(NativeLoadBusy(p)||!observed)
                {
                    if(Time.realtimeSinceStartup>=deadline){_previewResult="readback_timeout";yield break;}
                    yield return null;
                }
                if(action=="load")
                {
                    var current=(string)GeBoSceneUi.Field(p,"_currentScenePath");
                    if(string.IsNullOrEmpty(current)||!Normalize(current).Equals(Normalize(target),StringComparison.OrdinalIgnoreCase))
                    {_previewResult="target_readback_mismatch";yield break;}
                }
                _previewResult="completed";
            }
            finally
            {
                StudioSaveLoadApi.SceneLoad-=handler;
                _previewPending=false;
                if(_previewResult=="pending")_previewResult="failed";
            }
        }
        private static bool Busy(BaseUnityPlugin p)
        {
            return _previewPending||NativeLoadBusy(p)||SceneManager.GetSceneByName("StudioCheck").isLoaded||SceneManager.GetSceneByName("StudioExit").isLoaded;
        }
        private static object State(BaseUnityPlugin p)
        {
            var t=p.GetType();var paths=Paths(t);var browser=Browser(t);
            var index=(int)GeBoSceneUi.Call(t,p,"GetCurrentPathIndex",Type.EmptyTypes);
            var last=GeBoSceneUi.StaticField(t,"LastPageSet");
            var page=(int)GeBoSceneUi.StaticField(typeof(SceneLoadScene),"page");
            int pages=browser==null?0:(int)GeBoSceneUi.Field(browser,"pageNum");
            return new{busy=Busy(p),browserVisible=browser!=null,loaderSceneLoaded=SceneManager.GetSceneByName("StudioSceneLoad").isLoaded,
                notificationSceneLoaded=SceneManager.GetSceneByName("StudioNotification").isLoaded,total=paths.Length,index,page,pages,
                thumbnailCount=browser==null?0:(int)GeBoSceneUi.Field(browser,"thumbnailNum"),
                selectedRow=browser==null?-1:(int)GeBoSceneUi.Field(browser,"select"),
                currentKnown=index>=0&&index<paths.Length,lastPage=last==null?(int?)null:(int)last.GetType().GetProperty("Key").GetValue(last,null),
                restoreLoaderPage=GeBoSceneUi.Entry<bool>(t,"RestoreLoaderPage").Value};
        }
        public object Describe()
        {
            try{var p=Plugin();Paths(p.GetType());return new{id=Id,guid=Guid,available=true,actions=new[]{"state","config","setConfig","resetConfig","openBrowser","closeBrowser","setPage","pageItems","folders","setFolder","scenes","resumeCandidate","navigate","preview","selectThumbnail","cancelThumbnail","executePreview","previewOperation"}};}
            catch(UiCommandException e){return new{id=Id,guid=Guid,available=false,code=e.Code};}
        }
        public object Execute(UiCommand cmd)
        {
            var p=Plugin();var t=p.GetType();var browser=Browser(t);
            if(cmd.action=="state")return State(p);
            if(cmd.action=="previewOperation")return Operation();
            if(cmd.action=="config")return GeBoSceneUi.Config(t,Booleans,Shortcuts);
            if(cmd.action=="setConfig"||cmd.action=="resetConfig")
            {
                if(Busy(p))throw new UiCommandException("control_disabled","Native navigation busy");
                GeBoSceneUi.SetConfig(t,cmd,Booleans,Shortcuts);
                return GeBoSceneUi.Config(t,Booleans,Shortcuts);
            }
            if(Busy(p))throw new UiCommandException("control_disabled","Native navigation busy");
            if(cmd.action=="openBrowser")
            {
                if(browser==null)
                {
                    var a=Resources.FindObjectsOfTypeAll<SystemButtonCtrl>().Where(x=>x!=null&&x.gameObject.scene.IsValid()).ToArray();
                    if(a.Length!=1)throw new UiCommandException("selection_not_ready","Native System menu not ready");
                    GeBoSceneUi.Call(typeof(SystemButtonCtrl),a[0],"OnClickLoad",Type.EmptyTypes);
                }
                return State(p);
            }
            if(cmd.action=="closeBrowser")
            {
                if(browser!=null)GeBoSceneUi.Call(typeof(SceneLoadScene),browser,"OnClickClose",Type.EmptyTypes);
                return State(p);
            }
            if(cmd.action=="scenes")return Scenes(t,cmd);
            if(cmd.action=="resumeCandidate")
            {
                var index=(int)GeBoSceneUi.Call(t,p,"GetCurrentPathIndex",Type.EmptyTypes);
                if(index!=-1)throw new UiCommandException("selection_mismatch","Current scene already known");
                var args=new object[]{null};
                if(!(bool)GeBoSceneUi.Call(t,p,"TryGetLastLoadedScene",new[]{typeof(string).MakeByRefType()},args))return new{available=false};
                var target=args[0] as string;var resumePaths=Paths(t);
                int i=Array.FindIndex(resumePaths,path=>Normalize(path).Equals(Normalize(target),StringComparison.OrdinalIgnoreCase));
                return new{available=i>=0,row=i,itemKey=i<0?null:SceneKey(resumePaths[i])};
            }
            if(cmd.action=="navigate")return Navigate(p,cmd);
            if(browser==null)throw new UiCommandException("window_closed","Open native scene browser first");
            if(cmd.action=="preview")return Preview(p,browser);
            if(cmd.action=="selectThumbnail")return SelectThumbnail(p,browser,cmd);
            if(cmd.action=="cancelThumbnail")return CancelThumbnail(p,browser,cmd);
            if(cmd.action=="executePreview")return BeginPreviewOperation(p,browser,cmd);
            if(PreviewCanvas(browser).enabled&&(cmd.action=="setFolder"||cmd.action=="setPage"))
                throw new UiCommandException("preview_open","Cancel native preview before changing folder or page");
            if(cmd.action=="folders")return Folders(cmd);
            if(cmd.action=="setFolder"){SetFolder(cmd);return State(p);}
            int page=(int)GeBoSceneUi.StaticField(typeof(SceneLoadScene),"page");
            int pages=(int)GeBoSceneUi.Field(browser,"pageNum");var paths=Paths(t);
            if(cmd.action=="pageItems")
            {
                // Compact metadata only; never return scene image bytes or full paths.
                // Empty folders can leave the native loader page at -1. Never index a
                // stale/negative page or invent scene rows while the list refreshes.
                var start=(long)page*12;
                var rows=page>=0&&page<pages&&start>=0&&start<paths.Length
                    ?Enumerable.Range((int)start,Math.Min(12,paths.Length-(int)start))
                    :Enumerable.Empty<int>();
                return new{page,pages,total=paths.Length,items=rows.Skip(cmd.offset).Take(cmd.limit)
                    .Select(i=>new{row=i,slot=i-(int)start,exists=File.Exists(paths[i]),itemKey=SceneKey(paths[i])}).ToArray()};
            }
            if(cmd.action=="setPage")
            {
                if(cmd.row!=page||cmd.destination!=paths.Length)
                    throw new UiCommandException("selection_mismatch","Use current page as row and total as destination");
                if(paths.Length==0||pages<=0)throw new UiCommandException("control_disabled","No scene pages in current folder");
                var target=GeBoSceneUi.Integer(cmd.number,0,pages-1);
                if(target!=page)GeBoSceneUi.Call(typeof(SceneLoadScene),browser,"SetPage",new[]{typeof(int)},target);
                if((int)GeBoSceneUi.StaticField(typeof(SceneLoadScene),"page")!=target)
                    throw new UiCommandException("unexpected_readback","Native page mismatch");
                return State(p);
            }
            throw new UiCommandException("unknown_action","Unknown scene navigation action");
        }
    }
}
