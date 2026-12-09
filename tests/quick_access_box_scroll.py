"""Verify real virtualized rows, normalized scrolling, exact row selection, and mod GUID search."""
import asyncio
import json
import math
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="quickAccessBox",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),15))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def settled(position=None):
            deadline=time.monotonic()+5
            while True:
                await asyncio.sleep(.2)
                s=await req("scrollState")
                if not s["dirty"] and s["renderedCount"]>0 and (position is None or math.isclose(s["position"],position,abs_tol=.01)): return s
                assert time.monotonic()<deadline,s
        async def result_at(i):
            page=await req("results",offset=i,limit=1)
            assert len(page["items"])==1,page
            return page["items"][0]
        initial=await req("state")
        try:
            await req("open")
            await req("filter",filter="All")
            await req("search",search="Models/General")
            await asyncio.sleep(.3)
            await req("scroll",number=1)
            top=await settled(1)
            assert top["firstRow"]==0 and top["total"]>top["renderedCount"],top
            assert top["firstItemKey"]==(await result_at(0))["itemKey"]
            assert top["lastItemKey"]==(await result_at(top["renderedCount"]-1))["itemKey"]
            passed("quickaccess_native_top_rendered_rows",state=top)
            first=await result_at(0)
            second=await result_at(1)
            assert (await req("selectVisible",itemKey=first["itemKey"]))["selectedItemKey"]==first["itemKey"]
            row=await req("renderedRowState",itemKey=first["itemKey"])
            assert row["itemKey"]==first["itemKey"] and row["name"]==first["name"] and row["group"]==first["group"] and row["category"]==first["category"],row
            assert row["selected"] and row["interactable"] and all(v>0 for v in row["iconRectSize"]),row
            await req("navigateRow",itemKey=second["itemKey"],option="down",expect="selection_mismatch")
            await req("navigateRow",itemKey=first["itemKey"],option="sideways",expect="invalid_value")
            await req("navigateRow",itemKey=first["itemKey"],option="up",expect="control_disabled")
            down=await req("navigateRow",itemKey=first["itemKey"],option="down")
            assert down["selectedItemKey"]==second["itemKey"] and (await req("state"))["selectedItemKey"]==second["itemKey"],down
            up=await req("navigateRow",itemKey=second["itemKey"],option="up")
            assert up["selectedItemKey"]==first["itemKey"] and (await req("state"))["selectedItemKey"]==first["itemKey"],up
            passed("quickaccess_native_directional_navigation")
            # Find a real loaded thumbnail among the rendered native rows.
            thumbnail=None
            for i in range(top["renderedCount"]):
                item=await result_at(i)
                row=await req("renderedRowState",itemKey=item["itemKey"])
                if row["thumbnailPresent"] and row["thumbnailVisible"]:
                    assert all(v>0 for v in row["thumbnailSize"]),row
                    thumbnail=row
                    break
            assert thumbnail is not None,"No actual native thumbnail in stock rendered range"
            passed("quickaccess_native_rendered_thumbnail",size=thumbnail["thumbnailSize"])
            await req("scroll",number=0)
            bottom=await settled(0)
            assert bottom["firstRow"]>0 and bottom["firstRow"]+bottom["renderedCount"]==bottom["total"],bottom
            assert bottom["firstItemKey"]==(await result_at(bottom["firstRow"]))["itemKey"]
            assert bottom["lastItemKey"]==(await result_at(bottom["total"]-1))["itemKey"]
            passed("quickaccess_native_bottom_rendered_rows",state=bottom)
            await req("selectVisible",itemKey=top["firstItemKey"],expect="item_not_rendered")
            await req("renderedRowState",itemKey=top["firstItemKey"],expect="item_not_rendered")
            selected=await req("selectVisible",itemKey=bottom["lastItemKey"])
            assert selected["selectedItemKey"]==bottom["lastItemKey"],selected
            await req("scroll",number=-.1,expect="invalid_value")
            await req("scroll",number=1)
            await settled(1)
            selected=await req("selectVisible",itemKey=top["firstItemKey"])
            assert selected["selectedItemKey"]==top["firstItemKey"],selected
            passed("quickaccess_visible_row_selection_and_guard")
            candidate=None
            # Restrict the positive mod fixture to ordinary furniture/props.
            for term in ("chair","table","bookshelf","sofa","lamp"):
                await req("search",search=term)
                page=await req("results",limit=200)
                candidate=next((r for r in page["items"] if not r["stock"] and not r["sfx"] and r.get("modGuid") and term in r["name"].lower()),None)
                if candidate: break
            assert candidate is not None,"No ordinary modded furniture fixture"
            key=candidate["itemKey"]
            mod=await req("searchMod",itemKey=key)
            assert mod["search"]==candidate["modGuid"].replace(" ","_"),mod
            assert mod["total"]>0,mod
            page=await req("results",limit=200)
            found=False
            matching=0
            while True:
                found|=any(r["itemKey"]==key for r in page["items"])
                matching+=sum(r.get("modGuid")==candidate["modGuid"] for r in page["items"])
                if page.get("nextOffset") is None: break
                page=await req("results",offset=page["nextOffset"],limit=200)
            assert found and matching>0,(candidate,mod)
            passed("quickaccess_positive_mod_search",guid=candidate["modGuid"],item=candidate["name"],total=mod["total"],exactGuidMatches=matching)
            await req("spawn",itemKey=key,expect="unsupported_item")
            passed("quickaccess_modded_spawn_guard")
        finally:
            await req("closeContext")
            await req("filter",filter=initial["filter"])
            await req("search",search=initial["search"])
            if not initial["open"]: await req("close")
            final=await req("state")
            assert all(initial[k]==final[k] for k in ("open","filter","search")),(initial,final)
            passed("quickaccess_scroll_window_restored")
if __name__=="__main__":
    asyncio.run(main())
