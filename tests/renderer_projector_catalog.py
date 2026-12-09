"""Read-only native projector catalog diagnostic; no unsupported asset spawn."""
import asyncio,json,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            assert r["type"]=="success",r
            return r["data"]
        async def req(action,**p):return await raw(type="ui",adapter="quickAccessBox",action=action,**p)
        assert await raw(type="tree")==[]
        deadline=time.monotonic()+25
        while True:
            a=next(a for a in await req("discover") if a["id"]=="quickAccessBox")
            if a["available"]:break
            assert time.monotonic()<deadline,a
            await asyncio.sleep(.25)
        initial=await req("state")
        try:
            await req("open")
            await req("filter",filter="All")
            await req("search",search="projector")
            p=await req("results",limit=200)
            rows=p["items"]
            while p.get("nextOffset") is not None:
                p=await req("results",limit=200,offset=p["nextOffset"])
                rows+=p["items"]
            candidates=[r for r in rows if not r["sfx"] and r["name"] in ("[J694] Projector Add","Projector Add")]
            print(json.dumps(dict(test="native_projector_catalog",status="PASS",total=len(rows),stockCount=sum(r["stock"] for r in rows),exactCandidates=candidates)),flush=True)
            print(json.dumps(dict(test="projector_control_fixture",status="NOT_AVAILABLE",reason="Native low-level and QuickAccessBox spawn attempts failed; read-only diagnostic")),flush=True)
        finally:
            await req("filter",filter=initial["filter"])
            await req("search",search=initial["search"])
            if not initial["open"]:await req("close")
            assert await raw(type="tree")==[]
            print(json.dumps(dict(test="projector_catalog_cleanup",status="PASS")),flush=True)
if __name__=="__main__":asyncio.run(main())
