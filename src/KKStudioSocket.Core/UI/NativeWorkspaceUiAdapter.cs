using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KKAPI.Studio.SaveLoad;
using Studio;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Native root tabs and bounded tree selection. No simulated keyboard/mouse input.
    internal sealed partial class NativeWorkspaceUiAdapter : IUiAdapter
    {
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        private static readonly string[] Tabs={"add","manipulate","sound","system"};
        public string Id {get{return "nativeWorkspace";}}
        private static Studio.Studio StudioInstance()
        {
            var s=Studio.Studio.Instance;
            if(s==null||s.treeNodeCtrl==null)throw new UiCommandException("plugin_not_ready","Studio workspace unavailable");
            return s;
        }
        private static object Field(object o,string n)
        {
            var f=o.GetType().GetField(n,I);
            if(f==null)throw new UiCommandException("unsupported_layout","Missing native workspace field "+n);
            return f.GetValue(o);
        }
        private static RootButtonCtrl Root()
        {
            var a=Resources.FindObjectsOfTypeAll<RootButtonCtrl>().Where(r=>r!=null&&r.gameObject.activeInHierarchy).ToArray();
            if(a.Length!=1)throw new UiCommandException("selection_not_ready","Native root menu not ready");
            return a[0];
        }
        private static Array Entries(RootButtonCtrl r)
        {
            var a=Field(r,"ciArray") as Array;
            if(a==null||a.Length!=Tabs.Length||Tabs.Any(n=>Array.IndexOf(a,Field(r,n))<0))
                throw new UiCommandException("unsupported_layout","Native root menu layout changed");
            return a;
        }
        private static object Menu(RootButtonCtrl r)
        {
            var a=Entries(r);
            return new {tab=Tabs.FirstOrDefault(n=>Array.IndexOf(a,Field(r,n))==r.select)??"none",
                tabs=Tabs.Select(n=>{
                    var entry=Field(r,n);
                    if(n=="manipulate")return new{name=n,active=StudioInstance().manipulatePanelCtrl.gameObject.activeInHierarchy};
                    var go=Field(entry,"objRoot") as GameObject;
                    if(go==null)throw new UiCommandException("unsupported_layout","Native root tab object missing");
                    return new{name=n,active=go.activeInHierarchy};
                }).ToArray()};
        }
        private static object Selection()
        {
            var s=StudioInstance();
            return new{objectIds=s.treeNodeCtrl.selectObjectCtrl.Select(o=>o.objectInfo.dicKey).ToArray(),
                guideIds=(GuideObjectManager.Instance.selectObjects??new GuideObject[0]).Where(g=>g!=null).Select(g=>g.dicKey).ToArray()};
        }
        private static ObjectCtrlInfo Find(int? id)
        {
            ObjectCtrlInfo o;
            if(!id.HasValue||!StudioInstance().dicObjectCtrl.TryGetValue(id.Value,out o)||o.treeNodeObject==null||o.treeNodeObject.imageSelect==null)
                throw new UiCommandException("object_not_found","Use exact current tree objectId");
            return o;
        }
        private static bool ReviewedVisibilityItem(OCIItem item)
        {
            if(item==null)return false;
            int g=item.itemInfo.group,c=item.itemInfo.category,id=item.itemInfo.no;
            if(g==0&&c==0&&id==1)return true;
#if KK
            string asset=null;
            if(g==1&&c==6&&id==652)asset="o_koi_stu_asufaruto00_01";
            else if(g==1&&c==8&&id==670)asset="o_koi_stu_block00_01";
            else if(g==2&&c==12&&id==58)asset="p_koi_stu_table00_00";
            else if(g==2&&c==12&&id==53)asset="p_koi_stu_desk00_00";
            else if(g==2&&c==13&&id==67)asset="p_koi_stu_isu00_00";
            else if(g==2&&c==15&&id==103)asset="p_koi_stu_kodana00_00";
            else if(g==2&&c==13&&id==68)asset="p_koi_stu_isu03_00";
            else if(g==2&&c==13&&id==69)asset="p_koi_stu_isu06_00";
            else if(g==2&&c==13&&id==72)asset="p_koi_stu_isu05_00";
            else if(g==2&&c==15&&id==104)asset="p_koi_stu_kodana01_00";
            else if(g==2&&c==15&&id==108)asset="p_koi_stu_tana03_00";
            else if(g==2&&c==15&&id==120)asset="p_koi_stu_kitana00_00";
            else if(g==1&&c==6&&id==653)asset="o_koi_stu_yuka_03_01";
            else if(g==1&&c==6&&id==654)asset="o_koi_stu_yuka_04_01";
            else if(g==1&&c==6&&id==656)asset="o_koi_stu_yuka_00_01";
            else if(g==1&&c==6&&id==658)asset="o_koi_stu_yuka_05_01";
            else if(g==1&&c==6&&id==660)asset="o_koi_stu_yuka_08_01";
            else if(g==1&&c==8&&id==671)asset="o_koi_stu_block01_01";
            else if(g==1&&c==8&&id==894)asset="o_koi_stu_wall00_01";
            else if(g==1&&c==8&&id==899)asset="o_koi_stu_kinokabe00_01";
            else if(g==1&&c==6&&id==657)asset="o_koi_stu_yuka_01_01";
            else if(g==1&&c==6&&id==659)asset="o_koi_stu_yuka_06_01";
            else if(g==1&&c==6&&id==661)asset="o_koi_stu_yuka_09_01";
            else if(g==1&&c==8&&id==893)asset="p_koi_stu_wallita00_01";
            else if(g==1&&c==8&&id==895)asset="p_koi_stu_wallita01_01";
            else if(g==1&&c==8&&id==896)asset="p_koi_stu_wallita02_01";
            else if(g==2&&c==12&&id==54)asset="p_koi_stu_desk02_00";
            else if(g==2&&c==13&&id==70)asset="p_koi_stu_isu07_00";
            else if(g==1&&c==6&&id==655)asset="o_koi_stu_cyurinyuka00_01";
            else if(g==1&&c==8&&id==997)asset="o_koi_stu_ishirwnga00_01";
            else if(g==2&&c==15&&id==105)asset="p_koi_stu_kodana02_00";
            else if(g==2&&c==15&&id==106)asset="p_koi_stu_kodana02a_00";
            else if(g==2&&c==15&&id==109)asset="p_koi_stu_tana04_00";
            else if(g==2&&c==15&&id==110)asset="p_koi_stu_tana05_00";
            else if(g==2&&c==15&&id==111)asset="p_koi_stu_tana06_00";
            else if(g==2&&c==15&&id==112)asset="p_koi_stu_tana07_00";
            else if(g==2&&c==15&&id==121)asset="p_koi_stu_kitana00a_00";
            else if(g==2&&c==15&&id==122)asset="p_koi_stu_kitana01_00";
            else if(g==2&&c==15&&id==123)asset="p_koi_stu_kitana01a_00";
            else if(g==2&&c==15&&id==124)asset="p_koi_stu_kitana02_00";
            else if(g==2&&c==15&&id==125)asset="p_koi_stu_kitana02a_00";
            else if(g==2&&c==15&&id==127)asset="p_koi_stu_kodana04_00";
            else if(g==2&&c==15&&id==128)asset="p_koi_stu_kodana05_00";
            else if(g==2&&c==15&&id==129)asset="p_koi_stu_kodana06_00";
            else if(g==2&&c==15&&id==130)asset="p_koi_stu_tana08_00";
            else if(g==2&&c==15&&id==114)asset="p_koi_stu_syokkidana00_00";
            else if(g==2&&c==15&&id==115)asset="p_koi_stu_kidana00_00";
            else if(g==2&&c==15&&id==107)asset="p_koi_stu_tvtana00_00";
            else if(g==2&&c==15&&id==113)asset="p_koi_stu_tana17_00";
            else if(g==2&&c==15&&id==116)asset="p_koi_stu_tana00_00";
            else if(g==2&&c==15&&id==117)asset="p_koi_stu_tana00a_00";
            else if(g==2&&c==12&&id==55)asset="p_koi_stu_desk01_00";
            else if(g==2&&c==12&&id==56)asset="p_koi_stu_desk03_00";
            else if(g==2&&c==12&&id==682)asset="p_koi_stu_kyoutaku00_01";
            else if(g==1&&c==6&&id==738)asset="p_koi_stu_taiikuyuka_00_00";
            else if(g==1&&c==8&&id==739)asset="p_koi_stu_taikukabe00_00";
            else if(g==1&&c==7&&id==19)asset="p_koi_stu_husuma00_00";
            else if(g==1&&c==7&&id==20)asset="p_koi_stu_husuma01_00";
            else if(g==1&&c==7&&id==21)asset="p_koi_stu_shawerdoa00_00";
            else if(g==1&&c==7&&id==22)asset="p_koi_stu_syouzi00_00";
            else if(g==1&&c==7&&id==23)asset="p_koi_stu_syouzi01_00";
            else if(g==1&&c==7&&id==24)asset="p_koi_stu_to00_00";
            else if(g==1&&c==7&&id==25)asset="p_koi_stu_toiletdoa00_00";
            else if(g==1&&c==7&&id==26)asset="p_koi_stu_toiletdoa01_00";
            else if(g==1&&c==7&&id==892)asset="o_koi_stu_watobira00_01";
            else if(g==1&&c==9&&id==34)asset="p_koi_stu_kaidan00_00";
            else if(g==1&&c==9&&id==676)asset="o_koi_stu_kaidan00_01";
            else if(g==1&&c==9&&id==677)asset="o_koi_stu_kaidan01_01";
            else if(g==1&&c==76&&id==989)asset="o_koi_stu_bir00_01";
            else if(g==1&&c==76&&id==990)asset="o_koi_stu_bir01_01";
            else if(g==1&&c==76&&id==991)asset="o_koi_stu_bir02_01";
            else if(g==2&&c==14&&id==27)asset="p_koi_stu_shawerwall00_00";
            else if(g==2&&c==14&&id==28)asset="p_koi_stu_shawerwall01_00";
            else if(g==2&&c==14&&id==29)asset="p_koi_stu_shawerwall02_00";
            else if(g==2&&c==14&&id==30)asset="p_koi_stu_toiletwall00_00";
            else if(g==2&&c==14&&id==31)asset="p_koi_stu_toiletwall01_00";
            else if(g==2&&c==14&&id==32)asset="p_koi_stu_toiletwall02_00";
            else if(g==2&&c==14&&id==33)asset="p_koi_stu_toiletwall03_00";
            else if(g==2&&c==14&&id==189)asset="p_koi_stu_part00_00";
            if(asset==null)return false;
            var catalog=global::Studio.Info.Instance.dicItemLoadInfo;
            if(catalog==null||!catalog.ContainsKey(g)||!catalog[g].ContainsKey(c)||!catalog[g][c].ContainsKey(id))return false;
            var info=catalog[g][c][id];
            return info!=null&&info.manifest=="studio00"&&info.bundlePath=="studio/00.unity3d"&&info.fileName==asset;
#else
            return false;
#endif
        }
        private static object Node(ObjectCtrlInfo o)
        {
            var n=o.treeNodeObject;
            var parent=n.parent==null?null:StudioInstance().dicInfo[n.parent];
            var item=o as OCIItem;
            var folder=o as OCIFolder;
            return new{objectId=o.objectInfo.dicKey,name=n.textName,parentId=parent==null?(int?)null:parent.objectInfo.dicKey,
                children=n.childCount,expanded=n.treeState==TreeNodeObject.TreeState.Open,visible=n.visible,active=n.gameObject.activeInHierarchy,
                itemActive=item==null?(bool?)null:item.objectItem.activeInHierarchy,
                itemVisible=item==null?(bool?)null:item.visible, rendererCount=item==null?(int?)null:item.objectItem.GetComponentsInChildren<Renderer>().Length,
                enabledRenderers=item==null?(int?)null:item.objectItem.GetComponentsInChildren<Renderer>().Count(r=>r.enabled),
                worldPosition=o.guideObject==null||o.guideObject.transformTarget==null?null:new[]{o.guideObject.transformTarget.position.x,o.guideObject.transformTarget.position.y,o.guideObject.transformTarget.position.z},
                folderName=folder==null?null:folder.name,selected=StudioInstance().treeNodeCtrl.selectNodes.Contains(n)};
        }
        // Native modal identity and destructive action confirmation are explicit.
        private static bool InitFixtureEnabled(){return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_FIXTURE_DIR"));}
        private string _initToken;
        private int[] _initIds;
        private ObjectCtrlInfo[] _initObjects;
        private SystemButtonCtrl _initMenu;
        private int _initDialogId;
        private float _initDeadline;
        private static bool SceneLoaded(string name){return SceneManager.GetSceneByName(name).isLoaded;}
        private static SystemButtonCtrl SystemMenu()
        {
            var all=Resources.FindObjectsOfTypeAll<SystemButtonCtrl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy).ToArray();
            if(all.Length!=1)throw new UiCommandException("window_closed","Open the native System tab first");
            return all[0];
        }
        private static void CallSystem(SystemButtonCtrl menu,string name)
        {
            var m=typeof(SystemButtonCtrl).GetMethod(name,I,null,Type.EmptyTypes,null);
            if(m==null)throw new UiCommandException("unsupported_layout","Native System callback missing");
            m.Invoke(menu,null);
        }
        private static int[] CurrentIds(){return StudioInstance().dicObjectCtrl.Keys.OrderBy(x=>x).ToArray();}
        private static bool SameIds(int[] a,int[] b){return a!=null&&b!=null&&a.OrderBy(x=>x).SequenceEqual(b);}
        private bool SameObjects(int[] ids)
        {
            if(!SameIds(_initIds,ids)||_initObjects==null||_initObjects.Length!=ids.Length)return false;
            var objects=StudioInstance().dicObjectCtrl;
            for(int i=0;i<ids.Length;i++)
                if(!object.ReferenceEquals(_initObjects[i],objects[ids[i]]))return false;
            return true;
        }
        private static global::Studio.CheckScene InitDialog(SystemButtonCtrl menu)
        {
            if(menu==null||!SceneLoaded("StudioCheck"))return null;
            var dialogs=Resources.FindObjectsOfTypeAll<global::Studio.CheckScene>().Where(x=>x!=null&&x.gameObject.activeInHierarchy&&x.gameObject.scene.IsValid()).ToArray();
            if(dialogs.Length!=1)return null;
            const BindingFlags flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
            var yes=typeof(global::Studio.CheckScene).GetField("unityActionYes",flags);
            var no=typeof(global::Studio.CheckScene).GetField("unityActionNo",flags);
            if(yes==null||no==null)throw new UiCommandException("unsupported_layout","Native confirmation callbacks missing");
            var y=yes.GetValue(null) as UnityAction;var n=no.GetValue(null) as UnityAction;
            if(y==null||n==null||!object.ReferenceEquals(y.Target,menu)||!object.ReferenceEquals(n.Target,menu)||y.Method.Name!="OnSelectInitYes"||n.Method.Name!="OnSelectIniteNo")return null;
            return dialogs[0];
        }
        private static Button DialogButton(global::Studio.CheckScene dialog,bool yes)
        {
            var node=Field(dialog,yes?"buttonYes":"buttonNo") as VoiceNode;
            var button=node==null?null:Field(node,"m_Button") as Button;
            if(button==null)throw new UiCommandException("unsupported_layout","Native confirmation button missing");
            return button;
        }
        private object InitState()
        {
            var loaded=SceneLoaded("StudioCheck");
            global::Studio.CheckScene dialog=null;
            if(loaded)
            {
                dialog=InitDialog(_initMenu);
            }
            if(!loaded&&_initToken!=null&&(_initDialogId!=0||Time.realtimeSinceStartup>_initDeadline))ClearInit();
            if(dialog!=null&&_initDialogId==0)_initDialogId=dialog.GetInstanceID();
            bool ready=dialog!=null&&dialog.GetInstanceID()==_initDialogId;
            var ids=CurrentIds();
            var candidates=loaded&&InitFixtureEnabled()?Resources.FindObjectsOfTypeAll<global::Studio.CheckScene>().Where(x=>x!=null).ToArray():new global::Studio.CheckScene[0];
            const BindingFlags flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
            var yf=typeof(global::Studio.CheckScene).GetField("unityActionYes",flags);var nf=typeof(global::Studio.CheckScene).GetField("unityActionNo",flags);
            var y=yf==null?null:yf.GetValue(null) as UnityAction;var n=nf==null?null:nf.GetValue(null) as UnityAction;
            var diagnostic=loaded&&InitFixtureEnabled()&&!ready?new{candidates=candidates.Select(x=>new{active=x.gameObject.activeInHierarchy,scene=x.gameObject.scene.name,valid=x.gameObject.scene.IsValid(),id=x.GetInstanceID()}).ToArray(),
                storedMenuAlive=_initMenu!=null,yesMethod=y==null?null:y.Method.Name,noMethod=n==null?null:n.Method.Name,
                yesDeclaringType=y==null||y.Method.DeclaringType==null?null:y.Method.DeclaringType.FullName,
                noDeclaringType=n==null||n.Method.DeclaringType==null?null:n.Method.DeclaringType.FullName,
                yesTargetType=y==null||y.Target==null?null:y.Target.GetType().FullName,
                noTargetType=n==null||n.Target==null?null:n.Target.GetType().FullName,
                yesTargetMatches=y!=null&&object.ReferenceEquals(y.Target,_initMenu),noTargetMatches=n!=null&&object.ReferenceEquals(n.Target,_initMenu)}:null;
            return new{visible=loaded,exact=ready,token=ready?_initToken:null,objectCount=ids.Length,diagnostic,
                yesEnabled=ready&&DialogButton(dialog,true).IsInteractable(),
                noEnabled=ready&&DialogButton(dialog,false).IsInteractable(),
                selectionMatches=ready&&SameObjects(ids),timeScale=Time.timeScale};
        }
        private void ClearInit(){_initToken=null;_initIds=null;_initObjects=null;_initMenu=null;_initDialogId=0;_initDeadline=0;}
        private object OpenInit(UiCommand cmd)
        {
            InitState();
            if(SceneLoaded("StudioExit")||SceneLoaded("StudioCheck")||SceneLoaded("StudioSceneLoad")||SceneLoaded("StudioNotification")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress||_initToken!=null)
                throw new UiCommandException("control_disabled","Native modal already active or pending");
            var menu=SystemMenu();
            _initIds=CurrentIds();_initObjects=_initIds.Select(id=>StudioInstance().dicObjectCtrl[id]).ToArray();_initToken=System.Guid.NewGuid().ToString("N");_initMenu=menu;_initDeadline=Time.realtimeSinceStartup+15f;
            try{CallSystem(menu,"OnClickInit");}
            catch{ClearInit();throw;}
            return new{pending=true,objectCount=_initIds.Length};
        }
        private object ResolveInit(UiCommand cmd)
        {
            if(_initToken==null||cmd.itemKey!=_initToken||!cmd.value.HasValue)
                throw new UiCommandException("confirmation_required","Use current initState token and an explicit boolean");
            var dialog=InitDialog(_initMenu);
            if(dialog==null||_initDialogId==0||dialog.GetInstanceID()!=_initDialogId)throw new UiCommandException("selection_mismatch","Expected exact native initialize confirmation");
            var ids=CurrentIds();
            if(cmd.value.Value&&(!SameObjects(ids)||!SameIds(cmd.objectIds,ids)))
                throw new UiCommandException("selection_mismatch","Confirm with the complete unchanged scene object ID set");
            var button=DialogButton(dialog,cmd.value.Value);
            if(!button.gameObject.activeInHierarchy||!button.IsInteractable())throw new UiCommandException("control_disabled","Native confirmation button disabled");
            button.onClick.Invoke();
            ClearInit();
            return new{pending=true,confirmed=cmd.value.Value};
        }

        public object Describe()
        {
            try{StudioInstance();Entries(Root());return new{id=Id,available=true,actions=new[]{"menu","setTab","selection","select","clearSelection","readNode","readTransform","readStockIdentity","setExpanded","setVisible","renameFolder","setParent","initState","openInit","resolveInit"}.Concat(ToolbarActions()).ToArray()};}
            catch(UiCommandException e){return new{id=Id,available=false,code=e.Code};}
        }
        private static string[] ToolbarActions()
        {
#if KK
            return new[]{"toolbarState","invokeToolbar","setToolbarVisible"};
#else
            return new string[0];
#endif
        }
        public object Execute(UiCommand cmd)
        {
            var s=StudioInstance();var tree=s.m_TreeNodeCtrl;
#if KK
            if(cmd.action=="toolbarState")return ToolbarState();
            if(cmd.action=="invokeToolbar")return InvokeToolbar(cmd);
            if(cmd.action=="setToolbarVisible")return SetToolbarVisible(cmd);
#endif
            if(cmd.action=="initState")return InitState();
            if(cmd.action=="openInit")return OpenInit(cmd);
            if(cmd.action=="resolveInit")return ResolveInit(cmd);
            if(cmd.action=="menu")return Menu(Root());
            if(cmd.action=="setTab")
            {
                var r=Root();var a=Entries(r);int target=-1;
                if(cmd.option!="none")
                {
                    if(!Tabs.Contains(cmd.option))throw new UiCommandException("invalid_value","Unknown root tab");
                    target=Array.IndexOf(a,Field(r,cmd.option));
                }
                if(target!=r.select)
                {
                    var m=r.GetType().GetMethod("OnClick",I,null,new[]{typeof(int)},null);
                    if(m==null)throw new UiCommandException("unsupported_layout","Native root tab handler missing");
                    int click=target==-1?r.select:target;
                    if(click<0||click>=a.Length)throw new UiCommandException("unsupported_layout","Native tab index changed");
                    m.Invoke(r,new object[]{click});
                }
                if(r.select!=target)throw new UiCommandException("unexpected_readback","Native tab selection mismatch");
                return Menu(r);
            }
            if(cmd.action=="selection")return Selection();
            if(cmd.action=="select"||cmd.action=="clearSelection")
            {
                var ids=cmd.objectIds;
                if(cmd.objectId.HasValue||ids==null||ids.Length<1||ids.Length>32||ids.Distinct().Count()!=ids.Length)
                    throw new UiCommandException("invalid_value","Expected 1..32 unique live object IDs");
                var objects=ids.Select(id=>Find(id)).ToArray();
                if(tree.selectNodes.Any(node=>node==null||node.imageSelect==null))
                    throw new UiCommandException("selection_not_ready","Native tree not ready");
                if(cmd.action=="select")
                {
                    if(objects.Any(o=>o.guideObject==null))throw new UiCommandException("unsupported_object","Native guide unavailable");
                    tree.SelectSingle(objects[0].treeNodeObject,false);
                    foreach(var o in objects.Skip(1))tree.AddSelectNode(o.treeNodeObject,true);
                    var actual=tree.selectObjectCtrl;
                    if(actual.Length!=objects.Length||objects.Any(o=>!actual.Contains(o)))
                        throw new UiCommandException("unexpected_readback","Native selected objects mismatch");
                }
                else
                {
                    var actual=tree.selectObjectCtrl;
                    if(actual.Length!=objects.Length||objects.Any(o=>!actual.Contains(o)))
                        throw new UiCommandException("selection_mismatch","Exact current selection required to clear");
                    foreach(var o in objects)tree.DeselectNode(o.treeNodeObject);
                    if(tree.selectNodes.Length!=0)throw new UiCommandException("unexpected_readback","Native tree still selected");
                }
                return Selection();
            }
            var obj=Find(cmd.objectId);var n=obj.treeNodeObject;
            if(cmd.action=="readNode")return Node(obj);
            if(cmd.action=="readStockIdentity")
            {
                var item=obj as OCIItem;
                if(!ReviewedVisibilityItem(item)||item.itemInfo.group==0||item.treeNodeObject.parent!=null||item.treeNodeObject.childCount!=0)
                    throw new UiCommandException("unsupported_object","Expected exact reviewed ordinary stock root item");
#if KK
                int group=item.itemInfo.group,category=item.itemInfo.category,id=item.itemInfo.no;
                var info=global::Studio.Info.Instance.dicItemLoadInfo[group][category][id];
                return new{objectId=item.objectInfo.dicKey,group,category,catalogId=id,manifest=info.manifest,bundlePath=info.bundlePath,fileName=info.fileName};
#else
                throw new UiCommandException("unsupported_object","Reviewed ordinary stock identities are KK only");
#endif
            }
            if(cmd.action=="readTransform")
            {
                var target=obj.guideObject==null?null:obj.guideObject.transformTarget;
                if(target==null)throw new UiCommandException("unsupported_object","Native guide transform unavailable");
                var a=obj.objectInfo.changeAmount;
                return new{objectId=obj.objectInfo.dicKey,root=n.parent==null,
                    modelPosition=new[]{a.pos.x,a.pos.y,a.pos.z},modelRotation=new[]{a.rot.x,a.rot.y,a.rot.z},modelScale=new[]{a.scale.x,a.scale.y,a.scale.z},
                    localPosition=new[]{target.localPosition.x,target.localPosition.y,target.localPosition.z},
                    localEulerAngles=new[]{target.localEulerAngles.x,target.localEulerAngles.y,target.localEulerAngles.z},
                    localScale=new[]{target.localScale.x,target.localScale.y,target.localScale.z}};
            }
            if(cmd.action=="setParent")
            {
                // Initial hierarchy scope: ordinary stock leaf cube and a plain root folder.
                var item=obj as OCIItem;
                if(item==null||item.itemInfo.group!=0||item.itemInfo.category!=0||item.itemInfo.no!=1||n.childCount!=0||!n.enableChangeParent)
                    throw new UiCommandException("unsupported_object","Stock leaf cube required");
                var current=n.parent;
                ObjectCtrlInfo old=null;
                if(current!=null&&(!s.dicInfo.TryGetValue(current,out old)||!(old is OCIFolder)))
                    throw new UiCommandException("unsupported_object","Current parent is not an ordinary folder");
                int? currentId=old==null?(int?)null:old.objectInfo.dicKey;
                if((currentId.HasValue?currentId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture):"root")!=cmd.itemKey)
                    throw new UiCommandException("selection_mismatch","Use exact current parent ID string or root as itemKey");
                var parent=cmd.parentId.HasValue?Find(cmd.parentId) as OCIFolder:null;
                if(cmd.parentId.HasValue&&(parent==null||parent.treeNodeObject.parent!=null||!parent.treeNodeObject.enableAddChild||
                    parent.objectItem==null||parent.objectItem.GetComponent<BoxCollider>()!=null))
                    throw new UiCommandException("unsupported_object","Ordinary root folder required");
                if(old!=null&&((OCIFolder)old).objectItem.GetComponent<BoxCollider>()!=null)
                    throw new UiCommandException("unsupported_object","Mask hierarchy cannot be changed here");
                var target=parent==null?null:parent.treeNodeObject;
                if(current!=target)tree.SetParent(n,target);
                if(n.parent!=target)throw new UiCommandException("unexpected_readback","Native parent mismatch");
                s.m_WorkspaceCtrl.UpdateUI();
            }
            else if(cmd.action=="setExpanded")
            {
                if(!(obj is OCIFolder)||n.childCount==0||!cmd.value.HasValue)
                    throw new UiCommandException("control_disabled","Nonempty folder and boolean required");
                n.SetTreeState(cmd.value.Value?TreeNodeObject.TreeState.Open:TreeNodeObject.TreeState.Close);
            }
            else if(cmd.action=="setVisible")
            {
                var item=obj as OCIItem;
                if(!ReviewedVisibilityItem(item)||n.childCount!=0||n.parent!=null||!cmd.value.HasValue)
                    throw new UiCommandException("unsupported_object","Visibility requires an independent reviewed stock item leaf");
                n.SetVisible(cmd.value.Value);
            }
            else if(cmd.action=="renameFolder")
            {
                var folder=obj as OCIFolder;
                if(folder==null||folder.objectItem==null||folder.objectItem.GetComponent<BoxCollider>()!=null)
                    throw new UiCommandException("unsupported_object","Ordinary folder required");
                if(string.IsNullOrEmpty(cmd.name)||cmd.name!=cmd.name.Trim()||cmd.name.Length>80||cmd.name.Any(char.IsControl))
                    throw new UiCommandException("invalid_value","Nonempty folder name up to 80 characters required");
                folder.name=cmd.name;
            }
            else throw new UiCommandException("unknown_action","Unknown workspace action");
            return Node(obj);
        }
    }
}
