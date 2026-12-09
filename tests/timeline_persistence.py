"""Native Timeline extended-save round trip of nested groups, track aliases/colors and curves."""
import asyncio,json,math,time
import websockets

def near(a,b):return math.isclose(a,b,abs_tol=.015,rel_tol=1e-5)
def vec(a,b):return len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="timeline",**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def fov(v):
            r=await raw(type="camera",command="setview",fov=v);assert r["type"]=="success",r
        async def camera():
            return (await raw(type="camera",command="getview"))["fov"]
        async def transform(oid,p,scale):
            r=await raw(type="update",command="transform",id=oid,pos=p,scale=scale);assert r["type"]=="success",r
        async def actual(oid):
            return (await raw(type="tree",id=oid))["data"][0]["objectInfo"]["transform"]
        async def track_rows():return (await req("tracks",limit=100))["items"]
        async def until(fn,check):
            end=time.monotonic()+15
            while True:
                s=await fn()
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.2)
        async def alias_color(tid,alias,color):
            r=await req("trackAppearance",trackId=tid)
            r=await req("setTrackAlias",trackId=tid,row=r["row"],name=r["name"],search=alias)
            return await req("setTrackColor",trackId=tid,row=r["row"],name=r["name"],vector=color)
        initial=await req("state")
        assert initial["tracks"]==0 and not initial["playing"] and (await raw(type="tree"))["data"]==[]
        saved=await camera();oid=None;old_filter=None
        try:
            await req("open");old_filter=await req("filterState")
            await req("setAll",value=True);await req("setSearch",search="")
            await req("setDuration",number=6)
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            await asyncio.sleep(.3);await req("selectObject",objectId=oid)
            await until(lambda:req("state"),lambda s:s.get("selectedObjectId")==oid)
            cam=(await req("addCameraFovTrack"))["trackId"]
            p=(await req("addObjectTransformTrack",objectId=oid,option="position"))["trackId"]
            scale=(await req("addObjectTransformTrack",objectId=oid,option="scale"))["trackId"]
            ids=[cam,p,scale]
            for t,v,pp,ss in [(0,30,[1,2,3],[1,1,1]),(4,70,[9,10,11],[3,3,3])]:
                await fov(v);await transform(oid,pp,ss)
                for tid in ids:await req("addKeyframe",trackId=tid,number=t)
            await req("selectKeyframesAcrossTracks",trackIds=ids,vector=[0,0,0])
            await req("applySelectedCurvePreset",trackIds=ids,vector=[0,0,0],option="top")
            await req("clearKeyframeSelection")
            expected=[("Fixture FOV",[.2,.4,.6]),("Fixture Position",[.7,.2,.3]),("Fixture Scale",[.1,.8,.4])]
            for tid,(a,c) in zip(ids,expected):await alias_color(tid,a,c)
            g=await req("groupTracks",name="Fixture Persist Parent",trackIds=ids)
            await req("nestTracks",itemKey=g["itemKey"],name=g["name"],search="Fixture Persist Nested",trackIds=[p,scale])
            await req("seek",number=1)
            before=await actual(oid)
            assert near(await camera(),47.5) and vec(before["pos"],[4.5,5.5,6.5]) and vec(before["scale"],[1.875]*3),before
            slot=await req("save",adapter="sceneFixture",objectId=oid)
            assert slot["bytes"]>0 and len(slot["sha256"])==64,slot
            # Force in-memory state to differ from the persisted scene before loading.
            for tid in ids:await req("removeTrack",trackId=tid)
            await req("setDuration",number=9)
            await transform(oid,[99,99,99],[4,4,4]);await fov(90)
            assert (await req("state"))["tracks"]==0
            result=await req("load",adapter="sceneFixture",objectId=oid,option=slot["slot"])
            assert result["objectCount"]==1
            await asyncio.sleep(1.5)
            t=(await raw(type="tree"))["data"]
            assert len(t)==1,t;oid=t[0]["objectInfo"]["id"]
            await req("open");await req("setAll",value=True);await req("setSearch",search="")
            rows=await until(track_rows,lambda r:len(r)==3)
            models={x["model"]:x for x in rows}
            assert set(models)=={"cameraFOV","guideObjectPos","guideObjectScale"},rows
            ids=[models[k]["trackId"] for k in ["cameraFOV","guideObjectPos","guideObjectScale"]]
            assert all(models[k]["objectId"]==oid for k in ["guideObjectPos","guideObjectScale"]),rows
            s=await req("state");assert near(s["duration"],6),s
            passed("native_timeline_scene_track_binding_persistence",models=rows,duration=s["duration"])
            hierarchy=(await req("groupTree",limit=100))["items"]
            parent=next(x for x in hierarchy if x["name"]=="Fixture Persist Parent")
            nested=next(x for x in hierarchy if x["name"]=="Fixture Persist Nested")
            assert len(hierarchy)==5 and parent["depth"]==0 and nested["parentKey"]==parent["itemKey"],hierarchy
            assert next(x for x in hierarchy if x.get("trackId")==ids[0])["parentKey"]==parent["itemKey"]
            assert {x["trackId"] for x in hierarchy if x["parentKey"]==nested["itemKey"]}==set(ids[1:])
            passed("native_timeline_nested_group_persistence",hierarchy=hierarchy)
            for gr in (parent,nested):await req("setGroupExpanded",itemKey=gr["itemKey"],name=gr["name"],value=True)
            for tid,(a,c) in zip(ids,expected):
                r=await req("trackAppearance",trackId=tid)
                assert r["name"]==a and r["alias"]==a and vec(r["color"],c+[1]) and vec(r["background"],c+[1]),r
            passed("native_timeline_alias_color_persistence")
            for tid in ids:
                k=(await req("keyframes",trackId=tid))["items"];assert [x["time"] for x in k]==[0,4],k
            sel=await req("selectKeyframesAcrossTracks",trackIds=ids,vector=[0,0,0])
            assert all(near(x["quarter"],.4375) for x in sel["items"]),sel
            await req("clearKeyframeSelection")
            await req("seek",number=0);await req("seek",number=1)
            a=await actual(oid)
            assert near(await camera(),47.5) and vec(a["pos"],[4.5,5.5,6.5]) and vec(a["scale"],[1.875]*3),a
            passed("native_timeline_curve_and_interpolation_persistence",fov=await camera(),transform=a)
            for tid in ids:await req("removeTrack",trackId=tid)
            assert (await req("state"))["tracks"]==0 and (await req("groupTree"))["total"]==0
            empty=await req("save",adapter="sceneFixture",objectId=oid)
            await req("load",adapter="sceneFixture",objectId=oid,option=empty["slot"])
            await asyncio.sleep(1.5)
            assert (await req("state"))["tracks"]==0 and (await req("groupTree"))["total"]==0
            passed("native_timeline_empty_group_reset_persistence")
        finally:
            await req("open");await req("pause");await req("clearKeyframeSelection")
            for t in await track_rows():await req("removeTrack",trackId=t["trackId"])
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"]);assert r["type"]=="success",r
            await req("setDuration",number=initial["duration"]);await req("seek",number=initial["time"]);await fov(saved)
            assert (await req("state"))["tracks"]==0 and (await raw(type="tree"))["data"]==[]
            if old_filter is not None:
                await req("setSearch",search=old_filter["search"]);await req("setAll",value=old_filter["all"])
            if not initial["open"]:await req("close")
            passed("native_timeline_persistence_cleanup")
if __name__=="__main__":asyncio.run(main())
