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
    // Native route creation and selected route controls.
    internal sealed partial class NativeRouteUiAdapter : IUiAdapter
    {
        public string Id {get{return "nativeRoute";}}
#if KK
        private static object Field(object o,string name)
        {
            if(o!=null)for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var f=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
                if(f!=null)return f.GetValue(o);
            }
            throw new UiCommandException("unsupported_layout","Missing native route field "+name);
        }
        private static global::Studio.Studio Studio(){return global::Studio.Studio.Instance;}
        private static bool Loaded(string name){return SceneManager.GetSceneByName(name).isLoaded;}
        private static bool ModalBusy(){return Loaded("StudioCheck")||Loaded("StudioExit")||Loaded("StudioNotification")||Loaded("StudioSceneLoad")||StudioSaveLoadApi.LoadInProgress||StudioSaveLoadApi.ImportInProgress;}
        private static bool Enabled(Selectable b){return b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable();}
        private static void Demand(bool ok){if(!ok)throw new UiCommandException("control_disabled","Native route control not available");}
        private static global::Studio.OCIRoute Route(UiCommand cmd)
        {
            global::Studio.ObjectCtrlInfo o;
            if(!cmd.objectId.HasValue||!Studio().dicObjectCtrl.TryGetValue(cmd.objectId.Value,out o)||!(o is global::Studio.OCIRoute))
                throw new UiCommandException("invalid_value","Use exact live route object ID");
            return (global::Studio.OCIRoute)o;
        }
        private static global::Studio.MPRouteCtrl SelectedMenu(global::Studio.OCIRoute r)
        {
            var a=Resources.FindObjectsOfTypeAll<global::Studio.MPRouteCtrl>().Where(x=>x!=null&&x.gameObject.activeInHierarchy&&object.ReferenceEquals(Field(x,"m_OCIRoute"),r)).ToArray();
            if(a.Length!=1)return null;
            return a[0];
        }
        private static object State(global::Studio.OCIRoute r)
        {
            var line=Field(r,"line");
            var prop=line==null?null:line.GetType().GetProperty("lineWidth");
            var width=prop==null?(float?)null:(float)prop.GetValue(line,null);
            var points=r.listPoint.Select(p=>new{objectId=p.objectInfo.dicKey,position=new[]{p.position.x,p.position.y,p.position.z}}).ToArray();
            var root=r.guideObject.transformTarget.position;
            var m=SelectedMenu(r);
            return new{objectId=r.objectInfo.dicKey,name=r.routeInfo.name,points=points.Length,modelPoints=r.routeInfo.route.Count,items=points.Take(50).ToArray(),
                width,expectedWidth=global::Studio.Studio.optionSystem.routeLineWidth,limit=global::Studio.Studio.optionSystem.routePointLimit,
                position=new[]{root.x,root.y,root.z},loop=r.routeInfo.loop,visibleLine=r.routeInfo.visibleLine,
                selected=Studio().treeNodeCtrl.selectNodes.Contains(r.treeNodeObject),manipulateOpen=m!=null,addPointEnabled=m!=null&&Enabled((Button)Field(m,"buttonAddPoint"))};
        }
        private static object Create(UiCommand cmd)
        {
            Demand(Resources.FindObjectsOfTypeAll<global::Studio.AddButtonCtrl>().Count(x=>x!=null&&x.gameObject.activeInHierarchy)==1);
            if(cmd.value!=true||cmd.objectIds==null)throw new UiCommandException("invalid_value","Explicit create and exact current scene object IDs required");
            var before=Studio().dicObjectCtrl.Keys.OrderBy(x=>x).ToArray();
            if(!before.SequenceEqual(cmd.objectIds.OrderBy(x=>x)))throw new UiCommandException("selection_mismatch","Scene object IDs changed");
            Studio().AddRoute();
            var added=Studio().dicObjectCtrl.Where(x=>!before.Contains(x.Key)&&x.Value is global::Studio.OCIRoute).Select(x=>(global::Studio.OCIRoute)x.Value).ToArray();
            if(added.Length!=1)throw new UiCommandException("unexpected_readback","Native route creation mismatch");
            return State(added[0]);
        }
        private static object AddPoint(global::Studio.OCIRoute r,UiCommand cmd)
        {
            var m=SelectedMenu(r);
            if(m==null||Studio().treeNodeCtrl.selectNodes.Length!=1||!Studio().treeNodeCtrl.selectNodes.Contains(r.treeNodeObject))
                throw new UiCommandException("selection_mismatch","Select exact route in native Manipulate panel");
            var before=r.listPoint.Count;
            if(cmd.value!=true||cmd.row!=before)throw new UiCommandException("selection_mismatch","Explicit add and exact current route point count required");
            var b=(Button)Field(m,"buttonAddPoint");Demand(Enabled(b));
            b.onClick.Invoke();
            // Native cap admits count 11 and refuses additions when current count > 10.
            int expected=before+(global::Studio.Studio.optionSystem.routePointLimit&&before>10?0:1);
            if(r.listPoint.Count!=expected||r.routeInfo.route.Count!=expected)throw new UiCommandException("unexpected_readback","Native route point count mismatch");
            return State(r);
        }
#endif
        public object Describe()
        {
#if KK
            return new{id=Id,available=global::Studio.Studio.Instance!=null,actions=new[]{"state","create","addPoint","editState","routePlayBinding","setName","setLoop","setVisibleLine","setOrient","paletteState","openColor","setColor","closeColor","pointState","selectPoint","playbackList","motionState","selectRow","setPlaying","playAll","restartAll","stopAll","setPointSpeedSlider","setPointSpeedInput","setPointEase","setPointConnection","setPointLink"}};
#else
            return new{id=Id,available=false,code="unsupported_game"};
#endif
        }
        public object Execute(UiCommand cmd)
        {
#if KK
            if(Studio()==null)throw new UiCommandException("plugin_not_ready","Studio not ready");
            if(cmd.action=="state")return State(Route(cmd));
            if(cmd.action=="editState")return EditState(Route(cmd));
            if(cmd.action=="routePlayBinding")return RoutePlayBinding(Route(cmd));
            if(cmd.action=="pointState")return PointState(Point(cmd));
            if(cmd.action=="playbackList")return PlaybackList(cmd);
            if(cmd.action=="motionState")return MotionState(Route(cmd));
            if(cmd.action=="paletteState")return PaletteState(Route(cmd));
            Demand(!ModalBusy());
            if(cmd.action=="openColor")return OpenColor(Route(cmd));
            if(cmd.action=="setColor"||cmd.action=="closeColor")return ChangeColor(Route(cmd),cmd);
            Demand(!Palette().visible);
            if(cmd.action=="setName"||cmd.action=="setLoop"||cmd.action=="setVisibleLine"||cmd.action=="setOrient")return Edit(Route(cmd),cmd);
            if(cmd.action=="setPointSpeedSlider"||cmd.action=="setPointSpeedInput"||cmd.action=="setPointEase"||cmd.action=="setPointConnection"||cmd.action=="setPointLink")return EditPoint(Point(cmd),cmd);
            if(cmd.action=="selectPoint")return SelectPoint(cmd);
            if(cmd.action=="selectRow"||cmd.action=="setPlaying")return ListAction(cmd);
            if(cmd.action=="playAll"||cmd.action=="restartAll"||cmd.action=="stopAll")return AllAction(cmd);
            if(cmd.action=="create")return Create(cmd);
            if(cmd.action=="addPoint")return AddPoint(Route(cmd),cmd);
            throw new UiCommandException("unknown_action","Unknown native route action");
#else
            throw new UiCommandException("unsupported_game","Native Route adapter is verified for KK only");
#endif
        }
    }
}
