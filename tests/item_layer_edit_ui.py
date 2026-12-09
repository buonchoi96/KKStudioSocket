"""Native Item Layer Edit hotkey semantics on disposable stock cubes."""
import asyncio,json,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="itemLayerEdit",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        d=await req("discover")
        a=next(x for x in d if x["id"]=="itemLayerEdit")
        assert a["available"],a
        assert (await raw(type="tree"))["data"]==[]
        ids=[]
        try:
            for i in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            p,ch=ids
            await asyncio.sleep(.3)
            before=await req("readItem",objectId=p)
            other=await req("readItem",objectId=ch)
            assert before["writable"] and before["layer"] in (10,11) and before["activeNodes"]>0,before
            assert not before["overridden"],before
            passed("native_item_layer_discovery",state=before)
            state=await req("select",objectId=p)
            assert state["selectedIds"]==[p] and state["layer"]==before["layer"],state
            await req("toggleLayer",objectId=ch,expect="selection_mismatch")
            await req("setLayer",objectId=p,number=9,expect="invalid_value")
            passed("native_item_layer_selection_and_validation")
            alt=11 if before["layer"]==10 else 10
            changed=await req("toggleLayer",objectId=p)
            assert changed["layer"]==alt and changed["defaultLayer"]==before["layer"] and changed["overridden"]
            assert changed["layers"]==[dict(layer=alt,count=before["activeNodes"])],changed
            assert (await req("readItem",objectId=ch))==other
            passed("native_item_layer_toggle",state=changed)
            same=await req("setLayer",objectId=p,number=alt)
            assert same==changed
            restored=await req("setLayer",objectId=p,number=before["layer"])
            assert restored["layer"]==before["layer"] and restored["layers"]==before["layers"] and not restored["overridden"],restored
            passed("native_item_layer_restore")
        finally:
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("native_item_layer_fixture_cleanup")
if __name__=="__main__": asyncio.run(main())
