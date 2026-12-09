using System;
using System.Collections;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;
#if KK
using Studio;
#endif
namespace KKStudioSocket.UI
{
    internal sealed partial class NativeCharacterStatusUiAdapter
    {
#if KK
        private sealed class VoiceRowsSnapshot
        {
            public VoiceControl Owner;
            public OCIChar Character;
            public VoicePlayNode[] Nodes;
            public int[][] Model;
            public int Selected, PlaybackIndex;
            public string Key;
        }
        private static bool VoiceRowBinding(Button b,VoiceControl owner,VoicePlayNode node,bool delete)
        {
            return RuntimeDelegates(b).Count(d=>d.Target!=null && d.Target.GetType().FullName=="Studio.VoiceControl+<AddNode>c__AnonStorey0" && d.Method.Name==(delete?"<>m__1":"<>m__0") && object.ReferenceEquals(Field(d.Target,"$this"),owner) && object.ReferenceEquals(Field(d.Target,"vpn"),node))==1;
        }
        private static VoiceRowsSnapshot CaptureVoiceRows(MPCharCtrl ctrl)
        {
            var v=VoiceOwner(ctrl,true);var o=(OCIChar)Field(ctrl,"m_OCIChar");var model=VoiceModel(o);
            var nodes=((IList)Field(v,"listNode")).Cast<VoicePlayNode>().ToArray();int selected=(int)Field(v,"select"), playback=(int)Field(o.voiceCtrl,"index");
            Require(model.Length<=4096 && nodes.Length==model.Length && nodes.All(n=>n!=null) && nodes.Select(n=>n.GetInstanceID()).Distinct().Count()==nodes.Length,"unsupported_layout","Native voice model/node layout differs");
            var payload=o.objectInfo.dicKey+"|"+v.GetInstanceID()+"|"+selected+"|"+playback+"|"+o.voiceCtrl.isPlay+"|"+string.Join(";",nodes.Select((n,i)=>n.GetInstanceID()+":"+string.Join(",",model[i].Select(x=>x.ToString()).ToArray())+":"+(bool)Field(n,"m_Select")).ToArray());
            string key;using(var sha=SHA256.Create())key=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-","");
            return new VoiceRowsSnapshot{Owner=v,Character=o,Nodes=nodes,Model=model,Selected=selected,PlaybackIndex=playback,Key=key};
        }
        private static bool VoiceSelectionConsistent(VoiceRowsSnapshot s)
        {
            return s.Selected>=-1 && s.Selected<s.Nodes.Length && s.Nodes.Select((n,i)=>(bool)Field(n,"m_Select")== (i==s.Selected)).All(x=>x);
        }
        private static object VoiceRows(MPCharCtrl ctrl,UiCommand cmd)
        {
            Require(cmd.offset>=0 && cmd.limit>0 && cmd.limit<=100,"invalid_value","Use voice row pagination up to 100");
            var s=CaptureVoiceRows(ctrl);var all=(Button)Field(s.Owner,"buttonDeleteAll");
            return new{objectId=s.Character.objectInfo.dicKey,count=s.Nodes.Length,listKey=s.Key,selected=s.Selected,selectionConsistent=VoiceSelectionConsistent(s),playbackIndex=s.PlaybackIndex,playing=s.Character.voiceCtrl.isPlay,
                deleteAllRow=all==null?0:all.GetInstanceID(),deleteAllBound=ExactButton(all,s.Owner,"OnClickDeleteAll"),deleteAllEnabled=Enabled(all),
                items=s.Nodes.Select((n,i)=>new{row=i,nodeId=n.GetInstanceID(),ids=s.Model[i],selected=(bool)Field(n,"m_Select"),selectRow=((Button)Field(n,"m_Button")).GetInstanceID(),deleteRow=((Button)Field(n,"buttonDelete")).GetInstanceID(),selectBound=VoiceRowBinding((Button)Field(n,"m_Button"),s.Owner,n,false),deleteBound=VoiceRowBinding((Button)Field(n,"buttonDelete"),s.Owner,n,true),selectEnabled=Enabled((Button)Field(n,"m_Button")),deleteEnabled=Enabled((Button)Field(n,"buttonDelete"))}).Skip(cmd.offset).Take(cmd.limit).ToArray()};
        }
        private static object ChangeVoiceRow(MPCharCtrl ctrl,UiCommand cmd)
        {
            var s=CaptureVoiceRows(ctrl);Require(cmd.itemKey==s.Key && cmd.value==true,"selection_mismatch","Confirm exact live voice list key");
            Require(!s.Character.voiceCtrl.isPlay && VoiceSelectionConsistent(s),"busy","Stop playback and refresh inconsistent native voice selection first");
            Require(cmd.option=="select" || cmd.option=="delete" || cmd.option=="deleteAll","invalid_value","Use select, delete or deleteAll");
            int i=cmd.row??-1;bool all=cmd.option=="deleteAll",delete=cmd.option=="delete";Button b;
            if(all)
            {
                b=(Button)Field(s.Owner,"buttonDeleteAll");Require(b!=null && cmd.number==b.GetInstanceID() && cmd.row==s.Nodes.Length && ExactButton(b,s.Owner,"OnClickDeleteAll"),"selection_mismatch","Confirm exact whole-list count and native Delete All button");
                Require(s.Selected==-1 && s.PlaybackIndex==-1 && s.Nodes.Length>0,"unsupported_state","Native Delete All requires no selected row or playback index and a nonempty list");
            }
            else
            {
                Require(i>=0 && i<s.Nodes.Length,"selection_mismatch","Use exact live voice row");var node=s.Nodes[i];b=(Button)Field(node,delete?"buttonDelete":"m_Button");
                Require(b!=null && cmd.number==b.GetInstanceID() && VoiceRowBinding(b,s.Owner,node,delete),"selection_mismatch","Use exact bound native voice row button");
                if(delete)Require((s.Selected<=i || s.Selected==-1) && (s.PlaybackIndex==-1 || s.PlaybackIndex==i || s.PlaybackIndex<i),"unsupported_state","Native deletion would leave a stale selected/playback index");
            }
            Require(Enabled(b),"control_disabled","Native voice row button unavailable");
            if(all || delete || s.Selected!=i)b.onClick.Invoke();
            var after=CaptureVoiceRows(ctrl);var expected=all?new int[0][]:delete?s.Model.Where((x,j)=>j!=i).ToArray():s.Model;var expectedNodes=all?new VoicePlayNode[0]:delete?s.Nodes.Where((x,j)=>j!=i).ToArray():s.Nodes;
            int expectedSelected=all?-1:delete?(s.Selected==i?-1:s.Selected):i;
            int expectedPlayback=delete&&s.PlaybackIndex==i?-1:s.PlaybackIndex;
            Require(SameVoiceModel(after.Model,expected) && after.Nodes.SequenceEqual(expectedNodes) && after.Selected==expectedSelected && after.PlaybackIndex==expectedPlayback && VoiceSelectionConsistent(after) && !after.Character.voiceCtrl.isPlay,"unexpected_readback","Native voice row model, selection or surviving node identity differs");
            return VoiceRows(ctrl,cmd);
        }
#endif
    }
}
