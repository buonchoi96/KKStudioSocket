"""Native Material Editor programmatic window position, not a physical drag."""
import asyncio
import json
import math
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="materialEditor",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def near(a,b):
            return len(a)==len(b) and all(math.isclose(x,y,abs_tol=.5) for x,y in zip(a,b))
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        initial=await req("state")
        assert not initial["open"] and (await raw(type="tree"))["data"]==[]
        ids=[];base=None
        try:
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            a,b=ids
            await req("moveWindow",objectId=a,vector=[100,100],expect="window_closed")
            await req("open",objectId=a)
            await req("showLists",objectId=a,value=False)
            async def read():return await req("windowGeometry",objectId=a)
            base=await read()
            ds=await req("discover")
            assert "moveWindow" in next(x for x in ds if x["id"]=="materialEditor")["actions"]
            x,y,w,h=base["screenRect"]
            sw,sh=base["screen"]
            dx=16 if x+w+16<=sw else -16
            dy=16 if y+h+16<=sh else -16
            assert 0<=x+dx<=sw-w and 0<=y+dy<=sh-h,base
            for args in ({},{"vector":[1]},{"vector":[-1,y]},{"vector":[sw,y]},{"vector":[x,sh]}):
                await req("moveWindow",objectId=a,expect="invalid_value",**args)
            await req("moveWindow",objectId=b,vector=[x+dx,y],expect="object_mismatch")
            assert near((await read())["screenRect"],base["screenRect"])
            await req("showLists",objectId=a,value=True)
            await req("moveWindow",objectId=a,vector=[x+dx,y],expect="control_disabled")
            await req("showLists",objectId=a,value=False)
            assert near((await read())["screenRect"],base["screenRect"])
            passed("material_move_guards")
            for name,target in (("horizontal",[x+dx,y]),("vertical",[x,y+dy])):
                immediate=await req("moveWindow",objectId=a,vector=target)
                await asyncio.sleep(.25)
                moved=await read()
                assert near(immediate["screenRect"],moved["screenRect"]) and near(moved["screenRect"],target+[w,h]),moved
                d=[target[0]-x,target[1]-y]
                assert near(moved["headerRect"],[base["headerRect"][0]+d[0],base["headerRect"][1]+d[1]]+base["headerRect"][2:]),moved
                for k in ("size","anchorMin","anchorMax","referenceResolution"):
                    assert near(moved[k],base[k]),(k,moved,base)
                same=await req("moveWindow",objectId=a,vector=target)
                assert near(same["screenRect"],moved["screenRect"])
                await req("close")
                await req("open",objectId=a)
                reopened=await read()
                assert near(reopened["screenRect"],moved["screenRect"]),reopened
                restored=await req("moveWindow",objectId=a,vector=[x,y])
                await asyncio.sleep(.2)
                settled=await read()
                assert near(restored["screenRect"],base["screenRect"]) and near(settled["screenRect"],base["screenRect"]),settled
                passed("material_move_"+name,baseline=base,moved=moved,reopened=reopened,restored=settled,physicalDragClaim=False)
        finally:
            if base is not None:
                await req("open",objectId=ids[0])
                await req("showLists",objectId=ids[0],value=False)
                await req("moveWindow",objectId=ids[0],vector=base["screenRect"][:2])
                await req("showLists",objectId=ids[0],value=initial["lists"])
            await req("close")
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[] and not (await req("state"))["open"]
            passed("material_move_cleanup")

if __name__=="__main__":asyncio.run(main())
