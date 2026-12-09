"""Exact native multi-item selection and layer hotkey actions."""
import asyncio,json
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="itemLayerEdit",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert (await raw(type="tree"))["data"]==[]
        ids=[]
        try:
            for _ in range(3):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;ids.append(r["objectId"])
            a,b,c=ids
            await asyncio.sleep(.3)
            await req("selectItems",objectIds=[a,a],expect="invalid_value")
            s=await req("selectItems",objectIds=[a,b]);assert set(s["selectedIds"])=={a,b},s
            await req("setLayer",objectId=a,number=11,expect="selection_mismatch")
            await req("setLayers",objectIds=[a,c],number=11,expect="selection_mismatch")
            passed("native_multi_selection_identity_guard")
            before=(await req("readItems",objectIds=[a,b,c]))["items"]
            assert all(x["layer"]==10 and x["writable"] for x in before),before
            r=await req("toggleLayers",objectIds=[a,b]);assert all(x["layer"]==11 and x["overridden"] for x in r["items"]),r
            assert (await req("readItem",objectId=c))["layer"]==10
            passed("native_multi_toggle",items=r["items"])
            r=await req("setLayers",objectIds=[a,b],number=10);assert all(x["layer"]==10 and not x["overridden"] for x in r["items"]),r
            passed("native_multi_restore")
            await req("select",objectId=a);await req("setLayer",objectId=a,number=11)
            await req("selectItems",objectIds=[a,b]);await req("toggleLayers",objectIds=[a,b],expect="mixed_layers")
            rows=(await req("readItems",objectIds=[a,b]))["items"];assert [x["layer"] for x in rows]==[11,10]
            passed("native_mixed_layer_toggle_guard")
            r=await req("setLayers",objectIds=[a,b],number=11);assert all(x["layer"]==11 and x["defaultLayer"]==10 for x in r["items"]),r
            assert (await req("readItem",objectId=c))["layer"]==10
            passed("native_mixed_layer_explicit_set")
            await req("setLayers",objectIds=[a,b],number=10)
        finally:
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("native_multi_layer_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
