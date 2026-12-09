"""Verify native spotlight panel and target identity guards without loading user character assets."""
import asyncio,json
import websockets
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,adapter="lightManager",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        initial=await req("menu",adapter="nativeWorkspace")
        assert (await raw(type="tree"))["data"]==[]
        ids=[]
        try:
            for asset in (1,2):
                l=await req("create",adapter="nativeLighting",number=asset)
                ids.append(l["objectId"])
            point,spot=ids
            assert (await req("read",objectId=point))["kind"]=="Point"
            await req("select",objectId=point,expect="unsupported_object")
            await req("select",objectId=spot)
            for _ in range(15):
                s=await req("read",objectId=spot)
                if s["panelVisible"]:break
                await asyncio.sleep(.1)
            assert s["panelVisible"] and s["selected"] and s["kind"]=="Spot" and s["targetText"]=="None" and not s["tracking"],s
            assert s["speedText"]=="1",s
            passed("light_manager_native_spot_panel",state=s)
            await req("applyTarget",objectId=spot,parentId=point,expect="object_not_found")
            await req("setSpeed",objectId=spot,number=2,expect="control_disabled")
            await req("select",adapter="nativeWorkspace",objectIds=[point,spot])
            await req("clearTarget",objectId=spot,expect="selection_mismatch")
            passed("light_manager_native_guard")
            await req("select",objectId=spot)
            s=await req("clearTarget",objectId=spot)
            assert not s["tracking"] and s["targetText"]=="None",s
            passed("light_manager_empty_apply")
        finally:
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await req("setTab",adapter="nativeWorkspace",option=initial["tab"])
            assert (await raw(type="tree"))["data"]==[]
            passed("light_manager_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
