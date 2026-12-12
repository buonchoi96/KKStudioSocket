using System;
using System.Reflection;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class VideoExportUiAdapter
    {
#if KK
        private static readonly string[] Mp4Codecs={"H264","H265","AV1"};
        private static readonly string[] Mp4Presets={"Slower","Medium","Faster"};
        private static readonly string[] Mp4Vendors={"NVIDIA","AMD","INTEL"};
        private static readonly string[] FfmpegRotations={"None","CW90","CW180","CW270"};

        private static object Mp4Extension(Window w)
        {
            Demand(EnumName(w,FormatField(w))=="MP4","control_disabled","Select MP4 video format");
            var list=Field(w.type,"_extensions",null,I).GetValue(w.instance) as System.Collections.IList;
            var e=list[0];
            Demand(e!=null&&e.GetType().FullName=="VideoExport.VideoExtensions.MP4Extension"&&
                e.GetType().Assembly==w.type.Assembly,"unsupported_layout","Unreviewed MP4 implementation");
            return e;
        }
        private static FieldInfo Mp4Enum(object e,string name,string suffix,string[] values)
        {
            return SourceEnum(e,name,"VideoExport.VideoExtensions.MP4Extension+"+suffix,values);
        }
        private static FieldInfo RotationField(object e)
        {
            var t=e.GetType().BaseType;
            Demand(t!=null&&t.FullName=="VideoExport.VideoExtensions.AFFMPEGBasedExtension",
                "unsupported_layout","Unexpected FFmpeg base type");
            var f=Field(t,"_rotation",null,S);
            Demand(f.FieldType.IsEnum&&f.FieldType.FullName==t.FullName+"+Rotation"&&
                Enum.GetUnderlyingType(f.FieldType)==typeof(int)&&string.Join("|",Enum.GetNames(f.FieldType))==string.Join("|",FfmpegRotations),
                "unsupported_layout","Unexpected native rotation enum");
            for(int i=0;i<FfmpegRotations.Length;i++)
                Demand(Convert.ToInt32(Enum.Parse(f.FieldType,FfmpegRotations[i]))==i,"unsupported_layout","Unexpected rotation ordinal");
            return f;
        }
        private static MethodInfo Mp4ArgumentsMethod(object e)
        {
            var byref=typeof(string).MakeByRefType();
            var args=new[]{typeof(string),typeof(string),typeof(string),typeof(string),typeof(byte),typeof(int),
                typeof(bool),typeof(bool),typeof(int),typeof(int),typeof(string),byref,byref,byref,byref,byref};
            var m=e.GetType().GetMethod("GetArguments",I,null,args,null);
            Demand(m!=null&&m.IsPublic&&m.ReturnType==typeof(void),"unsupported_layout","Unexpected native MP4 argument method");
            var p=m.GetParameters();
            for(int i=11;i<16;i++)Demand(p[i].IsOut,"unsupported_layout","Expected output-only argument fields");
            return m;
        }
        private static object Mp4State(Window w)
        {
            var e=Mp4Extension(w);var t=e.GetType();
            var codec=SourceEnumValue(e,Mp4Enum(e,"_codec","Codec",Mp4Codecs));
            var preset=SourceEnumValue(e,Mp4Enum(e,"_preset","Preset",Mp4Presets));
            var vendor=SourceEnumValue(e,Mp4Enum(e,"_hwAccelSelect","Vendor",Mp4Vendors));
            int quality=(int)Field(t,"_quality",typeof(int),I).GetValue(e);
            bool hardware=(bool)Field(t,"_hwAccel",typeof(bool),I).GetValue(e);
            bool folded=(bool)Field(t,"_isHwAccelSelectorFolded",typeof(bool),I).GetValue(e);
            string rotation=SourceEnumValue(null,RotationField(e));
            Demand(quality>=0&&quality<=51,"unexpected_readback","Invalid native MP4 quality");

            // Source and installed IL establish this method as a string-only argument builder.
            // Use fixed inert inputs, return only codec/filter strings; never launch FFmpeg.
            var args=new object[]{"kkss-probe-input","","","png",(byte)8,30,false,false,640,360,
                "kkss-probe-output",null,null,null,null,null};
            Mp4ArgumentsMethod(e).Invoke(e,args);
            Demand(args[14] is string&&args[12] is string,"unexpected_readback","Native argument builder returned no codec/filter");
            return new{open=w.Open,expanded=Read<bool>(w,"_showVideoSection"),autoGenerate=Read<bool>(w,"_autoGenerateVideo"),
                codec,preset,vendor,quality,hardware,folded,rotation,codecs=Mp4Codecs,presets=Mp4Presets,
                vendors=Mp4Vendors,rotations=FfmpegRotations,codecArguments=(string)args[14],filterArguments=(string)args[12],
                diagnosticOnly=true};
        }
        private static object Mp4(Window w,UiCommand cmd)
        {
            if(cmd.action=="mp4State")return Mp4State(w);
            RequireWindow(w);
            Demand(Read<bool>(w,"_showVideoSection")&&Read<bool>(w,"_autoGenerateVideo"),
                "control_disabled","Expand Video Settings and enable Create Video");
            Mp4State(w);
            var e=Mp4Extension(w);var t=e.GetType();
            if(cmd.action=="setMp4Codec")WriteSourceEnum(e,Mp4Enum(e,"_codec","Codec",Mp4Codecs),cmd.option);
            else if(cmd.action=="setMp4Preset")WriteSourceEnum(e,Mp4Enum(e,"_preset","Preset",Mp4Presets),cmd.option);
            else if(cmd.action=="setMp4Quality")
            {
                Demand(cmd.number.HasValue&&!double.IsNaN(cmd.number.Value)&&!double.IsInfinity(cmd.number.Value)&&
                    cmd.number.Value>=0&&cmd.number.Value<=51&&Math.Floor(cmd.number.Value)==cmd.number.Value,
                    "invalid_value","MP4 quality must be an integer 0..51");
                WriteSource(e,Field(t,"_quality",typeof(int),I),(int)cmd.number.Value);
            }
            else if(cmd.action=="setMp4Hardware")
            {
                Demand((bool)Field(t,"_isHwAccelSelectorFolded",typeof(bool),I).GetValue(e),
                    "control_disabled","Fold vendor selector before editing hardware toggle");
                WriteSource(e,Field(t,"_hwAccel",typeof(bool),I),Bool(cmd));
            }
            else if(cmd.action=="setMp4VendorFolded")
                WriteSource(e,Field(t,"_isHwAccelSelectorFolded",typeof(bool),I),Bool(cmd));
            else if(cmd.action=="setMp4Vendor")
            {
                Demand(!(bool)Field(t,"_isHwAccelSelectorFolded",typeof(bool),I).GetValue(e)&&
                    (bool)Field(t,"_hwAccel",typeof(bool),I).GetValue(e),
                    "control_disabled","Expand vendor selector and enable hardware acceleration");
                WriteSourceEnum(e,Mp4Enum(e,"_hwAccelSelect","Vendor",Mp4Vendors),cmd.option);
            }
            else if(cmd.action=="setMp4Rotation")WriteSourceEnum(null,RotationField(e),cmd.option);
            return Mp4State(w);
        }
#endif
    }
}
