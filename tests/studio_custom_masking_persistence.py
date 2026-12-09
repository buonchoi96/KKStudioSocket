"""Verify actual camera/collider masking and native private scene persistence."""
import asyncio,json,math,time
import websockets
def near(a,b):return len(a)==len(b) and all(math.isclose(x,y,abs_tol=.03) for x,y in zip(a,b))
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="studioCustomMasking",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def update(oid,**p):
            r=await raw(type="update",command="transform",id=oid,**p);assert r["type"]=="success",r
        async def observe(parent,visible):
            end=time.monotonic()+4
            while True:
                s=await req("readNode",adapter="nativeWorkspace",objectId=parent)
                if s["visible"]==visible and s["enabledRenderers"]==(s["rendererCount"] if visible else 0):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.1)
        initial=await req("state")
        initialMap=await req("read",adapter="studioSceneSettings",name="MapMasking")
        assert initial["total"]==0 and (await raw(type="tree"))["data"]==[]
        try:
            await req("set",adapter="studioSceneSettings",name="MapMasking",value=True)
            await req("setAddToSelected",value=True)
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;parent=r["objectId"]
            await update(parent,pos=[100,100,100])
            await asyncio.sleep(.2)
            await req("select",adapter="nativeWorkspace",objectIds=[parent])
            m=await req("create",value=True,parentId=parent);oid=m["objectId"]
            await asyncio.sleep(.2)
            await update(oid,pos=[100,100,100],scale=[6,6,6])
            await asyncio.sleep(.2)
            m=await req("read",objectId=oid)
            assert m["parentId"]==parent and m["collider"] and near(m["worldScale"],[6,6,6]),m
            await observe(parent,True)
            # Align the collider to the live camera location using current local-to-world offset.
            camera=(await req("state"))["cameraControlPosition"]
            local=(await raw(type="tree",id=oid))["data"][0]["objectInfo"]["transform"]["pos"]
            delta=[x-y for x,y in zip(camera,m["worldPosition"])]
            await update(oid,pos=[x+y for x,y in zip(local,delta)])
            await asyncio.sleep(.2)
            m=await req("read",objectId=oid)
            assert near(m["worldPosition"],camera),(m,camera)
            hidden=await observe(parent,False)
            passed("mask_native_camera_trigger_enter",camera=camera,mask=m,parent=hidden)
            await update(oid,pos=[x+100 for x in local])
            shown=await observe(parent,True)
            passed("mask_native_camera_trigger_exit",parent=shown)
            # The native folder tree state is also visible independently.
            s=await req("readNode",adapter="nativeWorkspace",objectId=parent)
            assert s["children"]==1,s
            # Save a stable collider away from the camera and reload via the bounded fixture.
            await update(oid,pos=[7,8,9],scale=[2,3,4])
            await asyncio.sleep(.2)
            before=await req("read",objectId=oid)
            slot=await req("save",adapter="sceneFixture",objectId=oid,parentId=parent)
            res=await req("load",adapter="sceneFixture",objectId=oid,parentId=parent,option=slot["slot"])
            assert res["objectCount"]==2,res
            await asyncio.sleep(1.3)
            masks=(await req("masks"))["items"];assert len(masks)==1,masks
            m=masks[0];oid=m["objectId"];parent=m["parentId"]
            assert m["collider"] and m["colliderEnabled"] and m["layer"]==11 and m["scaleEnabled"] and near(m["worldPosition"],before["worldPosition"]) and near(m["worldScale"],before["worldScale"]),m
            tree=(await raw(type="tree",id=parent))["data"][0];assert any(c["objectInfo"]["id"]==oid for c in tree["children"]),tree
            passed("mask_native_child_persistence",mask=m)
        finally:
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"]);assert r["type"]=="success",r
            await req("setAddToSelected",value=initial["addToSelected"])
            await req("set",adapter="studioSceneSettings",name="MapMasking",value=initialMap["value"])
            assert (await req("state"))["total"]==0 and (await raw(type="tree"))["data"]==[]
            passed("mask_persistence_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
