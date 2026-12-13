"""Native Material Editor shader and texture-transform clipboard on two disposable cubes."""
import asyncio
import base64
import hashlib
import struct
import zlib
import json
import math
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            assert r["type"]=="success",r
            return r
        async def req(action,**p):
            return (await raw(type="ui",adapter="materialEditor",action=action,**p))["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def near(a,b):
            if isinstance(b,list):return len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))
            return math.isclose(a,b,abs_tol=.0002,rel_tol=1e-5)
        async def rows(oid):
            await req("search",objectId=oid,search="")
            out=[]
            offset=0
            while True:
                r=await req("rows",objectId=oid,offset=offset,limit=200)
                out+=r["items"]
                if r.get("nextOffset") is None:return out
                offset=r["nextOffset"]
        async def find(oid,kind,name=None):
            candidates=[r for r in await rows(oid) if r["kind"]==kind and (name is None or r.get("name")==name)]
            assert candidates,(kind,name)
            if name is not None or kind in ("Material","Shader","ShaderRenderQueue"):
                assert len(candidates)==1,candidates
            return candidates[0]
        def key(oid,r,**extra):
            return dict(objectId=oid,row=r["row"],option=r["kind"],name=r.get("name"),material=r.get("material"),renderer=r.get("renderer"),**extra)
        async def open_item(oid):
            await req("open",objectId=oid)
            await req("search",objectId=oid,search="")
        assert (await raw(type="tree"))["data"]==[]
        ids=[]
        try:
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                ids.append(r["objectId"])
            source,target=ids
            await open_item(source)
            assert (await req("clipboardState",objectId=source))["empty"]
            sr=await find(source,"Shader")
            base=await req("readShader",**key(source,sr))
            assert not base["overridden"],base
            options=await req("shaderOptions",objectId=source,search="Shader Forge/main_item_studio",limit=200)
            candidates=[r["name"] for r in options["items"] if r["loaded"] and r["name"]=="Shader Forge/main_item_studio" and r["name"]!=base["shader"]]
            assert len(candidates)==1,(base,candidates)
            alternate=candidates[0]
            changed=await req("setShader",**key(source,sr),shader=alternate)
            assert changed["shader"]==changed["saved"]==alternate and changed["overridden"],changed
            queue=await find(source,"ShaderRenderQueue")
            qbase=await req("readProperty",**key(source,queue))
            qvalue=2450 if qbase["value"]!=2450 else 3000
            q=await req("setProperty",**key(source,queue),number=qvalue)
            assert q["value"]==qvalue and q["saved"]==qvalue and q["overridden"],q
            clip=await req("copyEdits",**key(source,await find(source,"Material")))
            assert clip["shaders"]==1 and not clip["empty"],clip
            await open_item(target)
            assert not (await req("readShader",**key(target,await find(target,"Shader"))))["overridden"]
            await req("pasteEdits",**key(target,await find(target,"Material")))
            live=await req("readShader",**key(target,await find(target,"Shader")))
            queue_live=await req("readProperty",**key(target,await find(target,"ShaderRenderQueue")))
            assert live["shader"]==live["saved"]==alternate and live["overridden"] and live["renderQueue"]==qvalue,live
            assert queue_live["value"]==queue_live["saved"]==qvalue and queue_live["overridden"],queue_live
            passed("material_clipboard_shader_and_queue",clipboard=clip,shader=live,queue=queue_live)
            for oid in ids:
                await open_item(oid)
                await req("resetProperty",**key(oid,await find(oid,"ShaderRenderQueue")))
                restored=await req("resetShader",**key(oid,await find(oid,"Shader")))
                assert restored["shader"]==base["shader"] and not restored["overridden"],restored
            await open_item(source)
            tr=await find(source,"TextureOffsetScale")
            name=tr["name"]
            transform={"Offset":[.125,.375],"Scale":[1.5,2.0]}
            original={}
            for category,value in transform.items():
                k=key(source,await find(source,"TextureOffsetScale",name),category=category)
                original[category]=await req("readProperty",**k)
                assert not original[category]["overridden"] and not near(original[category]["value"],value)
                v=await req("setProperty",**k,vector=value)
                assert v["overridden"] and near(v["value"],value) and near(v["saved"],value),v
            clip=await req("copyEdits",**key(source,await find(source,"Material")))
            assert clip["textures"]==1 and clip["shaders"]==0,clip
            await open_item(target)
            for category,value in transform.items():
                v=await req("readProperty",**key(target,await find(target,"TextureOffsetScale",name),category=category))
                assert not v["overridden"] and near(v["value"],original[category]["value"]),v
            await req("pasteEdits",**key(target,await find(target,"Material")))
            evidence={}
            for category,value in transform.items():
                v=await req("readProperty",**key(target,await find(target,"TextureOffsetScale",name),category=category))
                assert v["overridden"] and near(v["value"],value) and near(v["saved"],value),v
                evidence[category]=v
            passed("material_clipboard_texture_transform",clipboard=clip,property=name,values=evidence)
            for oid in ids:
                await open_item(oid)
                for category in transform:
                    v=await req("resetProperty",**key(oid,await find(oid,"TextureOffsetScale",name),category=category))
                    assert not v["overridden"] and near(v["value"],original[category]["value"]),v
            await open_item(target)
            clip=await req("copyEdits",**key(target,await find(target,"Material")))
            assert clip["empty"],clip
            passed("material_clipboard_shader_texture_restore",clipboard=clip)
            # Equal dimensions but different bytes: native dictionary identity must follow the copied image, not size alone.
            def png(rgba):
                def chunk(kind,data):
                    return struct.pack(">I",len(data))+kind+data+struct.pack(">I",zlib.crc32(kind+data)&0xffffffff)
                header=struct.pack(">IIBBBBB",16,8,8,6,0,0,0)
                pixels=b"".join(b"\0"+bytes(rgba)*16 for _ in range(8))
                return b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)+chunk(b"IDAT",zlib.compress(pixels))+chunk(b"IEND",b"")
            payloads=[png([40,150,220,255]),png([220,40,150,255])]
            hashes=[hashlib.sha256(x).hexdigest() for x in payloads]
            assert hashes[0]!=hashes[1]
            async def texture(oid,action,**extra):
                return await req(action,**key(oid,await find(oid,"TextureProperty","ColorMask")),**extra)
            initial_textures={}
            for oid in ids:
                await open_item(oid)
                read=await texture(oid,"readTexture")
                assert not read["overridden"] and read["texture"],read
                initial_textures[oid]=read
            await open_item(target)
            other=await texture(target,"importTexturePng",pngBase64=base64.b64encode(payloads[1]).decode("ascii"))
            assert other["overridden"] and other["texture"]==other["saved"],other
            assert other["texture"]["instanceId"]!=initial_textures[target]["texture"]["instanceId"],other
            result=[]
            for i,payload in enumerate(payloads):
                await open_item(source)
                changed=await texture(source,"importTexturePng",pngBase64=base64.b64encode(payload).decode("ascii"))
                assert changed["overridden"] and changed["texture"]==changed["saved"],changed
                assert changed["texture"]["width"]==16 and changed["texture"]["height"]==8,changed
                if i==0:assert changed["texture"]["instanceId"]!=other["texture"]["instanceId"],changed
                else:assert changed["texture"]==other["texture"],changed
                assert (await texture(source,"readTexture"))["texture"]==changed["texture"]
                clip=await req("copyEdits",**key(source,await find(source,"Material")))
                assert clip["textures"]==1 and clip["shaders"]==clip["floats"]==clip["colors"]==clip["keywords"]==clip["projectors"]==0,clip
                await open_item(target)
                before=await texture(target,"readTexture")
                assert before["texture"]["instanceId"]!=changed["texture"]["instanceId"],(before,changed)
                await req("pasteEdits",**key(target,await find(target,"Material")))
                observed=await texture(target,"readTexture")
                assert observed["overridden"] and observed["texture"]==observed["saved"]==changed["texture"],observed
                result.append(dict(payloadSha256=hashes[i],clipboard=clip,source=changed,targetBefore=before,targetAfter=observed))
            passed("material_clipboard_texture_payload",property="ColorMask",results=result)
            for oid in ids:
                await open_item(oid)
                reset=await texture(oid,"resetTexture")
                assert not reset["overridden"] and reset["reloadRequired"],reset
                assert not (await texture(oid,"readTexture"))["overridden"]
            await open_item(target)
            clip=await req("copyEdits",**key(target,await find(target,"Material")))
            assert clip["empty"],clip
            passed("material_clipboard_texture_payload_reset",clipboard=clip,reloadRequired=True)
        finally:
            await req("close")
            for oid in reversed(ids):await raw(type="delete",id=oid)
            assert (await raw(type="tree"))["data"]==[]
            passed("material_clipboard_extended_cleanup")

if __name__=="__main__":asyncio.run(main())
