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
        private static int[] ConfirmedSelection(int[] ids,int minimum)
        {
            if(ids==null||ids.Length<minimum||ids.Length>32||ids.Distinct().Count()!=ids.Length||
                ids.Any(id=>!Studio().dicObjectCtrl.ContainsKey(id)))
                throw new UiCommandException("invalid_value","Use unique current scene selection IDs (maximum 32)");
            var expected=ids.OrderBy(x=>x).ToArray();
            RequireCardSelection(expected);
            return expected;
        }
        private static bool CompatibleCharacter(global::Studio.OCIChar c,int sex)
        {
            return c!=null&&(sex==0||sex==1)&&c.oiCharInfo.sex==sex&&
                (sex==1?c is global::Studio.OCICharFemale:c is global::Studio.OCICharMale);
        }
        private static string CharacterFile(global::Studio.OCIChar c)
        {
            return c==null||c.charInfo==null||c.charInfo.chaFile==null?null:c.charInfo.chaFile.charaFileName;
        }
        private static object InvokeCharacter(UiCommand cmd,bool change,bool batch=false)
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
            var targets=new global::Studio.OCIChar[0];
            if(batch)
            {
                if(cmd.objectId.HasValue||cmd.targetIds==null||cmd.targetIds.Length<2||
                    cmd.targetIds.Length>32||cmd.targetIds.Distinct().Count()!=cmd.targetIds.Length)
                    throw new UiCommandException("invalid_value","Use two or more explicit compatible targetIds; omit objectId");
                var selection=ConfirmedSelection(cmd.selectionIds,2);
                var selectedCharacters=selection.Select(id=>Studio().dicObjectCtrl[id] as global::Studio.OCIChar)
                    .Where(x=>x!=null).ToArray();
                // Vanilla uses selected guide keys; StudioOptimizations uses concrete tree character types.
                // Do not dispatch if their sex predicates could disagree.
                if(selectedCharacters.Any(x=>!CompatibleCharacter(x,x.oiCharInfo.sex)))
                    throw new UiCommandException("unsupported_object","Native character type/sex mismatch");
                targets=selectedCharacters.Where(x=>CompatibleCharacter(x,sex)).OrderBy(x=>x.objectInfo.dicKey).ToArray();
                if(!targets.Select(x=>x.objectInfo.dicKey).SequenceEqual(cmd.targetIds.OrderBy(x=>x)))
                    throw new UiCommandException("selection_mismatch","Confirm the entire compatible selected target set");
            }
            else if(change)
            {
                if(cmd.selectionIds!=null||cmd.targetIds!=null)
                    throw new UiCommandException("invalid_value","Use changeCharacters for explicit batch selection");
                var target=FindCharacter(cmd.objectId);
                if(!CompatibleCharacter(target,sex))
                    throw new UiCommandException("unsupported_object","Character sex does not match browser");
                RequireCardSelection(new[]{target.objectInfo.dicKey});
                targets=new[]{target};
            }
            else
            {
                if(cmd.objectId.HasValue||cmd.targetIds!=null)
                    throw new UiCommandException("invalid_value","Load requires no target");
                // Existing callers remain fail-closed on nonempty selection.
                ConfirmedSelection(cmd.selectionIds??new int[0],0);
            }
            Demand(Enabled(b));
            var prior=Studio().dicObjectCtrl.ToArray();
            var unaffected=prior.Select(x=>x.Value as global::Studio.OCIChar)
                .Where(x=>x!=null&&!targets.Contains(x))
                .Select(x=>new{character=x,file=CharacterFile(x),name=x.treeNodeObject.textName}).ToArray();
            var basename=Path.GetFileName(r.file);
            b.onClick.Invoke();
            var actual=change?targets:new[]{Added(ids) as global::Studio.OCIChar};
            if(actual.Any(x=>!CompatibleCharacter(x,sex)||CharacterFile(x)==null||
                Path.GetFileName(CharacterFile(x))!=basename)||
                (!change&&actual[0].treeNodeObject.parent!=null)||
                prior.Any(x=>!Studio().dicObjectCtrl.ContainsKey(x.Key)||!object.ReferenceEquals(Studio().dicObjectCtrl[x.Key],x.Value))||
                unaffected.Any(x=>CharacterFile(x.character)!=x.file||x.character.treeNodeObject.textName!=x.name)||
                Studio().dicObjectCtrl.Count!=ids.Length+(change?0:1))
                throw new UiCommandException("unexpected_readback","Native character action identity mismatch");
            if(batch)return new{objectIds=actual.Select(x=>x.objectInfo.dicKey).ToArray(),characters=actual.Select(CharacterObjectState).ToArray()};
            return CharacterObjectState(actual[0]);
        }
#endif
    }
}
