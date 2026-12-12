"""Qualify the exact native Timeline resize handle with geometry and restoration."""
import asyncio,json,math,time
import websockets

def near(a,b,tol=.25):
    return all(abs(x-y)<=tol for x,y in zip(a,b))

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="timeline",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        state=await req("state")
        assert not state["playing"] and state["tracks"]==0 and (await raw(type="tree"))["data"]==[],state
        old=None
        try:
            await req("open")
            old=await req("windowGeometry")
            print(json.dumps(dict(test="timeline_resize_initial",status="OBSERVED",state=old)),flush=True)
            assert all(lo<=x<=hi for lo,x,hi in zip(old["minSize"],old["size"],old["maxSize"])),old
            for vector in ([0,0],[1],[old["maxSize"][0]+20,old["size"][1]]):
                await req("setWindowSize",vector=vector,expect="invalid_value")
            assert near((await req("windowGeometry"))["size"],old["size"])
            passed("timeline_resize_bounds_guard",state=old)
            goal=[x+40 if x+40<=hi else x-40 for x,hi in zip(old["size"],old["maxSize"])]
            assert all(lo<=x<=hi for lo,x,hi in zip(old["minSize"],goal,old["maxSize"])),goal
            async def settle(size,ref):
                end=time.monotonic()+10
                while True:
                    s=await req("windowGeometry")
                    delta=[x-y for x,y in zip(size,ref["size"])]
                    expected_rect=[x+d for x,d in zip(ref["rect"],delta)]
                    expected_h=[x+d for x,d in zip(ref["horizontalViewport"],delta)]
                    expected_v=ref["verticalViewport"][1]+delta[1]
                    if near(s["size"],size) and near(s["rect"],expected_rect) and near(s["horizontalViewport"],expected_h,2) and abs(s["verticalViewport"][1]-expected_v)<=2:
                        return s
                    assert time.monotonic()<end,(s,ref,delta)
                    await asyncio.sleep(.15)
            await req("setWindowSize",vector=goal)
            changed=await settle(goal,old)
            assert near(changed["position"],old["position"]),changed
            passed("timeline_resize_native_geometry",before=old,after=changed)
            await req("setWindowSize",vector=old["size"])
            restored=await settle(old["size"],changed)
            assert near(restored["rect"],old["rect"]) and near(restored["horizontalViewport"],old["horizontalViewport"],2) and near(restored["verticalViewport"],old["verticalViewport"],2),restored
            passed("timeline_resize_reverse",restored=restored)
        finally:
            if old is not None:
                current=await req("windowGeometry")
                if not near(current["size"],old["size"]): await req("setWindowSize",vector=old["size"])
            await req("close")
            await req("windowGeometry",expect="window_closed")
            await req("setWindowSize",vector=[700,400],expect="window_closed")
            if state["open"]:await req("open")
        assert (await req("state"))["open"]==state["open"] and (await raw(type="tree"))["data"]==[]
        passed("timeline_resize_restoration")

if __name__=="__main__":asyncio.run(main())
