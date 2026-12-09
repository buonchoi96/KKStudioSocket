using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Studio;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Native root tabs and bounded tree selection. No simulated keyboard/mouse input.
    internal sealed class NativeWorkspaceUiAdapter : IUiAdapter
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
        public object Describe()
        {
            try{StudioInstance();Entries(Root());return new{id=Id,available=true,actions=new[]{"menu","setTab","selection","select","clearSelection","readNode","setExpanded","setVisible","renameFolder","setParent"}};}
            catch(UiCommandException e){return new{id=Id,available=false,code=e.Code};}
        }
        public object Execute(UiCommand cmd)
        {
            var s=StudioInstance();var tree=s.m_TreeNodeCtrl;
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
                if(item==null||item.itemInfo.group!=0||item.itemInfo.category!=0||item.itemInfo.no!=1||n.childCount!=0||n.parent!=null||!cmd.value.HasValue)
                    throw new UiCommandException("unsupported_object","Visibility fixture currently requires independent stock cube leaf");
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
