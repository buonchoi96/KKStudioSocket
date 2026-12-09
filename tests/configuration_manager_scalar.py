"""Typed native Configuration Manager E2E with independent persisted config readback."""
import asyncio
import configparser
import json
import math
import pathlib
import sys
import time
import websockets

URL = "ws://127.0.0.1:8765/ws"

async def main():
    cfg_root = pathlib.Path(sys.argv[1])
    async with websockets.connect(URL, open_timeout=3) as ws:
        async def request(action, expect=None, **kwargs):
            await ws.send(json.dumps({"type":"ui","adapter":"configurationManager","action":action,**kwargs}))
            r = json.loads(await asyncio.wait_for(ws.recv(), 10))
            if expect:
                assert r["type"] == "error" and r["code"] == expect, r
                return
            assert r["type"] == "success", r
            return r["data"]

        def passed(name, **evidence):
            print(json.dumps({"test":name,"status":"PASS",**evidence}), flush=True)

        def disk(guid, category, name):
            parser = configparser.ConfigParser(interpolation=None)
            parser.read(cfg_root / (guid + ".cfg"), encoding="utf-8-sig")
            return parser[category][name]

        def equal(a, b):
            if isinstance(b, (int, float)):
                return math.isclose(float(a), b, rel_tol=1e-6, abs_tol=1e-6)
            return a == b

        async def verify_disk(key, expected):
            deadline = time.monotonic() + 4
            while not equal(disk(**key), expected):
                assert time.monotonic() < deadline, (key, expected, disk(**key))
                await asyncio.sleep(.1)

        initial = await request("state")
        try:
            await request("open")
            fixtures = [
                ("FPS Counter", "MarC0.FPSCounter", "Interface", "Screen position", "UpperLeft"),
                ("StudioWindowResize", "StudioWindowResize", "Expand", "Amount of height expansion", 0.4),
                ("Graphics Settings", "keelhauled.graphicssettings", "Rendering", "Pixel light count", 8),
            ]
            for search, guid, category, name, alternate in fixtures:
                await request("search", search=search)
                key = dict(guid=guid, category=category, name=name)
                page = await request("settings", guid=guid, limit=200)
                found = [s for s in page["items"] if s["category"] == category and s["name"] == name]
                assert len(found) == 1 and found[0]["scalarWritable"], (key, page)
                original = await request("getScalar", **key)
                print(json.dumps({"fixture":key,"original":original}), flush=True)
                await verify_disk(key, original["value"])
                if original["value"] == alternate:
                    alternate = original["defaultValue"]
                assert not equal(alternate, original["value"]), original
                field = "option" if original["kind"] == "enum" else "number"
                try:
                    changed = await request("setScalar", **key, **{field:alternate})
                    assert equal(changed["value"], alternate), changed
                    assert equal((await request("getScalar", **key))["value"], alternate)
                    await verify_disk(key, alternate)
                    passed("scalar_set_and_disk_readback", key=key, value=alternate)
                    if original["kind"] == "enum":
                        await request("setScalar", **key, option="__not_a_named_option__", expect="invalid_value")
                    else:
                        await request("setScalar", **key, number=original["max"]+1, expect="invalid_value")
                        if found[0]["kind"] == "Int32":
                            await request("setScalar", **key, number=1.5, expect="invalid_value")
                    assert equal((await request("getScalar", **key))["value"], alternate)
                    await verify_disk(key, alternate)
                    passed("scalar_invalid_value_rejected", key=key)
                    reset = await request("resetScalar", **key)
                    assert equal(reset["value"], original["defaultValue"])
                    await verify_disk(key, original["defaultValue"])
                    passed("scalar_reset_and_disk_readback", key=key, value=reset["value"])
                finally:
                    await request("setScalar", **key, **{field:original["value"]})
                    await verify_disk(key, original["value"])
                    passed("scalar_restored", key=key)
        finally:
            await request("search", search=initial["search"])
            if not initial["open"]:
                await request("close")
            final = await request("state")
            assert final == initial, (initial, final)
            passed("scalar_window_restored")

if __name__ == "__main__":
    asyncio.run(main())
