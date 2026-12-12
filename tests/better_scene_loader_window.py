"""Verify reviewed BetterSceneLoader native lifecycle without reading or selecting user scene rows."""
import asyncio
import json
import pathlib
import sys
import time
import websockets

GUID="keelhauled.bettersceneloader"

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r
        async def req(action,expect=None,**p):
            r=await raw(expect,type="ui",adapter="betterSceneLoader",action=action,**p)
            return r.get("data",r) if r else None
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def settled(wanted):
            deadline=time.monotonic()+8
            while True:
                s=await req("state")
                if s["open"]==s["toolbar"]==s["active"]==wanted:
                    assert s["closeEnabled"]==wanted,s
                    if not wanted or (s["panelWidth"]>0 and s["panelHeight"]>0):return s
                assert time.monotonic()<deadline,s
                await asyncio.sleep(.1)
        # Keep actual registry metadata as inventory evidence, not user scene contents.
        items=[]
        offset=0
        while offset is not None:
            r=await raw(type="plugins",offset=offset,limit=31,detail=True)
            items.extend(r["data"])
            offset=r.get("nextOffset")
        assert len(items)==len({p["guid"] for p in items})
        hit=[p for p in items if p["guid"]==GUID]
        assert len(hit)==1 and hit[0]["version"]=="1.1.1.1" and hit[0]["enabled"],hit
        registry_path=pathlib.Path(sys.argv[1])
        registry_path.write_text(json.dumps(items,ensure_ascii=False,indent=2),encoding="utf-8")
        passed("better_scene_loader_live_registry",version=hit[0]["version"],registryCount=len(items))
        assert (await raw(type="tree"))["data"]==[]
        available=await req("discover")
        adapter=[a for a in available if a["id"]=="betterSceneLoader"]
        assert len(adapter)==1 and adapter[0]["available"] and {"state","open","close","closeButton"}.issubset(adapter[0]["actions"]),adapter
        initial=await req("state")
        assert initial["canvas"]=="BetterSceneLoaderCanvas" and initial["open"]==initial["toolbar"],initial
        passed("better_scene_loader_native_discovery",state=initial)
        try:
            await req("open")
            opened=await settled(True)
            assert await req("open")==opened
            passed("better_scene_loader_toolbar_open",state=opened)
            await req("close")
            closed=await settled(False)
            assert await req("close")==closed
            await req("closeButton",expect="control_disabled")
            passed("better_scene_loader_toolbar_close",state=closed)
            await req("open")
            await settled(True)
            await req("closeButton")
            await settled(False)
            passed("better_scene_loader_native_close_button")
        finally:
            await req("open" if initial["open"] else "close")
            await settled(initial["open"])
            assert (await raw(type="tree"))["data"]==[]
            passed("better_scene_loader_original_state_restored")

if __name__=="__main__":
    asyncio.run(main())
