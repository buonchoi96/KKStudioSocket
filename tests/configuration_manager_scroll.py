"""Verify Configuration Manager native scroll and actual IMGUI Repaint group calls."""
import asyncio,json,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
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
        async def settle(y=None):
            deadline=time.monotonic()+15
            while True:
                s=await req("scrollState")
                if s["settled"] and s["groups"]==s["measuredGroups"] and s["renderedGroupIds"]:
                    if y is None or abs(s["y"]-y)<.02:return s
                assert time.monotonic()<deadline,s
                await asyncio.sleep(.1)
        initial=await req("state")
        before=None
        try:
            await req("open")
            await req("search",search="")
            before=await settle()
            assert before["groups"]>3 and before["max"]>100,before
            passed("config_scroll_native_repaint",state=before)
            await req("setScroll",number=-1,expect="invalid_value")
            await req("setScroll",number=before["max"]+1,expect="invalid_value")
            await req("setScroll",expect="invalid_value")
            assert abs((await settle())["y"]-before["y"])<.02
            passed("config_scroll_bounds")
            await req("setScroll",number=0)
            top=await settle(0)
            position=top["max"]*.75
            changed=await req("setScroll",number=position)
            assert abs(changed["y"]-position)<.02,changed
            lower=await settle(position)
            assert lower["repaintFrame"]>top["repaintFrame"],(top,lower)
            assert set(lower["renderedGroupIds"])!=set(top["renderedGroupIds"]),(top,lower)
            passed("config_scroll_repaint_range_changed",top=top,lower=lower)
            await req("setScroll",number=0)
            restored=await settle(0)
            assert restored["renderedGroupIds"]==top["renderedGroupIds"],(restored,top)
            passed("config_scroll_top_restored",state=restored)
            # Change one visible ordinary group without changing the group count.
            # A stale Repaint from the old collapsed layout is not enough.
            groups=await req("groups",guid="MarC0.FPSCounter")
            assert groups["total"]==1,groups
            original=groups["items"][0]["collapsed"]
            try:
                await req("collapse",guid="MarC0.FPSCounter",value=not original)
                changed_layout=await settle(0)
                assert changed_layout["groups"]==restored["groups"]
                assert changed_layout["repaintFrame"]>restored["repaintFrame"],(restored,changed_layout)
                assert changed_layout["contentHeight"]!=restored["contentHeight"],(restored,changed_layout)
                passed("config_scroll_layout_repaint",oldHeight=restored["contentHeight"],newHeight=changed_layout["contentHeight"])
            finally:
                await req("collapse",guid="MarC0.FPSCounter",value=original)
                reset_layout=await settle(0)
                assert reset_layout["contentHeight"]==restored["contentHeight"],reset_layout
                passed("config_scroll_layout_restored")
        finally:
            if before is not None:
                await req("setScroll",number=before["y"])
                await settle(before["y"])
            await req("search",search=initial["search"])
            if not initial["open"]:
                await req("close")
                await req("scrollState",expect="window_closed")
            assert await req("state")==initial
            passed("config_scroll_fixture_restored")

if __name__=="__main__":asyncio.run(main())