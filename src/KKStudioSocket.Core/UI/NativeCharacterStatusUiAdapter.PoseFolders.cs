using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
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
        private const string PoseHooksType="KK_Plugins.PoseTools.Hooks";
        private static string PoseBaseDirectory()
        {
            return Path.GetFullPath(Path.Combine(Path.Combine(UserData.Path,"studio"),"pose")).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        }
        private static string CheckedPoseDirectory(DirectoryInfo directory)
        {
            Require(directory!=null,"unsupported_folder","PoseTools directory missing");
            string path=Path.GetFullPath(directory.FullName).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),root=PoseBaseDirectory();
            Require(path.Equals(root,StringComparison.OrdinalIgnoreCase) || path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"unsupported_folder","PoseTools directory outside native pose root");
            for(var d=new DirectoryInfo(path);d!=null;d=d.Parent)
                Require(d.Exists && (d.Attributes&FileAttributes.ReparsePoint)==0,"unsupported_folder","Ordinary pose directory required");
            return path;
        }
        private static Type PoseToolsPluginType()
        {
            var method=typeof(global::Studio.PauseRegistrationList).GetMethod("InitList",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance,null,Type.EmptyTypes,null);
            Require(method!=null,"unsupported_layout","Native pose list initialization missing");
            var patches=Harmony.GetPatchInfo(method);
            if(patches==null || !patches.Owners.Any())return null;
            var pre=patches.Prefixes.Where(p=>p.PatchMethod!=null && p.PatchMethod.DeclaringType!=null && p.PatchMethod.DeclaringType.FullName==PoseHooksType && p.PatchMethod.Name=="PauseRegistrationList_InitList_Prefix").ToArray();
            var post=patches.Postfixes.Where(p=>p.PatchMethod!=null && p.PatchMethod.DeclaringType!=null && p.PatchMethod.DeclaringType.FullName==PoseHooksType && p.PatchMethod.Name=="PauseRegistrationList_InitList_Postfix").ToArray();
            Require(pre.Length==1 && post.Length==1 && patches.Prefixes.Count==1 && patches.Postfixes.Count==1 && patches.Transpilers.Count==0 && patches.Finalizers.Count==0 && pre[0].owner==post[0].owner && pre[0].PatchMethod.DeclaringType.Assembly==post[0].PatchMethod.DeclaringType.Assembly,"unsupported_layout","Unknown native pose list patch ABI");
            var t=pre[0].PatchMethod.DeclaringType.Assembly.GetType("KK_Plugins.PoseTools.Plugin",false);
            Require(t!=null,"unsupported_layout","PoseTools plugin owner unavailable");return t;
        }
        private static object PoseStatic(Type t,string name)
        {
            var f=t.GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            Require(f!=null,"unsupported_layout","PoseTools static field missing: "+name);return f.GetValue(null);
        }
        private static string PoseCurrentDirectory()
        {
            var t=PoseToolsPluginType();return CheckedPoseDirectory(t==null?new DirectoryInfo(PoseBaseDirectory()):PoseStatic(t,"CurrentDirectory") as DirectoryInfo);
        }
        private static bool PoseToolsFileBinding(Delegate d,MonoBehaviour r,int row)
        {
            if(d.Target==null || d.Method.Name!="<PauseRegistrationList_InitList_Prefix>b__0" || d.Target.GetType().FullName!=PoseHooksType+"+<>c__DisplayClass0_1")return false;
            var t=PoseToolsPluginType();return t!=null && d.Target.GetType().Assembly==t.Assembly && object.ReferenceEquals(Field(Field(d.Target,"CS$<>8__locals1"),"__instance"),r) && (int)Field(d.Target,"no")==row;
        }
        private sealed class PoseFolderEntry
        {
            public int Row;
            public StudioNode Node;
            public Button Button;
            public string Target,Name,Key;
            public bool Parent;
        }
        private static string PoseFolderKey(string path,int id)
        {
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(path.ToUpperInvariant()+"|"+id))).Replace("-","");
        }
        private static PoseFolderEntry[] PoseFolderEntries(MonoBehaviour r,Type plugin,string current)
        {
            var root=Field(r,"transformRoot") as Transform;
            Require(root!=null && object.ReferenceEquals(PoseStatic(plugin,"v_transformRoot"),root),"unsupported_layout","PoseTools folder root owner differs");
            var files=(IDictionary)Field(r,"dicNode");var rows=new List<PoseFolderEntry>();
            for(int i=0;i<root.childCount;i++)
            {
                var n=root.GetChild(i).GetComponent<StudioNode>();
                if(n==null || !n.gameObject.activeInHierarchy || files.Values.Cast<StudioNode>().Contains(n))continue;
                var b=Field(n,"m_Button") as Button;
                var callbacks=RuntimeDelegates(b).Where(d=>d.Target!=null && d.Target.GetType().Assembly==plugin.Assembly).ToArray();
                var matches=new List<PoseFolderEntry>();
                foreach(var d in callbacks)
                {
                    string type=d.Target.GetType().FullName;DirectoryInfo target=null;bool parent=false;
                    if(type==PoseHooksType+"+<>c__DisplayClass1_0" && d.Method.Name=="<PauseRegistrationList_InitList_Postfix>b__0" && object.ReferenceEquals(Field(d.Target,"__instance"),r))
                    {parent=true;target=new DirectoryInfo(current).Parent;if(current.Equals(PoseBaseDirectory(),StringComparison.OrdinalIgnoreCase))continue;}
                    else if(type==PoseHooksType+"+<>c__DisplayClass1_1" && d.Method.Name=="<PauseRegistrationList_InitList_Postfix>b__1" && object.ReferenceEquals(Field(Field(d.Target,"CS$<>8__locals1"),"__instance"),r))
                    {target=Field(d.Target,"subDir") as DirectoryInfo;if(target==null || target.Parent==null || !target.Parent.FullName.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Equals(current,StringComparison.OrdinalIgnoreCase))continue;}
                    else continue;
                    string path;
                    try{path=CheckedPoseDirectory(target);}catch(UiCommandException){continue;}
                    string label=RegistrationLabel(n);
                    if(label!=(parent?"..":"["+target.Name+"]"))continue;
                    matches.Add(new PoseFolderEntry{Row=i,Node=n,Button=b,Target=path,Parent=parent,Name=label,Key=PoseFolderKey(path,n.GetInstanceID())});
                }
                Require(matches.Count<=1,"unsupported_layout","Ambiguous PoseTools folder binding");
                if(matches.Count==1)rows.Add(matches[0]);
            }
            Require(rows.Select(x=>x.Target).Distinct(StringComparer.OrdinalIgnoreCase).Count()==rows.Count,"unsupported_layout","Duplicate PoseTools folder target");return rows.ToArray();
        }
        private static object PoseFolders(MPCharCtrl ctrl,UiCommand cmd)
        {
            var r=RegistrationOwner(ctrl,"pose",true);var plugin=PoseToolsPluginType();string current=PoseCurrentDirectory();
            Require(cmd.offset>=0 && cmd.limit>0 && cmd.limit<=100,"invalid_value","Use pose folder pagination up to 100");
            var rows=plugin==null?new PoseFolderEntry[0]:PoseFolderEntries(r,plugin,current);
            return new{available=plugin!=null,saveFormat=plugin!=null&&PoseConfigBool(plugin,"ConfigSavePng")?"png":"dat",folderKey=PoseFolderKey(current,r.GetInstanceID()),atRoot=current.Equals(PoseBaseDirectory(),StringComparison.OrdinalIgnoreCase),folderCount=rows.Length,fileCount=((IList)Field(r,"listPath")).Count,selected=(int)Field(r,"select"),items=rows.Skip(cmd.offset).Take(cmd.limit).Select(x=>new{row=x.Row,name=x.Name,itemKey=x.Key,nodeId=x.Node.GetInstanceID(),buttonId=x.Button.GetInstanceID(),parent=x.Parent,enabled=Enabled(x.Button)}).ToArray()};
        }
        private static object NavigatePoseFolder(MPCharCtrl ctrl,UiCommand cmd)
        {
            var r=RegistrationOwner(ctrl,"pose",true);var plugin=PoseToolsPluginType();string current=PoseCurrentDirectory();
            Require(plugin!=null,"unsupported_control","PoseTools folder navigation unavailable");
            Require(cmd.filter==PoseFolderKey(current,r.GetInstanceID()) && cmd.value==true,"selection_mismatch","Confirm exact current pose folder");
            var rows=PoseFolderEntries(r,plugin,current);var match=rows.Where(x=>cmd.row==x.Row && cmd.itemKey==x.Key && cmd.name==x.Name && cmd.number==x.Button.GetInstanceID()).ToArray();
            Require(match.Length==1,"selection_mismatch","Confirm exact bound PoseTools folder button");var entry=match[0];Require(Enabled(entry.Button),"control_disabled","Native pose folder button disabled");
            entry.Button.onClick.Invoke();
            Require(object.ReferenceEquals(RegistrationOwner(ctrl,"pose",true),r) && PoseCurrentDirectory().Equals(entry.Target,StringComparison.OrdinalIgnoreCase) && (int)Field(r,"select")==-1,"unexpected_readback","Native PoseTools navigation differs");
            return PoseFolders(ctrl,cmd);
        }
#endif
    }
}
