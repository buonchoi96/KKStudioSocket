"""Verify native panel transitions, shared palette ownership, dropdowns and sun caster."""
import asyncio,json,math
import websockets

def rgb_equal(a,b):
    return all(math.isclose(x,y,abs_tol=.001,rel_tol=1e-5) for x,y in zip(a[:3],b[:3]))

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(adapter,action,**p):return await raw(type="ui",adapter=adapter,action=action,**p)
        async def req(action,**p):return await ui("nativeSystem",action,**p)
        async def workspace(action,**p):return await ui("nativeWorkspace",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        root=await workspace("menu")
        await workspace("setTab",option="system")
        panel0=await req("panels")
        expanded={}
        color_initial={}
        dropdown_initial={}
        oid=None
        caster_initial=None
        try:
            for item in panel0["panels"]:
                p=await req("panels")
                if not item["buttonEnabled"]:
                    await req("setPanel",row=p["selected"],number=item["row"],expect="control_disabled")
                    passed("native_system_panel_disabled_guard",panel=item["name"])
                    continue
                s=await req("setPanel",row=p["selected"],number=item["row"])
                assert s["selected"]==item["row"],s
                assert s["panels"][item["row"]]["visible"] and s["panels"][item["row"]]["interactable"],s
                assert all(not x["interactable"] and not x["visible"] for x in s["panels"] if x["row"]!=item["row"]),s
                s=await req("setPanel",row=s["selected"],number=-1)
                assert s["selected"]==-1 and all(not x["interactable"] and not x["visible"] for x in s["panels"]),s
                passed("native_system_panel_transition",panel=item["name"])
            p=await req("panels")
            await req("setPanel",row=p["selected"],number=p["effectsPanel"])
            for effect in ("aoe","fog","sun","etc","ace"):
                expanded[effect]=(await req("effectState",name=effect))["expanded"]
                await req("setExpanded",name=effect,value=True)
            assert not (await req("paletteState"))["visible"]
            for effect,option in (("aoe","tint"),("fog","color"),("sun","thresholdColor"),("sun","shaftsColor"),("etc","ambientColor")):
                args=dict(name=effect,option=option)
                initial=await req("colorState",**args)
                color_initial[(effect,option)]=initial
                assert initial["enabled"] and not initial["alphaEditable"],initial
                assert rgb_equal(initial["model"],initial["render"]) and rgb_equal(initial["model"],initial["swatch"]),initial
                p=await req("openColor",**args)
                assert p["visible"] and p["canvasOpen"] and p["canvasAlpha"]>0 and p["canvasInteractable"] and p["owned"] and p["effect"]==effect and p["option"]==option,p
                print(json.dumps(dict(test="native_system_palette_open_observation",status="OBSERVED",effect=effect,control=option,state={k:v for k,v in p.items() if k!="token"})),flush=True)
                token=p["token"]
                assert rgb_equal(p["sample"],initial["model"]),p
                await req("openColor",**args,expect="control_disabled")
                await req("setColor",**args,itemKey="stale",vector=[.2,.3,.4],expect="selection_mismatch")
                await req("setColor",**args,itemKey=token,vector=[.2,.3,.4,1],expect="invalid_value")
                other=dict(name="fog",option="color") if effect!="fog" else dict(name="aoe",option="tint")
                await req("setColor",**other,itemKey=token,vector=[.2,.3,.4],expect="selection_mismatch")
                v=[.21,.43,.67]
                s=await req("setColor",**args,itemKey=token,vector=v)
                assert all(rgb_equal(s[k],v) for k in ("model","render","swatch")),s
                p=await req("paletteState")
                assert p["token"]==token and rgb_equal(p["sample"],v),p
                s=await req("setColor",**args,itemKey=token,vector=initial["model"][:3])
                assert all(rgb_equal(s[k],initial[k]) for k in ("model","render","swatch")),s
                p=await req("closeColor",itemKey=token)
                assert not p["visible"] and not p["owned"] and not p["canvasOpen"],p
                await req("closeColor",itemKey=token,expect="selection_mismatch")
                passed("native_system_palette_color",effect=effect,control=option)

            for effect in ("ace","etc"):
                d=await req("dropdown",name=effect,limit=200)
                dropdown_initial[effect]=d
                assert d["enabled"] and d["total"]>1 and d["texture"],d
                assert d["items"][d["row"]]["id"]==d["model"],d
                row=d["row"];target=(row+1)%d["total"]
                await req("setDropdown",name=effect,row=-1,number=target,expect="selection_mismatch")
                await req("setDropdown",name=effect,row=row,number=d["total"],expect="invalid_value")
                s=await req("setDropdown",name=effect,row=row,number=target,limit=200)
                assert s["row"]==target and s["model"]==d["items"][target]["id"] and s["texture"],s
                assert s["texture"]["name"]!=d["texture"]["name"],(d,s)
                restored=await req("setDropdown",name=effect,row=target,number=row,limit=200)
                assert restored["row"]==row and restored["model"]==d["model"] and restored["texture"]["name"]==d["texture"]["name"],restored
                passed("native_system_dropdown",effect=effect,initial=d["texture"]["name"],changed=s["texture"]["name"])
            caster_initial=await req("casterState")
            assert not caster_initial["mapDependent"] and caster_initial["model"]==-1 and caster_initial["renderMatches"],caster_initial
            oid=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"]
            await workspace("select",objectIds=[oid])
            await workspace("setTab",option="system")
            p=await req("panels")
            await req("setPanel",row=p["selected"],number=p["effectsPanel"])
            await req("setExpanded",name="sun",value=True)
            s=await req("casterState")
            assert s["selectedGuide"]==oid,s
            await req("setCaster",objectId=-1,expect="selection_mismatch")
            s=await req("setCaster",objectId=oid)
            assert s["model"]==oid and s["renderMatches"] and s["renderInstance"]!=0,s
            await workspace("clearSelection",objectIds=[oid])
            await workspace("setTab",option="system")
            p=await req("panels")
            await req("setPanel",row=p["selected"],number=p["effectsPanel"])
            await req("setExpanded",name="sun",value=True)
            s=await req("setCaster",objectId=-1)
            assert s["model"]==-1 and s["renderMatches"] and s["renderInstance"]==0,s
            passed("native_system_sun_caster")
            diagnostics=await req("diagnosticToggles")
            for name in ("faceNormal","faceShadow"):
                state=diagnostics[name]
                assert state["reviewedRenderNoOp"] and not state["apiEnabled"] and state["reason"]=="native_render_noop",state
                assert state["persistentBindings"]>=0 and state["runtimeBindings"]>=0,state
            await req("setToggle",name="etc",option="faceNormal",value=not diagnostics["faceNormal"]["model"],expect="unknown_control")
            await req("setToggle",name="etc",option="faceShadow",value=not diagnostics["faceShadow"]["model"],expect="unknown_control")
            assert await req("diagnosticToggles")==diagnostics
            print(json.dumps(dict(test="native_system_toggle_diagnostics",status="OBSERVED",state=diagnostics)),flush=True)
            passed("native_system_face_render_noop_diagnostic")
        finally:
            p=await req("paletteState")
            if p["owned"]:
                args=dict(name=p["effect"],option=p["option"])
                init=color_initial.get((p["effect"],p["option"]))
                if init:
                    await req("setColor",**args,itemKey=p["token"],vector=init["model"][:3])
                await req("closeColor",itemKey=p["token"])
            if oid is not None:
                s=await req("casterState")
                if s["selectedGuide"]==oid:await workspace("clearSelection",objectIds=[oid])
                await workspace("setTab",option="system")
                p=await req("panels")
                await req("setPanel",row=p["selected"],number=p["effectsPanel"])
                await req("setExpanded",name="sun",value=True)
                if (await req("casterState"))["model"]==oid:await req("setCaster",objectId=-1)
                await raw(type="delete",id=oid)
            await workspace("setTab",option="system")
            p=await req("panels")
            await req("setPanel",row=p["selected"],number=p["effectsPanel"])
            for effect,init in dropdown_initial.items():
                s=await req("dropdown",name=effect)
                if s["row"]!=init["row"]:await req("setDropdown",name=effect,row=s["row"],number=init["row"])
            for (effect,option),init in color_initial.items():
                s=await req("colorState",name=effect,option=option)
                assert rgb_equal(s["model"],init["model"]),(init,s)
            for effect,v in expanded.items():await req("setExpanded",name=effect,value=v)
            p=await req("panels")
            await req("setPanel",row=p["selected"],number=panel0["selected"])
            await workspace("setTab",option=root["tab"])
            assert await raw(type="tree")==[]
        passed("native_system_advanced_restoration")

if __name__=="__main__":asyncio.run(main())
