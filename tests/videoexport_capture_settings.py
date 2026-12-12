"""Verify VideoExport capture fields and native OnGUI dependency updates, without recording."""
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
        async def until(predicate):
            deadline=time.monotonic()+8
            while True:
                s=await req("captureState")
                if predicate(s):
                    return s
                assert time.monotonic()<deadline,s
                await asyncio.sleep(.1)
        async def stable():
            return await until(lambda s:1<=s["exportFps"]<=s["fps"]<=10000 and
                               (not s["sameAsCapture"] or s["exportFps"]==s["fps"]))
        async def expect_fps(fps,export,same):
            return await until(lambda s:s["fps"]==fps and s["exportFps"]==export and s["sameAsCapture"]==same)
        initial=await req("captureState")
        original=None
        assert initial["presets"]==[12,24,30,60,120],initial
        try:
            if not initial["open"]:
                await req("setCaptureFps",number=30,expect="control_disabled")
            await req("open")
            await until(lambda s:s["open"] and s["backgroundActive"])
            await req("setCaptureExpanded",value=True)
            original=await stable()
            assert original["expanded"],original
            expanded=await until(lambda s:s["backgroundHeight"]>20)
            passed("videoexport_capture_discovery",fps=original["fps"],exportFps=original["exportFps"],same=original["sameAsCapture"],presets=original["presets"])
            await req("setCaptureExpanded",value=False)
            collapsed=await until(lambda s:not s["expanded"] and s["backgroundHeight"]<expanded["backgroundHeight"]-10)
            await req("setCaptureFps",number=30,expect="control_disabled")
            assert (await req("captureState"))["fps"]==original["fps"]
            passed("videoexport_capture_collapse",expandedHeight=expanded["backgroundHeight"],collapsedHeight=collapsed["backgroundHeight"])
            await req("setCaptureExpanded",value=True)
            await until(lambda s:s["expanded"] and s["backgroundHeight"]>collapsed["backgroundHeight"]+10)
            passed("videoexport_capture_expand")
            await req("setExportFpsSame",value=False)
            await stable()
            await req("setCaptureFps",number=60)
            await stable()
            await req("setExportFps",number=24)
            await expect_fps(60,24,False)
            passed("videoexport_independent_export_fps")
            # Native OnGUI clamps the independent export FPS after capture FPS is reduced.
            await req("setCaptureFps",number=12)
            await expect_fps(12,12,False)
            passed("videoexport_native_export_fps_clamp")
            await req("setExportFpsSame",value=True)
            await expect_fps(12,12,True)
            for fps in (24,30,60,120):
                await req("setCaptureFps",number=fps)
                await expect_fps(fps,fps,True)
                passed("videoexport_native_export_fps_sync",fps=fps)
            for fps in (0,10001,1.5):
                await req("setCaptureFps",number=fps,expect="invalid_value")
            await req("setExportFps",number=30,expect="control_disabled")
            await req("setExportFpsSame",expect="invalid_value")
            await expect_fps(120,120,True)
            await req("setExportFpsSame",value=False)
            await expect_fps(120,120,False)
            await req("setExportFps",number=121,expect="invalid_value")
            await expect_fps(120,120,False)
            passed("videoexport_capture_invalid_guards")
        finally:
            if original is not None:
                await req("setCaptureExpanded",value=True)
                await stable()
                await req("setExportFpsSame",value=False)
                await stable()
                await req("setCaptureFps",number=original["fps"])
                await stable()
                await req("setExportFps",number=original["exportFps"])
                await expect_fps(original["fps"],original["exportFps"],False)
                await req("setExportFpsSame",value=original["sameAsCapture"])
                await expect_fps(original["fps"],original["exportFps"],original["sameAsCapture"])
                passed("videoexport_capture_original_fps_restored")
            await req("setCaptureExpanded",value=initial["expanded"])
            await req("open" if initial["open"] else "close")
            final=await until(lambda s:s["open"]==initial["open"] and s["expanded"]==initial["expanded"] and s["backgroundActive"]==initial["open"])
            idle=await req("state")
            assert not any(idle[k] for k in ("recording","generating","armed")),idle
            passed("videoexport_capture_window_restored",open=final["open"],expanded=final["expanded"])

if __name__=="__main__":
    asyncio.run(main())