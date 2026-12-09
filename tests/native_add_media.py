"""Verify native Background and Frame selection on runner-owned synthetic PNGs."""
import asyncio
import json
import sys
import websockets


async def main():
    fixture = sys.argv[1]
    assert fixture.startswith("KKStudioSocket_Fixture_") and fixture.endswith(".png")
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=4) as ws:
        async def raw(expect=None, **p):
            await ws.send(json.dumps(p))
            r = json.loads(await asyncio.wait_for(ws.recv(), 25))
            if expect:
                assert r["type"] == "error" and r["code"] == expect, r
                return
            assert r["type"] == "success", r
            return r.get("data", r)

        async def add(action, **p):
            return await raw(type="ui", adapter="nativeAdd", action=action, **p)

        async def workspace(action, **p):
            return await raw(type="ui", adapter="nativeWorkspace", action=action, **p)

        def passed(test, **p):
            print(json.dumps(dict(test=test, status="PASS", **p)), flush=True)

        assert await raw(type="tree") == []
        original = await workspace("menu")
        await workspace("setTab", option="add")
        p0 = await add("panels")

        async def panel(kind):
            await workspace("setTab", option="add")
            p = await add("panels")
            rows = [x for x in p["panels"] if x["id"].lower() == kind or x["name"].lower().endswith("_" + kind)]
            assert len(rows) == 1, p
            row = rows[0]
            assert row["enabled"] and row["bindingVerified"], row
            q = await add("setPanel", row=p["selected"], number=row["row"])
            assert q["selected"] == row["row"], q

        async def catalog(kind):
            return await add("mediaCatalog", option=kind, search=fixture, limit=10)

        async def select(kind, r, current, **override):
            args = dict(option=kind, row=r["row"], name=r["name"], itemKey=r["itemKey"],
                        number=current, value=True, objectIds=[])
            args.update(override)
            return await add("setMedia", **args)

        loaded = set()
        try:
            for kind, dims in (("background", (13, 17)), ("frame", (19, 23))):
                await panel(kind)
                a = await catalog(kind)
                initial = a["state"]
                assert initial["model"] == "" and initial["selected"] == -1 and not initial["visible"], initial
                assert len(a["items"]) == a["total"] == 2, a
                none = next(x for x in a["items"] if x["none"])
                r = next(x for x in a["items"] if not x["none"])
                assert r["name"] == fixture and r["enabled"] and none["enabled"] and none["selected"] and none["green"], a
                q = await add("mediaCatalog", option=kind, search=fixture, limit=1, offset=1)
                assert q["total"] == 2 and q["items"] == a["items"][1:2], q
                passed("native_add_media_discovery", control=kind, total=a["total"])
                await select(kind, r, 999, expect="selection_mismatch")
                await select(kind, r, -1, itemKey="stale", expect="selection_mismatch")
                await select(kind, r, -1, name="../" + fixture, expect="selection_mismatch")
                await select(kind, r, -1, objectIds=[999], expect="selection_mismatch")
                assert (await add("mediaState", option=kind)) == initial
                loaded.add(kind)
                s = await select(kind, r, -1)
                assert s["selected"] == r["row"] and s["model"] == fixture and s["visible"] and s["renderEnabled"], s
                assert s["texturePresent"] and (s["width"], s["height"]) == dims, s
                if kind == "frame":
                    assert s["cameraEnabled"], s
                q = await catalog(kind)
                assert [x["row"] for x in q["items"] if x["selected"] and x["green"]] == [r["row"]], q
                passed("native_add_media_load", control=kind, width=s["width"], height=s["height"], cameraEnabled=s.get("cameraEnabled"))
                # Clear through the actual native none row.
                s = await select(kind, none, r["row"])
                assert s["selected"] == -1 and s["model"] == "" and not s["visible"] and not s["renderEnabled"], s
                if kind == "frame":
                    assert not s["texturePresent"] and not s["cameraEnabled"], s
                else:
                    assert s["texturePresent"] and (s["width"], s["height"]) == dims, s
                loaded.remove(kind)
                passed("native_add_media_clear", control=kind, texturePresent=s["texturePresent"], cameraEnabled=s.get("cameraEnabled"))
        finally:
            for kind in list(loaded):
                await panel(kind)
                a = await catalog(kind)
                none = next(x for x in a["items"] if x["none"])
                if a["state"]["model"] == fixture:
                    await select(kind, none, a["state"]["selected"])
            await workspace("setTab", option="add")
            p = await add("panels")
            if p["selected"] != p0["selected"]:
                await add("setPanel", row=p["selected"], number=p0["selected"])
            await workspace("setTab", option=original["tab"])
            assert await raw(type="tree") == []
        passed("native_add_media_cleanup")


if __name__ == "__main__":
    asyncio.run(main())
