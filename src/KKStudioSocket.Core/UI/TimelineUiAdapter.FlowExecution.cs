using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class TimelineUiAdapter
    {
        private const string FlowExecVariable="KKStudioSocket_Flow_Var";
        private static object _flowExecTrack;
        private static readonly Dictionary<float,object> FlowExecKeys=new Dictionary<float,object>();
        private static string _flowExecMode;
        private static float _flowExecInitialJump;
        private static bool _flowExecInitialHelp,_flowExecReturnArmed;
        private static object FlowExecMachine(BaseUnityPlugin plugin)
        {
            var property=plugin.GetType().GetProperty("StateMachine",BindingFlags.Public|BindingFlags.Static);
            FlowDemand(property!=null,"unsupported_layout","Native Flow state machine unavailable");
            var machine=property.GetValue(null,null);
            FlowDemand(machine!=null&&machine.GetType().FullName=="TimelineFlowControl.FlowControlStateMachine"&&machine.GetType().Assembly==plugin.GetType().Assembly,
                "unsupported_layout","Native Flow state machine changed");
            return machine;
        }
        private static IDictionary FlowExecValues(object machine)
        {
            var values=ReadField(machine,"_variableValues") as IDictionary;
            FlowDemand(values!=null&&values.Keys.Cast<object>().All(k=>Equals(k,FlowExecVariable)),"control_disabled","Unexpected native variable map");
            return values;
        }
        private static void FlowExecSelect(object m,Array array)
        {
            Call(m,"SelectKeyframes",new[]{array.GetType()},new object[]{array});
        }
        private static void FlowExecEdit(object m,BaseUnityPlugin p,float time,string command,string first=null,string second=null,bool add=true,bool conditional=false)
        {
            var map=KeyMap(_flowExecTrack);
            if(add)
            {
                FlowExecSelect(m,Array.CreateInstance(PairType(m),0));
                FlowDemand(Objects(ReadField(m,"_selectedKeyframes")).Count==0&&!map.Contains(time),"selection_mismatch","Expected empty native key selection");
                Call(m,"AddKeyframe",new[]{_flowExecTrack.GetType(),typeof(float)},new object[]{_flowExecTrack,time});
                FlowDemand(map.Contains(time)&&map.Count==FlowExecKeys.Count+1,"unexpected_readback","Native execution key creation mismatch");
                FlowExecKeys.Add(time,map[time]);
            }
            else
            {
                var key=FlowExecKeys[time];
                var before=ReadField(key,"value");
                FlowExecSelect(m,PairArray(m,time,key));
                FlowDemand(Objects(ReadField(m,"_selectedKeyframes")).Count==1&&IsKeyframeSelected(m,key),"selection_mismatch","Exact native execution key selection required");
                Call(m,"UseCurrentValue");
                FlowDemand(!ReferenceEquals(ReadField(key,"value"),before),"unexpected_readback","Native copy required");
            }
            var editor=FlowEditor(p);var current=ReadField(FlowExecKeys[time],"value");
            FlowDemand(editor!=null&&editor.isActiveAndEnabled&&current!=null&&current.GetType().Assembly==p.GetType().Assembly&&
                ReferenceEquals(ReadField(editor,"_currentCommand"),current),"unexpected_readback","Expected bound native execution editor");
            SetFlowCommand(editor,current,new UiCommand{option=command,name=first,search=second});
            SetFlowCondition(editor,current,new UiCommand{option="None"});
            if(conditional)
            {
                var valid=editor.GetType().GetMethod("IsValidNumberParam",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(string),typeof(bool)},null);
                FlowDemand(valid!=null&&(bool)valid.Invoke(null,new object[]{FlowExecVariable,true})&&(bool)valid.Invoke(null,new object[]{"0",true}),
                    "invalid_value","Native fixture variable operand validation failed");
                WriteField(current,"Condition",FlowEnum(current,"Condition","Equals",new[]{"None","Equals","NotEquals","GreaterThan","LessThan"}));
                WriteField(current,"ConditionParam1",FlowExecVariable);WriteField(current,"ConditionParam2","0");WriteField(editor,"_anyChanged",true);
            }
            editor.enabled=false;
            FlowDemand(!editor.isActiveAndEnabled,"unexpected_readback","Execution editor remained open");
        }
        private static object FlowExecRead(object m,object machine)
        {
            var values=FlowExecValues(machine);
            return new {trackId=_flowExecTrack.GetHashCode(),mode=_flowExecMode,armed=_flowExecReturnArmed,
                time=(float)ReadStatic(m,"playbackTime"),playing=Playing(m),lastJump=(float)ReadField(machine,"_lastJumpTime"),
                lastPlayback=(float)ReadField(machine,"_lastPlaybackTime"),variable=values.Contains(FlowExecVariable)?(float)values[FlowExecVariable]:0f,
                storedCount=values.Count,keys=FlowExecKeys.OrderBy(x=>x.Key).Select(x=>new {time=x.Key,text=ReadField(x.Value,"value").ToString()}).ToArray()};
        }
        private static void FlowExecCleanup(object m,BaseUnityPlugin p,object machine)
        {
            var editor=FlowEditor(p);if(editor!=null){editor.enabled=false;WriteField(editor,"_showHelp",_flowExecInitialHelp);}
            if(_flowExecMode=="lists")FlowListRestore(editor);
            FlowExecSelect(m,Array.CreateInstance(PairType(m),0));
            if(_flowExecTrack!=null&&AllTracks(m).Any(t=>ReferenceEquals(t,_flowExecTrack)))
                Call(m,"RemoveInterpolable",new[]{_flowExecTrack.GetType()},new[]{_flowExecTrack});
            FlowDemand(AllTracks(m).Count==0,"unexpected_readback","Execution fixture track remained");
            FlowExecValues(machine);Call(machine,"ClearVariableValues");
            FlowDemand(FlowExecValues(machine).Count==0,"unexpected_readback","Execution variable cleanup failed");
            WriteField(machine,"_lastJumpTime",_flowExecInitialJump);
            _flowExecTrack=null;FlowExecKeys.Clear();_flowExecMode=null;_flowExecReturnArmed=false;
        }
        private static object FlowExecutionAction(object m,UiCommand cmd)
        {
            var p=FlowPlugin();var machine=FlowExecMachine(p);
            FlowDemand(Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW")=="1"&&Studio.Studio.Instance.dicInfo.Count==0&&
                (bool)ReadStatic(m,"InterfaceVisible"),"control_disabled","Expected open disposable empty Flow fixture");
            FlowDemand(cmd.value==true,"confirmation_required","Confirm exact execution fixture");
            FlowDemand(cmd.action=="flowExecutionState"||!Playing(m),"control_disabled","Pause before editing execution fixture");
            var tracks=AllTracks(m);var models=FlowModels(m);
            if(cmd.action=="createFlowExecutionFixture")
            {
                FlowDemand(new[]{"absolute","relative","label","return","print","lists"}.Contains(cmd.option),"invalid_value","Expected exact bounded execution fixture mode");
                FlowDemand(tracks.Count==0&&_flowExecTrack==null&&_ownedFlowTrack==null&&_flowPersistenceSnapshot==null&&models.Length==1&&
                    Duration(m)>=4&&FlowExecValues(machine).Count==0,"control_disabled","Expected no tracks, no variables and duration at least four seconds");
                var prior=FlowEditor(p);FlowDemand(prior==null||!prior.isActiveAndEnabled,"control_disabled","Close existing Flow editor");
                _flowExecInitialHelp=prior!=null&&(bool)ReadField(prior,"_showHelp");_flowExecInitialJump=(float)ReadField(machine,"_lastJumpTime");
                _flowExecMode=cmd.option;_flowExecReturnArmed=false;
                if(cmd.option=="lists")FlowListPrepare(prior);
                _flowExecTrack=Call(m,"AddInterpolable",new[]{m.GetType().Assembly.GetType("Timeline.InterpolableModel")},new[]{models[0]});
                try
                {
                    FlowDemand(_flowExecTrack!=null&&Owner(_flowExecTrack)=="Flow Control"&&Model(_flowExecTrack)=="Command"&&
                        AllTracks(m).Count==1&&ReferenceEquals(AllTracks(m)[0],_flowExecTrack)&&KeyMap(_flowExecTrack).Count==0,
                        "unexpected_readback","Native execution track creation mismatch");
                    switch(_flowExecMode)
                    {
                        case "absolute":FlowExecEdit(m,p,.4f,"JumpToTimeAbsolute","2");break;
                        case "relative":FlowExecEdit(m,p,.6f,"JumpToTimeRelative","1.4");break;
                        case "label":FlowExecEdit(m,p,.8f,"JumpToLabel","KKStudioSocket_Flow_Label");FlowExecEdit(m,p,2f,"MakeLabel","KKStudioSocket_Flow_Label");break;
                        case "return":FlowExecEdit(m,p,.5f,"JumpToTimeAbsolute","2");FlowExecEdit(m,p,1.25f,"SetValueToVariable",FlowExecVariable,"1");FlowExecEdit(m,p,2.8f,"None");break;
                        case "print":FlowExecEdit(m,p,.5f,"PrintToScreen","KKStudioSocket Flow fixture");break;
                        case "lists":FlowListCreate(m,p);break;
                    }
                    return FlowExecRead(m,machine);
                }
                catch{FlowExecCleanup(m,p,machine);throw;}
            }
            FlowDemand(tracks.Count==1&&_flowExecTrack!=null&&ReferenceEquals(tracks[0],_flowExecTrack)&&cmd.trackId==_flowExecTrack.GetHashCode()&&
                cmd.option==_flowExecMode&&KeyMap(_flowExecTrack).Count==FlowExecKeys.Count&&FlowExecKeys.All(x=>KeyMap(_flowExecTrack).Contains(x.Key)&&ReferenceEquals(KeyMap(_flowExecTrack)[x.Key],x.Value)),
                "selection_mismatch","Expected exact owned execution track and keys");
            if(cmd.action=="flowExecutionState")return FlowExecRead(m,machine);
            if(cmd.action=="flowListState"||cmd.action=="setFlowListScroll"||cmd.action=="setFlowListGeometry")return FlowListAction(p,cmd);
            if(cmd.action=="armFlowReturn")
            {
                FlowDemand(_flowExecMode=="return"&&!_flowExecReturnArmed&&Math.Abs((float)ReadField(machine,"_lastJumpTime")-.5f)<.00001f&&
                    (float)ReadStatic(m,"playbackTime")>=2f&&FlowExecValues(machine).Count==0,"control_disabled","First prove the native forward jump with no marker value");
                // Make the original jump a no-op before arming the variable-gated return. The marker at 1.25 is beyond the native .5-second crossing window and prevents a second return.
                FlowExecEdit(m,p,.5f,"None",add:false);FlowExecEdit(m,p,2.8f,"JumpReturn",add:false,conditional:true);
                _flowExecReturnArmed=true;return FlowExecRead(m,machine);
            }
            if(cmd.action=="removeFlowExecutionFixture")
            {
                FlowExecCleanup(m,p,machine);return new {removed=true};
            }
            throw new UiCommandException("unknown_action","Unknown execution fixture action");
        }
    }
}
