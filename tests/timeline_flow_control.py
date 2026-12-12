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
            baseline=await req("flowState")
            await req("setFlowFixtureCommand",**key,option="999",expect="invalid_value")
            await req("setFlowFixtureCommand",**key,option="JumpToTimeAbsolute",name="-2",expect="invalid_value")
            await req("setFlowFixtureCommand",**key,option="JumpToTimeRelative",name="NaN",expect="invalid_value")
            await req("setFlowFixtureCommand",**key,option="SetValueToVariable",name="bad name",search="1",expect="invalid_value")
            assert (await req("flowState"))==baseline
            cases=[("None",None,None,"DO (None)"),("JumpToLabel","KKStudioSocket_Flow_Label",None,"DO (JumpToLabel KKStudioSocket_Flow_Label)"),
                   ("JumpToTimeAbsolute","2",None,"DO (JumpToTimeAbsolute 2)"),("JumpToTimeRelative","-2",None,"DO (JumpToTimeRelative -2)"),
                   ("JumpReturn",None,None,"DO (JumpReturn)"),
                   ("SetValueToVariable","KKStudioSocket_Flow_Var","3","DO (SetValueToVariable KKStudioSocket_Flow_Var 3)"),
                   ("AddValueToVariable","KKStudioSocket_Flow_Var","-4","DO (AddValueToVariable KKStudioSocket_Flow_Var -4)"),
                   ("SubtractValueFromVariable","KKStudioSocket_Flow_Var","5","DO (SubtractValueFromVariable KKStudioSocket_Flow_Var 5)"),
                   ("PrintToScreen","KKStudioSocket Flow fixture",None,"DO (PrintToScreen KKStudioSocket Flow fixture)"),
                   ("MakeLabel","KKStudioSocket_Flow_Restored",None,"DO (MakeLabel KKStudioSocket_Flow_Restored)")]
            for option,name,search,expected in cases:
                args=dict(key,option=option)
                if name is not None:args["name"]=name
                if search is not None:args["search"]=search
                state=await req("setFlowFixtureCommand",**args)
                assert state["command"]==option and state["commandText"]==expected and state["editorBound"] and state["changed"],state
                await asyncio.sleep(.12)
                assert (await req("flowState"))["commandText"]==expected
                passed("flow_control_native_command_type",command=option,commandText=expected)
            baseline=await req("flowState")
            await req("setFlowFixtureCondition",**key,option="Invalid",expect="invalid_value")
            await req("setFlowFixtureCondition",**key,option="Equals",name="1",search="Infinity",expect="invalid_value")
            assert (await req("flowState"))==baseline
            for condition in ("Equals","NotEquals","GreaterThan","LessThan"):
                state=await req("setFlowFixtureCondition",**key,option=condition,name="-3",search="2")
                expected="DO (MakeLabel KKStudioSocket_Flow_Restored) IF (-3 "+condition+" 2)"
                assert state["condition"]==condition and state["conditionLeft"]=="-3" and state["conditionRight"]=="2" and state["commandText"]==expected,state
                await asyncio.sleep(.12)
                assert (await req("flowState"))["commandText"]==expected
                passed("flow_control_native_condition",condition=condition,left=state["conditionLeft"],right=state["conditionRight"])
            state=await req("setFlowFixtureCondition",**key,option="None")
            assert state["condition"]=="None" and state["commandText"]=="DO (MakeLabel KKStudioSocket_Flow_Restored)",state
            prior_help=state["help"]
            await req("setFlowFixtureHelp",**key,option="bad",expect="invalid_value")
            for desired in (not prior_help,prior_help):
                state=await req("setFlowFixtureHelp",**key,option="show" if desired else "hide")
                assert state["help"]==desired and (await req("flowState"))["help"]==desired,state
            passed("flow_control_native_help",restored=prior_help)
            # The editor list data comes from the same native StateMachine APIs as IMGUI.
            if prior_help:await req("setFlowFixtureHelp",**key,option="hide")
            lists=await req("readFlowFixtureLists",**key)
            assert lists["labels"]==[dict(time=.5,name="KKStudioSocket_Flow_Restored")] and lists["variables"]==[] and lists["storedCount"]==0,lists
            passed("flow_control_native_label_list_readback",state=lists)
            await req("setFlowFixtureHelp",**key,option="show")
            await req("readFlowFixtureLists",**key,expect="control_disabled")
            await req("clearFlowFixtureValues",**key,expect="control_disabled")
            await req("setFlowFixtureHelp",**key,option="hide")
            await req("setFlowFixtureCommand",**key,option="SetValueToVariable",name="KKStudioSocket_Flow_Var",search="3")
            before=await req("readFlowFixtureLists",**key)
            assert before["labels"]==[] and before["variables"]==[dict(name="KKStudioSocket_Flow_Var",value=0)] and before["storedCount"]==0,before
            async def cross_key():
                await req("seek",number=0)
                try:
                    await req("play")
                    deadline=time.monotonic()+12
                    while True:
                        state=await req("state")
                        if state["time"]>=.7:break
                        assert state["playing"] and time.monotonic()<deadline,state
                        await asyncio.sleep(.06)
                finally:
                    await req("pause")
            # False condition must not populate native variables; true condition must execute.
            await req("setFlowFixtureCondition",**key,option="GreaterThan",name="1",search="2")
            await cross_key()
            assert (await req("readFlowFixtureLists",**key))==before
            await req("setFlowFixtureCondition",**key,option="LessThan",name="1",search="2")
            await cross_key()
            after=await req("readFlowFixtureLists",**key)
            assert after["labels"]==[] and after["variables"]==[dict(name="KKStudioSocket_Flow_Var",value=3)] and after["storedCount"]==1,after
            passed("flow_control_native_variable_playback",before=before,after=after)
            cleared=await req("clearFlowFixtureValues",**key)
            assert cleared==before and (await req("readFlowFixtureLists",**key))==before,cleared
            passed("flow_control_native_clear_variable_values",before=after,after=cleared)
            await req("setFlowFixtureCondition",**key,option="None")
            await req("setFlowFixtureCommand",**key,option="MakeLabel",name="KKStudioSocket_Flow_Restored")
            if prior_help:await req("setFlowFixtureHelp",**key,option="show")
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
