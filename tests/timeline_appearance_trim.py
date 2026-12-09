"""Native track display properties and confirmed full-track trim with independent sampling."""
import asyncio,json,math
import websockets

def near(a,b):return math.isclose(a,b,abs_tol=.015,rel_tol=1e-5)
def vec(a,b):return len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="timeline",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def fov(v):
            r=await raw(type="camera",command="setview",fov=v);assert r["type"]=="success",r
        async def camera():
            r=await raw(type="camera",command="getview");return r["fov"]
        async def pos(oid,v):
            r=await raw(type="update",command="transform",id=oid,pos=v);assert r["type"]=="success",r
        async def position(oid):
            return (await raw(type="tree",id=oid))["data"][0]["objectInfo"]["transform"]["pos"]
        async def keys(tid):return (await req("keyframes",trackId=tid))["items"]
        async def read(tid):return await req("trackAppearance",trackId=tid)
        async def appearance(action,tid,**kwargs):
            r=await read(tid);return await req(action,trackId=tid,row=r["row"],name=r["name"],**kwargs)
        initial=await req("state")
        assert initial["tracks"]==0 and not initial["playing"] and (await raw(type="tree"))["data"]==[]
        saved=await camera();oid=None;old_filter=None
        try:
            await req("open");old_filter=await req("filterState")
            await req("setAll",value=True);await req("setSearch",search="")
            await req("setDuration",number=8)
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            await asyncio.sleep(.3);await req("selectObject",objectId=oid)
            for _ in range(40):
                if (await req("state")).get("selectedObjectId")==oid:break
                await asyncio.sleep(.1)
            cam=(await req("addCameraFovTrack"))["trackId"]
            root=(await req("addObjectTransformTrack",objectId=oid,option="position"))["trackId"]
            ids=[cam,root]
            for tid in ids:
                orig=await read(tid)
                assert orig["alias"]=="" and vec(orig["color"],[1,1,1,1]),orig
                await req("setTrackAlias",trackId=tid,row=orig["row"],name="stale",search="bad",expect="selection_mismatch")
                await appearance("setTrackAlias",tid,search=" bad ",expect="invalid_value")
                alias="Fixture Camera" if tid==cam else "Fixture Position"
                r=await appearance("setTrackAlias",tid,search=alias)
                assert r["alias"]==alias and r["name"]==alias,r
                assert any(x["trackId"]==tid and x["name"]==alias for x in (await req("visibleTracks"))["items"])
                assert (await read(tid))==r
                passed("native_track_alias",trackId=tid,alias=alias)
                await appearance("setTrackColor",tid,vector=[1.2,0,0],expect="invalid_value")
                r=await appearance("setTrackColor",tid,vector=[.2,.4,.8])
                assert vec(r["color"],[.2,.4,.8,1]) and vec(r["background"],[.2,.4,.8,1]) and vec(r["grid"],[.2,.4,.8,.825]),r
                passed("native_track_color",trackId=tid,state=r)
                r=await appearance("resetTrackColor",tid)
                assert vec(r["background"],[1,1,1,1]) and vec(r["grid"],[1,1,1,.825]),r
                r=await appearance("setTrackAlias",tid,search="")
                assert r["alias"]=="" and r["name"]==orig["name"],r
                passed("native_track_appearance_reset",trackId=tid)
            for t,v,p in [(0,30,[0,0,0]),(2,50,[4,8,12]),(4,70,[8,16,24]),(6,90,[12,24,36])]:
                await fov(v);await pos(oid,p)
                for tid in ids:await req("addKeyframe",trackId=tid,number=t)
            allids=[cam]*4+[root]*4;allt=[0,2,4,6]*2
            await req("selectKeyframesAcrossTracks",trackIds=allids,vector=allt)
            await req("applySelectedCurvePreset",trackIds=allids,vector=allt,option="line")
            s=await req("clearTrimRange");assert not s["hasRange"] and not s["overlayVisible"],s
            await req("trimPlan",expect="control_disabled")
            await req("setTrimRange",vector=[5,1],expect="invalid_value")
            await req("setTrimRange",vector=[0,9],expect="invalid_value")
            s=await req("setTrimRange",vector=[1,5])
            assert s["available"] and s["hasRange"] and s["overlayVisible"] and s["width"]>0 and s["start"]==1 and s["end"]==5,s
            passed("native_trim_range_overlay",state=s)
            await req("seek",number=1.5)
            await req("setTrimEdge",option="start",number=1,expect="selection_mismatch")
            s=await req("setTrimEdge",option="start",number=1.5)
            assert s["start"]==1.5 and s["end"]==5,s
            await req("seek",number=4.5);s=await req("setTrimEdge",option="end",number=4.5)
            assert s["start"]==1.5 and s["end"]==4.5,s
            passed("native_trim_cursor_edges")
            await req("selectKeyframesAcrossTracks",trackIds=[cam,root],vector=[2,4])
            await req("trimFromSelection",trackIds=[root,cam],vector=[2,4],expect="selection_mismatch")
            s=await req("trimFromSelection",trackIds=[cam,root],vector=[2,4])
            assert s["start"]==2 and s["end"]==4,s
            passed("native_trim_from_selected_keys")
            await req("setTrimRange",vector=[1,5])
            plan=await req("trimPlan")
            assert plan["removed"]==4 and plan["added"]==4 and all(x["resultTimes"]==[1,2,4,5] for x in plan["tracks"]),plan
            ordered=[x["trackId"] for x in plan["tracks"]]
            await req("executeTrim",itemKey=plan["itemKey"],trackIds=ordered,option="keepTimes",expect="confirmation_required")
            await req("executeTrim",itemKey=plan["itemKey"],trackIds=list(reversed(ordered)),option="keepTimes",value=True,expect="selection_mismatch")
            await req("setTrackEnabled",trackId=root,value=False)
            await req("trimPlan",expect="unsupported_track")
            await req("setTrackEnabled",trackId=root,value=True)
            # Change a retained source curve, and require a fresh plan.
            await req("selectKeyframesAcrossTracks",trackIds=[cam,root],vector=[2,2])
            await req("applySelectedCurvePreset",trackIds=[cam,root],vector=[2,2],option="top")
            await req("executeTrim",itemKey=plan["itemKey"],trackIds=ordered,option="keepTimes",value=True,expect="selection_mismatch")
            await req("applySelectedCurvePreset",trackIds=[cam,root],vector=[2,2],option="line")
            plan=await req("trimPlan")
            assert plan["removed"]==4 and plan["added"]==4
            passed("native_trim_plan_and_confirmation",plan=plan)
            async def sample(t):
                await req("seek",number=t)
                return await camera(),await position(oid)
            expected={t:await sample(t) for t in [1,1.5,2,3,4,4.5,5]}
            assert near(expected[1][0],40) and near(expected[5][0],80),expected
            r=await req("executeTrim",itemKey=plan["itemKey"],trackIds=ordered,option="keepTimes",value=True)
            assert r["removed"]==4 and r["added"]==4 and r["duration"]==8,r
            assert not (await req("trimState"))["hasRange"]
            for tid in ids:assert [k["time"] for k in await keys(tid)]==[1,2,4,5]
            for t in expected:
                actual=await sample(t)
                assert near(actual[0],expected[t][0]) and vec(actual[1],expected[t][1]),(t,actual,expected[t])
            passed("native_trim_keep_times_and_boundary_samples",samples=expected)
            await req("setTrimRange",vector=[2,4]);plan=await req("trimPlan")
            assert plan["removed"]==4 and plan["added"]==0
            r=await req("executeTrim",itemKey=plan["itemKey"],trackIds=ordered,option="moveToStart",value=True)
            assert r["duration"]==2 and r["removed"]==4 and r["added"]==0,r
            for tid in ids:assert [k["time"] for k in await keys(tid)]==[0,2]
            for t in [0,1,2]:
                actual=await sample(t)
                assert near(actual[0],expected[t+2][0]) and vec(actual[1],expected[t+2][1]),(t,actual,expected[t+2])
            passed("native_trim_move_to_start_and_duration")
        finally:
            await req("open");await req("pause");await req("clearTrimRange");await req("clearKeyframeSelection")
            for t in (await req("tracks",limit=200))["items"]:await req("removeTrack",trackId=t["trackId"])
            if oid is not None:
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await req("setDuration",number=initial["duration"]);await req("seek",number=initial["time"]);await fov(saved)
            assert (await req("state"))["tracks"]==0 and (await raw(type="tree"))["data"]==[]
            if old_filter is not None:
                await req("setSearch",search=old_filter["search"]);await req("setAll",value=old_filter["all"])
            if not initial["open"]:await req("close")
            passed("native_trim_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
