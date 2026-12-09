using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        private sealed class Direct
        {
            public Button button;
            public string method;
        }
        private static Direct[] DirectRows()
        {
            var c=Active<global::Studio.AddButtonCtrl>();
            var allowed=new[]{"AddRoute","AddFolder","AddCamera","AddLight"};
            var rows=new List<Direct>();
            foreach(var b in c.GetComponentsInChildren<Button>(true))
            {
                var e=b.onClick;
                var a=Enumerable.Range(0,e.GetPersistentEventCount()).Where(i=>e.GetPersistentTarget(i)==Studio()&&allowed.Contains(e.GetPersistentMethodName(i))).ToArray();
                if(a.Length==1)
                {
                    var call=((System.Collections.IList)Field(Field(e,"m_PersistentCalls"),"m_Calls"))[a[0]];
                    if(Field(call,"m_Mode").ToString()!="Void")continue;
                    rows.Add(new Direct{button=b,method=e.GetPersistentMethodName(a[0])});
                }
            }
            return rows.ToArray();
        }
        private static object DirectButtons()
        {
            return DirectRows().Select(x=>new{row=x.button.GetInstanceID(),name=x.button.gameObject.name,method=x.method,enabled=Enabled(x.button)}).ToArray();
        }
        private static object AddDirect(UiCommand cmd)
        {
            var before=ConfirmCreate(cmd);
            var a=DirectRows().Where(x=>cmd.row==x.button.GetInstanceID()&&cmd.name==x.button.gameObject.name&&cmd.option==x.method).ToArray();
            if(a.Length!=1)throw new UiCommandException("selection_mismatch","Use exact live direct Add button identity");
            var r=a[0];Demand(Enabled(r.button));r.button.onClick.Invoke();
            var o=Added(before);
            if((r.method=="AddRoute"&&!(o is global::Studio.OCIRoute))||
                (r.method=="AddFolder"&&!(o is global::Studio.OCIFolder))||
                (r.method=="AddCamera"&&o.GetType().Name!="OCICamera")||
                (r.method=="AddLight"&&!(o is global::Studio.OCILight)))
                throw new UiCommandException("unexpected_readback","Native direct Add object type mismatch");
            return ObjectState(o);
        }
#endif
    }
}
