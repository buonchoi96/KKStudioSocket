using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using KKAPI.Studio.SaveLoad;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Native System Config audio controls, mapped by exact SoundData identity.
    internal sealed partial class NativeConfigUiAdapter : IUiAdapter
    {
        public string Id {get{return "nativeConfig";}}
#if KK
        private static readonly string[] Channels={"master","bgm","gameSE","systemSE","env","voice"};
        private static object Field(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var f=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
                if(f!=null)return f.GetValue(o);
            }
            throw new UiCommandException("unsupported_layout","Missing native Config field "+name);
        }
        private static global::Studio.ConfigCtrl Menu()
        {
            var m=Resources.FindObjectsOfTypeAll<global::Studio.ConfigCtrl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy).ToArray();
            if(m.Length!=1)throw new UiCommandException("window_closed","Open native System Config panel first");
            return m[0];
        }
        private static bool Enabled(Selectable b){return b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable();}
        private static bool Loaded(string name){return SceneManager.GetSceneByName(name).isLoaded;}
        private static bool Busy()
        {
            return Loaded("StudioCheck")||Loaded("StudioExit")||Loaded("StudioNotification")||Loaded("StudioSceneLoad")||
                StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress||
                global::Studio.Studio.Instance.colorPalette.visible;
        }
        private sealed class AudioRow
        {
            public int row;
            public string id;
            public global::Config.SoundData data;
            public Toggle toggle;
            public Slider slider;
        }
        private static AudioRow[] Rows(global::Studio.ConfigCtrl c)
        {
            var toggles=(Toggle[])Field(c,"toggleSound");var sliders=(Slider[])Field(c,"sliderSound");
            var data=(global::Config.SoundData[])Field(c,"<soundData>k__BackingField");
            if(data==null||toggles==null||sliders==null||data.Length!=Channels.Length||
                toggles.Length!=Channels.Length||sliders.Length!=Channels.Length)
                throw new UiCommandException("unsupported_layout","Native audio array layout mismatch");
            var system=Manager.Config.SoundData;
            var expected=new[]{system.Master,system.BGM,system.GameSE,system.SystemSE,system.ENV,Manager.Voice.Instance._Config.PCM};
            return Enumerable.Range(0,Channels.Length).Select(i=>{
                if(data[i]==null||!object.ReferenceEquals(data[i],expected[i])||toggles[i]==null||sliders[i]==null)
                    throw new UiCommandException("unsupported_layout","Native audio row identity mismatch "+Channels[i]);
                return new AudioRow{row=i,id=Channels[i],data=data[i],toggle=toggles[i],slider=sliders[i]};
            }).ToArray();
        }
        private static object State(AudioRow r)
        {
            var cb=Field(r.data,"ChangeEvent") as Delegate;
            return new{row=r.row,id=r.id,modelEnabled=r.data.Switch,modelVolume=r.data.Volume,effectiveGain=r.data.GetVolume(),
                toggle=r.toggle.isOn,slider=r.slider.value,min=r.slider.minValue,max=r.slider.maxValue,
                toggleVisible=r.toggle.gameObject.activeInHierarchy,sliderVisible=r.slider.gameObject.activeInHierarchy,
                toggleEnabled=Enabled(r.toggle),sliderEnabled=Enabled(r.slider),sliderInteractable=r.slider.interactable,
                eventSubscribers=cb==null?0:cb.GetInvocationList().Length};
        }
        private static void Demand(bool ok){if(!ok)throw new UiCommandException("control_disabled","Native Config control not interactable");}
        private static void Verify(AudioRow r)
        {
            if(r.toggle.isOn!=r.data.Switch||Math.Abs(r.slider.value-r.data.Volume)>.001f||
                r.slider.interactable!=r.data.Switch||Math.Abs(r.data.GetVolume()-(r.data.Switch?r.data.Volume*.01f:0f))>.001f)
                throw new UiCommandException("unexpected_readback","Native Config UI/model/effective gain mismatch");
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=global::Studio.Studio.Instance!=null,actions=new[]{"audio","setAudioEnabled","setAudioVolume","colorState","paletteState","openColor","setColor","closeColor"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            var c=Menu();if(IsColorAction(cmd.action))return ExecuteColor(c,cmd);var rows=Rows(c);
            if(cmd.action=="audio")return rows.Select(State).ToArray();
            if(cmd.action!="setAudioEnabled"&&cmd.action!="setAudioVolume")throw new UiCommandException("unknown_action","Unknown native Config action");
            Demand(!Busy());
            var r=rows.FirstOrDefault(x=>x.id==cmd.name&&x.row==cmd.row);
            if(r==null)throw new UiCommandException("selection_mismatch","Use exact discovered audio row and ID");
            if(cmd.action=="setAudioEnabled")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit enabled boolean required");
                Demand(Enabled(r.toggle));r.toggle.isOn=cmd.value.Value;
                if(r.data.Switch!=cmd.value.Value)throw new UiCommandException("unexpected_readback","Native Config switch did not update");
            }
            else
            {
                if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<r.slider.minValue||
                    cmd.number.Value>r.slider.maxValue||cmd.number.Value<0||cmd.number.Value>100)
                    throw new UiCommandException("invalid_value","Use integral volume within actual native slider bounds and 0..100");
                Demand(Enabled(r.slider)&&r.data.Switch);
                r.slider.value=(float)cmd.number.Value;
                if(r.data.Volume!=(int)cmd.number.Value)throw new UiCommandException("unexpected_readback","Native Config volume did not update");
            }
            Verify(r);return State(r);
#else
            throw new UiCommandException("unsupported_game","Native Config adapter is verified for KK only");
#endif
        }
    }
}
