using System;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter : IUiAdapter
    {
        public string Id {get{return "nativeAdd";}}
#if KK
        private static object Field(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var f=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
                if(f!=null)return f.GetValue(o);
            }
            throw new UiCommandException("unsupported_layout","Missing native Add field "+name);
        }
        private static global::Studio.Studio Studio(){return global::Studio.Studio.Instance;}
        private static bool Loaded(string scene){return SceneManager.GetSceneByName(scene).isLoaded;}
        private static bool Busy(){return Loaded("StudioCheck")||Loaded("StudioExit")||Loaded("StudioNotification")||Loaded("StudioSceneLoad")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress||Studio().colorPalette.visible||global::Studio.Map.Instance.isLoading;}
        private static bool Enabled(Selectable b){return b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable();}
        private static void Demand(bool ok){if(!ok)throw new UiCommandException("control_disabled","Native Add control unavailable");}
        private static T Active<T>() where T:Component
        {
            var a=Resources.FindObjectsOfTypeAll<T>().Where(x=>x!=null&&x.gameObject.activeInHierarchy).ToArray();
            if(a.Length!=1)throw new UiCommandException("window_closed","Open exact native "+typeof(T).Name+" panel");
            return a[0];
        }
        private static int Current(object c){return (int)Field(c,"select");}
        private static Array Panels(global::Studio.AddButtonCtrl c){return (Array)Field(c,"commonInfo");}
        private static GameObject PanelObj(object x){return (GameObject)Field(x,"obj");}
        private static Button PanelButton(object x){return (Button)Field(x,"button");}
        private static string PanelKind(GameObject o)
        {
            if(o==null)return "unknown";
            if(o.GetComponentInChildren<global::Studio.ItemGroupList>(true)!=null)return "item";
            if(o.GetComponentInChildren<global::Studio.MapList>(true)!=null||o.name=="03_Map")return "map";
            if(o.GetComponentInChildren<global::Studio.LightList>(true)!=null)return "light";
            var chars=o.GetComponentsInChildren<global::Studio.CharaList>(true);
            if(chars.Length==1)return "character:"+Field(chars[0],"sex");
            return o.name;
        }
        private static bool ExactPanelBinding(Button b,global::Studio.AddButtonCtrl c,int row)
        {
            if(b==null)return false;
            var e=b.onClick;var calls=(IList)Field(Field(e,"m_PersistentCalls"),"m_Calls");int n=0;
            for(int i=0;i<e.GetPersistentEventCount();i++)
            {
                if(e.GetPersistentTarget(i)!=c||e.GetPersistentMethodName(i)!="OnClick")continue;
                var call=calls[i];var mode=Field(call,"m_Mode");var arg=Field(call,"m_Arguments");
                if(mode.ToString()=="Int"&&(int)Field(arg,"m_IntArgument")==row)n++;
            }
            return n==1;
        }
        private static object PanelState(global::Studio.AddButtonCtrl c)
        {
            var a=Panels(c);
            return new{selected=Current(c),panels=a.Cast<object>().Select((x,row)=>{
                var o=PanelObj(x);var b=PanelButton(x);
                return new{row,id=PanelKind(o),name=o==null?null:o.name,active=o!=null&&o.activeSelf,visible=o!=null&&o.activeInHierarchy,
                    enabled=Enabled(b),bindingVerified=ExactPanelBinding(b,c,row)};
            }).ToArray()};
        }
        private static object SetPanel(UiCommand cmd)
        {
            var c=Active<global::Studio.AddButtonCtrl>();var a=Panels(c);int current=Current(c);
            if(cmd.row!=current)throw new UiCommandException("selection_mismatch","Use current Add panel row");
            if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value< -1||cmd.number.Value>=a.Length)
                throw new UiCommandException("invalid_value","Use discovered Add panel row, or -1 to close");
            int target=(int)cmd.number.Value;
            if(target==current)return PanelState(c);
            int click=target<0?current:target;
            var x=a.GetValue(click);var b=PanelButton(x);
            if(!ExactPanelBinding(b,c,click))throw new UiCommandException("unsupported_layout","Native Add button binding mismatch");
            Demand(Enabled(b));b.onClick.Invoke();
            if(Current(c)!=target||(target>=0&&!PanelObj(a.GetValue(target)).activeSelf)||
                (current>=0&&current!=target&&PanelObj(a.GetValue(current)).activeSelf))
                throw new UiCommandException("unexpected_readback","Native Add panel state mismatch");
            return PanelState(c);
        }

        private sealed class CatalogRow
        {
            public int id;
            public string name;
            public Button button;
            public Image image;
        }
        private static int? BoundId(Button b,object owner,string closure,string key,global::Studio.StudioNode node=null)
        {
            if(b==null)return null;
            var list=(IList)Field(Field(b.onClick,"m_Calls"),"m_RuntimeCalls");
            var ids=new List<int>();
            foreach(var inv in list)
            {
                if(inv==null||inv.GetType().FullName!="UnityEngine.Events.InvokableCall")continue;
                var cb=Field(inv,"Delegate") as Delegate;
                if(cb==null)continue;
                foreach(var d in cb.GetInvocationList())
                {
                    if(d.Target!=null&&d.Method.Name=="<>m__0"&&d.Target.GetType().FullName==owner.GetType().FullName+"+"+closure&&
                        object.ReferenceEquals(Field(d.Target,"$this"),owner))ids.Add((int)Field(d.Target,key));
                    else if(node!=null&&owner is global::Studio.ItemList&&KkusItemBinding(d,owner,node))
                        ids.Add((int)Field(d.Target,"no"));
                }
            }
            return ids.Count==1?(int?)ids[0]:null;
        }
        // KKUS 1.15.0.1 caches ItemList rows and wraps the native OnSelect callback.
        private static bool KkusItemBinding(Delegate d,object owner,global::Studio.StudioNode node)
        {
            const string prefix="HSUS.Features.OptimizeNEO+ItemList_InitList_Patches";
            if(d.Target==null||d.Method.Name!="<Prefix>b__0"||
                d.Target.GetType().FullName!=prefix+"+<>c__DisplayClass4_1")return false;
            var assembly=d.Target.GetType().Assembly;
            if(assembly.GetName().Name!="KKUS"||assembly.GetName().Version.ToString()!="1.15.0.1")return false;
            var outer=Field(d.Target,"CS$<>8__locals1");
            if(outer==null||outer.GetType().FullName!=prefix+"+<>c__DisplayClass4_0"||
                !object.ReferenceEquals(Field(outer,"__instance"),owner))return false;
            var t=assembly.GetType(prefix,false);
            var f=t==null?null:t.GetField("_dataByInstance",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
            var instances=f==null?null:f.GetValue(null) as IDictionary;
            if(instances==null||!instances.Contains(owner))return false;
            var groups=Field(instances[owner],"objects") as IDictionary;
            ulong groupKey=((ulong)(int)Field(owner,"group")<<32)|(ulong)(uint)(int)Field(owner,"category");
            if(groups==null||!groups.Contains(groupKey))return false;
            var nodes=groups[groupKey] as IList;
            return nodes!=null&&nodes.Contains(node);
        }
        private static global::Studio.ListNode ListNodeFor(Image image)
        {
            for(var t=image.transform;t!=null;t=t.parent)
            {
                var n=t.GetComponent<global::Studio.ListNode>();
                if(n!=null)return n;
            }
            throw new UiCommandException("unsupported_layout","Native catalog row missing ListNode");
        }
        private static CatalogRow[] KeyedRows(object c)
        {
            var map=(IDictionary)Field(c,"dicNode");var rows=new List<CatalogRow>();
            foreach(DictionaryEntry e in map)
            {
                var image=e.Value as Image;var node=image==null?e.Value as global::Studio.ListNode:ListNodeFor(image);
                if(node==null)throw new UiCommandException("unsupported_layout","Native keyed catalog row mismatch");
                var b=(Button)Field(node,"button");int id=(int)e.Key;
                var mapList=c is global::Studio.MapList;
                if(BoundId(b,c,mapList?"<AddNode>c__AnonStorey0":"<InitList>c__AnonStorey0",mapList?"key":"no")!=id)
                    throw new UiCommandException("unsupported_layout","Native catalog callback ID mismatch");
                rows.Add(new CatalogRow{id=id,name=node.text,button=b,image=image??node.image});
            }
            return rows.OrderBy(x=>x.id).ToArray();
        }
        private static CatalogRow[] DynamicRows(Component c,bool light)
        {
            var root=(Transform)Field(c,"transformRoot");var rows=new List<CatalogRow>();
            if(light)
            {
                foreach(var node in root.GetComponentsInChildren<global::Studio.ListNode>(true).Where(n=>n.gameObject.activeInHierarchy))
                {
                    var b=(Button)Field(node,"button");var id=BoundId(b,c,"<AddNode>c__AnonStorey0","key");
                    if(!id.HasValue)continue;
                    rows.Add(new CatalogRow{id=id.Value,name=node.text,button=b,image=node.image});
                }
            }
            else
            {
                foreach(var node in root.GetComponentsInChildren<global::Studio.StudioNode>(true).Where(n=>n.gameObject.activeInHierarchy))
                {
                    var b=node.buttonUI;var id=BoundId(b,c,"<InitList>c__AnonStorey0","no",node);
                    if(!id.HasValue)continue;
                    rows.Add(new CatalogRow{id=id.Value,name=node.text,button=b,image=node.imageButton});
                }
            }
            if(rows.Select(x=>x.id).Distinct().Count()!=rows.Count)throw new UiCommandException("unsupported_layout","Duplicate live catalog callback IDs");
            return rows.OrderBy(x=>x.id).ToArray();
        }
        private static object Row(CatalogRow r,int current)
        {
            return new{id=r.id,name=r.name,selected=r.id==current,enabled=Enabled(r.button),green=r.image!=null&&r.image.color==Color.green};
        }
        private static object Page(CatalogRow[] rows,int selected,UiCommand cmd)
        {
            var a=rows.Where(x=>string.IsNullOrEmpty(cmd.search)||(x.name??"").IndexOf(cmd.search,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            return new{selected,total=a.Length,items=a.Skip(cmd.offset).Take(cmd.limit).Select(x=>Row(x,selected)).ToArray()};
        }
        private static CatalogRow Exact(CatalogRow[] a,UiCommand cmd)
        {
            var r=a.SingleOrDefault(x=>cmd.row==x.id);
            if(r==null||cmd.name!=r.name)throw new UiCommandException("selection_mismatch","Use exact live catalog ID and name");
            Demand(Enabled(r.button));return r;
        }
        private static int[] SceneIds(){return Studio().dicObjectCtrl.Keys.OrderBy(x=>x).ToArray();}
        private static int[] ConfirmCreate(UiCommand cmd)
        {
            var before=SceneIds();
            if(cmd.value!=true||cmd.objectIds==null||!before.SequenceEqual(cmd.objectIds.OrderBy(x=>x)))
                throw new UiCommandException("selection_mismatch","Explicit confirmation and exact current scene object IDs required");
            return before;
        }
        private static global::Studio.ObjectCtrlInfo Added(int[] before)
        {
            var a=Studio().dicObjectCtrl.Where(x=>!before.Contains(x.Key)).Select(x=>x.Value).ToArray();
            if(a.Length!=1)throw new UiCommandException("unexpected_readback","Expected exactly one new native scene object");
            return a[0];
        }

#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=Studio()!=null,actions=new[]{"panels","setPanel","groups","selectGroup","categories","selectCategory","items","itemInventory","addItem","lights","addLight","maps","mapState","setMap","mapPanelState","setMapPanel","setMapOption","setMapTransform","setMapSunLight","setMapDrag","directButtons","directBindingInventory","addDirect","viewportCameraState","catalogGeometry","mediaCatalog","mediaState","setMedia","characterCatalog","characterState","selectCharacter","previewCharacter","sortCharacter","refreshCharacter","loadCharacter","changeCharacter","changeCharacters","characterObjectState"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            if(Studio()==null)throw new UiCommandException("plugin_not_ready","Studio not ready");
            if(cmd.action=="panels")return PanelState(Active<global::Studio.AddButtonCtrl>());
            if(cmd.action=="groups"||cmd.action=="categories"||cmd.action=="items"||cmd.action=="lights"||cmd.action=="maps")return Catalog(cmd);
            if(cmd.action=="itemInventory")return ItemInventory(cmd);
            if(cmd.action=="mapState")return MapState();
            if(cmd.action=="mapPanelState")return MapPanelState(ReadMapPanel());
            if(cmd.action=="directButtons")return DirectButtons();
            if(cmd.action=="viewportCameraState")return ViewportCameraState();
            if(cmd.action=="catalogGeometry")return CatalogGeometry(cmd.option);
            if(cmd.action=="directBindingInventory")return DirectBindingInventory();
            if(cmd.action=="characterObjectState")return CharacterObjectState(FindCharacter(cmd.objectId));
            if(cmd.action=="ordinaryAccessoryFixtureCatalog")return OrdinaryAccessoryFixtureCatalog(cmd);
            if(cmd.action=="characterCatalog")return CharacterCatalog(cmd);
            if(cmd.action=="characterState")return CharacterState(CharacterList(cmd));
            if(cmd.action=="mediaCatalog")return MediaCatalog(cmd);
            if(cmd.action=="mediaState")return MediaState(MediaList(cmd.option),cmd.option);
            Demand(!Busy());
            switch(cmd.action)
            {
                case "setPanel":return SetPanel(cmd);
                case "selectGroup":case "selectCategory":return SelectCatalog(cmd);
                case "addItem":case "addLight":return AddCatalog(cmd);
                case "setMap":return SetMap(cmd);
                case "setMapPanel":return SetMapPanel(cmd);
                case "setMapOption":return SetMapOption(cmd);
                case "setMapTransform":return SetMapTransform(cmd);
                case "setMapSunLight":return SetMapSunLight(cmd);
                case "setMapDrag":return SetMapDrag(cmd);
                case "addDirect":return AddDirect(cmd);
                case "setMedia":return SetMedia(cmd);
                case "selectCharacter":return SelectCharacter(cmd);
                case "previewCharacter":return PreviewCharacter(cmd);
                case "sortCharacter":return SortCharacter(cmd);
                case "refreshCharacter":return RefreshCharacter(cmd);
                case "loadCharacter":return InvokeCharacter(cmd,false);
                case "changeCharacter":return InvokeCharacter(cmd,true);
                case "changeCharacters":return InvokeCharacter(cmd,true,true);
                case "generateCardFixture":return GenerateCardFixture(cmd);
            }
            throw new UiCommandException("unknown_action","Unknown native Add action");
#else
            throw new UiCommandException("unsupported_game","Native Add adapter is verified for KK only");
#endif
        }
    }
}
