"""Native scene serializer and native browser; only runner-owned stock cube files."""
import asyncio,hashlib,json,os,pathlib,re,stat,sys,time
import websockets

def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest().upper()
def ordinary(p):
    return p.is_dir() and not (p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)

async def main():
    folder=pathlib.Path(sys.argv[1])
    assert folder.is_absolute() and re.fullmatch(r"KKStudioSocket_Fixture_[0-9a-f]{32}",folder.name)
    assert folder.parent.name.lower()=="scene" and ordinary(folder) and ordinary(folder.parent) and not list(folder.iterdir())
    stage_baseline={p.name for p in folder.parent.parent.glob("KKStudioSocket_Stage_*")}
    owned={}
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),30))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(a,action,**p):return await raw(type="ui",adapter=a,action=action,**p)
        async def native(action,**p):return await ui("nativeScene",action,**p)
        async def nav(action,**p):return await ui("studioSceneNavigation",action,**p)
        async def menu(**p):return await ui("nativeWorkspace","setTab",**p)
        async def tree():return await raw(type="tree")
        async def until(fn,check,timeout=25):
            end=time.monotonic()+timeout
            while True:
                s=await fn()
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.15)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        map_cleanup=None
        original=await ui("nativeWorkspace","menu")
        assert await tree()==[]
        try:
            await menu(option="none")
            await native("openBrowser",expect="window_closed")
            folders=await native("folders",limit=200)
            target=next(x for x in folders["items"] if x["name"]==folder.name)
            await menu(option="system")
            await native("saveNew",itemKey=target["itemKey"],objectIds=[],expect="confirmation_required")
            await native("saveNew",itemKey="invalid",objectIds=[],value=True,expect="folder_not_found")
            furniture=os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_FURNITURE")=="1"
            base=os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_BASE")=="1"
            complex_shelf=os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_COMPLEX_SHELF")=="1"
            assert sum((furniture,base,complex_shelf))<=1, "Choose one exact stock fixture"
            stock_fixture=furniture or base or complex_shelf
            stock_kind="complex_shelf" if complex_shelf else "base" if base else "furniture"
            if complex_shelf:
                group_id,group_name,category_id,category_name,item_id,item_name,asset=2,"Furniture",15,"Shelves",117,"Bedroom Shelf 2","p_koi_stu_tana00a_00"
            elif base:
                group_id,group_name,category_id,category_name,item_id,item_name,asset=1,"Base",6,"Ground",656,"Stone Floor 1","o_koi_stu_yuka_00_01"
            elif furniture:
                group_id,group_name,category_id,category_name,item_id,item_name,asset=2,"Furniture",12,"Desk",58,"Rectangular Table","p_koi_stu_table00_00"
            if stock_fixture:
                # Exact stock fixture already qualified by the native Add regression.
                assert all(os.environ.get(k)!="1" for k in ("KKSTUDIOSOCKET_VERIFY_SCENE_MAP","KKSTUDIOSOCKET_VERIFY_SCENE_HIERARCHY","KKSTUDIOSOCKET_VERIFY_SCENE_CAMERA_LIGHT","KKSTUDIOSOCKET_VERIFY_SCENE_ROUTE"))
                game=pathlib.Path(os.environ["KKSTUDIOSOCKET_ORDINARY_ITEM_GAME_PATH"]).resolve(strict=True)
                bundle=game/"abdata"/"studio"/"00.unity3d"
                assert bundle.is_file() and bundle.resolve(strict=True).is_relative_to(game)
                assert all(not(p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT) for p in (game/"abdata",bundle.parent,bundle))
                with bundle.open("rb") as stream:
                    sha=hashlib.file_digest(stream,"sha256").hexdigest().upper()
                assert sha=="0CE72A22281A46ECCDD8D50BED248C830BFE8042CE7D4CE29A5FD736E8E9CCE0",sha
                await menu(option="add")
                add=lambda action,**p:ui("nativeAdd",action,**p)
                panels=await add("panels")
                row=next(x for x in panels["panels"] if x["id"]=="item")
                assert row["enabled"] and row["bindingVerified"],row
                await add("setPanel",row=panels["selected"],number=row["row"])
                groups=await add("groups",limit=200)
                g=next(x for x in groups["items"] if x["id"]==group_id and x["name"]==group_name and x["enabled"])
                await add("selectGroup",row=group_id,name=g["name"],number=groups["selected"],limit=200)
                categories=await add("categories",limit=200)
                c=next(x for x in categories["page"]["items"] if x["id"]==category_id and x["name"]==category_name and x["enabled"])
                await add("selectCategory",row=category_id,name=c["name"],number=categories["page"]["selected"],parentId=group_id,limit=200)
                page=await add("items",option="provenance",search=item_name,limit=30)
                assert [x for x in page["items"] if x["id"]==item_id]==[dict(id=item_id,name=item_name,enabled=True,manifest="studio00",bundlePath="studio/00.unity3d",fileName=asset)],page
                r=await add("addItem",row=item_id,name=item_name,parentId=group_id,number=category_id,value=True,objectIds=[])
            else:
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
            oid=r["objectId"]
            async def identity(node_id):
                a=await ui("nativeWorkspace","readStockIdentity",objectId=node_id)
                assert a==dict(objectId=node_id,group=group_id,category=category_id,catalogId=item_id,manifest="studio00",bundlePath="studio/00.unity3d",fileName=asset),a
                return a
            if stock_fixture:
                await identity(oid)
                passed("native_scene_"+stock_kind+"_identity",bundleSHA256=sha)
            await menu(option="system")
            await native("saveNew",itemKey=target["itemKey"],objectIds=[],value=True,expect="selection_mismatch")
            await native("saveNew",itemKey=target["itemKey"],objectIds=[oid,oid],value=True,expect="selection_mismatch")
            assert not list(folder.iterdir())
            passed("native_scene_save_guards")
            verify_visibility=stock_fixture or os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_VISIBILITY")=="1"
            async def verify_visibility_node(node_id,visible):
                state=await ui("nativeWorkspace","readNode",objectId=node_id)
                assert state.get("parentId") is None and state["itemActive"] and state["rendererCount"]>0,state
                assert state["visible"]==state["itemVisible"]==visible,state
                assert state["enabledRenderers"]==(state["rendererCount"] if visible else 0),state
                if complex_shelf: assert state["rendererCount"]==30,state
                return state
            verify_transform=stock_fixture or os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_TRANSFORM")=="1"
            transform_cases={ (1,2,3):([15,25,35],[.75,1.25,1.5]), (4,5,6):([45,10,20],[1.5,.5,2]) }
            def near(a,b):return len(a)==len(b) and all(abs(x-y)<.03 for x,y in zip(a,b))
            def near_angle(a,b):return len(a)==len(b) and all(abs((x-y+180)%360-180)<.1 for x,y in zip(a,b))
            async def verify_transform_node(node_id,pos):
                rot,scale=transform_cases[tuple(pos)]
                state=await ui("nativeWorkspace","readTransform",objectId=node_id)
                assert state["objectId"]==node_id and state["root"],state
                assert near(state["modelPosition"],pos) and near(state["localPosition"],pos),state
                assert near_angle(state["modelRotation"],rot) and near_angle(state["localEulerAngles"],rot),state
                assert near(state["modelScale"],scale) and near(state["localScale"],scale),state
                actual=await ui("nativeWorkspace","readNode",objectId=node_id)
                assert actual["itemActive"] and actual["rendererCount"]>0,actual
                return state
            async def save(pos):
                transform_args=dict(pos=pos)
                if verify_transform:
                    rot,scale=transform_cases[tuple(pos)]
                    transform_args.update(rot=rot,scale=scale)
                await raw(type="update",command="transform",id=oid,**transform_args)
                await asyncio.sleep(.2)
                if verify_transform:await verify_transform_node(oid,pos)
                if verify_visibility:
                    visible=pos==[4,5,6]
                    await ui("nativeWorkspace","setVisible",objectId=oid,value=visible)
                    await verify_visibility_node(oid,visible)
                s=await native("saveNew",itemKey=target["itemKey"],objectIds=[oid],value=True)
                assert s["objectCount"]==1 and s["folderKey"]==target["itemKey"]
                assert re.fullmatch(r"KKStudioSocket_[0-9a-f]{32}\.png",s["name"]),s
                p=folder/s["name"]
                assert p.is_file() and not(p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)
                assert p.stat().st_size==s["bytes"] and digest(p)==s["sha256"] and p.read_bytes()[:8]==b"\x89PNG\r\n\x1a\n",s
                owned[p]=s["sha256"]
                return s,p
            first,p1=await save([1,2,3])
            second,p2=await save([4,5,6])
            assert p1!=p2 and digest(p1)==first["sha256"] and digest(p2)==second["sha256"] and first["sha256"]!=second["sha256"]
            assert len(list(folder.iterdir()))==2
            passed("native_scene_save_new_roundtrip_files",sizes=[first["bytes"],second["bytes"]])
            # Duplicate only the verified fixture bytes to exercise native page boundary.
            for i in range(11):
                p=folder/("native-page-%02d.png"%i)
                with p.open("xb") as f:f.write(p1.read_bytes())
                owned[p]=first["sha256"]
                assert digest(p)==owned[p]
            await native("openBrowser")
            await until(lambda:native("state"),lambda s:s["browserVisible"])
            # BrowserFolders only sets up the disposable directory. The native adapter
            # itself has no dependency on its API or GeBo.
            f=await nav("folders",limit=200)
            if not f["atRoot"]:
                await nav("setFolder",name=f["currentKey"],itemKey="root")
                f=await nav("folders",limit=200)
            dest=next(x for x in f["items"] if x["name"]==folder.name)
            await nav("setFolder",name=f["currentKey"],itemKey=dest["itemKey"])
            s=await until(lambda:native("state"),lambda s:s["total"]==13 and s["pages"]==2)
            passed("native_scene_browser_open",total=s["total"],pages=s["pages"])
            await native("saveNew",itemKey=target["itemKey"],objectIds=[oid],value=True,expect="control_disabled")
            await native("setPage",row=s["page"],destination=12,number=0,expect="selection_mismatch")
            await native("setPage",row=s["page"],destination=13,number=2,expect="invalid_value")
            seen={}
            for page in (0,1):
                s=await native("state")
                await native("setPage",row=s["page"],destination=13,number=page)
                items=(await native("pageItems"))["items"]
                actual=[x for x in items if x.get("itemKey")]
                assert len(actual)==(12 if page==0 else 1),actual
                assert all(x["available"] and x["width"]>0 and x["height"]>0 for x in actual),actual
                assert all(x["row"]//12==page for x in actual)
                seen.update({x["name"]:x for x in actual})
                x=actual[0]
                await native("selectThumbnail",row=x["row"],itemKey="stale",expect="selection_mismatch")
                await native("selectThumbnail",row=(12 if page==0 else 0),itemKey=x["itemKey"],expect="target_not_found")
                p=await native("selectThumbnail",row=x["row"],itemKey=x["itemKey"])
                assert p["visible"] and p["exact"] and p["itemKey"]==x["itemKey"] and p["width"]==x["width"] and p["height"]==x["height"]
                assert p["loadEnabled"] and p["importEnabled"] and p["deleteEnabled"] and p["cancelEnabled"],p
                await native("closeBrowser",expect="preview_open")
                await native("cancelThumbnail",row=x["row"],itemKey="stale",expect="selection_mismatch")
                assert not(await native("cancelThumbnail",row=x["row"],itemKey=x["itemKey"]))["visible"]
            assert len(seen)==13 and seen[first["name"]]["itemKey"]==first["itemKey"] and seen[second["name"]]["itemKey"]==second["itemKey"]
            passed("native_scene_page_boundary",pages=2,files=13)
            passed("native_scene_preview_and_cancel",pages=2)
            # Use native adapter load/import, without GeBo execution.
            async def select_file(saved):
                s=await native("state")
                if not s["browserVisible"]:
                    await menu(option="system")
                    await native("openBrowser")
                    s=await until(lambda:native("state"),lambda s:s["browserVisible"])
                assert s["total"]==13,s
                row=seen[saved["name"]]
                await native("setPage",row=s["page"],destination=13,number=row["row"]//12)
                await native("selectThumbnail",row=row["row"],itemKey=row["itemKey"])
                return dict(row=row["row"],itemKey=row["itemKey"])
            args=await select_file(first)
            await native("executePreview",**args,option="load",objectIds=[oid],expect="confirmation_required")
            await native("executePreview",**args,option="load",objectIds=[],value=True,expect="selection_mismatch")
            await native("executePreview",row=args["row"],itemKey="stale",option="load",objectIds=[oid],value=True,expect="selection_mismatch")
            # Same length and timestamp but different bytes must not pass the content guard.
            stat0=p1.stat();original_bytes=p1.read_bytes()
            try:
                p1.write_bytes(original_bytes[:-1]+bytes([original_bytes[-1]^1]))
                os.utime(p1,ns=(stat0.st_atime_ns,stat0.st_mtime_ns))
                assert p1.stat().st_mtime_ns==stat0.st_mtime_ns and p1.stat().st_size==stat0.st_size
                await native("executePreview",**args,option="load",objectIds=[oid],value=True,expect="target_changed")
            finally:
                p1.write_bytes(original_bytes)
                os.utime(p1,ns=(stat0.st_atime_ns,stat0.st_mtime_ns))
            assert digest(p1)==first["sha256"]
            passed("native_scene_load_identity_guards")
            r=await native("executePreview",**args,option="load",objectIds=[oid],value=True)
            assert r["pending"] and r["operation"]=="load",r
            result=await until(lambda:native("operation"),lambda s:not s["pending"])
            assert result["result"]=="completed" and result["loadedObjects"]==1,result
            nodes=await until(tree,lambda n:len(n)==1 and all(abs(a-b)<.01 for a,b in zip(n[0]["objectInfo"]["transform"]["pos"],[1,2,3])))
            loaded_id=nodes[0]["objectInfo"]["id"]
            passed("native_scene_saved_file_reload",objectCount=len(nodes))
            if stock_fixture:
                await identity(loaded_id)
                passed("native_scene_"+stock_kind+"_loaded_identity",objectId=loaded_id)
            if verify_visibility:
                state=await verify_visibility_node(loaded_id,False)
                passed("native_scene_visibility_load",visible=state["visible"],enabledRenderers=state["enabledRenderers"])
            if verify_transform:
                state=await verify_transform_node(loaded_id,[1,2,3])
                passed("native_scene_transform_load",rotation=state["localEulerAngles"],scale=state["localScale"])
            args=await select_file(second)
            r=await native("executePreview",**args,option="import",objectIds=[loaded_id],value=True)
            assert r["pending"] and r["operation"]=="import",r
            result=await until(lambda:native("operation"),lambda s:not s["pending"])
            assert result["result"]=="completed" and result["loadedObjects"]==1,result
            nodes=await until(tree,lambda n:len(n)==2)
            def position(n):return n["objectInfo"]["transform"]["pos"]
            assert any(n["objectInfo"]["id"]==loaded_id and all(abs(a-b)<.01 for a,b in zip(position(n),[1,2,3])) for n in nodes),nodes
            imported=next(n for n in nodes if n["objectInfo"]["id"]!=loaded_id)
            assert all(abs(a-b)<.01 for a,b in zip(position(imported),[4,5,6])),imported
            passed("native_scene_preview_import",objectCount=2)
            if stock_fixture:
                await identity(loaded_id)
                await identity(imported["objectInfo"]["id"])
                passed("native_scene_"+stock_kind+"_import_identity",preservedId=loaded_id,importedId=imported["objectInfo"]["id"])
            if verify_visibility:
                old=await verify_visibility_node(loaded_id,False)
                new=await verify_visibility_node(imported["objectInfo"]["id"],True)
                passed("native_scene_visibility_import",originalId=loaded_id,originalEnabledRenderers=old["enabledRenderers"],importedEnabledRenderers=new["enabledRenderers"])
            if verify_transform:
                await verify_transform_node(loaded_id,[1,2,3])
                state=await verify_transform_node(imported["objectInfo"]["id"],[4,5,6])
                passed("native_scene_transform_import",rotation=state["localEulerAngles"],scale=state["localScale"],preservedId=loaded_id)
            await menu(option="system")
            await native("openBrowser")
            await until(lambda:native("state"),lambda s:s["browserVisible"])
            f=await nav("folders")
            if not f["atRoot"]:await nav("setFolder",name=f["currentKey"],itemKey="root")
            await native("closeBrowser")
            await until(lambda:native("state"),lambda s:not s["browserVisible"] and not s["loaderSceneLoaded"])
            passed("native_scene_browser_close")
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_CAMERA_LIGHT")=="1":
                assert all(os.environ.get(k)!="1" for k in ("KKSTUDIOSOCKET_VERIFY_SCENE_MAP","KKSTUDIOSOCKET_VERIFY_SCENE_HIERARCHY")),"Run mixed scene fixture independently"
                await menu(option="add")
                rows=await ui("nativeAdd","directButtons")
                cam=next(r for r in rows if r["method"]=="AddCamera" and r["enabled"])
                existing=[n["objectInfo"]["id"] for n in await tree()]
                c=await ui("nativeAdd","addDirect",row=cam["row"],name=cam["name"],option=cam["method"],value=True,objectIds=existing)
                assert c["type"]=="OCICamera",c
                camera_id=c["objectId"]
                await raw(type="update",command="transform",id=camera_id,pos=[2,3,4],rot=[12,24,36])
                l=await ui("nativeLighting","create",number=1)
                assert l["kind"]=="Point" and l["assetId"]==1,l
                light_id=l["objectId"]
                await ui("nativeLighting","select",objectId=light_id)
                for opt,payload in (("intensity",dict(number=1.21)),("range",dict(number=12.5)),("color",dict(vector=[.25,.5,.75,1])),("enabled",dict(value=False))):
                    await ui("nativeLighting","set",objectId=light_id,option=opt,**payload)
                await asyncio.sleep(.4)
                def ids_of(nodes):return {n["objectInfo"]["id"] for n in nodes}
                async def verify_mixed(copies):
                    nodes=await tree()
                    assert len(nodes)==4*copies and all(not n.get("children") for n in nodes),nodes
                    cameras=[n for n in nodes if n["objectInfo"]["type"]=="OCICamera"]
                    lights=[n for n in nodes if n["objectInfo"]["type"]=="OCILight"]
                    items=[n for n in nodes if n["objectInfo"]["type"]=="OCIItem"]
                    assert len(cameras)==len(lights)==copies and len(items)==2*copies,nodes
                    for n in cameras:
                        st=await ui("nativeWorkspace","readTransform",objectId=n["objectInfo"]["id"])
                        assert st["root"] and near(st["modelPosition"],[2,3,4]) and near(st["localPosition"],[2,3,4]),st
                        assert near_angle(st["modelRotation"],[12,24,36]) and near_angle(st["localEulerAngles"],[12,24,36]),st
                    for n in lights:
                        st=await ui("nativeLighting","read",objectId=n["objectInfo"]["id"])
                        assert st["kind"]=="Point" and st["assetId"]==1 and not st["enabled"] and not st["saved"]["enabled"],st
                        for v,x in (("intensity",1.21),("range",12.5)):
                            assert abs(st[v]-x)<.01 and abs(st["saved"][v]-x)<.01,st
                        assert near(st["color"],[.25,.5,.75,1]) and near(st["saved"]["color"],[.25,.5,.75,1]),st
                    for n in items:
                        st=await ui("nativeWorkspace","readNode",objectId=n["objectInfo"]["id"])
                        assert st["itemActive"] and st["rendererCount"]>0,st
                    assert sorted(tuple(round(x,2) for x in position(n)) for n in items)==sorted([(1,2,3),(4,5,6)]*copies),items
                    return ids_of(nodes)
                before_ids=await verify_mixed(1)
                await menu(option="system")
                saved=await native("saveNew",itemKey=target["itemKey"],objectIds=sorted(before_ids),value=True)
                fp=folder/saved["name"]
                assert saved["objectCount"]==4 and fp.is_file() and digest(fp)==saved["sha256"],saved
                owned[fp]=saved["sha256"]
                async def select_mixed():
                    await menu(option="system")
                    await native("openBrowser")
                    await until(lambda:native("state"),lambda s:s["browserVisible"])
                    f=await nav("folders",limit=200)
                    if f["atRoot"]:
                        dst=next(x for x in f["items"] if x["name"]==folder.name)
                        await nav("setFolder",name=f["currentKey"],itemKey=dst["itemKey"])
                    state=await until(lambda:native("state"),lambda s:s["total"]==14)
                    for page in range(state["pages"]):
                        state=await native("state")
                        await native("setPage",row=state["page"],destination=14,number=page)
                        entries=(await native("pageItems"))["items"]
                        hit=next((x for x in entries if x.get("itemKey")==saved["itemKey"] and x.get("name")==saved["name"]),None)
                        if hit:
                            await native("selectThumbnail",row=hit["row"],itemKey=hit["itemKey"])
                            return dict(row=hit["row"],itemKey=hit["itemKey"])
                    raise AssertionError("Owned mixed scene missing")
                args=await select_mixed()
                await native("executePreview",**args,option="load",objectIds=sorted(before_ids),value=True)
                result=await until(lambda:native("operation"),lambda s:not s["pending"])
                assert result["result"]=="completed" and result["loadedObjects"]==4,result
                await asyncio.sleep(.4)
                loaded_ids=await verify_mixed(1)
                passed("native_scene_camera_light_load",objects=4,cameras=1,lights=1)
                args=await select_mixed()
                await native("executePreview",**args,option="import",objectIds=sorted(loaded_ids),value=True)
                result=await until(lambda:native("operation"),lambda s:not s["pending"])
                assert result["result"]=="completed" and result["loadedObjects"]==4,result
                await asyncio.sleep(.4)
                all_ids=await verify_mixed(2)
                assert loaded_ids<all_ids and digest(fp)==saved["sha256"]
                passed("native_scene_camera_light_import",objects=8,cameras=2,lights=2,preservedIds=sorted(loaded_ids))

            if os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_ROUTE")=="1":
                assert all(os.environ.get(k)!="1" for k in ("KKSTUDIOSOCKET_VERIFY_SCENE_MAP","KKSTUDIOSOCKET_VERIFY_SCENE_HIERARCHY","KKSTUDIOSOCKET_VERIFY_SCENE_CAMERA_LIGHT")),"Run route scene fixture independently"
                async def route(action,**p):return await ui("nativeRoute",action,**p)
                async def workspace(action,**p):return await ui("nativeWorkspace",action,**p)
                async def select_route(oid):
                    await workspace("select",objectIds=[oid])
                    await menu(option="manipulate")
                async def root_ids():
                    return sorted(n["objectInfo"]["id"] for n in await tree())
                await menu(option="add")
                initial=await route("create",value=True,objectIds=await root_ids())
                rid=initial["objectId"]
                for _ in range(2):
                    await select_route(rid)
                    initial=await route("state",objectId=rid)
                    initial=await route("addPoint",objectId=rid,row=initial["points"],value=True)
                assert initial["points"]==3 and initial["modelPoints"]==3,initial
                positions=[[0,0,0],[10,1,3],[18,2,5]]
                for p,pos in zip(initial["items"][1:],positions[1:]):
                    await raw(type="update",command="transform",id=p["objectId"],pos=pos)
                await asyncio.sleep(.25)
                await select_route(rid)
                await route("setName",objectId=rid,name="KKSS Route Persistence")
                await route("setLoop",objectId=rid,value=True)
                await route("setVisibleLine",objectId=rid,value=True)
                initial=await route("state",objectId=rid)
                pid=initial["items"][0]["objectId"]
                await route("selectPoint",objectId=pid,parentId=rid)
                p0=await route("pointState",objectId=pid,parentId=rid)
                speed=round(p0["min"]+(p0["max"]-p0["min"])*.31,3)
                if p0["wholeNumbers"]:speed=round(speed)
                assert p0["sliderEnabled"],p0
                point=await route("setPointSpeedSlider",objectId=pid,parentId=rid,number=speed)
                assert abs(point["speed"]-speed)<.01,point
                async def verify_routes(copies):
                    roots=await tree()
                    routes=[n for n in roots if n["objectInfo"]["type"]=="OCIRoute"]
                    items=[n for n in roots if n["objectInfo"]["type"]=="OCIItem"]
                    assert len(roots)==3*copies and len(routes)==copies and len(items)==2*copies,roots
                    assert sorted(tuple(round(x,2) for x in position(n)) for n in items)==sorted([(1,2,3),(4,5,6)]*copies),items
                    points_seen=set()
                    for n in routes:
                        oid=n["objectInfo"]["id"]
                        s=await route("state",objectId=oid)
                        assert s["name"]=="KKSS Route Persistence" and s["loop"] and s["visibleLine"] and s["points"]==s["modelPoints"]==3,s
                        assert all(near(p["position"],pos) for p,pos in zip(s["items"],positions)),s
                        pids={p["objectId"] for p in s["items"]}
                        assert len(pids)==3 and not pids&points_seen,s
                        points_seen|=pids
                        first=s["items"][0]["objectId"]
                        await select_route(oid)
                        await route("selectPoint",objectId=first,parentId=oid)
                        ps=await route("pointState",objectId=first,parentId=oid)
                        assert abs(ps["speed"]-speed)<.01 and abs(ps["speedSlider"]-speed)<.01,ps
                    playback=await route("playbackList")
                    assert playback["total"]==copies and {p["objectId"] for p in playback["items"]}=={n["objectInfo"]["id"] for n in routes},playback
                    assert all(not p["playing"] for p in playback["items"]),playback
                    return set(n["objectInfo"]["id"] for n in roots),points_seen
                before_ids,before_points=await verify_routes(1)
                await menu(option="system")
                saved=await native("saveNew",itemKey=target["itemKey"],objectIds=sorted(before_ids),value=True)
                fp=folder/saved["name"]
                assert fp.is_file() and digest(fp)==saved["sha256"] and saved["objectCount"]==3,saved
                owned[fp]=saved["sha256"]
                async def select_route_file():
                    await menu(option="system")
                    await native("openBrowser")
                    await until(lambda:native("state"),lambda s:s["browserVisible"])
                    f=await nav("folders",limit=200)
                    if f["atRoot"]:
                        dst=next(x for x in f["items"] if x["name"]==folder.name)
                        await nav("setFolder",name=f["currentKey"],itemKey=dst["itemKey"])
                    state=await until(lambda:native("state"),lambda s:s["total"]==14)
                    for page in range(state["pages"]):
                        state=await native("state")
                        await native("setPage",row=state["page"],destination=14,number=page)
                        entries=(await native("pageItems"))["items"]
                        hit=next((x for x in entries if x.get("itemKey")==saved["itemKey"] and x.get("name")==saved["name"]),None)
                        if hit:
                            await native("selectThumbnail",row=hit["row"],itemKey=hit["itemKey"])
                            return dict(row=hit["row"],itemKey=hit["itemKey"])
                    raise AssertionError("Owned route scene missing")
                args=await select_route_file()
                await native("executePreview",**args,option="load",objectIds=sorted(before_ids),value=True)
                result=await until(lambda:native("operation"),lambda s:not s["pending"])
                assert result["result"]=="completed" and result["loadedObjects"]==3,result
                await asyncio.sleep(.3)
                loaded_ids,loaded_points=await verify_routes(1)
                passed("native_scene_route_load",objects=3,points=3,speed=speed)
                args=await select_route_file()
                await native("executePreview",**args,option="import",objectIds=sorted(loaded_ids),value=True)
                result=await until(lambda:native("operation"),lambda s:not s["pending"])
                assert result["result"]=="completed" and result["loadedObjects"]==3,result
                await asyncio.sleep(.3)
                imported_ids,imported_points=await verify_routes(2)
                assert loaded_ids<imported_ids and loaded_points<imported_points and digest(fp)==saved["sha256"]
                passed("native_scene_route_import",objects=6,points=6,speed=speed,preservedIds=sorted(loaded_ids),preservedPoints=sorted(loaded_points))

            if os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_HIERARCHY")=="1":
                async def workspace(action,**p):return await ui("nativeWorkspace",action,**p)
                def near(a,b):return len(a)==len(b) and all(abs(x-y)<.02 for x,y in zip(a,b))
                def node_id(n):return n["objectInfo"]["id"]
                def flatten(nodes):return [x for n in nodes for x in [n]+flatten(n.get("children",[]))]
                async def verify_hierarchy(copies):
                    roots=await tree();all_nodes=flatten(roots)
                    assert len(roots)==2*copies and len(all_nodes)==3*copies,roots
                    parents=[n for n in roots if n["name"]=="KKSS Hierarchy Fixture"]
                    assert len(parents)==copies,roots
                    groups=[]
                    for parent in parents:
                        children=parent.get("children",[])
                        assert len(children)==1,parent
                        fid,cid=node_id(parent),node_id(children[0])
                        fs=await workspace("readNode",objectId=fid);cs=await workspace("readNode",objectId=cid)
                        assert fs["folderName"]=="KKSS Hierarchy Fixture" and fs["children"]==1 and near(fs["worldPosition"],[3,4,5]),fs
                        assert cs["parentId"]==fid and cs["rendererCount"]>0 and near(cs["worldPosition"],[1,2,3]),cs
                        groups.append((fid,cid))
                    others=[n for n in roots if n not in parents]
                    for n in others:
                        st=await workspace("readNode",objectId=node_id(n))
                        assert st.get("parentId") is None and st["rendererCount"]>0 and near(st["worldPosition"],[4,5,6]),st
                    return set(node_id(n) for n in all_nodes),set(groups)
                folder_result=await raw(type="add",command="folder",name="KKSS Hierarchy Fixture")
                folder_id=folder_result["objectId"]
                await raw(type="update",command="transform",id=folder_id,pos=[3,4,5])
                await asyncio.sleep(.3)
                await workspace("setParent",objectId=loaded_id,parentId=folder_id,itemKey="root")
                await asyncio.sleep(.3)
                initial_ids,_=await verify_hierarchy(1)
                await menu(option="system")
                saved=await native("saveNew",itemKey=target["itemKey"],objectIds=sorted(initial_ids),value=True)
                fp=folder/saved["name"]
                assert fp.is_file() and fp.stat().st_size==saved["bytes"] and digest(fp)==saved["sha256"],saved
                owned[fp]=saved["sha256"]
                assert saved["objectCount"]==3 and saved["folderKey"]==target["itemKey"],saved
                async def select_hierarchy():
                    await menu(option="system")
                    await native("openBrowser")
                    await until(lambda:native("state"),lambda s:s["browserVisible"])
                    f=await nav("folders",limit=200)
                    if f["atRoot"]:
                        dst=next(x for x in f["items"] if x["name"]==folder.name)
                        await nav("setFolder",name=f["currentKey"],itemKey=dst["itemKey"])
                    state=await until(lambda:native("state"),lambda s:s["total"]==14)
                    for page in range(state["pages"]):
                        state=await native("state")
                        await native("setPage",row=state["page"],destination=14,number=page)
                        entries=(await native("pageItems"))["items"]
                        hit=next((x for x in entries if x.get("itemKey")==saved["itemKey"] and x.get("name")==saved["name"]),None)
                        if hit:
                            await native("selectThumbnail",row=hit["row"],itemKey=hit["itemKey"])
                            return dict(row=hit["row"],itemKey=hit["itemKey"])
                    raise AssertionError("Owned hierarchy file not found")
                args=await select_hierarchy()
                await native("executePreview",**args,option="load",objectIds=sorted(initial_ids),value=True)
                result=await until(lambda:native("operation"),lambda s:not s["pending"])
                assert result["result"]=="completed" and result["loadedObjects"]==3,result
                await asyncio.sleep(.3)
                loaded_ids,loaded_groups=await verify_hierarchy(1)
                passed("native_scene_hierarchy_load",objects=len(loaded_ids),groups=len(loaded_groups))
                args=await select_hierarchy()
                await native("executePreview",**args,option="import",objectIds=sorted(loaded_ids),value=True)
                result=await until(lambda:native("operation"),lambda s:not s["pending"])
                assert result["result"]=="completed" and result["loadedObjects"]==3,result
                await asyncio.sleep(.3)
                imported_ids,imported_groups=await verify_hierarchy(2)
                assert loaded_ids<imported_ids and loaded_groups<imported_groups,(loaded_ids,imported_ids,loaded_groups,imported_groups)
                assert digest(fp)==saved["sha256"]
                passed("native_scene_hierarchy_import",objects=len(imported_ids),groups=len(imported_groups))

            if os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_MAP")=="1":
                assert os.environ.get("KKSTUDIOSOCKET_VERIFY_SCENE_HIERARCHY")!="1", "Run this fixture separately"
                game=folder.parents[3].resolve(strict=True)
                bundle=game/"abdata"/"map"/"scene"/"warehouse.unity3d"
                assert bundle.is_file() and bundle.resolve(strict=True).is_relative_to(game)
                assert all(not(p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT) for p in (game/"abdata",bundle.parent.parent,bundle.parent,bundle))
                with bundle.open("rb") as stream:
                    sha=hashlib.file_digest(stream,"sha256").hexdigest().upper()
                assert sha=="47B35684B7668E5A07EE342C9DB7CB291DE60CC8A68F70F73C725428556B66A9",sha
                async def add(action,**p):return await ui("nativeAdd",action,**p)
                async def ids():return sorted(n["objectInfo"]["id"] for n in await tree())
                async def wait_map(target):
                    return await until(lambda:add("mapState"),lambda m:not m["loading"] and m["map"]==m["loadedId"]==target and m["root"]==(target!=-1))
                map0=await wait_map(-1)
                async def set_map(target):
                    await menu(option="add")
                    panel=await add("panels")
                    row=next(x for x in panel["panels"] if x["id"]=="map")
                    assert row["enabled"] and row["bindingVerified"],row
                    await add("setPanel",row=panel["selected"],number=row["row"])
                    rows=await add("maps",option="provenance",limit=200)
                    entry=next(x for x in rows["items"] if x["id"]==target)
                    assert entry["enabled"] and (target==-1 or (entry["name"],entry["fileName"],entry["bundlePath"])==("Equipment Storehouse","Warehouse","map/scene/warehouse.unity3d")),entry
                    current=await add("mapState")
                    assert not current["loading"] and current["map"]==current["loadedId"],current
                    await add("setMap",row=target,name=entry["name"],number=current["map"],value=True,objectIds=await ids())
                    return await wait_map(target)
                map_cleanup=set_map
                before_ids=await ids()
                assert len(before_ids)==2
                before_map=await set_map(41)
                assert before_map["active"] and before_map["rendererCount"]==24,before_map
                await menu(option="system")
                saved=await native("saveNew",itemKey=target["itemKey"],objectIds=before_ids,value=True)
                fp=folder/saved["name"]
                assert fp.is_file() and digest(fp)==saved["sha256"] and saved["objectCount"]==2,saved
                owned[fp]=saved["sha256"]
                assert await set_map(-1)==map0
                async def select_map_file():
                    await menu(option="system")
                    await native("openBrowser")
                    await until(lambda:native("state"),lambda s:s["browserVisible"])
                    f=await nav("folders",limit=200)
                    if f["atRoot"]:
                        dst=next(x for x in f["items"] if x["name"]==folder.name)
                        await nav("setFolder",name=f["currentKey"],itemKey=dst["itemKey"])
                    s=await until(lambda:native("state"),lambda s:s["total"]==14)
                    for page in range(s["pages"]):
                        s=await native("state")
                        await native("setPage",row=s["page"],destination=14,number=page)
                        entries=(await native("pageItems"))["items"]
                        hit=next((x for x in entries if x.get("itemKey")==saved["itemKey"]),None)
                        if hit:
                            assert hit["name"]==saved["name"]
                            await native("selectThumbnail",row=hit["row"],itemKey=hit["itemKey"])
                            return dict(row=hit["row"],itemKey=hit["itemKey"])
                    raise AssertionError("Owned map fixture not found")
                args=await select_map_file()
                await native("executePreview",**args,option="load",objectIds=before_ids,value=True)
                result=await until(lambda:native("operation"),lambda s:not s["pending"])
                assert result["result"]=="completed" and result["loadedObjects"]==2,result
                assert await wait_map(41)==before_map
                def positions(nodes):return sorted(tuple(round(x,2) for x in position(n)) for n in nodes)
                expected=[(1,2,3),(4,5,6)]
                assert positions(await tree())==expected
                passed("native_scene_map_load",mapId=41,renderers=24,objects=2,bundleSHA256=sha)
                assert await set_map(-1)==map0
                old_ids=set(await ids())
                args=await select_map_file()
                await native("executePreview",**args,option="import",objectIds=sorted(old_ids),value=True)
                result=await until(lambda:native("operation"),lambda s:not s["pending"])
                assert result["result"]=="completed" and result["loadedObjects"]==2,result
                assert await wait_map(-1)==map0 and old_ids<set(await ids())
                assert positions(await tree())==sorted(expected*2) and digest(fp)==saved["sha256"]
                passed("native_scene_map_import_preserves_environment",mapId=-1,objects=4)

        finally:
            s=await native("state")
            if s["browserVisible"]:
                if s["previewVisible"]:
                    p=await native("preview")
                    if p["exact"]:await native("cancelThumbnail",row=p["row"],itemKey=p["itemKey"])
                f=await nav("folders")
                if not f["atRoot"]:await nav("setFolder",name=f["currentKey"],itemKey="root")
                await native("closeBrowser")
                await until(lambda:native("state"),lambda s:not s["browserVisible"] and not s["loaderSceneLoaded"])
            if map_cleanup is not None and (await ui("nativeAdd","mapState"))["map"]!=-1:
                assert await map_cleanup(-1)==map0
            for n in await tree():await raw(type="delete",id=n["objectInfo"]["id"])
            await menu(option=original["tab"])
            assert await tree()==[]
            for p,sha in owned.items():
                assert p.parent==folder and p.is_file() and digest(p)==sha,p
                assert not(p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)
                p.unlink()
            assert not list(folder.iterdir()),"Preserve unexpected fixture entries"
            assert {p.name for p in folder.parent.parent.glob("KKStudioSocket_Stage_*")}==stage_baseline,"Unexpected staging artifact; preserve for inspection"
if __name__=="__main__":asyncio.run(main())
