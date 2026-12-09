"""Verify actual native category visibility, slider/input/reset callbacks and toggle."""
import asyncio,json,math
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def req(action,adapter="studioSceneSettings",expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter=adapter,action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),15))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def near(a,b):return math.isclose(a,b,rel_tol=1e-5,abs_tol=.0001)
        def check(r,v):
            if isinstance(v,bool):
                assert r["value"] is v and r["ui"] is v and r["cameraLayer"]==(26 if v else r["defaultLayer"]),r
            else:
                assert near(r["value"],v) and near(r["actual"],v) and near(r["ui"],min(v,r["maximum"])) and near(float(r["input"]),v),r
        initial={x["name"]:x for x in await req("state")}
        menu=await req("menu",adapter="nativeWorkspace")
        category=await req("categoryState")
        try:
            s=await req("openCategory")
            assert s["expanded"] and s["active"] and s["headerActive"] and s["effectsVisible"] and s["selected"]==s["effectsIndex"],s
            assert all(x["active"] and x["interactable"] for x in s["controls"]),s
            assert s["layoutHeight"]==100,s
            assert (await req("menu",adapter="nativeWorkspace"))["tab"]=="system"
            expanded_sprite=s["headerSprite"]
            passed("native_scene_settings_category_open",state=s)
            s=await req("setCategoryExpanded",value=False)
            assert not s["expanded"] and not s["active"] and s["headerActive"] and s["headerSprite"]!=expanded_sprite,s
            assert all(not x["active"] for x in s["controls"]),s
            await req("setSlider",name="NearClipPlane",number=.5,expect="window_closed")
            s=await req("setCategoryExpanded",value=True)
            assert s["active"] and s["headerSprite"]==expanded_sprite,s
            passed("native_scene_settings_category_expand_collapse")
            for name,f in [("FarClipPlane",.3),("NearClipPlane",.2),("ShadowDistance",.3)]:
                x=initial[name];v=x["minimum"]+(x["maximum"]-x["minimum"])*f
                check(await req("setSlider",name=name,number=v),v)
                check(await req("read",name=name),v)
                passed("native_scene_settings_slider",name=name,value=v)
                v=x["maximum"]*1.25
                check(await req("setInput",name=name,number=v),v)
                check(await req("read",name=name),v)
                await req("setSlider",name=name,number=v,expect="invalid_value")
                await req("setInput",name=name,number=x["maximum"]*2.1,expect="invalid_value")
                passed("native_scene_settings_input_over_slider",name=name,value=v)
                check(await req("setSlider",name=name,number=x["maximum"]),x["maximum"])
                passed("native_scene_settings_slider_after_overflow",name=name)
                check(await req("clickReset",name=name),x["initial"])
                passed("native_scene_settings_reset_button",name=name)
            for v in (not initial["MapMasking"]["value"],initial["MapMasking"]["value"]):
                check(await req("setToggle",name="MapMasking",value=v),v)
            passed("native_scene_settings_toggle")
            await req("setInput",name="FarClipPlane",number=0,expect="invalid_value")
            await req("setToggle",name="NearClipPlane",value=True,expect="invalid_value")
            await req("setCategoryExpanded",expect="invalid_value")
            s=await req("closeCategory")
            assert s["selected"]!=s["effectsIndex"] and not s["effectsVisible"],s
            await req("setToggle",name="MapMasking",value=True,expect="window_closed")
            passed("native_scene_settings_category_close")
        finally:
            for r in await req("resetAll"):check(r,initial[r["name"]]["initial"])
            await req("openCategory")
            await req("setCategoryExpanded",value=category["expanded"])
            await req("closeCategory")
            await req("setTab",adapter="nativeWorkspace",option=menu["tab"])
            passed("native_scene_settings_category_cleanup")
if __name__=="__main__":asyncio.run(main())
