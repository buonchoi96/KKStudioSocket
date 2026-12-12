"""Verify native VideoExport ShowUI, toolbar and IMGUI panel lifecycle without capture."""
import asyncio
import json
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="videoExport",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def settled(wanted):
            deadline=time.monotonic()+8
            while True:
                s=await req("state")
                assert not s["recording"] and not s["generating"] and not s["armed"],s
                if s["open"]==s["toolbar"]==wanted and s["backgroundActive"]==wanted:
                    assert not wanted or s["backgroundPresent"],s
                    return s
                assert time.monotonic()<deadline,s
                await asyncio.sleep(.1)
        available=await req("discover")
        hit=[a for a in available if a["id"]=="videoExport"]
        assert len(hit)==1 and hit[0]["available"] and {"state","open","close","captureState","setCaptureExpanded","setCaptureFps","setExportFpsSame","setExportFps"}.issubset(hit[0]["actions"]),hit
        initial=await req("state")
        assert initial["open"]==initial["toolbar"] and not any(initial[k] for k in ("recording","generating","armed")),initial
        passed("videoexport_window_discovery",state=initial)
        try:
            await req("open")
            opened=await settled(True)
            passed("videoexport_native_window_open",state=opened)
            await req("open")
            assert await settled(True)==opened
            passed("videoexport_window_open_idempotent")
            await req("startRecording",expect="unknown_action")
            assert await settled(True)==opened
            passed("videoexport_window_unsupported_action_guard")
            await req("close")
            closed=await settled(False)
            assert closed["backgroundPresent"],closed
            passed("videoexport_native_window_close",state=closed)
            await req("close")
            assert await settled(False)==closed
            passed("videoexport_window_close_idempotent")
        finally:
            await req("open" if initial["open"] else "close")
            final=await settled(initial["open"])
            # Native ShowUI allocates a reusable background the first time; hidden is the restored state.
            assert final["open"]==initial["open"] and final["toolbar"]==initial["toolbar"]
            passed("videoexport_window_original_visibility_restored",state=final)

if __name__=="__main__":
    asyncio.run(main())