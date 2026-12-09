"""Verify native delete modal on exact runner-owned stock-cube scenes only."""
import asyncio, hashlib, json, os, pathlib, re, stat, sys, time
import websockets

def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest().upper()

def ordinary(p):
    return not (p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)

async def main():
    folder=pathlib.Path(sys.argv[1])
    assert folder.is_absolute() and re.fullmatch(r"KKStudioSocket_Fixture_[0-9a-f]{32}",folder.name)
    assert folder.parent.name.lower()=="scene" and folder.is_dir() and ordinary(folder) and ordinary(folder.parent)
    assert not list(folder.iterdir())
    owned={}
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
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
        async def nav(action,**p):return await ui("studioSceneNavigation",action,**p)
        async def menu(**p):return await ui("nativeWorkspace","setTab",**p)
        async def tree():return await raw(type="tree")
        async def until(fn,check,timeout=25):
            end=time.monotonic()+timeout
            while True:
                s=await fn()
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.15)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        original=await ui("nativeWorkspace","menu")
        assert await tree()==[]
        try:
            target=next(x for x in (await native("folders",limit=200))["items"] if x["name"]==folder.name)
            oid=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"]
            await menu(option="system")
            async def save(pos,notify=False):
                await raw(type="update",command="transform",id=oid,pos=pos)
                await asyncio.sleep(.2)
                s=await native("saveNew",itemKey=target["itemKey"],objectIds=[oid],value=True,**({"option":"notify"} if notify else {}))
                p=folder/s["name"]
                assert re.fullmatch(r"KKStudioSocket_[0-9a-f]{32}\.png",p.name) and p.is_file() and ordinary(p)
                assert digest(p)==s["sha256"]
                owned[p]=s["sha256"]
                if notify:
                    assert s["notificationRequested"] and not s.get("notificationError"),s
                    n=await until(lambda:native("saveNotificationState"),lambda x:x["visible"] and x["exact"])
                    assert n["pending"] and n["observed"] and n["waitSeconds"]==1,n
                    n=await until(lambda:native("saveNotificationState"),lambda x:not x["pending"] and not x["visible"])
                    assert n["observed"] and digest(p)==owned[p]
                    passed("native_save_notification")
                else:
                    assert not s["notificationRequested"]
                return s,p
            a,p1=await save([1,2,3],notify=True)
            b,p2=await save([4,5,6])
            assert p1!=p2
            await native("openBrowser")
            await until(lambda:native("state"),lambda s:s["browserVisible"])
            f=await nav("folders",limit=200)
            if not f["atRoot"]:
                await nav("setFolder",name=f["currentKey"],itemKey="root")
                f=await nav("folders",limit=200)
            dest=next(x for x in f["items"] if x["name"]==folder.name)
            await nav("setFolder",name=f["currentKey"],itemKey=dest["itemKey"])
            await until(lambda:native("state"),lambda s:s["total"]==2)
            async def select(s):
                x=next(i for i in (await native("pageItems"))["items"] if i.get("itemKey")==s["itemKey"])
                assert x["name"]==s["name"] and x["available"]
                args=dict(row=x["row"],itemKey=x["itemKey"])
                await native("selectThumbnail",**args)
                return args
            args=await select(a)
            await native("openDelete",row=args["row"],itemKey="stale",expect="selection_mismatch")
            await native("openDelete",**args)
            d=await until(lambda:native("deleteState"),lambda s:s["exact"])
            assert d["visible"] and d["pending"] and d["selectionMatches"] and d["yesEnabled"] and d["noEnabled"],d
            assert d["itemKey"]==args["itemKey"] and d["row"]==args["row"] and d["name"]==a["name"] and d["timeScale"]==0,d
            token=d["token"]
            await native("resolveDelete",itemKey="wrong",value=True,expect="confirmation_required")
            await native("resolveDelete",itemKey=token,expect="confirmation_required")
            await native("resolveDelete",itemKey=token,value=True,row=args["row"],name="wrong",expect="selection_mismatch")
            await native("closeBrowser",expect="control_disabled")
            await nav("closeBrowser",expect="control_disabled")
            original_bytes=p1.read_bytes()
            st=p1.stat()
            try:
                p1.write_bytes(original_bytes[:-1]+bytes([original_bytes[-1]^1]))
                os.utime(p1,ns=(st.st_atime_ns,st.st_mtime_ns))
                assert p1.stat().st_size==st.st_size and p1.stat().st_mtime_ns==st.st_mtime_ns
                await native("resolveDelete",itemKey=token,value=True,row=args["row"],name=args["itemKey"],expect="target_changed")
            finally:
                p1.write_bytes(original_bytes)
                os.utime(p1,ns=(st.st_atime_ns,st.st_mtime_ns))
            passed("native_delete_modal_and_guards")
            await native("resolveDelete",itemKey=token,value=False)
            await until(lambda:native("deleteState"),lambda s:not s["visible"] and not s["pending"])
            assert p1.is_file() and digest(p1)==owned[p1] and digest(p2)==owned[p2]
            assert (await native("preview"))["visible"]
            passed("native_delete_cancel")
            await native("cancelThumbnail",**args)
            args=await select(b)
            await native("openDelete",**args)
            d=await until(lambda:native("deleteState"),lambda s:s["exact"])
            assert d["token"]!=token and d["selectionMatches"]
            await native("resolveDelete",itemKey=token,value=True,row=args["row"],name=args["itemKey"],expect="confirmation_required")
            await native("resolveDelete",itemKey=d["token"],value=True,row=args["row"],name=args["itemKey"])
            await until(lambda:native("deleteState"),lambda s:not s["visible"] and not s["pending"])
            assert not p2.exists()
            del owned[p2]
            s=await until(lambda:native("state"),lambda s:s["total"]==1 and not s["previewVisible"])
            assert digest(p1)==owned[p1] and [n["objectInfo"]["id"] for n in await tree()]==[oid]
            assert any(i.get("itemKey")==a["itemKey"] for i in (await native("pageItems"))["items"])
            passed("native_delete_confirm_exact_file",remaining=s["total"])
        finally:
            await until(lambda:native("saveNotificationState"),lambda x:not x["pending"] and not x["visible"])
            d=await native("deleteState")
            if d["exact"]:
                await native("resolveDelete",itemKey=d["token"],value=False)
                await until(lambda:native("deleteState"),lambda s:not s["visible"])
            s=await native("state")
            if s["browserVisible"]:
                if s["previewVisible"]:
                    p=await native("preview")
                    if p["exact"]:await native("cancelThumbnail",row=p["row"],itemKey=p["itemKey"])
                f=await nav("folders")
                if not f["atRoot"]:await nav("setFolder",name=f["currentKey"],itemKey="root")
                await native("closeBrowser")
                await until(lambda:native("state"),lambda s:not s["browserVisible"] and not s["loaderSceneLoaded"])
            for n in await tree():await raw(type="delete",id=n["objectInfo"]["id"])
            await menu(option=original["tab"])
            assert await tree()==[]
            for p,sha in owned.items():
                assert p.parent==folder and p.is_file() and ordinary(p) and digest(p)==sha,p
                p.unlink()
            assert not list(folder.iterdir()),"Preserve unexpected fixture entries"

if __name__=="__main__":asyncio.run(main())
