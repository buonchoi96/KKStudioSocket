"""StudioSelectNewObjectOnCopy: native duplicate selection with configuration A/B/A."""
import asyncio
import configparser
import json
import pathlib
import sys
import time
import websockets

GUID = "org.njaecha.plugins.selectnewobjectoncopy"
KEY = dict(guid=GUID, category="_General_", name="plugin enabled")


async def main():
    path = pathlib.Path(sys.argv[1])
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            r = json.loads(await asyncio.wait_for(ws.recv(), 35))
            assert r["type"] == "success", r
            return r.get("data", r)

        async def ui(adapter, action, **p):
            return await raw(type="ui", adapter=adapter, action=action, **p)

        async def work(action, **p):
            return await ui("nativeWorkspace", action, **p)

        async def cfg(action, **p):
            return await ui("configurationManager", action, **p)

        def passed(test, **p):
            print(json.dumps(dict(test=test, status="PASS", **p)), flush=True)

        async def ids():
            return sorted(n["objectInfo"]["id"] for n in await raw(type="tree"))

        async def disk(expected):
            deadline = time.monotonic() + 5
            while True:
                c = configparser.ConfigParser(interpolation=None)
                c.read(path, encoding="utf-8-sig")
                if c.has_option(KEY["category"], KEY["name"]) and c.getboolean(KEY["category"], KEY["name"]) is expected:
                    return
                assert time.monotonic() < deadline, (expected, c.sections())
                await asyncio.sleep(.1)

        async def visible(target):
            s = await work("toolbarState")
            if s["visible"] == target:
                return
            v = s["visibility"]
            b = v["reopen"] if target else next(x for x in s["buttons"] if x["option"] == "close")
            await work("setToolbarVisible", row=b["row"], name=b["name"], number=int(v["flag"]), value=target)

        assert await ids() == []
        wi = await work("menu")
        ci = await cfg("state")
        initial_visible = (await work("toolbarState"))["visible"]
        original = None
        try:
            await visible(True)
            await cfg("open")
            await cfg("search", search="StudioSelectNewObjectOnCopy")
            page = await cfg("settings", guid=GUID, limit=100)
            matches = [x for x in page["items"] if x["category"] == KEY["category"] and x["name"] == KEY["name"]]
            assert len(matches) == 1 and matches[0]["booleanWritable"], page
            original = (await cfg("getBoolean", **KEY))["value"]
            await disk(original)
            objects = [(await raw(type="add", command="item", group=0, category=0, itemId=1))["objectId"] for _ in range(2)]
            source, sentinel = objects
            await raw(type="update", command="transform", id=source, pos=[2,3,4], rot=[10,20,30], scale=[1.2,1.4,1.6])
            results = []
            for enabled in (False, True, False):
                await cfg("open")
                await cfg("search", search="StudioSelectNewObjectOnCopy")
                assert (await cfg("setBoolean", **KEY, value=enabled))["value"] is enabled
                await disk(enabled)
                await cfg("close")
                await work("select", objectIds=[source])
                s = await work("toolbarState")
                assert s["objectIds"] == [source] and s["guideIds"] == [source], s
                b = next(x for x in s["buttons"] if x["option"] == "duplicate")
                assert b["bound"] and b["enabled"] and b["supported"], b
                r = await work("invokeToolbar", option="duplicate", row=b["row"], name=b["name"],
                               selectionIds=[source], objectIds=await ids(), value=True)
                assert len(r["addedIds"]) == 1 and not r["removedIds"], r
                clone = r["addedIds"][0]
                assert sorted(objects+[clone]) == await ids(), r
                await asyncio.sleep(.5)
                after = await work("toolbarState")
                chosen = after["objectIds"]
                guide = after["guideIds"]
                assert sentinel not in chosen and sentinel not in guide, after
                if enabled:
                    assert chosen == [clone] and guide == [clone], after
                else:
                    assert clone not in chosen and clone not in guide, after
                results.append(dict(enabled=enabled, source=source, clone=clone, selection=chosen, guide=guide))
                await raw(type="delete", id=clone)
                assert await ids() == sorted(objects)
            passed("copy_selection_boolean_ab_a", results=results)
        finally:
            if original is not None:
                await cfg("open")
                await cfg("search", search="StudioSelectNewObjectOnCopy")
                assert (await cfg("setBoolean", **KEY, value=original))["value"] is original
                await disk(original)
            for oid in reversed(await ids()):
                await raw(type="delete", id=oid)
            await visible(initial_visible)
            await work("setTab", option=wi["tab"])
            await cfg("search", search=ci["search"])
            if not ci["open"]:
                await cfg("close")
            assert await ids() == [] and await cfg("state") == ci
            passed("copy_selection_cleanup", original=original)


if __name__ == "__main__":
    asyncio.run(main())
