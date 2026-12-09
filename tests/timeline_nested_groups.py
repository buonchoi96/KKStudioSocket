"""Native hierarchy, reparenting, recursive selection/enable and sibling order."""
import asyncio,json,math
import websockets

def near(a,b):return math.isclose(a,b,abs_tol=.01,rel_tol=1e-5)
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="timeline",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def tree():return (await req("groupTree",limit=200))["items"]
        async def group_row(key):return next(x for x in await tree() if x["kind"]=="group" and x["itemKey"]==key)
        async def track_row(tid):return next(x for x in await tree() if x.get("trackId")==tid)
        async def fov(v):
            r=await raw(type="camera",command="setview",fov=v);assert r["type"]=="success",r
        async def camera():
            r=await raw(type="camera",command="getview");return r["fov"]
        async def transform(oid,p,rot,scale):
            r=await raw(type="update",command="transform",id=oid,pos=p,rot=rot,scale=scale);assert r["type"]=="success",r
        async def actual(oid):
            return (await raw(type="tree",id=oid))["data"][0]["objectInfo"]["transform"]
        initial=await req("state")
        assert initial["tracks"]==0 and not initial["playing"] and (await raw(type="tree"))["data"]==[]
        saved=await camera();old_filter=None;oid=None
        try:
            await req("open");old_filter=await req("filterState")
            await req("setAll",value=True);await req("setSearch",search="")
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            await asyncio.sleep(.3);await req("selectObject",objectId=oid)
            for _ in range(40):
                if (await req("state")).get("selectedObjectId")==oid:break
                await asyncio.sleep(.1)
            cam=(await req("addCameraFovTrack"))["trackId"]
            p=(await req("addObjectTransformTrack",objectId=oid,option="position"))["trackId"]
            rot=(await req("addObjectTransformTrack",objectId=oid,option="rotation"))["trackId"]
            scale=(await req("addObjectTransformTrack",objectId=oid,option="scale"))["trackId"]
            ids=[cam,p,rot,scale]
            for t,v,pp,rr,ss in [(0,30,[0,0,0],[0,0,0],[1,1,1]),(2,50,[4,8,12],[0,40,0],[3,3,3])]:
                await fov(v);await transform(oid,pp,rr,ss)
                for tid in ids:await req("addKeyframe",trackId=tid,number=t)
            g=await req("groupTracks",name="Fixture Parent",trackIds=ids)
            parent=g["itemKey"];pk=dict(itemKey=parent,name=g["name"])
            await req("nestTracks",**pk,search="Fixture Parent",trackIds=[p,rot],expect="invalid_value")
            child=await req("nestTracks",**pk,search="Fixture Transform",trackIds=[p,rot])
            ck=dict(itemKey=child["itemKey"],name=child["name"]);c=child["itemKey"]
            rows=await tree();assert len(rows)==6,rows
            assert (await group_row(c))["parentKey"]==parent and (await group_row(c))["depth"]==1
            for tid in (p,rot):
                row=await track_row(tid);assert row["depth"]==2 and row["parentKey"]==c,row
            assert (await req("groups"))["items"][0]["nestedGroups"]==1
            await req("nestTracks",**pk,search="Invalid nested",trackIds=[cam,p],expect="selection_mismatch")
            page=await req("groupTree",offset=1,limit=2);assert page["total"]==6 and len(page["items"])==2 and page["nextOffset"]==3
            passed("native_nested_group_creation",rows=rows)
            await req("renameGroup",**ck,search="Fixture Nested Renamed")
            ck["name"]="Fixture Nested Renamed"
            assert (await group_row(c))["name"]==ck["name"]
            await req("setGroupExpanded",**ck,value=False)
            visible={x["trackId"] for x in (await req("visibleTracks",limit=200))["items"]}
            assert visible=={cam,scale},visible
            await req("setGroupExpanded",**ck,value=True)
            await req("setGroupExpanded",**pk,value=False)
            assert not (await req("visibleTracks",limit=200))["items"]
            await req("setGroupExpanded",**pk,value=True)
            assert {x["trackId"] for x in (await req("visibleTracks",limit=200))["items"]}==set(ids)
            passed("native_nested_rename_and_expansion")
            await req("selectGroupTracks",**pk)
            assert {x["trackId"] for x in (await req("tracks"))["items"] if x["selected"]}==set(ids)
            await req("selectGroupTracks",**ck)
            assert {x["trackId"] for x in (await req("tracks"))["items"] if x["selected"]}=={p,rot}
            passed("native_nested_recursive_selection")
            await req("setGroupEnabled",**pk,value=False)
            assert all(not x["enabled"] for x in (await req("tracks"))["items"])
            await fov(65);await transform(oid,[9,9,9],[0,90,0],[4,4,4]);await req("seek",number=1)
            assert near(await camera(),65) and all(near(x,9) for x in (await actual(oid))["pos"])
            await req("setGroupEnabled",**pk,value=True)
            await req("seek",number=0);await req("seek",number=1)
            a=await actual(oid)
            assert near(await camera(),40) and all(near(x,y) for x,y in zip(a["pos"],[2,4,6])) and near(a["rot"][1],20) and all(near(x,2) for x in a["scale"]),a
            passed("native_recursive_group_enable_disable",transform=a)
            r=await group_row(c)
            await req("moveGroup",**ck,row=r["row"]+1,option="up",expect="selection_mismatch")
            r2=await req("moveGroup",**ck,row=r["row"],option="up");assert r2["row"]==r["row"]-1
            r3=await req("moveGroup",**ck,row=r2["row"],option="down");assert r3["row"]==r["row"]
            passed("native_group_sibling_order")
            r=await track_row(p)
            await req("moveGroupTrack",**ck,trackId=p,row=r["row"],option="up",expect="history_boundary")
            r2=await req("moveGroupTrack",**ck,trackId=p,row=r["row"],option="down")
            assert r2["row"]==1 and (await track_row(rot))["row"]==0
            r3=await req("moveGroupTrack",**ck,trackId=p,row=1,option="up");assert r3["row"]==0
            passed("native_nested_track_sibling_order")
            pr=await group_row(parent)
            await req("reparentGroup",**pk,row=pr["row"],option=c,search=ck["name"],expect="invalid_value")
            r=await group_row(c)
            moved=await req("reparentGroup",**ck,row=r["row"],option="root")
            assert moved["depth"]==0 and moved["parentKey"]=="root" and (await req("groups"))["total"]==2,moved
            moved=await req("reparentGroup",**ck,row=moved["row"],option=parent,search=pk["name"])
            assert moved["depth"]==1 and moved["parentKey"]==parent
            passed("native_group_reparent_and_cycle_guard")
            r=await track_row(scale)
            moved=await req("reparentTrack",**pk,trackId=scale,row=r["row"],option=c,search=ck["name"])
            assert moved["depth"]==2 and moved["parentKey"]==c
            r=await track_row(scale)
            moved=await req("reparentTrack",**ck,trackId=scale,row=r["row"],option="root")
            assert moved["depth"]==0 and moved["parentKey"]=="root"
            moved=await req("reparentTrack",itemKey="root",trackId=scale,row=moved["row"],option=parent,search=pk["name"])
            assert moved["parentKey"]==parent
            passed("native_track_reparent_root_nested")
            for tid in (p,rot):
                r=await track_row(tid)
                moved=await req("reparentTrack",**ck,trackId=tid,row=r["row"],option=parent,search=pk["name"])
                assert moved["parentKey"]==parent
            rows=await tree()
            assert len(rows)==5 and not any(x.get("itemKey")==c for x in rows),rows
            assert (await req("groups"))["items"][0]["nestedGroups"]==0
            passed("native_nested_empty_group_prune")
        finally:
            await req("open");await req("pause");await req("clearKeyframeSelection")
            for t in (await req("tracks",limit=200))["items"]:await req("removeTrack",trackId=t["trackId"])
            if oid is not None:
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await req("seek",number=initial["time"]);await fov(saved)
            assert (await req("state"))["tracks"]==0 and not await tree() and (await raw(type="tree"))["data"]==[]
            if old_filter is not None:
                await req("setSearch",search=old_filter["search"]);await req("setAll",value=old_filter["all"])
            if not initial["open"]:await req("close")
            passed("native_nested_group_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
