"""Exercise reviewed VideoExport controls in disposable Studio; never capture or record."""
import asyncio
import json
import math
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
        async def until(action,predicate):
            deadline=time.monotonic()+8
            while True:
                s=await req(action)
                if predicate(s):
                    return s
                assert time.monotonic()<deadline,(action,s)
                await asyncio.sleep(.1)
        async def stable_height(action):
            prev=await req(action)
            for _ in range(40):
                await asyncio.sleep(.1)
                s=await req(action)
                if s["backgroundHeight"]>20 and abs(s["backgroundHeight"]-prev["backgroundHeight"])<.1:
                    return s
                prev=s
            raise AssertionError(("unstable height",action,prev))
        initial=await req("state")
        c0=await req("captureState")
        v0=await req("videoState")
        d0=await req("durationState")
        o0=await req("otherState")
        s0=await req("sourceState")
        assert not any(initial[k] for k in ("recording","generating","armed")),initial
        assert d0["mode"] in d0["modes"] and d0["count"]>=0,d0
        original_source=next(r for r in s0["items"] if r["index"]==s0["selected"])
        assert original_source["reviewed"],original_source
        try:
            if not initial["open"]:
                await req("setVideoExpanded",value=True,expect="control_disabled")
            await req("open")
            await until("state",lambda s:s["open"] and s["backgroundActive"])
            await req("setCaptureExpanded",value=True)
            await req("setVideoExpanded",value=True)
            await req("setOtherExpanded",value=True)
            await stable_height("videoState")
            src=await req("sourceState")
            types={r["type"]:r for r in src["items"] if r["reviewed"]}
            expected={"VideoExport.ScreenshotPlugins.ScreencapPlugin","VideoExport.ScreenshotPlugins.Builtin"}
            assert set(types)==expected,src
            passed("videoexport_source_discovery",items=src["items"],selected=src["selected"])
            for t in sorted(expected):
                row=types[t]
                s=await req("setSource",row=row["index"],option=t)
                assert s["selected"]==row["index"] and s["width"]>0 and s["height"]>0,s
                await asyncio.sleep(.2)
                s=await req("sourceState")
                assert s["selected"]==row["index"],s
                v=await req("videoState")
                assert (v["sourceWidth"],v["sourceHeight"])==(s["width"],s["height"]),(s,v)
                assert s["extension"] in ("bmp","png","jpg","exr") and s["format"].lower()==s["extension"],s
                passed("videoexport_source_native_readback",type=t,width=s["width"],height=s["height"],format=s["format"])
            prev=await req("sourceState")
            await req("setSource",row=999,option="missing",expect="invalid_value")
            await req("setSource",row=prev["selected"],option="wrong",expect="invalid_value")
            assert await req("sourceState")==prev
            await req("setSource",row=original_source["index"],option=original_source["type"])
            assert (await req("sourceState"))["selected"]==s0["selected"]
            passed("videoexport_source_invalid_guard_and_restore")
            v=await req("videoState")
            assert v["formats"]==["MP4","WEBM","GIF","MOV","WEBP","AVIF","MKV"],v
            passed("videoexport_video_discovery",formats=v["formats"],sourceWidth=v["sourceWidth"],sourceHeight=v["sourceHeight"])
            expanded=await stable_height("videoState")
            await req("setVideoExpanded",value=False)
            collapsed=await until("videoState",lambda s:not s["expanded"] and s["backgroundHeight"]<expanded["backgroundHeight"]-10)
            await req("setAutoGenerate",value=True,expect="control_disabled")
            await req("setVideoExpanded",value=True)
            await until("videoState",lambda s:s["expanded"] and s["backgroundHeight"]>collapsed["backgroundHeight"]+10)
            passed("videoexport_video_section_geometry",expandedHeight=expanded["backgroundHeight"],collapsedHeight=collapsed["backgroundHeight"])
            await req("setAutoGenerate",value=True)
            on=await stable_height("videoState")
            await req("setAutoGenerate",value=False)
            off=await until("videoState",lambda s:not s["autoGenerate"] and s["backgroundHeight"]<on["backgroundHeight"]-10)
            await req("setResize",value=True,expect="control_disabled")
            await req("setVideoFormat",option="MP4",expect="control_disabled")
            await req("setAutoGenerate",value=True)
            await until("videoState",lambda s:s["autoGenerate"] and s["backgroundHeight"]>off["backgroundHeight"]+10)
            passed("videoexport_create_video_dependencies",onHeight=on["backgroundHeight"],offHeight=off["backgroundHeight"])
            for fmt in v["formats"]:
                assert (await req("setVideoFormat",option=fmt))["format"]==fmt
                await asyncio.sleep(.15)
                assert (await req("videoState"))["format"]==fmt
                passed("videoexport_format_selection",format=fmt)
            await req("setVideoFormat",option="mp4",expect="invalid_value")
            await req("setVideoFormat",option="INVALID",expect="invalid_value")
            assert (await req("videoState"))["format"]=="MKV"
            await req("setVideoFormat",option=v0["format"])
            await req("setResize",value=False)
            await req("setResizeDimensions",number=320,destination=240,expect="control_disabled")
            await req("setResize",value=True)
            now=await req("videoState")
            x=min(640,int(now["sourceWidth"]))
            y=min(360,int(now["sourceHeight"]))
            await req("setResizeDimensions",number=x,destination=y)
            await until("videoState",lambda s:s["resize"] and s["width"]==x and s["height"]==y)
            passed("videoexport_resize_dimensions",width=x,height=y)
            for xx,yy in ((0,y),(x,0),(1.5,y),(now["sourceWidth"]+1,y),(x,now["sourceHeight"]+1)):
                await req("setResizeDimensions",number=xx,destination=yy,expect="invalid_value")
            assert (await req("videoState"))["width"]==x and (await req("videoState"))["height"]==y
            passed("videoexport_resize_invalid_guard")
            await req("resetResize")
            reset=await until("videoState",lambda s:s["width"]==min(s["screenWidth"],s["sourceWidth"]) and s["height"]==min(s["screenHeight"],s["sourceHeight"]))
            passed("videoexport_resize_native_default",width=reset["width"],height=reset["height"])
            expanded=await stable_height("otherState")
            await req("setOtherExpanded",value=False)
            collapsed=await until("otherState",lambda s:not s["expanded"] and s["backgroundHeight"]<expanded["backgroundHeight"]-10)
            await req("setTooltips",value=not o0["tooltips"],expect="control_disabled")
            await req("setOtherExpanded",value=True)
            await until("otherState",lambda s:s["expanded"] and s["backgroundHeight"]>collapsed["backgroundHeight"]+10)
            passed("videoexport_other_section_geometry",expandedHeight=expanded["backgroundHeight"],collapsedHeight=collapsed["backgroundHeight"])
            await req("setTooltips",value=not o0["tooltips"])
            assert (await req("otherState"))["tooltips"] is not o0["tooltips"]
            await req("setTooltips",expect="invalid_value")
            await req("setCloseWhenDone",value=True,expect="unknown_action")
            assert (await req("otherState"))["closeWhenDone"]==o0["closeWhenDone"]
            await req("setTooltips",value=o0["tooltips"])
            assert (await req("otherState"))["tooltips"]==o0["tooltips"]
            passed("videoexport_tooltips_toggle_and_guard")
            await req("setLimitDuration",value=False)
            await req("setDurationCount",number=120,expect="control_disabled")
            before=await stable_height("durationState")
            await req("setLimitDuration",value=True)
            enabled=await until("durationState",lambda s:s["enabled"] and s["count"]>0 and s["backgroundHeight"]>before["backgroundHeight"]+10)
            passed("videoexport_duration_enable_native_geometry",before=before["backgroundHeight"],after=enabled["backgroundHeight"],count=enabled["count"])
            await req("setDurationMode",option="Frames")
            await req("setDurationCount",number=120)
            frames=await until("durationState",lambda s:s["mode"]=="Frames" and s["count"]==120)
            assert frames["frames"]==120 and math.isclose(frames["seconds"],120/frames["fps"]),frames
            passed("videoexport_duration_frames",state=frames)
            await req("setDurationMode",option="Seconds")
            await req("setDurationCount",number=2.125)
            seconds=await until("durationState",lambda s:s["mode"]=="Seconds" and math.isclose(s["count"],2.125))
            assert math.isclose(seconds["frames"],2.125*seconds["fps"]),seconds
            passed("videoexport_duration_seconds",state=seconds)
            for invalid in (0,-1,.0001,1.2345,10001):
                await req("setDurationCount",number=invalid,expect="invalid_value")
            await req("setDurationMode",option="Timeline",expect="invalid_value")
            assert (await req("durationState"))["count"]==seconds["count"]
            await req("setDurationMode",option="Frames")
            await req("setDurationCount",number=120)
            await req("setDurationCount",number=1.5,expect="invalid_value")
            assert (await req("durationState"))["count"]==120
            passed("videoexport_duration_invalid_guards")
        finally:
            await req("setCaptureExpanded",value=True)
            await req("setSource",row=original_source["index"],option=original_source["type"])
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            await req("setVideoFormat",option=v0["format"])
            await req("setResize",value=True)
            await req("setResizeDimensions",number=v0["width"],destination=v0["height"])
            await req("setResize",value=v0["resize"])
            await req("setAutoGenerate",value=v0["autoGenerate"])
            await req("setVideoExpanded",value=v0["expanded"])
            await req("setOtherExpanded",value=True)
            await req("setTooltips",value=o0["tooltips"])
            await req("setOtherExpanded",value=o0["expanded"])
            await req("setLimitDuration",value=True)
            await req("setDurationMode",option=d0["mode"])
            if d0["count"]>0:
                await req("setDurationCount",number=d0["count"])
            await req("setLimitDuration",value=d0["enabled"])
            await req("setCaptureExpanded",value=c0["expanded"])
            await req("open" if initial["open"] else "close")
            await until("state",lambda s:s["open"]==initial["open"] and s["backgroundActive"]==initial["open"])
            sf,vf,df,of=await req("sourceState"),await req("videoState"),await req("durationState"),await req("otherState")
            assert sf["selected"]==s0["selected"]
            for k in ("expanded","autoGenerate","resize","width","height","format"):
                assert vf[k]==v0[k],(k,vf,v0)
            for k in ("expanded","tooltips","closeWhenDone"):
                assert of[k]==o0[k],(k,of,o0)
            assert df["enabled"]==d0["enabled"] and df["mode"]==d0["mode"],(df,d0)
            if d0["count"]>0:
                assert math.isclose(df["count"],d0["count"],abs_tol=1e-5),(df,d0)
            else:
                assert not d0["enabled"],d0
                print(json.dumps(dict(test="videoexport_duration_zero_sentinel",status="OBSERVED",initial=d0["count"],disposableRuntime=df["count"],restore="runner exact config snapshot")),flush=True)
            idle=await req("state")
            assert not any(idle[k] for k in ("recording","generating","armed")),idle
            passed("videoexport_section_visibility_and_supported_values_restored")
if __name__=="__main__":
    asyncio.run(main())
