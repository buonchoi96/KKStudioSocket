"""Verify StudioCameraTweaks native workspace camera creation and both Boolean settings."""
import asyncio
import configparser
import json
import math
import pathlib
import sys
import time
import websockets

GUID = "StudioCameraTweaks"
NAMES = ("Spawn at current camera position", "Hide newly created camera objects")


async def main():
    path = pathlib.Path(sys.argv[1])
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            r = json.loads(await asyncio.wait_for(ws.recv(), 35))
            assert r["type"] == "success", r
            return r.get("data", r)

        async def ui(adapter, action, **p):
            return await raw(type="ui", adapter=adapter, action=action, **p)

        async def cfg(action, **p):
            return await ui("configurationManager", action, **p)

        async def add(action, **p):
            return await ui("nativeAdd", action, **p)

        async def work(action, **p):
            return await ui("nativeWorkspace", action, **p)

        def key(name):
            return dict(guid=GUID, category="Camera Object", name=name)

        def near(a, b, angle=False):
            return len(a) == len(b) and all(abs((x-y+180)%360-180)<.1 if angle else math.isclose(x,y,abs_tol=.05) for x,y in zip(a,b))

        async def disk(name, value):
            deadline = time.monotonic()+5
            while True:
                c = configparser.ConfigParser(interpolation=None)
                c.read(path, encoding="utf-8-sig")
                if c.has_option("Camera Object",name) and c.getboolean("Camera Object",name) is value:
                    return
                assert time.monotonic()<deadline,(name,value)
                await asyncio.sleep(.1)

        async def set_view(v):
            await raw(type="camera", command="setview", **{k:v[k] for k in ("pos","rot","fov")})
            deadline=time.monotonic()+5
            while True:
                got=await raw(type="camera",command="getview")
                if near(got["pos"],v["pos"]) and near(got["rot"],v["rot"],True) and math.isclose(got["fov"],v["fov"],abs_tol=.05):
                    await asyncio.sleep(.25)
                    return
                assert time.monotonic()<deadline,got
                await asyncio.sleep(.1)

        def passed(test, **p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)

        assert await raw(type="tree")==[]
        original_view=await raw(type="camera",command="getview")
        assert original_view["mode"]=="free"
        wi=await work("menu")
        ci=await cfg("state")
        originals={}
        results=[]
        try:
            await cfg("open")
            await cfg("search",search="Studio Camera Tweaks")
            page=await cfg("settings",guid=GUID,limit=100)
            for name in NAMES:
                found=[r for r in page["items"] if r["category"]=="Camera Object" and r["name"]==name]
                assert len(found)==1 and found[0]["booleanWritable"],page
                originals[name]=(await cfg("getBoolean",**key(name)))["value"]
                await disk(name,originals[name])
            await cfg("close")
            await set_view(dict(pos=[4,5,6],rot=[15,35,0],fov=43))
            for spawn,hide in ((False,False),(True,False),(True,True),(False,True)):
                await cfg("open")
                await cfg("search",search="Studio Camera Tweaks")
                for name,value in zip(NAMES,(spawn,hide)):
                    assert (await cfg("setBoolean",**key(name),value=value))["value"] is value
                    await disk(name,value)
                await cfg("close")
                await work("setTab",option="add")
                before=await add("viewportCameraState")
                rows=await add("directButtons")
                button=next(r for r in rows if r["method"]=="AddCamera" and r["enabled"])
                assert await raw(type="tree")==[]
                created=await add("addDirect",row=button["row"],name=button["name"],option=button["method"],objectIds=[],value=True)
                assert created["type"]=="OCICamera",created
                oid=created["objectId"]
                await asyncio.sleep(.25)
                tree=await raw(type="tree")
                assert len(tree)==1 and tree[0]["objectInfo"]["id"]==oid,tree
                t=tree[0]["objectInfo"]["transform"]
                node=await work("readNode",objectId=oid)
                after=await add("viewportCameraState")
                assert near(before["position"],after["position"]) and near(before["rotation"],after["rotation"],True),(before,after)
                match=near(t["pos"],before["position"]) and near(t["rot"],before["rotation"],True)
                assert match is spawn,(spawn,t,before)
                assert node["visible"] is not (spawn and hide),node
                assert near(created["modelPosition"],t["pos"]),created
                results.append(dict(spawn=spawn,hide=hide,viewport=before,transform=t,visible=node["visible"],objectId=oid))
                await raw(type="delete",id=oid)
                assert await raw(type="tree")==[]
            passed("camera_tweaks_spawn_position",results=results)
            passed("camera_tweaks_hide_conditional",visibility=[x["visible"] for x in results])
        finally:
            if originals:
                await cfg("open")
                await cfg("search",search="Studio Camera Tweaks")
                for name,value in originals.items():
                    assert (await cfg("setBoolean",**key(name),value=value))["value"] is value
                    await disk(name,value)
            for n in reversed(await raw(type="tree")):
                await raw(type="delete",id=n["objectInfo"]["id"])
            await set_view(original_view)
            await work("setTab",option=wi["tab"])
            await cfg("search",search=ci["search"])
            if not ci["open"]:
                await cfg("close")
            assert await raw(type="tree")==[] and await cfg("state")==ci
            passed("camera_tweaks_cleanup",original=originals)


if __name__=="__main__":
    asyncio.run(main())
