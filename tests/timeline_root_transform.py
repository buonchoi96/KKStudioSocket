"""Native Timeline root transform track E2E in an empty disposable scene."""
import asyncio
import json
import math
import time
import websockets

def near(a,b,tol=.005):
    return len(a)==len(b) and all(math.isclose(x,y,abs_tol=tol,rel_tol=1e-5) for x,y in zip(a,b))

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(data):
            await ws.send(json.dumps(data))
            return json.loads(await asyncio.wait_for(ws.recv(),12))
        async def req(action,expect=None,**kw):
            r=await raw(dict(type="ui",adapter="timeline",action=action,**kw))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(name,**kw):
            print(json.dumps(dict(test=name,status="PASS",**kw)),flush=True)
        async def transform(oid):
            r=await raw(dict(type="tree",id=oid))
            assert r["type"]=="success",r
            return r["data"][0]["objectInfo"]["transform"]
        async def update(oid,**kw):
            r=await raw(dict(type="update",command="transform",id=oid,**kw))
            assert r["type"]=="success",r
        initial_tree=await raw(dict(type="tree"))
        assert initial_tree["type"]=="success" and not initial_tree["data"],initial_tree
        initial=await req("state")
        assert not initial["playing"] and initial["tracks"]==0,initial
        object_ids=[]
        tracks=[]
        try:
            await req("open")
            await req("addObjectTransformTrack",objectId=999999,option="position",expect="object_not_found")
            for kind,creation in [
                ("cube",dict(type="add",command="item",group=0,category=0,itemId=1)),
                ("folder",dict(type="add",command="folder",name="TimelineRootFixture"))
            ]:
                r=await raw(creation)
                assert r["type"]=="success",r
                oid=r["objectId"]
                object_ids.append(oid)
                await asyncio.sleep(.5)
                await req("selectObject",objectId=oid)
                deadline=time.monotonic()+4
                while (await req("state")).get("selectedObjectId")!=oid:
                    assert time.monotonic()<deadline,"selection did not propagate"
                    await asyncio.sleep(.1)
                passed("native_object_selection",fixture=kind,objectId=oid)
                ids={}
                for model in ("position","rotation","scale"):
                    t=await req("addObjectTransformTrack",objectId=oid,option=model)
                    assert t["objectId"]==oid and t["writable"],t
                    tid=t["trackId"]
                    ids[model]=tid
                    tracks.append(tid)
                    await req("addObjectTransformTrack",objectId=oid,option=model,expect="track_exists")
                passed("root_track_creation",fixture=kind,tracks=ids)
                a=dict(pos=[0,0,0],rot=[0,0,0],scale=[1,1,1])
                b=dict(pos=[2,4,6],rot=[0,90,0],scale=[2,3,4])
                for tm,expected in [(0,a),(2,b)]:
                    await update(oid,**expected)
                    actual=await transform(oid)
                    assert all(near(actual[k],v) for k,v in expected.items()),actual
                    for model,tid in ids.items():
                        key=await req("addKeyframe",trackId=tid,number=tm)
                        assert len(key["value"])==(4 if model=="rotation" else 3),key
                for model,tid in ids.items():
                    keys=await req("keyframes",trackId=tid)
                    assert keys["total"]==2 and [k["time"] for k in keys["items"]]==[0,2],keys
                passed("capture_root_transform_keys",fixture=kind)
                for tm,expected in [(2,b),(0,a),(1,dict(pos=[1,2,3],rot=[0,45,0],scale=[1.5,2,2.5]))]:
                    await req("seek",number=tm)
                    actual=await transform(oid)
                    assert all(near(actual[k],v) for k,v in expected.items()),(kind,tm,actual,expected)
                    passed("native_transform_interpolation",fixture=kind,time=tm,transform=actual)
                tid=ids["position"]
                await req("setTrackEnabled",trackId=tid,value=False)
                await update(oid,pos=[7,8,9])
                await req("seek",number=1.25)
                assert near((await transform(oid))["pos"],[7,8,9])
                await req("setTrackEnabled",trackId=tid,value=True)
                await req("seek",number=1.5)
                assert near((await transform(oid))["pos"],[1.5,3,4.5])
                passed("root_track_enable",fixture=kind)
                await req("moveKeyframe",trackId=tid,number=2,destination=3)
                await req("seek",number=1.51)
                await req("seek",number=1.5)
                assert near((await transform(oid))["pos"],[1,2,3])
                passed("root_key_move",fixture=kind)
                await req("deleteKeyframe",trackId=tid,number=3)
                last=await req("deleteKeyframe",trackId=tid,number=0)
                assert last["trackRemoved"] and last["remaining"]==0,last
                assert not any(t["trackId"]==tid for t in (await req("tracks"))["items"])
                tracks.remove(tid)
                passed("last_key_removes_track",fixture=kind)
                for model in ("rotation","scale"):
                    tid=ids[model]
                    await req("removeTrack",trackId=tid)
                    tracks.remove(tid)
                await req("seek",number=0)
                r=await raw(dict(type="delete",id=oid))
                assert r["type"]=="success",r
                object_ids.remove(oid)
                passed("root_fixture_cleanup",fixture=kind)
                await asyncio.sleep(.5)
            # Independently verify previously untested final-key removal on Camera FOV.
            t=await req("addCameraFovTrack")
            tid=t["trackId"];tracks.append(tid)
            await req("addKeyframe",trackId=tid,number=0)
            last=await req("deleteKeyframe",trackId=tid,number=0)
            assert last["trackRemoved"] and last["remaining"]==0,last
            tracks.remove(tid)
            passed("camera_fov_last_key_removal")
        finally:
            await req("open")
            await req("pause")
            current=(await req("tracks"))["items"]
            for t in current:
                if t["trackId"] in tracks:
                    await req("removeTrack",trackId=t["trackId"])
            for oid in object_ids:
                await raw(dict(type="delete",id=oid))
            await req("seek",number=initial["time"])
            if not initial["open"]: await req("close")
            final=await req("state")
            assert final["tracks"]==0 and final["open"]==initial["open"],final
            assert (await raw(dict(type="tree")))["data"]==initial_tree["data"]
            passed("restore_empty_scene")

if __name__=="__main__":
    asyncio.run(main())
