"""Verify selected native Route and Route Point controls on a disposable route."""
import asyncio,json,math
import websockets

def near(a,b,eps=.001):return math.isclose(a,b,abs_tol=eps,rel_tol=1e-5)
def rgb(a,b,eps=.005):return all(near(x,y,eps) for x,y in zip(a[:3],b[:3]))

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
        async def route(action,**p):return await ui("nativeRoute",action,**p)
        async def workspace(action,**p):return await ui("nativeWorkspace",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        root=await workspace("menu")
        oid=None
        async def select(key):
            await workspace("select",objectIds=[key])
            await workspace("setTab",option="manipulate")
        async def edit(action,**p):return await route(action,objectId=oid,**p)
        try:
            await workspace("setTab",option="add")
            s=await route("create",value=True,objectIds=[])
            oid=s["objectId"]
            for _ in range(3):
                await select(oid)
                s=await edit("state")
                s=await edit("addPoint",row=s["points"],value=True)
            assert s["points"]==4,s
            point_ids=[x["objectId"] for x in s["items"]]
            await select(oid)
            bindings=await edit("routePlayBinding")
            assert bindings["objectId"]==oid and bindings["toggles"]>0 and bindings["buttons"]>0,bindings
            assert bindings["matches"],bindings
            assert bindings["playBindings"]==sum(x["method"]=="OnValueChangedPlay" for x in bindings["matches"]),bindings
            print(json.dumps(dict(test="native_route_play_binding_inventory",status="OBSERVED",state=bindings)),flush=True)
            passed("native_route_play_binding_discovery",bindings=bindings["playBindings"])
            initial=await edit("editState")
            print(json.dumps(dict(test="native_route_edit_inventory",status="OBSERVED",state=initial)),flush=True)
            await edit("setName",name="",expect="invalid_value")
            if initial["nameEnabled"]:
                s=await edit("setName",name="KKSS Route Fixture")
                assert s["name"]==s["treeName"]==s["inputName"]=="KKSS Route Fixture",s
                passed("native_route_name")
            else:await edit("setName",name="KKSS Route Fixture",expect="control_disabled")
            for action,key,toggle,enabled in (("setLoop","loop","loopToggle","loopEnabled"),("setVisibleLine","visibleLine","lineToggle","lineEnabled")):
                if not initial[enabled]:
                    await edit(action,value=not initial[key],expect="control_disabled")
                    passed("native_route_disabled_guard",action=action)
                    continue
                for v in (not initial[key],initial[key]):
                    s=await edit(action,value=v)
                    assert s[key]==s[toggle]==v,s
                    if key=="visibleLine":assert s["lineActive"]==s["expectedActive"],s
                passed("native_route_toggle",control=key)
            s=await edit("editState")
            await edit("setOrient",row=99,number=0,expect="selection_mismatch")
            for x in initial["orientChoices"]:
                row=x["row"]
                if not x["enabled"]:
                    await edit("setOrient",row=s["orient"],number=row,expect="control_disabled")
                    passed("native_route_orient_disabled_guard",row=row)
                    continue
                s=await edit("setOrient",row=s["orient"],number=row)
                assert s["orient"]==row and [x["row"] for x in s["orientChoices"] if x["value"]]==[row],s
                passed("native_route_orient_setting",row=row)
            if initial["colorEnabled"]:
                p=await edit("openColor")
                assert p["owned"] and p["canvasOpen"] and p["canvasInteractable"],p
                await edit("setColor",itemKey="stale",vector=[.2,.4,.6],expect="selection_mismatch")
                await edit("setColor",itemKey=p["token"],vector=[.2,.4,.6,1],expect="invalid_value")
                await edit("setLoop",value=False,expect="control_disabled")
                for v in ([.2,.4,.6],initial["color"][:3]):
                    s=await edit("setColor",itemKey=p["token"],vector=v)
                    assert rgb(s["color"],v) and rgb(s["swatch"],v),s
                    assert s["renderColorCount"]>0 and s["renderColorMatches"] and rgb(s["renderColor"],v),s
                q=await edit("closeColor",itemKey=p["token"])
                assert not q["owned"] and not q["visible"],q
                await edit("closeColor",itemKey=p["token"],expect="selection_mismatch")
                passed("native_route_color",renderVerified=s.get("renderColor") is not None)
            else:await edit("openColor",expect="control_disabled")
            pid=point_ids[1]
            await route("selectPoint",objectId=pid,parentId=oid)
            async def point(action,**p):return await route(action,objectId=pid,parentId=oid,**p)
            s0=await point("pointState")
            print(json.dumps(dict(test="native_route_point_inventory",status="OBSERVED",state=s0)),flush=True)
            await route("pointState",objectId=pid,parentId=-1,expect="selection_mismatch")
            await edit("setLoop",value=False,expect="selection_mismatch")
            await point("setPointSpeedSlider",number=s0["max"]+1,expect="invalid_value")
            s=s0
            for action,f,enabled in (("setPointSpeedSlider",.31,"sliderEnabled"),("setPointSpeedInput",.67,"inputEnabled")):
                v=round(s0["min"]+(s0["max"]-s0["min"])*f,3)
                if s0["wholeNumbers"]:v=round(v)
                if not s0[enabled]:
                    await point(action,number=v,expect="control_disabled")
                    passed("native_route_point_disabled_guard",action=action)
                    continue
                s=await point(action,number=v)
                assert near(s["speed"],v) and near(s["speedSlider"],v),s
                passed("native_route_point_speed",action=action)
            if s["easeEnabled"]:
                await point("setPointEase",row=999,number=0,expect="selection_mismatch")
                for x in s0["easeChoices"]:
                    s=await point("setPointEase",row=s["easeRow"],number=x["row"])
                    assert s["easeRow"]==x["row"] and s["ease"]==x["value"],s
                    passed("native_route_point_ease",row=x["row"])
            for x in s0["connectionChoices"]:
                if not x["enabled"]:
                    await point("setPointConnection",row=s["connection"],number=x["row"],expect="control_disabled")
                    passed("native_route_point_connection_disabled_guard",row=x["row"])
                    continue
                s=await point("setPointConnection",row=s["connection"],number=x["row"])
                assert s["connection"]==x["row"] and [x["row"] for x in s["connectionChoices"] if x["value"]]==[x["row"]],s
                passed("native_route_point_connection",row=x["row"],aidActive=s.get("aidActive"),linePoints=s["linePoints"])
            if s["linkEnabled"]:
                for v in (not s["link"],s["link"]):
                    s=await point("setPointLink",value=v)
                    assert s["link"]==s["linkToggle"]==v,s
                passed("native_route_point_link",effective=s["effectiveLink"])
            else:
                await point("setPointLink",value=not s["link"],expect="control_disabled")
                passed("native_route_point_link_disabled_guard")
        finally:
            if oid is not None:
                p=await route("paletteState",objectId=oid)
                if p["owned"]:await edit("closeColor",itemKey=p["token"])
                await raw(type="delete",id=oid)
            await workspace("setTab",option=root["tab"])
            assert await raw(type="tree")==[]
        passed("native_route_edit_cleanup")
if __name__=="__main__":asyncio.run(main())
