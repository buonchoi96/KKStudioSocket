"""Native Config background palette and map-dependent mob color guards."""
import asyncio,json,math
import websockets

def same(a,b):return len(a)==len(b) and all(math.isclose(x,y,abs_tol=.001,rel_tol=1e-5) for x,y in zip(a,b))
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
        assert await raw(type="tree")==[]
        root=await ui("nativeWorkspace","menu")
        await ui("nativeWorkspace","setTab",option="system")
        p0=await ui("nativeSystem","panels")
        row=next(p["row"] for p in p0["panels"] if p["name"]=="Config")
        await ui("nativeSystem","setPanel",row=p0["selected"],number=row)
        initial={}
        try:
            for name in ("background","mob"):
                s0=await req("colorState",name=name)
                initial[name]=s0
                print(json.dumps(dict(test="native_config_color_initial",status="OBSERVED",control=name,state=s0)),flush=True)
                assert s0["alphaEditable"]==(name=="mob"),s0
                if not s0["enabled"]:
                    await req("openColor",name=name,expect="control_disabled")
                    passed("native_config_color_disabled_guard",control=name)
                    continue
                p=await req("openColor",name=name)
                assert p["visible"] and p["canvasOpen"] and p["canvasInteractable"] and p["owned"] and p["id"]==name,p
                await req("openColor",name=name,expect="control_disabled")
                await req("setColor",name=name,itemKey="stale",vector=[.21,.43,.65],expect="selection_mismatch")
                await req("setColor",name="mob" if name=="background" else "background",itemKey=p["token"],vector=[.21,.43,.65],expect="selection_mismatch")
                await req("setColor",name=name,itemKey=p["token"],vector=[.21,.43,.65,1] if name=="background" else [.21,.43,.65],expect="invalid_value")
                if s0["rendererCount"]==0:
                    await req("setColor",name=name,itemKey=p["token"],vector=[.21,.43,.65,.8] if name=="mob" else [.21,.43,.65],expect="unsupported_layout")
                    passed("native_config_color_no_renderer_guard",control=name)
                else:
                    v=[.21,.43,.65,.8] if name=="mob" else [.21,.43,.65]
                    expected=v if name=="mob" else v+[s0["model"][3]]
                    s=await req("setColor",name=name,itemKey=p["token"],vector=v)
                    assert same(s["model"],expected) and same(s["swatch"],expected) and s["renderVerified"],s
                    s=await req("setColor",name=name,itemKey=p["token"],vector=s0["model"] if name=="mob" else s0["model"][:3])
                    assert same(s["model"],s0["model"]) and same(s["swatch"],s0["swatch"]) and s["renderVerified"],s
                    passed("native_config_color_change",control=name,rendererCount=s["rendererCount"])
                q=await req("closeColor",itemKey=p["token"])
                assert not q["visible"] and not q["canvasOpen"] and not q["owned"],q
                await req("closeColor",itemKey=p["token"],expect="selection_mismatch")
                passed("native_config_color_palette",control=name)
            for name,s0 in initial.items():
                s=await req("colorState",name=name)
                assert same(s["model"],s0["model"]) and same(s["swatch"],s0["swatch"]),s
            passed("native_config_color_restoration")
        finally:
            p=await req("paletteState")
            if p["owned"]:
                name=p["id"]
                s0=initial.get(name)
                if s0 and s0["rendererCount"]>0:
                    await req("setColor",name=name,itemKey=p["token"],vector=s0["model"] if name=="mob" else s0["model"][:3])
                await req("closeColor",itemKey=p["token"])
            p=await ui("nativeSystem","panels")
            await ui("nativeSystem","setPanel",row=p["selected"],number=p0["selected"])
            await ui("nativeWorkspace","setTab",option=root["tab"])
            assert await raw(type="tree")==[]
if __name__=="__main__":asyncio.run(main())
