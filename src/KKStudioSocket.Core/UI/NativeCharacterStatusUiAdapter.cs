using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KKStudioSocket.Models.Requests;
using UnityEngine;
using UnityEngine.UI;
#if KK
using Studio;
using UnityEngine.SceneManagement;
using KKAPI.Studio.SaveLoad;
#endif

namespace KKStudioSocket.UI
{
    // Exact native character status controller, with no arbitrary reflection commands.
    internal sealed partial class NativeCharacterStatusUiAdapter : IUiAdapter
    {
        public string Id { get { return "nativeCharacterStatus"; } }
        public object Describe()
        {
#if KK
            return new { id = Id, available = global::Studio.Studio.Instance != null,
                actions = new[] { "roots", "openStatus", "state", "details", "stockSockState", "setStockSockState", "accessoryVisibility", "setAccessoryVisibility", "setTearsLevel", "setCheekRate", "setSection", "setChoice", "registrationRoots", "openRegistrationRoot", "openPoseRegistration", "voiceState", "changeVoice", "registrationState", "setRegistrationName", "closeRegistration", "registrationCatalog", "selectRegistration", "saveVoiceRegistration", "voiceMetadata", "registrationSelected", "loadVoiceRegistration", "importVoiceRegistration", "beginRegistrationDelete", "registrationDeleteState", "resolveRegistrationDelete", "voiceRows", "changeVoiceRow", "poseFolders", "navigatePoseFolder", "poseModel", "savePoseRegistration", "loadPoseRegistration", "poseLoadAbi", "openIKPanel", "ikState", "setIKToggle", "openAnimationPanel", "animationSpeedState", "setAnimationSpeed", "poseLoadReadback", "openFKPanel", "fkState", "setFKToggle" } };
#else
            return new { id = Id, available = false, code = "unsupported_game" };
#endif
        }

        public object Execute(UiCommand cmd)
        {
#if KK
            if(cmd.action=="registrationDeleteState")return RegistrationDeleteState(cmd);
            if(cmd.action=="resolveRegistrationDelete")return ResolveRegistrationDelete(cmd);
            if(pendingRegistrationDelete!=null)
            {
                RegistrationDeleteState(cmd);
                Require(pendingRegistrationDelete==null,"busy","Resolve pending native registration confirmation first");
            }
            var ctrl = Controller(cmd);
            switch (cmd.action)
            {
                case "roots": return Roots(ctrl);
                case "openStatus": GuardMutation(); return OpenStatus(ctrl, cmd);
                case "state": return Status(ctrl);
                case "details": return DetailsState(ctrl);
                case "stockSockState": return StockSockState(ctrl,cmd,false);
                case "setStockSockState": GuardMutation(); return StockSockState(ctrl,cmd,true);
                case "accessoryVisibility": return ReviewedAccessoryVisibility(ctrl,cmd,false);
                case "setAccessoryVisibility": GuardMutation(); return ReviewedAccessoryVisibility(ctrl,cmd,true);
                case "setTearsLevel": GuardMutation(); return SetTearsLevel(ctrl, cmd);
                case "setCheekRate": GuardMutation(); return SetCheekRate(ctrl, cmd);
                case "setSection": GuardMutation(); return SetSection(ctrl, cmd);
                case "setChoice": GuardMutation(); return SetChoice(ctrl, cmd);
                case "registrationRoots": return RegistrationRoots(ctrl);
                case "openRegistrationRoot": GuardMutation(); return OpenRegistrationRoot(ctrl, cmd);
                case "openPoseRegistration": GuardMutation(); return OpenPoseRegistration(ctrl, cmd);
                case "voiceState": return VoiceState(ctrl);
                case "changeVoice": GuardMutation(); return ChangeVoice(ctrl, cmd);
                case "registrationState": return RegistrationState(ctrl, cmd.option);
                case "setRegistrationName": GuardMutation(); return SetRegistrationName(ctrl, cmd);
                case "closeRegistration": GuardMutation(); return CloseRegistration(ctrl, cmd);
                case "registrationCatalog": return RegistrationCatalog(ctrl, cmd);
                case "selectRegistration": GuardMutation(); return SelectRegistration(ctrl, cmd);
                case "saveVoiceRegistration": GuardMutation(); return SaveVoiceRegistration(ctrl, cmd);
                case "voiceMetadata": return VoiceMetadata(ctrl,cmd);
                case "voiceRows": return VoiceRows(ctrl,cmd);
                case "changeVoiceRow": GuardMutation(); return ChangeVoiceRow(ctrl,cmd);
                case "poseFolders": return PoseFolders(ctrl,cmd);
                case "navigatePoseFolder": GuardMutation(); return NavigatePoseFolder(ctrl,cmd);
                case "poseModel": return PoseModelState(ctrl);
                case "savePoseRegistration": GuardMutation(); return SavePoseRegistration(ctrl,cmd);
                case "loadPoseRegistration": GuardMutation(); return LoadPoseRegistration(ctrl,cmd);
                case "poseLoadAbi": return PoseLoadAbi(ctrl);
                case "openIKPanel": GuardMutation(); return OpenIKPanel(ctrl,cmd);
                case "ikState": return IKState(ctrl);
                case "setIKToggle": GuardMutation(); return SetIKToggle(ctrl,cmd);
                case "openFKPanel": GuardMutation(); return OpenFKPanel(ctrl,cmd);
                case "fkState": return FKState(ctrl);
                case "setFKToggle": GuardMutation(); return SetFKToggle(ctrl,cmd);
                case "openAnimationPanel": GuardMutation(); return OpenAnimationPanel(ctrl,cmd);
                case "animationSpeedState": return AnimationSpeedState(ctrl);
                case "setAnimationSpeed": GuardMutation(); return SetAnimationSpeed(ctrl,cmd);
                case "poseLoadReadback": return PoseLoadReadback(ctrl,cmd);
                case "registrationSelected": return RegistrationSelected(ctrl,cmd);
                case "loadVoiceRegistration": GuardMutation(); return ApplyVoiceRegistration(ctrl,cmd,false);
                case "importVoiceRegistration": GuardMutation(); return ApplyVoiceRegistration(ctrl,cmd,true);
                case "beginRegistrationDelete": GuardMutation(); return BeginRegistrationDelete(ctrl,cmd);
                default: throw new UiCommandException("unknown_action", "Use ui discover");
            }
#else
            throw new UiCommandException("unsupported_game", "Character status ABI is not verified for this game");
#endif
        }

#if KK
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private static readonly string[] Sections = { "clothingDetailsInfo", "accessoriesInfo", "liquidInfo", "otherInfo" };

        private static object Field(object obj, string name)
        {
            if (obj != null)
                for (var t = obj.GetType(); t != null; t = t.BaseType)
                {
                    var f = t.GetField(name, Flags);
                    if (f != null) return f.GetValue(obj);
                }
            throw new UiCommandException("unsupported_layout", "Missing character status field " + name);
        }

        private static void Require(bool ok, string code, string message)
        {
            if (!ok) throw new UiCommandException(code, message);
        }

        private static bool Enabled(Button b)
        {
            return b != null && b.gameObject.activeInHierarchy && b.IsInteractable();
        }

        private static void GuardMutation()
        {
            var s = global::Studio.Studio.Instance;
            Require(s != null && !StudioSaveLoadApi.LoadInProgress && !StudioSaveLoadApi.ImportInProgress &&
                !new[] { "StudioCheck", "StudioExit", "StudioNotification", "StudioSceneLoad" }.Any(n => SceneManager.GetSceneByName(n).isLoaded) &&
                !s.colorPalette.visible && !global::Studio.Map.Instance.isLoading,
                "busy", "Finish the current Studio operation before changing character status");
        }

        private static MPCharCtrl Controller(UiCommand cmd)
        {
            var s = global::Studio.Studio.Instance;
            Require(s != null && s.treeNodeCtrl != null && GuideObjectManager.Instance != null, "plugin_not_ready", "Studio not ready");
            ObjectCtrlInfo obj;
            if (!cmd.objectId.HasValue || !s.dicObjectCtrl.TryGetValue(cmd.objectId.Value, out obj) || !(obj is OCIChar))
                throw new UiCommandException("object_not_found", "Use an exact current character objectId");
            var tree = s.treeNodeCtrl.selectObjectCtrl.ToArray();
            var guides = GuideObjectManager.Instance.selectObjects ?? new GuideObject[0];
            Require(tree.Length == 1 && object.ReferenceEquals(tree[0], obj) && guides.Length == 1 &&
                guides[0] != null && guides[0].dicKey == cmd.objectId.Value,
                "selection_mismatch", "Select the exact single character in both native selection systems");
            var all = Resources.FindObjectsOfTypeAll<MPCharCtrl>().Where(x => x != null && x.gameObject.activeInHierarchy).ToArray();
            Require(all.Length == 1, "window_closed", "Open the native Manipulate panel");
            Require(object.ReferenceEquals(Field(all[0], "m_OCIChar"), obj), "selection_mismatch", "Character controller target differs");
            return all[0];
        }

        private static Array RootEntries(MPCharCtrl ctrl)
        {
            var entries = Field(ctrl, "rootButtonInfo") as Array;
            Require(entries != null && entries.Length > 0, "unsupported_layout", "Native character roots missing");
            return entries;
        }

        private static int StatusRow(MPCharCtrl ctrl, Array entries)
        {
            var statusRoot = Field(Field(ctrl, "stateInfo"), "objRoot") as GameObject;
            var matches = entries.Cast<object>().Select((e, i) => new { e, i }).Where(x => statusRoot != null && object.ReferenceEquals(Field(x.e, "root"), statusRoot)).ToArray();
            Require(matches.Length == 1, "unsupported_layout", "Cannot identify exact native Status root");
            return matches[0].i;
        }

        private static bool RootBinding(Button b, MPCharCtrl ctrl, int row)
        {
            if (b == null) return false;
            var ev = b.onClick;
            var calls = (IList)Field(Field(ev, "m_PersistentCalls"), "m_Calls");
            int count = 0;
            for (int i = 0; i < ev.GetPersistentEventCount(); i++)
            {
                if (ev.GetPersistentTarget(i) != ctrl || ev.GetPersistentMethodName(i) != "OnClickRoot") continue;
                var call = calls[i];
                if (Field(call, "m_Mode").ToString() == "Int" && (int)Field(Field(call, "m_Arguments"), "m_IntArgument") == row) count++;
            }
            return count == 1;
        }

        private static IEnumerable<Delegate> RuntimeDelegates(Button b)
        {
            if (b == null) yield break;
            var calls = (IList)Field(Field(b.onClick, "m_Calls"), "m_RuntimeCalls");
            foreach (var call in calls)
            {
                if (call == null || call.GetType().FullName != "UnityEngine.Events.InvokableCall") continue;
                var d = Field(call, "Delegate") as Delegate;
                if (d != null) foreach (var item in d.GetInvocationList()) yield return item;
            }
        }

        private static bool Green(Button b) { return b != null && b.image != null && b.image.color == Color.green; }

        private static object Roots(MPCharCtrl ctrl)
        {
            var entries = RootEntries(ctrl);
            int statusRow = StatusRow(ctrl, entries);
            return new { objectId = ((OCIChar)Field(ctrl, "m_OCIChar")).objectInfo.dicKey, selected = (int)Field(ctrl, "select"), statusRow,
                roots = entries.Cast<object>().Select((e, i) =>
                {
                    var root = (GameObject)Field(e, "root");
                    var b = (Button)Field(e, "button");
                    return new { row = i, name = i == statusRow ? "status" : root.name, active = root.activeInHierarchy,
                        visible = root.activeSelf, selected = Green(b), enabled = Enabled(b), bound = RootBinding(b, ctrl, i) };
                }).ToArray() };
        }

        private static object OpenStatus(MPCharCtrl ctrl, UiCommand cmd)
        {
            var entries = RootEntries(ctrl);
            int row = StatusRow(ctrl, entries);
            Require(cmd.row == row && cmd.number == (int)Field(ctrl, "select"), "selection_mismatch", "Use discovered statusRow and current selected root");
            var b = (Button)Field(entries.GetValue(row), "button");
            Require(Enabled(b) && RootBinding(b, ctrl, row), "control_disabled", "Native Status button unavailable or binding differs");
            if ((int)Field(ctrl, "select") != row) b.onClick.Invoke();
            Require((int)Field(ctrl, "select") == row && entries.Cast<object>().Select((e, i) =>
                ((GameObject)Field(e, "root")).activeSelf == (i == row) && Green((Button)Field(e, "button")) == (i == row)).All(v => v),
                "unexpected_readback", "Native root visibility or selection differs");
            return Status(ctrl);
        }

        private static object StateInfo(MPCharCtrl ctrl)
        {
            var state = Field(ctrl, "stateInfo");
            var entries = RootEntries(ctrl);
            Require((int)Field(ctrl, "select") == StatusRow(ctrl, entries) &&
                ((GameObject)Field(state, "objRoot")).activeInHierarchy,
                "window_closed", "Open native Status first");
            Require(object.ReferenceEquals(Field(state, "<ociChar>k__BackingField"), Field(ctrl, "m_OCIChar")) &&
                !(bool)Field(state, "<isUpdateInfo>k__BackingField"), "selection_mismatch", "Native Status is updating or targets another character");
            return state;
        }

        private static Button[] ChoiceButtons(object state, string option)
        {
            Require(option == "coordinate" || option == "shoes", "invalid_value", "Use coordinate or shoes");
            var buttons = (Button[])Field(Field(state, option == "coordinate" ? "stateCosType" : "stateShoesType"), "buttons");
            Require(buttons != null && buttons.Length > 0 && buttons.All(b => b != null), "unsupported_layout", "Native choice buttons missing");
            return buttons;
        }

        private static int ChoiceValue(MPCharCtrl ctrl, string option)
        {
            var file = ((OCIChar)Field(ctrl, "m_OCIChar")).charInfo.fileStatus;
            return option == "coordinate" ? file.coordinateType : file.shoesType;
        }

        private static bool ChoiceBinding(Button b, object state, string option, int row)
        {
            return RuntimeDelegates(b).Count(d =>
            {
                if (option == "shoes") return object.ReferenceEquals(d.Target, state) && row >= 0 && row < 2 && d.Method.Name == "<Init>m__" + row;
                return d.Target != null && d.Target.GetType().FullName == "Studio.MPCharCtrl+StateInfo+<Init>c__AnonStorey0" &&
                    d.Method.Name == "<>m__0" && object.ReferenceEquals(Field(d.Target, "$this"), state) && (int)Field(d.Target, "no") == row;
            }) == 1;
        }

        private static object Choice(MPCharCtrl ctrl, object state, string option)
        {
            return new { option, current = ChoiceValue(ctrl, option), rows = ChoiceButtons(state, option).Select((b, i) =>
                new { row = i, enabled = Enabled(b), selected = Green(b), bound = ChoiceBinding(b, state, option, i) }).ToArray() };
        }

        private static object Section(object state, string name)
        {
            var section = Field(state, name);
            var b = (Button)Field(section, "buttonOpen");
            var root = (GameObject)Field(section, "objOpen");
            var sprites = (Sprite[])Field(section, "<spriteVisible>k__BackingField");
            bool open = (bool)Field(section, "m_Open");
            Require(b != null && b.image != null && root != null && sprites != null && sprites.Length == 2,
                "unsupported_layout", "Native status section layout differs");
            return new { name, open, visible = root.activeInHierarchy, activeSelf = root.activeSelf, enabled = Enabled(b),
                spriteMatches = b.image.sprite == sprites[open ? 1 : 0],
                bound = RuntimeDelegates(b).Count(d => object.ReferenceEquals(d.Target, section) && d.Method.Name == "OnClick" &&
                    d.Method.DeclaringType.FullName == "Studio.MPCharCtrl+StateCommonInfo") == 1 };
        }

        private static object Status(MPCharCtrl ctrl)
        {
            var state = StateInfo(ctrl);
            return new { objectId = ((OCIChar)Field(ctrl, "m_OCIChar")).objectInfo.dicKey,
                choices = new[] { Choice(ctrl, state, "coordinate"), Choice(ctrl, state, "shoes") },
                sections = Sections.Select(name => Section(state, name)).ToArray() };
        }

        private static object SetSection(MPCharCtrl ctrl, UiCommand cmd)
        {
            var state = StateInfo(ctrl);
            Require(Sections.Contains(cmd.option) && cmd.value.HasValue, "invalid_value", "Use discovered section name and boolean value");
            var section = Field(state, cmd.option);
            var b = (Button)Field(section, "buttonOpen");
            var root = (GameObject)Field(section, "objOpen");
            var sprites = (Sprite[])Field(section, "<spriteVisible>k__BackingField");
            Require(Enabled(b) && b.image != null && root != null && sprites != null && sprites.Length == 2 &&
                RuntimeDelegates(b).Count(d => object.ReferenceEquals(d.Target, section) && d.Method.Name == "OnClick" &&
                    d.Method.DeclaringType.FullName == "Studio.MPCharCtrl+StateCommonInfo") == 1,
                "control_disabled", "Native section button unavailable or binding differs");
            if ((bool)Field(section, "m_Open") != cmd.value.Value) b.onClick.Invoke();
            Require((bool)Field(section, "m_Open") == cmd.value.Value && root.activeSelf == cmd.value.Value &&
                root.activeInHierarchy == cmd.value.Value && b.image.sprite == sprites[cmd.value.Value ? 1 : 0],
                "unexpected_readback", "Native section state, visibility or sprite differs");
            return Status(ctrl);
        }

        private static object SetChoice(MPCharCtrl ctrl, UiCommand cmd)
        {
            var state = StateInfo(ctrl);
            var buttons = ChoiceButtons(state, cmd.option);
            Require(cmd.row.HasValue && cmd.row.Value >= 0 && cmd.row.Value < buttons.Length &&
                cmd.number == ChoiceValue(ctrl, cmd.option), "selection_mismatch", "Use discovered choice row and current model value");
            int row = cmd.row.Value;
            Require(Enabled(buttons[row]) && ChoiceBinding(buttons[row], state, cmd.option, row),
                "control_disabled", "Native choice button unavailable or binding differs");
            if (ChoiceValue(ctrl, cmd.option) != row) buttons[row].onClick.Invoke();
            Require(ChoiceValue(ctrl, cmd.option) == row &&
                buttons.Select((b, i) => Green(b) == (i == row)).All(v => v),
                "unexpected_readback", "Native choice model or selected indicators differ");
            return Status(ctrl);
        }
#endif
    }
}
