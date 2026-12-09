"""Real initial-camera history and native scene navigation using generated stock cube fixtures only."""
import asyncio,json,math,time,sys,pathlib
import websockets

def near(a,b,tol=.005):
    if isinstance(b,list):return len(a)==len(b) and all(near(x,y,tol) for x,y in zip(a,b))
    return math.isclose(a,b,abs_tol=tol,rel_tol=1e-5)
def view_matches(a,b):return all(near(a[k],b[k]) for k in ("pos","rot","fov"))

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),25))
        async def req(adapter,action,expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        async def cam(action,**p):return await req("studioInitialCamera",action,**p)
        async def nav(action,**p):return await req("studioSceneNavigation",action,**p)
        async def fixture(action,**p):return await req("sceneFixture",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def until(fn,check,timeout=15):
            end=time.monotonic()+timeout
            while True:
                x=await fn()
                if check(x):return x
                assert time.monotonic()<end,x
                await asyncio.sleep(.15)
        async def camera_view():
            r=await raw(type="camera",command="getview");assert r["type"]=="success",r;return r
        async def set_view(view):
            r=await raw(type="camera",command="setview",**{k:view[k] for k in ("pos","rot","fov")});assert r["type"]=="success",r
            await until(camera_view,lambda v:view_matches(v,view))
        async def tree():
            r=await raw(type="tree");assert r["type"]=="success",r;return r["data"]
        async def wait_browser(visible):
            return await until(lambda:nav("state"),lambda s:s["browserVisible"]==visible and (visible or not s["loaderSceneLoaded"]))
        original=await camera_view()
        menu=await req("nativeWorkspace","menu")
        initial_cam={x["name"]:x for x in await cam("config")}
        initial_nav={x["name"]:x for x in await nav("config")}
        assert await tree()==[]
        # Two distinct stock cube snapshots also seed real private browser fixtures.
        views=[dict(pos=[1,2,3],rot=[10,20,0],fov=38),dict(pos=[4,5,6],rot=[15,35,0],fov=52)]
        positions=[[1,2,3],[7,8,9]]
        initial_folder=None
        try:
            for n,v in [("Enabled",True),("SaveInitialCameraConfig",True),("CreateStudioCameraObjectConfig",False),("PreserveCameraDuringAutosaveConfig",False)]:
                await cam("setConfig",name=n,value=v)
            for n,v in [("NotificationSoundsEnabled",False),("RestoreLoaderPage",True),("TrackLastLoadedSceneEnabled",True)]:
                await nav("setConfig",name=n,value=v)
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            slots=[]
            for view,pos in zip(views,positions):
                await set_view(view)
                r=await raw(type="update",command="transform",id=oid,pos=pos);assert r["type"]=="success",r
                await asyncio.sleep(.2)
                slots.append(await fixture("save",objectId=oid))
                await until(lambda:cam("state"),lambda s:s.get("backup") and s["indexOffset"]==0 and view_matches(s["backup"],view))
            h=await cam("history",limit=200)
            assert h["total"]>=2 and view_matches(h["items"][-2]["data"],views[0]) and view_matches(h["items"][-1]["data"],views[1]),h
            passed("initial_camera_native_save_history",count=h["total"],latest=h["items"][-2:])
            await set_view(dict(pos=[-2,4,6],rot=[5,10,0],fov=65))
            s=await cam("state")
            await cam("selectInitial",row=s["indexOffset"]+1,number=s["count"],expect="selection_mismatch")
            await cam("selectNext",row=0,number=s["count"],expect="history_boundary")
            s=await cam("selectInitial",row=0,number=s["count"])
            assert view_matches(await camera_view(),views[1]) and view_matches(s["current"],views[1]),s
            passed("initial_camera_native_activate")
            s=await cam("selectPrevious",row=s["indexOffset"],number=s["count"])
            assert s["indexOffset"]==1 and view_matches(await camera_view(),views[0]) and view_matches(s["saved"],views[0]),s
            passed("initial_camera_native_previous",state=s)
            s=await cam("selectNext",row=s["indexOffset"],number=s["count"])
            assert s["indexOffset"]==0 and view_matches(await camera_view(),views[1]) and view_matches(s["saved"],views[1]),s
            passed("initial_camera_native_next",state=s)
            await cam("setConfig",name="Enabled",value=False)
            await cam("selectInitial",row=0,number=s["count"],expect="control_disabled")
            await cam("setConfig",name="Enabled",value=True)
            published=await fixture("publishNavigationFixture",option=slots[0]["slot"],itemKey=slots[1]["slot"])
            assert published["total"]==13,published
            await nav("openBrowser")
            await wait_browser(True)
            f=await nav("folders",limit=200)
            initial_folder=f["currentKey"]
            if not f["atRoot"]:
                await nav("setFolder",name=f["currentKey"],itemKey="root")
                f=await nav("folders",limit=200)
            target=next(r for r in f["items"] if r["name"]==published["folder"])
            await nav("setFolder",name="stale",itemKey=target["itemKey"],expect="selection_mismatch")
            await nav("setFolder",name=f["currentKey"],itemKey="invalid",expect="folder_not_found")
            await nav("setFolder",name=f["currentKey"],itemKey=target["itemKey"])
            s=await until(lambda:nav("state"),lambda s:s["browserVisible"] and s["total"]==13 and s["pages"]==2)
            assert s["thumbnailCount"]==13 and s["index"]==-1,s
            passed("scene_navigation_native_folder_refresh",state=s)
            for page in (0,1,0):
                s=await nav("state")
                await nav("setPage",row=s["page"],destination=12,number=page,expect="selection_mismatch")
                s=await nav("setPage",row=s["page"],destination=13,number=page)
                assert s["page"]==page and s["lastPage"]==page,s
                items=await nav("pageItems",limit=12)
                assert items["page"]==page and [x["row"] for x in items["items"]]==list(range(12*page,min(13,12*page+12))) and all(x["exists"] and x["itemKey"] for x in items["items"]),items
                passed("scene_navigation_native_page",page=page,items=len(items["items"]))
            await nav("setPage",row=0,destination=13,number=2,expect="invalid_value")
            scenes=await nav("scenes",limit=50)
            assert len(scenes["items"])==13 and {x["name"] for x in scenes["items"]}=={f"fixture-{i:02}.png" for i in range(13)},scenes
            for page in (0,1):
                s=await nav("state")
                await nav("setPage",row=s["page"],destination=13,number=page)
                visible=await nav("pageItems")
                thumbnail=visible["items"][-1]
                assert not (await nav("preview"))["visible"]
                await nav("selectThumbnail",row=thumbnail["row"],itemKey="stale",expect="selection_mismatch")
                await nav("selectThumbnail",row=13,itemKey=thumbnail["itemKey"],expect="target_not_found")
                preview=await nav("selectThumbnail",row=thumbnail["row"],itemKey=thumbnail["itemKey"])
                assert preview["visible"] and preview["exact"] and preview["interactable"] and preview["selectedRow"]==thumbnail["row"],preview
                assert preview["itemKey"]==thumbnail["itemKey"] and preview["width"]>0 and preview["height"]>0 and preview["textureId"],preview
                assert all(preview[k] for k in ("loadEnabled","importEnabled","cancelEnabled")),preview
                assert await nav("preview")==preview
                await nav("selectThumbnail",row=thumbnail["row"],itemKey=thumbnail["itemKey"],expect="preview_open")
                await nav("setPage",row=page,destination=13,number=1-page,expect="preview_open")
                f=await nav("folders")
                await nav("setFolder",name=f["currentKey"],itemKey="root",expect="preview_open")
                passed("scene_navigation_native_thumbnail_preview",page=page,row=preview["selectedRow"],dimensions=[preview["width"],preview["height"]])
                await nav("cancelThumbnail",row=thumbnail["row"],itemKey="stale",expect="selection_mismatch")
                assert not (await nav("cancelThumbnail",row=thumbnail["row"],itemKey=thumbnail["itemKey"]))["visible"]
                passed("scene_navigation_native_preview_cancel",page=page)
            s=await nav("state")
            await nav("setPage",row=s["page"],destination=13,number=0)
            resume=await nav("resumeCandidate")
            assert resume["available"] and resume["itemKey"]==scenes["items"][resume["row"]]["itemKey"],resume
            await nav("navigate",row=-1,option="resume",itemKey=resume["itemKey"],expect="confirmation_required")
            await nav("navigate",row=-1,option="resume",itemKey=resume["itemKey"],value=True,expect="browser_open")
            await nav("closeBrowser")
            await until(lambda:nav("state"),lambda s:not s["browserVisible"] and not s["loaderSceneLoaded"] and not s["busy"])
            await nav("navigate",row=-1,option="resume",itemKey="stale",value=True,expect="selection_mismatch")
            async def verify_load(index):
                s=await until(lambda:nav("state"),lambda s:not s["busy"] and s["index"]==index,timeout=25)
                scene=scenes["items"][index];kind=int(scene["name"].split("-")[1].split(".")[0])%2
                nodes=await until(tree,lambda nodes:len(nodes)==1 and near(nodes[0]["objectInfo"]["transform"]["pos"],positions[kind]),timeout=15)
                v=await until(camera_view,lambda v:view_matches(v,views[kind]),timeout=15)
                # Native camera load callback captures a fresh initial history after its delay.
                cs=await until(lambda:cam("state"),lambda x:x["count"]>0 and not x["pending"] and x.get("backup") and view_matches(x["backup"],views[kind]),timeout=15)
                return dict(index=index,cubePosition=nodes[0]["objectInfo"]["transform"]["pos"],camera=v["pos"],fov=v["fov"],initialHistory=cs["count"])
            await nav("navigate",row=-1,option="resume",itemKey=resume["itemKey"],value=True)
            current=resume["row"]
            passed("scene_navigation_native_resume",**await verify_load(current))
            # Navigate in both directions and reload. No user scene is in this fixture list.
            direction="next" if current>0 else "previous"
            delta=-1 if direction=="next" else 1
            for option,index in [(direction,current+delta),("previous" if direction=="next" else "next",current),("reload",current)]:
                s=await nav("state")
                await nav("navigate",row=s["index"],option=option,itemKey=scenes["items"][index]["itemKey"],value=True)
                passed("scene_navigation_native_"+option,**await verify_load(index))
            # Confirm reload actually restores a deliberately changed object transform.
            oid=(await tree())[0]["objectInfo"]["id"]
            r=await raw(type="update",command="transform",id=oid,pos=[-100,-100,-100]);assert r["type"]=="success",r
            await nav("navigate",row=current,option="reload",itemKey=scenes["items"][current]["itemKey"],value=True)
            passed("scene_navigation_reload_restores_mutation",**await verify_load(current))
            # Execute exact confirmed preview through the lifecycle-safe native load/import route.
            async def select_for_operation(target):
                await nav("openBrowser")
                s=await wait_browser(True)
                assert s["total"]==13,s
                if s["page"]!=target["page"]:
                    await nav("setPage",row=s["page"],destination=13,number=target["page"])
                preview=await nav("selectThumbnail",row=target["row"],itemKey=target["itemKey"])
                assert preview["exact"] and preview["visible"],preview
            async def execute_preview(target,option):
                await select_for_operation(target)
                await nav("executePreview",row=target["row"],itemKey=target["itemKey"],option=option,expect="confirmation_required")
                await nav("executePreview",row=target["row"],itemKey="stale",option=option,value=True,expect="selection_mismatch")
                r=await nav("executePreview",row=target["row"],itemKey=target["itemKey"],option=option,value=True)
                assert r["pending"] and r["itemKey"]==target["itemKey"],r
                result=await until(lambda:nav("previewOperation"),lambda x:not x["pending"],timeout=25)
                assert result["result"]=="completed" and result["operation"]==option and result["loadedObjects"]==1,result
                s=await nav("state")
                assert not s["browserVisible"] and not s["loaderSceneLoaded"] and not s["busy"],s
                return result
            target=next(x for x in scenes["items"] if x["name"]=="fixture-01.png")
            result=await execute_preview(target,"load")
            current=target["row"]
            passed("scene_navigation_confirmed_preview_load",result=result,**await verify_load(current))
            oldest=next(x for x in scenes["items"] if x["name"]=="fixture-00.png")
            before=await tree()
            result=await execute_preview(oldest,"import")
            nodes=await until(tree,lambda nodes:len(nodes)==2)
            original_id=before[0]["objectInfo"]["id"]
            assert any(n["objectInfo"]["id"]==original_id and near(n["objectInfo"]["transform"]["pos"],positions[1]) for n in nodes),nodes
            imported=next(n for n in nodes if n["objectInfo"]["id"]!=original_id)
            assert near(imported["objectInfo"]["transform"]["pos"],positions[0]),nodes
            assert view_matches(await camera_view(),views[1]),await camera_view()
            passed("scene_navigation_confirmed_preview_import",result=result,originalId=original_id,importedId=imported["objectInfo"]["id"])
            # Return to the oldest exact native scene to retain the restart fixture's precondition.
            await execute_preview(oldest,"load")
            current=oldest["row"]
            passed("scene_navigation_preview_load_after_import",**await verify_load(current))
            if "--restart-target" in sys.argv:
                # Track a scene that is NOT the native default oldest fallback.
                target=next(x for x in scenes["items"] if x["name"]=="fixture-01.png")
                assert target["row"]==current-1
                await nav("navigate",row=current,option="next",itemKey=target["itemKey"],value=True)
                current=target["row"]
                verified=await verify_load(current)
                tracking=pathlib.Path(sys.argv[sys.argv.index("--restart-target")+1])
                def persisted():
                    try:
                        for line in tracking.read_text(encoding="utf-8-sig").splitlines():
                            fields=line.split("\0")
                            if len(fields)==2 and fields[0].rstrip("/\\").lower().endswith(published["folder"].lower()) and fields[1]=="fixture-01.png":
                                return True
                    except (OSError,UnicodeError):
                        pass
                    return False
                end=time.monotonic()+15
                while not persisted():
                    assert time.monotonic()<end,"Native tracking file did not contain the private scene history"
                    await asyncio.sleep(.25)
                passed("scene_navigation_prepare_restart",tracked="fixture-01.png",**verified)
            # Reopen the browser and verify its current page can be read and folder returned to root.
            await nav("openBrowser");s=await wait_browser(True)
            assert s["total"]==13 and s["pages"]==2,s
            f=await nav("folders")
            assert f["name"]==published["folder"].lower() or f["name"]==published["folder"],f
            await nav("setFolder",name=f["currentKey"],itemKey="root")
            assert (await nav("folders"))["atRoot"]
            await nav("closeBrowser");await wait_browser(False)
            passed("scene_navigation_native_browser_reopen_close")
        finally:
            # Close the native browser, never select or load any user scene.
            s=await nav("state")
            if s["browserVisible"] and not s["busy"]:
                preview=await nav("preview")
                if preview["visible"] and preview["exact"]:
                    await nav("cancelThumbnail",row=preview["selectedRow"],itemKey=preview["itemKey"])
                f=await nav("folders")
                if not f["atRoot"]:await nav("setFolder",name=f["currentKey"],itemKey="root")
                await nav("closeBrowser");await wait_browser(False)
            for n in reversed(await tree()):
                r=await raw(type="delete",id=n["objectInfo"]["id"]);assert r["type"]=="success",r
            for adapter,rows in [(cam,initial_cam),(nav,initial_nav)]:
                for name,x in rows.items():
                    await adapter("setConfig",name=name,**({"value":x["value"]} if x["kind"]=="bool" else {"option":x["value"]}))
            await set_view(original)
            await req("nativeWorkspace","setTab",option=menu["tab"])
            assert await tree()==[]
            passed("gebo_camera_navigation_cleanup")
if __name__=="__main__":asyncio.run(main())
