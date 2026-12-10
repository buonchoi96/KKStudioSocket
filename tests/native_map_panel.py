"""Verify native map panel activation and option child visibility on audited installed maps."""
import asyncio,hashlib,json,pathlib,stat,sys,time
import websockets

FIXTURES={
    23:(None,None,"map/scene/pool.unity3d","AA1FC663F1B0C60F15A5901FA0BE3A274B4FD28DF84B0B5EABB0166B58803495"),
    38:("Crowded Train","TrainCrowded","map/scene/traincrowded.unity3d","C20B85AF5DC2CF855D78E55AC18FFB2E507C0ED740EDB984620E98502C4BBF6D"),
    39:("Train","Train","map/scene/train.unity3d","7BCCF31443F83D03869EF467A34D384920555B5F303F0407F7D2E90B770E84FA"),
}
def ordinary(p):return p.exists() and not(p.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)
def digest(p):
    h=hashlib.sha256()
    with p.open("rb") as f:
        for b in iter(lambda:f.read(1024*1024),b""):h.update(b)
    return h.hexdigest().upper()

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
        async def workspace(action,**p):return await ui("nativeWorkspace",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def panel_map():
            await workspace("setTab",option="add")
            p=await add("panels")
            row=next(x for x in p["panels"] if x["id"]=="map")
            assert row["enabled"] and row["bindingVerified"],row
            if p["selected"]!=row["row"]:await add("setPanel",row=p["selected"],number=row["row"])
        async def wait_map(target):
            end=time.monotonic()+40
            while True:
                m=await add("mapState")
                if not m["loading"] and m["map"]==m["loadedId"]==target and m["root"]==(target!=-1):return m
                assert time.monotonic()<end,m
                await asyncio.sleep(.15)
        async def set_map(r):
            await panel_map()
            m=await add("mapState")
            assert not m["loading"] and await raw(type="tree")==[],m
            await add("setMap",row=r["id"],name=r["name"],number=m["map"],value=True,objectIds=[])
            return await wait_map(r["id"])
        async def panel(desired):
            s=await add("mapPanelState")
            assert s["button"]["bound"] and s["button"]["enabled"],s
            q=await add("setMapPanel",row=s["button"]["row"],number=s["map"],parentId=int(s["active"]),value=desired,objectIds=[])
            assert q["active"]==q["panelSelf"]==q["panelVisible"]==q["button"]["green"]==desired,q
            return q
        async def option(desired):
            s=await add("mapPanelState")
            o=s["option"]
            assert s["active"] and o["enabled"] and o["bound"] and o["consistent"],s
            q=await add("setMapOption",row=o["row"],number=s["map"],parentId=int(o["model"]),value=desired,objectIds=[])
            o=q["option"]
            assert o["consistent"] and o["ui"]==o["model"]==desired and o["activeCount"]==(o["count"] if desired else 0),q
            return q

        async def transform(kind,axis,delta):
            before=await add("mapPanelState")
            model_key="position" if kind=="position" else "rotation"
            input_kind="pos" if kind=="position" else "rot"
            field=next(x for x in before["inputs"] if x["kind"]==input_kind and x["axis"]==axis)
            assert field["enabled"] and field["bound"],field
            original=before[model_key][axis]
            desired=original+delta
            try:
                await add("setMapTransform",row=field["row"],number=before["map"],parentId=(axis+1)%3,name=kind,destination=desired,objectIds=[],expect="selection_mismatch")
                assert await add("mapPanelState")==before
                q=await add("setMapTransform",row=field["row"],number=before["map"],parentId=axis,name=kind,destination=desired,objectIds=[])
                actual=q[model_key][axis]
                if kind=="rotation":assert abs(((actual-(desired%360.0)+180.0)%360.0)-180.0)<0.001,(q,desired)
                else:assert abs(actual-desired)<0.001,(q,desired)
                if kind=="position":assert abs(q["actualPosition"][axis]-actual)<0.001,q
                else:assert abs(((q["actualRotation"][axis]-actual+180.0)%360.0)-180.0)<0.1,q
            finally:
                q=await add("mapPanelState")
                if abs(q[model_key][axis]-original)>0.0001:
                    field=next(x for x in q["inputs"] if x["kind"]==input_kind and x["axis"]==axis)
                    await add("setMapTransform",row=field["row"],number=q["map"],parentId=axis,name=kind,destination=original,objectIds=[])
            q=await add("mapPanelState")
            assert abs(q[model_key][axis]-original)<0.0001,q
            passed("native_map_"+kind+"_axis",row=before["map"],axis=axis)
        async def drag(index,delta):
            before=await add("mapPanelState")
            controls=before["dragControls"]
            assert before["undoCompatible"],before
            assert len(controls)==5 and all(x["enabled"] and x["bound"] for x in controls),controls
            control=controls[index]
            kind=control["kind"]
            rotation=index>=2
            key="rotation" if rotation else "position"
            original=list(before[key])
            try:
                await add("setMapDrag",row=control["row"]+1,number=before["map"],parentId=index,name=kind,vector=delta,objectIds=[],expect="selection_mismatch")
                assert await add("mapPanelState")==before
                q=await add("setMapDrag",row=control["row"],number=before["map"],parentId=index,name=kind,vector=delta,objectIds=[])
                if rotation:
                    axis=index-2
                    expected=(original[axis]+delta[axis])%360.0
                    assert abs(((q[key][axis]-expected+180.0)%360.0)-180.0)<0.001,q
                    assert abs(((q["actualRotation"][axis]-expected+180.0)%360.0)-180.0)<0.1,q
                else:
                    assert sum(abs(a-b) for a,b in zip(q[key],original))>0.001,q
                    assert all(abs(a-b)<0.001 for a,b in zip(q["actualPosition"],q[key])),q
            finally:
                q=await add("mapPanelState")
                if any(abs(a-b)>0.0001 for a,b in zip(q[key],original)):
                    await add("setMapDrag",row=control["row"],number=q["map"],parentId=index,name=kind,vector=[-x for x in delta],objectIds=[])
            q=await add("mapPanelState")
            assert all(abs(a-b)<0.0005 for a,b in zip(q[key],original)),q
            if not rotation:assert all(abs(a-b)<0.0005 for a,b in zip(q["actualPosition"],original)),q
            passed("native_map_drag",row=before["map"],index=index,kind=kind)
        async def sunlight():
            before=await add("mapPanelState")
            original=before["sun"]
            assert before["sunRuntime"] is not None,before
            buttons=before["sunButtons"]
            assert len(buttons)==3 and all(x["enabled"] and x["bound"] for x in buttons),before
            try:
                await add("setMapSunLight",row=buttons[0]["row"]+1,number=before["map"],parentId=0,objectIds=[],expect="selection_mismatch")
                assert await add("mapPanelState")==before
                for index,b in enumerate(buttons):
                    q=await add("setMapSunLight",row=b["row"],number=before["map"],parentId=index,objectIds=[])
                    assert q["sun"]==index and sum(x["green"] for x in q["sunButtons"])==1 and q["sunButtons"][index]["green"],q
                    runtime=q["sunRuntime"]
                    assert runtime and runtime["type"]==index,runtime
                    assert runtime["visibleActive"]==runtime["visibleCount"],runtime
                    light=runtime["light"];expected=runtime["expected"]
                    assert abs(light["intensity"]-expected["intensity"])<0.001,(light,expected)
                    assert all(abs(a-b)<0.001 for a,b in zip(light["color"],expected["color"])),(light,expected)
                    assert all(abs(((a-b+180.0)%360.0)-180.0)<0.1 for a,b in zip(light["euler"],expected["euler"])),(light,expected)
                    passed("native_map_sunlight_type",row=before["map"],index=index)
            finally:
                q=await add("mapPanelState")
                if q["sun"]!=original:
                    b=q["sunButtons"][original]
                    await add("setMapSunLight",row=b["row"],number=q["map"],parentId=original,objectIds=[])
            assert (await add("mapPanelState"))["sun"]==original
        assert await raw(type="tree")==[]
        root=await workspace("menu")
        await workspace("setTab",option="add")
        add0=await add("panels")
        await panel_map()
        m0=await add("mapState")
        assert m0["map"]==m0["loadedId"]==-1 and not m0["root"],m0
        initial=await add("mapPanelState")
        print(json.dumps(dict(test="native_map_panel_none",status="OBSERVED",state=initial)),flush=True)
        assert not initial["active"] and not initial["button"]["enabled"],initial
        p=await add("maps",option="provenance",limit=200)
        none=next(r for r in p["items"] if r["id"]==-1)
        candidates=[r for r in p["items"] if r["id"] in FIXTURES]
        assert len(candidates)==len(FIXTURES),candidates
        print(json.dumps(dict(test="native_map_panel_provenance",status="OBSERVED",items=candidates)),flush=True)
        for r in candidates:
            name,asset,bundle,sha=FIXTURES[r["id"]]
            assert r["enabled"] and r["bundlePath"]==bundle and r["name"] and r["fileName"],r
            if name is not None:assert (r["name"],r["fileName"])==(name,asset),r
            path=game/"abdata"/bundle
            assert all(ordinary(x) for x in (game/"abdata",path.parent.parent,path.parent,path)),path
            assert path.is_file() and digest(path)==sha,r

        original_option=initial["option"]["model"]
        try:
            for r in candidates:
                m=await set_map(r)
                assert m["active"] and m["rendererCount"]>0,m
                s=await add("mapPanelState")
                print(json.dumps(dict(test="native_map_panel_loaded",status="OBSERVED",row=r["id"],state=s)),flush=True)
                assert s["map"]==s["loadedId"]==r["id"],s
                before=await add("mapPanelState")
                await add("setMapPanel",row=before["button"]["row"],number=999,parentId=int(before["active"]),value=True,objectIds=[],expect="selection_mismatch")
                assert await add("mapPanelState")==before
                q=await panel(True)
                print(json.dumps(dict(test="native_map_panel_open_state",status="OBSERVED",row=r["id"],state=q)),flush=True)
                passed("native_map_panel_open",row=r["id"])
                assert q["option"]["count"]>0 and q["option"]["exactChildren"] and q["option"]["consistent"],q
                if r["id"]==23:
                    assert q.get("pool") and q["pool"]["exactOptions"] and q["pool"]["children"]==q["option"]["count"] and not q["pool"]["autoHideEnabled"],q
                    assert m["mobRendererCount"]==0,m
                    passed("native_pool_map_option_inventory",row=r["id"],children=q["pool"]["children"],renderers=m["rendererCount"],autoHidePresent=q["pool"]["autoHidePresent"])
                if r["id"]==23:
                    for kind in ("position","rotation"):
                        for axis in range(3):
                            await transform(kind,axis,0.125 if kind=="position" else 7.25)
                    deltas=([0.125,0.0,-0.0625],[0.0,0.125,0.0],[7.25,0.0,0.0],[0.0,7.25,0.0],[0.0,0.0,7.25])
                    for index,delta in enumerate(deltas):
                        await drag(index,delta)
                    await sunlight()
                o0=q["option"]["model"]
                try:
                    await add("setMapOption",row=q["option"]["row"],number=q["map"],parentId=1-int(o0),value=not o0,objectIds=[],expect="selection_mismatch")
                    assert await add("mapPanelState")==q
                    for v in (not o0,o0):
                        q=await option(v)
                        passed("native_map_option_visibility",row=r["id"],visible=v,count=q["option"]["count"])
                finally:
                    s=await add("mapPanelState")
                    if s["option"]["model"]!=original_option:await option(original_option)
                    await panel(False)
                passed("native_map_panel_close",row=r["id"])
                m=await set_map(none)
                assert not m["root"] and m["rendererCount"]==m["mobRendererCount"]==0,m
                s=await add("mapPanelState")
                assert not s["active"] and not s["button"]["enabled"] and s["option"]["count"]==0,s
                passed("native_map_panel_clear",row=r["id"])
        finally:
            if (await add("mapState"))["map"]!=-1:
                s=await add("mapPanelState")
                if s["option"]["model"]!=original_option:
                    await panel(True)
                    await option(original_option)
                await set_map(none)
            await workspace("setTab",option="add")
            p=await add("panels")
            if p["selected"]!=add0["selected"]:await add("setPanel",row=p["selected"],number=add0["selected"])
            await workspace("setTab",option=root["tab"])
            assert await raw(type="tree")==[] and await add("mapState")==m0
            s=await add("mapPanelState")
            assert s["option"]["model"]==original_option and not s["active"],s
        passed("native_map_panel_restoration")

if __name__=="__main__":asyncio.run(main())
