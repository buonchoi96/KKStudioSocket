"""Exercise native Studio lights and actual Lighting Tweaks runtime values."""
import asyncio,json,math
import websockets

def near(a,b):
    if isinstance(b,list):return len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))
    return math.isclose(a,b,abs_tol=.005,rel_tol=1e-5)

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,adapter="nativeLighting",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def select(oid):
            s=await req("select",objectId=oid)
            for _ in range(15):
                s=await req("state",objectId=oid)
                if s["panelVisible"]:return s
                await asyncio.sleep(.1)
            raise AssertionError(s)
        d=await req("discover")
        for adapter in ("nativeLighting","lightingTweaks"):
            assert next(x for x in d if x["id"]==adapter)["available"],d
        assert (await raw(type="tree"))["data"]==[]
        catalog=(await req("catalog",limit=200))["items"]
        assert len(catalog)>0,catalog
        print(json.dumps(dict(catalog=catalog)),flush=True) if False else None
        state=await req("state",adapter="lightingTweaks")
        assert state["directionalChara"],state
        for l in state["directionalChara"]:
            assert l["renderMode"]=="ForcePixel" and l["shadowResolution"]==10000 and near(l["shadowBias"],.0075) and near(l["shadowStrength"],1),l
        passed("lighting_tweaks_native_startup",state=state)
        ids=[]
        try:
            # Native asset names are resolved from the current catalog, not hardcoded.
            found={}
            for asset in catalog:
                if asset["target"]!="All":continue
                l=await req("create",number=asset["assetId"])
                oid=l["objectId"];ids.append(oid)
                if l["kind"] in found:
                    r=await raw(type="delete",id=oid);assert r["type"]=="success",r;ids.remove(oid);continue
                found[l["kind"]]=l
                if len(found)==3:break
            assert set(found)=={"Spot","Point","Directional"},(catalog,found)
            assert (await req("lights"))["total"]==3
            passed("native_light_catalog_creation",assets=found)
            await req("reapply",adapter="lightingTweaks",expect="confirmation_required")
            tweaked=await req("reapply",adapter="lightingTweaks",value=True)
            assert tweaked["forcePixel"]==tweaked["total"],tweaked
            for l in found.values():
                assert (await req("read",objectId=l["objectId"]))["renderMode"]=="ForcePixel"
            passed("lighting_tweaks_native_reapply",state=tweaked)
            for kind,l in found.items():
                oid=l["objectId"]
                s=await select(oid);assert s["light"]["selected"],s
                other=next(x["objectId"] for x in found.values() if x["objectId"]!=oid)
                await req("set",objectId=other,option="intensity",number=1.3,expect="selection_mismatch")
                passed("native_light_panel_selection",kind=kind)
                for name,value in [("intensity",1.37),("range",12.5),("spotAngle",48)]:
                    control=s["controls"][name]
                    if not control["visible"]:
                        await req("set",objectId=oid,option=name,number=value,expect="control_disabled")
                        continue
                    assert control["min"]<=value<=control["max"],control
                    a=await req("set",objectId=oid,option=name,number=value)
                    assert near(a["light"][name],value) and near(a["light"]["saved"][name],value) and near(a["controls"][name]["number"],value),a
                    await req("set",objectId=oid,option=name,number=control["max"]+100,expect="invalid_value")
                    b=await req("reset",objectId=oid,option=name)
                    assert near(b["light"][name],b["light"]["saved"][name]) and near(b["light"][name],b["controls"][name]["number"]) and not near(b["light"][name],value),b
                    passed("native_light_scalar_and_reset",kind=kind,control=name,value=value,reset=b["light"][name])
                for name in ("enabled","shadow","drawTarget"):
                    prior=(await req("state",objectId=oid))["controls"][name]
                    a=await req("set",objectId=oid,option=name,value=not prior)
                    assert a["controls"][name]==(not prior),a
                    if name=="enabled":assert a["light"]["enabled"]==(not prior) and a["light"]["saved"]["enabled"]==(not prior),a
                    elif name=="shadow":assert (a["light"]["shadows"]!="None")== (not prior) and a["light"]["saved"]["shadow"]==(not prior),a
                    else:assert a["light"]["guideVisible"]==(not prior) and a["light"]["saved"]["drawTarget"]==(not prior),a
                    await req("set",objectId=oid,option=name,value=prior)
                    passed("native_light_toggle",kind=kind,control=name)
                a=await req("set",objectId=oid,option="color",vector=[.2,.4,.6,1])
                assert near(a["light"]["color"],[.2,.4,.6,1]) and near(a["light"]["saved"]["color"],[.2,.4,.6,1]),a
                passed("native_light_color",kind=kind)
        finally:
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            assert (await req("lights"))["total"]==0 and (await raw(type="tree"))["data"]==[]
            passed("native_lighting_fixture_cleanup")

if __name__=="__main__":asyncio.run(main())
