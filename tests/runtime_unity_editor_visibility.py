"""Qualify the official editor visibility property and actual taskbar Repaint."""
import asyncio,json,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="runtimeUnityEditor",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),25))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(name,**p):
            print(json.dumps(dict(test=name,status="PASS",**p)),flush=True)
        async def settle(visible):
            end=time.monotonic()+15
            while True:
                s=await req("state")
                if s["settled"] and s["shown"]==visible:
                    assert s["taskbarEnabled"]==s["taskbarDrawn"]==visible and not s["observationPending"],s
                    return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.1)
        original=await req("state")
        before=await settle(original["shown"])
        try:
            await req("setVisible",expect="invalid_value")
            await req("unsupported",expect="unknown_action")
            assert (await settle(before["shown"]))["hotkey"]==before["hotkey"]
            passed("rue_visibility_guards")
            if before["shown"]:
                await req("setVisible",value=False)
            closed=await settle(False)
            await req("setVisible",value=True)
            opened=await settle(True)
            assert opened["repaintFrame"]>closed["repaintFrame"] and opened["hotkey"]==before["hotkey"]
            passed("rue_native_taskbar_open",before=closed,after=opened)
            await req("setVisible",value=True)
            assert (await settle(True))["hotkey"]==before["hotkey"]
            unchanged=await req("state")
            assert unchanged["settled"] and unchanged["repaintFrame"]==opened["repaintFrame"] and not unchanged["observationPending"],unchanged
            passed("rue_open_idempotent")
            passed("rue_bounded_observation",state=unchanged)
            await req("setVisible",value=False)
            closed=await settle(False)
            assert closed["repaintFrame"]>opened["repaintFrame"]
            passed("rue_native_taskbar_close",state=closed)
        finally:
            await req("setVisible",value=before["shown"])
            final=await settle(before["shown"])
            assert final["hotkey"]==before["hotkey"]
            passed("rue_visibility_restored",state=final)

if __name__=="__main__":asyncio.run(main())
