"""Verify native character browser with generated metadata-only card fixtures."""
import asyncio
import hashlib
import json
import pathlib
import shutil
import sys

import websockets


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


async def main():
    fixture_id, stage, game = sys.argv[1:]
    stage, game = pathlib.Path(stage), pathlib.Path(game)
    assert fixture_id.startswith("KKStudioSocket_Fixture_")
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=4) as ws:
        async def raw(expect=None, **p):
            await ws.send(json.dumps(p))
            r = json.loads(await asyncio.wait_for(ws.recv(), 35))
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
        files = []
        try:
            for sex in ("male", "female"):
                for slot in (0, 1):
                    expected = f"{fixture_id}_{sex}_{slot}.png"
                    q = await add("generateCardFixture", option=sex, row=slot, value=True, objectIds=[])
                    assert q["name"] == expected and q["sex"] == (sex == "female"), q
                    src = stage / expected
                    dest = game / "UserData" / "chara" / sex / expected
                    assert digest(src) == q["sha256"]
                    with src.open("rb") as a, dest.open("xb") as b:
                        shutil.copyfileobj(a, b)
                    files.append((src, dest))
                    assert digest(dest) == digest(src)
            passed("native_character_fixture_metadata", count=len(files))
            for sex in ("male", "female"):
                await workspace("setTab", option="add")
                p = await add("panels")
                row = next(x for x in p["panels"] if x["id"] == "character:" + str(int(sex == "female")))
                await add("setPanel", row=p["selected"], number=row["row"])
                async def catalog(**args):
                    return await add("characterCatalog", option=sex, search=fixture_id, **args)
                async def state():
                    return await add("characterState", option=sex)
                async def ready():
                    for _ in range(30):
                        try:
                            s = await state()
                            if not s["delayed"]:
                                return s
                        except AssertionError as e:
                            if "not_ready" not in str(e):
                                raise
                        await asyncio.sleep(.2)
                    raise AssertionError("Character browser not ready")
                s = await ready()
                a = await catalog(limit=10)
                print(json.dumps(dict(test="native_character_inventory", status="OBSERVED", sex=sex,
                                      total=a["total"], state=a["state"], fixtureRows=a["items"])), flush=True)
                assert a["total"] == len(a["items"]) == 2, a
                assert all(r["bound"] and r["enabled"] for r in a["items"]), a
                assert a["state"]["sex"] == (sex == "female")
                assert a["state"]["loadBinding"] and a["state"]["changeBinding"]
                page = await catalog(limit=1, offset=1)
                assert page["total"] == 2 and page["items"] == a["items"][1:2], page
                passed("native_character_discovery", sex=sex)
                r = next(x for x in a["items"] if x["file"].endswith("_0.png"))
                args = dict(option=sex, row=r["row"], name=r["file"], itemKey=r["itemKey"])
                await add("selectCharacter", **dict(args, itemKey="stale"), number=s["selected"], expect="selection_mismatch")
                await add("selectCharacter", **args, number=9999, expect="selection_mismatch")
                s = await add("previewCharacter", **args)
                assert s["thumbnailVisible"] and s["width"] == (15 if sex == "male" else 21) and s["height"] == 19, s
                passed("native_character_preview", sex=sex, width=s["width"], height=s["height"])
                s = await add("selectCharacter", **args, number=s["selected"])
                assert s["selected"] == r["row"] and s["loadEnabled"] and not s["changeEnabled"], s
                assert [x["row"] for x in (await catalog())["items"] if x["selected"]] == [r["row"]]
                passed("native_character_select", sex=sex)
                s = await ready()
                for sortrow in (0, 1):
                    orders = []
                    for _ in range(2):
                        before = await catalog()
                        old = before["state"]
                        assert old["sorts"][sortrow]["bound"] and old["sorts"][sortrow]["enabled"], old
                        s = await add("sortCharacter", option=sex, row=sortrow, number=old["sortKind"])
                        assert s["selected"] == -1 and not s["loadEnabled"] and not s["changeEnabled"]
                        assert s["sortKind"] == sortrow
                        after = await catalog()
                        assert len(after["items"]) == 2 and not any(x["selected"] for x in after["items"])
                        orders.append([x["file"] for x in after["items"]])
                    assert orders[0] == list(reversed(orders[1])), orders
                    passed("native_character_sort", sex=sex, row=sortrow)
                assert await raw(type="tree") == []
        finally:
            await workspace("setTab", option="add")
            p = await add("panels")
            if p["selected"] != p0["selected"]:
                await add("setPanel", row=p["selected"], number=p0["selected"])
            await workspace("setTab", option=original["tab"])
            # Runner removes published cards only after closing Studio.
        passed("native_character_cleanup")


if __name__ == "__main__":
    asyncio.run(main())
