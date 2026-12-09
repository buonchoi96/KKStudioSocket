"""Native flat Timeline grouping and cross-track key selection/curve editing."""
import asyncio,json,math,time
import websockets
def near(a,b):return math.isclose(a,b,abs_tol=.02)
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="timeline",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def camera():
            r=await raw(type="camera",command="getview");assert r["type"]=="success",r;return r["fov"]
        async def fov(v):
            r=await raw(type="camera",command="setview",fov=v);assert r["type"]=="success",r
        async def pos(oid,v):
            r=await raw(type="update",command="transform",id=oid,pos=v);assert r["type"]=="success",r
        async def position(oid):
            r=await raw(type="tree",id=oid);return r["data"][0]["objectInfo"]["transform"]["pos"]
        initial=await req("state");assert initial["tracks"]==0 and not initial["playing"],initial
        saved=await camera();oid=None;old_filter=None
        try:
            await req("open")
            old_filter=await req("filterState")
            await req("setAll",value=True)
            await req("setSearch",search="")
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            await asyncio.sleep(.3)
            await req("selectObject",objectId=oid)
            end=time.monotonic()+4
            while (await req("state")).get("selectedObjectId")!=oid:
                assert time.monotonic()<end;await asyncio.sleep(.1)
            cam=(await req("addCameraFovTrack"))["trackId"]
            root=(await req("addObjectTransformTrack",objectId=oid,option="position"))["trackId"]
            for t,v,p in [(0,30,[0,0,0]),(2,50,[4,8,12])]:
                await fov(v);await pos(oid,p)
                await req("addKeyframe",trackId=cam,number=t)
                await req("addKeyframe",trackId=root,number=t)
            await req("selectKeyframesAcrossTracks",trackIds=[cam,cam],vector=[0,0],expect="invalid_value")
            await req("selectKeyframesAcrossTracks",trackIds=[cam,root],vector=[0,1],expect="keyframe_not_found")
            s=await req("selectKeyframesAcrossTracks",trackIds=[cam,root],vector=[0,0])
            assert s["total"]==2 and [k["trackId"] for k in s["items"]]==[cam,root],s
            assert [k["time"] for k in s["items"]]==[0,0]
            await req("applySelectedCurvePreset",trackIds=[root,cam],vector=[0,0],option="top",expect="selection_mismatch")
            passed("cross_track_native_selection_and_guard")
            for preset,factor in [("top",.4375),("bottom",.0625),("line",.25)]:
                s=await req("applySelectedCurvePreset",trackIds=[cam,root],vector=[0,0],option=preset)
                assert all(near(k["quarter"],factor) for k in s["items"]),s
                await req("seek",number=0);await req("seek",number=.5)
                c=await camera();p=await position(oid)
                assert near(c,30+20*factor) and all(near(x,y*factor) for x,y in zip(p,[4,8,12])),(c,p,s)
                passed("native_cross_track_curve",preset=preset,fov=c,position=p)
            await req("clearKeyframeSelection")
            await req("groupTracks",name="Socket Fixture Group",trackIds=[cam,cam],expect="invalid_value")
            g=await req("groupTracks",name="Socket Fixture Group",trackIds=[cam,root])
            assert g["name"]=="Socket Fixture Group" and g["trackIds"]==[cam,root] and g["expanded"],g
            key=dict(itemKey=g["itemKey"],name=g["name"])
            assert (await req("groups"))["items"]==[g]
            headers=(await req("headers",limit=200))["items"]
            assert any(h["kind"]=="group" and h["name"]==g["name"] for h in headers),headers
            passed("native_group_tracks",group=g)
            await req("renameGroup",**dict(key,itemKey="bad"),search="new",expect="group_not_found")
            g=await req("renameGroup",**key,search="Socket Renamed Group")
            key=dict(itemKey=g["itemKey"],name=g["name"])
            assert g["name"]=="Socket Renamed Group"
            assert any(h["kind"]=="group" and h["name"]==g["name"] for h in (await req("headers",limit=200))["items"])
            passed("native_group_rename")
            g=await req("setGroupExpanded",**key,value=False)
            assert not g["expanded"]
            assert not any(t["trackId"] in (cam,root) for t in (await req("visibleTracks",limit=200))["items"])
            g=await req("setGroupExpanded",**key,value=True);assert g["expanded"]
            assert {cam,root}.issubset({t["trackId"] for t in (await req("visibleTracks",limit=200))["items"]})
            passed("native_group_expand_collapse")
            await req("selectGroupTracks",**key)
            rows=(await req("tracks",limit=200))["items"]
            assert {x["trackId"] for x in rows if x["selected"]}=={cam,root},rows
            passed("native_group_selection")
            await req("setGroupEnabled",**key,value=False)
            assert all(not x["enabled"] for x in (await req("tracks"))["items"])
            await fov(65);await pos(oid,[9,9,9]);await req("seek",number=1)
            assert near(await camera(),65) and all(near(x,9) for x in await position(oid))
            await req("setGroupEnabled",**key,value=True)
            await req("seek",number=0);await req("seek",number=1)
            assert near(await camera(),40) and all(near(x,y) for x,y in zip(await position(oid),[2,4,6]))
            passed("native_group_enable_disable")
            assert (await req("ungroupTrack",**key,trackId=cam))["groupExists"]
            assert not (await req("ungroupTrack",**key,trackId=root))["groupExists"]
            assert (await req("groups"))["total"]==0
            assert (await req("tracks"))["total"]==2
            passed("native_group_ungroup_and_prune")
        finally:
            await req("open");await req("pause");await req("clearKeyframeSelection")
            for t in (await req("tracks",limit=200))["items"]:await req("removeTrack",trackId=t["trackId"])
            if oid is not None:
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await req("seek",number=initial["time"]);await fov(saved)
            assert (await req("state"))["tracks"]==0 and (await req("groups"))["total"]==0 and (await raw(type="tree"))["data"]==[]
            if old_filter is not None:
                await req("setSearch",search=old_filter["search"])
                await req("setAll",value=old_filter["all"])
            if not initial["open"]:await req("close")
            passed("group_cross_track_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
