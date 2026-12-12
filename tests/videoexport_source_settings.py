"""Qualify reviewed source-specific settings without allocating textures or recording."""
import asyncio
import json
import math
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def req(action,expect=None,adapter="videoExport",**p):
            await ws.send(json.dumps(dict(type="ui",adapter=adapter,action=action,**p)))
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
        initial=await req("state")
        cap=await req("captureState")
        original=await req("sourceState")
        v0=await req("videoState")
        initial_settings={}
        types={x["type"]:x for x in original["items"] if x["reviewed"]}
        builtin="VideoExport.ScreenshotPlugins.Builtin"
        screencap="VideoExport.ScreenshotPlugins.ScreencapPlugin"
        assert set(types)=={builtin,screencap},original
        assert not any(initial[k] for k in ("recording","generating","armed")),initial
        async def select(t):
            await req("setSource",row=types[t]["index"],option=t)
            s=await req("sourceSettingsState")
            assert s["source"]==t and s["selected"]==types[t]["index"],s
            return s
        def even(n):
            n=round(n)
            return n+n%2
        async def matching_dimensions(s):
            v=await req("videoState")
            assert (v["sourceWidth"],v["sourceHeight"])==(s["width"],s["height"]),v
        try:
            if not initial["open"]:
                await req("setBuiltinMultiplier",number=1,expect="control_disabled")
            await req("open")
            await until("state",lambda s:s["open"] and s["backgroundActive"])
            await req("setCaptureExpanded",value=True)
            # Disable dependent resize clamp while exploring source sizes.
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=False)
            for t in (builtin,screencap):
                initial_settings[t]=await select(t)
            b=await select(builtin)
            assert b["modes"]==["Normal","Immediate"] and b["formats"]==["BMP","PNG","JPG","EXR"],b
            assert 1<=b["multiplier"]<=8 and b.get("stereo") is None,b
            passed("videoexport_builtin_source_settings_discovery",state=b)
            for scale in (1,1.25,1.5,2):
                await req("setBuiltinMultiplier",number=scale)
                s=await until("sourceSettingsState",lambda s:s["multiplier"]==scale)
                assert (s["width"],s["height"])==(even(s["screenWidth"]*scale),even(s["screenHeight"]*scale)),s
                await matching_dimensions(s)
                passed("videoexport_builtin_native_dimensions",scale=scale,width=s["width"],height=s["height"])
            for mode in b["modes"]:
                await req("setBuiltinMode",option=mode)
                assert (await req("sourceSettingsState"))["mode"]==mode
                passed("videoexport_builtin_mode_selection",mode=mode)
            for fmt in b["formats"]:
                await req("setBuiltinFormat",option=fmt)
                s=await req("sourceSettingsState")
                assert s["format"]==fmt and s["extension"]==fmt.lower(),s
                assert s["bitDepth"]==(10 if fmt=="EXR" else 8) and not s["transparency"],s
                passed("videoexport_builtin_format_native_readback",format=fmt,bitDepth=s["bitDepth"],extension=s["extension"])
            b=await req("sourceSettingsState")
            for bad in (0,9,1.2345):
                await req("setBuiltinMultiplier",number=bad,expect="invalid_value")
            await req("setBuiltinFormat",option="png",expect="invalid_value")
            await req("setBuiltinMode",option="invalid",expect="invalid_value")
            await req("setScreencapMode",option="Normal",expect="control_disabled")
            await req("setScreencapStereo",value=True,expect="control_disabled")
            assert await req("sourceSettingsState")==b
            passed("videoexport_builtin_guards")
            sc=await select(screencap)
            assert sc["modes"]==["Normal","ThreeHundredSixty"] and sc["formats"]==[],sc
            assert sc.get("multiplier") is None and sc["bitDepth"]==8,sc
            abi=await req("probe",adapter="videoExportCompatibility")
            assert abi["pair"]=="r21.2-compatible",abi
            passed("videoexport_screencap_source_settings_discovery",state=sc)
            for mode,index in (("Normal",0),("ThreeHundredSixty",1)):
                await req("setScreencapMode",option=mode)
                for stereo in (False,True):
                    await req("setScreencapStereo",value=stereo)
                    s=await req("sourceSettingsState")
                    expected=next(x for x in abi["rows"] if x["mode"]==index and x["stereo"]==stereo)
                    assert s["mode"]==mode and s["stereo"]==stereo,s
                    assert (s["width"],s["height"])==(expected["width"],expected["height"]),(s,expected)
                    await matching_dimensions(s)
                    passed("videoexport_screencap_live_dimensions",mode=mode,stereo=stereo,width=s["width"],height=s["height"])
            sc=await req("sourceSettingsState")
            await req("setScreencapMode",option="360",expect="invalid_value")
            await req("setScreencapStereo",expect="invalid_value")
            await req("setBuiltinMultiplier",number=1,expect="control_disabled")
            await req("setBuiltinMode",option="Normal",expect="control_disabled")
            await req("setBuiltinFormat",option="BMP",expect="control_disabled")
            assert await req("sourceSettingsState")==sc
            await req("setCaptureExpanded",value=False)
            await req("setScreencapStereo",value=False,expect="control_disabled")
            await req("setCaptureExpanded",value=True)
            assert await req("sourceSettingsState")==sc
            passed("videoexport_screencap_guards")
        finally:
            await req("setCaptureExpanded",value=True)
            for t,s in initial_settings.items():
                await select(t)
                if t==builtin:
                    await req("setBuiltinMultiplier",number=s["multiplier"])
                    await req("setBuiltinMode",option=s["mode"])
                    await req("setBuiltinFormat",option=s["format"])
                else:
                    await req("setScreencapMode",option=s["mode"])
                    await req("setScreencapStereo",value=s["stereo"])
                after=await req("sourceSettingsState")
                for k in ("width","height","mode","format","extension","bitDepth","multiplier","stereo","transparency"):
                    assert after.get(k)==s.get(k),(k,s,after)
            target=next(x["type"] for x in original["items"] if x["index"]==original["selected"])
            await select(target)
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            await req("setResize",value=True)
            await req("setResizeDimensions",number=v0["width"],destination=v0["height"])
            await req("setResize",value=v0["resize"])
            await req("setAutoGenerate",value=v0["autoGenerate"])
            await req("setVideoExpanded",value=v0["expanded"])
            await req("setCaptureExpanded",value=cap["expanded"])
            await req("open" if initial["open"] else "close")
            await until("state",lambda s:s["open"]==initial["open"] and s["backgroundActive"]==initial["open"])
            assert (await req("sourceState"))["selected"]==original["selected"]
            vf=await req("videoState")
            for k in ("width","height","resize","autoGenerate","expanded","format"):
                assert vf[k]==v0[k],(k,vf,v0)
            assert (await req("captureState"))["expanded"]==cap["expanded"]
            idle=await req("state")
            assert not any(idle[k] for k in ("recording","generating","armed")),idle
            passed("videoexport_source_settings_restored")
if __name__=="__main__":
    asyncio.run(main())
