using System;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class BetterSceneLoaderUiAdapter
    {
#if KK
        private static T GridField<T>(Window w,string name) where T:class
        {
            var v=(T)GetField(w.GridBase,w.Grid,name,typeof(T),I);
            Demand(v!=null,"plugin_not_ready","Missing native grid "+name);
            return v;
        }
        private static ConfigEntry<T> Setting<T>(Window w,string name)
        {
            var p=w.PluginType.GetProperty(name,S);
            Demand(p!=null&&p.PropertyType==typeof(ConfigEntry<T>)&&p.GetGetMethod()!=null,
                "unsupported_layout","Unexpected native setting "+name);
            var entry=(ConfigEntry<T>)p.GetValue(null,null);
            Demand(entry!=null,"plugin_not_ready","Missing native setting "+name);
            return entry;
        }
        private static ConfigEntryBase SortSetting(Window w)
        {
            var type=w.PluginType.Assembly.GetType("BetterSceneLoader.SortBy",false);
            Demand(type!=null&&type.IsEnum&&string.Join("|",Enum.GetNames(type))==
                "DateDescending|DateAscending|SizeDescending|SizeAscending","unsupported_layout","Unexpected native sort enum");
            var p=w.PluginType.GetProperty("SceneSorting",S);
            Demand(p!=null&&p.PropertyType==typeof(ConfigEntry<>).MakeGenericType(type)&&p.GetGetMethod()!=null,
                "unsupported_layout","Unexpected native default sort");
            var entry=p.GetValue(null,null) as ConfigEntryBase;
            Demand(entry!=null,"plugin_not_ready","Default sort unavailable");
            return entry;
        }
        private static Toggle AutoCloseToggle(Window w)
        {
            var t=w.Panel.transform.Find("Draggable/AutoCloseToggle");
            var toggle=t==null?null:t.GetComponent<Toggle>();
            Demand(toggle!=null,"unsupported_layout","Native Auto Close toggle missing");
            return toggle;
        }
        private static object ConfigState(Window w)
        {
            var rt=w.Panel.rectTransform;
            var scroll=GridField<ScrollRect>(w,"imagelist");
            return new{
                open=w.Open,columnAmount=Setting<int>(w,"ColumnAmount").Value,
                scrollSensitivity=Setting<float>(w,"ScrollSensitivity").Value,
                actualScrollSensitivity=scroll.scrollSensitivity,
                defaultSort=SortSetting(w).BoxedValue.ToString(),
                confirmDelete=Setting<bool>(w,"ConfirmDelete").Value,
                autoClose=Setting<bool>(w,"AutoClose").Value,autoCloseToggle=AutoCloseToggle(w).isOn,
                left=Setting<float>(w,"AnchorLeft").Value,bottom=Setting<float>(w,"AnchorBottom").Value,
                right=Setting<float>(w,"AnchorRight").Value,top=Setting<float>(w,"AnchorTop").Value,
                margin=Setting<float>(w,"UIMargin").Value,
                anchorMin=new[]{rt.anchorMin.x,rt.anchorMin.y},anchorMax=new[]{rt.anchorMax.x,rt.anchorMax.y},
                offsetMin=new[]{rt.offsetMin.x,rt.offsetMin.y},offsetMax=new[]{rt.offsetMax.x,rt.offsetMax.y},
                width=rt.rect.width,height=rt.rect.height};
        }
        private static void RequireOpen(Window w)
        {
            Demand(w.Open&&w.Toolbar&&w.Canvas.gameObject.activeInHierarchy,"window_closed","Open the native scene loader window");
        }
        private static double Number(UiCommand cmd,double min,double max)
        {
            Demand(cmd.number.HasValue&&!double.IsNaN(cmd.number.Value)&&!double.IsInfinity(cmd.number.Value)&&
                cmd.number.Value>=min&&cmd.number.Value<=max,"invalid_value","Number outside native range");
            return cmd.number.Value;
        }
        private static void SetFloat(Window w,UiCommand cmd,string property,double min,double max)
        {
            var val=(float)Number(cmd,min,max);
            var entry=Setting<float>(w,property);
            entry.Value=val;
            Demand(Math.Abs(entry.Value-val)<.001f,"unexpected_readback","Native config did not update");
        }
        private static object Config(Window w,UiCommand cmd)
        {
            if(cmd.action=="configState")return ConfigState(w);
            RequireOpen(w);
            if(cmd.action=="setAutoClose")
            {
                Demand(cmd.value.HasValue,"invalid_value","Expected boolean");
                var toggle=AutoCloseToggle(w);
                var entry=Setting<bool>(w,"AutoClose");
                Demand(toggle.gameObject.activeInHierarchy&&toggle.IsInteractable(),"control_disabled","Native toggle unavailable");
                Demand(toggle.isOn!=cmd.value.Value||entry.Value==cmd.value.Value,"unexpected_readback","Native toggle and configuration disagree");
                toggle.isOn=cmd.value.Value;
                Demand(toggle.isOn==cmd.value.Value&&entry.Value==cmd.value.Value,"unexpected_readback","Native Auto Close callback did not update");
            }
            else
            {
                switch(cmd.name)
                {
                    case "columnAmount":
                        var n=Number(cmd,1,12);
                        Demand(Math.Floor(n)==n,"invalid_value","Expected integer column amount");
                        var col=Setting<int>(w,"ColumnAmount");col.Value=(int)n;
                        Demand(col.Value==(int)n,"unexpected_readback","Native column configuration mismatch");break;
                    case "scrollSensitivity":SetFloat(w,cmd,"ScrollSensitivity",1,10);break;
                    case "margin":SetFloat(w,cmd,"UIMargin",0,200);break;
                    case "left":
                        Demand(Number(cmd,0,1)<Setting<float>(w,"AnchorRight").Value,"invalid_value","Left must precede right");
                        SetFloat(w,cmd,"AnchorLeft",0,1);break;
                    case "right":
                        Demand(Number(cmd,0,1)>Setting<float>(w,"AnchorLeft").Value,"invalid_value","Right must follow left");
                        SetFloat(w,cmd,"AnchorRight",0,1);break;
                    case "bottom":
                        Demand(Number(cmd,0,1)<Setting<float>(w,"AnchorTop").Value,"invalid_value","Bottom must precede top");
                        SetFloat(w,cmd,"AnchorBottom",0,1);break;
                    case "top":
                        Demand(Number(cmd,0,1)>Setting<float>(w,"AnchorBottom").Value,"invalid_value","Top must follow bottom");
                        SetFloat(w,cmd,"AnchorTop",0,1);break;
                    case "defaultSort":
                        var sort=SortSetting(w);var type=sort.BoxedValue.GetType();
                        Demand(Array.IndexOf(Enum.GetNames(type),cmd.option)>=0,"invalid_value","Unknown native sort");
                        sort.BoxedValue=Enum.Parse(type,cmd.option);
                        Demand(sort.BoxedValue.ToString()==cmd.option,"unexpected_readback","Native default sort mismatch");break;
                    case "confirmDelete":
                        Demand(cmd.value.HasValue,"invalid_value","Expected boolean");
                        var confirm=Setting<bool>(w,"ConfirmDelete");confirm.Value=cmd.value.Value;
                        Demand(confirm.Value==cmd.value.Value,"unexpected_readback","Native confirmation setting mismatch");break;
                    default:throw new UiCommandException("invalid_value","Unknown scene loader setting");
                }
            }
            return ConfigState(w);
        }
#endif
    }
}
