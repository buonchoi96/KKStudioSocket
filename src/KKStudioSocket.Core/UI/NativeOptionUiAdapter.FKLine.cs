using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeOptionUiAdapter
    {
#if KK
        private const string FKLineObserverId="KKStudioSocket.NativeFKLineObserver";
        private sealed class LineObservation
        {
            public string token,error;
            public global::Studio.OCIChar target;
            public int id,frames,originalFrames,draws,segments,lastFrame=-1,firstFrame;
            public bool enabled,pending=true,inDraw,clean;
            public float start;
            public MethodInfo render,draw,line;
        }
        private static LineObservation lineObservation;
        private static bool LineTarget(LineObservation s)
        {
            var studio=global::Studio.Studio.Instance;var manager=global::Studio.GuideObjectManager.Instance;
            if(studio==null||manager==null||studio.treeNodeCtrl==null||s.target==null)return false;
            global::Studio.ObjectCtrlInfo actual;
            var tree=studio.treeNodeCtrl.selectObjectCtrl.ToArray();var guides=manager.selectObjects??new global::Studio.GuideObject[0];
            return studio.dicObjectCtrl.TryGetValue(s.id,out actual)&&object.ReferenceEquals(actual,s.target)&&tree.Length==1&&object.ReferenceEquals(tree[0],s.target)&&guides.Length==1&&guides[0]!=null&&guides[0].dicKey==s.id&&s.target.oiCharInfo.enableFK&&s.target.charInfo.visibleAll&&global::Studio.Studio.optionSystem.lineFK==s.enabled;
        }
        private static bool Observing(LineObservation s){return s!=null&&s.pending&&Time.frameCount>=s.firstFrame&&Time.realtimeSinceStartup-s.start<5f&&LineTarget(s);}
        private static void LineDrawPrefix(global::Studio.OCIChar __0)
        {
            var s=lineObservation;if(s==null)return;s.inDraw=Observing(s)&&object.ReferenceEquals(__0,s.target);if(s.inDraw)s.draws++;
        }
        private static void LineDrawPostfix(){var s=lineObservation;if(s!=null)s.inDraw=false;}
        private static void LineSegmentPostfix(){var s=lineObservation;if(s!=null&&s.inDraw&&s.pending)s.segments++;}
        private static void LineRenderPostfix(bool __runOriginal){var s=lineObservation;if(Observing(s)&&s.lastFrame!=Time.frameCount){s.lastFrame=Time.frameCount;s.frames++;if(__runOriginal)s.originalFrames++;}}
        private static bool HasPatches(MethodBase m)
        {
            var p=Harmony.GetPatchInfo(m);return p!=null&&(p.Prefixes.Count+p.Postfixes.Count+p.Transpilers.Count+p.Finalizers.Count)>0;
        }
        private static bool KnownLineRenderPatches(MethodBase m)
        {
            var p=Harmony.GetPatchInfo(m);if(p==null)return true;
            return p.Postfixes.Count==0&&p.Transpilers.Count==0&&p.Finalizers.Count==0&&(p.Prefixes.Count==0||(p.Prefixes.Count==1&&p.Prefixes[0].PatchMethod.DeclaringType.FullName=="HSUS.Features.HideFKLinesWithAxisHooks+HideFKLinesWithAxisPatches"&&p.Prefixes[0].PatchMethod.Name=="Prefix"));
        }
        private static HarmonyMethod ObserverMethod(string name){return new HarmonyMethod(typeof(NativeOptionUiAdapter).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static));}
        private static void FinishLineObservation(LineObservation s)
        {
            s.pending=false;s.inDraw=false;var h=new Harmony(FKLineObserverId);
            foreach(var m in new[]{s.render,s.draw,s.line})if(m!=null)h.Unpatch(m,HarmonyPatchType.All,FKLineObserverId);
            s.clean=KnownLineRenderPatches(s.render)&&!HasPatches(s.draw)&&!HasPatches(s.line);s.target=null;
        }
        private static IEnumerator ObserveLine(LineObservation s)
        {
            try
            {
                while(s.frames<3&&Time.realtimeSinceStartup-s.start<5f)
                {
                    if(!LineTarget(s)){s.error="target_changed";break;}yield return null;
                }
                if(s.frames<3&&s.error==null)s.error="render_timeout";
            }
            finally{FinishLineObservation(s);}
        }
        private static StudioScene AxisScene()
        {
            var studio=global::Studio.Studio.Instance;var scene=Field(Field(studio,"m_WorkspaceCtrl"),"studioScene") as StudioScene;
            if(scene==null||!scene.gameObject.activeInHierarchy)throw new UiCommandException("window_closed","Native StudioScene unavailable");return scene;
        }
        private static bool AxisBinding(Button b,StudioScene scene)
        {
            if(b==null)return false;var e=b.onClick;
            if(e.GetPersistentEventCount()!=1||e.GetPersistentTarget(0)!=scene||e.GetPersistentMethodName(0)!="OnClickAxis")return false;
            var calls=(IList)Field(Field(e,"m_PersistentCalls"),"m_Calls");var mode=Field(calls[0],"m_Mode").ToString();
            return (mode=="Void"||mode=="EventDefined")&&((IList)Field(Field(e,"m_Calls"),"m_RuntimeCalls")).Count==0;
        }
        private static Button AxisButton(StudioScene scene,Image image)
        {
            var buttons=Resources.FindObjectsOfTypeAll<Button>().Where(b=>b!=null&&b.gameObject.activeInHierarchy&&AxisBinding(b,scene)&&(b.transform==image.transform||image.transform.IsChildOf(b.transform))).ToArray();
            return buttons.Length==1?buttons[0]:null;
        }
        private static object FKLineContext()
        {
            var studio=global::Studio.Studio.Instance;var scene=AxisScene();var camera=Field(scene,"cameraInfo");var raycaster=Field(camera,"physicsRaycaster") as Behaviour;var image=Field(camera,"imageAxis") as Image;
            var sub=Field(camera,"cameraSub") as Camera;
            if(raycaster==null||image==null||sub==null)throw new UiCommandException("unsupported_layout","Native axis controls missing");
            var button=AxisButton(scene,image);bool axis=studio.workInfo.visibleAxis;var color=axis?Color.green:Color.white;bool consistent=axis==raycaster.enabled&&Near(image.color.r,color.r)&&Near(image.color.g,color.g)&&Near(image.color.b,color.b);
            return new{axis,raycaster=raycaster.enabled,line=global::Studio.Studio.optionSystem.lineFK,row=button==null?0:button.GetInstanceID(),bound=button!=null,enabled=Enabled(button),consistent,mask=sub.cullingMask};
        }
        private static object SetAxis(UiCommand cmd)
        {
            if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Explicit axis state required");
            if(lineObservation!=null&&lineObservation.pending)throw new UiCommandException("busy","Finish render observation first");
            var studio=global::Studio.Studio.Instance;var scene=AxisScene();var camera=Field(scene,"cameraInfo");var image=Field(camera,"imageAxis") as Image;var raycaster=Field(camera,"physicsRaycaster") as Behaviour;var sub=Field(camera,"cameraSub") as Camera;
            if(image==null||raycaster==null||sub==null)throw new UiCommandException("unsupported_layout","Native axis controls missing");
            var b=AxisButton(scene,image);bool old=studio.workInfo.visibleAxis;var color=old?Color.green:Color.white;
            if(b==null||cmd.row!=b.GetInstanceID()||cmd.number!=(old?1:0))throw new UiCommandException("selection_mismatch","Confirm exact native axis button and previous value");
            Demand(Enabled(b)&&raycaster.enabled==old&&Near(image.color.r,color.r)&&Near(image.color.g,color.g)&&Near(image.color.b,color.b));
            if(old!=cmd.value.Value)b.onClick.Invoke();bool value=cmd.value.Value;color=value?Color.green:Color.white;
            if(studio.workInfo.visibleAxis!=value||raycaster.enabled!=value||!Near(image.color.r,color.r)||!Near(image.color.g,color.g)||!Near(image.color.b,color.b)||sub.cullingMask!=ExpectedMask())throw new UiCommandException("unexpected_readback","Native axis model, raycaster, image or mask differs");
            return FKLineContext();
        }
        private static object StartLineObservation(UiCommand cmd)
        {
            if(lineObservation!=null&&lineObservation.pending)throw new UiCommandException("busy","Finish the previous FK render observation");
            if(!cmd.objectId.HasValue||!cmd.value.HasValue)throw new UiCommandException("invalid_value","Use exact character ID and observed line setting");
            global::Studio.ObjectCtrlInfo actual;var studio=global::Studio.Studio.Instance;
            if(!studio.dicObjectCtrl.TryGetValue(cmd.objectId.Value,out actual)||!(actual is global::Studio.OCIChar))throw new UiCommandException("invalid_value","Use exact live character ID");
            var s=new LineObservation{token=Guid.NewGuid().ToString("N"),id=cmd.objectId.Value,target=(global::Studio.OCIChar)actual,enabled=cmd.value.Value,start=Time.realtimeSinceStartup,firstFrame=Time.frameCount+4};
            if(!LineTarget(s))throw new UiCommandException("selection_mismatch","Require exact single visible FK character and current line setting");
            var t=typeof(global::Studio.BoneLineCtrl);const BindingFlags f=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            s.render=t.GetMethod("OnPostRender",f,null,Type.EmptyTypes,null);s.draw=t.GetMethod("Draw",f,null,new[]{typeof(global::Studio.OCIChar)},null);s.line=t.GetMethod("DrawLine",f,null,new[]{typeof(Vector3),typeof(Vector3),typeof(Color)},null);
            if(s.render==null||s.draw==null||s.line==null||!KnownLineRenderPatches(s.render)||HasPatches(s.draw)||HasPatches(s.line))throw new UiCommandException("unsupported_layout","Exact supported native BoneLineCtrl ABI required");
            var h=new Harmony(FKLineObserverId);lineObservation=s;
            try{h.Patch(s.render,postfix:ObserverMethod("LineRenderPostfix"));h.Patch(s.draw,prefix:ObserverMethod("LineDrawPrefix"),postfix:ObserverMethod("LineDrawPostfix"));h.Patch(s.line,postfix:ObserverMethod("LineSegmentPostfix"));studio.StartCoroutine(ObserveLine(s));}
            catch{FinishLineObservation(s);throw;}
            return new{token=s.token,pending=true};
        }
        private static object ReadLineObservation(UiCommand cmd)
        {
            var s=lineObservation;if(s==null||s.token!=cmd.itemKey||s.id!=cmd.objectId)throw new UiCommandException("selection_mismatch","Use exact observation ticket and character ID");
            return new{token=s.token,pending=s.pending,enabled=s.enabled,frames=s.frames,originalFrames=s.originalFrames,draws=s.draws,segments=s.segments,clean=s.clean,error=s.error,verified=!s.pending&&s.clean&&s.error==null&&s.frames>=3&&s.originalFrames==s.frames&&(s.enabled?s.draws>0&&s.segments>0:s.draws==0&&s.segments==0)};
        }
#endif
    }
}
