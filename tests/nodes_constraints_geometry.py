"""Verify exact NodesConstraints position using native GUI Repaint readback."""
import asyncio,json,os,time
import websockets

def near(a,b,tol=.25):
    return len(a)==len(b) and all(abs(x-y)<=tol for x,y in zip(a,b))

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="nodesConstraints",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),25))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def settle():
            end=time.monotonic()+15
            while True:
                s=await req("windowGeometry")
                if s["settled"]:
                    assert not s["observationPending"] and s["guiOrigin"] is not None,s
                    return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.1)
        initial=await req("state")
        vertical_fixture=os.environ.get("KKSTUDIOSOCKET_VERIFY_NODES_VERTICAL")=="1"
        await req("open")
        if vertical_fixture:
            await req("prepareVerticalFixture",value=False,expect="fixture_mismatch")
            prepared=await req("prepareVerticalFixture",value=True)
            assert prepared["requested"]==[1280,820],prepared
            await req("prepareVerticalFixture",value=True,expect="fixture_mismatch")
        before=await settle()
        if vertical_fixture:
            deadline=time.monotonic()+10
            while before["screen"]!=prepared["requested"]:
                assert time.monotonic()<deadline,(prepared,before)
                await asyncio.sleep(.15)
                before=await settle()
            passed("nodes_geometry_fixture_resolution",request=prepared,state=before)
        try:
            await req("moveWindow",vector=[-1,0],expect="invalid_value")
            await req("moveWindow",vector=[0],expect="invalid_value")
            assert near((await settle())["position"],before["position"])
            passed("nodes_geometry_guard",state=before)
            x,y=before["position"];w,h=before["size"];sw,sh=before["screen"]
            rw,rh=before["repaintSize"]
            w=max(w,rw);h=max(h,rh)
            assert x>=0 and y>=0,before
            if y+h>sh:
                await req("moveWindow",vector=[x,y+1],expect="invalid_value")
            target=next(([x+dx,y+dy] for dx,dy in ((24,0),(-24,0),(0,16),(0,-16)) if x+dx>=0 and y+dy>=0 and (not dx or (x+dx+w<=sw and x+w<=sw)) and (not dy or (y+dy+h<=sh and y+h<=sh))),None)
            assert target is not None,before
            await req("moveWindow",vector=target)
            after=await settle()
            assert near(after["position"],target) and near(after["size"],before["size"]) and near(after["repaintSize"],before["repaintSize"]),after
            assert near([a-b for a,b in zip(after["guiOrigin"],before["guiOrigin"])],[a-b for a,b in zip(target,before["position"])]),(before,after)
            passed("nodes_geometry_move",before=before,after=after)
            await req("moveWindow",vector=target)
            same=await settle()
            assert near(same["position"],target) and near(same["size"],before["size"]),same
            passed("nodes_geometry_idempotent")
            if vertical_fixture:
                x,y=after["position"];sw,sh=after["screen"]
                extent=max(after["size"][1],after["repaintSize"][1])
                assert y+extent<=sh,("Insufficient baseline vertical fixture extent",after)
                dy=next((d for d in (16,-16) if 0<=y+d and y+d+extent<=sh),None)
                assert dy is not None,("Insufficient positive vertical fixture extent",after)
                vertical=[x,y+dy]
                await req("moveWindow",vector=vertical)
                moved=await settle()
                assert near(moved["position"],vertical) and near(moved["size"],after["size"]) and near(moved["repaintSize"],after["repaintSize"]),moved
                assert near([a-b for a,b in zip(moved["guiOrigin"],after["guiOrigin"])],[0,dy]),(after,moved)
                assert moved["repaintFrame"]>after["repaintFrame"] and moved["repaintFrame"]==moved["rectFrame"],moved
                await req("moveWindow",vector=target)
                reversed_state=await settle()
                assert near(reversed_state["position"],after["position"]) and near(reversed_state["guiOrigin"],after["guiOrigin"]),reversed_state
                assert reversed_state["repaintFrame"]>moved["repaintFrame"],reversed_state
                passed("nodes_geometry_vertical",before=after,after=moved,reversed=reversed_state)
            await req("close")
            await req("windowGeometry",expect="window_closed")
            await req("moveWindow",vector=target,expect="window_closed")
            await req("open")
            reopened=await settle()
            assert near(reopened["position"],target) and near(reopened["guiOrigin"],after["guiOrigin"]),reopened
            passed("nodes_geometry_reopen")
        finally:
            await req("open")
            current=await settle()
            if not near(current["position"],before["position"]):
                await req("moveWindow",vector=before["position"])
            restored=await settle()
            assert near(restored["position"],before["position"]) and near(restored["guiOrigin"],before["guiOrigin"]) and near(restored["size"],before["size"]) and near(restored["repaintSize"],before["repaintSize"]),restored
            await req("open" if initial["open"] else "close")
            passed("nodes_geometry_restore",state=restored)

if __name__=="__main__":asyncio.run(main())
