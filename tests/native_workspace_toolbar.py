"""Guarded native Workspace toolbar callbacks on disposable stock fixtures."""
import asyncio
import json
import math
import websockets


def near(a,b):
    return len(a)==len(b) and all(math.isclose(x,y,abs_tol=.02) for x,y in zip(a,b))


async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),35))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def work(action,**p):
            return await raw(type="ui",adapter="nativeWorkspace",action=action,**p)
        async def node(oid):return await work("readNode",objectId=oid)
        async def tree():return await raw(type="tree")
        def flatten(rows):
            return [x for n in rows for x in [n]+flatten(n["children"])]
        async def ids():return sorted(n["objectInfo"]["id"] for n in flatten(await tree()))
        async def select(expected):
            await work("select",objectIds=expected)
            state=await work("toolbarState")
            assert state["objectIds"]==expected and sorted(state["guideIds"])==sorted(expected),state
            return state
        async def params(option):
            state=await work("toolbarState")
            b=next(x for x in state["buttons"] if x["option"]==option)
            assert b["bound"] and b["enabled"] and b["supported"],(option,state)
            return dict(option=option,row=b["row"],name=b["name"],selectionIds=state["objectIds"],objectIds=await ids(),value=True)
        async def invoke(option,**kw):
            p=await params(option);p.update(kw)
            return await work("invokeToolbar",**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def settle():await asyncio.sleep(.25)
        async def cleared():
            s=await work("toolbarState")
            assert not s["objectIds"] and not s["guideIds"],s
        async def transform(oid):
            n=next(n for n in flatten(await tree()) if n["objectInfo"]["id"]==oid)
            return n["objectInfo"]["transform"]
        async def same_transform(a,b):
            x,y=await transform(a),await transform(b)
            assert all(near(x[k],y[k]) for k in ("pos","rot","scale")),(x,y)
        async def visibility(target,**kw):
            state=await work("toolbarState")
            v=state["visibility"]
            b=v["reopen"] if target else next(x for x in state["buttons"] if x["option"]=="close")
            assert b["bound"] and v["consistent"],state
            p=dict(row=b["row"],name=b["name"],number=int(v["flag"]),value=target)
            p.update(kw)
            return await work("setToolbarVisible",**p)
        def check_visibility(state,visible):
            v=state["visibility"]
            assert state["visible"]==v["visible"]==v["flag"]==v["canvasEnabled"]==visible,v
            assert v["canvasActive"] and v["consistent"] and v["spriteIndex"]==(0 if visible else 1),v
            if not visible:assert not any(b["enabled"] for b in state["buttons"]),state
        assert await tree()==[]
        initial=await work("menu")
        initial_visible=(await work("toolbarState"))["visible"]
        try:
            state=await work("toolbarState")
            print(json.dumps(dict(test="native_toolbar_inventory",status="OBSERVED",data=state)),flush=True)
            assert {x["option"] for x in state["buttons"]}=={"parent","remove","copy","duplicate","delete","close"}
            assert all(x["bound"] for x in state["buttons"]),state
            if not initial_visible:check_visibility(await visibility(True),True)
            check_visibility(await visibility(False,number=0,expect="selection_mismatch") or await work("toolbarState"),True)
            check_visibility(await visibility(False),False)
            check_visibility(await visibility(False),False)
            await visibility(True,name="stale",expect="selection_mismatch")
            check_visibility(await work("toolbarState"),False)
            check_visibility(await visibility(True),True)
            passed("native_toolbar_visibility_roundtrip")
            folder=(await raw(type="add",command="folder",name="Socket Toolbar Parent"))["objectId"]
            a=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"]
            b=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"]
            sentinel=(await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"]
            for oid,p in [(folder,[3,4,5]),(a,[7,8,9]),(b,[-3,2,1]),(sentinel,[9,3,-4])]:
                await raw(type="update",command="transform",id=oid,pos=p)
            await settle()
            original=await node(a); untouched=await transform(sentinel)
            await select([folder,a])
            await invoke("parent",selectionIds=[a,folder],expect="selection_mismatch")
            await invoke("parent",name="stale",expect="selection_mismatch")
            await invoke("parent",objectIds=[folder,a],expect="selection_mismatch")
            assert (await node(a)).get("parentId") is None
            r=await invoke("parent");assert not r["addedIds"] and not r["removedIds"],r
            await settle();n=await node(a)
            assert n["parentId"]==folder and near(n["worldPosition"],original["worldPosition"]),n
            await cleared();passed("native_toolbar_parent")
            await work("setExpanded",objectId=folder,value=True)
            await select([a])
            r=await invoke("remove");assert not r["addedIds"] and not r["removedIds"],r
            await settle();n=await node(a)
            assert n.get("parentId") is None and near(n["worldPosition"],original["worldPosition"]),n
            state=await work("toolbarState")
            assert not state["objectIds"] and state["guideIds"]==[a],state
            passed("native_toolbar_remove",guideSelectionRetained=True)
            await raw(type="update",command="transform",id=a,pos=[2,5,8],rot=[10,20,30],scale=[1.2,1.4,1.6])
            await settle();source=await transform(a); target_before=await transform(b)
            assert not near(source["scale"],target_before["scale"])
            await select([a,b]);await invoke("copy");await settle()
            copied=await transform(b)
            assert near(copied["pos"],source["pos"]) and near(copied["rot"],source["rot"])
            assert near(copied["scale"],target_before["scale"]) and await transform(a)==source
            assert near((await node(a))["worldPosition"],(await node(b))["worldPosition"])
            state=await work("toolbarState")
            assert not state["objectIds"] and set(state["guideIds"]).issubset({a,b}),state
            passed("native_toolbar_copy",retainedGuideCount=len(state["guideIds"]))
            await select([a]);r=await invoke("duplicate");assert len(r["addedIds"])==1 and not r["removedIds"],r
            clone=r["addedIds"][0];await settle();await same_transform(a,clone)
            assert (await node(clone))["rendererCount"]>0 and near((await node(a))["worldPosition"],(await node(clone))["worldPosition"])
            assert await transform(a)==source;passed("native_toolbar_duplicate",clone=clone)
            await select([clone]);await invoke("delete",value=False,expect="selection_mismatch")
            assert clone in await ids()
            r=await invoke("delete");assert r["removedIds"]==[clone] and not r["addedIds"],r
            await settle();assert clone not in await ids();await cleared()
            assert await transform(sentinel)==untouched;passed("native_toolbar_delete")
        finally:
            for n in reversed(await tree()):await raw(type="delete",id=n["objectInfo"]["id"])
            if (await work("toolbarState"))["visible"]!=initial_visible:check_visibility(await visibility(initial_visible),initial_visible)
            await work("setTab",option=initial["tab"])
            assert await tree()==[]
        passed("native_toolbar_cleanup")


if __name__=="__main__":asyncio.run(main())