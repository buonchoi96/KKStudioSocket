"""Verify other ordinary material override types across isolated native scene reloads."""
import asyncio
import json
import math
import websockets

def equal(a,b):
    if isinstance(b,list): return isinstance(a,list) and len(a)==len(b) and all(equal(x,y) for x,y in zip(a,b))
    if isinstance(b,bool): return a is b
    if isinstance(b,(float,int)): return isinstance(a,(float,int)) and math.isclose(a,b,abs_tol=.0003,rel_tol=1e-5)
    return a==b

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def ui(action,adapter="materialEditor",**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            assert r["type"]=="success",r
            return r["data"]
        async def fixture(action,**p): return await ui(action,adapter="sceneFixture",**p)
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert (await raw(type="tree"))["data"]==[]
        created=await raw(type="add",command="item",group=0,category=0,itemId=1)
        assert created["type"]=="success",created
        oid=created["objectId"]
        async def open_rows():
            await ui("open",objectId=oid)
            await ui("search",objectId=oid,search="")
            return (await ui("rows",objectId=oid,limit=200))["items"]
        def key(kind,name=None,category=None):
            r=next(r for r in rows if r["kind"]==kind and (name is None or r["name"]==name))
            k=dict(objectId=oid,row=r["row"],option=kind,name=r["name"],material=r.get("material"),renderer=r.get("renderer"))
            if category: k["category"]=category
            return k
        async def roundtrip():
            nonlocal oid,rows
            await ui("close")
            snapshot=await fixture("save",objectId=oid)
            await fixture("load",objectId=oid,option=snapshot["slot"])
            await asyncio.sleep(1.5)
            tree=(await raw(type="tree"))["data"]
            assert len(tree)==1 and tree[0]["objectInfo"]["itemDetail"]==dict(group=0,category=0,itemId=1),tree
            oid=tree[0]["objectInfo"]["id"]
            rows=await open_rows()
            return snapshot["slot"]
        try:
            rows=await open_rows()
            fixtures=[]
            for kind,category in [("RendererEnabled",None),("RendererReceiveShadows",None),("RendererShadowCastingMode",None),("ShaderRenderQueue",None),("TextureOffsetScale","Offset"),("TextureOffsetScale","Scale")]:
                k=key(kind,category=category)
                before=await ui("readProperty",**k)
                assert not before["overridden"],before
                old=before["value"]
                if isinstance(old,bool): v=not old; arg=dict(value=v)
                elif isinstance(old,list): v=[.25,.75];arg=dict(vector=v)
                else: v=2450 if kind=="ShaderRenderQueue" else (int(old)+1)%4;arg=dict(number=v)
                assert not equal(old,v),(kind,old,v)
                changed=await ui("setProperty",**k,**arg)
                assert changed["overridden"] and equal(changed["value"],v),changed
                fixtures.append((kind,k["name"],category,old,v,changed["saved"]))
            slot=await roundtrip()
            for kind,name,category,old,v,saved in fixtures:
                live=await ui("readProperty",**key(kind,name,category))
                assert live["overridden"] and equal(live["value"],v) and equal(live["saved"],saved),(kind,live,saved)
                passed("serialized_extended_property",kind=kind,category=category,value=live["value"],slot=slot)
            for kind,name,category,old,v,saved in fixtures:
                await ui("resetProperty",**key(kind,name,category))
            slot=await roundtrip()
            for kind,name,category,old,v,saved in fixtures:
                live=await ui("readProperty",**key(kind,name,category))
                assert not live["overridden"] and equal(live["value"],old),(kind,live,old)
                passed("serialized_extended_property_reset",kind=kind,category=category,value=live["value"],slot=slot)
            before=await ui("readShader",**key("Shader"))
            alt="Shader Forge/main_item_studio"
            assert before["shader"]!=alt
            s=await ui("setShader",**key("Shader"),shader=alt)
            assert s["shader"]==alt and s["overridden"],s
            slot=await roundtrip()
            live=await ui("readShader",**key("Shader"))
            assert live["shader"]==alt and live["saved"]==alt and live["overridden"],live
            passed("serialized_shader",shader=alt,slot=slot)
            await ui("resetShader",**key("Shader"))
            slot=await roundtrip()
            live=await ui("readShader",**key("Shader"))
            assert live["shader"]==before["shader"] and not live["overridden"],(before,live)
            passed("serialized_shader_reset",shader=live["shader"],slot=slot)
        finally:
            await ui("close")
            tree=(await raw(type="tree"))["data"]
            for node in tree:
                r=await raw(type="delete",id=node["objectInfo"]["id"])
                assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("extended_persistence_fixture_cleanup")
if __name__=="__main__":
    asyncio.run(main())
