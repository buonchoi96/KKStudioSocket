using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal interface IUiAdapter
    {
        string Id { get; }
        object Describe();
        object Execute(UiCommand cmd);
    }
    internal sealed class UiCommandException : Exception
    {
        internal string Code { get; private set; }
        internal UiCommandException(string code, string message) : base(message) { Code = code; }
    }

    // Fixed, version-checked reflection surface; never accept arbitrary member names from clients.
    internal sealed partial class ConfigurationManagerUiAdapter : IUiAdapter
    {
        private const string Guid = "com.bepis.bepinex.configurationmanager";
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly string[] Actions = { "state", "open", "close", "search", "filter", "debug", "groups", "collapse", "collapseAll", "settings", "getBoolean", "setBoolean", "resetBoolean", "getScalar", "setScalar", "resetScalar", "getShortcut", "setShortcut", "clearShortcut", "resetShortcut", "getFlags", "setFlags", "resetFlags", "getString", "setString", "resetString", "scrollState", "setScroll", "windowGeometry", "moveWindow" };
        public string Id { get { return "configurationManager"; } }

        private static BaseUnityPlugin Manager()
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "Configuration Manager is not loaded");
            var m = info.Instance;
            if (m.GetType().FullName != "ConfigurationManager.ConfigurationManager" || info.Metadata.Version.Major != 19 || info.Metadata.Version.Minor != 1)
                throw new UiCommandException("unsupported_version", "Expected Configuration Manager 19.1");
            if (!m.enabled) throw new UiCommandException("plugin_disabled", "Configuration Manager is disabled");
            return m;
        }
        public object Describe()
        {
            try
            {
                var m = Manager();
                Property(m, "DisplayingWindow"); Property(m, "SearchString");
                Field(m, "_filteredSetings"); Field(m, "_showSettings"); Field(m, "_showKeybinds"); Field(m, "_showAdvanced");
                Method(m, "BuildFilteredSettingList", Type.EmptyTypes);
                Field(m, "_showDebug"); Field(m, "_pluginConfigCollapsedDefault"); Field(m, "_tipsPluginHeaderWasClicked");
                Method(m, "BuildSettingList", Type.EmptyTypes);
                return new { id = Id, guid = Guid, available = true, actions = Actions };
            }
            catch (UiCommandException e) { return new { id = Id, guid = Guid, available = false, code = e.Code }; }
        }
        public object Execute(UiCommand cmd)
        {
            var m = Manager();
            switch (cmd.action)
            {
                case "state": return State(m);
                case "open": Write(m, "DisplayingWindow", true); return State(m);
                case "close": StopScrollObservation(); StopGeometryObservation(); Write(m, "DisplayingWindow", false); return State(m);
            }
            if (!IsOpen(m)) throw new UiCommandException("window_closed", "Open the window first");
            switch (cmd.action)
            {
                case "windowGeometry": return GeometryState(m);
                case "moveWindow": return MoveWindow(m, cmd.vector);
                case "scrollState": return ScrollState(m, null);
                case "setScroll":
                    if (!cmd.number.HasValue) throw new UiCommandException("invalid_value", "Expected scroll position");
                    return ScrollState(m, cmd.number);
                case "search":
                    if (cmd.search == null || cmd.search.Length > 256)
                        throw new UiCommandException("invalid_search", "search must be a string of at most 256 characters");
                    Write(m, "SearchString", cmd.search);
                    return State(m);
                case "filter": return ChangeFilter(m, cmd);
                case "debug": return ChangeDebug(m, cmd);
                case "collapseAll": return CollapseAll(m, cmd);
                case "groups":
                    var groups = AllGroups(m);
                    if (!string.IsNullOrEmpty(cmd.guid)) groups = groups.Where(g => Info(g).GUID == cmd.guid).ToList();
                    return Page(groups.Count, cmd.offset, groups.Skip(cmd.offset).Take(cmd.limit).Select(g => DescribeGroup(g, Search(m).Length != 0)).ToArray());
                case "collapse":
                    if (Search(m).Length != 0) throw new UiCommandException("control_disabled", "Clear search before collapsing a group");
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "value must be a boolean");
                    var group = Group(m, cmd.guid);
                    Write(group, "Collapsed", cmd.value.Value);
                    return DescribeGroup(group, false);
                case "settings":
                    var entries = VisibleEntries(m, cmd.guid);
                    return Page(entries.Count, cmd.offset, entries.Skip(cmd.offset).Take(cmd.limit).Select(s=>DescribeSetting(s,cmd.guid)).ToArray());
                case "getBoolean": case "setBoolean": case "resetBoolean": return BooleanSetting(m, cmd);
                case "getScalar": case "setScalar": case "resetScalar": return ScalarSetting(m, cmd);
                case "getShortcut": case "setShortcut": case "clearShortcut": case "resetShortcut": return ShortcutSetting(m,cmd);
                case "getFlags": case "setFlags": case "resetFlags": return FlagSetting(m,cmd);
                case "getString": case "setString": case "resetString": return StringSetting(m,cmd);
                default: throw new UiCommandException("unknown_action", "Unsupported action");
            }
        }
        private static bool IsOpen(object m) { return (bool)Read(m, "DisplayingWindow"); }
        private static string Search(object m) { return (string)Read(m, "SearchString") ?? ""; }
        private static ConfigEntry<bool> Filter(object m, string name)
        {
            var entry = Field(m, name).GetValue(m) as ConfigEntry<bool>;
            if (entry == null) throw new UiCommandException("unsupported_layout", "Expected boolean filter");
            return entry;
        }
        private static object State(object m)
        {
            bool open = IsOpen(m);
            string search = Search(m);
            return new { open, search, normal = Filter(m, "_showSettings").Value, shortcuts = Filter(m, "_showKeybinds").Value,
                advanced = Filter(m, "_showAdvanced").Value, debug = (bool)Field(m, "_showDebug").GetValue(m), collapsedDefault = Filter(m, "_pluginConfigCollapsedDefault").Value, filtersEnabled = search.Length == 0, groups = open ? AllGroups(m).Count : 0 };
        }
        private static object ChangeFilter(object m, UiCommand cmd)
        {
            if (Search(m).Length != 0) throw new UiCommandException("control_disabled", "Clear search before changing filters");
            if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "value must be a boolean");
            string field;
            switch (cmd.filter)
            {
                case "normal": field = "_showSettings"; break;
                case "shortcuts": field = "_showKeybinds"; break;
                case "advanced": field = "_showAdvanced"; break;
                default: throw new UiCommandException("invalid_filter", "Use normal, shortcuts or advanced");
            }
            var entry = Filter(m, field);
            if (entry.Value != cmd.value.Value)
            {
                entry.Value = cmd.value.Value;
                Invoke(m, "BuildFilteredSettingList", Type.EmptyTypes, new object[0]);
            }
            return State(m);
        }
        private static object ChangeDebug(object m, UiCommand cmd)
        {
            if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "value must be a boolean");
            var field = Field(m, "_showDebug");
            if ((bool)field.GetValue(m) != cmd.value.Value)
            {
                field.SetValue(m, cmd.value.Value);
                Invoke(m, "BuildSettingList", Type.EmptyTypes, new object[0]);
            }
            return State(m);
        }
        private static object CollapseAll(object m, UiCommand cmd)
        {
            if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "value must be a boolean");
            // Mirror the header button: the stored default and each currently filtered group change together.
            Filter(m, "_pluginConfigCollapsedDefault").Value = cmd.value.Value;
            foreach (var group in AllGroups(m)) Write(group, "Collapsed", cmd.value.Value);
            Field(m, "_tipsPluginHeaderWasClicked").SetValue(m, true);
            return State(m);
        }
        private static List<object> Objects(object collection)
        {
            var seq = collection as IEnumerable;
            if (seq == null) throw new UiCommandException("unsupported_layout", "Expected UI collection");
            return seq.Cast<object>().ToList();
        }
        private static List<object> AllGroups(object m) { return Objects(Field(m, "_filteredSetings").GetValue(m)); }
        private static BepInPlugin Info(object g) { return (BepInPlugin)Field(g, "Info").GetValue(g); }
        private static List<object> Categories(object g) { return Objects(Field(g, "Categories").GetValue(g)); }
        private static List<object> Entries(object c) { return Objects(Field(c, "Settings").GetValue(c)); }
        private static bool Collapsed(object g) { return (bool)Read(g, "Collapsed"); }
        private static object Group(object m, string guid)
        {
            if (string.IsNullOrEmpty(guid)) throw new UiCommandException("invalid_guid", "Specify the group GUID");
            var matches = AllGroups(m).Where(g => Info(g).GUID == guid).ToList();
            if (matches.Count != 1) throw new UiCommandException("group_not_visible", "Expected one visible matching group");
            return matches[0];
        }
        private static object DescribeGroup(object g, bool searching)
        {
            var info = Info(g);
            return new { guid = info.GUID, name = info.Name, collapsed = !searching && Collapsed(g), settings = Categories(g).Sum(c => Entries(c).Count) };
        }
        private static object Page(int total, int offset, object[] items)
        {
            int? next = offset < total && items.Length < total - offset ? (int?)(offset + items.Length) : null;
            return new { total, offset, nextOffset = next, items };
        }
        private static List<object> VisibleEntries(object m, string guid)
        {
            var g = Group(m, guid);
            if (Search(m).Length == 0 && Collapsed(g)) throw new UiCommandException("group_collapsed", "Expand the group first");
            return Categories(g).SelectMany(Entries).ToList();
        }
        private static bool BooleanWritable(object s)
        {
            return (Type)Read(s, "SettingType") == typeof(bool) && !object.Equals(Read(s, "ReadOnly"), true)
                && Read(s, "CustomDrawer") == null && Read(s, "CustomHotkeyDrawer") == null;
        }
        private static object DescribeSetting(object s,string guid)
        {
            return new { category = (string)Read(s, "Category"), name = (string)Read(s, "DispName"),
                kind = ((Type)Read(s, "SettingType")).Name, booleanWritable = BooleanWritable(s), scalarWritable = ScalarKind((Type)Read(s, "SettingType")) != null && Ordinary(s), shortcutWritable=ShortcutWritable(s), flagsWritable=FlagsWritable(s), stringWritable=StringWritable(s,guid) };
        }
        private static string ScalarKind(Type t)
        {
            if (t == typeof(int) || t == typeof(float) || t == typeof(double)) return "number";
            if (t.IsEnum && t.FullName != "UnityEngine.KeyCode" && !t.IsDefined(typeof(FlagsAttribute), false)) return "enum";
            return null;
        }
        private static bool Ordinary(object s)
        {
            return !object.Equals(Read(s, "ReadOnly"), true) && Read(s, "CustomDrawer") == null
                && Read(s, "CustomHotkeyDrawer") == null;
        }
        private static object FindSetting(object m, UiCommand cmd)
        {
            if (cmd.category == null || string.IsNullOrEmpty(cmd.name)) throw new UiCommandException("invalid_setting", "Specify category and name");
            var matches = VisibleEntries(m, cmd.guid).Where(candidate => (string)Read(candidate, "Category") == cmd.category
                && (string)Read(candidate, "DispName") == cmd.name).ToList();
            if (matches.Count != 1) throw new UiCommandException("setting_not_unique", "Expected one visible setting");
            return matches[0];
        }
        private static bool ShortcutWritable(object s)
        {
            return (Type)Read(s,"SettingType")==typeof(KeyboardShortcut)&&Ordinary(s)&&
                Read(s,"AcceptableValues")==null;
        }
        private static KeyboardShortcut ParseShortcut(string text)
        {
            // Use the native constructor only after strict validation. Native Deserialize
            // logs errors and substitutes Empty for malformed input, unsuitable for mutation.
            if(string.IsNullOrEmpty(text)||text.Length>128)
                throw new UiCommandException("invalid_value","Expected named main key and optional modifiers");
            var names=text.Split('+').Select(v=>v.Trim()).ToArray();
            if(names.Length<1||names.Length>5||names.Any(v=>!Enum.GetNames(typeof(KeyCode)).Contains(v)))
                throw new UiCommandException("invalid_value","Expected exact named KeyCode values");
            var keys=names.Select(v=>(KeyCode)Enum.Parse(typeof(KeyCode),v,false)).ToArray();
            if(keys.Any(k=>k==KeyCode.None||k==KeyCode.Mouse0)||keys.Distinct().Count()!=keys.Length||
                keys.Skip(1).Any(k=>!new[]{KeyCode.LeftShift,KeyCode.RightShift,KeyCode.LeftControl,KeyCode.RightControl,KeyCode.LeftAlt,KeyCode.RightAlt}.Contains(k)))
                throw new UiCommandException("invalid_value","Use distinct keys and Shift/Control/Alt modifiers; clear separately");
            // Bound the input to ordinary keyboard keys, excluding mouse/joystick codes.
            if((int)keys[0]>= (int)KeyCode.Mouse0)
                throw new UiCommandException("invalid_value","Expected an ordinary keyboard main key");
            return new KeyboardShortcut(keys[0],keys.Skip(1).ToArray());
        }
        private static FieldInfo ShortcutCaptureField(object m)
        {
            var drawer=m.GetType().Assembly.GetType("ConfigurationManager.SettingFieldDrawer");
            var field=drawer==null?null:drawer.GetField("_currentKeyboardShortcutToSet",BindingFlags.Static|BindingFlags.NonPublic);
            if(field==null||field.FieldType.FullName!="ConfigurationManager.SettingEntryBase")
                throw new UiCommandException("unsupported_layout","Native keyboard capture field unavailable");
            return field;
        }
        private static object ShortcutValue(KeyboardShortcut value)
        {
            return new { mainKey=value.MainKey.ToString(), modifiers=value.Modifiers.Select(k=>k.ToString()).ToArray(),
                serialized=value.Serialize(), display=value.ToString() };
        }
        private static object ShortcutSetting(object m,UiCommand cmd)
        {
            var s=FindSetting(m,cmd);
            if((Type)Read(s,"SettingType")!=typeof(KeyboardShortcut))
                throw new UiCommandException("unsupported_setting_type","Expected native KeyboardShortcut");
            if(!ShortcutWritable(s))throw new UiCommandException("control_disabled","Read-only, list or custom-drawn shortcut");
            var capture=ShortcutCaptureField(m);
            var def=Read(s,"DefaultValue");
            if(cmd.action!="getShortcut")
            {
                if(capture.GetValue(null)!=null)
                    throw new UiCommandException("control_disabled","Cancel native keyboard capture first");
                KeyboardShortcut wanted;
                if(cmd.action=="clearShortcut")wanted=KeyboardShortcut.Empty;
                else if(cmd.action=="resetShortcut")
                {
                    if((bool)Read(s,"HideDefaultButton")||!(def is KeyboardShortcut))
                        throw new UiCommandException("control_disabled","No native shortcut reset available");
                    wanted=(KeyboardShortcut)def;
                }
                else wanted=ParseShortcut(cmd.option);
                Invoke(s,"Set",new[]{typeof(object)},new object[]{wanted});
                if(!wanted.Equals(Invoke(s,"Get",Type.EmptyTypes,new object[0])))
                    throw new UiCommandException("unexpected_readback","Native shortcut setter did not retain requested keys");
            }
            var actual=Invoke(s,"Get",Type.EmptyTypes,new object[0]);
            if(!(actual is KeyboardShortcut))throw new UiCommandException("unexpected_readback","Native shortcut type mismatch");
            return new {guid=cmd.guid,category=cmd.category,name=cmd.name,value=ShortcutValue((KeyboardShortcut)actual),
                defaultValue=def is KeyboardShortcut?ShortcutValue((KeyboardShortcut)def):null,
                capturing=ReferenceEquals(capture.GetValue(null),s),captureActive=capture.GetValue(null)!=null};
        }
        private static bool FlagsWritable(object s)
        {
            var t=(Type)Read(s,"SettingType");
            return t.IsEnum&&t.IsDefined(typeof(FlagsAttribute),false)&&
                Enum.GetUnderlyingType(t)==typeof(int)&&Ordinary(s)&&Read(s,"AcceptableValues")==null&&
                Enum.GetValues(t).Cast<object>().All(v=>Convert.ToInt32(v)>=0);
        }
        private static object FlagSetting(object m,UiCommand cmd)
        {
            var s=FindSetting(m,cmd);
            var t=(Type)Read(s,"SettingType");
            if(!t.IsEnum||!t.IsDefined(typeof(FlagsAttribute),false))
                throw new UiCommandException("unsupported_setting_type","Expected a flags enum");
            if(!FlagsWritable(s))throw new UiCommandException("control_disabled","Unsupported flags width, range or custom drawer");
            var names=Enum.GetNames(t);
            int mask=Enum.GetValues(t).Cast<object>().Aggregate(0,(a,b)=>a|Convert.ToInt32(b));
            var def=Read(s,"DefaultValue");
            if(cmd.action!="getFlags")
            {
                object wanted;
                if(cmd.action=="resetFlags")
                {
                    if((bool)Read(s,"HideDefaultButton")||def==null||def.GetType()!=t)
                        throw new UiCommandException("control_disabled","No native flags reset available");
                    wanted=def;
                }
                else
                {
                    if(cmd.option==null||cmd.option.Length>256||cmd.number.HasValue)
                        throw new UiCommandException("invalid_value","Expected comma-separated exact flag names");
                    var parts=cmd.option.Split(',').Select(v=>v.Trim()).ToArray();
                    if(parts.Length<1||parts.Length>32||parts.Distinct(StringComparer.Ordinal).Count()!=parts.Length||parts.Any(v=>!names.Contains(v)))
                        throw new UiCommandException("invalid_value","Expected distinct named flags");
                    var bits=parts.Select(v=>Convert.ToInt32(Enum.Parse(t,v,false))).ToArray();
                    if(bits.Length>1&&bits.Any(v=>v==0))
                        throw new UiCommandException("invalid_value","Zero flag must be used alone");
                    wanted=Enum.ToObject(t,bits.Aggregate(0,(a,b)=>a|b));
                }
                if((Convert.ToInt32(wanted)&~mask)!=0)
                    throw new UiCommandException("invalid_value","Undefined native flag bits");
                Invoke(s,"Set",new[]{typeof(object)},new[]{wanted});
                if(!object.Equals(wanted,Invoke(s,"Get",Type.EmptyTypes,new object[0])))
                    throw new UiCommandException("unexpected_readback","Native flags setter mismatch");
            }
            var actual=Invoke(s,"Get",Type.EmptyTypes,new object[0]);
            if(actual==null||actual.GetType()!=t||(Convert.ToInt32(actual)&~mask)!=0)
                throw new UiCommandException("unexpected_readback","Unexpected native flags value");
            return new {guid=cmd.guid,category=cmd.category,name=cmd.name,value=actual.ToString(),
                mask=Convert.ToInt32(actual),defaultValue=def==null?null:def.ToString(),
                options=names.Select(n=>new {name=n,mask=Convert.ToInt32(Enum.Parse(t,n,false))}).ToArray()};
        }
        private static bool StringWritable(object s,string guid)
        {
            // Do not expose arbitrary string settings, paths, credentials or custom drawers.
            // The only currently established ordinary text fixture is a filename tag.
            return guid=="com.bepis.bepinex.screenshotmanager"&&
                (string)Read(s,"Category")=="General"&&(string)Read(s,"DispName")=="Filename prefix"&&
                (Type)Read(s,"SettingType")==typeof(string)&&Ordinary(s)&&Read(s,"AcceptableValues")==null;
        }
        private static bool ValidPrefix(string v)
        {
            return v!=null&&v.Length<=64&&v.All(c=>(c>='a'&&c<='z')||(c>='A'&&c<='Z')||
                (c>='0'&&c<='9')||c=='_'||c=='-');
        }
        private static object StringSetting(object m,UiCommand cmd)
        {
            var s=FindSetting(m,cmd);
            if((Type)Read(s,"SettingType")!=typeof(string))
                throw new UiCommandException("unsupported_setting_type","Expected a string");
            if(!StringWritable(s,cmd.guid))
                throw new UiCommandException("control_disabled","String setting is outside the verified ordinary text scope");
            var actual=Invoke(s,"Get",Type.EmptyTypes,new object[0]) as string;
            var def=Read(s,"DefaultValue") as string;
            if(!ValidPrefix(actual)||!ValidPrefix(def))
                throw new UiCommandException("control_disabled","Existing text cannot be safely round-tripped");
            if(cmd.action!="getString")
            {
                if(cmd.action=="resetString"&&(bool)Read(s,"HideDefaultButton"))
                    throw new UiCommandException("control_disabled","No native string reset available");
                var wanted=cmd.action=="resetString"?def:cmd.option;
                if(!ValidPrefix(wanted))throw new UiCommandException("invalid_value","Use at most 64 ASCII letters, digits, underscores or hyphens");
                Invoke(s,"Set",new[]{typeof(object)},new object[]{wanted});
                actual=Invoke(s,"Get",Type.EmptyTypes,new object[0]) as string;
                if(!string.Equals(actual,wanted,StringComparison.Ordinal))
                    throw new UiCommandException("unexpected_readback","Native string setter mismatch");
            }
            return new {guid=cmd.guid,category=cmd.category,name=cmd.name,value=actual,defaultValue=def};
        }
        private static object ScalarSetting(object m, UiCommand cmd)
        {
            var s = FindSetting(m, cmd);
            var t = (Type)Read(s, "SettingType");
            var kind = ScalarKind(t);
            if (kind == null) throw new UiCommandException("unsupported_setting_type", "Expected ordinary int, float, double or named enum");
            if (!Ordinary(s)) throw new UiCommandException("control_disabled", "Read-only or custom-drawn setting");
            var choices = Read(s, "AcceptableValues") as object[];
            var range = (KeyValuePair<object, object>)Read(s, "AcceptableValueRange");
            var def = Read(s, "DefaultValue");
            if (cmd.action != "getScalar")
            {
                object value;
                if (cmd.action == "resetScalar")
                {
                    if ((bool)Read(s, "HideDefaultButton") || def == null || def.GetType() != t)
                        throw new UiCommandException("control_disabled", "No scalar reset button available");
                    value = def;
                }
                else if (kind == "enum")
                {
                    if (cmd.number.HasValue || string.IsNullOrEmpty(cmd.option) || !Enum.GetNames(t).Contains(cmd.option))
                        throw new UiCommandException("invalid_value", "Specify an exact enum option");
                    value = Enum.Parse(t, cmd.option, false);
                }
                else
                {
                    if (!cmd.number.HasValue || cmd.option != null || double.IsNaN(cmd.number.Value) || double.IsInfinity(cmd.number.Value))
                        throw new UiCommandException("invalid_value", "Specify a finite number");
                    double n = cmd.number.Value;
                    if (t == typeof(int))
                    {
                        if (Math.Floor(n) != n || n < int.MinValue || n > int.MaxValue) throw new UiCommandException("invalid_value", "Expected Int32");
                        value = (int)n;
                    }
                    else if (t == typeof(float))
                    {
                        if (Math.Abs(n) > float.MaxValue) throw new UiCommandException("invalid_value", "Single overflow");
                        value = (float)n;
                    }
                    else value = n;
                }
                if (choices != null && choices.Length > 0 && !choices.Contains(value))
                    throw new UiCommandException("invalid_value", "Not an acceptable value");
                if (kind == "number" && range.Key != null && range.Value != null)
                {
                    double n = Convert.ToDouble(value);
                    if (n < Convert.ToDouble(range.Key) || n > Convert.ToDouble(range.Value))
                        throw new UiCommandException("invalid_value", "Outside native acceptable range");
                }
                Invoke(s, "Set", new[] { typeof(object) }, new[] { value });
                if (!object.Equals(Invoke(s, "Get", Type.EmptyTypes, new object[0]), value))
                    throw new UiCommandException("unexpected_readback", "Native setter did not retain requested value");
            }
            var actual = Invoke(s, "Get", Type.EmptyTypes, new object[0]);
            if (actual == null || actual.GetType() != t) throw new UiCommandException("unexpected_readback", "Unexpected scalar type");
            if (kind == "number" && (double.IsNaN(Convert.ToDouble(actual)) || double.IsInfinity(Convert.ToDouble(actual))))
                throw new UiCommandException("unexpected_readback", "Non-finite runtime value");
            var options = choices != null && choices.Length > 0 ? choices.Select(v => kind == "enum" ? (object)v.ToString() : v).ToArray()
                : kind == "enum" ? Enum.GetNames(t).Cast<object>().ToArray() : null;
            return new { guid = cmd.guid, category = cmd.category, name = cmd.name, kind,
                value = kind == "enum" ? (object)actual.ToString() : actual,
                defaultValue = def == null ? null : kind == "enum" ? (object)def.ToString() : def,
                min = kind == "number" ? range.Key : null, max = kind == "number" ? range.Value : null, options };
        }
        // Do not expose arbitrary strings or custom drawer values. Use the same native Set/Get as the GUI.
        private static object BooleanSetting(object m, UiCommand cmd)
        {
            if (cmd.category == null || string.IsNullOrEmpty(cmd.name)) throw new UiCommandException("invalid_setting", "Specify category and name");
            var matches = VisibleEntries(m, cmd.guid).Where(candidate => (string)Read(candidate, "Category") == cmd.category
                && (string)Read(candidate, "DispName") == cmd.name).ToList();
            if (matches.Count != 1) throw new UiCommandException("setting_not_unique", "Expected one visible setting");
            var s = matches[0];
            if ((Type)Read(s, "SettingType") != typeof(bool)) throw new UiCommandException("unsupported_setting_type", "Only boolean settings are supported");
            if (cmd.action != "getBoolean")
            {
                if (!BooleanWritable(s)) throw new UiCommandException("control_disabled", "Read-only or custom-drawn setting");
                bool value;
                if (cmd.action == "resetBoolean")
                {
                    if ((bool)Read(s, "HideDefaultButton") || !(Read(s, "DefaultValue") is bool))
                        throw new UiCommandException("control_disabled", "No boolean reset button available");
                    value = (bool)Read(s, "DefaultValue");
                }
                else
                {
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value", "value must be boolean");
                    value = cmd.value.Value;
                }
                Invoke(s, "Set", new[] { typeof(object) }, new object[] { value });
            }
            var actual = Invoke(s, "Get", Type.EmptyTypes, new object[0]);
            if (!(actual is bool)) throw new UiCommandException("unexpected_readback", "Expected boolean readback");
            return new { guid = cmd.guid, category = cmd.category, name = cmd.name, value = (bool)actual };
        }
        private static PropertyInfo Property(object target, string name)
        {
            var p = target.GetType().GetProperty(name, Flags);
            if (p == null) throw new UiCommandException("unsupported_layout", "Missing property: " + name);
            return p;
        }
        private static FieldInfo Field(object target, string name)
        {
            var f = target.GetType().GetField(name, Flags);
            if (f == null) throw new UiCommandException("unsupported_layout", "Missing field: " + name);
            return f;
        }
        private static MethodInfo Method(object target, string name, Type[] types)
        {
            var method = target.GetType().GetMethod(name, Flags, null, types, null);
            if (method == null) throw new UiCommandException("unsupported_layout", "Missing method: " + name);
            return method;
        }
        private static object Read(object target, string name) { return Property(target, name).GetValue(target, null); }
        private static void Write(object target, string name, object value)
        {
            var setter = Property(target, name).GetSetMethod(true);
            if (setter == null) throw new UiCommandException("unsupported_layout", "Missing setter: " + name);
            setter.Invoke(target, new[] { value });
        }
        private static object Invoke(object target, string name, Type[] types, object[] args) { return Method(target, name, types).Invoke(target, args); }
    }
}
