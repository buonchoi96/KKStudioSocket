"""Runtime smoke tests for a live KKStudioSocket instance."""
import asyncio
import json
import os
import time
import websockets

URL = "ws://127.0.0.1:8765/ws"


async def main():
    deadline = time.monotonic() + max(30, min(360, int(os.environ.get("KKSTUDIOSOCKET_SMOKE_TIMEOUT", "180"))))
    while True:
        try:
            async with websockets.connect(URL, open_timeout=3) as ws:
                async def request(payload):
                    await ws.send(json.dumps(payload))
                    return json.loads(await asyncio.wait_for(ws.recv(), 8))

                pong = await request({"type": "ping", "message": "runtime-smoke"})
                assert pong["type"] == "pong" and pong["message"] == "runtime-smoke", pong
                print(json.dumps({"test": "ping", "status": "PASS", "response": pong}), flush=True)
                tree = await request({"type": "tree"})
                assert tree["type"] == "success" and isinstance(tree["data"], list), tree
                print(json.dumps({"test": "tree", "status": "PASS", "count": len(tree["data"])}), flush=True)
                return
        except (OSError, TimeoutError):
            if time.monotonic() >= deadline:
                raise
            await asyncio.sleep(2)


if __name__ == "__main__":
    asyncio.run(main())
