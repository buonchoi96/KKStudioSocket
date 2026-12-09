"""Native exit confirmation. Terminal Yes is only exercised in the runner-owned process."""
import asyncio,json,time
import websockets
from websockets.exceptions import ConnectionClosed

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),15))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def req(action,**p):return await raw(type="ui",adapter="nativeExit",action=action,**p)
        async def menu(option):return await raw(type="ui",adapter="nativeWorkspace",action="setTab",option=option)
        async def until(check,timeout=20):
            end=time.monotonic()+timeout
            while True:
                s=await req("state")
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.15)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        original=await req("state")
        assert not original["visible"] and not original["pending"]
        oid=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"]
        await menu("system")
        await req("open",objectIds=[oid],expect="confirmation_required")
        await req("open",value=True,objectIds=[],expect="selection_mismatch")
        await req("open",value=True,objectIds=[oid,oid],expect="selection_mismatch")
        await req("open",value=True,objectIds=[oid])
        s=await until(lambda x:x["visible"] and x["exact"])
        assert s["yesEnabled"] and s["noEnabled"] and s["selectionMatches"] and s["timeScale"]==0,s
        token=s["token"]
        await req("resolve",itemKey="stale",value=True,objectIds=[oid],expect="confirmation_required")
        await req("resolve",itemKey=token,expect="confirmation_required")
        await req("resolve",itemKey=token,value=True,objectIds=[],expect="selection_mismatch")
        await req("open",value=True,objectIds=[oid],expect="control_disabled")
        passed("native_exit_modal_and_guards")
        await req("resolve",itemKey=token,value=False)
        s=await until(lambda x:not x["visible"] and not x["pending"])
        assert s["timeScale"]==original["timeScale"]
        assert [n["objectInfo"]["id"] for n in await raw(type="tree")]==[oid]
        passed("native_exit_cancel_and_timescale")
        await menu("system")
        await req("open",value=True,objectIds=[oid])
        s=await until(lambda x:x["visible"] and x["exact"])
        assert s["token"]!=token and s["selectionMatches"]
        await req("resolve",itemKey=token,value=True,objectIds=[oid],expect="confirmation_required")
        # The native Yes callback may close WebSocket before delivering its response.
        await ws.send(json.dumps(dict(type="ui",adapter="nativeExit",action="resolve",itemKey=s["token"],value=True,objectIds=[oid])))
        try:
            r=json.loads(await asyncio.wait_for(ws.recv(),10))
            assert r["type"]=="success" and r["data"]["confirmed"],r
        except ConnectionClosed:
            pass
        print(json.dumps(dict(test="native_exit_confirm_requested",status="REQUESTED")),flush=True)

if __name__=="__main__":asyncio.run(main())
