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
