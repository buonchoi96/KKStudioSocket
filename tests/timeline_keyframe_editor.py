"""Native Timeline keyframe editor E2E using a disposable Camera FOV track."""
import asyncio
import json
import math
import websockets

def near(a,b,tol=.005):
    return math.isclose(a,b,abs_tol=tol,rel_tol=1e-5)

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(payload):
            await ws.send(json.dumps(payload))
            r=await asyncio.wait_for(ws.recv(),12)
            return json.loads(r)
        async def req(action,expect=None,**kw):
            r=await raw(dict(type="ui",adapter="timeline",action=action,**kw))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(name,**kw):
            print(json.dumps(dict(test=name,status="PASS",**kw)),flush=True)
        async def camera():
            r=await raw(dict(type="camera",command="getview"))
            assert r["type"]=="success",r
            return r["fov"]
        async def fov(value):
            r=await raw(dict(type="camera",command="setview",fov=value))
            assert r["type"]=="success",r
            assert near(await camera(),value)
        async def seek(t):
            # Timeline's native Seek may short-circuit the current cursor.
            await req("seek",number=0 if t else 1)
            await req("seek",number=t)
            return await camera()
        initial=await req("state")
        initial_tree=await raw(dict(type="tree"))
        assert initial_tree["type"]=="success" and not initial_tree["data"],initial_tree
        assert initial["tracks"]==0 and not initial["playing"],initial
        saved=await camera()
        tid=None
        try:
            await req("open")
            await req("keyframeEditorState",expect="control_disabled")
            t=await req("addCameraFovTrack")
            tid=t["trackId"]
            await fov(30)
            await req("addKeyframe",trackId=tid,number=0)
            await fov(50)
            await req("addKeyframe",trackId=tid,number=2)
            await req("selectKeyframe",trackId=tid,number=0)
            before=await req("keyframeEditorState")
            assert before["time"]==0 and near(before["value"],30) and before["writable"],before
            passed("native_editor_state",curve=before["curve"])
            for preset,factor in [("line",.25),("top",.4375),("bottom",.0625),("hermite",.15625),("stairs",0)]:
                s=await req("applyCurvePreset",option=preset)
                assert near(s["samples"][1],factor),(preset,s)
                actual=await seek(.5)
                expected=30+20*factor
                assert near(actual,expected),(preset,actual,expected)
                passed("native_curve_preset",preset=preset,factor=s["samples"][1],cameraFov=actual)
            await req("applyCurvePreset",option="not_a_preset",expect="invalid_value")
            top=await req("applyCurvePreset",option="top")
            await req("copyCurve")
            await req("applyCurvePreset",option="bottom")
            pasted=await req("pasteCurve")
            assert pasted["curve"]==top["curve"],pasted
            assert near(await seek(.5),38.75)
            passed("native_curve_copy_paste",cameraFov=await camera())
            inverted=await req("invertCurve")
            assert near(inverted["samples"][1],.0625),inverted
            assert near(await seek(.5),31.25)
            passed("native_curve_invert",cameraFov=await camera())
            await req("applyCurvePreset",option="line")
            await req("selectKeyframe",trackId=tid,number=2)
            await fov(60)
            captured=await req("useCurrentKeyframeValue")
            assert near(captured["value"],60),captured
            assert near(await seek(1),45)
            passed("native_use_current_value",cameraFov=await camera())
            await req("seek",number=0)
            await req("useCurrentKeyframeTime",expect="keyframe_exists")
            assert [k["time"] for k in (await req("keyframes",trackId=tid))["items"]]==[0,2]
            await req("seek",number=3)
            moved=await req("useCurrentKeyframeTime")
            assert moved["time"]==3 and near(moved["value"],60),moved
            assert [k["time"] for k in (await req("keyframes",trackId=tid))["items"]]==[0,3]
            assert near(await seek(1.5),45)
            passed("native_use_current_time_collision_and_interpolation",cameraFov=await camera())
        finally:
            await req("open")
            await req("pause")
            if tid is not None and any(t["trackId"]==tid for t in (await req("tracks"))["items"]):
                await req("removeTrack",trackId=tid)
            await req("seek",number=initial["time"])
            await fov(saved)
            if not initial["open"]: await req("close")
            final=await req("state")
            assert final["tracks"]==0 and final["open"]==initial["open"],final
            assert near(await camera(),saved)
            assert (await raw(dict(type="tree")))["data"]==initial_tree["data"]
            passed("editor_fixture_cleanup")

if __name__=="__main__":
    asyncio.run(main())
