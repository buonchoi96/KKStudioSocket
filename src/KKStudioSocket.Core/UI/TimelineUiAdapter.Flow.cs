using System;
using System.Collections;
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
                changed=bound&&(bool)ReadField(editor,"_anyChanged"),
                commandText=command==null?null:command.ToString()};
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
                    _ownedFlowTrack=null;_ownedFlowKey=null;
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
                _ownedFlowTrack=null;_ownedFlowKey=null;
            }
            else throw new UiCommandException("unknown_action","Unknown Flow fixture action");
            return FlowState(m,p);
        }
    }
}
