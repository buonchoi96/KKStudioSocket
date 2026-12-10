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
            # Verify actual childRoot movement and the live tween, not only preference fields.
            await select(a)
            model=await route("state",objectId=a);point_ids=[p["objectId"] for p in model["items"]]
            positions=[[0,0,0],[2,1,2],[4,2,4]]
            for pid,pos in zip(point_ids,positions):await raw(type="update",command="transform",id=pid,pos=pos)
            await asyncio.sleep(.25)
            model=await route("state",objectId=a)
            assert all(distance(p["position"],pos)<.01 for p,pos in zip(model["items"],positions)),model
            async def motion():return await route("motionState",objectId=a)
            async def configure(speed,loop,orient=0,ease=0):
                await select(a)
                state=await route("editState",objectId=a)
                assert not state["playing"]
                await route("setLoop",objectId=a,value=loop)
                await route("setOrient",objectId=a,row=state["orient"],number=orient)
                for pid in (point_ids if loop else point_ids[:-1]):
                    s=await route("selectPoint",objectId=pid,parentId=a)
                    s=await route("setPointSpeedSlider",objectId=pid,parentId=a,number=speed)
                    s=await route("setPointEase",objectId=pid,parentId=a,row=s["easeRow"],number=ease)
                    s=await route("setPointConnection",objectId=pid,parentId=a,row=s["connection"],number=0)
                await select(a)
            async def start():
                r=await row(a);assert r["playEnabled"] and not r["playing"],r
                await route("setPlaying",objectId=a,row=r["row"],value=True)
                for _ in range(30):
                    m=await motion()
                    if len(m["tweens"])==1 and m["tweens"][0]["running"]:return m
                    await asyncio.sleep(.025)
                raise AssertionError(("no active tween",m))
            async def stop():
                r=await row(a)
                if r["playing"]:await route("setPlaying",objectId=a,row=r["row"],value=False)
                for _ in range(20):
                    m=await motion()
                    if not m["playing"] and not m["tweenCount"]:return m
                    await asyncio.sleep(.04)
                raise AssertionError(("tween not removed",m))
            await route("motionState",objectId=-1,expect="invalid_value")
            durations=[]
            for speed in (3,6):
                await configure(speed,False)
                m=await start();t=m["tweens"][0]
                assert t["index"]==0 and t["segmentCount"]==2 and t["speed"]==speed and t["loopType"]==0 and t["ease"]==21 and t["time"]>0,t
                durations.append(t["time"])
                first=m["position"]
                for _ in range(35):
                    m=await motion()
                    if m["playing"] and distance(m["position"],first)>.02:break
                    await asyncio.sleep(.03)
                assert m["playing"] and distance(m["position"],first)>.02,m
                await stop()
            assert abs(durations[0]/durations[1]-2)<.08,durations
            passed("native_route_motion_speed",durations=durations)
            await configure(6,False)
            m=await start();initial=m["position"]
            for _ in range(120):
                m=await motion()
                if not m["playing"] and not m["tweenCount"]:break
                await asyncio.sleep(.04)
            assert not m["playing"] and m["tweenCount"]==0 and distance(m["position"],positions[-1])<.03 and distance(initial,m["position"])>3,m
            assert not (await row(a))["playing"] and not (await row(b))["playing"]
            passed("native_route_motion_completion",position=m["position"])
            await configure(6,True)
            m=await start();last=m["tweens"][0]["index"];wrapped=False;seen=set();tid=m["tweens"][0]["instanceId"]
            for _ in range(160):
                m=await motion();assert m["playing"] and m["tweenCount"]==1,m
                t=m["tweens"][0];assert t["instanceId"]==tid and t["loopType"]==1,t
                seen.add(t["index"])
                if t["index"]<last:wrapped=True;break
                last=t["index"]
                await asyncio.sleep(.04)
            assert wrapped and len(seen)>=2,(seen,m)
            passed("native_route_motion_loop",segments=sorted(seen))
            await stop()
            async def midpoint():
                for _ in range(100):
                    m=await motion()
                    if m["playing"] and m["tweenCount"]==1:
                        t=m["tweens"][0]
                        if t["running"] and t["index"]==0 and .46<=t["percentage"]<=.57:return m
                    await asyncio.sleep(.025)
                raise AssertionError(("midpoint unavailable",m))
            for orient in (1,2):
                await configure(3,False,orient=orient)
                await start();m=await midpoint();t=m["tweens"][0];f=m["forward"]
                print(json.dumps(dict(test="native_route_orientation_sample",status="OBSERVED",orient=orient,forward=f,rotation=m["rotation"],tween=t)),flush=True)
                assert m["orient"]==orient and t["orientToPath"] and t.get("axis")==("y" if orient==2 else None),m
                assert abs(f[0])>.25 and f[2]>.25,m
                if orient==1:assert f[1]>.12,m
                else:assert abs(f[1])<.025,m
                passed("native_route_motion_orient",orient=orient,forward=f)
                await stop()
            samples=[]
            for ease in (0,1):
                await configure(3,False,ease=ease)
                await start();m=await midpoint();t=m["tweens"][0]
                fraction=distance(m["position"],positions[0])/distance(positions[1],positions[0])
                assert t["ease"]==(21 if ease==0 else 0) and t["time"]>0 and 0<fraction<1,m
                samples.append(dict(ease=t["ease"],percentage=t["percentage"],fraction=fraction,time=t["time"]))
                await stop()
            print(json.dumps(dict(test="native_route_ease_samples",status="OBSERVED",samples=samples)),flush=True)
            assert abs(samples[0]["time"]-samples[1]["time"])<.001 and samples[0]["fraction"]-samples[1]["fraction"]>.12,samples
            passed("native_route_motion_ease",samples=samples)
            # Native linked curve merges adjacent spline segments, including each aid point.
            curve_points=[[0,0,0],[2,1,0],[4,2,4]]
            for pid,pos in zip(point_ids,curve_points):await raw(type="update",command="transform",id=pid,pos=pos)
            await asyncio.sleep(.2)
            await configure(3,False)
            for pid in point_ids[:-1]:
                s=await route("selectPoint",objectId=pid,parentId=a)
                s=await route("setPointConnection",objectId=pid,parentId=a,row=s["connection"],number=1)
                assert s["connection"]==1 and s["aidActive"],s
            results=[]
            for link in (False,True):
                await select(a)
                s=await route("selectPoint",objectId=point_ids[1],parentId=a)
                s=await route("setPointLink",objectId=point_ids[1],parentId=a,value=link)
                assert s["link"]==s["effectiveLink"]==link,s
                await select(a)
                m=await start();t=m["tweens"][0]
                assert t["index"]==0 and t["segmentCount"]==(1 if link else 2) and t["pathCount"]==(5 if link else 3) and t["hasSpline"],m
                assert distance(t["pathPoints"][0],curve_points[0])<.02 and distance(t["pathPoints"][-1],curve_points[2 if link else 1])<.02,t
                if link:assert distance(t["pathPoints"][2],curve_points[1])<.02,t
                before=m["position"];advanced=False
                for _ in range(180):
                    m=await motion()
                    if m["playing"] and m["tweenCount"]==1:
                        q=m["tweens"][0]
                        if q["index"]==(0 if link else 1) and m["position"][2]>.35 and distance(m["position"],before)>1:
                            advanced=True;break
                    await asyncio.sleep(.035)
                assert advanced,m
                results.append(dict(link=link,segments=t["segmentCount"],pathCount=t["pathCount"],advancedIndex=m["tweens"][0]["index"],position=m["position"]))
                await stop()
            passed("native_route_motion_link",variants=results)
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
