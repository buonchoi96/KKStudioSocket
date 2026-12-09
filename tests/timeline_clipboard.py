"""Native Timeline keyframe clipboard, exact cross-track copy/cut/paste and curve readback."""
import asyncio,json,math
import websockets

def near(a,b):return math.isclose(a,b,abs_tol=.002,rel_tol=1e-5)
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
        async def fov(v):
            r=await raw(type="camera",command="setview",fov=v);assert r["type"]=="success",r
        async def camera():
            r=await raw(type="camera",command="getview");assert r["type"]=="success",r;return r["fov"]
        async def pos(oid,v):
            r=await raw(type="update",command="transform",id=oid,pos=v);assert r["type"]=="success",r
        async def position(oid):
            r=await raw(type="tree",id=oid);return r["data"][0]["objectInfo"]["transform"]["pos"]
        async def rows(tid):return (await req("keyframes",trackId=tid,limit=100))["items"]
        initial=await req("state")
        assert initial["tracks"]==0 and not initial["playing"] and (await raw(type="tree"))["data"]==[],initial
        saved=await camera();oid=None
        try:
            await req("open")
            if initial["duration"]<10:await req("setDuration",number=10)
            clip=await req("keyframeClipboard")
            # A prior manual or deleted fixture clipboard can be explicitly cleared.
            clip=await req("clearKeyframeClipboard",itemKey=clip["itemKey"])
            assert clip["total"]==0 and not clip["writable"],clip
            await req("pasteKeyframes",itemKey=clip["itemKey"],number=0,expect="clipboard_empty")
            await req("copyKeyframes",trackIds=[],vector=[],itemKey=clip["itemKey"],expect="selection_mismatch")
            passed("native_empty_clipboard_and_clear")
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            await asyncio.sleep(.3)
            await req("selectObject",objectId=oid)
            for _ in range(40):
                if (await req("state")).get("selectedObjectId")==oid:break
                await asyncio.sleep(.1)
            cam=(await req("addCameraFovTrack"))["trackId"]
            root=(await req("addObjectTransformTrack",objectId=oid,option="position"))["trackId"]
            for t,v,p in [(0,30,[1,2,3]),(2,50,[5,6,7])]:
                await fov(v);await pos(oid,p)
                await req("addKeyframe",trackId=cam,number=t)
                await req("addKeyframe",trackId=root,number=t)
            ids=[cam,root,cam,root];times=[0,0,2,2]
            sel=await req("selectKeyframesAcrossTracks",trackIds=ids,vector=times)
            assert sel["total"]==4,sel
            sel=await req("applySelectedCurvePreset",trackIds=ids,vector=times,option="top")
            assert all(near(x["quarter"],.4375) for x in sel["items"]),sel
            await req("copyKeyframes",trackIds=ids,vector=times,itemKey="stale",expect="selection_mismatch")
            await req("copyKeyframes",trackIds=list(reversed(ids)),vector=times,itemKey=clip["itemKey"],expect="selection_mismatch")
            copied=await req("copyKeyframes",trackIds=ids,vector=times,itemKey=clip["itemKey"])
            assert copied["total"]==4 and copied["writable"],copied
            assert copied["itemKey"]!=clip["itemKey"] and await req("keyframeClipboard")==copied
            assert [x["trackId"] for x in copied["items"]]==ids and [x["time"] for x in copied["items"]]==times
            assert [x["value"] for x in copied["items"]]==[30,[1,2,3],50,[5,6,7]],copied
            assert all(near(x["quarter"],.4375) for x in copied["items"]),copied
            assert len(await rows(cam))==2 and len(await rows(root))==2
            passed("native_cross_track_clipboard_copy",items=copied["items"])
            await req("seek",number=0)
            await req("pasteKeyframes",itemKey=copied["itemKey"],number=0,expect="keyframe_exists")
            await req("pasteKeyframes",itemKey=copied["itemKey"],number=1,expect="selection_mismatch")
            dur=(await req("state"))["duration"]
            await req("seek",number=dur-1)
            await req("pasteKeyframes",itemKey=copied["itemKey"],number=dur-1,expect="invalid_value")
            assert len(await rows(cam))==2 and len(await rows(root))==2
            passed("native_clipboard_collision_and_duration_guards")
            await req("seek",number=4)
            pasted=await req("pasteKeyframes",itemKey=copied["itemKey"],number=4)
            assert [x["time"] for x in pasted["items"]]==[4,4,6,6],pasted
            assert all(near(x["quarter"],.4375) for x in pasted["items"]),pasted
            for tid,values in [(cam,[30,50,30,50]),(root,[[1,2,3],[5,6,7],[1,2,3],[5,6,7]])]:
                r=await rows(tid);assert [x["time"] for x in r]==[0,2,4,6] and [x["value"] for x in r]==values,r
            await req("seek",number=4);await req("seek",number=4.5)
            cv=await camera();pv=await position(oid)
            assert near(cv,38.75) and all(near(x,y) for x,y in zip(pv,[2.75,3.75,4.75])),(cv,pv)
            passed("native_clipboard_paste_interpolation",fov=cv,position=pv)
            # Native copy constructor clones curves. Changing the source must not alter copies.
            await req("selectKeyframesAcrossTracks",trackIds=ids,vector=times)
            await req("applySelectedCurvePreset",trackIds=ids,vector=times,option="bottom")
            assert all(near(x["quarter"],.4375) for x in (await req("keyframeClipboard"))["items"])
            await req("seek",number=0);await req("seek",number=.5)
            assert near(await camera(),31.25)
            await req("seek",number=4);await req("seek",number=4.5)
            assert near(await camera(),38.75)
            passed("native_clipboard_independent_curve_clone")
            # Cut the pasted keys, retaining original parent tracks.
            await req("selectKeyframesAcrossTracks",trackIds=ids,vector=[4,4,6,6])
            await req("cutKeyframes",trackIds=ids,vector=[4,4,6,6],itemKey=copied["itemKey"],expect="confirmation_required")
            cut=await req("cutKeyframes",trackIds=ids,vector=[4,4,6,6],itemKey=copied["itemKey"],value=True)
            assert cut["total"]==4 and cut["itemKey"]!=copied["itemKey"],cut
            assert (await req("selectedKeyframes"))["total"]==0
            assert [x["time"] for x in await rows(cam)]==[0,2] and [x["time"] for x in await rows(root)]==[0,2]
            await req("pasteKeyframes",itemKey=copied["itemKey"],number=4,expect="selection_mismatch")
            await req("seek",number=6)
            p=await req("pasteKeyframes",itemKey=cut["itemKey"],number=6)
            assert [x["time"] for x in p["items"]]==[6,6,8,8],p
            await req("seek",number=6.5)
            assert near(await camera(),38.75) and all(near(x,y) for x,y in zip(await position(oid),[2.75,3.75,4.75]))
            passed("native_cross_track_cut_paste",keys=p["items"])
            # Cut all remaining keys: native false removeInterpolables keeps empty tracks.
            allids=[cam]*4+[root]*4;allt=[0,2,6,8]*2
            await req("selectKeyframesAcrossTracks",trackIds=allids,vector=allt)
            cutall=await req("cutKeyframes",trackIds=allids,vector=allt,itemKey=cut["itemKey"],value=True)
            assert cutall["total"]==8 and cutall["writable"] and (await req("tracks"))["total"]==2,cutall
            assert not await rows(cam) and not await rows(root)
            await req("seek",number=0)
            pasted=await req("pasteKeyframes",itemKey=cutall["itemKey"],number=0)
            assert pasted["total"]==8 and len(await rows(cam))==4 and len(await rows(root))==4
            passed("native_cut_last_keys_retains_tracks")
            await req("clearKeyframeSelection")
            await req("removeTrack",trackId=root)
            stale=await req("keyframeClipboard")
            assert not stale["writable"] and any(not x["writable"] for x in stale["items"]),stale
            await req("pasteKeyframes",itemKey=stale["itemKey"],number=0,expect="track_not_found")
            await req("clearKeyframeClipboard",itemKey="wrong",expect="selection_mismatch")
            assert (await req("clearKeyframeClipboard",itemKey=stale["itemKey"]))["total"]==0
            passed("native_clipboard_stale_parent_guard")
        finally:
            await req("open");await req("pause");await req("clearKeyframeSelection")
            clip=await req("keyframeClipboard");await req("clearKeyframeClipboard",itemKey=clip["itemKey"])
            for t in (await req("tracks",limit=200))["items"]:await req("removeTrack",trackId=t["trackId"])
            if oid is not None:
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await req("setDuration",number=initial["duration"])
            await req("seek",number=initial["time"]);await fov(saved)
            assert (await req("state"))["tracks"]==0 and (await raw(type="tree"))["data"]==[]
            if not initial["open"]:await req("close")
            passed("native_clipboard_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
