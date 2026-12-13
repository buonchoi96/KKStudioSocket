"""Verify Light Manager native tracker against one runner-owned stock male fixture."""
import asyncio
import hashlib
import json
import os
import pathlib
import shutil
import sys
import time

import websockets


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def near(a,b,tol=.02):
    return len(a)==len(b) and all(abs(x-y)<=tol for x,y in zip(a,b))


async def main(fixture_id, stage, game):
    stage,game=pathlib.Path(stage),pathlib.Path(game)
    assert fixture_id.startswith("KKStudioSocket_Fixture_")
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=5) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),40))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(adapter,action,**p):
            return await raw(type="ui",adapter=adapter,action=action,**p)
        async def add(action,**p):return await ui("nativeAdd",action,**p)
        async def work(action,**p):return await ui("nativeWorkspace",action,**p)
        async def light(action,**p):return await ui("lightManager",action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert await raw(type="tree")==[]
        initial=await work("menu")
        actor=None;spot=None
        name=fixture_id+"_male_0.png"
        src=stage/name
        dst=game/"UserData"/"chara"/"male"/name
        try:
            await work("setTab",option="add")
            p=await add("panels")
            initial_panel=p["selected"]
            q=await add("generateCardFixture",option="male",row=0,filter="stock",value=True,objectIds=[])
            assert q["name"]==name and q["sex"]==0 and digest(src)==q["sha256"],q
            with src.open("rb") as a,dst.open("xb") as b:shutil.copyfileobj(a,b)
            assert digest(dst)==q["sha256"]
            row=next(x["row"] for x in p["panels"] if x["id"]=="character:0")
            if p["selected"]!=row:await add("setPanel",row=p["selected"],number=row)
            async def catalog():
                return await add("characterCatalog",option="male",search=fixture_id,limit=10)
            for _ in range(50):
                try:
                    c=await catalog()
                    card=next((x for x in c["items"] if x["file"]==name),None)
                    if card and not c["state"]["delayed"] and card["bound"] and card["enabled"] and card.get("itemKey"):break
                except AssertionError as e:
                    if "not_ready" not in str(e):raise
                await asyncio.sleep(.25)
            else:raise AssertionError("Owned stock character row not ready")
            for attempt in range(8):
                c=await catalog()
                card=next(x for x in c["items"] if x["file"]==name)
                if c["state"]["delayed"] or not card["bound"] or not card["enabled"] or not card.get("itemKey"):
                    await asyncio.sleep(.25);continue
                args=dict(option="male",row=card["row"],name=name,itemKey=card["itemKey"])
                try:await add("selectCharacter",**args,number=c["state"]["selected"]);break
                except AssertionError as e:
                    if "selection_mismatch" not in str(e) or attempt==7:raise
                    await asyncio.sleep(.25)
            else:raise AssertionError("Exact stock card selection failed")
            for _ in range(80):
                c=await catalog();card=next((x for x in c["items"] if x["file"]==name),None)
                state=c["state"]
                if card and card["selected"] and card["bound"] and card["enabled"] and card.get("itemKey") and not state["delayed"] and state["loadEnabled"] and state["selected"]==card["row"]:break
                await asyncio.sleep(.25)
            else:raise AssertionError("Exact native stock Load not ready")
            sel=await work("selection")
            assert not sel["objectIds"] and not sel["guideIds"] and await raw(type="tree")==[],sel
            loaded=await add("loadCharacter",option="male",row=card["row"],name=name,itemKey=card["itemKey"],number=card["row"],value=True,objectIds=[])
            actor=loaded["objectId"]
            for _ in range(40):
                model=await add("characterObjectState",objectId=actor)
                if model["bodyPresent"] and model["rendererCount"]>0 and model["bodyRendererCount"]>0:break
                await asyncio.sleep(.25)
            else:raise AssertionError("Native fixture model not ready")
            assert model["sex"]==0 and model["file"]==name and model["characterName"],model
            passed("light_manager_stock_target",cardHash=q["sha256"],actor=actor)
            created=await ui("nativeLighting","create",number=2)
            spot=created["objectId"]
            await raw(type="update",command="transform",id=spot,pos=[0,2,0],rot=[0,0,0])
            await raw(type="update",command="transform",id=actor,pos=[5,0,0])
            await light("select",objectId=spot)
            for _ in range(40):
                initial_light=await light("read",objectId=spot)
                if initial_light["panelVisible"] and near(initial_light["lightPosition"],[0,2,0]):break
                await asyncio.sleep(.1)
            else:raise AssertionError(initial_light)
            assert not initial_light["tracking"] and initial_light["kind"]=="Spot",initial_light
            await light("applyTarget",objectId=spot,parentId=actor,number=2,expect="selection_mismatch")
            await work("select",objectIds=[actor,spot])
            selection=await work("selection")
            assert set(selection["objectIds"])=={actor,spot},selection
            await light("applyTarget",objectId=spot,parentId=actor,number=-1,expect="invalid_value")
            assert not (await light("read",objectId=spot))["tracking"]
            attached=await light("applyTarget",objectId=spot,parentId=actor,number=0)
            assert attached["tracking"] and attached["targetAlive"] and attached["targetBound"] and attached["targetId"]==actor and attached["rotationSpeed"]==0,attached
            assert attached["targetText"]==model["characterName"] and attached["alignment"]<.85,attached
            await asyncio.sleep(.4)
            frozen=await light("read",objectId=spot)
            assert near(frozen["forward"],attached["forward"]),frozen
            passed("light_manager_native_attach",state=attached,frozen=frozen)
            await light("select",objectId=spot)
            await light("setSpeed",objectId=spot,number=31,expect="invalid_value")
            assert (await light("read",objectId=spot))["rotationSpeed"]==0
            changed=await light("setSpeed",objectId=spot,number=12)
            assert changed["rotationSpeed"]==12,changed
            async def settle(predicate,seconds=8):
                deadline=time.monotonic()+seconds
                while True:
                    s=await light("read",objectId=spot)
                    if predicate(s):return s
                    assert time.monotonic()<deadline,s
                    await asyncio.sleep(.1)
            aligned=await settle(lambda s:s["targetBound"] and s["alignment"]>.99)
            assert not near(aligned["forward"],frozen["forward"]),aligned
            stopped=await light("setSpeed",objectId=spot,number=0)
            assert stopped["rotationSpeed"]==0 and stopped["alignment"]>.99,stopped
            await raw(type="update",command="transform",id=actor,pos=[-5,0,0])
            moved=await settle(lambda s:s["targetPosition"][0]<-4)
            await asyncio.sleep(.4)
            paused=await light("read",objectId=spot)
            assert near(paused["forward"],stopped["forward"]) and paused["alignment"]<.3,(stopped,paused)
            await light("setSpeed",objectId=spot,number=12)
            realigned=await settle(lambda s:s["targetBound"] and s["alignment"]>.99)
            assert not near(realigned["forward"],paused["forward"]),realigned
            passed("light_manager_native_speed_rotation",before=aligned,stopped=stopped,zeroSpeed=paused,after=realigned)
            detached=await light("clearTarget",objectId=spot)
            assert not detached["tracking"] and detached["targetText"]=="None" and detached.get("targetId") is None,detached
            await raw(type="update",command="transform",id=actor,pos=[0,0,5])
            await asyncio.sleep(.6)
            final=await light("read",objectId=spot)
            assert not final["tracking"] and near(final["forward"],detached["forward"]),final
            passed("light_manager_native_detach",before=detached,after=final)
            if os.environ.get("KKSTUDIOSOCKET_VERIFY_LIGHT_PERSISTENCE")=="1":
                async def scene(action,**p):return await ui("sceneFixture",action,**p)
                def pair():return dict(objectId=spot,parentId=actor,category="lightTracker",value=True)
                await work("select",objectIds=[actor,spot])
                attached=await light("applyTarget",objectId=spot,parentId=actor,number=7.5)
                assert attached["targetBound"] and attached["rotationSpeed"]==7.5,attached
                await scene("save",**dict(pair(),value=False),expect="fixture_mismatch")
                active=await scene("save",**pair())
                assert active["bytes"]>0 and len(active["sha256"])==64,active
                await light("select",objectId=spot)
                assert not (await light("clearTarget",objectId=spot))["tracking"]
                await scene("load",**pair(),option="not-a-slot",expect="unknown_fixture")
                loaded=await scene("load",**pair(),option=active["slot"])
                actor,spot=loaded["actorId"],loaded["spotId"]
                assert loaded["objectCount"]==2,loaded
                restored=await settle(lambda s:s["tracking"] and s["targetBound"] and s["targetId"]==actor and s["alignment"]>.99)
                assert restored["rotationSpeed"]==7.5,restored
                await light("select",objectId=spot)
                stopped=await light("setSpeed",objectId=spot,number=0)
                await raw(type="update",command="transform",id=actor,pos=[-4,0,-3])
                await settle(lambda s:s["targetPosition"][0]<-3)
                await asyncio.sleep(.35)
                moved=await light("read",objectId=spot)
                assert near(moved["forward"],stopped["forward"]) and moved["alignment"]<.3,moved
                await light("setSpeed",objectId=spot,number=7.5)
                realigned=await settle(lambda s:s["alignment"]>.99)
                passed("light_manager_native_tracker_reload",slot=active,loaded=loaded,restored=restored,realigned=realigned)
                await light("select",objectId=spot)
                assert not (await light("clearTarget",objectId=spot))["tracking"]
                empty=await scene("save",**pair())
                assert empty["sha256"]!=active["sha256"],empty
                await work("select",objectIds=[actor,spot])
                assert (await light("applyTarget",objectId=spot,parentId=actor,number=4))["tracking"]
                loaded=await scene("load",**pair(),option=empty["slot"])
                actor,spot=loaded["actorId"],loaded["spotId"]
                await light("select",objectId=spot)
                cleared=await light("read",objectId=spot)
                assert not cleared["tracking"] and cleared.get("targetId") is None and cleared["targetText"]=="None",cleared
                await raw(type="update",command="transform",id=actor,pos=[4,0,3])
                await asyncio.sleep(.5)
                after=await light("read",objectId=spot)
                assert not after["tracking"] and near(cleared["forward"],after["forward"]),after
                passed("light_manager_native_empty_reload",slot=empty,loaded=loaded,before=cleared,after=after)
        finally:
            if spot is not None:await raw(type="delete",id=spot)
            if actor is not None:await raw(type="delete",id=actor)
            assert await raw(type="tree")==[]
            if "initial_panel" in locals():
                await work("setTab",option="add")
                p=await add("panels")
                if p["selected"]!=initial_panel:await add("setPanel",row=p["selected"],number=initial_panel)
            await work("setTab",option=initial["tab"])
            passed("light_manager_tracker_fixture_cleanup")


if __name__=="__main__":asyncio.run(main(*sys.argv[1:]))
