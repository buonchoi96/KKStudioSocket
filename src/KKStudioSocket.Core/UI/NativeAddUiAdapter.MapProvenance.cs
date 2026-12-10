using System;
using System.Linq;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        // Opt-in bounded metadata; the compact native map catalog remains unchanged.
        private static object MapProvenance(global::Studio.MapList menu,UiCommand cmd)
        {
            int selected=Current(menu);
            var rows=KeyedRows(menu).Where(x=>string.IsNullOrEmpty(cmd.search)||
                (x.name??"").IndexOf(cmd.search,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            var catalog=global::Studio.Info.Instance.dicMapLoadInfo;
            return new{selected,total=rows.Length,items=rows.Skip(cmd.offset).Take(cmd.limit).Select(x=>{
                global::Studio.Info.MapLoadInfo info;
                if(x.id==-1)return (object)new{id=x.id,name=x.name,selected=x.id==selected,enabled=Enabled(x.button),
                    manifest=(string)null,bundlePath=(string)null,fileName=(string)null};
                if(!catalog.TryGetValue(x.id,out info)||info==null)
                    throw new UiCommandException("unexpected_readback","Native map catalog identity changed");
                return new{id=x.id,name=x.name,selected=x.id==selected,enabled=Enabled(x.button),
                    manifest=info.manifest,bundlePath=info.bundlePath,fileName=info.fileName};
            }).ToArray()};
        }
#endif
    }
}
