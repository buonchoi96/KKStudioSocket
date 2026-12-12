using System;
using System.Linq;
using System.Collections;
using HarmonyLib;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Native hotkey action, with exact selection and homogeneous active layer guards.
    internal sealed class ItemLayerEditUiAdapter : IUiAdapter
    {
        private const string Guid = "keelhauled.itemlayeredit";
        private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly string[] Actions = { "state", "shortcut", "readItem", "select", "setLayer", "toggleLayer", "selectItems", "readItems", "setLayers", "toggleLayers" };
        public string Id { get { return "itemLayerEdit"; } }

        private static bool _fixInstalled;
        internal static void InstallPersistenceFix()
        {
            if (_fixInstalled) return;
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null ||
                info.Metadata.Version.ToString() != "1.1.3.1") return;
            try
            {
                var type = info.Instance.GetType().Assembly.GetType("ItemLayerEdit.Koikatu.SceneDataController");
                var method = type == null ? null : type.GetMethod("OnSceneSave", Instance, null, Type.EmptyTypes, null);
                if (method == null || method.DeclaringType != type) throw new InvalidOperationException("Unexpected scene save ABI");
                var postfix = typeof(ItemLayerEditUiAdapter).GetMethod("ClearStaleLayerData", Static);
                new Harmony("KKStudioSocket.ItemLayerEditPersistence").Patch(method, postfix: new HarmonyMethod(postfix));
                _fixInstalled = true;
                KKStudioSocketPlugin.Logger.LogInfo("Installed Item Layer Edit 1.1.3.1 empty-save compatibility fix");
            }
            catch (Exception e)
            {
                KKStudioSocketPlugin.Logger.LogWarning("Item Layer Edit persistence fix unavailable: " + e.GetBaseException().Message);
            }
        }
        private static void ClearStaleLayerData(object __instance)
        {
            // Native OnSceneSave skips SetExtendedData when no changed layers remain.
            // Only remove its own stale SavedLayers record when the native live override set is empty.
            try
            {
                var type = __instance.GetType();
                var baseType = type.BaseType;
                var id = baseType.GetProperty("ExtendedDataId", Instance);
                if (id == null || (string)id.GetValue(__instance, null) != Guid) return;
                var recordType = type.Assembly.GetType("ItemLayerEdit.Koikatu.LayerDataContainer");
                var baseline = recordType == null ? null : recordType.GetField("DefaultLayer", Instance);
                if (baseline == null || Studio.Studio.Instance == null) return;
                foreach (var item in Studio.Studio.Instance.dicObjectCtrl.Values.OfType<Studio.OCIItem>())
                {
                    if (item.objectItem == null) return;
                    var record = item.objectItem.GetComponent(recordType);
                    if (record != null && (int)baseline.GetValue(record) != item.objectItem.layer) return;
                }
                var get = baseType.GetMethod("GetExtendedData", Instance, null, Type.EmptyTypes, null);
                if (get == null) return;
                var data = get.Invoke(__instance, null);
                if (data == null) return;
                var f = data.GetType().GetField("data", Instance);
                var records = f == null ? null : f.GetValue(data) as IDictionary;
                if (records == null || !records.Contains("SavedLayers")) return;
                var set = baseType.GetMethod("SetExtendedData", Instance, null, new[] { data.GetType() }, null);
                if (set == null) return;
                records.Remove("SavedLayers");
                set.Invoke(__instance, new[] { records.Count == 0 ? null : data });
                KKStudioSocketPlugin.Logger.LogInfo("Cleared stale Item Layer Edit SavedLayers record");
            }
            catch (Exception e)
            {
                KKStudioSocketPlugin.Logger.LogWarning("Item Layer Edit empty-save fix failed: " + e.GetBaseException().Message);
            }
        }

        private static BaseUnityPlugin Manager()
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "Item Layer Edit is not loaded");
            var p = info.Instance;
            if (p.GetType().FullName != "ItemLayerEdit.Koikatu.ItemLayerEdit" || info.Metadata.Version.ToString() != "1.1.3.1")
                throw new UiCommandException("unsupported_version", "Expected Item Layer Edit 1.1.3.1");
            if (!p.enabled) throw new UiCommandException("plugin_disabled", "Plugin disabled");
            var hotkey = p.GetType().GetProperty("ChangeLayer", Instance);
            if (hotkey == null || hotkey.GetValue(p, null) == null)
                throw new UiCommandException("plugin_not_ready", "Native hotkey not initialized");
            return p;
        }
        private static MethodInfo Method(object p, string name, Type[] args)
        {
            var method = p.GetType().GetMethod(name, Static, null, args, null);
            if (method == null) throw new UiCommandException("unsupported_layout", "Missing native method " + name);
            return method;
        }
        public object Describe()
        {
            try
            {
                var p = Manager();
                Method(p, "SetSelectedObjectLayer", new[] { typeof(int) });
                Method(p, "GetSelectedObjectLayer", Type.EmptyTypes);
                return new { id = Id, guid = Guid, available = true, actions = Actions };
            }
            catch (UiCommandException e) { return new { id = Id, guid = Guid, available = false, code = e.Code }; }
        }
        private static Studio.OCIItem Item(UiCommand cmd)
        {
            if (!cmd.objectId.HasValue) throw new UiCommandException("invalid_object", "Specify exact objectId");
            Studio.ObjectCtrlInfo o;
            if (!Studio.Studio.Instance.dicObjectCtrl.TryGetValue(cmd.objectId.Value, out o))
                throw new UiCommandException("object_not_found", "Object not found");
            var item = o as Studio.OCIItem;
            if (item == null || item.objectItem == null || item.treeNodeObject == null || item.treeNodeObject.parent != null)
                throw new UiCommandException("unsupported_object", "Expected independent ordinary item");
            return item;
        }
        private static object ReadItem(object p, Studio.OCIItem item)
        {
            var go = item.objectItem;
            var containerType = p.GetType().Assembly.GetType("ItemLayerEdit.Koikatu.LayerDataContainer");
            if (containerType == null) throw new UiCommandException("unsupported_layout", "Native layer record type missing");
            var c = go.GetComponent(containerType);
            int? baseline = c == null ? (int?)null : (int)containerType.GetField("DefaultLayer", Instance).GetValue(c);
            var nodes = go.GetComponentsInChildren<Transform>();
            var layers = nodes.GroupBy(t => t.gameObject.layer).OrderBy(g => g.Key)
                .Select(g => new { layer = g.Key, count = g.Count() }).ToArray();
            return new { objectId = item.objectInfo.dicKey, layer = go.layer, defaultLayer = baseline,
                overridden = baseline.HasValue && baseline.Value != go.layer, activeNodes = nodes.Length, layers,
                writable = (go.layer == 10 || go.layer == 11) && nodes.All(t => t.gameObject.layer == go.layer) };
        }
        private static object Shortcut(object p)
        {
            var property = p.GetType().GetProperty("ChangeLayer", Instance);
            var entry = property == null ? null : property.GetValue(p, null) as ConfigEntry<KeyboardShortcut>;
            if (entry == null || entry.Definition.Section != "General" || entry.Definition.Key != "Change layer")
                throw new UiCommandException("unsupported_layout", "Native Item Layer Edit shortcut unavailable");
            var value = entry.Value;
            return new { mainKey = value.MainKey.ToString(), modifiers = value.Modifiers.Select(k => k.ToString()).ToArray(),
                serialized = value.Serialize(), display = value.ToString() };
        }
        private static object State(object p)
        {
            var selected = Studio.Studio.GetSelectObjectCtrl();
            return new { selectedIds = selected.Select(o => o.objectInfo.dicKey).ToArray(),
                layer = (int)Method(p, "GetSelectedObjectLayer", Type.EmptyTypes).Invoke(null, null) };
        }
        private static bool ReviewedMultiItem(Studio.OCIItem item)
        {
            int g=item.itemInfo.group,c=item.itemInfo.category,id=item.itemInfo.no;
            if(g==0&&c==0&&id==1)return true;
#if KK
            string asset=null;
            if(g==1&&c==6&&id==656)asset="o_koi_stu_yuka_00_01";
            else if(g==2&&c==12&&id==58)asset="p_koi_stu_table00_00";
            if(asset==null)return false;
            var catalog=global::Studio.Info.Instance.dicItemLoadInfo;
            if(catalog==null||!catalog.ContainsKey(g)||!catalog[g].ContainsKey(c)||!catalog[g][c].ContainsKey(id))return false;
            var info=catalog[g][c][id];
            return info!=null&&info.manifest=="studio00"&&info.bundlePath=="studio/00.unity3d"&&info.fileName==asset;
#else
            return false;
#endif
        }
        private static Studio.OCIItem[] Items(UiCommand cmd)
        {
            var ids=cmd.objectIds;
            if(cmd.objectId.HasValue||ids==null||ids.Length<2||ids.Length>32||ids.Distinct().Count()!=ids.Length)
                throw new UiCommandException("invalid_value","Expected 2..32 unique current root IDs");
            var studio=Studio.Studio.Instance;
            return ids.Select(id=>{
                var item=Item(new UiCommand{objectId=id});
                if(!ReviewedMultiItem(item))
                    throw new UiCommandException("unsupported_object","Multi-item requires exact reviewed stock identities");
                if(item.guideObject==null||item.guideObject.transformTarget==null||item.treeNodeObject.childCount!=0)
                    throw new UiCommandException("unsupported_object","Independent leaf items required");
                if(studio.dicObjectCtrl.Values.Any(o=>o!=item&&o.guideObject!=null&&o.guideObject.transformTarget!=null&&
                    o.guideObject.transformTarget.IsChildOf(item.guideObject.transformTarget)))
                    throw new UiCommandException("unsupported_object","Overlapping scene hierarchy");
                return item;
            }).ToArray();
        }
        private static object Multiple(object p,UiCommand cmd)
        {
            var items=Items(cmd);var tree=Studio.Studio.Instance.m_TreeNodeCtrl;
            if(cmd.action=="selectItems")
            {
                if(items.Any(i=>i.treeNodeObject.imageSelect==null)||tree.selectNodes.Any(n=>n==null||n.imageSelect==null))
                    throw new UiCommandException("selection_not_ready","Native tree not ready");
                tree.SelectSingle(items[0].treeNodeObject,false);
                foreach(var item in items.Skip(1))tree.AddSelectNode(item.treeNodeObject,true);
                var actual=Studio.Studio.GetSelectObjectCtrl();
                if(actual.Length!=items.Length||items.Any(i=>!actual.Contains(i)))
                    throw new UiCommandException("unexpected_readback","Native selection mismatch");
                return State(p);
            }
            if(cmd.action=="readItems")return new{items=items.Select(i=>ReadItem(p,i)).ToArray()};
            var selected=Studio.Studio.GetSelectObjectCtrl();
            if(selected.Length!=items.Length||items.Any(i=>!selected.Contains(i)))
                throw new UiCommandException("selection_mismatch","Exact multi-item selection required");
            if(items.Any(item=>item.objectItem.layer!=10&&item.objectItem.layer!=11||
                item.objectItem.GetComponentsInChildren<Transform>().Any(t=>t.gameObject.layer!=item.objectItem.layer)))
                throw new UiCommandException("unsupported_layer","Each item must have homogeneous active map/character layers");
            int destination;
            if(cmd.action=="toggleLayers")
            {
                if(items.Select(i=>i.objectItem.layer).Distinct().Count()!=1)
                    throw new UiCommandException("mixed_layers","Select one common layer for native toggle");
                destination=items[0].objectItem.layer==10?11:10;
            }
            else
            {
                if(cmd.number!=10&&cmd.number!=11)throw new UiCommandException("invalid_value","Layer must be 10 or 11");
                destination=(int)cmd.number.Value;
            }
            if(items.Any(i=>i.objectItem.layer!=destination))
                Method(p,"SetSelectedObjectLayer",new[]{typeof(int)}).Invoke(null,new object[]{destination});
            if(items.Any(i=>i.objectItem.layer!=destination||i.objectItem.GetComponentsInChildren<Transform>().Any(t=>t.gameObject.layer!=destination)))
                throw new UiCommandException("unexpected_readback","Native multi-layer readback mismatch");
            return new{items=items.Select(i=>ReadItem(p,i)).ToArray()};
        }
        public object Execute(UiCommand cmd)
        {
            var p = Manager();
            if (cmd.action == "state") return State(p);
            if (cmd.action == "shortcut") return Shortcut(p);
            if(new[]{"selectItems","readItems","setLayers","toggleLayers"}.Contains(cmd.action))return Multiple(p,cmd);
            var item = Item(cmd);
            if (cmd.action == "readItem") return ReadItem(p, item);
            if (cmd.action == "select")
            {
                var tree = Studio.Studio.Instance.m_TreeNodeCtrl;
                if (item.treeNodeObject.imageSelect == null || tree.selectNodes.Any(n => n == null || n.imageSelect == null))
                    throw new UiCommandException("selection_not_ready", "Native selection is not ready");
                tree.SelectSingle(item.treeNodeObject, false);
                return State(p);
            }
            if (cmd.action != "setLayer" && cmd.action != "toggleLayer")
                throw new UiCommandException("unknown_action", "Unknown Item Layer Edit action");
            var selected = Studio.Studio.GetSelectObjectCtrl();
            if (selected.Length != 1 || !ReferenceEquals(selected[0], item))
                throw new UiCommandException("selection_mismatch", "Select exactly the requested item first");
            int current = (int)Method(p, "GetSelectedObjectLayer", Type.EmptyTypes).Invoke(null, null);
            if ((current != 10 && current != 11) || item.objectItem.layer != current ||
                item.objectItem.GetComponentsInChildren<Transform>().Any(t => t.gameObject.layer != current))
                throw new UiCommandException("unsupported_layer", "Only homogeneous active character/map layers supported");
            int destination;
            if (cmd.action == "toggleLayer") destination = current == 10 ? 11 : 10;
            else
            {
                if (!cmd.number.HasValue || (cmd.number.Value != 10 && cmd.number.Value != 11))
                    throw new UiCommandException("invalid_value", "Layer must be 10 or 11");
                destination = (int)cmd.number.Value;
            }
            if (current != destination) Method(p, "SetSelectedObjectLayer", new[] { typeof(int) }).Invoke(null, new object[] { destination });
            if (item.objectItem.layer != destination ||
                item.objectItem.GetComponentsInChildren<Transform>().Any(t => t.gameObject.layer != destination))
                throw new UiCommandException("unexpected_readback", "Native layer update failed");
            return ReadItem(p, item);
        }
    }
}
