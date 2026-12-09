"""Native custom masking folder creation, config and collider lifecycle."""
import asyncio,json,math
import websockets
def near(a,b):return len(a)==len(b) and all(math.isclose(x,y,abs_tol=.005) for x,y in zip(a,b))
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,adapter="studioCustomMasking",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        initial=await req("state")
        assert initial["total"]==0 and initial["lineRenderer"] and (await raw(type="tree"))["data"]==[],initial
        ids=[]
        try:
            await req("create",expect="confirmation_required")
            s=await req("setAddToSelected",value=False);assert not s["addToSelected"]
            s=await req("setColliderColor",vector=[.1,.6,.3,1]);assert near(s["colliderColor"],[.1,.6,.3,1]),s
            await req("setColliderColor",vector=[2,0,0,1],expect="invalid_value")
            passed("mask_native_configuration",state=s)
            m=await req("create",value=True);oid=m["objectId"];ids.append(oid)
            assert m["collider"] and m["colliderEnabled"] and m["scaleEnabled"] and m["layer"]==11 and near(m["size"],[1,1,1]) and m.get("parentId") is None,m
            assert (await req("masks"))["total"]==1
            tree=(await raw(type="tree",id=oid))["data"][0]
            assert tree["objectInfo"]["id"]==oid and tree["name"]==m["name"]
            passed("mask_native_root_creation",mask=m)
            await req("select",objectId=oid)
            assert (await req("read",objectId=oid))["selected"]
            r=await raw(type="update",command="transform",id=oid,pos=[20,30,40],scale=[2,3,4]);assert r["type"]=="success",r
            await asyncio.sleep(.2)
            m=await req("read",objectId=oid)
            assert near(m["worldPosition"],[20,30,40]) and near(m["worldScale"],[2,3,4]),m
            passed("mask_native_transform",mask=m)
            r=await raw(type="delete",id=oid);assert r["type"]=="success",r;ids.remove(oid)
            assert (await req("state"))["total"]==0
            await req("read",objectId=oid,expect="mask_not_found")
            passed("mask_native_delete_hook")
            # Create a child mask using a selected ordinary root fixture.
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r
            parent=r["objectId"];ids.append(parent)
            await asyncio.sleep(.3)
            await req("select",adapter="itemLayerEdit",objectId=parent)
            await req("setAddToSelected",value=True)
            s=await req("state");assert s["candidateParentId"]==parent,s
            await req("create",value=True,parentId=parent+100,expect="selection_mismatch")
            m=await req("create",value=True,parentId=parent);oid=m["objectId"];ids.append(oid)
            assert m["parentId"]==parent and m["collider"] and m["layer"]==11,m
            tree=(await raw(type="tree",id=parent))["data"][0]
            assert any(c["objectInfo"]["id"]==oid for c in tree["children"]),tree
            passed("mask_native_child_creation",mask=m)
            await req("select",objectId=oid)
            s=await req("state");assert s["candidateParentId"]==parent,s
            passed("mask_native_parent_resolution")
        finally:
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await req("setAddToSelected",value=initial["addToSelected"])
            await req("setColliderColor",vector=initial["colliderColor"])
            assert (await req("state"))["total"]==0 and (await raw(type="tree"))["data"]==[]
            passed("mask_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
