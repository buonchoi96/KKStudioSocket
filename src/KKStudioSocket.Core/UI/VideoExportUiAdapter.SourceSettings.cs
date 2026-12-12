using System;
using System.Reflection;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class VideoExportUiAdapter
    {
#if KK
        private static readonly string[] BuiltinModes={"Normal","Immediate"};
        private static readonly string[] BuiltinFormats={"BMP","PNG","JPG","EXR"};
        private static readonly string[] ScreencapModes={"Normal","ThreeHundredSixty"};

        private static object SelectedSource(Window w)
        {
            var list=SourceList(w);
            int index=Read<int>(w,"_selectedPlugin");
            Demand(index>=0&&index<list.Count,"unexpected_readback","Invalid selected capture source");
            var p=list[index];
            Demand(ReviewedSource(p,w),"unsupported_layout","Unreviewed capture source");
            return p;
        }
        private static FieldInfo SourceEnum(object p,string field,string name,string[] options)
        {
            var f=Field(p.GetType(),field,null,I);
            Demand(f.FieldType.FullName==name&&f.FieldType.IsEnum&&Enum.GetUnderlyingType(f.FieldType)==typeof(int)&&
                string.Join("|",Enum.GetNames(f.FieldType))==string.Join("|",options),
                "unsupported_layout","Unexpected capture source enum "+field);
            for(int i=0;i<options.Length;i++)
                Demand(Convert.ToInt32(Enum.Parse(f.FieldType,options[i]))==i,"unsupported_layout","Unexpected capture source enum ordinal");
            return f;
        }
        private static string SourceEnumValue(object p,FieldInfo f)
        {
            var name=Enum.GetName(f.FieldType,f.GetValue(p));
            Demand(name!=null,"unexpected_readback","Undefined capture source enum");
            return name;
        }
        private static void WriteSource(object p,FieldInfo f,object value)
        {
            f.SetValue(p,value);
            Demand(object.Equals(f.GetValue(p),value),"unexpected_readback","Capture source field did not retain value");
        }
        private static void WriteSourceEnum(object p,FieldInfo f,string option)
        {
            Demand(option!=null&&Array.IndexOf(Enum.GetNames(f.FieldType),option)>=0,
                "invalid_value","Expected exact named capture option");
            WriteSource(p,f,Enum.Parse(f.FieldType,option,false));
        }
        private static FieldInfo BuiltinMode(object p)
        {
            return SourceEnum(p,"_captureMode","VideoExport.ScreenshotPlugins.Builtin+CaptureMode",BuiltinModes);
        }
        private static FieldInfo BuiltinFormat(object p)
        {
            return SourceEnum(p,"_imageFormat","VideoExport.VideoExport+ImgFormat",BuiltinFormats);
        }
        private static FieldInfo ScreencapMode(object p)
        {
            return SourceEnum(p,"_captureType","VideoExport.ScreenshotPlugins.ScreencapPlugin+CaptureType",ScreencapModes);
        }
        private static object SourceSettingsState(Window w)
        {
            var p=SelectedSource(w);
            var t=p.GetType();
            bool builtin=t.FullName=="VideoExport.ScreenshotPlugins.Builtin";
            var size=SourceSize(w);
            var format=SourceProperty(p,w,"imageFormat",null);
            var ext=(string)SourceProperty(p,w,"extension",typeof(string));
            var bitDepth=(byte)SourceProperty(p,w,"bitDepth",typeof(byte));
            var alpha=(bool)SourceProperty(p,w,"transparency",typeof(bool));
            float? multiplier=builtin?(float?)Field(t,"_scaleFactor",typeof(float),I).GetValue(p):null;
            Demand(!multiplier.HasValue||(!float.IsNaN(multiplier.Value)&&!float.IsInfinity(multiplier.Value)),
                "unexpected_readback","Invalid source scale");
            return new{open=w.Open,expanded=Read<bool>(w,"_showCaptureSection"),source=t.FullName,
                selected=Read<int>(w,"_selectedPlugin"),width=size.x,height=size.y,
                format=format.ToString(),extension=ext,bitDepth,transparency=alpha,
                mode=SourceEnumValue(p,builtin?BuiltinMode(p):ScreencapMode(p)),
                modes=builtin?BuiltinModes:ScreencapModes,formats=builtin?BuiltinFormats:new string[0],
                multiplier,stereo=builtin?(bool?)null:(bool)Field(t,"_in3d",typeof(bool),I).GetValue(p),
                screenWidth=Screen.width,screenHeight=Screen.height};
        }
        private static object SourceSettings(Window w,UiCommand cmd)
        {
            if(cmd.action=="sourceSettingsState")return SourceSettingsState(w);
            RequireWindow(w);
            Demand(Read<bool>(w,"_showCaptureSection"),"control_disabled","Expand Capture Settings first");
            SourceSettingsState(w);
            var p=SelectedSource(w);
            var t=p.GetType();
            Demand(cmd.option!=null||cmd.action=="setBuiltinMultiplier"||cmd.action=="setScreencapStereo",
                "invalid_value","Expected explicit named option");
            bool builtin=t.FullName=="VideoExport.ScreenshotPlugins.Builtin";
            if(cmd.action=="setBuiltinMultiplier"||cmd.action=="setBuiltinMode"||cmd.action=="setBuiltinFormat")
            {
                Demand(builtin,"control_disabled","Select Built-in capture source");
                if(cmd.action=="setBuiltinMode")WriteSourceEnum(p,BuiltinMode(p),cmd.option);
                else if(cmd.action=="setBuiltinFormat")WriteSourceEnum(p,BuiltinFormat(p),cmd.option);
                else
                {
                    Demand(cmd.number.HasValue&&!double.IsNaN(cmd.number.Value)&&!double.IsInfinity(cmd.number.Value)&&
                        cmd.number.Value>=1&&cmd.number.Value<=8&&Math.Abs(Math.Round(cmd.number.Value,3)-cmd.number.Value)<.0000001,
                        "invalid_value","Multiplier must be 1..8 with at most three decimals");
                    WriteSource(p,Field(t,"_scaleFactor",typeof(float),I),(float)cmd.number.Value);
                }
            }
            else
            {
                Demand(!builtin,"control_disabled","Select Screenshot Manager capture source");
                if(cmd.action=="setScreencapMode")WriteSourceEnum(p,ScreencapMode(p),cmd.option);
                else WriteSource(p,Field(t,"_in3d",typeof(bool),I),Bool(cmd));
            }
            return SourceSettingsState(w);
        }
#endif
    }
}
