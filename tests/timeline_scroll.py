"""Qualify exact Timeline native ScrollRects with ordinary disposable folder tracks."""
import asyncio
import json
import math
import os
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
        async def gesture_checks(axis):
            await req("setScroll",option=axis,number=.5)
            before=await settle(axis,.5,True)
            inventory=await req("scrollGestureState",option=axis)
            print(json.dumps(dict(test="timeline_gesture_inventory",status="OBSERVED",axis=axis,state=inventory)),flush=True)
            assert not inventory["dragging"],inventory
            await req("dragScrollContent",option=axis,number=1.5,expect="invalid_value")
            await req("scrollWheel",option=axis,number=4,expect="invalid_value")
            assert near((await settle(axis,.5,True))["position"],before["position"])
            for target in (.65,.5):
                await req("dragScrollContent",option=axis,number=target)
                actual=await settle(axis,target,True)
                assert not (await req("scrollGestureState",option=axis))["dragging"],actual
                index=0 if axis=="horizontal" else 1
                assert near(actual["contentPosition"][index]-before["contentPosition"][index],-before["overflow"]*(target-.5),1.5),actual
            passed("timeline_native_content_drag",axis=axis,before=before,restored=actual)
            if inventory["scrollbarBound"] and inventory["scrollbarActive"]:
                for target in (.65,.5):
                    await req("dragScrollbar",option=axis,number=target)
                    actual=await settle(axis,target,True)
                    state=await req("scrollGestureState",option=axis)
                    assert near(state["scrollbarValue"],target,.035),state
                passed("timeline_native_scrollbar_drag",axis=axis,restored=actual)
            else:
                await req("dragScrollbar",option=axis,number=.65,expect="control_disabled")
                print(json.dumps(dict(test="timeline_native_scrollbar_unavailable",status="OBSERVED",axis=axis,state=inventory)),flush=True)
            base=await settle(axis,.5,True)
            for delta in (2,-2):
                previous=await req("scrollState",option=axis)
                await req("scrollWheel",option=axis,number=delta)
                index=0 if axis=="horizontal" else 1
                shift=(1 if axis=="horizontal" else -1)*delta*inventory["sensitivity"]
                expected=previous["position"]-shift/previous["overflow"]
                actual=await settle(axis,expected,True)
                assert abs(shift)>0 and near(actual["contentPosition"][index]-previous["contentPosition"][index],shift,1.5),actual
            assert near(actual["position"],base["position"],.025),actual
            passed("timeline_native_scroll_wheel",axis=axis,before=base,restored=actual)
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_TRACK_PRESS")=="1":
                await req("pressScrollbarTrack",option=axis,number=0,expect="invalid_value")
                pages=[]
                for direction in (1,-1):
                    await req("setScroll",option=axis,number=.5)
                    start=await settle(axis,.5,True)
                    native=await req("scrollGestureState",option=axis)
                    expected=max(0,min(1,start["position"]+direction*native["scrollbarSize"]))
                    result=await req("pressScrollbarTrack",option=axis,number=direction)
                    assert not result["scrollbarPressed"],result
                    page=await settle(axis,expected,True)
                    assert near(page["contentPosition"][0 if axis=="horizontal" else 1]-start["contentPosition"][0 if axis=="horizontal" else 1],-(expected-start["position"])*start["overflow"],1.5),page
                    await asyncio.sleep(.25)
                    released=await req("scrollGestureState",option=axis)
                    assert not released["scrollbarPressed"] and near(released["scroll"]["position"],expected),released
                    pages.append(dict(direction=direction,start=start,expected=expected,page=page,released=released))
                await req("setScroll",option=axis,number=.5)
                restored=await settle(axis,.5,True)
                passed("timeline_native_track_page_press",axis=axis,pages=pages,restored=restored)
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_TRACK_HOLD")=="1":
                holds=[]
                for direction,position in ((1,.05),(-1,.95)):
                    await req("setScroll",option=axis,number=position)
                    start=await settle(axis,position,True)
                    native=await req("scrollGestureState",option=axis)
                    first=await req("holdScrollbarTrack",option=axis,number=direction)
                    assert first["axis"]==axis and first["direction"]==direction,first
                    deadline=time.monotonic()+5
                    while True:
                        held=await req("scrollbarHoldState")
                        if not held["pending"]:break
                        assert time.monotonic()<deadline,held
                        await asyncio.sleep(.02)
                    assert held["reason"]=="completed" and not held["nativePressed"],held
                    assert len(held["samples"])==4 and len(set(held["frames"]))==4,held
                    step=native["scrollbarSize"]
                    samples=held["samples"]
                    assert near(samples[0],max(0,min(1,position+direction*step))),held
                    assert direction*(samples[-1]-samples[0])>.05,held
                    assert all(direction*(b-a)>=-.025 for a,b in zip(samples,samples[1:])),held
                    assert near(samples[-1],held["final"]),held
                    result=await settle(axis,held["final"],True)
                    assert near(result["contentPosition"][0 if axis=="horizontal" else 1]-start["contentPosition"][0 if axis=="horizontal" else 1],-(held["final"]-position)*start["overflow"],1.5),result
                    await asyncio.sleep(.25)
                    released=await req("scrollGestureState",option=axis)
                    assert not released["scrollbarPressed"] and near(released["scroll"]["position"],held["final"]),released
                    holds.append(dict(direction=direction,start=start,hold=held,released=released))
                await req("setScroll",option=axis,number=.5)
                restored=await settle(axis,.5,True)
                passed("timeline_native_track_held_repeat",axis=axis,holds=holds,restored=restored)
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_TRACK_CANCEL")=="1":
                cases=[]
                for close in (False,True):
                    await req("setScroll",option=axis,number=.05)
                    start=await settle(axis,.05,True)
                    await req("holdScrollbarTrack",option=axis,number=1,holdFrames=13,expect="invalid_value")
                    first=await req("holdScrollbarTrack",option=axis,number=1,holdFrames=12)
                    assert first["pending"] and first["nativePressed"] and first["requestedFrames"]==12,first
                    if close:
                        closed=await req("close")
                        assert not closed["open"],closed
                        ended=await req("scrollbarHoldState")
                        assert ended["reason"]=="window_closed",ended
                        await req("open")
                    else:
                        await req("setScroll",option=axis,number=.5,expect="control_disabled")
                        ended=await req("cancelScrollbarHold")
                        assert ended["reason"]=="cancelled",ended
                    assert not ended["pending"] and not ended["nativePressed"],ended
                    assert ended["frames"][0]<=ended["releaseFrame"]<ended["frames"][0]+12,ended
                    assert ended["final"]>start["position"],ended
                    actual=await settle(axis,ended["final"],True)
                    assert near(actual["contentPosition"][0 if axis=="horizontal" else 1]-start["contentPosition"][0 if axis=="horizontal" else 1],-(ended["final"]-start["position"])*start["overflow"],1.5),actual
                    await asyncio.sleep(.25)
                    stable=await req("scrollGestureState",option=axis)
                    assert not stable["scrollbarPressed"] and near(stable["scroll"]["position"],ended["final"]),stable
                    again=await req("cancelScrollbarHold")
                    assert again["reason"]==ended["reason"] and near(again["final"],ended["final"]),again
                    cases.append(dict(close=close,start=start,hold=ended,stable=stable))
                await req("setScroll",option=axis,number=.5)
                await settle(axis,.5,True)
                size=(await req("scrollGestureState",option=axis))["scrollbarSize"]
                await req("pressScrollbarTrack",option=axis,number=-1)
                await settle(axis,.5-size,True)
                await req("setScroll",option=axis,number=.5)
                restored=await settle(axis,.5,True)
                passed("timeline_native_track_hold_interruption",axis=axis,cases=cases,restored=restored)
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
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_GESTURES")=="1": await gesture_checks("horizontal")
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
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_GESTURES")=="1": await gesture_checks("vertical")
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
