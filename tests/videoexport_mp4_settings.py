"""Exercise reviewed MP4 GUI settings and native string-only argument compilation."""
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
        async def until(action,predicate):
            deadline=time.monotonic()+8
            while True:
                s=await req(action)
                if predicate(s):
                    return s
                assert time.monotonic()<deadline,(action,s)
                await asyncio.sleep(.1)
        initial=await req("state")
        v0=await req("videoState")
        original=None
        assert not any(initial[k] for k in ("recording","generating","armed")),initial
        try:
            if not initial["open"]:
                await req("setMp4Quality",number=18,expect="control_disabled")
            await req("open")
            await until("state",lambda s:s["open"] and s["backgroundActive"])
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            await req("setVideoFormat",option="MP4")
            original=await req("mp4State")
            assert original["diagnosticOnly"] and original["codecs"]==["H264","H265","AV1"],original
            assert original["presets"]==["Slower","Medium","Faster"] and original["vendors"]==["NVIDIA","AMD","INTEL"],original
            assert original["rotations"]==["None","CW90","CW180","CW270"],original
            passed("videoexport_mp4_discovery",state=original)
            await req("setMp4VendorFolded",value=True)
            await req("setMp4Hardware",value=False)
            await req("setMp4Rotation",option="None")
            await req("setMp4Quality",number=23)
            for codec,native in (("H264","libx264"),("H265","libx265"),("AV1","libsvtav1")):
                await req("setMp4Codec",option=codec)
                for preset in original["presets"]:
                    await req("setMp4Preset",option=preset)
                    s=await req("mp4State")
                    assert s["codec"]==codec and s["preset"]==preset and not s["hardware"],s
                    args=s["codecArguments"]
                    expected={"Slower":"3","Medium":"6","Faster":"9"}[preset] if codec=="AV1" else preset.lower()
                    assert "-c:v "+native in args and "-preset "+expected in args and "-crf 23" in args,args
                    passed("videoexport_mp4_software_native_arguments",codec=codec,preset=preset,arguments=args)
            for quality in (0,18,51):
                await req("setMp4Quality",number=quality)
                s=await req("mp4State")
                assert s["quality"]==quality and "-crf "+str(quality)+" " in s["codecArguments"],s
                passed("videoexport_mp4_quality_native_arguments",quality=quality,arguments=s["codecArguments"])
            await req("setMp4Codec",option="H264")
            await req("setMp4Preset",option="Medium")
            await req("setMp4Quality",number=18)
            await req("setMp4Vendor",option="AMD",expect="control_disabled")
            await req("setMp4VendorFolded",value=False)
            await req("setMp4Hardware",value=True,expect="control_disabled")
            await req("setMp4Vendor",option="AMD",expect="control_disabled")
            await req("setMp4VendorFolded",value=True)
            await req("setMp4Hardware",value=True)
            await req("setMp4VendorFolded",value=False)
            for vendor,native,quality in (("NVIDIA","h264_nvenc","-qp 18"),("AMD","h264_amf","-qp_i 18"),("INTEL","h264_qsv","-global_quality 18")):
                await req("setMp4Vendor",option=vendor)
                s=await req("mp4State")
                assert s["vendor"]==vendor and s["hardware"] and not s["folded"],s
                assert "-c:v "+native in s["codecArguments"] and quality in s["codecArguments"],s
                passed("videoexport_mp4_hardware_argument_selection",vendor=vendor,arguments=s["codecArguments"],encoderInvoked=False)
            await req("setMp4VendorFolded",value=True)
            await req("setMp4Hardware",value=False)
            assert (await req("mp4State"))["folded"] and not (await req("mp4State"))["hardware"]
            passed("videoexport_mp4_vendor_dependency_guards")
            for rotation,fragment in (("None",None),("CW90","transpose=1"),("CW180","rotate=PI"),("CW270","transpose=2")):
                await req("setMp4Rotation",option=rotation)
                s=await req("mp4State")
                assert s["rotation"]==rotation,s
                f=s["filterArguments"]
                assert (fragment in f) if fragment else ("transpose=" not in f and "rotate=" not in f),s
                passed("videoexport_mp4_native_rotation_filter",rotation=rotation,filter=f)
            before=await req("mp4State")
            for action,p in (("setMp4Codec",{"option":"h264"}),("setMp4Preset",{"option":"fast"}),("setMp4Quality",{"number":52}),("setMp4Quality",{"number":-1}),("setMp4Quality",{"number":1.5}),("setMp4Rotation",{"option":"90"}),("setMp4Hardware",{})):
                await req(action,expect="invalid_value",**p)
            assert await req("mp4State")==before
            await req("setAutoGenerate",value=False)
            await req("setMp4Codec",option="H265",expect="control_disabled")
            await req("setAutoGenerate",value=True)
            await req("setVideoExpanded",value=False)
            await req("setMp4Quality",number=20,expect="control_disabled")
            await req("setVideoExpanded",value=True)
            await req("setVideoFormat",option="GIF")
            await req("setMp4Quality",number=20,expect="control_disabled")
            await req("setVideoFormat",option="MP4")
            assert await req("mp4State")==before
            passed("videoexport_mp4_invalid_hidden_and_wrong_format_guards")
        finally:
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            await req("setVideoFormat",option="MP4")
            if original is not None:
                await req("setMp4VendorFolded",value=True)
                await req("setMp4Hardware",value=True)
                await req("setMp4VendorFolded",value=False)
                await req("setMp4Vendor",option=original["vendor"])
                await req("setMp4VendorFolded",value=True)
                await req("setMp4Hardware",value=original["hardware"])
                await req("setMp4VendorFolded",value=original["folded"])
                await req("setMp4Codec",option=original["codec"])
                await req("setMp4Preset",option=original["preset"])
                await req("setMp4Quality",number=original["quality"])
                await req("setMp4Rotation",option=original["rotation"])
                after=await req("mp4State")
                for k in ("codec","preset","vendor","quality","hardware","folded","rotation","codecArguments","filterArguments"):
                    assert after[k]==original[k],(k,after,original)
                passed("videoexport_mp4_original_settings_restored")
            await req("setVideoFormat",option=v0["format"])
            await req("setAutoGenerate",value=v0["autoGenerate"])
            await req("setVideoExpanded",value=v0["expanded"])
            await req("open" if initial["open"] else "close")
            await until("state",lambda s:s["open"]==initial["open"] and s["backgroundActive"]==initial["open"])
            vf=await req("videoState")
            for k in ("width","height","resize","autoGenerate","expanded","format"):
                assert vf[k]==v0[k],(k,vf,v0)
            idle=await req("state")
            assert not any(idle[k] for k in ("recording","generating","armed")),idle
            passed("videoexport_mp4_window_and_format_restored")
if __name__=="__main__":
    asyncio.run(main())
