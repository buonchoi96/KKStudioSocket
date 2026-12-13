"""Verify rotation and scale factor persistence through native scene reload on owned cubes."""
import asyncio
import json
import math
import time

import websockets


async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            r = json.loads(await asyncio.wait_for(ws.recv(), 25))
            assert r["type"] == "success", r
            return r

        async def ui(action, adapter="nodesConstraints", **p):
            return (await raw(type="ui", adapter=adapter, action=action, **p))["data"]

        def passed(test, **p):
            print(json.dumps(dict(test=test, status="PASS", **p)), flush=True)

        def key(c):
            return {k: c[k] for k in ("row", "parentId", "objectId", "name")}

        def near(a, b, channel):
            return len(a) == len(b) and all(
                abs((x-y+180) % 360-180) < .08 if channel == "rotation"
                else math.isclose(x, y, abs_tol=.025)
                for x, y in zip(a, b))

        async def update(oid, channel, v):
            field = "rot" if channel == "rotation" else "scale"
            await raw(type="update", command="transform", id=oid, **{field: v})

        async def observe(oid, channel, wanted):
            end = time.monotonic()+8
            while True:
                root = await ui("readRoot", objectId=oid)
                if near(root[channel], wanted, channel):
                    break
                assert time.monotonic() < end, (root, wanted)
                await asyncio.sleep(.1)
            field = "rot" if channel == "rotation" else "scale"
            tree = (await raw(type="tree", id=oid))["data"][0]["objectInfo"]["transform"][field]
            assert near(tree, wanted, channel), (tree, wanted)
            return dict(root=root[channel], tree=tree)

        async def reload(c, channel, baseline, enabled, factor, parent_value, driven):
            # Save native extended data, then remove the live constraint before
            # loading; require absence so a surviving live row cannot prove persistence.
            pair = dict(parentId=c["parentId"], objectId=c["objectId"])
            slot = await ui("save", adapter="sceneFixture", **pair)
            assert slot["bytes"] > 0 and len(slot["sha256"]) == 64, slot
            await ui("remove", **key(c))
            assert (await ui("state"))["total"] == 0
            await update(pair["parentId"], channel, baseline)
            await ui("close")
            loaded = await ui("load", adapter="sceneFixture", option=slot["slot"], **pair)
            assert loaded["objectCount"] == 2 and loaded["slot"] == slot["slot"], loaded
            await ui("open")
            await ui("search", search="")
            deadline = time.monotonic()+15
            while True:
                rows = (await ui("constraints"))["items"]
                if len(rows) == 1 and rows[0].get("parentId") is not None and rows[0].get("objectId") is not None:
                    break
                assert time.monotonic() < deadline, rows
                await asyncio.sleep(.2)
            restored = rows[0]
            assert restored["name"] == c["name"] and restored["enabled"] == enabled, restored
            assert all(restored[k] == (k == channel) for k in ("position", "rotation", "scale")), restored
            assert restored["parentId"] != restored["objectId"], restored
            adv = await ui("advancedState", category=channel, **key(restored))
            assert adv["factor"] == factor and not adv["mirror"] and adv["axes"] == [True]*3 and adv["resetOriginal"], adv
            parent = await observe(restored["parentId"], channel, parent_value)
            child = await observe(restored["objectId"], channel, driven if enabled else baseline)
            return restored, dict(snapshot=slot, restored=restored, advanced=adv, parent=parent, child=child)

        async def cleanup():
            await ui("open")
            await ui("search", search="")
            for c in reversed((await ui("constraints"))["items"]):
                await ui("remove", **key(c))
            for n in reversed((await raw(type="tree"))["data"]):
                await raw(type="delete", id=n["objectInfo"]["id"])
            assert (await ui("state"))["total"] == 0 and (await raw(type="tree"))["data"] == []

        initial = await ui("state")
        assert initial["total"] == 0 and (await raw(type="tree"))["data"] == []
        try:
            for channel in ("rotation", "scale"):
                await ui("open")
                await ui("search", search="")
                ids = [(await raw(type="add", command="item", group=0, category=0, itemId=1))["objectId"] for _ in range(2)]
                parent, child = ids
                await asyncio.sleep(.4)
                baseline = [0,0,0] if channel == "rotation" else [1,1,1]
                factor = .5 if channel == "rotation" else 2
                p1 = [0,30,0] if channel == "rotation" else [2,2,2]
                d1 = [0,15,0] if channel == "rotation" else [4,4,4]
                p2 = [0,60,0] if channel == "rotation" else [3,3,3]
                d2 = [0,30,0] if channel == "rotation" else [9,9,9]
                p3 = [0,40,0] if channel == "rotation" else [2.5,2.5,2.5]
                d3 = [0,20,0] if channel == "rotation" else [6.25,6.25,6.25]
                for oid in ids:
                    await update(oid, channel, baseline)
                    await observe(oid, channel, baseline)
                base = dict(parentId=parent, objectId=child, name="NC_FactorPersist_"+channel)
                await ui("prepareRootDraft", option=channel, **base)
                draft = await ui("setChannelAdvanced", category=channel, option="factor", number=factor, **base)
                assert draft["factor"] == factor, draft
                c = await ui("addDraft", **base)
                await update(parent, channel, p1)
                await observe(child, channel, d1)
                c = await ui("setEnabled", value=False, **key(c))
                await observe(child, channel, baseline)
                c, ev = await reload(c, channel, baseline, False, factor, p1, d1)
                c = await ui("setEnabled", value=True, **key(c))
                ev["reenabled"] = await observe(c["objectId"], channel, d1)
                passed("nodes_factor_disabled_persistence", channel=channel, **ev)
                await update(c["parentId"], channel, p2)
                await observe(c["objectId"], channel, d2)
                c, ev = await reload(c, channel, baseline, True, factor, p2, d2)
                await update(c["parentId"], channel, p3)
                ev["subsequent_driver"] = await observe(c["objectId"], channel, d3)
                passed("nodes_factor_enabled_persistence", channel=channel, **ev)
                await cleanup()
        finally:
            await cleanup()
            await ui("search", search=initial["search"])
            if not initial["open"]:
                await ui("close")
            assert (await ui("state")) == initial
            passed("nodes_factor_persistence_cleanup")


if __name__ == "__main__":
    asyncio.run(main())
