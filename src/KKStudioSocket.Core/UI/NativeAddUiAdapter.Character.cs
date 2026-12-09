using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        private static global::Studio.CharaList CharacterList(UiCommand cmd)
        {
            var c=Active<global::Studio.CharaList>();
            if(cmd.option!="male"&&cmd.option!="female")throw new UiCommandException("invalid_value","Use male or female");
            if((int)Field(c,"sex")!=(cmd.option=="female"?1:0))
                throw new UiCommandException("selection_mismatch","Open the exact character browser");
            if(!c.isInit)throw new UiCommandException("not_ready","Native character browser not initialized");
            return c;
        }
        private static global::Studio.CharaFileSort CharacterSort(global::Studio.CharaList c)
        {
            return (global::Studio.CharaFileSort)Field(c,"charaFileSort");
        }
        private static List<global::Studio.CharaFileInfo> CharacterRows(global::Studio.CharaList c)
        {
            var rows=CharacterSort(c).cfiList;
            if(rows==null||rows.Any(r=>r==null)||rows.Where((r,i)=>r.index!=i).Any())
                throw new UiCommandException("unsupported_layout","Native card list index mismatch");
            return rows;
        }
        private static bool CardDelegate(Delegate d,global::Studio.CharaList c,global::Studio.CharaFileInfo r,string method)
        {
            return d!=null&&d.Target!=null&&d.Method.Name==method&&
                d.Target.GetType().FullName=="Studio.CharaList+<InitCharaList>c__AnonStorey0"&&
                object.ReferenceEquals(Field(d.Target,"$this"),c)&&object.ReferenceEquals(Field(d.Target,"info"),r);
        }
        private static IEnumerable<Delegate> RuntimeDelegates(Button b)
        {
            if(b==null)yield break;
            var list=(System.Collections.IList)Field(Field(b.onClick,"m_Calls"),"m_RuntimeCalls");
            foreach(var inv in list)
            {
                if(inv==null||inv.GetType().FullName!="UnityEngine.Events.InvokableCall")continue;
                var cb=Field(inv,"Delegate") as Delegate;
                if(cb!=null)foreach(var d in cb.GetInvocationList())yield return d;
            }
        }
        private static bool CardBinding(global::Studio.CharaList c,global::Studio.CharaFileInfo r)
        {
            return r.node!=null&&r.button!=null&&object.ReferenceEquals(Field(r.node,"button"),r.button)&&
                RuntimeDelegates(r.button).Count(d=>CardDelegate(d,c,r,"<>m__0"))==1;
        }
        // CharaFileInfo.set_select always updates button image color; ListNode.imageSelect is optional.
        private static bool CardSelected(global::Studio.CharaFileInfo r)
        {
            if(r.node==null||r.button==null||r.button.image==null)return false;
            var image=(Image)Field(r.node,"imageSelect");
            return r.button.image.color==Color.green&&(image==null||image.enabled);
        }
        private static string CardKey(global::Studio.CharaList c,global::Studio.CharaFileInfo r)
        {
            var f=new FileInfo(r.file);
            if(!f.Exists||(f.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            using(var sha=SHA256.Create())
            {
                var identity=c.GetInstanceID()+":"+r.button.GetInstanceID()+":"+r.index+":"+f.FullName+":"+f.Length+":"+f.LastWriteTimeUtc.Ticks;
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(identity))).Replace("-","").ToLowerInvariant();
            }
        }
        private static Button[] SortButtons(global::Studio.CharaList c)
        {
            var result=new Button[2];
            foreach(var b in c.GetComponentsInChildren<Button>(true))
            {
                var e=b.onClick;
                for(int i=0;i<e.GetPersistentEventCount();i++)
                {
                    if(e.GetPersistentTarget(i)!=c||e.GetPersistentMethodName(i)!="OnSort")continue;
                    var call=((System.Collections.IList)Field(Field(e,"m_PersistentCalls"),"m_Calls"))[i];
                    if(Field(call,"m_Mode").ToString()!="Int")continue;
                    var row=(int)Field(Field(call,"m_Arguments"),"m_IntArgument");
                    if(row<0||row>=result.Length||result[row]!=null)throw new UiCommandException("unsupported_layout","Native character sort binding ambiguous");
                    result[row]=b;
                }
            }
            return result;
        }
        private static bool ExactCharacterButton(Button b,global::Studio.CharaList c,string method)
        {
            if(b==null)return false;
            var e=b.onClick;
            int matches=0;
            for(int i=0;i<e.GetPersistentEventCount();i++)
            {
                if(e.GetPersistentTarget(i)!=c||e.GetPersistentMethodName(i)!=method)continue;
                var call=((System.Collections.IList)Field(Field(e,"m_PersistentCalls"),"m_Calls"))[i];
                if(Field(call,"m_Mode").ToString()=="Void")matches++;
            }
            return matches+RuntimeDelegates(b).Count(d=>object.ReferenceEquals(d.Target,c)&&d.Method.Name==method&&d.Method.GetParameters().Length==0)==1;
        }

        private static object CharacterState(global::Studio.CharaList c)
        {
            var sort=CharacterSort(c);var rows=CharacterRows(c);var buttons=SortButtons(c);
            var images=(Image[])Field(sort,"imageSort");var sprites=(Sprite[])Field(sort,"spriteSort");
            var directions=(bool[])Field(sort,"sortType");
            var img=(RawImage)Field(c,"imageChara");var load=(Button)Field(c,"buttonLoad");var change=(Button)Field(c,"buttonChange");
            string suffix=(int)Field(c,"sex")==1?"Female":"Male";
            return new{sex=(int)Field(c,"sex"),selected=sort.select,sortKind=sort.sortKind,total=rows.Count,visible=rows.Count(x=>x.node!=null&&x.node.gameObject.activeInHierarchy),
                delayed=(bool)Field(c,"isDelay"),loadEnabled=Enabled(load),changeEnabled=Enabled(change),
                loadBinding=ExactCharacterButton(load,c,"LoadChara"+suffix),changeBinding=ExactCharacterButton(change,c,"ChangeChara"+suffix),
                thumbnail=img.texture!=null,thumbnailVisible=img.color.a>0&&img.texture!=null,width=img.texture==null?0:img.texture.width,height=img.texture==null?0:img.texture.height,
                sorts=buttons.Select((b,i)=>new{row=i,bound=b!=null,enabled=Enabled(b),direction=directions[i],indicator=images[i].enabled,sprite=Array.IndexOf(sprites,images[i].sprite)}).ToArray()};
        }
        private static object CharacterCatalog(UiCommand cmd)
        {
            var c=CharacterList(cmd);var a=CharacterRows(c).Where(r=>r.node!=null&&r.node.gameObject.activeInHierarchy&&
                (string.IsNullOrEmpty(cmd.search)||(r.name??"").IndexOf(cmd.search,StringComparison.OrdinalIgnoreCase)>=0||Path.GetFileName(r.file).IndexOf(cmd.search,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
            return new{state=CharacterState(c),total=a.Length,items=a.Skip(cmd.offset).Take(cmd.limit).Select(r=>{
                bool bound=CardBinding(c,r);var key=bound?CardKey(c,r):null;
                return new{row=r.index,name=r.name,file=Path.GetFileName(r.file),itemKey=key,selected=CardSelected(r),bound,enabled=key!=null&&Enabled(r.button)};
            }).ToArray()};
        }
        private static global::Studio.CharaFileInfo ExactCard(global::Studio.CharaList c,UiCommand cmd)
        {
            var rows=CharacterRows(c);
            if(!cmd.row.HasValue||cmd.row.Value<0||cmd.row.Value>=rows.Count)throw new UiCommandException("selection_mismatch","Use exact live card row");
            var r=rows[cmd.row.Value];
            if(!CardBinding(c,r)||string.IsNullOrEmpty(cmd.itemKey)||CardKey(c,r)!=cmd.itemKey||Path.GetFileName(r.file)!=cmd.name)
                throw new UiCommandException("selection_mismatch","Card identity changed");
            Demand(Enabled(r.button));return r;
        }
        private static object SelectCharacter(UiCommand cmd)
        {
            var c=CharacterList(cmd);var sort=CharacterSort(c);
            if(cmd.number!=sort.select)throw new UiCommandException("selection_mismatch","Use exact current card selection");
            var r=ExactCard(c,cmd);Demand(!(bool)Field(c,"isDelay"));
            r.button.onClick.Invoke();
            if(sort.select!=r.index||!CardSelected(r)||sort.selectPath!=r.file||!((Button)Field(c,"buttonLoad")).interactable)
                throw new UiCommandException("unexpected_readback","Native card selection mismatch: index="+(sort.select==r.index)+", indicator="+CardSelected(r)+", path="+(sort.selectPath==r.file)+", load="+((Button)Field(c,"buttonLoad")).interactable);
            return CharacterState(c);
        }
        private static object PreviewCharacter(UiCommand cmd)
        {
            var c=CharacterList(cmd);var r=ExactCard(c,cmd);
            var p=r.node.GetComponent<global::Studio.PointerAction>();
            if(p==null)throw new UiCommandException("unsupported_layout","Native card hover callback missing");
            var callbacks=(List<UnityEngine.Events.UnityAction>)Field(p,"listEnterAction");
            var matches=callbacks.Where(d=>CardDelegate(d,c,r,"<>m__1")).ToArray();
            if(matches.Length!=1)throw new UiCommandException("unsupported_layout","Native card preview callback mismatch");
            int before=CharacterSort(c).select;matches[0].Invoke();
            var img=(RawImage)Field(c,"imageChara");
            if(img.texture==null||img.color.a<=0||CharacterSort(c).select!=before)
                throw new UiCommandException("unexpected_readback","Native preview mismatch");
            return CharacterState(c);
        }
        // Reinitialize the exact live native browser, including installed Harmony patches.
        // This is catalog refresh, not card loading, file deletion or character replacement.
        private static object RefreshCharacter(UiCommand cmd)
        {
            var c=CharacterList(cmd);var sort=CharacterSort(c);
            if(cmd.value!=true||cmd.number!=sort.select)
                throw new UiCommandException("selection_mismatch","Confirm refresh with exact current card selection");
            Demand(!(bool)Field(c,"isDelay"));
            if(sort.select>=0)
            {
                var selected=ExactCard(c,cmd);
                if(selected.index!=sort.select||sort.selectPath!=selected.file||!CardSelected(selected))
                    throw new UiCommandException("selection_mismatch","Use exact selected card identity");
            }
            else if(cmd.row.HasValue||cmd.itemKey!=null||cmd.name!=null)
                throw new UiCommandException("selection_mismatch","No card is currently selected");
            var prior=Studio().dicObjectCtrl.ToArray();
            var tree=CardTreeSelection();var guide=CardGuideSelection();
            var oldButtons=CharacterRows(c).Where(r=>r.button!=null).Select(r=>r.button.GetInstanceID()).ToArray();
            c.InitCharaList(true);
            var rows=CharacterRows(c);
            var image=(RawImage)Field(c,"imageChara");
            if(!c.isInit||sort.select!=-1||sort.sortKind!=0||
                rows.Any(r=>r.button==null||r.node==null||oldButtons.Contains(r.button.GetInstanceID())||CardSelected(r))||
                image.color.a>0||((Button)Field(c,"buttonLoad")).interactable||((Button)Field(c,"buttonChange")).interactable||
                prior.Length!=Studio().dicObjectCtrl.Count||prior.Any(x=>!Studio().dicObjectCtrl.ContainsKey(x.Key)||!object.ReferenceEquals(Studio().dicObjectCtrl[x.Key],x.Value))||
                !tree.SequenceEqual(CardTreeSelection())||!guide.SequenceEqual(CardGuideSelection()))
                throw new UiCommandException("unexpected_readback","Native browser refresh did not rebuild rows or preserve scene selection");
            return CharacterState(c);
        }
        private static object SortCharacter(UiCommand cmd)
        {
            var c=CharacterList(cmd);var sort=CharacterSort(c);var b=SortButtons(c);
            if(cmd.number!=sort.sortKind||cmd.row<0||cmd.row>=b.Length||!cmd.row.HasValue)
                throw new UiCommandException("selection_mismatch","Use current sort kind and discovered row");
            var directions=(bool[])Field(sort,"sortType");var row=cmd.row.Value;
            bool expected=row==sort.sortKind?!directions[row]:directions[row];
            Demand(Enabled(b[row])&&!(bool)Field(c,"isDelay"));b[row].onClick.Invoke();
            if(sort.sortKind!=row||sort.select!=-1||((bool[])Field(sort,"sortType"))[row]!=expected||CharacterRows(c).Any(CardSelected)||
                ((Button)Field(c,"buttonLoad")).interactable||((Button)Field(c,"buttonChange")).interactable)
                throw new UiCommandException("unexpected_readback","Native sort/selection mismatch");
            return CharacterState(c);
        }
#endif
    }
}
