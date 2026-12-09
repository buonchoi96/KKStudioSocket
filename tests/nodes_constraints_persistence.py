"""Verify native NodesConstraints extended-save records and driver behavior after reload."""
import asyncio,json,math,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def ui(action,adapter="nodesConstraints",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        async def fixture(action,**p): return await ui(action,adapter="sceneFixture",**p)
        def key(c): return {k:c[k] for k in ("row","parentId","objectId","name")}
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def pos(oid,v):
            r=await raw(type="update",command="transform",id=oid,pos=v)
            assert r["type"]=="success",r
        async def observe(oid,v):
            deadline=time.monotonic()+5
            while True:
                t=await ui("readRoot",objectId=oid)
                if all(math.isclose(x,y,abs_tol=.02) for x,y in zip(t["position"],v)): break
                assert time.monotonic()<deadline,(t,v)
                await asyncio.sleep(.1)
            tree=(await raw(type="tree",id=oid))["data"][0]["objectInfo"]["transform"]
            assert all(math.isclose(x,y,abs_tol=.02) for x,y in zip(tree["pos"],v)),tree
        async def reload(c):
            a=dict(parentId=c["parentId"],objectId=c["objectId"])
            slot=await fixture("save",**a)
            await ui("close")
            r=await fixture("load",**a,option=slot["slot"])
            assert r["objectCount"]==2,r
            await ui("open")
            await ui("search",search="")
            deadline=time.monotonic()+10
            while True:
                rows=(await ui("constraints"))["items"]
                if len(rows)==1 and rows[0].get("parentId") is not None and rows[0].get("objectId") is not None: break
                assert time.monotonic()<deadline,rows
                await asyncio.sleep(.2)
            assert rows[0]["name"]=="NC_Persist",rows
            return rows[0]
        initial=await ui("state")
        assert initial["total"]==0 and (await raw(type="tree"))["data"]==[]
        ids=[]
        await ui("open")
        await ui("search",search="")
        try:
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            p,ch=ids
            await asyncio.sleep(.5)
            await pos(p,[1,2,3]);await pos(ch,[-2,-1,0])
            await asyncio.sleep(.25)
            a=dict(parentId=p,objectId=ch,name="NC_Persist")
            await ui("prepareRootDraft",**a,option="position")
            await ui("setDraftOffset",parentId=p,objectId=ch,option="position",vector=[1,0,0])
            await ui("setPositionAdvanced",**a,option="factor",number=2)
            await ui("setPositionAdvanced",**a,option="axes",vector=[1,0,1])
            c=await ui("addDraft",**a)
            await observe(ch,[2,-1,3])
            c=await ui("setEnabled",**key(c),value=False)
            await observe(ch,[-2,-1,0])
            await fixture("save",objectId=ch,expect="fixture_mismatch")
            await fixture("save",objectId=ch,parentId=ch,expect="fixture_mismatch")
            c=await reload(c)
            assert not c["enabled"] and c["positionOffset"]==[1,0,0],c
            adv=await ui("advancedState",**key(c))
            assert adv["factor"]==2 and adv["axes"]==[True,False,True],adv
            p,ch=c["parentId"],c["objectId"]
            await observe(ch,[-2,-1,0])
            passed("constraint_disabled_scene_persistence",advanced=adv)
            c=await ui("setEnabled",**key(c),value=True)
            await pos(p,[4,5,6]);await observe(ch,[8,-1,9])
            passed("constraint_reloaded_driver")
            c=await reload(c)
            assert c["enabled"],c
            adv=await ui("advancedState",**key(c))
            assert adv["factor"]==2 and adv["axes"]==[True,False,True],adv
            p,ch=c["parentId"],c["objectId"]
            await observe(ch,[8,-1,9])
            await pos(p,[5,5,6]);await observe(ch,[10,-1,9])
            passed("constraint_active_scene_persistence",advanced=adv)
            await ui("remove",**key(c))
            assert (await ui("state"))["total"]==0
        finally:
            await ui("open");await ui("search",search="")
            for c in reversed((await ui("constraints"))["items"]): await ui("remove",**key(c))
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"])
                assert r["type"]=="success",r
            await ui("search",search=initial["search"])
            if not initial["open"]: await ui("close")
            assert (await raw(type="tree"))["data"]==[] and (await ui("state"))==initial
            passed("constraint_persistence_cleanup")
if __name__=="__main__": asyncio.run(main())
