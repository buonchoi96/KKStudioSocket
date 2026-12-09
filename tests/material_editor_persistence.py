"""Native save/load and Material Editor persistence on a disposable stock cube."""
import asyncio
import base64
import json
import math
import struct
import zlib
import websockets

def png(w,h):
    def chunk(k,d):
        return struct.pack(">I",len(d))+k+d+struct.pack(">I",zlib.crc32(k+d)&0xffffffff)
    return b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,6,0,0,0))+chunk(b"IDAT",zlib.compress(b"".join(b"\0"+bytes([40,150,220,255])*w for _ in range(h))))+chunk(b"IEND",b"")

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def ui(action,adapter="materialEditor",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        async def fixture(action,**p):
            return await ui(action,adapter="sceneFixture",**p)
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def only_cube():
            tree=await raw(type="tree")
            assert tree["type"]=="success" and len(tree["data"])==1,tree
            obj=tree["data"][0]["objectInfo"]
            assert obj["itemDetail"]["group"]==0 and obj["itemDetail"]["category"]==0 and obj["itemDetail"]["itemId"]==1,obj
            return obj["id"]
        async def open_rows():
            await ui("open",objectId=oid)
            await ui("search",objectId=oid,search="")
            return (await ui("rows",objectId=oid,limit=200))["items"]
        def key(kind,name=None):
            r=next(r for r in rows if r["kind"]==kind and (name is None or r["name"]==name))
            return dict(objectId=oid,row=r["row"],option=kind,name=r["name"],material=r.get("material"),renderer=r.get("renderer"))
        async def reload(slot):
            nonlocal oid,rows
            await ui("close")
            result=await fixture("load",objectId=oid,option=slot)
            assert result["objectCount"]==1,result
            await asyncio.sleep(1.5) # KKAPI scene controllers can defer native application by frames
            oid=await only_cube()
            rows=await open_rows()
        assert (await raw(type="tree"))["data"]==[]
        state=await fixture("state")
        assert state["objectCount"]==0 and state["slots"]==[],state
        await fixture("save",objectId=999,expect="fixture_mismatch")
        created=await raw(type="add",command="item",group=0,category=0,itemId=1)
        assert created["type"]=="success",created
        oid=created["objectId"]
        try:
            rows=await open_rows()
            alpha=key("FloatProperty","alpha")
            color=key("ColorProperty")
            texture=key("TextureProperty","ColorMask")
            original_alpha=await ui("readProperty",**alpha)
            original_color=await ui("readProperty",**color)
            original_texture=await ui("readTexture",**texture)
            assert not original_texture["overridden"],original_texture
            print(json.dumps({"originalTexture":original_texture,"alpha":alpha,"color":color}),flush=True)
            await fixture("load",objectId=oid,option="../scene.png",expect="unknown_fixture")
            await fixture("save",objectId=oid+100000,expect="fixture_mismatch")
            passed("fixture_validation")
            await ui("setProperty",**alpha,number=.37)
            await ui("setProperty",**color,vector=[.2,.4,.6,1])
            await ui("importTexturePng",**texture,pngBase64=base64.b64encode(png(16,8)).decode())
            await ui("close")
            snapshot=await fixture("save",objectId=oid)
            assert len(snapshot["sha256"])==64 and snapshot["bytes"]>1000,snapshot
            passed("native_scene_save",**snapshot)
            await reload(snapshot["slot"])
            passed("native_scene_load",objectId=oid)
            live=await ui("readProperty",**key("FloatProperty","alpha"))
            assert live["overridden"] and math.isclose(live["value"],.37,abs_tol=.0002) and math.isclose(live["saved"],.37,abs_tol=.0002),live
            passed("serialized_float",readback=live)
            live=await ui("readProperty",**key("ColorProperty",color["name"]))
            assert live["overridden"] and all(math.isclose(x,y,abs_tol=.0002) for x,y in zip(live["value"],[.2,.4,.6,1])) and all(math.isclose(x,y,abs_tol=.0002) for x,y in zip(live["saved"],live["value"])),live
            passed("serialized_color",readback=live)
            live=await ui("readTexture",**key("TextureProperty","ColorMask"))
            assert live["overridden"] and live["saved"]==live["texture"] and live["texture"]["width"]==16 and live["texture"]["height"]==8,live
            passed("serialized_texture",readback=live)
            reset=await ui("resetTexture",**key("TextureProperty","ColorMask"))
            assert not reset["overridden"] and reset["reloadRequired"],reset
            await ui("resetProperty",**key("FloatProperty","alpha"))
            await ui("resetProperty",**key("ColorProperty",color["name"]))
            await ui("close")
            reset_save=await fixture("save",objectId=oid)
            await reload(reset_save["slot"])
            live=await ui("readTexture",**key("TextureProperty","ColorMask"))
            orig=original_texture["texture"]
            assert not live["overridden"] and live["texture"]["width"]==orig["width"] and live["texture"]["height"]==orig["height"],(original_texture,live)
            assert (orig["width"],orig["height"])!=(16,8),(original_texture,live)
            passed("texture_reset_restored_after_reload",original=orig,restored=live)
            for prop,orig in [(key("FloatProperty","alpha"),original_alpha),(key("ColorProperty",color["name"]),original_color)]:
                current=await ui("readProperty",**prop)
                assert not current["overridden"] and current["value"]==orig["value"],(orig,current)
            passed("property_reset_persistence")
        finally:
            await ui("close")
            tree=await raw(type="tree")
            for node in tree["data"]:
                deleted=await raw(type="delete",id=node["objectInfo"]["id"])
                assert deleted["type"]=="success",deleted
            assert (await raw(type="tree"))["data"]==[]
            passed("fixture_scene_cleanup")
if __name__=="__main__":
    asyncio.run(main())
