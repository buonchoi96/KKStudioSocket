"""Official TimelineFlowControl v249 runtime registration and disposable native label editor."""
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
        initial=await req("state")
        assert not initial["playing"] and initial["tracks"]==0 and (await raw(type="tree"))["data"]==[],initial
        p=await raw(type="plugins",guid="TimelineFlowControl",detail=True)
        assert p["type"]=="success" and p["total"]==1,p
        plugin=p["data"][0]
        assert plugin["guid"]=="TimelineFlowControl" and plugin["version"]=="1.0",plugin
        passed("flow_control_registered_plugin",plugin=plugin)
        original=await req("flowState")
        deadline=time.monotonic()+10
        while original["modelCount"]!=1:
            assert time.monotonic()<deadline,original
            await asyncio.sleep(.1)
            original=await req("flowState")
        assert original["flowTrackCount"]==0 and not original["editorOpen"],original
        await req("open")
        filter_state=await req("filterState")
        header=None; owned=None
        try:
            await req("setAll",value=True)
            await req("setSearch",search="")
            deadline=time.monotonic()+5
            while True:
                models=await req("visibleModels",limit=200)
                headers=await req("headers",limit=200)
                header=next((h for h in headers["items"] if h["kind"]=="owner" and h["name"]=="Flow Control"),None)
                if header is not None:break
                assert time.monotonic()<deadline,(models,headers)
                await asyncio.sleep(.1)
            if not header["expanded"]:
                await req("setHeaderExpanded",row=header["row"],name=header["name"],category="owner",value=True)
            models=await req("visibleModels",limit=200)
            matches=[m for m in models["items"] if m["owner"]=="Flow Control" and m["model"]=="Command"]
            assert len(matches)==1 and matches[0]["name"]=="Flow command",matches
            passed("flow_control_native_model_row",row=matches[0])
            await req("createFlowFixture",number=.5,value=False,expect="confirmation_required")
            owned=await req("createFlowFixture",number=.5,value=True)
            assert owned["editorOpen"] and owned["editorBound"] and owned["command"]=="MakeLabel" and owned["label"]=="Label" and owned["condition"]=="None",owned
            assert owned["flowTrackCount"]==1 and owned["ownedTime"]==.5,owned
            key=dict(trackId=owned["ownedTrackId"],number=.5,value=True)
            tracks=await req("tracks")
            assert any(x["trackId"]==key["trackId"] and x["owner"]=="Flow Control" and x["model"]=="Command" for x in tracks["items"]),tracks
            passed("flow_control_native_key_opens_editor",state=owned)
            await req("setFlowFixtureLabel",**dict(key,number=.75),name="KKStudioSocket_Flow_Label",expect="selection_mismatch")
            await req("setFlowFixtureLabel",**key,name="Not allowed!",expect="invalid_value")
            assert (await req("flowState"))["label"]=="Label"
            changed=await req("setFlowFixtureLabel",**key,name="KKStudioSocket_Flow_Label")
            assert changed["label"]=="KKStudioSocket_Flow_Label" and changed["commandText"]=="DO (MakeLabel KKStudioSocket_Flow_Label)" and changed["changed"] and changed["editorBound"],changed
            await asyncio.sleep(.15)
            assert (await req("flowState"))["label"]==changed["label"]
            restored=await req("setFlowFixtureLabel",**key,name="KKStudioSocket_Flow_Restored")
            assert restored["label"]=="KKStudioSocket_Flow_Restored" and restored["editorBound"],restored
            passed("flow_control_native_label_edit",state=restored)
            closed=await req("closeFlowFixtureEditor",**key)
            assert not closed["editorOpen"] and closed["editorBound"],closed
            passed("flow_control_native_editor_close")
            removed=await req("removeFlowFixture",**key)
            owned=None
            assert not removed["editorOpen"] and removed["flowTrackCount"]==0 and removed.get("ownedTrackId") is None,removed
            passed("flow_control_native_track_removed")
        finally:
            if owned is not None:
                await req("removeFlowFixture",trackId=owned["ownedTrackId"],number=owned["ownedTime"],value=True)
            if header is not None:
                h=next((h for h in (await req("headers",limit=200))["items"] if h["kind"]=="owner" and h["name"]=="Flow Control"),None)
                if h is not None and h["expanded"]!=header["expanded"]:
                    await req("setHeaderExpanded",row=h["row"],name=h["name"],category="owner",value=header["expanded"])
            await req("setSearch",search=filter_state["search"])
            await req("setAll",value=filter_state["all"])
            await req("seek",number=initial["time"])
            if not initial["open"]:await req("close")
            final=await req("state")
            assert final["tracks"]==0 and final["open"]==initial["open"] and (await raw(type="tree"))["data"]==[],final
            assert not (await req("flowState"))["editorOpen"]
            passed("flow_control_fixture_restored")
if __name__=="__main__":asyncio.run(main())
