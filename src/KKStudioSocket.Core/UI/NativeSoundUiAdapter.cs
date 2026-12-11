using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;
using Studio;

namespace KKStudioSocket.UI
{
    // Native Sound tab. Use the actual list nodes and button callbacks.
    internal sealed partial class NativeSoundUiAdapter : IUiAdapter
    {
        public string Id {get{return "nativeSound";}}
#if KK
        private const BindingFlags I=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        private static object Field(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var f=t.GetField(name,I);
                if(f!=null)return f.GetValue(o);
            }
            throw new UiCommandException("unsupported_layout","Missing native sound field "+name);
        }
        private static global::Studio.Studio Instance()
        {
            var s=global::Studio.Studio.Instance;
            if(s==null||s.sceneInfo==null)throw new UiCommandException("plugin_not_ready","Studio not ready");
            return s;
        }
        private static bool Enabled(Selectable b){return b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable();}
        private static bool ExactSoundButton(Channel c, string field, string callback)
        {
            var b=c.Button(field);
            if(b==null)return false;
            var calls=(System.Collections.IList)Field(Field(b.onClick,"m_Calls"),"m_RuntimeCalls");
            var count=0;
            foreach(var call in calls)
            {
                if(call==null||call.GetType().FullName!="UnityEngine.Events.InvokableCall")continue;
                var handler=Field(call,"Delegate") as Delegate;
                if(handler==null)continue;
                count+=handler.GetInvocationList().Count(d=>object.ReferenceEquals(d.Target,c.ui)&&
                    d.Method.DeclaringType==c.ui.GetType()&&d.Method.Name==callback&&d.Method.GetParameters().Length==0);
            }
            return count==1;
        }
        private static bool SoundEventEnabled(Channel c,string field,string callback)
        {
            var b=c.Button(field);
            return c.ui.gameObject.activeInHierarchy&&b!=null&&b.IsInteractable()&&ExactSoundButton(c,field,callback);
        }
        private static object SoundEventState(Channel c,string field,string callback,bool functional)
        {
            var b=c.Button(field);
            return new{active=b.gameObject.activeInHierarchy,interactable=b.IsInteractable(),
                bound=ExactSoundButton(c,field,callback),apiEnabled=functional&&SoundEventEnabled(c,field,callback)};
        }
        private static void Demand(bool b){if(!b)throw new UiCommandException("control_disabled","Native sound control not interactable");}
        private static bool Loaded(string name){return SceneManager.GetSceneByName(name).isLoaded;}
        private static bool Busy(){return Loaded("StudioCheck")||Loaded("StudioExit")||Loaded("StudioNotification")||Loaded("StudioSceneLoad")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress;}
        private static SoundButtonCtrl Menu()
        {
            var m=Resources.FindObjectsOfTypeAll<SoundButtonCtrl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy).ToArray();
            if(m.Length!=1)throw new UiCommandException("window_closed","Open native Sound tab first");
            return m[0];
        }
        private static Array Panels(SoundButtonCtrl m)
        {
            var a=Field(m,"ciRoot") as Array;
            if(a==null||a.Length==0)throw new UiCommandException("unsupported_layout","Native Sound panels missing");
            return a;
        }
        private static GameObject Panel(object p){return (GameObject)Field(p,"obj");}
        private static Button ButtonOf(object p){return (Button)Field(p,"button");}
        private static int Selected(SoundButtonCtrl m){return (int)Field(m,"select");}
        private static string PanelKind(GameObject p)
        {
            if(p.GetComponentInChildren<BGMControl>(true)!=null)return "bgm";
            if(p.GetComponentInChildren<ENVControl>(true)!=null)return "env";
            if(p.GetComponentInChildren<OutsideSoundControl>(true)!=null)return "outside";
            if(p.GetComponentInChildren<VoiceControl>(true)!=null)return "voice";
            return p.name;
        }
        private static bool ExactSoundPanelBinding(SoundButtonCtrl owner,Button button,int row)
        {
            if(button==null)return false;
            var evt=button.onClick;
            if(evt.GetPersistentEventCount()!=1||evt.GetPersistentTarget(0)!=owner||evt.GetPersistentMethodName(0)!="OnClickButton")return false;
            var runtime=(System.Collections.IList)Field(Field(evt,"m_Calls"),"m_RuntimeCalls");
            var persistent=(System.Collections.IList)Field(Field(evt,"m_PersistentCalls"),"m_Calls");
            if(runtime.Count!=0||persistent.Count!=1)return false;
            var call=persistent[0];
            return Field(call,"m_CallState").ToString()!="Off"&&Field(call,"m_Mode").ToString()=="Int"&&
                (int)Field(Field(call,"m_Arguments"),"m_IntArgument")==row;
        }
        private static bool SoundPanelEventEnabled(SoundButtonCtrl owner,Button button,int row)
        {
            return Enabled(button)||(owner.gameObject.activeInHierarchy&&button!=null&&button.IsInteractable()&&ExactSoundPanelBinding(owner,button,row));
        }
        private static object PanelState(SoundButtonCtrl m)
        {
            var a=Panels(m);
            return new{selected=Selected(m),panels=Enumerable.Range(0,a.Length).Select(i=>{
                var p=a.GetValue(i);var go=Panel(p);var b=ButtonOf(p);
                return new{row=i,id=PanelKind(go),name=b.gameObject.name,active=go.activeSelf,visible=go.activeInHierarchy,enabled=Enabled(b),
                    buttonActive=b.gameObject.activeInHierarchy,interactable=b.IsInteractable(),bindingVerified=ExactSoundPanelBinding(m,b,i),apiEnabled=SoundPanelEventEnabled(m,b,i)};
            }).ToArray()};
        }
        private static object SetPanel(SoundButtonCtrl m,UiCommand cmd)
        {
            var a=Panels(m);int current=Selected(m);
            if(cmd.row!=current)throw new UiCommandException("selection_mismatch","Use current Sound panel row");
            if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<-1||cmd.number.Value>=a.Length)
                throw new UiCommandException("invalid_value","Use discovered panel row or -1");
            int target=(int)cmd.number.Value;
            if(target!=current)
            {
                int row=target==-1?current:target;var b=ButtonOf(a.GetValue(row));Demand(SoundPanelEventEnabled(m,b,row));b.onClick.Invoke();
            }
            if(Selected(m)!=target||Enumerable.Range(0,a.Length).Any(i=>Panel(a.GetValue(i)).activeSelf!=(i==target)))
                throw new UiCommandException("unexpected_readback","Native Sound panel state mismatch");
            return PanelState(m);
        }
        private sealed class Channel
        {
            public string id;
            public Component ui;
            public object model;
            public Dictionary<int,StudioNode> nodes;
            public GameObject bottom;
            public AudioSource Source{get{return Field(model,"audioSource") as AudioSource;}}
            public int Current{get{return id=="outside"?(int)Field(ui,"select"):(int)Field(model,"m_No");}}
            public bool Playing{get{return (bool)Field(model,"m_Play");}}
            public bool Paused{get{return id=="bgm"&&(bool)Field(model,"<isPause>k__BackingField");}}
            public bool Repeat{get{return Convert.ToInt32(Field(model,"m_Repeat"))==1;}}
            public Button Button(string field){return (Button)Field(ui,field);}
        }
        private static Channel GetChannel(SoundButtonCtrl m,string id)
        {
            if(id!="bgm"&&id!="env"&&id!="outside")throw new UiCommandException("unknown_control","Use bgm, env or outside");
            var a=Panels(m);
            var matches=Enumerable.Range(0,a.Length).Where(i=>PanelKind(Panel(a.GetValue(i)))==id).ToArray();
            if(matches.Length!=1)throw new UiCommandException("unsupported_layout","Missing or ambiguous native sound panel");
            var go=Panel(a.GetValue(matches[0]));
            Component ui=id=="bgm"?(Component)go.GetComponentInChildren<BGMControl>(true):id=="env"?(Component)go.GetComponentInChildren<ENVControl>(true):go.GetComponentInChildren<OutsideSoundControl>(true);
            var model=Field(Instance().sceneInfo,id=="bgm"?"bgmCtrl":id=="env"?"envCtrl":"outsideSoundCtrl");
            return new Channel{id=id,ui=ui,model=model,nodes=(Dictionary<int,StudioNode>)Field(ui,"dicNode"),bottom=(GameObject)Field(ui,"objBottom")};
        }
        private static string Key(StudioNode node,int id){return id.ToString()+":"+node.GetInstanceID().ToString();}
        private static string AssetName(Channel c,int id)
        {
            if(c.id=="outside")return ExternalFile(c,id);
            global::Studio.Info.LoadCommonInfo item;
            var catalog=c.id=="bgm"?global::Studio.Info.Instance.dicBGMLoadInfo:global::Studio.Info.Instance.dicENVLoadInfo;
            return catalog.TryGetValue(id,out item)?item.fileName:null;
        }
        private static object State(Channel c)
        {
            var source=c.id=="outside"?ExternalSource(c):c.Source;
            var clip=source==null?null:source.clip;
            var repeatSprites=(Sprite[])Field(c.ui,"spriteRepeat");
            var expandSprites=(Sprite[])Field(c.ui,"spriteExpansion");
            return new{id=c.id,visible=c.ui.gameObject.activeInHierarchy,expanded=c.bottom.activeSelf,
                row=c.Current,selectedIds=c.nodes.Where(x=>x.Value.select).Select(x=>x.Key).OrderBy(x=>x).ToArray(),
                total=c.nodes.Count,repeat=c.Repeat,modelPlaying=c.Playing,paused=c.Paused,
                sourcePlaying=source!=null&&source.isPlaying,sourceLoop=source!=null? (bool?)source.loop:null,
                clip=clip!=null?clip.name:null,externalFile=c.id=="outside"?ExternalModelFile(c):null,hasClip=clip!=null,clipLength=clip==null?0f:clip.length,
                time=source==null?0f:source.time,indicator=((Image)Field(c.ui,"imagePlayNow")).enabled,
                repeatSpriteMatches=c.Button("buttonRepeat").image.sprite==repeatSprites[c.Repeat?1:0],
                expansionSpriteMatches=c.Button("buttonExpansion").image.sprite==expandSprites[c.bottom.activeSelf?1:0],
                externalManagerSources=c.id=="outside"?(int?)ManagerBgmSources().Length:null,externalActiveSources=c.id=="outside"?(int?)ManagerBgmSources().Count(x=>x.isPlaying):null,
                eventControls=new{repeat=SoundEventState(c,"buttonRepeat","OnClickRepeat",true),pause=SoundEventState(c,"buttonPause","OnClickPause",c.id=="bgm")},
                 controls=new{expand=Enabled(c.Button("buttonExpansion")),repeat=Enabled(c.Button("buttonRepeat")),
                    play=Enabled(c.Button("buttonPlay")),stop=Enabled(c.Button("buttonStop")),pause=Enabled(c.Button("buttonPause"))}};
        }
        // Read-only availability, separate from positive playback qualification.
        private static object CatalogAvailability(Channel c)
        {
            if(c.id=="outside")throw new UiCommandException("unsupported_control","External audio uses a file-backed catalog");
            var model=c.id=="bgm"?global::Studio.Info.Instance.dicBGMLoadInfo:global::Studio.Info.Instance.dicENVLoadInfo;
            if(model==null||c.nodes==null)throw new UiCommandException("plugin_not_ready","Native audio catalog unavailable");
            var modelIds=model.Keys.OrderBy(x=>x).ToArray();
            var uiIds=c.nodes.Keys.OrderBy(x=>x).ToArray();
            int matching=c.nodes.Count(x=>model.ContainsKey(x.Key)&&model[x.Key]!=null&&!string.IsNullOrEmpty(model[x.Key].fileName));
            int enabled=c.nodes.Count(x=>Enabled(x.Value.buttonUI)&&model.ContainsKey(x.Key)&&model[x.Key]!=null&&!string.IsNullOrEmpty(model[x.Key].fileName));
            bool selectedAsset=model.ContainsKey(c.Current)&&model[c.Current]!=null&&!string.IsNullOrEmpty(model[c.Current].fileName)&&c.nodes.ContainsKey(c.Current);
            return new{id=c.id,modelCount=modelIds.Length,uiCount=uiIds.Length,matchingRows=matching,enabledRows=enabled,identicalIds=modelIds.SequenceEqual(uiIds),current=c.Current,selectedAsset,
                reason=modelIds.Length==0&&uiIds.Length==0?"empty_native_catalog":!modelIds.SequenceEqual(uiIds)?"catalog_ui_mismatch":matching==0?"no_resolved_asset":"catalog_present",
                playBinding=ExactSoundButton(c,"buttonPlay","OnClickPlay"),stopBinding=ExactSoundButton(c,"buttonStop","OnClickStop"),
                panelActive=c.ui.gameObject.activeInHierarchy,expanded=c.bottom.activeInHierarchy};
        }
        private static object Catalog(Channel c,UiCommand cmd)
        {
            return new{current=c.Current,total=c.nodes.Count,items=c.nodes.OrderBy(x=>x.Key).Skip(cmd.offset).Take(cmd.limit).Select(x=>new{
                id=x.Key,itemKey=c.id=="outside"?ExternalKey(c,x.Key):Key(x.Value,x.Key),name=x.Value.text,asset=AssetName(c,x.Key),selected=x.Value.select,enabled=Enabled(x.Value.buttonUI)
            }).ToArray()};
        }

        private static object Change(Channel c,UiCommand cmd)
        {
            Demand(c.ui.gameObject.activeInHierarchy);
            if(cmd.action=="setExpanded"||cmd.action=="setRepeat")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit boolean required");
                bool expansion=cmd.action=="setExpanded";
                if(!expansion&&c.id=="outside")return SetExternalRepeat(c,cmd);
                var b=c.Button(expansion?"buttonExpansion":"buttonRepeat");
                Demand(expansion?Enabled(b):SoundEventEnabled(c,"buttonRepeat","OnClickRepeat"));
                if((expansion?c.bottom.activeSelf:c.Repeat)!=cmd.value.Value)b.onClick.Invoke();
                if((expansion?c.bottom.activeSelf:c.Repeat)!=cmd.value.Value)
                    throw new UiCommandException("unexpected_readback","Native sound toggle mismatch");
                return State(c);
            }
            Demand(c.bottom.activeInHierarchy);
            if(c.id=="outside")return ChangeExternal(c,cmd);
            if(cmd.action=="select")
            {

                if(cmd.row!=c.Current)throw new UiCommandException("selection_mismatch","Use current native sound selection ID");
                StudioNode node;
                if(!cmd.objectId.HasValue||!c.nodes.TryGetValue(cmd.objectId.Value,out node)||AssetName(c,cmd.objectId.Value)==null)
                    throw new UiCommandException("invalid_value","Use a live stock audio catalog ID");
                if(cmd.itemKey!=Key(node,cmd.objectId.Value))throw new UiCommandException("selection_mismatch","Use exact current native catalog item key");
                Demand(Enabled(node.buttonUI));
                if(c.id=="bgm"&&(bool)Field(Field(Instance().sceneInfo,"outsideSoundCtrl"),"m_Play"))
                    throw new UiCommandException("control_disabled","Stop external playback explicitly before changing BGM");
                if(c.Current!=cmd.objectId.Value)node.buttonUI.onClick.Invoke();
                if(c.Current!=cmd.objectId.Value||!node.select||c.nodes.Count(x=>x.Value.select)!=1)
                    throw new UiCommandException("unexpected_readback","Native audio selection mismatch");
                return State(c);
            }

            if(cmd.action=="pause"&&c.id!="bgm")
                throw new UiCommandException("unsupported_control","Native ENV pause callback is empty");
            string button=cmd.action=="play"?"buttonPlay":cmd.action=="stop"?"buttonStop":cmd.action=="pause"?"buttonPause":null;
            if(button==null)throw new UiCommandException("unknown_action","Unknown native sound action");
            if(cmd.row!=c.Current)throw new UiCommandException("selection_mismatch","Use current native sound selection ID");
            if(cmd.action=="play")
            {
                if(!c.nodes.ContainsKey(c.Current)||AssetName(c,c.Current)==null)throw new UiCommandException("invalid_value","Select stock audio first");
                if(c.id=="bgm"&&(bool)Field(Field(Instance().sceneInfo,"outsideSoundCtrl"),"m_Play"))
                    throw new UiCommandException("control_disabled","External playback is active");
            }
            if(cmd.action=="pause"&&!c.Playing)throw new UiCommandException("control_disabled","BGM is not playing");
            var control=c.Button(button);Demand(cmd.action=="pause"?SoundEventEnabled(c,button,"OnClickPause"):Enabled(control));control.onClick.Invoke();
            if(cmd.action=="stop"?c.Playing:cmd.action=="pause"?!c.Paused:!c.Playing||c.Paused)
                throw new UiCommandException("unexpected_readback","Native playback flag mismatch");
            return State(c);
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=global::Studio.Studio.Instance!=null,actions=new[]{"panels","setPanel","state","catalog","catalogAvailability","setExpanded","setRepeat","select","play","pause","stop"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            Instance();var m=Menu();
            if(cmd.action=="panels")return PanelState(m);
            if(cmd.action=="setPanel"){Demand(!Busy());return SetPanel(m,cmd);}
            var c=GetChannel(m,cmd.name);
            if(cmd.action=="state")return State(c);
            if(cmd.action=="catalog")return Catalog(c,cmd);
            if(cmd.action=="catalogAvailability")return CatalogAvailability(c);
            Demand(!Busy());
            return Change(c,cmd);
#else
            throw new UiCommandException("unsupported_game","Native Sound adapter is verified for KK only");
#endif
        }
    }
}
