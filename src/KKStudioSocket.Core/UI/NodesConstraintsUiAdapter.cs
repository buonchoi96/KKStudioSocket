using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // NodesConstraints 1.7 native list and lifecycle, restricted to independent root guides.
    internal sealed partial class NodesConstraintsUiAdapter : IUiAdapter
    {
        private const string Guid = "com.joan6694.illusionplugins.nodesconstraints";
        private const BindingFlags I = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags S = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly string[] Actions = { "state", "open", "close", "windowGeometry", "moveWindow", "search", "constraints", "addRootConstraint", "select", "setEnabled", "remove", "readRoot", "draftState", "prepareRootDraft", "setDraftOffset", "setDraftAlias", "addDraft", "updateSelectedDraft", "moveSelected", "advancedState", "setPositionAdvanced", "setChannelAdvanced", "setDraftLookAt", "setDraftResetOriginal", "setDraftSmoothing" };
        private static readonly Type[] AddTypes = { typeof(bool), typeof(Transform), typeof(Transform), typeof(bool), typeof(Vector3), typeof(bool), typeof(Quaternion), typeof(bool), typeof(Vector3), typeof(string) };
        public string Id { get { return "nodesConstraints"; } }

        private static BaseUnityPlugin Manager()
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "NodesConstraints is not loaded");
            var m = info.Instance;
            if (m.GetType().FullName != "NodesConstraints.NodesConstraints" || (info.Metadata.Version.ToString() != "1.7" && info.Metadata.Version.ToString() != "1.7.1"))
                throw new UiCommandException("unsupported_version", "Expected NodesConstraints 1.7 or 1.7.1");
            if (!m.enabled) throw new UiCommandException("plugin_disabled", "NodesConstraints is disabled");
            if (Field(m, "_toolbarButton") == null || Field(m, "_displayedConstraint") == null)
                throw new UiCommandException("plugin_not_ready", "NodesConstraints UI is initializing");
            return m;
        }

        public object Describe()
        {
            try
            {
                var m = Manager();
                List(m);
                Method(m.GetType(), "AddConstraint", I, AddTypes);
                Method(m.GetType(), "RemoveConstraintAt", I, new[] { typeof(int) });
                return new { id = Id, guid = Guid, available = true, actions = Actions };
            }
            catch (UiCommandException e) { return new { id = Id, guid = Guid, available = false, code = e.Code }; }
        }

        public object Execute(UiCommand cmd)
        {
            var m = Manager();
            var show = m.GetType().GetProperty("ShowUI", I);
            if (show == null) throw new UiCommandException("unsupported_layout", "Missing ShowUI");
            switch (cmd.action)
            {
                case "state": return State(m);
                case "open": show.SetValue(m, true, null); return State(m);
                case "close": show.SetValue(m, false, null); StopWindowObservation(); return State(m);
            }
            if (!(bool)show.GetValue(m, null)) throw new UiCommandException("window_closed", "Open NodesConstraints first");
            switch (cmd.action)
            {
                case "windowGeometry": return WindowGeometry(m);
                case "prepareVerticalFixture": return PrepareVerticalFixture(m, cmd);
                case "moveWindow": return MoveWindow(m, cmd.vector);
                case "search":
                    if (cmd.search == null || cmd.search.Length > 128) throw new UiCommandException("invalid_search", "Expected search of at most 128 characters");
                    Write(m, "_constraintsSearch", cmd.search);
                    return State(m);
                case "constraints":
                    var visible = Visible(m).ToArray();
                    var page = visible.Skip(cmd.offset).Take(cmd.limit).Select(c => DescribeConstraint(m, c)).ToArray();
                    return new { total = visible.Length, offset = cmd.offset, nextOffset = cmd.offset < visible.Length && page.Length < visible.Length - cmd.offset ? (int?)(cmd.offset + page.Length) : null, items = page };
                case "readRoot":
                    var root = Root(cmd.objectId);
                    var t = root.guideObject.transformTarget;
                    return new { objectId = cmd.objectId.Value, position = V(t.position), rotation = V(t.eulerAngles), scale = V(t.localScale), scaleEnabled = root.guideObject.enableScale, localPosition = V(t.localPosition), localRotation = V(t.localEulerAngles) };
                case "advancedState":
                    return AdvancedState(m, cmd.row.HasValue ? Find(m, cmd) : Field(m, "_displayedConstraint"), cmd.category ?? "position");
                case "setPositionAdvanced": return SetChannelAdvanced(m, cmd, "position");
                case "setChannelAdvanced": return SetChannelAdvanced(m, cmd, cmd.category);
                case "setDraftLookAt": return SetDraftLookAt(m, cmd);
                case "setDraftResetOriginal": return SetDraftResetOriginal(m,cmd);
                case "setDraftSmoothing": return SetDraftSmoothing(m,cmd);
                case "draftState": return DescribeConstraint(m, Field(m, "_displayedConstraint"));
                case "prepareRootDraft": return PrepareDraft(m, cmd);
                case "setDraftOffset": return EditDraft(m, cmd, false);
                case "setDraftAlias": return EditDraft(m, cmd, true);
                case "addDraft": return ApplyDraft(m, cmd, false);
                case "updateSelectedDraft": return ApplyDraft(m, cmd, true);
                case "moveSelected": return MoveSelected(m, cmd);
                case "addRootConstraint": return Add(m, cmd);
                case "select":
                    var selected = Find(m, cmd);
                    Select(m, selected);
                    return DescribeConstraint(m, selected);
                case "setEnabled":
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean");
                    var enabled = Find(m, cmd);
                    if(cmd.value.Value && (bool)Field(enabled,"lookAt")) ValidateLookAtGeometry(enabled);
                    if ((bool)Field(enabled, "enabled") != cmd.value.Value)
                        Call(m, "SetConstraintEnabled", new[] { enabled.GetType(), typeof(bool) }, new object[] { enabled, cmd.value.Value });
                    if ((bool)Field(enabled, "enabled") != cmd.value.Value)
                        throw new UiCommandException("unexpected_readback", "Constraint did not retain enabled state");
                    return DescribeConstraint(m, enabled);
                case "remove":
                    var remove = Find(m, cmd);
                    Call(m, "RemoveConstraintAt", new[] { typeof(int) }, new object[] { List(m).IndexOf(remove) });
                    if (List(m).Contains(remove)) throw new UiCommandException("unexpected_readback", "Constraint still exists");
                    return State(m);
                default: throw new UiCommandException("unknown_action", "Unsupported NodesConstraints action");
            }
        }

        private static IList List(object m) { return (IList)Field(m, "_constraints"); }
        private static float[] V(Vector3 v) { return new[] { v.x, v.y, v.z }; }
        private static Transform End(object c, string field) { return Field(c, field) as Transform; }
        private static int? RootId(Transform t)
        {
            if (t == null) return null;
            var o = Studio.Studio.Instance.dicInfo.Values.FirstOrDefault(x => x.guideObject != null && x.guideObject.transformTarget == t);
            return o == null ? (int?)null : o.objectInfo.dicKey;
        }
        private static Studio.ObjectCtrlInfo Root(int? id)
        {
            if (!id.HasValue) throw new UiCommandException("invalid_object", "Specify exact root object ID");
            var o = Studio.Studio.Instance.dicInfo.Values.FirstOrDefault(x => x.objectInfo.dicKey == id.Value);
            if (o == null) throw new UiCommandException("object_not_found", "Object no longer exists");
            if (!(o is Studio.OCIItem || o is Studio.OCIFolder) || o.guideObject == null || o.guideObject.transformTarget == null
                || o.treeNodeObject == null || o.treeNodeObject.parent != null)
                throw new UiCommandException("unsupported_object", "Only independent item/folder root guides are supported");
            return o;
        }
        private static IEnumerable<object> Visible(object m)
        {
            string search = (string)Field(m, "_constraintsSearch") ?? "";
            return List(m).Cast<object>().Where(c =>
            {
                var p = End(c, "parentTransform"); var ch = End(c, "childTransform");
                var alias = (string)Field(c, "alias") ?? "";
                return p != null && ch != null && (p.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                    || ch.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 || alias.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            });
        }
        private static object State(object m)
        {
            var selected = Field(m, "_selectedConstraint");
            return new { open = (bool)m.GetType().GetProperty("ShowUI", I).GetValue(m, null), search = (string)Field(m, "_constraintsSearch"),
                total = List(m).Count, visible = Visible(m).Count(), selectedRow = selected == null ? (int?)null : List(m).IndexOf(selected) };
        }
        private static object DescribeConstraint(object m, object c)
        {
            var parent = End(c, "parentTransform"); var child = End(c, "childTransform");
            return new { row = List(m).IndexOf(c), parentId = RootId(parent), objectId = RootId(child), parentName = parent == null ? null : parent.name, childName = child == null ? null : child.name,
                name = (string)Field(c, "alias"), enabled = (bool)Field(c, "enabled"), selected = ReferenceEquals(Field(m, "_selectedConstraint"), c),
                position = (bool)Field(c, "position"), rotation = (bool)Field(c, "rotation"), scale = (bool)Field(c, "scale"), lookAt = (bool)Field(c, "lookAt"),
                positionOffset = V((Vector3)Field(c, "positionOffset")), rotationOffset = V(((Quaternion)Field(c, "rotationOffset")).eulerAngles), scaleOffset = V((Vector3)Field(c, "scaleOffset")), freeMove = (bool)Field(c, "freeMove") };
        }
        private static bool Related(Transform a, Transform b)
        {
            return a != null && b != null && (a == b || a.IsChildOf(b) || b.IsChildOf(a));
        }
        private static void Isolated(object m, Transform p, Transform ch, object except)
        {
            if (Related(p, ch)) throw new UiCommandException("constraint_conflict", "Parent and child must be independent roots");
            foreach (object c in List(m))
            {
                if (ReferenceEquals(c, except)) continue;
                var a = End(c, "parentTransform"); var b = End(c, "childTransform");
                if (Related(a, p) || Related(b, p) || Related(a, ch) || Related(b, ch))
                    throw new UiCommandException("constraint_conflict", "An existing constraint touches either root hierarchy");
            }
        }
        private static object Find(object m, UiCommand cmd)
        {
            if (!cmd.row.HasValue || cmd.row.Value < 0 || cmd.row.Value >= List(m).Count)
                throw new UiCommandException("row_mismatch", "Expected exact current native row");
            var c = List(m)[cmd.row.Value];
            var p = Root(cmd.parentId).guideObject.transformTarget; var ch = Root(cmd.objectId).guideObject.transformTarget;
            if (End(c, "parentTransform") != p || End(c, "childTransform") != ch || (string)Field(c, "alias") != cmd.name)
                throw new UiCommandException("row_mismatch", "Constraint identity has changed");
            if (!Visible(m).Contains(c)) throw new UiCommandException("row_mismatch", "Constraint is filtered out");
            Isolated(m, p, ch, c);
            return c;
        }
        private static object Add(object m, UiCommand cmd)
        {
            var p = Root(cmd.parentId).guideObject; var ch = Root(cmd.objectId).guideObject;
            Isolated(m, p.transformTarget, ch.transformTarget, null);
            var gf = m.GetType().GetField("_allGuideObjects", S);
            var guides = gf == null ? null : gf.GetValue(null) as IDictionary;
            if (guides == null || !guides.Contains(p.transformTarget) || !guides.Contains(ch.transformTarget)
                || !ReferenceEquals(guides[p.transformTarget], p) || !ReferenceEquals(guides[ch.transformTarget], ch))
                throw new UiCommandException("selection_not_ready", "Native guide registry has not resolved both endpoints");
            bool pos = cmd.option == "position" || cmd.option == "all";
            bool rot = cmd.option == "rotation" || cmd.option == "all";
            bool scale = cmd.option == "scale" || cmd.option == "all";
            if (!pos && !rot && !scale) throw new UiCommandException("invalid_value", "Use position, rotation, scale or all");
            if (cmd.name == null || cmd.name.Length > 64 || cmd.name.Any(char.IsControl))
                throw new UiCommandException("invalid_value", "Alias must be at most 64 characters");
            Vector3 offset = cmd.option == "scale" ? Vector3.one : Vector3.zero;
            if (cmd.vector != null)
            {
                if (cmd.option == "all" || cmd.vector.Length != 3 || cmd.vector.Any(v => float.IsNaN(v) || float.IsInfinity(v) || Mathf.Abs(v) > 1000)
                    || (scale && cmd.vector.Any(v => v <= .001f)))
                    throw new UiCommandException("invalid_value", "Expected finite three-component offset; all uses native defaults");
                offset = new Vector3(cmd.vector[0], cmd.vector[1], cmd.vector[2]);
            }
            if (scale && (!p.enableScale || !ch.enableScale)) throw new UiCommandException("control_disabled", "Both native root guides must support scaling");
            if (scale && (p.transformTarget.lossyScale.x <= .001f || p.transformTarget.lossyScale.y <= .001f || p.transformTarget.lossyScale.z <= .001f
                || ch.transformTarget.parent == null || ch.transformTarget.parent.lossyScale.x <= .001f || ch.transformTarget.parent.lossyScale.y <= .001f || ch.transformTarget.parent.lossyScale.z <= .001f))
                throw new UiCommandException("invalid_value", "Scale driver requires positive nonzero native baselines");
            var c = Call(m, "AddConstraint", AddTypes, new object[] { true, p.transformTarget, ch.transformTarget, pos, pos ? offset : Vector3.zero,
                rot, rot ? Quaternion.Euler(offset) : Quaternion.identity, scale, scale && cmd.option != "all" ? offset : Vector3.one, cmd.name });
            if (c == null || !List(m).Contains(c)) throw new UiCommandException("unexpected_readback", "Native constraint was not created");
            return DescribeConstraint(m, c);
        }
        private static readonly string[] Channels = { "position", "rotation", "scale" };

        private static void RefreshDraft(object m)
        {
            foreach (string channel in Channels)
                Call(m, "UpdateDisplayed" + char.ToUpperInvariant(channel[0]) + channel.Substring(1) + "Offset", Type.EmptyTypes, new object[0]);
        }

        private static void ValidateAlias(string name)
        {
            if (name == null || name.Length > 64 || name.Any(char.IsControl))
                throw new UiCommandException("invalid_value", "Alias must be at most 64 characters");
        }

        private static Vector3 DraftVector(float[] vector, bool scale)
        {
            if (vector == null || vector.Length != 3 || vector.Any(v => float.IsNaN(v) || float.IsInfinity(v) || Mathf.Abs(v) > 1000 || (scale && v <= .001f)))
                throw new UiCommandException("invalid_value", "Expected bounded finite offset vector");
            return new Vector3(vector[0], vector[1], vector[2]);
        }

        private static string ChannelCap(string channel)
        {
            if(!Channels.Contains(channel))throw new UiCommandException("invalid_value","Expected position, rotation or scale channel");
            return char.ToUpperInvariant(channel[0])+channel.Substring(1);
        }
        private static object AdvancedState(object m, object c,string channel)
        {
            var cap=ChannelCap(channel);var locks=Field(c,channel+"Locks");
            var smooth=Field(c,SmoothField(channel));
            return new { row = List(m).IndexOf(c), parentId = RootId(End(c, "parentTransform")), objectId = RootId(End(c, "childTransform")),
                name = (string)Field(c, "alias"), channel, mirror = (bool)Field(c, "mirror"+cap), factor = (float)Field(c, channel+"ChangeFactor"),
                resetOriginal=(bool)Field(c,"resetOriginal"+cap), connectionTime=(float)Field(smooth,"connectionTime"), disconnectionTime=(float)Field(smooth,"disConnectionTime"), connectionRemaining=(float)Field(smooth,"connectionCurrentTime"), disconnectionRemaining=(float)Field(smooth,"disConnectionCurrentTime"), damping = (float)Field(c, channel+"Damp"), axes = new[] { (bool)Field(locks, "x"), (bool)Field(locks, "y"), (bool)Field(locks, "z") } };
        }
        private static void ValidateChannelAdvanced(object c,string channel)
        {
            float factor=(float)Field(c,channel+"ChangeFactor"),damp=(float)Field(c,channel+"Damp");
            float max=channel=="scale"?2f:4f;
            if(float.IsNaN(factor)||float.IsInfinity(factor)||factor<0||factor>max||
                float.IsNaN(damp)||float.IsInfinity(damp)||damp<0||damp>30)
                throw new UiCommandException("invalid_value","Bounded advanced factor and damping required");
        }
        private static object SetChannelAdvanced(object m, UiCommand cmd,string channel)
        {
            string cap=ChannelCap(channel);
            var d=Field(m,"_displayedConstraint");
            if(End(d,"parentTransform")!=Root(cmd.parentId).guideObject.transformTarget||
                End(d,"childTransform")!=Root(cmd.objectId).guideObject.transformTarget||(string)Field(d,"alias")!=cmd.name)
                throw new UiCommandException("draft_mismatch","Expected exact current draft endpoints and alias");
            BasicDraft(d);
            if((bool)Field(d,"lookAt")||Channels.Any(x=>!((bool)Field(d,"resetOriginal"+ChannelCap(x)))||HasSmoothing(d,x)))
                throw new UiCommandException("unsupported_constraint","Advanced lifecycle combinations require separate verification");
            if(!(bool)Field(d,channel))throw new UiCommandException("control_disabled","Draft channel disabled");
            switch(cmd.option)
            {
                case "mirror":
                    if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean");
                    Write(d,"mirror"+cap,cmd.value.Value);break;
                case "factor":case "damping":
                    double max=cmd.option=="factor"?(channel=="scale"?2:4):30;
                    if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||cmd.number.Value<0||cmd.number.Value>max)
                        throw new UiCommandException("invalid_value","Invalid channel scalar");
                    Write(d,cmd.option=="factor"?channel+"ChangeFactor":channel+"Damp",(float)cmd.number.Value);break;
                case "axes":
                    if(cmd.vector==null||cmd.vector.Length!=3||cmd.vector.Any(v=>v!=0f&&v!=1f))
                        throw new UiCommandException("invalid_value","Expected three 0/1 axis flags");
                    var lockType=Field(d,channel+"Locks").GetType();
                    Write(d,channel+"Locks",Activator.CreateInstance(lockType,I,null,
                        new object[]{cmd.vector[0]==1f,cmd.vector[1]==1f,cmd.vector[2]==1f},null));break;
                default:throw new UiCommandException("invalid_value","Use mirror, factor, damping or axes");
            }
            RefreshDraft(m);
            return AdvancedState(m,d,channel);
        }
        private static void ValidateLookAtMode(object c)
        {
            var locks=Field(c,"rotationLocks");
            if(!(bool)Field(c,"rotation")||(bool)Field(c,"position")||(bool)Field(c,"scale")||
                (bool)Field(c,"mirrorRotation")||(float)Field(c,"rotationChangeFactor")!=1f||
                (float)Field(c,"rotationDamp")!=0f||!(bool)Field(locks,"x")||!(bool)Field(locks,"y")||!(bool)Field(locks,"z"))
                throw new UiCommandException("unsupported_constraint","LookAt requires a rotation-only draft with default advanced rotation controls");
        }
        private static void ValidateLookAtGeometry(object c)
        {
            var p=End(c,"parentTransform");var ch=End(c,"childTransform");
            if(p==null||ch==null)throw new UiCommandException("selection_not_ready","Native LookAt endpoints unavailable");
            var direction=p.position-ch.position;
            if(float.IsNaN(direction.sqrMagnitude)||float.IsInfinity(direction.sqrMagnitude)||direction.sqrMagnitude<.000001f)
                throw new UiCommandException("invalid_value","LookAt endpoints must have distinct finite world positions");
        }
        private static object SetDraftLookAt(object m,UiCommand cmd)
        {
            if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean");
            var d=Field(m,"_displayedConstraint");
            if(End(d,"parentTransform")!=Root(cmd.parentId).guideObject.transformTarget||
                End(d,"childTransform")!=Root(cmd.objectId).guideObject.transformTarget||(string)Field(d,"alias")!=cmd.name)
                throw new UiCommandException("draft_mismatch","Expected exact current draft endpoints and alias");
            BasicDraft(d);
            if(!(bool)Field(d,"rotation"))throw new UiCommandException("control_disabled","Rotation channel disabled");
            if(cmd.value.Value)
            {
                if(Channels.Any(x=>!(bool)Field(d,"resetOriginal"+ChannelCap(x))||HasSmoothing(d,x)))
                    throw new UiCommandException("unsupported_constraint","LookAt requires default lifecycle settings");
                ValidateLookAtMode(d);
                ValidateLookAtGeometry(d);
            }
            Write(d,"lookAt",cmd.value.Value);
            RefreshDraft(m);
            return DescribeConstraint(m,d);
        }
        private static string SmoothField(string channel)
        {
            ChannelCap(channel);
            return "smooth"+(channel=="position"?"Pos":channel=="rotation"?"Rot":"Scale");
        }
        private static bool HasSmoothing(object c,string channel)
        {
            var data=Field(c,SmoothField(channel));
            return (float)Field(data,"connectionTime")!=0f||(float)Field(data,"disConnectionTime")!=0f;
        }
        private static object ExactLifecycleDraft(object m,UiCommand cmd)
        {
            ChannelCap(cmd.category);
            var d=Field(m,"_displayedConstraint");
            if(End(d,"parentTransform")!=Root(cmd.parentId).guideObject.transformTarget||
                End(d,"childTransform")!=Root(cmd.objectId).guideObject.transformTarget||(string)Field(d,"alias")!=cmd.name)
                throw new UiCommandException("draft_mismatch","Expected exact current draft endpoints and alias");
            BasicDraft(d);
            if(!(bool)Field(d,cmd.category))throw new UiCommandException("control_disabled","Draft channel disabled");
            return d;
        }
        private static void ValidateLifecycleMode(object c,string channel)
        {
            var locks=Field(c,channel+"Locks");
            if((bool)Field(c,"lookAt")||Channels.Count(x=>(bool)Field(c,x))!=1||
                !(bool)Field(c,channel)||(bool)Field(c,"mirror"+ChannelCap(channel))||
                (float)Field(c,channel+"ChangeFactor")!=1f||(float)Field(c,channel+"Damp")!=0f||
                !(bool)Field(locks,"x")||!(bool)Field(locks,"y")||!(bool)Field(locks,"z"))
                throw new UiCommandException("unsupported_constraint","Lifecycle controls require a single channel with default advanced settings");
        }
        private static object SetDraftResetOriginal(object m,UiCommand cmd)
        {
            if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean");
            var d=ExactLifecycleDraft(m,cmd);
            ValidateLifecycleMode(d,cmd.category);
            if(!cmd.value.Value&&HasSmoothing(d,cmd.category))
                throw new UiCommandException("unsupported_constraint","Non-reset smoothing requires separate verification");
            Write(d,"resetOriginal"+ChannelCap(cmd.category),cmd.value.Value);
            RefreshDraft(m);
            return AdvancedState(m,d,cmd.category);
        }
        private static object SetDraftSmoothing(object m,UiCommand cmd)
        {
            ChannelCap(cmd.category);
            if(cmd.vector==null||cmd.vector.Length!=2||cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||v<0||v>3))
                throw new UiCommandException("invalid_value","Expected connection and disconnection seconds in 0..3");
            var d=ExactLifecycleDraft(m,cmd);
            ValidateLifecycleMode(d,cmd.category);
            if(!(bool)Field(d,"resetOriginal"+ChannelCap(cmd.category)))throw new UiCommandException("unsupported_constraint","Smoothing requires reset-original");
            // SmoothNodeConData is a value type: write the modified boxed struct back.
            var field=SmoothField(cmd.category);var data=Field(d,field);
            Write(data,"connectionTime",cmd.vector[0]);
            Write(data,"disConnectionTime",cmd.vector[1]);
            Write(data,"connectionCurrentTime",0f);
            Write(data,"disConnectionCurrentTime",0f);
            Write(d,field,data);
            RefreshDraft(m);
            return AdvancedState(m,d,cmd.category);
        }
        private static void BasicDraft(object c)
        {
            // Retain narrow guards for unsupported dynamic, smoothing and mixed LookAt settings.
            if((bool)Field(c,"lookAt"))ValidateLookAtMode(c);
            if((bool)Field(c,"fixDynamicBone")||(bool)Field(c,"freeMove"))
                throw new UiCommandException("unsupported_constraint","Advanced settings require a separate fixture");
            foreach(string channel in Channels)
            {
                ValidateChannelAdvanced(c,channel);
                bool reset=(bool)Field(c,"resetOriginal"+ChannelCap(channel));
                if(!reset||HasSmoothing(c,channel))ValidateLifecycleMode(c,channel);
                if(HasSmoothing(c,channel))
                {
                    if(!reset)throw new UiCommandException("unsupported_constraint","Only reset-original smoothing supported");
                    var smooth=Field(c,SmoothField(channel));
                    foreach(var v in new[]{(float)Field(smooth,"connectionTime"),(float)Field(smooth,"disConnectionTime")})
                        if(float.IsNaN(v)||float.IsInfinity(v)||v<0||v>3)
                            throw new UiCommandException("invalid_value","Smoothing duration outside 0..3 seconds");
                }
            }
        }

        private static void ValidateEndpoints(object m, object d, UiCommand cmd, object except)
        {
            var p = Root(cmd.parentId).guideObject;
            var ch = Root(cmd.objectId).guideObject;
            if (End(d, "parentTransform") != p.transformTarget || End(d, "childTransform") != ch.transformTarget)
                throw new UiCommandException("draft_mismatch", "Expected exact current draft endpoints");
            Isolated(m, p.transformTarget, ch.transformTarget, except);
            var gf = m.GetType().GetField("_allGuideObjects", S);
            var guides = gf == null ? null : gf.GetValue(null) as IDictionary;
            if (guides == null || !guides.Contains(p.transformTarget) || !guides.Contains(ch.transformTarget)
                || !ReferenceEquals(guides[p.transformTarget], p) || !ReferenceEquals(guides[ch.transformTarget], ch))
                throw new UiCommandException("selection_not_ready", "Native guide registry has not resolved both endpoints");
            if (!Channels.Any(x => (bool)Field(d, x))) throw new UiCommandException("invalid_value", "Enable at least one channel");
            if ((bool)Field(d, "scale"))
            {
                if (!p.enableScale || !ch.enableScale) throw new UiCommandException("control_disabled", "Native guides must support physical scale");
                var a = p.transformTarget.lossyScale;
                var b = ch.transformTarget.parent == null ? Vector3.zero : ch.transformTarget.parent.lossyScale;
                if (a.x <= .001f || a.y <= .001f || a.z <= .001f || b.x <= .001f || b.y <= .001f || b.z <= .001f)
                    throw new UiCommandException("invalid_value", "Scale requires positive baselines");
            }
        }

        private static object PrepareDraft(object m, UiCommand cmd)
        {
            ValidateAlias(cmd.name);
            if (cmd.option != "all" && !Channels.Contains(cmd.option))
                throw new UiCommandException("invalid_value", "Use position, rotation, scale or all");
            var d = Field(m, "_displayedConstraint");
            // Construct a native default draft, then copy only its attributes into the actual UI object.
            var fresh = Activator.CreateInstance(d.GetType(), true);
            Write(fresh, "parentTransform", Root(cmd.parentId).guideObject.transformTarget);
            Write(fresh, "childTransform", Root(cmd.objectId).guideObject.transformTarget);
            foreach (string channel in Channels) Write(fresh, channel, cmd.option == channel || cmd.option == "all");
            Write(fresh, "alias", cmd.name);
            ValidateEndpoints(m, fresh, cmd, null);
            Call(fresh, "CopyTo", new[] { d.GetType(), typeof(bool) }, new object[] { d, true });
            RefreshDraft(m);
            return DescribeConstraint(m, d);
        }

        private static object EditDraft(object m, UiCommand cmd, bool alias)
        {
            var d = Field(m, "_displayedConstraint");
            var p = Root(cmd.parentId).guideObject.transformTarget;
            var ch = Root(cmd.objectId).guideObject.transformTarget;
            if (End(d, "parentTransform") != p || End(d, "childTransform") != ch)
                throw new UiCommandException("draft_mismatch", "Draft endpoints changed");
            BasicDraft(d);
            if (alias)
            {
                ValidateAlias(cmd.search);
                if ((string)Field(d, "alias") != cmd.name) throw new UiCommandException("draft_mismatch", "Draft alias changed");
                Write(d, "alias", cmd.search);
            }
            else
            {
                if (!Channels.Contains(cmd.option) || !(bool)Field(d, cmd.option))
                    throw new UiCommandException("control_disabled", "Draft channel is disabled");
                Vector3 v = DraftVector(cmd.vector, cmd.option == "scale");
                if (cmd.option == "rotation") Write(d, "rotationOffset", Quaternion.Euler(v));
                else Write(d, cmd.option + "Offset", v);
                RefreshDraft(m);
            }
            return DescribeConstraint(m, d);
        }

        private static object ApplyDraft(object m, UiCommand cmd, bool update)
        {
            var d = Field(m, "_displayedConstraint");
            object c = null;
            if (update)
            {
                c = Find(m, cmd);
                if (!ReferenceEquals(c, Field(m, "_selectedConstraint")) || (bool)Field(c, "enabled"))
                    throw new UiCommandException("control_disabled", "Select and disable the exact constraint before updating");
                BasicDraft(c);
                if(Channels.Any(x=>(float)Field(Field(c,SmoothField(x)),"disConnectionCurrentTime")>0f))
                    throw new UiCommandException("control_disabled","Wait for native disconnection to finish before updating");
                foreach (string channel in Channels)
                    if ((bool)Field(c, channel) != (bool)Field(d, channel))
                        throw new UiCommandException("unsupported_constraint", "Changing active channels requires a separate fixture");
            }
            else if ((string)Field(d, "alias") != cmd.name)
                throw new UiCommandException("draft_mismatch", "Draft alias changed");
            ValidateEndpoints(m, d, cmd, c);
            foreach (string channel in Channels)
                Call(m, "ValidateDisplayed" + char.ToUpperInvariant(channel[0]) + channel.Substring(1) + "Offset", Type.EmptyTypes, new object[0]);
            BasicDraft(d);
            if((bool)Field(d,"lookAt"))ValidateLookAtGeometry(d);
            ValidateAlias((string)Field(d, "alias"));
            DraftVector(V((Vector3)Field(d, "positionOffset")), false);
            DraftVector(V(((Quaternion)Field(d, "rotationOffset")).eulerAngles), false);
            DraftVector(V((Vector3)Field(d, "scaleOffset")), true);
            if (update)
            {
                Call(d, "CopyTo", new[] { c.GetType(), typeof(bool) }, new object[] { c, false });
                // Native CopyTo does not change the enabled flag; keep the constraint disabled until explicit reenable.
                if ((bool)Field(c, "enabled")) throw new UiCommandException("unexpected_readback", "Native update unexpectedly enabled constraint");
                RefreshTimeline(m);
            }
            else
            {
                var lockType = Field(d, "positionLocks").GetType();
                var types = new[] { typeof(bool), typeof(Transform), typeof(Transform), typeof(bool), typeof(bool), typeof(Vector3),
                    typeof(bool), typeof(bool), typeof(bool), typeof(Quaternion), typeof(bool), typeof(bool), typeof(Vector3), typeof(string),
                    typeof(float), typeof(float), typeof(float), typeof(float), typeof(float), typeof(float), lockType, lockType, lockType,
                    typeof(bool), typeof(bool), typeof(bool) };
                c = Call(m, "AddConstraint", types, new object[] { true, End(d, "parentTransform"), End(d, "childTransform"),
                    Field(d, "position"), Field(d, "mirrorPosition"), Field(d, "positionOffset"),
                    Field(d, "rotation"), Field(d, "mirrorRotation"), Field(d, "lookAt"), Field(d, "rotationOffset"),
                    Field(d, "scale"), Field(d, "mirrorScale"), Field(d, "scaleOffset"), Field(d, "alias"),
                    Field(d, "positionChangeFactor"), Field(d, "rotationChangeFactor"), Field(d, "scaleChangeFactor"),
                    Field(d, "positionDamp"), Field(d, "rotationDamp"), Field(d, "scaleDamp"),
                    Field(d, "positionLocks"), Field(d, "rotationLocks"), Field(d, "scaleLocks"),
                    Field(d, "resetOriginalPosition"), Field(d, "resetOriginalRotation"), Field(d, "resetOriginalScale") });
                if (c == null || !List(m).Contains(c)) throw new UiCommandException("unexpected_readback", "Native draft creation failed");
                // Native Add new copies smoothing durations after AddConstraint.
                foreach(var channel in Channels.Where(x=>HasSmoothing(d,x)))
                {
                    var field=SmoothField(channel);
                    var source=Field(d,field);var destination=Field(c,field);
                    Write(destination,"connectionTime",Field(source,"connectionTime"));
                    Write(destination,"disConnectionTime",Field(source,"disConnectionTime"));
                    Write(c,field,destination);
                }
            }
            return DescribeConstraint(m, c);
        }

        private static object MoveSelected(object m, UiCommand cmd)
        {
            var c = Find(m, cmd);
            if (!ReferenceEquals(c, Field(m, "_selectedConstraint")))
                throw new UiCommandException("control_disabled", "Select the exact constraint first");
            var list = List(m);
            int from = list.IndexOf(c);
            int to = from + (cmd.option == "up" ? -1 : cmd.option == "down" ? 1 : 0);
            if (to == from) throw new UiCommandException("invalid_value", "Use up or down");
            if (to < 0 || to >= list.Count) throw new UiCommandException("control_disabled", "Constraint already at boundary");
            var neighbor = list[to];
            var p = Root(RootId(End(neighbor, "parentTransform"))).guideObject.transformTarget;
            var ch = Root(RootId(End(neighbor, "childTransform"))).guideObject.transformTarget;
            Isolated(m, p, ch, neighbor);
            // Same adjacent remove/insert as native IMGUI arrows.
            list.RemoveAt(from);
            list.Insert(to, c);
            RefreshTimeline(m);
            return DescribeConstraint(m, c);
        }

        private static void RefreshTimeline(object m)
        {
            var tc = m.GetType().Assembly.GetType("ToolBox.TimelineCompatibility");
            if (tc != null) Method(tc, "RefreshInterpolablesList", S, Type.EmptyTypes).Invoke(null, null);
        }

        private static void Select(object m, object c)
        {
            var old = Field(m, "_selectedConstraint");
            if (old != null) Call(old, "SetActiveDebugLines", new[] { typeof(bool) }, new object[] { false });
            Write(m, "_selectedConstraint", c);
            Call(c, "CopyTo", new[] { c.GetType(), typeof(bool) }, new object[] { Field(m, "_displayedConstraint"), true });
            Call(c, "SetActiveDebugLines", new[] { typeof(bool) }, new object[] { true });
            Call(m, "UpdateDisplayedPositionOffset", Type.EmptyTypes, new object[0]);
            Call(m, "UpdateDisplayedRotationOffset", Type.EmptyTypes, new object[0]);
            Call(m, "UpdateDisplayedScaleOffset", Type.EmptyTypes, new object[0]);
            var tc = m.GetType().Assembly.GetType("ToolBox.TimelineCompatibility");
            if (tc != null) Method(tc, "RefreshInterpolablesList", S, Type.EmptyTypes).Invoke(null, null);
        }
        private static FieldInfo F(object o, string name)
        {
            var f = o.GetType().GetField(name, I);
            if (f == null) throw new UiCommandException("unsupported_layout", "Missing field: " + name);
            return f;
        }
        private static object Field(object o, string name) { return F(o, name).GetValue(o); }
        private static void Write(object o, string name, object v) { F(o, name).SetValue(o, v); }
        private static MethodInfo Method(Type type, string name, BindingFlags flags, Type[] args)
        {
            var m = type.GetMethod(name, flags, null, args, null);
            if (m == null) throw new UiCommandException("unsupported_layout", "Missing native method: " + name);
            return m;
        }
        private static object Call(object o, string name, Type[] types, object[] args) { return Method(o.GetType(), name, I, types).Invoke(o, args); }
    }
}
