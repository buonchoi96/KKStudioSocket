using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using KKStudioSocket.Models.Requests;
#if KK
using Studio;
#endif
namespace KKStudioSocket.UI
{
    internal sealed partial class NativeCharacterStatusUiAdapter
    {
#if KK
        private sealed class RegistrationTarget
        {
            public MonoBehaviour Owner;
            public string Option,Path,Key,Name,Hash;
            public int Row,ObjectId;
        }
        private static string RegistrationHash(Stream stream)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
        }
        private static string RegistrationHash(string path)
        {
            using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))return RegistrationHash(stream);
        }
        private static RegistrationTarget SelectedRegistration(MPCharCtrl ctrl,string option)
        {
            var r=RegistrationOwner(ctrl,option,true);var paths=(IList)Field(r,"listPath");var nodes=(IDictionary)Field(r,"dicNode");int i=(int)Field(r,"select");
            Require(paths!=null && nodes!=null && i>=0 && i<paths.Count && nodes[i] is StudioNode,"selection_mismatch","Select an exact native registration row first");
            var n=(StudioNode)nodes[i];var f=RegistrationFile(RegistrationDirectory(option),paths[i],option=="pose");
            Require((bool)Field(n,"m_Select") && RegistrationRowBinding(n,r,i,option) && nodes.Values.Cast<StudioNode>().Count(x=>(bool)Field(x,"m_Select"))==1,"selection_mismatch","Native registration selection differs");
            Require(f.Length<=8*1024*1024,"unsupported_file","Registration file exceeds bounded readback size");
            return new RegistrationTarget{Owner=r,Option=option,Path=f.FullName,Key=RegistrationKey(f,n),Name=RegistrationLabel(n),Row=i,ObjectId=((OCIChar)Field(ctrl,"m_OCIChar")).objectInfo.dicKey,Hash=RegistrationHash(f.FullName)};
        }
        private static object RegistrationSelected(MPCharCtrl ctrl,UiCommand cmd)
        {
            var t=SelectedRegistration(ctrl,cmd.option);
            return new{option=t.Option,row=t.Row,name=t.Name,itemKey=t.Key,sha256=t.Hash,objectId=t.ObjectId};
        }
        private static RegistrationTarget ConfirmRegistrationTarget(MPCharCtrl ctrl,UiCommand cmd,string method)
        {
            var t=SelectedRegistration(ctrl,cmd.option);
            Require(cmd.row==t.Row && cmd.name==t.Name && cmd.itemKey==t.Key && cmd.value==true,"selection_mismatch","Confirm exact selected registration row, label and item key");
            Require(cmd.filter==t.Hash,"target_changed","Use current selected registration SHA256");
            var b=(Button)Field(t.Owner,"button"+method);
            Require(b!=null && cmd.number==b.GetInstanceID() && ExactButton(b,t.Owner,"OnClick"+method),"selection_mismatch","Use exact native registration button ID");
            Require(Enabled(b),"control_disabled","Native registration action unavailable");
            return t;
        }
        private static bool VoiceIdAvailable(int[] id)
        {
            var info=global::Studio.Info.Instance;
            if(info==null || id==null || id.Length!=3)return false;
            var groups=Field(info,"dicVoiceLoadInfo") as IDictionary;
            var categories=groups==null?null:groups[id[0]] as IDictionary;
            var items=categories==null?null:categories[id[1]] as IDictionary;
            return items!=null && items.Contains(id[2]) && items[id[2]]!=null;
        }
        private static object VoiceMetadata(MPCharCtrl ctrl,UiCommand cmd)
        {
            VoiceOwner(ctrl,true);var o=(OCIChar)Field(ctrl,"m_OCIChar");
            Require(cmd.offset>=0 && cmd.limit>0 && cmd.limit<=100,"invalid_value","Use metadata pagination up to 100");
            var list=VoiceModel(o);var info=global::Studio.Info.Instance;
            Require(info!=null,"not_ready","Native voice metadata unavailable");
            var groups=Field(info,"dicVoiceLoadInfo") as IDictionary;
            Require(groups!=null,"not_ready","Native voice catalog unavailable");
            var ids=new List<int[]>();
            foreach(int g in groups.Keys.Cast<int>().OrderBy(x=>x))
            {
                var categories=groups[g] as IDictionary;if(categories==null)continue;
                foreach(int c in categories.Keys.Cast<int>().OrderBy(x=>x))
                {
                    var items=categories[c] as IDictionary;if(items==null)continue;
                    foreach(int n in items.Keys.Cast<int>().OrderBy(x=>x))if(items[n]!=null)ids.Add(new[]{g,c,n});
                }
            }
            return new{count=list.Length,playing=o.voiceCtrl.isPlay,rows=list.Skip(cmd.offset).Take(cmd.limit).ToArray(),catalogTotal=ids.Count,catalog=ids.Skip(cmd.offset).Take(cmd.limit).ToArray()};
        }
        private static int[][] ReadVoiceRegistration(Stream stream,string name)
        {
            Require(stream.Length>0 && stream.Length<=65536,"unsupported_file","Bounded native voice registration file required");
            // Keep the read-only sharing lock through the native callback: reject external writes/deletes.
            using(var reader=new BinaryReader(new MemoryStream(ReadRegistrationBytes(stream)),new UTF8Encoding(false,true)))
            {
                Require(reader.ReadString()=="\u3010voice\u3011" && reader.ReadString()==name,"unsupported_file","Native voice registration header or display name differs");
                int count=reader.ReadInt32();Require(count>=0 && count<=4096 && reader.BaseStream.Length-reader.BaseStream.Position==12L*count,"unsupported_file","Native voice registration list length differs");
                var rows=new int[count][];
                for(int i=0;i<count;i++){rows[i]=new[]{reader.ReadInt32(),reader.ReadInt32(),reader.ReadInt32()};Require(VoiceIdAvailable(rows[i]),"unsupported_file","Voice registration contains unavailable metadata ID");}
                return rows;
            }
        }
        private static byte[] ReadRegistrationBytes(Stream stream)
        {
            stream.Position=0;var data=new byte[(int)stream.Length];int pos=0;
            while(pos<data.Length){int n=stream.Read(data,pos,data.Length-pos);if(n==0)throw new EndOfStreamException();pos+=n;}
            return data;
        }
        private static bool SameVoiceModel(int[][] a,int[][] b)
        {
            return a.Length==b.Length && a.Select((x,i)=>x.SequenceEqual(b[i])).All(x=>x);
        }
        private static object ApplyVoiceRegistration(MPCharCtrl ctrl,UiCommand cmd,bool append)
        {
            Require(cmd.option=="voice","unsupported_control","Use native Voice registration only");
            string method=append?"Import":"Load";var t=ConfirmRegistrationTarget(ctrl,cmd,method);var o=(OCIChar)Field(ctrl,"m_OCIChar");
            Require(!o.voiceCtrl.isPlay,"busy","Stop voice playback before changing registration list");
            var old=VoiceModel(o);int[][] expected;
            using(var stream=new FileStream(t.Path,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                Require(RegistrationHash(stream)==t.Hash,"target_changed","Voice registration changed since confirmation");
                int[][] incoming;
                try{incoming=ReadVoiceRegistration(stream,t.Name);}
                catch(IOException){throw new UiCommandException("unsupported_file","Invalid native voice registration file");}
                catch(ArgumentException){throw new UiCommandException("unsupported_file","Invalid native voice registration encoding");}
                expected=append?old.Concat(incoming).ToArray():incoming;
                Require(expected.Length<=4096,"invalid_value","Bounded voice model required");
                ((Button)Field(t.Owner,"button"+method)).onClick.Invoke();
                Require(SameVoiceModel(VoiceModel(o),expected) && ((IList)Field(VoiceOwner(ctrl,true),"listNode")).Count==expected.Length && !o.voiceCtrl.isPlay,"unexpected_readback","Native voice list model or UI readback differs");
            }
            return new{count=expected.Length,previousCount=old.Length,append,sha256=t.Hash,playing=o.voiceCtrl.isPlay};
        }
        private RegistrationTarget pendingRegistrationDelete;
        private string registrationDeleteToken;
        private int registrationDialogId;
        private float registrationDeleteDeadline;
        private void ClearRegistrationDelete()
        {
            pendingRegistrationDelete=null;registrationDeleteToken=null;registrationDialogId=0;registrationDeleteDeadline=0;
        }
        private static global::Studio.CheckScene RegistrationDialog(RegistrationTarget t)
        {
            if(t==null || t.Owner==null || !SceneManager.GetSceneByName("StudioCheck").isLoaded)return null;
            var ds=Resources.FindObjectsOfTypeAll<global::Studio.CheckScene>().Where(d=>d!=null && d.gameObject.activeInHierarchy && d.gameObject.scene.IsValid()).ToArray();
            if(ds.Length!=1)return null;
            var yf=typeof(global::Studio.CheckScene).GetField("unityActionYes",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            var nf=typeof(global::Studio.CheckScene).GetField("unityActionNo",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            Require(yf!=null && nf!=null,"unsupported_layout","Native registration confirmation callbacks unavailable");
            var y=yf.GetValue(null) as UnityAction;var n=nf.GetValue(null) as UnityAction;
            if(y==null || n==null || y.GetInvocationList().Length!=1 || n.GetInvocationList().Length!=1 || !object.ReferenceEquals(y.Target,t.Owner) || !object.ReferenceEquals(n.Target,t.Owner) || y.Method.Name!="OnSelectDeleteYes" || n.Method.Name!="OnSelectDeleteNo" || y.Method.DeclaringType!=t.Owner.GetType() || n.Method.DeclaringType!=t.Owner.GetType())return null;
            return ds[0];
        }
        private static Button RegistrationDialogButton(global::Studio.CheckScene d,bool yes)
        {
            var n=Field(d,yes?"buttonYes":"buttonNo") as global::Studio.VoiceNode;
            var b=n==null?null:Field(n,"m_Button") as Button;
            Require(b!=null,"unsupported_layout","Native confirmation button unavailable");return b;
        }
        private static bool SameRegistrationTarget(RegistrationTarget a,RegistrationTarget b)
        {
            return a!=null && b!=null && object.ReferenceEquals(a.Owner,b.Owner) && a.Option==b.Option && a.ObjectId==b.ObjectId && a.Row==b.Row && a.Key==b.Key && a.Name==b.Name && a.Path.Equals(b.Path,StringComparison.OrdinalIgnoreCase) && a.Hash==b.Hash;
        }
        private static object RegistrationDialogProbe(RegistrationTarget t,UiCommand cmd)
        {
            var ds=Resources.FindObjectsOfTypeAll<global::Studio.CheckScene>().Where(d=>d!=null && d.gameObject.activeInHierarchy && d.gameObject.scene.IsValid()).ToArray();
            var yf=typeof(global::Studio.CheckScene).GetField("unityActionYes",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);var y=yf==null?null:yf.GetValue(null) as UnityAction;
            var nf=typeof(global::Studio.CheckScene).GetField("unityActionNo",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);var n=nf==null?null:nf.GetValue(null) as UnityAction;
            return new{candidates=ds.Length,sceneMatches=ds.Count(d=>d.gameObject.scene.name=="StudioCheck"),yesCount=y==null?0:y.GetInvocationList().Length,noCount=n==null?0:n.GetInvocationList().Length,
                yesOwner=t!=null&&y!=null&&object.ReferenceEquals(y.Target,t.Owner),noOwner=t!=null&&n!=null&&object.ReferenceEquals(n.Target,t.Owner),
                yesMethod=y==null?null:y.Method.Name,noMethod=n==null?null:n.Method.Name,
                yesDeclaring=t!=null&&t.Owner!=null&&y!=null&&y.Method.DeclaringType==t.Owner.GetType(),noDeclaring=t!=null&&t.Owner!=null&&n!=null&&n.Method.DeclaringType==t.Owner.GetType(),
                ownerAlive=t!=null&&t.Owner!=null,objectMatches=t!=null&&cmd.objectId==t.ObjectId,optionMatches=t!=null&&cmd.option==t.Option};
        }
        private object RegistrationDeleteState(UiCommand cmd)
        {
            bool visible=SceneManager.GetSceneByName("StudioCheck").isLoaded;
            if(!visible && pendingRegistrationDelete!=null && (registrationDialogId!=0 || Time.realtimeSinceStartup>registrationDeleteDeadline))ClearRegistrationDelete();
            var t=pendingRegistrationDelete;var dialog=RegistrationDialog(t);
            if(dialog!=null && registrationDialogId==0)registrationDialogId=dialog.GetInstanceID();
            bool exact=dialog!=null && dialog.GetInstanceID()==registrationDialogId && cmd.objectId==t.ObjectId && cmd.option==t.Option;
            bool matches=false;
            if(exact){try{matches=SameRegistrationTarget(t,SelectedRegistration(Controller(cmd),t.Option));}catch(UiCommandException){}catch(IOException){}}
            return new{visible,exact,pending=t!=null,token=exact?registrationDeleteToken:null,row=exact?t.Row:-1,itemKey=exact?t.Key:null,sha256=exact?t.Hash:null,name=exact?t.Name:null,selectionMatches=matches,yesEnabled=exact&&Enabled(RegistrationDialogButton(dialog,true)),noEnabled=exact&&Enabled(RegistrationDialogButton(dialog,false)),diagnostic=visible&&!exact?RegistrationDialogProbe(t,cmd):null};
        }
        private object BeginRegistrationDelete(MPCharCtrl ctrl,UiCommand cmd)
        {
            RegistrationDeleteState(cmd);
            Require(pendingRegistrationDelete==null,"busy","Native registration confirmation already pending");
            var t=ConfirmRegistrationTarget(ctrl,cmd,"Delete");
            pendingRegistrationDelete=t;registrationDeleteToken=Guid.NewGuid().ToString("N");registrationDeleteDeadline=Time.realtimeSinceStartup+15f;
            try{((Button)Field(t.Owner,"buttonDelete")).onClick.Invoke();}catch{ClearRegistrationDelete();throw;}
            return new{pending=true,row=t.Row,itemKey=t.Key};
        }
        private object ResolveRegistrationDelete(UiCommand cmd)
        {
            var t=pendingRegistrationDelete;
            Require(t!=null && cmd.objectId==t.ObjectId && cmd.option==t.Option && cmd.value.HasValue && cmd.itemKey==registrationDeleteToken,"confirmation_required","Use exact registration confirmation token and explicit boolean");
            var d=RegistrationDialog(t);
            Require(d!=null && registrationDialogId!=0 && d.GetInstanceID()==registrationDialogId,"selection_mismatch","Expected exact native registration modal");
            if(cmd.value.Value)
            {
                Require(cmd.row==t.Row && cmd.name==t.Key && cmd.filter==t.Hash,"selection_mismatch","Confirm exact pending row, item key and SHA256");
                Require(SameRegistrationTarget(t,SelectedRegistration(Controller(cmd),t.Option)),"target_changed","Native registration target changed since modal opened");
            }
            var b=RegistrationDialogButton(d,cmd.value.Value);Require(Enabled(b),"control_disabled","Native confirmation button unavailable");
            bool yes=cmd.value.Value;b.onClick.Invoke();ClearRegistrationDelete();
            if(yes)Require(!File.Exists(t.Path) && !((IList)Field(t.Owner,"listPath")).Cast<string>().Any(x=>Path.GetFullPath(x).Equals(t.Path,StringComparison.OrdinalIgnoreCase)),"unexpected_readback","Native delete did not remove exact file and row");
            else Require(File.Exists(t.Path) && RegistrationHash(t.Path)==t.Hash,"unexpected_readback","Native cancel did not preserve exact registration file");
            return new{pending=true,confirmed=yes,itemKey=t.Key};
        }
#endif
    }
}
