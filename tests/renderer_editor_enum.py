"""Discover a real native Enum property on an ordinary stock cube with a temporary item shader.

No mixed-plugin save/load: remove RendererEditor overrides before restoring the shader.
"""
import asyncio
import collections
import json
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="rendererEditor",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        async def me(action,**p):
            return await req(action,adapter="materialEditor",**p)
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert (await raw(type="tree"))["data"]==[]
        initial=await req("state")
        oid=None
        original_shader=None
        renderer_key=None
        async def material_editor_key():
            await me("open",objectId=oid)
            await me("search",objectId=oid,search="")
            page=await me("rows",objectId=oid,limit=200)
            rows=page["items"]
            while page.get("nextOffset") is not None:
                page=await me("rows",objectId=oid,offset=page["nextOffset"],limit=200)
                rows+=page["items"]
            r=next(r for r in rows if r["kind"]=="Shader")
            return dict(objectId=oid,row=r["row"],option=r["kind"],name=r["name"],
                        material=r.get("material"),renderer=r.get("renderer"))
        async def renderer_material_key():
            await me("close")
            await req("open",objectId=oid)
            await req("setFilter",objectId=oid,search="")
            for flag in ("onlyActive","onlyDirty"):
                await req("setFilterFlag",objectId=oid,option=flag,value=False)
            rows=(await req("targets",objectId=oid,limit=200))["items"]
            assert len(rows)==1,rows
            r=rows[0]
            k=dict(objectId=oid,row=r["row"],itemKey=str(r["id"]),name=r["name"])
            await req("selectTarget",**k)
            await req("setMaterialFilter",**k,search="")
            mats=(await req("materials",**k))["items"]
            assert len(mats)==1,mats
            mat=await req("selectMaterial",**k,category=str(mats[0]["index"]),material=mats[0]["name"])
            return dict(k,category=str(mat["index"]),material=mat["name"]),mat["shader"]
        async def properties(k):
            return (await req("materialProperties",**k,limit=200))["items"]
        async def reset_shader():
            await req("close")
            k=await material_editor_key()
            state=await me("readShader",**k)
            if state["overridden"]:
                restored=await me("resetShader",**k)
                assert restored["shader"]==original_shader and not restored["overridden"],restored
            else:
                assert state["shader"]==original_shader,state
            await me("close")
        try:
            r=await raw(type="add",command="item",group=0,category=0,itemId=1)
            assert r["type"]=="success",r
            oid=r["objectId"]
            await asyncio.sleep(.3)
            k=await material_editor_key()
            original=await me("readShader",**k)
            original_shader=original["shader"]
            assert not original["overridden"],original
            page=await me("shaderOptions",objectId=oid,limit=200)
            shaders=page["items"]
            while page.get("nextOffset") is not None:
                page=await me("shaderOptions",objectId=oid,offset=page["nextOffset"],limit=200)
                shaders+=page["items"]
            loaded={x["name"] for x in shaders if x["loaded"]}
            await me("close")
            # These are ordinary material shaders already loaded by the installed game.
            candidates=[s for s in ("Shader Forge/main_StandardMDK_studio","IBL_Shader",
                       "KKUSSitem","xukmi/MainItemPlus","Shader Forge/main_item_studio",
                       "Shader Forge/main_item_emission") if s in loaded and s!=original_shader]
            found=False
            for candidate in candidates:
                await req("close")
                k=await material_editor_key()
                changed=await me("setShader",**k,shader=candidate)
                assert changed["shader"]==candidate and changed["overridden"],changed
                renderer_key,shader=await renderer_material_key()
                assert shader==candidate,(shader,candidate)
                rows=await properties(renderer_key)
                counts=collections.Counter((r["name"],r["kind"]) for r in rows)
                enums=[r for r in rows if r["kind"]=="Enum" and r["writable"]
                       and counts[(r["name"],"Enum")]==1 and len(r.get("choices") or [])>1
                       and r["value"] in [c["value"] for c in r["choices"]]]
                if not enums:
                    print(json.dumps(dict(test="enum_candidate",shader=candidate,status="NOT_AVAILABLE",
                                          propertyCount=len(rows))),flush=True)
                    renderer_key=None
                    await reset_shader()
                    continue
                row=enums[0]
                name=row["name"];old=row["value"]
                choices=row["choices"]
                assert len({c["value"] for c in choices})==len(choices)
                assert all(isinstance(c["value"],int) and c["label"] for c in choices),choices
                want=next(c["value"] for c in choices if c["value"]!=old)
                passed("renderer_enum_native_choices",shader=shader,name=name,choices=choices,original=old)
                for invalid in (2147483647,want+.5):
                    await req("setMaterialProperty",**renderer_key,option="Enum",shader=name,
                              number=invalid,expect="invalid_value")
                s=await req("setMaterialProperty",**renderer_key,option="Enum",shader=name,number=want)
                assert s["material"]["dirty"],s
                live=next(r for r in await properties(renderer_key) if r["kind"]=="Enum" and r["name"]==name)
                assert live["value"]==want and live["choices"]==choices,live
                passed("renderer_enum_native_set",shader=shader,name=name,value=want)
                s=await req("resetMaterial",**renderer_key)
                assert not s["material"]["dirty"],s
                live=next(r for r in await properties(renderer_key) if r["kind"]=="Enum" and r["name"]==name)
                assert live["value"]==old,live
                passed("renderer_enum_native_reset",name=name,value=old)
                renderer_key=None
                await reset_shader()
                passed("renderer_enum_fixture_shader_restored",shader=original_shader)
                found=True
                break
            if not found:
                print(json.dumps(dict(test="renderer_enum_fixture",status="NOT_AVAILABLE",candidates=candidates)),flush=True)
        finally:
            if renderer_key is not None:
                await req("resetMaterial",**renderer_key)
            if oid is not None and original_shader is not None:
                await reset_shader()
            if oid is not None:
                await req("open",objectId=oid)
                await req("setFilter",objectId=oid,search="")
                rows=(await req("targets",objectId=oid,limit=200))["items"]
                if rows:
                    r=rows[0]
                    k=dict(objectId=oid,row=r["row"],itemKey=str(r["id"]),name=r["name"])
                    await req("selectTarget",**k)
                    await req("setMaterialFilter",**k,search=initial["materialSearch"])
                await req("clearSelection",objectId=oid)
                await req("setFilter",objectId=oid,search=initial["search"])
                for flag in ("includeMaterials","includeShaders"):
                    await req("setFilterFlag",objectId=oid,option=flag,value=initial[flag])
            if not initial["open"]:await req("close")
            if oid is not None:
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("renderer_enum_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
