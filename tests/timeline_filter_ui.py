"""Timeline native search, model rows and All toggle; no synthetic search index."""
import asyncio
import json
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="timeline",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def pages(action):
            result=await req(action,limit=31)
            items=list(result["items"])
            while result.get("nextOffset") is not None:
                result=await req(action,limit=31,offset=result["nextOffset"])
                items.extend(result["items"])
            assert len(items)==result["total"],(action,len(items),result["total"])
            return items
        async def select(oid):
            await req("selectObject",objectId=oid)
            deadline=time.monotonic()+5
            while (await req("filterState")).get("selectedObjectId")!=oid:
                assert time.monotonic()<deadline
                await asyncio.sleep(.1)
        initial=await req("state")
        assert not initial["playing"] and initial["tracks"]==0 and (await raw(type="tree"))["data"]==[],initial
        ids=[];tracks=[]
        await req("open")
        old=await req("filterState")
        try:
            await req("setSearch",search="")
            await req("setAll",value=False)
            headers=await pages("headers")
            assert any(h["kind"]=="owner" and h["name"]=="Timeline" and h["expanded"] for h in headers),headers
            passed("timeline_native_owner_headers",total=len(headers))
            for creation in [dict(command="folder",name="TimelineFilterFixture"),dict(command="item",group=0,category=0,itemId=1)]:
                r=await raw(type="add",**creation)
                assert r["type"]=="success",r
                oid=r["objectId"];ids.append(oid)
                await asyncio.sleep(.25)
                await select(oid)
                models=await pages("visibleModels")
                assert any(m["model"]=="guideObjectPos" and m["supported"] for m in models),models
                assert any(m["model"]=="cameraFOV" for m in models),models
                t=await req("addObjectTransformTrack",objectId=oid,option="position")
                tracks.append(t["trackId"])
                passed("timeline_selected_object_model_rows",objectId=oid,total=len(models))
            fov=await req("addCameraFovTrack")
            tracks.append(fov["trackId"])
            current=await pages("visibleTracks")
            assert {t["trackId"] for t in current}=={tracks[1],tracks[2]},current
            passed("timeline_selected_object_track_filter",visible=len(current))
            await req("setAll",value=True)
            current=await pages("visibleTracks")
            assert {t["trackId"] for t in current}==set(tracks),current
            passed("timeline_native_all_toggle",visible=len(current))
            for query in ("camera*fov","fov&camera"):
                state=await req("setSearch",search=query)
                assert state["search"]==query
                models=await pages("visibleModels")
                visible=await pages("visibleTracks")
                assert any(m["model"]=="cameraFOV" for m in models),models
                assert {t["trackId"] for t in visible}=={fov["trackId"]},visible
                passed("timeline_native_search_syntax",search=query,models=len(models),tracks=len(visible))
            await req("setSearch",search="camera*fov|position")
            visible=await pages("visibleTracks")
            assert {t["trackId"] for t in visible}==set(tracks),visible
            passed("timeline_native_or_search")
            await req("setSearch",search="__kkss_no_match__")
            assert (await req("visibleModels"))["total"]==0 and (await req("visibleTracks"))["total"]==0
            for query in ("a&b&c&d","a|b|c|d|e","***","x"*65):
                await req("setSearch",search=query,expect="invalid_search")
            assert (await req("filterState"))["search"]=="__kkss_no_match__"
            assert (await req("tracks"))["total"]==3
            passed("timeline_search_bounds_and_no_match")
            await req("setSearch",search="")
            await req("setAll",value=False)
            await select(ids[0])
            assert {t["trackId"] for t in await pages("visibleTracks")}=={tracks[0],tracks[2]}
            passed("timeline_filter_selection_switch")
        finally:
            await req("setSearch",search="")
            for tid in tracks: await req("removeTrack",trackId=tid)
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            await req("setSearch",search=old["search"])
            await req("setAll",value=old["all"])
            if not initial["open"]: await req("close")
            assert (await req("state"))["tracks"]==0 and (await raw(type="tree"))["data"]==[]
            passed("timeline_filter_fixture_cleanup")
if __name__=="__main__":
    asyncio.run(main())
