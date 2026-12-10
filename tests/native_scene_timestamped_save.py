"""Exact native timestamp Save callback on a runner-owned stock-cube fixture."""
import asyncio, hashlib, json, pathlib, re, stat, sys, time
import websockets

def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def ordinary(p):return not(p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)

async def main():
    folder=pathlib.Path(sys.argv[1])
    assert folder.is_absolute() and re.fullmatch(r"KKStudioSocket_Fixture_[0-9a-f]{32}",folder.name)
    assert folder.parent.name.lower()=="scene" and folder.is_dir() and ordinary(folder) and ordinary(folder.parent)
    assert not list(folder.iterdir())
    owned={}
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),30))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(a,action,**p):return await raw(type="ui",adapter=a,action=action,**p)
        async def native(action,**p):return await ui("nativeScene",action,**p)
        async def config(action,**p):return await ui("nativeConfig",action,**p)
        async def nav(action,**p):return await ui("studioSceneNavigation",action,**p)
        async def menu(option):return await ui("nativeWorkspace","setTab",option=option)
        async def tree():return await raw(type="tree")
        async def until(fn,check,timeout=25):
            end=time.monotonic()+timeout
            while True:
                s=await fn()
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.1)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        original=await ui("nativeWorkspace","menu")
        assert await tree()==[]
        palette=None
        panel0=None
        try:
            target=next(x for x in (await native("folders",limit=200))["items"] if x["name"]==folder.name)
            oid=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"]
            await menu("system")
            panel0=await ui("nativeSystem","panels")
            row=next(p["row"] for p in panel0["panels"] if p["name"]=="Config")
            await ui("nativeSystem","setPanel",row=panel0["selected"],number=row)
            initial_color=await config("colorState",name="background")
            state=await native("timestampSaveState")
            print(json.dumps(dict(test="native_timestamp_save_abi",status="OBSERVED",state=state)),flush=True)
            assert len(state["buttons"])==1 and state["buttons"][0]["enabled"] and not state["paletteVisible"],state
            assert all(p["allowed"] for m in state["methods"] for p in m["patches"]),state
            args=dict(row=state["buttons"][0]["row"],itemKey=target["itemKey"],objectIds=[oid],option="palette-closed",value=True)
            await native("timestampSave",**{**args,"value":False},expect="confirmation_required")
            await native("timestampSave",**{**args,"row":-123},expect="selection_mismatch")
            await native("timestampSave",**{**args,"objectIds":[]},expect="selection_mismatch")
            await native("timestampSave",**{**args,"option":"palette-open"},expect="selection_mismatch")
            assert not list(folder.iterdir()) and await native("timestampSaveState")==state
            passed("native_timestamp_save_guards")
            async def save(pos,palette_open):
                await raw(type="update",command="transform",id=oid,pos=pos)
                await asyncio.sleep(.2)
                before=await native("timestampSaveState")
                assert before["paletteVisible"]==palette_open,before
                r=await native("timestampSave",**{**args,"option":"palette-open" if palette_open else "palette-closed"})
                p=folder/r["name"]
                assert re.fullmatch(r"\d{4}_\d{4}_\d{4}_\d{2}_\d{3}\.png",p.name) and p.is_file() and ordinary(p),r
                assert p.stat().st_size==r["bytes"] and digest(p)==r["sha256"]
                owned[p]=r["sha256"]
                assert r["objectCount"]==1 and r["nativeSaveCalls"]==1 and r["scopedHookRemoved"] and r["paletteBefore"]==palette_open and not r["paletteVisible"],r
                n=await until(lambda:native("saveNotificationState"),lambda x:x["visible"] and x["exact"])
                assert n["observed"] and n["waitSeconds"]==1,n
                n=await until(lambda:native("saveNotificationState"),lambda x:not x["pending"] and not x["visible"])
                assert n["observed"] and digest(p)==owned[p]
                after=await native("timestampSaveState")
                assert after["methods"]==state["methods"] and not after["paletteVisible"],after
                return r,p
            first,p1=await save([1,2,3],False)
            palette=await config("openColor",name="background")
            assert palette["owned"] and palette["visible"],palette
            second,p2=await save([4,5,6],True)
            pstate=await config("paletteState")
            assert not pstate["visible"] and not pstate["owned"],pstate
            palette=None
            assert p1!=p2 and digest(p1)==owned[p1] and digest(p2)==owned[p2] and owned[p1]!=owned[p2]
            assert len(list(folder.iterdir()))==2 and await config("colorState",name="background")==initial_color
            passed("native_timestamp_save_callback",files=2,paletteClosed=True,scopedHookRemoved=True)
            await native("openBrowser")
            await until(lambda:native("state"),lambda x:x["browserVisible"])
            f=await nav("folders",limit=200)
            if not f["atRoot"]:
                await nav("setFolder",name=f["currentKey"],itemKey="root")
                f=await nav("folders",limit=200)
            dest=next(x for x in f["items"] if x["name"]==folder.name)
            await nav("setFolder",name=f["currentKey"],itemKey=dest["itemKey"])
            await until(lambda:native("state"),lambda x:x["total"]==2)
            x=next(x for x in (await native("pageItems"))["items"] if x.get("itemKey")==first["itemKey"])
            await native("selectThumbnail",row=x["row"],itemKey=x["itemKey"])
            r=await native("executePreview",row=x["row"],itemKey=x["itemKey"],option="load",objectIds=[oid],value=True)
            assert r["pending"] and r["operation"]=="load",r
            r=await until(lambda:native("operation"),lambda s:not s["pending"])
            assert r["result"]=="completed" and r["loadedObjects"]==1,r
            await until(tree,lambda n:len(n)==1 and all(abs(a-b)<.01 for a,b in zip(n[0]["objectInfo"]["transform"]["pos"],[1,2,3])))
            passed("native_timestamp_save_reload",position=[1,2,3])
        finally:
            await until(lambda:native("saveNotificationState"),lambda x:not x["pending"] and not x["visible"])
            s=await native("state")
            if s["browserVisible"]:
                if s["previewVisible"]:
                    p=await native("preview")
                    if p["exact"]:await native("cancelThumbnail",row=p["row"],itemKey=p["itemKey"])
                f=await nav("folders")
                if not f["atRoot"]:await nav("setFolder",name=f["currentKey"],itemKey="root")
                await native("closeBrowser")
                await until(lambda:native("state"),lambda s:not s["browserVisible"] and not s["loaderSceneLoaded"])
            await menu("system")
            if palette is not None:
                ps=await config("paletteState")
                if ps["owned"]:await config("closeColor",itemKey=ps["token"])
            if panel0 is not None:
                p=await ui("nativeSystem","panels")
                if p["selected"]!=panel0["selected"]:
                    await ui("nativeSystem","setPanel",row=p["selected"],number=panel0["selected"])
            for n in await tree():await raw(type="delete",id=n["objectInfo"]["id"])
            await menu(original["tab"])
            assert await tree()==[]
            for p,sha in owned.items():
                assert p.parent==folder and p.is_file() and ordinary(p) and digest(p)==sha,p
                p.unlink()
            assert not list(folder.iterdir()),"Preserve unexpected fixture entries"
        passed("native_timestamp_save_restoration")

if __name__=="__main__":asyncio.run(main())
