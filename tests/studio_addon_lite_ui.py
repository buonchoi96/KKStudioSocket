"""Invoke bounded native gesture methods and verify independent scene tree readback."""
import asyncio,json,math
import websockets
def near(a,b,tol=.03): return len(a)==len(b) and all(math.isclose(x,y,abs_tol=tol) for x,y in zip(a,b))
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="studioAddonLite",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def tree(oid):
            r=await raw(type="tree",id=oid);return r["data"][0]["objectInfo"]["transform"]
        d=await req("discover");assert next(x for x in d if x["id"]=="studioAddonLite")["available"],d
        assert (await raw(type="tree"))["data"]==[]
        ids=[]
        try:
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;ids.append(r["objectId"])
            a,b=ids;await asyncio.sleep(.3)
            r=await req("select",objectId=a)
            assert r["gesture"]=="NONE" and r["selectedIds"]==[a],r
            before=await tree(a);other=await tree(b)
            speed=r["speed"]
            assert all(r[k]>0 for k in ("moveRatio","rotateRatio","scaleRatio")) and speed>0,r
            await req("move",objectId=b,vector=[0,.1,0],expect="selection_mismatch")
            await req("move",objectId=a,vector=[1,1,1],expect="invalid_value")
            passed("addon_native_selection_and_guard",state=r)
            v=.2
            expected=[before["pos"][0],before["pos"][1]+v*speed*r["moveRatio"],before["pos"][2]]
            got=await req("move",objectId=a,vector=[0,v,0])
            assert near(got["pos"],expected) and near(got["worldPosition"],expected) and near((await tree(a))["pos"],expected),got
            assert got["canUndo"] and (await tree(b))==other
            passed("addon_native_move_y",pos=got["pos"])
            # XZ gesture uses the current native camera ray: verify actual movement and native local/tree consistency.
            got=await req("move",objectId=a,vector=[.1,0,-.1])
            assert not near(got["pos"],expected,.0001) and near(got["pos"],got["worldPosition"]) and near(got["pos"],(await tree(a))["pos"])
            assert math.isclose(got["pos"][1],expected[1],abs_tol=.03)
            passed("addon_native_move_xz",pos=got["pos"])
            for i in range(3):
                # Isolate each rotation axis from identity to avoid Euler ambiguity.
                res=await raw(type="update",command="transform",id=a,rot=[0,0,0]);assert res["type"]=="success",res
                await asyncio.sleep(.15)
                delta=[0,0,0];delta[i]=.1
                expected=[x*speed*r["rotateRatio"] for x in delta]
                got=await req("rotateLocal",objectId=a,vector=delta)
                assert near(got["rot"],expected) and near(got["localRotation"],expected) and near((await tree(a))["rot"],expected),got
                passed("addon_native_rotate_local",axis=i,rotation=got["rot"])
            for delta in ([.2,0,0],[0,.2,0],[0,0,.2],[.2,.2,.2]):
                res=await raw(type="update",command="transform",id=a,scale=[1,1,1]);assert res["type"]=="success",res
                await asyncio.sleep(.15)
                expected=[1+x*speed*r["scaleRatio"] for x in delta]
                got=await req("scale",objectId=a,vector=delta)
                assert near(got["scale"],expected) and near(got["localScale"],expected) and near((await tree(a))["scale"],expected),got
                assert (await tree(b))==other
                passed("addon_native_scale",delta=delta,scale=got["scale"])
        finally:
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("addon_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
