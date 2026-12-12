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
if __name__ == "__main__":
    asyncio.run(main())
