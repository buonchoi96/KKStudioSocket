using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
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
        private sealed class PoseModelSnapshot
        {
            public int[] Anime;
            public float Time;
            public bool[] IK,FK,Expression;
            public Dictionary<int,float[]> IKValues,FKValues;
        }
        private static Dictionary<int,float[]> PoseAmounts(object owner,string name)
        {
            var result=new Dictionary<int,float[]>();var entries=(IDictionary)Field(owner,name);
            foreach(DictionaryEntry entry in entries)
            {
                var p=(Vector3)Field(entry.Value,"m_Pos");var r=(Vector3)Field(entry.Value,"m_Rot");var s=(Vector3)Field(entry.Value,"m_Scale");
                result.Add((int)entry.Key,new[]{p.x,p.y,p.z,r.x,r.y,r.z,s.x,s.y,s.z});
            }
            return result;
        }
        private static PoseModelSnapshot CapturePoseModel(OCIChar o)
        {
            var t=typeof(global::Studio.PauseCtrl).GetNestedType("FileInfo",BindingFlags.Public|BindingFlags.NonPublic);
            Require(t!=null,"unsupported_layout","Native pose model unavailable");
            var constructor=t.GetConstructor(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(OCIChar)},null);
            Require(constructor!=null,"unsupported_layout","Native pose model constructor unavailable");var snapshot=constructor.Invoke(new object[]{o});
            return new PoseModelSnapshot{Anime=new[]{(int)Field(snapshot,"group"),(int)Field(snapshot,"category"),(int)Field(snapshot,"no")},Time=(float)Field(snapshot,"normalizedTime"),
                IK=new[]{(bool)Field(snapshot,"enableIK")}.Concat((bool[])Field(snapshot,"activeIK")).ToArray(),FK=new[]{(bool)Field(snapshot,"enableFK")}.Concat((bool[])Field(snapshot,"activeFK")).ToArray(),Expression=((bool[])Field(snapshot,"expression")).ToArray(),IKValues=PoseAmounts(snapshot,"dicIK"),FKValues=PoseAmounts(snapshot,"dicFK")};
        }
        private static string PoseModelKey(PoseModelSnapshot m)
        {
            using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))
            {
                foreach(int i in m.Anime)writer.Write(i);
                foreach(bool b in m.IK.Concat(m.FK).Concat(m.Expression))writer.Write(b);
                foreach(var dict in new[]{m.IKValues,m.FKValues}){writer.Write(dict.Count);foreach(var row in dict.OrderBy(x=>x.Key)){writer.Write(row.Key);foreach(float x in row.Value)writer.Write(x);}}
                writer.Flush();stream.Position=0;return RegistrationHash(stream);
            }
        }
        private static object PoseModelState(MPCharCtrl ctrl)
        {
            RegistrationOwner(ctrl,"pose",true);var o=(OCIChar)Field(ctrl,"m_OCIChar");var m=CapturePoseModel(o);
            return new{objectId=o.objectInfo.dicKey,anime=m.Anime,normalizedTime=m.Time,ik=m.IK,fk=m.FK,expression=m.Expression,ikCount=m.IKValues.Count,fkCount=m.FKValues.Count,modelKey=PoseModelKey(m)};
        }
        private static string BoundedPoseString(BinaryReader r,int maximum)
        {
            int n=0,shift=0;byte b;
            do{Require(shift<=21,"unsupported_file","Invalid pose string size");b=r.ReadByte();n|=(b&127)<<shift;shift+=7;}while((b&128)!=0);
            Require(n>=0 && n<=maximum && n<=r.BaseStream.Length-r.BaseStream.Position,"unsupported_file","Pose string exceeds bound");return new UTF8Encoding(false,true).GetString(r.ReadBytes(n));
        }
        private static bool[] ReadPoseFlags(BinaryReader r,int n)
        {
            var flags=new bool[n];for(int i=0;i<n;i++){byte b=r.ReadByte();Require(b<=1,"unsupported_file","Invalid native pose flag");flags[i]=b!=0;}return flags;
        }
        private static Dictionary<int,float[]> ReadPoseAmounts(BinaryReader r)
        {
            int count=r.ReadInt32();Require(count>=0 && count<=4096 && 40L*count<=r.BaseStream.Length-r.BaseStream.Position,"unsupported_file","Native pose transform count exceeds bound");
            var result=new Dictionary<int,float[]>();for(int i=0;i<count;i++)
            {
                int key=r.ReadInt32();Require(!result.ContainsKey(key),"unsupported_file","Duplicate native pose transform key");var values=new float[9];
                for(int j=0;j<9;j++){values[j]=r.ReadSingle();Require(!float.IsNaN(values[j])&&!float.IsInfinity(values[j]),"unsupported_file","Invalid native pose transform");}result.Add(key,values);
            }
            return result;
        }
        private static void SkipPosePng(BinaryReader r)
        {
            Require(r.ReadBytes(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),"unsupported_file","Invalid pose PNG signature");
            for(int i=0;i<4096;i++)
            {
                var length=r.ReadBytes(4);Require(length.Length==4,"unsupported_file","Truncated pose PNG chunk");long n=((long)length[0]<<24)|((long)length[1]<<16)|((long)length[2]<<8)|length[3];
                var type=r.ReadBytes(4);Require(type.Length==4 && n>=0 && n+4<=r.BaseStream.Length-r.BaseStream.Position,"unsupported_file","Invalid pose PNG chunk length");
                r.BaseStream.Seek(n+4,SeekOrigin.Current);
                if(Encoding.ASCII.GetString(type)=="IEND"){Require(n==0,"unsupported_file","Invalid PNG end chunk");return;}
            }
            throw new UiCommandException("unsupported_file","Pose PNG chunk bound exceeded");
        }
        private static PoseModelSnapshot ReadPoseModel(Stream stream,bool png,string name,int sex,out int extensionBytes)
        {
            Require(stream.Length>0 && stream.Length<=8*1024*1024,"unsupported_file","Bounded pose payload required");
            using(var r=new BinaryReader(new MemoryStream(ReadRegistrationBytes(stream)),new UTF8Encoding(false,true)))
            {
                if(png)SkipPosePng(r);
                Require(BoundedPoseString(r,32)=="\u3010pose\u3011" && r.ReadInt32()==101 && r.ReadInt32()==sex && BoundedPoseString(r,512)==name,"unsupported_file","Native pose header/version/sex/name differs");
                var m=new PoseModelSnapshot{Anime=new[]{r.ReadInt32(),r.ReadInt32(),r.ReadInt32()},Time=r.ReadSingle(),IK=ReadPoseFlags(r,6),IKValues=ReadPoseAmounts(r),FK=ReadPoseFlags(r,8),FKValues=ReadPoseAmounts(r),Expression=ReadPoseFlags(r,4)};
                Require(!float.IsNaN(m.Time)&&!float.IsInfinity(m.Time),"unsupported_file","Invalid native pose normalized time");extensionBytes=0;
                if(r.BaseStream.Position<r.BaseStream.Length)
                {
                    Require(BoundedPoseString(r,16)=="KKEx","unsupported_file","Unknown native pose extension marker");int version=r.ReadInt32();extensionBytes=r.ReadInt32();Require(version>0 && extensionBytes>0 && extensionBytes==r.BaseStream.Length-r.BaseStream.Position,"unsupported_file","Invalid bounded pose extension length");
                }
                return m;
            }
        }
        private static bool PoseConfigBool(Type t,string property)
        {
            var p=t.GetProperty(property,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            Require(p!=null,"unsupported_layout","PoseTools config property missing");var entry=p.GetValue(null,null);var value=entry==null?null:entry.GetType().GetProperty("Value");
            Require(value!=null && value.PropertyType==typeof(bool),"unsupported_layout","PoseTools config entry differs");return (bool)value.GetValue(entry,null);
        }
        private static void RequirePoseSaveAbi(Type plugin)
        {
            var save=typeof(global::Studio.PauseCtrl).GetMethod("Save",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,new[]{typeof(OCIChar),typeof(string)},null);
            Require(save!=null,"unsupported_layout","Native pose Save missing");var patch=Harmony.GetPatchInfo(save);
            Require(patch!=null && patch.Prefixes.Count==2 && patch.Postfixes.Count==0 && patch.Transpilers.Count==0 && patch.Finalizers.Count==0,"unsupported_layout","Unknown native pose Save patch set");
            Require(patch.Prefixes.Count(p=>p.PatchMethod.DeclaringType.FullName==PoseHooksType && p.PatchMethod.DeclaringType.Assembly==plugin.Assembly && p.PatchMethod.Name=="PoseSavePatch")==1 && patch.Prefixes.Count(p=>p.PatchMethod.DeclaringType.FullName=="ExtensibleSaveFormat.ExtendedSave+Hooks" && p.PatchMethod.Name=="PauseCtrl_Save")==1,"unsupported_layout","Unknown native pose Save callbacks");
            var t=typeof(global::Studio.PauseCtrl).GetNestedType("FileInfo",BindingFlags.Public|BindingFlags.NonPublic);var fileSave=t==null?null:t.GetMethod("Save",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,new[]{typeof(BinaryWriter)},null);
            Require(fileSave!=null,"unsupported_layout","Native pose serialization missing");var ext=Harmony.GetPatchInfo(fileSave);
            Require(ext!=null && ext.Prefixes.Count==0 && ext.Postfixes.Count==1 && ext.Transpilers.Count==0 && ext.Finalizers.Count==0 && ext.Postfixes[0].PatchMethod.DeclaringType.FullName=="ExtensibleSaveFormat.ExtendedSave+Hooks" && ext.Postfixes[0].PatchMethod.Name=="PauseCtrl_FileInfo_Save","unsupported_layout","Unknown pose serialization patch set");
        }
        private static object SavePoseRegistration(MPCharCtrl ctrl,UiCommand cmd)
        {
            var r=RegistrationOwner(ctrl,"pose",true);var plugin=PoseToolsPluginType();
            Require(plugin!=null,"unsupported_control","Known PoseTools save ABI required");RequirePoseSaveAbi(plugin);
            bool png=PoseConfigBool(plugin,"ConfigSavePng");string format=png?"png":"dat";
            Require((cmd.option==format || (png&&string.IsNullOrEmpty(cmd.option))) && (!png||PoseConfigBool(plugin,"ConfigPoseNamePrefix")),"unsupported_control","Confirm current PoseTools save format and PNG name-prefix configuration");
            var current=PoseCurrentDirectory();var input=(InputField)Field(r,"inputName");var button=(Button)Field(r,"buttonSave");var paths=(IList)Field(r,"listPath");
            Require(input!=null && button!=null && cmd.row==button.GetInstanceID() && cmd.number==paths.Count && cmd.value==true && cmd.name==input.text && cmd.filter==PoseFolderKey(current,r.GetInstanceID()) && ExactButton(button,r,"OnClickSave"),"selection_mismatch","Confirm exact current pose folder, name, count and native Save button");
            Require(Enabled(button),"control_disabled","Native pose Save unavailable");
            Require(!string.IsNullOrEmpty(cmd.name) && cmd.name.Length<=64 && cmd.name.All(c=>char.IsLetterOrDigit(c)||c=='_'||c=='-'||c==' ') && cmd.name.Trim()==cmd.name,"invalid_value","Use a bounded ordinary pose filename prefix");
            var o=(OCIChar)Field(ctrl,"m_OCIChar");var model=CapturePoseModel(o);var modelKey=PoseModelKey(model);Require(cmd.itemKey==modelKey,"target_changed","Confirm current native pose model key");
            var directoryField=plugin.GetField("CurrentDirectory",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);var original=directoryField==null?null:directoryField.GetValue(null) as DirectoryInfo;
            Require(original!=null && original.FullName.Equals(current,StringComparison.OrdinalIgnoreCase),"unsupported_layout","PoseTools directory owner differs");
            var init=typeof(global::Studio.PauseRegistrationList).GetMethod("InitList",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,Type.EmptyTypes,null);
            var method=typeof(global::Studio.Utility).GetMethod("GetCurrentTime",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static,null,Type.EmptyTypes,null);
            Require(init!=null && method!=null && method.ReturnType==typeof(string) && reservedRegistrationTime==null,"unsupported_layout","Native pose refresh/timestamp unavailable");var existing=Harmony.GetPatchInfo(method);Require(existing==null||!existing.Owners.Any(),"unsupported_layout","Native fallback timestamp already patched");
            string root=PoseBaseDirectory(),stage=Path.Combine(root,"KKStudioSocket_PoseStage_"+Guid.NewGuid().ToString("N"));Require(!Directory.Exists(stage)&&!File.Exists(stage),"save_failed","Pose stage collision");
            string fallback=null,stamp=null;bool reserved=false,patched=false,stageCreated=false;var harmony=new Harmony(RegistrationHarmonyId);string published=null;int extensionBytes=0;
            try
            {
                Directory.CreateDirectory(stage);stageCreated=true;CheckedPoseDirectory(new DirectoryInfo(stage));Require(!Directory.GetFileSystemEntries(stage).Any(),"save_failed","Pose stage must be empty");
                var now=DateTime.Now;
                for(int i=0;i<1000;i++)
                {
                    stamp=now.AddMilliseconds(i).ToString("yyyy_MMdd_HHmm_ss_fff",CultureInfo.InvariantCulture);fallback=Path.Combine(root,stamp+".dat");
                    try{using(var file=new FileStream(fallback,FileMode.CreateNew,FileAccess.Write,FileShare.None)){}reserved=true;break;}catch(IOException){if(!File.Exists(fallback))throw;}
                }
                Require(reserved,"save_failed","No collision-free native fallback timestamp available");
                var prefix=typeof(NativeCharacterStatusUiAdapter).GetMethod("ReservedRegistrationTimestamp",BindingFlags.Static|BindingFlags.NonPublic);harmony.Patch(method,prefix:new HarmonyMethod(prefix));patched=true;
                reservedRegistrationTime=stamp;reservedRegistrationCalls=0;Require((string)method.Invoke(null,null)==stamp && reservedRegistrationCalls==1,"unsupported_layout","Native fallback timestamp preflight failed");reservedRegistrationCalls=0;
                directoryField.SetValue(null,new DirectoryInfo(stage));Require(PoseCurrentDirectory().Equals(stage,StringComparison.OrdinalIgnoreCase),"unexpected_readback","Pose stage routing differs");
                button.onClick.Invoke();
                var files=Directory.GetFileSystemEntries(stage);FileInfo f;
                if(png)
                {
                    Require(reservedRegistrationCalls==0 && new FileInfo(fallback).Length==0,"save_failed","PoseTools fell back to native DAT writer; preserve uncertain output");
                    Require(files.Length==1 && File.Exists(files[0]),"unexpected_readback","Expected exactly one native staged PNG");f=RegistrationFile(stage,files[0],true);
                    Require(f.Extension.Equals(".png",StringComparison.OrdinalIgnoreCase) && f.Name.StartsWith(cmd.name+"_",StringComparison.Ordinal),"unexpected_readback","Native pose PNG filename differs");
                }
                else
                {
                    Require(reservedRegistrationCalls==1 && files.Length==0 && new FileInfo(fallback).Length>0,"save_failed","Expected exactly one reserved native DAT write; preserve uncertain output");f=RegistrationFile(root,fallback,true);
                }
                reservedRegistrationTime=null;
                using(var stream=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    var saved=ReadPoseModel(stream,png,cmd.name,o.oiCharInfo.sex,out extensionBytes);
                    Require(PoseModelKey(saved)==modelKey && Math.Abs(saved.Time-model.Time)<=0.05f && extensionBytes>0,"unexpected_readback","Native saved pose model or extension differs");
                }
                Require(PoseModelKey(CapturePoseModel(o))==modelKey,"unexpected_readback","Native pose changed during save");
                published=Path.Combine(current,f.Name);if(!published.Equals(f.FullName,StringComparison.OrdinalIgnoreCase)){Require(!File.Exists(published)&&!Directory.Exists(published),"save_failed","Native pose destination already exists");File.Move(f.FullName,published);}
            }
            finally
            {
                reservedRegistrationTime=null;reservedRegistrationCalls=0;if(patched)harmony.Unpatch(method,HarmonyPatchType.Prefix,RegistrationHarmonyId);
                directoryField.SetValue(null,original);
                if(reserved && File.Exists(fallback) && new FileInfo(fallback).Length==0)File.Delete(fallback);
                if(stageCreated && Directory.Exists(stage) && !Directory.GetFileSystemEntries(stage).Any())Directory.Delete(stage);
                init.Invoke(r,null);
            }
            Require(published!=null && PoseCurrentDirectory().Equals(current,StringComparison.OrdinalIgnoreCase),"unexpected_readback","Native pose directory restore differs");
            var live=(IList)Field(r,"listPath");var nodes=(IDictionary)Field(r,"dicNode");var match=Enumerable.Range(0,live.Count).Where(i=>Path.GetFullPath((string)live[i]).Equals(published,StringComparison.OrdinalIgnoreCase)).ToArray();
            Require(match.Length==1 && nodes[match[0]] is StudioNode && RegistrationLabel((StudioNode)nodes[match[0]])==cmd.name && RegistrationRowBinding((StudioNode)nodes[match[0]],r,match[0],"pose"),"unexpected_readback","Native pose refreshed row differs");
            var savedFile=RegistrationFile(current,published,true);var savedHash=RegistrationHash(published);RememberPoseSave(published,savedHash,modelKey,o);return new{row=match[0],name=cmd.name,itemKey=RegistrationKey(savedFile,(StudioNode)nodes[match[0]]),sha256=savedHash,bytes=savedFile.Length,modelKey,extensionBytes,format};
        }
#endif
    }
}
