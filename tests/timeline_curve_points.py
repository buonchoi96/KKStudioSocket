"""Native Timeline owner header and individual curve point controls, with camera readback."""
import asyncio
import json
import math
import websockets

def near(a,b,tol=.005): return math.isclose(a,b,abs_tol=tol,rel_tol=1e-5)

def evaluate(keys,t):
    # Independent cubic Hermite evaluation for the bounded finite curve fixture.
    for a,b in zip(keys,keys[1:]):
        if a["time"]<=t<=b["time"]:
            dt=b["time"]-a["time"]; u=(t-a["time"])/dt
            return (2*u**3-3*u*u+1)*a["value"]+(u**3-2*u*u+u)*dt*a["outTangent"]+(-2*u**3+3*u*u)*b["value"]+(u**3-u*u)*dt*b["inTangent"]
    raise AssertionError(t)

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
        async def camera():
            r=await raw(type="camera",command="getview")
            assert r["type"]=="success",r
            return r["fov"]
        async def set_fov(v):
            r=await raw(type="camera",command="setview",fov=v)
            assert r["type"]=="success",r
            assert near(await camera(),v)
        async def at(t):
            await req("seek",number=0 if t else 1)
            await req("seek",number=t)
            return await camera()
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        initial=await req("state")
        assert initial["tracks"]==0 and not initial["playing"] and (await raw(type="tree"))["data"]==[]
        saved=await camera()
        tid=None; header=None
        await req("open")
        old_filter=await req("filterState")
        async def timeline_header():
            return next(h for h in (await req("headers",limit=200))["items"] if h["kind"]=="owner" and h["name"]=="Timeline")
        try:
            await req("setSearch",search="")
            header=await timeline_header()
            args=dict(row=header["row"],name=header["name"],category="owner")
            await req("setHeaderExpanded",row=header["row"],name="stale",category="owner",value=False,expect="row_mismatch")
            result=await req("setHeaderExpanded",**args,value=False)
            assert not result["expanded"] and not any(x["owner"]=="Timeline" for x in (await req("visibleModels",limit=200))["items"])
            result=await req("setHeaderExpanded",row=result["row"],name="Timeline",category="owner",value=True)
            assert result["expanded"] and any(x["model"]=="cameraFOV" for x in (await req("visibleModels",limit=200))["items"])
            passed("timeline_native_owner_header_expand_collapse")
            track=await req("addCameraFovTrack")
            tid=track["trackId"]
            await set_fov(30)
            await req("addKeyframe",trackId=tid,number=0)
            await set_fov(50)
            await req("addKeyframe",trackId=tid,number=2)
            await req("selectKeyframe",trackId=tid,number=0)
            await req("applyCurvePreset",option="line")
            key=dict(trackId=tid,number=0)
            await req("addCurvePoint",trackId=tid,number=2,vector=[.5,.2],expect="keyframe_not_found")
            await req("addCurvePoint",**key,vector=[0,.2],expect="invalid_value")
            s=await req("addCurvePoint",**key,vector=[.5,.2])
            assert len(s["curve"])==3 and s["selectedPoint"]==1 and near(s["curve"][1]["value"],.2),s
            assert near(await at(1),34)
            await req("addCurvePoint",**key,vector=[.5,.3],expect="point_exists")
            passed("timeline_native_curve_add_point",curve=s["curve"],fov=await camera())
            await req("selectCurvePoint",**key,row=0,destination=0)
            await req("removeCurvePoint",**key,row=0,destination=0,expect="control_disabled")
            await req("setCurvePoint",**key,row=0,destination=0,option="time",vector=[.2],expect="control_disabled")
            await req("setCurvePoint",**key,row=1,destination=.5,option="value",vector=[.8],expect="control_disabled")
            s=await req("selectCurvePoint",**key,row=1,destination=.5)
            assert s["selectedPoint"]==1
            await req("selectCurvePoint",**key,row=1,destination=.7,expect="row_mismatch")
            passed("timeline_curve_selection_and_endpoint_guard")
            s=await req("setCurvePoint",**key,row=1,destination=.5,option="time",vector=[.75])
            assert near(s["curve"][1]["time"],.75),s
            assert near(await at(1.5),34)
            s=await req("setCurvePoint",**key,row=1,destination=.75,option="value",vector=[.8])
            assert near(s["curve"][1]["value"],.8) and near(await at(1.5),46),s
            passed("timeline_native_curve_time_value_callbacks",curve=s["curve"])
            for option,angle,slope in [("inTangent",45,1),("outTangent",-45,-1)]:
                s=await req("setCurvePoint",**key,row=1,destination=.75,option=option,vector=[angle])
                assert near(s["curve"][1][option],slope),s
            for t in (.375,.875):
                expected=30+20*evaluate(s["curve"],t)
                actual=await at(t*2)
                assert near(actual,expected),(actual,expected,s)
            passed("timeline_native_curve_tangent_callbacks_and_interpolation",curve=s["curve"])
            s=await req("removeCurvePoint",**key,row=1,destination=.75)
            assert len(s["curve"])==2 and s["selectedPoint"]==-1,s
            assert near(await at(1),40)
            passed("timeline_native_curve_remove_point_and_interpolation")
        finally:
            await req("open"); await req("pause")
            if tid is not None: await req("removeTrack",trackId=tid)
            if header is not None:
                h=await timeline_header()
                await req("setHeaderExpanded",row=h["row"],name=h["name"],category="owner",value=header["expanded"])
            await req("setSearch",search=old_filter["search"])
            await req("setAll",value=old_filter["all"])
            await req("seek",number=initial["time"])
            await set_fov(saved)
            if not initial["open"]: await req("close")
            assert (await req("state"))["tracks"]==0 and near(await camera(),saved) and (await raw(type="tree"))["data"]==[]
            passed("timeline_curve_fixture_cleanup")
if __name__=="__main__":
    asyncio.run(main())
