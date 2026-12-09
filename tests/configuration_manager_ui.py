"""Native Configuration Manager UI E2E, against a disposable Studio launch."""
import asyncio
import configparser
import json
import pathlib
import sys
import time
import websockets

URL = "ws://127.0.0.1:8765/ws"
GUID = "MarC0.FPSCounter"

async def main():
    async with websockets.connect(URL, open_timeout=3) as ws:
        serial = 0

        async def request(action, expect=None, **kwargs):
            nonlocal serial
            serial += 1
            rid = "config-e2e-" + str(serial)
            message = {"type": "ui", "adapter": "configurationManager", "action": action, "requestId": rid, **kwargs}
            await ws.send(json.dumps(message))
            response = json.loads(await asyncio.wait_for(ws.recv(), 30 if action in ("open", "filter", "debug", "search") else 12))
            assert response.get("requestId") == rid, response
            if expect:
                assert response["type"] == "error" and response["code"] == expect, response
                return response
            assert response["type"] == "success", response
            return response["data"]

        def passed(name, **evidence):
            print(json.dumps({"test": name, "status": "PASS", **evidence}), flush=True)

        def read_cfg():
            parser = configparser.ConfigParser(interpolation=None)
            parser.read(sys.argv[1], encoding="utf-8-sig")
            hits = [parser.getboolean(s, "Enable") for s in parser.sections() if parser.has_option(s, "Enable")]
            assert len(hits) == 1, parser.sections()
            return hits[0]

        async def cfg_readback(expected):
            deadline = time.monotonic() + 4
            while True:
                if read_cfg() == expected:
                    return
                assert time.monotonic() < deadline, "Independent config readback mismatch"
                await asyncio.sleep(0.1)

        discovery = await request("discover")
        assert any(a["id"] == "configurationManager" and a["available"] for a in discovery), discovery
        passed("adapter_discovery")
        initial = await request("state")
        original = None
        key = None
        group_before = None
        try:
            opened = await request("open")
            assert opened["open"] and (await request("state"))["open"], opened
            passed("native_open", groups=opened["groups"])
            found = await request("search", search="FPS Counter")
            assert found["search"] == "FPS Counter" and not found["filtersEnabled"], found
            g = await request("groups", guid=GUID)
            assert g["total"] == 1 and g["items"][0]["guid"] == GUID and not g["items"][0]["collapsed"], g
            passed("search_filtered_group", group=g["items"][0])
            await request("filter", filter="normal", value=False, expect="control_disabled")
            await request("collapse", guid=GUID, value=True, expect="control_disabled")
            passed("disabled_controls")
            settings = await request("settings", guid=GUID, limit=100)
            matches = [s for s in settings["items"] if s["name"].lower() == "enable" and s["booleanWritable"]]
            assert len(matches) == 1, settings
            row = matches[0]
            key = {"guid": GUID, "category": row["category"], "name": row["name"]}
            original = (await request("getBoolean", **key))["value"]
            assert original == read_cfg(), {"original": original, "cfg": read_cfg()}
            passed("settings_discovery_and_read", key=key, original=original)
            changed = await request("setBoolean", value=not original, **key)
            assert changed["value"] == (not original), changed
            assert (await request("getBoolean", **key))["value"] == (not original)
            await cfg_readback(not original)
            passed("set_boolean_independent_config_readback", value=not original)
            reset = await request("resetBoolean", **key)
            await cfg_readback(reset["value"])
            assert reset["value"] is False, reset
            passed("reset_boolean_independent_config_readback", value=reset["value"])
            await request("setBoolean", value=original, **key)
            await cfg_readback(original)
            original = None

            cleared = await request("search", search="")
            assert cleared["search"] == "" and cleared["filtersEnabled"], cleared
            for f in ("normal", "shortcuts", "advanced"):
                new = await request("filter", filter=f, value=not initial[f])
                assert new[f] == (not initial[f]), new
                assert (await request("state"))[f] == (not initial[f])
                restored = await request("filter", filter=f, value=initial[f])
                assert restored[f] == initial[f], restored
                passed("filter_" + f, changed=not initial[f], restored=initial[f])
            await request("filter", filter="normal", value=True)
            g = await request("groups", guid=GUID)
            assert g["total"] == 1, g
            group_before = g["items"][0]["collapsed"]
            await request("collapse", guid=GUID, value=True)
            assert (await request("groups", guid=GUID))["items"][0]["collapsed"]
            await request("settings", guid=GUID, expect="group_collapsed")
            await request("collapse", guid=GUID, value=False)
            assert not (await request("groups", guid=GUID))["items"][0]["collapsed"]
            assert (await request("settings", guid=GUID))["total"] > 0
            passed("collapse_expand_native_group")
            await request("collapse", guid=GUID, value=group_before)
            group_before = None
            page = await request("groups", limit=1)
            assert len(page["items"]) == 1 and page["total"] > 1 and page["nextOffset"] == 1, page
            second = await request("groups", offset=1, limit=1)
            assert second["items"][0]["guid"] != page["items"][0]["guid"], second
            await request("groups", limit=201, expect="invalid_pagination")
            await request("groups", adapter="missing", expect="unknown_adapter")
            passed("pagination_and_validation")
            # Preserve the actual per-group collapse state, not only the persisted default.
            for f in ("normal", "shortcuts", "advanced"):
                await request("filter", filter=f, value=initial[f])

            async def all_groups():
                result = []
                offset = 0
                while True:
                    page = await request("groups", offset=offset, limit=200)
                    result.extend(page["items"])
                    if "nextOffset" not in page:
                        assert len(result) == page["total"], page
                        return result
                    offset = page["nextOffset"]

            before_groups = await all_groups()
            assert before_groups
            try:
                for value in (True, False):
                    state = await request("collapseAll", value=value)
                    assert state["collapsedDefault"] == value
                    groups = await all_groups()
                    assert len(groups) == len(before_groups)
                    assert all(g["collapsed"] == value for g in groups)
                    assert (await request("state"))["collapsedDefault"] == value
                passed("collapse_expand_all", groups=len(before_groups))
                toggled = await request("debug", value=not initial["debug"])
                assert toggled["debug"] == (not initial["debug"])
                assert (await request("state"))["debug"] == (not initial["debug"])
                assert len(await all_groups()) == toggled["groups"]
                restored = await request("debug", value=initial["debug"])
                assert restored["debug"] == initial["debug"]
                passed("debug_toggle_and_list_rebuild", groups=toggled["groups"])
            finally:
                await request("debug", value=initial["debug"])
                await request("collapseAll", value=initial["collapsedDefault"])
                for g in before_groups:
                    if g["collapsed"] != initial["collapsedDefault"]:
                        await request("collapse", guid=g["guid"], value=g["collapsed"])
                actual = {g["guid"]: g["collapsed"] for g in await all_groups()}
                expected = {g["guid"]: g["collapsed"] for g in before_groups}
                assert actual == expected, {"expected": expected, "actual": actual}
                passed("all_group_states_restored")
        finally:
            await request("open")
            if original is not None and key:
                await request("search", search="FPS Counter")
                await request("setBoolean", value=original, **key)
                await cfg_readback(original)
            await request("search", search="")
            if group_before is not None:
                await request("filter", filter="normal", value=True)
                await request("collapse", guid=GUID, value=group_before)
            for f in ("normal", "shortcuts", "advanced"):
                await request("filter", filter=f, value=initial[f])
            await request("search", search=initial["search"])
            await request("close")
            assert not (await request("state"))["open"]
            await request("groups", expect="window_closed")
            if initial["open"]:
                await request("open")
            final = await request("state")
            assert all(final[x] == initial[x] for x in ("open", "search", "normal", "shortcuts", "advanced", "debug", "collapsedDefault")), final
            passed("native_close_and_restore")

if __name__ == "__main__":
    asyncio.run(main())
