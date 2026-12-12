"""Qualify exact Timeline native ScrollRects with ordinary disposable folder tracks."""
import asyncio
import json
import math
import time
import websockets

def near(a,b,tol=.025):
    return math.isclose(a,b,abs_tol=tol,rel_tol=1e-5)

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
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
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def settle(axis,pos=None,need_overflow=False):
            end=time.monotonic()+10
            while True:
                s=await req("scrollState",option=axis)
                if (not need_overflow or s["scrollable"]) and (pos is None or near(s["position"],pos)) and (axis!="vertical" or s["synced"]):
                    return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.1)
        initial=await req("state")
        assert initial["tracks"]==0 and not initial["playing"] and (await raw(type="tree"))["data"]==[],initial
        folders=[]; tracks=[]; before={}; old_filter=None
        await req("open")
        try:
            old_filter=await req("filterState")
            await req("setSearch",search="")
            await req("setAll",value=True)
            for axis in ("horizontal","vertical"):
                before[axis]=await settle(axis)
            await req("scrollState",option="diagonal",expect="invalid_value")
            await req("setScroll",option="horizontal",number=-.1,expect="invalid_value")
            await req("setScroll",option="vertical",number=1.1,expect="invalid_value")
            passed("timeline_scroll_guards",before=before)
            if not before["horizontal"]["scrollable"]:
                await req("setDuration",number=max(initial["duration"],60))
            await settle("horizontal",need_overflow=True)
            await req("setScroll",option="horizontal",number=.2)
            a=await settle("horizontal",.2,True)
            await req("setScroll",option="horizontal",number=.8)
            b=await settle("horizontal",.8,True)
            assert abs(a["contentPosition"][0]-b["contentPosition"][0])>1,(a,b)
            assert near(a["overflow"],b["overflow"],.5),(a,b)
            assert near(abs(a["contentPosition"][0]-b["contentPosition"][0]),a["overflow"]*.6,1.5),(a,b)
            passed("timeline_horizontal_scroll",before=a,after=b)
            await req("setScroll",option="horizontal",number=.2)
            c=await settle("horizontal",.2,True)
            assert near(c["contentPosition"][0],a["contentPosition"][0],.5),(a,c)
            passed("timeline_horizontal_reverse",restored=c)
            for i in range(10):
                v=await settle("vertical")
                if i>0 and v["scrollable"] and v["overflow"]>8:break
                r=await raw(type="add",command="folder",name="TimelineScrollFixture"+str(i))
                assert r["type"]=="success",r
                oid=r["objectId"];folders.append(oid)
                await req("selectObject",objectId=oid)
                end=time.monotonic()+5
                while (await req("state"))["selectedObjectId"]!=oid:
                    assert time.monotonic()<end
                    await asyncio.sleep(.1)
                for model in ("position","rotation","scale"):
                    t=await req("addObjectTransformTrack",objectId=oid,option=model)
                    tracks.append(t["trackId"])
                    await req("addKeyframe",trackId=t["trackId"],number=0)
                    await req("addKeyframe",trackId=t["trackId"],number=2)
                await asyncio.sleep(.2)
            assert len(tracks)>=3 and (await req("state"))["tracks"]==len(tracks)
            await settle("vertical",need_overflow=True)
            await req("setScroll",option="vertical",number=.8)
            a=await settle("vertical",.8,True)
            await req("setScroll",option="vertical",number=.2)
            b=await settle("vertical",.2,True)
            assert abs(a["contentPosition"][1]-b["contentPosition"][1])>1,(a,b)
            assert near(a["overflow"],b["overflow"],.5),(a,b)
            assert near(abs(a["contentPosition"][1]-b["contentPosition"][1]),a["overflow"]*.6,1.5),(a,b)
            for state in (a,b):
                assert near(state["keyframesY"],state["contentPosition"][1],.25) and near(state["miscY"],state["contentPosition"][1],.25),state
            passed("timeline_vertical_scroll_native_sync",before=a,after=b,fixtureTracks=len(tracks))
            await req("setScroll",option="vertical",number=.8)
            c=await settle("vertical",.8,True)
            assert near(c["contentPosition"][1],a["contentPosition"][1],.5),(a,c)
            passed("timeline_vertical_reverse",restored=c)
        finally:
            await req("open")
            for tid in tracks:
                await req("removeTrack",trackId=tid)
            for oid in reversed(folders):
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            await req("setDuration",number=initial["duration"])
            if old_filter:
                await req("setSearch",search=old_filter["search"])
                await req("setAll",value=old_filter["all"])
            for axis,state in before.items():
                current=await settle(axis)
                if current["scrollable"] and state["scrollable"]:
                    await req("setScroll",option=axis,number=max(0,min(1,state["position"])))
                    await settle(axis,max(0,min(1,state["position"])))
            await req("close")
            await req("scrollState",option="horizontal",expect="window_closed")
            await req("setScroll",option="vertical",number=.5,expect="window_closed")
            if initial["open"]:await req("open")
            final=await req("state")
            assert final["tracks"]==0 and final["open"]==initial["open"] and near(final["duration"],initial["duration"]),final
            assert (await raw(type="tree"))["data"]==[]
            passed("timeline_scroll_restoration",state=final)

if __name__=="__main__":asyncio.run(main())
