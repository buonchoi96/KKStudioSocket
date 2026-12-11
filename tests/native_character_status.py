"""Native character Status verification using runner-owned stock fixtures only."""
import os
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

        async def status(action, **p):
            return await ui("nativeCharacterStatus", action, **p)

        def passed(test, **p):
            print(json.dumps(dict(test=test, status="PASS", **p)), flush=True)

        discovery = await raw(type="ui", action="discover")
        adapter = next(a for a in discovery if a["id"] == "nativeCharacterStatus")
        assert {"details", "setTearsLevel", "setCheekRate"} <= set(adapter["actions"]), adapter
        passed("native_character_status_discovery")

        assert await raw(type="tree") == []
        original = await work("menu")
        await work("setTab", option="add")
        original_panel = (await add("panels"))["selected"]
        try:
            if os.environ.get("KKSTUDIOSOCKET_DISCOVER_ORDINARY_ACCESSORIES")=="1":
                inventory=await add("ordinaryAccessoryFixtureCatalog",limit=200)
                assert inventory["category"]==123 and inventory["scope"]=="stock_eyewear_candidates_only",inventory
                assert inventory["total"]==len(inventory["items"]),inventory
                assert all(x["bundle"].lower().startswith("chara/ao_face") and "megane" in x["asset"].lower() for x in inventory["items"]),inventory
                small=await add("ordinaryAccessoryFixtureCatalog",limit=1,offset=1)
                assert small["total"]==inventory["total"] and small["items"]==inventory["items"][1:2],small
                assert await raw(type="tree")==[]
                print(json.dumps(dict(test="ordinary_accessory_fixture_candidates",status="OBSERVED",inventory=inventory)),flush=True)
                passed("ordinary_accessory_fixture_discovery")
            # Publish both fixture cards before initializing either native browser.
            for sex in ("male", "female"):
                expected = f"{fixture_id}_{sex}_0.png"
                src, dest = stage / expected, game / "UserData" / "chara" / sex / expected
                if src.exists() or dest.exists():
                    assert src.is_file() and dest.is_file() and digest(src) == digest(dest)
                else:
                    q = await add("generateCardFixture", option=sex, row=0, filter="stock-eyewear" if sex=="male" and os.environ.get("KKSTUDIOSOCKET_VERIFY_STOCK_EYEWEAR")=="1" else "stock", value=True, objectIds=[])
                    assert q["name"] == expected and digest(src) == q["sha256"]
                    with src.open("rb") as a, dest.open("xb") as b:
                        shutil.copyfileobj(a, b)
                    assert digest(src) == digest(dest)
            for sex in ("male", "female"):
                actor = None
                cube = None
                expected = f"{fixture_id}_{sex}_0.png"
                await work("setTab", option="add")
                panels = await add("panels")
                row = next(x["row"] for x in panels["panels"] if x["id"] == "character:" + str(int(sex == "female")))
                if panels["selected"] != row:
                    await add("setPanel", row=panels["selected"], number=row)
                for _ in range(40):
                    try:
                        cat = await add("characterCatalog", option=sex, search=fixture_id, limit=10)
                        if not cat["state"]["delayed"]:
                            break
                    except AssertionError as err:
                        if "not_ready" not in str(err):
                            raise
                    await asyncio.sleep(.25)
                else:
                    raise AssertionError("Native browser not ready")
                selected = (await work("selection"))["objectIds"]
                if selected:
                    await work("clearSelection", objectIds=selected)
                # Native list initialization or another native selection transition can
                # rebuild rows. Acquire the exact live token only after selection clears.
                # Retry only an explicit stale-token rejection, never a load mutation.
                for attempt in range(8):
                    cat = await add("characterCatalog", option=sex, search=fixture_id, limit=10)
                    card = next(x for x in cat["items"] if x["file"] == expected)
                    if cat["state"]["delayed"] or not card["bound"] or not card["enabled"] or not card.get("itemKey"):
                        await asyncio.sleep(.25)
                        continue
                    args = dict(option=sex, row=card["row"], name=card["file"], itemKey=card["itemKey"])
                    try:
                        await add("selectCharacter", **args, number=cat["state"]["selected"])
                    except AssertionError as err:
                        if "selection_mismatch" not in str(err) or attempt == 7:
                            raise
                        await asyncio.sleep(.25)
                        continue
                    break
                else:
                    raise AssertionError("Exact native stock card row did not become selectable")
                # Select starts a native delay/coroutine. The previous test called Load
                # while it was still active. Poll the exact readiness/readback, not a
                # fixed sleep, and never retry a mutating load after dispatch.
                for _ in range(80):
                    cat = await add("characterCatalog", option=sex, search=fixture_id, limit=10)
                    card = next((x for x in cat["items"] if x["file"] == expected), None)
                    state = cat["state"]
                    if (card and card["selected"] and card["bound"] and card["enabled"]
                            and card.get("itemKey") and not state["delayed"] and state["loadEnabled"]
                            and state["selected"] == card["row"]):
                        break
                    await asyncio.sleep(.25)
                else:
                    raise AssertionError("Native stock card Load never became ready")
                # Independently observe both selection systems and the exact empty scene.
                sel = await work("selection")
                assert not sel["objectIds"] and not sel["guideIds"], sel
                assert await raw(type="tree") == []
                print(json.dumps(dict(test="native_character_status_load_ready", status="OBSERVED",
                                      sex=sex, selected=state["selected"],
                                      delayed=state["delayed"], loadEnabled=state["loadEnabled"])), flush=True)
                args = dict(option=sex, row=card["row"], name=card["file"], itemKey=card["itemKey"])
                actor = (await add("loadCharacter", **args, number=card["row"], value=True, objectIds=[]))["objectId"]
                try:
                    for _ in range(40):
                        model = await add("characterObjectState", objectId=actor)
                        if model["rendererCount"] > 0 and model["bodyRendererCount"] > 0:
                            break
                        await asyncio.sleep(.25)
                    else:
                        raise AssertionError("Stock character model not ready")
                    cube = (await raw(type="add", command="item", group=0, category=0, itemId=1))["objectId"]
                    await raw(type="update", command="transform", id=cube, pos=[3, 7, -2])
                    sentinel = await work("readNode", objectId=cube)
                    await work("select", objectIds=[cube])
                    await work("setTab", option="manipulate")
                    await status("roots", objectId=actor, expect="selection_mismatch")
                    await status("roots", objectId=cube, expect="object_not_found")
                    await work("select", objectIds=[actor])
                    await work("setTab", option="manipulate")
                    roots = await status("roots", objectId=actor)
                    row = roots["statusRow"]
                    assert roots["objectId"] == actor
                    assert roots["roots"][row]["bound"] and roots["roots"][row]["enabled"], roots
                    await status("openStatus", objectId=actor, row=row, number=9999, expect="selection_mismatch")
                    await status("openStatus", objectId=actor, row=row, number=roots["selected"])
                    read = await status("roots", objectId=actor)
                    assert read["selected"] == row
                    assert [x["row"] for x in read["roots"] if x["active"]] == [row], read
                    assert [x["row"] for x in read["roots"] if x["selected"]] == [row], read
                    passed("native_character_status_root", sex=sex)
                    initial = await status("state", objectId=actor)
                    assert initial["objectId"] == actor
                    print(json.dumps(dict(test="native_character_status_inventory", status="OBSERVED", sex=sex, data=initial)), flush=True)
                    details = await status("details", objectId=actor)
                    assert details["objectId"] == actor
                    assert len(details["cosState"]) == 3 and len(details["clothing"]) == 8, details
                    assert len(details["accessories"]) == 20 and len(details["liquid"]) == 5, details
                    assert len(details["other"]["sliders"]) == 4 and len(details["other"]["toggles"]) == 2, details
                    assert len(details["other"]["tears"]["rows"]) >= 2, details
                    print(json.dumps(dict(test="native_character_status_details_inventory", status="OBSERVED",
                                          sex=sex, data=details)), flush=True)
                    passed("native_character_status_details_inventory", sex=sex,
                           clothing=len(details["clothing"]), accessories=len(details["accessories"]),
                           liquid=len(details["liquid"]), sliders=len(details["other"]["sliders"]),
                           toggles=len(details["other"]["toggles"]))
                    if sex=="male" and os.environ.get("KKSTUDIOSOCKET_VERIFY_STOCK_EYEWEAR")=="1":
                        section=next(s for s in initial["sections"] if s["name"]=="accessoriesInfo")
                        await status("setSection",objectId=actor,option="accessoriesInfo",value=True)
                        async def eyewear_state():return await status("accessoryVisibility",objectId=actor,row=0)
                        async def wait_eyewear(visible):
                            for _ in range(40):
                                q=await eyewear_state()
                                if q["visible"]==visible and q["rendererCount"]>0 and ((q["visibleRenderers"]>0)==visible):return q
                                await asyncio.sleep(.1)
                            raise AssertionError(q)
                        try:
                            q=await wait_eyewear(True)
                            assert q["category"]==123 and q["assetId"]==0 and all(r["enabled"] and r["bound"] for r in q["rows"]),q
                            await status("setAccessoryVisibility",objectId=actor,row=0,itemKey="stale",number=1,value=False,expect="selection_mismatch")
                            await status("setAccessoryVisibility",objectId=actor,row=0,itemKey=q["itemKey"],number=0,value=False,expect="selection_mismatch")
                            assert await eyewear_state()==q
                            for visible in (False,True):
                                await status("setAccessoryVisibility",objectId=actor,row=0,itemKey=q["itemKey"],number=int(not visible),value=visible)
                                q=await wait_eyewear(visible)
                                assert [r["row"] for r in q["rows"] if r["selected"]]==[0 if visible else 1],q
                                print(json.dumps(dict(test="native_eyewear_visibility",status="PASS",visible=visible,renderers=q["rendererCount"],visibleRenderers=q["visibleRenderers"])),flush=True)
                            passed("native_character_accessory_visibility_roundtrip",assetId=0,slot=0)
                        finally:
                            q=await eyewear_state()
                            if not q["visible"]:await status("setAccessoryVisibility",objectId=actor,row=0,itemKey=q["itemKey"],number=0,value=True)
                            await wait_eyewear(True)
                            await status("setSection",objectId=actor,option="accessoriesInfo",value=section["open"])
                    if os.environ.get("KKSTUDIOSOCKET_DISCOVER_STOCK_SOCKS")=="1":
                        section=next(s for s in initial["sections"] if s["name"]=="clothingDetailsInfo")
                        await status("setSection",objectId=actor,option="clothingDetailsInfo",value=True)
                        try:
                            socks=await status("stockSockState",objectId=actor)
                            assert socks["objectId"]==actor and socks["slot"]==6 and socks["exists"] and socks["assetId"]==socks["catalogId"],socks
                            assert socks["rendererCount"]>0 and socks["visibleRenderers"]>0 and socks["current"]==0,socks
                            assert all(r["bound"] and r["enabled"] for r in socks["rows"]) and [r["row"] for r in socks["rows"] if r["selected"]]==[0],socks
                            assert await status("stockSockState",objectId=actor)==socks
                            print(json.dumps(dict(test="native_stock_sock_inventory",status="OBSERVED",sex=sex,socks=socks)),flush=True)
                            passed("native_stock_sock_readback",sex=sex)
                            if os.environ.get("KKSTUDIOSOCKET_VERIFY_STOCK_SOCKS")=="1":
                                bundle=game/"abdata"/"chara"/"co_socks_00.unity3d"
                                assert bundle.is_file() and not bundle.is_symlink() and digest(bundle)=="5F156ECD3F208CBF2FC3D3FE2895F451BF3BA85AD94C7B295ECBAC18548BFC37",bundle
                                expected_sock=(15,"High Socks","p_o_socks_high02") if sex=="male" else (1,"Colored Cuff High Socks","p_o_socks_high01")
                                assert (socks["assetId"],socks["name"],socks["asset"])==expected_sock and socks["manifest"]=="abdata",socks
                                legal=socks["legalStates"]
                                assert len(legal)==2 and legal[0]==0 and legal[1] in (1,2,3),socks
                                async def sock_state():return await status("stockSockState",objectId=actor)
                                async def wait_sock(row):
                                    for _ in range(40):
                                        q=await sock_state()
                                        if q["current"]==legal[row] and q["rendererCount"]>0 and (q["visibleRenderers"]>0)==(row==0):return q
                                        await asyncio.sleep(.1)
                                    raise AssertionError(q)
                                try:
                                    await status("setStockSockState",objectId=actor,row=1,itemKey="stale",number=0,expect="selection_mismatch")
                                    await status("setStockSockState",objectId=actor,row=1,itemKey=socks["itemKey"],number=1,expect="selection_mismatch")
                                    await status("setStockSockState",objectId=actor,row=2,itemKey=socks["itemKey"],number=0,expect="invalid_value")
                                    assert await sock_state()==socks
                                    for row in (1,0):
                                        await status("setStockSockState",objectId=actor,row=row,itemKey=socks["itemKey"],number=legal[1-row])
                                        q=await wait_sock(row)
                                        assert [x["row"] for x in q["rows"] if x["selected"]]==[row],q
                                        print(json.dumps(dict(test="native_stock_sock_state",status="PASS",sex=sex,assetId=socks["assetId"],row=row,modelState=q["current"],renderers=q["rendererCount"],visibleRenderers=q["visibleRenderers"])),flush=True)
                                    assert await sock_state()==socks
                                    passed("native_stock_sock_roundtrip",sex=sex,assetId=socks["assetId"])
                                finally:
                                    q=await sock_state()
                                    if q["current"]!=0:await status("setStockSockState",objectId=actor,row=0,itemKey=q["itemKey"],number=q["current"])
                                    await wait_sock(0)
                        finally:
                            await status("setSection",objectId=actor,option="clothingDetailsInfo",value=section["open"])
                    skin = next(slider for slider in details["other"]["sliders"] if slider["id"] == "skin")
                    assert skin["bound"] and not skin["writable"] and skin.get("modelValue") is None, skin
                    tears = details["other"]["tears"]
                    assert [r["row"] for r in tears["rows"] if r["selected"]] == [tears["modelValue"]] == [tears["value"]], tears
                    assert all(row["bound"] for row in tears["rows"]), tears
                    previous_tears = tears["value"]
                    tear_candidates = [row["row"] for row in tears["rows"]
                                       if row["enabled"] and row["bound"] and row["row"] != previous_tears]
                    assert tear_candidates, tears
                    await status("setTearsLevel", objectId=actor, row=tear_candidates[0])
                    changed_tears = (await status("details", objectId=actor))["other"]["tears"]
                    assert changed_tears["value"] == tear_candidates[0] and [r["row"] for r in changed_tears["rows"] if r["selected"]] == [tear_candidates[0]], changed_tears
                    await status("setTearsLevel", objectId=actor, row=previous_tears)
                    restored_tears = (await status("details", objectId=actor))["other"]["tears"]
                    assert restored_tears["value"] == previous_tears and [r["row"] for r in restored_tears["rows"] if r["selected"]] == [previous_tears], restored_tears
                    passed("native_character_status_tears", sex=sex, rows=len(tears["rows"]))
                    async def cheek_state():
                        return next(s for s in (await status("details", objectId=actor))["other"]["sliders"] if s["id"] == "cheek")
                    cheek = await cheek_state()
                    assert cheek["active"] and cheek["enabled"] and cheek["bound"] and cheek["writable"], cheek
                    old = cheek["modelValue"]
                    assert abs(cheek["value"] - old) < 1e-5, cheek
                    desired = 0.25 if abs(old - 0.25) > 0.1 else 0.75
                    await status("setCheekRate", objectId=actor, number=old + 2, destination=desired, expect="selection_mismatch")
                    await status("setCheekRate", objectId=actor, number=old, destination=cheek["max"] + 1, expect="invalid_value")
                    assert await cheek_state() == cheek
                    try:
                        await status("setCheekRate", objectId=actor, number=old, destination=desired)
                        changed = await cheek_state()
                        assert abs(changed["modelValue"] - desired) < 1e-5 and abs(changed["value"] - desired) < 1e-5, changed
                        await status("setCheekRate", objectId=actor, number=desired, destination=desired)
                        assert await cheek_state() == changed
                    finally:
                        current = await cheek_state()
                        await status("setCheekRate", objectId=actor, number=current["modelValue"], destination=old)
                    assert await cheek_state() == cheek
                    passed("native_character_status_cheek", sex=sex)
                    for section in initial["sections"]:
                        if not section["enabled"]:
                            continue
                        assert section["bound"], section
                        async def section_state():
                            return next(s for s in (await status("state", objectId=actor))["sections"] if s["name"] == section["name"])
                        try:
                            await status("setSection", objectId=actor, option=section["name"], value=not section["open"])
                            changed = await section_state()
                            assert changed["open"] == changed["visible"] == (not section["open"]) and changed["spriteMatches"], changed
                        finally:
                            await status("setSection", objectId=actor, option=section["name"], value=section["open"])
                        restored = await section_state()
                        assert restored["open"] == restored["visible"] == section["open"] and restored["spriteMatches"], restored
                        passed("native_character_status_section", sex=sex, section=section["name"])
                    for option in ("coordinate", "shoes"):
                        async def choice_state():
                            return next(c for c in (await status("state", objectId=actor))["choices"] if c["option"] == option)
                        choice = await choice_state()
                        old = choice["current"]
                        candidates = [r["row"] for r in choice["rows"] if r["enabled"] and r["bound"] and r["row"] != old]
                        if not candidates:
                            # Do not force a hidden or disabled native control. The runtime
                            # may legitimately disable this choice for the selected stock card.
                            assert not any(r["enabled"] for r in choice["rows"]), choice
                            assert [r["row"] for r in choice["rows"] if r["selected"]] == [old], choice
                            assert all(r["bound"] for r in choice["rows"]), choice
                            disabled = next(r["row"] for r in choice["rows"] if r["row"] != old)
                            await status("setChoice", objectId=actor, option=option, row=disabled, number=old, expect="control_disabled")
                            assert await choice_state() == choice
                            passed("native_character_status_choice_disabled_guard", sex=sex, option=option)
                            # Guard verification is distinct from a successful choice change.
                            continue
                        assert choice["rows"][old]["enabled"] and choice["rows"][old]["bound"], choice
                        row = candidates[0]
                        await status("setChoice", objectId=actor, option=option, row=row, number=9999, expect="selection_mismatch")
                        try:
                            await status("setChoice", objectId=actor, option=option, row=row, number=old)
                            observed = await choice_state()
                            assert observed["current"] == row and [r["row"] for r in observed["rows"] if r["selected"]] == [row], observed
                        finally:
                            current = (await choice_state())["current"]
                            if current != old:
                                await status("setChoice", objectId=actor, option=option, row=old, number=current)
                        restored = await choice_state()
                        assert restored["current"] == old and [r["row"] for r in restored["rows"] if r["selected"]] == [old], restored
                        assert (await add("characterObjectState", objectId=actor))["file"] == expected
                        passed("native_character_status_choice", sex=sex, option=option)
                    assert (await work("readNode", objectId=cube))["worldPosition"] == sentinel["worldPosition"]
                    await work("select", objectIds=[actor, cube])
                    await status("state", objectId=actor, expect="selection_mismatch")
                    passed("native_character_status_selection_guard", sex=sex)
                finally:
                    if cube is not None:
                        await raw(type="delete", id=cube)
                    if actor is not None:
                        await raw(type="delete", id=actor)
                assert await raw(type="tree") == []
        finally:
            await work("setTab", option="add")
            panel = await add("panels")
            if panel["selected"] != original_panel:
                await add("setPanel", row=panel["selected"], number=original_panel)
            await work("setTab", option=original["tab"])
        passed("native_character_status_cleanup")


if __name__ == "__main__":
    asyncio.run(main())
