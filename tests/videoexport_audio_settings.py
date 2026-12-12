"""Verify native audio section and container compatibility, without audio capture or mux."""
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
        async def stable():
            prev=await req("audioState")
            for _ in range(40):
                await asyncio.sleep(.1)
                s=await req("audioState")
                if s["backgroundHeight"]>20 and abs(s["backgroundHeight"]-prev["backgroundHeight"])<.1:
                    return s
                prev=s
            raise AssertionError(("audio geometry unstable",prev))
        initial=await req("state")
        a0=await req("audioState")
        v0=await req("videoState")
        assert not any(initial[k] for k in ("recording","generating","armed")),initial
        assert a0["sampleRatePresets"]==[8000,11025,16000,22050,32000,44100,88200],a0
        assert a0["providerCount"]>=a0["enabledProviderCount"]>=0,a0
        try:
            if not initial["open"]:
                await req("setAudioExpanded",value=True,expect="control_disabled")
            await req("open")
            await until("state",lambda s:s["open"] and s["backgroundActive"])
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            await req("setVideoFormat",option="MP4")
            await req("setVideoExpanded",value=False)
            await req("setAudioExpanded",value=True)
            await req("setIncludeAudio",value=True)
            expanded=await stable()
            assert expanded["visible"] and expanded["expanded"] and expanded["includeAudio"],expanded
            passed("videoexport_audio_provider_discovery",providerCount=expanded["providerCount"],
                   enabledProviderCount=expanded["enabledProviderCount"],configurationEnabled=expanded["configurationEnabled"])
            await req("setAudioExpanded",value=False)
            collapsed=await until("audioState",lambda s:not s["expanded"] and s["backgroundHeight"]<expanded["backgroundHeight"]-10)
            await req("setIncludeAudio",value=False,expect="control_disabled")
            await req("setAudioExpanded",value=True)
            await until("audioState",lambda s:s["expanded"] and s["backgroundHeight"]>collapsed["backgroundHeight"]+10)
            passed("videoexport_audio_section_geometry",expandedHeight=expanded["backgroundHeight"],collapsedHeight=collapsed["backgroundHeight"])
            await req("setIncludeAudio",value=False)
            disabled=await until("audioState",lambda s:not s["includeAudio"] and s["backgroundHeight"]<expanded["backgroundHeight"]-10)
            assert not disabled["configurationEnabled"],disabled
            await req("setIncludeAudio",value=True)
            await until("audioState",lambda s:s["includeAudio"] and s["backgroundHeight"]>disabled["backgroundHeight"]+10)
            passed("videoexport_audio_include_geometry",onHeight=expanded["backgroundHeight"],offHeight=disabled["backgroundHeight"])
            expected={"MP4":["AAC","AC3","Opus"],"WEBM":["Opus","Vorbis"],"GIF":[],
                      "MOV":["AAC","AC3"],"WEBP":[],"AVIF":[],"MKV":["AAC","AC3","FLAC","Opus","Vorbis"]}
            await req("setVideoExpanded",value=True)
            for fmt,codecs in expected.items():
                await req("setVideoFormat",option=fmt)
                s=await req("audioState")
                assert s["format"]==fmt and s["containerSupportsAudio"]==bool(codecs) and s["compatibleCodecs"]==codecs,s
                assert s["configurationEnabled"]==(bool(codecs) and s["enabledProviderCount"]>0),s
                passed("videoexport_audio_native_container_compatibility",format=fmt,codecs=codecs,providerCount=s["providerCount"])
            await req("setVideoFormat",option="GIF")
            await req("setIncludeAudio",value=False)
            s=await req("audioState")
            assert not s["includeAudio"] and not s["containerSupportsAudio"],s
            await req("setIncludeAudio",value=True)
            assert not (await req("audioState"))["configurationEnabled"]
            passed("videoexport_audio_unsupported_container_toggle")
            await req("setAudioExpanded",expect="invalid_value")
            await req("setIncludeAudio",expect="invalid_value")
            await req("setAutoGenerate",value=False)
            assert not (await req("audioState"))["visible"]
            await req("setAudioExpanded",value=False,expect="control_disabled")
            await req("setIncludeAudio",value=False,expect="control_disabled")
            await req("setAutoGenerate",value=True)
            passed("videoexport_audio_hidden_and_invalid_guards")
        finally:
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            await req("setVideoFormat",option=v0["format"])
            await req("setAudioExpanded",value=True)
            await req("setIncludeAudio",value=a0["includeAudio"])
            await req("setAudioExpanded",value=a0["expanded"])
            await req("setAutoGenerate",value=v0["autoGenerate"])
            await req("setVideoExpanded",value=v0["expanded"])
            await req("open" if initial["open"] else "close")
            await until("state",lambda s:s["open"]==initial["open"] and s["backgroundActive"]==initial["open"])
            af,vf=await req("audioState"),await req("videoState")
            for k in ("visible","expanded","includeAudio","format","providerCount","enabledProviderCount","sampleRate","selectedCodec","compatibleCodecs"):
                assert af[k]==a0[k],(k,af,a0)
            for k in ("width","height","resize","autoGenerate","expanded","format"):
                assert vf[k]==v0[k],(k,vf,v0)
            idle=await req("state")
            assert not any(idle[k] for k in ("recording","generating","armed")),idle
            passed("videoexport_audio_original_state_restored")
if __name__=="__main__":
    asyncio.run(main())
