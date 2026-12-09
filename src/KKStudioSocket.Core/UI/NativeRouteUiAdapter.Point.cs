using System;
using System.Linq;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeRouteUiAdapter
    {
#if KK
        private static global::Studio.OCIRoutePoint Point(UiCommand cmd)
        {
            global::Studio.ObjectCtrlInfo o;
            if(!cmd.parentId.HasValue||!Studio().dicObjectCtrl.TryGetValue(cmd.parentId.Value,out o)||!(o is global::Studio.OCIRoute))
                throw new UiCommandException("selection_mismatch","Use exact parent route ID");
            var r=(global::Studio.OCIRoute)o;
            var matches=r.listPoint.Where(x=>cmd.objectId.HasValue&&x.objectInfo.dicKey==cmd.objectId.Value).ToArray();
            if(matches.Length!=1)throw new UiCommandException("selection_mismatch","Use exact point ID within parent route");
            var p=matches[0];
            if(p.route!=r||p.treeNodeObject==null||!Studio().dicInfo.TryGetValue(p.treeNodeObject,out o)||!object.ReferenceEquals(o,p))
                throw new UiCommandException("selection_mismatch","Native point tree registration mismatch");
            return p;
        }
        private static object SelectPoint(UiCommand cmd)
        {
            var p=Point(cmd);
            Demand(Resources.FindObjectsOfTypeAll<global::Studio.RouteControl>().Count(x=>x!=null&&x.gameObject.activeInHierarchy&&x.visible)==1);
            if(p.guideObject==null||p.treeNodeObject.imageSelect==null||Studio().treeNodeCtrl.selectNodes.Any(x=>x==null||x.imageSelect==null))
                throw new UiCommandException("selection_not_ready","Native route point selection not ready");
            Studio().treeNodeCtrl.SelectSingle(p.treeNodeObject,false);
            if(!Sole(p))throw new UiCommandException("unexpected_readback","Native route point selection mismatch");
            return PointState(p);
        }
        private static global::Studio.MPRoutePointCtrl PointMenu(global::Studio.OCIRoutePoint p)
        {
            var a=Resources.FindObjectsOfTypeAll<global::Studio.MPRoutePointCtrl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy&&object.ReferenceEquals(Field(x,"m_OCIRoutePoint"),p)).ToArray();
            if(a.Length!=1||!Sole(p))throw new UiCommandException("selection_mismatch","Select exactly this point in Manipulate");
            return a[0];
        }
        private static Slider SpeedSlider(global::Studio.MPRoutePointCtrl m){return (Slider)Field(Field(m,"inputSpeed"),"slider");}
        private static Selectable SpeedInput(global::Studio.MPRoutePointCtrl m){return TMP(Field(Field(m,"inputSpeed"),"input"));}
        private static System.Collections.IList EaseList(global::Studio.MPRoutePointCtrl m){return (System.Collections.IList)Field(m,"listEase");}
        private static int Ease(global::Studio.MPRoutePointCtrl m,int row){return Convert.ToInt32(Prop(EaseList(m)[row],"ease"));}
        private static object PointState(global::Studio.OCIRoutePoint p)
        {
            var m=PointMenu(p);var b=SpeedSlider(m);var i=SpeedInput(m);
            var d=(Dropdown)Field(m,"dropdownEase");var l=(Toggle)Field(m,"toggleLink");
            var ease=EaseList(m);if(ease.Count!=d.options.Count)throw new UiCommandException("unsupported_layout","Native ease mapping mismatch");
            var line=Field(p.route,"line");var points=line==null?null:Prop(line,"points3") as System.Collections.IList;
            var aid=Field(p,"pointAidInfo");
            return new{objectId=p.objectInfo.dicKey,parentId=p.route.objectInfo.dicKey,index=p.route.listPoint.IndexOf(p),speed=p.speed,speedSlider=b.value,speedText=TextOf(i),min=b.minValue,max=b.maxValue,
                wholeNumbers=b.wholeNumbers,sliderEnabled=Enabled(b),inputEnabled=Enabled(i),ease=(int)p.easeType,easeRow=d.value,easeEnabled=Enabled(d),
                easeChoices=d.options.Select((x,row)=>new{row,name=x.text,value=Ease(m,row)}).ToArray(),connection=(int)p.connection,
                connectionChoices=ChoiceRows(Toggles(m,"toggleConnection",2)),link=p.link,linkToggle=l.isOn,linkEnabled=Enabled(l),effectiveLink=p.isLink,
                aidActive=aid==null?(bool?)null:(bool)Prop(aid,"active"),linePoints=points==null?0:points.Count,playing=p.route.isPlay};
        }
        private static object EditPoint(global::Studio.OCIRoutePoint p,UiCommand cmd)
        {
            var m=PointMenu(p);Demand(!p.route.isPlay);
            if(cmd.action=="setPointSpeedSlider"||cmd.action=="setPointSpeedInput")
            {
                var b=SpeedSlider(m);var i=SpeedInput(m);
                if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||cmd.number.Value<b.minValue||cmd.number.Value>b.maxValue||
                    (b.wholeNumbers&&cmd.number.Value!=Math.Floor(cmd.number.Value)))throw new UiCommandException("invalid_value","Use finite native speed bounds");
                float v=(float)cmd.number.Value;
                if(cmd.action=="setPointSpeedSlider"){Demand(Enabled(b));b.value=v;}
                else{Demand(Enabled(i));Submit(i,v.ToString("R",CultureInfo.CurrentCulture));}
                if(!Near(p.speed,v)||!Near(p.routePointInfo.speed,v)||!Near(b.value,v))throw new UiCommandException("unexpected_readback","Native point speed mismatch");
            }
            else if(cmd.action=="setPointEase")
            {
                var d=(Dropdown)Field(m,"dropdownEase");var a=EaseList(m);
                if(cmd.row!=d.value)throw new UiCommandException("selection_mismatch","Use current ease row");
                if(!cmd.number.HasValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||cmd.number.Value<0||cmd.number.Value>=a.Count||a.Count!=d.options.Count)
                    throw new UiCommandException("invalid_value","Use discovered ease row");
                Demand(Enabled(d));int target=(int)cmd.number.Value;d.value=target;
                if(d.value!=target||(int)p.easeType!=Ease(m,target))throw new UiCommandException("unexpected_readback","Native ease mapping mismatch");
            }
            else if(cmd.action=="setPointConnection")
            {
                Choose(cmd,Toggles(m,"toggleConnection",2),(int)p.connection);
                if((int)p.connection!=(int)cmd.number.Value)throw new UiCommandException("unexpected_readback","Native point connection mismatch");
            }
            else
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit link boolean required");
                var t=(Toggle)Field(m,"toggleLink");Demand(Enabled(t));t.isOn=cmd.value.Value;
                if(t.isOn!=cmd.value.Value||p.link!=cmd.value.Value)throw new UiCommandException("unexpected_readback","Native point link mismatch");
            }
            return PointState(p);
        }
#endif
    }
}
