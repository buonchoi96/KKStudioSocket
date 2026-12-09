"""Verify character-scoped Material Editor with disposable stock cards only."""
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
    fixture_id, stage_arg, game_arg = sys.argv[1:]
    stage, game = pathlib.Path(stage_arg), pathlib.Path(game_arg)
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

        async def ui(adapter, action, **p):
            return await raw(type="ui", adapter=adapter, action=action, **p)

        async def add(action, **p):
            return await ui("nativeAdd", action, **p)

        async def work(action, **p):
            return await ui("nativeWorkspace", action, **p)

        async def me(action, **p):
            return await ui("materialEditor", action, **p)

        def passed(test, **p):
            print(json.dumps(dict(test=test, status="PASS", **p)), flush=True)

        async def pages(action, **p):
            result, offset = [], 0
            while True:
                page = await me(action, limit=100, offset=offset, **p)
                result.extend(page["items"])
                next_offset = page.get("nextOffset")
                if next_offset is None:
                    assert len(result) == page["total"], page
                    return result
                assert next_offset > offset, page
                offset = next_offset

        assert await raw(type="tree") == []
        original = await work("menu")
        await work("setTab", option="add")
        original_panel = (await add("panels"))["selected"]
        for _ in range(80):
            adapters = await me("discover")
            adapter = next(a for a in adapters if a["id"] == "materialEditor")
            if adapter["available"]:
                break
            assert adapter["code"] == "plugin_not_ready", adapter
            await asyncio.sleep(.25)
        else:
            raise AssertionError("Material Editor not ready")
        required = {"openCharacter", "characterState", "characterScopes", "selectCharacterScope",
                    "characterRows", "characterRenderers", "characterSearch"}
        assert required <= set(adapter["actions"]), adapter
        original_me = await me("state")
        assert not original_me["open"], original_me
        actors = []
        try:
            # Publish both stock fixtures before native lists initialize.
            for sex in ("male", "female"):
                filename = f"{fixture_id}_{sex}_0.png"
                src, dest = stage / filename, game / "UserData" / "chara" / sex / filename
                if src.exists() or dest.exists():
                    assert src.is_file() and dest.is_file() and digest(src) == digest(dest)
                else:
                    info = await add("generateCardFixture", option=sex, row=0, filter="stock",
                                     value=True, objectIds=[])
                    assert info["name"] == filename and digest(src) == info["sha256"]
                    with src.open("rb") as a, dest.open("xb") as b:
                        shutil.copyfileobj(a, b)
                    assert digest(src) == digest(dest)
            passed("material_character_stock_fixtures", count=2)

            for sex in ("male", "female"):
                await work("setTab", option="add")
                panel = await add("panels")
                index = next(x["row"] for x in panel["panels"]
                             if x["id"] == "character:" + str(int(sex == "female")))
                if panel["selected"] != index:
                    await add("setPanel", row=panel["selected"], number=index)
                selected = (await work("selection"))["objectIds"]
                if selected:
                    await work("clearSelection", objectIds=selected)
                filename = f"{fixture_id}_{sex}_0.png"
                # Only retry a rejected selection, never a load mutation.
                for attempt in range(40):
                    try:
                        cat = await add("characterCatalog", option=sex, search=fixture_id, limit=10)
                        card = next((x for x in cat["items"] if x["file"] == filename), None)
                        if cat["state"]["delayed"] or not card or not card["bound"] or not card["enabled"]:
                            await asyncio.sleep(.25)
                            continue
                        args = dict(option=sex, row=card["row"], name=card["file"],
                                    itemKey=card["itemKey"])
                        await add("selectCharacter", **args, number=cat["state"]["selected"])
                        break
                    except AssertionError as err:
                        if not any(code in str(err) for code in ("not_ready", "selection_mismatch")) or attempt == 39:
                            raise
                        await asyncio.sleep(.25)
                else:
                    raise AssertionError("Native fixture did not become selectable")
                # Native selection starts a delayed coroutine; observe the live Load
                # readiness and exact card token before the one mutating request.
                for _ in range(80):
                    cat = await add("characterCatalog", option=sex, search=fixture_id, limit=10)
                    card = next((x for x in cat["items"] if x["file"] == filename), None)
                    state = cat["state"]
                    if (card and card["selected"] and card["bound"] and card["enabled"]
                            and card.get("itemKey") and not state["delayed"] and state["loadEnabled"]
                            and state["selected"] == card["row"]):
                        break
                    await asyncio.sleep(.25)
                else:
                    raise AssertionError("Native fixture Load never became ready")
                selection = await work("selection")
                assert not selection["objectIds"] and not selection["guideIds"], selection
                actor = (await add("loadCharacter", option=sex, row=card["row"],
                                   name=card["file"], itemKey=card["itemKey"], number=card["row"],
                                   value=True, objectIds=[x[1] for x in actors]))["objectId"]
                actors.append((sex, actor))
                for _ in range(40):
                    model = await add("characterObjectState", objectId=actor)
                    if model["rendererCount"] > 0 and model["bodyRendererCount"] > 0:
                        break
                    await asyncio.sleep(.25)
                else:
                    raise AssertionError("Stock fixture model not ready")
                assert model["file"] == filename, model

            prior = None
            observed_kinds = set()
            for sex, actor in actors:
                opened = await me("openCharacter", objectId=actor)
                assert opened["open"] and opened["objectId"] == actor and opened["scopeInteractable"], opened
                if prior:
                    _, old = prior
                    await me("characterRows", objectId=actor, itemKey=old["itemKey"],
                             expect="selection_mismatch")
                state = opened
                # Clear the filter using the exact current scope identity.
                if state["search"]:
                    state = await me("characterSearch", objectId=actor,
                                     itemKey=state["scope"]["itemKey"], search="")
                scopes = await pages("characterScopes", objectId=actor)
                assert len(scopes) == state["totalScopes"] and scopes, scopes
                assert len({(s["kind"], s["slot"]) for s in scopes}) == len(scopes)
                assert scopes[0]["kind"] == "Character" and scopes[0]["slot"] == 0
                assert len({s["itemKey"] for s in scopes}) == len(scopes)
                await me("selectCharacterScope", objectId=actor, row=scopes[0]["row"],
                         name=scopes[0]["name"], itemKey="stale", expect="selection_mismatch")
                passed("material_character_scope_discovery", sex=sex, count=len(scopes))

                # Each native option gets a fresh identity after a scope change.
                for index in range(len(scopes)):
                    options = await pages("characterScopes", objectId=actor)
                    target = options[index]
                    before = await me("characterState", objectId=actor)
                    state = await me("selectCharacterScope", objectId=actor, row=target["row"],
                                     name=target["name"], itemKey=target["itemKey"])
                    actual = state["scope"]
                    assert state["selected"] == target["row"] and all(
                        actual[k] == target[k] for k in ("kind", "slot", "name", "targetInstanceId")), state
                    if before["selected"] != target["row"]:
                        assert actual["itemKey"] != target["itemKey"]
                        await me("characterRows", objectId=actor, itemKey=target["itemKey"],
                                 expect="selection_mismatch")
                    rows = await pages("characterRows", objectId=actor, itemKey=actual["itemKey"])
                    renderers = await pages("characterRenderers", objectId=actor, itemKey=actual["itemKey"])
                    assert len(rows) == state["rows"], state
                    assert len({r["instanceId"] for r in renderers}) == len(renderers), renderers
                    assert all(r["materials"] >= 0 for r in renderers)
                    if actual["kind"] == "Character":
                        assert renderers and rows, state
                    observed_kinds.add(actual["kind"])
                    passed("material_character_native_scope", sex=sex, kind=actual["kind"],
                           slot=actual["slot"], rows=len(rows), renderers=len(renderers))
                state = await me("characterState", objectId=actor)
                token = state["scope"]["itemKey"]
                filtered = await me("characterSearch", objectId=actor, itemKey=token,
                                    search="__KKStudioSocket_NoMatch__")
                assert filtered["scope"]["targetInstanceId"] == state["scope"]["targetInstanceId"]
                assert filtered["search"] == "__KKStudioSocket_NoMatch__", filtered
                restored = await me("characterSearch", objectId=actor,
                                    itemKey=filtered["scope"]["itemKey"], search=original_me["search"] or "")
                assert restored["search"] == (original_me["search"] or ""), restored
                prior = (actor, restored["scope"])
                assert (await add("characterObjectState", objectId=actor))["file"] == f"{fixture_id}_{sex}_0.png"
                passed("material_character_search_scope", sex=sex)

            # Selection is not inferred from a stale native dropdown.
            await work("select", objectIds=[x[1] for x in actors])
            is_open = (await me("state"))["open"]
            await me("characterState", objectId=actors[-1][1],
                     expect="selection_mismatch" if is_open else "window_closed")
            await me("close")
            await me("characterState", objectId=actors[-1][1], expect="window_closed")
            passed("material_character_selection_and_close_guards")
            print(json.dumps(dict(test="material_character_observed_kinds", status="OBSERVED",
                                  kinds=sorted(observed_kinds))), flush=True)
        finally:
            await me("close")
            for _, actor in reversed(actors):
                await raw(type="delete", id=actor)
            await work("setTab", option="add")
            panel = await add("panels")
            if panel["selected"] != original_panel:
                await add("setPanel", row=panel["selected"], number=original_panel)
            await work("setTab", option=original["tab"])
        assert await raw(type="tree") == []
        passed("material_character_cleanup")


if __name__ == "__main__":
    asyncio.run(main())
