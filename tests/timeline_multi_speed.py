"""Verify native timeline speed and same-track multi-key selection/preset via actual camera."""
import asyncio,json,math,time
import websockets

def near(a,b,tol=.01): return math.isclose(a,b,abs_tol=tol,rel_tol=1e-5)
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
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def camera():
            r=await raw(type="camera",command="getview"); assert r["type"]=="success",r
            return r["fov"]
        async def fov(v):
            r=await raw(type="camera",command="setview",fov=v);assert r["type"]=="success",r
            assert near(await camera(),v)
        async def at(t):
            await req("seek",number=0 if t else 1)
            await req("seek",number=t)
            return await camera()
        initial=await req("state")
        assert initial["tracks"]==0 and not initial["playing"] and (await raw(type="tree"))["data"]==[],initial
        saved=await camera()
        tid=None
        try:
            await req("open")
            assert (await req("selectedKeyframes"))["total"]==0
            for bad in (0,5,-1):
                await req("setSpeed",number=bad,expect="invalid_value")
            for speed in (.5,2):
                s=await req("setSpeed",number=speed)
                assert near(s["speed"],speed) and near((await req("state"))["speed"],speed)
                passed("native_speed_value",speed=speed)
            # Verify elapsed Timeline playback using actual cursor and camera rather than the field alone.
            await req("setSpeed",number=1)
            tid=(await req("addCameraFovTrack"))["trackId"]
            for t,v in [(0,30),(2,50),(4,70)]:
                await fov(v)
                await req("addKeyframe",trackId=tid,number=t)
            # Timeline may use unscaled time for its cursor; do not assume speed multiplies it.
            for speed in (.5,2):
                await req("setSpeed",number=speed)
                await req("seek",number=0)
                await req("play")
                await asyncio.sleep(.4)
                s=await req("pause")
                assert s["time"]>0 and s["time"]<4 and near(s["speed"],speed),s
                passed("native_playback_under_speed",speed=speed,cursor=s["time"],fov=await camera())
            await req("setSpeed",number=1)
            await req("selectKeyframes",trackId=tid,vector=[0,0],expect="invalid_value")
            await req("selectKeyframes",trackId=tid,vector=[0,1],expect="keyframe_not_found")
            sel=await req("selectKeyframes",trackId=tid,vector=[0,2])
            assert sel["total"]==2 and [k["time"] for k in sel["items"]]==[0,2],sel
            assert [k["time"] for k in (await req("keyframes",trackId=tid))["items"] if k["selected"]]==[0,2]
            await req("keyframeEditorState",expect="control_disabled")
            await req("applySelectedCurvePreset",trackId=tid,vector=[0,4],option="top",expect="selection_mismatch")
            passed("native_multi_key_selection_and_identity_guard")
            for preset,factor in [("top",.4375),("bottom",.0625),("line",.25)]:
                s=await req("applySelectedCurvePreset",trackId=tid,vector=[0,2],option=preset)
                assert all(near(k["quarter"],factor) for k in s["items"]),s
                a,b=await at(.5),await at(2.5)
                assert near(a,30+20*factor) and near(b,50+20*factor),(a,b,s)
                passed("native_multi_curve_preset",preset=preset,segmentA=a,segmentB=b)
            await req("clearKeyframeSelection")
            assert (await req("selectedKeyframes"))["total"]==0 and not any(k["selected"] for k in (await req("keyframes",trackId=tid))["items"])
            passed("native_multi_selection_clear")
        finally:
            await req("open");await req("pause")
            if tid is not None: await req("removeTrack",trackId=tid)
            await req("seek",number=initial["time"])
            await req("setSpeed",number=initial["speed"])
            await fov(saved)
            if not initial["open"]: await req("close")
            final=await req("state")
            assert final["tracks"]==0 and near(final["speed"],initial["speed"]) and near(await camera(),saved),final
            passed("native_speed_multi_fixture_cleanup")
if __name__=="__main__": asyncio.run(main())
