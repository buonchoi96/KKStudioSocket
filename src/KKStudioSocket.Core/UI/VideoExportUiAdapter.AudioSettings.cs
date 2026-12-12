using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class VideoExportUiAdapter
    {
#if KK
        private static readonly string[] AudioCodecNames={"AAC","AC3","FLAC","Opus","Vorbis"};
        private static readonly int[] AudioRates={8000,11025,16000,22050,32000,44100,88200};

        private static object AudioState(Window w)
        {
            var type=w.type;
            var extension=FormatField(w);
            var selected=extension.GetValue(w.instance);
            var codecType=type.Assembly.GetType("VideoExport.AudioCodecs.AudioCodecType",false);
            Demand(codecType!=null&&codecType.IsEnum&&Enum.GetUnderlyingType(codecType)==typeof(int)&&
                string.Join("|",Enum.GetNames(codecType))==string.Join("|",AudioCodecNames),
                "unsupported_layout","Unexpected native audio codec enum");
            for(int i=0;i<AudioCodecNames.Length;i++)
                Demand(Convert.ToInt32(Enum.Parse(codecType,AudioCodecNames[i]))==i,"unsupported_layout","Unexpected audio codec ordinal");
            var supports=type.GetMethod("ContainerSupportsAudio",S,null,new[]{extension.FieldType},null);
            var compatible=type.GetMethod("CodecCompatibleWithContainer",S,null,new[]{extension.FieldType,codecType},null);
            Demand(supports!=null&&supports.ReturnType==typeof(bool)&&compatible!=null&&compatible.ReturnType==typeof(bool),
                "unsupported_layout","Unexpected audio compatibility API");
            var codecs=Field(type,"_codecs",null,I).GetValue(w.instance) as IList;
            Demand(codecs!=null&&codecs.Count==AudioCodecNames.Length,"plugin_not_ready","Native audio codec list unavailable");
            var codecInterface=type.Assembly.GetType("VideoExport.AudioCodecs.IAudioCodec",false);
            Demand(codecInterface!=null&&codecInterface.IsInterface,"unsupported_layout","Unexpected audio codec interface");
            var prop=codecInterface.GetProperty("CodecType");
            Demand(prop!=null&&prop.PropertyType==codecType&&prop.GetGetMethod()!=null,"unsupported_layout","Unexpected audio codec getter");
            var compatibleNames=new List<string>();
            for(int i=0;i<codecs.Count;i++)
            {
                var c=codecs[i];
                Demand(c!=null&&c.GetType().Assembly==type.Assembly&&
                    c.GetType().FullName=="VideoExport.AudioCodecs."+AudioCodecNames[i]+"Codec",
                    "unsupported_layout","Unreviewed native audio codec implementation");
                var v=prop.GetValue(c,null);
                Demand(Enum.GetName(codecType,v)==AudioCodecNames[i],"unsupported_layout","Audio codec index mismatch");
                if((bool)compatible.Invoke(null,new[]{selected,v}))compatibleNames.Add(AudioCodecNames[i]);
            }
            var providers=Field(type,"_audioPlugins",null,I).GetValue(w.instance) as IList;
            var configs=Field(type,"_audioPluginConfigs",null,I).GetValue(w.instance) as IDictionary;
            Demand(providers!=null&&configs!=null&&providers.Count==configs.Count&&providers.Count<=128,
                "unsupported_layout","Unexpected audio provider registry");
            var configType=type.Assembly.GetType("VideoExport.AudioPlugins.AudioPluginConfig",false);
            Demand(configType!=null,"unsupported_layout","Unexpected audio provider config type");
            var enabledField=Field(configType,"enabled",typeof(bool),I);
            int enabled=0;
            foreach(var p in providers)
            {
                var c=configs[p];
                Demand(c!=null&&c.GetType()==configType,"unsupported_layout","Unexpected audio provider config");
                if((bool)enabledField.GetValue(c))enabled++;
            }
            var rates=CheckedPresets(w.instance,"_presetSampleRate",AudioRates);
            int codec=Read<int>(w,"_selectedCodec"), rate=Read<int>(w,"_exportSampleRate");
            Demand(codec>=0&&codec<AudioCodecNames.Length,"unexpected_readback","Invalid selected audio codec");
            bool create=Read<bool>(w,"_autoGenerateVideo"), expanded=Read<bool>(w,"_showAudioSection");
            bool include=Read<bool>(w,"_includeAudio"), support=(bool)supports.Invoke(null,new[]{selected});
            Demand(support==(compatibleNames.Count>0),"unexpected_readback","Native audio compatibility disagreement");
            bool visible=w.Open&&create;
            return new{open=w.Open,visible,expanded,includeAudio=include,format=EnumName(w,extension),containerSupportsAudio=support,
                providerCount=providers.Count,enabledProviderCount=enabled,
                sampleRate=rate,sampleRatePresets=rates,selectedCodec=AudioCodecNames[codec],
                compatibleCodecs=compatibleNames.ToArray(),configurationEnabled=visible&&expanded&&include&&support&&enabled>0,
                backgroundHeight=w.Background==null?0f:w.Background.rect.height};
        }
        private static object Audio(Window w,UiCommand cmd)
        {
            if(cmd.action=="audioState")return AudioState(w);
            RequireWindow(w);
            Demand(Read<bool>(w,"_autoGenerateVideo"),"control_disabled","Enable Create Video first");
            AudioState(w);
            if(cmd.action=="setAudioExpanded")Write(w,"_showAudioSection",Bool(cmd));
            else
            {
                Demand(Read<bool>(w,"_showAudioSection"),"control_disabled","Expand Audio Settings first");
                // Include Audio is visible even for containers with no audio or no registered providers.
                Write(w,"_includeAudio",Bool(cmd));
            }
            return AudioState(w);
        }
#endif
    }
}
