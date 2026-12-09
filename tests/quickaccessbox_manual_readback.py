import asyncio,json,websockets
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def req(p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),8))
        r=await req({"type":"tree"})
        print(json.dumps(r))
        assert r["type"]=="success" and len(r["data"])==1,r
        n=r["data"][0]
        assert "cube" in n["name"].lower(),n
        oid=n["objectInfo"]["id"]
        assert (await req({"type":"delete","id":oid}))["type"]=="success"
        r=await req({"type":"tree"})
        assert r["type"]=="success" and r["data"]==[],r
        print(json.dumps({"test":"quickaccessbox_manual_search_spawn_native_readback","status":"PASS","objectId":oid,"name":n["name"],"restored":True}))
asyncio.run(main())
