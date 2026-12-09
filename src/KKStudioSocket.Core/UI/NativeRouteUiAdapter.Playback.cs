using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeRouteUiAdapter
    {
#if KK
        private static global::Studio.RouteControl RouteList()
        {
            var a=Resources.FindObjectsOfTypeAll<global::Studio.RouteControl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy&&x.visible).ToArray();
            if(a.Length!=1)throw new UiCommandException("window_closed","Open native Route list in Manipulate");
            return a[0];
        }
        private sealed class RouteRow
        {
            public int index;
            public global::Studio.OCIRoute route;
            public object node;
        }
        private static RouteRow[] Rows(global::Studio.RouteControl c)
        {
            var list=Field(c,"listInfo") as System.Collections.Generic.List<global::Studio.ObjectInfo>;
            var nodes=Field(c,"dicNode") as System.Collections.IDictionary;
            if(list==null||nodes==null||list.Count!=nodes.Count)throw new UiCommandException("unsupported_layout","Native route list mismatch");
            return list.Select((info,i)=>{
                global::Studio.ObjectCtrlInfo o;
                if(!Studio().dicObjectCtrl.TryGetValue(info.dicKey,out o)||!(o is global::Studio.OCIRoute)||!object.ReferenceEquals(info,o.objectInfo)||!nodes.Contains(info))
                    throw new UiCommandException("selection_mismatch","Native route list stale");
                return new RouteRow{index=i,route=(global::Studio.OCIRoute)o,node=nodes[info]};
            }).ToArray();
        }
        private static object PlaybackRow(RouteRow row)
        {
            var r=row.route;var play=(Button)Field(row.node,"buttonPlay");var select=(Button)Field(row.node,"buttonSelect");
            var sprites=(Sprite[])Field(row.node,"spritePlay");var t=((Transform)Field(r,"childRoot"));
            var p=t.position;var q=t.rotation;
            return new{row=row.index,objectId=r.objectInfo.dicKey,name=Prop(row.node,"text"),modelName=r.routeInfo.name,
                points=r.listPoint.Count,playing=r.isPlay,ended=r.isEnd,index=(int)Field(r,"nowIndex"),
                position=new[]{p.x,p.y,p.z},rotation=new[]{q.x,q.y,q.z,q.w},
                sprite=Array.IndexOf(sprites,play.image.sprite),indicator=Rgba(play.image.color),
                playEnabled=Enabled(play),selectEnabled=Enabled(select),selected=Sole(r)};
        }
        private static object PlaybackList(UiCommand cmd)
        {
            var c=RouteList();var rows=Rows(c);
            return new{total=rows.Length,items=rows.Skip(cmd.offset).Take(cmd.limit).Select(PlaybackRow).ToArray(),
                playAllEnabled=Enabled((Button)Field(c,"buttonAll")),restartAllEnabled=Enabled((Button)Field(c,"buttonReAll")),stopAllEnabled=Enabled((Button)Field(c,"buttonStopAll"))};
        }
        private static RouteRow ExactRow(global::Studio.RouteControl c,UiCommand cmd)
        {
            var rows=Rows(c);
            var r=rows.FirstOrDefault(x=>x.index==cmd.row&&cmd.objectId.HasValue&&x.route.objectInfo.dicKey==cmd.objectId.Value);
            if(r==null)throw new UiCommandException("selection_mismatch","Use exact route list row and object ID");
            return r;
        }
        private static object ListAction(UiCommand cmd)
        {
            var c=RouteList();var r=ExactRow(c,cmd);var route=r.route;
            if(cmd.action=="selectRow")
            {
                Demand(Enabled((Button)Field(r.node,"buttonSelect")));
                ((Button)Field(r.node,"buttonSelect")).onClick.Invoke();
                if(!Sole(route))throw new UiCommandException("unexpected_readback","Native route list selection mismatch");
            }
            else
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit desired playback state required");
                var b=(Button)Field(r.node,"buttonPlay");Demand(Enabled(b));
                if(cmd.value.Value&&route.listPoint.Count<2)throw new UiCommandException("invalid_value","Route requires at least two points");
                if(route.isPlay!=cmd.value.Value)b.onClick.Invoke();
                if(route.isPlay!=cmd.value.Value)throw new UiCommandException("unexpected_readback","Native route playback state mismatch");
            }
            return PlaybackRow(r);
        }
        private static object AllAction(UiCommand cmd)
        {
            var c=RouteList();var rows=Rows(c);
            var ids=rows.Select(x=>x.route.objectInfo.dicKey).OrderBy(x=>x).ToArray();
            var live=Studio().dicObjectCtrl.Where(x=>x.Value is global::Studio.OCIRoute).Select(x=>x.Key).OrderBy(x=>x).ToArray();
            if(cmd.value!=true||cmd.objectIds==null||!ids.SequenceEqual(cmd.objectIds.OrderBy(x=>x))||!ids.SequenceEqual(live))
                throw new UiCommandException("selection_mismatch","Explicit confirmation and exact complete live route ID set required");
            if(rows.Length==0)throw new UiCommandException("invalid_value","No live routes");
            bool stop=cmd.action=="stopAll";
            if(!stop&&rows.Any(x=>x.route.listPoint.Count<2))throw new UiCommandException("invalid_value","All routes require at least two points");
            var field=stop?"buttonStopAll":cmd.action=="restartAll"?"buttonReAll":"buttonAll";
            var b=(Button)Field(c,field);Demand(Enabled(b));b.onClick.Invoke();
            if(rows.Any(x=>x.route.isPlay==stop))throw new UiCommandException("unexpected_readback","Native all-route playback mismatch");
            return PlaybackList(cmd);
        }
#endif
    }
}
