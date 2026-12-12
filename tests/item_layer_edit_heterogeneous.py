"""Qualify native multi-layer selection with two exact ordinary stock identities."""
import asyncio,hashlib,json,os,pathlib,stat
import websockets

async def main():
    game=pathlib.Path(os.environ["KKSTUDIOSOCKET_ORDINARY_ITEM_GAME_PATH"]).resolve(strict=True)
    bundle=game/"abdata"/"studio"/"00.unity3d"
    assert bundle.is_file() and bundle.resolve(strict=True).is_relative_to(game)
    assert all(not(p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT) for p in (game/"abdata",bundle.parent,bundle))
    with bundle.open("rb") as stream:
        digest=hashlib.file_digest(stream,"sha256").hexdigest().upper()
    assert digest=="0CE72A22281A46ECCDD8D50BED248C830BFE8042CE7D4CE29A5FD736E8E9CCE0",digest
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p));r=json.loads(await asyncio.wait_for(ws.recv(),25))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def layer(action,**p):return await raw(type="ui",adapter="itemLayerEdit",action=action,**p)
        async def add(action,**p):return await raw(type="ui",adapter="nativeAdd",action=action,**p)
        async def workspace(action,**p):return await raw(type="ui",adapter="nativeWorkspace",action=action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        root=await workspace("menu")
        ids=[]
        original={}
        async def create(g,gn,c,cn,i,name,asset):
            await workspace("setTab",option="add")
            panels=await add("panels")
            row=next(x for x in panels["panels"] if x["id"]=="item")
            assert row["enabled"] and row["bindingVerified"],row
            await add("setPanel",row=panels["selected"],number=row["row"])
            groups=await add("groups",limit=200)
            assert any(x["id"]==g and x["name"]==gn and x["enabled"] for x in groups["items"]),groups
            await add("selectGroup",row=g,name=gn,number=groups["selected"],limit=200)
            categories=await add("categories",limit=200)
            assert any(x["id"]==c and x["name"]==cn and x["enabled"] for x in categories["page"]["items"]),categories
            await add("selectCategory",row=c,name=cn,number=categories["page"]["selected"],parentId=g,limit=200)
            page=await add("items",option="provenance",search=name,limit=30)
            assert [x for x in page["items"] if x["id"]==i]==[dict(id=i,name=name,enabled=True,manifest="studio00",bundlePath="studio/00.unity3d",fileName=asset)],page
            r=await add("addItem",row=i,name=name,parentId=g,number=c,value=True,objectIds=list(ids))
            oid=r["objectId"];ids.append(oid)
            assert r["type"]=="OCIItem" and (r["group"],r["category"],r["catalogId"])==(g,c,i),r
            identity=await workspace("readStockIdentity",objectId=oid)
            assert identity==dict(objectId=oid,group=g,category=c,catalogId=i,manifest="studio00",bundlePath="studio/00.unity3d",fileName=asset),identity
            return oid
        async def exact_rows(targets,expected):
            rows=(await layer("readItems",objectIds=targets))["items"]
            assert [x["objectId"] for x in rows]==targets,rows
            for x,e in zip(rows,expected):
                assert x["layer"]==e and x["writable"] and x["activeNodes"]>0 and x["layers"]==[dict(layer=e,count=x["activeNodes"])],x
            return rows
        try:
            a=await create(1,"Base",6,"Ground",656,"Stone Floor 1","o_koi_stu_yuka_00_01")
            b=await create(2,"Furniture",12,"Desk",58,"Rectangular Table","p_koi_stu_table00_00")
            c=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"];ids.append(c)
            await asyncio.sleep(.3)
            for oid in ids:
                original[oid]=await layer("readItem",objectId=oid)
                assert original[oid]["writable"] and original[oid]["layer"] in (10,11),original[oid]
            before=[original[x]["layer"] for x in (a,b)]
            await exact_rows([a,b],before)
            passed("native_heterogeneous_identity_and_read",before=before,bundleSHA256=digest)
            await layer("selectItems",objectIds=[a,b])
            await layer("setLayers",objectIds=[a,c],number=11,expect="selection_mismatch")
            await exact_rows([a,b],before)
            passed("native_heterogeneous_selection_guard")
            target=21-before[0]
            await layer("setLayers",objectIds=[a,b],number=target)
            rows=await exact_rows([a,b],[target,target])
            assert rows[0].get("defaultLayer")==before[0] and rows[1].get("defaultLayer",before[1])==before[1],rows
            assert await layer("readItem",objectId=c)==original[c]
            passed("native_heterogeneous_explicit_set",items=rows)
            await layer("toggleLayers",objectIds=[a,b])
            await exact_rows([a,b],[21-target,21-target])
            passed("native_heterogeneous_toggle")
            await layer("select",objectId=a)
            await layer("setLayer",objectId=a,number=target)
            await layer("selectItems",objectIds=[a,b])
            await layer("toggleLayers",objectIds=[a,b],expect="mixed_layers")
            await exact_rows([a,b],[target,21-target])
            passed("native_heterogeneous_mixed_guard")
            await layer("setLayers",objectIds=[a,b],number=target)
            await exact_rows([a,b],[target,target])
            passed("native_heterogeneous_mixed_normalization")
            for oid in (a,b):
                await layer("select",objectId=oid)
                await layer("setLayer",objectId=oid,number=original[oid]["layer"])
            rows=await exact_rows([a,b],before)
            assert all(not x["overridden"] for x in rows),rows
            assert await layer("readItem",objectId=c)==original[c]
            passed("native_heterogeneous_baselines_restored",items=rows)
        finally:
            for oid in reversed(ids):
                await raw(type="delete",id=oid)
            assert await raw(type="tree")==[]
            await workspace("setTab",option=root["tab"])
            passed("native_heterogeneous_cleanup")

if __name__=="__main__":asyncio.run(main())
