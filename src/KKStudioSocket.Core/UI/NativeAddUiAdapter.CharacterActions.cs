using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        private static global::Studio.OCIChar FindCharacter(int? id)
        {
            global::Studio.ObjectCtrlInfo o;
            if(!id.HasValue||!Studio().dicObjectCtrl.TryGetValue(id.Value,out o)||!(o is global::Studio.OCIChar))
                throw new UiCommandException("unsupported_object","Use an existing character object ID");
            return (global::Studio.OCIChar)o;
        }
        private static object CharacterObjectState(global::Studio.OCIChar c)
        {
            var info=c.charInfo;
            var root=info==null?null:info.objRoot;
            var body=info==null?null:info.objBody;
            var file=info==null?null:info.chaFile;
            return new{objectId=c.objectInfo.dicKey,sex=c.oiCharInfo.sex,
                file=file==null?null:Path.GetFileName(file.charaFileName),
                characterName=file==null?null:file.parameter.fullname,treeName=c.treeNodeObject.textName,
                rootPresent=root!=null,bodyPresent=body!=null,
                rendererCount=root==null?0:root.GetComponentsInChildren<Renderer>(true).Length,
                bodyRendererCount=body==null?0:body.GetComponentsInChildren<Renderer>(true).Length,
                selected=Studio().treeNodeCtrl.selectNodes.Contains(c.treeNodeObject)};
        }
        private static int[] CardTreeSelection()
        {
            return Studio().treeNodeCtrl.selectObjectCtrl.Select(x=>x.objectInfo.dicKey).OrderBy(x=>x).ToArray();
        }
        private static int[] CardGuideSelection()
        {
            return global::Studio.GuideObjectManager.Instance.selectObjectKey.OrderBy(x=>x).ToArray();
        }
        private static void RequireCardSelection(int[] expected)
        {
            if(!CardTreeSelection().SequenceEqual(expected)||!CardGuideSelection().SequenceEqual(expected))
                throw new UiCommandException("selection_mismatch","Exact tree and guide selection required");
        }
        private static object InvokeCharacter(UiCommand cmd,bool change)
        {
            var ids=ConfirmCreate(cmd);
            var c=CharacterList(cmd);
            var sort=CharacterSort(c);var r=ExactCard(c,cmd);
            if(sort.select!=r.index||sort.selectPath!=r.file||!CardSelected(r)||cmd.number!=r.index)
                throw new UiCommandException("selection_mismatch","Use exact currently selected card row");
            Demand(!(bool)Field(c,"isDelay"));
            var sex=(int)Field(c,"sex");
            string suffix=sex==1?"Female":"Male";
            var b=(Button)Field(c,change?"buttonChange":"buttonLoad");
            if(!ExactCharacterButton(b,c,(change?"ChangeChara":"LoadChara")+suffix))
                throw new UiCommandException("unsupported_layout","Native character action binding mismatch");
            global::Studio.OCIChar target=null;
            if(change)
            {
                target=FindCharacter(cmd.objectId);
                if(target.oiCharInfo.sex!=sex)throw new UiCommandException("unsupported_object","Character sex does not match browser");
                RequireCardSelection(new[]{target.objectInfo.dicKey});
            }
            else
            {
                if(cmd.objectId.HasValue)throw new UiCommandException("invalid_value","Load requires no target");
                RequireCardSelection(new int[0]);
            }
            Demand(Enabled(b));
            var prior=Studio().dicObjectCtrl.ToArray();
            var basename=Path.GetFileName(r.file);
            b.onClick.Invoke();
            var actual=change?target:Added(ids) as global::Studio.OCIChar;
            if(actual==null||actual.oiCharInfo.sex!=sex||actual.charInfo==null||
                actual.charInfo.chaFile==null||Path.GetFileName(actual.charInfo.chaFile.charaFileName)!=basename||
                prior.Any(x=>!Studio().dicObjectCtrl.ContainsKey(x.Key)||!object.ReferenceEquals(Studio().dicObjectCtrl[x.Key],x.Value))||
                Studio().dicObjectCtrl.Count!=ids.Length+(change?0:1))
                throw new UiCommandException("unexpected_readback","Native character action identity mismatch");
            return CharacterObjectState(actual);
        }
#endif
    }
}
