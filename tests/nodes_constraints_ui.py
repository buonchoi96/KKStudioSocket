"""Native NodesConstraints root guide E2E, with independent Unity and tree readback."""
import asyncio
import json
import math
import time
import websockets

def near(a,b,tol=.01):
    return len(a)==len(b) and all(math.isclose(x,y,abs_tol=tol,rel_tol=1e-5) for x,y in zip(a,b))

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
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def update(oid,**p):
            r=await raw(type="update",command="transform",id=oid,**p)
            assert r["type"]=="success",r
        async def observe(oid,expected):
            deadline=time.monotonic()+5
            while True:
                t=await req("readRoot",objectId=oid)
                if all(near(t[k],v) for k,v in expected.items()): break
                assert time.monotonic()<deadline,(t,expected)
                await asyncio.sleep(.1)
            tree=await raw(type="tree",id=oid)
            native=tree["data"][0]["objectInfo"]["transform"]
            for k,tk in [("localPosition","pos"),("localRotation","rot"),("scale","scale")]:
                assert near(t[k],native[tk]),(t,native)
            return t
        deadline=time.monotonic()+20
        while True:
            ds=await req("discover")
            a=next(x for x in ds if x["id"]=="nodesConstraints")
            if a["available"]: break
            assert a["code"]=="plugin_not_ready" and time.monotonic()<deadline,a
            await asyncio.sleep(.25)
        initial=await req("state")
        assert initial["total"]==0 and (await raw(type="tree"))["data"]==[],initial
        passed("nodes_discovery")
        ids=[]
        active=None
        try:
            assert (await req("open"))["open"]
            await req("search",search="")
            passed("nodes_open")
            for creation in [dict(command="folder",name="NCParentFixture"),dict(command="item",group=0,category=0,itemId=1),dict(command="item",group=0,category=0,itemId=1)]:
                r=await raw(type="add",**creation)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            folder,ch,cube=ids
            p=folder
            await asyncio.sleep(.5)
            baseline=dict(pos=[-2,-1,0],rot=[0,10,0],scale=[1,1,1])
            await update(ch,**baseline)
            await update(p,pos=[1,2,3],rot=[0,0,0],scale=[1,1,1])
            await req("addRootConstraint",parentId=p,objectId=p,option="position",name="self",expect="constraint_conflict")
            await req("addRootConstraint",parentId=p,objectId=ch,option="bad",name="invalid",expect="invalid_value")
            await req("addRootConstraint",parentId=cube,objectId=ch,option="scale",vector=[0,1,1],name="invalid",expect="invalid_value")
            assert not (await req("readRoot",objectId=folder))["scaleEnabled"]
            await req("addRootConstraint",parentId=folder,objectId=ch,option="scale",name="invalid",expect="control_disabled")
            passed("nodes_validation")
            for mode,offset,parent_update,expected in [
                ("position",[1,0,0],dict(pos=[4,5,6]),dict(position=[5,5,6])),
                ("rotation",[0,15,0],dict(rot=[0,45,0]),dict(rotation=[0,60,0])),
                ("scale",[1.5,2,2.5],dict(scale=[2,2,2]),dict(scale=[3,4,5])),
                ("all",None,dict(pos=[4,5,6],rot=[0,45,0],scale=[2,3,4]),dict(position=[4,5,6],rotation=[0,45,0],scale=[2,3,4]))
            ]:
                p=folder if mode in ("position","rotation") else cube
                await update(p,pos=[1,2,3],rot=[0,0,0],scale=[1,1,1])
                await update(ch,**baseline)
                await asyncio.sleep(.25)
                args=dict(parentId=p,objectId=ch,option=mode,name="NC_"+mode)
                if offset is not None: args["vector"]=offset
                c=await req("addRootConstraint",**args)
                active={k:c[k] for k in ("row","parentId","objectId","name")}
                assert c["enabled"] and all(c[k]==(mode==k or mode=="all") for k in ("position","rotation","scale")),c
                assert (await req("constraints"))["items"]==[c]
                passed("native_constraint_creation",mode=mode,row=c["row"])
                await req("addRootConstraint",**args,expect="constraint_conflict")
                await req("addRootConstraint",parentId=ch,objectId=p,option="position",name="reverse",expect="constraint_conflict")
                bad=dict(active);bad["name"]="stale"
                await req("setEnabled",**bad,value=False,expect="row_mismatch")
                await req("search",search="__absent__")
                assert (await req("constraints"))["total"]==0
                await req("select",**active,expect="row_mismatch")
                await req("search",search="nc_"+mode.upper())
                assert (await req("constraints"))["total"]==1
                selected=await req("select",**active)
                assert selected["selected"] and (await req("state"))["selectedRow"]==c["row"]
                await req("search",search="")
                passed("native_constraint_search_select_and_conflict_guard",mode=mode)
                await update(p,**parent_update)
                t=await observe(ch,expected)
                passed("native_constraint_drive",mode=mode,child=t)
                off=await req("setEnabled",**active,value=False)
                assert not off["enabled"]
                restored=await observe(ch,dict(localPosition=baseline["pos"],localRotation=baseline["rot"],scale=baseline["scale"]))
                passed("native_constraint_disable_restores_child",mode=mode,child=restored)
                assert (await req("setEnabled",**active,value=True))["enabled"]
                await observe(ch,expected)
                passed("native_constraint_reenable",mode=mode)
                assert (await req("remove",**active))["total"]==0
                active=None
                await observe(ch,dict(localPosition=baseline["pos"],localRotation=baseline["rot"],scale=baseline["scale"]))
                passed("native_constraint_remove_restores_child",mode=mode)
        finally:
            await req("search",search="")
            if active is not None: await req("remove",**active)
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            await req("search",search=initial["search"])
            if not initial["open"]: await req("close")
            final=await req("state")
            assert final==initial and (await raw(type="tree"))["data"]==[],(initial,final)
            passed("nodes_scene_window_restored")
if __name__=="__main__":
    asyncio.run(main())
