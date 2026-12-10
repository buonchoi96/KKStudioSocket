"""Native stock train map and mob-color property-block verification."""
import asyncio, hashlib, json, pathlib, sys, time, stat
import websockets

FIXTURES={
    38:("Crowded Train","TrainCrowded","map/scene/traincrowded.unity3d","C20B85AF5DC2CF855D78E55AC18FFB2E507C0ED740EDB984620E98502C4BBF6D"),
    39:("Train","Train","map/scene/train.unity3d","7BCCF31443F83D03869EF467A34D384920555B5F303F0407F7D2E90B770E84FA"),
}
def ordinary(p):return p.exists() and not(p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)
def digest(p):
    h=hashlib.sha256()
    with p.open("rb") as f:
        for b in iter(lambda:f.read(1024*1024),b""):h.update(b)
    return h.hexdigest().upper()
def same(a,b):return len(a)==len(b) and all(abs(x-y)<.001 for x,y in zip(a,b))

async def main():
    game=pathlib.Path(sys.argv[1])
    assert game.is_absolute() and ordinary(game)
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),30))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(adapter,action,**p):return await raw(type="ui",adapter=adapter,action=action,**p)
        async def add(action,**p):return await ui("nativeAdd",action,**p)
        async def config(action,**p):return await ui("nativeConfig",action,**p)
        async def menu(tab):return await ui("nativeWorkspace","setTab",option=tab)
        async def until(fn,check,timeout=35):
            end=time.monotonic()+timeout
            while True:
                s=await fn()
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.15)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def panel_map():
            await menu("add")
            p=await add("panels")
            row=next(x for x in p["panels"] if x["id"]=="map")
            assert row["enabled"] and row["bindingVerified"],row
            await add("setPanel",row=p["selected"],number=row["row"])
        async def panel_config():
            await menu("system")
            p=await ui("nativeSystem","panels")
            row=next(x for x in p["panels"] if x["name"]=="Config")
            await ui("nativeSystem","setPanel",row=p["selected"],number=row["row"])
        async def set_map(r):
            await panel_map()
            m=await add("mapState")
            assert not m["loading"] and await raw(type="tree")==[],m
            await add("setMap",row=r["id"],name=r["name"],number=m["map"],value=True,objectIds=[])
            return await until(lambda:add("mapState"),lambda s:not s["loading"] and s["map"]==s["loadedId"]==r["id"] and s["root"]==(r["id"]!=-1))
        original=await ui("nativeWorkspace","menu")
        assert await raw(type="tree")==[],"Expected empty disposable tree"
        await menu("add")
        add0=await add("panels")
        await menu("system")
        sys0=await ui("nativeSystem","panels")
        await panel_config()
        color0=await config("colorState",name="mob")
        await panel_map()
        original_map=await add("mapState")
        assert original_map["map"]==original_map["loadedId"]==-1 and not original_map["root"],original_map
        rows=await add("maps",limit=200)
        none=next(r for r in rows["items"] if r["id"]==-1)
        p=await add("maps",option="provenance",limit=200)
        assert p["selected"]==rows["selected"] and p["total"]==rows["total"],(p,rows)
        assert [(r["id"],r["name"],r["enabled"]) for r in p["items"]]==[(r["id"],r["name"],r["enabled"]) for r in rows["items"]],(p,rows)
        page=await add("maps",option="provenance",offset=1,limit=2)
        assert page["selected"]==p["selected"] and page["total"]==p["total"] and page["items"]==p["items"][1:3],page
        assert await add("mapState")==original_map,"Map provenance discovery mutated live state"
        passed("native_map_provenance_discovery",total=p["total"])
        candidates=[r for r in p["items"] if r["id"] in (38,39)]
        print(json.dumps(dict(test="native_map_mob_provenance",status="OBSERVED",candidates=candidates)),flush=True)
        assert len(candidates)==2 and len({r["id"] for r in candidates})==2,candidates
        reviewed=[]
        for r in candidates:
            name,asset,bundle,sha=FIXTURES[r["id"]]
            assert (r["name"],r["fileName"],r["bundlePath"])==(name,asset,bundle) and r["enabled"],r
            path=game/"abdata"/bundle
            assert all(ordinary(x) for x in (game/"abdata",path.parent.parent,path.parent,path)),path
            assert path.is_file() and digest(path)==sha,r
            reviewed.append(r)
        assert len({r["bundlePath"] for r in reviewed})==2,reviewed
        palette=None
        try:
            for r in reviewed:
                m=await set_map(r)
                assert m["active"] and m["rendererCount"]>0 and m["mobRendererCount"]>0,m
                await panel_map()
                assert (await add("maps",limit=200))["selected"]==r["id"]
                passed("native_stock_train_map_load",row=r["id"],bundle=r["bundlePath"],renderers=m["rendererCount"],mobRenderers=m["mobRendererCount"])
                await panel_config()
                s=await config("colorState",name="mob")
                assert s["enabled"] and s["renderVerified"] and s["rendererCount"]==m["mobRendererCount"] and same(s["model"],color0["model"]),s
                palette=await config("openColor",name="mob")
                assert palette["owned"] and palette["visible"],palette
                target=[.21,.43,.65,.8] if not same(s["model"],[.21,.43,.65,.8]) else [.71,.25,.39,.6]
                try:
                    q=await config("setColor",name="mob",itemKey=palette["token"],vector=target)
                    assert q["renderVerified"] and q["rendererCount"]==s["rendererCount"] and same(q["model"],target) and same(q["swatch"],target) and all(same(x,q["renderExpected"]) for x in q["render"]),q
                    print(json.dumps(dict(test="native_map_mob_color_calibration",status="OBSERVED",row=r["id"],requested=target,model=q["model"],expected=q["renderExpected"],actual=q["render"][:1])),flush=True)
                    q=await config("setColor",name="mob",itemKey=palette["token"],vector=s["model"])
                    assert q["renderVerified"] and same(q["model"],s["model"]) and same(q["swatch"],s["swatch"]),q
                    passed("native_map_mob_color_render",row=r["id"],rendererCount=q["rendererCount"])
                finally:
                    if palette is not None:
                        await config("setColor",name="mob",itemKey=palette["token"],vector=color0["model"])
                        await config("closeColor",itemKey=palette["token"])
                        palette=None
                m=await set_map(none)
                assert not m["root"] and m["rendererCount"]==m["mobRendererCount"]==0,m
                passed("native_stock_train_map_clear",row=r["id"])
        finally:
            if palette is not None:
                await config("setColor",name="mob",itemKey=palette["token"],vector=color0["model"])
                await config("closeColor",itemKey=palette["token"])
            if (await add("mapState"))["map"]!=-1:await set_map(none)
            await panel_config()
            s=await config("colorState",name="mob")
            assert same(s["model"],color0["model"]) and same(s["swatch"],color0["swatch"]),s
            p=await ui("nativeSystem","panels")
            if p["selected"]!=sys0["selected"]:await ui("nativeSystem","setPanel",row=p["selected"],number=sys0["selected"])
            await menu("add")
            p=await add("panels")
            if p["selected"]!=add0["selected"]:await add("setPanel",row=p["selected"],number=add0["selected"])
            await menu(original["tab"])
            assert await raw(type="tree")==[] and await add("mapState")==original_map,"Map/tree restoration mismatch"
        passed("native_map_mob_restoration")

if __name__=="__main__":asyncio.run(main())
