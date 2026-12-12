using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Xml;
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

        private sealed class SingleFileRow
        {
            public Toggle toggle;
            public Text label;
        }

        private static List<SingleFileRow> SingleFileRows(object m, SingleFilesBinding b)
        {
            return Objects(ReadField(m,"_displayedSingleFiles")).Select(r => {
                var toggle = ReadField(r,"toggle") as Toggle;
                var label = ReadField(r,"text") as Text;
                if (toggle == null || label == null || !toggle.transform.IsChildOf(b.container) || !label.transform.IsChildOf(toggle.transform))
                    throw new UiCommandException("unsupported_layout", "Expected exact native single file row");
                return new SingleFileRow { toggle=toggle, label=label };
            }).Where(r=>r.toggle.gameObject.activeSelf).ToList();
        }

        private static void RequireSingleFilesPage(UiCommand cmd)
        {
            if (cmd.offset < 0 || cmd.limit < 1 || cmd.limit > 100) throw new UiCommandException("invalid_value", "Expected bounded single files page");
        }

        private static object SingleFilesState(object m, SingleFilesBinding b, UiCommand cmd)
        {
            RequireSingleFilesPage(cmd);
            var rows=SingleFileRows(m,b);
            return new { open=b.panel.activeSelf, name=b.name.text, directoryExists=Directory.Exists(b.directory),
                total=rows.Count, offset=cmd.offset, items=rows.Skip(cmd.offset).Take(cmd.limit).Select((r,i)=>new { row=cmd.offset+i, name=r.label.text, selected=r.toggle.isOn }).ToArray(),
                selectedObjectId=SelectedObjectId(m), canSave=b.save.isActiveAndEnabled && b.save.IsInteractable() };
        }

        private static object SelectSingleFileRow(object m,SingleFilesBinding b,UiCommand cmd)
        {
            var rows=SingleFileRows(m,b);
            if (!cmd.row.HasValue || cmd.row.Value<0 || cmd.row.Value>=rows.Count || !SafeSingleFileName(cmd.name))
                throw new UiCommandException("invalid_value", "Expected current row and safe filename");
            var row=rows[cmd.row.Value];
            if (row.label.text!=cmd.name || rows.Count(r=>String.Equals(r.label.text,cmd.name,StringComparison.OrdinalIgnoreCase))!=1)
                throw new UiCommandException("selection_mismatch", "Native file row identity differs");
            if (!row.toggle.isActiveAndEnabled || !row.toggle.IsInteractable() || row.toggle.group==null || row.toggle.group!=b.container.GetComponent<ToggleGroup>())
                throw new UiCommandException("control_disabled", "Native file toggle unavailable");
            if (!File.Exists(Path.Combine(b.directory,cmd.name+".xml"))) throw new UiCommandException("selection_mismatch", "Displayed file no longer exists");
            row.toggle.isOn=true;
            if (b.name.text!=cmd.name || !row.toggle.isOn || rows.Count(r=>r.toggle.isOn)!=1)
                throw new UiCommandException("unexpected_readback", "Native row selection did not settle");
            return SingleFilesState(m,b,cmd);
        }

        private static bool SafeSingleFileName(string name)
        {
            return name != null && Regex.IsMatch(name,@"\A[A-Za-z0-9_-]{1,48}\z") &&
                !Regex.IsMatch(name,@"\A(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])\z",RegexOptions.IgnoreCase);
        }

        // Only files created by this process through the guarded native save are
        // eligible. Never feed an arbitrary external file to the plugin parser.
        private static readonly Dictionary<string,string> OwnedTransformFiles = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        private static string Digest(byte[] bytes)
        {
            using (var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        }

        private static float SingleXmlFloat(XmlElement element,string attribute)
        {
            float v;
            if (!element.HasAttribute(attribute)) throw new UiCommandException("unsupported_file", "Missing required XML coordinate or curve field");
            try { v=XmlConvert.ToSingle(element.GetAttribute(attribute)); }
            catch (FormatException) { throw new UiCommandException("unsupported_file", "Invalid numeric XML field"); }
            if (float.IsNaN(v) || float.IsInfinity(v)) throw new UiCommandException("unsupported_file", "Expected finite numeric XML field");
            return v;
        }

        private static object LoadOwnedTransformTrack(object m,SingleFilesBinding b,UiCommand cmd)
        {
            string model = cmd.action=="loadSinglePositionTrackFile" ? "guideObjectPos" : cmd.option=="scale" ? "guideObjectScale" : cmd.option=="rotation" ? "guideObjectRot" : null;
            if (model==null) throw new UiCommandException("invalid_value", "Expected scale or rotation option");
            if (!SafeSingleFileName(cmd.name) || b.name.text!=cmd.name) throw new UiCommandException("invalid_value", "Select exact safe native filename before load");
            if (!cmd.objectId.HasValue || SelectedObjectId(m)!=cmd.objectId || !(FindObject(cmd) is Studio.OCIFolder))
                throw new UiCommandException("unsupported_object", "Expected selected ordinary folder");
            var target=FindObject(cmd);
            if (AllTracks(m).Any(t=>ObjectId(t)==cmd.objectId)) throw new UiCommandException("track_exists", "Target folder must have no tracks");
            var file=Path.Combine(b.directory,cmd.name+".xml");
            string digest;
            if (!OwnedTransformFiles.TryGetValue(file,out digest)) throw new UiCommandException("unsupported_file", "Expected transform file saved by this runtime");
            var info=new FileInfo(file);
            if (!info.Exists || info.Length<1 || info.Length>65536 || (info.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new UiCommandException("unsupported_file", "Expected bounded ordinary XML file");
            var bytes=File.ReadAllBytes(file);
            if (bytes.Length>65536 || Digest(bytes)!=digest) throw new UiCommandException("file_changed", "Saved file bytes differ");
            var document=new XmlDocument { XmlResolver=null };
            using (var stream=new MemoryStream(bytes,false))
            using (var reader=XmlReader.Create(stream,new XmlReaderSettings { ProhibitDtd=true, XmlResolver=null })) document.Load(reader);
            var root=document.DocumentElement;
            if (root==null || root.Name!="root" || root.Attributes.Count!=0 || root.ChildNodes.Count!=1)
                throw new UiCommandException("unsupported_file", "Expected ungrouped ordinary folder XML");
            var row=root.FirstChild as XmlElement;
            if (row==null || row.Name!="interpolable" || row.GetAttribute("owner")!="Timeline" || row.GetAttribute("id")!=model || !row.HasAttribute("guideObjectPath") || row.GetAttribute("guideObjectPath")!="" || row.ChildNodes.Count<1 || row.ChildNodes.Count>128)
                throw new UiCommandException("unsupported_file", "Expected one populated root transform track");
            var expected=new Dictionary<float,float[]>();
            foreach (XmlNode node in row.ChildNodes)
            {
                var key=node as XmlElement;
                if (key==null || key.Name!="keyframe" || key.ChildNodes.Count>64) throw new UiCommandException("unsupported_file", "Unexpected keyframe XML");
                var time=SingleXmlFloat(key,"time");
                if (time<0 || expected.ContainsKey(time)) throw new UiCommandException("unsupported_file", "Expected unique nonnegative key times");
                var values=new[]{SingleXmlFloat(key,"valueX"),SingleXmlFloat(key,"valueY"),SingleXmlFloat(key,"valueZ")};
                if (model=="guideObjectRot") values=values.Concat(new[]{SingleXmlFloat(key,"valueW")}).ToArray();
                expected.Add(time,values);
                foreach (XmlNode child in key.ChildNodes)
                {
                    var curve=child as XmlElement;
                    if (curve==null || curve.Name!="curveKeyframe" || curve.HasChildNodes) throw new UiCommandException("unsupported_file", "Unexpected curve XML");
                    foreach (var field in new[]{"time","value","inTangent","outTangent"}) SingleXmlFloat(curve,field);
                }
            }
            var guides=ReadField(m,"_allGuideObjects") as IDictionary;
            if (guides==null || !guides.Contains(target.guideObject.transformTarget) || !ReferenceEquals(guides[target.guideObject.transformTarget],target.guideObject))
                throw new UiCommandException("control_disabled", "Native root guide not registered yet");
            // The reviewed LoadSingle wrapper unconditionally reads missing
            // character animation attributes even for a folder. Reuse its exact
            // native track reader on already validated, session-owned XML instead.
            var asm=m.GetType().Assembly;
            var group=asm.GetType("Timeline.GroupNode`1",true).MakeGenericType(asm.GetType("Timeline.Timeline+InterpolableGroup",true));
            var dic=Studio.Studio.Instance.dicObjectCtrl.OrderBy(x=>x.Key).ToList();
            var prior=AllTracks(m);
            try
            {
                Call(m,"ReadInterpolableTree",new[]{typeof(XmlNode),dic.GetType(),typeof(Studio.ObjectCtrlInfo),group},new object[]{root,dic,target,null});
                Call(m,"UpdateInterpolablesView");
                var added=AllTracks(m).Where(t=>!prior.Contains(t)).ToList();
                if (added.Count!=1 || !SupportedTrack(added[0]) || Model(added[0])!=model || ObjectId(added[0])!=cmd.objectId || KeyMap(added[0]).Count!=expected.Count || prior.Any(t=>!AllTracks(m).Contains(t)))
                    throw new UiCommandException("unexpected_readback", "Native load did not create exactly one target transform track");
                foreach (var kv in expected)
                {
                    var map=KeyMap(added[0]);
                    var values=map.Contains(kv.Key) ? KeyValue(added[0],map[kv.Key]) as float[] : null;
                    if (values==null || values.Length!=kv.Value.Length || values.Where((v,i)=>float.IsNaN(v) || float.IsInfinity(v) || Math.Abs(v-kv.Value[i])>0.00001f).Any())
                        throw new UiCommandException("unexpected_readback", "Native transform keyframe value differs from XML");
                }
                return DescribeTrack(m,added[0]);
            }
            catch
            {
                foreach (var track in AllTracks(m).Where(t=>!prior.Contains(t) && ObjectId(t)==cmd.objectId).ToArray())
                    Call(m,"RemoveInterpolable",new[]{track.GetType()},new[]{track});
                Call(m,"UpdateInterpolablesView");
                throw;
            }
        }
        private static object SingleFilesAction(object m, UiCommand cmd)
        {
            RequireSingleFilesPage(cmd);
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
            if (cmd.action=="selectSingleFileRow") return SelectSingleFileRow(m,b,cmd);
            if (cmd.action=="setSingleFileName")
            {
                if (cmd.name!="" && !SafeSingleFileName(cmd.name)) throw new UiCommandException("invalid_value", "Expected safe simple filename or empty string");
                b.name.text=cmd.name;
                if (b.name.text!=cmd.name) throw new UiCommandException("unexpected_readback", "Native filename differs");
                return SingleFilesState(m,b,cmd);
            }
            if (cmd.action=="loadSinglePositionTrackFile" || cmd.action=="loadSingleTransformTrackFile") return LoadOwnedTransformTrack(m,b,cmd);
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
            if (tracks.Count==1 && IsTransformModel(Model(tracks[0])) && info.Length<=65536 && OwnedTransformFiles.Count<64)
                OwnedTransformFiles[file]=Digest(File.ReadAllBytes(file));
            return SingleFilesState(m,b,cmd);
        }
    }
}
