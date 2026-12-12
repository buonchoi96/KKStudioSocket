"""Native QuickAccessBox position persistence across an owned clean process restart."""
import asyncio,json,math,pathlib,re,sys,time
import websockets

def near(a,b,tol=.15):
    return len(a)==len(b) and all(abs(x-y)<=tol for x,y in zip(a,b))
def passed(test,**p):
    print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)

async def main():
    mode=sys.argv[1]
    assert mode in ("set","observe","exit")
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p));r=json.loads(await asyncio.wait_for(ws.recv(),25))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        async def req(action,**p):
            return await raw(type="ui",adapter="quickAccessBox",action=action,**p)
        end=time.monotonic()+45
        while True:
            entries=await req("discover")
            a=next(x for x in entries if x["id"]=="quickAccessBox")
            if a["available"]:break
            assert a["code"]=="plugin_not_ready" and time.monotonic()<end,a
            await asyncio.sleep(.25)
        assert await raw(type="tree")==[]
        if mode=="exit":
            from websockets.exceptions import ConnectionClosed
            async def exit_request(action,**p):
                return await raw(type="ui",adapter="nativeExit",action=action,**p)
            await raw(type="ui",adapter="nativeWorkspace",action="setTab",option="system")
            await exit_request("open",value=True,objectIds=[])
            deadline=time.monotonic()+20
            while True:
                state=await exit_request("state")
                if state["visible"] and state["exact"]:break
                assert time.monotonic()<deadline,state
                await asyncio.sleep(.15)
            assert state["selectionMatches"] and state["yesEnabled"],state
            assert await raw(type="tree")==[]
            await ws.send(json.dumps(dict(type="ui",adapter="nativeExit",action="resolve",itemKey=state["token"],value=True,objectIds=[])))
            try:
                response=json.loads(await asyncio.wait_for(ws.recv(),10))
                assert response["type"]=="success" and response["data"]["confirmed"],response
            except ConnectionClosed:
                pass
            passed("native_position_exit_confirmed")
            return
        initial=await req("state")
        await req("open")
        try:
            before=await req("windowPersistenceState")
            assert all(math.isfinite(x) for key in ("offsetMin","savedOffset","sizeDelta","pivot","bounds") for x in before[key]),before
            if mode=="set":
                # Source SetUpMainWindow validates saved offset against its 1920x1080 reference canvas.
                left,bottom,right,top=before["bounds"]
                w,h=before["screen"]
                original=before["pivot"]
                target=None
                for dx,dy in ((32,0),(-32,0),(0,24),(0,-24),(16,16),(-16,-16)):
                    if left+dx>=0 and bottom+dy>=0 and right+dx<=w and top+dy<=h:
                        candidate=[original[0]+dx,original[1]+dy]
                        await req("moveWindow",vector=candidate)
                        current=await req("windowPersistenceState")
                        x,y=current["offsetMin"];sx,sy=current["sizeDelta"]
                        if x>0 and x+sx<1920 and y<0 and y+sy<1080 and not near(current["offsetMin"],before["savedOffset"]):
                            target=current
                            break
                        await req("moveWindow",vector=original)
                assert target is not None,(before,current)
                assert near(target["savedOffset"],before["savedOffset"]) and not near(target["offsetMin"],before["offsetMin"]),target
                assert near(target["sizeDelta"],before["sizeDelta"])
                passed("native_position_pending_shutdown",before=before,target=target)
                # Leave only the test-owned position change for native OnDestroy; runner restores original cfg bytes.
            else:
                prior=[json.loads(s) for s in pathlib.Path(sys.argv[2]).read_text(encoding="utf-8-sig").splitlines() if s.strip()]
                expected=next(x["target"] for x in prior if x["test"]=="native_position_pending_shutdown" and x["status"]=="PASS")
                cfg=pathlib.Path(sys.argv[3]).read_text(encoding="utf-8-sig")
                matches=re.findall(r"^Initial window position\s*=\s*(.+)$",cfg,re.M)
                assert len(matches)==1,matches
                disk=json.loads(matches[0])
                assert near([disk["x"],disk["y"]],expected["offsetMin"]),disk
                assert near(before["savedOffset"],expected["offsetMin"]) and near(before["offsetMin"],expected["offsetMin"]),(before,expected)
                assert near(before["pivot"],expected["pivot"]) and near(before["bounds"],expected["bounds"]),(before,expected)
                assert near(before["sizeDelta"],expected["sizeDelta"]) and before["screen"]==expected["screen"],(before,expected)
                passed("native_position_disk_readback",saved=disk)
                passed("native_position_restart_readback",expected=expected,actual=before)
        finally:
            await req("open" if initial["open"] else "close")
        assert await raw(type="tree")==[]
        passed("native_position_fixture_tree_unchanged",mode=mode)

if __name__=="__main__":asyncio.run(main())
