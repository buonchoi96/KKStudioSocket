using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class TimelineUiAdapter
    {
        private const string FlowGuid="TimelineFlowControl";
        private const string FlowMvid="1c692839-bcc0-45a6-af1d-c6317b08cf25";
        private static object _ownedFlowTrack;
        private static object _ownedFlowKey;
        private static object _ownedFlowOriginal;
        private static object[] _flowPersistenceSnapshot;
        private static float _flowPersistenceTime;
        private static string _flowPersistenceSlot;
        private static bool _flowPersistenceLoaded;
        private static object _flowPersistenceReadTrack;
        private static float _ownedFlowTime;

        private static void FlowDemand(bool ok,string code,string message)
        {
            if(!ok)throw new UiCommandException(code,message);
        }
        private static BaseUnityPlugin FlowPlugin()
        {
            PluginInfo p;
            FlowDemand(Chainloader.PluginInfos.TryGetValue(FlowGuid,out p)&&p.Instance!=null,
                "plugin_not_loaded","Timeline Flow Control unavailable");
            var t=p.Instance.GetType();
            FlowDemand(p.Metadata.Version.ToString()=="1.0"&&
                t.FullName=="TimelineFlowControl.FlowControlPlugin"&&
                t.Module.ModuleVersionId.ToString()==FlowMvid&&p.Instance.enabled,
                "unsupported_version","Expected reviewed official Timeline Flow Control v249");
            return p.Instance;
        }
        private static Behaviour FlowEditor(BaseUnityPlugin p)
        {
            var f=p.GetType().GetField("_editorWindow",BindingFlags.Static|BindingFlags.NonPublic);
            FlowDemand(f!=null,"unsupported_layout","Native Flow editor field missing");
            return f.GetValue(null) as Behaviour;
        }
        private static object[] FlowModels(object m)
        {
            return Objects(ReadField(m,"_interpolableModelsList")).Where(x=>Owner(x)=="Flow Control"&&Model(x)=="Command").ToArray();
        }
        private static readonly string[] FlowCommandFields={"Command","Param1","Param2","Condition","ConditionParam1","ConditionParam2"};
        private static object[] FlowCommandSnapshot(object command)
        {
            return FlowCommandFields.Select(f=>ReadField(command,f)).ToArray();
        }
        private static object FlowState(object m,BaseUnityPlugin p)
        {
            var editor=FlowEditor(p);
            var tracks=AllTracks(m);
            var models=FlowModels(m);
            bool owned=_ownedFlowTrack!=null&&tracks.Any(t=>ReferenceEquals(t,_ownedFlowTrack));
            var state=editor!=null&&editor.isActiveAndEnabled;
            bool bound=owned&&_ownedFlowKey!=null&&editor!=null&&
                ReferenceEquals(ReadField(editor,"_currentCommand"),ReadField(_ownedFlowKey,"value"));
            object command=bound?ReadField(_ownedFlowKey,"value"):null;
            return new{modelCount=models.Length,flowTrackCount=tracks.Count(t=>Owner(t)=="Flow Control"&&Model(t)=="Command"),
                ownedTrackId=owned?(int?)_ownedFlowTrack.GetHashCode():null,
                ownedTime=owned&&_ownedFlowKey!=null?(float?)_ownedFlowTime:null,
                editorOpen=state,editorBound=bound,command=command==null?null:ReadField(command,"Command").ToString(),
                label=command==null?null:(string)ReadField(command,"Param1"),
                condition=command==null?null:ReadField(command,"Condition").ToString(),
                param2=command==null?null:(string)ReadField(command,"Param2"),
                conditionLeft=command==null?null:(string)ReadField(command,"ConditionParam1"),
                conditionRight=command==null?null:(string)ReadField(command,"ConditionParam2"),
                help=editor!=null&&(bool)ReadField(editor,"_showHelp"),
                changed=bound&&(bool)ReadField(editor,"_anyChanged"),
                originalBound=bound&&_ownedFlowOriginal!=null&&ReferenceEquals(ReadField(editor,"_originalCommand"),_ownedFlowOriginal)&&!ReferenceEquals(command,_ownedFlowOriginal),
                canUndo=bound&&state&&_ownedFlowOriginal!=null&&ReferenceEquals(ReadField(editor,"_originalCommand"),_ownedFlowOriginal)&&!ReferenceEquals(command,_ownedFlowOriginal)&&(bool)ReadField(editor,"_anyChanged"),
                commandText=command==null?null:command.ToString()};
        }
        // Match the v249 IMGUI field assignments, with bounded disposable inputs.
        private static object FlowEnum(object command,string field,string name,string[] allowed)
        {
            FlowDemand(name!=null&&allowed.Contains(name),"invalid_value","Expected exact reviewed native enum name");
            var f=command.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public);
            FlowDemand(f!=null&&f.FieldType.IsEnum&&Enum.GetNames(f.FieldType).SequenceEqual(allowed),
                "unsupported_layout","Native Flow enum changed");
            return Enum.Parse(f.FieldType,name,false);
        }
        private static void FlowNumeric(Behaviour editor,string value,bool negative)
        {
            float parsed;
            FlowDemand(value!=null&&value.Length<=16&&float.TryParse(value,NumberStyles.Float,CultureInfo.CurrentCulture,out parsed)&&
                !float.IsNaN(parsed)&&!float.IsInfinity(parsed)&&Math.Abs(parsed)<=1000&&(negative||parsed>=0),
                "invalid_value","Expected bounded finite numeric fixture parameter");
            var valid=editor.GetType().GetMethod("IsValidNumberParam",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(string),typeof(bool)},null);
            FlowDemand(valid!=null&&(bool)valid.Invoke(null,new object[]{value,negative}),"invalid_value","Native numeric validation rejected value");
        }
        private static void FlowFixtureName(object command,string value)
        {
            FlowDemand(value=="KKStudioSocket_Flow_Label"||value=="KKStudioSocket_Flow_Restored"||value=="KKStudioSocket_Flow_Var"||IsFlowListFixtureName(value),
                "invalid_value","Expected reviewed fixture name");
            var valid=command.GetType().GetMethod("IsValidLabelName",BindingFlags.Public|BindingFlags.Static);
            FlowDemand(valid!=null&&(bool)valid.Invoke(null,new object[]{value}),"invalid_value","Native name validation rejected value");
        }
        private static void SetFlowCommand(Behaviour editor,object command,UiCommand cmd)
        {
            var type=FlowEnum(command,"Command",cmd.option,new[]{"None","MakeLabel","JumpToLabel","JumpToTimeAbsolute","JumpToTimeRelative","JumpReturn","SetValueToVariable","AddValueToVariable","SubtractValueFromVariable","PrintToScreen"});
            bool first=true,second=false;
            switch(cmd.option){
                case "None": case "JumpReturn": first=false; break;
                case "MakeLabel": case "JumpToLabel": FlowFixtureName(command,cmd.name);break;
                case "JumpToTimeAbsolute": FlowNumeric(editor,cmd.name,false);break;
                case "JumpToTimeRelative": FlowNumeric(editor,cmd.name,true);break;
                case "SetValueToVariable": case "AddValueToVariable": case "SubtractValueFromVariable":
                    FlowFixtureName(command,cmd.name);FlowNumeric(editor,cmd.search,true);second=true;break;
                case "PrintToScreen": FlowDemand(cmd.name=="KKStudioSocket Flow fixture","invalid_value","Expected neutral fixture text");break;
            }
            FlowDemand((first||cmd.name==null)&&(second||cmd.search==null),"invalid_value","Unexpected inactive command parameter");
            WriteField(command,"Command",type);
            if(first)WriteField(command,"Param1",cmd.name);
            if(second)WriteField(command,"Param2",cmd.search);
            WriteField(editor,"_anyChanged",true);
            FlowDemand(ReadField(command,"Command").Equals(type)&&(!first||(string)ReadField(command,"Param1")==cmd.name)&&
                (!second||(string)ReadField(command,"Param2")==cmd.search),"unexpected_readback","Native command field mismatch");
        }
        private static void SetFlowCondition(Behaviour editor,object command,UiCommand cmd)
        {
            var type=FlowEnum(command,"Condition",cmd.option,new[]{"None","Equals","NotEquals","GreaterThan","LessThan"});
            bool active=cmd.option!="None";
            if(active){FlowNumeric(editor,cmd.name,true);FlowNumeric(editor,cmd.search,true);}
            else FlowDemand(cmd.name==null&&cmd.search==null,"invalid_value","None condition has no visible operands");
            WriteField(command,"Condition",type);
            if(active){WriteField(command,"ConditionParam1",cmd.name);WriteField(command,"ConditionParam2",cmd.search);}
            WriteField(editor,"_anyChanged",true);
            FlowDemand(ReadField(command,"Condition").Equals(type)&&(!active||((string)ReadField(command,"ConditionParam1")==cmd.name&&
                (string)ReadField(command,"ConditionParam2")==cmd.search)),"unexpected_readback","Native condition field mismatch");
        }
        private static object FlowFixtureLists(BaseUnityPlugin p,Behaviour editor,bool clear)
        {
            FlowDemand(editor.isActiveAndEnabled&&!(bool)ReadField(editor,"_showHelp"),
                "control_disabled","Expected active native Flow lists instead of Help");
            var property=p.GetType().GetProperty("StateMachine",BindingFlags.Public|BindingFlags.Static);
            FlowDemand(property!=null,"unsupported_layout","Native Flow state machine property missing");
            var machine=property.GetValue(null,null);
            FlowDemand(machine!=null&&machine.GetType().FullName=="TimelineFlowControl.FlowControlStateMachine"&&machine.GetType().Assembly==p.GetType().Assembly,
                "unsupported_layout","Native Flow state machine changed");
            var values=ReadField(machine,"_variableValues") as IDictionary;
            FlowDemand(values!=null,"unsupported_layout","Native Flow variable map missing");
            FlowDemand(values.Keys.Cast<object>().All(k=>Equals(k,"KKStudioSocket_Flow_Var")),
                "control_disabled","Refusing to touch non-fixture variables");
            var labelsMethod=machine.GetType().GetMethod("GetAllLabelCommands",BindingFlags.Public|BindingFlags.Instance,null,new[]{typeof(bool)},null);
            var varsMethod=machine.GetType().GetMethod("GetAllVariableValues",BindingFlags.Public|BindingFlags.Instance,null,Type.EmptyTypes,null);
            var clearMethod=machine.GetType().GetMethod("ClearVariableValues",BindingFlags.Public|BindingFlags.Instance,null,Type.EmptyTypes,null);
            FlowDemand(labelsMethod!=null&&varsMethod!=null&&clearMethod!=null,"unsupported_layout","Native Flow list APIs missing");
            if(clear){
                clearMethod.Invoke(machine,null);
                FlowDemand(values.Count==0,"unexpected_readback","Native variable map remained populated");
            }
            var labels=((IEnumerable)labelsMethod.Invoke(machine,new object[]{false})).Cast<object>().Select(pair=>{
                var type=pair.GetType();
                return new {time=(float)type.GetProperty("Key").GetValue(pair,null),name=(string)ReadField(type.GetProperty("Value").GetValue(pair,null),"Param1")};
            }).OrderBy(x=>x.time).ToArray();
            var variables=((IEnumerable)varsMethod.Invoke(machine,null)).Cast<object>().Select(pair=>{
                var type=pair.GetType();
                return new {name=(string)type.GetProperty("Key").GetValue(pair,null),value=(float)type.GetProperty("Value").GetValue(pair,null)};
            }).ToArray();
            return new {labels,variables,storedCount=values.Count};
        }
        internal static void CheckFlowFixtureSceneSave()
        {
            FlowDemand(Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW")=="1"&&
                _flowPersistenceSnapshot!=null&&_flowPersistenceSlot==null&&!_flowPersistenceLoaded&&_ownedFlowTrack!=null&&_ownedFlowKey!=null&&
                KeyMap(_ownedFlowTrack).Count==1&&KeyMap(_ownedFlowTrack).Contains(_flowPersistenceTime)&&
                ReferenceEquals(KeyMap(_ownedFlowTrack)[_flowPersistenceTime],_ownedFlowKey)&&
                FlowCommandSnapshot(ReadField(_ownedFlowKey,"value")).SequenceEqual(_flowPersistenceSnapshot),
                "fixture_mismatch","Expected armed exact Flow command before scene save");
        }
        internal static void RecordFlowFixtureSceneSave(string slot) { _flowPersistenceSlot=slot; }
        internal static void CheckFlowFixtureSceneLoad(string slot)
        {
            FlowDemand(Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW")=="1"&&
                _flowPersistenceSnapshot!=null&&_flowPersistenceSlot!=null&&slot==_flowPersistenceSlot&&
                !_flowPersistenceLoaded&&_ownedFlowTrack==null&&_ownedFlowKey==null,
                "fixture_mismatch","Expected saved exact Flow snapshot and removed original track");
        }
        internal static void RecordFlowFixtureSceneLoad() { _flowPersistenceLoaded=true; }
        private static object ReadFlowPersistence(object m,BaseUnityPlugin p,UiCommand cmd)
        {
            var tracks=AllTracks(m);
            FlowDemand(_flowPersistenceLoaded&&_flowPersistenceSnapshot!=null&&cmd.itemKey==_flowPersistenceSlot&&
                _ownedFlowTrack==null&&tracks.Count==1&&Owner(tracks[0])=="Flow Control"&&Model(tracks[0])=="Command"&&
                cmd.trackId==tracks[0].GetHashCode()&&cmd.number.HasValue&&Math.Abs(cmd.number.Value-_flowPersistenceTime)<.00001,
                "selection_mismatch","Expected exact reloaded disposable Flow track, slot and time");
            var track=tracks[0];var map=KeyMap(track);
            FlowDemand(map.Count==1&&map.Contains(_flowPersistenceTime),"unexpected_readback","Reloaded Flow key time mismatch");
            var command=ReadField(map[_flowPersistenceTime],"value");
            FlowDemand(command!=null&&command.GetType().FullName=="TimelineFlowControl.FlowCommand"&&command.GetType().Assembly==p.GetType().Assembly&&
                FlowCommandSnapshot(command).SequenceEqual(_flowPersistenceSnapshot),"unexpected_readback","Native reloaded Flow command fields mismatch");
            if(cmd.action=="removeFlowFixturePersistence")
            {
                FlowDemand(ReferenceEquals(track,_flowPersistenceReadTrack),"selection_mismatch","Read exact reloaded Flow track before removal");
                Call(m,"RemoveInterpolable",new[]{track.GetType()},new[]{track});
                FlowDemand(AllTracks(m).Count==0,"unexpected_readback","Reloaded Flow track remained");
                _flowPersistenceSnapshot=null;_flowPersistenceSlot=null;_flowPersistenceLoaded=false;_flowPersistenceReadTrack=null;
                return new {removed=true};
            }
            _flowPersistenceReadTrack=track;
            return new {trackId=track.GetHashCode(),time=_flowPersistenceTime,command=ReadField(command,"Command").ToString(),label=(string)ReadField(command,"Param1"),
                param2=(string)ReadField(command,"Param2"),condition=ReadField(command,"Condition").ToString(),conditionLeft=(string)ReadField(command,"ConditionParam1"),
                conditionRight=(string)ReadField(command,"ConditionParam2"),commandText=command.ToString()};
        }
        private static object FlowAction(object m,UiCommand cmd)
        {
            var p=FlowPlugin();
            if(cmd.action=="flowState")return FlowState(m,p);
            FlowDemand(Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW")=="1",
                "control_disabled","No disposable Flow fixture enabled");
            FlowDemand(!Playing(m)&&Studio.Studio.Instance.dicInfo.Count==0,
                "control_disabled","Expected paused Timeline and empty disposable scene");
            FlowDemand(cmd.value==true,"confirmation_required","Confirm exact disposable Flow fixture");
            var tracks=AllTracks(m);
            var models=FlowModels(m);
            FlowDemand(models.Length==1,"plugin_not_ready","Expected unique native Flow command model");
            if(cmd.action=="readFlowFixturePersistence"||cmd.action=="removeFlowFixturePersistence")return ReadFlowPersistence(m,p,cmd);
            if(cmd.action=="createFlowFixture")
            {
                FlowDemand(tracks.Count==0&&_ownedFlowTrack==null,
                    "control_disabled","Expected no existing tracks");
                var prior=FlowEditor(p);
                FlowDemand(prior==null||!prior.isActiveAndEnabled,
                    "control_disabled","Existing Flow editor is open");
                float time=Number(cmd,.1,Math.Min(10,Duration(m)));
                var track=Call(m,"AddInterpolable",new[]{m.GetType().Assembly.GetType("Timeline.InterpolableModel")},new[]{models[0]});
                FlowDemand(track!=null&&Owner(track)=="Flow Control"&&Model(track)=="Command"&&
                    AllTracks(m).Count==1&&AllTracks(m).Contains(track)&&KeyMap(track).Count==0,
                    "unexpected_readback","Native Flow track creation mismatch");
                _ownedFlowTrack=track;
                try{
                    Call(m,"AddKeyframe",new[]{track.GetType(),typeof(float)},new object[]{track,time});
                    var map=KeyMap(track);
                    FlowDemand(map.Count==1&&map.Contains(time),"unexpected_readback","Native Flow key creation mismatch");
                    _ownedFlowKey=map[time];_ownedFlowTime=time;
                    var e=FlowEditor(p);var command=ReadField(_ownedFlowKey,"value");
                    FlowDemand(command!=null&&command.GetType().FullName=="TimelineFlowControl.FlowCommand"&&
                        command.GetType().Assembly==p.GetType().Assembly&&e!=null&&e.isActiveAndEnabled&&
                        ReferenceEquals(ReadField(e,"_currentCommand"),command),
                        "unexpected_readback","Native GetCurrentValue did not open bound Flow editor");
                    return FlowState(m,p);
                }catch{
                    var e=FlowEditor(p);if(e!=null)e.enabled=false;
                    if(AllTracks(m).Contains(track))Call(m,"RemoveInterpolable",new[]{track.GetType()},new[]{track});
                    _ownedFlowTrack=null;_ownedFlowKey=null;_ownedFlowOriginal=null;
                    throw;
                }
            }
            FlowDemand(tracks.Count==1&&_ownedFlowTrack!=null&&ReferenceEquals(tracks[0],_ownedFlowTrack)&&
                cmd.trackId==_ownedFlowTrack.GetHashCode()&&cmd.number.HasValue&&
                Math.Abs(cmd.number.Value-_ownedFlowTime)<.00001&&KeyMap(_ownedFlowTrack).Count==1&&
                KeyMap(_ownedFlowTrack).Contains(_ownedFlowTime)&&ReferenceEquals(KeyMap(_ownedFlowTrack)[_ownedFlowTime],_ownedFlowKey),
                "selection_mismatch","Expected exact owned Flow track and key time");
            var editor=FlowEditor(p);
            var current=ReadField(_ownedFlowKey,"value");
            FlowDemand(editor!=null&&current!=null&&current.GetType().Assembly==p.GetType().Assembly&&
                ReferenceEquals(ReadField(editor,"_currentCommand"),current),
                "selection_mismatch","Native Flow editor binding changed");
            if(cmd.action=="setFlowFixtureLabel")
            {
                FlowDemand(editor.isActiveAndEnabled&&ReadField(current,"Command").ToString()=="MakeLabel"&&
                    ReadField(current,"Condition").ToString()=="None",
                    "control_disabled","Expected active native MakeLabel editor");
                FlowDemand(cmd.name=="KKStudioSocket_Flow_Label"||cmd.name=="KKStudioSocket_Flow_Restored",
                    "invalid_value","Expected reviewed fixture label");
                var valid=current.GetType().GetMethod("IsValidLabelName",BindingFlags.Public|BindingFlags.Static);
                FlowDemand(valid!=null&&(bool)valid.Invoke(null,new object[]{cmd.name}),
                    "invalid_value","Native label validation rejected value");
                // The native IMGUI TextField writes this field directly and sets _anyChanged.
                WriteField(current,"Param1",cmd.name);
                WriteField(editor,"_anyChanged",true);
                FlowDemand((string)ReadField(current,"Param1")==cmd.name,"unexpected_readback","Native label mismatch");
            }
            else if(cmd.action=="setFlowFixtureCommand"||cmd.action=="setFlowFixtureCondition"||cmd.action=="setFlowFixtureHelp")
            {
                FlowDemand(editor.isActiveAndEnabled,"control_disabled","Expected active native Flow editor");
                if(cmd.action=="setFlowFixtureCommand")SetFlowCommand(editor,current,cmd);
                else if(cmd.action=="setFlowFixtureCondition")SetFlowCondition(editor,current,cmd);
                else {
                    FlowDemand(cmd.option=="show"||cmd.option=="hide","invalid_value","Expected show or hide");
                    WriteField(editor,"_showHelp",cmd.option=="show");
                    FlowDemand((bool)ReadField(editor,"_showHelp")== (cmd.option=="show"),"unexpected_readback","Native Help visibility mismatch");
                }
            }
            else if(cmd.action=="readFlowFixtureLists"||cmd.action=="clearFlowFixtureValues")
                return FlowFixtureLists(p,editor,cmd.action=="clearFlowFixtureValues");
            else if(cmd.action=="reopenFlowFixtureEditor")
            {
                FlowDemand(!editor.isActiveAndEnabled,"control_disabled","Close the native editor before reopening");
                var snapshot=FlowCommandSnapshot(current);
                var pair=PairArray(m,_ownedFlowTime,_ownedFlowKey);
                Call(m,"SelectKeyframes",new[]{pair.GetType()},new object[]{pair});
                FlowDemand(Objects(ReadField(m,"_selectedKeyframes")).Count==1&&IsKeyframeSelected(m,_ownedFlowKey),
                    "unexpected_readback","Native Flow key selection failed");
                Call(m,"UseCurrentValue");
                var replacement=ReadField(_ownedFlowKey,"value");
                FlowDemand(replacement!=null&&replacement.GetType()==current.GetType()&&!ReferenceEquals(replacement,current)&&
                    editor.isActiveAndEnabled&&ReferenceEquals(ReadField(editor,"_currentCommand"),replacement)&&
                    ReferenceEquals(ReadField(editor,"_originalCommand"),current)&&!(bool)ReadField(editor,"_anyChanged")&&
                    FlowCommandSnapshot(replacement).SequenceEqual(snapshot)&&FlowCommandSnapshot(current).SequenceEqual(snapshot),
                    "unexpected_readback","Native UseCurrentValue did not bind exact independent copy");
                _ownedFlowOriginal=current;
            }
            else if(cmd.action=="undoFlowFixture")
            {
                var original=ReadField(editor,"_originalCommand");
                FlowDemand(editor.isActiveAndEnabled&&_ownedFlowOriginal!=null&&ReferenceEquals(original,_ownedFlowOriginal)&&
                    !ReferenceEquals(original,current)&&original.GetType()==current.GetType()&&(bool)ReadField(editor,"_anyChanged"),
                    "control_disabled","Native Undo has no exact pending change");
                var snapshot=FlowCommandSnapshot(original);
                // Same native CopyTo and changed flag as the reviewed IMGUI Undo button.
                Call(original,"CopyTo",new[]{current.GetType()},new[]{current});
                WriteField(editor,"_anyChanged",false);
                FlowDemand(FlowCommandSnapshot(current).SequenceEqual(snapshot)&&FlowCommandSnapshot(original).SequenceEqual(snapshot)&&
                    ReferenceEquals(ReadField(_ownedFlowKey,"value"),current)&&!(bool)ReadField(editor,"_anyChanged"),
                    "unexpected_readback","Native Undo copy mismatch");
            }
            else if(cmd.action=="armFlowFixturePersistence")
            {
                FlowDemand(!editor.isActiveAndEnabled&&_flowPersistenceSnapshot==null,"control_disabled","Close editor and require no pending persistence fixture");
                _flowPersistenceSnapshot=FlowCommandSnapshot(current);_flowPersistenceTime=_ownedFlowTime;
                _flowPersistenceSlot=null;_flowPersistenceLoaded=false;_flowPersistenceReadTrack=null;
            }
            else if(cmd.action=="closeFlowFixtureEditor")
            {
                editor.enabled=false;
                FlowDemand(!editor.isActiveAndEnabled,"unexpected_readback","Native editor remained open");
            }
            else if(cmd.action=="removeFlowFixture")
            {
                editor.enabled=false;
                Call(m,"RemoveInterpolable",new[]{_ownedFlowTrack.GetType()},new[]{_ownedFlowTrack});
                FlowDemand(AllTracks(m).Count==0,"unexpected_readback","Native Flow track remained");
                _ownedFlowTrack=null;_ownedFlowKey=null;_ownedFlowOriginal=null;
            }
            else throw new UiCommandException("unknown_action","Unknown Flow fixture action");
            return FlowState(m,p);
        }
    }
}
