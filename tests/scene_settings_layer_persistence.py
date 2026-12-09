"""Native scene settings and Item Layer Edit persistence on a disposable cube."""
import asyncio,json,math
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="studioSceneSettings",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def near(a,b): return math.isclose(a,b,abs_tol=.001,rel_tol=.00001)
        def check(r,v):
            if isinstance(v,bool):
                assert r["value"] is v and r["ui"] is v and r["cameraLayer"]==(26 if v else r["defaultLayer"]),r
            else:
                assert near(r["value"],v) and near(r["actual"],v) and near(r["ui"],v),r
        d=await req("discover")
        assert next(x for x in d if x["id"]=="studioSceneSettings")["available"],d
        assert (await raw(type="tree"))["data"]==[]
        initial={r["name"]:r for r in await req("state")}
        assert len(initial)==4,initial
        for r in initial.values():
            assert r["value"]==r["initial"],r
        async def read(name): return await req("read",name=name)
        async def layer(action,**p): return await req(action,adapter="itemLayerEdit",**p)
        async def reload(oid):
            slot=await req("save",adapter="sceneFixture",objectId=oid)
            result=await req("load",adapter="sceneFixture",objectId=oid,option=slot["slot"])
            assert result["objectCount"]==1,result
            await asyncio.sleep(1.5)
            tree=(await raw(type="tree"))["data"]
            assert len(tree)==1,tree
            return tree[0]["objectInfo"]["id"]
        def choose(name,fraction):
            r=initial[name]
            value=r["minimum"]+(r["maximum"]-r["minimum"])*fraction
            return value
        oid=None
        try:
            r=await raw(type="add",command="item",group=0,category=0,itemId=1)
            assert r["type"]=="success",r
            oid=r["objectId"]
            original_layer=(await layer("readItem",objectId=oid))["layer"]
            alt_layer=11 if original_layer==10 else 10
            await layer("select",objectId=oid)
            await layer("setLayer",objectId=oid,number=alt_layer)
            vals={"MapMasking":not initial["MapMasking"]["value"],"NearClipPlane":choose("NearClipPlane",.03),
                  "FarClipPlane":choose("FarClipPlane",.07),"ShadowDistance":choose("ShadowDistance",.17)}
            # Set far first, keep the native camera interval valid.
            for name in ("FarClipPlane","NearClipPlane","ShadowDistance","MapMasking"):
                v=vals[name]
                payload=dict(value=v) if isinstance(v,bool) else dict(number=v)
                check(await req("set",name=name,**payload),v)
                check(await read(name),v)
                passed("native_scene_setting",name=name,value=v)
            await req("set",name="NearClipPlane",number=0,expect="invalid_value")
            await req("set",name="MapMasking",expect="invalid_value")
            await req("set",name="ShadowDistance",number=100000,expect="invalid_value")
            passed("scene_setting_validation")
            oid=await reload(oid)
            for name,v in vals.items(): check(await read(name),v)
            changed=await layer("readItem",objectId=oid)
            assert changed["overridden"] and changed["layer"]==alt_layer and changed["defaultLayer"]==original_layer,changed
            passed("scene_settings_persistence")
            passed("item_layer_persistence",state=changed)
            # Single-control native reset then reset the rest.
            check(await req("reset",name="ShadowDistance"),initial["ShadowDistance"]["initial"])
            for r in await req("resetAll"): check(r,initial[r["name"]]["initial"])
            await layer("select",objectId=oid)
            await layer("setLayer",objectId=oid,number=original_layer)
            oid=await reload(oid)
            for name in vals: check(await read(name),initial[name]["initial"])
            restored=await layer("readItem",objectId=oid)
            assert restored["layer"]==original_layer and not restored["overridden"],restored
            passed("scene_settings_reset_persistence")
            passed("item_layer_reset_persistence")
        finally:
            await req("resetAll")
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"])
                assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            for name in initial: check(await read(name),initial[name]["initial"])
            passed("scene_settings_layer_cleanup")
if __name__=="__main__": asyncio.run(main())
