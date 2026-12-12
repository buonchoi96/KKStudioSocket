"""Verify native Timeline toolbar right-click subject on an empty disposable scene."""
import asyncio,json,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="timeline",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert (await raw(type="tree"))["data"]==[]
        deadline=time.monotonic()+20
        while True:
            r=await raw(type="ui",adapter="timeline",action="toolbarState")
            if r["type"]=="success":
                initial=r["data"]
                if initial["settled"] and initial["visible"] and initial["interactable"]:break
            else:
                assert r["code"]=="plugin_not_ready",r
            assert time.monotonic()<deadline,r
            await asyncio.sleep(.1)
        assert initial["buttonId"]=="Timeline" and initial["visible"] and initial["interactable"],initial
        assert not initial["playing"] and initial["tracks"]==0,initial
        assert initial["settled"] and initial["open"]==initial["canvasActive"]==initial["toolbarShown"],initial
        passed("timeline_toolbar_discovery",state=initial)
        async def verify(opened):
            deadline=time.monotonic()+5
            while True:
                q=await req("toolbarState")
                if q["settled"]:break
                assert time.monotonic()<deadline,q
                await asyncio.sleep(.05)
            assert q["open"]==q["canvasActive"]==q["toolbarShown"]==opened,q
            assert q["iconColor"]==([0,1,0,1] if opened else [1,1,1,1]),q
            assert not q["playing"] and q["tracks"]==0 and (await req("state"))["open"]==opened,q
            assert (await raw(type="tree"))["data"]==[]
            return q
        try:
            await req("setToolbarVisible",expect="invalid_value")
            assert await req("toolbarState")==initial
            passed("timeline_toolbar_missing_value_guard")
            for opened in (True,False,True):
                q=await req("setToolbarVisible",value=opened)
                assert q["open"]==q["canvasActive"]==opened and not q["playing"],q
                q=await verify(opened)
                assert await req("setToolbarVisible",value=opened)==q
                passed("timeline_toolbar_visibility",open=opened,icon=q["iconColor"])
        finally:
            await verify((await req("toolbarState"))["open"])
            await req("setToolbarVisible",value=initial["open"])
            assert await verify(initial["open"])==initial
            passed("timeline_toolbar_restore")

if __name__=="__main__":asyncio.run(main())