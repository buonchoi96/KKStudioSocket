"""Verify actual native Flow IMGUI window geometry and overflowing list scrolling."""
import asyncio
import json
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),45))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="timeline",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        initial=await req("state")
        assert not initial["playing"] and initial["tracks"]==0 and (await raw(type="tree"))["data"]==[],initial
        await req("open")
        if initial["duration"]<4:await req("setDuration",number=6)
        key=None
        try:
            await req("createFlowExecutionFixture",option="lists",expect="confirmation_required")
            made=await req("createFlowExecutionFixture",option="lists",value=True)
            key=dict(trackId=made["trackId"],option="lists",value=True)
            assert len(made["keys"])==40 and made["storedCount"]==0,made
            async def settle(check=lambda s:True):
                deadline=time.monotonic()+20
                while True:
                    state=await req("flowListState",**key)
                    if state["geometry"] and all(state.get(a,{}).get("fresh",False) for a in ("labels","variables")) and check(state):return state
                    assert time.monotonic()<deadline,state
                    await asyncio.sleep(.12)
            first=await settle()
            assert first["labels"]["rows"]==["KKStudioSocket_Flow_Label_"+chr(65+i) for i in range(20)],first
            assert first["variables"]["rows"]==["KKStudioSocket_Flow_Var_"+chr(65+i) for i in range(20)],first
            rect=first["rect"]; screen=first["screen"]
            target=[min(max(0,rect[0]+32),screen[0]-500),min(max(0,rect[1]+25),screen[1]-400),500,400]
            if target[0]==rect[0] and target[1]==rect[1]:target[0]=max(0,target[0]-35)
            assert min(target[:2])>=0 and target[:2]!=rect[:2],(first,target)
            await req("setFlowListGeometry",**key,vector=[-1,0,500,400],expect="invalid_value")
            await req("setFlowListGeometry",**key,vector=target)
            def target_rect(s):return all(abs(a-b)<1 for a,b in zip(s["rect"],target))
            moved=await settle(target_rect)
            delta=[moved["origin"][i]-first["origin"][i] for i in range(2)]
            assert all(abs(delta[i]-(moved["rect"][i]-rect[i]))<3 for i in range(2)),(first,moved,delta)
            passed("flow_native_window_geometry",before=rect,after=moved["rect"],beforeOrigin=first["origin"],afterOrigin=moved["origin"])
            for axis in ("labels","variables"):
                before=await settle()
                observed=before[axis]
                assert observed["overflow"]>1 and observed["scroll"][1]<1 and 0<len(observed["visible"])<20 and observed["visible"][0]==observed["rows"][0],(axis,observed)
                other="variables" if axis=="labels" else "labels"
                await req("setFlowListScroll",**key,category=axis,number=2,expect="invalid_value")
                await req("setFlowListScroll",**key,category="unknown",number=1,expect="invalid_value")
                await req("setFlowListScroll",**key,category=axis,number=1)
                bottom=await settle(lambda s:s[axis]["scroll"][1]>1)
                end=bottom[axis]
                assert abs(end["scroll"][1]-end["overflow"])<2 and end["visible"] and end["visible"][-1]==end["rows"][-1] and end["visible"][0]!=observed["visible"][0],(axis,observed,end)
                assert abs(bottom[other]["scroll"][1]-before[other]["scroll"][1])<1,(axis,bottom)
                await req("setFlowListScroll",**key,category=axis,number=0)
                restored=await settle(lambda s:s[axis]["scroll"][1]<1)
                assert restored[axis]["visible"]==observed["visible"],(axis,restored)
                passed("flow_native_overflow_scroll",axis=axis,before=observed,bottom=end,restored=restored[axis])
            await req("setFlowListGeometry",**key,category="restore",vector=[rect[0],rect[1]-1,rect[2],rect[3]],expect="invalid_value")
            await req("setFlowListGeometry",**key,category="restore",vector=rect)
            again=await settle(lambda s:all(abs(a-b)<1 for a,b in zip(s["rect"],rect)))
            assert all(abs(a-b)<3 for a,b in zip(again["origin"],first["origin"])),(first,again)
            passed("flow_native_window_geometry_restore",rect=again["rect"],origin=again["origin"])
        finally:
            if key is not None:
                assert (await req("removeFlowExecutionFixture",**key))["removed"]
                assert not (await req("flowState"))["editorOpen"]
            await req("setDuration",number=initial["duration"])
            await req("seek",number=initial["time"])
            if not initial["open"]:await req("close")
            final=await req("state")
            assert final["tracks"]==0 and not final["playing"] and final["open"]==initial["open"] and (await raw(type="tree"))["data"]==[],final
            passed("flow_native_list_fixture_restored")

if __name__=="__main__":asyncio.run(main())
