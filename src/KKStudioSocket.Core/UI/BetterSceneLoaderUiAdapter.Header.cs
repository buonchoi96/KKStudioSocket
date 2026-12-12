using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class BetterSceneLoaderUiAdapter
    {
#if KK
        private static Component FilterComponent(Window w)
        {
            var dd=Categories(w);
            var type=w.PluginType.Assembly.GetType("BetterSceneLoader.DropdownFilter",false);
            Demand(type!=null,"unsupported_layout","Native filter type missing");
            var list=dd.transform.Find("Dropdown List");
            if(list==null||!list.gameObject.activeInHierarchy)return null;
            var c=list.GetComponent(type);
            Demand(c!=null,"unsupported_layout","Native filter clone missing");
            return c;
        }
        private static object FilterState(Window w,string path)
        {
            var dd=Categories(w);
            var component=FilterComponent(w);
            if(component==null)return new{open=false,categorySelected=SamePath(CurrentFolder(w),path)};
            var type=component.GetType();
            var field=(InputField)GetField(type,component,"_filterField",typeof(InputField),I);
            var content=(RectTransform)GetField(type,component,"_content",typeof(RectTransform),I);
            Demand(field!=null&&content!=null&&field.transform.IsChildOf(component.transform)&&
                content.IsChildOf(component.transform),"unsupported_layout","Unexpected filter clone bindings");
            int total=0,active=0,fixture=0,fixtureActive=0,reset=0;
            string label=System.IO.Path.GetFileName(path);
            foreach(Transform child in content)
            {
                int colon=child.name.IndexOf(':');
                if(colon<0)continue;
                total++;
                if(child.gameObject.activeSelf)active++;
                if(child.name.EndsWith(": Reset"))reset++;
                if(child.name.Substring(colon+1).Trim()==label)
                {
                    fixture++;
                    if(child.gameObject.activeSelf)fixtureActive++;
                }
            }
            Demand(fixture==1&&total>=1,"plugin_not_ready","Native category items not ready");
            return new{open=true,categorySelected=SamePath(CurrentFolder(w),path),
                empty=string.IsNullOrEmpty(field.text),fixtureFilter=field.text==label,active,total,fixtureActive,reset,
                contentHeight=content.sizeDelta.y,interactable=field.isActiveAndEnabled&&field.IsInteractable()};
        }
        private static object Filter(Window w,string path,UiCommand cmd)
        {
            Ready(w,path);
            var dd=Categories(w);
            if(cmd.action=="fixtureFilterState")return FilterState(w,path);
            if(cmd.action=="openFixtureFilter")
            {
                Demand(dd.gameObject.activeInHierarchy&&dd.IsInteractable(),"control_disabled","Native category dropdown unavailable");
                if(FilterComponent(w)==null)dd.Show();
                return new{opened=FilterComponent(w)!=null};
            }
            var c=FilterComponent(w);
            Demand(c!=null,"control_disabled","Open category dropdown first");
            var t=c.GetType();
            var input=(InputField)GetField(t,c,"_filterField",typeof(InputField),I);
            var key=(string)GetField(t,c,"_persistentKeyword",typeof(string),I);
            Demand(input!=null&&input.isActiveAndEnabled&&input.IsInteractable()&&key=="BetterSceneLoaderDropdown",
                "control_disabled","Native category filter not interactable");
            var map=GetField(t,null,"_persistentFilterMap",null,S) as IDictionary;
            Demand(map!=null,"unsupported_layout","Native filter persistence unavailable");
            // Only a fresh empty filter (or our exact fixture filter) is accepted. Never expose or overwrite unrelated terms.
            string label=System.IO.Path.GetFileName(path);
            var previous=map.Contains(key)?map[key] as string:null;
            Demand(string.IsNullOrEmpty(previous)&&
                (string.IsNullOrEmpty(input.text)||input.text==label),"control_disabled","Existing user filter must remain untouched");
            if(cmd.action=="setFixtureFilter")
            {
                Demand(cmd.option=="fixture"||cmd.option=="empty","invalid_value","Expected fixture or empty filter");
                input.text=cmd.option=="fixture"?label:"";
                Demand(input.text==(cmd.option=="fixture"?label:""),"unexpected_readback","Native filter input mismatch");
            }
            else if(cmd.action=="clearFixtureFilter")
            {
                var rect=(RectTransform)GetField(t,c,"_clearButtonRect",typeof(RectTransform),I);
                var b=rect==null?null:rect.GetComponent<Button>();
                Demand(b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable(),"control_disabled","Native Clear button unavailable");
                b.onClick.Invoke();
                Demand(input.text=="","unexpected_readback","Native clear callback mismatch");
                // ClearFilter writes an empty persistent entry; preserve absence when it was absent.
                if(previous==null)map.Remove(key);
            }
            else if(cmd.action=="closeFixtureFilter")
            {
                Demand(string.IsNullOrEmpty(input.text),"control_disabled","Clear the fixture filter before closing");
                dd.Hide();
                return new{closed=true};
            }
            else throw new UiCommandException("unknown_action","Unsupported category filter action");
            return FilterState(w,path);
        }
        private static Button HeaderButton(Window w,string name)
        {
            var t=w.Panel.transform.Find("Draggable/"+name);
            var b=t==null?null:t.GetComponent<Button>();
            Demand(b!=null&&b.gameObject.activeInHierarchy&&b.IsInteractable(),
                "control_disabled","Native header button unavailable");
            return b;
        }
        private static object HeaderAction(Window w,string path,UiCommand cmd)
        {
            Ready(w,path);
            Demand(FilterComponent(w)==null,"control_disabled","Close category dropdown first");
            var files=FixtureFiles(path);
            if(cmd.action=="fixtureSaveState")
            {
                var button=HeaderButton(w,"SaveButton");
                var palette=Studio.Studio.Instance.colorPalette;
                Demand(palette!=null,"plugin_not_ready","Native palette unavailable");
                return new{row=button.GetInstanceID(),paletteVisible=palette.visible,fileCount=files.Length,busy=SceneBusy(),nativeAbi=NativeSceneUiAdapter.TimestampSaveState(true)};
            }
            Demand(cmd.value==true,"confirmation_required","Explicit owned fixture confirmation required");
            if(cmd.action=="openFixtureFolder")
            {
                var button=HeaderButton(w,"FolderButton");
                Demand(!SceneBusy(),"control_disabled","Native scene operation busy");
                button.onClick.Invoke();
                // The test independently verifies the OS folder, not just callback invocation.
                return new{requested=true,fixtureSelected=SamePath(CurrentFolder(w),path)};
            }
            RequireFixtureScene(cmd);
            Demand(files.Length<32,"control_disabled","Fixture file limit reached");
            var save=HeaderButton(w,"SaveButton");
            Demand(cmd.row==save.GetInstanceID(),"selection_mismatch","Confirm exact native Save button");
            var callback=GetField(w.GridBase,w.Grid,"OnSaveButtonClick",typeof(UnityEngine.Events.UnityAction),I) as UnityEngine.Events.UnityAction;
            Demand(callback!=null&&callback.GetInvocationList().Length==1&&
                callback.Method.DeclaringType.Assembly==w.PluginType.Assembly&&
                callback.Method.DeclaringType.FullName.StartsWith("BetterSceneLoader.SceneGrid+",StringComparison.Ordinal),
                "unsupported_layout","Unexpected native scene grid Save callback");
            // The selected category is not defaultPath, so the native button will not enumerate the root after saving.
            // Reuse the pinned, scoped native SaveScene serializer redirect and publish without overwrite.
            return NativeSceneUiAdapter.Shared.TimestampSaveFixture(cmd,path,()=>save.onClick.Invoke());
        }
        private static Component DragComponent(Window w)
        {
            var header=w.Panel.transform.Find("Draggable");
            var t=w.PluginType.Assembly.GetType("UILib.MovableWindow",false);
            var c=header==null||t==null?null:header.GetComponent(t);
            Demand(c!=null&&header.gameObject.activeInHierarchy&&
                object.ReferenceEquals(GetField(t,c,"toDrag",typeof(RectTransform),I),w.Panel.rectTransform),
                "control_disabled","Exact native drag header unavailable");
            return c;
        }
        private static object DragState(Window w,Component c)
        {
            var rt=w.Panel.rectTransform;
            var p=rt.position;
            return new{x=p.x,y=p.y,z=p.z,width=rt.rect.width,height=rt.rect.height,
                pointerDown=(bool)GetField(c.GetType(),c,"_pointerDownCalled",typeof(bool),I)};
        }
        private static object Drag(Window w,string path,UiCommand cmd)
        {
            Ready(w,path);
            var c=DragComponent(w);
            if(cmd.action=="fixtureDragState")return DragState(w,c);
            Demand(cmd.vector!=null&&cmd.vector.Length==2&&EventSystem.current!=null,"invalid_value","Expected two-component delta");
            var delta=new Vector2(cmd.vector[0],cmd.vector[1]);
            Demand(!float.IsNaN(delta.x)&&!float.IsNaN(delta.y)&&!float.IsInfinity(delta.x)&&!float.IsInfinity(delta.y)&&
                Mathf.Abs(delta.x)<=100&&Mathf.Abs(delta.y)<=100,"invalid_value","Bounded drag delta required");
            var t=c.GetType();
            var rt=w.Panel.rectTransform;
            var before=rt.position;
            var camera=GetField(t,c,"_cameraControl",null,I) as BaseCameraControl;
            var cameraBefore=camera==null?null:camera.NoCtrlCondition;
            var down=t.GetMethod("OnPointerDown",I,null,new[]{typeof(PointerEventData)},null);
            var drag=t.GetMethod("OnDrag",I,null,new[]{typeof(PointerEventData)},null);
            var up=t.GetMethod("OnPointerUp",I,null,new[]{typeof(PointerEventData)},null);
            var cached=t.GetField("_cachedMousePosition",I);
            Demand(down!=null&&drag!=null&&up!=null&&cached!=null&&cached.FieldType==typeof(Vector2)&&
                !(bool)GetField(t,c,"_pointerDownCalled",typeof(bool),I),"control_disabled","Native drag not idle or layout changed");
            // Native MovableWindow reads Input.mousePosition rather than PointerEventData.position.
            // Adjust only its per-gesture cached origin, not global input or camera state.
            var ev=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=Input.mousePosition};
            try
            {
                down.Invoke(c,new object[]{ev});
                Demand((bool)GetField(t,c,"_pointerDownCalled",typeof(bool),I),"unexpected_readback","Native pointer down not acquired");
                cached.SetValue(c,(Vector2)Input.mousePosition-delta);
                drag.Invoke(c,new object[]{ev});
            }
            finally
            {
                if((bool)GetField(t,c,"_pointerDownCalled",typeof(bool),I))up.Invoke(c,new object[]{ev});
            }
            Demand(camera==null||object.ReferenceEquals(camera.NoCtrlCondition,cameraBefore),"unexpected_readback","Native camera control did not restore");
            var after=rt.position;
            Demand(!(bool)GetField(t,c,"_pointerDownCalled",typeof(bool),I)&&
                Mathf.Abs(after.x-before.x-delta.x)<2&&Mathf.Abs(after.y-before.y-delta.y)<2,
                "unexpected_readback","Native drag displacement mismatch");
            return DragState(w,c);
        }
#endif
    }
}
