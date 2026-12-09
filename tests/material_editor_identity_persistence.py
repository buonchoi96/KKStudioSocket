"""Native clone and material rename persistence with two explicitly identified stock cubes."""
import asyncio,json,math,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="materialEditor",**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def near(a,b):
            if isinstance(b,list): return isinstance(a,list) and len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))
            return math.isclose(a,b,abs_tol=.0003)
        async def rows(oid):
            await req("open",objectId=oid)
            await req("search",objectId=oid,search="")
            return (await req("rows",objectId=oid,limit=200))["items"]
        def key(oid,r):
            return dict(objectId=oid,row=r["row"],option=r["kind"],name=r["name"],material=r.get("material"),renderer=r.get("renderer"))
        async def find(oid,kind,name=None,material=None):
            rr=await rows(oid)
            return next(r for r in rr if r["kind"]==kind and (name is None or r["name"]==name) and (material is None or r.get("material")==material))
        async def rename(oid,old,new):
            r=await find(oid,"Material",material=old)
            await req("openRename",**key(oid,r))
            rs=await req("renameRenderers",objectId=oid)
            assert rs["total"]==1,rs
            renderer=rs["items"][0]["name"]
            await req("renameSelectRenderer",objectId=oid,name=renderer,value=True)
            await req("renameText",objectId=oid,search=new)
            return await req("renameApply",objectId=oid,material=old,renderer=renderer)
        async def reload(a,b):
            await req("close")
            snap=await req("save",adapter="sceneFixture",parentId=a,objectId=b)
            result=await req("load",adapter="sceneFixture",parentId=a,objectId=b,option=snap["slot"])
            assert result["objectCount"]==2,result
            await asyncio.sleep(1.5)
            tree=(await raw(type="tree"))["data"]
            assert len(tree)==2,tree
            bypos={round(n["objectInfo"]["transform"]["pos"][0]):n["objectInfo"]["id"] for n in tree}
            assert set(bypos)=={-2,2},bypos
            return bypos[-2],bypos[2]
        assert (await raw(type="tree"))["data"]==[]
        ids=[]
        try:
            for x in [-2,2]:
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                oid=r["objectId"];ids.append(oid)
                r=await raw(type="update",command="transform",id=oid,pos=[x,0,0]);assert r["type"]=="success",r
            a,b=ids
            mr=await find(a,"Material")
            original=mr["material"]
            af=await find(a,"FloatProperty","alpha",original)
            ac=await find(a,"ColorProperty","Color",original)
            await req("setProperty",**key(a,af),number=.42)
            await req("setProperty",**key(a,ac),vector=[.2,.4,.6,1])
            mr=await find(a,"Material",material=original)
            clone=(await req("duplicateMaterial",**key(a,mr)))["copy"]
            assert clone.startswith(original+".MECopy"),clone
            original_b=(await find(b,"Material"))["material"]
            renamed="KKSocketPersistRename"
            result=await rename(b,original_b,renamed)
            assert result["material"]==renamed and result["saved"]==renamed,result
            a,b=await reload(a,b)
            cf=await find(a,"FloatProperty","alpha",clone)
            cc=await find(a,"ColorProperty","Color",clone)
            rf=await req("readProperty",**key(a,cf))
            rc=await req("readProperty",**key(a,cc))
            assert rf["overridden"] and near(rf["value"],.42) and near(rf["saved"],.42),rf
            assert rc["overridden"] and near(rc["value"],[.2,.4,.6,1]) and near(rc["saved"],[.2,.4,.6,1]),rc
            passed("native_material_clone_persistence",name=clone)
            br=await rows(b)
            assert any(r.get("material")==renamed for r in br) and not any(r.get("material")==original_b for r in br),br
            passed("native_material_rename_persistence",name=renamed)
            cr=await find(a,"Material",material=clone)
            result=await req("removeMaterialCopy",**key(a,cr))
            assert clone not in result["materials"] and original in result["materials"],result
            result=await rename(b,renamed,original_b)
            assert result["material"]==original_b and result["saved"]=="",result
            a,b=await reload(a,b)
            ar=await rows(a);br=await rows(b)
            assert not any(r.get("material")==clone for r in ar) and any(r.get("material")==original for r in ar)
            assert not any(r.get("material")==renamed for r in br) and any(r.get("material")==original_b for r in br)
            passed("native_material_clone_removal_and_rename_reset_persistence")
        finally:
            await req("close")
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"])
                assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("identity_persistence_fixture_cleanup")
if __name__=="__main__": asyncio.run(main())
