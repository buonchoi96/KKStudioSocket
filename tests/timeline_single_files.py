"""Native single-files panel and new-file save with a disposable folder fixture."""
import asyncio
import hashlib
import json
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
        finally:
            if owned and target.is_file():target.unlink()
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
