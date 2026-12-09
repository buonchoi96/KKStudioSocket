"""Material Editor Studio 4.1 native UI and live Unity readback on stock cube."""
import asyncio
import base64
import struct
import zlib
import json
import math
import time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(message):
            await ws.send(json.dumps(message))
            return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**kw):
            r=await raw(dict(type="ui",adapter="materialEditor",action=action,**kw))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**kw):
            print(json.dumps(dict(test=test,status="PASS",**kw)),flush=True)
        def equal(a,b):
            if isinstance(b,list):
                return isinstance(a,list) and len(a)==len(b) and all(equal(x,y) for x,y in zip(a,b))
            if isinstance(b,bool):
                return a is b
            if isinstance(b,(float,int)):
                return math.isclose(float(a),b,abs_tol=.0002,rel_tol=1e-5)
            return a==b
        deadline=time.monotonic()+20
        while True:
            ds=await req("discover")
            adapter=next(a for a in ds if a["id"]=="materialEditor")
            if adapter["available"]: break
            assert adapter["code"]=="plugin_not_ready" and time.monotonic()<deadline,adapter
            await asyncio.sleep(.25)
        passed("material_editor_discovery")
        original=await req("state")
        tree=await raw(dict(type="tree"))
        assert tree["type"]=="success" and not tree["data"],tree
        assert not original["open"],original
        created=await raw(dict(type="add",command="item",group=0,category=0,itemId=1))
        assert created["type"]=="success",created
        oid=created["objectId"]
        async def all_rows():
            page=await req("rows",objectId=oid,limit=200)
            rows=page["items"]
            while page.get("nextOffset") is not None:
                page=await req("rows",objectId=oid,offset=page["nextOffset"],limit=200)
                rows+=page["items"]
            return rows
        def key(r,category=None):
            k=dict(objectId=oid,row=r["row"],option=r["kind"],name=r.get("name"),
                   material=r.get("material"),renderer=r.get("renderer"))
            if category: k["category"]=category
            return k
        try:
            opened=await req("open",objectId=oid)
            assert opened["open"] and opened["objectId"]==oid
            passed("material_editor_open",state=opened)
            await req("search",objectId=oid,search="")
            rows=await all_rows()
            print(json.dumps({"nativeRows":rows}),flush=True)
            assert any(r["kind"]=="Renderer" for r in rows) and any(r["kind"]=="Material" for r in rows)
            passed("native_material_rows",count=len(rows))
            assert (await req("focusSearch",objectId=oid))["focused"]
            await asyncio.sleep(.25)
            await req("scroll",objectId=oid,category="main",number=1)
            await asyncio.sleep(.25)
            top=await req("scrollState",objectId=oid,category="main")
            assert abs(top["position"]-1)<.01 and top["firstRow"]==0,top
            await req("scroll",objectId=oid,category="main",number=0)
            await asyncio.sleep(.25)
            bottom=await req("scrollState",objectId=oid,category="main")
            assert abs(bottom["position"])<.01 and bottom["firstRow"]>top["firstRow"],(top,bottom)
            assert bottom["renderedCount"]>0 and bottom["firstRow"]+bottom["renderedCount"]==len(rows),bottom
            await req("scroll",objectId=oid,category="main",number=2,expect="invalid_value")
            await req("scroll",objectId=oid,category="main",number=1)
            await asyncio.sleep(.25)
            assert (await req("scrollState",objectId=oid,category="main"))["firstRow"]==0
            passed("native_main_scroll_visible_range",top=top,bottom=bottom)
            await req("showLists",objectId=oid,value=True)
            renderers=await req("renderers",objectId=oid)
            materials=await req("materials",objectId=oid)
            assert renderers["total"] and materials["total"],(renderers,materials)
            rname=renderers["items"][0]["name"]
            mname=materials["items"][0]["name"]
            await req("filterRenderers",objectId=oid,search="__no_match__")
            assert (await req("renderers",objectId=oid))["total"]==0
            await req("filterRenderers",objectId=oid,search="")
            await req("selectRenderer",objectId=oid,name=rname,value=True)
            assert any(r["selected"] for r in (await req("renderers",objectId=oid))["items"] if r["name"]==rname)
            await req("selectRenderer",objectId=oid,name=rname,value=False)
            await req("filterMaterials",objectId=oid,search="__no_match__")
            assert (await req("materials",objectId=oid))["total"]==0
            await req("filterMaterials",objectId=oid,search="")
            await req("selectMaterial",objectId=oid,name=mname,value=True)
            assert any(r["selected"] for r in (await req("materials",objectId=oid))["items"] if r["name"]==mname)
            await req("selectMaterial",objectId=oid,name=mname,value=False)
            await req("showLists",objectId=oid,value=False)
            passed("native_selection_lists_and_filter",renderer=rname,material=mname)
            await req("search",objectId=oid,search="__no_match__")
            filtered=await all_rows()
            print(json.dumps({"filteredRows":filtered,"filterState":await req("state")}),flush=True)
            assert len(filtered)==7 and all(r["kind"] in ("Renderer","RendererEnabled","RendererShadowCastingMode","RendererReceiveShadows","Material","Shader","ShaderRenderQueue") for r in filtered),filtered
            await req("search",objectId=oid,search="nomatchzzzz")
            assert len(await all_rows())==0
            await req("search",objectId=oid,search="")
            assert len(await all_rows())==len(rows)
            passed("native_main_search")
            await req("rows",objectId=999999,expect="object_not_found")
            await req("rows",objectId=oid,limit=201,expect="invalid_pagination")
            first=await req("rows",objectId=oid,limit=1)
            assert first["total"]==len(rows) and first["nextOffset"]==1
            second=await req("rows",objectId=oid,limit=1,offset=1)
            assert second["items"][0]["row"]==1
            passed("material_pagination_validation")
            cases=["RendererEnabled","RendererReceiveShadows","RendererShadowCastingMode",
                   "ShaderRenderQueue","FloatProperty","ColorProperty","KeywordProperty","TextureOffsetScale"]
            for kind in cases:
                rows=await all_rows()
                candidates=[r for r in rows if r["kind"]==kind and r["writable"]]
                if not candidates:
                    print(json.dumps({"fixtureUnavailable":kind}),flush=True)
                    continue
                if kind=="FloatProperty":
                    candidates=[r for r in candidates if r["min"]<r["max"] and r["min"]<=r["value"]<=r["max"]]
                    assert candidates,"No float in slider range"
                r=candidates[0]
                for category in (("Offset","Scale") if kind=="TextureOffsetScale" else (None,)):
                    k=key(r,category)
                    before=await req("readProperty",**k)
                    assert not before["overridden"],before
                    old=before["value"]
                    if isinstance(old,bool):
                        alternate=not old; arg={"value":alternate}
                    elif isinstance(old,list):
                        alternate=[.25,.5,.75,1] if kind=="ColorProperty" else [.25,.75]
                        if equal(old,alternate): alternate=[.75,.25,.5,1] if kind=="ColorProperty" else [.5,1.5]
                        arg={"vector":alternate}
                    else:
                        if kind=="FloatProperty":
                            alternate=r["min"]+(r["max"]-r["min"])*.37
                            if equal(old,alternate): alternate=r["min"]+(r["max"]-r["min"])*.63
                        elif kind=="ShaderRenderQueue": alternate=2450 if old!=2450 else 3000
                        else: alternate=(int(old)+1)%4
                        arg={"number":alternate}
                    assert not equal(old,alternate)
                    try:
                        changed=await req("setProperty",**k,**arg)
                        assert equal(changed["value"],alternate) and changed["overridden"],changed
                        live=await req("readProperty",**k)
                        assert equal(live["value"],alternate) and live["overridden"],live
                        if isinstance(old,bool) and kind.startswith("Renderer"):
                            assert live["saved"]==("1" if alternate else "0"),live
                        elif kind=="RendererShadowCastingMode":
                            assert live["saved"]==str(alternate),live
                        else:
                            assert equal(live["saved"],alternate),live
                        updated=(await all_rows())[r["row"]]
                        ui_val=updated["value"] if category is None else updated["value"][category.lower()]
                        assert equal(ui_val,alternate),updated
                        passed("native_property_set_live_and_saved",kind=kind,category=category,name=r.get("name"),old=old,value=live["value"])
                        wrong=dict(k);wrong["name"]="__stale__"
                        await req("setProperty",**wrong,**arg,expect="row_mismatch")
                        if isinstance(old,list): await req("setProperty",**k,vector=[999],expect="invalid_value")
                        elif isinstance(old,bool): await req("setProperty",**k,expect="invalid_value")
                        else: await req("setProperty",**k,number=999999,expect="invalid_value")
                        assert equal((await req("readProperty",**k))["value"],alternate)
                        passed("native_property_validation",kind=kind,category=category)
                    finally:
                        reset=await req("resetProperty",**k)
                        assert equal(reset["value"],old) and not reset["overridden"],reset
                        assert equal((await req("readProperty",**k))["value"],old)
                        passed("native_property_reset",kind=kind,category=category)
            rows=await all_rows()
            tr=next(r for r in rows if r["kind"]=="TextureProperty" and r["value"]["exists"])
            tk=key(tr)
            initial_texture=await req("readTexture",**tk)
            assert initial_texture["texture"] and not initial_texture["overridden"],initial_texture
            def chunk(kind,data):
                return struct.pack(">I",len(data))+kind+data+struct.pack(">I",zlib.crc32(kind+data)&0xffffffff)
            def png(width,height):
                header=struct.pack(">IIBBBBB",width,height,8,6,0,0,0)
                data=b"".join(b"\0"+bytes([40,150,220,255])*width for _ in range(height))
                return b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)+chunk(b"IDAT",zlib.compress(data))+chunk(b"IEND",b"")
            payload=base64.b64encode(png(16,8)).decode("ascii")
            await req("importTexturePng",**tk,pngBase64="not base64",expect="invalid_texture")
            await req("importTexturePng",**tk,pngBase64=base64.b64encode(png(2049,1)).decode("ascii"),expect="invalid_texture")
            await req("importTexturePng",**tk,pngBase64=base64.b64encode(png(16,8)[:-6]).decode("ascii"),expect="invalid_texture")
            assert (await req("readTexture",**tk))==initial_texture
            passed("native_texture_payload_validation",property=tr["name"])
            try:
                changed=await req("importTexturePng",**tk,pngBase64=payload)
                assert changed["overridden"] and changed["saved"]==changed["texture"],changed
                assert changed["texture"]["width"]==16 and changed["texture"]["height"]==8,changed
                assert changed["texture"]["instanceId"]!=initial_texture["texture"]["instanceId"]
                observed=await req("readTexture",**tk)
                assert observed["texture"]==changed["texture"] and observed["saved"]==changed["saved"]
                uirow=(await all_rows())[tr["row"]]
                assert uirow["value"]["exists"] and uirow["value"]["changed"],uirow
                passed("native_texture_import_live_and_saved",property=tr["name"],texture=observed["texture"])
            finally:
                reset=await req("resetTexture",**tk)
                assert not reset["overridden"] and reset["reloadRequired"],reset
                assert reset["texture"]==changed["texture"],reset
                assert not (await req("readTexture",**tk))["overridden"]
                assert not (await all_rows())[tr["row"]]["value"]["changed"]
                passed("native_texture_override_reset_reload_required",property=tr["name"])
            rows=await all_rows()
            sr=next(r for r in rows if r["kind"]=="Shader")
            sk=key(sr)
            before_shader=await req("readShader",**sk)
            original_shader=before_shader["shader"]
            options=await req("shaderOptions",objectId=oid,limit=200)
            shader_items=list(options["items"])
            while options.get("nextOffset") is not None:
                options=await req("shaderOptions",objectId=oid,limit=200,offset=options["nextOffset"])
                shader_items.extend(options["items"])
            names=[o["name"] for o in shader_items if o["loaded"]]
            keyword_shaders=[o["name"] for o in shader_items if o["loaded"] and o["keywords"]>0]
            print(json.dumps({"keywordShaders":keyword_shaders}),flush=True)
            print(json.dumps({"loadedShaders":names}),flush=True)
            assert original_shader in names,names
            preferred=["Standard","Shader Forge/main_item_studio","Shader Forge/main_alpha"]
            alternate=next((x for x in preferred if x in names and x!=original_shader),None)
            assert alternate is not None,"No expected shader fixture"
            await req("setShader",**sk,shader="__missing_shader__",expect="invalid_shader")
            queue=next(r for r in rows if r["kind"]=="ShaderRenderQueue")
            qk=key(queue)
            try:
                await req("setProperty",**qk,number=2450 if queue["value"]!=2450 else 3000)
                await req("setShader",**sk,shader=alternate,expect="control_disabled")
            finally:
                await req("resetProperty",**qk)
            passed("native_shader_validation")
            try:
                changed=await req("setShader",**sk,shader=alternate)
                assert changed["shader"]==alternate and changed["saved"]==alternate and changed["overridden"],changed
                rows=await all_rows()
                changed_sr=next(r for r in rows if r["kind"]=="Shader")
                assert changed_sr["value"]==alternate
                assert (await req("readShader",**key(changed_sr)))["shader"]==alternate
                passed("native_shader_set_live_and_saved",original=original_shader,shader=alternate)
                keywords=[r for r in rows if r["kind"]=="KeywordProperty"]
                print(json.dumps({"keywordRows":keywords}),flush=True)
                if keywords:
                    kr=keywords[0];kk=key(kr)
                    orig=await req("readProperty",**kk)
                    try:
                        v=not orig["value"]
                        updated=await req("setProperty",**kk,value=v)
                        assert updated["value"] is v and updated["saved"] is v,updated
                        assert (await req("readProperty",**kk))["value"] is v
                        passed("native_keyword_set_live_and_saved",property=kr["name"],value=v)
                    finally:
                        restored=await req("resetProperty",**kk)
                        assert restored["value"] is orig["value"] and not restored["overridden"],restored
                        passed("native_keyword_reset",property=kr["name"])
            finally:
                changed_sr=next(r for r in await all_rows() if r["kind"]=="Shader")
                restored=await req("resetShader",**key(changed_sr))
                assert restored["shader"]==original_shader and not restored["overridden"],restored
                passed("native_shader_reset",shader=restored["shader"])
            if not keywords:
                # Prefer known item shader families with actual XML keyword metadata.
                preferred_keyword=["xukmi/MainItemPlus","xukmi/MainItemAlphaPlus","KKUTSitem","KKUSSitem","IBL_Shader","Shader Forge/main_StandardMDK_studio"]
                kw_shader=next((x for x in preferred_keyword if x in keyword_shaders),None)
                if kw_shader is not None:
                    sr=next(r for r in await all_rows() if r["kind"]=="Shader")
                    try:
                        s=await req("setShader",**key(sr),shader=kw_shader)
                        assert s["shader"]==kw_shader
                        keyword_rows=[r for r in await all_rows() if r["kind"]=="KeywordProperty"]
                        assert keyword_rows,(kw_shader,keyword_rows)
                        kr=keyword_rows[0]; kk=key(kr)
                        orig=await req("readProperty",**kk)
                        try:
                            v=not orig["value"]
                            updated=await req("setProperty",**kk,value=v)
                            assert updated["value"] is v and updated["saved"] is v,updated
                            assert (await req("readProperty",**kk))["value"] is v
                            passed("native_keyword_set_live_and_saved",shader=kw_shader,property=kr["name"],value=v)
                        finally:
                            restored=await req("resetProperty",**kk)
                            assert restored["value"] is orig["value"] and not restored["overridden"],restored
                            passed("native_keyword_reset",shader=kw_shader,property=kr["name"])
                    finally:
                        sr=next(r for r in await all_rows() if r["kind"]=="Shader")
                        restored=await req("resetShader",**key(sr))
                        assert restored["shader"]==original_shader and not restored["overridden"],restored
                        passed("native_keyword_shader_restore")
                else:
                    print(json.dumps({"fixtureUnavailable":"KeywordProperty: no preferred loaded shader with metadata"}),flush=True)
            await req("close")
            await req("rows",objectId=oid,expect="window_closed")
            passed("native_editor_close")
        finally:
            await req("close")
            deleted=await raw(dict(type="delete",id=oid))
            assert deleted["type"]=="success",deleted
            assert (await raw(dict(type="tree")))["data"]==tree["data"]
            passed("material_fixture_cleanup")

if __name__=="__main__":
    asyncio.run(main())
