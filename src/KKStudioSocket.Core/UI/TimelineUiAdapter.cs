using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Timeline 1.6: public transport/visibility APIs first, fixed native callbacks for other controls.
    internal sealed partial class TimelineUiAdapter : IUiAdapter
    {
        private const string Guid = "com.joan6694.illusionplugins.timeline";
        private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags Static = BindingFlags.Public | BindingFlags.Static;
        private static readonly string[] Actions = { "state", "open", "close", "toolbarState", "setToolbarVisible", "play", "pause", "stop", "seek",
            "previousFrame", "nextFrame", "setDuration", "setFrameRate", "setSpeed", "setBlockLength", "setDivisions",
            "zoomIn", "zoomOut", "help", "scrollState", "setScroll", "scrollGestureState", "dragScrollContent", "dragScrollbar", "scrollWheel", "pressScrollbarTrack", "holdScrollbarTrack", "scrollbarHoldState", "cancelScrollbarHold", "singleFilesState", "singleFileScrollState", "setSingleFileScroll", "singleFileScrollWheel", "dragSingleFileContent", "dragSingleFileScrollbar", "pressSingleFileScrollbarTrack", "holdSingleFileScrollbarTrack", "setSingleFilesVisible", "setSingleFileName", "selectSingleFileRow", "saveSingleTrackFile", "loadSinglePositionTrackFile", "loadSingleTransformTrackFile", "windowGeometry", "setWindowSize", "tracks", "filterState", "setSearch", "setAll", "visibleModels", "visibleTracks", "headers", "setHeaderExpanded", "groups", "groupTree", "nestTracks", "reparentGroup", "reparentTrack", "moveGroup", "moveGroupTrack", "groupTracks", "renameGroup", "setGroupExpanded", "ungroupTrack", "setGroupEnabled", "selectGroupTracks", "addCameraFovTrack", "selectObject", "addObjectTransformTrack", "selectTrack", "clearTrackSelection",
            "keyframes", "addKeyframe", "removeTrack", "setTrackEnabled", "selectKeyframe", "selectKeyframes", "selectKeyframesAcrossTracks", "selectedKeyframes", "applySelectedCurvePreset", "clearKeyframeSelection", "previousKeyframe", "nextKeyframe", "moveKeyframe", "deleteKeyframe", "keyframeEditorState", "useCurrentKeyframeValue", "useCurrentKeyframeTime", "applyCurvePreset", "copyCurve", "pasteCurve", "invertCurve", "keyframeClipboard", "copyKeyframes", "cutKeyframes", "pasteKeyframes", "clearKeyframeClipboard", "trackAppearance", "setTrackAlias", "setTrackColor", "resetTrackColor", "trimState", "setTrimRange", "setTrimEdge", "trimFromSelection", "clearTrimRange", "trimPlan", "executeTrim", "selectCurvePoint", "addCurvePoint", "setCurvePoint", "removeCurvePoint", "flowState", "createFlowFixture", "setFlowFixtureLabel", "setFlowFixtureCommand", "setFlowFixtureCondition", "setFlowFixtureHelp", "readFlowFixtureLists", "clearFlowFixtureValues", "reopenFlowFixtureEditor", "undoFlowFixture", "armFlowFixturePersistence", "readFlowFixturePersistence", "removeFlowFixturePersistence", "closeFlowFixtureEditor", "removeFlowFixture", "createFlowExecutionFixture", "flowExecutionState", "armFlowReturn", "removeFlowExecutionFixture", "flowListState", "setFlowListScroll", "setFlowListGeometry" };
        public string Id { get { return "timeline"; } }
        private static bool _staleLightFixInstalled;
        private static bool _staleLightReported;
        internal static void InstallStaleLightFix()
        {
            if(_staleLightFixInstalled)return;
            PluginInfo info;
            if(!Chainloader.PluginInfos.TryGetValue(Guid,out info)||info.Instance==null||info.Metadata.Version.ToString()!="1.6")return;
            try
            {
                var t=info.Instance.GetType().Assembly.GetType("Timeline.InterpolableModel");
                var m=t==null?null:t.GetMethod("IsCompatibleWithTarget",Instance,null,new[]{typeof(Studio.ObjectCtrlInfo)},null);
                if(m==null||m.ReturnType!=typeof(bool))throw new InvalidOperationException("Unexpected native compatibility ABI");
                var prefix=typeof(TimelineUiAdapter).GetMethod("RejectDestroyedLight",BindingFlags.Static|BindingFlags.NonPublic);
                new Harmony("KKStudioSocket.TimelineDestroyedLight").Patch(m,prefix:new HarmonyMethod(prefix));
                _staleLightFixInstalled=true;
                KKStudioSocketPlugin.Logger.LogInfo("Installed Timeline 1.6 destroyed-light compatibility guard");
            }
            catch(Exception e){KKStudioSocketPlugin.Logger.LogWarning("Timeline destroyed-light guard unavailable: "+e.GetBaseException().Message);}
        }
        private static bool RejectDestroyedLight(Studio.ObjectCtrlInfo __0,ref bool __result)
        {
            // The delayed native list refresh can run with a deleted OCILight still cached.
            // Do not invoke compatibility delegates on a destroyed light GameObject.
            var light=__0 as Studio.OCILight;
            if(light==null||light.objectLight!=null)return true;
            __result=false;
            if(!_staleLightReported)
            {
                KKStudioSocketPlugin.Logger.LogInfo("Rejected destroyed Timeline light compatibility target");
                _staleLightReported=true;
            }
            return false;
        }

        private static BaseUnityPlugin Manager()
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "Timeline is not loaded");
            var m = info.Instance;
            if (m.GetType().FullName != "Timeline.Timeline" || info.Metadata.Version.Major != 1 || info.Metadata.Version.Minor != 6)
                throw new UiCommandException("unsupported_version", "Expected Timeline 1.6");
            if (!m.enabled) throw new UiCommandException("plugin_disabled", "Timeline is disabled");
            if (!(bool)ReadField(m, "_loaded") || (ReadField(m, "_ui") as Canvas) == null)
                throw new UiCommandException("plugin_not_ready", "Timeline UI is not initialized");
            return m;
        }
        public object Describe()
        {
            try
            {
                var m = Manager();
                StaticProperty(m, "InterfaceVisible"); StaticProperty(m, "isPlaying");
                StaticProperty(m, "duration"); StaticProperty(m, "playbackTime");
                NativeMethod(m, "Seek", Static, new[] { typeof(float) });
                NativeMethod(m, "GetAllInterpolables", Static, new[] { typeof(bool) });
                return new { id = Id, guid = Guid, available = true, actions = Actions };
            }
            catch (UiCommandException e) { return new { id = Id, guid = Guid, available = false, code = e.Code }; }
        }
        public object Execute(UiCommand cmd)
        {
            var m = Manager();
            if (cmd.action == "scrollbarHoldState") return ScrollbarHoldState(m);
            if (cmd.action == "cancelScrollbarHold")
            {
                if (activeScrollbarHold != null && activeScrollbarHold.owner == m) EndScrollbarHold(activeScrollbarHold, "cancelled");
                return ScrollbarHoldState(m);
            }
            if (activeScrollbarHold != null && activeScrollbarHold.pending)
            {
                if (cmd.action == "close") EndScrollbarHold(activeScrollbarHold, "window_closed");
                else if (activeScrollbarHold.axis == "singleFiles" && cmd.action == "setSingleFilesVisible" && cmd.value == false) EndScrollbarHold(activeScrollbarHold, "panel_closed");
                else if (cmd.action != "state" && cmd.action != "scrollState" && cmd.action != "scrollGestureState" && cmd.action != "singleFilesState" && cmd.action != "singleFileScrollState")
                    throw new UiCommandException("control_disabled", "Wait for bounded native scrollbar hold to release");
            }
            switch (cmd.action)
            {
                case "state": return State(m);
                case "open": SetVisible(m, true); return State(m);
                case "close": SetVisible(m, false); return State(m);
                case "toolbarState": return TimelineToolbarState(m, null);
                case "setToolbarVisible":
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean value");
                    return TimelineToolbarState(m, cmd.value);
            }
            if (cmd.action=="flowState")return FlowAction(m,cmd);
            if(cmd.action=="createFlowExecutionFixture"||cmd.action=="flowExecutionState"||cmd.action=="armFlowReturn"||cmd.action=="removeFlowExecutionFixture"||cmd.action=="flowListState"||cmd.action=="setFlowListScroll"||cmd.action=="setFlowListGeometry")return FlowExecutionAction(m,cmd);
            if (!(bool)ReadStatic(m, "InterfaceVisible"))
                throw new UiCommandException("window_closed", "Open Timeline first");
            switch (cmd.action)
            {
                case "play": if (!Playing(m)) CallStatic(m, "Play"); return State(m);
                case "pause": CallStatic(m, "Pause"); return State(m);
                case "stop": CallStatic(m, "Stop"); return State(m);
                case "scrollState": return TimelineScrollState(m, cmd.option);
                case "setScroll": return SetTimelineScroll(m, cmd);
                case "scrollGestureState": return TimelineGestureState(m, cmd.option);
                case "dragScrollContent":
                case "dragScrollbar":
                case "scrollWheel": return TimelineGesture(m, cmd);
                case "pressScrollbarTrack":
                case "holdScrollbarTrack": return PressTimelineScrollbarTrack(m, cmd);
                case "singleFilesState": case "singleFileScrollState": case "setSingleFileScroll": case "singleFileScrollWheel": case "dragSingleFileContent": case "dragSingleFileScrollbar": case "pressSingleFileScrollbarTrack": case "holdSingleFileScrollbarTrack": case "setSingleFilesVisible": case "setSingleFileName": case "selectSingleFileRow": case "saveSingleTrackFile": case "loadSinglePositionTrackFile": case "loadSingleTransformTrackFile": return SingleFilesAction(m, cmd);
                case "windowGeometry": return TimelineWindowGeometry(m);
                case "setWindowSize": return ResizeTimelineWindow(m, cmd);
                case "tracks": return Tracks(m, cmd);
                case "filterState": return FilterState(m);
                case "visibleModels": return VisibleModels(m, cmd);
                case "visibleTracks": return VisibleTracks(m, cmd);
                case "headers": return HeaderPage(m, cmd);
                case "setHeaderExpanded": return SetHeaderExpanded(m, cmd);
                case "setSearch":
                    ValidateSearch(cmd.search);
                    var search = ReadField(m, "_interpolablesSearchField") as InputField;
                    if (search == null || !search.interactable) throw new UiCommandException("control_disabled", "Timeline search unavailable");
                    // This field already binds the native onValueChanged callback.
                    if (search.text != cmd.search) search.text = cmd.search;
                    return FilterState(m);
                case "setAll":
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean");
                    var all = ReadField(m, "_allToggle") as Toggle;
                    if (all == null || !all.interactable) throw new UiCommandException("control_disabled", "Timeline All toggle unavailable");
                    all.isOn = cmd.value.Value;
                    return FilterState(m);
                case "keyframes": return Keyframes(m, cmd);
                case "keyframeEditorState": return EditorState(m);
                case "selectedKeyframes": return SelectedKeys(m, cmd, false);
                case "keyframeClipboard": return ClipboardState(m);
                case "trackAppearance": return TrackAppearance(m,cmd);
                case "trimState": return TrimState(m);
                case "groups": return GroupPage(m,cmd);
                case "groupTree": return GroupTree(m,cmd);
                case "nestTracks": case "reparentGroup": case "reparentTrack": case "moveGroup": case "moveGroupTrack":
                    if(Playing(m))throw new UiCommandException("playing","Pause Timeline before editing group hierarchy");
                    return TreeAction(m,cmd);
                case "groupTracks": case "renameGroup": case "setGroupExpanded": case "ungroupTrack":
                case "setGroupEnabled": case "selectGroupTracks": return GroupAction(m,cmd);
                case "help":
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean");
                    if (((GameObject)ReadField(m, "_helpPanel")).activeSelf != cmd.value.Value)
                        Call(m, "ToggleHelp");
                    return State(m);
                case "zoomIn": Call(m, "ZoomIn"); return State(m);
                case "zoomOut": Call(m, "ZoomOut"); return State(m);
            }
            if (Playing(m)) throw new UiCommandException("playing", "Pause Timeline before editing or stepping");
            if (cmd.action=="createFlowFixture"||cmd.action=="setFlowFixtureLabel"||cmd.action=="setFlowFixtureCommand"||cmd.action=="setFlowFixtureCondition"||cmd.action=="setFlowFixtureHelp"||cmd.action=="readFlowFixtureLists"||cmd.action=="clearFlowFixtureValues"||cmd.action=="reopenFlowFixtureEditor"||cmd.action=="undoFlowFixture"||cmd.action=="armFlowFixturePersistence"||cmd.action=="readFlowFixturePersistence"||cmd.action=="removeFlowFixturePersistence"||cmd.action=="closeFlowFixtureEditor"||cmd.action=="removeFlowFixture")return FlowAction(m,cmd);
            switch (cmd.action)
            {
                case "seek":
                    CallStatic(m, "Seek", new[] { typeof(float) }, new object[] { Number(cmd, 0, Duration(m)) });
                    return State(m);
                case "previousFrame": CallStatic(m, "PreviousFrame"); return State(m);
                case "nextFrame": CallStatic(m, "NextFrame"); return State(m);
                case "setDuration":
                    var duration = Number(cmd, 0.1, 3600);
                    GridLimit(duration, (float)ReadField(m, "_blockLength"));
                    string formatted = ((int)(duration / 60)).ToString(CultureInfo.CurrentCulture) + ":" +
                        (duration % 60).ToString("0.######", CultureInfo.CurrentCulture);
                    SetInput(m, "_durationInputField", "UpdateDuration", formatted);
                    return State(m);
                case "setFrameRate":
                    SetInput(m, "_frameRateInputField", "UpdateDesiredFrameRate", Integer(cmd, 1, 240).ToString(CultureInfo.CurrentCulture));
                    return State(m);
                case "setSpeed":
                    float speed = Number(cmd, .1, 4);
                    SetInput(m, "_speedInputField", "UpdateSpeed", speed.ToString("R", CultureInfo.CurrentCulture));
                    if (Math.Abs(UnityEngine.Time.timeScale - speed) > .0001f)
                        throw new UiCommandException("unexpected_readback", "Native speed input failed");
                    return State(m);
                case "setBlockLength":
                    var block = Number(cmd, 0.01, 3600);
                    GridLimit(Duration(m), block);
                    SetInput(m, "_blockLengthInputField", "UpdateBlockLength", block.ToString("R", CultureInfo.CurrentCulture));
                    return State(m);
                case "setDivisions":
                    SetInput(m, "_divisionsInputField", "UpdateDivisions", Integer(cmd, 1, 128).ToString(CultureInfo.CurrentCulture));
                    return State(m);
                case "addCameraFovTrack": return AddCameraFov(m);
                case "selectObject":
                    var target = FindObject(cmd);
                    var controller = Studio.Studio.Instance.m_TreeNodeCtrl;
                    if (target.treeNodeObject == null || target.treeNodeObject.imageSelect == null
                        || controller.selectNodes.Any(node => node == null || node.imageSelect == null))
                        throw new UiCommandException("selection_not_ready", "Native tree selection contains unavailable UI nodes");
                    controller.SelectSingle(target.treeNodeObject, false);
                    return State(m);
                case "addObjectTransformTrack": return AddObjectTransform(m, cmd);
                case "selectTrack":
                    var track = FindTrack(m, cmd);
                    var array = Array.CreateInstance(track.GetType(), 1);
                    array.SetValue(track, 0);
                    Call(m, "SelectInterpolable", new[] { array.GetType() }, new object[] { array });
                    return DescribeTrack(m, track);
                case "clearTrackSelection": Call(m, "ClearSelectedInterpolables"); return State(m);
                case "addKeyframe": return AddKeyframe(m, cmd);
                case "setTrackEnabled":
                    var toggledTrack = FindTrack(m, cmd);
                    RequireSupportedTrack(toggledTrack);
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean");
                    WriteField(toggledTrack, "enabled", cmd.value.Value);
                    Call(m, "UpdateInterpolablesView");
                    return DescribeTrack(m, toggledTrack);
                case "selectKeyframe": return SelectKeyframe(m, cmd);
                case "selectKeyframes": return SelectKeys(m, cmd);
                case "selectKeyframesAcrossTracks": return SelectAcross(m, cmd);
                case "applySelectedCurvePreset": return SelectedKeys(m, cmd, true);
                case "clearKeyframeSelection":
                    Call(m, "SelectKeyframes", new[] { PairType(m).MakeArrayType() }, new object[] { Array.CreateInstance(PairType(m), 0) });
                    Call(m, "UpdateKeyframeSelection");
                    return State(m);
                case "previousKeyframe": case "nextKeyframe":
                    if (Objects(ReadField(m, "_selectedKeyframes")).Count != 1)
                        throw new UiCommandException("control_disabled", "Select exactly one keyframe first");
                    Call(m, cmd.action == "previousKeyframe" ? "SelectPreviousKeyframe" : "SelectNextKeyframe");
                    return State(m);
                case "moveKeyframe": return MoveKeyframe(m, cmd);
                case "copyKeyframes": case "cutKeyframes": case "pasteKeyframes": case "clearKeyframeClipboard": return ClipboardAction(m,cmd);
                case "setTrackAlias": case "setTrackColor": case "resetTrackColor": return TrackAppearance(m,cmd);
                case "setTrimRange": case "setTrimEdge": case "trimFromSelection": case "clearTrimRange": case "trimPlan": case "executeTrim": return TrimAction(m,cmd);
                case "useCurrentKeyframeValue": case "useCurrentKeyframeTime":
                case "applyCurvePreset": case "copyCurve": case "pasteCurve": case "invertCurve":
                    return EditSelectedKeyframe(m, cmd);
                case "selectCurvePoint": case "addCurvePoint": case "setCurvePoint": case "removeCurvePoint":
                    return EditCurvePoint(m, cmd);
                case "deleteKeyframe": return DeleteKeyframe(m, cmd);
                case "removeTrack":
                    var victim = FindTrack(m, cmd);
                    RequireSupportedTrack(victim);
                    int id = victim.GetHashCode();
                    Call(m, "RemoveInterpolable", new[] { victim.GetType() }, new[] { victim });
                    if (AllTracks(m).Any(t => t.GetHashCode() == id))
                        throw new UiCommandException("unexpected_readback", "Track still present");
                    return new { removed = id };
                default: throw new UiCommandException("unknown_action", "Unsupported Timeline action");
            }
        }

        private static void GridLimit(float duration, float block)
        {
            if (block <= 0 || duration / block > 2000)
                throw new UiCommandException("invalid_value", "Grid limited to 2000 blocks");
        }
        private static float Number(UiCommand cmd, double min, double max)
        {
            if (!cmd.number.HasValue || double.IsNaN(cmd.number.Value) || double.IsInfinity(cmd.number.Value)
                || cmd.number.Value < min || cmd.number.Value > max)
                throw new UiCommandException("invalid_value", "Expected finite number in range " + min + ".." + max);
            return (float)cmd.number.Value;
        }
        private static int Integer(UiCommand cmd, int min, int max)
        {
            Number(cmd, min, max);
            if (Math.Floor(cmd.number.Value) != cmd.number.Value)
                throw new UiCommandException("invalid_value", "Expected integer");
            return (int)cmd.number.Value;
        }
        private static void SetInput(object m, string field, string callback, string text)
        {
            var input = ReadField(m, field) as InputField;
            if (input == null) throw new UiCommandException("unsupported_layout", "Missing native input field");
            if (!input.interactable) throw new UiCommandException("control_disabled", "Native input is not interactable");
            input.text = text;
            Call(m, callback, new[] { typeof(string) }, new object[] { text });
        }
        private static float Duration(object m) { return (float)ReadStatic(m, "duration"); }
        private static bool Playing(object m) { return (bool)ReadStatic(m, "isPlaying"); }
        private static void SetVisible(object m, bool v) { StaticProperty(m, "InterfaceVisible").SetValue(null, v, null); }
        private static object TimelineToolbarState(object m, bool? requested)
        {
            var type=m.GetType();
            var field=type.GetField("_toolbarButton",BindingFlags.Static|BindingFlags.NonPublic);
            if((type.Module.ModuleVersionId!=new Guid("cc6450b1-ad5e-4cfc-b0ff-39d17d797d42")&&type.Module.ModuleVersionId!=new Guid("78304730-e517-4c2d-897e-20a86b104fd6"))||
                field==null||field.DeclaringType!=type||field.FieldType.FullName!="Timeline.TimelineButton")
                throw new UiCommandException("unsupported_layout","Expected reviewed Timeline toolbar assembly");
            var toolbar=field.GetValue(null);
            if(toolbar==null)throw new UiCommandException("plugin_not_ready","Timeline toolbar not initialized");
            var baseType=toolbar.GetType().BaseType;
            if(toolbar.GetType()!=field.FieldType||baseType==null||baseType.FullName!="KKAPI.Studio.UI.Toolbars.SimpleToolbarButton"||
                baseType.Module.ModuleVersionId!=new Guid("87126a0a-3c8e-4f1d-84d1-35318525cc04")||
                !ReferenceEquals(Property(toolbar,"Owner"),m)||(string)Property(toolbar,"ButtonID")!="Timeline"||
                (bool)Property(toolbar,"IsDisposed"))
                throw new UiCommandException("unsupported_layout","Expected exact Timeline toolbar owner and ABI");
            var button=Property(toolbar,"ButtonObject") as Button;
            var canvas=ReadField(m,"_ui") as Canvas;
            if(button==null||button.image==null||canvas==null)
                throw new UiCommandException("plugin_not_ready","Native Timeline toolbar or canvas unavailable");
            bool before=(bool)ReadStatic(m,"InterfaceVisible");
            bool playing=Playing(m);
            int tracks=AllTracks(m).Count;
            if(requested.HasValue)
            {
                if(playing||!button.IsActive()||!button.IsInteractable())
                    throw new UiCommandException("control_disabled","Pause Timeline and enable its toolbar");
                if(before!=canvas.gameObject.activeSelf||before!=(bool)ReadField(toolbar,"_currentlyShown")||
                    button.image.color!=(before?Color.green:tracks>0?Color.yellow:Color.white))
                    throw new UiCommandException("control_disabled","Wait for native toolbar state to settle");
                if(before!=requested.Value)
                {
                    // Use the exact right-click subject subscribed by TimelineButton.DoClick.
                    var subject=Property(toolbar,"OnClicked");
                    var method=subject==null?null:subject.GetType().GetMethod("OnNext",BindingFlags.Public|BindingFlags.Instance,null,
                        new[]{typeof(PointerEventData.InputButton)},null);
                    if(method==null||method.ReturnType!=typeof(void))
                        throw new UiCommandException("unsupported_layout","Native toolbar right-click subject unavailable");
                    method.Invoke(subject,new object[]{PointerEventData.InputButton.Right});
                }
                // Opening schedules the native toolbar update two frames later. Verify the
                // canvas immediately and expose settlement for bounded client-side polling.
                if((bool)ReadStatic(m,"InterfaceVisible")!=requested.Value||canvas.gameObject.activeSelf!=requested.Value||
                    Playing(m)||AllTracks(m).Count!=tracks)
                    throw new UiCommandException("unexpected_readback","Native toolbar canvas visibility did not retain requested state");
            }
            bool open=(bool)ReadStatic(m,"InterfaceVisible");
            var color=button.image.color;
            bool shown=(bool)ReadField(toolbar,"_currentlyShown");
            return new {buttonId="Timeline",open,canvasActive=canvas.gameObject.activeSelf,
                toolbarShown=shown,playing=Playing(m),tracks=AllTracks(m).Count,
                settled=!Playing(m)&&open==shown&&open==canvas.gameObject.activeSelf&&
                    color==(open?Color.green:tracks>0?Color.yellow:Color.white),
                visible=button.IsActive(),interactable=button.IsInteractable(),
                iconColor=new[]{color.r,color.g,color.b,color.a}};
        }
        private static object State(object m)
        {
            return new
            {
                open = (bool)ReadStatic(m, "InterfaceVisible"), playing = Playing(m),
                time = (float)ReadStatic(m, "playbackTime"), duration = Duration(m), speed = UnityEngine.Time.timeScale,
                fps = (int)ReadField(m, "_desiredFrameRate"),
                blockLength = (float)ReadField(m, "_blockLength"), divisions = (int)ReadField(m, "_divisions"),
                selectedObjectId = SelectedObjectId(m), zoom = (float)ReadField(m, "_zoomLevel"), help = ((GameObject)ReadField(m, "_helpPanel")).activeSelf,
                tracks = AllTracks(m).Count, selected = Objects(ReadField(m, "_selectedInterpolables")).Count, keyframeWindow = ((GameObject)ReadField(m, "_keyframeWindow")).activeSelf, selectedKeyframes = Objects(ReadField(m, "_selectedKeyframes")).Count
            };
        }
        private static List<object> Objects(object list)
        {
            var seq = list as IEnumerable;
            if (seq == null) throw new UiCommandException("unsupported_layout", "Expected native collection");
            return seq.Cast<object>().ToList();
        }
        private static List<object> AllTracks(object m)
        {
            return Objects(CallStatic(m, "GetAllInterpolables", new[] { typeof(bool) }, new object[] { false }));
        }
        private static string Owner(object track) { return (string)ReadField(track, "owner"); }
        private static string Model(object track) { return (string)ReadField(track, "id"); }
        private static IDictionary KeyMap(object track)
        {
            var keys = ReadField(track, "keyframes") as IDictionary;
            if (keys == null) throw new UiCommandException("unsupported_layout", "Expected native keyframe map");
            return keys;
        }
        private static object FindTrack(object m, UiCommand cmd)
        {
            if (!cmd.trackId.HasValue) throw new UiCommandException("invalid_track", "Specify a current trackId from tracks");
            var matches = AllTracks(m).Where(t => t.GetHashCode() == cmd.trackId.Value).ToList();
            if (matches.Count != 1) throw new UiCommandException("track_not_found", "Expected one current matching track");
            return matches[0];
        }
        private static Studio.ObjectCtrlInfo FindObject(UiCommand cmd)
        {
            if (!cmd.objectId.HasValue) throw new UiCommandException("invalid_object", "Specify a live Studio objectId");
            var oci = Studio.Studio.Instance.dicInfo.Values.FirstOrDefault(o => o.objectInfo.dicKey == cmd.objectId.Value);
            if (oci == null) throw new UiCommandException("object_not_found", "Object not found");
            if (!(oci is Studio.OCIItem) && !(oci is Studio.OCIFolder))
                throw new UiCommandException("unsupported_object", "Only ordinary items and folders are supported");
            if (oci.guideObject == null) throw new UiCommandException("unsupported_object", "Root guide is unavailable");
            return oci;
        }
        private static int? SelectedObjectId(object m)
        {
            var oci = ReadField(m, "_selectedOCI") as Studio.ObjectCtrlInfo;
            return oci == null ? (int?)null : oci.objectInfo.dicKey;
        }
        private static int? ObjectId(object track)
        {
            var oci = ReadField(track, "oci") as Studio.ObjectCtrlInfo;
            return oci == null ? (int?)null : oci.objectInfo.dicKey;
        }
        private static bool IsTransformModel(string model)
        {
            return model == "guideObjectPos" || model == "guideObjectRot" || model == "guideObjectScale";
        }
        private static bool SupportedTrack(object track)
        {
            if (Owner(track) != "Timeline") return false;
            if (Model(track) == "cameraFOV") return true;
            if (!IsTransformModel(Model(track))) return false;
            var oci = ReadField(track, "oci") as Studio.ObjectCtrlInfo;
            if (!(oci is Studio.OCIItem) && !(oci is Studio.OCIFolder)) return false;
            return oci.guideObject != null && object.ReferenceEquals(ReadField(track, "parameter"), oci.guideObject)
                && Studio.Studio.Instance.dicInfo.Values.Any(o => object.ReferenceEquals(o, oci));
        }
        private static object AddObjectTransform(object m, UiCommand cmd)
        {
            var oci = FindObject(cmd);
            string model;
            switch (cmd.option)
            {
                case "position": model = "guideObjectPos"; break;
                case "rotation": model = "guideObjectRot"; break;
                case "scale": model = "guideObjectScale"; break;
                default: throw new UiCommandException("invalid_value", "option must be position, rotation or scale");
            }
            // The model resolves its parameter from the currently selected guide. Fail closed
            // until the native selection has propagated; never change a different guide.
            if (!object.ReferenceEquals(ReadField(m, "_selectedOCI"), oci)
                || !object.ReferenceEquals(Studio.GuideObjectManager.Instance.selectObject, oci.guideObject))
                throw new UiCommandException("selection_not_ready", "Select the target root guide first and wait for native selection");
            if (AllTracks(m).Any(t => Owner(t) == "Timeline" && Model(t) == model
                && object.ReferenceEquals(ReadField(t, "parameter"), oci.guideObject)))
                throw new UiCommandException("track_exists", "Root transform track already exists");
            var models = Objects(ReadField(m, "_interpolableModelsList")).Where(t => Owner(t) == "Timeline" && Model(t) == model).ToList();
            if (models.Count != 1) throw new UiCommandException("unsupported_layout", "Expected one native model");
            var track = Call(m, "AddInterpolable", new[] { m.GetType().Assembly.GetType("Timeline.InterpolableModel") }, new[] { models[0] });
            if (track == null || !AllTracks(m).Contains(track) || !SupportedTrack(track) || ObjectId(track) != cmd.objectId)
                throw new UiCommandException("unexpected_readback", "Native root track creation did not match target");
            return DescribeTrack(m, track);
        }
        private static object KeyValue(object track, object key)
        {
            if (!SupportedTrack(track)) return null;
            var native = ReadField(key, "value");
            if (Model(track) == "cameraFOV" && native is float) return native;
            if (native is Vector3)
            {
                var v = (Vector3)native;
                return new[] { v.x, v.y, v.z };
            }
            if (native is Quaternion)
            {
                var q = (Quaternion)native;
                return new[] { q.x, q.y, q.z, q.w };
            }
            return null;
        }
        private static void RequireSupportedTrack(object track)
        {
            if (!SupportedTrack(track))
                throw new UiCommandException("unsupported_track", "Mutation requires built-in Camera FOV or a live item/folder root transform track");
        }
        private static object DescribeTrack(object m, object track)
        {
            var prop = track.GetType().GetProperty("name", Instance);
            if (prop == null) throw new UiCommandException("unsupported_layout", "Missing track name");
            return new { trackId = track.GetHashCode(), owner = Owner(track), model = Model(track),
                name = (string)prop.GetValue(track, null), objectId = ObjectId(track), writable = SupportedTrack(track), enabled = (bool)ReadField(track, "enabled"),
                selected = Objects(ReadField(m, "_selectedInterpolables")).Contains(track), keyframes = KeyMap(track).Count };
        }
        private static object Page(int total, int offset, object[] items)
        {
            int? next = offset < total && items.Length < total - offset ? (int?)(offset + items.Length) : null;
            return new { total, offset, nextOffset = next, items };
        }
        // Native search builds every permutation of AND terms. Bound expansion before invoking it.
        private static void ValidateSearch(string search)
        {
            if (search == null || search.Length > 64 || search.Any(char.IsControl)
                || search.Split('|').Length > 4 || search.Split('|').Any(s => s.Split('&', ',').Length > 3)
                || search.Count(c => c == '*') > 2 || search.Count(c => c == '?') > 4)
                throw new UiCommandException("invalid_search", "Search limited to 64 characters, 4 OR clauses, 3 AND terms per clause, 2 stars and 4 question marks");
        }
        private static List<object> ActiveRows(object m, string field)
        {
            return Objects(ReadField(m, field)).Where(r => {
                var go = ReadField(r, "gameObject") as GameObject;
                return go != null && go.activeSelf;
            }).ToList();
        }
        private static object FilterState(object m)
        {
            return new { search = ((InputField)ReadField(m, "_interpolablesSearchField")).text, all = ((Toggle)ReadField(m, "_allToggle")).isOn,
                selectedObjectId = SelectedObjectId(m), visibleTracks = ActiveRows(m, "_displayedInterpolables").Count,
                visibleModels = ActiveRows(m, "_displayedInterpolableModels").Count, headers = ActiveRows(m, "_displayedOwnerHeader").Count };
        }
        private static object VisibleModels(object m, UiCommand cmd)
        {
            var rows = ActiveRows(m, "_displayedInterpolableModels");
            return Page(rows.Count, cmd.offset, rows.Skip(cmd.offset).Take(cmd.limit).Select(r => {
                var model = ReadField(r, "model");
                string id = Model(model);
                return (object)new { owner = Owner(model), model = id, name = ((Text)ReadField(r, "name")).text,
                    supported = Owner(model) == "Timeline" && (id == "cameraFOV" || IsTransformModel(id)) };
            }).ToArray());
        }
        private static object VisibleTracks(object m, UiCommand cmd)
        {
            var rows = ActiveRows(m, "_displayedInterpolables");
            return Page(rows.Count, cmd.offset, rows.Skip(cmd.offset).Take(cmd.limit).Select(r => {
                var track = ReadField(ReadField(r, "interpolable"), "obj");
                return (object)new { trackId = track.GetHashCode(), owner = Owner(track), model = Model(track), objectId = ObjectId(track),
                    name = ((Text)ReadField(r, "name")).text, enabled = ((Toggle)ReadField(r, "enabled")).isOn };
            }).ToArray());
        }
        private static object DescribeHeader(object r, int index)
        {
            var group = ReadField(r, "group");
            return new { row = index, name = ((Text)ReadField(r, "name")).text, kind = group == null ? "owner" : "group",
                expanded = group == null ? (bool)ReadField(r, "expanded") : (bool)ReadField(ReadField(group, "obj"), "expanded") };
        }
        private static object HeaderPage(object m, UiCommand cmd)
        {
            var rows = ActiveRows(m, "_displayedOwnerHeader");
            return Page(rows.Count, cmd.offset, rows.Skip(cmd.offset).Take(cmd.limit).Select((r,i) => DescribeHeader(r, cmd.offset + i)).ToArray());
        }
        private static object SetHeaderExpanded(object m, UiCommand cmd)
        {
            var rows = ActiveRows(m, "_displayedOwnerHeader");
            if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean");
            if (!cmd.row.HasValue || cmd.row.Value < 0 || cmd.row.Value >= rows.Count)
                throw new UiCommandException("row_mismatch", "Expected current header row");
            var r = rows[cmd.row.Value];
            if (((Text)ReadField(r, "name")).text != cmd.name || cmd.category != "owner" || ReadField(r, "group") != null
                || rows.Count(x => ReadField(x, "group") == null && ((Text)ReadField(x, "name")).text == cmd.name) != 1)
                throw new UiCommandException("row_mismatch", "Expected unique owner header identity");
            if ((bool)ReadField(r, "expanded") != cmd.value.Value)
            {
                WriteField(r, "expanded", cmd.value.Value);
                Call(m, "UpdateInterpolablesView");
            }
            var refreshed = ActiveRows(m, "_displayedOwnerHeader");
            var found = refreshed.Where(x => ReadField(x, "group") == null && ((Text)ReadField(x, "name")).text == cmd.name).ToList();
            if (found.Count != 1 || (bool)ReadField(found[0], "expanded") != cmd.value.Value)
                throw new UiCommandException("unexpected_readback", "Native header did not retain requested expansion");
            return DescribeHeader(found[0], refreshed.IndexOf(found[0]));
        }
        private static object Tracks(object m, UiCommand cmd)
        {
            var list = AllTracks(m).OrderBy(t => t.GetHashCode()).ToList();
            return Page(list.Count, cmd.offset, list.Skip(cmd.offset).Take(cmd.limit).Select(t => DescribeTrack(m, t)).ToArray());
        }
        private static object AddCameraFov(object m)
        {
            if (AllTracks(m).Any(t => Owner(t) == "Timeline" && Model(t) == "cameraFOV"))
                throw new UiCommandException("track_exists", "Camera FOV track already exists");
            var models = Objects(ReadField(m, "_interpolableModelsList")).Where(t => Owner(t) == "Timeline" && Model(t) == "cameraFOV").ToList();
            if (models.Count != 1) throw new UiCommandException("unsupported_layout", "Expected one Camera FOV model");
            var modelType = m.GetType().Assembly.GetType("Timeline.InterpolableModel");
            var track = Call(m, "AddInterpolable", new[] { modelType }, new[] { models[0] });
            if (track == null || !AllTracks(m).Contains(track))
                throw new UiCommandException("unexpected_readback", "Native track creation failed");
            return DescribeTrack(m, track);
        }
        private static object Keyframes(object m, UiCommand cmd)
        {
            var track = FindTrack(m, cmd);
            var map = KeyMap(track);
            var times = map.Keys.Cast<float>().OrderBy(t => t).ToList();
            var items = times.Skip(cmd.offset).Take(cmd.limit).Select(t =>
            {
                return (object)new { time = t, value = KeyValue(track, map[t]), selected = IsKeyframeSelected(m, map[t]) };
            }).ToArray();
            return Page(times.Count, cmd.offset, items);
        }
        private static object AddKeyframe(object m, UiCommand cmd)
        {
            var track = FindTrack(m, cmd);
            RequireSupportedTrack(track);
            var time = Number(cmd, 0, Duration(m));
            var map = KeyMap(track);
            if (map.Keys.Cast<float>().Any(t => Math.Abs(t - time) < 0.001f))
                throw new UiCommandException("keyframe_exists", "Keyframe already exists near this time");
            int before = map.Count;
            Call(m, "AddKeyframe", new[] { track.GetType(), typeof(float) }, new object[] { track, time });
            if (!map.Contains(time) || map.Count != before + 1)
                throw new UiCommandException("unexpected_readback", "Native keyframe creation failed");
            return new { trackId = track.GetHashCode(), time, value = KeyValue(track, map[time]) };
        }
        private static Type PairType(object m)
        {
            var keyType = m.GetType().Assembly.GetType("Timeline.Keyframe");
            if (keyType == null) throw new UiCommandException("unsupported_layout", "Missing native keyframe type");
            return typeof(KeyValuePair<,>).MakeGenericType(typeof(float), keyType);
        }
        private static bool IsKeyframeSelected(object m, object keyframe)
        {
            return Objects(ReadField(m, "_selectedKeyframes")).Any(pair =>
                object.ReferenceEquals(pair.GetType().GetProperty("Value").GetValue(pair, null), keyframe));
        }
        private static object FindKeyframe(object track, float time)
        {
            var map = KeyMap(track);
            if (!map.Contains(time)) throw new UiCommandException("keyframe_not_found", "Use an exact time from keyframes");
            return map[time];
        }
        private static Array PairArray(object m, float time, object keyframe)
        {
            var type = PairType(m);
            var array = Array.CreateInstance(type, 1);
            array.SetValue(Activator.CreateInstance(type, new object[] { time, keyframe }), 0);
            return array;
        }
        private static object SelectKeys(object m, UiCommand cmd)
        {
            var track = FindTrack(m, cmd);
            RequireSupportedTrack(track);
            var times = cmd.vector;
            if (times == null || times.Length < 1 || times.Length > 32 ||
                times.Any(t => float.IsNaN(t) || float.IsInfinity(t) || t < 0) ||
                times.Distinct().Count() != times.Length)
                throw new UiCommandException("invalid_value", "Expected 1..32 unique finite key times");
            var type = PairType(m);
            var array = Array.CreateInstance(type, times.Length);
            for (int i = 0; i < times.Length; i++)
                array.SetValue(Activator.CreateInstance(type, new object[] { times[i], FindKeyframe(track, times[i]) }), i);
            Call(m, "SelectKeyframes", new[] { array.GetType() }, new object[] { array });
            if (Objects(ReadField(m, "_selectedKeyframes")).Count != times.Length ||
                times.Any(t => !IsKeyframeSelected(m, FindKeyframe(track, t))))
                throw new UiCommandException("unexpected_readback", "Native multiselection failed");
            return SelectedKeys(m, cmd, false);
        }
        private static object TrackById(object m,int id)
        {
            var matches=AllTracks(m).Where(t=>t.GetHashCode()==id).ToArray();
            if(matches.Length!=1)throw new UiCommandException("track_not_found","Use unique current track ID");
            RequireSupportedTrack(matches[0]);return matches[0];
        }
        private static object SelectAcross(object m,UiCommand cmd)
        {
            var ids=cmd.trackIds;var times=cmd.vector;
            if(cmd.trackId.HasValue||ids==null||times==null||ids.Length!=times.Length||ids.Length<1||ids.Length>32||
                times.Any(t=>float.IsNaN(t)||float.IsInfinity(t)||t<0))
                throw new UiCommandException("invalid_value","Expected 1..32 paired track IDs and exact times");
            var type=PairType(m);var array=Array.CreateInstance(type,ids.Length);var keys=new List<object>();
            for(int i=0;i<ids.Length;i++)
            {
                var key=FindKeyframe(TrackById(m,ids[i]),times[i]);
                if(keys.Any(k=>ReferenceEquals(k,key)))throw new UiCommandException("invalid_value","Duplicate key");
                keys.Add(key);
                array.SetValue(Activator.CreateInstance(type,new object[]{times[i],key}),i);
            }
            Call(m,"SelectKeyframes",new[]{array.GetType()},new object[]{array});
            if(Objects(ReadField(m,"_selectedKeyframes")).Count!=keys.Count||keys.Any(k=>!IsKeyframeSelected(m,k)))
                throw new UiCommandException("unexpected_readback","Native cross-track selection failed");
            return SelectedKeys(m,cmd,false);
        }
        private static object Tree(object m){return ReadField(m,"_interpolablesTree");}
        private static object Property(object o,string name)
        {
            var p=o.GetType().GetProperty(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);
            if(p==null)throw new UiCommandException("unsupported_layout","Missing tree property "+name);
            return p.GetValue(o,null);
        }
        private static List<object> RootNodes(object m){return Objects(Property(Tree(m),"tree"));}
        private static bool IsGroup(object n){return Property(n,"type").ToString()=="Group";}
        private static List<object> Children(object n){return Objects(Property(n,"children"));}
        private static string GroupName(object n){return (string)ReadField(ReadField(n,"obj"),"name");}
        private static object GroupInfo(object n)
        {
            var children=Children(n);
            return new {itemKey=n.GetHashCode().ToString(CultureInfo.InvariantCulture),name=GroupName(n),
                expanded=(bool)ReadField(ReadField(n,"obj"),"expanded"),
                trackIds=children.Where(x=>!IsGroup(x)).Select(x=>ReadField(x,"obj").GetHashCode()).ToArray(),
                nestedGroups=children.Count(IsGroup)};
        }
        private static object GroupPage(object m,UiCommand cmd)
        {
            var groups=RootNodes(m).Where(IsGroup).ToArray();
            return Page(groups.Length,cmd.offset,groups.Skip(cmd.offset).Take(cmd.limit).Select(GroupInfo).ToArray());
        }
        private sealed class TreeEntry
        {
            public object node,parent;
            public int row,depth;
        }
        private static void WalkTree(List<TreeEntry> rows,List<object> nodes,object parent,int depth)
        {
            if(depth>16)throw new UiCommandException("unsupported_group","Native group nesting exceeds 16 levels");
            for(int i=0;i<nodes.Count;i++)
            {
                var n=nodes[i];
                if(n==null||rows.Count>=512||rows.Any(r=>ReferenceEquals(r.node,n))||
                    !ReferenceEquals(Property(n,"parent"),parent))
                    throw new UiCommandException("unsupported_group","Native tree is too large or inconsistent");
                rows.Add(new TreeEntry{node=n,parent=parent,row=i,depth=depth});
                if(IsGroup(n))WalkTree(rows,Children(n),n,depth+1);
            }
        }
        private static List<TreeEntry> TreeEntries(object m)
        {
            var rows=new List<TreeEntry>();WalkTree(rows,RootNodes(m),null,0);return rows;
        }
        private static string GroupKey(object n){return n==null?"root":n.GetHashCode().ToString(CultureInfo.InvariantCulture);}
        private static object TreeRow(TreeEntry r)
        {
            var isGroup=IsGroup(r.node);
            var obj=ReadField(r.node,"obj");
            return new{kind=isGroup?"group":"track",parentKey=GroupKey(r.parent),row=r.row,depth=r.depth,
                itemKey=isGroup?GroupKey(r.node):null,name=isGroup?GroupName(r.node):(string)Property(obj,"name"),
                expanded=isGroup?(bool?)ReadField(obj,"expanded"):null,
                trackId=isGroup?(int?)null:obj.GetHashCode(),writable=isGroup?(bool?)null:SupportedTrack(obj)};
        }
        private static object GroupTree(object m,UiCommand cmd)
        {
            var rows=TreeEntries(m);
            return Page(rows.Count,cmd.offset,rows.Skip(cmd.offset).Take(cmd.limit).Select(TreeRow).ToArray());
        }
        private static object[] DescendantLeaves(object node)
        {
            return Children(node).SelectMany(n=>IsGroup(n)?DescendantLeaves(n):new[]{n}).ToArray();
        }
        private static void RequireGroupTree(object m,object g)
        {
            var leaves=DescendantLeaves(g);
            if(leaves.Length==0)throw new UiCommandException("unsupported_group","Nonempty group required");
            var tracks=AllTracks(m);
            foreach(var leaf in leaves)
            {
                var t=ReadField(leaf,"obj");
                if(!tracks.Any(x=>ReferenceEquals(x,t)))throw new UiCommandException("track_not_found","Stale group track");
                RequireSupportedTrack(t);
            }
        }
        private static object ExactGroup(object m,string key,string name)
        {
            var groups=TreeEntries(m).Where(r=>IsGroup(r.node)&&GroupKey(r.node)==key&&GroupName(r.node)==name).ToArray();
            if(groups.Length!=1)throw new UiCommandException("group_not_found","Use exact current group key and name");
            var g=groups[0].node;RequireGroupTree(m,g);return g;
        }
        private static object Group(object m,UiCommand cmd){return ExactGroup(m,cmd.itemKey,cmd.name);}
        private static bool WithinGroup(object node,object ancestor)
        {
            for(var n=node;n!=null;n=Property(n,"parent"))if(ReferenceEquals(n,ancestor))return true;
            return false;
        }
        private static object TreeAction(object m,UiCommand cmd)
        {
            var tree=Tree(m);var t=tree.GetType();var types=t.GetGenericArguments();
            var nodeType=m.GetType().Assembly.GetType("Timeline.INode");
            var entries=TreeEntries(m);
            if(cmd.action=="nestTracks")
            {
                var g=ExactGroup(m,cmd.itemKey,cmd.name);
                ValidateGroupName(m,cmd.search);
                var ids=cmd.trackIds;
                if(ids==null||ids.Length<2||ids.Length>16||ids.Distinct().Count()!=ids.Length)
                    throw new UiCommandException("invalid_value","Expected 2..16 unique immediate child track IDs");
                var tracks=ids.Select(id=>TrackById(m,id)).ToArray();
                if(tracks.Any(track=>!Children(g).Any(n=>!IsGroup(n)&&ReferenceEquals(ReadField(n,"obj"),track))))
                    throw new UiCommandException("selection_mismatch","Every track must be an immediate child of exact group");
                var depth=entries.Single(r=>ReferenceEquals(r.node,g)).depth;
                if(depth>=15||entries.Count>=512)throw new UiCommandException("unsupported_group","Native hierarchy size limit");
                var arr=Array.CreateInstance(types[0],tracks.Length);
                for(int i=0;i<tracks.Length;i++)arr.SetValue(tracks[i],i);
                var data=Activator.CreateInstance(types[1],true);
                WriteField(data,"name",cmd.search);WriteField(data,"expanded",true);
                var method=t.GetMethod("GroupTogether",new[]{typeof(IEnumerable<>).MakeGenericType(types[0]),types[1]});
                if(method==null)throw new UiCommandException("unsupported_layout","Native group creation missing");
                var nested=method.Invoke(tree,new[]{(object)arr,data});
                if(!ReferenceEquals(Property(nested,"parent"),g)||!Children(g).Contains(nested)||Children(nested).Count!=tracks.Length)
                    throw new UiCommandException("unexpected_readback","Nested group creation failed");
                Call(m,"UpdateInterpolablesView");
                return GroupInfo(nested);
            }
            bool group=cmd.action=="reparentGroup"||cmd.action=="moveGroup";
            object node;
            if(group)node=ExactGroup(m,cmd.itemKey,cmd.name);
            else
            {
                if(!cmd.trackId.HasValue)throw new UiCommandException("invalid_track","Exact trackId required");
                var track=TrackById(m,cmd.trackId.Value);
                var leaf=entries.SingleOrDefault(r=>!IsGroup(r.node)&&ReferenceEquals(ReadField(r.node,"obj"),track));
                if(leaf==null)throw new UiCommandException("track_not_found","Native tree track missing");
                node=leaf.node;
                if(leaf.parent==null)
                {
                    if(cmd.itemKey!="root")throw new UiCommandException("selection_mismatch","Use root itemKey for root track");
                }
                else if(!ReferenceEquals(ExactGroup(m,cmd.itemKey,cmd.name),leaf.parent))
                    throw new UiCommandException("selection_mismatch","Track not in exact parent group");
            }
            var entry=entries.Single(r=>ReferenceEquals(r.node,node));
            if(cmd.row!=entry.row)throw new UiCommandException("selection_mismatch","Use exact current sibling row");
            if(cmd.action=="moveGroup"||cmd.action=="moveGroupTrack")
            {
                var siblings=entry.parent==null?RootNodes(m):Children(entry.parent);
                int next;
                if(cmd.option=="up")next=entry.row-1;else if(cmd.option=="down")next=entry.row+1;
                else throw new UiCommandException("invalid_value","Expected up or down");
                if(next<0||next>=siblings.Count)throw new UiCommandException("history_boundary","No adjacent sibling in that direction");
                var neighbor=siblings[next];
                if(IsGroup(neighbor))RequireGroupTree(m,neighbor);else RequireSupportedTrack(ReadField(neighbor,"obj"));
                var method=t.GetMethod(cmd.option=="up"?"MoveUp":"MoveDown",new[]{nodeType});
                if(method==null)throw new UiCommandException("unsupported_layout","Native reorder method missing");
                method.Invoke(tree,new[]{node});
                var actual=entry.parent==null?RootNodes(m):Children(entry.parent);
                if(!ReferenceEquals(actual[next],node)||!ReferenceEquals(actual[entry.row],neighbor))
                    throw new UiCommandException("unexpected_readback","Native sibling reorder mismatch");
            }
            else
            {
                var target=cmd.option=="root"?null:ExactGroup(m,cmd.option,cmd.search);
                if(ReferenceEquals(target,entry.parent))throw new UiCommandException("selection_mismatch","Node already in destination");
                if(group&&target!=null&&WithinGroup(target,node))
                    throw new UiCommandException("invalid_value","Cannot parent a group into itself or its descendants");
                int subtreeDepth=group?entries.Where(r=>WithinGroup(r.node,node)).Max(r=>r.depth)-entry.depth:0;
                int destinationDepth=target==null?0:entries.Single(r=>ReferenceEquals(r.node,target)).depth+1;
                if(destinationDepth+subtreeDepth>16)throw new UiCommandException("unsupported_group","Native hierarchy depth limit");
                var groupNode=(target??entry.parent??node).GetType();
                if(!IsGroup(target??entry.parent??node))throw new UiCommandException("unsupported_layout","Native group type unavailable");
                var method=t.GetMethod("ParentTo",new[]{nodeType,groupNode});
                if(method==null)throw new UiCommandException("unsupported_layout","Native parent method missing");
                method.Invoke(tree,new[]{node,target});
                var actual=target==null?RootNodes(m):Children(target);
                if(!ReferenceEquals(Property(node,"parent"),target)||!actual.Any(n=>ReferenceEquals(n,node)))
                    throw new UiCommandException("unexpected_readback","Native reparent mismatch");
            }
            Call(m,"UpdateInterpolablesView");
            return TreeRow(TreeEntries(m).Single(r=>ReferenceEquals(r.node,node)));
        }
        private static void ValidateGroupName(object m,string name)
        {
            if(string.IsNullOrEmpty(name)||name!=name.Trim()||name.Length>64||name.Any(char.IsControl)||
                TreeEntries(m).Any(r=>IsGroup(r.node)&&GroupName(r.node)==name))
                throw new UiCommandException("invalid_value","Unique nonempty group name, max 64 characters");
        }
        private static object GroupAction(object m,UiCommand cmd)
        {
            var tree=Tree(m);var t=tree.GetType();var args=t.GetGenericArguments();
            var groupType=args[1];var trackType=args[0];
            var nodeType=m.GetType().Assembly.GetType("Timeline.INode");
            if(cmd.action=="groupTracks")
            {
                ValidateGroupName(m,cmd.name);
                var ids=cmd.trackIds;
                if(ids==null||ids.Length<2||ids.Length>16||ids.Distinct().Count()!=ids.Length)
                    throw new UiCommandException("invalid_value","Expected 2..16 unique supported root track IDs");
                var tracks=ids.Select(id=>TrackById(m,id)).ToArray();
                var roots=RootNodes(m);
                if(tracks.Any(track=>!roots.Any(n=>!IsGroup(n)&&ReferenceEquals(ReadField(n,"obj"),track))))
                    throw new UiCommandException("unsupported_group","Only ungrouped root tracks supported");
                var arr=Array.CreateInstance(trackType,tracks.Length);
                for(int i=0;i<tracks.Length;i++)arr.SetValue(tracks[i],i);
                var group=Activator.CreateInstance(groupType,true);
                WriteField(group,"name",cmd.name);WriteField(group,"expanded",true);
                var method=t.GetMethod("GroupTogether",new[]{typeof(IEnumerable<>).MakeGenericType(trackType),groupType});
                if(method==null)throw new UiCommandException("unsupported_layout","Native group creation missing");
                var g=method.Invoke(tree,new[]{(object)arr,group});
                Call(m,"UpdateInterpolablesView");
                if(!RootNodes(m).Contains(g)||Children(g).Count!=tracks.Length)
                    throw new UiCommandException("unexpected_readback","Native group creation failed");
                return GroupInfo(g);
            }
            var current=Group(m,cmd);var data=ReadField(current,"obj");
            var children=Children(current);
            if(cmd.action=="renameGroup")
            {
                ValidateGroupName(m,cmd.search);WriteField(data,"name",cmd.search);
            }
            else if(cmd.action=="setGroupExpanded")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean");
                WriteField(data,"expanded",cmd.value.Value);
            }
            else if(cmd.action=="setGroupEnabled")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean");
                foreach(var leaf in DescendantLeaves(current))WriteField(ReadField(leaf,"obj"),"enabled",cmd.value.Value);
            }
            else if(cmd.action=="selectGroupTracks")
            {
                var leaves=DescendantLeaves(current);
                var arr=Array.CreateInstance(trackType,leaves.Length);
                for(int i=0;i<leaves.Length;i++)arr.SetValue(ReadField(leaves[i],"obj"),i);
                Call(m,"SelectInterpolable",new[]{arr.GetType()},new object[]{arr});
                return State(m);
            }
            else if(cmd.action=="ungroupTrack")
            {
                if(!cmd.trackId.HasValue)throw new UiCommandException("invalid_track","Exact track ID required");
                var track=TrackById(m,cmd.trackId.Value);
                var leaf=children.SingleOrDefault(n=>!IsGroup(n)&&ReferenceEquals(ReadField(n,"obj"),track));
                if(leaf==null)throw new UiCommandException("track_not_found","Track not in exact group");
                var method=t.GetMethod("ParentTo",new[]{nodeType,current.GetType()});
                if(method==null)throw new UiCommandException("unsupported_layout","Native group parent method missing");
                method.Invoke(tree,new[]{leaf,null});
                Call(m,"UpdateInterpolablesView");
                if(!RootNodes(m).Contains(leaf))throw new UiCommandException("unexpected_readback","Track not restored to root");
                return new {trackId=cmd.trackId.Value,groupExists=TreeEntries(m).Any(r=>ReferenceEquals(r.node,current))};
            }
            else throw new UiCommandException("unknown_action","Unknown group action");
            Call(m,"UpdateInterpolablesView");
            return GroupInfo(current);
        }
        private static float[] ColorVector(Color c){return new[]{c.r,c.g,c.b,c.a};}
        private static object TrackAppearance(object m,UiCommand cmd)
        {
            var track=FindTrack(m,cmd);RequireSupportedTrack(track);
            var rows=ActiveRows(m,"_displayedInterpolables");
            var matches=rows.Where(r=>ReferenceEquals(ReadField(ReadField(r,"interpolable"),"obj"),track)).ToArray();
            if(matches.Length!=1)throw new UiCommandException("control_disabled","Expose the exact native track row first");
            var display=matches[0];var row=rows.IndexOf(display);
            var label=(Text)ReadField(display,"name");
            if(cmd.action!="trackAppearance")
            {
                if(cmd.row!=row||cmd.name!=label.text)throw new UiCommandException("selection_mismatch","Use exact visible track row and displayed name");
                if(((InputField)ReadField(m,"_interpolablesSearchField")).text.Length!=0)
                    throw new UiCommandException("control_disabled","Clear native search before changing track appearance");
                var input=(InputField)ReadField(display,"inputField");
                if(input.gameObject.activeSelf)throw new UiCommandException("control_disabled","Native alias editor already active");
                if(cmd.action=="setTrackAlias")
                {
                    if(cmd.search==null||cmd.search.Length>64||cmd.search!=cmd.search.Trim()||cmd.search.Any(char.IsControl))
                        throw new UiCommandException("invalid_value","Alias must be trimmed, max 64 characters; empty resets");
                    // Native context-menu alias callback writes trimmed alias then refreshes.
                    WriteField(track,"alias",cmd.search);
                }
                else
                {
                    Color color=Color.white;
                    if(cmd.action=="setTrackColor")
                    {
                        if(cmd.vector==null||cmd.vector.Length!=3||cmd.vector.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||x<0||x>1))
                            throw new UiCommandException("invalid_value","Expected RGB values 0..1");
                        color=new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],1);
                    }
                    WriteField(track,"color",color);
                }
                Call(m,"UpdateInterpolablesView");
                rows=ActiveRows(m,"_displayedInterpolables");
                matches=rows.Where(r=>ReferenceEquals(ReadField(ReadField(r,"interpolable"),"obj"),track)).ToArray();
                if(matches.Length!=1)throw new UiCommandException("unexpected_readback","Native row unavailable after appearance update");
                display=matches[0];row=rows.IndexOf(display);label=(Text)ReadField(display,"name");
            }
            var alias=(string)ReadField(track,"alias");var colorValue=(Color)ReadField(track,"color");
            var background=((Image)ReadField(display,"background")).color;
            var grid=((RawImage)ReadField(display,"gridBackground")).color;
            if(cmd.action!="trackAppearance"&&(!string.IsNullOrEmpty(alias)&&label.text!=alias||
                background!=colorValue||grid!=new Color(colorValue.r,colorValue.g,colorValue.b,.825f)))
                throw new UiCommandException("unexpected_readback","Native label/color mismatch");
            return new{trackId=track.GetHashCode(),row,name=label.text,alias,color=ColorVector(colorValue),background=ColorVector(background),
                grid=ColorVector(grid),textColor=ColorVector(label.color)};
        }
        private static RectTransform TrimOverlay(object m)
        {
            var overlay=ReadField(m,"_trimRangeOverlay") as RectTransform;
            if(overlay==null)throw new UiCommandException("plugin_not_ready","Native trim overlay unavailable");
            return overlay;
        }
        private static object TrimState(object m)
        {
            var overlay=TrimOverlay(m);bool has=(bool)ReadField(m,"_hasTrimRange");
            return new{available=!(bool)ReadField(m,"_trimDisabled"),hasRange=has,
                start=has?(float?)ReadField(m,"_trimRangeStart"):null,end=has?(float?)ReadField(m,"_trimRangeEnd"):null,
                selecting=(bool)ReadField(m,"_isTrimRangeSelecting"),dragging=(bool)ReadField(m,"_trimRangeDragging"),
                overlayVisible=overlay.gameObject.activeSelf,width=overlay.rect.width,duration=Duration(m)};
        }
        private static void CheckTrimRange(object m,float start,float end)
        {
            if(float.IsNaN(start)||float.IsNaN(end)||float.IsInfinity(start)||float.IsInfinity(end)||
                start<0||end>Duration(m)||end-start<.01f)
                throw new UiCommandException("invalid_value","Expected finite ordered trim range within duration, length >= 0.01");
        }
        private static void SetTrimRange(object m,float start,float end)
        {
            CheckTrimRange(m,start,end);
            Call(m,"SetTrimRange",new[]{typeof(float),typeof(float)},new object[]{start,end});
            if(!(bool)ReadField(m,"_hasTrimRange")||(float)ReadField(m,"_trimRangeStart")!=start||
               (float)ReadField(m,"_trimRangeEnd")!=end||!TrimOverlay(m).gameObject.activeSelf)
                throw new UiCommandException("unexpected_readback","Native trim range/overlay mismatch");
        }
        private sealed class TrimTrackPlan
        {
            public object track;
            public float[] times;
            public Dictionary<float,object> retained;
            public int removed,added;
        }
        private sealed class TrimPreview
        {
            public string token;
            public float start,end,duration;
            public TrimTrackPlan[] tracks;
        }
        private static string Fmt(float value){return value.ToString("R",CultureInfo.InvariantCulture);}
        private static void AddTrimValue(StringBuilder b,object value)
        {
            if(value is float)b.Append(Fmt((float)value));
            else if(value is Vector3){var v=(Vector3)value;b.Append(Fmt(v.x)).Append(',').Append(Fmt(v.y)).Append(',').Append(Fmt(v.z));}
            else if(value is Quaternion){var q=(Quaternion)value;b.Append(Fmt(q.x)).Append(',').Append(Fmt(q.y)).Append(',').Append(Fmt(q.z)).Append(',').Append(Fmt(q.w));}
            else throw new UiCommandException("unsupported_track","Unsupported trim value");
            b.Append('|');
        }
        private static TrimPreview BuildTrimPreview(object m)
        {
            if(!(bool)ReadField(m,"_hasTrimRange"))throw new UiCommandException("control_disabled","Select native trim range first");
            var start=(float)ReadField(m,"_trimRangeStart");var end=(float)ReadField(m,"_trimRangeEnd");CheckTrimRange(m,start,end);
            var duration=Duration(m);var tracks=AllTracks(m);
            if(tracks.Count==0||tracks.Count>32||tracks.Sum(t=>KeyMap(t).Count)>512)
                throw new UiCommandException("selection_limit","Trim requires 1..32 tracks and <=512 total keys");
            var b=new StringBuilder();b.Append(Fmt(start)).Append('|').Append(Fmt(end)).Append('|').Append(Fmt(duration)).Append('|');
            var plans=new List<TrimTrackPlan>();
            foreach(var track in tracks.OrderBy(t=>t.GetHashCode()))
            {
                RequireSupportedTrack(track);
                if(!(bool)ReadField(track,"enabled"))throw new UiCommandException("unsupported_track","Every native track must be enabled for verified boundary sampling");
                var map=KeyMap(track);var times=map.Keys.Cast<float>().OrderBy(x=>x).ToArray();
                // Restrict the initial API to well-bracketed edge samples. Avoid empty-track
                // removal and out-of-interval extrapolation in the native destructive operation.
                if(times.Length<2||times[0]>start||times[times.Length-1]<end||
                    times.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||x<0||x>duration))
                    throw new UiCommandException("unsupported_track","All tracks must bracket both trim edges with valid keys");
                if(times.Any(x=>(Math.Abs(x-start)<.001f&&x!=start)||(Math.Abs(x-end)<.001f&&x!=end))||
                    times.Skip(1).Where((x,i)=>x-times[i]<.001f).Any())
                    throw new UiCommandException("keyframe_exists","Near-duplicate key or trim edge");
                b.Append(track.GetHashCode()).Append('|').Append(Owner(track)).Append('|').Append(Model(track)).Append('|');
                foreach(float time in times)
                {
                    var key=map[time];b.Append(Fmt(time)).Append('|');AddTrimValue(b,ReadField(key,"value"));
                    var curve=(AnimationCurve)ReadField(key,"curve");
                    if(curve.length==0||curve.length>128)throw new UiCommandException("selection_limit","Unsupported curve size for trim");
                    foreach(var k in curve.keys)b.Append(Fmt(k.time)).Append(',').Append(Fmt(k.value)).Append(',').Append(Fmt(k.inTangent)).Append(',').Append(Fmt(k.outTangent)).Append(';');
                    b.Append('|');
                }
                var kept=times.Where(x=>x>=start&&x<=end).ToList();
                var retained=kept.ToDictionary(x=>x,x=>ReadField(map[x],"value"));
                int added=0,removed=times.Length-kept.Count;
                if(!kept.Contains(start)){kept.Add(start);added++;}
                if(!kept.Contains(end)){kept.Add(end);added++;}
                plans.Add(new TrimTrackPlan{track=track,times=kept.OrderBy(x=>x).ToArray(),retained=retained,removed=removed,added=added});
            }
            using(var sha=SHA256.Create())
            {
                return new TrimPreview{token=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(b.ToString()))).Replace("-",""),
                    start=start,end=end,duration=duration,tracks=plans.ToArray()};
            }
        }
        private static object TrimAction(object m,UiCommand cmd)
        {
            TrimOverlay(m);
            if((bool)ReadField(m,"_trimDisabled")||(bool)ReadField(m,"_isTrimRangeSelecting")||(bool)ReadField(m,"_trimRangeDragging"))
                throw new UiCommandException("control_disabled","Native trim disabled or range gesture active");
            if(cmd.action=="clearTrimRange"){Call(m,"ClearTrimRange");return TrimState(m);}
            if(cmd.action=="setTrimRange")
            {
                if(cmd.vector==null||cmd.vector.Length!=2)throw new UiCommandException("invalid_value","Expected start/end vector");
                SetTrimRange(m,cmd.vector[0],cmd.vector[1]);return TrimState(m);
            }
            if(cmd.action=="setTrimEdge")
            {
                if(cmd.option!="start"&&cmd.option!="end")throw new UiCommandException("invalid_value","Expected start or end");
                var cursor=(float)ReadField(m,"_playbackTime");
                if(Math.Abs(Number(cmd,0,Duration(m))-cursor)>.00001f)throw new UiCommandException("selection_mismatch","Use exact cursor time");
                bool has=(bool)ReadField(m,"_hasTrimRange");
                float start=cmd.option=="start"?cursor:has?(float)ReadField(m,"_trimRangeStart"):0;
                float end=cmd.option=="end"?cursor:has?(float)ReadField(m,"_trimRangeEnd"):Duration(m);
                CheckTrimRange(m,start,end);
                Call(m,"SetTrimRangeEdge",new[]{typeof(bool),typeof(float)},new object[]{cmd.option=="start",cursor});
                if(!(bool)ReadField(m,"_hasTrimRange")||(float)ReadField(m,"_trimRangeStart")!=start||(float)ReadField(m,"_trimRangeEnd")!=end)
                    throw new UiCommandException("unexpected_readback","Native trim edge mismatch");
                return TrimState(m);
            }
            if(cmd.action=="trimFromSelection")
            {
                var keys=ReadKeyPairs(m,"_selectedKeyframes");ExactSelectedClipboard(m,cmd,keys);
                SetTrimRange(m,keys.Min(k=>k.time),keys.Max(k=>k.time));return TrimState(m);
            }
            var plan=BuildTrimPreview(m);
            if(cmd.action=="trimPlan")
                return new{itemKey=plan.token,start=plan.start,end=plan.end,duration=plan.duration,
                    removed=plan.tracks.Sum(t=>t.removed),added=plan.tracks.Sum(t=>t.added),
                    tracks=plan.tracks.Select(t=>new{trackId=t.track.GetHashCode(),removed=t.removed,added=t.added,resultTimes=t.times}).ToArray()};
            if(cmd.value!=true)throw new UiCommandException("confirmation_required","Trim deletes keys across all tracks; pass value:true");
            if(cmd.itemKey!=plan.token||cmd.trackIds==null||!cmd.trackIds.SequenceEqual(plan.tracks.Select(t=>t.track.GetHashCode())))
                throw new UiCommandException("selection_mismatch","Use exact current trimPlan key and ordered all track IDs");
            if(cmd.option!="keepTimes"&&cmd.option!="moveToStart")throw new UiCommandException("invalid_value","Expected keepTimes or moveToStart");
            bool shift=cmd.option=="moveToStart";
            // The native request method shows a confirmation dialog; the WebSocket
            // confirmation and exact plan identity replace that wrapper, not the trim algorithm.
            Call(m,"TrimTimeline",new[]{typeof(float),typeof(float),typeof(bool)},new object[]{plan.start,plan.end,shift});
            if((bool)ReadField(m,"_hasTrimRange")||TrimOverlay(m).gameObject.activeSelf||
                AllTracks(m).Count!=plan.tracks.Length||Math.Abs(Duration(m)-(shift?plan.end-plan.start:plan.duration))>.00001f)
                throw new UiCommandException("unexpected_readback","Native trim duration/track/overlay mismatch");
            foreach(var t in plan.tracks)
            {
                if(!LiveTrack(m,t.track))throw new UiCommandException("unexpected_readback","Native trim removed a planned track");
                var map=KeyMap(t.track);var times=map.Keys.Cast<float>().OrderBy(x=>x).ToArray();
                var expected=t.times.Select(x=>shift?Math.Max(0,x-plan.start):x).ToArray();
                if(!times.SequenceEqual(expected))throw new UiCommandException("unexpected_readback","Native trim key times differ from plan");
                foreach(var v in t.retained)
                {
                    float time=shift?Math.Max(0,v.Key-plan.start):v.Key;
                    if(!object.Equals(ReadField(map[time],"value"),v.Value))throw new UiCommandException("unexpected_readback","Native trim retained value changed");
                }
            }
            return new{removed=plan.tracks.Sum(t=>t.removed),added=plan.tracks.Sum(t=>t.added),duration=Duration(m),
                tracks=plan.tracks.Select(t=>new{trackId=t.track.GetHashCode(),keyframes=KeyMap(t.track).Count}).ToArray()};
        }
        private sealed class ClipboardKey
        {
            public object key,track;
            public float time;
        }
        private object _clipboardManager;
        private ClipboardKey[] _clipboardIdentity;
        private string _clipboardToken;
        private static ClipboardKey[] ReadKeyPairs(object m,string field)
        {
            var pairs=Objects(ReadField(m,field));
            if(pairs.Count>32)throw new UiCommandException("selection_limit","At most 32 keys");
            return pairs.Select(pair=>{
                var key=pair.GetType().GetProperty("Value").GetValue(pair,null);
                if(key==null)throw new UiCommandException("keyframe_not_found","Native key is missing");
                var time=(float)pair.GetType().GetProperty("Key").GetValue(pair,null);
                if(float.IsNaN(time)||float.IsInfinity(time)||time<0)throw new UiCommandException("invalid_value","Invalid native key time");
                return new ClipboardKey{key=key,track=ReadField(key,"parent"),time=time};
            }).ToArray();
        }
        private static bool LiveTrack(object m,object track)
        {
            return track!=null&&AllTracks(m).Any(t=>ReferenceEquals(t,track))&&SupportedTrack(track);
        }
        private string ClipboardToken(object m,ClipboardKey[] keys)
        {
            if(_clipboardManager!=m||_clipboardIdentity==null||_clipboardIdentity.Length!=keys.Length||
               keys.Where((k,i)=>!ReferenceEquals(k.key,_clipboardIdentity[i].key)||!ReferenceEquals(k.track,_clipboardIdentity[i].track)||k.time!=_clipboardIdentity[i].time).Any())
            {
                _clipboardManager=m;_clipboardIdentity=keys;_clipboardToken=System.Guid.NewGuid().ToString("N");
            }
            return _clipboardToken;
        }
        private object ClipboardState(object m)
        {
            var keys=ReadKeyPairs(m,"_copiedKeyframes");
            return new{total=keys.Length,itemKey=ClipboardToken(m,keys),writable=keys.Length>0&&keys.All(k=>LiveTrack(m,k.track)),
                items=keys.Select(k=>new{trackId=k.track==null?(int?)null:k.track.GetHashCode(),time=k.time,
                    writable=LiveTrack(m,k.track),value=LiveTrack(m,k.track)?KeyValue(k.track,k.key):null,
                    quarter=((AnimationCurve)ReadField(k.key,"curve")).Evaluate(.25f),curvePoints=((AnimationCurve)ReadField(k.key,"curve")).length}).ToArray()};
        }
        private static bool SameKeyContent(object a,object b)
        {
            if(!object.Equals(ReadField(a,"value"),ReadField(b,"value")))return false;
            var ca=(AnimationCurve)ReadField(a,"curve");var cb=(AnimationCurve)ReadField(b,"curve");
            return ca.keys.SequenceEqual(cb.keys);
        }
        private static void ExactSelectedClipboard(object m,UiCommand cmd,ClipboardKey[] keys)
        {
            if(keys.Length==0||cmd.trackIds==null||cmd.vector==null||cmd.trackIds.Length!=keys.Length||
                !cmd.trackIds.SequenceEqual(keys.Select(k=>k.track.GetHashCode()))||!cmd.vector.SequenceEqual(keys.Select(k=>k.time)))
                throw new UiCommandException("selection_mismatch","Use exact ordered selected trackIds and key times");
            foreach(var k in keys)
            {
                if(!LiveTrack(m,k.track)||!KeyMap(k.track).Contains(k.time)||!ReferenceEquals(KeyMap(k.track)[k.time],k.key))
                    throw new UiCommandException("keyframe_not_found","Selected key or supported track is stale");
            }
        }
        private object ClipboardAction(object m,UiCommand cmd)
        {
            // Native Alt modifies time-shift semantics. Do not invoke the alternate gesture.
            if(Input.GetKey(KeyCode.LeftAlt))throw new UiCommandException("control_disabled","Release Alt before clipboard operations");
            if(cmd.action=="copyKeyframes"||cmd.action=="cutKeyframes")
            {
                var selected=ReadKeyPairs(m,"_selectedKeyframes");
                ExactSelectedClipboard(m,cmd,selected);
                var old=ReadKeyPairs(m,"_copiedKeyframes");
                if(cmd.itemKey!=ClipboardToken(m,old))throw new UiCommandException("selection_mismatch","Use current clipboard itemKey before replacing");
                if(cmd.action=="cutKeyframes"&&cmd.value!=true)
                    throw new UiCommandException("confirmation_required","Cut removes exact selected keys; pass value:true");
                var counts=selected.Select(k=>k.track).Distinct().ToDictionary(t=>t,t=>KeyMap(t).Count);
                Call(m,cmd.action=="copyKeyframes"?"CopyKeyframes":"CutKeyframes");
                var copied=ReadKeyPairs(m,"_copiedKeyframes");
                if(copied.Length!=selected.Length||copied.Where((k,i)=>!ReferenceEquals(k.track,selected[i].track)||k.time!=selected[i].time||
                    ReferenceEquals(k.key,selected[i].key)||!SameKeyContent(k.key,selected[i].key)).Any())
                    throw new UiCommandException("unexpected_readback","Native clipboard copy mismatch");
                bool cut=cmd.action=="cutKeyframes";
                foreach(var track in counts.Keys)
                {
                    int expected=counts[track]-(cut?selected.Count(k=>ReferenceEquals(k.track,track)):0);
                    if(!LiveTrack(m,track)||KeyMap(track).Count!=expected)throw new UiCommandException("unexpected_readback","Native cut/copy count mismatch");
                }
                if(cut&&selected.Any(k=>KeyMap(k.track).Contains(k.time)))throw new UiCommandException("unexpected_readback","Native cut retained a key");
                if(cut&&ReadKeyPairs(m,"_selectedKeyframes").Length!=0)throw new UiCommandException("unexpected_readback","Native cut selection not cleared");
                return ClipboardState(m);
            }
            var keys=ReadKeyPairs(m,"_copiedKeyframes");
            if(cmd.itemKey!=ClipboardToken(m,keys))throw new UiCommandException("selection_mismatch","Use exact current clipboard itemKey");
            if(cmd.action=="clearKeyframeClipboard")
            {
                ((IList)ReadField(m,"_copiedKeyframes")).Clear();
                return ClipboardState(m);
            }
            if(keys.Length==0)throw new UiCommandException("clipboard_empty","Copy keys first");
            if(keys.Any(k=>!LiveTrack(m,k.track)))throw new UiCommandException("track_not_found","Clipboard contains a stale or unsupported parent track");
            var cursor=(float)ReadField(m,"_playbackTime");
            var duration=Duration(m);
            if(cursor<0||cursor>duration||duration<=0||Math.Abs(Number(cmd,0,duration)-cursor)>.00001f)
                throw new UiCommandException("selection_mismatch","Use exact current playback time");
            var start=keys.Min(k=>k.time);float pasteTime=cursor%duration;
            if(pasteTime==0f&&cursor==duration)pasteTime=duration;
            var destinations=keys.Select(k=>pasteTime+k.time-start).ToArray();
            if(destinations.Any(t=>t<0||t>duration||float.IsNaN(t)||float.IsInfinity(t)))
                throw new UiCommandException("invalid_value","Pasted keys must stay inside timeline duration");
            for(int i=0;i<keys.Length;i++)
            {
                var k=keys[i];float dst=destinations[i];
                if(KeyMap(k.track).Keys.Cast<float>().Any(t=>Math.Abs(t-dst)<.001f)||
                    Enumerable.Range(0,i).Any(j=>ReferenceEquals(k.track,keys[j].track)&&Math.Abs(destinations[j]-dst)<.001f))
                    throw new UiCommandException("keyframe_exists","Paste destination occupied or near-duplicate");
            }
            var before=keys.Select(k=>k.track).Distinct().ToDictionary(t=>t,t=>KeyMap(t).Count);
            Call(m,"PasteKeyframes");
            var pasted=ReadKeyPairs(m,"_selectedKeyframes");
            if(pasted.Length!=keys.Length)throw new UiCommandException("unexpected_readback","Native paste selection mismatch");
            for(int i=0;i<keys.Length;i++)
            {
                var k=keys[i];var dst=destinations[i];
                if(!KeyMap(k.track).Contains(dst)||!ReferenceEquals(KeyMap(k.track)[dst],pasted[i].key)||
                   !ReferenceEquals(k.track,pasted[i].track)||pasted[i].time!=dst||
                   ReferenceEquals(k.key,pasted[i].key)||!SameKeyContent(k.key,pasted[i].key))
                    throw new UiCommandException("unexpected_readback","Native paste content mismatch");
            }
            if(before.Any(x=>KeyMap(x.Key).Count!=x.Value+keys.Count(k=>ReferenceEquals(k.track,x.Key))))
                throw new UiCommandException("unexpected_readback","Native paste key count mismatch");
            return SelectedKeys(m,cmd,false);
        }
        private static object SelectedKeys(object m, UiCommand cmd, bool apply)
        {
            var selected = Objects(ReadField(m, "_selectedKeyframes"));
            if (selected.Count > 32) throw new UiCommandException("selection_limit", "At most 32 selected keys");
            var keys = new List<object>();
            var times = new List<float>();
            var tracks = new List<object>();
            foreach (var pair in selected)
            {
                var key = pair.GetType().GetProperty("Value").GetValue(pair, null);
                var time = (float)pair.GetType().GetProperty("Key").GetValue(pair, null);
                var track = ReadField(key, "parent");
                if (!AllTracks(m).Contains(track) || !ReferenceEquals(FindKeyframe(track, time), key))
                    throw new UiCommandException("keyframe_not_found", "Stale selected key");
                keys.Add(key); times.Add(time); tracks.Add(track);
            }
            if (apply)
            {
                if (keys.Count < 2 || !((GameObject)ReadField(m, "_keyframeWindow")).activeSelf)
                    throw new UiCommandException("control_disabled", "Open editor with multiple selected keys");
                if (cmd.trackIds != null)
                {
                    if (cmd.trackId.HasValue || cmd.trackIds.Length != tracks.Count ||
                        !cmd.trackIds.SequenceEqual(tracks.Select(t => t.GetHashCode())))
                        throw new UiCommandException("selection_mismatch", "Expected exact ordered selected track IDs");
                    foreach (var track in tracks) RequireSupportedTrack(track);
                }
                else
                {
                    var expected = FindTrack(m, cmd);
                    RequireSupportedTrack(expected);
                    if (tracks.Any(t => !ReferenceEquals(t, expected)))
                        throw new UiCommandException("selection_mismatch", "Expected exact selected track");
                }
                if (cmd.vector == null || !cmd.vector.SequenceEqual(times.ToArray()))
                    throw new UiCommandException("selection_mismatch", "Expected exact ordered selected times");
                string field;
                switch (cmd.option)
                {
                    case "line": field = "_linePreset"; break;
                    case "top": field = "_topPreset"; break;
                    case "bottom": field = "_bottomPreset"; break;
                    case "hermite": field = "_hermitePreset"; break;
                    case "stairs": field = "_stairsPreset"; break;
                    default: throw new UiCommandException("invalid_value", "Unknown curve preset");
                }
                Call(m, "ApplyKeyframeCurvePreset", new[] { typeof(AnimationCurve) }, new[] { ReadField(m, field) });
            }
            var items = keys.Select((k, i) => {
                var curve = (AnimationCurve)ReadField(k, "curve");
                return new { trackId = tracks[i].GetHashCode(), time = times[i], writable = SupportedTrack(tracks[i]),
                    curvePoints = curve.length, quarter = curve.Evaluate(.25f), midpoint = curve.Evaluate(.5f) };
            }).ToArray();
            return new { total = items.Length, items };
        }
        private static object SelectKeyframe(object m, UiCommand cmd)
        {
            var track = FindTrack(m, cmd);
            var time = Number(cmd, 0, float.MaxValue);
            var key = FindKeyframe(track, time);
            var array = PairArray(m, time, key);
            Call(m, "SelectKeyframes", new[] { array.GetType() }, new object[] { array });
            if (!IsKeyframeSelected(m, key)) throw new UiCommandException("unexpected_readback", "Native keyframe selection failed");
            return State(m);
        }
        private static object MoveKeyframe(object m, UiCommand cmd)
        {
            var track = FindTrack(m, cmd);
            RequireSupportedTrack(track);
            var from = Number(cmd, 0, float.MaxValue);
            if (!cmd.destination.HasValue || double.IsNaN(cmd.destination.Value) || double.IsInfinity(cmd.destination.Value)
                || cmd.destination.Value < 0 || cmd.destination.Value > Duration(m))
                throw new UiCommandException("invalid_value", "destination must be within timeline duration");
            float to = (float)cmd.destination.Value;
            var key = FindKeyframe(track, from);
            var map = KeyMap(track);
            if (from != to && !(bool)Call(m, "TryMoveKeyframe", new[] { key.GetType(), typeof(float) }, new object[] { key, to }))
                throw new UiCommandException("keyframe_exists", "Destination is occupied or move was rejected");
            Call(m, "UpdateGrid");
            Call(m, "UpdateKeyframeWindow", new[] { typeof(bool) }, new object[] { false });
            if (!map.Contains(to) || !object.ReferenceEquals(map[to], key) || (from != to && map.Contains(from)))
                throw new UiCommandException("unexpected_readback", "Native keyframe move failed");
            return new { trackId = track.GetHashCode(), time = to, value = KeyValue(track, key) };
        }
        private static object DeleteKeyframe(object m, UiCommand cmd)
        {
            var track = FindTrack(m, cmd);
            RequireSupportedTrack(track);
            // Native DeleteKeyframes uses LeftAlt as a ripple-delete modifier. Do not silently apply it.
            if (Input.GetKey(KeyCode.LeftAlt)) throw new UiCommandException("control_disabled", "Release LeftAlt before deleting a keyframe");
            var time = Number(cmd, 0, float.MaxValue);
            var key = FindKeyframe(track, time);
            var map = KeyMap(track);
            int expected = map.Count - 1;
            int id = track.GetHashCode();
            var array = PairArray(m, time, key);
            Call(m, "DeleteKeyframes", new[] { array.GetType() }, new object[] { array });
            bool exists = AllTracks(m).Any(t => t.GetHashCode() == id);
            if (map.Contains(time) || map.Count != expected || exists != (expected > 0))
                throw new UiCommandException("unexpected_readback", "Native delete did not produce expected state");
            return new { trackId = id, time, remaining = map.Count, trackRemoved = !exists };
        }
        private static object SelectedKeyframe(object m, out object track, out float time)
        {
            var selected = Objects(ReadField(m, "_selectedKeyframes"));
            if (selected.Count != 1 || !((GameObject)ReadField(m, "_keyframeWindow")).activeSelf)
                throw new UiCommandException("control_disabled", "Open editor with exactly one selected keyframe");
            var pair = selected[0];
            var key = pair.GetType().GetProperty("Value").GetValue(pair, null);
            time = (float)pair.GetType().GetProperty("Key").GetValue(pair, null);
            track = ReadField(key, "parent");
            if (!AllTracks(m).Contains(track) || !object.ReferenceEquals(FindKeyframe(track, time), key))
                throw new UiCommandException("keyframe_not_found", "Selected key is stale");
            return key;
        }

        private static object FiniteTangent(float value)
        {
            // Step curves can legitimately have infinite tangents. Encode them without invalid JSON.
            if (float.IsPositiveInfinity(value)) return "Infinity";
            if (float.IsNegativeInfinity(value)) return "-Infinity";
            if (float.IsNaN(value)) return "NaN";
            return value;
        }

        private static object EditorState(object m)
        {
            object track;
            float time;
            var key = SelectedKeyframe(m, out track, out time);
            var curve = ReadField(key, "curve") as AnimationCurve;
            if (curve == null) throw new UiCommandException("unsupported_layout", "Native curve is unavailable");
            return new
            {
                trackId = track.GetHashCode(), time, value = KeyValue(track, key), writable = SupportedTrack(track),
                selectedPoint = (int)ReadField(m, "_selectedKeyframeCurvePointIndex"),
                curve = curve.keys.Select(k => new { time = k.time, value = k.value,
                    inTangent = FiniteTangent(k.inTangent), outTangent = FiniteTangent(k.outTangent) }).ToArray(),
                samples = new[] { curve.Evaluate(0), curve.Evaluate(0.25f), curve.Evaluate(0.5f), curve.Evaluate(0.75f), curve.Evaluate(1) }
            };
        }

        private static object EditCurvePoint(object m, UiCommand cmd)
        {
            object track;
            float time;
            var key = SelectedKeyframe(m, out track, out time);
            RequireSupportedTrack(track);
            if (!cmd.trackId.HasValue || cmd.trackId.Value != track.GetHashCode() || !cmd.number.HasValue
                || Math.Abs(cmd.number.Value - time) > .00001 || double.IsNaN(cmd.number.Value))
                throw new UiCommandException("keyframe_not_found", "Expected exact selected trackId and keyframe time (number)");
            var curve = ReadField(key, "curve") as AnimationCurve;
            if (curve == null || curve.length < 2 || curve.length > 128)
                throw new UiCommandException("unsupported_curve", "Expected native curve with 2..128 points");
            if (cmd.action == "addCurvePoint")
            {
                if (curve.length >= 128 || cmd.vector == null || cmd.vector.Length != 2
                    || cmd.vector.Any(v => float.IsNaN(v) || float.IsInfinity(v))
                    || cmd.vector[0] < .001f || cmd.vector[0] > .999f || cmd.vector[1] < 0f || cmd.vector[1] > 1f)
                    throw new UiCommandException("invalid_value", "Expected [interior normalized time, normalized value]");
                if (curve.keys.Any(k => Math.Abs(k.time - cmd.vector[0]) < .00001f))
                    throw new UiCommandException("point_exists", "Curve point time is occupied");
                int inserted = curve.AddKey(new UnityEngine.Keyframe(cmd.vector[0], cmd.vector[1]));
                if (inserted < 0) throw new UiCommandException("unexpected_readback", "Native curve insertion failed");
                WriteField(m, "_selectedKeyframeCurvePointIndex", inserted);
                Call(m, "SaveKeyframeCurve");
                Call(m, "UpdateCurve");
                return EditorState(m);
            }
            if (!cmd.row.HasValue || cmd.row.Value < 0 || cmd.row.Value >= curve.length || !cmd.destination.HasValue
                || double.IsNaN(cmd.destination.Value) || Math.Abs(curve[cmd.row.Value].time - cmd.destination.Value) > .00001)
                throw new UiCommandException("row_mismatch", "Expected exact point index and normalized time (destination)");
            int row = cmd.row.Value;
            if (cmd.action == "selectCurvePoint")
            {
                WriteField(m, "_selectedKeyframeCurvePointIndex", row);
                Call(m, "UpdateCurve");
                return EditorState(m);
            }
            if ((int)ReadField(m, "_selectedKeyframeCurvePointIndex") != row)
                throw new UiCommandException("control_disabled", "Select the exact curve point before editing");
            bool interior = row > 0 && row < curve.length - 1;
            if (cmd.action == "removeCurvePoint")
            {
                if (!interior) throw new UiCommandException("control_disabled", "Endpoint removal not allowed");
                curve.RemoveKey(row);
                WriteField(m, "_selectedKeyframeCurvePointIndex", -1);
                Call(m, "SaveKeyframeCurve");
                Call(m, "UpdateCurve");
                return EditorState(m);
            }
            if (cmd.vector == null || cmd.vector.Length != 1 || float.IsNaN(cmd.vector[0]) || float.IsInfinity(cmd.vector[0]))
                throw new UiCommandException("invalid_value", "Expected one finite scalar in vector");
            float value = cmd.vector[0];
            string field;
            switch (cmd.option)
            {
                case "time":
                    if (!interior) throw new UiCommandException("control_disabled", "Endpoint time fixed");
                    if (value < .001f || value > .999f) throw new UiCommandException("invalid_value", "Point time must be .001.. .999");
                    if (curve.keys.Where((k,i) => i != row).Any(k => Math.Abs(k.time - value) < .00001f))
                        throw new UiCommandException("point_exists", "Curve point time is occupied");
                    field = "Time"; break;
                case "value":
                    if (!interior) throw new UiCommandException("control_disabled", "Endpoint value fixed");
                    if (value < 0 || value > 1) throw new UiCommandException("invalid_value", "Point value must be 0..1");
                    field = "Value"; break;
                case "inTangent": case "outTangent":
                    if (value < -89 || value > 89) throw new UiCommandException("invalid_value", "Finite tangent angle must be -89..89 degrees");
                    field = cmd.option == "inTangent" ? "InTangent" : "OutTangent"; break;
                default: throw new UiCommandException("invalid_value", "Use time, value, inTangent or outTangent");
            }
            SetInput(m, "_curve" + field + "InputField", "UpdateCurvePoint" + field, value.ToString("R", CultureInfo.CurrentCulture));
            var after = ReadField(key, "curve") as AnimationCurve;
            int idx = (int)ReadField(m, "_selectedKeyframeCurvePointIndex");
            if (idx < 0 || idx >= after.length) throw new UiCommandException("unexpected_readback", "Native selected point unavailable");
            var actual = after[idx];
            float expected = field == "Time" || field == "Value" ? value : Mathf.Tan(value * Mathf.Deg2Rad);
            float readback = field == "Time" ? actual.time : field == "Value" ? actual.value : field == "InTangent" ? actual.inTangent : actual.outTangent;
            if (Math.Abs(readback - expected) > .0001f || float.IsNaN(readback) || float.IsInfinity(readback))
                throw new UiCommandException("unexpected_readback", "Native point callback did not retain requested value");
            return EditorState(m);
        }
        private static object EditSelectedKeyframe(object m, UiCommand cmd)
        {
            object track;
            float time;
            var key = SelectedKeyframe(m, out track, out time);
            RequireSupportedTrack(track);
            switch (cmd.action)
            {
                case "useCurrentKeyframeValue":
                    var expected = Call(track, "GetValue");
                    Call(m, "UseCurrentValue");
                    if (!object.Equals(ReadField(key, "value"), expected))
                        throw new UiCommandException("unexpected_readback", "Native capture did not retain value");
                    break;
                case "useCurrentKeyframeTime":
                    float cursor = (float)ReadStatic(m, "playbackTime");
                    if (cursor < 0 || cursor > Duration(m))
                        throw new UiCommandException("invalid_value", "Cursor is outside timeline duration");
                    if (KeyMap(track).Keys.Cast<float>().Any(t => t != time && Math.Abs(t - cursor) < 0.001f))
                        throw new UiCommandException("keyframe_exists", "Cursor destination is occupied");
                    Call(m, "UseCurrentTime");
                    if (!object.ReferenceEquals(FindKeyframe(track, cursor), key))
                        throw new UiCommandException("unexpected_readback", "Native time capture failed");
                    break;
                case "applyCurvePreset":
                    string field;
                    switch (cmd.option)
                    {
                        case "line": field = "_linePreset"; break;
                        case "top": field = "_topPreset"; break;
                        case "bottom": field = "_bottomPreset"; break;
                        case "hermite": field = "_hermitePreset"; break;
                        case "stairs": field = "_stairsPreset"; break;
                        default: throw new UiCommandException("invalid_value", "option must be line, top, bottom, hermite or stairs");
                    }
                    Call(m, "ApplyKeyframeCurvePreset", new[] { typeof(AnimationCurve) }, new[] { ReadField(m, field) });
                    break;
                case "copyCurve": Call(m, "CopyKeyframeCurve"); break;
                case "pasteCurve":
                    var copied = ReadField(m, "_copiedKeyframeCurve") as AnimationCurve;
                    if (copied == null || copied.length == 0)
                        throw new UiCommandException("control_disabled", "Copy a curve before pasting");
                    Call(m, "PasteKeyframeCurve");
                    break;
                case "invertCurve": Call(m, "InvertKeyframeCurve"); break;
                default: throw new UiCommandException("unknown_action", "Unknown keyframe editor action");
            }
            return EditorState(m);
        }
        private static void WriteField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, Instance);
            if (field == null || field.IsInitOnly || field.IsLiteral)
                throw new UiCommandException("unsupported_layout", "Missing writable native field: " + name);
            field.SetValue(target, value);
        }
        private static object ReadField(object target, string name)
        {
            var field = target.GetType().GetField(name, Instance);
            if (field == null) throw new UiCommandException("unsupported_layout", "Missing native field: " + name);
            return field.GetValue(target);
        }
        private static PropertyInfo StaticProperty(object m, string name)
        {
            var property = m.GetType().GetProperty(name, Static);
            if (property == null) throw new UiCommandException("unsupported_layout", "Missing native API property: " + name);
            return property;
        }
        private static object ReadStatic(object m, string name) { return StaticProperty(m, name).GetValue(null, null); }
        private static MethodInfo NativeMethod(object m, string name, BindingFlags flags, Type[] types)
        {
            var method = m.GetType().GetMethod(name, flags, null, types, null);
            if (method == null) throw new UiCommandException("unsupported_layout", "Missing native method: " + name);
            return method;
        }
        private static object Call(object m, string name, Type[] types = null, object[] args = null)
        {
            return NativeMethod(m, name, Instance, types ?? Type.EmptyTypes).Invoke(m, args ?? new object[0]);
        }
        private static object CallStatic(object m, string name, Type[] types = null, object[] args = null)
        {
            return NativeMethod(m, name, Static, types ?? Type.EmptyTypes).Invoke(null, args ?? new object[0]);
        }
    }
}
