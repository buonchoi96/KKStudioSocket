using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // QuickAccessBox 3.4.1 uses the real filtered virtual list, not a second search index.
    internal sealed class QuickAccessBoxUiAdapter : IUiAdapter
    {
        private const string Guid = "KK_QuickAccessBox";
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly string[] Actions = { "state", "open", "close", "toolbarState", "setToolbarOpen", "addMenuState", "setAddMenuOpen", "windowGeometry", "windowPersistenceState", "moveWindow", "search", "filter", "results",
            "focusSearch", "scrollState", "scroll", "selectVisible", "selectFirstVisible", "renderedRowState", "navigateRow", "openContext", "closeContext", "printItemInfo", "setFavorite", "setHidden", "modGroupingState", "setModGrouping", "searchCategory", "searchMod", "spawn", "spawnChild", "spawnSibling" };
        public string Id { get { return "quickAccessBox"; } }

        private static BaseUnityPlugin Manager()
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "QuickAccessBox is not loaded");
            var m = info.Instance;
            if (m.GetType().FullName != "KK_QuickAccessBox.QuickAccessBox" || info.Metadata.Version.ToString() != "3.4.1")
                throw new UiCommandException("unsupported_version", "Expected QuickAccessBox 3.4.1");
            if (!m.enabled) throw new UiCommandException("plugin_disabled", "QuickAccessBox is disabled");
            if (Get(m, "Interface") == null || Get(m, "ItemList") == null)
                throw new UiCommandException("plugin_not_ready", "QuickAccessBox is loading");
            return m;
        }
        public object Describe()
        {
            try
            {
                var m = Manager();
                Property(m, "ShowBox");
                var ui = Get(m, "Interface");
                Property(ui, "SearchString"); Property(ui, "ListFilteringType");
                Results(ui);
                return new { id = Id, guid = Guid, available = true, actions = Actions };
            }
            catch (UiCommandException e) { return new { id = Id, guid = Guid, available = false, code = e.Code }; }
        }
        public object Execute(UiCommand cmd)
        {
            var m = Manager();
            var ui = Get(m, "Interface");
            switch (cmd.action)
            {
                case "state": return State(m, ui);
                case "toolbarState": return ToolbarState(m,ui);
                case "setToolbarOpen": return SetToolbarOpen(m,ui,cmd);
                case "addMenuState": return AddMenuState(m,ui);
                case "setAddMenuOpen": return SetAddMenuOpen(m,ui,cmd);
                case "open": Set(m, "ShowBox", true); return State(m, ui);
                case "close":
                    Call(Field(ui, "_contextMenu"), "SetMenuVisibility", new[] { typeof(bool) }, new object[] { false });
                    Set(m, "ShowBox", false); return State(m, ui);
            }
            if (!(bool)Get(m, "ShowBox")) throw new UiCommandException("window_closed", "Open QuickAccessBox first");
            switch (cmd.action)
            {
                case "windowGeometry": return WindowGeometry(ui);
                case "windowPersistenceState": return WindowPersistenceState(m,ui);
                case "moveWindow": return MoveWindow(ui,cmd);
                case "search":
                    if (cmd.search == null || cmd.search.Length > 128)
                        throw new UiCommandException("invalid_search", "search must be a string of at most 128 characters");
                    Set(ui, "SearchString", cmd.search);
                    return State(m, ui);
                case "filter":
                    if (cmd.filter != "Filtered" && cmd.filter != "Favorites" && cmd.filter != "Hidden" && cmd.filter != "All")
                        throw new UiCommandException("invalid_filter", "Use Filtered, Favorites, Hidden or All");
                    Set(ui, "ListFilteringType", Enum.Parse(Property(ui, "ListFilteringType").PropertyType, cmd.filter));
                    return State(m, ui);
                case "results":
                    var items = Results(ui);
                    var page = items.Cast<object>().Skip(cmd.offset).Take(cmd.limit).Select(result => DescribeItem(m, result)).ToArray();
                    int? next = cmd.offset < items.Count && page.Length < items.Count - cmd.offset ? (int?)(cmd.offset + page.Length) : null;
                    return new { total = items.Count, offset = cmd.offset, nextOffset = next, items = page };
                case "focusSearch": Call(ui, "SelectSearchBox"); return State(m, ui);
                case "scrollState": return ScrollState(ui);
                case "scroll":
                    if (!cmd.number.HasValue || double.IsNaN(cmd.number.Value) || double.IsInfinity(cmd.number.Value) || cmd.number.Value < 0 || cmd.number.Value > 1)
                        throw new UiCommandException("invalid_value", "Expected normalized scroll position 0..1");
                    var scroll = ScrollRect(ui);
                    scroll.StopMovement();
                    scroll.verticalNormalizedPosition = (float)cmd.number.Value;
                    return ScrollState(ui);
                case "renderedRowState": return RenderedRowState(ui,cmd);
                case "navigateRow": return NavigateRow(m,ui,cmd);
                case "selectVisible":
                    var selectedItem = FindResult(ui, cmd);
                    var virtualList = Field(ui, "_simpleVirtualList");
                    if ((bool)Field(virtualList, "_dirty")) throw new UiCommandException("list_not_ready", "Wait for native layout");
                    var rendered = Rendered(ui).SingleOrDefault(e => ReferenceEquals(Get(e, "CurrentItem"), selectedItem));
                    if (rendered == null) throw new UiCommandException("item_not_rendered", "Scroll the item into the native rendered range");
                    var button = rendered.GetComponent<Button>();
                    if (button == null || !button.interactable) throw new UiCommandException("control_disabled", "Native row button unavailable");
                    button.Select();
                    if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != rendered.gameObject)
                        throw new UiCommandException("unexpected_readback", "Native row selection failed");
                    return State(m, ui);
                case "selectFirstVisible":
                    if (Results(ui).Count == 0) throw new UiCommandException("control_disabled", "No results");
                    if ((bool)Field(Field(ui, "_simpleVirtualList"), "_dirty"))
                        throw new UiCommandException("list_not_ready", "Wait for the native list to render");
                    Call(ui, "SelectFirstItem");
                    return State(m, ui);
                case "openContext":
                    var item = FindResult(ui, cmd);
                    Call(Field(ui, "_contextMenu"), "ShowMenu", new[] { item.GetType() }, new[] { item });
                    return State(m, ui);
                case "closeContext":
                    Call(Field(ui, "_contextMenu"), "SetMenuVisibility", new[] { typeof(bool) }, new object[] { false });
                    return State(m, ui);
                case "printItemInfo": return PrintItemInfo(m,ui,cmd);
                case "modGroupingState": return ModGroupingState(m,ui,cmd);
                case "setModGrouping": return SetModGrouping(m,ui,cmd);
                case "setFavorite": case "setHidden":
                    return Grouping(m, ui, cmd);
                case "searchCategory": case "searchMod":
                    var searchItem = FindResult(ui, cmd);
                    string term = cmd.action == "searchCategory" ? (string)Get(searchItem, "GroupName") + "/" + (string)Get(searchItem, "CategoryName") : (string)Get(searchItem, "GUID");
                    if (string.IsNullOrEmpty(term)) throw new UiCommandException("control_disabled", "No mod identifier for this item");
                    Set(ui, "SearchString", term.Replace(' ', '_'));
                    Call(Field(ui, "_contextMenu"), "SetMenuVisibility", new[] { typeof(bool) }, new object[] { false });
                    return State(m, ui);
                case "spawn": case "spawnChild": case "spawnSibling": return Spawn(m, ui, cmd);
                default: throw new UiCommandException("unknown_action", "Unsupported QuickAccessBox action");
            }
        }

        private static object Toolbar(object m,object ui)
        {
            var control=Field(ui,"_toolbarIcon");
            if(control==null||control.GetType().FullName!="KKAPI.Studio.UI.Toolbars.SimpleToolbarToggle"||
                control.GetType().Assembly.GetName().Version!=new Version(1,48,1,0)||
                !ReferenceEquals(Get(control,"Owner"),m)||(string)Get(control,"ButtonID")!="Open Window"||
                (bool)Get(control,"IsDisposed"))
                throw new UiCommandException("unsupported_layout","Expected exact QuickAccessBox toolbar toggle");
            return control;
        }
        private static object ToolbarState(object m,object ui)
        {
            var control=Toolbar(m,ui);
            var button=Get(control,"ButtonObject") as Button;
            var canvas=Field(ui,"_canvasRoot") as GameObject;
            if(button==null||button.image==null||canvas==null)
                throw new UiCommandException("plugin_not_ready","Native toolbar or canvas unavailable");
            bool toggled=(bool)Get(Get(control,"Toggled"),"Value");
            var color=button.image.color;
            return new { buttonId=(string)Get(control,"ButtonID"), toggled,
                open=(bool)Get(ui,"Visible"), canvasActive=canvas.activeSelf,
                visible=button.IsActive(), interactable=button.IsInteractable(),
                iconColor=new[]{color.r,color.g,color.b,color.a},
                iconMatches=color==(toggled?Color.green:Color.white) };
        }
        private static object SetToolbarOpen(object m,object ui,UiCommand cmd)
        {
            if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean value");
            var control=Toolbar(m,ui);
            var button=Get(control,"ButtonObject") as Button;
            var canvas=Field(ui,"_canvasRoot") as GameObject;
            if(button==null||button.image==null||canvas==null)
                throw new UiCommandException("plugin_not_ready","Native toolbar or canvas unavailable");
            if(!button.IsActive()||!button.IsInteractable())
                throw new UiCommandException("control_disabled","Native toolbar button unavailable");
            bool before=(bool)Get(Get(control,"Toggled"),"Value");
            if(before!=(bool)Get(ui,"Visible")||before!=canvas.activeSelf)
                throw new UiCommandException("unexpected_readback","Native toolbar and window disagree");
            if(before!=cmd.value.Value)
            {
                // KKAPI's actual left-click subject drives its toggle and the plugin's Visible callback.
                // Button.onClick is not the native click path for this control.
                Call(Get(control,"OnClicked"),"OnNext",new[]{typeof(PointerEventData.InputButton)},
                    new object[]{PointerEventData.InputButton.Left});
            }
            if((bool)Get(Get(control,"Toggled"),"Value")!=cmd.value.Value||
                (bool)Get(ui,"Visible")!=cmd.value.Value||canvas.activeSelf!=cmd.value.Value||
                button.image.color!=(cmd.value.Value?Color.green:Color.white))
                throw new UiCommandException("unexpected_readback","Native toolbar toggle did not retain requested state");
            return ToolbarState(m,ui);
        }
        private static Button AddMenuButton(object ui)
        {
            var go=Field(ui,"_searchMenuButton") as GameObject;
            if(go==null||go.name!="QuickSearchBoxBtn"||go.transform.parent==null||
                go.transform.parent.name!="Content")
                throw new UiCommandException("unsupported_layout","Native Add menu Search button unavailable");
            var button=go.GetComponent<Button>();
            if(button==null)throw new UiCommandException("unsupported_layout","Missing native Add menu Button");
            return button;
        }
        private static object AddMenuState(object m,object ui)
        {
            var button=AddMenuButton(ui);
            return new { buttonId=button.gameObject.name, visible=button.IsActive(),
                interactable=button.IsInteractable(), open=(bool)Get(ui,"Visible"),
                toggled=(bool)Get(Get(Toolbar(m,ui),"Toggled"),"Value") };
        }
        private static object SetAddMenuOpen(object m,object ui,UiCommand cmd)
        {
            if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean value");
            var button=AddMenuButton(ui);
            if(!button.IsActive()||!button.IsInteractable())
                throw new UiCommandException("control_disabled","Open the native Add menu first");
            if((bool)Get(ui,"Visible")!=cmd.value.Value)button.onClick.Invoke();
            if((bool)Get(ui,"Visible")!=cmd.value.Value||
                (bool)Get(Get(Toolbar(m,ui),"Toggled"),"Value")!=cmd.value.Value)
                throw new UiCommandException("unexpected_readback","Native Add menu Search state mismatch");
            return AddMenuState(m,ui);
        }
        private static RectTransform WindowRoot(object ui)
        {
            var rt=Field(ui,"_windowRootRt") as RectTransform;
            var canvasRoot=Field(ui,"_canvasRoot") as GameObject;
            if(rt==null||canvasRoot==null||rt.name!="MainWindow"||rt.parent!=canvasRoot.transform)
                throw new UiCommandException("unsupported_layout","Native QuickAccessBox window unavailable");
            var canvas=rt.GetComponentInParent<Canvas>();
            if(canvas==null||canvas.renderMode!=RenderMode.ScreenSpaceOverlay)
                throw new UiCommandException("unsupported_layout","Expected native overlay canvas");
            return rt;
        }
        private static float[] WindowBounds(RectTransform rt)
        {
            var corners=new Vector3[4];
            rt.GetWorldCorners(corners);
            return new[]{corners.Min(v=>v.x),corners.Min(v=>v.y),corners.Max(v=>v.x),corners.Max(v=>v.y)};
        }
        private static object WindowGeometry(object ui)
        {
            var rt=WindowRoot(ui);
            var p=rt.position;var size=rt.sizeDelta;var scale=rt.localScale;
            return new { pivot=new[]{p.x,p.y}, sizeDelta=new[]{size.x,size.y},
                scale=new[]{scale.x,scale.y}, bounds=WindowBounds(rt),
                screen=new[]{Screen.width,Screen.height} };
        }
        private static object WindowPersistenceState(object m,object ui)
        {
            if(m.GetType().Module.ModuleVersionId!=new System.Guid("07b6d7a5-c6c9-4e8a-9065-81f362a5e9b3"))
                throw new UiCommandException("unsupported_version","Expected reviewed QuickAccessBox persistence ABI");
            var property=m.GetType().GetProperty("WindowPosition",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            var entry=property==null?null:property.GetValue(null,null) as BepInEx.Configuration.ConfigEntry<Vector2>;
            if(entry==null||entry.Definition.Section!="General"||entry.Definition.Key!="Initial window position")
                throw new UiCommandException("unsupported_layout","Native position ConfigEntry unavailable");
            var rt=WindowRoot(ui);
            var offset=rt.offsetMin;var saved=entry.Value;
            return new {offsetMin=new[]{offset.x,offset.y},savedOffset=new[]{saved.x,saved.y},
                sizeDelta=new[]{rt.sizeDelta.x,rt.sizeDelta.y},
                pivot=new[]{rt.position.x,rt.position.y},bounds=WindowBounds(rt),
                screen=new[]{Screen.width,Screen.height}};
        }
        private static object MoveWindow(object ui,UiCommand cmd)
        {
            if(cmd.vector==null||cmd.vector.Length!=2||cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)))
                throw new UiCommandException("invalid_value","Expected finite two-element screen pivot");
            var rt=WindowRoot(ui);
            var drags=rt.GetComponents<MonoBehaviour>().Where(c=>c!=null&&c.GetType().FullName=="KK_QuickAccessBox.UI.MovableWindow").Take(2).ToArray();
            if(drags.Length!=1||!ReferenceEquals(Field(drags[0],"toDrag"),rt)||
                (bool)Field(drags[0],"_pointerDownCalled")||(bool)Field(drags[0],"preventCameraControl"))
                throw new UiCommandException("control_disabled","Native movable window unavailable or drag in progress");
            var before=rt.position;var size=rt.sizeDelta;
            var bounds=WindowBounds(rt);
            float dx=cmd.vector[0]-before.x,dy=cmd.vector[1]-before.y;
            if(bounds[0]+dx<0||bounds[1]+dy<0||bounds[2]+dx>Screen.width||bounds[3]+dy>Screen.height)
                throw new UiCommandException("invalid_value","Requested window would be outside screen bounds");
            // Native MovableWindow.OnDrag writes the same transform position.
            // Do not invoke the mouse-dependent handler or synthesize pointer events.
            rt.position=new Vector3(cmd.vector[0],cmd.vector[1],before.z);
            if(Mathf.Abs(rt.position.x-cmd.vector[0])>.05f||Mathf.Abs(rt.position.y-cmd.vector[1])>.05f||
                rt.sizeDelta!=size)
            {
                rt.position=before;
                throw new UiCommandException("unexpected_readback","Native window geometry mismatch");
            }
            return WindowGeometry(ui);
        }
        private static IList Results(object ui)
        {
            var items = Field(Field(ui, "_simpleVirtualList"), "_items") as IList;
            if (items == null) throw new UiCommandException("unsupported_layout", "Missing native results list");
            return items;
        }
        private static ScrollRect ScrollRect(object ui)
        {
            var scroll = Field(Field(ui, "_simpleVirtualList"), "ScrollRect") as ScrollRect;
            if (scroll == null || scroll.content == null) throw new UiCommandException("unsupported_layout", "Native ScrollRect unavailable");
            return scroll;
        }
        private static System.Collections.Generic.IEnumerable<Component> Rendered(object ui)
        {
            var cached = Field(Field(ui, "_simpleVirtualList"), "_cachedEntries") as IEnumerable;
            if (cached == null) throw new UiCommandException("unsupported_layout", "Native cache unavailable");
            return cached.Cast<object>().OfType<Component>().Where(e => e != null && e.gameObject.activeInHierarchy && Get(e, "CurrentItem") != null);
        }
        private static object ScrollState(object ui)
        {
            var list = Field(ui, "_simpleVirtualList");
            var scroll = ScrollRect(ui);
            var items = Results(ui);
            bool dirty = (bool)Field(list, "_dirty");
            int first = (int)Field(list, "_lastItemsAboveViewRect");
            var rendered = Rendered(ui).Select(e => Key(Get(e, "CurrentItem"))).ToArray();
            return new { position = scroll.verticalNormalizedPosition, total = items.Count, dirty, firstRow = first, renderedCount = rendered.Length,
                firstItemKey = rendered.FirstOrDefault(), lastItemKey = rendered.LastOrDefault() };
        }
        private static Component ExactRenderedRow(object ui,UiCommand cmd)
        {
            var item=FindResult(ui,cmd);
            if((bool)Field(Field(ui,"_simpleVirtualList"),"_dirty"))
                throw new UiCommandException("list_not_ready","Wait for native list to render");
            var entries=Rendered(ui).Where(e=>ReferenceEquals(Get(e,"CurrentItem"),item)).Take(2).ToArray();
            if(entries.Length!=1)
                throw new UiCommandException("item_not_rendered","Expected one exact rendered native row");
            return entries[0];
        }
        private static object RenderedRowState(object ui,UiCommand cmd)
        {
            var entry=ExactRenderedRow(ui,cmd);
            var item=Get(entry,"CurrentItem");
            var icon=Field(entry,"Icon") as Image;
            var background=Field(entry,"Background") as Image;
            var label=Field(entry,"TextItem") as Text;
            var group=Field(entry,"TextGroup") as Text;
            var category=Field(entry,"TextCategory") as Text;
            var button=entry.GetComponent<Button>();
            if(icon==null||background==null||label==null||group==null||category==null||button==null)
                throw new UiCommandException("unsupported_layout","Native rendered row components unavailable");
            var sprite=icon.sprite;
            var color=background.color;
            return new { itemKey=Key(item), name=label.text, group=group.text, category=category.text,
                selected=EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject==entry.gameObject,
                interactable=button.IsActive()&&button.IsInteractable(),
                backgroundColor=new[]{color.r,color.g,color.b,color.a},
                thumbnailPresent=sprite!=null, thumbnailVisible=icon.IsActive()&&icon.enabled&&sprite!=null,
                thumbnailSize=sprite==null?null:new[]{sprite.rect.width,sprite.rect.height},
                iconRectSize=new[]{icon.rectTransform.rect.width,icon.rectTransform.rect.height} };
        }
        private static object NavigateRow(object m,object ui,UiCommand cmd)
        {
            if(cmd.option!="up"&&cmd.option!="down")
                throw new UiCommandException("invalid_value","Use option up or down");
            var entry=ExactRenderedRow(ui,cmd);
            var events=EventSystem.current;
            if(events==null||events.currentSelectedGameObject!=entry.gameObject)
                throw new UiCommandException("selection_mismatch","Expected exact currently selected rendered row");
            var button=entry.GetComponent<Button>();
            if(button==null||!button.IsActive()||!button.IsInteractable())
                throw new UiCommandException("control_disabled","Native row button unavailable");
            // Unity Selectable's actual directional-navigation resolver, followed
            // by native selection. Never synthesize keyboard/pointer input.
            var next=cmd.option=="up"?button.FindSelectableOnUp():button.FindSelectableOnDown();
            if(next==null||!next.IsActive()||!next.IsInteractable())
                throw new UiCommandException("control_disabled","No enabled native navigation target");
            var rows=Rendered(ui).ToArray();
            int index=Array.IndexOf(rows,entry), target=index+(cmd.option=="up"?-1:1);
            if(index<0||target<0||target>=rows.Length||rows[target].gameObject!=next.gameObject)
                throw new UiCommandException("control_disabled","Native navigation leaves rendered row scope");
            var expected=Key(Get(rows[target],"CurrentItem"));
            next.Select();
            if(events.currentSelectedGameObject!=next.gameObject)
                throw new UiCommandException("unexpected_readback","Native directional selection failed");
            return new { selectedItemKey=expected, direction=cmd.option, row=target };
        }
        private static string Key(object item) { return (string)Get(item, "NewCacheId"); }
        private static object FindResult(object ui, UiCommand cmd)
        {
            if (string.IsNullOrEmpty(cmd.itemKey) || cmd.itemKey.Length > 1024)
                throw new UiCommandException("invalid_item", "Specify itemKey from current results");
            var matches = Results(ui).Cast<object>().Where(item => Key(item) == cmd.itemKey).Take(2).ToList();
            if (matches.Count != 1) throw new UiCommandException("item_not_visible", "Expected one exact current result");
            return matches[0];
        }
        private static bool InGroup(object group, object item)
        {
            return (bool)Call(group, "Check", new[] { typeof(string), typeof(string) },
                new object[] { Get(item, "GUID"), Key(item) });
        }
        private static object DescribeItem(object m, object item)
        {
            return new { itemKey = Key(item), name = (string)Get(item, "ItemName"),
                group = (string)Get(item, "GroupName"), category = (string)Get(item, "CategoryName"),
                groupNo = (int)Get(item, "GroupNo"), categoryNo = (int)Get(item, "CategoryNo"), slot = (int)Get(item, "LocalSlot"),
                modGuid = (string)Get(item, "GUID"), stock = string.IsNullOrEmpty((string)Get(item, "GUID")), sfx = (bool)Get(item, "IsSFX"),
                favorite = InGroup(Get(m, "Favorited"), item), hidden = InGroup(Get(m, "Blacklisted"), item) };
        }
        private static object State(object m, object ui)
        {
            bool open = (bool)Get(m, "ShowBox");
            string selected = null;
            var events = EventSystem.current;
            var cached = Field(Field(ui, "_simpleVirtualList"), "_cachedEntries") as IEnumerable;
            if (open && events != null && cached != null)
            {
                var selectedObject = events.currentSelectedGameObject;
                foreach (var entry in cached)
                {
                    var component = entry as Component;
                    if (component != null && component.gameObject == selectedObject)
                    {
                        var item = Get(entry, "CurrentItem");
                        if (item != null) selected = Key(item);
                        break;
                    }
                }
            }
            var context = Field(ui, "_contextMenu");
            var root = Field(context, "_menuRoot") as RectTransform;
            var canvas = root == null ? null : root.GetComponent<CanvasGroup>();
            if (canvas == null) throw new UiCommandException("unsupported_layout", "Missing native context menu canvas");
            bool contextOpen = open && canvas.blocksRaycasts;
            var current = contextOpen ? Field(context, "_currentItem") : null;
            return new { open, search = (string)Get(ui, "SearchString"), filter = Get(ui, "ListFilteringType").ToString(),
                total = Results(ui).Count, searchFocused = open && (bool)Call(ui, "IsSearchBoxSelected"),
                selectedItemKey = selected, contextOpen, contextItemKey = current == null ? null : Key(current) };
        }
        private static object PrintItemInfo(object m,object ui,UiCommand cmd)
        {
            var item=FindResult(ui,cmd);
            var context=Field(ui,"_contextMenu");
            var root=Field(context,"_menuRoot") as RectTransform;
            var canvas=root==null?null:root.GetComponent<CanvasGroup>();
            if(canvas==null)throw new UiCommandException("unsupported_layout","Missing native context menu canvas");
            if(!canvas.blocksRaycasts||!root.gameObject.activeInHierarchy)
                throw new UiCommandException("window_closed","Open the native item context menu first");
            if(!ReferenceEquals(item,Field(context,"_currentItem")))
                throw new UiCommandException("selection_mismatch","Expected exact current native context item");
            var buttons=root.GetComponentsInChildren<Button>(false).Where(b=>
            {
                var label=b.GetComponentInChildren<Text>();
                return label!=null&&label.text=="Print item info"&&b.interactable&&b.gameObject.activeInHierarchy;
            }).Take(2).ToArray();
            if(buttons.Length!=1)throw new UiCommandException("unsupported_layout","Expected one visible native Print item info button");
            var description=Call(item,"ToDescriptionString") as string;
            if(string.IsNullOrEmpty(description)||description.Length>4096)
                throw new UiCommandException("unsupported_layout","Native item description outside supported bounds");
            var loggerField=m.GetType().GetField("Logger",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.DeclaredOnly);
            var logger=loggerField==null?null:loggerField.GetValue(null) as ManualLogSource;
            if(logger==null)throw new UiCommandException("unsupported_layout","Native QuickAccessBox logger unavailable");
            bool observed=false;
            EventHandler<LogEventArgs> listener=(sender,args)=>
            {
                if(ReferenceEquals(args.Source,logger)&&args.Level==LogLevel.Message&&
                    string.Equals(args.Data as string,description,StringComparison.Ordinal))
                    observed=true;
            };
            // The temporary listener observes only the exact synchronous native button event.
            // Never collect other log messages or emit a replacement log entry.
            logger.LogEvent+=listener;
            try{buttons[0].onClick.Invoke();}
            finally{logger.LogEvent-=listener;}
            if(!observed)throw new UiCommandException("unexpected_readback","Native item info message was not emitted");
            return new { itemKey=Key(item),description,logged=true };
        }

        private sealed class ModMembership
        {
            internal string Guid, Category, Token;
            internal object Group;
            internal string[] Catalog, Members;
            internal bool HasEntry;
            internal object Describe()
            {
                return new { modGuid=Guid, category=Category, token=Token,
                    catalogKeys=Catalog, memberKeys=Members, hasEntry=HasEntry,
                    staleCount=Members.Except(Catalog,StringComparer.Ordinal).Count() };
            }
        }
        private static string MembershipToken(ModMembership state)
        {
            // Length framing and ordinal sorting avoid ambiguous concatenation.
            var data=new StringBuilder();
            Action<string> append=v=>data.Append(v.Length).Append(':').Append(v);
            append(state.Guid);append(state.Category);append(state.HasEntry?"1":"0");
            append(state.Catalog.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach(var key in state.Catalog)append(key);
            append(state.Members.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach(var key in state.Members)append(key);
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(data.ToString()))).Replace("-","");
        }
        private static ModMembership ReadModMembership(object m,object ui,UiCommand cmd)
        {
            if(cmd.category!="favorite"&&cmd.category!="hidden")
                throw new UiCommandException("invalid_value","Use category favorite or hidden");
            if(string.IsNullOrEmpty(cmd.guid)||cmd.guid.Length>256)
                throw new UiCommandException("invalid_value","Expected exact nonempty mod GUID");
            var item=FindResult(ui,cmd);
            if(!string.Equals((string)Get(item,"GUID"),cmd.guid,StringComparison.Ordinal))
                throw new UiCommandException("selection_mismatch","Expected exact current result mod GUID");
            var list=Get(m,"ItemList") as IEnumerable;
            if(list==null)throw new UiCommandException("plugin_not_ready","Native item catalog unavailable");
            var catalog=list.Cast<object>().Where(x=>string.Equals((string)Get(x,"GUID"),cmd.guid,StringComparison.Ordinal))
                .Take(201).Select(Key).OrderBy(k=>k,StringComparer.Ordinal).ToArray();
            if(catalog.Length==0||catalog.Length>200)
                throw new UiCommandException("unsupported_group_size","Expected 1..200 native catalog entries for the exact mod");
            if(catalog.Any(k=>string.IsNullOrEmpty(k)||k.Length>1024)||
                catalog.Distinct(StringComparer.Ordinal).Count()!=catalog.Length||!catalog.Contains(Key(item)))
                throw new UiCommandException("unsupported_layout","Native mod catalog identity is ambiguous");
            var group=Get(m,cmd.category=="favorite"?"Favorited":"Blacklisted");
            if(group==null||group.GetType().FullName!="KK_QuickAccessBox.ItemGrouping")
                throw new UiCommandException("unsupported_layout","Native grouping unavailable");
            var dict=Field(group,"_items") as IDictionary;
            if(dict==null)throw new UiCommandException("unsupported_layout","Native grouping dictionary unavailable");
            bool hasEntry=dict.Contains(cmd.guid);
            var set=hasEntry?dict[cmd.guid] as IEnumerable:null;
            if(hasEntry&&set==null)throw new UiCommandException("unsupported_layout","Native grouping membership unavailable");
            var members=hasEntry?set.Cast<string>().Take(201).OrderBy(k=>k,StringComparer.Ordinal).ToArray():new string[0];
            if(members.Length>200||members.Any(k=>string.IsNullOrEmpty(k)||k.Length>1024))
                throw new UiCommandException("unsupported_group_size","Native stored membership exceeds safe bounds");
            if(catalog.Any(k=>(bool)Call(group,"Check",new[]{typeof(string),typeof(string)},new object[]{cmd.guid,k})!=members.Contains(k,StringComparer.Ordinal)))
                throw new UiCommandException("unexpected_readback","Native grouping Check disagrees with stored membership");
            var state=new ModMembership{Guid=cmd.guid,Category=cmd.category,Group=group,Catalog=catalog,Members=members,HasEntry=hasEntry};
            state.Token=MembershipToken(state);
            return state;
        }
        private static object ModGroupingState(object m,object ui,UiCommand cmd)
        {
            return ReadModMembership(m,ui,cmd).Describe();
        }
        private static object SetModGrouping(object m,object ui,UiCommand cmd)
        {
            if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean value");
            var state=ReadModMembership(m,ui,cmd);
            if(!string.Equals(cmd.option,state.Token,StringComparison.Ordinal))
                throw new UiCommandException("selection_mismatch","Read current modGroupingState and supply its exact token as option");
            // Native AddMod retains stale keys; RemoveMod removes the entire exact GUID key.
            var expected=cmd.value.Value?state.Members.Union(state.Catalog,StringComparer.Ordinal).OrderBy(k=>k,StringComparer.Ordinal).ToArray():new string[0];
            if(expected.Length>200)throw new UiCommandException("unsupported_group_size","Resulting membership would exceed 200 entries");
            if(!expected.SequenceEqual(state.Members)||state.HasEntry!=cmd.value.Value)
                Call(state.Group,cmd.value.Value?"AddMod":"RemoveMod",new[]{typeof(string)},new object[]{state.Guid});
            // The selected row can disappear when the native filter refreshes. Verify the
            // actual dictionary directly instead of resolving the old result again.
            var dict=Field(state.Group,"_items") as IDictionary;
            bool hasEntry=dict.Contains(state.Guid);
            var actual=hasEntry?((IEnumerable)dict[state.Guid]).Cast<string>().OrderBy(k=>k,StringComparer.Ordinal).ToArray():new string[0];
            if(hasEntry!=cmd.value.Value||!actual.SequenceEqual(expected)||
                state.Catalog.Any(k=>(bool)Call(state.Group,"Check",new[]{typeof(string),typeof(string)},new object[]{state.Guid,k})!=cmd.value.Value))
                throw new UiCommandException("unexpected_readback","Native mod-wide grouping mismatch");
            state.Members=actual;state.HasEntry=hasEntry;state.Token=MembershipToken(state);
            Call(Field(ui,"_contextMenu"),"SetMenuVisibility",new[]{typeof(bool)},new object[]{false});
            return state.Describe();
        }

        private static object Grouping(object m, object ui, UiCommand cmd)
        {
            if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean value");
            var item = FindResult(ui, cmd);
            var group = Get(m, cmd.action == "setFavorite" ? "Favorited" : "Blacklisted");
            if (InGroup(group, item) != cmd.value.Value)
                Call(group, cmd.value.Value ? "AddItem" : "RemoveItem", new[] { item.GetType() }, new[] { item });
            if (InGroup(group, item) != cmd.value.Value)
                throw new UiCommandException("unexpected_readback", "Native grouping did not retain requested state");
            Call(Field(ui, "_contextMenu"), "SetMenuVisibility", new[] { typeof(bool) }, new object[] { false });
            return DescribeItem(m, item);
        }
        private static object Spawn(object m, object ui, UiCommand cmd)
        {
            var item = FindResult(ui, cmd);
            if (!string.IsNullOrEmpty((string)Get(item, "GUID")) || (bool)Get(item, "IsSFX"))
                throw new UiCommandException("unsupported_item", "Only ordinary stock item spawning is currently supported");
            var studio = Studio.Studio.Instance;
            var parented = cmd.action != "spawn";
            var sibling = cmd.action == "spawnSibling";
            Studio.TreeNodeObject expectedParent = null;
            if (parented)
            {
                if (!cmd.objectId.HasValue) throw new UiCommandException("invalid_object", "Specify selected objectId");
                var selected = studio.m_TreeNodeCtrl.selectNodes;
                var expected = studio.dicInfo.Values.FirstOrDefault(o => o.objectInfo.dicKey == cmd.objectId.Value);
                if (expected == null || selected.Length != 1 || selected[0] == null || selected[0] != expected.treeNodeObject)
                    throw new UiCommandException("selection_mismatch", "Expected one selected object matching objectId");
                expectedParent = sibling ? expected.treeNodeObject.parent : expected.treeNodeObject;
                if (expectedParent != null && !expectedParent.enableAddChild)
                    throw new UiCommandException("control_disabled", "Selected parent does not allow children");
            }
            var before = new System.Collections.Generic.HashSet<int>(studio.dicInfo.Values.Select(o => o.objectInfo.dicKey));
            Call(m, "CreateItem", new[] { item.GetType(), typeof(bool), typeof(bool) }, new object[] { item, parented, sibling });
            var created = studio.dicInfo.Values.Where(o => !before.Contains(o.objectInfo.dicKey)).ToList();
            if (created.Count != 1 || !(created[0] is Studio.OCIItem))
                throw new UiCommandException("unexpected_readback", "Native spawn did not create exactly one item");
            var node = created[0].treeNodeObject;
            if (node.parent != expectedParent)
                throw new UiCommandException("unexpected_readback", "Spawned item's native parent does not match requested mode");
            var parent = expectedParent == null ? null : studio.dicInfo.Values.FirstOrDefault(o => o.treeNodeObject == expectedParent);
            return new { objectId = created[0].objectInfo.dicKey, itemKey = Key(item), name = node.textName,
                parentId = parent == null ? (int?)null : parent.objectInfo.dicKey };
        }

        private static PropertyInfo Property(object target, string name)
        {
            var p = target.GetType().GetProperty(name, Flags);
            if (p == null) throw new UiCommandException("unsupported_layout", "Missing native property: " + name);
            return p;
        }
        private static object Get(object target, string name) { return Property(target, name).GetValue(target, null); }
        private static void Set(object target, string name, object value)
        {
            var setter = Property(target, name).GetSetMethod(true);
            if (setter == null) throw new UiCommandException("unsupported_layout", "Missing native setter: " + name);
            setter.Invoke(target, new[] { value });
        }
        private static object Field(object target, string name)
        {
            var f = target.GetType().GetField(name, Flags);
            if (f == null) throw new UiCommandException("unsupported_layout", "Missing native field: " + name);
            return f.GetValue(target);
        }
        private static object Call(object target, string name, Type[] types = null, object[] args = null)
        {
            var method = target.GetType().GetMethod(name, Flags, null, types ?? Type.EmptyTypes, null);
            if (method == null) throw new UiCommandException("unsupported_layout", "Missing native method: " + name);
            return method.Invoke(target, args ?? new object[0]);
        }
    }
}
