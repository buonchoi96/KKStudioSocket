using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;
using Studio;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeWorkspaceUiAdapter
    {
#if KK
        private static readonly string[] ToolbarKinds = { "Parent", "Remove", "Copy", "Duplicate", "Delete", "Close" };
        private static WorkspaceCtrl ToolbarController()
        {
            var s = StudioInstance();
            var c = s.m_WorkspaceCtrl;
            if (c == null || !object.ReferenceEquals(Field(c, "treeNodeCtrl"), s.treeNodeCtrl))
                throw new UiCommandException("unsupported_layout", "Native workspace toolbar controller mismatch");
            return c;
        }
        private static object ToolbarField(object obj, string name)
        {
            for (var t = obj == null ? null : obj.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(obj);
            }
            throw new UiCommandException("unsupported_layout", "Missing native toolbar field " + name);
        }
        private static bool ToolbarBinding(WorkspaceCtrl c, Button b, string kind)
        {
            if (b == null) return false;
            var calls = ToolbarField(ToolbarField(b.onClick, "m_Calls"), "m_RuntimeCalls") as IList;
            if (calls == null) return false;
            int count = 0;
            foreach (var inv in calls)
            {
                if (inv == null || inv.GetType().FullName != "UnityEngine.Events.InvokableCall") continue;
                var cb = ToolbarField(inv, "Delegate") as Delegate;
                if (cb == null) continue;
                count += cb.GetInvocationList().Count(d => object.ReferenceEquals(d.Target, c) &&
                    d.Method.DeclaringType == typeof(WorkspaceCtrl) && d.Method.Name == "OnClick" + kind &&
                    d.Method.GetParameters().Length == 0);
            }
            return count == 1;
        }
        private static ObjectCtrlInfo[] ToolbarSelection()
        {
            var s = StudioInstance();
            return s.treeNodeCtrl.selectNodes.Select(n => {
                ObjectCtrlInfo o;
                if (n == null || !s.dicInfo.TryGetValue(n, out o) || o == null || !object.ReferenceEquals(o.treeNodeObject, n))
                    throw new UiCommandException("selection_mismatch", "Unresolved native selection node");
                return o;
            }).ToArray();
        }
        private static int[] ToolbarGuideIds()
        {
            if (GuideObjectManager.Instance == null) throw new UiCommandException("plugin_not_ready", "Native guides unavailable");
            return (GuideObjectManager.Instance.selectObjects ?? new GuideObject[0]).Where(g => g != null).Select(g => g.dicKey).ToArray();
        }
        private sealed class ToolbarWindow
        {
            public Canvas canvas;
            public Image image;
            public Sprite[] sprites;
            public bool flag;
            public Button reopen;
            public bool Visible { get { return flag && canvas.enabled && canvas.gameObject.activeInHierarchy; } }
            public int SpriteIndex { get { return Array.IndexOf(sprites, image.sprite); } }
            public bool Consistent { get { return flag == canvas.enabled && SpriteIndex == (flag ? 0 : 1); } }
        }
        private static bool ToolbarReopenBinding(Button b, global::StudioScene scene)
        {
            if (b == null) return false;
            var e = b.onClick;
            var calls = ToolbarField(ToolbarField(e, "m_PersistentCalls"), "m_Calls") as IList;
            if (calls == null || calls.Count != e.GetPersistentEventCount()) return false;
            int count = 0;
            for (int i = 0; i < calls.Count; i++)
            {
                if (e.GetPersistentTarget(i) != scene || e.GetPersistentMethodName(i) != "OnClickDraw") continue;
                var call = calls[i];
                if (ToolbarField(call, "m_Mode").ToString() == "Int" &&
                    (int)ToolbarField(ToolbarField(call, "m_Arguments"), "m_IntArgument") == 1) count++;
            }
            return count == 1;
        }
        private static ToolbarWindow ReadToolbarWindow(WorkspaceCtrl c)
        {
            var scene = ToolbarField(c, "studioScene") as global::StudioScene;
            ToolbarRequire(scene != null, "unsupported_layout", "Native StudioScene missing");
            var draw = ToolbarField(scene, "drawInfo");
            var canvas = ToolbarField(draw, "canvasList") as Canvas;
            var image = ToolbarField(draw, "imageWork") as Image;
            var sprites = ToolbarField(draw, "spriteWork") as Sprite[];
            var flags = ToolbarField(StudioInstance().workInfo, "visibleFlags") as bool[];
            ToolbarRequire(canvas != null && image != null && sprites != null && sprites.Length >= 2 && sprites[0] != null && sprites[1] != null && flags != null && flags.Length > 1,
                "unsupported_layout", "Native workspace draw state missing");
            // The exact image and its ancestors identify the native toggle. Never guess by label.
            var candidates = image.GetComponentsInParent<Button>(true).Where(b => ToolbarReopenBinding(b, scene)).Distinct().ToArray();
            return new ToolbarWindow { canvas = canvas, image = image, sprites = sprites, flag = flags[1], reopen = candidates.Length == 1 ? candidates[0] : null };
        }
        private static object ToolbarVisibilityState(ToolbarWindow w)
        {
            var b = w.reopen;
            return new { flag = w.flag, canvasEnabled = w.canvas.enabled, canvasActive = w.canvas.gameObject.activeInHierarchy,
                spriteIndex = w.SpriteIndex, consistent = w.Consistent, visible = w.Visible,
                reopen = new { row = b == null ? 0 : b.GetInstanceID(), name = b == null ? null : b.gameObject.name,
                    bound = b != null, enabled = b != null && b.gameObject.activeInHierarchy && b.IsInteractable() } };
        }
        private static void ToolbarBusyGuard()
        {
            var s = StudioInstance();
            ToolbarRequire(!StudioSaveLoadApi.LoadInProgress && !StudioSaveLoadApi.ImportInProgress &&
                !new[] { "StudioExit", "StudioCheck", "StudioSceneLoad", "StudioNotification" }.Any(SceneLoaded) &&
                !s.colorPalette.visible && !global::Studio.Map.Instance.isLoading, "busy", "Finish the current Studio operation");
        }
        private static object SetToolbarVisible(UiCommand cmd)
        {
            ToolbarBusyGuard();
            var c = ToolbarController();
            var w = ReadToolbarWindow(c);
            ToolbarRequire(cmd.value.HasValue && cmd.number == (w.flag ? 1 : 0) && w.Consistent && w.canvas.gameObject.activeInHierarchy,
                "selection_mismatch", "Use exact observed workspace visibility flag and a desired boolean");
            ToolbarRequire(w.reopen != null, "unsupported_layout", "Exact native workspace reopen binding unavailable");
            var close = ToolbarField(c, "buttonClose") as Button;
            var b = cmd.value.Value ? w.reopen : close;
            ToolbarRequire(b != null && cmd.row == b.GetInstanceID() && cmd.name == b.gameObject.name &&
                (cmd.value.Value || ToolbarBinding(c, b, "Close")), "selection_mismatch", "Use exact live visibility button identity");
            if (cmd.value.Value != w.flag)
            {
                ToolbarRequire(b.gameObject.activeInHierarchy && b.IsInteractable(), "control_disabled", "Native visibility button disabled");
                var before = CurrentIds();
                var selection = ToolbarSelection().Select(o => o.objectInfo.dicKey).ToArray();
                var guides = ToolbarGuideIds();
                b.onClick.Invoke();
                w = ReadToolbarWindow(c);
                ToolbarRequire(w.flag == cmd.value.Value && w.Consistent && w.Visible == cmd.value.Value &&
                    before.SequenceEqual(CurrentIds()) && selection.SequenceEqual(ToolbarSelection().Select(o => o.objectInfo.dicKey)) && guides.SequenceEqual(ToolbarGuideIds()),
                    "unexpected_readback", "Native workspace visibility or selection readback mismatch; re-query before retry");
            }
            return ToolbarState();
        }
        private static object ToolbarState()
        {
            var c = ToolbarController();
            var w = ReadToolbarWindow(c);
            return new {
                objectIds = ToolbarSelection().Select(o => o.objectInfo.dicKey).ToArray(),
                guideIds = ToolbarGuideIds(), visible = w.Visible, visibility = ToolbarVisibilityState(w),
                buttons = ToolbarKinds.Select(k => {
                    var b = Field(c, "button" + k) as Button;
                    return new { option = k.ToLowerInvariant(), row = b == null ? 0 : b.GetInstanceID(),
                        name = b == null ? null : b.gameObject.name, bound = ToolbarBinding(c, b, k),
                        enabled = w.Visible && b != null && b.gameObject.activeInHierarchy && b.IsInteractable(),
                        supported = k != "Close" || w.reopen != null };
                }).ToArray()
            };
        }
        private static bool ToolbarCube(ObjectCtrlInfo o)
        {
            var i = o as OCIItem;
            return i != null && i.itemInfo.group == 0 && i.itemInfo.category == 0 && i.itemInfo.no == 1 &&
                i.treeNodeObject.childCount == 0 && i.guideObject != null && i.guideObject.transformTarget != null &&
                i.objectItem != null;
        }
        private static bool ToolbarFolder(ObjectCtrlInfo o)
        {
            var f = o as OCIFolder;
            return f != null && f.treeNodeObject.parent == null && f.objectItem != null &&
                f.objectItem.GetComponent<BoxCollider>() == null && f.treeNodeObject.enableAddChild;
        }
        private static void ToolbarRequire(bool ok, string code, string msg)
        {
            if (!ok) throw new UiCommandException(code, msg);
        }
        private static Vector3[] ToolbarAmount(ObjectCtrlInfo o)
        {
            var a = o.objectInfo.changeAmount;
            return new[] { a.pos, a.rot, a.scale };
        }
        private static bool ToolbarNear(Vector3 a, Vector3 b) { return (a - b).sqrMagnitude < 0.0001f; }
        private static bool ToolbarSameAmount(Vector3[] a, Vector3[] b)
        { return a.Length == b.Length && a.Select((v, i) => ToolbarNear(v, b[i])).All(x => x); }
        private static object InvokeToolbar(UiCommand cmd)
        {
            var s = StudioInstance();
            ToolbarBusyGuard();
            var kind = ToolbarKinds.SingleOrDefault(k => k.ToLowerInvariant() == cmd.option);
            ToolbarRequire(kind != null && kind != "Close", "invalid_value", "Use a supported toolbar option");
            var c = ToolbarController();
            ToolbarRequire(ReadToolbarWindow(c).Visible, "control_disabled", "Native workspace is hidden");
            var button = Field(c, "button" + kind) as Button;
            ToolbarRequire(button != null && cmd.row == button.GetInstanceID() && cmd.name == button.gameObject.name &&
                ToolbarBinding(c, button, kind), "selection_mismatch", "Use exact live native toolbar button identity");
            var selected = ToolbarSelection();
            var ids = selected.Select(o => o.objectInfo.dicKey).ToArray();
            var before = CurrentIds();
            ToolbarRequire(cmd.value == true && !cmd.objectId.HasValue && cmd.selectionIds != null &&
                cmd.selectionIds.Length > 0 && cmd.selectionIds.Length <= 32 && cmd.selectionIds.Distinct().Count() == cmd.selectionIds.Length &&
                cmd.selectionIds.SequenceEqual(ids) && SameIds(cmd.objectIds, before) &&
                ToolbarGuideIds().OrderBy(i => i).SequenceEqual(ids.OrderBy(i => i)),
                "selection_mismatch", "Confirm exact ordered native selection, guide set and complete scene IDs");
            ToolbarRequire(button.gameObject.activeInHierarchy && button.IsInteractable(), "control_disabled", "Native toolbar button disabled");
            if (kind == "Parent")
                ToolbarRequire(selected.Length >= 2 && ToolbarFolder(selected[0]) && selected.Skip(1).All(o => ToolbarCube(o) && o.treeNodeObject.parent == null && o.treeNodeObject.enableChangeParent),
                    "unsupported_object", "Parent requires ordinary root folder first and root stock cube leaves");
            else if (kind == "Remove")
                ToolbarRequire(selected.All(o => ToolbarCube(o) && o.treeNodeObject.parent != null && o.treeNodeObject.enableChangeParent && s.dicInfo.ContainsKey(o.treeNodeObject.parent) && ToolbarFolder(s.dicInfo[o.treeNodeObject.parent])),
                    "unsupported_object", "Remove requires stock cube leaves under ordinary root folders");
            else
                ToolbarRequire(selected.All(o => ToolbarCube(o) && o.treeNodeObject.parent == null) &&
                    (kind == "Copy" ? selected.Length >= 2 : selected.Length == 1), "unsupported_object", "Use supported independent stock cube selection");
            var objects = before.Select(id => s.dicObjectCtrl[id]).ToArray();
            var amounts = selected.Select(ToolbarAmount).ToArray();
            var amount = amounts[0];
            button.onClick.Invoke();
            var after = CurrentIds();
            var added = after.Except(before).ToArray();
            var removed = before.Except(after).ToArray();
            ToolbarRequire(before.Select((id, i) => removed.Contains(id) || object.ReferenceEquals(objects[i], s.dicObjectCtrl[id])).All(x => x),
                "unexpected_readback", "Existing scene object identity changed");
            ToolbarRequire(kind == "Duplicate" ? added.Length == 1 && removed.Length == 0 :
                kind == "Delete" ? added.Length == 0 && removed.SequenceEqual(ids) : added.Length == 0 && removed.Length == 0,
                "unexpected_readback", "Native toolbar scene delta differs; re-query scene before any retry");
            if (kind == "Parent" || kind == "Remove")
            {
                var target = kind == "Parent" ? selected[0].treeNodeObject : null;
                int start = kind == "Parent" ? 1 : 0;
                ToolbarRequire(selected.Skip(start).All(o => o.treeNodeObject.parent == target), "unexpected_readback", "Native parent readback mismatch");
            }
            if (kind == "Copy")
                ToolbarRequire(selected.Select((o, i) => {
                    var read = ToolbarAmount(o);
                    return ToolbarNear(amount[0], read[0]) && ToolbarNear(amount[1], read[1]) && ToolbarNear(amounts[i][2], read[2]);
                }).All(x => x), "unexpected_readback", "Native copy position/rotation or unchanged scale readback mismatch");
            if (kind == "Duplicate")
            {
                var clone = s.dicObjectCtrl[added[0]];
                ToolbarRequire(ToolbarCube(clone) && clone.treeNodeObject.parent == null && ToolbarSameAmount(amount, ToolbarAmount(clone)) && ToolbarSameAmount(amount, ToolbarAmount(selected[0])),
                    "unexpected_readback", "Native duplicate identity/transform mismatch");
            }
            return new { option = cmd.option, addedIds = added, removedIds = removed, state = ToolbarState() };
        }
#endif
    }
}