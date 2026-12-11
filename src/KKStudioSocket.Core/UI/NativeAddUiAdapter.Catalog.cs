using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        // Model-only count inventory: never open a group, instantiate an asset, or emit item names.
        private static object ItemInventory(UiCommand cmd)
        {
            var groups=global::Studio.Info.Instance.dicItemLoadInfo;
            if(groups==null)throw new UiCommandException("plugin_not_ready","Native item catalog not ready");
            if(cmd.parentId.HasValue)
            {
                int g=cmd.parentId.Value;
                if(!groups.ContainsKey(g)||groups[g]==null)
                    throw new UiCommandException("target_not_found","Native item group not found");
                var categories=groups[g];
                return new{scope="native_model",group=g,total=categories.Count,itemCount=categories.Sum(c=>c.Value.Count),
                    items=categories.OrderBy(c=>c.Key).Skip(cmd.offset).Take(cmd.limit).Select(c=>new{id=c.Key,itemCount=c.Value.Count}).ToArray()};
            }
            return new{scope="native_model",total=groups.Count,categoryCount=groups.Sum(g=>g.Value.Count),
                itemCount=groups.Sum(g=>g.Value.Sum(c=>c.Value.Count)),items=groups.OrderBy(g=>g.Key).Skip(cmd.offset).Take(cmd.limit)
                    .Select(g=>new{id=g.Key,categoryCount=g.Value.Count,itemCount=g.Value.Sum(c=>c.Value.Count)}).ToArray()};
        }
        private static object Catalog(UiCommand cmd)
        {
            if(cmd.action=="groups")
            {
                var c=Active<global::Studio.ItemGroupList>();
                return Page(KeyedRows(c),Current(c),cmd);
            }
            if(cmd.action=="categories")
            {
                var c=Active<global::Studio.ItemCategoryList>();
                var g=(int)Field(c,"group");
                return new{group=g,page=Page(KeyedRows(c),Current(c),cmd)};
            }
            if(cmd.action=="items")
            {
                var c=Active<global::Studio.ItemList>();
                if(cmd.option=="binding")return ItemBindingState(c,cmd);
                var g=(int)Field(c,"group");var cat=(int)Field(c,"category");
                if(cmd.option=="provenance")
                {
                    var rows=DynamicRows(c,false).Where(x=>string.IsNullOrEmpty(cmd.search)||
                        (x.name??"").IndexOf(cmd.search,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
                    var catalog=global::Studio.Info.Instance.dicItemLoadInfo[g][cat];
                    return new{group=g,category=cat,total=rows.Length,items=rows.Skip(cmd.offset).Take(cmd.limit).Select(x=>{
                        if(!catalog.ContainsKey(x.id)||catalog[x.id]==null)
                            throw new UiCommandException("unexpected_readback","Native item catalog identity changed");
                        var info=catalog[x.id];
                        return new{id=x.id,name=x.name,enabled=Enabled(x.button),manifest=info.manifest,
                            bundlePath=info.bundlePath,fileName=info.fileName};
                    }).ToArray()};
                }
                return new{group=g,category=cat,page=Page(DynamicRows(c,false),-1,cmd)};
            }
            if(cmd.action=="lights")
                return Page(DynamicRows(Active<global::Studio.LightList>(),true),-1,cmd);
            var m=Active<global::Studio.MapList>();
            if(cmd.option=="provenance")return MapProvenance(m,cmd);
            return Page(KeyedRows(m),Current(m),cmd);
        }
        private static object SelectCatalog(UiCommand cmd)
        {
            if(cmd.action=="selectGroup")
            {
                var c=Active<global::Studio.ItemGroupList>();
                var r=Exact(KeyedRows(c),cmd);
                if(cmd.number!=Current(c))throw new UiCommandException("selection_mismatch","Use current group ID");
                if(Current(c)!=r.id)r.button.onClick.Invoke();
                if(Current(c)!=r.id||r.image==null||r.image.color!=Color.green)
                    throw new UiCommandException("unexpected_readback","Native group selection mismatch");
                var cat=Active<global::Studio.ItemCategoryList>();
                if((int)Field(cat,"group")!=r.id)throw new UiCommandException("unexpected_readback","Native category group mismatch");
                return new{group=r.id,category=Current(cat),page=Page(KeyedRows(cat),Current(cat),cmd)};
            }
            else
            {
                var c=Active<global::Studio.ItemCategoryList>();int g=(int)Field(c,"group");
                if(cmd.parentId!=g||cmd.number!=Current(c))throw new UiCommandException("selection_mismatch","Use exact group and current category ID");
                var r=Exact(KeyedRows(c),cmd);
                if(Current(c)!=r.id)r.button.onClick.Invoke();
                if(Current(c)!=r.id||r.image==null||r.image.color!=Color.green)
                    throw new UiCommandException("unexpected_readback","Native category selection mismatch");
                var item=Active<global::Studio.ItemList>();
                if((int)Field(item,"group")!=g||(int)Field(item,"category")!=r.id)
                    throw new UiCommandException("unexpected_readback","Native item group/category mismatch");
                return new{group=g,category=r.id,page=Page(DynamicRows(item,false),-1,cmd)};
            }
        }
        private static object ObjectState(global::Studio.ObjectCtrlInfo o)
        {
            var item=o as global::Studio.OCIItem;var light=o as global::Studio.OCILight;
            var tr=o.guideObject==null?null:o.guideObject.transformTarget;
            return new{objectId=o.objectInfo.dicKey,type=o.GetType().Name,name=o.treeNodeObject.textName,
                group=item==null?(int?)null:item.itemInfo.group,category=item==null?(int?)null:item.itemInfo.category,
                catalogId=item!=null?(int?)item.itemInfo.no:light!=null?(int?)light.lightInfo.no:null,
                itemActive=item==null?(bool?)null:item.objectItem.activeInHierarchy,
                rendererCount=item==null?(int?)null:item.objectItem.GetComponentsInChildren<Renderer>(true).Length,
                lightCount=light==null?(int?)null:light.objectLight.GetComponentsInChildren<Light>(true).Length,
                position=tr==null?null:new[]{tr.position.x,tr.position.y,tr.position.z},
                modelPosition=new[]{o.objectInfo.changeAmount.pos.x,o.objectInfo.changeAmount.pos.y,o.objectInfo.changeAmount.pos.z},
                selected=Studio().treeNodeCtrl.selectNodes.Contains(o.treeNodeObject)};
        }
        private static object AddCatalog(UiCommand cmd)
        {
            var before=ConfirmCreate(cmd);
            if(cmd.action=="addItem")
            {
                var c=Active<global::Studio.ItemList>();
                var g=(int)Field(c,"group");var cat=(int)Field(c,"category");
                if(cmd.parentId!=g||cmd.number!=cat)throw new UiCommandException("selection_mismatch","Use exact current item group and category");
                var r=Exact(DynamicRows(c,false),cmd);
                if(!global::Studio.Info.Instance.dicItemLoadInfo.ContainsKey(g)||!global::Studio.Info.Instance.dicItemLoadInfo[g].ContainsKey(cat)||
                    !global::Studio.Info.Instance.dicItemLoadInfo[g][cat].ContainsKey(r.id))throw new UiCommandException("selection_mismatch","Native item catalog changed");
                r.button.onClick.Invoke();
                var o=Added(before) as global::Studio.OCIItem;
                if(o==null||o.itemInfo.group!=g||o.itemInfo.category!=cat||o.itemInfo.no!=r.id)
                    throw new UiCommandException("unexpected_readback","Native item creation identity mismatch");
                return ObjectState(o);
            }
            else
            {
                var c=Active<global::Studio.LightList>();var r=Exact(DynamicRows(c,true),cmd);
                if(!global::Studio.Info.Instance.dicLightLoadInfo.ContainsKey(r.id))throw new UiCommandException("selection_mismatch","Native light catalog changed");
                r.button.onClick.Invoke();
                var o=Added(before) as global::Studio.OCILight;
                if(o==null||o.lightInfo.no!=r.id)throw new UiCommandException("unexpected_readback","Native light creation identity mismatch");
                return ObjectState(o);
            }
        }
        private static object MapState()
        {
            var m=global::Studio.Map.Instance;var root=m.mapRoot;
            var mob=Field(m,"mobRenderers") as Renderer[];
            return new{map=Studio().sceneInfo.map,loadedId=m.no,loading=m.isLoading,root=root!=null,
                active=root!=null&&root.activeInHierarchy,rendererCount=root==null?0:root.GetComponentsInChildren<Renderer>(true).Length,
                mobRendererCount=mob==null?0:mob.Count(x=>x!=null)};
        }
        private static object SetMap(UiCommand cmd)
        {
            ConfirmCreate(cmd);
            var c=Active<global::Studio.MapList>();var r=Exact(KeyedRows(c),cmd);
            if(cmd.number!=Studio().sceneInfo.map||global::Studio.Map.Instance.no!=Studio().sceneInfo.map)
                throw new UiCommandException("selection_mismatch","Use exact current map ID after load completes");
            if(r.id!=-1&&!global::Studio.Info.Instance.dicMapLoadInfo.ContainsKey(r.id))
                throw new UiCommandException("selection_mismatch","Native map catalog changed");
            if(Current(c)!=r.id||Studio().sceneInfo.map!=r.id)r.button.onClick.Invoke();
            if(Current(c)!=r.id)throw new UiCommandException("unexpected_readback","Native map row selection mismatch");
            // Map loading may continue after the native click; poll mapState.
            return MapState();
        }
#endif
    }
}
