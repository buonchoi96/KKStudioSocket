"""Native stock spotlight save/reload, including saved UI values and actual Light state."""
import asyncio,json,math
import websockets
def near(a,b):
    if isinstance(b,list):return len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))
    if isinstance(b,bool):return a==b
    return math.isclose(a,b,abs_tol=.005,rel_tol=1e-5)
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="nativeLighting",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        menu=await req("menu",adapter="nativeWorkspace")
        assert (await raw(type="tree"))["data"]==[]
        oid=None
        try:
            l=await req("create",number=2)
            oid=l["objectId"]
            assert l["kind"]=="Spot",l
            await asyncio.sleep(.2);await req("select",objectId=oid)
            for opt,payload in [
                ("intensity",dict(number=1.42)),("range",dict(number=15.5)),("spotAngle",dict(number=52)),
                ("color",dict(vector=[.15,.3,.65,1])),("enabled",dict(value=False)),
                ("shadow",dict(value=False)),("drawTarget",dict(value=False))]:
                await req("set",objectId=oid,option=opt,**payload)
            before=(await req("state",objectId=oid))["light"]
            expected=before["saved"]
            slot=await req("save",adapter="sceneFixture",objectId=oid)
            result=await req("load",adapter="sceneFixture",objectId=oid,option=slot["slot"])
            assert result["objectCount"]==1,result
            await asyncio.sleep(1.2)
            lights=(await req("lights"))["items"];assert len(lights)==1,lights
            oid=lights[0]["objectId"];l=lights[0]
            for k in ("intensity","range","spotAngle","color","enabled"):
                assert near(l[k],expected[k]) and near(l["saved"][k],expected[k]),(k,l,expected)
            assert l["saved"]["shadow"]==expected["shadow"] and l["shadows"]=="None" and l["saved"]["drawTarget"]==expected["drawTarget"]
            s=await req("select",objectId=oid)
            assert s["panelVisible"],s
            for k in ("intensity","range","spotAngle"):assert near(s["controls"][k]["number"],expected[k]),s
            for k in ("enabled","shadow","drawTarget"):assert s["controls"][k]==expected[k],s
            passed("native_light_properties_persistence",light=l)
            # The same slot cannot be loaded against a different fixture shape.
            r=await raw(type="delete",id=oid);assert r["type"]=="success",r;oid=None
            cube=await raw(type="add",command="item",group=0,category=0,itemId=1);assert cube["type"]=="success",cube
            oid=cube["objectId"]
            await req("load",adapter="sceneFixture",objectId=oid,option=slot["slot"],expect="fixture_mismatch")
            passed("native_light_fixture_shape_guard")
        finally:
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"]);assert r["type"]=="success",r
            await req("setTab",adapter="nativeWorkspace",option=menu["tab"])
            assert (await raw(type="tree"))["data"]==[]
            passed("native_light_persistence_cleanup")
if __name__=="__main__":asyncio.run(main())
