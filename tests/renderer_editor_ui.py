"""Legacy native RendererEditor target controls, independent Unity readback and filters."""
import asyncio,json
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="rendererEditor",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        d=await req("discover")
        assert next(a for a in d if a["id"]=="rendererEditor")["available"],d
        initial=await req("state")
        assert (await raw(type="tree"))["data"]==[]
        ids=[]
        try:
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;ids.append(r["objectId"])
            a,b=ids
            await asyncio.sleep(.3)
            s=await req("open",objectId=a);assert s["open"] and s["objectId"]==a,s
            await asyncio.sleep(.3)
            assert (await req("state"))["visible"]
            async def flag(option,value):return await req("setFilterFlag",objectId=a,option=option,value=value)
            async def rows():return (await req("targets",objectId=a,limit=200))["items"]
            await req("setFilter",objectId=a,search="")
            await flag("onlyActive",False);await flag("onlyDirty",False);await flag("includeMaterials",True);await flag("includeShaders",False)
            rr=await rows();assert len(rr)==1 and rr[0]["kind"]=="Renderer",rr
            orig=rr[0]
            key=dict(objectId=a,row=orig["row"],itemKey=str(orig["id"]),name=orig["name"])
            passed("renderer_editor_window_and_discovery",target=orig)
            await req("targets",objectId=b,expect="selection_mismatch")
            await req("readTarget",**dict(key,itemKey="invalid"),expect="selection_mismatch")
            await req("setFilter",objectId=a,search="unlikely-no-match")
            assert await rows()==[]
            await req("setFilter",objectId=a,search=orig["name"])
            assert len(await rows())==1
            await req("setFilter",objectId=a,search=orig["materials"][0])
            assert len(await rows())==1
            await flag("includeMaterials",False)
            assert await rows()==[]
            await flag("includeMaterials",True)
            await req("setFilter",objectId=a,search="")
            passed("renderer_editor_filters_and_identity")
            s=await req("selectTarget",**key);assert s["selected"],s
            await req("clearSelection",objectId=a)
            assert not (await req("readTarget",**key))["selected"]
            await req("setTarget",**key,option="enabled",value=False,expect="selection_mismatch")
            await req("selectTarget",**key)
            passed("renderer_editor_native_selection")
            await flag("onlyDirty",True);assert await rows()==[]
            await flag("onlyDirty",False)
            # Verify actual Unity state independently through Material Editor's existing renderer readback.
            async def independent(kind):
                r=await raw(type="ui",adapter="materialEditor",action="open",objectId=a)
                assert r["type"]=="success",r
                r=await raw(type="ui",adapter="materialEditor",action="search",objectId=a,search="")
                assert r["type"]=="success",r
                r=await raw(type="ui",adapter="materialEditor",action="rows",objectId=a,limit=200)
                assert r["type"]=="success",r
                row=next(x for x in r["data"]["items"] if x["kind"]==kind)
                p=dict(objectId=a,row=row["row"],option=row["kind"],name=row["name"],renderer=row.get("renderer"),material=row.get("material"))
                r=await raw(type="ui",adapter="materialEditor",action="readProperty",**p)
                assert r["type"]=="success",r
                await raw(type="ui",adapter="materialEditor",action="close")
                return r["data"]["value"]
            s=await req("setTarget",**key,option="enabled",value=False)
            assert s["dirty"] and not s["enabled"] and not s["desiredEnabled"],s
            assert await independent("RendererEnabled")==False
            await flag("onlyActive",True);assert await rows()==[]
            await flag("onlyActive",False);await flag("onlyDirty",True);assert len(await rows())==1
            passed("renderer_editor_enabled_and_dirty_active_filters")
            s=await req("setTarget",**key,option="enabled",value=True)
            assert s["enabled"] and await independent("RendererEnabled")==True,s
            s=await req("setTarget",**key,option="receiveShadows",value=not orig["receiveShadows"])
            assert s["receiveShadows"]!=orig["receiveShadows"]
            assert await independent("RendererReceiveShadows")==s["receiveShadows"]
            passed("renderer_editor_receive_shadows")
            cast=2 if orig["shadowCastingMode"]!=2 else 1
            s=await req("setTarget",**key,option="shadowCastingMode",number=cast)
            assert s["shadowCastingMode"]==cast and await independent("RendererShadowCastingMode")==cast
            await req("setTarget",**key,option="shadowCastingMode",number=5,expect="invalid_value")
            passed("renderer_editor_cast_shadows")
            probe=0 if orig["reflectionProbeUsage"]!=0 else 1
            s=await req("setTarget",**key,option="reflectionProbeUsage",number=probe)
            assert s["reflectionProbeUsage"]==probe
            assert (await req("readTarget",**key))["reflectionProbeUsage"]==probe
            passed("renderer_editor_reflection_probe")
            await flag("onlyDirty",False)
            s=await req("resetTarget",**key)
            assert not s["dirty"],s
            for k in ("enabled","receiveShadows","shadowCastingMode","reflectionProbeUsage"):assert s[k]==orig[k],(s,orig)
            passed("renderer_editor_native_reset")
            await req("clearSelection",objectId=a)
        finally:
            if ids:
                await req("open",objectId=ids[0])
                await req("setFilter",objectId=ids[0],search=initial["search"])
                for flag_name in ("includeMaterials","includeShaders"):
                    await req("setFilterFlag",objectId=ids[0],option=flag_name,value=initial[flag_name])
                await req("clearSelection",objectId=ids[0])
            if not initial["open"]:await req("close")
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await asyncio.sleep(.2)
            assert (await raw(type="tree"))["data"]==[]
            passed("renderer_editor_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
