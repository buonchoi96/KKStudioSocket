"""Verify the native startupLoad option opens the scene browser on restart, not a scene."""
import asyncio,json,sys,time
import websockets
from websockets.exceptions import ConnectionClosed

async def main():
    phase=sys.argv[1]
    assert phase in ("set-on","observe-on","observe-off")
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(a,action,**p):return await raw(type="ui",adapter=a,action=action,**p)
        async def scene(action,**p):return await ui("nativeScene",action,**p)
        async def until(fn,check,timeout=20):
            end=time.monotonic()+timeout
            while True:
                s=await fn()
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.15)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        if phase=="observe-on":
            s=await until(lambda:scene("state"),lambda x:x["browserVisible"] and x["loaderSceneLoaded"])
            assert not s["previewVisible"] and await raw(type="tree")==[],s
            passed("native_startup_load_browser_open",phase=phase)
            await scene("closeBrowser")
            await until(lambda:scene("state"),lambda x:not x["browserVisible"] and not x["loaderSceneLoaded"])
        else:
            # Observe a bounded stable startup interval, not only the first ping.
            for _ in range(15):
                s=await scene("state")
                assert not s["browserVisible"] and not s["loaderSceneLoaded"],s
                await asyncio.sleep(.2)
            passed("native_startup_load_browser_closed",phase=phase)
        await ui("nativeWorkspace","setTab",option="system")
        p=await ui("nativeSystem","panels")
        row=next(x["row"] for x in p["panels"] if x["name"]=="Option")
        await ui("nativeSystem","setPanel",row=p["selected"],number=row)
        sec=next(x for x in await ui("nativeOption","sections") if x["id"]=="etc")
        if not sec["expanded"]:await ui("nativeOption","setSection",name="etc",value=True)
        g=next(x for x in await ui("nativeOption","nestedChoices") if x["id"]=="startupLoad")
        expected=0 if phase=="observe-on" else 1
        assert g["row"]==expected and g["options"][expected]["value"],g
        passed("native_startup_load_persisted_choice",phase=phase,row=expected)
        if phase=="observe-off":return
        target=1-expected
        g=await ui("nativeOption","setNestedChoice",name="startupLoad",row=expected,number=target)
        assert g["row"]==target and g["options"][target]["value"],g
        passed("native_startup_load_set_choice",phase=phase,row=target)
        assert await raw(type="tree")==[]
        await ui("nativeExit","open",value=True,objectIds=[])
        s=await until(lambda:ui("nativeExit","state"),lambda x:x["visible"] and x["exact"])
        assert s["yesEnabled"] and s["selectionMatches"],s
        await ws.send(json.dumps(dict(type="ui",adapter="nativeExit",action="resolve",itemKey=s["token"],value=True,objectIds=[])))
        try:
            r=json.loads(await asyncio.wait_for(ws.recv(),10))
            assert r["type"]=="success" and r["data"]["confirmed"],r
        except ConnectionClosed:pass

if __name__=="__main__":asyncio.run(main())
