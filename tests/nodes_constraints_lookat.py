"""Native rotation-only LookAt draft, driver, disabled edit and persistence."""
import asyncio,json,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="nodesConstraints",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def key(c):return {k:c[k] for k in ("row","parentId","objectId","name")}
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def near(a,b):return all(abs((x-y+180)%360-180)<.1 for x,y in zip(a,b))
        async def update(oid,**p):
            r=await raw(type="update",command="transform",id=oid,**p)
            assert r["type"]=="success",r
        async def observe(oid,expected):
            end=time.monotonic()+6
            while True:
                live=await req("readRoot",objectId=oid)
                if near(live["rotation"],expected):break
                assert time.monotonic()<end,(live,expected)
                await asyncio.sleep(.06)
            tree=(await raw(type="tree",id=oid))["data"][0]["objectInfo"]["transform"]
            assert near(tree["rot"],expected),(tree,expected)
            return live["rotation"]
        initial=await req("state")
        assert initial["total"]==0 and (await raw(type="tree"))["data"]==[]
        await req("open");await req("search",search="")
        try:
            ids=[]
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            p,ch=ids
            await asyncio.sleep(.5)
            await update(p,pos=[0,0,0],rot=[0,0,0])
            await update(ch,pos=[0,0,0],rot=[0,15,0])
            await asyncio.sleep(.25)
            base=dict(parentId=p,objectId=ch,name="NC_LookAt")
            await req("prepareRootDraft",**base,option="position")
            await req("setDraftLookAt",**base,value=True,expect="control_disabled")
            await req("prepareRootDraft",**base,option="all")
            await req("setDraftLookAt",**base,value=True,expect="unsupported_constraint")
            await req("prepareRootDraft",**base,option="rotation")
            await req("setDraftLookAt",**base,value=True,expect="invalid_value")
            await req("setDraftLookAt",**base,expect="invalid_value")
            await req("setDraftLookAt",**dict(base,name="stale"),value=True,expect="draft_mismatch")
            await update(p,pos=[0,0,5])
            await asyncio.sleep(.2)
            d=await req("setDraftLookAt",**base,value=True)
            assert d["lookAt"] and d["rotation"] and not d["position"] and not d["scale"],d
            await req("setChannelAdvanced",**base,category="rotation",option="factor",number=2,expect="unsupported_constraint")
            assert not (await req("setDraftLookAt",**base,value=False))["lookAt"]
            assert (await req("setDraftLookAt",**base,value=True))["lookAt"]
            passed("constraint_lookat_draft_native_validation")
            c=await req("addDraft",**base)
            assert c["lookAt"] and c["enabled"],c
            await observe(ch,[0,0,0])
            await update(p,pos=[5,0,0],rot=[0,40,0])
            a=await observe(ch,[0,90,0])
            await update(p,pos=[-5,0,0])
            b=await observe(ch,[0,270,0])
            passed("constraint_lookat_native_driver",right=a,left=b)
            c=await req("setEnabled",**key(c),value=False)
            await observe(ch,[0,15,0])
            await req("select",**key(c))
            await req("setDraftOffset",**base,option="rotation",vector=[0,20,0])
            c=await req("updateSelectedDraft",**key(c))
            assert c["lookAt"] and not c["enabled"],c
            c=await req("setEnabled",**key(c),value=True)
            await observe(ch,[0,290,0])
            await update(p,pos=[5,0,0])
            a=await observe(ch,[0,110,0])
            c=await req("setEnabled",**key(c),value=False)
            await observe(ch,[0,15,0])
            passed("constraint_lookat_native_offset_update",rotation=a)
            endpoints=dict(parentId=p,objectId=ch)
            slot=await req("save",adapter="sceneFixture",**endpoints)
            await req("close")
            loaded=await req("load",adapter="sceneFixture",**endpoints,option=slot["slot"])
            assert loaded["objectCount"]==2,loaded
            await req("open");await req("search",search="")
            deadline=time.monotonic()+10
            while True:
                rows=(await req("constraints"))["items"]
                if len(rows)==1 and rows[0].get("parentId") is not None and rows[0].get("objectId") is not None:break
                assert time.monotonic()<deadline,rows
                await asyncio.sleep(.2)
            c=rows[0];p,ch=c["parentId"],c["objectId"]
            assert c["name"]=="NC_LookAt" and c["lookAt"] and not c["enabled"] and near(c["rotationOffset"],[0,20,0]),c
            await observe(ch,[0,15,0])
            c=await req("setEnabled",**key(c),value=True)
            await observe(ch,[0,110,0])
            await update(p,pos=[0,0,5])
            await observe(ch,[0,20,0])
            passed("constraint_lookat_native_persistence")
            c=await req("setEnabled",**key(c),value=False)
            await observe(ch,[0,15,0])
            await req("select",**key(c))
            base=dict(parentId=p,objectId=ch,name=c["name"])
            assert not (await req("setDraftLookAt",**base,value=False))["lookAt"]
            c=await req("updateSelectedDraft",**key(c))
            assert not c["enabled"] and not c["lookAt"],c
            await req("remove",**key(c))
            passed("constraint_lookat_native_disable_remove")
        finally:
            await req("open");await req("search",search="")
            for c in reversed((await req("constraints"))["items"]):await req("remove",**key(c))
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"])
                assert r["type"]=="success",r
            await req("search",search=initial["search"])
            if not initial["open"]:await req("close")
            assert (await req("state"))==initial and (await raw(type="tree"))["data"]==[]
            passed("constraint_lookat_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
