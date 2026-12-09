"""World-axis gestures and exact native undo/redo command verification."""
import asyncio,json,math
import websockets
def qmul(a,b):
    x,y,z,w=a;X,Y,Z,W=b
    return [w*X+x*W+y*Z-z*Y,w*Y-x*Z+y*W+z*X,w*Z+x*Y-y*X+z*W,w*W-x*X-y*Y-z*Z]
def axis(i,degrees):
    a=math.radians(degrees)/2;q=[0,0,0,math.cos(a)];q[i]=math.sin(a);return q
def euler(v):return qmul(qmul(axis(1,v[1]),axis(0,v[0])),axis(2,v[2]))
def sameq(a,b):return abs(sum(x*y for x,y in zip(a,b)))>.99999
def near(a,b):return all(math.isclose(x,y,abs_tol=.025) for x,y in zip(a,b))
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="studioAddonLite",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def tree(oid):
            r=await raw(type="tree",id=oid);return r["data"][0]["objectInfo"]["transform"]
        assert (await raw(type="tree"))["data"]==[]
        oid=None
        try:
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            await asyncio.sleep(.3)
            state=await req("select",objectId=oid)
            ratio=state["speed"]*state["rotateRatio"]
            for i in range(3):
                base=[15,25,35]
                r=await raw(type="update",command="transform",id=oid,pos=[2,3,4],rot=base,scale=[1,1,1]);assert r["type"]=="success",r
                await asyncio.sleep(.15)
                delta=[0,0,0];delta[i]=.1
                result=await req("rotateWorld",objectId=oid,vector=delta)
                expected=qmul(axis(i,.1*ratio),euler(base))
                t=await tree(oid)
                assert sameq(euler(result["rot"]),expected) and sameq(euler(t["rot"]),expected),(result,t,expected)
                assert near(result["pos"],[2,3,4]) and near(t["pos"],[2,3,4])
                token=result["historyToken"]
                await req("undoGesture",objectId=oid,itemKey="wrong",expect="history_mismatch")
                undone=await req("undoGesture",objectId=oid,itemKey=token)
                assert undone["canRedo"] and sameq(euler((await tree(oid))["rot"]),euler(base)),undone
                redone=await req("redoGesture",objectId=oid,itemKey=token)
                assert sameq(euler((await tree(oid))["rot"]),expected),redone
                passed("native_world_rotate_undo_redo",axis=i,euler=result["rot"])
            for action,delta,field in [("move",[0,.2,0],"pos"),("scale",[.2,.2,.2],"scale")]:
                before=await tree(oid)
                r=await req(action,objectId=oid,vector=delta)
                after=await tree(oid)
                assert not near(before[field],after[field])
                await req("undoGesture",objectId=oid,itemKey=r["historyToken"])
                assert near((await tree(oid))[field],before[field])
                await req("redoGesture",objectId=oid,itemKey=r["historyToken"])
                assert near((await tree(oid))[field],after[field])
                passed("native_gesture_undo_redo",action=action)
            # A later out-of-band transform cannot be silently overwritten by the last gesture token.
            res=await raw(type="update",command="transform",id=oid,pos=[9,9,9]);assert res["type"]=="success",res
            await req("undoGesture",objectId=oid,itemKey=r["historyToken"],expect="history_mismatch")
            assert near((await tree(oid))["pos"],[9,9,9])
            passed("native_history_stale_transform_guard")
        finally:
            if oid is not None:
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("native_history_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
