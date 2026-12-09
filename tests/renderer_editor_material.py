"""Legacy RendererEditor material controls and native extended save/reload."""
import asyncio,json,math
import websockets
def near(a,b):
    if isinstance(b,list):return isinstance(a,list) and len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))
    return math.isclose(a,b,abs_tol=.001,rel_tol=1e-5)
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="rendererEditor",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        initial=await req("state")
        assert (await raw(type="tree"))["data"]==[]
        oid=None
        async def select(oid):
            await req("open",objectId=oid)
            await req("setFilter",objectId=oid,search="")
            for option in ("onlyActive","onlyDirty"):await req("setFilterFlag",objectId=oid,option=option,value=False)
            rr=(await req("targets",objectId=oid,limit=200))["items"]
            assert len(rr)==1,rr
            row=rr[0];key=dict(objectId=oid,row=row["row"],itemKey=str(row["id"]),name=row["name"])
            await req("selectTarget",**key)
            await req("setMaterialFilter",**key,search="")
            mats=(await req("materials",**key))["items"]
            assert len(mats)==1,mats
            mat=mats[0]
            selection=await req("selectMaterial",**key,category=str(mat["index"]),material=mat["name"])
            assert selection["selected"],selection
            return key,dict(key,category=str(selection["index"]),material=selection["name"])
        async def props(mkey):
            rr=await req("materialProperties",**mkey,limit=200)
            return {r["name"]:r for r in rr["items"]}
        async def reload(oid):
            await req("close")
            slot=await req("save",adapter="sceneFixture",objectId=oid)
            result=await req("load",adapter="sceneFixture",objectId=oid,option=slot["slot"])
            assert result["objectCount"]==1,result
            await asyncio.sleep(1.5)
            tree=(await raw(type="tree"))["data"];assert len(tree)==1
            return tree[0]["objectInfo"]["id"]
        try:
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;oid=r["objectId"]
            await asyncio.sleep(.3)
            key,mkey=await select(oid)
            await req("setMaterialFilter",**key,search="unlikely-no-match")
            assert (await req("materials",**key))["total"]==0
            await req("setMaterialFilter",**key,search="")
            await req("clearMaterialSelection",**key)
            await req("materialProperties",**mkey,expect="selection_mismatch")
            sel=await req("selectMaterial",**mkey)
            mkey=dict(key,category=str(sel["index"]),material=sel["name"])
            p=await props(mkey)
            assert all(n in p for n in ("RenderQueue","_alpha","_Color","_AnotherRamp")),p
            passed("renderer_material_native_filter_selection_registry",propertyCount=len(p))
            # Shader search must be independent of target name and material-name filtering.
            shader=(await req("selectMaterial",**mkey))["shader"]
            await req("setFilterFlag",objectId=oid,option="includeMaterials",value=False)
            await req("setFilterFlag",objectId=oid,option="includeShaders",value=False)
            await req("setFilter",objectId=oid,search=shader)
            assert (await req("targets",objectId=oid))["total"]==0,shader
            await req("setFilterFlag",objectId=oid,option="includeShaders",value=True)
            matched=(await req("targets",objectId=oid))["items"]
            assert len(matched)==1 and str(matched[0]["id"])==key["itemKey"],matched
            await req("setFilter",objectId=oid,search="")
            passed("renderer_positive_shader_search",shader=shader)
            original={n:p[n]["value"] for n in ("RenderQueue","_alpha","_Color","_AnotherRamp")}
            # Exercise one real property per available native type. Missing types stay unverified.
            typed=[]
            for kind in ("Boolean","Enum","Vector4"):
                candidates=[r for r in p.values() if r["kind"]==kind and r["writable"]]
                if kind=="Enum":
                    candidates=[r for r in candidates if len(r.get("choices") or [])>1 and r["value"] in [c["value"] for c in r["choices"]]]
                if not candidates:
                    print(json.dumps(dict(test="typed_fixture_availability",kind=kind,status="NOT_AVAILABLE")),flush=True)
                    continue
                row=candidates[0];name=row["name"];old=row["value"]
                original[name]=old
                if kind=="Boolean":
                    want=not old;payload=dict(value=want)
                    await req("setMaterialProperty",**mkey,option=kind,shader=name,expect="invalid_value")
                elif kind=="Enum":
                    want=next(c["value"] for c in row["choices"] if c["value"]!=old);payload=dict(number=want)
                    await req("setMaterialProperty",**mkey,option=kind,shader=name,number=2147483647,expect="invalid_value")
                else:
                    want=[.2,.4,.6,.8];payload=dict(vector=want)
                    if near(old,want):want=[.3,.5,.7,.9];payload=dict(vector=want)
                    await req("setMaterialProperty",**mkey,option=kind,shader=name,vector=[1,2,3],expect="invalid_value")
                typed.append((kind,name,payload,want))
            assert any(t[0]=="Boolean" for t in typed),p
            await req("setMaterialProperty",**mkey,option="Float",shader="_alpha",number=2,expect="invalid_value")
            await req("setMaterialProperty",**mkey,option="Float",shader="Nonexistent",number=.2,expect="property_not_found")
            tests=[
                ("RenderQueue","RenderQueue",dict(number=2450),2450),
                ("Float","_alpha",dict(number=.37),.37),
                ("Color","_Color",dict(vector=[.2,.4,.6,1]),[.2,.4,.6,1]),
                ("TextureOffset","_AnotherRamp",dict(vector=[.25,.75]),[.25,.75]),
                ("TextureScale","_AnotherRamp",dict(vector=[1.5,2]),[1.5,2])]
            assert any(t[0]=="Vector4" for t in typed),p
            tests.extend(typed)
            for kind,name,payload,want in tests:
                data=await req("setMaterialProperty",**mkey,option=kind,shader=name,**payload)
                assert data["material"]["dirty"],data
                value=(await props(mkey))[name]["value"]
                if kind.startswith("Texture"):value=value["offset" if kind=="TextureOffset" else "scale"]
                assert near(value,want),(name,value,want)
                passed("renderer_material_native_property",kind=kind,name=name,value=value)
            # Native appearance overrides use the legacy plugin's own save records.
            appearance=await req("materialAppearance",**mkey)
            assert not appearance["renderTypeOverridden"] and not appearance["enabledOverrides"] and not appearance["disabledOverrides"],appearance
            base_tag=appearance["renderType"]
            base_keywords=appearance["keywords"]
            tag="TransparentCutout" if base_tag!="TransparentCutout" else "Opaque"
            keyword="KKSTUDIOSOCKET_FIXTURE_FLAG"
            assert keyword not in base_keywords
            await req("setRenderType",**mkey,option="invalid tag",expect="invalid_value")
            await req("setKeyword",**mkey,shader="invalid keyword",value=True,expect="invalid_value")
            await req("setKeyword",**mkey,shader=keyword,expect="invalid_value")
            s=await req("setRenderType",**mkey,option=tag)
            assert s["renderType"]==tag and s["renderTypeOverridden"] and s["originalRenderType"]==base_tag,s
            assert (await req("materialAppearance",**mkey))["renderType"]==tag
            passed("renderer_native_render_type",original=base_tag,value=tag)
            s=await req("setKeyword",**mkey,shader=keyword,value=True)
            assert keyword in s["keywords"] and s["enabledOverrides"]==[keyword],s
            assert (await req("setKeyword",**mkey,shader=keyword,value=True))==s
            s=await req("setKeyword",**mkey,shader=keyword,value=False)
            assert s["keywords"]==base_keywords and not s["enabledOverrides"] and not s["disabledOverrides"],s
            s=await req("setKeyword",**mkey,shader=keyword,value=True)
            passed("renderer_native_keyword_add_remove",keyword=keyword)
            removed=base_keywords[0] if base_keywords else None
            if removed:
                s=await req("setKeyword",**mkey,shader=removed,value=False)
                assert removed not in s["keywords"] and s["disabledOverrides"]==[removed],s
                passed("renderer_native_original_keyword_disable",keyword=removed)
            else:
                print(json.dumps(dict(test="original_keyword_fixture_availability",status="NOT_AVAILABLE")),flush=True)
            wanted_keywords=sorted((set(base_keywords)|{keyword})-({removed} if removed else set()))
            assert (await req("materialAppearance",**mkey))["keywords"]==wanted_keywords
            # Native save serializes renderer and material overrides in the same target record.
            oid=await reload(oid)
            key,mkey=await select(oid)
            p=await props(mkey)
            for kind,name,_,want in tests:
                value=p[name]["value"]
                if kind.startswith("Texture"):value=value["offset" if kind=="TextureOffset" else "scale"]
                assert near(value,want),(kind,value,want)
            live_appearance=await req("materialAppearance",**mkey)
            assert live_appearance["renderType"]==tag and live_appearance["renderTypeOverridden"],live_appearance
            assert live_appearance["keywords"]==wanted_keywords and live_appearance["enabledOverrides"]==[keyword],live_appearance
            assert live_appearance["disabledOverrides"]==([removed] if removed else []),live_appearance
            passed("renderer_native_appearance_persistence",state=live_appearance)
            s=await req("resetRenderType",**mkey)
            assert s["renderType"]==base_tag and not s["renderTypeOverridden"] and s["materialDirty"] and s["keywords"]==wanted_keywords,s
            passed("renderer_native_render_type_reset",state=s)
            s=await req("resetKeywords",**mkey)
            assert s["keywords"]==base_keywords and not s["enabledOverrides"] and not s["disabledOverrides"] and s["materialDirty"],s
            assert near((await props(mkey))["_alpha"]["value"],.37)
            passed("renderer_native_keyword_reset",state=s)
            passed("renderer_material_native_persistence")
            await req("resetMaterial",**mkey)
            p=await props(mkey)
            for name,v in original.items():
                got=p[name]["value"]
                if isinstance(v,dict):
                    assert near(got["offset"],v["offset"]) and near(got["scale"],v["scale"]),(got,v)
                else:assert near(got,v),(name,got,v)
            passed("renderer_material_native_reset")
            await req("resetTarget",**key)
            baseline=await req("readTarget",**key)
            assert not baseline["dirty"],baseline
            target_fields=("enabled","receiveShadows","shadowCastingMode","reflectionProbeUsage")
            desired=dict(enabled=False,receiveShadows=not baseline["receiveShadows"],
                         shadowCastingMode=1 if baseline["shadowCastingMode"]!=1 else 2,
                         reflectionProbeUsage=0 if baseline["reflectionProbeUsage"]!=0 else 1)
            for field,want in desired.items():
                s=await req("setTarget",**key,option=field,**(dict(value=want) if isinstance(want,bool) else dict(number=want)))
                assert s[field]==want and s["dirty"],(field,s,want)
            oid=await reload(oid)
            key,mkey=await select(oid)
            live=await req("readTarget",**key)
            assert live["dirty"] and all(live[k]==desired[k] for k in target_fields),(live,desired)
            assert not (await req("selectMaterial",**mkey))["dirty"]
            passed("renderer_only_native_persistence",baseline={k:baseline[k] for k in target_fields},live={k:live[k] for k in target_fields})
            await req("resetTarget",**key)
            oid=await reload(oid)
            key,mkey=await select(oid)
            p=await props(mkey)
            live=await req("readTarget",**key)
            assert not live["dirty"] and all(live[k]==baseline[k] for k in target_fields),(live,baseline)
            passed("renderer_only_native_reset_persistence",live={k:live[k] for k in target_fields})
            for name,v in original.items():
                got=p[name]["value"]
                if isinstance(v,dict):assert near(got["offset"],v["offset"]) and near(got["scale"],v["scale"]),(got,v)
                else:assert near(got,v),(name,got,v)
            assert not (await req("readTarget",**key))["dirty"]
            live_appearance=await req("materialAppearance",**mkey)
            assert live_appearance["renderType"]==base_tag and live_appearance["keywords"]==base_keywords,live_appearance
            assert not live_appearance["renderTypeOverridden"] and not live_appearance["enabledOverrides"] and not live_appearance["disabledOverrides"] and not live_appearance["materialDirty"],live_appearance
            passed("renderer_native_appearance_reset_persistence",state=live_appearance)
            passed("renderer_material_native_reset_persistence")
        finally:
            if oid is not None:
                await req("open",objectId=oid)
                await req("setFilter",objectId=oid,search="")
                rr=(await req("targets",objectId=oid,limit=200))["items"]
                if rr:
                    row=rr[0];key=dict(objectId=oid,row=row["row"],itemKey=str(row["id"]),name=row["name"])
                    await req("selectTarget",**key)
                    await req("setMaterialFilter",**key,search=initial["materialSearch"])
                await req("clearSelection",objectId=oid)
                await req("setFilter",objectId=oid,search=initial["search"])
                for flag in ("includeMaterials","includeShaders"):await req("setFilterFlag",objectId=oid,option=flag,value=initial[flag])
            if not initial["open"]:await req("close")
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"]);assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("renderer_material_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
