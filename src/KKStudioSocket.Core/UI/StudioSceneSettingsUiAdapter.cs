using System;
using System.Linq;
using System.Globalization;
using Studio;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // SceneEffects sets are the native UI state and setter path.
    internal sealed class StudioSceneSettingsUiAdapter : IUiAdapter
    {
        private const string Guid = "com.deathweasel.bepinex.studioscenesettings";
        private const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly string[] Names = { "MapMasking", "NearClipPlane", "FarClipPlane", "ShadowDistance" };
        public string Id { get { return "studioSceneSettings"; } }

        private static object Controller()
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "StudioSceneSettings is not loaded");
            if (info.Metadata.Version.ToString() != "1.3.2" ||
                info.Instance.GetType().FullName != "KK_Plugins.StudioSceneSettings.StudioSceneSettings")
                throw new UiCommandException("unsupported_version", "Expected StudioSceneSettings 1.3.2");
            if (!info.Instance.enabled) throw new UiCommandException("plugin_disabled", "Plugin disabled");
            var type = info.Instance.GetType().Assembly.GetType("KK_Plugins.StudioSceneSettings.SceneController");
            var f = type == null ? null : type.GetField("Instance", Static);
            var c = f == null ? null : f.GetValue(null);
            if (c == null || Camera.main == null) throw new UiCommandException("plugin_not_ready", "Native scene controls not initialized");
            return c;
        }

        private static object Set(object c, string name)
        {
            if (!Names.Contains(name)) throw new UiCommandException("invalid_value", "Unknown scene control");
            var f = c.GetType().GetField(name, Static);
            var set = f == null ? null : f.GetValue(null);
            if (set == null) throw new UiCommandException("plugin_not_ready", "Native control unavailable: " + name);
            var control = Prop(set, name == "MapMasking" ? "Toggle" : "Slider") as Selectable;
            if (control == null) throw new UiCommandException("plugin_not_ready", "Native UI not initialized: " + name);
            return set;
        }
        private static PropertyInfo Property(object o, string name)
        {
            var p = o.GetType().GetProperty(name, Instance);
            if (p == null) throw new UiCommandException("unsupported_layout", "Missing native property: " + name);
            return p;
        }
        private static object Prop(object o, string name) { return Property(o, name).GetValue(o, null); }
        private static int DefaultCameraLayer(object c)
        {
            var f = c.GetType().GetField("CameraLayerDefault", Instance);
            if (f == null) throw new UiCommandException("unsupported_layout", "Missing default camera layer");
            return (int)f.GetValue(c);
        }
        private static float Actual(string name)
        {
            switch (name)
            {
                case "NearClipPlane": return Camera.main.nearClipPlane;
                case "FarClipPlane": return Camera.main.farClipPlane;
                case "ShadowDistance": return QualitySettings.shadowDistance;
                default: throw new UiCommandException("invalid_value", "Unknown scalar control");
            }
        }
        private static object Read(object c, string name)
        {
            var set = Set(c, name);
            if (name == "MapMasking")
            {
                var toggle = (Toggle)Prop(set, "Toggle");
                return new { name, value = (bool)Prop(set, "Value"), initial = (bool)Prop(set, "InitialValue"),
                    ui = toggle.isOn, active = toggle.gameObject.activeInHierarchy,
                    cameraLayer = Camera.main.gameObject.layer, defaultLayer = DefaultCameraLayer(c) };
            }
            var slider = (Slider)Prop(set, "Slider");
            var input = Prop(set, "Input") as InputField;
            return new { name, value = (float)Prop(set, "Value"), initial = (float)Prop(set, "InitialValue"),
                actual = Actual(name), ui = slider.value, input = input == null ? null : input.text,
                minimum = slider.minValue, maximum = slider.maxValue, active = slider.gameObject.activeInHierarchy };
        }
        private static GameObject Content(object c)
        {
            var toggle=(Toggle)Prop(Set(c,"MapMasking"),"Toggle");
            var tr=toggle.transform.parent.parent;
            if(tr==null||tr.name!="KK_StudioSceneSettings"||Names.Any(n=>{
                var control=(Selectable)Prop(Set(c,n),n=="MapMasking"?"Toggle":"Slider");
                return control.transform.parent.parent!=tr;
            }))throw new UiCommandException("unsupported_layout","Native scene settings content layout changed");
            return tr.gameObject;
        }
        private static Button Header(GameObject content)
        {
            var tr=content.transform.parent.Find("Image KK_StudioSceneSettings");
            if(tr==null)throw new UiCommandException("unsupported_layout","Native category header missing");
            var buttons=tr.GetComponentsInChildren<Button>(true);
            if(buttons.Length!=1)throw new UiCommandException("unsupported_layout","Native category header button ambiguous");
            return buttons[0];
        }
        private static SystemButtonCtrl SystemMenu()
        {
            var s=Studio.Studio.Instance;
            if(s==null||s.systemButtonCtrl==null)throw new UiCommandException("plugin_not_ready","Native system menu unavailable");
            return s.systemButtonCtrl;
        }
        private static Array MenuEntries(SystemButtonCtrl menu)
        {
            var f=menu.GetType().GetField("commonInfo",Instance);
            var a=f==null?null:f.GetValue(menu) as Array;
            if(a==null)throw new UiCommandException("unsupported_layout","Native system menu entries unavailable");
            return a;
        }
        private static int MenuIndex(SystemButtonCtrl menu)
        {
            return (int)menu.GetType().GetField("select",Instance).GetValue(menu);
        }
        private static CanvasGroup Group(object entry)
        {
            var f=entry.GetType().GetField("group",Instance);
            var group=f==null?null:f.GetValue(entry) as CanvasGroup;
            if(group==null)throw new UiCommandException("unsupported_layout","Native system menu group unavailable");
            return group;
        }
        private static int EffectsIndex(SystemButtonCtrl menu,GameObject content)
        {
            var a=MenuEntries(menu);
            var matches=Enumerable.Range(0,a.Length).Where(i=>content.transform.IsChildOf(Group(a.GetValue(i)).transform)).ToArray();
            if(matches.Length!=1)throw new UiCommandException("unsupported_layout","Native screen effects submenu ambiguous");
            return matches[0];
        }
        private static object CategoryState(object c)
        {
            var content=Content(c);var header=Header(content);var menu=SystemMenu();
            var index=EffectsIndex(menu,content);
            var g=Group(MenuEntries(menu).GetValue(index));
            return new{expanded=content.activeSelf,active=content.activeInHierarchy,headerActive=header.gameObject.activeInHierarchy,
                headerSprite=header.image==null||header.image.sprite==null?null:header.image.sprite.name,
                selected=MenuIndex(menu),effectsIndex=index,menuVisible=menu.gameObject.activeInHierarchy,
                effectsVisible=g.alpha>0.99f&&g.interactable,layoutHeight=content.GetComponent<LayoutElement>().preferredHeight,
                controls=Names.Select(n=>{
                    var control=(Selectable)Prop(Set(c,n),n=="MapMasking"?"Toggle":"Slider");
                    return new{name=n,active=control.gameObject.activeInHierarchy,interactable=control.IsInteractable()};
                }).ToArray()};
        }
        private static void ClickMenu(SystemButtonCtrl menu,int index)
        {
            var m=menu.GetType().GetMethod("OnClickSelect",Instance,null,new[]{typeof(int)},null);
            if(m==null)throw new UiCommandException("unsupported_layout","Native submenu handler missing");
            m.Invoke(menu,new object[]{index});
        }
        private static void CheckCategoryVisible(object c)
        {
            var content=Content(c);var menu=SystemMenu();var index=EffectsIndex(menu,content);
            var group=Group(MenuEntries(menu).GetValue(index));
            if(!content.activeInHierarchy||!content.activeSelf||MenuIndex(menu)!=index||group.alpha<.99f||!group.interactable)
                throw new UiCommandException("window_closed","Open and expand the native Screen Effects category first");
        }
        private static object CategoryAction(object c,UiCommand cmd)
        {
            var content=Content(c);var header=Header(content);var menu=SystemMenu();var index=EffectsIndex(menu,content);
            if(cmd.action=="openCategory")
            {
                // Use the existing native root tab adapter and native submenu handler.
                new NativeWorkspaceUiAdapter().Execute(new UiCommand{action="setTab",option="system"});
                if(MenuIndex(menu)!=index)ClickMenu(menu,index);
                if(!content.activeSelf)header.onClick.Invoke();
                CheckCategoryVisible(c);
            }
            else if(cmd.action=="closeCategory")
            {
                if(MenuIndex(menu)==index)ClickMenu(menu,index);
            }
            else if(cmd.action=="setCategoryExpanded")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected boolean");
                if(MenuIndex(menu)!=index||!header.gameObject.activeInHierarchy||!header.IsInteractable())
                    throw new UiCommandException("window_closed","Open native Screen Effects submenu first");
                if(content.activeSelf!=cmd.value.Value)header.onClick.Invoke();
                if(content.activeSelf!=cmd.value.Value)throw new UiCommandException("unexpected_readback","Native category expansion mismatch");
            }
            return CategoryState(c);
        }
        private static object ControlAction(object c,UiCommand cmd)
        {
            var name=cmd.name;var set=Set(c,name);
            CheckCategoryVisible(c);
            if(name=="MapMasking")
            {
                if(cmd.action!="setToggle"||!cmd.value.HasValue)throw new UiCommandException("invalid_value","Expected native boolean toggle");
                var toggle=(Toggle)Prop(set,"Toggle");
                if(!toggle.IsInteractable())throw new UiCommandException("control_disabled","Native toggle disabled");
                toggle.isOn=cmd.value.Value;
            }
            else
            {
                var slider=(Slider)Prop(set,"Slider");
                var input=(InputField)Prop(set,"Input");
                var button=(Button)Prop(set,"Button");
                if(cmd.action=="clickReset")
                {
                    var initial=(float)Prop(set,"InitialValue");
                    if((name=="NearClipPlane"&&initial>=Camera.main.farClipPlane)||(name=="FarClipPlane"&&initial<=Camera.main.nearClipPlane))
                        throw new UiCommandException("invalid_value","Reset would invert camera clip planes");
                    if(button==null||!button.gameObject.activeInHierarchy||!button.IsInteractable())
                        throw new UiCommandException("control_disabled","Native reset button unavailable");
                    button.onClick.Invoke();
                }
                else
                {
                    // Text inputs intentionally allow a bounded amount above the native slider maximum.
                    // Reject nonfinite or dangerous values, retain the camera interval and native minimum.
                    double max=slider.maxValue;
                    if(cmd.action=="setInput"&&!(bool)Prop(set,"EnforceSliderMaximum"))max*=2;
                    if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||
                       cmd.number.Value<slider.minValue||cmd.number.Value>max||
                       (name=="NearClipPlane"&&cmd.number.Value>=Camera.main.farClipPlane)||
                       (name=="FarClipPlane"&&cmd.number.Value<=Camera.main.nearClipPlane))
                        throw new UiCommandException("invalid_value","Expected bounded native numeric value and ordered clip planes");
                    var v=(float)cmd.number.Value;
                    if(cmd.action=="setSlider")
                    {
                        if(!slider.IsInteractable())throw new UiCommandException("control_disabled","Native slider disabled");
                        // A clamped slider can equal the requested value while the text value exceeds the range.
                        if(slider.value==v&&(float)Prop(set,"Value")!=v)slider.onValueChanged.Invoke(v);
                        else slider.value=v;
                    }
                    else if(cmd.action=="setInput")
                    {
                        if(input==null||!input.gameObject.activeInHierarchy||!input.IsInteractable())
                            throw new UiCommandException("control_disabled","Native input unavailable");
                        var text=v.ToString("R",CultureInfo.InvariantCulture);
                        input.text=text;input.onEndEdit.Invoke(text);
                    }
                    else throw new UiCommandException("invalid_value","Expected scalar control action");
                }
            }
            Check(c,name);
            return Read(c,name);
        }
        public object Describe()
        {
            try
            {
                var c = Controller();
                foreach (string name in Names) Set(c, name);
                return new { id = Id, guid = Guid, available = true, actions = new[] { "state", "read", "set", "reset", "resetAll", "categoryState", "setCategoryExpanded", "openCategory", "closeCategory", "setSlider", "setInput", "clickReset", "setToggle" } };
            }
            catch (UiCommandException e) { return new { id = Id, guid = Guid, available = false, code = e.Code }; }
        }
        private static void Check(object c, string name)
        {
            var set = Set(c, name);
            if (name == "MapMasking")
            {
                bool value = (bool)Prop(set, "Value");
                if (((Toggle)Prop(set, "Toggle")).isOn != value || Camera.main.gameObject.layer != (value ? 26 : DefaultCameraLayer(c)))
                    throw new UiCommandException("unexpected_readback", "Native map masking readback mismatch");
            }
            else
            {
                float value = (float)Prop(set, "Value");
                if (Math.Abs(Actual(name) - value) > Math.Max(.0001f, Math.Abs(value) * .00001f))
                    throw new UiCommandException("unexpected_readback", "Native scalar readback mismatch");
            }
        }
        private static void Reset(object c, string name)
        {
            var s = Set(c, name);
            var method = s.GetType().GetMethod("Reset", Instance, null, Type.EmptyTypes, null);
            if (method == null) throw new UiCommandException("unsupported_layout", "Native reset unavailable");
            float initial = name == "MapMasking" ? 0 : (float)Prop(s, "InitialValue");
            if ((name == "NearClipPlane" && initial >= Camera.main.farClipPlane) ||
                (name == "FarClipPlane" && initial <= Camera.main.nearClipPlane))
                throw new UiCommandException("invalid_value", "Reset would invert camera clip planes");
            method.Invoke(s, null);
            Check(c, name);
        }
        public object Execute(UiCommand cmd)
        {
            var c = Controller();
            if (cmd.action == "state") return Names.Select(n => Read(c, n)).ToArray();
            if(cmd.action=="categoryState"||cmd.action=="openCategory"||cmd.action=="closeCategory"||cmd.action=="setCategoryExpanded")return CategoryAction(c,cmd);
            if(cmd.action=="setSlider"||cmd.action=="setInput"||cmd.action=="clickReset"||cmd.action=="setToggle")return ControlAction(c,cmd);
            if (cmd.action == "resetAll")
            {
                // Choose clip-plane reset order to retain a valid camera interval.
                float far = (float)Prop(Set(c, "FarClipPlane"), "InitialValue");
                if (far > Camera.main.nearClipPlane) { Reset(c, "FarClipPlane"); Reset(c, "NearClipPlane"); }
                else { Reset(c, "NearClipPlane"); Reset(c, "FarClipPlane"); }
                Reset(c, "MapMasking"); Reset(c, "ShadowDistance");
                return Names.Select(n => Read(c, n)).ToArray();
            }
            var name = cmd.name;
            var set = Set(c, name);
            if (cmd.action == "read") return Read(c, name);
            if (cmd.action == "reset") { Reset(c, name); return Read(c, name); }
            if (cmd.action != "set") throw new UiCommandException("unknown_action", "Unknown scene settings action");
            if (name == "MapMasking")
            {
                if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "Expected boolean");
                Property(set, "Value").SetValue(set, cmd.value.Value, null);
            }
            else
            {
                var slider = (Slider)Prop(set, "Slider");
                if (!cmd.number.HasValue || double.IsNaN(cmd.number.Value) || double.IsInfinity(cmd.number.Value) ||
                    cmd.number.Value < slider.minValue || cmd.number.Value > slider.maxValue ||
                    (name == "NearClipPlane" && cmd.number.Value >= Camera.main.farClipPlane) ||
                    (name == "FarClipPlane" && cmd.number.Value <= Camera.main.nearClipPlane))
                    throw new UiCommandException("invalid_value", "Expected finite native slider range and ordered clip planes");
                Property(set, "Value").SetValue(set, (float)cmd.number.Value, null);
            }
            Check(c, name);
            return Read(c, name);
        }
    }
}
