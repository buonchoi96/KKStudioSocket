"""Verify live BepInEx discovery, pagination, filters, and dependency metadata."""
import asyncio
import json
import pathlib
import sys
import websockets


async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=3) as ws:
        async def request(**payload):
            reqid = str(request.counter)
            request.counter += 1
            await ws.send(json.dumps({"type": "plugins", "requestId": reqid, **payload}))
            result = json.loads(await asyncio.wait_for(ws.recv(), 8))
            assert result["requestId"] == reqid, result
            assert result["command"] == "plugins", result
            return result
        request.counter = 0
        items = []
        offset = 0
        total = None
        while offset is not None:
            result = await request(offset=offset, limit=31, detail=True)
            assert result["type"] == "success", result
            if total is None:
                total = result["total"]
            assert result["total"] == total == result["loaded"], result
            assert result["offset"] == offset
            items.extend(result["data"])
            offset = result.get("nextOffset")
        guids = [p["guid"] for p in items]
        assert len(guids) == len(set(guids)) == total, (len(guids), total)
        assert guids == sorted(guids), "Unstable GUID order"
        by_guid = {p["guid"]: p for p in items}
        expected = {
            "KKStudioSocket": "1.0.0",
            "KKABMX.Core": "5.4",
            "com.bepis.bepinex.configurationmanager": "19.1",
            "com.joan6694.illusionplugins.timeline": "1.6",
            "com.deathweasel.bepinex.materialeditor.studio": "4.1",
            "marco.FolderBrowser": "4.0.2",
            "KK_QuickAccessBox": "3.4.1",
            "gravydevsupreme.xunity.autotranslator": "5.6.4",
            "gravydevsupreme.xunity.resourceredirector": "2.1.0",
            "RuntimeUnityEditor": "6.3.2.2",
            "CheatTools": "3.6.1",
        }
        for guid, version in expected.items():
            assert by_guid[guid]["version"] == version, by_guid[guid]
        print(json.dumps({"test": "plugin_registry_pagination", "status": "PASS", "loaded": total, "pageSize": 31}))
        detail = await request(guid="com.deathweasel.bepinex.materialeditor.studio", detail=True)
        assert detail["type"] == "success" and detail["total"] == 1 and detail["data"][0] == by_guid["com.deathweasel.bepinex.materialeditor.studio"], detail
        assert all(d["satisfied"] for d in detail["data"][0]["dependencies"] if d["hard"]), detail
        print(json.dumps({"test": "plugin_exact_guid_and_dependencies", "status": "PASS", "guid": detail["data"][0]["guid"]}))
        query = await request(query="TIMELINE", limit=200)
        assert query["type"] == "success"
        assert "com.joan6694.illusionplugins.timeline" in [p["guid"] for p in query["data"]]
        assert all("dependencies" not in p and "assembly" not in p for p in query["data"]), query
        print(json.dumps({"test": "plugin_filter_compact", "status": "PASS", "matches": query["total"]}))
        for payload, code in [
            ({"limit": 201}, "invalid_pagination"),
            ({"offset": -1}, "invalid_pagination"),
            ({"query": "x", "guid": "x"}, "invalid_filter"),
            ({"guid": "KKStudioSocket.nonexistent"}, "plugin_not_loaded"),
        ]:
            err = await request(**payload)
            assert err["type"] == "error" and err["code"] == code, err
        print(json.dumps({"test": "plugin_validation", "status": "PASS", "cases": 4}))
        out_of_range = await request(offset=total + 100)
        assert out_of_range["type"] == "success" and out_of_range["data"] == [] and "nextOffset" not in out_of_range, out_of_range
        print(json.dumps({"test": "plugin_empty_page", "status": "PASS"}))
        failures = [{"plugin": p["guid"], **d} for p in items for d in p.get("dependencies", []) if d["hard"] and not d["satisfied"]]
        print(json.dumps({"test": "dependency_audit", "unsatisfiedHardDependencies": failures}))
        if len(sys.argv) > 1:
            pathlib.Path(sys.argv[1]).write_text(json.dumps(items, indent=2), encoding="utf-8")


if __name__ == "__main__":
    asyncio.run(main())
