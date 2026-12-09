"""Read back manually spawned VideoPlate fixtures and restore the disposable scene."""
import asyncio
import json
import pathlib
import sys
import websockets


async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=3) as ws:
        async def request(payload):
            await ws.send(json.dumps(payload))
            return json.loads(await asyncio.wait_for(ws.recv(), 8))
        tree = await request({"type": "tree"})
        assert tree["type"] == "success", tree
        items = tree["data"]
        assert len(items) == 2, tree
        assert {item["name"] for item in items} == {"VideoPlate 0", "VideoPlate 1"}, tree
        assert all(item["objectInfo"]["type"] == "OCIItem" and not item["children"] for item in items), tree
        print(json.dumps({"test": "videoplate_fixture_readback", "status": "PASS", "objects": items}))
        for item in items:
            response = await request({"type": "delete", "id": item["objectInfo"]["id"]})
            assert response["type"] == "success", response
        final = await request({"type": "tree"})
        assert final["type"] == "success" and final["data"] == [], final
        print(json.dumps({"test": "videoplate_fixture_cleanup", "status": "PASS"}))

    if len(sys.argv) > 1:
        log = pathlib.Path(sys.argv[1]).read_text(encoding="utf-8-sig", errors="replace")
        assert log.count("AlphaMask loaded successfully!") >= 2, "AlphaMask success messages missing"
        assert "MissingMethodException" not in log, "Missing method detected"
        print(json.dumps({"test": "videoplate_manual_alpha_load_log", "status": "PASS", "successful_alpha_loads": log.count("AlphaMask loaded successfully!")}))


if __name__ == "__main__":
    asyncio.run(main())
