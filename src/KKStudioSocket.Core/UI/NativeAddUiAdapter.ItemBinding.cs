using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        // Explicit diagnostic; default catalog response stays compact.
        private static object ItemBindingState(global::Studio.ItemList c,UiCommand cmd)
        {
            var native=typeof(global::Studio.ItemList).GetMethod("InitList",
                BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{typeof(int),typeof(int)},null);
            if(native==null||native.Module.ModuleVersionId!=new Guid("24b68f41-fe8c-4fca-8a8e-43730a27bc25"))
                throw new UiCommandException("unsupported_layout","Unreviewed native ItemList.InitList ABI");
            var patches=Harmony.GetPatchInfo(native);
            var rows=DynamicRows(c,false);
            var root=(UnityEngine.Transform)Field(c,"transformRoot");
            var nodes=root.GetComponentsInChildren<global::Studio.StudioNode>(true).Where(n=>n.gameObject.activeInHierarchy).ToArray();
            int vanilla=0,optimized=0;
            foreach(var n in nodes)
            {
                if(BoundId(n.buttonUI,c,"<InitList>c__AnonStorey0","no").HasValue)vanilla++;
                else if(BoundId(n.buttonUI,c,"<InitList>c__AnonStorey0","no",n).HasValue)optimized++;
            }
            return new{group=(int)Field(c,"group"),category=(int)Field(c,"category"),activeNodes=nodes.Length,boundRows=rows.Length,
                vanillaRows=vanilla,optimizedRows=optimized,
                prefixes=patches==null?new string[0]:patches.Prefixes.Select(x=>x.owner).ToArray(),
                postfixes=patches==null?new string[0]:patches.Postfixes.Select(x=>x.owner).ToArray(),
                transpilers=patches==null?new string[0]:patches.Transpilers.Select(x=>x.owner).ToArray(),
                finalizers=patches==null?new string[0]:patches.Finalizers.Select(x=>x.owner).ToArray(),
                page=Page(rows,-1,cmd)};
        }
#endif
    }
}
