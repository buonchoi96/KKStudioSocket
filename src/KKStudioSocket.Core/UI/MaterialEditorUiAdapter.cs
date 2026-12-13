using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // MaterialEditor 4.1: use the actual virtual-list rows and their native callbacks.
    internal sealed class MaterialEditorUiAdapter : IUiAdapter
    {
        private const string Guid = "com.deathweasel.bepinex.materialeditor.studio";
        private const BindingFlags I = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags S = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly string[] Actions = { "state", "open", "close", "search", "showLists", "scrollState", "scroll", "focusSearch", "persistSearchState", "setPersistSearch", "windowGeometry", "moveWindow",
            "renderers", "materials", "selectRenderer", "selectMaterial", "filterRenderers", "filterMaterials",
            "rows", "readProperty", "setProperty", "resetProperty", "shaderOptions", "readShader", "setShader", "resetShader", "readTexture", "importTexturePng", "resetTexture", "copyEdits", "pasteEdits", "clipboardState", "duplicateMaterial", "removeMaterialCopy", "openRename", "renameState", "renameRenderers", "renameSelectRenderer", "renameText", "renameApply", "closeRename", "openCharacter", "characterState", "characterScopes", "selectCharacterScope", "characterRows", "characterRenderers", "characterSearch" };
        public string Id { get { return "materialEditor"; } }

        private sealed class Row
        {
            public int Index;
            public string Kind, Label, Material, Renderer, Property;
            public object Native;
        }

        private static BaseUnityPlugin Manager()
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "Material Editor Studio is not loaded");
            var m = info.Instance;
            if (m.GetType().FullName != "KK_Plugins.MaterialEditor.MEStudio" || info.Metadata.Version.ToString() != "4.1")
                throw new UiCommandException("unsupported_version", "Expected Material Editor Studio 4.1");
            if (!m.enabled) throw new UiCommandException("plugin_disabled", "Material Editor Studio is disabled");
            if ((StaticField(m, "MaterialEditorWindow") as Canvas) == null || Field(m, "VirtualList") == null)
                throw new UiCommandException("plugin_not_ready", "Material Editor UI is not initialized");
            return m;
        }

        public object Describe()
        {
            try
            {
                var m = Manager();
                NativeRows(m);
                Controller(m);
                return new { id = Id, guid = Guid, available = true, actions = Actions };
            }
            catch (UiCommandException e) { return new { id = Id, guid = Guid, available = false, code = e.Code }; }
        }

        public object Execute(UiCommand cmd)
        {
            var m = Manager();
            switch (cmd.action)
            {
                case "openCharacter": case "characterState": case "characterScopes": case "selectCharacterScope": case "characterRows": case "characterRenderers": case "characterSearch": return CharacterAction(m, cmd);
                case "state": return State(m);
                case "open":
                    var item = FindItem(cmd);
                    lastCharacterView = null;
                    var tree = Studio.Studio.Instance.m_TreeNodeCtrl;
                    if (item.treeNodeObject == null || item.treeNodeObject.imageSelect == null
                        || tree.selectNodes.Any(n => n == null || n.imageSelect == null))
                        throw new UiCommandException("selection_not_ready", "Native tree selection contains unavailable nodes");
                    if (tree.selectNodes.Length != 1 || tree.selectNodes[0] != item.treeNodeObject)
                        tree.SelectSingle(item.treeNodeObject, false);
                    Call(m, "UpdateUI");
                    RequireCurrent(m, cmd);
                    if (!Visible(m)) throw new UiCommandException("unexpected_readback", "Native editor did not open");
                    return State(m);
                case "close": lastCharacterView = null; SetVisible(m, false); return State(m);
            }
            if (!Visible(m)) throw new UiCommandException("window_closed", "Open Material Editor first");
            var current = RequireCurrent(m, cmd);
            switch (cmd.action)
            {
                case "search":
                    if (cmd.search == null || cmd.search.Length > 128)
                        throw new UiCommandException("invalid_search", "search must contain at most 128 characters");
                    Call(m, "RefreshUI", new[] { typeof(string) }, new object[] { cmd.search });
                    return State(m);
                case "focusSearch":
                    var searchInput = StaticField(m, "FilterInputField") as InputField;
                    if (searchInput == null || !searchInput.interactable || EventSystem.current == null)
                        throw new UiCommandException("control_disabled", "Native search input unavailable");
                    searchInput.Select();
                    return new { focused = EventSystem.current.currentSelectedGameObject == searchInput.gameObject };
                case "scrollState": case "scroll": return ScrollAction(m, cmd);
                case "persistSearchState": case "setPersistSearch": return PersistSearchAction(m, cmd);
                case "windowGeometry": return WindowGeometry(m);
                case "moveWindow": return MoveWindow(m, cmd.vector);
                case "showLists":
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean");
                    if ((bool)StaticField(m, "RenameListVisible")) throw new UiCommandException("control_disabled", "Close rename panel first");
                    if ((bool)StaticField(m, "ListsVisible") != cmd.value.Value)
                    {
                        var b = StaticField(m, "ViewListButton") as Button;
                        if (b == null || !b.interactable) throw new UiCommandException("control_disabled", "List button unavailable");
                        b.onClick.Invoke();
                    }
                    return State(m);
                case "renderers": case "materials":
                    return SelectionPage(m, cmd, cmd.action == "renderers");
                case "selectRenderer": case "selectMaterial":
                    return Select(m, cmd, cmd.action == "selectRenderer");
                case "filterRenderers": case "filterMaterials":
                    if (cmd.search == null || cmd.search.Length > 128)
                        throw new UiCommandException("invalid_search", "search must contain at most 128 characters");
                    var panel = Panel(m, cmd.action == "filterRenderers");
                    var input = Field(panel, "filterInputField") as InputField;
                    if (input == null || !input.interactable) throw new UiCommandException("control_disabled", "Filter input unavailable");
                    input.text = cmd.search;
                    return SelectionPage(m, cmd, cmd.action == "filterRenderers");
                case "rows":
                    var rows = Rows(m);
                    return Page(rows.Count, cmd.offset, rows.Skip(cmd.offset).Take(cmd.limit).Select(DescribeRow).ToArray());
                case "shaderOptions": return ShaderOptions(m, cmd);
                case "readShader": case "setShader": case "resetShader": return ShaderAction(m, current, cmd);
                case "readTexture": case "importTexturePng": case "resetTexture": return TextureAction(m, current, cmd);
                case "copyEdits": case "pasteEdits": case "clipboardState": return ClipboardAction(m, current, cmd);
                case "duplicateMaterial": case "removeMaterialCopy": return CopyAction(m, current, cmd);
                case "openRename": case "renameState": case "renameRenderers": case "renameSelectRenderer":
                case "renameText": case "renameApply": case "closeRename": return RenameAction(m, current, cmd);
                case "readProperty": case "setProperty": case "resetProperty":
                    return PropertyAction(m, current, cmd);
                default: throw new UiCommandException("unknown_action", "Unsupported Material Editor action");
            }
        }

        // Character scopes use native ObjectData and never the item-only SceneController path.
        private sealed class CharacterScope
        {
            public int Index, Slot;
            public string Label, Kind, Key;
            public GameObject Target; public Dropdown.OptionData Option;
        }
        private sealed class CharacterView
        {
            public Studio.OCIChar Actor;
            public Dropdown Dropdown;
            public CharacterScope Active;
            public CharacterScope[] Scopes;
            public object Data;
            public string Generation;
        }
        private static CharacterView lastCharacterView;

        private static Studio.OCIChar FindCharacter(UiCommand cmd)
        {
            if (!cmd.objectId.HasValue) throw new UiCommandException("invalid_object", "Specify live character objectId");
            var oci = Studio.Studio.Instance.dicInfo.Values.FirstOrDefault(o => o.objectInfo.dicKey == cmd.objectId.Value);
            if (oci == null) throw new UiCommandException("object_not_found", "Studio object not found");
            var actor = oci as Studio.OCIChar;
            if (actor == null || actor.charInfo == null || actor.treeNodeObject == null || actor.treeNodeObject.imageSelect == null)
                throw new UiCommandException("unsupported_object", "Expected a ready native character");
            return actor;
        }

        private static Dropdown CharacterDropdown(object m)
        {
            var dropdown = FindField(m.GetType(), "ItemTypeDropDown", S).GetValue(null) as Dropdown;
            if (dropdown == null || dropdown.options == null)
                throw new UiCommandException("unsupported_layout", "Native character scope dropdown unavailable");
            return dropdown;
        }

        private static GameObject CharacterPart(object m, Studio.OCIChar actor, string kind, int slot)
        {
            if (kind == "Character") return slot == 0 ? actor.charInfo.gameObject : null;
            if (slot < 0) return null;
            Type type;
            string method;
            if (kind == "Accessory")
            {
                type = typeof(KKAPI.KoikatuAPI).Assembly.GetType("KKAPI.Maker.AccessoriesApi");
                method = "GetAccessoryObject";
                var list = type == null ? null : type.GetMethod("GetAccessoryObjects", S, null, new[] { typeof(ChaControl) }, null);
                if (list == null) throw new UiCommandException("unsupported_layout", "Missing native accessory inventory");
                var parts = list.Invoke(null, new object[] { actor.charInfo }) as GameObject[];
                if (parts == null || slot >= parts.Length || parts[slot] == null) return null;
            }
            else if (kind == "Clothing" || kind == "Hair")
            {
                type = m.GetType().Assembly.GetType("KK_Plugins.CharacterExtensions");
                method = kind == "Clothing" ? "GetClothes" : "GetHair";
                var parts = kind == "Clothing" ? actor.charInfo.objClothes : actor.charInfo.objHair;
                if (parts == null || slot >= parts.Length || parts[slot] == null) return null;
            }
            else return null;
            var get = type == null ? null : type.GetMethod(method, S, null, new[] { typeof(ChaControl), typeof(int) }, null);
            if (get == null) throw new UiCommandException("unsupported_layout", "Missing native character part resolver: " + method);
            return get.Invoke(null, new object[] { actor.charInfo, slot }) as GameObject;
        }

        private static CharacterScope ResolveCharacterScope(object m, Studio.OCIChar actor, Dropdown dropdown, int index)
        {
            var option = dropdown.options[index];
            if (option == null || string.IsNullOrEmpty(option.text))
                throw new UiCommandException("unsupported_layout", "Native character scope label unavailable");
            var label = option.text;
            var parts = label.Split(' ');
            string kind;
            int slot;
            if (label == "Body") { kind = "Character"; slot = 0; }
            else
            {
                if (parts.Length < 2) throw new UiCommandException("unsupported_layout", "Unknown native character scope");
                string parser;
                switch (parts[0])
                {
                    case "Clothes": kind = "Clothing"; parser = "ClothesStringToIndex"; break;
                    case "Hair": kind = "Hair"; parser = "HairStringToIndex"; break;
                    case "Accessory": kind = "Accessory"; parser = "AccessoryStringToIndex"; break;
                    default: throw new UiCommandException("unsupported_layout", "Unknown native character scope");
                }
                slot = (int)Call(m, parser, new[] { typeof(string) }, new object[] { parts[1] });
            }
            var go = CharacterPart(m, actor, kind, slot);
            if (go == null || go.GetComponentInParent<ChaControl>() != actor.charInfo)
                throw new UiCommandException("object_mismatch", "Native scope is not a live part of the exact selected character");
            return new CharacterScope { Index = index, Slot = slot, Label = label, Kind = kind, Target = go, Option = option };
        }

        private static CharacterView RequireCharacterView(object m, UiCommand cmd)
        {
            if (!Visible(m)) throw new UiCommandException("window_closed", "Open Material Editor for the character first");
            var actor = FindCharacter(cmd);
            var selected = Studio.Studio.Instance.m_TreeNodeCtrl.selectNodes;
            if (selected.Length != 1 || selected[0] != actor.treeNodeObject)
                throw new UiCommandException("selection_mismatch", "Expected the exact single native character selection");
            var dropdown = CharacterDropdown(m);
            if (!dropdown.gameObject.activeInHierarchy || dropdown.options.Count == 0 || dropdown.value < 0 || dropdown.value >= dropdown.options.Count)
                throw new UiCommandException("control_disabled", "Native character scope dropdown is not active");
            var data = Field(m, "CurrentData");
            var dataType = m.GetType().Assembly.GetType("KK_Plugins.MaterialEditor.ObjectData");
            if (data == null || data.GetType() != dataType)
                throw new UiCommandException("object_mismatch", "Native current data is not character-scoped ObjectData");
            var scopes = Enumerable.Range(0, dropdown.options.Count)
                .Select(i => ResolveCharacterScope(m, actor, dropdown, i)).ToArray();
            if (scopes.Select(s => s.Label).Distinct().Count() != scopes.Length ||
                scopes.Select(s => s.Kind + ":" + s.Slot).Distinct().Count() != scopes.Length)
                throw new UiCommandException("unsupported_layout", "Native character scope identities are ambiguous");
            var active = scopes[dropdown.value];
            if ((int)Field(data, "Slot") != active.Slot || Field(data, "ObjectType").ToString() != active.Kind ||
                (GameObject)Field(m, "CurrentGameObject") != active.Target)
                throw new UiCommandException("object_mismatch", "Native ObjectData and GameObject do not match the selected scope");
            // Keep one validated view. Native ObjectData, option and target reference changes invalidate tokens.
            var previous = lastCharacterView;
            var same = previous != null && ReferenceEquals(previous.Actor, actor) && previous.Dropdown == dropdown &&
                ReferenceEquals(previous.Data, data) && previous.Active.Index == active.Index && previous.Scopes.Length == scopes.Length;
            if (same)
                for (int i = 0; i < scopes.Length; ++i)
                    if (!ReferenceEquals(previous.Scopes[i].Option, scopes[i].Option) || previous.Scopes[i].Target != scopes[i].Target ||
                        previous.Scopes[i].Label != scopes[i].Label || previous.Scopes[i].Kind != scopes[i].Kind || previous.Scopes[i].Slot != scopes[i].Slot)
                    { same = false; break; }
            string generation = same ? previous.Generation : System.Guid.NewGuid().ToString("N");
            foreach (var scope in scopes) scope.Key = generation + ":" + scope.Index;
            return lastCharacterView = new CharacterView { Actor = actor, Dropdown = dropdown, Data = data,
                Active = active, Scopes = scopes, Generation = generation };
        }

        private static object DescribeCharacterScope(CharacterScope s)
        {
            return new { row = s.Index, name = s.Label, kind = s.Kind, slot = s.Slot,
                itemKey = s.Key, targetInstanceId = s.Target.GetInstanceID() };
        }

        private static object CharacterState(object m, CharacterView view)
        {
            return new { open = Visible(m), objectId = view.Actor.objectInfo.dicKey,
                scope = DescribeCharacterScope(view.Active), selected = view.Dropdown.value,
                totalScopes = view.Scopes.Length, scopeInteractable = view.Dropdown.interactable,
                search = (string)StaticField(m, "CurrentFilter"), rows = NativeRows(m).Count };
        }

        private static object CharacterAction(object m, UiCommand cmd)
        {
            if (cmd.action == "openCharacter")
            {
                var actor = FindCharacter(cmd);
                lastCharacterView = null;
                var tree = Studio.Studio.Instance.m_TreeNodeCtrl;
                if (tree.selectNodes.Any(n => n == null || n.imageSelect == null))
                    throw new UiCommandException("selection_not_ready", "Native tree selection contains unavailable nodes");
                if (tree.selectNodes.Length != 1 || tree.selectNodes[0] != actor.treeNodeObject)
                    tree.SelectSingle(actor.treeNodeObject, false);
                Call(m, "UpdateUI");
                return CharacterState(m, RequireCharacterView(m, cmd));
            }
            var view = RequireCharacterView(m, cmd);
            switch (cmd.action)
            {
                case "characterState": return CharacterState(m, view);
                case "characterScopes":
                    return Page(view.Scopes.Length, cmd.offset, view.Scopes.Skip(cmd.offset).Take(cmd.limit)
                        .Select(DescribeCharacterScope).ToArray());
                case "selectCharacterScope":
                    if (!cmd.row.HasValue || cmd.row.Value < 0 || cmd.row.Value >= view.Scopes.Length)
                        throw new UiCommandException("row_not_found", "Use a scope row from characterScopes");
                    var target = view.Scopes[cmd.row.Value];
                    if (cmd.name != target.Label || cmd.itemKey != target.Key)
                        throw new UiCommandException("selection_mismatch", "Character scope identity changed");
                    if (!view.Dropdown.interactable)
                        throw new UiCommandException("control_disabled", "Native scope dropdown is disabled");
                    if (view.Dropdown.value != target.Index)
                        view.Dropdown.value = target.Index;
                    var after = RequireCharacterView(m, cmd);
                    if (after.Active.Index != target.Index || after.Active.Target != target.Target ||
                        after.Active.Kind != target.Kind || after.Active.Slot != target.Slot)
                        throw new UiCommandException("unexpected_readback", "Native character scope did not retain the requested target");
                    return CharacterState(m, after);
                case "characterSearch":
                    if (cmd.itemKey != view.Active.Key)
                        throw new UiCommandException("selection_mismatch", "Use the exact active character scope itemKey");
                    if (cmd.search == null || cmd.search.Length > 128)
                        throw new UiCommandException("invalid_search", "search must contain at most 128 characters");
                    Call(m, "RefreshUI", new[] { typeof(string) }, new object[] { cmd.search });
                    var refreshed = RequireCharacterView(m, cmd);
                    if (refreshed.Active.Target != view.Active.Target || refreshed.Active.Kind != view.Active.Kind || refreshed.Active.Slot != view.Active.Slot ||
                        (string)StaticField(m, "CurrentFilter") != cmd.search)
                        throw new UiCommandException("unexpected_readback", "Native search did not retain the exact character scope and filter");
                    return CharacterState(m, refreshed);
                case "characterRows":
                case "characterRenderers":
                    if (cmd.itemKey != view.Active.Key)
                        throw new UiCommandException("selection_mismatch", "Use the exact active character scope itemKey");
                    if (cmd.action == "characterRows")
                    {
                        var rows = Rows(m);
                        return Page(rows.Count, cmd.offset, rows.Skip(cmd.offset).Take(cmd.limit).Select(DescribeRow).ToArray());
                    }
                    var renderers = Renderers(m, view.Active.Target);
                    if (renderers.Any(r => r.GetComponentInParent<ChaControl>() != view.Actor.charInfo))
                        throw new UiCommandException("object_mismatch", "Native renderer is not owned by the selected character");
                    return Page(renderers.Length, cmd.offset, renderers.Skip(cmd.offset).Take(cmd.limit)
                        .Select(r => (object)new { instanceId = r.GetInstanceID(), name = Formatted(m, r, typeof(Renderer)),
                            enabled = r.enabled, active = r.gameObject.activeInHierarchy, materials = r.sharedMaterials.Length }).ToArray());
                default: throw new UiCommandException("unknown_action", "Unsupported character Material Editor action");
            }
        }


        private static Studio.OCIItem FindItem(UiCommand cmd)
        {
            if (!cmd.objectId.HasValue) throw new UiCommandException("invalid_object", "Specify live objectId");
            var oci = Studio.Studio.Instance.dicInfo.Values.FirstOrDefault(o => o.objectInfo.dicKey == cmd.objectId.Value);
            if (oci == null) throw new UiCommandException("object_not_found", "Studio object not found");
            var item = oci as Studio.OCIItem;
            if (item == null || item.objectItem == null) throw new UiCommandException("unsupported_object", "Only ordinary studio items supported");
            // Projector rows share float row kinds but have a different native target.
            if (item.objectItem.GetComponentsInChildren<Projector>(true).Length != 0)
                throw new UiCommandException("unsupported_object", "Projector items require a separate adapter");
            return item;
        }

        private static Studio.OCIItem RequireCurrent(object m, UiCommand cmd)
        {
            var item = FindItem(cmd);
            var data = Field(m, "CurrentData");
            if (!(data is int) || (int)data != cmd.objectId.Value || (GameObject)Field(m, "CurrentGameObject") != item.objectItem)
                throw new UiCommandException("object_mismatch", "Open the exact requested live item first");
            return item;
        }

        private static Type UiType(object m) { return m.GetType().Assembly.GetType("MaterialEditorAPI.MaterialEditorUI"); }
        private static bool Visible(object m) { return (bool)UiType(m).GetProperty("Visible", S).GetValue(null, null); }
        private static void SetVisible(object m, bool value) { UiType(m).GetProperty("Visible", S).SetValue(null, value, null); }
        // Material Editor 4.1 creates the PersistSearch toggle under the exact native DragPanel.
        // Its own onValueChanged listener updates the BepInEx setting; never write the config directly.
        private static object PersistSearchAction(object m, UiCommand cmd)
        {
            var header = StaticField(m, "DragPanel") as Image;
            var panel = StaticField(m, "MaterialEditorMainPanel") as Image;
            var filter = StaticField(m, "FilterInputField") as InputField;
            if (header == null || panel == null || header.transform.parent != panel.transform || filter == null || filter.transform.parent != header.transform)
                throw new UiCommandException("unsupported_layout", "Native Material Editor header layout changed");
            var matching = header.GetComponentsInChildren<Toggle>(true).Where(t => t.name == "PersistSearch" && t.transform.parent == header.transform).ToArray();
            if (matching.Length != 1) throw new UiCommandException("unsupported_layout", "Expected exactly one native PersistSearch toggle");
            var toggle = matching[0];
            var baseType = m.GetType().Assembly.GetType("MaterialEditorAPI.MaterialEditorPluginBase");
            if (baseType == null || baseType.BaseType != typeof(BaseUnityPlugin) || m.GetType().BaseType != UiType(m))
                throw new UiCommandException("unsupported_layout", "Native Material Editor base type changed");
            var property = baseType.GetProperty("PersistFilter", S | BindingFlags.DeclaredOnly);
            var entry = property == null ? null : property.GetValue(null, null) as ConfigEntry<bool>;
            if (entry == null || entry.Definition.Section != "Config" || entry.Definition.Key != "Persist Filter")
                throw new UiCommandException("unsupported_layout", "Native PersistFilter config ABI changed");
            bool available = toggle.isActiveAndEnabled && toggle.IsInteractable();
            if (toggle.isOn != entry.Value) throw new UiCommandException("unexpected_readback", "Native toggle and persisted filter setting disagree");
            if (cmd.action == "setPersistSearch")
            {
                if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean");
                if (!available) throw new UiCommandException("control_disabled", "Native PersistSearch toggle unavailable");
                toggle.isOn = cmd.value.Value;
                if (toggle.isOn != cmd.value.Value || entry.Value != cmd.value.Value)
                    throw new UiCommandException("unexpected_readback", "Native PersistSearch listener did not update config");
            }
            return new { enabled = toggle.isOn, configured = entry.Value, interactable = available, search = (string)StaticField(m, "CurrentFilter"), input = filter.text };
        }

        // Read the native UGUI panel rather than inferring geometry from configuration values.
        // Width and height are controlled by the plugin's existing UISettingChanged listener.
        private static object WindowGeometry(object m)
        {
            var canvas = StaticField(m, "MaterialEditorWindow") as Canvas;
            var panel = StaticField(m, "MaterialEditorMainPanel") as Image;
            var header = StaticField(m, "DragPanel") as Image;
            if (canvas == null || panel == null || header == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay ||
                panel.transform.parent != canvas.transform || header.transform.parent != panel.transform ||
                !canvas.isActiveAndEnabled || !panel.isActiveAndEnabled || !header.isActiveAndEnabled)
                throw new UiCommandException("unsupported_layout", "Native Material Editor window geometry changed");
            var scaler = canvas.GetComponent<CanvasScaler>();
            var parent = canvas.transform as RectTransform;
            if (scaler == null || parent == null) throw new UiCommandException("unsupported_layout", "Native canvas layout unavailable");
            var rt = panel.rectTransform;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var points = corners.Select(v => RectTransformUtility.WorldToScreenPoint(null, v)).ToArray();
            float left = points.Min(v => v.x), right = points.Max(v => v.x), bottom = points.Min(v => v.y), top = points.Max(v => v.y);
            var hr = header.rectTransform;
            hr.GetWorldCorners(corners);
            var hp = corners.Select(v => RectTransformUtility.WorldToScreenPoint(null, v)).ToArray();
            return new { size = new[] { rt.rect.width, rt.rect.height }, parentSize = new[] { parent.rect.width, parent.rect.height },
                anchorMin = new[] { rt.anchorMin.x, rt.anchorMin.y }, anchorMax = new[] { rt.anchorMax.x, rt.anchorMax.y },
                offsetMin = new[] { rt.offsetMin.x, rt.offsetMin.y }, offsetMax = new[] { rt.offsetMax.x, rt.offsetMax.y },
                screenRect = new[] { left, bottom, right-left, top-bottom },
                headerRect = new[] { hp.Min(v => v.x), hp.Min(v => v.y), hp.Max(v => v.x)-hp.Min(v => v.x), hp.Max(v => v.y)-hp.Min(v => v.y) },
                referenceResolution = new[] { scaler.referenceResolution.x, scaler.referenceResolution.y },
                canvasScale = canvas.scaleFactor, screen = new[] { Screen.width, Screen.height }, frame = Time.frameCount };
        }

        private static Rect ScreenBounds(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var points = corners.Select(v => RectTransformUtility.WorldToScreenPoint(null, v)).ToArray();
            return Rect.MinMaxRect(points.Min(v => v.x), points.Min(v => v.y), points.Max(v => v.x), points.Max(v => v.y));
        }

        // Move the exact native draggable target, in bottom-left screen pixels.
        // This is programmatic positioning, not a simulated physical drag gesture.
        private static object MoveWindow(object m, float[] position)
        {
            if (position == null || position.Length != 2 || position.Any(v => float.IsNaN(v) || float.IsInfinity(v)))
                throw new UiCommandException("invalid_value", "Expected finite two-element bottom-left screen position");
            WindowGeometry(m); // Validate the visible canvas and native hierarchy first.
            var panel = (Image)StaticField(m, "MaterialEditorMainPanel");
            var header = (Image)StaticField(m, "DragPanel");
            if ((bool)StaticField(m, "ListsVisible") || (bool)StaticField(m, "RenameListVisible"))
                throw new UiCommandException("control_disabled", "Close Material Editor side panels before moving the main window");
            var type = m.GetType().Assembly.GetType("UILib.MovableWindow");
            var matches = header.GetComponents<Component>().Where(c => c != null && c.GetType() == type).ToArray();
            if (type == null || matches.Length != 1 || !(matches[0] is Behaviour) || !((Behaviour)matches[0]).isActiveAndEnabled)
                throw new UiCommandException("unsupported_layout", "Native MovableWindow unavailable");
            var targetField = type.GetField("ToDrag", I | BindingFlags.DeclaredOnly);
            var busyField = type.GetField("PointerDownCalled", I | BindingFlags.DeclaredOnly);
            var rt = panel.rectTransform;
            if (targetField == null || targetField.FieldType != typeof(RectTransform) || !ReferenceEquals(targetField.GetValue(matches[0]), rt) ||
                busyField == null || busyField.FieldType != typeof(bool))
                throw new UiCommandException("unsupported_layout", "Native draggable target ABI changed");
            if ((bool)busyField.GetValue(matches[0])) throw new UiCommandException("control_disabled", "Native drag is active");
            var before = ScreenBounds(rt);
            if (before.width <= 0 || before.height <= 0 || position[0] < 0 || position[1] < 0 ||
                position[0] + before.width > Screen.width + .01f || position[1] + before.height > Screen.height + .01f)
                throw new UiCommandException("invalid_value", "Requested main panel must fit entirely on screen");
            var previous = rt.position;
            var delta = new Vector3(position[0] - before.x, position[1] - before.y, 0);
            try
            {
                rt.position = previous + delta;
                var after = ScreenBounds(rt);
                if (Mathf.Abs(after.x - position[0]) > .5f || Mathf.Abs(after.y - position[1]) > .5f ||
                    Mathf.Abs(after.width - before.width) > .5f || Mathf.Abs(after.height - before.height) > .5f)
                    throw new UiCommandException("unexpected_readback", "Native target position or size mismatch");
                return WindowGeometry(m);
            }
            catch { rt.position = previous; throw; }
        }

        private static object State(object m)
        {
            var go = Field(m, "CurrentGameObject") as GameObject;
            var data = Field(m, "CurrentData");
            int? id = go != null && data is int ? (int?)data : null;
            return new { open = Visible(m), objectId = id, search = (string)StaticField(m, "CurrentFilter"),
                lists = (bool)StaticField(m, "ListsVisible"), renameList = (bool)StaticField(m, "RenameListVisible"),
                rows = go == null ? 0 : NativeRows(m).Count };
        }

        private static IList NativeRows(object m)
        {
            var list = Field(Field(m, "VirtualList"), "_items") as IList;
            if (list == null) throw new UiCommandException("unsupported_layout", "Native row list unavailable");
            return list;
        }
        private static List<Row> Rows(object m)
        {
            var list = NativeRows(m);
            var rows = new List<Row>();
            string material = null, renderer = null, texture = null;
            for (int i = 0; i < list.Count; ++i)
            {
                var native = list[i];
                var kind = Field(native, "ItemType").ToString();
                var label = (string)Get(native, "LabelText");
                if (kind == "Renderer") { renderer = (string)Get(native, "RendererName"); material = null; texture = null; }
                if (kind == "Material") { material = (string)Get(native, "MaterialName"); renderer = null; texture = null; }
                if (kind == "TextureProperty") texture = label;
                rows.Add(new Row { Index = i, Kind = kind, Label = label, Material = material, Renderer = renderer,
                    Property = kind == "TextureOffsetScale" ? texture : label, Native = native });
            }
            return rows;
        }

        private static string Prefix(string kind)
        {
            switch (kind)
            {
                case "RendererEnabled": case "RendererShadowCastingMode": case "RendererReceiveShadows": return kind;
                case "ShaderRenderQueue": return kind;
                case "FloatProperty": return "FloatValue";
                case "ColorProperty": return "ColorValue";
                case "KeywordProperty": return "KeywordValue";
                default: return null;
            }
        }
        private static object CompactValue(object value)
        {
            if (value is Color) { var c = (Color)value; return new[] { c.r, c.g, c.b, c.a }; }
            if (value is Vector2) { var v = (Vector2)value; return new[] { v.x, v.y }; }
            return value;
        }
        private static object DescribeRow(Row r)
        {
            var prefix = Prefix(r.Kind);
            object value = null, original = null;
            if (prefix != null)
            {
                value = CompactValue(Get(r.Native, prefix));
                original = CompactValue(Get(r.Native, prefix + "Original"));
            }
            if (r.Kind == "Shader")
            {
                value = Get(r.Native, "ShaderName"); original = Get(r.Native, "ShaderNameOriginal");
            }
            if (r.Kind == "TextureOffsetScale")
            {
                value = new { offset = CompactValue(Get(r.Native, "Offset")), scale = CompactValue(Get(r.Native, "Scale")) };
                original = new { offset = CompactValue(Get(r.Native, "OffsetOriginal")), scale = CompactValue(Get(r.Native, "ScaleOriginal")) };
            }
            if (r.Kind == "TextureProperty") value = new { exists = Get(r.Native, "TextureExists"), changed = Get(r.Native, "TextureChanged") };
            return new { row = r.Index, kind = r.Kind, name = r.Property, material = r.Material, renderer = r.Renderer,
                value, original, writable = prefix != null || r.Kind == "TextureOffsetScale" || r.Kind == "Shader" || r.Kind == "TextureProperty",
                min = r.Kind == "FloatProperty" ? (object)Get(r.Native, "FloatValueSliderMin") : null,
                max = r.Kind == "FloatProperty" ? (object)Get(r.Native, "FloatValueSliderMax") : null };
        }
        private static object Page(int total, int offset, object[] items)
        {
            int? next = offset < total && items.Length < total - offset ? (int?)(offset + items.Length) : null;
            return new { total, offset, nextOffset = next, items };
        }

        private static object Panel(object m, bool renderer)
        {
            if (!(bool)StaticField(m, "ListsVisible")) throw new UiCommandException("control_disabled", "Show the native selection lists first");
            return StaticField(m, renderer ? "MaterialEditorRendererList" : "MaterialEditorMaterialList");
        }
        private static IDictionary ListItems(object panel) { return (IDictionary)Field(panel, "listItems"); }
        private static Toggle RowToggle(Image image)
        {
            if (image == null) throw new UiCommandException("unsupported_layout", "Native list entry is missing");
            var toggle = image.GetComponentInChildren<Toggle>(true);
            if (toggle == null) throw new UiCommandException("unsupported_layout", "Native list toggle is missing");
            return toggle;
        }
        private static object SelectionPage(object m, UiCommand cmd, bool renderer)
        {
            var dict = ListItems(Panel(m, renderer));
            var entries = dict.Keys.Cast<string>().Where(key => ((Image)dict[key]).gameObject.activeSelf).ToList();
            return Page(entries.Count, cmd.offset, entries.Skip(cmd.offset).Take(cmd.limit).Select(e =>
                (object)new { name = e, selected = RowToggle((Image)dict[e]).isOn }).ToArray());
        }
        private static object Select(object m, UiCommand cmd, bool renderer)
        {
            if (string.IsNullOrEmpty(cmd.name) || !cmd.value.HasValue) throw new UiCommandException("invalid_value", "Specify name and boolean value");
            var entries = ListItems(Panel(m, renderer));
            var image = entries[cmd.name] as Image;
            if (image == null || !image.gameObject.activeSelf) throw new UiCommandException("item_not_visible", "No exact visible selection entry");
            var toggle = RowToggle(image);
            if (!toggle.interactable) throw new UiCommandException("control_disabled", "Native selection toggle unavailable");
            toggle.isOn = cmd.value.Value;
            if (toggle.isOn != cmd.value.Value) throw new UiCommandException("unexpected_readback", "Selection did not retain value");
            return State(m);
        }

        private static object Controller(object m)
        {
            var method = m.GetType().GetMethod("GetSceneController", S, null, Type.EmptyTypes, null);
            var controller = method == null ? null : method.Invoke(null, null) as Component;
            if (controller == null) throw new UiCommandException("plugin_not_ready", "Scene controller unavailable");
            return controller;
        }
        private static object Api(object m, string name, Type[] types, object[] args)
        {
            var t = m.GetType().Assembly.GetType("MaterialEditorAPI.MaterialAPI");
            var method = t.GetMethod(name, S, null, types, null);
            if (method == null) throw new UiCommandException("unsupported_layout", "Missing Material API: " + name);
            return method.Invoke(null, args);
        }
        private static string Formatted(object m, object target, Type type)
        {
            var method = m.GetType().Assembly.GetType("MaterialEditorAPI.Extensions").GetMethod("NameFormatted", S, null, new[] { type }, null);
            if (method == null) throw new UiCommandException("unsupported_layout", "Missing native name formatter");
            return (string)method.Invoke(null, new[] { target });
        }
        private static Renderer[] Renderers(object m, GameObject go)
        {
            return ((IEnumerable)Api(m, "GetRendererList", new[] { typeof(GameObject) }, new object[] { go })).Cast<Renderer>().Where(r => r != null).ToArray();
        }
        private static Material ResolveMaterial(object m, GameObject go, string name)
        {
            var matches = Renderers(m, go).SelectMany(r =>
                ((IEnumerable)Api(m, "GetMaterials", new[] { typeof(GameObject), typeof(Renderer) }, new object[] { go, r })).Cast<Material>())
                .Where(mat => mat != null && Formatted(m, mat, typeof(Material)) == name).Distinct().ToList();
            if (matches.Count != 1) throw new UiCommandException("ambiguous_material", "Expected exactly one native material with this formatted name");
            return matches[0];
        }
        private static Renderer ResolveRenderer(object m, GameObject go, string name)
        {
            var matches = Renderers(m, go).Where(r => Formatted(m, r, typeof(Renderer)) == name).ToList();
            if (matches.Count != 1) throw new UiCommandException("ambiguous_renderer", "Expected exactly one native renderer");
            return matches[0];
        }
        private static Row FindRow(object m, UiCommand cmd, string specialKind = null)
        {
            var rows = Rows(m);
            if (!cmd.row.HasValue || cmd.row.Value < 0 || cmd.row.Value >= rows.Count)
                throw new UiCommandException("row_not_found", "Use a row index from current rows");
            var r = rows[cmd.row.Value];
            if (r.Kind != cmd.option || r.Property != cmd.name || r.Material != cmd.material || r.Renderer != cmd.renderer)
                throw new UiCommandException("row_mismatch", "Expected exact current row kind, name and target");
            if (specialKind != null ? r.Kind != specialKind : Prefix(r.Kind) == null && r.Kind != "TextureOffsetScale")
                throw new UiCommandException("unsupported_property", "Row is not a supported editable property");
            return r;
        }

        private static float Number(UiCommand cmd, double min, double max)
        {
            if (!cmd.number.HasValue || double.IsNaN(cmd.number.Value) || double.IsInfinity(cmd.number.Value)
                || cmd.number.Value < min || cmd.number.Value > max)
                throw new UiCommandException("invalid_value", "Expected finite number in supported range");
            return (float)cmd.number.Value;
        }
        private static int Integer(UiCommand cmd, int min, int max)
        {
            Number(cmd, min, max);
            if (Math.Floor(cmd.number.Value) != cmd.number.Value) throw new UiCommandException("invalid_value", "Expected integer");
            return (int)cmd.number.Value;
        }
        private static float[] Vector(UiCommand cmd, int length, float min, float max)
        {
            if (cmd.vector == null || cmd.vector.Length != length || cmd.vector.Any(v => float.IsNaN(v) || float.IsInfinity(v) || v < min || v > max))
                throw new UiCommandException("invalid_value", "Expected finite vector of supported length and range");
            return cmd.vector;
        }
        private static object NewValue(Row r, UiCommand cmd, string prefix)
        {
            switch (r.Kind)
            {
                case "RendererEnabled": case "RendererReceiveShadows": case "KeywordProperty":
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean value");
                    return cmd.value.Value;
                case "RendererShadowCastingMode": return Integer(cmd, 0, 3);
                case "ShaderRenderQueue": return Integer(cmd, 0, 5000);
                case "FloatProperty":
                    float lo = (float)Get(r.Native, "FloatValueSliderMin"), hi = (float)Get(r.Native, "FloatValueSliderMax");
                    return Number(cmd, Math.Max(-10000, lo), Math.Min(10000, hi));
                case "ColorProperty":
                    var c = Vector(cmd, 4, 0, 1); return new Color(c[0], c[1], c[2], c[3]);
                case "TextureOffsetScale":
                    var v = Vector(cmd, 2, -100, 100); return new Vector2(v[0], v[1]);
                default: throw new UiCommandException("unsupported_property", "Unsupported row kind");
            }
        }
        private static object LiveValue(Row r, string prefix, Material material, Renderer renderer)
        {
            string prop = "_" + r.Property;
            switch (r.Kind)
            {
                case "RendererEnabled": return renderer.enabled;
                case "RendererReceiveShadows": return renderer.receiveShadows;
                case "RendererShadowCastingMode": return (int)renderer.shadowCastingMode;
                case "ShaderRenderQueue": return material.renderQueue;
                case "FloatProperty": return material.GetFloat(prop);
                case "ColorProperty": return material.GetColor(prop);
                case "KeywordProperty": return material.IsKeywordEnabled(prop);
                case "TextureOffsetScale": return prefix == "Offset" ? material.GetTextureOffset(prop) : material.GetTextureScale(prop);
                default: throw new UiCommandException("unsupported_property", "Unsupported row kind");
            }
        }
        private static object SavedValue(object m, int id, Row r, string prefix, Material material, Renderer renderer)
        {
            var controller = Controller(m);
            string method;
            switch (r.Kind)
            {
                case "RendererEnabled": case "RendererReceiveShadows": case "RendererShadowCastingMode":
                    var enumType = m.GetType().Assembly.GetType("MaterialEditorAPI.MaterialAPI+RendererProperties");
                    string enumName = r.Kind.Substring("Renderer".Length);
                    return Call(controller, "GetRendererPropertyValue", new[] { typeof(int), typeof(Renderer), enumType },
                        new[] { (object)id, renderer, Enum.Parse(enumType, enumName) });
                case "ShaderRenderQueue":
                    return Call(controller, "GetMaterialShaderRenderQueue", new[] { typeof(int), typeof(Material) }, new object[] { id, material });
                case "FloatProperty": method = "GetMaterialFloatPropertyValue"; break;
                case "ColorProperty": method = "GetMaterialColorPropertyValue"; break;
                case "KeywordProperty": method = "GetMaterialKeywordPropertyValue"; break;
                case "TextureOffsetScale": method = "GetMaterialTexture" + prefix; break;
                default: throw new UiCommandException("unsupported_property", "Unsupported row kind");
            }
            return Call(controller, method, new[] { typeof(int), typeof(Material), typeof(string) }, new object[] { id, material, r.Property });
        }
        private static bool EqualValue(object a, object b)
        {
            if (a is float && b is float) return Mathf.Abs((float)a - (float)b) < 0.0001f;
            if (a is Color && b is Color)
            {
                var x = (Color)a; var y = (Color)b;
                return Mathf.Abs(x.r-y.r)<0.0001f && Mathf.Abs(x.g-y.g)<0.0001f && Mathf.Abs(x.b-y.b)<0.0001f && Mathf.Abs(x.a-y.a)<0.0001f;
            }
            if (a is Vector2 && b is Vector2) return ((Vector2)a - (Vector2)b).sqrMagnitude < 0.00000001f;
            return object.Equals(a, b);
        }
        private static object PropertyAction(object m, Studio.OCIItem item, UiCommand cmd)
        {
            var r = FindRow(m, cmd);
            var prefix = Prefix(r.Kind);
            if (r.Kind == "TextureOffsetScale")
            {
                if (cmd.category != "Offset" && cmd.category != "Scale")
                    throw new UiCommandException("invalid_value", "TextureOffsetScale requires category Offset or Scale");
                prefix = cmd.category;
            }
            Material material = null;
            Renderer renderer = null;
            if (r.Material != null)
            {
                material = ResolveMaterial(m, item.objectItem, r.Material);
                if (r.Kind != "ShaderRenderQueue" && r.Kind != "KeywordProperty" && !material.HasProperty("_" + r.Property))
                    throw new UiCommandException("unsupported_property", "Native shader property no longer exists");
            }
            else if (r.Renderer != null) renderer = ResolveRenderer(m, item.objectItem, r.Renderer);
            else throw new UiCommandException("unsupported_property", "Native row target unavailable");
            var original = Get(r.Native, prefix + "Original");
            var actual = LiveValue(r, prefix, material, renderer);
            if (cmd.action != "readProperty")
            {
                var expected = cmd.action == "resetProperty" ? original : NewValue(r, cmd, prefix);
                var callback = Get(r.Native, prefix + (cmd.action == "resetProperty" ? "OnReset" : "OnChange")) as Delegate;
                if (callback == null) throw new UiCommandException("control_disabled", "Native row callback unavailable");
                if (cmd.action == "resetProperty") callback.DynamicInvoke(new object[0]);
                else callback.DynamicInvoke(expected);
                actual = LiveValue(r, prefix, material, renderer);
                if (!EqualValue(actual, expected)) throw new UiCommandException("unexpected_readback", "Native material or renderer did not retain requested value");
                Call(m, "RefreshUI");
            }
            var saved = SavedValue(m, cmd.objectId.Value, r, prefix, material, renderer);
            return new { row = r.Index, kind = r.Kind, name = r.Property, material = r.Material, renderer = r.Renderer,
                value = CompactValue(actual), original = CompactValue(original), saved = CompactValue(saved), overridden = saved != null };
        }

        private static IDictionary LoadedShaders(object m)
        {
            var t = m.GetType().Assembly.GetType("MaterialEditorAPI.MaterialEditorPluginBase");
            var dict = FindField(t, "LoadedShaders", S).GetValue(null) as IDictionary;
            if (dict == null) throw new UiCommandException("unsupported_layout", "Native shader registry unavailable");
            return dict;
        }
        private static object ShaderOptions(object m, UiCommand cmd)
        {
            if (cmd.search != null && cmd.search.Length > 128) throw new UiCommandException("invalid_search", "search too long");
            var dict = LoadedShaders(m);
            var names = dict.Keys.Cast<string>().Where(name => string.IsNullOrEmpty(cmd.search) ||
                name.IndexOf(cmd.search, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(name => name, StringComparer.Ordinal).ToList();
            return Page(names.Count, cmd.offset, names.Skip(cmd.offset).Take(cmd.limit).Select(name =>
                (object)new { name, loaded = (Field(dict[name], "Shader") as Shader) != null, keywords = KeywordCount(m, name) }).ToArray());
        }
        private static int KeywordCount(object m, string name)
        {
            var t = m.GetType().Assembly.GetType("MaterialEditorAPI.MaterialEditorPluginBase");
            var dict = FindField(t, "XMLShaderProperties", S).GetValue(null) as IDictionary;
            if (dict == null) return 0;
            var schema = dict[name] as IDictionary ?? dict["default"] as IDictionary;
            if (schema == null) return 0;
            return schema.Values.Cast<object>().Count(p => Field(p, "Type").ToString() == "Keyword" && !(bool)Field(p, "Hidden"));
        }
        private static object ShaderAction(object m, Studio.OCIItem item, UiCommand cmd)
        {
            var r = FindRow(m, cmd, "Shader");
            var material = ResolveMaterial(m, item.objectItem, r.Material);
            var controller = Controller(m);
            var types = new[] { typeof(int), typeof(Material) };
            var args = new object[] { cmd.objectId.Value, material };
            string original = (string)Get(r.Native, "ShaderNameOriginal");
            if (cmd.action != "readShader")
            {
                string expected = cmd.action == "resetShader" ? original : cmd.shader;
                var dict = LoadedShaders(m);
                if (string.IsNullOrEmpty(expected) || !dict.Contains(expected) || (Field(dict[expected], "Shader") as Shader) == null)
                    throw new UiCommandException("invalid_shader", "Choose an exact loaded shader from shaderOptions");
                // The native shader setter discards render-queue overrides. Require an explicit reset first.
                if (Call(controller, "GetMaterialShaderRenderQueue", types, args) != null)
                    throw new UiCommandException("control_disabled", "Reset the render queue override before changing shader");
                if (cmd.action == "resetShader")
                    Call(m, "RemoveMaterialShaderName", new[] { typeof(object), typeof(Material), typeof(GameObject) },
                        new object[] { cmd.objectId.Value, material, item.objectItem });
                else if (Formatted(m, material.shader, typeof(Shader)) != expected)
                    Call(m, "SetMaterialShaderName", new[] { typeof(object), typeof(Material), typeof(string), typeof(GameObject) },
                        new object[] { cmd.objectId.Value, material, expected, item.objectItem });
                if (material.shader == null || Formatted(m, material.shader, typeof(Shader)) != expected)
                    throw new UiCommandException("unexpected_readback", "Native shader change failed");
                Call(m, "RefreshUI");
            }
            var actual = Formatted(m, material.shader, typeof(Shader));
            var saved = Call(controller, "GetMaterialShader", types, args);
            return new { material = r.Material, shader = actual, original, saved, overridden = saved != null, renderQueue = material.renderQueue };
        }

        // Bounded static PNG payload: avoid unrestricted file paths, animated formats and large allocations.
        private static uint UInt32BE(byte[] b, int p)
        {
            return ((uint)b[p] << 24) | ((uint)b[p + 1] << 16) | ((uint)b[p + 2] << 8) | b[p + 3];
        }
        private static byte[] DecodePng(string payload, out int width, out int height)
        {
            const int maxBytes = 2 * 1024 * 1024;
            if (string.IsNullOrEmpty(payload) || payload.Length > ((maxBytes + 2) / 3) * 4)
                throw new UiCommandException("invalid_texture", "Expected bounded PNG base64, maximum 2 MiB decoded");
            byte[] bytes;
            try { bytes = Convert.FromBase64String(payload); }
            catch (FormatException) { throw new UiCommandException("invalid_texture", "Invalid base64"); }
            var magic = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
            if (bytes.Length < 45 || bytes.Length > maxBytes || !bytes.Take(8).SequenceEqual(magic)
                || UInt32BE(bytes, 8) != 13 || System.Text.Encoding.ASCII.GetString(bytes, 12, 4) != "IHDR")
                throw new UiCommandException("invalid_texture", "Invalid PNG header");
            uint w = UInt32BE(bytes, 16), h = UInt32BE(bytes, 20);
            if (w < 1 || h < 1 || w > 2048 || h > 2048)
                throw new UiCommandException("invalid_texture", "PNG dimensions must be 1..2048");
            width = (int)w; height = (int)h;
            bool hasData = false, ended = false;
            int pos = 8;
            while (pos <= bytes.Length - 12)
            {
                uint len = UInt32BE(bytes, pos);
                if (len > bytes.Length - pos - 12)
                    throw new UiCommandException("invalid_texture", "Invalid PNG chunk length");
                string type = System.Text.Encoding.ASCII.GetString(bytes, pos + 4, 4);
                if (type == "acTL" || type == "fcTL" || type == "fdAT")
                    throw new UiCommandException("invalid_texture", "Animated PNG is not supported");
                if (type == "IDAT") hasData = true;
                pos += 12 + (int)len;
                if (type == "IEND") { ended = len == 0 && pos == bytes.Length; break; }
            }
            if (!hasData || !ended) throw new UiCommandException("invalid_texture", "Incomplete PNG");
            // Decode before modifying SceneController; malformed image data must not leave an override.
            var probe = new Texture2D(2, 2);
            try
            {
                if (!probe.LoadImage(bytes) || probe.width != width || probe.height != height)
                    throw new UiCommandException("invalid_texture", "Unity could not decode PNG");
            }
            finally { UnityEngine.Object.Destroy(probe); }
            return bytes;
        }
        private static object DescribeTexture(Texture texture)
        {
            if (texture == null) return null;
            return new { instanceId = texture.GetInstanceID(), width = texture.width, height = texture.height };
        }
        private static object TextureAction(object m, Studio.OCIItem item, UiCommand cmd)
        {
            var r = FindRow(m, cmd, "TextureProperty");
            var material = ResolveMaterial(m, item.objectItem, r.Material);
            string property = "_" + r.Property;
            if (!material.HasProperty(property)) throw new UiCommandException("unsupported_property", "Texture property no longer exists");
            var controller = Controller(m);
            var types = new[] { typeof(int), typeof(Material), typeof(string) };
            var args = new object[] { cmd.objectId.Value, material, r.Property };
            var savedBefore = Call(controller, "GetMaterialTexture", types, args) as Texture;
            bool reloadRequired = false;
            if (cmd.action == "importTexturePng")
            {
                int width, height;
                var bytes = DecodePng(cmd.pngBase64, out width, out height);
                Call(controller, "SetMaterialTexture", new[] { typeof(int), typeof(Material), typeof(string), typeof(byte[]) },
                    new object[] { cmd.objectId.Value, material, r.Property, bytes });
                var saved = Call(controller, "GetMaterialTexture", types, args) as Texture;
                var live = material.GetTexture(property);
                if (saved == null || live == null || saved != live || live.width != width || live.height != height)
                    throw new UiCommandException("unexpected_readback", "Native texture override and live texture did not match PNG");
                Call(m, "RefreshUI");
            }
            else if (cmd.action == "resetTexture")
            {
                // Native reset only removes the persisted texture override; a scene reload restores the asset.
                Call(controller, "RemoveMaterialTexture", new[] { typeof(int), typeof(Material), typeof(string), typeof(bool) },
                    new object[] { cmd.objectId.Value, material, r.Property, false });
                if (Call(controller, "GetMaterialTexture", types, args) != null)
                    throw new UiCommandException("unexpected_readback", "Native texture override was not removed");
                reloadRequired = savedBefore != null;
                Call(m, "RefreshUI");
            }
            var actual = material.GetTexture(property);
            var recorded = Call(controller, "GetMaterialTexture", types, args) as Texture;
            return new { material = r.Material, name = r.Property, texture = DescribeTexture(actual),
                saved = DescribeTexture(recorded), overridden = recorded != null, reloadRequired };
        }

        private static object Clipboard(object m)
        {
            var type = m.GetType().Assembly.GetType("MaterialEditorAPI.MaterialEditorPluginBase");
            return FindField(type, "CopyData", S).GetValue(null);
        }
        private static object ClipboardState(object m)
        {
            var c = Clipboard(m);
            return new { empty = (bool)Get(c, "IsEmpty"),
                floats = ((IList)Field(c, "MaterialFloatPropertyList")).Count,
                colors = ((IList)Field(c, "MaterialColorPropertyList")).Count,
                keywords = ((IList)Field(c, "MaterialKeywordPropertyList")).Count,
                textures = ((IList)Field(c, "MaterialTexturePropertyList")).Count,
                shaders = ((IList)Field(c, "MaterialShaderList")).Count,
                projectors = ((IList)Field(c, "ProjectorPropertyList")).Count };
        }
        private static void InvokeRow(Row row, string member)
        {
            var callback = Get(row.Native, member) as Delegate;
            if (callback == null) throw new UiCommandException("control_disabled", "Native material callback unavailable");
            callback.DynamicInvoke(new object[0]);
        }
        private static object ClipboardAction(object m, Studio.OCIItem item, UiCommand cmd)
        {
            if (cmd.action == "clipboardState") return ClipboardState(m);
            var r = FindRow(m, cmd, "Material");
            ResolveMaterial(m, item.objectItem, r.Material);
            if (cmd.action == "copyEdits") InvokeRow(r, "MaterialOnCopy");
            else
            {
                var c = Clipboard(m);
                if ((bool)Get(c, "IsEmpty")) throw new UiCommandException("control_disabled", "Native material clipboard is empty");
                InvokeRow(r, "MaterialOnPaste");
            }
            return ClipboardState(m);
        }
        private static string[] MaterialNames(object m, GameObject go)
        {
            return Renderers(m, go).SelectMany(r =>
                ((IEnumerable)Api(m, "GetMaterials", new[] { typeof(GameObject), typeof(Renderer) }, new object[] { go, r })).Cast<Material>())
                .Where(mat => mat != null).Select(mat => Formatted(m, mat, typeof(Material))).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }
        private static object CopyAction(object m, Studio.OCIItem item, UiCommand cmd)
        {
            var r = FindRow(m, cmd, "Material");
            ResolveMaterial(m, item.objectItem, r.Material);
            bool isCopy = r.Material.Contains(".MECopy");
            bool remove = cmd.action == "removeMaterialCopy";
            if (isCopy != remove)
                throw new UiCommandException("control_disabled", remove ? "Select an existing MaterialEditor copy" : "Select an original material");
            var before = MaterialNames(m, item.objectItem);
            InvokeRow(r, "MaterialOnCopyRemove");
            var after = MaterialNames(m, item.objectItem);
            var controller = Controller(m);
            var saved = ((IList)Field(controller, "MaterialCopyList")).Cast<object>()
                .Where(x => (int)Field(x, "ID") == cmd.objectId.Value)
                .Select(x => (string)Field(x, "MaterialCopyName")).ToList();
            if (remove)
            {
                if (after.Contains(r.Material) || saved.Contains(r.Material) || before.Length != after.Length + 1)
                    throw new UiCommandException("unexpected_readback", "Native material copy removal failed");
                return new { removed = r.Material, materials = after };
            }
            var added = after.Except(before).ToArray();
            if (added.Length != 1 || !added[0].StartsWith(r.Material + ".MECopy", StringComparison.Ordinal) || !saved.Contains(added[0]))
                throw new UiCommandException("unexpected_readback", "Native material copy creation failed");
            return new { copy = added[0], materials = after };
        }

        private static object RenameState(object m)
        {
            bool open = (bool)StaticField(m, "RenameListVisible");
            if (!open) return new { open = false };
            var panel = StaticField(m, "MaterialEditorRenameList");
            var input = (InputField)StaticField(m, "MaterialEditorRenameField");
            var button = (Button)StaticField(m, "MaterialEditorRenameButton");
            var title = (Text)StaticField(m, "MaterialEditorRenameMaterial");
            return new { open, material = title.text, text = input.text, canApply = button.interactable,
                selected = ListItems(panel).Keys.Cast<string>().Where(k => RowToggle((Image)ListItems(panel)[k]).isOn).ToArray() };
        }
        private static object RenameAction(object m, Studio.OCIItem item, UiCommand cmd)
        {
            if (cmd.action == "renameState") return RenameState(m);
            if (cmd.action == "openRename")
            {
                var row = FindRow(m, cmd, "Material");
                // The exact current native row owns the open callback. Shared formatted names
                // are valid for list observation; renameApply still requires unique material and renderer identity.
                if (row.Material.Contains(".MECopy")) throw new UiCommandException("unsupported_property", "Copy rename is not supported yet");
                InvokeRow(row, "MaterialOnRename");
                if (!(bool)StaticField(m, "RenameListVisible") ||
                    ((Text)StaticField(m, "MaterialEditorRenameMaterial")).text != row.Material ||
                    ((Button)StaticField(m, "MaterialEditorRenameButton")).interactable)
                    throw new UiCommandException("unexpected_readback", "Native rename panel did not open for the exact row with an empty selection");
                return RenameState(m);
            }
            if (!(bool)StaticField(m, "RenameListVisible"))
                throw new UiCommandException("control_disabled", "Open native material rename panel first");
            var title = (Text)StaticField(m, "MaterialEditorRenameMaterial");
            var input = (InputField)StaticField(m, "MaterialEditorRenameField");
            var button = (Button)StaticField(m, "MaterialEditorRenameButton");
            var panel = StaticField(m, "MaterialEditorRenameList");
            var entries = ListItems(panel);
            switch (cmd.action)
            {
                case "closeRename":
                    ((Button)StaticField(m, "ViewListButton")).onClick.Invoke();
                    return RenameState(m);
                case "renameRenderers":
                    var names = entries.Keys.Cast<string>().Where(k => ((Image)entries[k]).gameObject.activeSelf).ToList();
                    return Page(names.Count, cmd.offset, names.Skip(cmd.offset).Take(cmd.limit).Select(k =>
                        (object)new { name = k, selected = RowToggle((Image)entries[k]).isOn }).ToArray());
                case "renameSelectRenderer":
                    if (!cmd.value.HasValue || string.IsNullOrEmpty(cmd.name)) throw new UiCommandException("invalid_value", "Specify renderer name and boolean");
                    var image = entries[cmd.name] as Image;
                    if (image == null || !image.gameObject.activeSelf) throw new UiCommandException("item_not_visible", "Renderer not visible");
                    var toggle = RowToggle(image);
                    if (!toggle.interactable) throw new UiCommandException("control_disabled", "Rename renderer toggle disabled");
                    toggle.isOn = cmd.value.Value;
                    return RenameState(m);
                case "renameText":
                    if (!ValidMaterialName(cmd.search)) throw new UiCommandException("invalid_value", "Use 1..64 ASCII letters, digits, underscore or dash");
                    input.text = cmd.search;
                    return RenameState(m);
                case "renameApply":
                    if (cmd.material != title.text || string.IsNullOrEmpty(cmd.renderer))
                        throw new UiCommandException("row_mismatch", "Expected current rename material and renderer");
                    if (!ValidMaterialName(input.text) || input.text == title.text)
                        throw new UiCommandException("invalid_value", "Specify a distinct valid new name");
                    var selected = entries.Keys.Cast<string>().Where(k => RowToggle((Image)entries[k]).isOn).ToArray();
                    if (selected.Length != 1 || selected[0] != cmd.renderer || !button.interactable)
                        throw new UiCommandException("selection_mismatch", "Expected exactly one selected rename renderer");
                    var target = ResolveMaterial(m, item.objectItem, title.text);
                    var renderer = ResolveRenderer(m, item.objectItem, cmd.renderer);
                    var expectedName = input.text;
                    if (MaterialNames(m, item.objectItem).Contains(expectedName))
                        throw new UiCommandException("invalid_value", "Material name is already in use");
                    button.onClick.Invoke();
                    if (Formatted(m, target, typeof(Material)) != expectedName)
                        throw new UiCommandException("unexpected_readback", "Native rename did not retain requested name");
                    var saved = Call(Controller(m), "GetMaterialNamePropertyValue", new[] { typeof(int), typeof(Renderer), typeof(Material) },
                        new object[] { cmd.objectId.Value, renderer, target }) as string;
                    return new { material = expectedName, saved, open = (bool)StaticField(m, "RenameListVisible") };
                default: throw new UiCommandException("unknown_action", "Unsupported rename action");
            }
        }
        private static bool ValidMaterialName(string s)
        {
            return !string.IsNullOrEmpty(s) && s.Length <= 64 && s.All(c =>
                c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '_' || c == '-');
        }

        private static object ScrollAction(object m, UiCommand cmd)
        {
            ScrollRect scroll;
            object panel = null;
            string category = cmd.category ?? "main";
            switch (category)
            {
                case "main": scroll = StaticField(m, "MaterialEditorScrollableUI") as ScrollRect; break;
                case "renderers": case "materials":
                    panel = Panel(m, category == "renderers");
                    scroll = Field(panel, "scrollRect") as ScrollRect; break;
                case "rename":
                    if (!(bool)StaticField(m, "RenameListVisible"))
                        throw new UiCommandException("control_disabled", "Open rename panel first");
                    panel = StaticField(m, "MaterialEditorRenameList");
                    scroll = Field(panel, "scrollRect") as ScrollRect; break;
                default: throw new UiCommandException("invalid_value", "category must be main, renderers, materials or rename");
            }
            if (scroll == null || !scroll.gameObject.activeInHierarchy)
                throw new UiCommandException("control_disabled", "Native scroll view unavailable");
            if (panel != null)
            {
                var root = Field(panel, "<Panel>k__BackingField") as Image;
                if (root == null || scroll.viewport == null || scroll.content == null ||
                    !scroll.transform.IsChildOf(root.transform) || !scroll.content.IsChildOf(scroll.viewport) ||
                    !scroll.vertical || scroll.movementType != ScrollRect.MovementType.Clamped ||
                    ListItems(panel).Values.Cast<Image>().Any(x => x == null || x.transform.parent != scroll.content))
                    throw new UiCommandException("unsupported_layout", "Unexpected native selection-list geometry");
            }
            if (cmd.action == "scroll")
            {
                var position = Number(cmd, 0, 1);
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = position;
            }
            int? first = null, count = null;
            if (category == "main")
            {
                var list = Field(m, "VirtualList");
                first = (int)Field(list, "_lastItemsAboveViewRect");
                int cached = ((IList)Field(list, "_cachedEntries")).Count;
                count = Math.Max(0, Math.Min(cached, NativeRows(m).Count - first.Value));
            }
            if (panel != null)
            {
                // Measure actual clipped native rows, not just the normalized setter.
                var viewport = scroll.viewport;
                var content = scroll.content;
                var root = Field(panel, "<Panel>k__BackingField") as Image;
                if (root == null || viewport == null || content == null ||
                    !scroll.transform.IsChildOf(root.transform) ||
                    !content.IsChildOf(viewport) || !scroll.vertical ||
                    scroll.movementType != ScrollRect.MovementType.Clamped)
                    throw new UiCommandException("unsupported_layout", "Unexpected native selection-list geometry");
                var entries = ListItems(panel);
                var visible = new List<KeyValuePair<int, string>>();
                int activeRows = 0;
                var corners = new Vector3[4];
                foreach (string name in entries.Keys)
                {
                    var image = entries[name] as Image;
                    if (image == null || image.transform.parent != content)
                        throw new UiCommandException("unsupported_layout", "Native selection-list entry owner changed");
                    if (!image.gameObject.activeInHierarchy) continue;
                    activeRows++;
                    image.rectTransform.GetWorldCorners(corners);
                    float low = float.PositiveInfinity, high = float.NegativeInfinity;
                    foreach (var corner in corners)
                    {
                        float y = viewport.InverseTransformPoint(corner).y;
                        low = Mathf.Min(low, y);
                        high = Mathf.Max(high, y);
                    }
                    if (high > viewport.rect.yMin + 0.01f && low < viewport.rect.yMax - 0.01f)
                        visible.Add(new KeyValuePair<int, string>(image.transform.GetSiblingIndex(), name));
                }
                visible.Sort((a, b) => a.Key.CompareTo(b.Key));
                return new { category, position = scroll.verticalNormalizedPosition, firstRow = visible.Count == 0 ? (int?)null : visible[0].Key,
                    renderedCount = visible.Count, activeRows, contentHeight = content.rect.height,
                    viewportHeight = viewport.rect.height, contentY = content.anchoredPosition.y,
                    overflow = Mathf.Max(0, content.rect.height - viewport.rect.height),
                    firstVisible = visible.Count == 0 ? null : visible[0].Value,
                    lastVisible = visible.Count == 0 ? null : visible[visible.Count - 1].Value };
            }
            return new { category, position = scroll.verticalNormalizedPosition, firstRow = first, renderedCount = count };
        }

        private static FieldInfo FindField(Type t, string name, BindingFlags flags)
        {
            while (t != null)
            {
                var f = t.GetField(name, flags | BindingFlags.DeclaredOnly);
                if (f != null) return f;
                t = t.BaseType;
            }
            throw new UiCommandException("unsupported_layout", "Missing native field: " + name);
        }
        private static object Field(object target, string name) { return FindField(target.GetType(), name, I).GetValue(target); }
        private static object StaticField(object m, string name) { return FindField(UiType(m), name, S).GetValue(null); }
        private static object Get(object target, string name)
        {
            var p = target.GetType().GetProperty(name, I);
            if (p == null) throw new UiCommandException("unsupported_layout", "Missing native property: " + name);
            return p.GetValue(target, null);
        }
        private static object Call(object target, string name, Type[] types = null, object[] args = null)
        {
            var method = target.GetType().GetMethod(name, I, null, types ?? Type.EmptyTypes, null);
            if (method == null) throw new UiCommandException("unsupported_layout", "Missing native method: " + name);
            return method.Invoke(target, args ?? new object[0]);
        }
    }
}
