using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KKStudioSocket.Models.Requests;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Studio;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeCharacterStatusUiAdapter
    {
#if KK
        private static readonly string[] DetailClothingNames =
            { "top", "buttom", "bra", "shorts", "gloves", "pantyhose", "socks", "shoes" };
        private static readonly string[] DetailLiquidNames = { "face", "breast", "back", "belly", "hip" };
        private static readonly string[] DetailLiquidParts =
            { "SiruKao", "SiruFrontTop", "SiruBackTop", "SiruFrontBot", "SiruBackBot" };

        private static object MemberValue(object target, string name)
        {
            if (target != null)
            {
                for (var type = target.GetType(); type != null; type = type.BaseType)
                {
                    var field = type.GetField(name, Flags);
                    if (field != null) return field.GetValue(target);
                    var property = type.GetProperty(name, Flags);
                    if (property != null && property.GetIndexParameters().Length == 0)
                        return property.GetValue(target, null);
                }
            }
            throw new UiCommandException("unsupported_layout", "Missing character status member " + name);
        }

        private static bool TryFieldValue(object target, string name, out object value)
        {
            try { value = Field(target, name); return true; }
            catch { value = null; return false; }
        }

        private static IEnumerable<Delegate> EventDelegates(UnityEventBase unityEvent)
        {
            if (unityEvent == null) yield break;
            var calls = (IList)Field(Field(unityEvent, "m_Calls"), "m_RuntimeCalls");
            foreach (var call in calls)
            {
                if (call == null || call.GetType().FullName == null ||
                    !call.GetType().FullName.StartsWith("UnityEngine.Events.InvokableCall", StringComparison.Ordinal))
                    continue;
                var callback = Field(call, "Delegate") as Delegate;
                if (callback != null)
                    foreach (var item in callback.GetInvocationList()) yield return item;
            }
        }

        private static bool EventBinding(UnityEventBase unityEvent, object owner, string method)
        {
            return EventDelegates(unityEvent).Count(d =>
                object.ReferenceEquals(d.Target, owner) && d.Method.Name == method) == 1;
        }

        private static bool ClothingDetailBinding(Button button, object state, object group, int id, int row)
        {
            if (button == null) return false;
            var calls = EventDelegates(button.onClick).ToArray();
            var handlers = calls.Where(d => d.Method.Name == "<>m__0" && d.Target != null &&
                d.Target.GetType().FullName == "Studio.MPCharCtrl+ClothingDetailsInfo+<SetFunc>c__AnonStorey1").ToArray();
            if (handlers.Length != 1) return false;
            object outer;
            if (!TryFieldValue(handlers[0].Target, "<>f__ref$0", out outer)) return false;
            object idValue, rowValue, callbackValue;
            if (!TryFieldValue(outer, "_id", out idValue) ||
                !TryFieldValue(handlers[0].Target, "state", out rowValue) ||
                !TryFieldValue(outer, "_func", out callbackValue)) return false;
            var callback = callbackValue as Delegate;
            return Convert.ToInt32(idValue) == id && Convert.ToInt32(rowValue) == row &&
                callback != null && object.ReferenceEquals(callback.Target, state) &&
                callback.Method.Name == "OnClickClothingDetails" &&
                calls.Count(d => object.ReferenceEquals(d.Target, group) && d.Method.Name == "UpdateState") == 1;
        }

        private static bool AccessoryDetailBinding(Button button, object state, object group, int slot, int row)
        {
            if (button == null) return false;
            var handlers = EventDelegates(button.onClick).Where(d => d.Target != null &&
                d.Target.GetType().FullName == "Studio.MPCharCtrl+AccessoriesInfo+<Init>c__AnonStorey2" &&
                (d.Method.Name == "<>m__0" || d.Method.Name == "<>m__1")).ToArray();
            if (handlers.Length != 2 || !object.ReferenceEquals(handlers[0].Target, handlers[1].Target) ||
                handlers.Select(d => d.Method.Name).Distinct().Count() != 2) return false;
            object outer0, outer1, idValue, flagValue, rowValue, ownerValue, callbackValue;
            var target = handlers[0].Target;
            if (!TryFieldValue(target, "<>f__ref$0", out outer0) ||
                !TryFieldValue(target, "<>f__ref$1", out outer1) ||
                !TryFieldValue(outer1, "id", out idValue) ||
                !TryFieldValue(target, "flag", out flagValue) ||
                !TryFieldValue(target, "state", out rowValue) ||
                !TryFieldValue(outer0, "$this", out ownerValue) ||
                !TryFieldValue(outer0, "_func", out callbackValue)) return false;
            var callback = callbackValue as Delegate;
            return Convert.ToInt32(idValue) == slot && Convert.ToBoolean(flagValue) == (row == 0) &&
                Convert.ToInt32(rowValue) == row && object.ReferenceEquals(ownerValue, group) &&
                callback != null && object.ReferenceEquals(callback.Target, state) &&
                callback.Method.Name == "OnClickAccessories";
        }

        private static object ReviewedAccessoryVisibility(MPCharCtrl ctrl,UiCommand cmd,bool change)
        {
            var state=StateInfo(ctrl);var character=(OCIChar)Field(ctrl,"m_OCIChar");
            Require(cmd.row==0,"invalid_value","Use reviewed accessory slot 0");
            var info=character.charInfo;
            var parts=info.nowCoordinate.accessory.parts;
            var objects=MemberValue(info,"objAccessory") as GameObject[];
            var flags=(bool[])MemberValue(MemberValue(character,"charFileStatus"),"showAccessory");
            Require(parts!=null&&parts.Length==20&&objects!=null&&objects.Length==20&&flags.Length==20&&
                NativeAddUiAdapter.ReviewedSquareGlasses(parts[0])&&objects[0]!=null&&info.IsAccessory(0),
                "unsupported_object","Exact reviewed stock eyewear required");
            var obj=objects[0];var group=Field(state,"accessoriesInfo");var slots=Field(group,"slots") as Array;
            Require(slots!=null&&slots.Length==20,"unsupported_layout","Native accessory slots differ");
            var buttons=Field(slots.GetValue(0),"buttons") as Button[];
            Require(buttons!=null&&buttons.Length==2&&buttons.All(b=>b!=null),"unsupported_layout","Native accessory buttons differ");
            string key=character.objectInfo.dicKey+":0:123:0:"+obj.GetInstanceID();
            var before=flags.ToArray();
            if(change)
            {
                Require(cmd.itemKey==key&&cmd.value.HasValue&&cmd.number==(before[0]?1:0),"selection_mismatch","Confirm exact accessory identity and previous state");
                int target=cmd.value.Value?0:1;
                Require(buttons.Select((b,i)=>Enabled(b)&&b.onClick.GetPersistentEventCount()==0&&EventDelegates(b.onClick).Count()==2&&AccessoryDetailBinding(b,state,group,0,i)).All(x=>x)&&
                    Green(buttons[before[0]?0:1])&&!Green(buttons[before[0]?1:0]),"control_disabled","Exact active native accessory binding required");
                if(before[0]!=cmd.value.Value)buttons[target].onClick.Invoke();
                before[0]=cmd.value.Value;
                Require(flags.SequenceEqual(before)&&Green(buttons[target])&&!Green(buttons[1-target]),"unexpected_readback","Accessory model or selected button differs");
            }
            var renderers=obj.GetComponentsInChildren<Renderer>(true);
            return new{objectId=character.objectInfo.dicKey,slot=0,category=123,assetId=0,itemKey=key,visible=flags[0],active=obj.activeInHierarchy,
                rendererCount=renderers.Length,visibleRenderers=renderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy),
                rows=DetailButtonRows(buttons,(b,i)=>AccessoryDetailBinding(b,state,group,0,i))};
        }

        // Ordinary socks only; separate readback of native model, UI and actual renderers.
        private static object StockSockState(MPCharCtrl ctrl,UiCommand cmd,bool change)
        {
            var state=StateInfo(ctrl);var character=(OCIChar)Field(ctrl,"m_OCIChar");var info=character.charInfo;
            const int slot=6;
            var parts=info.nowCoordinate.clothes.parts;
            var objects=MemberValue(info,"objClothes") as GameObject[];
            var catalog=MemberValue(info,"infoClothes") as ListInfoBase[];
            var flags=MemberValue(MemberValue(character,"charFileStatus"),"clothesState") as byte[];
            Require(parts!=null&&parts.Length>slot&&objects!=null&&objects.Length>slot&&catalog!=null&&catalog.Length>slot&&flags!=null&&flags.Length>slot,
                "unsupported_layout","Native sock layout differs");
            var group=Field(state,"clothingDetailsInfo");var buttons=Field(Field(group,"socks"),"buttons") as Button[];
            Require(buttons!=null&&buttons.Length==2&&buttons.All(b=>b!=null),"unsupported_layout","Native sock buttons differ");
            var row=catalog[slot];var obj=objects[slot];
            string key=obj==null?null:character.objectInfo.dicKey+":6:"+parts[slot].id+":"+obj.GetInstanceID();
            var legal=Enumerable.Range(0,4).Where(x=>info.IsClothesStateType(slot,(byte)x)).ToArray();
            if(change)
            {
                Require(row!=null&&obj!=null&&info.IsClothes(slot)&&row.Id==parts[slot].id&&row.GetInfo(ChaListDefine.KeyType.MainAB)=="chara/co_socks_00.unity3d"&&
                    row.GetInfo(ChaListDefine.KeyType.MainManifest)=="abdata"&&
                    ((row.Id==15&&row.Name=="High Socks"&&row.GetInfo(ChaListDefine.KeyType.MainData)=="p_o_socks_high02")||
                     (row.Id==1&&row.Name=="Colored Cuff High Socks"&&row.GetInfo(ChaListDefine.KeyType.MainData)=="p_o_socks_high01")),
                    "unsupported_object","Exact reviewed ordinary stock socks required");
                Require(cmd.row.HasValue&&(cmd.row.Value==0||cmd.row.Value==1)&&legal.Length==2&&legal[0]==0&&legal.Contains((int)flags[slot]),"invalid_value","Use native sock button row 0 or 1 with two legal model states");
                Require(cmd.itemKey==key&&cmd.number==flags[slot],"selection_mismatch","Confirm exact sock identity and prior state");
                var before=flags.ToArray();int target=cmd.row.Value,previousRow=before[slot]==0?0:1,expected=legal[target];
                Require(buttons.Select((b,i)=>Enabled(b)&&b.onClick.GetPersistentEventCount()==0&&EventDelegates(b.onClick).Count()==2&&ClothingDetailBinding(b,state,group,slot,i)).All(x=>x)&&
                    Green(buttons[previousRow])&&!Green(buttons[1-previousRow]),"control_disabled","Exact active native sock binding required");
                if(before[slot]!=expected)buttons[target].onClick.Invoke();
                before[slot]=(byte)expected;
                Require(flags.SequenceEqual(before)&&Green(buttons[target])&&!Green(buttons[1-target]),"unexpected_readback","Native sock state or other model flags differ");
            }
            var renderers=obj==null?new Renderer[0]:obj.GetComponentsInChildren<Renderer>(true);
            return new{objectId=character.objectInfo.dicKey,slot,itemKey=key,assetId=parts[slot].id,current=flags[slot],legalStates=legal,exists=obj!=null&&info.IsClothes(slot),
                name=row==null?null:row.Name,bundle=row==null?null:row.GetInfo(ChaListDefine.KeyType.MainAB),asset=row==null?null:row.GetInfo(ChaListDefine.KeyType.MainData),
                manifest=row==null?null:row.GetInfo(ChaListDefine.KeyType.MainManifest),catalogId=row==null?(int?)null:row.Id,
                rendererCount=renderers.Length,visibleRenderers=renderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy),
                rows=DetailButtonRows(buttons,(b,i)=>ClothingDetailBinding(b,state,group,slot,i))};
        }

        private static bool LiquidDetailBinding(Button button, object state, object group, string part, int row)
        {
            if (button == null) return false;
            var handlers = EventDelegates(button.onClick).Where(d => d.Target != null &&
                d.Target.GetType().FullName == "Studio.MPCharCtrl+LiquidInfo+<SetFunc>c__AnonStorey1" &&
                (d.Method.Name == "<>m__0" || d.Method.Name == "<>m__1")).ToArray();
            if (handlers.Length != 2 || !object.ReferenceEquals(handlers[0].Target, handlers[1].Target) ||
                handlers.Select(d => d.Method.Name).Distinct().Count() != 2) return false;
            object outer, partValue, infoValue, callbackValue, rowValue;
            var target = handlers[0].Target;
            if (!TryFieldValue(target, "<>f__ref$0", out outer) ||
                !TryFieldValue(outer, "_parts", out partValue) ||
                !TryFieldValue(outer, "_info", out infoValue) ||
                !TryFieldValue(outer, "_func", out callbackValue) ||
                !TryFieldValue(target, "state", out rowValue)) return false;
            var callback = callbackValue as Delegate;
            return Convert.ToString(partValue) == part && object.ReferenceEquals(infoValue, group) &&
                Convert.ToInt32(rowValue) == row && callback != null &&
                object.ReferenceEquals(callback.Target, state) && callback.Method.Name == "OnClickLiquid";
        }

        private static object DetailButtonRows(Button[] buttons, Func<Button, int, bool> binding)
        {
            return buttons.Select((button, row) => new
            {
                row,
                active = button != null && button.gameObject.activeInHierarchy,
                enabled = Enabled(button),
                selected = Green(button),
                bound = binding(button, row)
            }).ToArray();
        }

        private static bool TearsBinding(Button button, object state, object other, object group, int row)
        {
            if (button == null) return false;
            var handlers = EventDelegates(button.onClick).Where(d => d.Target != null &&
                d.Target.GetType().FullName == "Studio.MPCharCtrl+OtherInfo+<SetTearsFunc>c__AnonStorey1" &&
                (d.Method.Name == "<>m__0" || d.Method.Name == "<>m__1")).ToArray();
            if (handlers.Length != 2 || !object.ReferenceEquals(handlers[0].Target, handlers[1].Target) ||
                handlers.Select(d => d.Method.Name).Distinct().Count() != 2) return false;
            object outer, ownerValue, callbackValue, rowValue;
            var target = handlers[0].Target;
            if (!TryFieldValue(target, "<>f__ref$0", out outer) ||
                !TryFieldValue(outer, "$this", out ownerValue) ||
                !TryFieldValue(outer, "_func", out callbackValue) ||
                !TryFieldValue(target, "state", out rowValue)) return false;
            var callback = callbackValue as Delegate;
            return object.ReferenceEquals(ownerValue, other) &&
                object.ReferenceEquals(Field(other, "tears"), group) &&
                Convert.ToInt32(rowValue) == row && callback != null &&
                object.ReferenceEquals(callback.Target, state) && callback.Method.Name == "OnClickTears";
        }

        private static object DetailTears(object state, object other, OCIChar character)
        {
            var info = MemberValue(other, "tears");
            var root = MemberValue(info, "root") as GameObject;
            var buttons = MemberValue(info, "buttons") as Button[];
            Require(buttons != null && buttons.Length > 0 && buttons.All(b => b != null),
                "unsupported_layout", "Native tears button inventory differs");
            var value = Convert.ToInt32(InvokeDetailGetter(character, "GetTearsLv"));
            return new
            {
                id = "tears",
                active = root != null && root.activeInHierarchy,
                value,
                modelValue = value,
                rows = DetailButtonRows(buttons, (button, row) => TearsBinding(button, state, other, info, row))
            };
        }

        private static object SetTearsLevel(MPCharCtrl ctrl, UiCommand cmd)
        {
            var state = StateInfo(ctrl);
            var other = Field(state, "otherInfo");
            var character = (OCIChar)Field(ctrl, "m_OCIChar");
            var info = MemberValue(other, "tears");
            var buttons = MemberValue(info, "buttons") as Button[];
            Require(buttons != null && cmd.row.HasValue && cmd.row.Value >= 0 && cmd.row.Value < buttons.Length,
                "invalid_value", "Tears level row is outside the native button range");
            var row = cmd.row.Value;
            var button = buttons[row];
            Require(button != null && button.gameObject.activeInHierarchy && Enabled(button),
                "control_disabled", "Native tears level button is not enabled");
            Require(TearsBinding(button, state, other, info, row),
                "unsupported_layout", "Native tears level callback binding differs");
            button.onClick.Invoke();
            return DetailTears(state, other, character);
        }
        private static object SetCheekRate(MPCharCtrl ctrl, UiCommand cmd)
        {
            var state = StateInfo(ctrl);
            var other = Field(state, "otherInfo");
            var character = (OCIChar)Field(ctrl, "m_OCIChar");
            var info = MemberValue(other, "cheek");
            var slider = MemberValue(info, "slider") as Slider;
            Require(slider != null && slider.gameObject.activeInHierarchy && slider.interactable &&
                EventBinding(slider.onValueChanged, state, "OnValueChangedCheek"),
                "control_disabled", "Native cheek slider unavailable or binding differs");
            var current = Convert.ToSingle(DetailFloatValue(character, "cheek"));
            Require(cmd.number.HasValue && Math.Abs(cmd.number.Value - current) <= 0.00001 &&
                Math.Abs(slider.value - current) <= 0.00001,
                "selection_mismatch", "Use the current model and slider value");
            Require(cmd.destination.HasValue && !double.IsNaN(cmd.destination.Value) &&
                !double.IsInfinity(cmd.destination.Value) && cmd.destination.Value >= slider.minValue &&
                cmd.destination.Value <= slider.maxValue,
                "invalid_value", "Cheek rate is outside the native slider range");
            var desired = (float)cmd.destination.Value;
            if (Math.Abs(current - desired) > 0.00001f) slider.value = desired;
            Require(Math.Abs(slider.value - desired) <= 0.00001f &&
                Math.Abs(Convert.ToSingle(DetailFloatValue(character, "cheek")) - desired) <= 0.00001f,
                "unexpected_readback", "Native cheek slider or model value differs");
            return DetailSlider(state, other, character, "cheek", "OnValueChangedCheek");
        }

        private static object DetailSlider(object state, object other, OCIChar character, string name, string callback)
        {
            var info = MemberValue(other, name);
            var root = MemberValue(info, "root") as GameObject;
            var slider = MemberValue(info, "slider") as Slider;
            Require(slider != null, "unsupported_layout", "Missing native status slider " + name + " on " + info.GetType().FullName);
            var model = DetailFloatValue(character, name);
            return new
            {
                id = name,
                active = root != null && root.activeInHierarchy && slider.gameObject.activeInHierarchy,
                enabled = slider.gameObject.activeInHierarchy && slider.interactable,
                value = slider.value,
                modelValue = model,
                writable = name != "skin",
                min = slider.minValue,
                max = slider.maxValue,
                bound = EventBinding(slider.onValueChanged, state, callback)
            };
        }

        private static object DetailToggle(object state, object other, OCIChar character, string name, string callback)
        {
            var info = MemberValue(other, name);
            var root = MemberValue(info, "root") as GameObject;
            var toggle = MemberValue(info, "toggle") as Toggle;
            Require(toggle != null, "unsupported_layout", "Missing native status toggle " + name + " on " + info.GetType().FullName);
            return new
            {
                id = name,
                active = root != null && root.activeInHierarchy && toggle.gameObject.activeInHierarchy,
                enabled = toggle.gameObject.activeInHierarchy && toggle.interactable,
                value = toggle.isOn,
                modelValue = DetailBoolValue(character, name),
                bound = EventBinding(toggle.onValueChanged, state, callback)
            };
        }

        private static object DetailFloatValue(OCIChar character, string name)
        {
            switch (name)
            {
                case "cheek": return Convert.ToSingle(InvokeDetailGetter(character, "GetHohoAkaRate"));
                case "nipple": return Convert.ToSingle(MemberValue(MemberValue(character, "oiCharInfo"), "nipple"));
                case "skin": return null;
                case "sonLen": return Convert.ToSingle(InvokeDetailGetter(character, "GetSonLength"));
                default: throw new UiCommandException("invalid_value", "Unknown native status slider");
            }
        }

        private static bool DetailBoolValue(OCIChar character, string name)
        {
            switch (name)
            {
                case "single": return Convert.ToBoolean(InvokeDetailGetter(character, "GetVisibleSimple"));
                case "son": return Convert.ToBoolean(MemberValue(MemberValue(character, "oiCharInfo"), "visibleSon"));
                default: throw new UiCommandException("invalid_value", "Unknown native status toggle");
            }
        }

        private static object InvokeDetailGetter(OCIChar character, string name)
        {
            var method = character.GetType().GetMethod(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            Require(method != null, "unsupported_layout", "Missing native status getter " + name);
            return method.Invoke(character, null);
        }

        private static int DetailLiquidValue(OCIChar character, string part)
        {
            var index = Array.IndexOf(DetailLiquidParts, part);
            Require(index >= 0, "invalid_value", "Unknown native liquid part " + part);
            var method = character.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.Name == "GetSiruFlags" && m.GetParameters().Length == 1 &&
                    m.GetParameters()[0].ParameterType.IsEnum &&
                    m.GetParameters()[0].ParameterType.Name == "SiruParts")
                .OrderByDescending(m => m.DeclaringType == character.GetType())
                .FirstOrDefault();
            Require(method != null, "unsupported_layout", "Missing native SiruParts state getter");
            // ChaFileDefine.SiruParts order is verified against MPCharCtrl.LiquidInfo.SetFunc:
            // SiruKao, SiruFrontTop, SiruFrontBot, SiruBackTop, SiruBackBot.
            var enumType = method.GetParameters()[0].ParameterType;
            var value = Enum.ToObject(enumType, index);
            Require(Enum.IsDefined(enumType, value), "unsupported_layout",
                "Native SiruParts enum does not expose expected ordinal " + index);
            return Convert.ToInt32(method.Invoke(character, new[] { value }));
        }

        private static object DetailColor(Color color)
        {
            return new { r = color.r, g = color.g, b = color.b, a = color.a };
        }        private static object DetailsState(MPCharCtrl ctrl)
        {
            var state = StateInfo(ctrl);
            var character = (OCIChar)Field(ctrl, "m_OCIChar");
            var file = MemberValue(character, "charFileStatus");
            var clothesState = MemberValue(file, "clothesState") as Array;
            var showAccessory = MemberValue(file, "showAccessory") as Array;
            Require(clothesState != null && clothesState.Length >= DetailClothingNames.Length &&
                showAccessory != null && showAccessory.Length >= 20,
                "unsupported_layout", "Native character status model arrays differ");

            var clothing = Field(state, "clothingDetailsInfo");
            var clothingItems = new List<object>();
            for (int i = 0; i < DetailClothingNames.Length; i++)
            {
                var name = DetailClothingNames[i];
                var info = Field(clothing, name);
                var buttons = Field(info, "buttons") as Button[];
                Require(buttons != null && buttons.Length > 0, "unsupported_layout", "Missing native clothing buttons " + name);
                var root = MemberValue(info, "root") as GameObject;
                var current = Convert.ToInt32(clothesState.GetValue(i));
                clothingItems.Add(new
                {
                    id = name,
                    index = i,
                    active = root != null && root.activeInHierarchy,
                    current,
                    rows = DetailButtonRows(buttons, (button, row) => ClothingDetailBinding(button, state, clothing, i, row))
                });
            }

            var accessories = Field(state, "accessoriesInfo");
            var slots = Field(accessories, "slots") as Array;
            Require(slots != null && slots.Length == showAccessory.Length,
                "unsupported_layout", "Native accessory slot inventory differs");
            var accessoryItems = new List<object>();
            for (int i = 0; i < slots.Length; i++)
            {
                var info = slots.GetValue(i);
                var buttons = Field(info, "buttons") as Button[];
                Require(buttons != null && buttons.Length == 2, "unsupported_layout", "Native accessory button layout differs");
                var root = MemberValue(info, "root") as GameObject;
                var visible = Convert.ToBoolean(showAccessory.GetValue(i));
                accessoryItems.Add(new
                {
                    slot = i,
                    active = root != null && root.activeInHierarchy,
                    exists = buttons.Any(b => b != null && b.gameObject.activeInHierarchy),
                    visible,
                    rows = DetailButtonRows(buttons, (button, row) => AccessoryDetailBinding(button, state, accessories, i, row))
                });
            }

            var liquid = Field(state, "liquidInfo");
            var liquidItems = new List<object>();
            for (int i = 0; i < DetailLiquidNames.Length; i++)
            {
                var name = DetailLiquidNames[i];
                var info = Field(liquid, name);
                var buttons = Field(info, "buttons") as Button[];
                Require(buttons != null && buttons.Length > 0 && buttons.All(b => b != null), "unsupported_layout", "Native liquid button layout differs");
                var root = MemberValue(info, "root") as GameObject;
                liquidItems.Add(new
                {
                    id = name,
                    part = DetailLiquidParts[i],
                    active = root != null && root.activeInHierarchy,
                    current = DetailLiquidValue(character, DetailLiquidParts[i]),
                    rows = DetailButtonRows(buttons, (button, row) => LiquidDetailBinding(button, state, liquid, DetailLiquidParts[i], row))
                });
            }

            var other = Field(state, "otherInfo");
            var colorInfo = Field(other, "color");
            var colorButtons = Field(colorInfo, "buttons") as Button[];
            Require(colorButtons != null && colorButtons.Length > 0 && colorButtons[0] != null,
                "unsupported_layout", "Native simple-color button missing");
            var colorButton = colorButtons[0];
            var modelColor = (Color)MemberValue(MemberValue(character, "oiCharInfo"), "simpleColor");
            var cosState = Field(state, "buttonCosState") as Button[];
            Require(cosState != null && cosState.Length == 3, "unsupported_layout", "Native clothing-state buttons differ");

            return new
            {
                objectId = character.objectInfo.dicKey,
                cosState = DetailButtonRows(cosState, (button, row) => EventBinding(button == null ? null : button.onClick, state, "<Init>m__" + row)),
                clothing = clothingItems.ToArray(),
                accessories = accessoryItems.ToArray(),
                liquid = liquidItems.ToArray(),
                other = new
                {
                    tears = DetailTears(state, other, character),
                    sliders = new[]
                    {
                        DetailSlider(state, other, character, "cheek", "OnValueChangedCheek"),
                        DetailSlider(state, other, character, "nipple", "OnValueChangedNipple"),
                        DetailSlider(state, other, character, "skin", "OnValueChangedSkin"),
                        DetailSlider(state, other, character, "sonLen", "OnValueChangedSonLength")
                    },
                    toggles = new[]
                    {
                        DetailToggle(state, other, character, "single", "OnValueChangedSimple"),
                        DetailToggle(state, other, character, "son", "OnValueChangedSon")
                    },
                    simpleColor = new
                    {
                        active = colorButton.gameObject.activeInHierarchy,
                        enabled = Enabled(colorButton),
                        ui = DetailColor(colorButton.image.color),
                        model = DetailColor(modelColor),
                        bound = EventBinding(colorButton.onClick, state, "OnClickSimpleColor")
                    }
                }
            };
        }
#endif
    }
}