"""Native single-files panel and new-file save with a disposable folder fixture."""
import asyncio
import hashlib
import json
import os
import math
import pathlib
import sys
import time
import uuid
import xml.etree.ElementTree as ET
import websockets


async def main():
    root=pathlib.Path(sys.argv[1])
    name="KKSS_"+uuid.uuid4().hex
    target=root/(name+".xml")
    root_existed=root.exists()
    parent_existed=root.parent.exists()
    before={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in root.glob("*.xml")} if root_existed else {}
    assert not target.exists()
    owned=False
    oid=None
    tid=None
    other=None
    loaded_id=None
    extra_files=[]
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="timeline",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        initial=await req("state")
        assert initial["tracks"]==0 and not initial["playing"] and (await raw(type="tree"))["data"]==[],initial
        await req("open")
        start=await req("singleFilesState",limit=100)
        assert start["name"]=="" and start["directoryExists"]==root_existed,start
        try:
            opened=await req("setSingleFilesVisible",value=True,limit=100)
            assert opened["open"] and opened["total"]==len(before),opened
            closed=await req("setSingleFilesVisible",value=False)
            assert not closed["open"],closed
            await req("setSingleFileName",name=name,expect="control_disabled")
            await req("setSingleFilesVisible",value=True)
            for invalid in ("../outside","CON","bad.xml","a/b"):
                await req("setSingleFileName",name=invalid,expect="invalid_value")
            assert (await req("singleFilesState"))["name"]==start["name"]
            await req("setSingleFileName",name=name)
            await req("saveSingleTrackFile",name=name,expect="unsupported_object")
            passed("timeline_single_files_panel_and_name_guards",opened=True,invalidNames=4)
            added=await raw(type="add",command="folder",name="SingleFilesFixture")
            assert added["type"]=="success",added
            oid=added["objectId"]
            await req("selectObject",objectId=oid)
            end=time.monotonic()+6
            while (await req("state"))["selectedObjectId"]!=oid:
                assert time.monotonic()<end
                await asyncio.sleep(.1)
            tid=(await req("addObjectTransformTrack",objectId=oid,option="position"))["trackId"]
            await req("saveSingleTrackFile",name=name,objectId=oid,expect="unsupported_track")
            for t,p in ((0,[1,2,3]),(2,[4,5,6])):
                updated=await raw(type="update",command="transform",id=oid,pos=p)
                assert updated["type"]=="success",updated
                await req("addKeyframe",trackId=tid,number=t)
            # Only this unique file is eligible for cleanup, even on assertion failure.
            assert not target.exists()
            owned=True
            saved=await req("saveSingleTrackFile",name=name,objectId=oid,limit=100)
            assert target.is_file() and saved["total"]==len(before)+1,saved
            assert any(r["name"]==name and r["selected"] for r in saved["items"]),saved
            data=target.read_bytes()
            xml=ET.fromstring(data)
            tracks=xml.findall(".//interpolable")
            assert xml.tag=="root" and len(tracks)==1 and tracks[0].attrib["owner"]=="Timeline" and tracks[0].attrib["id"]=="guideObjectPos",data
            keys=tracks[0].findall("keyframe")
            assert [float(k.attrib["time"]) for k in keys]==[0,2],data
            passed("timeline_single_file_native_save",trackModel=tracks[0].attrib["id"],times=[0,2],bytes=len(data),sha256=hashlib.sha256(data).hexdigest())
            await req("saveSingleTrackFile",name=name,objectId=oid,expect="file_exists")
            assert target.read_bytes()==data
            cleared=await req("setSingleFileName",name="",limit=100)
            assert not any(r["name"]==name and r["selected"] for r in cleared["items"]),cleared
            selected=await req("setSingleFileName",name=name,limit=100)
            assert any(r["name"]==name and r["selected"] for r in selected["items"]),selected
            passed("timeline_single_file_selection_no_overwrite",selected=True,unchanged=True)
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_SINGLE_LOAD")=="1":
                values=[[float(k.attrib["value"+axis]) for axis in "XYZ"] for k in keys]
                assert values==[[1,2,3],[4,5,6]],(values,data)
                assert tracks[0].attrib["guideObjectPath"]=="",data
                passed("timeline_single_file_xml_numeric_values",times=[0,2],values=values)
                await req("loadSinglePositionTrackFile",name=name,objectId=oid,expect="track_exists")
                added=await raw(type="add",command="folder",name="SingleFileLoadFixture")
                assert added["type"]=="success",added
                other=added["objectId"]
                await req("selectObject",objectId=other)
                end=time.monotonic()+6
                while (await req("state"))["selectedObjectId"]!=other:
                    assert time.monotonic()<end
                    await asyncio.sleep(.1)
                await req("setSingleFileName",name="NotOwned")
                await req("loadSinglePositionTrackFile",name="NotOwned",objectId=other,expect="unsupported_file")
                await req("setSingleFileName",name=name)
                try:
                    target.write_bytes(data+b" ")
                    await req("loadSinglePositionTrackFile",name=name,objectId=other,expect="file_changed")
                finally:target.write_bytes(data)
                assert (await req("state"))["tracks"]==1
                loaded=await req("loadSinglePositionTrackFile",name=name,objectId=other)
                loaded_id=loaded["trackId"]
                assert loaded["objectId"]==other and loaded["model"]=="guideObjectPos" and loaded["keyframes"]==2 and loaded["writable"],loaded
                actual=(await req("keyframes",trackId=loaded_id))["items"]
                source=(await req("keyframes",trackId=tid))["items"]
                assert [k["time"] for k in actual]==[0,2] and [k["value"] for k in actual]==values,actual
                assert [k["value"] for k in source]==values and (await req("state"))["tracks"]==2,source
                await req("loadSinglePositionTrackFile",name=name,objectId=other,expect="track_exists")
                assert target.read_bytes()==data
                passed("timeline_single_file_native_reader_remap",values=values,distinctTracks=2,sourcePreserved=True,fileUnchanged=True)
                if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_SINGLE_TRANSFORMS")=="1":
                    def close_values(a,b):
                        return len(a)==len(b) and all(math.isclose(x,y,abs_tol=1e-5) for x,y in zip(a,b))
                    for option,model,prop,inputs,expected in (
                        ("scale","guideObjectScale","scale",[[1,2,3],[2,3,4]],[[1,2,3],[2,3,4]]),
                        ("rotation","guideObjectRot","rot",[[0,0,0],[0,90,0]],[[0,0,0,1],[0,math.sqrt(.5),0,math.sqrt(.5)]]),
                    ):
                        await req("removeTrack",trackId=loaded_id);loaded_id=None
                        await req("removeTrack",trackId=tid);tid=None
                        await req("selectObject",objectId=oid)
                        end=time.monotonic()+6
                        while (await req("state"))["selectedObjectId"]!=oid:
                            assert time.monotonic()<end
                            await asyncio.sleep(.1)
                        tid=(await req("addObjectTransformTrack",objectId=oid,option=option))["trackId"]
                        for t,v in zip((0,2),inputs):
                            updated=await raw(type="update",command="transform",id=oid,**{prop:v})
                            assert updated["type"]=="success",updated
                            await req("addKeyframe",trackId=tid,number=t)
                        filename=name+"_"+option
                        path=root/(filename+".xml")
                        assert not path.exists()
                        extra_files.append(path)
                        await req("setSingleFileName",name=filename)
                        await req("saveSingleTrackFile",name=filename,objectId=oid)
                        binary=path.read_bytes()
                        xml=ET.fromstring(binary)
                        rows=xml.findall("interpolable")
                        assert len(rows)==1 and rows[0].attrib["id"]==model and rows[0].attrib["guideObjectPath"]=="",binary
                        keys2=rows[0].findall("keyframe")
                        xml_values=[[float(k.attrib["value"+axis]) for axis in ("XYZW" if option=="rotation" else "XYZ")] for k in keys2]
                        assert [float(k.attrib["time"]) for k in keys2]==[0,2] and all(close_values(a,b) for a,b in zip(xml_values,expected)),(xml_values,expected)
                        await req("selectObject",objectId=other)
                        end=time.monotonic()+6
                        while (await req("state"))["selectedObjectId"]!=other:
                            assert time.monotonic()<end
                            await asyncio.sleep(.1)
                        await req("loadSinglePositionTrackFile",name=filename,objectId=other,expect="unsupported_file")
                        await req("loadSingleTransformTrackFile",option="invalid",name=filename,objectId=other,expect="invalid_value")
                        await req("loadSingleTransformTrackFile",option="rotation" if option=="scale" else "scale",name=filename,objectId=other,expect="unsupported_file")
                        loaded=await req("loadSingleTransformTrackFile",option=option,name=filename,objectId=other)
                        loaded_id=loaded["trackId"]
                        assert loaded["objectId"]==other and loaded["model"]==model and loaded["writable"],loaded
                        actual=(await req("keyframes",trackId=loaded_id))["items"]
                        source=(await req("keyframes",trackId=tid))["items"]
                        assert [k["time"] for k in actual]==[0,2] and all(close_values(k["value"],v) for k,v in zip(actual,expected)),actual
                        assert [k["time"] for k in source]==[0,2] and all(close_values(k["value"],v) for k,v in zip(source,expected)),source
                        assert (await req("state"))["tracks"]==2 and path.read_bytes()==binary
                        passed("timeline_single_file_native_transform_reader",option=option,xml=xml_values,actual=[k["value"] for k in actual],sourcePreserved=True,fileUnchanged=True)
                    if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_SINGLE_ROWS")=="1":
                        expected_names=[name,name+"_scale",name+"_rotation"]
                        page=await req("singleFilesState",limit=100)
                        candidates={r["name"]:r["row"] for r in page["items"] if r["name"] in expected_names}
                        assert set(candidates)==set(expected_names),page
                        original_name=page["name"]
                        await req("selectSingleFileRow",row=-1,name=name,expect="invalid_value")
                        await req("selectSingleFileRow",row=candidates[name],name=name+"_scale",expect="selection_mismatch")
                        await req("selectSingleFileRow",row=candidates[name],name=name,limit=0,expect="invalid_pagination")
                        assert (await req("singleFilesState"))["name"]==original_name
                        checks=[]
                        for filename in expected_names:
                            index=candidates[filename]
                            selected=await req("selectSingleFileRow",row=index,name=filename,offset=index,limit=1)
                            assert selected["name"]==filename and selected["items"]==[{"row":index,"name":filename,"selected":True}],selected
                            full=await req("singleFilesState",limit=100)
                            assert [r["name"] for r in full["items"] if r["selected"]]==[filename],full
                            checks.append(dict(name=filename,row=index))
                        passed("timeline_single_file_native_row_toggle",checks=checks,exclusive=True,staleAndInvalidGuards=True)
                    if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_SINGLE_SCROLL")=="1":
                        await req("setSingleFilesVisible",value=False)
                        await req("singleFileScrollState",expect="control_disabled")
                        await req("setSingleFilesVisible",value=True)
                        base=await req("singleFileScrollState")
                        await req("setSingleFileScroll",number=1.1,expect="invalid_value")
                        if not base["scrollable"]:
                            await req("setSingleFileScroll",number=.5,expect="control_disabled")
                        # Create only uniquely named files through the native save callback.
                        for i in range(36):
                            if base["overflow"]>120:break
                            filename=name+"_s%02d"%i
                            path=root/(filename+".xml")
                            assert not path.exists()
                            extra_files.append(path)
                            await req("setSingleFileName",name=filename)
                            await req("saveSingleTrackFile",name=filename,objectId=other)
                            assert path.is_file()
                            await asyncio.sleep(.05)
                            base=await req("singleFileScrollState")
                        assert base["overflow"]>120 and base["scrollable"],base
                        async def scroll_at(position):
                            await req("setSingleFileScroll",number=position)
                            await asyncio.sleep(.2)
                            actual=await req("singleFileScrollState")
                            assert abs(actual["position"]-position)<.025 and abs(actual["velocity"])<.01,actual
                            if actual["scrollbarPosition"] is not None:assert abs(actual["scrollbarPosition"]-position)<.025,actual
                            assert actual["name"]==base["name"] and actual["rows"]==base["rows"],actual
                            return actual
                        top=await scroll_at(1)
                        bottom=await scroll_at(0)
                        middle=await scroll_at(.5)
                        restored=await scroll_at(1)
                        assert abs((bottom["contentY"]-top["contentY"])-top["overflow"])<1.5,(top,bottom)
                        assert abs((middle["contentY"]-top["contentY"])-top["overflow"]*.5)<1.5,(middle,top)
                        assert abs(restored["contentY"]-top["contentY"])<.5,(restored,top)
                        passed("timeline_single_file_native_vertical_scroll",top=top,bottom=bottom,middle=middle,restored=restored)
                        if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_SINGLE_GESTURES")=="1":
                            await scroll_at(.5)
                            await req("dragSingleFileContent",number=.99,expect="invalid_value")
                            await req("singleFileScrollWheel",number=4,expect="invalid_value")
                            async def verify_gesture(action,number,expected,previous):
                                await req(action,number=number)
                                await asyncio.sleep(.25)
                                state=await req("singleFileScrollState")
                                assert not state["dragging"] and abs(state["velocity"])<.01,state
                                assert abs(state["position"]-expected)<.025,state
                                assert abs(state["scrollbarPosition"]-expected)<.025,state
                                assert abs((state["contentY"]-previous["contentY"])+(expected-previous["position"])*previous["overflow"])<1.5,(state,previous)
                                assert state["name"]==previous["name"] and state["rows"]==previous["rows"],state
                                return state
                            prev=await req("singleFileScrollState")
                            d1=await verify_gesture("dragSingleFileContent",.65,.65,prev)
                            d2=await verify_gesture("dragSingleFileContent",.5,.5,d1)
                            passed("timeline_single_file_native_content_drag",before=prev,forward=d1,reverse=d2)
                            assert d2["sensitivity"]>0,d2
                            delta=min(2,.2*d2["overflow"]/d2["sensitivity"])
                            assert delta>=.1,delta
                            w1=await verify_gesture("singleFileScrollWheel",delta,d2["position"]+delta*d2["sensitivity"]/d2["overflow"],d2)
                            w2=await verify_gesture("singleFileScrollWheel",-delta,w1["position"]-delta*w1["sensitivity"]/w1["overflow"],w1)
                            assert abs(w2["contentY"]-d2["contentY"])<.5,(w2,d2)
                            passed("timeline_single_file_native_wheel",delta=delta,before=d2,forward=w1,reverse=w2)
                            if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_SINGLE_BAR")=="1":
                                prev=await scroll_at(.5)
                                assert prev["scrollbarDirection"]=="BottomToTop" and .01<prev["scrollbarSize"]<.95,prev
                                await req("dragSingleFileScrollbar",number=.99,expect="invalid_value")
                                await req("pressSingleFileScrollbarTrack",number=0,expect="invalid_value")
                                t1=await verify_gesture("dragSingleFileScrollbar",.65,.65,prev)
                                t2=await verify_gesture("dragSingleFileScrollbar",.5,.5,t1)
                                assert not t1["scrollbarPressed"] and not t2["scrollbarPressed"],(t1,t2)
                                passed("timeline_single_file_native_thumb_drag",before=prev,forward=t1,reverse=t2)
                                pages=[]
                                for direction,position in ((1,.1),(-1,.9)):
                                    previous=await scroll_at(position)
                                    expected=max(0,min(1,position+direction*previous["scrollbarSize"]))
                                    state=await verify_gesture("pressSingleFileScrollbarTrack",direction,expected,previous)
                                    assert not state["scrollbarPressed"],state
                                    await asyncio.sleep(.25)
                                    stable=await req("singleFileScrollState")
                                    assert abs(stable["position"]-expected)<.025 and not stable["scrollbarPressed"],stable
                                    pages.append(dict(direction=direction,before=previous,after=state,stable=stable))
                                passed("timeline_single_file_native_track_page_press",pages=pages)
                                if os.environ.get("KKSTUDIOSOCKET_VERIFY_TIMELINE_SINGLE_HOLD")=="1":
                                    # At least two native page-size changes must fit before the edge.
                                    for i in range(36):
                                        previous=await req("singleFileScrollState")
                                        if previous["scrollbarSize"]<.30:break
                                        filename=name+"_h%02d"%i
                                        path=root/(filename+".xml")
                                        assert not path.exists()
                                        extra_files.append(path)
                                        await req("setSingleFileName",name=filename)
                                        await req("saveSingleTrackFile",name=filename,objectId=other)
                                        assert path.is_file()
                                        await asyncio.sleep(.05)
                                    base=await req("singleFileScrollState")
                                    assert .01<base["scrollbarSize"]<.30,base
                                    async def settled_hold(start,held):
                                        assert held["axis"]=="singleFiles" and not held["pending"] and not held["nativePressed"],held
                                        await asyncio.sleep(.25)
                                        actual=await req("singleFileScrollState")
                                        assert not actual["scrollbarPressed"] and not actual["dragging"] and abs(actual["velocity"])<.01,actual
                                        assert abs(actual["position"]-held["final"])<.025,actual
                                        assert abs((actual["contentY"]-start["contentY"])+(held["final"]-start["position"])*start["overflow"])<1.5,(start,held,actual)
                                        assert actual["name"]==start["name"] and actual["rows"]==start["rows"],actual
                                        return actual
                                    runs=[]
                                    for direction,position in ((1,.10),(-1,.90)):
                                        hold_start=await scroll_at(position)
                                        first=await req("holdSingleFileScrollbarTrack",number=direction,holdFrames=3)
                                        assert first["pending"] and first["nativePressed"] and first["axis"]=="singleFiles",first
                                        deadline=time.monotonic()+5
                                        while True:
                                            held=await req("scrollbarHoldState")
                                            if not held["pending"]:break
                                            assert time.monotonic()<deadline,held
                                            await asyncio.sleep(.025)
                                        assert held["reason"]=="completed" and len(held["samples"])==4 and len(set(held["frames"]))==4,held
                                        values=[hold_start["position"]]+held["samples"]
                                        diffs=[direction*(b-a) for a,b in zip(values,values[1:])]
                                        assert min(diffs)>-.01 and sum(d>.05 for d in diffs)>=2,(held,diffs)
                                        assert all(abs(d-held["size"])<.025 or abs(d)<.025 or abs(v-(1 if direction>0 else 0))<.025 for d,v in zip(diffs,values[1:])),(held,diffs)
                                        actual=await settled_hold(hold_start,held)
                                        runs.append(dict(direction=direction,hold=held,actual=actual))
                                    passed("timeline_single_file_native_held_repeat",runs=runs)
                                    cases=[]
                                    for mode in ("cancel","panel","window"):
                                        hold_start=await scroll_at(.10)
                                        await req("holdSingleFileScrollbarTrack",number=1,holdFrames=13,expect="invalid_value")
                                        first=await req("holdSingleFileScrollbarTrack",number=1,holdFrames=12)
                                        assert first["pending"] and first["nativePressed"],first
                                        if mode=="cancel":
                                            await req("setSingleFileScroll",number=.5,expect="control_disabled")
                                            ended=await req("cancelScrollbarHold")
                                            assert ended["reason"]=="cancelled",ended
                                        elif mode=="panel":
                                            closed=await req("setSingleFilesVisible",value=False)
                                            assert not closed["open"],closed
                                            ended=await req("scrollbarHoldState")
                                            assert ended["reason"]=="panel_closed",ended
                                            await req("setSingleFilesVisible",value=True)
                                        else:
                                            closed=await req("close")
                                            assert not closed["open"],closed
                                            ended=await req("scrollbarHoldState")
                                            assert ended["reason"]=="window_closed",ended
                                            await req("open")
                                        assert ended["frames"][0]<=ended["releaseFrame"]<ended["frames"][0]+12,ended
                                        assert ended["final"]>hold_start["position"],ended
                                        actual=await settled_hold(hold_start,ended)
                                        again=await req("cancelScrollbarHold")
                                        assert again["reason"]==ended["reason"] and abs(again["final"]-ended["final"])<.025,again
                                        cases.append(dict(mode=mode,hold=ended,actual=actual))
                                    passed("timeline_single_file_native_held_cancellation",case=cases[0])
                                    passed("timeline_single_file_native_held_close",cases=cases[1:])
                            await scroll_at(1)
        finally:
            if owned and target.is_file():target.unlink()
            for path in extra_files:
                if path.is_file():path.unlink()
            if loaded_id is not None:await req("removeTrack",trackId=loaded_id)
            if other is not None:
                deleted=await raw(type="delete",id=other)
                assert deleted["type"]=="success",deleted
            if tid is not None:await req("removeTrack",trackId=tid)
            if oid is not None:
                deleted=await raw(type="delete",id=oid)
                assert deleted["type"]=="success",deleted
            await req("setSingleFilesVisible",value=False)
            await req("setSingleFilesVisible",value=True)
            restored=await req("setSingleFileName",name=start["name"],limit=100)
            assert restored["total"]==len(before),restored
            await req("setSingleFilesVisible",value=start["open"])
            if not root_existed and root.exists():root.rmdir()
            if not parent_existed and root.parent.exists():root.parent.rmdir()
            assert {p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in root.glob("*.xml")}==before
            if not initial["open"]:await req("close")
            final=await req("state")
            assert final["tracks"]==0 and final["open"]==initial["open"] and (await raw(type="tree"))["data"]==[],final
            passed("timeline_single_files_restoration",files=len(before),directoryRestored=root.exists()==root_existed)


if __name__=="__main__":asyncio.run(main())
