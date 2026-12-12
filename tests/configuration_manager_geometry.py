"""Verify native Configuration Manager window position and independent GUI origin."""
import asyncio,json,math,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="configurationManager",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),25))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(name,**p):
            print(json.dumps(dict(test=name,status="PASS",**p)),flush=True)
        def near(a,b):
            return len(a)==len(b) and all(abs(x-y)<.6 for x,y in zip(a,b))
        async def settle(position=None):
            deadline=time.monotonic()+15
            while True:
                s=await req("windowGeometry")
                if s["settled"] and s.get("guiOrigin") is not None:
                    if position is None or near(s["position"],position):
                        return s
                assert time.monotonic()<deadline,s
                await asyncio.sleep(.1)
        original=await req("state")
        assert not original["open"],"Disposable closed window required"
        await req("windowGeometry",expect="window_closed")
        try:
            await req("open")
            before=await settle()
            assert not before["moved"] and before["fullscreen"],before
            assert all(math.isfinite(v) for v in before["guiOrigin"])
            passed("config_geometry_native_repaint",state=before)
            await req("moveWindow",vector=[-1,0],expect="invalid_value")
            await req("moveWindow",vector=before["screen"],expect="invalid_value")
            await req("moveWindow",vector=[0],expect="invalid_value")
            await req("moveWindow",expect="invalid_value")
            assert near((await settle())["position"],before["position"])
            passed("config_geometry_bounds")
            maxpos=[s-w for s,w in zip(before["screen"],before["size"])]
            target=[max(0,min(m,p+d)) for m,p,d in zip(maxpos,before["position"],[80,25])]
            if near(target,before["position"]):
                target=[max(0,p-d) for p,d in zip(before["position"],[80,25])]
            assert not near(target,before["position"]),(before,target)
            moved=await req("moveWindow",vector=target)
            assert near(moved["position"],target) and moved["moved"] and not moved["fullscreen"],moved
            actual=await settle(target)
            delta=[b-a for a,b in zip(before["position"],actual["position"])]
            measured=[b-a for a,b in zip(before["guiOrigin"],actual["guiOrigin"])]
            assert near(delta,measured) and near(actual["size"],before["size"]), (before,actual,delta,measured)
            assert actual["repaintFrame"]>before["repaintFrame"]
            passed("config_geometry_move_native_origin",before=before,after=actual,delta=delta,measured=measured)
            await req("moveWindow",vector=before["position"])
            restored=await settle(before["position"])
            assert near(restored["guiOrigin"],before["guiOrigin"]) and near(restored["size"],before["size"]),restored
            passed("config_geometry_position_restored",state=restored)
            await req("close")
            await req("open")
            reopened=await settle()
            assert near(reopened["position"],before["position"]) and not reopened["moved"] and reopened["fullscreen"],reopened
            passed("config_geometry_native_reopen_reset",state=reopened)
        finally:
            await req("close")
            await req("windowGeometry",expect="window_closed")
            assert await req("state")==original
            passed("config_geometry_fixture_restored")

if __name__=="__main__":asyncio.run(main())
