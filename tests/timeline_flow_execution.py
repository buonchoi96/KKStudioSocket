"""Native Flow v249 execution: bounded jumps, terminating return and exact log message."""
import asyncio
import json
import math
from pathlib import Path
import sys
import time
import websockets

async def main(log_path):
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
        await req("open")
        if initial["duration"]<4:await req("setDuration",number=6)
        async def poll(key,predicate,deadline_seconds=7):
            deadline=time.monotonic()+deadline_seconds
            while True:
                state=await req("flowExecutionState",**key)
                if predicate(state):return state
                assert state["playing"] and time.monotonic()<deadline,state
                await asyncio.sleep(.025)
        async def start(at=0):
            await req("seek",number=at)
            await asyncio.sleep(.18)
            await req("play")
        async def forward(key,source,target):
            before=await req("flowExecutionState",**key)
            await start()
            last=None
            deadline=time.monotonic()+7
            try:
                while True:
                    state=await req("flowExecutionState",**key)
                    if abs(state["lastJump"]-source)<.00001 and state["time"]>=target-.05:
                        assert last is not None and abs(last["lastJump"]-source)>.00001 and last["time"]<source+.51 and state["time"]-last["time"]>.7,(last,state)
                        assert state["time"]<target+(.99 if key["option"]=="relative" else .55) and state["storedCount"]==0,state
                        return before,last,state
                    assert state["playing"] and time.monotonic()<deadline,state
                    last=state
                    await asyncio.sleep(.025)
            finally:await req("pause")
        try:
            await req("createFlowExecutionFixture",option="absolute",expect="confirmation_required")
            await req("createFlowExecutionFixture",option="invalid",value=True,expect="invalid_value")
            for mode,source in (("absolute",.4),("relative",.6),("label",.8),("return",.5),("print",.5)):
                created=await req("createFlowExecutionFixture",option=mode,value=True)
                key=dict(trackId=created["trackId"],option=mode,value=True)
                try:
                    assert created["mode"]==mode and not created["armed"] and created["storedCount"]==0,created
                    await req("flowExecutionState",**dict(key,trackId=key["trackId"]+1),expect="selection_mismatch")
                    await req("createFlowExecutionFixture",option=mode,value=True,expect="control_disabled")
                    if mode!="print":
                        before,prior,after=await forward(key,source,2)
                        passed("flow_native_forward_jump",mode=mode,before=before,prior=prior,after=after)
                        if mode=="return":
                            armed=await req("armFlowReturn",**key)
                            assert armed["armed"] and armed["storedCount"]==0 and armed["keys"][0]["text"]=="DO (None)" and "IF (KKStudioSocket_Flow_Var Equals 0)" in armed["keys"][-1]["text"],armed
                            await req("armFlowReturn",**key,expect="control_disabled")
                            try:
                                await start(2.05)
                                returned=await poll(key,lambda x:x["time"]<1.15 and x["lastJump"]==.5)
                                assert returned["time"]>=.48 and returned["storedCount"]==0,returned
                                marker=await poll(key,lambda x:x["variable"]==1)
                                assert marker["storedCount"]==1 and marker["time"]>=1.25,marker
                                final=await poll(key,lambda x:x["time"]>=3.05)
                                assert final["variable"]==1 and final["armed"],final
                                passed("flow_native_bounded_return",armed=armed,returned=returned,marker=marker,final=final)
                            finally:await req("pause")
                    else:
                        offset=log_path.stat().st_size
                        try:
                            await start()
                            final=await poll(key,lambda x:x["time"]>=.85)
                        finally:await req("pause")
                        deadline=time.monotonic()+5
                        marker="KKStudioSocket Flow fixture"
                        while True:
                            with log_path.open("rb") as f:
                                f.seek(offset);data=f.read(262144).decode("utf-8",errors="replace")
                            lines=[line for line in data.splitlines() if line.rstrip().endswith(marker) and "[Message" in line and "Flow" in line]
                            if lines:break
                            assert time.monotonic()<deadline,"Native Flow print message not found after log offset"
                            await asyncio.sleep(.1)
                        assert len(lines)==1,lines
                        passed("flow_native_print_message",offset=offset,line=lines[0],time=final["time"])
                finally:
                    await req("pause")
                    assert (await req("removeFlowExecutionFixture",**key))["removed"]
                    assert (await req("state"))["tracks"]==0 and (await raw(type="tree"))["data"]==[]
                    assert not (await req("flowState"))["editorOpen"]
                    passed("flow_native_execution_cleanup",mode=mode)
        finally:
            await req("pause")
            await req("setDuration",number=initial["duration"])
            await req("seek",number=initial["time"])
            if not initial["open"]:await req("close")
            final=await req("state")
            assert final["tracks"]==0 and not final["playing"] and final["open"]==initial["open"] and (await raw(type="tree"))["data"]==[],final
            passed("flow_native_execution_fixture_restored")

if __name__=="__main__":asyncio.run(main(Path(sys.argv[1])))
