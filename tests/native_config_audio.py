"""Exercise six native Config audio rows; restore exact preference and runtime gain state."""
import asyncio,json,math
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(adapter,action,**p):return await raw(type="ui",adapter=adapter,action=action,**p)
        async def req(action,**p):return await ui("nativeConfig",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def verify(s):
            assert s["toggle"]==s["modelEnabled"] and abs(s["slider"]-s["modelVolume"])<.001,s
            assert s["sliderInteractable"]==s["modelEnabled"],s
            assert math.isclose(s["effectiveGain"],s["modelVolume"]*.01 if s["modelEnabled"] else 0,abs_tol=.001),s
        original=await ui("nativeWorkspace","menu")
        await ui("nativeWorkspace","setTab",option="none")
        await req("audio",expect="window_closed")
        await ui("nativeWorkspace","setTab",option="system")
        p0=await ui("nativeSystem","panels")
        row=next(p["row"] for p in p0["panels"] if p["name"]=="Config")
        await ui("nativeSystem","setPanel",row=p0["selected"],number=row)
        initial=[]
        try:
            initial=await req("audio")
            print(json.dumps(dict(test="native_config_audio_inventory",status="OBSERVED",rows=initial)),flush=True)
            assert [s["id"] for s in initial]==["master","bgm","gameSE","systemSE","env","voice"],initial
            for s0 in initial:
                args=dict(name=s0["id"],row=s0["row"])
                verify(s0)
                await req("setAudioEnabled",name=s0["id"],row=99,value=False,expect="selection_mismatch")
                if not s0["toggleEnabled"]:
                    await req("setAudioEnabled",**args,value=not s0["modelEnabled"],expect="control_disabled")
                    passed("native_config_audio_toggle_disabled_guard",channel=s0["id"])
                    continue
                s=await req("setAudioEnabled",**args,value=False)
                verify(s)
                assert not s["modelEnabled"] and not s["sliderEnabled"],s
                await req("setAudioVolume",**args,number=s["modelVolume"],expect="control_disabled")
                s=await req("setAudioEnabled",**args,value=True)
                verify(s)
                assert s["modelEnabled"],s
                passed("native_config_audio_toggle",channel=s0["id"])
                if not s["sliderEnabled"]:
                    await req("setAudioVolume",**args,number=s["modelVolume"],expect="control_disabled")
                    passed("native_config_audio_volume_disabled_guard",channel=s0["id"])
                    continue
                lo=max(0,math.ceil(s["min"]));hi=min(100,math.floor(s["max"]))
                assert hi>lo,s
                await req("setAudioVolume",**args,number=hi+1,expect="invalid_value")
                await req("setAudioVolume",**args,number=lo+.25,expect="invalid_value")
                target=lo+min(hi-lo,17)
                if target==s0["modelVolume"]:target=hi if target!=hi else lo
                s=await req("setAudioVolume",**args,number=target)
                verify(s)
                assert s["modelVolume"]==target,s
                s=await req("setAudioVolume",**args,number=s0["modelVolume"])
                verify(s)
                assert s["modelVolume"]==s0["modelVolume"],s
                passed("native_config_audio_volume",channel=s0["id"])
                await req("setAudioEnabled",**args,value=s0["modelEnabled"])
            assert await req("audio")==initial
            passed("native_config_audio_restoration")
        finally:
            for s0 in initial:
                s=next(x for x in await req("audio") if x["id"]==s0["id"])
                args=dict(name=s0["id"],row=s0["row"])
                if s["modelVolume"]!=s0["modelVolume"]:
                    if not s["modelEnabled"]:await req("setAudioEnabled",**args,value=True)
                    await req("setAudioVolume",**args,number=s0["modelVolume"])
                if s["modelEnabled"]!=s0["modelEnabled"]:await req("setAudioEnabled",**args,value=s0["modelEnabled"])
            p=await ui("nativeSystem","panels")
            await ui("nativeSystem","setPanel",row=p["selected"],number=p0["selected"])
            await ui("nativeWorkspace","setTab",option=original["tab"])
            assert await raw(type="tree")==[]
if __name__=="__main__":asyncio.run(main())
