"""Verify native frame-mask request and actual rendering countdown."""
import asyncio,json,time
import websockets
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="cameraFrameMask",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),10))
            if expect:assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        d=await req("discover");assert next(x for x in d if x["id"]=="cameraFrameMask")["available"],d
        s=await req("state");assert s["active"] and s["width"]>0 and s["height"]>0,s
        passed("native_mask_cache",state=s)
        for n in (0,31,1.5):await req("mask",number=n,expect="invalid_value")
        passed("native_mask_request_validation")
        s=await req("mask",number=30);assert s["remaining"]==30,s
        # Native rendering must actually decrement the count to zero.
        end=time.monotonic()+10
        values=[]
        while True:
            t=await req("state");values.append(t["remaining"])
            assert t["cameraId"]==s["cameraId"] and t["active"] and t["remaining"]<=30,t
            if t["remaining"]==0:break
            assert time.monotonic()<end,(s,t,values)
            await asyncio.sleep(.04)
        assert t["frame"]>s["frame"] and values==sorted(values,reverse=True),(s,t,values)
        passed("native_mask_render_countdown",requested=30,frameDelta=t["frame"]-s["frame"],samples=values)
if __name__=="__main__":asyncio.run(main())
