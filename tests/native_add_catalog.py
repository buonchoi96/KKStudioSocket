"""Verify actual native Add panel, catalog rows and creation on stock fixtures."""
import asyncio,json,sys,os,hashlib,pathlib
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p));r=json.loads(await asyncio.wait_for(ws.recv(),25))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def add(action,**p):return await raw(type="ui",adapter="nativeAdd",action=action,**p)
        async def workspace(action,**p):return await raw(type="ui",adapter="nativeWorkspace",action=action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        root=await workspace("menu")
        await workspace("setTab",option="add")
        p0=await add("panels")
        print(json.dumps(dict(test="native_add_panels_inventory",status="OBSERVED",state=p0)),flush=True)
        ids=[]
        async def panel(kind):
            await workspace("setTab",option="add")
            p=await add("panels")
            row=next(x for x in p["panels"] if x["id"]==kind)
            assert row["enabled"] and row["bindingVerified"],row
            p=await add("setPanel",row=p["selected"],number=row["row"])
            assert p["selected"]==row["row"] and next(x for x in p["panels"] if x["row"]==row["row"])["visible"],p
            return p
        async def delete(oid):
            await raw(type="delete",id=oid);ids.remove(oid)
            await workspace("setTab",option="add")
        async def choose_group(g):
            a=await add("groups",limit=200)
            r=next(x for x in a["items"] if x["id"]==g)
            return await add("selectGroup",row=g,name=r["name"],number=a["selected"],limit=200)
        async def choose_category(g,c):
            a=await add("categories",limit=200)
            assert a["group"]==g,a
            r=next(x for x in a["page"]["items"] if x["id"]==c)
            return await add("selectCategory",row=c,name=r["name"],number=a["page"]["selected"],parentId=g,limit=200)
        map0=None
        maprows=[]
        async def wait_map(target):
            for _ in range(100):
                m=await add("mapState")
                if not m["loading"] and m["map"]==m["loadedId"]==target and m["root"]==(target!=-1):return m
                await asyncio.sleep(.15)
            raise AssertionError(("map not ready",target,m))
        async def set_map(target):
            await panel("map")
            m=await add("mapState")
            r=next(x for x in maprows if x["id"]==target)
            await add("setMap",row=target,name=r["name"],number=m["map"],value=True,objectIds=ids)
            return await wait_map(target)
        try:
            await add("setPanel",row=999,number=0,expect="selection_mismatch")
            for p in p0["panels"]:
                if not p["enabled"] or not p["bindingVerified"]:
                    print(json.dumps(dict(test="native_add_panel_unverified",status="OBSERVED",state=p)),flush=True)
                    continue
                q=await add("panels")
                q=await add("setPanel",row=q["selected"],number=p["row"])
                assert q["selected"]==p["row"] and next(x for x in q["panels"] if x["row"]==p["row"])["visible"],q
                passed("native_add_panel",control=p["id"],row=p["row"])
            q=await add("panels")
            if q["selected"]>=0:
                q=await add("setPanel",row=q["selected"],number=-1)
                assert q["selected"]==-1 and not any(x["visible"] for x in q["panels"]),q
                passed("native_add_panel_close")
            await panel("item")
            g0=await add("groups",limit=200)
            print(json.dumps(dict(test="native_add_groups_inventory",status="OBSERVED",state={"selected":g0["selected"],"total":g0["total"],"items":g0["items"][:3]})),flush=True)
            g=next(x for x in g0["items"] if x["id"]==0)
            await add("selectGroup",row=0,name=g["name"],number=999,expect="selection_mismatch")
            await add("selectGroup",row=0,name="__stale__",number=g0["selected"],expect="selection_mismatch")
            others=[x for x in g0["items"] if x["id"]!=0 and x["enabled"]]
            if others:
                q=await choose_group(others[0]["id"])
                assert q["group"]==others[0]["id"],q
            q=await choose_group(0)
            assert q["group"]==0,q
            assert (await add("groups",limit=200))["selected"]==0
            passed("native_add_item_group")
            c0=await add("categories",limit=200)
            print(json.dumps(dict(test="native_add_categories_inventory",status="OBSERVED",state=c0)),flush=True)
            c=next(x for x in c0["page"]["items"] if x["id"]==0)
            await add("selectCategory",row=0,name=c["name"],number=c0["page"]["selected"],parentId=999,expect="selection_mismatch")
            others=[x for x in c0["page"]["items"] if x["id"]!=0 and x["enabled"]]
            if others:
                q=await choose_category(0,others[0]["id"])
                assert q["category"]==others[0]["id"],q
            q=await choose_category(0,0)
            assert q["group"]==q["category"]==0,q
            passed("native_add_item_category")
            a=await add("items",limit=200)
            print(json.dumps(dict(test="native_add_items_inventory",status="OBSERVED",group=a["group"],category=a["category"],total=a["page"]["total"],items=a["page"]["items"][:8])),flush=True)
            item=next((x for x in a["page"]["items"] if x["id"]==1),None)
            assert item is not None,a["page"]["total"]
            q=await add("items",limit=1,offset=1)
            assert q["page"]["total"]==a["page"]["total"] and q["page"]["items"]==a["page"]["items"][1:2],q
            passed("native_add_item_discovery")
            inventory=await add("itemInventory",limit=200)
            assert inventory["scope"]=="native_model" and inventory["total"]==len(inventory["items"]),inventory
            assert inventory["itemCount"]==sum(x["itemCount"] for x in inventory["items"]),inventory
            assert inventory["categoryCount"]==sum(x["categoryCount"] for x in inventory["items"]),inventory
            assert [x["id"] for x in inventory["items"]]==sorted({x["id"] for x in inventory["items"]}),inventory
            small=await add("itemInventory",offset=1,limit=2)
            assert small["items"]==inventory["items"][1:3] and small["itemCount"]==inventory["itemCount"],small
            group0=next(x for x in inventory["items"] if x["id"]==0)
            sub=await add("itemInventory",parentId=0,limit=200)
            assert sub["scope"]=="native_model" and sub["group"]==0 and sub["total"]==group0["categoryCount"] and sub["itemCount"]==group0["itemCount"],sub
            assert sum(x["itemCount"] for x in sub["items"])==sub["itemCount"],sub
            assert next(x for x in sub["items"] if x["id"]==0)["itemCount"]==a["page"]["total"],sub
            await add("itemInventory",parentId=2147483647,expect="target_not_found")
            assert await add("items",limit=200)==a and await raw(type="tree")==[]
            print(json.dumps(dict(test="native_item_model_inventory",status="OBSERVED",inventory=inventory,group0=sub,visibleGroups=g0["total"])),flush=True)
            passed("native_item_model_inventory_counts")
            if "--vanilla" in sys.argv:
                binding=await add("items",option="binding",limit=200)
                print(json.dumps(dict(test="native_item_binding_inventory",status="OBSERVED",state={k:v for k,v in binding.items() if k!="page"})),flush=True)
                assert binding["group"]==binding["category"]==0,binding
                assert binding["activeNodes"]==binding["boundRows"]==binding["vanillaRows"]==a["page"]["total"]>0,binding
                assert binding["optimizedRows"]==0 and not any(binding[k] for k in ("prefixes","postfixes","transpilers","finalizers")),binding
                assert binding["page"]==a["page"],binding
                page=await add("items",option="binding",limit=1,offset=1)
                assert page["page"]["items"]==a["page"]["items"][1:2] and page["page"]["total"]==a["page"]["total"],page
                passed("native_item_vanilla_binding",rows=binding["vanillaRows"])
            await add("addItem",row=1,name=item["name"],parentId=0,number=0,value=True,objectIds=[999],expect="selection_mismatch")
            q=await add("addItem",row=1,name=item["name"],parentId=0,number=0,value=True,objectIds=[])
            ids.append(q["objectId"])
            assert q["type"]=="OCIItem" and q["group"]==q["category"]==0 and q["catalogId"]==1 and q["rendererCount"]>0,q
            passed("native_add_item_create",catalogId=1,rendererCount=q["rendererCount"])
            await delete(ids[0])

            if os.environ.get("KKSTUDIOSOCKET_VERIFY_STOCK_PRIMITIVES")=="1":
                game=pathlib.Path(os.environ["KKSTUDIOSOCKET_PRIMITIVE_GAME_PATH"]).resolve(strict=True)
                bundle=game/"abdata"/"studio"/"00.unity3d"
                assert bundle.is_file() and not bundle.is_symlink() and bundle.resolve(strict=True).is_relative_to(game),bundle
                with bundle.open("rb") as stream:
                    digest=hashlib.file_digest(stream,"sha256").hexdigest().upper()
                assert digest=="0CE72A22281A46ECCDD8D50BED248C830BFE8042CE7D4CE29A5FD736E8E9CCE0",digest
                provenance=await add("items",option="provenance",limit=200)
                assert provenance["group"]==provenance["category"]==0,provenance
                assert provenance["total"]==a["page"]["total"],provenance
                small=await add("items",option="provenance",offset=1,limit=1)
                assert small["items"]==provenance["items"][1:2] and small["total"]==provenance["total"],small
                fixtures={0:("Sphere","sphere"),2:("Pyramid","pyramid"),3:("Cone","cone"),4:("Cylinder","cylinder"),5:("Diamond","octahedron"),6:("Ring","torus")}
                for item_id,(label,asset) in fixtures.items():
                    entry=next(x for x in provenance["items"] if x["id"]==item_id)
                    assert entry==dict(id=item_id,name=label+" (General)",enabled=True,manifest="studio00",bundlePath="studio/00.unity3d",fileName="p_koi_stu_"+asset+"01_02"),entry
                    assert await raw(type="tree")==[]
                    q=await add("addItem",row=item_id,name=entry["name"],parentId=0,number=0,value=True,objectIds=[])
                    ids.append(q["objectId"])
                    assert q["type"]=="OCIItem" and q["group"]==q["category"]==0 and q["catalogId"]==item_id and q["itemActive"] and q["rendererCount"]>0,q
                    await delete(ids[0])
                    assert await raw(type="tree")==[]
                    passed("native_add_stock_primitive",catalogId=item_id,asset=entry["fileName"],rendererCount=q["rendererCount"],bundleSHA256=digest)

            if os.environ.get("KKSTUDIOSOCKET_VERIFY_ORDINARY_ITEMS")=="1":
                game=pathlib.Path(os.environ["KKSTUDIOSOCKET_ORDINARY_ITEM_GAME_PATH"]).resolve(strict=True)
                bundle=game/"abdata"/"studio"/"00.unity3d"
                assert bundle.is_file() and bundle.resolve(strict=True).is_relative_to(game) and all(not p.is_symlink() for p in (game/"abdata",bundle.parent,bundle)),bundle
                with bundle.open("rb") as stream:
                    digest=hashlib.file_digest(stream,"sha256").hexdigest().upper()
                assert digest=="0CE72A22281A46ECCDD8D50BED248C830BFE8042CE7D4CE29A5FD736E8E9CCE0",digest
                fixtures=(
                    (1,"Base",6,"Ground",652,"Asphalt Floor 1","o_koi_stu_asufaruto00_01"),
                    (1,"Base",8,"Walls",670,"Block Wall 1","o_koi_stu_block00_01"),
                    (2,"Furniture",12,"Desk",58,"Rectangular Table","p_koi_stu_table00_00"),
                    (2,"Furniture",12,"Desk",53,"Desk 1","p_koi_stu_desk00_00"),
                    (2,"Furniture",13,"Chair",67,"Chair 1","p_koi_stu_isu00_00"),
                    (2,"Furniture",15,"Shelves",103,"Small Shelf 1","p_koi_stu_kodana00_00"),
                    (2,"Furniture",13,"Chair",68,"Chair 2","p_koi_stu_isu03_00"),
                    (2,"Furniture",13,"Chair",69,"Dining Chair 1","p_koi_stu_isu06_00"),
                    (2,"Furniture",13,"Chair",72,"Wooden Chair","p_koi_stu_isu05_00"),
                    (2,"Furniture",15,"Shelves",104,"Small Shelf 2","p_koi_stu_kodana01_00"),
                    (2,"Furniture",15,"Shelves",108,"Office Shelf 1","p_koi_stu_tana03_00"),
                    (2,"Furniture",15,"Shelves",120,"Library Shelf 1","p_koi_stu_kitana00_00"),
                    (1,"Base",6,"Ground",653,"Asphalt Floor 2","o_koi_stu_yuka_03_01"),
                    (1,"Base",6,"Ground",654,"Asphalt Floor 3","o_koi_stu_yuka_04_01"),
                    (1,"Base",6,"Ground",656,"Stone Floor 1","o_koi_stu_yuka_00_01"),
                    (1,"Base",6,"Ground",658,"Brick Floor 1","o_koi_stu_yuka_05_01"),
                    (1,"Base",6,"Ground",660,"Tile Floor 1","o_koi_stu_yuka_08_01"),
                    (1,"Base",8,"Walls",671,"Block Wall 2","o_koi_stu_block01_01"),
                    (1,"Base",8,"Walls",894,"Stone Wall 1","o_koi_stu_wall00_01"),
                    (1,"Base",8,"Walls",899,"Wood Wall","o_koi_stu_kinokabe00_01"),
                )
                fixtures += (
                    (1,"Base",6,"Ground",657,"Stone Floor 2","o_koi_stu_yuka_01_01"),
                    (1,"Base",6,"Ground",659,"Brick Floor 2","o_koi_stu_yuka_06_01"),
                    (1,"Base",6,"Ground",661,"Tile Floor 2","o_koi_stu_yuka_09_01"),
                    (1,"Base",8,"Walls",893,"Block Wall 3","p_koi_stu_wallita00_01"),
                    (1,"Base",8,"Walls",895,"Stone Wall 2","p_koi_stu_wallita01_01"),
                    (1,"Base",8,"Walls",896,"Stone Wall 3","p_koi_stu_wallita02_01"),
                    (2,"Furniture",12,"Desk",54,"Desk 2","p_koi_stu_desk02_00"),
                    (2,"Furniture",13,"Chair",70,"Dining Chair 2","p_koi_stu_isu07_00"),
                )
                fixtures += (
                    (1,"Base",6,"Ground",655,"Asphalt Floor 4","o_koi_stu_cyurinyuka00_01"),
                    (1,"Base",8,"Walls",997,"Stone Wall 4","o_koi_stu_ishirwnga00_01"),
                    (2,"Furniture",15,"Shelves",105,"Small Shelf 3","p_koi_stu_kodana02_00"),
                    (2,"Furniture",15,"Shelves",106,"Small Shelf 4","p_koi_stu_kodana02a_00"),
                    (2,"Furniture",15,"Shelves",109,"Office Shelf 2","p_koi_stu_tana04_00"),
                    (2,"Furniture",15,"Shelves",110,"Office Shelf 3","p_koi_stu_tana05_00"),
                    (2,"Furniture",15,"Shelves",111,"Office Shelf 4","p_koi_stu_tana06_00"),
                    (2,"Furniture",15,"Shelves",112,"Office Shelf 5","p_koi_stu_tana07_00"),
                    (2,"Furniture",15,"Shelves",121,"Library Shelf 2","p_koi_stu_kitana00a_00"),
                    (2,"Furniture",15,"Shelves",122,"Library Shelf 3","p_koi_stu_kitana01_00"),
                    (2,"Furniture",15,"Shelves",123,"Library Shelf 4","p_koi_stu_kitana01a_00"),
                    (2,"Furniture",15,"Shelves",124,"Library Shelf 5","p_koi_stu_kitana02_00"),
                    (2,"Furniture",15,"Shelves",125,"Library Shelf 6","p_koi_stu_kitana02a_00"),
                    (2,"Furniture",15,"Shelves",127,"Small Shelf 5","p_koi_stu_kodana04_00"),
                    (2,"Furniture",15,"Shelves",128,"Small Shelf 6","p_koi_stu_kodana05_00"),
                    (2,"Furniture",15,"Shelves",129,"Small Shelf 7","p_koi_stu_kodana06_00"),
                    (2,"Furniture",15,"Shelves",130,"Office Shelf 6","p_koi_stu_tana08_00"),
                )
                if os.environ.get("KKSTUDIOSOCKET_VERIFY_ORDINARY_EXTENDED")=="1":
                    # Rev132 exact live identities; the 30-renderer shelf is a distinct complex fixture.
                    fixtures=(
                        (2,"Furniture",15,"Shelves",114,"Large Shelf 1","p_koi_stu_syokkidana00_00"),
                        (2,"Furniture",15,"Shelves",115,"Large Shelf 2","p_koi_stu_kidana00_00"),
                        (2,"Furniture",15,"Shelves",107,"Bedroom Shelf 5","p_koi_stu_tvtana00_00"),
                        (2,"Furniture",15,"Shelves",113,"Shelf 8","p_koi_stu_tana17_00"),
                        (2,"Furniture",15,"Shelves",116,"Bedroom Shelf 1","p_koi_stu_tana00_00"),
                        (2,"Furniture",15,"Shelves",117,"Bedroom Shelf 2","p_koi_stu_tana00a_00"),
                        (2,"Furniture",12,"Desk",55,"Folding Desk","p_koi_stu_desk01_00"),
                        (2,"Furniture",12,"Desk",56,"Corner Desk","p_koi_stu_desk03_00"),
                        (2,"Furniture",12,"Desk",682,"Teacher's Desk","p_koi_stu_kyoutaku00_01"),
                        (1,"Base",6,"Ground",738,"Gym Floor","p_koi_stu_taiikuyuka_00_00"),
                        (1,"Base",8,"Walls",739,"Gym Wall","p_koi_stu_taikukabe00_00"),
                    )
                if os.environ.get("KKSTUDIOSOCKET_VERIFY_STRUCTURAL_ITEMS")=="1":
                    assert os.environ.get("KKSTUDIOSOCKET_VERIFY_ORDINARY_EXTENDED")!="1"
                    # Exact Rev134 Focus1 stock provenance; no arbitrary discovered row is created.
                    fixtures=(
                        (1, 'Base', 7, 'Doors', 19, 'Sliding Door 1', 'p_koi_stu_husuma00_00'),
                        (1, 'Base', 7, 'Doors', 20, 'Sliding Door 2', 'p_koi_stu_husuma01_00'),
                        (1, 'Base', 7, 'Doors', 21, 'Shower Door', 'p_koi_stu_shawerdoa00_00'),
                        (1, 'Base', 7, 'Doors', 22, 'Paper Door 1', 'p_koi_stu_syouzi00_00'),
                        (1, 'Base', 7, 'Doors', 23, 'Paper Door 2', 'p_koi_stu_syouzi01_00'),
                        (1, 'Base', 7, 'Doors', 24, 'Door', 'p_koi_stu_to00_00'),
                        (1, 'Base', 7, 'Doors', 25, 'Toilet Door 1', 'p_koi_stu_toiletdoa00_00'),
                        (1, 'Base', 7, 'Doors', 26, 'Toilet Door 2', 'p_koi_stu_toiletdoa01_00'),
                        (1, 'Base', 7, 'Doors', 892, 'Glass-Paned Paper Door', 'o_koi_stu_watobira00_01'),
                        (1, 'Base', 9, 'Stairs', 34, 'Wooden Stairs', 'p_koi_stu_kaidan00_00'),
                        (1, 'Base', 9, 'Stairs', 676, 'Stone Stairs 1', 'o_koi_stu_kaidan00_01'),
                        (1, 'Base', 9, 'Stairs', 677, 'Stone Stairs 2', 'o_koi_stu_kaidan01_01'),
                        (1, 'Base', 76, 'Structures', 989, 'Building 1', 'o_koi_stu_bir00_01'),
                        (1, 'Base', 76, 'Structures', 990, 'Building 2', 'o_koi_stu_bir01_01'),
                        (1, 'Base', 76, 'Structures', 991, 'Building 3', 'o_koi_stu_bir02_01'),
                        (2, 'Furniture', 14, 'Dividers', 27, 'Shower Divider 1', 'p_koi_stu_shawerwall00_00'),
                        (2, 'Furniture', 14, 'Dividers', 28, 'Shower Divider 2', 'p_koi_stu_shawerwall01_00'),
                        (2, 'Furniture', 14, 'Dividers', 29, 'Shower Divider 3', 'p_koi_stu_shawerwall02_00'),
                        (2, 'Furniture', 14, 'Dividers', 30, 'Toilet Divider 1', 'p_koi_stu_toiletwall00_00'),
                        (2, 'Furniture', 14, 'Dividers', 31, 'Toilet Divider 2', 'p_koi_stu_toiletwall01_00'),
                        (2, 'Furniture', 14, 'Dividers', 32, 'Toilet Divider 3', 'p_koi_stu_toiletwall02_00'),
                        (2, 'Furniture', 14, 'Dividers', 33, 'Toilet Divider 4', 'p_koi_stu_toiletwall03_00'),
                        (2, 'Furniture', 14, 'Dividers', 189, 'Partition', 'p_koi_stu_part00_00'),
                    )
                # Review every exact live identity before any fixture creation.
                async def ordinary_item(fixture):
                    g,gn,c,cn,i,label,asset=fixture
                    await panel("item")
                    groups=await add("groups",limit=200)
                    assert any(x["id"]==g and x["name"]==gn and x["enabled"] for x in groups["items"]),groups
                    categories=await choose_group(g)
                    assert any(x["id"]==c and x["name"]==cn and x["enabled"] for x in categories["page"]["items"]),categories
                    await choose_category(g,c)
                    page=await add("items",option="provenance",search=label,limit=30)
                    assert page["group"]==g and page["category"]==c,page
                    matches=[x for x in page["items"] if x["id"]==i]
                    assert matches==[dict(id=i,name=label,enabled=True,manifest="studio00",bundlePath="studio/00.unity3d",fileName=asset)],matches
                    return matches[0]
                for fixture in fixtures:await ordinary_item(fixture)
                for fixture in fixtures:
                    g,_,c,_,i,label,asset=fixture
                    await ordinary_item(fixture)
                    assert not ids and await raw(type="tree")==[]
                    await add("addItem",row=i,name=label,parentId=g,number=999,value=True,objectIds=[],expect="selection_mismatch")
                    assert await raw(type="tree")==[]
                    q=await add("addItem",row=i,name=label,parentId=g,number=c,value=True,objectIds=[])
                    ids.append(q["objectId"])
                    assert q["type"]=="OCIItem" and (q["group"],q["category"],q["catalogId"])==(g,c,i) and q["itemActive"] and q["rendererCount"]>0,q
                    actual=await workspace("readNode",objectId=q["objectId"])
                    assert actual["itemActive"] and actual["enabledRenderers"]>0,actual
                    if os.environ.get("KKSTUDIOSOCKET_VERIFY_ORDINARY_EXTENDED")=="1" and (g,c,i)==(2,15,117):
                        assert actual["rendererCount"]==30 and actual["enabledRenderers"]==30,actual
                    if os.environ.get("KKSTUDIOSOCKET_VERIFY_ORDINARY_VISIBILITY")=="1":
                        for visible in (False,True):
                            state=await workspace("setVisible",objectId=q["objectId"],value=visible)
                            assert state["visible"]==state["itemVisible"]==visible and state["rendererCount"]>0 and state["enabledRenderers"]==(state["rendererCount"] if visible else 0),state
                            assert await workspace("readNode",objectId=q["objectId"])==state
                        passed("native_ordinary_stock_visibility",group=g,category=c,catalogId=i,renderers=actual["rendererCount"])
                    await delete(ids[0])
                    assert await raw(type="tree")==[]
                    passed("native_add_ordinary_stock_item",group=g,category=c,catalogId=i,name=label,asset=asset,bundleSHA256=digest,renderers=q["rendererCount"],enabledRenderers=actual["enabledRenderers"])
                await panel("item")
                await choose_group(0)
                await choose_category(0,0)

            if os.environ.get("KKSTUDIOSOCKET_DISCOVER_ORDINARY_ITEMS")=="1":
                # Read-only discovery. Only exact ordinary group names and explicitly
                # selected furniture/base categories may be inspected; no creation here.
                for group_id,group_name in ((1,"Base"),(2,"Furniture")):
                    await panel("item")
                    groups=await add("groups",limit=200)
                    group=next(x for x in groups["items"] if x["id"]==group_id)
                    assert group["name"]==group_name and group["enabled"],group
                    categories=await choose_group(group_id)
                    print(json.dumps(dict(test="native_ordinary_item_categories",status="OBSERVED",group=group_id,items=categories["page"]["items"])),flush=True)
                    for category in categories["page"]["items"]:
                        if not category["enabled"] or category["name"].lower() not in {"general","table","tables","chair","chairs","desk","desks","shelf","shelves","floor","wall","walls","ground","base","furniture"}:continue
                        await choose_category(group_id,category["id"])
                        for term in ("table","chair","desk","shelf","floor","wall","cube"):
                            page=await add("items",option="provenance",search=term,limit=30)
                            assert page["group"]==group_id and page["category"]==category["id"],page
                            ordinary=[r for r in page["items"] if r.get("manifest")=="studio00" and r.get("bundlePath","").startswith("studio/") and r["enabled"]]
                            if ordinary:print(json.dumps(dict(test="native_ordinary_item_candidates",status="OBSERVED",group=group_id,category=category["id"],term=term,items=ordinary)),flush=True)
                assert await raw(type="tree")==[]
                await choose_group(0)
                await choose_category(0,0)
                passed("native_ordinary_item_discovery")

            if os.environ.get("KKSTUDIOSOCKET_DISCOVER_STRUCTURAL_ITEMS")=="1":
                # Read-only exact neutral category inventory. Never create a newly discovered row.
                scopes=((1,"Base",7,"Doors",("door",)),(1,"Base",9,"Stairs",("stair",)),
                        (1,"Base",76,"Structures",("structure","building","bridge","pillar","roof")),
                        (2,"Furniture",14,"Dividers",("divider","partition","screen")))
                for group_id,group_name,category_id,category_name,terms in scopes:
                    await panel("item")
                    groups=await add("groups",limit=200)
                    assert any(x["id"]==group_id and x["name"]==group_name and x["enabled"] for x in groups["items"]),groups
                    categories=await choose_group(group_id)
                    assert any(x["id"]==category_id and x["name"]==category_name and x["enabled"] for x in categories["page"]["items"]),categories
                    await choose_category(group_id,category_id)
                    found={}
                    for term in terms:
                        page=await add("items",option="provenance",search=term,limit=100)
                        assert page["group"]==group_id and page["category"]==category_id,page
                        for row in page["items"]:
                            if row.get("manifest")=="studio00" and row.get("bundlePath")=="studio/00.unity3d" and row["enabled"]:
                                found[row["id"]]=row
                    print(json.dumps(dict(test="native_structural_catalog_candidates",status="OBSERVED",group=group_id,category=category_id,name=category_name,items=list(found.values()))),flush=True)
                assert await raw(type="tree")==[]
                await choose_group(0)
                await choose_category(0,0)
                passed("native_structural_catalog_discovery")

            await panel("light")
            lights=await add("lights",limit=200)
            print(json.dumps(dict(test="native_add_lights_inventory",status="OBSERVED",state=lights)),flush=True)
            # Resolve the known ordinary light fixtures from the exact live unique
            # label, then pass both native ID and label to the guarded Add operation.
            # Installed mod catalog IDs have changed between runtime checkpoints.
            expected_lights=("Entire Map","Point Light","Spotlight",
                "D-MODMAP","P-MODMAP","S-MODMAP",
                "[MK90]Point 1 V CHA","[MK90]Point 1 V MAP","[MK90]Point MAP",
                "[MK90]Point 2 V MAP","[MK90]Point 2 V CHA","[MK90]Spot V CHA",
                "[MK90]Spot V MAP","[MK90]Spot MAP","[MK90]Direction MAP")
            for label in expected_lights:
                await panel("light")
                live=await add("lights",limit=200)
                matches=[r for r in live["items"] if r["name"]==label]
                if not matches and label not in expected_lights[:3]:
                    print(json.dumps(dict(test="native_add_light_fixture_absent",status="OBSERVED",name=label)),flush=True)
                    continue
                assert len(matches)==1 and matches[0]["enabled"],matches
                r=matches[0]
                assert not ids and await raw(type="tree")==[]
                await add("addLight",row=r["id"],name=label+" stale",value=True,objectIds=[],expect="selection_mismatch")
                assert await raw(type="tree")==[]
                q=await add("addLight",row=r["id"],name=label,value=True,objectIds=[])
                ids.append(q["objectId"])
                assert q["type"]=="OCILight" and q["catalogId"]==r["id"] and q["lightCount"]>0,q
                node=await workspace("readNode",objectId=q["objectId"])
                assert node.get("parentId") is None,node
                await delete(ids[0])
                assert await raw(type="tree")==[]
                passed("native_add_light_create",row=r["id"],name=label,lightCount=q["lightCount"])
            await panel("map")
            maps=await add("maps",limit=200)
            maprows=maps["items"]
            map0=await add("mapState")
            print(json.dumps(dict(test="native_add_map_inventory",status="OBSERVED",state=map0,total=maps["total"],items=maprows[:12])),flush=True)
            none=next(x for x in maprows if x["id"]==-1)
            assert map0["map"]==map0["loadedId"]==-1 and not map0["root"],map0
            await add("setMap",row=-1,name=none["name"],number=999,value=True,objectIds=[],expect="selection_mismatch")
            # Restrict fixture to known ordinary stock map labels and small IDs.
            safe={"教室","教室1","教室２","公園","校門","学校","通学路","廊下","屋上","グラウンド","体育館",
                  "Classroom","Classroom 1","Park","School Gate","School","Hallway","Rooftop","Gymnasium","Schoolyard","School Grounds"}
            candidates=[r for r in maprows if 0<=r["id"]<30 and r["name"] in safe and r["enabled"]]
            if candidates:
                r=candidates[0]
                m=await set_map(r["id"])
                assert m["active"] and m["rendererCount"]>0,m
                await panel("map")
                assert (await add("maps"))["selected"]==r["id"]
                passed("native_add_map_load",row=r["id"],renderers=m["rendererCount"],mobRenderers=m["mobRendererCount"])
                m=await set_map(-1)
                assert not m["root"] and m["rendererCount"]==0,m
                passed("native_add_map_clear")
            else:
                await set_map(-1)
                passed("native_add_map_none_guard")
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_STOCK_MAPS")=="1":
                game=pathlib.Path(os.environ["KKSTUDIOSOCKET_STOCK_MAP_GAME_PATH"]).resolve(strict=True)
                await panel("map")
                provenance=await add("maps",option="provenance",limit=200)
                assert provenance["selected"]==-1 and provenance["total"]==maps["total"],provenance
                assert [(r["id"],r["name"],r["enabled"]) for r in provenance["items"]]==[(r["id"],r["name"],r["enabled"]) for r in maprows]
                assert await add("mapState")==map0
                fixtures={
                    "courtyard":({"Courtyard","School Courtyard","Schoolyard"},"D9465B1AA2B8DD5B8A0CE96D477B8A607922A55CCC7F4F2A6501E519A44DF700"),
                    "gymnasium":({"Gymnasium","Gym"},"E128384404DC4CF7F2AC4E1B441C9539384AFA136495BAC2604ECA2AECEC6D1C"),
                    "libraryroom":({"Library","Library Room"},"541BAF2E14B2B80D88076BDB219CA355C627931A8EB3FA1AF716850C2CC426FB"),
                    "warehouse":({"Equipment Storehouse"},"47B35684B7668E5A07EE342C9DB7CB291DE60CC8A68F70F73C725428556B66A9"),
                }
                # Keep the full compact inventory stable while checking bounded provenance pages.
                page=await add("maps",option="provenance",offset=4,limit=3)
                assert page["total"]==provenance["total"] and page["items"]==provenance["items"][4:7],page
                filtered=await add("maps",option="provenance",search="library",limit=5)
                assert filtered["items"]==[x for x in provenance["items"] if "library" in x["name"].lower()],filtered
                assert filtered["total"]==len(filtered["items"]) and await add("mapState")==map0
                passed("native_map_provenance_pagination")
                fixtures.update({
                    "park":({"Park"},"4E14E0DF4FCAD68330601B4A965EBD255235469052C5DF5C786BDE649D66B3E2"),
                    "karaoke":({"Karaoke","Karaoke Room"},"2197834521233CF2662A78B9A50734212AA1FF6A94CEDA865C05A454134810D8"),
                    "church":({"Church","Chapel"},"6EFCD7AFB13136F017A5C6309A89B7BC17B295314476C206EF40278660EA14B3"),
                    "japanesestyleroom":({"Japanese-style Room","Japanese Style Room","Japanese Room"},"6F896F4304FBEC2DFB32331552A084EFE4D61D0773E1AA883A144DCF028488EC"),
                })
                print(json.dumps(dict(test="native_map_complete_provenance",status="OBSERVED",items=provenance["items"])),flush=True)
                fixtures.update({
                    "backyard":({"Rear Garden"},"D798DB7688C6B992C95AD3445892D87EFE3A56B7E1DD0B9356F6A93D20A9F572"),
                    "1-1":({"Classroom 1-1"},"4CC1504A5A850EBAC35C74695100F6C2F96F665D92CDEFD171B93262F3C3FF8F"),
                    "2-1":({"Classroom 2-1"},"D27A6571A2EA8D72A9FDA91647E2C19E59F430DA7D21991A0D68134305F71D85"),
                    "2-2":({"Classroom 2-2"},"BE74EAC60FA0903A2A6681014EA13AB4F90BF38D06CA1A9479F69B89ED4DA3A4"),
                    "3-1":({"Classroom 3-1"},"28D0DC519CA35822DB77E803508148677D928C2D84C312F2A4E36B004A053938"),
                    "livestage_s":({"Live Concert Stage"},"5E6429D50045F97A10D54EEFC862964DDCD2BF51EA110A28DEAA483744F4807F"),
                    "diningroom":({"Dining Room","Cafeteria","Dining Hall"},"E7D20817E68000C9EBA9E395B46392144959BDBCEECDAC7C152B52BD444DCFA4"),
                    "gymnasiumwarehouse":({"Gym Storehouse"},"86B3073BFD79A85CDF0C2EBF2B591025DD100A2A56B3B88CC3C58456997A4CED"),
                    "gymnasiumlive":({"Live Gymnasium Concert"},"2C2F77314918A25AAFFE6E42588B203C716B02C6F57F1710DE8E1A120FF1559F"),
                    "staffcomicresearchroom":({"Manga Club","Manga Research Club","Comic Research Room","Manga Research Room"},"4D3023E3A2227965B8924A902817D098BC6B3B20D5E1A81884659F1E1785DE49"),
                })
                next_fixtures={
                    "1f":({"1st Floor"},"44F7AC1094E15612FF49E5E9B9F9E72E32C3324D31EAAB3E234604153A64E74B"),
                    "2f":({"2nd Floor"},"D7DCF53E05E08E5754B1796F3AB677A4395F621D179329B9B693BE2F437E62BB"),
                    "3f":({"3rd Floor"},"31B63B9D7745ED73E98D3CAB14A1D4F9698D3E977720C77B2BDC8433820DC15A"),
                    "staffadultroom":({"Staff Room"},"D4ECC2281B6CF3CA95353BC749B0332D99B81AD797E9EC5182AC2806CAE5C577"),
                    "staffroom":({"Club Room"},"6AB659FED7A8CFAFF052680945A73F0F60E592787BFB18DDF5C410D731D98F23"),
                    "ground":({"Sports Ground"},"F6B220563326187F53422A7B7ED72EB0C0ABCA12CAFFB0A03982C56EBF59B889"),
                    "rooftop":({"Rooftop"},"541860EDBA2DC12FFAA22919A2F176B4BE9E49D3DE142003BC6E24EE81364DE3"),
                    "studio/map/bushitu":({"Unused Clubroom"},"00F687A4C337113CF8FBB9486C3BD6F68E981BC56C5EE1AA82128CDD25566EB3"),
                    "studio/map/akikyoushitu":({"Unused Classroom"},"D180B03FE8C0A0F4400C197920B783485A36A9EEB1742E600A7FAB32506F831C"),
                }
                if os.environ.get("KKSTUDIOSOCKET_STOCK_MAP_SLICE")=="rev84":
                    fixtures=next_fixtures
                else:
                    fixtures.update(next_fixtures)
                additional_fixtures={
                    "myroom":({"Bedroom"},"31D53639C5BA2B94C5EDCB3CA4318ABB9431BC5F38743C8AC444EEC8656E3FD2"),
                    "healthroom":({"School Infirmary"},"6571EC838086AD1840E207E40F576E4DC30804AD4A11DF7B2C7746A0F715B83C"),
                }
                if os.environ.get("KKSTUDIOSOCKET_STOCK_MAP_SLICE")=="rev85":
                    fixtures=additional_fixtures
                elif os.environ.get("KKSTUDIOSOCKET_STOCK_MAP_SLICE")!="rev84":
                    fixtures.update(additional_fixtures)
                final_map_fixtures={
                    "1ftoilet":({"1st Floor Girls' Bathroom"},"C855ABDEA689852B333A4D94C6B4594C0F9BF164A5796DCA645E8184E1488508"),
                    "2ftoilet":({"2nd Floor Girls' Bathroom"},"266DA9206921447A2717FC3C8901AE16423E72BA8BA26B042738ADE5969ED760"),
                    "3ftoilet":({"3rd Floor Girls' Bathroom"},"48552F02C73D81D4036E4DB6D20946EBBE1318182276FBF943C93FB34913B11C"),
                    "toiletmale":({"Staff Bathroom (Males)"},"CAB61EC52A6E295BFA7E5E09AC413E30C4F36BF0B4627CDD6967A61DAB84026D"),
                    "shawerroom":({"Shower Room"},"724E4DEEAF0205864F525C496B3D7ACDF67AEED1267A55E6834E368901DF109B"),
                    "lockerroom":({"Locker Room"},"0736D037AC9D0918791BD0BDE95132DDFF9E385AA2F3A30599BD72825CCD541A"),
                    "toiletpeep":({"Single Girl's Toilet"},"822AC9240B48412EB36F8DDEB3D6F031D340259AE4A8437C5CDCB18257CC6D64"),
                    "shawerroompeep":({"Single Shower Stall"},"95163D741F777AAC7DADB94531F82BE31F5CBEA872FDC793187AE095587BD682"),
                    "lockerroompeep":({"Single Locker Area"},"A946C1646B5B9AC6D714D39151BE718C6EDA67C756BB97C9E7FD73920AFF0798"),
                    "lovehotel":({"Love Hotel"},"262DA2C84359F7C69AACE44EAF658FBCC4A2B9F2145DC069B17A2338D03C32AB"),
                }
                if os.environ.get("KKSTUDIOSOCKET_STOCK_MAP_SLICE")=="rev85-final":
                    fixtures=final_map_fixtures
                elif os.environ.get("KKSTUDIOSOCKET_STOCK_MAP_SLICE") not in ("rev84","rev85"):
                    fixtures.update(final_map_fixtures)
                reviewed=[]
                for stem,(labels,sha) in fixtures.items():
                    bundle=(stem if stem.startswith("studio/map/") else "map/scene/"+stem)+".unity3d"
                    candidates=[r for r in provenance["items"] if r.get("bundlePath")==bundle]
                    print(json.dumps(dict(test="native_stock_map_candidate",status="OBSERVED",bundle=bundle,candidates=candidates)),flush=True)
                    if len(candidates)!=1:continue
                    entry=candidates[0]
                    if entry["name"] not in labels or not entry["enabled"] or not entry.get("fileName") or entry["id"] in (-1,19,23,38,39):continue
                    path=game/"abdata"/bundle
                    assert path.is_file() and path.resolve(strict=True).is_relative_to(game) and all(not p.is_symlink() for p in (game/"abdata",path.parent.parent,path.parent,path)),path
                    with path.open("rb") as stream:
                        digest=hashlib.file_digest(stream,"sha256").hexdigest().upper()
                    assert digest==sha,(bundle,digest)
                    reviewed.append((entry,digest))
                assert len(reviewed)>=2,reviewed
                if os.environ.get("KKSTUDIOSOCKET_STOCK_MAP_SLICE")=="rev84":
                    assert {entry["id"] for entry,_ in reviewed}=={1,2,3,11,15,21,22,33,34},reviewed
                if os.environ.get("KKSTUDIOSOCKET_STOCK_MAP_SLICE")=="rev85":
                    assert {entry["id"] for entry,_ in reviewed}=={0,13},reviewed
                if os.environ.get("KKSTUDIOSOCKET_STOCK_MAP_SLICE")=="rev85-final":
                    assert {entry["id"] for entry,_ in reviewed}=={8,9,10,12,25,26,30,31,32,35},reviewed
                for entry,digest in reviewed:
                    assert await raw(type="tree")==[]
                    m=await set_map(entry["id"])
                    assert m["active"] and m["rendererCount"]>0,m
                    await panel("map")
                    assert (await add("maps",limit=200))["selected"]==entry["id"]
                    await set_map(-1)
                    assert await add("mapState")==map0 and await raw(type="tree")==[]
                    passed("native_add_stock_environment",row=entry["id"],name=entry["name"],asset=entry["fileName"],bundle=entry["bundlePath"],bundleSHA256=digest,renderers=m["rendererCount"])

            await workspace("setTab",option="add")
            rows=await add("directButtons")
            assert {r["method"] for r in rows}=={"AddFolder","AddCamera","AddRoute"} and all(r["enabled"] for r in rows),rows
            print(json.dumps(dict(test="native_add_direct_inventory",status="OBSERVED",items=rows)),flush=True)
            bindings=await add("directBindingInventory")
            assert bindings["buttonsScanned"]>0 and bindings["matches"],bindings
            for r in rows:
                assert any(x["row"]==r["row"] and x["method"]=="OnClick"+r["method"][3:] and x["kind"]=="runtime" for x in bindings["matches"]),bindings
            assert bindings["lightBindings"]==sum("light" in x["method"].lower() for x in bindings["matches"]),bindings
            print(json.dumps(dict(test="native_add_direct_binding_inventory",status="OBSERVED",state=bindings)),flush=True)
            passed("native_add_direct_binding_discovery",lightBindings=bindings["lightBindings"])
            for r in rows:
                if not r["enabled"]:continue
                await add("addDirect",row=r["row"],name=r["name"],option=r["method"],value=True,objectIds=[999],expect="selection_mismatch")
                await add("addDirect",row=r["row"],name=r["name"]+" stale",option=r["method"],value=True,objectIds=ids,expect="selection_mismatch")
                q=await add("addDirect",row=r["row"],name=r["name"],option=r["method"],value=True,objectIds=ids)
                ids.append(q["objectId"])
                passed("native_add_direct",method=r["method"],type=q["type"])
                await delete(ids[0])
        finally:
            for oid in list(reversed(ids)):await delete(oid)
            if map0 and (await add("mapState"))["map"]!=map0["map"]:
                await panel("map")
                await set_map(map0["map"])
            await workspace("setTab",option="add")
            p=await add("panels")
            if p["selected"]!=p0["selected"]:
                await add("setPanel",row=p["selected"],number=p0["selected"])
            await workspace("setTab",option=root["tab"])
            assert await raw(type="tree")==[]
        passed("native_add_cleanup")
if __name__=="__main__":asyncio.run(main())
