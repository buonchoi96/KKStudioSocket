using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.Rendering;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Legacy RendererEditor has independent override records from Material Editor.
    internal sealed class RendererEditorUiAdapter : IUiAdapter
    {
        private const string Guid = "com.joan6694.hsplugins.renderereditor";
        // Unity 5 uses a process-wide keyword table. Limit new custom names per session.
        private static readonly HashSet<string> NewKeywordNames = new HashSet<string>(StringComparer.Ordinal);
        private const BindingFlags I = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags S = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        public string Id { get { return "rendererEditor"; } }
        private static object Manager()
        {
            BepInEx.PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(Guid, out info) || info.Instance == null)
                throw new UiCommandException("plugin_not_loaded", "RendererEditor unavailable");
            var m = info.Instance;
            if (m.GetType().FullName != "RendererEditor.RendererEditor" || info.Metadata.Version.ToString() != "1.6.0")
                throw new UiCommandException("unsupported_version", "Expected RendererEditor 1.6.0");
            if (!m.enabled || !(bool)Field(m, "_init"))
                throw new UiCommandException("plugin_not_ready", "Native renderer editor not ready");
            return m;
        }
        private static FieldInfo F(object o, string name)
        {
            var f = o.GetType().GetField(name, I);
            if (f == null) throw new UiCommandException("unsupported_layout", "Missing native field " + name);
            return f;
        }
        private static object Field(object o, string name) { return F(o, name).GetValue(o); }
        private static void Write(object o, string name, object value) { F(o, name).SetValue(o, value); }
        private static object Prop(object o, string name)
        {
            var p = o.GetType().GetProperty(name, I);
            if (p == null) throw new UiCommandException("unsupported_layout", "Missing native property " + name);
            return p.GetValue(o, null);
        }
        private static object Call(object o, string name, Type[] types, params object[] args)
        {
            var m = o.GetType().GetMethod(name, I, null, types, null);
            if (m == null) throw new UiCommandException("unsupported_layout", "Missing native method " + name);
            return m.Invoke(o, args);
        }
        private static Type TargetType(object m) { return m.GetType().Assembly.GetType("RendererEditor.Targets.ITarget"); }
        public object Describe()
        {
            try { Manager(); return new { id = Id, guid = Guid, available = true,
                actions = new[] { "state", "open", "close", "setFilter", "setFilterFlag", "targets", "selectTarget", "clearSelection", "readTarget", "setTarget", "resetTarget", "materials", "setMaterialFilter", "selectMaterial", "clearMaterialSelection", "materialProperties", "setMaterialProperty", "resetMaterial", "materialAppearance", "setRenderType", "resetRenderType", "setKeyword", "resetKeywords" } }; }
            catch (UiCommandException e) { return new { id = Id, guid = Guid, available = false, code = e.Code }; }
        }
        private static Studio.OCIItem Item(UiCommand cmd)
        {
            Studio.ObjectCtrlInfo o;
            if (!cmd.objectId.HasValue || !Studio.Studio.Instance.dicObjectCtrl.TryGetValue(cmd.objectId.Value, out o))
                throw new UiCommandException("object_not_found", "Use exact item objectId");
            var item = o as Studio.OCIItem;
            if (item == null || item.treeNodeObject == null || item.treeNodeObject.parent != null ||
                item.guideObject == null || item.guideObject.transformTarget == null || item.objectItem == null)
                throw new UiCommandException("unsupported_object", "Independent ordinary root item required");
            return item;
        }
        private static void CloseDialogs(object m)
        {
            Call(m, "SetColorPickerVisible", new[] { typeof(bool) }, false);
            Call(m, "CloseTextureWindow", Type.EmptyTypes);
            Call(m, "CheckGizmosEnabled", Type.EmptyTypes);
        }
        private static object State(object m)
        {
            var node = Field(m, "_currentTreeNode");
            var tree = Studio.Studio.Instance.treeNodeCtrl;
            var selected = tree.selectNode;
            Studio.ObjectCtrlInfo o;
            int? id = selected != null && Studio.Studio.Instance.dicInfo.TryGetValue(selected, out o) ? (int?)o.objectInfo.dicKey : null;
            var bg = Field(m, "_mainWindowBackground") as RectTransform;
            return new { open = (bool)Field(m, "_enabled"), visible = bg != null && bg.gameObject.activeInHierarchy,
                objectId = id, search = (string)Field(m, "_targetFilter"),
                materialSearch = (string)Field(m, "_materialsFilter"), includeMaterials = (bool)Field(m, "_targetFilterIncludeMaterials"), includeShaders = (bool)Field(m, "_targetFilterIncludeShaders"),
                onlyActive = node == null ? (bool?)null : (bool)Field(node, "onlyActive"),
                onlyDirty = node == null ? (bool?)null : (bool)Field(node, "onlyDirty") };
        }
        private static Studio.OCIItem Context(object m, UiCommand cmd)
        {
            var item = Item(cmd);
            if (!(bool)Field(m, "_enabled") || Studio.Studio.Instance.treeNodeCtrl.selectNode != item.treeNodeObject ||
                !ReferenceEquals(Field(m, "_lastSelectedNode"), item.treeNodeObject) || Field(m, "_currentTreeNode") == null)
                throw new UiCommandException("selection_mismatch", "Open editor on exact current root item first");
            return item;
        }
        private static object Dirty(object m, object t)
        {
            var d = (IDictionary)Field(m, "_dirtyTargets");
            return d.Contains(t) ? d[t] : null;
        }
        private static bool Selected(object m, object t)
        {
            return ((IEnumerable)Field(Field(m, "_currentTreeNode"), "selectedTargets")).Cast<object>().Any(x => x.Equals(t));
        }
        private static bool Matches(object m, object t)
        {
            string search = (string)Field(m, "_targetFilter");
            var mats = (Material[])Prop(t, "sharedMaterials");
            if (((string)Prop(t, "name")).IndexOf(search, StringComparison.OrdinalIgnoreCase) == -1 &&
                (!(bool)Field(m, "_targetFilterIncludeMaterials") || mats.All(x => x != null && x.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) == -1)) &&
                (!(bool)Field(m, "_targetFilterIncludeShaders") || mats.All(x => x != null && x.shader != null && x.shader.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) == -1))) return false;
            var node = Field(m, "_currentTreeNode");
            var d = Dirty(m,t);
            return !((bool)Field(node, "onlyDirty") && d == null) && !((bool)Field(node, "onlyActive") && d != null && !(bool)Field(d,"currentEnabled"));
        }
        private static object[] Targets(object m)
        {
            return ((IEnumerable)Field(m, "_currentTreeNodeTargets")).Cast<object>().Where(t => Prop(t,"target") is Component && (Component)Prop(t,"target") != null && Matches(m,t)).ToArray();
        }
        private static object DescribeTarget(object m, object t, int row)
        {
            var c = (Component)Prop(t,"target");
            var r = c as Renderer;
            var d = Dirty(m,t);
            return new { row, id = c.GetInstanceID(), name = c.name, kind = Prop(t,"targetType").ToString(),
                selected = Selected(m,t), dirty = d != null, enabled = (bool)Prop(t,"enabled"),
                desiredEnabled = d == null || (bool)Field(d,"currentEnabled"),
                receiveShadows = r == null ? (bool?)null : r.receiveShadows,
                shadowCastingMode = r == null ? (int?)null : (int)r.shadowCastingMode,
                reflectionProbeUsage = r == null ? (int?)null : (int)r.reflectionProbeUsage,
                materials = ((Material[])Prop(t,"sharedMaterials")).Where(x=>x!=null).Select(x=>x.name).ToArray() };
        }
        private static object Find(object m, UiCommand cmd, Studio.OCIItem item)
        {
            var rows = Targets(m);
            int i = cmd.row ?? -1;
            if (i < 0 || i >= rows.Length) throw new UiCommandException("target_not_found","Use exact visible row");
            var t = rows[i];
            var c = (Component)Prop(t,"target");
            if (cmd.name != c.name || cmd.itemKey != c.GetInstanceID().ToString(System.Globalization.CultureInfo.InvariantCulture))
                throw new UiCommandException("selection_mismatch","Target identity changed");
            if (!(c is Renderer) || !c.transform.IsChildOf(item.guideObject.transformTarget) && c.transform != item.guideObject.transformTarget)
                throw new UiCommandException("unsupported_target","Expected renderer under exact root");
            // Disallow nested independent studio owners.
            if (Studio.Studio.Instance.dicObjectCtrl.Values.Any(o => o != item && o.guideObject != null && o.guideObject.transformTarget != null &&
                (c.transform == o.guideObject.transformTarget || c.transform.IsChildOf(o.guideObject.transformTarget))))
                throw new UiCommandException("unsupported_target","Nested or overlapping owner");
            return t;
        }
        private static void RequireSelected(object m, object t)
        {
            var selected = ((IEnumerable)Field(Field(m,"_currentTreeNode"),"selectedTargets")).Cast<object>().ToArray();
            if (selected.Length != 1 || !selected[0].Equals(t)) throw new UiCommandException("selection_mismatch","Select exact renderer first");
        }
        private static IDictionary SelectedMaterials(object m){return (IDictionary)Field(Field(m,"_currentTreeNode"),"selectedMaterials");}
        private static IDictionary MaterialRecords(object m,object target)
        {
            var data=Dirty(m,target);return data==null?null:(IDictionary)Prop(data,"dirtyMaterials");
        }
        private static object MaterialInfo(object m,object target,Material mat,int i)
        {
            var records=MaterialRecords(m,target);
            return new {index=i,id=mat.GetInstanceID(),name=mat.name,shader=mat.shader.name,selected=SelectedMaterials(m).Contains(mat),
                dirty=records!=null&&records.Contains(mat)};
        }
        private static bool MaterialVisible(object m,Material mat)
        {
            return mat!=null&&mat.shader!=null&&mat.name.IndexOf((string)Field(m,"_materialsFilter"),StringComparison.OrdinalIgnoreCase)>=0;
        }
        private static Material ExactMaterial(object m,object target,UiCommand cmd,bool selected)
        {
            var mats=(Material[])Prop(target,"sharedMaterials");
            int index=-1;
            if(!int.TryParse(cmd.category,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out index)||index<0||index>=mats.Length)
                throw new UiCommandException("material_not_found","Use exact material index as category");
            var mat=mats[index];
            if(!MaterialVisible(m,mat)||mat.name!=cmd.material)
                throw new UiCommandException("selection_mismatch","Material name or visibility changed");
            if(selected&& (SelectedMaterials(m).Count!=1||!SelectedMaterials(m).Contains(mat)))
                throw new UiCommandException("selection_mismatch","Select exact material first");
            return mat;
        }
        private static object[] Properties(object m,Material mat)
        {
            var cache=(IDictionary)Field(m,"_cachedProperties");
            if(cache.Contains(mat.shader))return ((IEnumerable)cache[mat.shader]).Cast<object>().ToArray();
            var type=m.GetType().Assembly.GetType("RendererEditor.ShaderProperty");
            var f=type==null?null:type.GetField("properties",S);
            if(f==null)throw new UiCommandException("unsupported_layout","Native shader registry missing");
            return ((IEnumerable)f.GetValue(null)).Cast<object>().Where(p=>mat.HasProperty((string)Field(p,"name"))).ToArray();
        }
        private static IDictionary EnumChoices(object property)
        {
            var choices=Field(property,"enumValues") as IDictionary;
            if(choices==null)throw new UiCommandException("unsupported_layout","Native enum choices unavailable");
            return choices;
        }
        private static object[] PropertyRows(object m,Material mat)
        {
            var rows=new List<object>{new{name="RenderQueue",kind="RenderQueue",value=(object)mat.renderQueue,writable=true}};
            foreach(var p in Properties(m,mat))
            {
                var name=(string)Field(p,"name");var kind=Field(p,"type").ToString();
                object value=null;bool writable=false;float? min=null,max=null;
                if(kind=="Color"){var c=mat.GetColor(name);value=new[]{c.r,c.g,c.b,c.a};writable=true;}
                else if(kind=="Float"){value=mat.GetFloat(name);writable=true;if((bool)Field(p,"hasFloatRange")){var r=(Vector2)Field(p,"floatRange");min=r.x;max=r.y;}}
                else if(kind=="Texture"){var offset=mat.GetTextureOffset(name);var scale=mat.GetTextureScale(name);value=new{offset=new[]{offset.x,offset.y},scale=new[]{scale.x,scale.y},texture=mat.GetTexture(name)==null?null:mat.GetTexture(name).name};writable=true;}
                else if(kind=="Boolean"){value=Mathf.Approximately(mat.GetFloat(name),1f);writable=true;}
                else if(kind=="Enum"){value=mat.GetInt(name);writable=true;}
                else if(kind=="Vector4"){var v=mat.GetVector(name);value=new[]{v.x,v.y,v.z,v.w};writable=true;}
                var choices=kind=="Enum"?EnumChoices(p).Keys.Cast<int>().OrderBy(k=>k).Select(k=>new{value=k,label=(string)EnumChoices(p)[k]}).ToArray():null;
                rows.Add(new{name,kind,value,writable,min,max,choices});
            }
            return rows.ToArray();
        }
        private static void MaterialProperty(object m,Material mat,UiCommand cmd)
        {
            string kind=cmd.option,name=cmd.shader;
            if(kind=="RenderQueue")
            {
                if(!cmd.number.HasValue||cmd.number.Value<0||cmd.number.Value>5000||cmd.number.Value!=Math.Floor(cmd.number.Value))
                    throw new UiCommandException("invalid_value","Render queue integer 0..5000 required");
                Call(m,"SetRenderQueue",new[]{typeof(Material),typeof(int)},mat,(int)cmd.number.Value);return;
            }
            string expected=kind=="TextureOffset"||kind=="TextureScale"?"Texture":kind;
            var props=Properties(m,mat).Where(p=>(string)Field(p,"name")==name&&Field(p,"type").ToString()==expected).ToArray();
            if(props.Length!=1)throw new UiCommandException("property_not_found","Expected unique native shader property");
            var prop=props[0];
            if(kind=="Float")
            {
                double min=-1000,max=1000;
                if((bool)Field(prop,"hasFloatRange")){var range=(Vector2)Field(prop,"floatRange");min=range.x;max=range.y;}
                if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||cmd.number.Value<min||cmd.number.Value>max)
                    throw new UiCommandException("invalid_value","Float outside native range");
                Call(m,"SetFloat",new[]{typeof(Material),typeof(string),typeof(float)},mat,name,(float)cmd.number.Value);
            }
            else if(kind=="Boolean")
            {
                if(!cmd.value.HasValue)throw new UiCommandException("invalid_value","Boolean required");
                Call(m,"SetBoolean",new[]{typeof(Material),typeof(string),typeof(bool)},mat,name,cmd.value.Value);
                if(Mathf.Approximately(mat.GetFloat(name),1f)!=cmd.value.Value)
                    throw new UiCommandException("unexpected_readback","Native boolean mismatch");
            }
            else if(kind=="Enum")
            {
                var choices=EnumChoices(prop);
                if(!cmd.number.HasValue||double.IsNaN(cmd.number.Value)||double.IsInfinity(cmd.number.Value)||
                   cmd.number.Value<int.MinValue||cmd.number.Value>int.MaxValue||cmd.number.Value!=Math.Floor(cmd.number.Value)||
                   !choices.Contains((int)cmd.number.Value))
                    throw new UiCommandException("invalid_value","Expected exact native enum choice");
                Call(m,"SetEnum",new[]{typeof(Material),typeof(string),typeof(int)},mat,name,(int)cmd.number.Value);
                if(mat.GetInt(name)!=(int)cmd.number.Value)
                    throw new UiCommandException("unexpected_readback","Native enum mismatch");
            }
            else if(kind=="Vector4")
            {
                if(cmd.vector==null||cmd.vector.Length!=4||cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||Mathf.Abs(v)>100))
                    throw new UiCommandException("invalid_value","Bounded four-component vector required");
                var desired=new Vector4(cmd.vector[0],cmd.vector[1],cmd.vector[2],cmd.vector[3]);
                Call(m,"SetVector4",new[]{typeof(Material),typeof(string),typeof(Vector4)},mat,name,desired);
                if((mat.GetVector(name)-desired).sqrMagnitude>.000001f)
                    throw new UiCommandException("unexpected_readback","Native vector mismatch");
            }
            else if(kind=="Color")
            {
                if(cmd.vector==null||cmd.vector.Length!=4||cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||v<0||v>1))
                    throw new UiCommandException("invalid_value","RGBA components 0..1 required");
                Call(m,"SetColor",new[]{typeof(Material),typeof(string),typeof(Color)},mat,name,new Color(cmd.vector[0],cmd.vector[1],cmd.vector[2],cmd.vector[3]));
            }
            else if(kind=="TextureOffset"||kind=="TextureScale")
            {
                if(cmd.vector==null||cmd.vector.Length!=2||cmd.vector.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||Mathf.Abs(v)>100))
                    throw new UiCommandException("invalid_value","Bounded UV vector required");
                Call(m,kind=="TextureOffset"?"SetTextureOffset":"SetTextureScale",new[]{typeof(Material),typeof(string),typeof(Vector2)},mat,name,new Vector2(cmd.vector[0],cmd.vector[1]));
            }
            else throw new UiCommandException("unsupported_property","Native property type not yet writable");
        }
        private static object MaterialRecord(object m,object target,Material material)
        {
            var records=MaterialRecords(m,target);
            return records!=null&&records.Contains(material)?records[material]:null;
        }
        private static object RequireMaterialRecord(object m,object target,Material material)
        {
            var asm=m.GetType().Assembly;
            var rt=asm.GetType("RendererEditor.Targets.MaterialData");
            var tt=asm.GetType("RendererEditor.Targets.ATargetData");
            if(rt==null||tt==null)throw new UiCommandException("unsupported_layout","Native material record ABI unavailable");
            object[] args={material,null,null};
            Call(m,"SetMaterialDirty",new[]{typeof(Material),rt.MakeByRefType(),tt},args);
            if(args[1]==null||!ReferenceEquals(args[1],MaterialRecord(m,target,material)))
                throw new UiCommandException("unexpected_readback","Native material record not created");
            return args[1];
        }
        private static void TryResetAppearanceRecord(object m,object target,Material material,object record)
        {
            Call(m,"TryResetMaterial",new[]{typeof(Material),record.GetType(),m.GetType().Assembly.GetType("RendererEditor.Targets.ATargetData")},
                material,record,Dirty(m,target));
        }
        private static ICollection<string> KeywordSet(object record,string name)
        {
            return (ICollection<string>)Field(record,name);
        }
        private static object Appearance(object m,object target,Material material)
        {
            var record=MaterialRecord(m,target,material);
            var pair=record==null?null:Field(record,"renderType");
            bool changed=pair!=null&&(bool)Prop(pair,"hasValue");
            return new{renderType=material.GetTag("RenderType",false),renderTypeOverridden=changed,
                originalRenderType=changed?(string)Prop(pair,"originalValue"):null,
                keywords=material.shaderKeywords.OrderBy(k=>k,StringComparer.Ordinal).ToArray(),
                enabledOverrides=record==null?new string[0]:KeywordSet(record,"enabledKeywords").OrderBy(k=>k,StringComparer.Ordinal).ToArray(),
                disabledOverrides=record==null?new string[0]:KeywordSet(record,"disabledKeywords").OrderBy(k=>k,StringComparer.Ordinal).ToArray(),
                materialDirty=record!=null};
        }
        private static bool ValidAppearanceToken(string value)
        {
            return !string.IsNullOrEmpty(value)&&value.Length<=64&&value.All(c=>(c>='A'&&c<='Z')||(c>='a'&&c<='z')||(c>='0'&&c<='9')||c=='_');
        }
        private static object AppearanceAction(object m,object target,Material material,UiCommand cmd)
        {
            var record=MaterialRecord(m,target,material);
            if(cmd.action=="setRenderType")
            {
                if(!ValidAppearanceToken(cmd.option))
                    throw new UiCommandException("invalid_value","RenderType token must contain 1..64 ASCII letters, digits or underscores");
                if(material.GetTag("RenderType",false)==cmd.option)return Appearance(m,target,material);
                record=RequireMaterialRecord(m,target,material);
                // RenderTypeDrawer implements this inline, rather than a separate native setter.
                var pair=Field(record,"renderType");
                if(!(bool)Prop(pair,"hasValue"))
                    pair.GetType().GetProperty("originalValue",I).SetValue(pair,material.GetTag("RenderType",false),null);
                Write(pair,"currentValue",cmd.option);
                Write(record,"renderType",pair);
                material.SetOverrideTag("RenderType",cmd.option);
                if(material.GetTag("RenderType",false)!=cmd.option)
                    throw new UiCommandException("unexpected_readback","Native RenderType mismatch");
            }
            else if(cmd.action=="resetRenderType")
            {
                if(record==null)return Appearance(m,target,material);
                var pair=Field(record,"renderType");
                if(!(bool)Prop(pair,"hasValue"))return Appearance(m,target,material);
                var original=(string)Prop(pair,"originalValue");
                material.SetOverrideTag("RenderType",original);
                Call(pair,"Reset",Type.EmptyTypes);
                Write(record,"renderType",pair);
                TryResetAppearanceRecord(m,target,material,record);
                if(material.GetTag("RenderType",false)!=original)
                    throw new UiCommandException("unexpected_readback","Native RenderType reset mismatch");
            }
            else if(cmd.action=="setKeyword")
            {
                if(!ValidAppearanceToken(cmd.shader)||!cmd.value.HasValue)
                    throw new UiCommandException("invalid_value","Expected exact ASCII keyword and boolean value");
                string keyword=cmd.shader;bool desired=cmd.value.Value;
                if(material.IsKeywordEnabled(keyword)==desired)return Appearance(m,target,material);
                bool newName=desired&&(record==null||!KeywordSet(record,"disabledKeywords").Contains(keyword));
                if(newName&&!NewKeywordNames.Contains(keyword)&&NewKeywordNames.Count>=8)
                    throw new UiCommandException("keyword_limit","At most eight new keyword names per Studio session");
                Call(m,desired?"EnableKeyword":"DisableKeyword",new[]{typeof(Material),typeof(string)},material,keyword);
                if(material.IsKeywordEnabled(keyword)!=desired)
                    throw new UiCommandException("unexpected_readback","Native shader keyword mismatch");
                if(newName)NewKeywordNames.Add(keyword);
                record=MaterialRecord(m,target,material);
                if(record!=null)TryResetAppearanceRecord(m,target,material,record);
            }
            else if(cmd.action=="resetKeywords")
            {
                if(record==null)return Appearance(m,target,material);
                var enabled=KeywordSet(record,"enabledKeywords");var disabled=KeywordSet(record,"disabledKeywords");
                var added=enabled.ToArray();var removed=disabled.ToArray();
                foreach(var keyword in added)material.DisableKeyword(keyword);
                foreach(var keyword in removed)material.EnableKeyword(keyword);
                if(added.Any(material.IsKeywordEnabled)||removed.Any(k=>!material.IsKeywordEnabled(k)))
                    throw new UiCommandException("unexpected_readback","Native shader keyword reset mismatch");
                enabled.Clear();disabled.Clear();
                TryResetAppearanceRecord(m,target,material,record);
            }
            else throw new UiCommandException("unknown_action","Unknown native appearance action");
            return Appearance(m,target,material);
        }
        private static object MaterialAction(object m,object target,Studio.OCIItem item,UiCommand cmd)
        {
            RequireSelected(m,target);
            if(cmd.action=="setMaterialFilter")
            {
                if(cmd.search==null||cmd.search.Length>100)throw new UiCommandException("invalid_value","Search max 100 characters");
                Write(m,"_materialsFilter",cmd.search);return State(m);
            }
            if(cmd.action=="clearMaterialSelection"){Call(m,"ClearSelectedMaterials",Type.EmptyTypes);CloseDialogs(m);return State(m);}
            if(cmd.action=="materials")
            {
                var mats=(Material[])Prop(target,"sharedMaterials");
                var rows=mats.Select((mat,i)=>new{mat,i}).Where(x=>MaterialVisible(m,x.mat)).ToArray();
                return new{total=rows.Length,items=rows.Skip(cmd.offset).Take(cmd.limit).Select(x=>MaterialInfo(m,target,x.mat,x.i)).ToArray()};
            }
            var material=ExactMaterial(m,target,cmd,cmd.action!="selectMaterial");
            int index=int.Parse(cmd.category,System.Globalization.CultureInfo.InvariantCulture);
            if(cmd.action=="selectMaterial")
            {
                // Same native material instantiation and selection path as the material row button.
                var mats=(Material[])Prop(target,"materials");
                if(index>=mats.Length||mats[index]==null)throw new UiCommandException("material_not_found","Native material instance unavailable");
                material=mats[index];
                Call(m,"ClearSelectedMaterials",Type.EmptyTypes);
                Call(m,"SelectMaterial",new[]{typeof(Material),TargetType(m),typeof(int)},material,target,index);
                CloseDialogs(m);
                if(SelectedMaterials(m).Count!=1||!SelectedMaterials(m).Contains(material))
                    throw new UiCommandException("unexpected_readback","Native material selection failed");
                return MaterialInfo(m,target,material,index);
            }
            if(cmd.action=="materialProperties")
            {
                var rows=PropertyRows(m,material);
                return new{total=rows.Length,items=rows.Skip(cmd.offset).Take(cmd.limit).ToArray()};
            }
            if(cmd.action=="materialAppearance")return Appearance(m,target,material);
            // Initial mutation scope is the ordinary stock cube; other shader/model types need fixtures.
            if(item.itemInfo.group!=0||item.itemInfo.category!=0||item.itemInfo.no!=1||!item.treeNodeObject.visible)
                throw new UiCommandException("unsupported_object","Material editing verified on visible stock cube only");
            if(new[]{"setRenderType","resetRenderType","setKeyword","resetKeywords"}.Contains(cmd.action))
                return AppearanceAction(m,target,material,cmd);
            if(cmd.action=="setMaterialProperty")MaterialProperty(m,material,cmd);
            else if(cmd.action=="resetMaterial")
            {
                var data=Dirty(m,target);var records=MaterialRecords(m,target);
                if(records!=null&&records.Contains(material))
                {
                    var record=records[material];
                    var method=m.GetType().GetMethod("ResetMaterial",I,null,new[]{typeof(Material),record.GetType(),m.GetType().Assembly.GetType("RendererEditor.Targets.ATargetData")},null);
                    if(method==null)throw new UiCommandException("unsupported_layout","Native reset material unavailable");
                    method.Invoke(m,new[]{material,record,data});
                    if(records.Contains(material))throw new UiCommandException("unexpected_readback","Native material override remains");
                }
            }
            else throw new UiCommandException("unknown_action","Unknown material action");
            return new{material=MaterialInfo(m,target,material,index),properties=PropertyRows(m,material)};
        }
        public object Execute(UiCommand cmd)
        {
            var m = Manager();
            if (cmd.action == "state") return State(m);
            if (cmd.action == "close") { Write(m,"_enabled",false); CloseDialogs(m); return State(m); }
            if (cmd.action == "open")
            {
                var o = Item(cmd);
                var tree = Studio.Studio.Instance.m_TreeNodeCtrl;
                if (o.treeNodeObject.imageSelect == null || tree.selectNodes.Any(n=>n == null || n.imageSelect == null))
                    throw new UiCommandException("selection_not_ready","Native tree not ready");
                tree.SelectSingle(o.treeNodeObject,false);
                Call(m,"HandleTreeNodeDatas",Type.EmptyTypes);
                Write(m,"_enabled",true); CloseDialogs(m); return State(m);
            }
            var item = Context(m,cmd);
            if (cmd.action == "setFilter")
            {
                if (cmd.search == null || cmd.search.Length > 100) throw new UiCommandException("invalid_value","Search max 100 characters");
                Write(m,"_targetFilter",cmd.search); return State(m);
            }
            if (cmd.action == "setFilterFlag")
            {
                if (!cmd.value.HasValue) throw new UiCommandException("invalid_value","Boolean required");
                switch (cmd.option)
                {
                    case "includeMaterials": Write(m,"_targetFilterIncludeMaterials",cmd.value.Value); break;
                    case "includeShaders": Write(m,"_targetFilterIncludeShaders",cmd.value.Value); break;
                    case "onlyActive": case "onlyDirty": Write(Field(m,"_currentTreeNode"),cmd.option,cmd.value.Value); break;
                    default: throw new UiCommandException("invalid_value","Unknown filter");
                }
                return State(m);
            }
            if (cmd.action == "targets")
            {
                var rows = Targets(m);
                return new { total = rows.Length, items = rows.Skip(cmd.offset).Take(cmd.limit).Select((t,i)=>DescribeTarget(m,t,cmd.offset+i)).ToArray() };
            }
            if (cmd.action == "clearSelection") { Call(m,"ClearSelectedTargets",Type.EmptyTypes); CloseDialogs(m); return State(m); }
            var target = Find(m,cmd,item);
            if(new[]{"materials","setMaterialFilter","selectMaterial","clearMaterialSelection","materialProperties","setMaterialProperty","resetMaterial","materialAppearance","setRenderType","resetRenderType","setKeyword","resetKeywords"}.Contains(cmd.action))
                return MaterialAction(m,target,item,cmd);
            if (cmd.action == "selectTarget")
            {
                Call(m,"ClearSelectedTargets",Type.EmptyTypes);
                Call(m,"SelectTarget",new[]{TargetType(m)},target);
                CloseDialogs(m); RequireSelected(m,target);
            }
            else if (cmd.action == "setTarget" || cmd.action == "resetTarget")
            {
                RequireSelected(m,target);
                if (!item.treeNodeObject.visible) throw new UiCommandException("control_disabled","Root must be visible");
                var dirty = Dirty(m,target);
                if (dirty != null && ((IDictionary)Prop(dirty,"dirtyMaterials")).Count != 0)
                    throw new UiCommandException("unsupported_target","Existing material overrides require separate fixture");
                if (cmd.action == "resetTarget")
                    Call(m,"ResetTarget",new[]{TargetType(m),typeof(bool)},target,false);
                else if (cmd.option == "enabled")
                {
                    if (!cmd.value.HasValue) throw new UiCommandException("invalid_value","Boolean required");
                    Call(m,"SetCurrentEnabled",new[]{TargetType(m),typeof(bool)},target,cmd.value.Value);
                }
                else
                {
                    string method; object value; Type type;
                    switch (cmd.option)
                    {
                        case "receiveShadows":
                            if (!cmd.value.HasValue) throw new UiCommandException("invalid_value","Boolean required");
                            method="SetReceiveShadows";type=typeof(bool);value=cmd.value.Value;break;
                        case "shadowCastingMode": case "reflectionProbeUsage":
                            type=cmd.option=="shadowCastingMode"?typeof(ShadowCastingMode):typeof(ReflectionProbeUsage);
                            if (!cmd.number.HasValue || cmd.number.Value != Math.Floor(cmd.number.Value) || cmd.number.Value < 0 || cmd.number.Value > 3 || !Enum.IsDefined(type,(int)cmd.number.Value))
                                throw new UiCommandException("invalid_value","Expected native enum value");
                            method=cmd.option=="shadowCastingMode"?"SetShadowCastingMode":"SetReflectionProbeUsage";value=Enum.ToObject(type,(int)cmd.number.Value);break;
                        default: throw new UiCommandException("invalid_value","Unknown renderer property");
                    }
                    var setter=target.GetType().GetMethod(method,S,null,new[]{target.GetType(),type},null);
                    if(setter==null) throw new UiCommandException("unsupported_layout","Native renderer setter missing");
                    setter.Invoke(null,new[]{target,value});
                }
            }
            else if (cmd.action != "readTarget") throw new UiCommandException("unknown_action","Unknown renderer action");
            return DescribeTarget(m,target,cmd.row.Value);
        }
    }
}
