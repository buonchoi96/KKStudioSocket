using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using UnityEngine.UI;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;
using Studio;

namespace KKStudioSocket.UI
{
    // Native scene browser and non-overwriting native serialization.
    internal sealed partial class NativeSceneUiAdapter : IUiAdapter
    {
        internal static readonly NativeSceneUiAdapter Shared=new NativeSceneUiAdapter();
        public string Id { get { return "nativeScene"; } }
#if KK
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        private const BindingFlags S=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        private static object Field(object instance,string name)
        {
            var f=instance.GetType().GetField(name,I);
            if(f==null)throw new UiCommandException("unsupported_layout","Missing native scene field "+name);
            return f.GetValue(instance);
        }
        private static void Call(object instance,string name,params object[] args)
        {
            var m=instance.GetType().GetMethod(name,I,null,args.Select(a=>a.GetType()).ToArray(),null);
            if(m==null)throw new UiCommandException("unsupported_layout","Missing native scene callback "+name);
            m.Invoke(instance,args);
        }
        private static global::Studio.Studio Instance()
        {
            var s=global::Studio.Studio.Instance;
            if(s==null||s.sceneInfo==null||s.treeNodeCtrl==null)throw new UiCommandException("plugin_not_ready","Studio scene not ready");
            return s;
        }
        private static bool Loaded(string name){return SceneManager.GetSceneByName(name).isLoaded;}
        private static bool Busy(){return Loaded("StudioExit")||Loaded("StudioCheck")||Loaded("StudioNotification")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress;}
        private static SystemButtonCtrl SystemMenu()
        {
            var a=Resources.FindObjectsOfTypeAll<SystemButtonCtrl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy).ToArray();
            if(a.Length!=1)throw new UiCommandException("window_closed","Open native System tab first");
            return a[0];
        }
        private static string Normalize(string path){return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);}
        private static string Root(){return Normalize(Path.Combine(Path.Combine(UserData.Path,"studio"),"scene"));}
        private static bool OrdinaryDirectory(string path)
        {
            var root=Root();var full=Normalize(path);
            if(!full.Equals(root,StringComparison.OrdinalIgnoreCase)&&!full.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return false;
            return OrdinaryPath(full);
        }
        private static bool OrdinaryPath(string path)
        {
            for(var d=new DirectoryInfo(path);d!=null;d=d.Parent)
                if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            return true;
        }
        private static string Key(string text)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","");
        }
        private static string FolderKey(string path){return Key(Normalize(path).ToUpperInvariant());}
        private static string[] Folders()
        {
            var root=Root();
            if(!OrdinaryDirectory(root))throw new UiCommandException("unsupported_folder","Ordinary native scene root required");
            return Directory.GetDirectories(root).Where(OrdinaryDirectory)
                .Where(x=>!Path.GetFileName(x).StartsWith("KKStudioSocket_Stage_",StringComparison.Ordinal))
                .OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
        }
        private static string SceneKey(string path)
        {
            if(string.IsNullOrEmpty(path)||!Path.IsPathRooted(path)||!OrdinaryDirectory(Path.GetDirectoryName(path))||
                !Path.GetExtension(path).Equals(".png",StringComparison.OrdinalIgnoreCase))return null;
            var f=new FileInfo(path);
            if(!f.Exists||(f.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            return Key(Normalize(f.FullName).ToUpperInvariant()+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks);
        }
        private static string FileHash(string path)
        {
            using(var stream=File.OpenRead(path))using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
        }
        private Sprite _saveNoticeSprite;
        private bool _saveNoticePending,_saveNoticeSeen;
        private float _saveNoticeDeadline;
        private object SaveNotificationState()
        {
            bool visible=Loaded("StudioNotification");
            var notifications=visible?Resources.FindObjectsOfTypeAll<global::Studio.NotificationScene>()
                .Where(n=>n!=null&&n.gameObject.activeInHierarchy&&n.gameObject.scene.IsValid()).ToArray():
                new global::Studio.NotificationScene[0];
            var image=notifications.Length==1?Field(notifications[0],"imageMessage") as Image:null;
            bool exact=_saveNoticePending&&_saveNoticeSprite!=null&&image!=null&&image.sprite==_saveNoticeSprite;
            if(exact)_saveNoticeSeen=true;
            if(_saveNoticePending&&!visible&&(_saveNoticeSeen||Time.realtimeSinceStartup>_saveNoticeDeadline))
            {
                _saveNoticePending=false;_saveNoticeSprite=null;
            }
            return new{visible,exact,pending=_saveNoticePending,observed=_saveNoticeSeen,
                waitSeconds=global::Studio.NotificationScene.waitTime};
        }
        private string RequestSaveNotification(Sprite sprite)
        {
            _saveNoticeSprite=sprite;_saveNoticePending=true;_saveNoticeSeen=false;
            _saveNoticeDeadline=Time.realtimeSinceStartup+15f;
            try
            {
                global::Studio.NotificationScene.spriteMessage=sprite;
                global::Studio.NotificationScene.waitTime=1f;
                Manager.Scene.Instance.LoadReserve(new Manager.Scene.Data{levelName="StudioNotification",isAdd=true},false);
                return null;
            }
            catch(Exception e)
            {
                _saveNoticePending=false;_saveNoticeSprite=null;
                return e.GetBaseException().GetType().Name;
            }
        }

        private object SaveNew(UiCommand cmd)
        {
            if(cmd.value!=true)throw new UiCommandException("confirmation_required","Pass value:true to write a new scene file");
            if(Busy()||Loaded("StudioSceneLoad"))throw new UiCommandException("control_disabled","Close native modal and browser first");
            var menu=SystemMenu();
            if(!string.IsNullOrEmpty(cmd.option)&&cmd.option!="notify")throw new UiCommandException("invalid_value","Expected notify or no option");
            var notice=cmd.option=="notify"?Field(menu,"spriteSave") as Sprite:null;
            if(cmd.option=="notify"&&(notice==null||Manager.Scene.Instance==null))throw new UiCommandException("unsupported_layout","Native save notification unavailable");
            var studio=Instance();var ids=studio.dicObjectCtrl.Keys.OrderBy(x=>x).ToArray();
            if(cmd.objectIds==null||!cmd.objectIds.OrderBy(x=>x).SequenceEqual(ids))
                throw new UiCommandException("selection_mismatch","Pass complete current scene objectIds");
            var target=cmd.itemKey=="root"?Root():Folders().FirstOrDefault(x=>FolderKey(x)==cmd.itemKey);
            if(target==null||!OrdinaryDirectory(target))throw new UiCommandException("folder_not_found","Use root or a discovered direct child folder key");
            // Native serialization into a private directory; atomic no-replace publication.
            // Path-dependent plugin sidecars are not moved.
            var token=Guid.NewGuid().ToString("N");var name="KKStudioSocket_"+token+".png";
            var stageParent=Path.GetDirectoryName(Root());
            if(!OrdinaryPath(stageParent))throw new UiCommandException("unsupported_folder","Ordinary same-volume studio staging parent required");
            // BrowserFolders redirects saves inside userdata/studio/scene; stage outside that tree.
            var stage=Path.Combine(stageParent,"KKStudioSocket_Stage_"+token);var final=Path.Combine(target,name);
            if(Directory.Exists(stage)||File.Exists(stage)||File.Exists(final)||Directory.Exists(final))
                throw new UiCommandException("file_exists","Refusing to reuse any destination");
            Directory.CreateDirectory(stage);
            if(!OrdinaryPath(stage)||Directory.GetFileSystemEntries(stage).Length!=0)
                throw new UiCommandException("unsupported_folder","Staging directory must be new and ordinary");
            var temporary=Path.Combine(stage,name);
            try
            {
                foreach(var obj in studio.dicObjectCtrl.Values)obj.OnSavePreprocessing();
                studio.sceneInfo.cameraSaveData=studio.cameraCtrl.Export();
                if(!studio.sceneInfo.Save(temporary)||!File.Exists(temporary))
                    throw new UiCommandException("save_failed","Native scene serializer failed; staging evidence preserved");
                var info=new FileInfo(temporary);
                if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.Length<=8||Directory.GetFileSystemEntries(stage).Length!=1)
                    throw new UiCommandException("save_failed","Unexpected serializer output; staging evidence preserved");
                var sha=FileHash(temporary);var bytes=info.Length;
                if(!OrdinaryDirectory(target)||!OrdinaryPath(stage))
                    throw new UiCommandException("unsupported_folder","Destination changed during serialization");
                File.Move(temporary,final);
                Directory.Delete(stage,false);
                var finalInfo=new FileInfo(final);
                if(!finalInfo.Exists||finalInfo.Length!=bytes||FileHash(final)!=sha)
                    throw new UiCommandException("unexpected_readback","Published scene did not match staged serialization");
                var noticeError=notice==null?null:RequestSaveNotification(notice);
                return new{name,folderKey=FolderKey(target),itemKey=SceneKey(final),sha256=sha,bytes,objectCount=ids.Length,notificationRequested=notice!=null&&noticeError==null,notificationError=noticeError};
            }
            catch
            {
                // Preserve nonempty staging directories or published files on uncertain failure.
                if(OrdinaryPath(stage)&&Directory.GetFileSystemEntries(stage).Length==0)Directory.Delete(stage,false);
                throw;
            }
        }
        private static SceneLoadScene Browser()
        {
            var b=Resources.FindObjectsOfTypeAll<SceneLoadScene>().Where(x=>x!=null&&x.gameObject.activeInHierarchy&&x.gameObject.scene.IsValid()).ToArray();
            if(b.Length>1)throw new UiCommandException("unsupported_layout","Ambiguous native scene browser");
            return b.Length==1?b[0]:null;
        }
        private static string[] Paths(SceneLoadScene b)
        {
            var paths=Field(b,"listPath") as IEnumerable<string>;
            if(paths==null)throw new UiCommandException("plugin_not_ready","Native scene list not ready");
            return paths.ToArray();
        }
        private static int Page()
        {
            var f=typeof(SceneLoadScene).GetField("page",S);
            if(f==null)throw new UiCommandException("unsupported_layout","Native page field unavailable");
            return (int)f.GetValue(null);
        }
        private static ThumbnailNode[] Nodes(SceneLoadScene b)
        {
            var n=Field(b,"buttonThumbnail") as ThumbnailNode[];
            if(n==null||n.Length!=12||n.Any(x=>x==null))throw new UiCommandException("unsupported_layout","Expected 12 native thumbnail slots");
            return n;
        }
        private static bool PreviewOpen(SceneLoadScene b)
        {
            var c=(Canvas)Field(b,"canvasWork");return c!=null&&c.enabled&&c.gameObject.activeInHierarchy;
        }
        private static object Preview(SceneLoadScene b)
        {
            var paths=Paths(b);var page=Page();var row=(int)Field(b,"select");var slot=row-12*page;
            var open=PreviewOpen(b);var image=(RawImage)Field(b,"imageThumbnail");var group=(CanvasGroup)Field(b,"canvasGroupWork");
            if(image==null||group==null)throw new UiCommandException("unsupported_layout","Native preview fields missing");
            var exact=open&&row>=0&&row<paths.Length&&slot>=0&&slot<12&&image.texture!=null&&image.texture==Nodes(b)[slot].texture;
            return new{visible=open,exact,row,page,itemKey=exact?SceneKey(paths[row]):null,interactable=open&&group.interactable,
                width=exact?image.texture.width:0,height=exact?image.texture.height:0,
                loadEnabled=open&&((Button)Field(b,"buttonLoad")).IsInteractable(),
                importEnabled=open&&((Button)Field(b,"buttonImport")).IsInteractable(),
                deleteEnabled=open&&((Button)Field(b,"buttonDelete")).IsInteractable(),
                cancelEnabled=open&&((Button)Field(b,"buttonCancel")).IsInteractable()};
        }
        private SceneLoadScene _deleteBrowser;
        private int _deleteRow=-1,_deleteDialogId;
        private string _deleteToken,_deletePath,_deleteKey,_deleteHash;
        private float _deleteDeadline;
        private void ClearDelete()
        {
            _deleteBrowser=null;_deleteRow=-1;_deleteDialogId=0;
            _deleteToken=null;_deletePath=null;_deleteKey=null;_deleteHash=null;_deleteDeadline=0;
        }
        private static global::Studio.CheckScene DeleteDialog(SceneLoadScene browser)
        {
            if(browser==null||!Loaded("StudioCheck"))return null;
            var ds=Resources.FindObjectsOfTypeAll<global::Studio.CheckScene>()
                .Where(d=>d!=null&&d.gameObject.activeInHierarchy&&d.gameObject.scene.IsValid()).ToArray();
            if(ds.Length!=1)return null;
            var yf=typeof(global::Studio.CheckScene).GetField("unityActionYes",S);
            var nf=typeof(global::Studio.CheckScene).GetField("unityActionNo",S);
            if(yf==null||nf==null)throw new UiCommandException("unsupported_layout","Native confirmation callbacks missing");
            var y=yf.GetValue(null) as UnityAction;var n=nf.GetValue(null) as UnityAction;
            if(y==null||n==null||y.GetInvocationList().Length!=1||n.GetInvocationList().Length!=1||
                !object.ReferenceEquals(y.Target,browser)||!object.ReferenceEquals(n.Target,browser)||
                y.Method.Name!="OnSelectDeleteYes"||n.Method.Name!="OnSelectDeleteNo"||
                y.Method.DeclaringType!=typeof(SceneLoadScene)||n.Method.DeclaringType!=typeof(SceneLoadScene))return null;
            return ds[0];
        }
        private static Button DeleteButton(global::Studio.CheckScene dialog,bool yes)
        {
            var node=Field(dialog,yes?"buttonYes":"buttonNo") as VoiceNode;
            var button=node==null?null:Field(node,"m_Button") as Button;
            if(button==null)throw new UiCommandException("unsupported_layout","Native confirmation button missing");
            return button;
        }
        private bool ExactDeleteSelection(SceneLoadScene b,int row,string key,string path)
        {
            if(b==null||!PreviewOpen(b)||_selectedBrowserId!=b.GetInstanceID()||
                _selectedRow!=row||_selectedKey!=key||(int)Field(b,"select")!=row)return false;
            var paths=Paths(b);int slot=row-12*Page();
            return row>=0&&row<paths.Length&&slot>=0&&slot<12&&
                Normalize(paths[row]).Equals(Normalize(path),StringComparison.OrdinalIgnoreCase)&&
                SceneKey(paths[row])==key&&
                ((RawImage)Field(b,"imageThumbnail")).texture!=null&&
                ((RawImage)Field(b,"imageThumbnail")).texture==Nodes(b)[slot].texture;
        }
        private object DeleteState()
        {
            bool visible=Loaded("StudioCheck");
            if(!visible&&_deleteToken!=null&&(_deleteDialogId!=0||Time.realtimeSinceStartup>_deleteDeadline))ClearDelete();
            var dialog=DeleteDialog(_deleteBrowser);
            if(dialog!=null&&_deleteDialogId==0)_deleteDialogId=dialog.GetInstanceID();
            bool exact=dialog!=null&&dialog.GetInstanceID()==_deleteDialogId;
            bool matches=exact&&ExactDeleteSelection(_deleteBrowser,_deleteRow,_deleteKey,_deletePath);
            return new{visible,exact,pending=_deleteToken!=null,token=exact?_deleteToken:null,
                row=_deleteRow,itemKey=exact?_deleteKey:null,name=exact?Path.GetFileName(_deletePath):null,
                selectionMatches=matches,yesEnabled=exact&&DeleteButton(dialog,true).IsInteractable(),
                noEnabled=exact&&DeleteButton(dialog,false).IsInteractable(),timeScale=Time.timeScale};
        }
        private object OpenDelete(SceneLoadScene b,UiCommand cmd)
        {
            DeleteState();
            if(_deleteToken!=null||Busy())throw new UiCommandException("control_disabled","Native modal already active or pending");
            int row=cmd.row??-1;
            var paths=Paths(b);
            if(row<0||row>=paths.Length||string.IsNullOrEmpty(cmd.itemKey)||
                !ExactDeleteSelection(b,row,cmd.itemKey,paths[row]))
                throw new UiCommandException("selection_mismatch","Select exact native thumbnail through this adapter first");
            var path=Normalize(paths[row]);var hash=FileHash(path);
            if(hash!=_selectedHash)throw new UiCommandException("target_changed","Scene content changed since selection");
            var group=(CanvasGroup)Field(b,"canvasGroupWork");var button=(Button)Field(b,"buttonDelete");
            if(!group.interactable||button==null||!button.gameObject.activeInHierarchy||!button.IsInteractable())
                throw new UiCommandException("control_disabled","Native delete unavailable");
            _deleteBrowser=b;_deleteRow=row;_deleteKey=cmd.itemKey;_deletePath=path;_deleteHash=hash;
            _deleteToken=Guid.NewGuid().ToString("N");_deleteDeadline=Time.realtimeSinceStartup+15f;
            try{Call(b,"OnClickDelete");}
            catch{ClearDelete();throw;}
            return new{pending=true,row,itemKey=cmd.itemKey,name=Path.GetFileName(path)};
        }
        private object ResolveDelete(UiCommand cmd)
        {
            if(_deleteToken==null||cmd.itemKey!=_deleteToken||!cmd.value.HasValue)
                throw new UiCommandException("confirmation_required","Use current deleteState token and an explicit boolean");
            var dialog=DeleteDialog(_deleteBrowser);
            if(dialog==null||_deleteDialogId==0||dialog.GetInstanceID()!=_deleteDialogId)
                throw new UiCommandException("selection_mismatch","Expected exact native delete confirmation");
            if(cmd.value.Value)
            {
                if(cmd.row!=_deleteRow||cmd.name!=_deleteKey||
                    !ExactDeleteSelection(_deleteBrowser,_deleteRow,_deleteKey,_deletePath))
                    throw new UiCommandException("selection_mismatch","Use unchanged selected row and item key as name");
                if(FileHash(_deletePath)!=_deleteHash)
                    throw new UiCommandException("target_changed","Scene content changed since confirmation opened");
            }
            var button=DeleteButton(dialog,cmd.value.Value);
            if(!button.gameObject.activeInHierarchy||!button.IsInteractable())
                throw new UiCommandException("control_disabled","Native confirmation button disabled");
            var path=_deletePath;var key=_deleteKey;
            bool confirmed=cmd.value.Value;
            button.onClick.Invoke();
            ClearDelete();
            if(confirmed)
            {
                ClearPreviewIdentity();
                if(File.Exists(path))throw new UiCommandException("unexpected_readback","Native delete left selected file present");
            }
            return new{pending=true,confirmed,itemKey=key};
        }

        private int _selectedBrowserId;
        private int _selectedRow=-1;
        private string _selectedKey,_selectedHash;
        private bool _operationPending;
        private string _operation,_operationResult,_operationKey;
        private int _loadedObjects;
        private void ClearPreviewIdentity(){_selectedBrowserId=0;_selectedRow=-1;_selectedKey=null;_selectedHash=null;}
        private object Operation()
        {
            return new{pending=_operationPending,operation=_operation,result=_operationResult,itemKey=_operationKey,loadedObjects=_loadedObjects};
        }
        // A bounded structural preflight, not a complete parser or a guarantee of load success.
        internal static bool SceneHeader(string path)
        {
            try
            {
                using(var stream=File.OpenRead(path))
                using(var reader=new BinaryReader(stream))
                {
                    if(!reader.ReadBytes(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}))return false;
                    bool ended=false;
                    for(int i=0;i<100000&&stream.Position<=stream.Length-12;i++)
                    {
                        long length=((long)reader.ReadByte()<<24)|((long)reader.ReadByte()<<16)|((long)reader.ReadByte()<<8)|reader.ReadByte();
                        var type=Encoding.ASCII.GetString(reader.ReadBytes(4));
                        if(length>stream.Length-stream.Position-4)return false;
                        stream.Seek(length+4,SeekOrigin.Current);
                        if(type=="IEND"){ended=length==0;break;}
                    }
                    if(!ended||stream.Position>=stream.Length)return false;
                    int size=reader.ReadByte();
                    if(size<3||size>32||stream.Length-stream.Position<size+4)return false;
                    var version=new Version(Encoding.ASCII.GetString(reader.ReadBytes(size)));
                    int count=reader.ReadInt32();
                    return version.CompareTo(Instance().sceneInfo.version)<=0&&count>=0&&count<=100000;
                }
            }
            catch(ArgumentException){return false;}
            catch(IOException){return false;}
            catch(FormatException){return false;}
            catch(OverflowException){return false;}
        }
        private static bool SameObjects(int[] ids,ObjectCtrlInfo[] refs)
        {
            var objects=Instance().dicObjectCtrl;
            if(objects.Count!=ids.Length||ids.Length!=refs.Length)return false;
            for(int i=0;i<ids.Length;i++)
            {
                ObjectCtrlInfo o;
                if(!objects.TryGetValue(ids[i],out o)||!object.ReferenceEquals(o,refs[i]))return false;
            }
            return true;
        }
        private object BeginOperation(SceneLoadScene b,UiCommand cmd)
        {
            if(cmd.option!="load"&&cmd.option!="import")throw new UiCommandException("invalid_value","Expected load or import");
            if(cmd.value!=true)throw new UiCommandException("confirmation_required","Pass value:true to load or import");
            var ids=Instance().dicObjectCtrl.Keys.OrderBy(x=>x).ToArray();
            if(cmd.objectIds==null||!cmd.objectIds.OrderBy(x=>x).SequenceEqual(ids))
                throw new UiCommandException("selection_mismatch","Pass complete current scene objectIds");
            var paths=Paths(b);var row=(int)Field(b,"select");var slot=row-12*Page();
            if(!PreviewOpen(b)||row<0||row>=paths.Length||slot<0||slot>=12||cmd.row!=row||
                _selectedBrowserId!=b.GetInstanceID()||_selectedRow!=row||_selectedKey!=cmd.itemKey||
                SceneKey(paths[row])==null||SceneKey(paths[row])!=cmd.itemKey||
                ((RawImage)Field(b,"imageThumbnail")).texture!=Nodes(b)[slot].texture)
                throw new UiCommandException("selection_mismatch","Select exact native thumbnail through this adapter first");
            var group=(CanvasGroup)Field(b,"canvasGroupWork");
            var button=(Button)Field(b,cmd.option=="load"?"buttonLoad":"buttonImport");
            if(!group.interactable||button==null||!button.IsInteractable())
                throw new UiCommandException("control_disabled","Native preview action unavailable");
            var path=paths[row];var hash=FileHash(path);
            if(hash!=_selectedHash)throw new UiCommandException("target_changed","Scene content changed since selection");
            if(!SceneHeader(path))throw new UiCommandException("scene_not_valid","Native scene header preflight rejected the file");
            var refs=ids.Select(id=>Instance().dicObjectCtrl[id]).ToArray();
            _operationPending=true;_operation=cmd.option;_operationResult="pending";_operationKey=cmd.itemKey;_loadedObjects=0;
            try
            {
                // Same lifecycle-safe sequence as the native load API; unload the browser
                // before native serialization callbacks can replace or import objects.
                Call(b,"OnClickCancel");Call(b,"OnClickClose");
                ClearPreviewIdentity();
                Instance().StartCoroutine(ExecuteOperation(path,hash,cmd.itemKey,cmd.option,ids,refs));
            }
            catch{_operationPending=false;_operationResult="failed";throw;}
            return Operation();
        }
        private IEnumerator ExecuteOperation(string path,string hash,string key,string action,int[] ids,ObjectCtrlInfo[] refs)
        {
            bool observed=false;
            EventHandler<SceneLoadEventArgs> handler=(sender,args)=>{
                if(args.Operation==(action=="load"?SceneOperationKind.Load:SceneOperationKind.Import))
                {observed=true;_loadedObjects=args.LoadedObjects.Count;}
            };
            StudioSaveLoadApi.SceneLoad+=handler;
            try
            {
                float deadline=Time.realtimeSinceStartup+15f;
                yield return null;
                while(Loaded("StudioSceneLoad")||Busy())
                {
                    if(Time.realtimeSinceStartup>=deadline){_operationResult="loader_timeout";yield break;}
                    yield return null;
                }
                if(SceneKey(path)!=key||FileHash(path)!=hash||!SceneHeader(path))
                {_operationResult="target_changed";yield break;}
                if(!SameObjects(ids,refs)){_operationResult="scene_changed";yield break;}
                if(action=="load")yield return Instance().LoadSceneCoroutine(path);
                else if(!Instance().ImportScene(path)){_operationResult="native_failed";yield break;}
                deadline=Time.realtimeSinceStartup+15f;
                while(Busy()||!observed)
                {
                    if(Time.realtimeSinceStartup>=deadline){_operationResult="readback_timeout";yield break;}
                    yield return null;
                }
                _operationResult="completed";
            }
            finally
            {
                StudioSaveLoadApi.SceneLoad-=handler;
                _operationPending=false;
                if(_operationResult=="pending")_operationResult="failed";
            }
        }

        private object State()
        {
            if(_deleteToken!=null)DeleteState();
            if(_saveNoticePending)SaveNotificationState();
            var b=Browser();
            return new{browserVisible=b!=null,loaderSceneLoaded=Loaded("StudioSceneLoad"),busy=Busy()||_operationPending||_deleteToken!=null||_saveNoticePending,
                page=Page(),pages=b==null?0:(int)Field(b,"pageNum"),total=b==null?0:Paths(b).Length,
                previewVisible=b!=null&&PreviewOpen(b)};
        }
        private static object PageItems(SceneLoadScene b)
        {
            var paths=Paths(b);var nodes=Nodes(b);var page=Page();
            return new{page,total=paths.Length,items=nodes.Select((n,i)=>new{slot=i,row=page*12+i,
                name=page*12+i>=0&&page*12+i<paths.Length?Path.GetFileName(paths[page*12+i]):null,
                itemKey=page*12+i>=0&&page*12+i<paths.Length?SceneKey(paths[page*12+i]):null,
                available=n.gameObject.activeInHierarchy&&n.interactable&&n.button!=null&&n.button.IsInteractable()&&n.texture!=null,
                width=n.texture==null?0:n.texture.width,height=n.texture==null?0:n.texture.height}).ToArray()};
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=global::Studio.Studio.Instance!=null,actions=new[]{"state","folders","saveNew","timestampSaveState","timestampSave","saveNotificationState","openBrowser","closeBrowser","setPage","pageItems","preview","selectThumbnail","cancelThumbnail","executePreview","operation","openDelete","deleteState","resolveDelete"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            Instance();
            if(cmd.action=="state")return State();
            if(cmd.action=="operation")return Operation();
            if(cmd.action=="saveNotificationState")return SaveNotificationState();
            if(_saveNoticePending){SaveNotificationState();if(_saveNoticePending)throw new UiCommandException("control_disabled","Native save notification pending");}
            if(cmd.action=="deleteState")return DeleteState();
            if(cmd.action=="resolveDelete")return ResolveDelete(cmd);
            if(_deleteToken!=null){DeleteState();if(_deleteToken!=null)throw new UiCommandException("control_disabled","Native delete confirmation pending");}
            if(_operationPending)throw new UiCommandException("control_disabled","Native scene operation pending");
            if(cmd.action=="folders")
            {
                var f=Folders();
                var items=f.Skip(cmd.offset).Take(cmd.limit).Select(x=>new{name=Path.GetFileName(x),itemKey=FolderKey(x)}).ToArray();
                return new{rootKey="root",total=f.Length,items,nextOffset=(long)cmd.offset+items.Length<f.Length?(int?)(cmd.offset+items.Length):null};
            }
            if(cmd.action=="saveNew")return SaveNew(cmd);
            if(cmd.action=="timestampSaveState")return TimestampSaveState();
            if(cmd.action=="timestampSave")return TimestampSave(cmd);
            var b=Browser();
            if(Busy())throw new UiCommandException("control_disabled","Native scene operation or modal active");
            if(cmd.action=="openBrowser")
            {
                if(b==null)
                {
                    if(Loaded("StudioSceneLoad"))throw new UiCommandException("control_disabled","Native browser transitioning");
                    Call(SystemMenu(),"OnClickLoad");
                }
                return State();
            }
            if(b==null)throw new UiCommandException("window_closed","Open native scene browser first");
            if(cmd.action=="preview")return Preview(b);
            if(cmd.action=="pageItems")return PageItems(b);
            if(cmd.action=="executePreview")return BeginOperation(b,cmd);
            if(cmd.action=="openDelete")return OpenDelete(b,cmd);
            if(cmd.action=="cancelThumbnail")
            {
                var paths=Paths(b);var row=(int)Field(b,"select");var slot=row-12*Page();
                if(!PreviewOpen(b)||row<0||row>=paths.Length||slot<0||slot>=12||cmd.row!=row||
                    SceneKey(paths[row])==null||SceneKey(paths[row])!=cmd.itemKey||
                    ((RawImage)Field(b,"imageThumbnail")).texture!=Nodes(b)[slot].texture)
                    throw new UiCommandException("selection_mismatch","Use exact selected preview row and key");
                Call(b,"OnClickCancel");ClearPreviewIdentity();
                if(PreviewOpen(b))throw new UiCommandException("unexpected_readback","Native preview still visible");
                return Preview(b);
            }
            if(PreviewOpen(b))throw new UiCommandException("preview_open","Cancel native preview first");
            if(cmd.action=="closeBrowser"){Call(b,"OnClickClose");ClearPreviewIdentity();return State();}
            if(cmd.action=="setPage")
            {
                var paths=Paths(b);var page=Page();int pages=(int)Field(b,"pageNum");
                if(cmd.row!=page||cmd.destination!=paths.Length)throw new UiCommandException("selection_mismatch","Use current page as row and total as destination");
                if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number<0||cmd.number>=pages)
                    throw new UiCommandException("invalid_value","Use a valid native page index");
                int target=(int)cmd.number.Value;
                if(target!=page)Call(b,"OnClickPage",target);
                if(Page()!=target)throw new UiCommandException("unexpected_readback","Native page did not change");
                return State();
            }
            if(cmd.action=="selectThumbnail")
            {
                var paths=Paths(b);int row=cmd.row??-1;int slot=row-12*Page();
                if(row<0||row>=paths.Length||slot<0||slot>=12)throw new UiCommandException("target_not_found","Use exact visible thumbnail row");
                var key=SceneKey(paths[row]);
                if(key==null||key!=cmd.itemKey)throw new UiCommandException("selection_mismatch","Use current scene key");
                var n=Nodes(b)[slot];
                if(!n.gameObject.activeInHierarchy||!n.interactable||n.button==null||!n.button.IsInteractable()||n.texture==null)
                    throw new UiCommandException("control_disabled","Native thumbnail unavailable");
                var hash=FileHash(paths[row]);
                Call(b,"OnClickThumbnail",slot);
                if(!PreviewOpen(b)||(int)Field(b,"select")!=row||((RawImage)Field(b,"imageThumbnail")).texture!=n.texture)
                    throw new UiCommandException("unexpected_readback","Native thumbnail preview did not match");
                _selectedBrowserId=b.GetInstanceID();_selectedRow=row;_selectedKey=key;_selectedHash=hash;
                return Preview(b);
            }
            throw new UiCommandException("unknown_action","Unknown native scene action");
#else
            throw new UiCommandException("unsupported_game","Native scene adapter is verified for KK only");
#endif
        }
    }
}
