using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        private static object MapSunRuntimeState(int selectedType)
        {
            var sunInfo=Field(global::Studio.Map.Instance,"<sunLightInfo>k__BackingField");
            if(sunInfo==null)return null;
            var infos=((Array)Field(sunInfo,"_infos")).Cast<object>().ToArray();
            var selected=infos.SingleOrDefault(x=>Convert.ToInt32(Field(x,"type"),CultureInfo.InvariantCulture)==selectedType);
            var light=Field(sunInfo,"_targetLight") as Light;
            if(selected==null||light==null)return null;
            var visible=((IList)Field(selected,"visibleList")).Cast<GameObject>().Where(x=>x!=null).ToArray();
            var color=(Color)Field(selected,"color");
            return new{type=selectedType,light=new{enabled=light.enabled,color=new[]{light.color.r,light.color.g,light.color.b,light.color.a},
                    intensity=light.intensity,euler=MapVector(light.transform.eulerAngles)},
                expected=new{color=ColorVector(color),intensity=(float)Field(selected,"intensity"),
                    euler=MapVector((Vector3)Field(selected,"angle"))},
                visibleCount=visible.Length,visibleActive=visible.Count(x=>x.activeSelf)};
        }
        private static bool MapExactAction(Component owner,string fieldName,Component target,string methodName)
        {
            var action=Field(owner,fieldName) as Delegate;
            if(action==null)return false;
            var calls=action.GetInvocationList();
            return calls.Length==1&&ReferenceEquals(calls[0].Target,target)&&
                calls[0].Method.DeclaringType==target.GetType()&&calls[0].Method.Name==methodName&&
                calls[0].Method.GetParameters().Length==0;
        }
        private static object[] MapDragControls(MapPanelContext p)
        {
            var controls=(Array)Field(p.ctrl,"mapDragButton");
            if(controls==null||controls.Length!=5)
                throw new UiCommandException("unsupported_layout","Expected five native map drag controls");
            var kinds=new[]{"translateXZ","translateY","rotateX","rotateY","rotateZ"};
            var drag=new[]{"OnDragTransXZ","OnDragTransY","OnDragRotX","OnDragRotY","OnDragRotZ"};
            var begin=new[]{"OnBeginDragTrans","OnBeginDragTrans","OnBeginDragRot","OnBeginDragRot","OnBeginDragRot"};
            var end=new[]{"OnEndDragTrans","OnEndDragTrans","OnEndDragRot","OnEndDragRot","OnEndDragRot"};
            return Enumerable.Range(0,controls.Length).Select(i=>{
                var control=controls.GetValue(i) as Component;
                var button=control==null?null:Field(control,"button") as Button;
                bool bound=control!=null&&button!=null&&
                    MapExactAction(control,"onBeginDragFunc",p.ctrl,begin[i])&&
                    MapExactAction(control,"onDragFunc",p.ctrl,drag[i])&&
                    MapExactAction(control,"onEndDragFunc",p.ctrl,end[i]);
                return new{index=i,kind=kinds[i],row=button==null?0:button.GetInstanceID(),
                    componentRow=control==null?0:control.GetInstanceID(),enabled=Enabled(button),bound};
            }).ToArray();
        }
        private static bool MapUndoPushCompatible()
        {
            var method=typeof(global::Studio.UndoRedoManager).GetMethod("Push",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(global::Studio.ICommand)},null);
            if(method==null||method.Module.ModuleVersionId!=new Guid(MapPanelMvid))return false;
            var patches=Harmony.GetPatchInfo(method);
            if(patches==null)return true;
            if(patches.Prefixes.Count!=1||patches.Postfixes.Count!=0||patches.Transpilers.Count!=0||patches.Finalizers.Count!=0)return false;
            var patch=patches.Prefixes[0];
            var prefix=patch.PatchMethod;
            var declaring=prefix==null?null:prefix.DeclaringType;
            var guideType=typeof(global::Studio.GuideCommand).GetNestedType("RotationEqualsCommand",BindingFlags.Public|BindingFlags.NonPublic);
            var mapType=typeof(global::Studio.MapCommand).GetNestedType("RotationEqualsCommand",BindingFlags.Public|BindingFlags.NonPublic);
            return patch.owner=="StudioExtraMoveAxis"&&prefix!=null&&prefix.Name=="RotationPushPrefix"&&
                declaring!=null&&declaring.Name=="Hooks"&&declaring.DeclaringType!=null&&
                declaring.DeclaringType.FullName=="StudioExtraMoveAxis.StudioExtraMoveAxisPlugin"&&
                prefix.ReturnType==typeof(bool)&&prefix.GetParameters().Length==1&&
                prefix.GetParameters()[0].ParameterType==typeof(global::Studio.ICommand)&&
                prefix.Module.Assembly.GetName().Name=="KK_StudioExtraMoveAxis"&&
                prefix.Module.ModuleVersionId==new Guid("aa527322-0531-4bd7-921f-6956eb24a82f")&&
                guideType!=null&&mapType!=null&&!guideType.IsAssignableFrom(mapType);
        }
        private static int MapUndoCount(string name)
        {
            var manager=global::Studio.UndoRedoManager.Instance;
            var stack=manager==null?null:Field(manager,name) as ICollection;
            if(stack==null)throw new UiCommandException("unsupported_layout","Native map undo stack unavailable");
            return stack.Count;
        }private static float[] ColorVector(Color c){return new[]{c.r,c.g,c.b,c.a};}
        private static string MapMethodAudit(Type type,string name,params Type[] args)
        {
            var method=type.GetMethod(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,args,null);
            if(method==null)return type.FullName+"."+name+"=missing";
            if(method.Module.ModuleVersionId!=new Guid(MapPanelMvid))return type.FullName+"."+name+"=mvid";
            var patches=Harmony.GetPatchInfo(method);
            if(patches==null)return type.FullName+"."+name+"=clean";
            var owners=patches.Prefixes.Select(x=>"prefix:"+x.owner+":"+x.PatchMethod.Name)
                .Concat(patches.Postfixes.Select(x=>"postfix:"+x.owner+":"+x.PatchMethod.Name))
                .Concat(patches.Transpilers.Select(x=>"transpiler:"+x.owner+":"+x.PatchMethod.Name))
                .Concat(patches.Finalizers.Select(x=>"finalizer:"+x.owner+":"+x.PatchMethod.Name)).ToArray();
            return type.FullName+"."+name+"="+(owners.Length==0?"clean":string.Join(",",owners));
        }        private static bool MapSunLightMatches(int index)
        {
            var sunInfo=Field(global::Studio.Map.Instance,"<sunLightInfo>k__BackingField");
            if(sunInfo==null)return false;
            var infos=((Array)Field(sunInfo,"_infos")).Cast<object>().ToArray();
            var selected=infos.SingleOrDefault(x=>Convert.ToInt32(Field(x,"type"),CultureInfo.InvariantCulture)==index);
            var light=Field(sunInfo,"_targetLight") as Light;
            if(selected==null||light==null)return false;
            foreach(var info in infos)
            {
                int type=Convert.ToInt32(Field(info,"type"),CultureInfo.InvariantCulture);
                var visible=((IList)Field(info,"visibleList")).Cast<GameObject>().Where(x=>x!=null).ToArray();
                if(visible.Any(x=>x.activeSelf!=(type==index)))return false;
            }
            var color=(Color)Field(selected,"color");
            var angle=(Vector3)Field(selected,"angle");
            return Mathf.Abs(light.intensity-(float)Field(selected,"intensity"))<0.001f&&
                Mathf.Abs(light.color.r-color.r)<0.001f&&Mathf.Abs(light.color.g-color.g)<0.001f&&
                Mathf.Abs(light.color.b-color.b)<0.001f&&Mathf.Abs(light.color.a-color.a)<0.001f&&
                Quaternion.Angle(light.transform.rotation,Quaternion.Euler(angle))<0.05f;
        }
        private static void SetMapInputText(Selectable input,string text)
        {
            var property=input.GetType().GetProperty("text",BindingFlags.Public|BindingFlags.Instance);
            if(property==null||!property.CanWrite)
                throw new UiCommandException("unsupported_layout","Native map input text property unavailable");
            property.SetValue(input,text,null);
            var e=MapInputEvent(input);
            var invoke=e==null?null:e.GetType().GetMethod("Invoke",new[]{typeof(string)});
            if(invoke==null)throw new UiCommandException("unsupported_layout","Native map end-edit event unavailable");
            invoke.Invoke(e,new object[]{text});
        }
        private static object SetMapTransform(UiCommand cmd)
        {
            var p=ReadMapPanel();ConfirmMapPanel(cmd,p);
            if(!MapActive(p)||!cmd.destination.HasValue||!cmd.parentId.HasValue||
                cmd.parentId.Value<0||cmd.parentId.Value>2||!cmd.row.HasValue||
                cmd.name==null||(!cmd.name.Equals("position",StringComparison.OrdinalIgnoreCase)&&
                !cmd.name.Equals("rotation",StringComparison.OrdinalIgnoreCase))||
                double.IsNaN(cmd.destination.Value)||double.IsInfinity(cmd.destination.Value)||
                Math.Abs(cmd.destination.Value)>1000000.0)
                throw new UiCommandException("invalid_value","Expected active map, exact input row, axis 0..2 and finite destination");
            bool rotation=cmd.name.Equals("rotation",StringComparison.OrdinalIgnoreCase);
            var inputs=((Array)Field(p.ctrl,rotation?"inputRot":"inputPos")).Cast<Selectable>().ToArray();
            int axis=cmd.parentId.Value;
            if(inputs.Length!=3||inputs[axis]==null||cmd.row.Value!=inputs[axis].GetInstanceID())
                throw new UiCommandException("selection_mismatch","Native map input row/axis mismatch");
            var input=inputs[axis];
            var current=rotation?Studio().sceneInfo.caMap.rot:Studio().sceneInfo.caMap.pos;
            float displayed;
            if(!float.TryParse(MapInputText(input),NumberStyles.Float,CultureInfo.CurrentCulture,out displayed)||
                Math.Abs(displayed-current[axis])>0.00051f)
                throw new UiCommandException("selection_mismatch","Native input text differs from the current map transform");
            string method=rotation?"OnEndEditRot":"OnEndEditPos";
            if(!MapExactEvent(MapInputEvent(input),p.ctrl,method,new[]{typeof(int)},axis)||
                !MapUnpatched(typeof(global::Studio.MapCtrl),method,typeof(int))||
                !MapUnpatched(typeof(global::Studio.MapCtrl),rotation?"SetInputTextRot":"SetInputTextPos")||
                !MapUnpatched(typeof(global::Studio.ChangeAmount),rotation?"set_rot":"set_pos",typeof(Vector3)))
                throw new UiCommandException("unsupported_layout","Exact unmodified native map input callback required");
            Demand(Enabled(input));
            float requested=(float)cmd.destination.Value;
            if(float.IsNaN(requested)||float.IsInfinity(requested))
                throw new UiCommandException("invalid_value","Destination is outside the native float range");
            if(rotation)requested%=360f;
            string text=requested.ToString("R",CultureInfo.CurrentCulture);
            float parsed;
            if(!float.TryParse(text,NumberStyles.Float,CultureInfo.CurrentCulture,out parsed))
                throw new UiCommandException("invalid_value","Destination could not be formatted for the native input");
            if(rotation)parsed%=360f;
            var expected=current;expected[axis]=parsed;
            SetMapInputText(input,text);
            var after=rotation?Studio().sceneInfo.caMap.rot:Studio().sceneInfo.caMap.pos;
            var actual=rotation?p.root.transform.localEulerAngles:p.root.transform.localPosition;
            bool transformMatches=rotation?
                Quaternion.Angle(p.root.transform.localRotation,Quaternion.Euler(expected))<0.05f:
                Vector3.Distance(actual,expected)<0.0005f;
            if(Math.Abs(after[axis]-expected[axis])>0.0005f||
                Vector3.Distance(after,expected)>0.0005f||!transformMatches)
                throw new UiCommandException("unexpected_readback","Native map transform model/root readback mismatch");
            return MapPanelState(ReadMapPanel());
        }
        private static object SetMapDrag(UiCommand cmd)
        {
            var p=ReadMapPanel();ConfirmMapPanel(cmd,p);
            var controls=(Array)Field(p.ctrl,"mapDragButton");
            if(!MapActive(p)||controls==null||controls.Length!=5||!cmd.parentId.HasValue||
                cmd.parentId.Value<0||cmd.parentId.Value>=5||!cmd.row.HasValue||
                cmd.vector==null||cmd.vector.Length!=3||
                cmd.vector.Any(x=>float.IsNaN(x)||float.IsInfinity(x)||Math.Abs(x)>1000f))
                throw new UiCommandException("invalid_value","Expected an active map, exact native drag row and finite three-axis delta");
            int index=cmd.parentId.Value;
            string[] kinds={"translateXZ","translateY","rotateX","rotateY","rotateZ"};
            string[] drag={"OnDragTransXZ","OnDragTransY","OnDragRotX","OnDragRotY","OnDragRotZ"};
            string[] begin={"OnBeginDragTrans","OnBeginDragTrans","OnBeginDragRot","OnBeginDragRot","OnBeginDragRot"};
            string[] end={"OnEndDragTrans","OnEndDragTrans","OnEndDragRot","OnEndDragRot","OnEndDragRot"};
            if(!string.Equals(cmd.name,kinds[index],StringComparison.OrdinalIgnoreCase))
                throw new UiCommandException("selection_mismatch","Native map drag kind/index mismatch");
            var control=controls.GetValue(index) as Component;
            var button=control==null?null:Field(control,"button") as Button;
            if(control==null||button==null||cmd.row.Value!=button.GetInstanceID()||!Enabled(button))
                throw new UiCommandException("selection_mismatch","Exact native map drag button is not active");
            bool rotation=index>=2;
            var delta=new Vector3(cmd.vector[0],cmd.vector[1],cmd.vector[2]);
            if((index==0&&Mathf.Abs(delta.y)>0.000001f)||
                (index==1&&(Mathf.Abs(delta.x)>0.000001f||Mathf.Abs(delta.z)>0.000001f))||
                (index>=2&&Enumerable.Range(0,3).Any(i=>i!=index-2&&Mathf.Abs(delta[i])>0.000001f))||
                delta.sqrMagnitude<0.00000001f)
                throw new UiCommandException("invalid_value","Delta must match the selected native drag axis");
            if(rotation&&Mathf.Abs(delta[index-2])>360f)
                throw new UiCommandException("invalid_value","Native map rotation delta must be within +/-360 degrees");
            var amount=Studio().sceneInfo.caMap;
            var before=rotation?amount.rot:amount.pos;
            if((!rotation&&Vector3.Distance(p.root.transform.localPosition,before)>0.0005f)||
                (rotation&&Quaternion.Angle(p.root.transform.localRotation,Quaternion.Euler(before))>0.05f))
                throw new UiCommandException("selection_mismatch","Map root differs from the native transform model");
            var changeType=typeof(global::Studio.ChangeAmount);
            string setter=rotation?"set_rot":"set_pos";
            var setterMethod=changeType.GetMethod(setter,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(Vector3)},null);
            if(!MapExactAction(control,"onBeginDragFunc",p.ctrl,begin[index])||
                !MapExactAction(control,"onDragFunc",p.ctrl,drag[index])||
                !MapExactAction(control,"onEndDragFunc",p.ctrl,end[index])||
                !MapUnpatched(typeof(global::Studio.MapCtrl),begin[index])||
                !MapUnpatched(typeof(global::Studio.MapCtrl),drag[index])||
                !MapUnpatched(typeof(global::Studio.MapCtrl),end[index])||
                setterMethod==null||!MapUnpatched(changeType,setter,typeof(Vector3))||
                !MapUndoPushCompatible())
                throw new UiCommandException("unsupported_layout","Exact unmodified native map drag lifecycle required");
            Vector3 requested;
            if(rotation){requested=before;requested[index-2]=(requested[index-2]+delta[index-2])%360f;}
            else requested=before+p.root.transform.TransformDirection(delta);
            var beginAction=(Action)Field(control,"onBeginDragFunc");
            var endAction=(Action)Field(control,"onEndDragFunc");
            int undoBefore=MapUndoCount("undo"),redoBefore=MapUndoCount("redo");
            beginAction.Invoke();
            bool ended=false;
            try
            {
                if(Vector3.Distance((Vector3)Field(p.ctrl,"oldValue"),before)>0.0005f||
                    (!rotation&&!ReferenceEquals(Field(p.ctrl,"transMap"),p.root.transform)))
                    throw new UiCommandException("unexpected_readback","Native map drag begin state mismatch");
                setterMethod.Invoke(amount,new object[]{requested});
                endAction.Invoke();ended=true;
            }
            catch
            {
                if(!ended)
                {
                    try{setterMethod.Invoke(amount,new object[]{before});endAction.Invoke();ended=true;}
                    catch{}
                }
                throw;
            }
            var after=rotation?Studio().sceneInfo.caMap.rot:Studio().sceneInfo.caMap.pos;
            bool transformMatches=rotation?
                Quaternion.Angle(p.root.transform.localRotation,Quaternion.Euler(requested))<0.05f:
                Vector3.Distance(p.root.transform.localPosition,requested)<0.0005f;
            if(Vector3.Distance(after,requested)>0.0005f||!transformMatches||
                MapUndoCount("undo")!=undoBefore+1||MapUndoCount("redo")!=0||
                (!rotation&&Field(p.ctrl,"transMap")!=null))
                throw new UiCommandException("unexpected_readback","Native map drag transform, lifecycle or undo readback mismatch");
            return MapPanelState(ReadMapPanel());
        }private static object SetMapSunLight(UiCommand cmd)
        {
            var p=ReadMapPanel();ConfirmMapPanel(cmd,p);
            var buttons=(Button[])Field(p.ctrl,"buttonSunLight");
            int prior=Studio().sceneInfo.sunLightType;
            if(!MapActive(p)||buttons.Length!=3||!cmd.parentId.HasValue||
                cmd.parentId.Value<0||cmd.parentId.Value>=buttons.Length||!cmd.row.HasValue||
                cmd.row.Value!=buttons[cmd.parentId.Value].GetInstanceID()||prior<0||
                prior>=buttons.Length||buttons.Count(x=>x.image.color==Color.green)!=1||
                buttons[prior].image.color!=Color.green)
                throw new UiCommandException("selection_mismatch","Confirm exact native sunlight button and current selected type");
            int index=cmd.parentId.Value;
            var setSun=typeof(global::Studio.Map).GetMethod("set_sunType",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            if(setSun==null)throw new UiCommandException("unsupported_layout","Native sunlight enum setter unavailable");
            var enumType=setSun.GetParameters()[0].ParameterType;
            var sunInfo=Field(global::Studio.Map.Instance,"<sunLightInfo>k__BackingField");
            var infoType=sunInfo==null?null:((Array)Field(sunInfo,"_infos")).GetValue(0).GetType();
            var setInfo=typeof(SunLightInfo).GetMethod("Set",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            var audits=new[]{
                MapMethodAudit(typeof(global::Studio.MapCtrl),"OnClickSunLightType",typeof(int)),
                MapMethodAudit(typeof(global::Studio.MapCtrl),"<Awake>m__"+index),
                MapMethodAudit(typeof(global::Studio.Map),"set_sunType",enumType),
                setInfo==null?"SunLightInfo.Set=missing":MapMethodAudit(typeof(SunLightInfo),"Set",setInfo.GetParameters().Select(x=>x.ParameterType).ToArray()),
                infoType==null?"SunLightInfo.Info=missing":MapMethodAudit(infoType,"VisibleChange",typeof(bool)),
                infoType==null?"SunLightInfo.Info.SetLight=missing":MapMethodAudit(infoType,"SetLight",typeof(Light))};
            if(!MapExactEvent(buttons[index].onClick,p.ctrl,"<Awake>m__"+index,Type.EmptyTypes))
                throw new UiCommandException("unsupported_layout","Exact native sunlight button callback unavailable");
            if(audits.Any(x=>!x.EndsWith("=clean",StringComparison.Ordinal)))
                throw new UiCommandException("unsupported_layout","Sunlight Harmony audit: "+string.Join("; ",audits));
            Demand(Enabled(buttons[index]));
            if(prior!=index)buttons[index].onClick.Invoke();
            if(Studio().sceneInfo.sunLightType!=index||
                buttons.Count(x=>x.image.color==Color.green)!=1||
                buttons[index].image.color!=Color.green||!MapSunLightMatches(index))
                throw new UiCommandException("unexpected_readback","Native sunlight model, button, visibility or target-light mismatch");
            return MapPanelState(ReadMapPanel());
        }
#endif
    }
}
