"""Verify actual native System panel, UI callbacks, scene model and render components."""
import asyncio,json,math
import websockets

def near(a,b):return math.isclose(a,b,rel_tol=1e-5,abs_tol=.001)
def scalar(s,k):return next(x for x in s["scalars"] if x["id"]==k)
def assert_value(s,k,v):
    x=scalar(s,k)
    assert all(near(x[f],v) for f in ("value","model","render")),x
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        async def ui(adapter,action,**p):return await raw(type="ui",adapter=adapter,action=action,**p)
        async def req(action,**p):return await ui("nativeSystem",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        original=await ui("nativeWorkspace","menu")
        assert await raw(type="tree")==[]
        await ui("nativeWorkspace","setTab",option="none")
        await req("panels",expect="window_closed")
        await ui("nativeWorkspace","setTab",option="system")
        original_panel=await req("panels")
        initial={}
        try:
            p=original_panel;effect_panel=p["effectsPanel"]
            assert 0<=effect_panel<len(p["panels"]),p
            await req("setPanel",row=99,number=effect_panel,expect="selection_mismatch")
            await req("setPanel",row=p["selected"],number=len(p["panels"]),expect="invalid_value")
            p=await req("setPanel",row=p["selected"],number=effect_panel)
            assert p["selected"]==effect_panel and p["panels"][effect_panel]["visible"] and p["panels"][effect_panel]["interactable"],p
            passed("native_system_panel_discovery_and_selection",panels=p)
            effects=await req("effects")
            assert {e["id"] for e in effects}=={"bloom","dof","fog","vignette","ace","aoe","sun","etc","selfShadow"},effects
            defaults={"bloom":{"intensity":.4,"threshold":.6,"blur":.8},"dof":{"aperture":.6},"fog":{"height":1,"startDistance":0},"ace":{"blend":0},"aoe":{"radius":.1}}
            for e in effects:
                name=e["id"];initial[name]=e
                assert e["panel"]==effect_panel,e
                for x in e["scalars"]:assert_value(e,x["id"],x["model"])
                if e.get("toggle"):
                    t=e["toggle"]
                    assert t["value"]==t["model"]==t["render"],e
                s=await req("setExpanded",name=name,value=False)
                assert not s["expanded"]
                if e["scalars"]:
                    x=e["scalars"][0]
                    await req("setSlider",name=name,option=x["id"],number=x["value"],expect="control_disabled")
                s=await req("setExpanded",name=name,value=True)
                assert s["expanded"] and s["visible"],s
                passed("native_system_effect_expand",effect=name,controls=e["scalars"])
                if e.get("toggle"):
                    v=not e["toggle"]["value"]
                    before=await req("diagnosticToggles") if name in ("aoe","selfShadow") else None
                    s=await req("setToggle",name=name,value=v)
                    assert s["toggle"]["value"]==s["toggle"]["model"]==s["toggle"]["render"]==v,s
                    if before is not None:
                        after=await req("diagnosticToggles")
                        if name=="aoe":
                            assert after["aoe"]["ui"]==after["aoe"]["model"]==after["aoe"]["render"]==v,after
                            assert after["aoe"]["vignetteModel"]==before["aoe"]["vignetteModel"] and after["selfShadow"]==before["selfShadow"],after
                            assert s["scalars"]==e["scalars"],s
                        else:
                            assert after["selfShadow"]["ui"]==after["selfShadow"]["model"]==v,after
                            assert after["selfShadow"]["quality"]==before["selfShadow"]["quality"]//2*2+(0 if v else 1),after
                            assert after["aoe"]==before["aoe"],after
                        print(json.dumps(dict(test="native_system_corrected_toggle_readback",status="OBSERVED",effect=name,before=before,after=after)),flush=True)
                    s=await req("setToggle",name=name,value=True)
                    passed("native_system_effect_toggle",effect=name)
                for x in e["scalars"]:
                    k=x["id"];lo=x["min"];hi=x["max"]
                    assert hi>lo and not x["wholeNumbers"],x
                    await req("setSlider",name=name,option=k,number=hi+1,expect="invalid_value")
                    v=round(lo+(hi-lo)*.31,4)
                    w=round(lo+(hi-lo)*.67,4)
                    s=await req("setSlider",name=name,option=k,number=v)
                    assert_value(s,k,v)
                    passed("native_system_effect_slider",effect=name,control=k)
                    s=await req("setInput",name=name,option=k,number=w)
                    assert_value(s,k,w)
                    passed("native_system_effect_input",effect=name,control=k)
                    s=await req("reset",name=name,option=k)
                    expected=defaults.get(name,{}).get(k,x.get("defaultValue",scalar(s,k)["model"]))
                    assert_value(s,k,expected)
                    passed("native_system_effect_reset",effect=name,control=k)
                for x in e["scalars"]:await req("setSlider",name=name,option=x["id"],number=x["model"])
                if e.get("toggle"):await req("setToggle",name=name,value=e["toggle"]["model"])
                await req("setExpanded",name=name,value=e["expanded"])
                restored=await req("effectState",name=name)
                for x in e["scalars"]:assert_value(restored,x["id"],x["model"])
                if e.get("toggle"):assert restored["toggle"]["model"]==restored["toggle"]["render"]==e["toggle"]["model"]
                assert restored["expanded"]==e["expanded"]
            passed("native_system_effect_restoration",effects=len(effects))
        finally:
            p=await req("panels")
            if initial:
                if p["selected"]!=p["effectsPanel"]:p=await req("setPanel",row=p["selected"],number=p["effectsPanel"])
                for name,e in initial.items():
                    await req("setExpanded",name=name,value=True)
                    for x in e["scalars"]:await req("setSlider",name=name,option=x["id"],number=x["model"])
                    if e.get("toggle"):await req("setToggle",name=name,value=e["toggle"]["model"])
                    await req("setExpanded",name=name,value=e["expanded"])
            p=await req("panels")
            await req("setPanel",row=p["selected"],number=original_panel["selected"])
            await ui("nativeWorkspace","setTab",option=original["tab"])
            assert await raw(type="tree")==[]
if __name__=="__main__":asyncio.run(main())
