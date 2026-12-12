using System;
using System.Collections.Generic;
using System.Reflection;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class VideoExportUiAdapter
    {
#if KK
        private static readonly string[] WebmCodecs={"VP8","VP9"}, WebmDeadlines={"Best","Good","Realtime"};
        private static readonly string[] GifTools={"FFmpeg","Gifski"}, GifDithers={"None","Bayer","FloydSteinberg"};
        private static readonly string[] MovProfiles={"ProRes422Proxy","ProRes422LT","ProRes422","ProRes422HQ","ProRes4444","ProRes4444XQ"};
        private static readonly string[] AvifCodecs={"Libaomav1","Libsvtav1"};
        private static readonly int[] GifColors={8,16,32,64,128,256}, MkvSlices={4,6,9,12,16,24,30};
        private static object SelectedExtension(Window w,string format)
        {
            var actual=EnumName(w,FormatField(w));
            Demand(format==actual&&actual!="MP4","control_disabled","Select requested non-MP4 video format");
            int index=Array.IndexOf(Formats,actual);
            var list=Field(w.type,"_extensions",null,I).GetValue(w.instance) as System.Collections.IList;
            var e=list[index];
            Demand(e!=null&&e.GetType().Assembly==w.type.Assembly&&
                e.GetType().FullName=="VideoExport.VideoExtensions."+actual+"Extension",
                "unsupported_layout","Unexpected video extension implementation");
            return e;
        }
        private static FieldInfo ExtensionEnum(object e,string field,string suffix,string[] options)
        {
            return SourceEnum(e,field,e.GetType().FullName+"+"+suffix,options);
        }
        private static string ExtensionEnumName(object e,string field,string suffix,string[] options)
        {
            return SourceEnumValue(e,ExtensionEnum(e,field,suffix,options));
        }
        private static int ExtensionInt(object e,string field)
        {
            return (int)Field(e.GetType(),field,typeof(int),I).GetValue(e);
        }
        private static int[] CheckedPresets(object e,string field,int[] expected)
        {
            var a=(int[])Field(e.GetType(),field,typeof(int[]),I).GetValue(e);
            Demand(a!=null&&a.Length==expected.Length,"unsupported_layout","Unexpected preset count");
            for(int i=0;i<a.Length;i++)Demand(a[i]==expected[i],"unsupported_layout","Unexpected preset value");
            return (int[])a.Clone();
        }
        private static string PaletteArguments(object e)
        {
            var types=new[]{typeof(string),typeof(string),typeof(string),typeof(string),typeof(byte),typeof(int),
                typeof(bool),typeof(bool),typeof(int),typeof(int),typeof(int),typeof(int),typeof(string)};
            var m=e.GetType().GetMethod("GetArgumentsPaletteGen",I,null,types,null);
            Demand(m!=null&&m.IsPublic&&m.ReturnType==typeof(string),"unsupported_layout","Unexpected GIF palette argument method");
            return (string)m.Invoke(e,new object[]{"kkss-probe-input","","","png",(byte)8,30,false,false,640,360,640,360,"kkss-probe-output"});
        }
        private static Dictionary<string,object> FormatSettingsState(Window w,string format)
        {
            var e=SelectedExtension(w,format);var t=e.GetType();
            var state=new Dictionary<string,object>();
            state["format"]=format;
            state["open"]=w.Open;
            state["expanded"]=Read<bool>(w,"_showVideoSection");
            state["autoGenerate"]=Read<bool>(w,"_autoGenerateVideo");
            state["diagnosticOnly"]=true;
            state["rotation"]=SourceEnumValue(null,RotationField(e));
            if(format=="WEBM")
            {
                state["codec"]=ExtensionEnumName(e,"_codec","Codec",WebmCodecs);
                state["codecs"]=WebmCodecs;
                state["deadline"]=ExtensionEnumName(e,"_deadline","Deadline",WebmDeadlines);
                state["deadlines"]=WebmDeadlines;
                state["quality"]=ExtensionInt(e,"_quality");
                state["qualityMin"]=(string)state["codec"]=="VP8"?4:0;
                state["qualityMax"]=63;
                state["bitrate"]=(string)Field(t,"_maxBitrate",typeof(string),I).GetValue(e);
                state["bitrateDisplay"]=(string)Field(t,"_maxBitrateDisplay",typeof(string),I).GetValue(e);
            }
            else if(format=="GIF")
            {
                state["tool"]=ExtensionEnumName(e,"_gifTool","GifTool",GifTools);
                state["tools"]=GifTools;
                state["dithering"]=ExtensionEnumName(e,"_ffmpegDithering","Dithering",GifDithers);
                state["ditheringOptions"]=GifDithers;
                state["colors"]=ExtensionInt(e,"_maxColors");
                state["colorPresets"]=CheckedPresets(e,"_presetMaxColors",GifColors);
                state["quality"]=ExtensionInt(e,"_gifskiQuality");
                state["motionQuality"]=ExtensionInt(e,"_gifskiMotionQuality");
                state["lossyQuality"]=ExtensionInt(e,"_gifskiLossyQuality");
                state["paletteArguments"]=PaletteArguments(e);
            }
            else if(format=="MOV")
            {
                state["codec"]=ExtensionEnumName(e,"_codec","Codec",new[]{"ProRes"});
                state["profile"]=ExtensionEnumName(e,"_codecProfile","CodecProfile",MovProfiles);
                state["profiles"]=MovProfiles;
            }
            else if(format=="WEBP")
            {
                state["codec"]=ExtensionEnumName(e,"_codec","Codec",new[]{"LibWebP"});
                state["quality"]=ExtensionInt(e,"_quality");
                state["qualityMin"]=0;state["qualityMax"]=100;
            }
            else if(format=="AVIF")
            {
                state["codec"]=ExtensionEnumName(e,"_codec","Codec",AvifCodecs);
                state["codecs"]=AvifCodecs;
                state["quality"]=ExtensionInt(e,"_quality");
                state["qualityMin"]=0;state["qualityMax"]=63;
            }
            else if(format=="MKV")
            {
                state["codec"]=ExtensionEnumName(e,"_codec","Codec",new[]{"FFV1"});
                state["gopSize"]=ExtensionInt(e,"_gopSize");
                state["slices"]=ExtensionInt(e,"_slices");
                state["slicePresets"]=CheckedPresets(e,"_slicesPresets",MkvSlices);
            }
            // The installed reviewed builders only compile strings. No process or output is invoked.
            var args=new object[]{"kkss-probe-input","","","png",(byte)8,30,false,false,640,360,
                "kkss-probe-output",null,null,null,null,null};
            Mp4ArgumentsMethod(e).Invoke(e,args);
            Demand(args[14] is string&&args[12] is string,"unexpected_readback","Native argument builder returned no codec/filter");
            state["codecArguments"]=(string)args[14];
            state["filterArguments"]=(string)args[12];
            return state;
        }
        private static int BoundedInteger(UiCommand cmd,int min,int max)
        {
            Demand(cmd.number.HasValue&&!double.IsNaN(cmd.number.Value)&&!double.IsInfinity(cmd.number.Value)&&
                cmd.number.Value>=min&&cmd.number.Value<=max&&Math.Floor(cmd.number.Value)==cmd.number.Value,
                "invalid_value","Expected integral value within native bounds");
            return (int)cmd.number.Value;
        }
        private static void SetExtensionInt(object e,string field,int value)
        {
            WriteSource(e,Field(e.GetType(),field,typeof(int),I),value);
        }
        private static void SetExtensionEnum(object e,string field,string suffix,string[] options,string value)
        {
            WriteSourceEnum(e,ExtensionEnum(e,field,suffix,options),value);
        }
        private static object FormatSettings(Window w,UiCommand cmd)
        {
            if(cmd.action=="formatSettingsState")return FormatSettingsState(w,cmd.category);
            RequireWindow(w);
            Demand(Read<bool>(w,"_showVideoSection")&&Read<bool>(w,"_autoGenerateVideo"),
                "control_disabled","Expand Video Settings and enable Create Video");
            var state=FormatSettingsState(w,cmd.category);
            var e=SelectedExtension(w,cmd.category);
            var format=cmd.category;var name=cmd.name;var t=e.GetType();
            if(name=="rotation")WriteSourceEnum(null,RotationField(e),cmd.option);
            else if(format=="WEBM"&&name=="codec")SetExtensionEnum(e,"_codec","Codec",WebmCodecs,cmd.option);
            else if(format=="WEBM"&&name=="deadline")SetExtensionEnum(e,"_deadline","Deadline",WebmDeadlines,cmd.option);
            else if(format=="WEBM"&&name=="quality")SetExtensionInt(e,"_quality",BoundedInteger(cmd,(int)state["qualityMin"],63));
            else if(format=="WEBM"&&name=="bitrate")
            {
                Demand((string)state["codec"]=="VP8","control_disabled","Select VP8 to edit maximum bitrate");
                var m=t.GetMethod("ValidateBitrate",I,null,new[]{typeof(string)},null);
                Demand(m!=null&&m.ReturnType==typeof(bool),"unsupported_layout","Unexpected bitrate validation method");
                Demand(cmd.option!=null&&cmd.option.Length<=10&&(bool)m.Invoke(e,new object[]{cmd.option}),
                    "invalid_value","Expected native bitrate format (e.g. 10M)");
                // Both fields are assigned by native preset buttons, or the accepted text input.
                var stored=Field(t,"_maxBitrate",typeof(string),I);
                var display=Field(t,"_maxBitrateDisplay",typeof(string),I);
                WriteSource(e,stored,cmd.option);WriteSource(e,display,cmd.option);
            }
            else if(format=="GIF"&&name=="tool")SetExtensionEnum(e,"_gifTool","GifTool",GifTools,cmd.option);
            else if(format=="GIF"&&(name=="colors"||name=="dithering"))
            {
                Demand((string)state["tool"]=="FFmpeg","control_disabled","Select FFmpeg GIF tool");
                if(name=="dithering")SetExtensionEnum(e,"_ffmpegDithering","Dithering",GifDithers,cmd.option);
                else
                {
                    int n=BoundedInteger(cmd,8,256);
                    Demand(Array.IndexOf(GifColors,n)>=0,"invalid_value","Expected native palette color preset");
                    SetExtensionInt(e,"_maxColors",n);
                }
            }
            else if(format=="GIF"&&(name=="quality"||name=="motionQuality"||name=="lossyQuality"))
            {
                Demand((string)state["tool"]=="Gifski","control_disabled","Select Gifski GIF tool");
                SetExtensionInt(e,name=="quality"?"_gifskiQuality":name=="motionQuality"?"_gifskiMotionQuality":"_gifskiLossyQuality",
                    BoundedInteger(cmd,1,100));
            }
            else if(format=="MOV"&&name=="profile")SetExtensionEnum(e,"_codecProfile","CodecProfile",MovProfiles,cmd.option);
            else if(format=="WEBP"&&name=="quality")SetExtensionInt(e,"_quality",BoundedInteger(cmd,0,100));
            else if(format=="AVIF"&&name=="codec")SetExtensionEnum(e,"_codec","Codec",AvifCodecs,cmd.option);
            else if(format=="AVIF"&&name=="quality")SetExtensionInt(e,"_quality",BoundedInteger(cmd,0,63));
            else if(format=="MKV"&&name=="gopSize")SetExtensionInt(e,"_gopSize",BoundedInteger(cmd,1,300));
            else if(format=="MKV"&&name=="slices")
            {
                int n=BoundedInteger(cmd,4,30);
                Demand(Array.IndexOf(MkvSlices,n)>=0,"invalid_value","Expected native slice preset");
                SetExtensionInt(e,"_slices",n);
            }
            else throw new UiCommandException("unknown_action","Unsupported setting for selected format");
            return FormatSettingsState(w,format);
        }
#endif
    }
}
