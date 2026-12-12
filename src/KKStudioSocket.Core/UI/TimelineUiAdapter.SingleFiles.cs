using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class TimelineUiAdapter
    {
        private sealed class SingleFilesBinding
        {
            public GameObject panel;
            public RectTransform container;
            public InputField name;
            public Button toggle, save;
            public string directory;
        }

        private static SingleFilesBinding BindSingleFiles(object m)
        {
            if (m.GetType().Module.ModuleVersionId != new Guid("78304730-e517-4c2d-897e-20a86b104fd6"))
                throw new UiCommandException("unsupported_version", "Expected reviewed Timeline single files ABI");
            var canvas = ReadField(m, "_ui") as Canvas;
            var panel = ReadField(m, "_singleFilesPanel") as GameObject;
            var container = ReadField(m, "_singleFilesContainer") as RectTransform;
            var name = ReadField(m, "_singleFileNameField") as InputField;
            var field = m.GetType().GetField("_singleFilesFolder", Static | System.Reflection.BindingFlags.NonPublic);
            var parent = Path.GetDirectoryName(m.GetType().Assembly.Location);
            var expected = Path.GetFullPath(Path.Combine(Path.Combine(parent,"Timeline"),"Single Files"));
            var path = field == null ? null : field.GetValue(null) as string;
            if (canvas == null || panel == null || container == null || name == null || path == null ||
                !String.Equals(Path.GetFullPath(path),expected,StringComparison.OrdinalIgnoreCase) ||
                canvas.transform.Find("Timeline Window/Single Files Panel") != panel.transform ||
                panel.transform.Find("Main Container/Scroll View/Viewport/Content") != container ||
                panel.transform.Find("Main Container/Buttons/Name") != name.transform)
                throw new UiCommandException("unsupported_layout", "Expected exact native single files panel");
            var toggleNode = canvas.transform.Find("Timeline Window/Buttons/Single Files");
            var saveNode = panel.transform.Find("Main Container/Buttons/Save");
            var toggle = toggleNode == null ? null : toggleNode.GetComponent<Button>();
            var save = saveNode == null ? null : saveNode.GetComponent<Button>();
            if (toggle == null || save == null) throw new UiCommandException("unsupported_layout", "Missing reviewed native single files buttons");
            for (var dir = new DirectoryInfo(expected); dir != null; dir = dir.Parent)
                if (dir.Exists && (dir.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new UiCommandException("unsupported_layout", "Single files path must not traverse a reparse point");
            return new SingleFilesBinding { panel=panel, container=container, name=name, toggle=toggle, save=save, directory=expected };
        }

        private static object SingleFilesState(object m, SingleFilesBinding b, UiCommand cmd)
        {
            if (cmd.offset < 0 || cmd.limit < 1 || cmd.limit > 100) throw new UiCommandException("invalid_value", "Expected bounded single files page");
            var rows = Objects(ReadField(m,"_displayedSingleFiles")).Select(r => {
                var toggle = ReadField(r,"toggle") as Toggle;
                var label = ReadField(r,"text") as Text;
                if (toggle == null || label == null || !toggle.transform.IsChildOf(b.container) || !label.transform.IsChildOf(toggle.transform))
                    throw new UiCommandException("unsupported_layout", "Expected exact native single file row");
                return new { toggle, label };
            }).Where(r=>r.toggle.gameObject.activeSelf).ToList();
            return new { open=b.panel.activeSelf, name=b.name.text, directoryExists=Directory.Exists(b.directory),
                total=rows.Count, offset=cmd.offset, items=rows.Skip(cmd.offset).Take(cmd.limit).Select(r=>new { name=r.label.text, selected=r.toggle.isOn }).ToArray(),
                selectedObjectId=SelectedObjectId(m), canSave=b.save.isActiveAndEnabled && b.save.IsInteractable() };
        }

        private static bool SafeSingleFileName(string name)
        {
            return name != null && Regex.IsMatch(name,@"\A[A-Za-z0-9_-]{1,48}\z") &&
                !Regex.IsMatch(name,@"\A(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])\z",RegexOptions.IgnoreCase);
        }

        private static object SingleFilesAction(object m, UiCommand cmd)
        {
            var b=BindSingleFiles(m);
            if (cmd.action=="singleFilesState") return SingleFilesState(m,b,cmd);
            if (Playing(m) || Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2))
                throw new UiCommandException("control_disabled", "Pause Timeline and release pointer input");
            if (cmd.action=="setSingleFilesVisible")
            {
                if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean value");
                if (!b.toggle.isActiveAndEnabled || !b.toggle.IsInteractable()) throw new UiCommandException("control_disabled", "Single files button inactive");
                if (b.panel.activeSelf!=cmd.value.Value) Call(m,"ToggleSingleFilesPanel");
                if (b.panel.activeSelf!=cmd.value.Value) throw new UiCommandException("unexpected_readback", "Native panel visibility differs");
                return SingleFilesState(m,b,cmd);
            }
            if (!b.panel.activeInHierarchy || !b.name.isActiveAndEnabled || !b.name.IsInteractable() || b.name.isFocused)
                throw new UiCommandException("control_disabled", "Open native single files panel and release name focus");
            if (cmd.action=="setSingleFileName")
            {
                if (cmd.name!="" && !SafeSingleFileName(cmd.name)) throw new UiCommandException("invalid_value", "Expected safe simple filename or empty string");
                b.name.text=cmd.name;
                if (b.name.text!=cmd.name) throw new UiCommandException("unexpected_readback", "Native filename differs");
                return SingleFilesState(m,b,cmd);
            }
            if (cmd.action!="saveSingleTrackFile") throw new UiCommandException("unknown_action", "Unknown single files action");
            if (!SafeSingleFileName(cmd.name) || b.name.text!=cmd.name) throw new UiCommandException("invalid_value", "Set exact safe native filename before save");
            if (!cmd.objectId.HasValue || SelectedObjectId(m)!=cmd.objectId || !(FindObject(cmd) is Studio.OCIFolder))
                throw new UiCommandException("unsupported_object", "Expected exact selected ordinary folder fixture");
            var tracks=AllTracks(m).Where(t=>ObjectId(t)==cmd.objectId).ToList();
            if (tracks.Count==0 || tracks.Any(t=>!SupportedTrack(t) || !IsTransformModel(Model(t)) || KeyMap(t).Count==0))
                throw new UiCommandException("unsupported_track", "Expected only populated root transform tracks on selected folder");
            if (!b.save.isActiveAndEnabled || !b.save.IsInteractable()) throw new UiCommandException("control_disabled", "Native save button inactive");
            var file=Path.Combine(b.directory,cmd.name+".xml");
            if (File.Exists(file) || Directory.Exists(file)) throw new UiCommandException("file_exists", "Native single file already exists; overwrite is not supported");
            Call(m,"SaveSingleFile");
            var info=new FileInfo(file);
            if (!info.Exists || info.Length==0 || (info.Attributes & FileAttributes.ReparsePoint)!=0)
                throw new UiCommandException("unexpected_readback", "Native save did not create expected ordinary XML file");
            return SingleFilesState(m,b,cmd);
        }
    }
}
