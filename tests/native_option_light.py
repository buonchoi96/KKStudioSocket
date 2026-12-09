"""Verify native System Option and global character light, without user scenes."""
import asyncio,json,math
import websockets

def near(a,b):return math.isclose(a,b,abs_tol=.001,rel_tol=1e-5)
def rgb(a,b):return all(near(x,y) for x,y in zip(a[:3],b[:3]))
def target(s,f):
    v=s["min"]+(s["max"]-s["min"])*f
    return round(v) if s["wholeNumbers"] else round(v,3)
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
        async def opt(action,**p):return await ui("nativeOption",action,**p)
        async def light(action,**p):return await ui("nativeCameraLight",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        root=await ui("nativeWorkspace","menu")
        await ui("nativeWorkspace","setTab",option="none")
        await opt("scalars",expect="window_closed")
        await light("state",expect="window_closed")
        await ui("nativeWorkspace","setTab",option="system")
        p0=await ui("nativeSystem","panels")
        async def panel(name):
            p=await ui("nativeSystem","panels")
            row=next(x["row"] for x in p["panels"] if x["name"]==name)
            return await ui("nativeSystem","setPanel",row=p["selected"],number=row)
        options=[]; choices=[]; initial=None
        try:
            await panel("Option")
            options=await opt("scalars");choices=await opt("choices")
            print(json.dumps(dict(test="native_option_initial",status="OBSERVED",scalars=options,choices=choices)),flush=True)
            assert {s["id"] for s in options}=={"cameraX","cameraY","cameraSpeed","size","speed"}
            for s0 in options:
                name=s0["id"]
                def verify(s,v):
                    assert near(s["value"],v) and near(s["model"],v),s
                    if name.startswith("camera"):assert near(s["runtime"],v),s
                verify(s0,s0["model"])
                await opt("setSlider",name=name,number=s0["max"]+1,expect="invalid_value")
                for action,f,enabled in (("setSlider",.31,"sliderEnabled"),("setInput",.67,"inputEnabled")):
                    v=target(s0,f)
                    if not s0[enabled]:
                        await opt(action,name=name,number=v,expect="control_disabled")
                        passed("native_option_scalar_disabled_guard",control=name,action=action)
                    else:
                        s=await opt(action,name=name,number=v)
                        verify(s,v)
                        passed("native_option_scalar",control=name,action=action,runtimeIndependent=name.startswith("camera"))
                current=next(s for s in await opt("scalars") if s["id"]==name)
                if not near(current["model"],s0["model"]):
                    await opt("setSlider" if current["sliderEnabled"] else "setInput",name=name,number=s0["model"])
            for g0 in choices:
                name=g0["id"]
                assert [x["row"] for x in g0["options"] if x["value"]]==[g0["row"]],g0
                await opt("setChoice",name=name,row=999,number=0,expect="selection_mismatch")
                g=g0
                for item in g0["options"]:
                    row=item["row"]
                    if not item["enabled"]:
                        await opt("setChoice",name=name,row=g["row"],number=row,expect="control_disabled")
                        passed("native_option_choice_disabled_guard",control=name,row=row)
                        continue
                    g=await opt("setChoice",name=name,row=g["row"],number=row)
                    assert g["row"]==row and [x["row"] for x in g["options"] if x["value"]]==[row],g
                    if name=="selectedState":assert g["mask"]==g["expectedMask"],g
                    passed("native_option_choice",control=name,row=row)
                if g["row"]!=g0["row"]:await opt("setChoice",name=name,row=g["row"],number=g0["row"])
            for s0,s in zip(options,await opt("scalars")):
                assert near(s0["model"],s["model"]),s
            assert await opt("choices")==choices
            # The size callbacks call native GuideObjectManager.SetScale; check actual guide transforms on a stock item.
            size0=next(x for x in options if x["id"]=="size")
            oid=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"]
            try:
                await ui("nativeWorkspace","setTab",option="system")
                await panel("Option")
                g0=await opt("guideScale",objectId=oid)
                assert g0["matches"] and len(g0["scales"])==5,g0
                await opt("guideScale",objectId=-999,expect="invalid_value")
                for action,f in (("setSlider",.31),("setInput",.67)):
                    v=target(size0,f)
                    await opt(action,name="size",number=v)
                    g=await opt("guideScale",objectId=oid)
                    assert g["matches"] and near(g["model"],v) and g["scales"]!=g0["scales"],g
                    passed("native_option_guide_scale",action=action,guide=g)
                await opt("setSlider",name="size",number=size0["model"])
                g=await opt("guideScale",objectId=oid)
                assert g["matches"] and all(near(x,y) for a,b in zip(g0["scales"],g["scales"]) for x,y in zip(a,b)),(g0,g)
            finally:
                await opt("setSlider",name="size",number=size0["model"])
                await raw(type="delete",id=oid)
                assert await raw(type="tree")==[]
                await ui("nativeWorkspace","setTab",option="system")
                await panel("Option")
            passed("native_option_restoration")

            await panel("Light")
            initial=await light("state")
            print(json.dumps(dict(test="native_camera_light_initial",status="OBSERVED",state=initial)),flush=True)
            def scalar(state,name):return next(x for x in state["controls"] if x["id"]==name)
            for s0 in initial["controls"]:
                name=s0["id"]
                def verify(s,v):
                    x=scalar(s,name)
                    assert near(x["value"],v) and near(x["model"],v),s
                    assert s["rotationMatches"],s
                    if name=="intensity":assert near(s["renderIntensity"],v),s
                verify(initial,s0["model"])
                await light("setSlider",name=name,number=s0["max"]+1,expect="invalid_value")
                for action,f,enabled in (("setSlider",.31,"sliderEnabled"),("setInput",.67,"inputEnabled"),("reset",0,"resetEnabled")):
                    v=target(s0,f) if action!="reset" else (1 if name=="intensity" else 0)
                    args=dict(name=name)
                    if action!="reset":args["number"]=v
                    if not s0[enabled]:
                        await light(action,**args,expect="control_disabled")
                        passed("native_camera_light_scalar_disabled_guard",control=name,action=action)
                    else:
                        s=await light(action,**args)
                        verify(s,v)
                        passed("native_camera_light_scalar",control=name,action=action)
                x=scalar(await light("state"),name)
                if not near(x["model"],s0["model"]):
                    await light("setSlider" if x["sliderEnabled"] else "setInput",name=name,number=s0["model"])
            if initial["shadowEnabled"]:
                for v in (not initial["shadow"],initial["shadow"]):
                    s=await light("setShadow",value=v)
                    assert s["shadow"]==s["shadowToggle"]==v and s["renderShadow"]==("Soft" if v else "None"),s
                passed("native_camera_light_shadow")
            else:
                await light("setShadow",value=not initial["shadow"],expect="control_disabled")
                passed("native_camera_light_shadow_disabled_guard")
            if initial["colorEnabled"]:
                p=await light("openColor")
                assert p["visible"] and p["canvasOpen"] and p["canvasInteractable"] and p["owned"],p
                await light("setColor",itemKey="stale",vector=[.1,.2,.3],expect="selection_mismatch")
                await light("setColor",itemKey=p["token"],vector=[.1,.2,.3,1],expect="invalid_value")
                await light("setSlider",name="intensity",number=1,expect="control_disabled")
                for v in ([.27,.51,.73],initial["color"][:3]):
                    s=await light("setColor",itemKey=p["token"],vector=v)
                    assert rgb(s["color"],v) and rgb(s["renderColor"],v) and rgb(s["swatch"],v),s
                q=await light("closeColor",itemKey=p["token"])
                assert not q["visible"] and not q["canvasOpen"] and not q["owned"],q
                await light("closeColor",itemKey=p["token"],expect="selection_mismatch")
                passed("native_camera_light_color")
            else:
                await light("openColor",expect="control_disabled")
                passed("native_camera_light_color_disabled_guard")
            s=await light("state")
            assert all(near(a["model"],b["model"]) for a,b in zip(s["controls"],initial["controls"])),s
            assert s["shadow"]==initial["shadow"] and rgb(s["color"],initial["color"]) and s["rotationMatches"],s
            passed("native_camera_light_restoration")
        finally:
            if initial is not None:
                p=await light("paletteState")
                if p["owned"]:
                    await light("setColor",itemKey=p["token"],vector=initial["color"][:3])
                    await light("closeColor",itemKey=p["token"])
                s=await light("state")
                for a,b in zip(s["controls"],initial["controls"]):
                    if not near(a["model"],b["model"]):
                        await light("setSlider" if a["sliderEnabled"] else "setInput",name=a["id"],number=b["model"])
                if s["shadow"]!=initial["shadow"]:await light("setShadow",value=initial["shadow"])
            if options:
                await panel("Option")
                for a,b in zip(await opt("scalars"),options):
                    if not near(a["model"],b["model"]):
                        await opt("setSlider" if a["sliderEnabled"] else "setInput",name=a["id"],number=b["model"])
                for a,b in zip(await opt("choices"),choices):
                    if a["row"]!=b["row"]:await opt("setChoice",name=a["id"],row=a["row"],number=b["row"])
            p=await ui("nativeSystem","panels")
            await ui("nativeSystem","setPanel",row=p["selected"],number=p0["selected"])
            await ui("nativeWorkspace","setTab",option=root["tab"])
            assert await raw(type="tree")==[]
if __name__=="__main__":asyncio.run(main())
