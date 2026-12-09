"""QuickAccessBox native UI E2E against an empty disposable scene.

The PowerShell runner must preserve and restore preference/cache files.
"""
import asyncio
import json
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(data):
            await ws.send(json.dumps(data))
            return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**kw):
            r=await raw(dict(type="ui",adapter="quickAccessBox",action=action,**kw))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test_name,**kw):
            print(json.dumps(dict(test=test_name,status="PASS",**kw)),flush=True)
        deadline=time.monotonic()+25
        while True:
            ds=await req("discover")
            a=next(a for a in ds if a["id"]=="quickAccessBox")
            if a["available"]: break
            assert a["code"]=="plugin_not_ready" and time.monotonic()<deadline,a
            await asyncio.sleep(.25)
        passed("quick_access_discovery")
        initial=await req("state")
        tree=await raw(dict(type="tree"))
        assert tree["type"]=="success" and not tree["data"],tree
        oid=None
        folder_id=None
        item=None
        try:
            toolbar=await req("toolbarState")
            assert toolbar["buttonId"]=="Open Window" and toolbar["visible"] and toolbar["interactable"],toolbar
            assert toolbar["open"]==toolbar["toggled"]==toolbar["canvasActive"]==initial["open"] and toolbar["iconMatches"],toolbar
            await req("setToolbarOpen",expect="invalid_value")
            for desired in (False,True,True,False):
                t=await req("setToolbarOpen",value=desired)
                assert t["open"]==t["toggled"]==t["canvasActive"]==desired and t["iconMatches"],t
                assert t["iconColor"]==([0,1,0,1] if desired else [1,1,1,1]),t
                assert (await req("state"))["open"]==desired
                if desired:
                    assert (await req("state"))["searchFocused"]
            passed("native_toolbar_open_close",openColor=[0,1,0,1],closedColor=[1,1,1,1])
            async def native(action,**p):
                r=await raw(dict(type="ui",adapter="nativeWorkspace",action=action,**p))
                assert r["type"]=="success",r
                return r["data"]
            menu=await native("menu")
            try:
                await native("setTab",option="none")
                assert not (await req("addMenuState"))["visible"]
                await req("setAddMenuOpen",value=True,expect="control_disabled")
                await native("setTab",option="add")
                a=await req("addMenuState")
                assert a["visible"] and a["interactable"] and not a["open"],a
                await req("setAddMenuOpen",expect="invalid_value")
                for desired in (True,True,False):
                    a=await req("setAddMenuOpen",value=desired)
                    assert a["open"]==a["toggled"]==desired,a
                    assert (await req("toolbarState"))["iconMatches"]
                    assert (await req("state"))["open"]==desired
                passed("native_add_menu_search_toggle")
            finally:
                await native("setTab",option=menu["tab"])
                assert (await native("menu"))==menu
            await req("open")
            g=await req("windowGeometry")
            original=g["pivot"]
            def close(a,b):
                return all(abs(x-y)<.1 for x,y in zip(a,b))
            bounds=g["bounds"];w,h=g["screen"]
            assert bounds[0]>=0 and bounds[1]>=0 and bounds[2]<=w and bounds[3]<=h,g
            dx=20 if w-bounds[2]>=20 else -20
            assert bounds[0]+dx>=0 and bounds[2]+dx<=w,g
            target=[original[0]+dx,original[1]]
            try:
                await req("moveWindow",vector=[-10000,-10000],expect="invalid_value")
                assert close((await req("windowGeometry"))["pivot"],original)
                moved=await req("moveWindow",vector=target)
                assert close(moved["pivot"],target) and close(moved["sizeDelta"],g["sizeDelta"]) and close(moved["scale"],g["scale"]),moved
                assert close(moved["bounds"],[bounds[0]+dx,bounds[1],bounds[2]+dx,bounds[3]]),moved
                await req("close")
                await req("moveWindow",vector=original,expect="window_closed")
                await req("open")
                assert close((await req("windowGeometry"))["pivot"],target)
                passed("native_window_position",before=original,after=moved["pivot"])
            finally:
                await req("open")
                restored=await req("moveWindow",vector=original)
                assert close(restored["pivot"],original) and close(restored["bounds"],bounds),restored
            await req("open")
            assert (await req("state"))["open"]
            passed("quick_access_open")
            await req("filter",filter="All")
            await req("search",search="cube")
            page=await req("results",limit=200)
            print(json.dumps({"searchTotal":page["total"],"sample":page["items"][:3]}),flush=True)
            candidates=[i for i in page["items"] if i["stock"] and not i["sfx"] and i["groupNo"]==0 and i["categoryNo"]==0 and i["slot"]==1]
            assert len(candidates)==1,page
            item=candidates[0];key=item["itemKey"]
            assert (await req("state"))["search"]=="cube"
            passed("native_search_cube",item=item,total=page["total"])
            await req("search",search="cube -cube")
            assert (await req("results"))["total"]==0
            await req("spawn",itemKey=key,expect="item_not_visible")
            await req("search",search="cube")
            passed("native_negative_search_and_stale_result")
            small=await req("results",limit=1)
            assert len(small["items"])==1
            if small["total"]>1:
                assert small["nextOffset"]==1
                p2=await req("results",offset=1,limit=1)
                assert p2["items"][0]["itemKey"]!=small["items"][0]["itemKey"]
            await req("results",limit=201,expect="invalid_pagination")
            await req("filter",filter="not_a_filter",expect="invalid_filter")
            passed("quick_access_pagination_validation")
            await asyncio.sleep(.35)
            assert (await req("focusSearch"))["searchFocused"]
            selected=await req("selectFirstVisible")
            assert selected.get("selectedItemKey"),selected
            assert not selected["searchFocused"],selected
            passed("native_search_focus_and_row_selection",selected=selected["selectedItemKey"])
            await req("printItemInfo",itemKey=key,expect="window_closed")
            state=await req("openContext",itemKey=key)
            assert state["contextOpen"] and state["contextItemKey"]==key,state
            await req("printItemInfo",itemKey="stale",expect="item_not_visible")
            alternate=next((i for i in page["items"] if i["itemKey"]!=key),None)
            assert alternate is not None
            await req("printItemInfo",itemKey=alternate["itemKey"],expect="selection_mismatch")
            info=await req("printItemInfo",itemKey=key)
            assert info["logged"] is True and info["itemKey"]==key,info
            description=info["description"]
            assert "Group = "+str(item["groupNo"]) in description and "Category = "+str(item["categoryNo"]) in description,info
            assert "Slot = "+str(item["slot"]) in description and "Bundle = " in description and "Asset = " in description,info
            assert "This is a base game item or a hardmod" in description and "Cube" in description,info
            assert (await req("state"))["contextItemKey"]==key
            passed("native_print_item_info",description=description)
            assert not (await req("closeContext"))["contextOpen"]
            await req("printItemInfo",itemKey=key,expect="window_closed")
            passed("native_context_menu")
            category=await req("searchCategory",itemKey=key)
            assert category["search"]=="Models/General",category
            assert any(i["itemKey"]==key for i in (await req("results",limit=200))["items"]),category
            await req("search",search="cube")
            await req("searchMod",itemKey=key,expect="control_disabled")
            passed("native_category_search")
            await req("setFavorite",itemKey=key,value=True)
            await req("filter",filter="Favorites")
            assert any(i["itemKey"]==key and i["favorite"] for i in (await req("results",limit=200))["items"])
            await req("setFavorite",itemKey=key,value=False)
            assert not any(i["itemKey"]==key for i in (await req("results",limit=200))["items"])
            await req("filter",filter="All")
            await req("setFavorite",itemKey=key,value=item["favorite"])
            passed("native_favorite_filter_and_restore")
            await req("setHidden",itemKey=key,value=True)
            await req("filter",filter="Hidden")
            assert any(i["itemKey"]==key and i["hidden"] for i in (await req("results",limit=200))["items"])
            await req("filter",filter="Filtered")
            assert not any(i["itemKey"]==key for i in (await req("results",limit=200))["items"])
            await req("filter",filter="All")
            await req("setHidden",itemKey=key,value=False)
            await req("filter",filter="Hidden")
            assert not any(i["itemKey"]==key for i in (await req("results",limit=200))["items"])
            await req("filter",filter="All")
            await req("setHidden",itemKey=key,value=item["hidden"])
            passed("native_hidden_filter_and_restore")
            r=await req("spawn",itemKey=key)
            oid=r["objectId"]
            observed=await raw(dict(type="tree",id=oid))
            node=observed["data"][0]
            assert node["objectInfo"]["type"]=="OCIItem" and node["objectInfo"]["itemDetail"]=={"group":0,"category":0,"itemId":1} and "cube" in node["name"].lower(),observed
            print(json.dumps({"spawnReadback":node}),flush=True)
            passed("native_spawn_cube",objectId=oid,name=node["name"])
            deleted=await raw(dict(type="delete",id=oid))
            assert deleted["type"]=="success",deleted
            oid=None
            assert (await raw(dict(type="tree")))["data"]==tree["data"]
            passed("spawned_object_cleanup")
            # Native parent/sibling paths use the exact selected object ID.
            folder=await raw(dict(type="add",command="folder",name="QuickAccessParentFixture"))
            assert folder["type"]=="success",folder
            folder_id=folder["objectId"]
            async def select_object(target):
                r=await raw(dict(type="ui",adapter="timeline",action="open"))
                assert r["type"]=="success",r
                r=await raw(dict(type="ui",adapter="timeline",action="selectObject",objectId=target))
                assert r["type"]=="success",r
                r=await raw(dict(type="ui",adapter="timeline",action="close"))
                assert r["type"]=="success",r
            await asyncio.sleep(.25)
            await select_object(folder_id)
            await req("spawnChild",itemKey=key,objectId=999999,expect="selection_mismatch")
            child=await req("spawnChild",itemKey=key,objectId=folder_id)
            assert child["parentId"]==folder_id,child
            await asyncio.sleep(.25)
            await select_object(child["objectId"])
            sibling=await req("spawnSibling",itemKey=key,objectId=child["objectId"])
            assert sibling["parentId"]==folder_id,sibling
            observed=await raw(dict(type="tree",id=folder_id))
            children=observed["data"][0]["children"]
            assert {n["objectInfo"]["id"] for n in children}=={child["objectId"],sibling["objectId"]},observed
            assert all(n["objectInfo"]["itemDetail"]=={"group":0,"category":0,"itemId":1} for n in children)
            passed("native_child_and_sibling_spawn",parentId=folder_id,children=[child["objectId"],sibling["objectId"]])
            r=await raw(dict(type="delete",id=folder_id))
            assert r["type"]=="success",r
            folder_id=None
            assert (await raw(dict(type="tree")))["data"]==tree["data"]
            passed("native_parent_fixture_cleanup")
            # Exercise native delayed parentage callbacks after the owner has been destroyed.
            # Queue the sibling spawn and subtree deletion together; the server preserves order.
            for cycle in range(4):
                f=await raw(dict(type="add",command="folder",name="Socket Lifetime Fixture"))
                assert f["type"]=="success",f
                folder_id=f["objectId"]
                await asyncio.sleep(.15)
                await select_object(folder_id)
                first=await req("spawnChild",itemKey=key,objectId=folder_id)
                await asyncio.sleep(.15)
                await select_object(first["objectId"])
                await ws.send(json.dumps(dict(type="ui",adapter="quickAccessBox",action="spawnSibling",itemKey=key,objectId=first["objectId"])))
                await ws.send(json.dumps(dict(type="delete",id=folder_id)))
                spawned=json.loads(await asyncio.wait_for(ws.recv(),15))
                deleted=json.loads(await asyncio.wait_for(ws.recv(),15))
                assert spawned["type"]=="success" and spawned["data"]["parentId"]==folder_id,spawned
                assert deleted["type"]=="success",deleted
                folder_id=None
                await asyncio.sleep(.15)
                assert (await raw(dict(type="tree")) )["data"]==tree["data"]
            passed("native_delayed_parentage_owner_cleanup",cycles=4)
        finally:
            await req("open")
            if item is not None:
                await req("filter",filter="All")
                await req("search",search="cube")
                await req("setFavorite",itemKey=item["itemKey"],value=item["favorite"])
                await req("setHidden",itemKey=item["itemKey"],value=item["hidden"])
            if oid is not None: await raw(dict(type="delete",id=oid))
            if folder_id is not None: await raw(dict(type="delete",id=folder_id))
            await req("closeContext")
            await req("filter",filter=initial["filter"])
            await req("search",search=initial["search"])
            if not initial["open"]: await req("close")
            final=await req("state")
            assert all(final[k]==initial[k] for k in ("open","search","filter")), (initial,final)
            assert (await raw(dict(type="tree")))["data"]==tree["data"]
            passed("quick_access_window_scene_restored")

if __name__=="__main__":
    asyncio.run(main())
