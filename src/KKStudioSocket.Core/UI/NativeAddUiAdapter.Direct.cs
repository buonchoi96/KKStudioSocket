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
        private static bool ExactWorkspaceBinding(Button b,global::Studio.WorkspaceCtrl c,string name)
        {
            if(b==null)return false;
            var list=(System.Collections.IList)Field(Field(b.onClick,"m_Calls"),"m_RuntimeCalls");
            int count=0;
            foreach(var inv in list)
            {
                if(inv==null||inv.GetType().FullName!="UnityEngine.Events.InvokableCall")continue;
                var cb=Field(inv,"Delegate") as Delegate;
                if(cb==null)continue;
                count+=cb.GetInvocationList().Count(d=>object.ReferenceEquals(d.Target,c)&&d.Method.Name==name&&
                    d.Method.DeclaringType==typeof(global::Studio.WorkspaceCtrl)&&d.Method.GetParameters().Length==0);
            }
            return count==1;
        }
        private static Direct[] DirectRows()
        {
            var c=Active<global::Studio.WorkspaceCtrl>();
            if(!object.ReferenceEquals(Field(c,"treeNodeCtrl"),Studio().treeNodeCtrl))
                throw new UiCommandException("unsupported_layout","Native workspace tree controller mismatch");
            var rows=new List<Direct>();
            foreach(var kind in new[]{"Folder","Camera","Route"})
            {
                var b=(Button)Field(c,"button"+kind);
                if(ExactWorkspaceBinding(b,c,"OnClick"+kind))
                    rows.Add(new Direct{button=b,method="Add"+kind});
            }
            return rows.ToArray();
        }
        private static object DirectButtons()
        {
            return DirectRows().Select(x=>new{row=x.button.GetInstanceID(),name=x.button.gameObject.name,method=x.method,enabled=Enabled(x.button)}).ToArray();
        }
        private static object DirectBindingInventory()
        {
            var owner=Active<global::Studio.WorkspaceCtrl>();
            if(!ReferenceEquals(Field(owner,"treeNodeCtrl"),Studio().treeNodeCtrl))
                throw new UiCommandException("unsupported_layout","Native workspace tree controller mismatch");
            var buttons=Resources.FindObjectsOfTypeAll<Button>().Where(b=>b!=null&&b.gameObject.scene.IsValid()&&b.gameObject.scene.isLoaded).ToArray();
            var matches=new List<object>();
            int lightBindings=0;
            foreach(var b in buttons)
            {
                var evt=b.onClick;
                Action<string,string> record=(method,kind)=>{
                    if(method.IndexOf("Light",StringComparison.OrdinalIgnoreCase)>=0)lightBindings++;
                    matches.Add(new{row=b.GetInstanceID(),name=b.gameObject.name,method,kind,active=b.gameObject.activeInHierarchy,enabled=Enabled(b)});
                };
                for(int i=0;i<evt.GetPersistentEventCount();i++)
                    if(ReferenceEquals(evt.GetPersistentTarget(i),owner))record(evt.GetPersistentMethodName(i),"persistent");
                var list=(System.Collections.IList)Field(Field(evt,"m_Calls"),"m_RuntimeCalls");
                foreach(var inv in list)
                {
                    if(inv==null||inv.GetType().FullName!="UnityEngine.Events.InvokableCall")continue;
                    var cb=Field(inv,"Delegate") as Delegate;
                    if(cb==null)continue;
                    foreach(var d in cb.GetInvocationList())if(ReferenceEquals(d.Target,owner))record(d.Method.Name,"runtime");
                }
            }
            return new{buttonsScanned=buttons.Length,lightBindings,matches=matches.ToArray(),scope="Loaded scene Button events directly targeting exact WorkspaceCtrl"};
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
