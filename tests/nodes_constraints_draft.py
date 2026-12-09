"""Native draft editing, disabled update, and adjacent ordering on disposable roots."""
import asyncio
import json
import math
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="nodesConstraints",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def key(c): return {k:c[k] for k in ("row","parentId","objectId","name")}
        async def set_pos(oid,v):
            r=await raw(type="update",command="transform",id=oid,pos=v)
            assert r["type"]=="success",r
        async def observe(oid,v):
            end=time.monotonic()+5
            while True:
                t=await req("readRoot",objectId=oid)
                if all(math.isclose(x,y,abs_tol=.01) for x,y in zip(t["position"],v)): break
                assert time.monotonic()<end,(t,v)
                await asyncio.sleep(.1)
            r=await raw(type="tree",id=oid)
            assert all(math.isclose(x,y,abs_tol=.01) for x,y in zip(r["data"][0]["objectInfo"]["transform"]["pos"],v)),r
            return t
        initial=await req("state")
        assert initial["total"]==0 and (await raw(type="tree"))["data"]==[],initial
        ids=[]
        try:
            await req("open")
            await req("search",search="")
            for i in range(4):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            p,ch,p2,ch2=ids
            await asyncio.sleep(.5)
            await set_pos(p,[2,3,4])
            await set_pos(ch,[-1,0,0])
            args=dict(parentId=p,objectId=ch)
            d=await req("prepareRootDraft",**args,option="position",name="draftA")
            assert d["parentId"]==p and d["objectId"]==ch and d["name"]=="draftA" and d["position"] and not d["rotation"] and not d["scale"],d
            assert (await req("state"))["total"]==0
            passed("native_draft_endpoint_setup")
            await req("setDraftOffset",parentId=p2,objectId=ch,option="position",vector=[1,0,0],expect="draft_mismatch")
            await req("setDraftOffset",**args,option="scale",vector=[1,1,1],expect="control_disabled")
            await req("setDraftOffset",**args,option="position",vector=[1,2],expect="invalid_value")
            d=await req("setDraftOffset",**args,option="position",vector=[1,2,3])
            assert d["positionOffset"]==[1,2,3],d
            d=await req("setDraftAlias",**args,name="draftA",search="createdA")
            assert d["name"]=="createdA" and (await req("draftState"))==d
            passed("native_draft_offset_alias_and_validation")
            await req("addDraft",**args,name="stale",expect="draft_mismatch")
            a=await req("addDraft",**args,name="createdA")
            await observe(ch,[3,5,7])
            passed("native_draft_add_and_drive")
            await req("select",**key(a))
            await req("updateSelectedDraft",**key(a),expect="control_disabled")
            a=await req("setEnabled",**key(a),value=False)
            await observe(ch,[-1,0,0])
            await req("select",**key(a))
            await req("setDraftOffset",**args,option="position",vector=[4,0,0])
            await req("setDraftAlias",**args,name="createdA",search="updatedA")
            a=await req("updateSelectedDraft",**key(a))
            assert not a["enabled"] and a["name"]=="updatedA" and a["positionOffset"]==[4,0,0],a
            await observe(ch,[-1,0,0])
            a=await req("setEnabled",**key(a),value=True)
            await observe(ch,[6,3,4])
            await set_pos(p,[3,3,4])
            await observe(ch,[7,3,4])
            passed("native_disabled_draft_update_and_drive")
            b=await req("addRootConstraint",parentId=p2,objectId=ch2,option="position",name="otherB",vector=[0,1,0])
            await req("moveSelected",**key(b),option="up",expect="control_disabled")
            await req("select",**key(b))
            b=await req("moveSelected",**key(b),option="up")
            assert b["row"]==0 and b["selected"]
            rows=(await req("constraints"))["items"]
            assert [r["name"] for r in rows]==["otherB","updatedA"],rows
            await req("moveSelected",**key(b),option="up",expect="control_disabled")
            b=await req("moveSelected",**key(b),option="down")
            assert b["row"]==1
            rows=(await req("constraints"))["items"]
            assert [r["name"] for r in rows]==["updatedA","otherB"],rows
            await observe(ch,[7,3,4])
            await set_pos(p2,[5,6,7])
            await observe(ch2,[5,7,7])
            passed("native_adjacent_order_and_independent_drivers")
        finally:
            await req("search",search="")
            rows=(await req("constraints"))["items"]
            for r in reversed(rows): await req("remove",**key(r))
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            await req("search",search=initial["search"])
            if not initial["open"]: await req("close")
            assert (await req("state"))==initial and (await raw(type="tree"))["data"]==[]
            passed("native_draft_fixture_cleanup")
if __name__=="__main__":
    asyncio.run(main())
