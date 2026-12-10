"""Verify native Option nested controls and route behavior on disposable fixtures."""
import asyncio,json,math,os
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
            # Catalog metadata only: do not instantiate unreviewed FK assets.
            candidates={}
            for term in ("door","fan","chair","lamp","gate","window","umbrella","tree","plant","flag","curtain","rope","clock","book","flower","vehicle","robot","windmill","\u6247\u98a8\u6a5f","\u30c9\u30a2","\u6905\u5b50","\u7167\u660e","\u5098","\u690d\u7269","\u65d7","\u30ab\u30fc\u30c6\u30f3","\u6642\u8a08","\u30ed\u30dc\u30c3\u30c8"):
                cat=await opt("fkItemCatalog",search=term,limit=200,option="provenance")
                compact=await opt("fkItemCatalog",search=term,limit=200)
                assert cat["total"]==compact["total"]
                assert [{k:x[k] for k in ("group","category","itemId","name","bones")} for x in cat["items"]]==compact["items"]
                for x in cat["items"]:
                    if x["bones"]>0 and x["bundlePath"] and x["fileName"]:candidates[(x["group"],x["category"],x["itemId"])]=x
            await opt("fkItemCatalog",option="invalid",expect="invalid_value")
            print(json.dumps(dict(test="native_fk_stock_candidates",status="OBSERVED",items=list(candidates.values())[:40]),ensure_ascii=True),flush=True)
            # Ordinary cube only: prove native insertion and root/selection effects.
            prior_choices={x["id"]:x for x in await opt("choices")}
            original_view=await raw(type="camera",command="getview")
            target=[4.25,2.5,-3.75]
            async def option_choice(name,row):
                c=next(x for x in await opt("choices") if x["id"]==name)
                return await opt("setChoice",name=name,row=c["row"],number=row)
            async def add(action,**kw):return await ui("nativeAdd",action,**kw)
            async def cube():
                await workspace("setTab",option="add")
                p=await add("panels");r=next(x for x in p["panels"] if x["id"]=="item")
                await add("setPanel",row=p["selected"],number=r["row"])
                g=await add("groups",limit=200);r=next(x for x in g["items"] if x["id"]==0)
                await add("selectGroup",row=0,name=r["name"],number=g["selected"],limit=200)
                c=await add("categories",limit=200);r=next(x for x in c["page"]["items"] if x["id"]==0)
                await add("selectCategory",row=0,name=r["name"],number=c["page"]["selected"],parentId=0,limit=200)
                a=await add("items",limit=200);r=next(x for x in a["page"]["items"] if x["id"]==1)
                return await add("addItem",row=1,name=r["name"],parentId=0,number=0,value=True,objectIds=[])
            try:
                assert original_view["mode"]=="free",original_view
                await raw(type="camera",command="setview",pos=target,rot=original_view["rot"],fov=original_view["fov"])
                assert same((await raw(type="camera",command="getview"))["pos"],target)
                for mode,hide,select in ((0,False,False),(1,True,True)):
                    await open_option()
                    assert (await option_choice("initialPosition",mode))["model"]==mode
                    assert (await option_choice("autoHide",int(hide)))["model"] is hide
                    assert (await option_choice("autoSelect",int(not select)))["model"] is select
                    assert (await workspace("selection"))["objectIds"]==[]
                    created=await cube();item=created["objectId"]
                    assert created["group"]==created["category"]==0 and created["catalogId"]==1 and created["rendererCount"]>0,created
                    expected=target if mode else [0,0,0]
                    assert same(created["position"],expected) and same(created["modelPosition"],expected),created
                    actual=await workspace("selection");menu=await workspace("menu")
                    assert created["selected"] is select and actual["objectIds"]==actual["guideIds"]==([item] if select else []),actual
                    assert menu["tab"]==("none" if hide else "add"),menu
                    await raw(type="delete",id=item);item=None
                    assert await raw(type="tree")==[]
                passed("native_option_add_initial_position",origin=[0,0,0],cameraTarget=target)
                passed("native_option_add_auto_hide")
                passed("native_option_add_auto_select")
            finally:
                if item is not None:await raw(type="delete",id=item);item=None
                await open_option()
                for name in ("initialPosition","autoHide","autoSelect"):
                    restored=await option_choice(name,prior_choices[name]["row"])
                    assert restored["model"]==prior_choices[name]["model"],restored
                await raw(type="camera",command="setview",**{k:original_view[k] for k in ("pos","rot","fov")})
                restored=await raw(type="camera",command="getview")
                assert all(same(restored[k],original_view[k]) for k in ("pos","rot")) and near(restored["fov"],original_view["fov"]),restored
            passed("native_option_add_restoration")
            assert await raw(type="tree")==[]
            # Native bounded drag trial, on the same ordinary stock cube.
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_GUIDE_DRAG")=="1":
                await open_option()
                speed0=next(x for x in await opt("scalars") if x["id"]=="speed")["model"]
                axis0=await opt("fkLineContext");drag0=None
                try:
                    await option_choice("initialPosition",0)
                    created=await cube();item=created["objectId"]
                    await workspace("setTab",option="manipulate");await workspace("select",objectIds=[item])
                    drag0=await opt("guideDragContext",objectId=item)
                    print(json.dumps(dict(test="native_guide_drag_context",status="OBSERVED",state=drag0)),flush=True)
                    assert drag0["idle"] and drag0["mode"] in (0,1,2),drag0
                    print(json.dumps(dict(test="native_guide_drag_abi",status="OBSERVED",abi=await opt("guideDragAbi",objectId=item))),flush=True)
                    await opt("setAxis",row=axis0["row"],number=int(axis0["axis"]),value=True)
                    for kind,mode,key,worldkey in (("move",0,"positionDelta","world"),("scale",2,"scaleDelta","localScale")):
                        deltas=[]
                        for speed in (1,2):
                            await open_option();assert near((await opt("setSlider",name="speed",number=speed))["model"],speed)
                            await workspace("setTab",option="manipulate");await workspace("select",objectIds=[item])
                            d=await opt("guideDragContext",objectId=item)
                            d=await opt("setGuideMode",objectId=item,row=d["mode"],number=mode)
                            print(json.dumps(dict(test="native_guide_drag_mode",status="OBSERVED",kind=kind,state=d)),flush=True)
                            # Native handles may activate on a subsequent frame. Poll read-only.
                            for _ in range(20):
                                controls=[x for x in d["controls"] if x["kind"]==kind and x["axis"]==0 and x["bound"]]
                                assert len(controls)==1,d
                                if controls[0]["enabled"]:break
                                await asyncio.sleep(.1)
                                d=await opt("guideDragContext",objectId=item)
                            control=controls[0]
                            if not control["enabled"]:
                                assert kind=="scale" and not deltas,d
                                await opt("dragGuideAxis",objectId=item,option=kind,row=control["row"],number=speed,value=True,vector=[8,4],expect="control_disabled")
                                assert await opt("guideDragContext",objectId=item)==d
                                print(json.dumps(dict(test="native_option_guide_scale_disabled_observed",status="OBSERVED",state=d)),flush=True)
                                break
                            args=dict(objectId=item,option=kind,row=control["row"],number=speed,value=True)
                            await opt("dragGuideAxis",**dict(args,row=0,vector=[8,4]),expect="selection_mismatch")
                            r=await opt("dragGuideAxis",**args,vector=[8,4]);delta=r[key]
                            assert r["state"]["idle"] and math.sqrt(sum(x*x for x in delta))>.001,r
                            await asyncio.sleep(.1)
                            end=await opt("guideDragContext",objectId=item)
                            assert same([x-y for x,y in zip(end[worldkey],d[worldkey])],delta),(d,end,delta)
                            rev=await opt("dragGuideAxis",**args,vector=[-8,-4]);assert same(rev[key],[-x for x in delta]),rev
                            await asyncio.sleep(.1)
                            restored=await opt("guideDragContext",objectId=item)
                            assert same(restored["position"],d["position"]) and same(restored["scale"],d["scale"]) and same(restored["rotation"],d["rotation"]),restored
                            deltas.append(delta)
                        if deltas:
                            assert len(deltas)==2 and same(deltas[1],[x*2 for x in deltas[0]]),deltas
                            passed("native_option_guide_drag_speed",kind=kind,deltas=deltas)
                        else:
                            assert kind=="scale"
                            passed("native_option_guide_scale_disabled_guard")
                finally:
                    if item is not None:
                        if drag0 is not None:
                            await workspace("setTab",option="manipulate");await workspace("select",objectIds=[item])
                            d=await opt("guideDragContext",objectId=item)
                            if d["mode"]!=drag0["mode"]:await opt("setGuideMode",objectId=item,row=d["mode"],number=drag0["mode"])
                        await raw(type="delete",id=item);item=None
                    current=await opt("fkLineContext")
                    if current["axis"]!=axis0["axis"]:await opt("setAxis",row=current["row"],number=int(current["axis"]),value=axis0["axis"])
                    await open_option();await opt("setSlider",name="speed",number=speed0)
                    await option_choice("initialPosition",prior_choices["initialPosition"]["row"])
                passed("native_option_guide_drag_restore")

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
