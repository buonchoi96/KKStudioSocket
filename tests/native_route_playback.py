"""Verify native Route list and playback using disposable non-coincident paths."""
import asyncio,json,math
import websockets

def distance(a,b):return math.sqrt(sum((x-y)**2 for x,y in zip(a,b)))

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p));r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(adapter,action,**p):return await raw(type="ui",adapter=adapter,action=action,**p)
        async def route(action,**p):return await ui("nativeRoute",action,**p)
        async def workspace(action,**p):return await ui("nativeWorkspace",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        original=await workspace("menu")
        ids=[]
        async def select(oid):
            await workspace("select",objectIds=[oid])
            await workspace("setTab",option="manipulate")
        async def inventory():
            data=await route("playbackList")
            assert data["total"]==len(ids) and {x["objectId"] for x in data["items"]}==set(ids),data
            return data
        async def row(oid):return next(x for x in (await inventory())["items"] if x["objectId"]==oid)
        async def create(offset):
            await workspace("setTab",option="add")
            s=await route("create",value=True,objectIds=ids)
            oid=s["objectId"];ids.append(oid)
            for _ in range(2):
                await select(oid)
                s=await route("state",objectId=oid)
                s=await route("addPoint",objectId=oid,row=s["points"],value=True)
            for i,p in enumerate(s["items"]):
                await raw(type="update",command="transform",id=p["objectId"],pos=[offset+8*i,0,2*i])
            await asyncio.sleep(.25)
            s=await route("state",objectId=oid)
            assert distance(s["items"][0]["position"],s["items"][-1]["position"])>5,s
            await select(oid)
            await route("setLoop",objectId=oid,value=True)
            return oid
        async def moved(oid,old):
            for _ in range(16):
                await asyncio.sleep(.12)
                s=await row(oid)
                if s["playing"] and distance(s["position"],old)>.005:return s
            raise AssertionError(("native childRoot did not advance",oid,old,s))
        try:
            a=await create(0);b=await create(30)
            data=await inventory()
            print(json.dumps(dict(test="native_route_playback_inventory",status="OBSERVED",state=data)),flush=True)
            r=await row(a)
            await route("selectRow",objectId=a,row=999,expect="selection_mismatch")
            if r["selectEnabled"]:
                s=await route("selectRow",objectId=a,row=r["row"])
                assert s["selected"],s
                passed("native_route_list_select")
            else:await route("selectRow",objectId=a,row=r["row"],expect="control_disabled")
            r=await row(a)
            if r["playEnabled"]:
                s=await route("setPlaying",objectId=a,row=r["row"],value=True)
                assert s["playing"] and s["sprite"]==1,s
                q=await moved(a,s["position"])
                assert not (await row(b))["playing"]
                passed("native_route_list_play",position=q["position"])
                s=await route("setPlaying",objectId=a,row=r["row"],value=False)
                assert not s["playing"] and s["sprite"]==0,s
                await asyncio.sleep(.2)
                s=await row(a);assert not s["playing"],s
                passed("native_route_list_stop")
            else:await route("setPlaying",objectId=a,row=r["row"],value=True,expect="control_disabled")
            await route("playAll",objectIds=[a],value=True,expect="selection_mismatch")
            data=await inventory()
            if data["playAllEnabled"]:
                s=await route("playAll",objectIds=ids,value=True)
                assert all(x["playing"] and x["sprite"]==1 for x in s["items"]),s
                for x in s["items"]:await moved(x["objectId"],x["position"])
                passed("native_route_play_all")
            else:
                await route("playAll",objectIds=ids,value=True,expect="control_disabled")
                passed("native_route_all_disabled_guard",action="playAll")
            data=await inventory()
            if data["restartAllEnabled"]:
                s=await route("restartAll",objectIds=ids,value=True)
                assert all(x["playing"] and x["sprite"]==1 and x["index"]==0 for x in s["items"]),s
                for x in s["items"]:await moved(x["objectId"],x["position"])
                passed("native_route_restart_all")
            else:
                await route("restartAll",objectIds=ids,value=True,expect="control_disabled")
                passed("native_route_all_disabled_guard",action="restartAll")
            data=await inventory()
            if data["stopAllEnabled"]:
                s=await route("stopAll",objectIds=ids,value=True)
                assert all(not x["playing"] and x["sprite"]==0 for x in s["items"]),s
                await asyncio.sleep(.2)
                assert all(not x["playing"] for x in (await inventory())["items"])
                passed("native_route_stop_all")
            else:
                await route("stopAll",objectIds=ids,value=True,expect="control_disabled")
                passed("native_route_all_disabled_guard",action="stopAll")
        finally:
            if ids:
                await select(ids[0])
                data=await inventory()
                for r in data["items"]:
                    if r["playing"]:await route("setPlaying",objectId=r["objectId"],row=r["row"],value=False)
            for oid in reversed(ids):await raw(type="delete",id=oid)
            await workspace("setTab",option=original["tab"])
            assert await raw(type="tree")==[]
        passed("native_route_playback_cleanup")
if __name__=="__main__":asyncio.run(main())
