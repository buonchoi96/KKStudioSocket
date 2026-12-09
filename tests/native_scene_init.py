"""Native initialize confirmation with actual modal and guarded object identity."""
import asyncio,json
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="nativeWorkspace",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        async def wait(visible):
            for _ in range(100):
                s=await req("initState")
                if s["visible"]==visible and (not visible or s["exact"] and s["yesEnabled"] and s["noEnabled"]):return s
                await asyncio.sleep(.1)
            raise AssertionError(s)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        before=await req("menu")
        assert (await raw(type="tree"))["data"]==[]
        oid=None
        try:
            await req("setTab",option="none")
            await req("openInit",expect="window_closed")
            await req("setTab",option="system")
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            await req("setTab",option="system")
            initial=await wait(False)
            await req("openInit")
            s=await wait(True);assert s["objectCount"]==1 and s["selectionMatches"] and s["timeScale"]==0 and s["token"],s
            await req("openInit",expect="control_disabled")
            passed("native_init_open_guards")
            passed("native_init_modal",objectCount=1)
            await req("resolveInit",itemKey="stale",value=True,objectIds=[oid],expect="confirmation_required")
            await req("resolveInit",itemKey=s["token"],expect="confirmation_required")
            await req("resolveInit",itemKey=s["token"],value=True,objectIds=[oid,oid],expect="selection_mismatch")
            await req("resolveInit",itemKey=s["token"],value=True,objectIds=[],expect="selection_mismatch")
            assert (await wait(True))["token"]==s["token"]
            passed("native_init_confirmation_guards")
            await req("resolveInit",itemKey=s["token"],value=False)
            s=await wait(False);assert s["timeScale"]==initial["timeScale"],s
            assert (await raw(type="tree",id=oid))["data"][0]["objectInfo"]["id"]==oid
            passed("native_init_cancel_preserves_object")
            await req("openInit")
            s=await wait(True)
            await req("resolveInit",itemKey=s["token"],value=True,objectIds=[oid])
            s=await wait(False);assert s["timeScale"]==initial["timeScale"],s
            assert (await raw(type="tree"))["data"]==[]
            oid=None
            passed("native_init_confirm_clears_scene")
        finally:
            s=await req("initState")
            if s["visible"] and s.get("token"):await req("resolveInit",itemKey=s["token"],value=False);await wait(False)
            if oid is not None:
                r=await raw(type="tree")
                if r["data"]:assert (await raw(type="delete",id=oid))["type"]=="success"
            await req("setTab",option=before["tab"])
            assert (await raw(type="tree"))["data"]==[]
if __name__=="__main__":asyncio.run(main())

