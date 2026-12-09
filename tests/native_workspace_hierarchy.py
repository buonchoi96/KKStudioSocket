"""Native tree reparenting and expansion on disposable ordinary objects."""
import asyncio,json,math
import websockets

def near(a,b):return all(math.isclose(x,y,abs_tol=.01) for x,y in zip(a,b))
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="nativeWorkspace",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert (await raw(type="tree"))["data"]==[]
        try:
            f=await raw(type="add",command="folder",name="Socket Parent");assert f["type"]=="success",f;folder=f["objectId"]
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;cube=r["objectId"]
            r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;other=r["objectId"]
            await asyncio.sleep(.3)
            for oid,p in [(folder,[3,4,5]),(cube,[7,8,9]),(other,[-1,-2,-3])]:
                r=await raw(type="update",command="transform",id=oid,pos=p);assert r["type"]=="success",r
            await asyncio.sleep(.2)
            before=await req("readNode",objectId=cube)
            assert near(before["worldPosition"],[7,8,9]),before
            await req("setParent",objectId=cube,parentId=folder,itemKey="wrong",expect="selection_mismatch")
            await req("setParent",objectId=cube,parentId=other,itemKey="root",expect="unsupported_object")
            s=await req("setParent",objectId=cube,parentId=folder,itemKey="root")
            assert s["parentId"]==folder,s
            await asyncio.sleep(.2)
            s=await req("readNode",objectId=cube)
            assert near(s["worldPosition"],before["worldPosition"]),s
            tree=(await raw(type="tree",id=folder))["data"][0]
            assert len(tree["children"])==1 and tree["children"][0]["objectInfo"]["id"]==cube,tree
            passed("native_tree_reparent",node=s)
            for v in (True,False,True):
                s=await req("setExpanded",objectId=folder,value=v)
                assert s["expanded"]==v,s
                await asyncio.sleep(.1)
                assert (await req("readNode",objectId=cube))["active"]==v
            passed("native_tree_expand_collapse")
            await req("setParent",objectId=cube,itemKey="root",expect="selection_mismatch")
            s=await req("setParent",objectId=cube,itemKey=str(folder))
            assert s.get("parentId") is None,s
            await asyncio.sleep(.2)
            assert near((await req("readNode",objectId=cube))["worldPosition"],before["worldPosition"])
            assert (await req("readNode",objectId=folder))["children"]==0
            assert near((await req("readNode",objectId=other))["worldPosition"],[-1,-2,-3])
            passed("native_tree_unparent")
        finally:
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"]);assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("native_tree_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
