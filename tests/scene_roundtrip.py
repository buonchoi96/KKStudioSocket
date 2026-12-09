"""Verify scene mutations against live native scene state; restore fixture."""
import asyncio
import json
import uuid
import websockets


async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=3) as ws:
        async def request(payload):
            await ws.send(json.dumps(payload))
            return json.loads(await asyncio.wait_for(ws.recv(), 8))

        initial = await request({"type": "tree"})
        assert initial["type"] == "success"
        name = "KKStudioSocket_E2E_" + uuid.uuid4().hex[:8]
        created = await request({"type": "add", "command": "folder", "name": name})
        assert created["type"] == "success", created
        obj_id = created["objectId"]
        try:
            observed = await request({"type": "tree", "id": obj_id})
            assert observed["type"] == "success", observed
            node = observed["data"][0]
            assert node["name"] == name and node["objectInfo"]["id"] == obj_id, observed
            print(json.dumps({"test": "add_folder_and_readback", "status": "PASS", "objectId": obj_id, "name": name}))
        finally:
            deleted = await request({"type": "delete", "id": obj_id})
            assert deleted["type"] == "success", deleted
        final = await request({"type": "tree"})
        assert final["type"] == "success" and final["data"] == initial["data"], final
        print(json.dumps({"test": "delete_and_restore_scene", "status": "PASS", "objectId": obj_id}))


if __name__ == "__main__":
    asyncio.run(main())
