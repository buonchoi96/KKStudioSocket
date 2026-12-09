using System;
using System.Collections;
using System.Linq;
using System.Reflection;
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
        private static readonly string[] Actions = { "state", "open", "close", "search", "filter", "results",
            "focusSearch", "scrollState", "scroll", "selectVisible", "selectFirstVisible", "openContext", "closeContext", "printItemInfo", "setFavorite", "setHidden", "searchCategory", "searchMod", "spawn", "spawnChild", "spawnSibling" };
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
                case "open": Set(m, "ShowBox", true); return State(m, ui);
                case "close":
                    Call(Field(ui, "_contextMenu"), "SetMenuVisibility", new[] { typeof(bool) }, new object[] { false });
                    Set(m, "ShowBox", false); return State(m, ui);
            }
            if (!(bool)Get(m, "ShowBox")) throw new UiCommandException("window_closed", "Open QuickAccessBox first");
            switch (cmd.action)
            {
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
