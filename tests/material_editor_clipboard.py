"""Native Material Editor clipboard, copies and rename on disposable stock items."""
import asyncio
import json
import math
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(message):
            await ws.send(json.dumps(message))
            return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**kw):
            r=await raw(dict(type="ui",adapter="materialEditor",action=action,**kw))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**kw):
            print(json.dumps(dict(test=test,status="PASS",**kw)),flush=True)
        def key(oid,row):
            return dict(objectId=oid,row=row["row"],name=row.get("name"),option=row["kind"],material=row.get("material"),renderer=row.get("renderer"))
        async def rows(oid):
            r=await req("rows",objectId=oid,limit=200)
            assert r.get("nextOffset") is None,r
            return r["items"]
        async def find(oid,kind,name=None,material=None):
            matches=[r for r in await rows(oid) if r["kind"]==kind and (name is None or r.get("name")==name) and (material is None or r.get("material")==material)]
            assert matches,(kind,name,material)
            return matches[0]
        def near(a,b):
            if isinstance(b,list):
                return isinstance(a,list) and len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))
            return math.isclose(a,b,abs_tol=.0002,rel_tol=1e-5)
        tree=await raw(dict(type="tree"))
        assert tree["type"]=="success" and not tree["data"],tree
        initial=await req("state")
        assert not initial["open"],initial
        ids=[]
        async def create():
            r=await raw(dict(type="add",command="item",group=0,category=0,itemId=1))
            assert r["type"]=="success",r
            ids.append(r["objectId"])
            return r["objectId"]
        try:
            source=await create()
            target=await create()
            await req("open",objectId=source)
            mr=await find(source,"Material")
            name=mr["material"]
            f=await find(source,"FloatProperty","alpha",name)
            c=await find(source,"ColorProperty","Color",name)
            fv=await req("setProperty",**key(source,f),number=.42)
            cv=await req("setProperty",**key(source,c),vector=[.2,.4,.6,1])
            assert near(fv["value"],.42) and near(cv["value"],[.2,.4,.6,1])
            clipboard=await req("copyEdits",**key(source,mr))
            assert not clipboard["empty"] and clipboard["floats"]==1 and clipboard["colors"]==1,clipboard
            passed("native_copy_material_edits",clipboard=clipboard)
            await req("open",objectId=target)
            mr2=await find(target,"Material")
            f2=await find(target,"FloatProperty","alpha",mr2["material"])
            c2=await find(target,"ColorProperty","Color",mr2["material"])
            orig_f=await req("readProperty",**key(target,f2))
            orig_c=await req("readProperty",**key(target,c2))
            assert not orig_f["overridden"] and not orig_c["overridden"]
            await req("pasteEdits",**key(target,mr2))
            got_f=await req("readProperty",**key(target,f2))
            got_c=await req("readProperty",**key(target,c2))
            assert near(got_f["value"],.42) and near(got_f["saved"],.42)
            assert near(got_c["value"],[.2,.4,.6,1]) and near(got_c["saved"],[.2,.4,.6,1])
            passed("native_paste_material_edits_live_and_saved",source=source,target=target)
            await req("resetProperty",**key(target,f2))
            await req("resetProperty",**key(target,c2))
            assert near((await req("readProperty",**key(target,f2)))["value"],orig_f["value"])
            assert near((await req("readProperty",**key(target,c2)))["value"],orig_c["value"])
            assert not (await req("readProperty",**key(target,f2)))["overridden"]
            assert not (await req("readProperty",**key(target,c2)))["overridden"]
            passed("native_paste_edits_reset")
            # Duplicate the edited source material and verify inherited overrides on the clone.
            await req("open",objectId=source)
            mr=await find(source,"Material",material=name)
            clone=await req("duplicateMaterial",**key(source,mr))
            clone_name=clone["copy"]
            assert clone_name.startswith(name+".MECopy") and name in clone["materials"],clone
            cf=await find(source,"FloatProperty","alpha",clone_name)
            cc=await find(source,"ColorProperty","Color",clone_name)
            read_f=await req("readProperty",**key(source,cf))
            read_c=await req("readProperty",**key(source,cc))
            assert near(read_f["value"],.42) and near(read_f["saved"],.42),read_f
            assert near(read_c["value"],[.2,.4,.6,1]) and near(read_c["saved"],[.2,.4,.6,1]),read_c
            passed("native_duplicate_material_with_overrides",copy=clone_name)
            clone_row=await find(source,"Material",material=clone_name)
            await req("duplicateMaterial",**key(source,clone_row),expect="control_disabled")
            await req("removeMaterialCopy",**key(source,mr),expect="control_disabled")
            removed=await req("removeMaterialCopy",**key(source,clone_row))
            assert clone_name not in removed["materials"] and name in removed["materials"],removed
            assert not any(r.get("material")==clone_name for r in await rows(source))
            passed("native_remove_material_copy")
            # Actual rename panel on the unedited target, and return to its original name.
            await req("open",objectId=target)
            row=await find(target,"Material")
            original_name=row["material"]
            panel=await req("openRename",**key(target,row))
            assert panel["open"] and panel["material"]==original_name and not panel["canApply"]
            renderers=await req("renameRenderers",objectId=target)
            assert renderers["total"]==1,renderers
            renderer=renderers["items"][0]["name"]
            await req("renameText",objectId=target,search="bad/name",expect="invalid_value")
            await req("renameText",objectId=target,search="KKSocketFixtureMaterial")
            await req("renameApply",objectId=target,material=original_name,renderer=renderer,expect="selection_mismatch")
            selected=await req("renameSelectRenderer",objectId=target,name=renderer,value=True)
            assert selected["canApply"] and selected["selected"]==[renderer],selected
            passed("native_rename_panel_controls",renderer=renderer)
            renamed=await req("renameApply",objectId=target,material=original_name,renderer=renderer)
            assert renamed["material"]=="KKSocketFixtureMaterial" and renamed["saved"]=="KKSocketFixtureMaterial" and not renamed["open"],renamed
            row=await find(target,"Material",material=renamed["material"])
            passed("native_material_rename_live_and_saved",name=renamed["material"])
            await req("openRename",**key(target,row))
            await req("renameSelectRenderer",objectId=target,name=renderer,value=True)
            await req("renameText",objectId=target,search=original_name)
            restored=await req("renameApply",objectId=target,material=renamed["material"],renderer=renderer)
            assert restored["material"]==original_name and restored["saved"]=="",restored
            await find(target,"Material",material=original_name)
            passed("native_material_rename_restore",name=original_name)
            # Open and close without editing.
            row=await find(target,"Material",material=original_name)
            await req("openRename",**key(target,row))
            assert not (await req("closeRename",objectId=target))["open"]
            passed("native_rename_panel_close")
        finally:
            await req("close")
            for oid in reversed(ids):
                r=await raw(dict(type="delete",id=oid))
                assert r["type"]=="success",r
            assert (await raw(dict(type="tree")))["data"]==tree["data"]
            passed("material_clipboard_fixture_cleanup")

if __name__=="__main__":
    asyncio.run(main())
