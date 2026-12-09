"""Timeline native UI E2E; only run on an empty disposable Studio scene."""
import asyncio
import json
import math
import time
import websockets

URL = "ws://127.0.0.1:8765/ws"

def near(a, b, tol=0.005):
    return math.isclose(float(a), float(b), rel_tol=1e-5, abs_tol=tol)

async def main():
    async with websockets.connect(URL, open_timeout=3) as ws:
        seq = 0

        async def raw(message):
            await ws.send(json.dumps(message))
            return json.loads(await asyncio.wait_for(ws.recv(), 12))

        async def request(action, expect=None, **kwargs):
            nonlocal seq
            seq += 1
            rid = "timeline-" + str(seq)
            r = await raw({"type":"ui","adapter":"timeline","action":action,"requestId":rid,**kwargs})
            assert r.get("requestId") == rid, r
            if expect:
                assert r["type"] == "error" and r["code"] == expect, r
                return r
            assert r["type"] == "success", r
            return r["data"]

        def passed(name, **evidence):
            print(json.dumps({"test":name,"status":"PASS",**evidence}), flush=True)

        async def get_camera():
            r = await raw({"type":"camera","command":"getview"})
            assert r["type"] == "success" and "fov" in r, r
            return r

        async def set_fov(value):
            r = await raw({"type":"camera","command":"setview","fov":value})
            assert r["type"] == "success", r
            assert near((await get_camera())["fov"], value)

        deadline = time.monotonic()+15
        while True:
            available = await request("discover")
            a = next(a for a in available if a["id"]=="timeline")
            if a["available"]:
                break
            assert a["code"] == "plugin_not_ready" and time.monotonic() < deadline, a
            await asyncio.sleep(.5)
        passed("timeline_adapter_discovery")
        tree = await raw({"type":"tree"})
        assert tree["type"] == "success" and not tree["data"], "Requires empty disposable scene"
        initial = await request("state")
        print(json.dumps({"initial":initial}), flush=True)
        assert initial["tracks"] == 0 and not initial["playing"], initial
        original_camera = await get_camera()
        assert original_camera["mode"] == "free", original_camera
        track_id = None
        try:
            opened = await request("open")
            assert opened["open"] and (await request("state"))["open"]
            passed("timeline_window_open")
            await asyncio.sleep(.3)
            # Native input callbacks and their state readback.
            for action, field, value in [
                ("setDuration","duration",8),
                ("setFrameRate","fps",24),
                ("setBlockLength","blockLength",1),
                ("setDivisions","divisions",4),
            ]:
                s = await request(action, number=value)
                assert near(s[field], value), (action,s)
                assert near((await request("state"))[field], value)
                passed(action, value=value)
            await request("setFrameRate",number=0,expect="invalid_value")
            await request("setFrameRate",number=24.5,expect="invalid_value")
            await request("setDuration",number=-1,expect="invalid_value")
            await request("setBlockLength",number=.001,expect="invalid_value")
            await request("setDivisions",number=129,expect="invalid_value")
            passed("timeline_invalid_values")
            state = await request("state")
            z = state["zoom"]
            assert (await request("zoomIn"))["zoom"] > z
            assert (await request("zoomOut"))["zoom"] < z*1.05+0.0001
            passed("timeline_zoom_controls", initial=z, final=(await request("state"))["zoom"])
            help_state = await request("help",value=not initial["help"])
            assert help_state["help"] == (not initial["help"])
            assert (await request("help",value=initial["help"]))["help"] == initial["help"]
            passed("timeline_help_toggle")

            assert (await request("tracks"))["total"] == 0
            track = await request("addCameraFovTrack")
            track_id = track["trackId"]
            assert track["model"] == "cameraFOV" and track["owner"] == "Timeline"
            actual = await request("tracks")
            assert actual["total"] == 1 and actual["items"][0]["trackId"] == track_id
            await request("addCameraFovTrack",expect="track_exists")
            passed("timeline_track_create_discover", track=track)

            assert (await request("selectTrack",trackId=track_id))["selected"]
            assert (await request("tracks"))["items"][0]["selected"]
            assert (await request("clearTrackSelection"))["selected"] == 0
            passed("timeline_track_select_clear")

            # Two native keyframes capture real camera values, not fabricated plugin state.
            await set_fov(30)
            a = await request("addKeyframe",trackId=track_id,number=0)
            assert near(a["value"],30), a
            await set_fov(50)
            b = await request("addKeyframe",trackId=track_id,number=2)
            assert near(b["value"],50), b
            await request("addKeyframe",trackId=track_id,number=2,expect="keyframe_exists")
            keys = await request("keyframes",trackId=track_id)
            assert keys["total"] == 2 and [k["time"] for k in keys["items"]] == [0,2], keys
            assert [k["value"] for k in keys["items"]] == [30,50], keys
            passed("timeline_keyframe_capture_discover", keys=keys["items"])

            # Independently read back the actual Studio camera after Timeline interpolation.
            for t, fov in [(2,50),(0,30),(1,40)]:
                s = await request("seek",number=t)
                assert near(s["time"],t), s
                actual_fov = (await get_camera())["fov"]
                assert near(actual_fov,fov,.05), (t,actual_fov,fov)
                passed("timeline_seek_camera_readback", time=t, fov=actual_fov)

            await request("seek",number=1)
            assert near((await request("nextFrame"))["time"],1+1/24)
            assert near((await request("previousFrame"))["time"],1)
            passed("timeline_step_forward_backward")

            await request("seek",number=.25)
            started = await request("play")
            assert started["playing"]
            await asyncio.sleep(.4)
            later = await request("state")
            assert later["playing"] and later["time"] > started["time"]+.05, (started,later)
            # Play action is idempotent even though the upstream method toggles.
            assert (await request("play"))["playing"]
            await request("setDuration",number=10,expect="playing")
            paused = await request("pause")
            assert not paused["playing"]
            await asyncio.sleep(.2)
            assert near((await request("state"))["time"],paused["time"])
            passed("timeline_play_pause_advancement", start=started["time"], end=later["time"])
            stopped = await request("stop")
            assert not stopped["playing"] and near(stopped["time"],0)
            assert near((await get_camera())["fov"],30,.05)
            passed("timeline_stop_camera_readback")
            # Verify enable toggle against camera interpolation, not only a field.
            assert not (await request("setTrackEnabled",trackId=track_id,value=False))["enabled"]
            await set_fov(60)
            await request("seek",number=1)
            assert near((await get_camera())["fov"],60)
            assert (await request("setTrackEnabled",trackId=track_id,value=True))["enabled"]
            await request("seek",number=1.5)
            assert near((await get_camera())["fov"],45,.05)
            passed("timeline_track_enabled_interpolation_readback")

            selected = await request("selectKeyframe",trackId=track_id,number=0)
            assert selected["keyframeWindow"] and selected["selectedKeyframes"]==1
            assert [k["time"] for k in (await request("keyframes",trackId=track_id))["items"] if k["selected"]]==[0]
            await request("nextKeyframe")
            assert [k["time"] for k in (await request("keyframes",trackId=track_id))["items"] if k["selected"]]==[2]
            await request("previousKeyframe")
            assert [k["time"] for k in (await request("keyframes",trackId=track_id))["items"] if k["selected"]]==[0]
            await request("selectKeyframe",trackId=track_id,number=2)
            passed("timeline_keyframe_selection_navigation")

            await request("moveKeyframe",trackId=track_id,number=2,destination=0,expect="keyframe_exists")
            before = await request("keyframes",trackId=track_id)
            assert [k["time"] for k in before["items"]]==[0,2]
            moved = await request("moveKeyframe",trackId=track_id,number=2,destination=3)
            assert moved["time"]==3 and near(moved["value"],50)
            keys = (await request("keyframes",trackId=track_id))["items"]
            assert [k["time"] for k in keys]==[0,3] and keys[1]["selected"],keys
            await request("seek",number=1.51)
            await request("seek",number=1.5)
            assert near((await get_camera())["fov"],40,.05)
            passed("timeline_keyframe_move_collision_and_interpolation")

            await set_fov(60)
            await request("addKeyframe",trackId=track_id,number=4)
            await request("selectKeyframe",trackId=track_id,number=4)
            deleted = await request("deleteKeyframe",trackId=track_id,number=4)
            assert deleted["remaining"]==2 and not deleted["trackRemoved"]
            keys = await request("keyframes",trackId=track_id)
            assert [k["time"] for k in keys["items"]]==[0,3],keys
            state = await request("clearKeyframeSelection")
            assert not state["keyframeWindow"] and state["selectedKeyframes"]==0
            passed("timeline_keyframe_delete_and_clear")
        finally:
            await request("open")
            await request("pause")
            if track_id is not None:
                current = await request("tracks")
                if any(t["trackId"] == track_id for t in current["items"]):
                    await request("removeTrack",trackId=track_id)
                assert (await request("tracks"))["total"] == initial["tracks"]
                await request("keyframes",trackId=track_id,expect="track_not_found")
                passed("timeline_remove_track")
            for action, field in [
                ("setDuration","duration"),("setFrameRate","fps"),
                ("setBlockLength","blockLength"),("setDivisions","divisions"),
            ]:
                await request(action,number=initial[field])
            await request("seek",number=initial["time"])
            await request("help",value=initial["help"])
            await set_fov(original_camera["fov"])
            await request("close")
            assert not (await request("state"))["open"]
            await request("tracks",expect="window_closed")
            if initial["open"]:
                await request("open")
            final = await request("state")
            for field in ("open","playing","time","duration","fps","blockLength","divisions","help","tracks","selected","keyframeWindow","selectedKeyframes"):
                assert near(final[field],initial[field]) if isinstance(initial[field],(int,float)) else final[field]==initial[field], (field,initial,final)
            assert near((await get_camera())["fov"],original_camera["fov"])
            final_tree = await raw({"type":"tree"})
            assert final_tree["data"] == tree["data"]
            # Zoom is a session-only UI setting; the disposable process is closed by the runner.
            passed("timeline_close_restore_scene", zoom_before=initial["zoom"], zoom_after=final["zoom"])

if __name__ == "__main__":
    asyncio.run(main())
