"""Verify native character browser with generated stock card fixtures."""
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
                    q = await add("generateCardFixture", option=sex, row=slot, filter="stock", value=True, objectIds=[])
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
                # Force native refresh after selecting a card; old row tokens must expire.
                before = await catalog()
                old = before["items"][0]
                args = dict(option=sex, row=old["row"], name=old["file"], itemKey=old["itemKey"])
                s = await add("selectCharacter", **args, number=before["state"]["selected"])
                s = await ready()
                await add("refreshCharacter", **args, number=s["selected"], value=False, expect="selection_mismatch")
                await add("refreshCharacter", **dict(args, itemKey="stale"), number=s["selected"], value=True, expect="selection_mismatch")
                s = await add("refreshCharacter", **args, number=s["selected"], value=True)
                assert s["selected"] == -1 and s["sortKind"] == 0 and not s["thumbnailVisible"], s
                assert not s["loadEnabled"] and not s["changeEnabled"], s
                after = await catalog()
                assert sorted(r["file"] for r in after["items"]) == sorted(r["file"] for r in before["items"])
                assert all(r["bound"] and r["enabled"] and not r["selected"] for r in after["items"]), after
                assert set(r["itemKey"] for r in before["items"]).isdisjoint(r["itemKey"] for r in after["items"])
                await add("selectCharacter", **args, number=-1, expect="selection_mismatch")
                s = await add("refreshCharacter", option=sex, number=-1, value=True)
                assert s["selected"] == -1 and not s["loadEnabled"] and not s["changeEnabled"]
                passed("native_character_refresh", sex=sex)
                # Verify actual stock model load/change with an unrelated cube sentinel.
                cube = None
                actor = None
                async def open_panel():
                    await workspace("setTab", option="add")
                    p = await add("panels")
                    row = next(x for x in p["panels"] if x["id"] == "character:" + str(int(sex == "female")))
                    if p["selected"] != row["row"]:
                        await add("setPanel", row=p["selected"], number=row["row"])
                    await ready()

                async def choose(slot):
                    a = await catalog()
                    r = next(x for x in a["items"] if x["file"].endswith(f"_{slot}.png"))
                    args = dict(option=sex, row=r["row"], name=r["file"], itemKey=r["itemKey"])
                    s = await ready()
                    await add("selectCharacter", **args, number=s["selected"])
                    await ready()
                    return dict(args, number=r["row"], value=True)

                async def roots():
                    return sorted(x["objectInfo"]["id"] for x in await raw(type="tree"))

                async def model(oid, filename, tag):
                    for _ in range(40):
                        q = await add("characterObjectState", objectId=oid)
                        if q["rootPresent"] and q["bodyPresent"] and q["rendererCount"] > 0 and q["bodyRendererCount"] > 0:
                            assert q["objectId"] == oid and q["sex"] == int(sex == "female"), q
                            assert q["file"] == filename and tag in q["characterName"] and tag in q["treeName"], q
                            return q
                        await asyncio.sleep(.25)
                    raise AssertionError("Native character renderer not ready")

                try:
                    assert await roots() == []
                    cube = (await raw(type="add", command="item", group=0, category=0, itemId=1))["objectId"]
                    await raw(type="update", command="transform", id=cube, pos=[3, 7, -2])
                    await asyncio.sleep(.2)
                    selected = (await workspace("selection"))["objectIds"]
                    if selected:
                        await workspace("clearSelection", objectIds=selected)
                    await open_panel()
                    first = await choose(0)
                    sentinel = await workspace("readNode", objectId=cube)
                    await add("loadCharacter", **dict(first, value=False), objectIds=[cube], expect="selection_mismatch")
                    await add("loadCharacter", **dict(first, itemKey="stale"), objectIds=[cube], expect="selection_mismatch")
                    await add("loadCharacter", **first, objectIds=[], expect="selection_mismatch")
                    assert await roots() == [cube]
                    q = await add("loadCharacter", **first, objectIds=[cube])
                    actor = q["objectId"]
                    assert actor != cube and await roots() == sorted([cube, actor])
                    loaded = await model(actor, first["name"], "Alpha")
                    passed("native_character_load", sex=sex, rendererCount=loaded["rendererCount"], bodyRendererCount=loaded["bodyRendererCount"])
                    await workspace("select", objectIds=[actor])
                    await open_panel()
                    second = await choose(1)
                    s = await ready()
                    assert s["changeEnabled"], s
                    # Deselect through TreeNodeCtrl.DeselectNode, not a replacement selection.
                    cleared = await workspace("clearSelection", objectIds=[actor])
                    assert not cleared["objectIds"] and not cleared["guideIds"], cleared
                    await open_panel()
                    s = await ready()
                    assert s["selected"] == second["row"] and s["loadEnabled"] and not s["changeEnabled"], s
                    await add("changeCharacter", **second, objectId=actor, objectIds=[cube, actor], expect="selection_mismatch")
                    await workspace("select", objectIds=[actor])
                    await open_panel()
                    assert (await ready())["changeEnabled"]
                    passed("native_character_deselect_listener", sex=sex)
                    # Exercise the native tree selection listener without reselecting a card.
                    await workspace("select", objectIds=[cube])
                    await open_panel()
                    s = await ready()
                    assert s["selected"] == second["row"] and not s["changeEnabled"] and s["loadEnabled"], s
                    await add("changeCharacter", **second, objectId=actor, objectIds=[cube, actor], expect="selection_mismatch")
                    await workspace("select", objectIds=[actor, cube])
                    await open_panel()
                    await add("changeCharacter", **second, objectId=actor, objectIds=[cube, actor], expect="selection_mismatch")
                    await workspace("select", objectIds=[actor])
                    await open_panel()
                    s = await ready()
                    assert s["selected"] == second["row"] and s["changeEnabled"] and s["loadEnabled"], s
                    passed("native_character_tree_listener", sex=sex)
                    await add("changeCharacter", **dict(second, value=False), objectId=actor, objectIds=[cube, actor], expect="selection_mismatch")
                    await add("changeCharacter", **second, objectId=cube, objectIds=[cube, actor], expect="unsupported_object")
                    assert (await add("characterObjectState", objectId=actor))["file"] == first["name"]
                    q = await add("changeCharacter", **second, objectId=actor, objectIds=[cube, actor])
                    assert q["objectId"] == actor and await roots() == sorted([cube, actor]), q
                    changed = await model(actor, second["name"], "Zulu")
                    assert changed["characterName"] != loaded["characterName"]
                    assert (await workspace("readNode", objectId=cube))["worldPosition"] == sentinel["worldPosition"]
                    passed("native_character_change", sex=sex, rendererCount=changed["rendererCount"], bodyRendererCount=changed["bodyRendererCount"])
                    # Delete selected disposable actor through native tree deletion.
                    await workspace("select", objectIds=[actor])
                    await open_panel()
                    s = await ready()
                    assert s["changeEnabled"] and s["selected"] == second["row"], s
                    await raw(type="delete", id=actor)
                    await open_panel()
                    s = await ready()
                    assert await roots() == [cube] and s["selected"] == second["row"], s
                    assert s["loadEnabled"] and not s["changeEnabled"], s
                    assert (await workspace("readNode", objectId=cube))["worldPosition"] == sentinel["worldPosition"]
                    await add("characterObjectState", objectId=actor, expect="unsupported_object")
                    passed("native_character_delete_listener", sex=sex)
                    # Explicit selection confirmation extends Load without changing legacy behavior.
                    await workspace("select", objectIds=[cube])
                    await open_panel()
                    first = await choose(0)
                    await add("loadCharacter", **first, objectIds=[cube], expect="selection_mismatch")
                    await add("loadCharacter", **first, objectIds=[cube], selectionIds=[], expect="selection_mismatch")
                    await add("loadCharacter", **first, objectIds=[cube], selectionIds=[cube, cube], expect="invalid_value")
                    assert await roots() == [cube]
                    actor = (await add("loadCharacter", **first, objectIds=[cube], selectionIds=[cube]))["objectId"]
                    await model(actor, first["name"], "Alpha")
                    assert (await workspace("readNode", objectId=actor)).get("parentId") is None
                    assert (await workspace("readNode", objectId=cube))["worldPosition"] == sentinel["worldPosition"]
                    passed("native_character_load_selected", sex=sex)

                    # Create a second ordinary stock actor, then confirm both full selection and
                    # exact target subset before allowing the native batch Change callback.
                    await workspace("select", objectIds=[cube])
                    await open_panel()
                    first = await choose(0)
                    actor2 = (await add("loadCharacter", **first, objectIds=[cube, actor], selectionIds=[cube]))["objectId"]
                    await model(actor2, first["name"], "Alpha")
                    await workspace("select", objectIds=[actor])
                    await open_panel()
                    second = await choose(1)
                    selection = await workspace("select", objectIds=[actor, actor2])
                    await open_panel()
                    assert sorted(selection["objectIds"]) == sorted(selection["guideIds"]) == sorted([actor, actor2]), selection
                    scene = sorted([cube, actor, actor2])
                    targets = [actor, actor2]
                    await add("changeCharacters", **second, objectIds=scene, selectionIds=targets, targetIds=[actor], expect="invalid_value")
                    await add("changeCharacters", **second, objectIds=scene, selectionIds=targets, targetIds=[actor, cube], expect="selection_mismatch")
                    await add("changeCharacters", **second, objectIds=scene, selectionIds=[actor, cube], targetIds=targets, expect="selection_mismatch")
                    assert (await add("characterObjectState", objectId=actor))["file"] == first["name"]
                    assert (await add("characterObjectState", objectId=actor2))["file"] == first["name"]
                    q = await add("changeCharacters", **second, objectIds=scene, selectionIds=targets, targetIds=targets)
                    assert q["objectIds"] == sorted(targets) and await roots() == scene, q
                    assert sorted(c["objectId"] for c in q["characters"]) == sorted(targets), q
                    for oid in targets:
                        await model(oid, second["name"], "Zulu")
                    assert (await workspace("readNode", objectId=cube))["worldPosition"] == sentinel["worldPosition"]
                    passed("native_character_batch_change", sex=sex, targets=2)

                    # Mixed selection: item is explicitly included in selection, not targetIds.
                    await workspace("select", objectIds=[actor])
                    await open_panel()
                    first = await choose(0)
                    mixed = [actor, actor2, cube]
                    selection = await workspace("select", objectIds=mixed)
                    await open_panel()
                    assert sorted(selection["objectIds"]) == sorted(selection["guideIds"]) == sorted(mixed), selection
                    await add("changeCharacters", **first, objectIds=scene, selectionIds=mixed, targetIds=mixed, expect="selection_mismatch")
                    q = await add("changeCharacters", **first, objectIds=scene, selectionIds=mixed, targetIds=targets)
                    assert q["objectIds"] == sorted(targets) and await roots() == scene, q
                    for oid in targets:
                        await model(oid, first["name"], "Alpha")
                    assert (await workspace("readNode", objectId=cube))["worldPosition"] == sentinel["worldPosition"]
                    passed("native_character_batch_mixed_selection", sex=sex, targets=2)
                finally:
                    for oid in reversed(await roots()):
                        # All scene objects are created within this empty runner-owned fixture.
                        await raw(type="delete", id=oid)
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
