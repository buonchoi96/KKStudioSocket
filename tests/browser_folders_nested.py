"""BrowserFolders native nested navigation on runner-owned empty directories."""
import asyncio,json,pathlib,re,stat,sys,time
import websockets

def ordinary(p):
    return p.is_dir() and not (p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)

async def main():
    root=pathlib.Path(sys.argv[1])
    assert root.is_absolute() and re.fullmatch(r"KKStudioSocket_Fixture_[0-9a-f]{32}",root.name)
    assert root.parent.name.lower()=="scene" and root.parent.parent.name.lower()=="studio"
    assert ordinary(root) and ordinary(root.parent) and not list(root.iterdir())
    created=[]
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        async def nav(action,expect=None,**p):
            return await raw(expect=expect,type="ui",adapter="studioSceneNavigation",action=action,**p)
        async def until(fn,check):
            end=time.monotonic()+12
            while True:
                x=await fn()
                if check(x):return x
                assert time.monotonic()<end,x
                await asyncio.sleep(.15)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        opened=False
        try:
            for d in (root/"branch-a",root/"branch-b",root/"branch-a"/"leaf"):
                d.mkdir()
                created.append(d)
                assert ordinary(d)
            await nav("openBrowser")
            opened=True
            await until(lambda:nav("state"),lambda s:s["browserVisible"])
            f=await nav("folders",limit=200)
            if not f["atRoot"]:
                await nav("setFolder",name=f["currentKey"],itemKey="root")
                f=await nav("folders",limit=200)
            rootkey=f["currentKey"]
            assert f["atRoot"] and f["depth"]==0 and not f.get("parentKey"),f
            target=next(r for r in f["items"] if r["name"].lower()==root.name.lower())
            await nav("setFolder",name=rootkey,itemKey=target["itemKey"])
            f=await nav("folders",limit=1)
            assert f["depth"]==1 and f["parentKey"]==rootkey and f["total"]==2 and f["nextOffset"]==1,f
            a=f["items"][0]
            second=await nav("folders",limit=1,offset=f["nextOffset"])
            b=second["items"][0]
            assert [a["name"],b["name"]]==["branch-a","branch-b"] and not second.get("nextOffset"),second
            assert a["itemKey"]!=b["itemKey"],(a,b)
            assert (await nav("folders",offset=9))["items"]==[]
            basekey=f["currentKey"]
            passed("browser_folder_native_pagination",depth=f["depth"],total=f["total"])
            await nav("setFolder",name=basekey,itemKey=a["itemKey"])
            f=await nav("folders")
            assert f["depth"]==2 and f["parentKey"]==basekey and f["currentKey"]==a["itemKey"],f
            leaf=f["items"][0]
            assert leaf["name"]=="leaf",f
            await nav("setFolder",name=f["currentKey"],itemKey=leaf["itemKey"])
            f=await nav("folders")
            assert f["depth"]==3 and f["parentKey"]==a["itemKey"] and f["currentKey"]==leaf["itemKey"] and f["total"]==0,f
            await until(lambda:nav("state"),lambda s:s["browserVisible"] and s["total"]==0 and s["thumbnailCount"]==0)
            assert (await nav("scenes"))["items"]==[] and (await nav("pageItems"))["items"]==[]
            empty=await nav("state")
            await nav("setPage",row=empty["page"],destination=0,number=0,expect="control_disabled")
            passed("browser_folder_empty_page_guard",page=empty["page"],pages=empty["pages"])
            passed("browser_folder_native_nested_child",depth=f["depth"])
            await nav("setFolder",name=basekey,itemKey="parent",expect="selection_mismatch")
            await nav("setFolder",name=f["currentKey"],itemKey=b["itemKey"],expect="folder_not_found")
            await nav("setFolder",name=f["currentKey"],itemKey="parent")
            f=await nav("folders")
            assert f["currentKey"]==a["itemKey"] and f["parentKey"]==basekey and f["depth"]==2,f
            await nav("setFolder",name=f["currentKey"],itemKey="parent")
            f=await nav("folders")
            assert f["currentKey"]==basekey and f["parentKey"]==rootkey and f["depth"]==1,f
            passed("browser_folder_native_parent_navigation")
            await nav("setFolder",name=f["currentKey"],itemKey=b["itemKey"])
            f=await nav("folders")
            assert f["currentKey"]==b["itemKey"] and f["parentKey"]==basekey and f["depth"]==2,f
            await nav("setFolder",name=f["currentKey"],itemKey="root")
            f=await nav("folders")
            assert f["atRoot"] and f["currentKey"]==rootkey and f["depth"]==0,f
            await nav("setFolder",name=rootkey,itemKey="parent")
            assert (await nav("folders"))["currentKey"]==rootkey
            passed("browser_folder_native_root_boundary")
        finally:
            if opened:
                s=await nav("state")
                if s["browserVisible"]:
                    f=await nav("folders")
                    if not f["atRoot"]:await nav("setFolder",name=f["currentKey"],itemKey="root")
                    await nav("closeBrowser")
                await until(lambda:nav("state"),lambda s:not s["browserVisible"] and not s["loaderSceneLoaded"])
            for d in reversed(created):
                assert ordinary(d) and not list(d.iterdir()),d
                d.rmdir()
            assert ordinary(root) and not list(root.iterdir())
            assert await raw(type="tree")==[]
            passed("browser_folder_nested_cleanup")
if __name__=="__main__":asyncio.run(main())
