"""Verify six non-MP4 extension GUI settings and installed native argument strings; no encoding."""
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
        async def until(action,predicate,**p):
            deadline=time.monotonic()+8
            while True:
                s=await req(action,**p)
                if predicate(s):
                    return s
                assert time.monotonic()<deadline,(action,s)
                await asyncio.sleep(.1)
        async def state(f):
            return await req("formatSettingsState",category=f)
        async def set_(f,n,v=None,expect=None):
            p={"category":f,"name":n}
            if isinstance(v,str):p["option"]=v
            elif v is not None:p["number"]=v
            return await req("setFormatSetting",expect=expect,**p)
        async def select(f):
            await req("setVideoFormat",option=f)
            return await state(f)
        initial=await req("state")
        v0=await req("videoState")
        original={}
        assert not any(initial[k] for k in ("recording","generating","armed")),initial
        async def check(f,n,v,fragment,field="codecArguments"):
            await set_(f,n,v)
            s=await state(f)
            assert s[n]==v and fragment in s[field],s
            passed("videoexport_format_native_argument",format=f,setting=n,value=v,argument=s[field])
        try:
            if not initial["open"]:
                await set_("WEBM","quality",20,expect="control_disabled")
            await req("open")
            await until("state",lambda s:s["open"] and s["backgroundActive"])
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            for f in ("WEBM","GIF","MOV","WEBP","AVIF","MKV"):
                s=await select(f)
                assert s["format"]==f and s["diagnosticOnly"],s
                original[f]=s
            passed("videoexport_six_formats_discovery",formats=list(original))
            f="WEBM"
            await select(f)
            await check(f,"codec","VP9","-c:v libvpx-vp9 ")
            await check(f,"quality",0,"-crf 0 ")
            await set_(f,"codec","VP8")
            s=await until("formatSettingsState",lambda s:s["quality"]==4,category=f)
            assert s["qualityMin"]==4 and "-crf 4 " in s["codecArguments"] and "-c:v libvpx " in s["codecArguments"],s
            passed("videoexport_webm_native_vp8_quality_clamp",state=s)
            for n in (4,63):
                await check(f,"quality",n,f"-crf {n} ")
            for b in ("3M","5M","10M","1G","750k"):
                await check(f,"bitrate",b,f"-b:v {b} ")
                assert (await state(f))["bitrateDisplay"]==b
            for d in ("Best","Good","Realtime"):
                await check(f,"deadline",d,"-deadline "+d.lower())
            before=await state(f)
            for bad in ("0M","10m","-1M","1M;bad",""):
                await set_(f,"bitrate",bad,expect="invalid_value")
            await set_(f,"quality",3,expect="invalid_value")
            await set_(f,"quality",64,expect="invalid_value")
            assert await state(f)==before
            await check(f,"codec","VP9","-b:v 0 ")
            await set_(f,"bitrate","3M",expect="control_disabled")
            await check(f,"quality",0,"-crf 0 ")
            passed("videoexport_webm_dependency_and_invalid_guards")
            f="GIF"
            s=await select(f)
            assert s["colorPresets"]==[8,16,32,64,128,256],s
            await check(f,"tool","FFmpeg","palettegen",field="paletteArguments")
            for n in s["colorPresets"]:
                await check(f,"colors",n,f"max_colors={n}",field="paletteArguments")
            for d,arg in (("None","none"),("Bayer","bayer"),("FloydSteinberg","floyd_steinberg")):
                await check(f,"dithering",d,"dither="+arg,field="paletteArguments")
            await set_(f,"colors",15,expect="invalid_value")
            await set_(f,"quality",25,expect="control_disabled")
            await check(f,"tool","Gifski","--motion-quality",field="paletteArguments")
            for name,arg in (("quality","--quality"),("motionQuality","--motion-quality"),("lossyQuality","--lossy-quality")):
                for n in (1,100):
                    await check(f,name,n,f"{arg} {n}",field="paletteArguments")
                await set_(f,name,0,expect="invalid_value")
            await set_(f,"colors",16,expect="control_disabled")
            await set_(f,"dithering","Bayer",expect="control_disabled")
            passed("videoexport_gif_dependency_and_invalid_guards")
            f="MOV"
            s=await select(f)
            assert s["codec"]=="ProRes" and len(s["profiles"])==6,s
            for index,profile in enumerate(s["profiles"]):
                await check(f,"profile",profile,f"-profile:v {index} ")
                s2=await state(f)
                assert ("format=yuv422p10le" if index<4 else "format=yuv444p10le") in s2["filterArguments"],s2
            await set_(f,"profile","bad",expect="invalid_value")
            passed("videoexport_mov_profile_filter_readback")
            f="WEBP"
            s=await select(f)
            assert s["codec"]=="LibWebP",s
            for q in (0,75,100):
                await check(f,"quality",q,f"-qscale {q} ")
            await set_(f,"quality",101,expect="invalid_value")
            f="AVIF"
            s=await select(f)
            for codec,arg in (("Libaomav1","libaom-av1"),("Libsvtav1","libsvtav1")):
                await check(f,"codec",codec,"-c:v "+arg+" ")
                for q in (0,28,63):
                    await check(f,"quality",q,f"-crf {q} ")
            await set_(f,"quality",64,expect="invalid_value")
            f="MKV"
            s=await select(f)
            assert s["codec"]=="FFV1" and s["slicePresets"]==[4,6,9,12,16,24,30],s
            for n in (1,150,300):
                await check(f,"gopSize",n,f"-g {n} ")
            for n in s["slicePresets"]:
                await check(f,"slices",n,f"-slices {n} ")
            await set_(f,"slices",5,expect="invalid_value")
            await set_(f,"gopSize",0,expect="invalid_value")
            # Shared rotation is observed in each actual extension builder; restore once.
            for f in original:
                await select(f)
                await check(f,"rotation","CW90","transpose=1",field="filterArguments")
                await check(f,"rotation",original[f]["rotation"],"vflip",field="filterArguments")
            await select("MKV")
            before=await state("MKV")
            await set_("WEBM","quality",25,expect="control_disabled")
            await set_("MKV","nonexistent",1,expect="unknown_action")
            await req("setAutoGenerate",value=False)
            await set_("MKV","gopSize",25,expect="control_disabled")
            await req("setAutoGenerate",value=True)
            await req("setVideoExpanded",value=False)
            await set_("MKV","gopSize",25,expect="control_disabled")
            await req("setVideoExpanded",value=True)
            assert await state("MKV")==before
            passed("videoexport_format_wrong_context_guards")
        finally:
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            for f,s in original.items():
                await select(f)
                if f=="WEBM":
                    await set_(f,"codec","VP8")
                    await until("formatSettingsState",lambda s:s["quality"]>=4,category=f)
                    await set_(f,"bitrate",s["bitrate"])
                    await set_(f,"codec",s["codec"])
                    await set_(f,"quality",s["quality"])
                    await set_(f,"deadline",s["deadline"])
                elif f=="GIF":
                    await set_(f,"tool","FFmpeg")
                    for n in ("colors","dithering"):await set_(f,n,s[n])
                    await set_(f,"tool","Gifski")
                    for n in ("quality","motionQuality","lossyQuality"):await set_(f,n,s[n])
                    await set_(f,"tool",s["tool"])
                else:
                    for n in {"MOV":("profile",),"WEBP":("quality",),"AVIF":("codec","quality"),"MKV":("gopSize","slices")}[f]:
                        await set_(f,n,s[n])
                await set_(f,"rotation",s["rotation"])
                after=await state(f)
                assert after==s,(f,after,s)
                passed("videoexport_format_original_restored",format=f)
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
            passed("videoexport_format_window_restored")
if __name__=="__main__":
    asyncio.run(main())
