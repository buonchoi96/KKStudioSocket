"""Native tab routing, exact selection, folder rename and tree state."""
import asyncio,json
import websockets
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
        d=await req("discover");assert next(x for x in d if x["id"]=="nativeWorkspace")["available"],d
        before=await req("menu")
        assert (await raw(type="tree"))["data"]==[]
        ids=[]
        try:
            for name in ("add","manipulate","sound","system","none"):
                s=await req("setTab",option=name)
                assert s["tab"]==name and [t["name"] for t in s["tabs"] if t["active"]]==([] if name=="none" else [name]),s
                assert await req("setTab",option=name)==s
                passed("native_root_tab",tab=name)
            await req("setTab",option="unknown",expect="invalid_value")
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;ids.append(r["objectId"])
            a,b=ids;await asyncio.sleep(.2)
            await req("select",objectIds=[a,a],expect="invalid_value")
            s=await req("select",objectIds=[a,b]);assert set(s["objectIds"])=={a,b} and set(s["guideIds"])=={a,b},s
            await req("clearSelection",objectIds=[a],expect="selection_mismatch")
            assert (await req("readNode",objectId=a))["selected"] and (await req("readNode",objectId=b))["selected"]
            s=await req("clearSelection",objectIds=[a,b]);assert not s["objectIds"] and not s["guideIds"],s
            passed("native_workspace_multi_selection")
            for visible in (False,True):
                s=await req("setVisible",objectId=a,value=visible)
                assert s["visible"]==visible and s["itemVisible"]==visible and s["rendererCount"]>0 and s["enabledRenderers"]==(s["rendererCount"] if visible else 0),s
                assert (await req("readNode",objectId=b))["enabledRenderers"]>0
            passed("native_leaf_visibility")
            r=await raw(type="add",command="folder",name="Socket Tree Folder");assert r["type"]=="success",r;f=r["objectId"];ids.append(f)
            await asyncio.sleep(.2)
            s=await req("renameFolder",objectId=f,name="Socket Renamed Folder")
            assert s["folderName"]==s["name"]=="Socket Renamed Folder",s
            assert (await raw(type="tree",id=f))["data"][0]["name"]==s["name"]
            passed("native_folder_rename")
        finally:
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await req("setTab",option=before["tab"])
            assert (await req("menu"))==before and (await raw(type="tree"))["data"]==[]
            passed("native_workspace_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
