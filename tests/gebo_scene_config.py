"""Native GeBo config entries, shortcut serialization and derived camera flags."""
import asyncio,json
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def req(adapter,action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter=adapter,action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),15))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        discover=await req("studioInitialCamera","discover")
        for adapter in ("studioInitialCamera","studioSceneNavigation"):
            assert next(d for d in discover if d["id"]==adapter)["available"],discover
            initial={x["name"]:x for x in await req(adapter,"config")}
            assert len(initial)==(7 if adapter=="studioInitialCamera" else 6),initial
            try:
                for name,x in initial.items():
                    if x["kind"]=="bool":
                        s=await req(adapter,"setConfig",name=name,value=not x["value"])
                        assert next(r for r in s if r["name"]==name)["value"]== (not x["value"]),s
                        if adapter=="studioInitialCamera":
                            values={r["name"]:r["value"] for r in s}
                            v=await req(adapter,"state")
                            assert v["enabled"]==values["Enabled"]
                            assert v["saveInitialCamera"]==(values["Enabled"] and values["SaveInitialCameraConfig"])
                            assert v["createStudioCameraObject"]==(values["Enabled"] and values["CreateStudioCameraObjectConfig"])
                            assert v["preserveDuringAutosave"]==(v["saveInitialCamera"] and values["PreserveCameraDuringAutosaveConfig"]),v
                        await req(adapter,"setConfig",name=name,expect="invalid_value")
                        passed("gebo_config_boolean",adapter=adapter,name=name)
                        s=await req(adapter,"resetConfig",name=name)
                        assert next(r for r in s if r["name"]==name)["value"]==x["defaultValue"]
                        await req(adapter,"setConfig",name=name,value=x["value"])
                    else:
                        chosen="F10 + LeftControl + LeftShift"
                        s=await req(adapter,"setConfig",name=name,option=chosen)
                        actual=next(r for r in s if r["name"]==name)["value"]
                        assert set(k.strip() for k in actual.split("+"))==set(k.strip() for k in chosen.split("+")),s
                        await req(adapter,"setConfig",name=name,option="9999",expect="invalid_value")
                        await req(adapter,"setConfig",name=name,option="F10 + F10",expect="invalid_value")
                        other=next(r for r in s if r["kind"]=="shortcut" and r["name"]!=name)
                        await req(adapter,"setConfig",name=other["name"],option=chosen,expect="shortcut_conflict")
                        passed("gebo_config_shortcut",adapter=adapter,name=name,actual=actual)
                        s=await req(adapter,"resetConfig",name=name)
                        assert next(r for r in s if r["name"]==name)["value"]==x["defaultValue"],s
                        await req(adapter,"setConfig",name=name,option=x["value"])
                await req(adapter,"setConfig",name="arbitrary",value=True,expect="invalid_value")
                passed("gebo_config_fixed_scope",adapter=adapter)
            finally:
                for name,x in initial.items():
                    args={"value":x["value"]} if x["kind"]=="bool" else {"option":x["value"]}
                    await req(adapter,"setConfig",name=name,**args)
                assert {x["name"]:x for x in await req(adapter,"config")}==initial
                passed("gebo_config_restore",adapter=adapter)
if __name__=="__main__":asyncio.run(main())
