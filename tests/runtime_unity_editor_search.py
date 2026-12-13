"""Verify native Object Browser text filter and actual Repaint root enumeration."""
import asyncio
import json
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=5) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="runtimeUnityEditor",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),30))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(name,**p):print(json.dumps(dict(test=name,status="PASS",**p)),flush=True)
        async def settle(query):
            deadline=time.monotonic()+25
            while True:
                s=await req("searchState")
                if s["settled"] and s["query"]==query:
                    assert s["filterQuery"]==query.lower() and s["searching"]==bool(query) and not s["observationPending"],s
                    return s
                assert time.monotonic()<deadline,s
                await asyncio.sleep(.15)
        initial=await req("state")
        before=None
        try:
            await req("setVisible",value=False)
            await req("searchState",expect="control_disabled")
            await req("setSearch",search="BepInEx_Manager",expect="control_disabled")
            await req("setVisible",value=True)
            original=await req("searchState")
            before=await settle(original["query"])
            assert before["names"] and not before["properties"],before
            await req("setSearch",expect="invalid_value")
            await req("setSearch",search="x"*81,expect="invalid_value")
            await req("setSearch",search="bad\ntext",expect="invalid_value")
            await req("setSearch",search="")
            baseline=await settle("")
            assert baseline["rootCount"]>1,baseline
            passed("rue_native_search_guards",baseline=baseline)
            await req("setSearch",search="BepInEx_Manager")
            found=await settle("BepInEx_Manager")
            assert found["exactNameMatches"]>=1 and 0<found["rootCount"]<baseline["rootCount"] and found["repaintFrame"]>baseline["repaintFrame"],(baseline,found)
            passed("rue_native_search_positive",state=found)
            await req("setSearch",search="KKStudioSocket_No_Match_97b3c4d8")
            missing=await settle("KKStudioSocket_No_Match_97b3c4d8")
            assert missing["rootCount"]==missing["exactNameMatches"]==0 and missing["repaintFrame"]>found["repaintFrame"],missing
            passed("rue_native_search_no_match",state=missing)
            await req("setSearch",search="")
            clear=await settle("")
            assert clear["rootCount"]>1 and clear["rootCount"]>found["rootCount"] and clear["repaintFrame"]>missing["repaintFrame"],clear
            assert clear["names"]==before["names"] and clear["components"]==before["components"] and clear["properties"]==before["properties"],clear
            passed("rue_native_search_clear",state=clear)
        finally:
            if before is not None:
                await req("setSearch",search=before["query"])
                restored=await settle(before["query"])
                assert restored["names"]==before["names"] and restored["components"]==before["components"] and restored["properties"]==before["properties"],restored
            await req("setVisible",value=initial["shown"])
            end=time.monotonic()+15
            while True:
                state=await req("state")
                if state["settled"] and state["shown"]==initial["shown"]:break
                assert time.monotonic()<end,state
                await asyncio.sleep(.1)
            assert state["hotkey"]==initial["hotkey"],state
            passed("rue_native_search_restored",state=state)

if __name__=="__main__":asyncio.run(main())
