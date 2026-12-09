"""Local WebSocket response-size and round-trip latency benchmark."""
import asyncio
import json
import statistics
import time
import websockets

URL = "ws://127.0.0.1:8765/ws"
GUID = "MarC0.FPSCounter"

async def main():
    async with websockets.connect(URL, open_timeout=3) as ws:
        async def request(action, **kwargs):
            msg = {"type": "ui", "adapter": "configurationManager", "action": action, **kwargs}
            start = time.perf_counter()
            await ws.send(json.dumps(msg, separators=(",", ":")))
            raw = await asyncio.wait_for(ws.recv(), 8)
            ms = (time.perf_counter() - start) * 1000
            response = json.loads(raw)
            assert response["type"] == "success", response
            return response["data"], len(raw.encode("utf-8")), ms

        initial, _, _ = await request("state")
        try:
            await request("open")
            await request("search", search="")
            cases = [
                ("state", "state", {}),
                ("all_groups", "groups", {"limit": 200}),
                ("first_10_groups", "groups", {"limit": 10}),
                ("exact_fps_guid", "groups", {"guid": GUID}),
            ]
            for label, action, args in cases:
                for _ in range(3):
                    await request(action, **args)
                measurements = [await request(action, **args) for _ in range(30)]
                sizes = [x[1] for x in measurements]
                times = sorted(x[2] for x in measurements)
                print(json.dumps({
                    "case": label, "n": len(times),
                    "response_bytes_median": statistics.median(sizes),
                    "p50_ms": round(statistics.median(times), 3),
                    "p95_ms": round(times[28], 3),
                    "total": measurements[-1][0].get("total"),
                }), flush=True)
        finally:
            await request("search", search=initial["search"])
            if not initial["open"]:
                await request("close")

if __name__ == "__main__":
    asyncio.run(main())
