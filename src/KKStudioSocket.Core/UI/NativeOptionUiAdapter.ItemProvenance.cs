using System;
using System.Linq;
using System.Reflection;
using System.Collections;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeOptionUiAdapter
    {
#if KK
        // Read-only, audited installed Sideloader resolver. Compact catalog remains unchanged.
        private static MethodInfo FKItemResolver()
        {
            const string typeName="Sideloader.AutoResolver.UniversalAutoResolver";
            var matches=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(typeName,false)).Where(t=>t!=null).ToArray();
            if(matches.Length!=1||(matches[0].Module.ModuleVersionId!=new Guid("5de8995b-8cfb-4285-b4b6-0f8b86e665fa")&&matches[0].Module.ModuleVersionId!=new Guid("be90ecca-2146-4f28-9977-beb93d5476c1")))
                throw new UiCommandException("unsupported_layout","Exact reviewed Sideloader resolver unavailable");
            var m=matches[0].GetMethod("GetStudioResolveInfos",BindingFlags.Static|BindingFlags.Public,null,new[]{typeof(int),typeof(bool)},null);
            if(m==null||!typeof(IEnumerable).IsAssignableFrom(m.ReturnType)||HasPatches(m))
                throw new UiCommandException("unsupported_layout","Unreviewed Sideloader resolver method");
            return m;
        }
        private static object FKItemResolutionValue(object row,string name,Type valueType)
        {
            var p=row.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public);
            if(p==null||p.PropertyType!=valueType||!p.CanRead)
                throw new UiCommandException("unsupported_layout","Unexpected Sideloader resolution field");
            var m=p.GetGetMethod();
            if(m==null||HasPatches(m))
                throw new UiCommandException("unsupported_layout","Unexpected Sideloader resolution getter");
            return p.GetValue(row,null);
        }
        private static object[] FKItemResolutions(MethodInfo resolver,int localSlot)
        {
            var rows=resolver.Invoke(null,new object[]{localSlot,true}) as IEnumerable;
            if(rows==null)throw new UiCommandException("unsupported_layout","Missing Sideloader item resolutions");
            return rows.Cast<object>().Take(33).Select(r=>{
                if(r==null||r.GetType().FullName!="Sideloader.AutoResolver.StudioResolveInfo"||r.GetType().Module!=resolver.Module)
                    throw new UiCommandException("unsupported_layout","Unexpected Sideloader item resolution type");
                var local=(int)FKItemResolutionValue(r,"LocalSlot",typeof(int));
                var isItem=(bool)FKItemResolutionValue(r,"ResolveItem",typeof(bool));
                if(local!=localSlot||!isItem)throw new UiCommandException("unexpected_readback","Sideloader resolution identity mismatch");
                return (object)new{guid=(string)FKItemResolutionValue(r,"GUID",typeof(string)),
                    slot=(int)FKItemResolutionValue(r,"Slot",typeof(int)),localSlot=local,
                    group=(int)FKItemResolutionValue(r,"Group",typeof(int)),category=(int)FKItemResolutionValue(r,"Category",typeof(int))};
            }).ToArray();
        }
#endif
    }
}
