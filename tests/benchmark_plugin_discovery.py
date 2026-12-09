import asyncio,json,statistics,time,websockets
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        for label,args in [
            ("compact_all",{"limit":200}),
            ("detailed_all",{"limit":200,"detail":True}),
            ("exact_guid",{"guid":"com.joan6694.illusionplugins.timeline","detail":True})
        ]:
            times=[]; lengths=[]
            for _ in range(8):
                start=time.perf_counter()
                await ws.send(json.dumps({"type":"plugins",**args}))
                raw=await asyncio.wait_for(ws.recv(),8)
                times.append((time.perf_counter()-start)*1000)
                r=json.loads(raw); assert r["type"]=="success",r
                lengths.append(len(raw.encode("utf-8")))
            print(json.dumps({"case":label,"n":len(times),"bytes":int(statistics.median(lengths)),"median_ms":round(statistics.median(times),3),"max_ms":round(max(times),3)}))
asyncio.run(main())
