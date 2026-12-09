using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;
using Studio;

namespace KKStudioSocket.UI
{
    internal sealed class NativeExitUiAdapter : IUiAdapter
    {
        public string Id {get{return "nativeExit";}}
#if KK
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private string _token;
        private int _dialogId;
        private int[] _ids;
        private ObjectCtrlInfo[] _objects;
        private float _deadline;
        private static bool Loaded(string scene){return SceneManager.GetSceneByName(scene).isLoaded;}
        private static global::Studio.Studio StudioInstance()
        {
            var s=global::Studio.Studio.Instance;
            if(s==null||s.dicObjectCtrl==null)throw new UiCommandException("plugin_not_ready","Studio not ready");
            return s;
        }
        private static object Field(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var f=t.GetField(name,I);
                if(f!=null)return f.GetValue(o);
            }
            throw new UiCommandException("unsupported_layout","Missing native exit field "+name);
        }
        private static object Call(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var m=t.GetMethod(name,I,null,Type.EmptyTypes,null);
                if(m!=null)return m.Invoke(o,null);
            }
            throw new UiCommandException("unsupported_layout","Missing native exit method "+name);
        }
        private static global::Studio.ExitScene Dialog()
        {
            if(!Loaded("StudioExit"))return null;
            var a=Resources.FindObjectsOfTypeAll<global::Studio.ExitScene>().Where(d=>d!=null&&d.gameObject.activeInHierarchy&&d.gameObject.scene.name=="StudioExit").ToArray();
            if(a.Length>1)throw new UiCommandException("unsupported_layout","Ambiguous native exit modal");
            return a.Length==1?a[0]:null;
        }
        private static Button ButtonOf(global::Studio.ExitScene d,bool yes)
        {
            var node=Field(d,yes?"yes":"no") as VoiceNode;
            var b=node==null?null:Field(node,"m_Button") as Button;
            if(b==null)throw new UiCommandException("unsupported_layout","Native exit button missing");
            return b;
        }
        private static bool Enabled(Button b){return b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable();}
        private static int[] Ids(){return StudioInstance().dicObjectCtrl.Keys.OrderBy(x=>x).ToArray();}
        private static bool SameIds(int[] a,int[] b){return a!=null&&b!=null&&a.OrderBy(x=>x).SequenceEqual(b);}
        private bool SameObjects(int[] ids)
        {
            return SameIds(_ids,ids)&&_objects!=null&&_objects.Length==ids.Length&&
                ids.Select((id,i)=>object.ReferenceEquals(_objects[i],StudioInstance().dicObjectCtrl[id])).All(x=>x);
        }
        private void Clear(){_token=null;_dialogId=0;_ids=null;_objects=null;_deadline=0;}
        private object State()
        {
            var d=Dialog();bool visible=Loaded("StudioExit");
            if(!visible&&_token!=null&&(_dialogId!=0||Time.realtimeSinceStartup>_deadline))Clear();
            if(d!=null&&_token!=null&&_dialogId==0)_dialogId=d.GetInstanceID();
            bool exact=d!=null&&_token!=null&&d.GetInstanceID()==_dialogId;
            var ids=Ids();
            return new{visible,exact,pending=_token!=null,token=exact?_token:null,
                yesEnabled=d!=null&&Enabled(ButtonOf(d,true)),noEnabled=d!=null&&Enabled(ButtonOf(d,false)),
                selectionMatches=exact&&SameObjects(ids),objectCount=ids.Length,timeScale=Time.timeScale};
        }
        private static bool Busy()
        {
            return Loaded("StudioExit")||Loaded("StudioCheck")||Loaded("StudioNotification")||Loaded("StudioWait")||
                Loaded("StudioStart")||Loaded("StudioSceneLoad")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress;
        }
        private object Open(UiCommand cmd)
        {
            State();
            if(cmd.value!=true)throw new UiCommandException("confirmation_required","Explicit value:true required to request native quit confirmation");
            var ids=Ids();
            if(!SameIds(cmd.objectIds,ids))throw new UiCommandException("selection_mismatch","Use complete current scene object IDs");
            if(Busy()||_token!=null)throw new UiCommandException("control_disabled","Native modal or scene operation active");
            var menus=Resources.FindObjectsOfTypeAll<SystemButtonCtrl>().Where(m=>m!=null&&m.gameObject.activeInHierarchy).ToArray();
            if(menus.Length!=1)throw new UiCommandException("window_closed","Open native System tab first");
            var manager=Manager.Scene.Instance;
            if(manager==null||Application.isEditor||(bool)Call(manager,"get_IsExit")||
                (bool)Call(manager,"get_IsNowLoading")||(bool)Call(manager,"get_IsFadeNow")||
                (bool)Field(manager,"isSkipGameExit")||
                new[]{"Init","Logo"}.Contains((string)Call(manager,"get_LoadSceneName")))
                throw new UiCommandException("control_disabled","Native quit confirmation preconditions not satisfied");
            _ids=ids;_objects=ids.Select(id=>StudioInstance().dicObjectCtrl[id]).ToArray();
            _token=Guid.NewGuid().ToString("N");_deadline=Time.realtimeSinceStartup+15f;
            try{Call(menus[0],"OnClickEnd");}
            catch{Clear();throw;}
            return new{pending=true,objectCount=ids.Length};
        }
        private object Resolve(UiCommand cmd)
        {
            if(_token==null||cmd.itemKey!=_token||!cmd.value.HasValue)
                throw new UiCommandException("confirmation_required","Use current native exit token and explicit boolean");
            var d=Dialog();
            if(d==null||_dialogId==0||d.GetInstanceID()!=_dialogId)
                throw new UiCommandException("selection_mismatch","Expected exact native exit modal");
            if(cmd.value.Value&&(!SameIds(cmd.objectIds,Ids())||!SameObjects(Ids())))
                throw new UiCommandException("selection_mismatch","Confirm with complete unchanged scene object IDs");
            var b=ButtonOf(d,cmd.value.Value);
            if(!Enabled(b))throw new UiCommandException("control_disabled","Native exit button disabled");
            bool confirmed=cmd.value.Value;
            b.onClick.Invoke();
            Clear();
            return new{pending=true,confirmed};
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=global::Studio.Studio.Instance!=null,actions=new[]{"state","open","resolve"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            StudioInstance();
            if(cmd.action=="state")return State();
            if(cmd.action=="open")return Open(cmd);
            if(cmd.action=="resolve")return Resolve(cmd);
            throw new UiCommandException("unknown_action","Unknown native exit action");
#else
            throw new UiCommandException("unsupported_game","Native exit adapter is verified for KK only");
#endif
        }
    }
}
