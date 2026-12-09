using System;
using System.Collections;
using System.Linq;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;
#if KK
using Studio;
#endif
namespace KKStudioSocket.UI
{
    internal sealed partial class NativeCharacterStatusUiAdapter
    {
#if KK
        private static string RegistrationDirectory(string option)
        {
            if(option=="pose")return PoseCurrentDirectory();
            var root=Path.GetFullPath(Path.Combine(Path.Combine(UserData.Path,"studio"),"voicelist"));
            for(var d=new DirectoryInfo(root);d!=null;d=d.Parent)
                Require(d.Exists && (d.Attributes&FileAttributes.ReparsePoint)==0,"unsupported_folder","Ordinary native registration directory required");
            return root.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        }
        private static FileInfo RegistrationFile(string root,object path,bool pose=false)
        {
            var f=new FileInfo(Path.GetFullPath((string)path));
            Require(f.Exists && f.DirectoryName.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Equals(root,StringComparison.OrdinalIgnoreCase) && (f.Extension.Equals(".dat",StringComparison.OrdinalIgnoreCase) || (pose && f.Extension.Equals(".png",StringComparison.OrdinalIgnoreCase))) && (f.Attributes&FileAttributes.ReparsePoint)==0,"unsupported_file","Native registration row must resolve to an ordinary file in its native directory");
            return f;
        }
        private static string RegistrationKey(FileInfo f,StudioNode n)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(f.FullName.ToUpperInvariant()+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks+"|"+n.GetInstanceID()))).Replace("-","");
        }
        private static bool RegistrationRowBinding(StudioNode node,MonoBehaviour r,int row,string option)
        {
            if(node==null)return false;
            var b=Field(node,"m_Button") as Button;
            return RuntimeDelegates(b).Count(d=>{
                if(d.Target==null)return false;
                if(option=="pose" && PoseToolsFileBinding(d,r,row))return true;
                if(d.Method.Name!="<>m__0")return false;
                var name=d.Target.GetType().FullName;
                if(option=="voice")return name=="Studio.VoiceRegistrationList+<InitList>c__AnonStorey0" && object.ReferenceEquals(Field(d.Target,"$this"),r) && (int)Field(d.Target,"no")==row;
                return name=="Studio.PauseRegistrationList+<InitList>c__AnonStorey1" && object.ReferenceEquals(Field(Field(d.Target,"<>f__ref$0"),"$this"),r) && (int)Field(d.Target,"no")==row;
            })==1;
        }
        private static string RegistrationLabel(StudioNode n)
        {
            var t=Field(n,"m_Text") as Text;
            if(t!=null)return t.text;
            var tmp=Field(n,"_textMesh");
            if(tmp!=null){var p=tmp.GetType().GetProperty("text");if(p!=null)return p.GetValue(tmp,null) as string;}
            return "";
        }
        private static object RegistrationCatalog(MPCharCtrl ctrl,UiCommand cmd)
        {
            var r=RegistrationOwner(ctrl,cmd.option,true);var root=RegistrationDirectory(cmd.option);
            var paths=(IList)Field(r,"listPath");var nodes=(IDictionary)Field(r,"dicNode");
            Require(paths!=null && nodes!=null && paths.Count==nodes.Count && cmd.offset>=0 && cmd.limit>0 && cmd.limit<=100,"invalid_value","Use registration catalog pagination up to 100 rows");
            var rows=Enumerable.Range(0,paths.Count).Where(i=>nodes[i] is StudioNode && (string.IsNullOrEmpty(cmd.search)||RegistrationLabel((StudioNode)nodes[i]).IndexOf(cmd.search,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
            return new{option=cmd.option,total=paths.Count,matched=rows.Length,selected=(int)Field(r,"select"),items=rows.Skip(cmd.offset).Take(cmd.limit).Select(i=>{
                var n=(StudioNode)nodes[i];var b=(Button)Field(n,"m_Button");var f=RegistrationFile(root,paths[i],cmd.option=="pose");
                return new{row=i,name=RegistrationLabel(n),itemKey=RegistrationKey(f,n),selected=(bool)Field(n,"m_Select"),bound=RegistrationRowBinding(n,r,i,cmd.option),enabled=Enabled(b)};
            }).ToArray()};
        }
        private static object SelectRegistration(MPCharCtrl ctrl,UiCommand cmd)
        {
            var r=RegistrationOwner(ctrl,cmd.option,true);var paths=(IList)Field(r,"listPath");var nodes=(IDictionary)Field(r,"dicNode");
            Require(cmd.row.HasValue && cmd.row.Value>=0 && cmd.row.Value<paths.Count && cmd.number==(int)Field(r,"select") && nodes[cmd.row.Value] is StudioNode,"selection_mismatch","Use exact current registration row");
            int i=cmd.row.Value;var n=(StudioNode)nodes[i];var b=(Button)Field(n,"m_Button");var f=RegistrationFile(RegistrationDirectory(cmd.option),paths[i],cmd.option=="pose");
            Require(cmd.itemKey==RegistrationKey(f,n) && cmd.name==RegistrationLabel(n) && RegistrationRowBinding(n,r,i,cmd.option),"selection_mismatch","Use exact live registration item key, label and binding");
            Require(Enabled(b),"control_disabled","Native registration row unavailable");
            if((int)Field(r,"select")!=i)b.onClick.Invoke();
            Require((int)Field(r,"select")==i && (bool)Field(n,"m_Select") && nodes.Values.Cast<StudioNode>().Count(x=>(bool)Field(x,"m_Select"))==1 && cmd.itemKey==RegistrationKey(RegistrationFile(RegistrationDirectory(cmd.option),paths[i],cmd.option=="pose"),n),"unexpected_readback","Native registration selection mismatch");
            return RegistrationState(ctrl,cmd.option);
        }
        private const string RegistrationHarmonyId="KKStudioSocket.RegistrationTimestamp";
        [ThreadStatic] private static string reservedRegistrationTime;
        [ThreadStatic] private static int reservedRegistrationCalls;
        private static bool ReservedRegistrationTimestamp(ref string __result)
        {
            if(reservedRegistrationTime==null)return true;
            reservedRegistrationCalls++;
            if(reservedRegistrationCalls!=1)throw new InvalidOperationException("Unexpected second timestamp request in registration save");
            __result=reservedRegistrationTime;return false;
        }
        private static int[][] VoiceModel(OCIChar o)
        {
            return ((IList)Field(o.voiceCtrl,"list")).Cast<object>().Select(x=>new[]{(int)Field(x,"<group>k__BackingField"),(int)Field(x,"<category>k__BackingField"),(int)Field(x,"<no>k__BackingField")}).ToArray();
        }
        private static object SaveVoiceRegistration(MPCharCtrl ctrl,UiCommand cmd)
        {
            Require(cmd.option=="voice","unsupported_control","Only Voice registration save is supported");
            var r=RegistrationOwner(ctrl,"voice",true);var input=(InputField)Field(r,"inputName");var button=(Button)Field(r,"buttonSave");var paths=(IList)Field(r,"listPath");
            Require(input!=null && button!=null && cmd.row==button.GetInstanceID() && cmd.name==input.text && !string.IsNullOrEmpty(cmd.name) && cmd.name.Length<=80 && !cmd.name.Any(char.IsControl) && cmd.number==paths.Count && cmd.value==true && ExactButton(button,r,"OnClickSave"),"selection_mismatch","Confirm current name, row count and exact native Save button");
            Require(Enabled(button),"control_disabled","Native Voice registration Save unavailable");
            var root=RegistrationDirectory("voice");var before=Directory.GetFiles(root,"*.dat");var o=(OCIChar)Field(ctrl,"m_OCIChar");var model=VoiceModel(o);
            Require(model.Length<=4096 && reservedRegistrationTime==null,"invalid_value","Bounded native voice list and no nested save required");
            var method=typeof(global::Studio.Utility).GetMethod("GetCurrentTime",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,Type.EmptyTypes,null);
            Require(method!=null && method.ReturnType==typeof(string),"unsupported_layout","Native timestamp method missing");
            var existing=Harmony.GetPatchInfo(method);
            Require(existing==null || !existing.Owners.Any(),"unsupported_layout","Native timestamp is already patched; cannot guarantee collision isolation");
            var harmony=new Harmony(RegistrationHarmonyId);string time=null,path=null;bool reserved=false,patched=false;
            try
            {
                // Reserve a native-format filename exclusively. The scoped main-thread hook
                // makes the native FileMode.Create writer target only this owned placeholder.
                var now=DateTime.Now;
                for(int i=0;i<1000;i++)
                {
                    time=now.AddMilliseconds(i).ToString("yyyy_MMdd_HHmm_ss_fff",CultureInfo.InvariantCulture);path=Path.Combine(root,time+".dat");
                    try{using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){}reserved=true;break;}
                    catch(IOException){if(!File.Exists(path))throw;}
                }
                Require(reserved,"save_failed","No collision-free registration timestamp available");
                var prefix=typeof(NativeCharacterStatusUiAdapter).GetMethod("ReservedRegistrationTimestamp",BindingFlags.Static|BindingFlags.NonPublic);
                harmony.Patch(method,prefix:new HarmonyMethod(prefix));patched=true;
                reservedRegistrationTime=time;reservedRegistrationCalls=0;
                Require((string)method.Invoke(null,null)==time && reservedRegistrationCalls==1,"unsupported_layout","Scoped timestamp hook failed preflight");
                reservedRegistrationCalls=0;button.onClick.Invoke();
                Require(reservedRegistrationCalls==1,"unexpected_readback","Native registration writer did not consume exact reserved timestamp");
                reservedRegistrationTime=null;
                var after=Directory.GetFiles(root,"*.dat");
                Require(after.Except(before,StringComparer.OrdinalIgnoreCase).SequenceEqual(new[]{path},StringComparer.OrdinalIgnoreCase) && before.All(f=>File.Exists(f)),"unexpected_readback","Native registration file delta differs");
                using(var stream=File.OpenRead(path))using(var reader=new BinaryReader(stream,Encoding.UTF8))
                {
                    Require(reader.ReadString()=="【voice】" && reader.ReadString()==cmd.name && reader.ReadInt32()==model.Length,"unexpected_readback","Native voice registration header differs");
                    foreach(var row in model)foreach(int x in row)Require(reader.ReadInt32()==x,"unexpected_readback","Native voice registration list differs");
                    Require(stream.Position==stream.Length,"unexpected_readback","Unexpected native voice registration trailing data");
                }
                var live=(IList)Field(r,"listPath");var nodes=(IDictionary)Field(r,"dicNode");
                var match=Enumerable.Range(0,live.Count).Where(i=>Path.GetFullPath((string)live[i]).Equals(path,StringComparison.OrdinalIgnoreCase)).ToArray();
                Require(match.Length==1 && nodes[match[0]] is StudioNode && RegistrationLabel((StudioNode)nodes[match[0]])==cmd.name,"unexpected_readback","Native voice registration list did not refresh exact saved file");
                return new{row=match[0],name=cmd.name,itemKey=RegistrationKey(RegistrationFile(root,path),(StudioNode)nodes[match[0]]),bytes=new FileInfo(path).Length,voiceCount=model.Length};
            }
            finally
            {
                reservedRegistrationTime=null;reservedRegistrationCalls=0;
                if(patched)harmony.Unpatch(method,HarmonyPatchType.Prefix,RegistrationHarmonyId);
                // An empty owned placeholder is safe to remove; preserve any written file on uncertain failure.
                if(reserved && File.Exists(path) && new FileInfo(path).Length==0)File.Delete(path);
            }
        }
#endif
    }
}
