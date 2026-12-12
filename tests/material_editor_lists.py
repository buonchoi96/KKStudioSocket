"""Qualify native Material Editor selection-list scrolling on a disposable stock cube with native material copies."""
import asyncio
import hashlib
import json
import math
import os
from pathlib import Path
import time
import websockets

async def main():
    game = Path(os.environ["KKSTUDIOSOCKET_MATERIAL_LIST_GAME_PATH"]).resolve(strict=True)
    bundle = game / "abdata" / "studio" / "00.unity3d"
    with bundle.open("rb") as stream:
        assert hashlib.file_digest(stream, "sha256").hexdigest().upper() == "0CE72A22281A46ECCDD8D50BED248C830BFE8042CE7D4CE29A5FD736E8E9CCE0"
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=3) as ws:
        async def raw(**msg):
            await ws.send(json.dumps(msg))
            return json.loads(await asyncio.wait_for(ws.recv(), 15))
        async def req(action, expect=None, adapter="materialEditor", **kw):
            r = await raw(type="ui", adapter=adapter, action=action, **kw)
            if expect:
                assert r["type"] == "error" and r["code"] == expect, r
                return
            assert r["type"] == "success", r
            return r["data"]
        def emit(test, status="PASS", **kw):
            print(json.dumps(dict(test=test, status=status, **kw)), flush=True)
        deadline = time.monotonic() + 20
        while True:
            ds = await req("discover")
            ad = next(x for x in ds if x["id"] == "materialEditor")
            if ad["available"]:
                break
            assert ad["code"] == "plugin_not_ready" and time.monotonic() < deadline, ad
            await asyncio.sleep(.25)
        original = await req("state")
        assert not original["open"] and (await raw(type="tree"))["data"] == []
        if os.environ.get("KKSTUDIOSOCKET_VERIFY_MATERIAL_RENDERER_LISTS") == "1":
            await verify_renderer_lists(raw, req, emit)
            return
        created = await raw(type="add", command="item", group=0, category=0, itemId=1)
        assert created["type"] == "success", created
        oid = created["objectId"]
        async def state(category):
            await asyncio.sleep(.2)
            return await req("scrollState", objectId=oid, category=category)
        async def check(category, list_action):
            before = await req(list_action, objectId=oid, limit=200)
            await req("scroll", objectId=oid, category=category, number=1)
            top = await state(category)
            assert top["activeRows"] == before["total"] and top["renderedCount"] > 0, (before, top)
            if top["overflow"] <= 1:
                emit("material_selection_list_no_overflow", "OBSERVED", category=category, state=top)
                return False
            assert math.isclose(top["position"], 1, abs_tol=.01), top
            await req("scroll", objectId=oid, category=category, number=0)
            bottom = await state(category)
            assert math.isclose(bottom["position"], 0, abs_tol=.01), bottom
            assert abs(bottom["contentY"] - top["contentY"]) > 1 and top["firstVisible"] != bottom["firstVisible"], (top, bottom)
            assert abs(abs(bottom["contentY"] - top["contentY"]) - top["overflow"]) < 1, (top, bottom)
            assert await req(list_action, objectId=oid, limit=200) == before
            await req("scroll", objectId=oid, category=category, number=2, expect="invalid_value")
            assert await state(category) == bottom
            await req("scroll", objectId=oid, category=category, number=1)
            restored = await state(category)
            assert restored["firstVisible"] == top["firstVisible"] and abs(restored["contentY"]-top["contentY"]) < .1, restored
            emit("material_selection_list_scroll", category=category, top=top, bottom=bottom, restored=restored)
            return True
        async def material_rows():
            offset = 0
            while offset is not None:
                page = await req("rows", objectId=oid, offset=offset, limit=200)
                for row in page["items"]:
                    if row["kind"] == "Material":
                        yield row
                offset = page.get("nextOffset")
        def key(row):
            return dict(objectId=oid, row=row["row"], option=row["kind"], name=row["name"],
                        material=row.get("material"), renderer=row.get("renderer"))
        copies = []
        try:
            actual = await req("readNode", adapter="nativeWorkspace", objectId=oid)
            assert actual["rendererCount"] == 1 and actual["enabledRenderers"] == 1, actual
            opened = await req("open", objectId=oid)
            assert opened["open"] and opened["objectId"] == oid
            await req("search", objectId=oid, search="")
            await req("showLists", objectId=oid, value=True)
            await asyncio.sleep(.3)
            renderer_pass = await check("renderers", "renderers")
            baseline = await req("materials", objectId=oid, limit=200)
            original = [row async for row in material_rows()][0]["material"]
            for _ in range(8):
                row = [row async for row in material_rows() if row["material"] == original][0]
                result = await req("duplicateMaterial", **key(row))
                name = result["copy"]
                assert name.startswith(original + ".MECopy") and name not in copies, result
                copies.append(name)
            await asyncio.sleep(.3)
            expanded = await req("materials", objectId=oid, limit=200)
            assert expanded["total"] == baseline["total"] + len(copies), (baseline, expanded)
            material_pass = await check("materials", "materials")
            assert material_pass, "Native material copies must overflow the list"
            for name in reversed(copies):
                row = [row async for row in material_rows() if row["material"] == name][0]
                await req("removeMaterialCopy", **key(row))
            copies.clear()
            assert await req("materials", objectId=oid, limit=200) == baseline
            emit("material_selection_list_copy_fixture_restored", copies=8, baseline=baseline["total"])
            await req("showLists", objectId=oid, value=False)
            await req("scrollState", objectId=oid, category="renderers", expect="control_disabled")
            page = await req("rows", objectId=oid, limit=200)
            row = next(x for x in page["items"] if x["kind"] == "Material")
            panel = await req("openRename", objectId=oid, row=row["row"], option=row["kind"], name=row.get("name"), material=row.get("material"), renderer=row.get("renderer"))
            assert panel["open"], panel
            rename_pass = await check("rename", "renameRenderers")
            await req("closeRename", objectId=oid)
            await req("scrollState", objectId=oid, category="rename", expect="control_disabled")
            assert renderer_pass or material_pass or rename_pass, "No positive overflowing fixture"
            emit("material_selection_list_guards", renderers=renderer_pass, materials=material_pass, rename=rename_pass)
        finally:
            await req("close")
            r = await raw(type="delete", id=oid)
            assert r["type"] == "success", r
            assert (await raw(type="tree"))["data"] == []
            emit("material_selection_list_cleanup")
async def verify_renderer_lists(raw, req, emit):
    # Exact previously observed stock identities (Rev85, studio00 manifest).
    fixtures = (
        (2, 15, 117, "Bedroom Shelf 2", "p_koi_stu_tana00a_00"),
        (2, 15, 114, "Large Shelf 1", "p_koi_stu_syokkidana00_00"),
        (2, 15, 115, "Large Shelf 2", "p_koi_stu_kidana00_00"),
        (2, 15, 107, "Bedroom Shelf 5", "p_koi_stu_tvtana00_00"),
        (2, 15, 113, "Shelf 8", "p_koi_stu_tana17_00"),
        (2, 15, 116, "Bedroom Shelf 1", "p_koi_stu_tana00_00"),
        (2, 12, 55, "Folding Desk", "p_koi_stu_desk01_00"),
        (2, 12, 56, "Corner Desk", "p_koi_stu_desk03_00"),
        (2, 12, 682, "Teacher's Desk", "p_koi_stu_kyoutaku00_01"),
        (1, 6, 738, "Gym Floor", "p_koi_stu_taiikuyuka_00_00"),
        (1, 8, 739, "Gym Wall", "p_koi_stu_taikukabe00_00"),
    )
    async def add(action, **kw):
        return await req(action, adapter="nativeAdd", **kw)
    async def workspace(action, **kw):
        return await req(action, adapter="nativeWorkspace", **kw)
    async def create(g, c, i, label, asset):
        await workspace("setTab", option="add")
        panels = await add("panels")
        panel = next(x for x in panels["panels"] if x["id"] == "item")
        await add("setPanel", row=panels["selected"], number=panel["row"])
        groups = await add("groups", limit=200)
        group = next(x for x in groups["items"] if x["id"] == g)
        assert group["name"] == {1: "Base", 2: "Furniture"}[g] and group["enabled"], group
        await add("selectGroup", row=g, name=group["name"], number=groups["selected"], limit=200)
        categories = await add("categories", limit=200)
        assert categories["group"] == g, categories
        cat = next(x for x in categories["page"]["items"] if x["id"] == c)
        assert cat["name"] == {6: "Ground", 8: "Walls", 12: "Desk", 15: "Shelves"}[c] and cat["enabled"], cat
        await add("selectCategory", row=c, name=cat["name"], number=categories["page"]["selected"], parentId=g, limit=200)
        page = await add("items", option="provenance", search=label, limit=30)
        assert page["group"] == g and page["category"] == c, page
        assert [x for x in page["items"] if x["id"] == i] == [dict(id=i,name=label,enabled=True,manifest="studio00",bundlePath="studio/00.unity3d",fileName=asset)], page
        assert (await raw(type="tree"))["data"] == []
        made = await add("addItem", row=i, name=label, parentId=g, number=c, value=True, objectIds=[])
        assert (made["group"], made["category"], made["catalogId"]) == (g,c,i), made
        return made["objectId"]
    async def check(oid, category, list_action, fixture):
        before = await req(list_action, objectId=oid, limit=200)
        await req("scroll", objectId=oid, category=category, number=1)
        await asyncio.sleep(.25)
        top = await req("scrollState", objectId=oid, category=category)
        assert top["activeRows"] == before["total"] and top["renderedCount"] > 0, (before, top)
        if top["overflow"] <= 1:
            emit("material_renderer_candidate", "OBSERVED", fixture=fixture, category=category, state=top)
            return False
        assert math.isclose(top["position"], 1, abs_tol=.01), top
        await req("scroll", objectId=oid, category=category, number=0)
        await asyncio.sleep(.25)
        bottom = await req("scrollState", objectId=oid, category=category)
        assert math.isclose(bottom["position"], 0, abs_tol=.01), bottom
        assert top["firstVisible"] != bottom["firstVisible"] and abs(bottom["contentY"]-top["contentY"]) > 1, (top,bottom)
        assert abs(abs(bottom["contentY"]-top["contentY"])-top["overflow"]) < 1, (top,bottom)
        assert await req(list_action, objectId=oid, limit=200) == before
        await req("scroll", objectId=oid, category=category, number=2, expect="invalid_value")
        assert await req("scrollState", objectId=oid, category=category) == bottom
        await req("scroll", objectId=oid, category=category, number=1)
        await asyncio.sleep(.25)
        restored = await req("scrollState", objectId=oid, category=category)
        assert restored["firstVisible"] == top["firstVisible"] and abs(restored["contentY"]-top["contentY"]) < .1, restored
        emit("material_renderer_list_scroll", fixture=fixture, category=category, top=top, bottom=bottom, restored=restored)
        return True
    renderer_pass = rename_pass = False
    for fixture in fixtures:
        oid = await create(*fixture)
        try:
            state = await workspace("readNode", objectId=oid)
            assert state["itemActive"] and state["enabledRenderers"] > 0, state
            opened = await req("open", objectId=oid)
            assert opened["open"] and opened["objectId"] == oid, opened
            await req("search", objectId=oid, search="")
            await req("showLists", objectId=oid, value=True)
            await asyncio.sleep(.3)
            page = await req("renderers", objectId=oid, limit=200)
            emit("material_renderer_candidate_inventory", "OBSERVED", fixture=fixture, rendererComponents=state["rendererCount"], uniqueNames=page["total"], names=[x["name"] for x in page["items"]])
            if not renderer_pass:
                renderer_pass = await check(oid, "renderers", "renderers", fixture)
            await req("showLists", objectId=oid, value=False)
            await req("scrollState", objectId=oid, category="renderers", expect="control_disabled")
            if not rename_pass and page["total"] >= 5:
                offset = 0
                rows = []
                while offset is not None:
                    p = await req("rows", objectId=oid, offset=offset, limit=200)
                    rows.extend(x for x in p["items"] if x["kind"] == "Material" and ".MECopy" not in x["material"])
                    offset = p.get("nextOffset")
                unique_rows = {r["material"]: r for r in reversed(rows)}
                for row in unique_rows.values():
                    args = dict(objectId=oid, row=row["row"], option=row["kind"], name=row["name"], material=row.get("material"), renderer=row.get("renderer"))
                    r = await raw(type="ui", adapter="materialEditor", action="openRename", **args)
                    if r["type"] == "error" and r.get("code") in ("ambiguous_material", "material_not_found", "unsupported_property"):
                        emit("material_rename_candidate_rejected", "OBSERVED", fixture=fixture, code=r["code"])
                        continue
                    assert r["type"] == "success" and r["data"]["open"], r
                    assert r["data"]["material"] == row["material"] and not r["data"]["canApply"] and not r["data"]["selected"], r
                    try:
                        rename_pass = await check(oid, "rename", "renameRenderers", fixture)
                        if rename_pass:
                            panel_rows = await req("renameRenderers", objectId=oid, limit=200)
                            assert panel_rows["total"] >= 6, panel_rows
                            renderer = panel_rows["items"][0]["name"]
                            await req("renameSelectRenderer", objectId=oid, name=renderer, value=True)
                            await req("renameText", objectId=oid, search="KKStudioSocketRev133Guard")
                            await req("renameApply", objectId=oid, material=row["material"], renderer=renderer, expect="ambiguous_material")
                            after = await req("renameState", objectId=oid)
                            assert after["open"] and after["material"] == row["material"] and after["selected"] == [renderer], after
                            await req("renameSelectRenderer", objectId=oid, name=renderer, value=False)
                            emit("material_rename_shared_name_mutation_guard", fixture=fixture, material=row["material"], renderer=renderer, count=panel_rows["total"])

                    finally:
                        await req("closeRename", objectId=oid)
                    await req("scrollState", objectId=oid, category="rename", expect="control_disabled")
                    if rename_pass:
                        break
        finally:
            await req("close")
            deleted = await raw(type="delete", id=oid)
            assert deleted["type"] == "success" and (await raw(type="tree"))["data"] == [], deleted
        if renderer_pass and rename_pass:
            break
    assert renderer_pass, "Reviewed Bedroom Shelf 2 must have a positive renderer-list overflow"
    assert rename_pass, "No positive native shared-material rename-list overflow"
    emit("material_renderer_fixture_cleanup", renderer=renderer_pass, rename=rename_pass)

if __name__ == "__main__":
    asyncio.run(main())
