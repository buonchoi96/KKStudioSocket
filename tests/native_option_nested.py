"""Verify native Option nested controls and route behavior on disposable fixtures."""
import asyncio,json,math
import websockets

def near(a,b):return math.isclose(a,b,abs_tol=.001,rel_tol=1e-5)
def same(a,b):return len(a)==len(b) and all(near(x,y) for x,y in zip(a,b))

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(adapter,action,**p):return await raw(type="ui",adapter=adapter,action=action,**p)
        async def opt(action,**p):return await ui("nativeOption",action,**p)
        async def route(action,**p):return await ui("nativeRoute",action,**p)
        async def workspace(action,**p):return await ui("nativeWorkspace",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        root=await workspace("menu")
        await workspace("setTab",option="system")
        p0=await ui("nativeSystem","panels")
        async def open_option():
            await workspace("setTab",option="system")
            p=await ui("nativeSystem","panels")
            row=next(x["row"] for x in p["panels"] if x["name"]=="Option")
            return await ui("nativeSystem","setPanel",row=p["selected"],number=row)
        await open_option()
        sections=await opt("sections")
        assert {s["id"] for s in sections}=={"charaFKColor","itemFKColor","routeSystem","etc"},sections
        colors=[];choices=[];line=None;width=None;oid=None;item=None
        async def ensure_section(name):
            sec=next(x for x in await opt("sections") if x["id"]==name)
            if not sec["expanded"]:
                sec=await opt("setSection",name=name,value=True)
            assert sec["expanded"] and sec["visible"],sec
        async def choice(name,target):
            g=next(x for x in await opt("nestedChoices") if x["id"]==name)
            return await opt("setNestedChoice",name=name,row=g["row"],number=target)
        async def open_route():
            await workspace("select",objectIds=[oid])
            await workspace("setTab",option="manipulate")
            return await route("state",objectId=oid)
        try:
            for sec in sections:
                if not sec["enabled"]:
                    await opt("setSection",name=sec["id"],value=not sec["expanded"],expect="control_disabled")
                    passed("native_option_section_disabled_guard",control=sec["id"])
                    continue
                for v in (False,True):
                    s=await opt("setSection",name=sec["id"],value=v)
                    assert s["expanded"]==v and s["visible"]==v,s
                passed("native_option_section",control=sec["id"])
            colors=await opt("fkColors")
            assert [c["id"] for c in colors]==["hair","neck","breast","body","rightHand","leftHand","skirt","item"],colors
            print(json.dumps(dict(test="native_fk_inventory",status="OBSERVED",colors=colors)),flush=True)
            line=await opt("fkLine")
            if line["enabled"]:
                for v in (not line["model"],line["model"]):
                    s=await opt("setFKLine",value=v)
                    assert s["model"]==s["toggle"]==v,s
                passed("native_option_fk_line_setting")
            else:
                await opt("setFKLine",value=not line["model"],expect="control_disabled")
                passed("native_option_fk_line_disabled_guard")

            for c0 in colors:
                name=c0["id"]
                if not c0["enabled"]:
                    await opt("openFKColor",name=name,expect="control_disabled")
                    passed("native_fk_color_disabled_guard",control=name)
                    continue
                p=await opt("openFKColor",name=name)
                assert p["visible"] and p["canvasOpen"] and p["canvasInteractable"] and p["owned"] and p["id"]==name,p
                assert same(p["sample"][:3],c0["model"][:3]),p
                await opt("openFKColor",name=name,expect="control_disabled")
                await opt("setFKColor",name=name,itemKey="stale",vector=[.17,.43,.68],expect="selection_mismatch")
                await opt("setFKColor",name="body" if name!="body" else "item",itemKey=p["token"],vector=[.17,.43,.68],expect="selection_mismatch")
                await opt("setFKColor",name=name,itemKey=p["token"],vector=[.17,.43,.68,1],expect="invalid_value")
                for v in ([.17,.43,.68],c0["model"][:3]):
                    s=await opt("setFKColor",name=name,itemKey=p["token"],vector=v)
                    assert same(s["model"],v+[c0["model"][3]]) and same(s["swatch"][:3],v),s
                    assert same((await opt("fkPalette"))["sample"][:3],v)
                q=await opt("closeFKColor",itemKey=p["token"])
                assert not q["visible"] and not q["canvasOpen"] and not q["owned"],q
                await opt("closeFKColor",itemKey=p["token"],expect="selection_mismatch")
                passed("native_fk_color_setting",control=name)
            assert await opt("fkColors")==colors
            choices=await opt("nestedChoices")
            width=await opt("routeWidth")
            for g0 in choices:
                name=g0["id"];g=g0
                await opt("setNestedChoice",name=name,row=99,number=0,expect="selection_mismatch")
                for target in (1-g0["row"],g0["row"]):
                    if not g["options"][target]["enabled"]:
                        await opt("setNestedChoice",name=name,row=g["row"],number=target,expect="control_disabled")
                        passed("native_option_nested_choice_disabled_guard",control=name,row=target)
                        continue
                    g=await choice(name,target)
                    assert g["row"]==target and [x["row"] for x in g["options"] if x["value"]]==[target],g
                    passed("native_option_nested_choice",control=name,row=target)
            assert await opt("nestedChoices")==choices
            # Use only an explicitly recognized stock ordinary FK item, never user cards.
            candidates=[]
            for term in ("door","fan","chair","lamp","扇風機","ドア","椅子","照明"):
                cat=await opt("fkItemCatalog",search=term,limit=200)
                candidates.extend(x for x in cat["items"] if x["group"]==0 and x["name"].lower() in (term.lower(),"electric fan","desk fan","ceiling fan","table lamp"))
            print(json.dumps(dict(test="native_fk_stock_candidates",status="OBSERVED",items=candidates[:10]),ensure_ascii=True),flush=True)
            if candidates:
                x=candidates[0]
                item=(await raw(type="add",command="item",group=x["group"],category=x["category"],itemId=x["itemId"]))["objectId"]
                await open_option()
                await ensure_section("itemFKColor")
                g0=await opt("fkItemGuides",objectId=item)
                print(json.dumps(dict(test="native_fk_item_initial",status="OBSERVED",guides=g0)),flush=True)
                if g0["renderVerified"]:
                    p=await opt("openFKColor",name="item")
                    for v in ([.27,.52,.79],next(c for c in colors if c["id"]=="item")["model"][:3]):
                        await opt("setFKColor",name="item",itemKey=p["token"],vector=v)
                        g=await opt("fkItemGuides",objectId=item)
                        assert g["renderVerified"] and g["total"]==g0["total"] and all(same(b["render"],[x*.75 for x in v]+[.25]) for b in g["items"]),g
                    await opt("closeFKColor",itemKey=p["token"])
                    passed("native_fk_item_render",bones=g0["total"],name=x["name"])
                await raw(type="delete",id=item);item=None
                await open_option()
            assert await raw(type="tree")==[]

            await ensure_section("routeSystem")
            await choice("routeLimit",0)
            await workspace("setTab",option="add")
            await route("create",value=True,objectIds=[999],expect="selection_mismatch")
            s=await route("create",value=True,objectIds=[])
            oid=s["objectId"]
            assert s["points"]==s["modelPoints"] and s["points"]>=1,s
            passed("native_route_create",points=s["points"])
            s=await open_route()
            assert s["selected"] and s["manipulateOpen"] and s["addPointEnabled"],s
            await route("addPoint",objectId=oid,row=999,value=True,expect="selection_mismatch")
            for _ in range(12):
                if s["points"]==11:break
                s1=await route("addPoint",objectId=oid,row=s["points"],value=True)
                assert s1["points"]==s["points"]+1 and s1["modelPoints"]==s1["points"],s1
                s=await open_route()
            assert s["points"]==11,s
            s1=await route("addPoint",objectId=oid,row=11,value=True)
            assert s1["points"]==11 and s1["modelPoints"]==11,s1
            passed("native_route_limit_enabled",points=s1["points"])
            await open_option()
            await ensure_section("routeSystem")
            await choice("routeLimit",1)
            s=await open_route()
            s=await route("addPoint",objectId=oid,row=s["points"],value=True)
            assert s["points"]==s["modelPoints"]==12,s
            passed("native_route_limit_disabled",points=s["points"])
            await open_option()
            await ensure_section("routeSystem")
            w=await opt("routeWidth")
            assert w["renderedCount"]==1 and w["renderMatches"],w
            for action,f in (("setRouteSlider",.31),("setRouteInput",.67)):
                v=round(width["min"]+(width["max"]-width["min"])*f,3)
                if width["wholeNumbers"]:v=round(v)
                s=await opt(action,number=v)
                assert s["renderMatches"] and near(s["model"],v) and near(s["expectedWidth"],v*16),s
                r=await route("state",objectId=oid)
                assert near(r["width"],v*16),r
                passed("native_option_route_width",action=action,actualWidth=r["width"])
            await opt("setRouteSlider",number=width["model"])
            assert near((await route("state",objectId=oid))["width"],width["model"]*16)
            await choice("routeLimit",next(x for x in choices if x["id"]=="routeLimit")["row"])
            await raw(type="delete",id=oid);oid=None
            await open_option()
            assert await raw(type="tree")==[]
            passed("native_route_cleanup")
        finally:
            p=await opt("fkPalette") if (await workspace("menu"))["tab"]=="system" else None
            if p and p["owned"]:
                c0=next(c for c in colors if c["id"]==p["id"])
                await opt("setFKColor",name=p["id"],itemKey=p["token"],vector=c0["model"][:3])
                await opt("closeFKColor",itemKey=p["token"])
            await open_option()
            if width:
                await ensure_section("routeSystem")
                w=await opt("routeWidth")
                if not near(w["model"],width["model"]):await opt("setRouteSlider",number=width["model"])
            for g0 in choices:
                await ensure_section("routeSystem" if g0["id"]=="routeLimit" else "etc")
                g=next(x for x in await opt("nestedChoices") if x["id"]==g0["id"])
                if g["row"]!=g0["row"]:await choice(g0["id"],g0["row"])
            if line and (await opt("fkLine"))["model"]!=line["model"]:
                await ensure_section("charaFKColor")
                await opt("setFKLine",value=line["model"])
            for key in (item,oid):
                if key is not None:await raw(type="delete",id=key)
            await open_option()
            for sec in sections:
                s=next(x for x in await opt("sections") if x["id"]==sec["id"])
                if s["expanded"]!=sec["expanded"]:await opt("setSection",name=sec["id"],value=sec["expanded"])
            p=await ui("nativeSystem","panels")
            await ui("nativeSystem","setPanel",row=p["selected"],number=p0["selected"])
            await workspace("setTab",option=root["tab"])
            assert await raw(type="tree")==[]
        passed("native_option_nested_restoration")
if __name__=="__main__":asyncio.run(main())
