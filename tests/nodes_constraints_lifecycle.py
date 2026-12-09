"""Native independent-root reset-original and position smoothing lifecycle."""
import asyncio,json,math,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="nodesConstraints",expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def key(c):return {k:c[k] for k in ("row","parentId","objectId","name")}
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def near(a,b,channel):
            return all(abs((x-y+180)%360-180)<.12 if channel=="rotation" else math.isclose(x,y,abs_tol=.04) for x,y in zip(a,b))
        async def update(oid,**v):
            r=await raw(type="update",command="transform",id=oid,**v)
            assert r["type"]=="success",r
        async def observe(oid,channel,target):
            end=time.monotonic()+8
            while True:
                live=await req("readRoot",objectId=oid)
                if near(live[channel],target,channel):break
                assert time.monotonic()<end,(channel,live,target)
                await asyncio.sleep(.06)
            tree=(await raw(type="tree",id=oid))["data"][0]["objectInfo"]["transform"]
            assert near(tree[{"position":"pos","rotation":"rot","scale":"scale"}[channel]],target,channel),tree
            return live[channel]
        async def reload(c):
            endpoints=dict(parentId=c["parentId"],objectId=c["objectId"])
            slot=await req("save",adapter="sceneFixture",**endpoints)
            await req("close")
            r=await req("load",adapter="sceneFixture",**endpoints,option=slot["slot"])
            assert r["objectCount"]==2,r
            await req("open");await req("search",search="")
            deadline=time.monotonic()+10
            while True:
                rows=(await req("constraints"))["items"]
                if len(rows)==1 and rows[0].get("parentId") is not None and rows[0].get("objectId") is not None:break
                assert time.monotonic()<deadline,rows
                await asyncio.sleep(.15)
            assert rows[0]["name"]==c["name"],rows
            return rows[0]
        initial=await req("state")
        assert initial["total"]==0 and (await raw(type="tree"))["data"]==[]
        await req("open");await req("search",search="")
        try:
            ids=[]
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            p,ch=ids
            await asyncio.sleep(.5)
            for channel in ("position","rotation","scale"):
                prop={"position":"pos","rotation":"rot","scale":"scale"}[channel]
                original={"position":[-2,0,0],"rotation":[0,15,0],"scale":[1,1.5,1]}[channel]
                driven={"position":[4,0,0],"rotation":[0,50,0],"scale":[2,2,2]}[channel]
                later={"position":[7,0,0],"rotation":[0,70,0],"scale":[3,3,3]}[channel]
                await update(p,pos=[0,0,0],rot=[0,0,0],scale=[1,1,1])
                await update(ch,pos=[-2,0,0],rot=[0,15,0],scale=[1,1.5,1])
                await asyncio.sleep(.2)
                base=dict(parentId=p,objectId=ch,name="Reset_"+channel)
                await req("prepareRootDraft",**base,option=channel)
                await req("setDraftResetOriginal",**base,category=channel,expect="invalid_value")
                await req("setDraftResetOriginal",**dict(base,name="stale"),category=channel,value=False,expect="draft_mismatch")
                inactive=next(x for x in ("position","rotation","scale") if x!=channel)
                await req("setDraftResetOriginal",**base,category=inactive,value=False,expect="control_disabled")
                d=await req("setDraftResetOriginal",**base,category=channel,value=False)
                assert d["resetOriginal"] is False,d
                if channel=="rotation":
                    await req("setDraftLookAt",**base,value=True,expect="unsupported_constraint")
                    assert not (await req("draftState"))["lookAt"]
                    assert not (await req("advancedState",category=channel))["resetOriginal"]
                    passed("constraint_lifecycle_lookat_combination_guard")
                c=await req("addDraft",**base)
                assert (await req("advancedState",**key(c),category=channel))["resetOriginal"] is False
                await update(p,**{prop:driven})
                await observe(ch,channel,driven)
                c=await req("setEnabled",**key(c),value=False)
                await observe(ch,channel,driven)
                await update(p,**{prop:later})
                await asyncio.sleep(.25)
                await observe(ch,channel,driven)
                passed("constraint_no_reset_disable",channel=channel)
                if channel=="position":
                    c=await reload(c);p,ch=c["parentId"],c["objectId"]
                    base=dict(parentId=p,objectId=ch,name=c["name"])
                    assert not c["enabled"] and not (await req("advancedState",**key(c),category=channel))["resetOriginal"],c
                    await observe(ch,channel,driven)
                    passed("constraint_no_reset_native_persistence")
                c=await req("setEnabled",**key(c),value=True)
                await observe(ch,channel,later)
                await req("remove",**key(c))
                await observe(ch,channel,later)
                passed("constraint_no_reset_remove",channel=channel)
                # Restore policy through the disabled selected native draft.
                await update(ch,**{prop:original})
                await asyncio.sleep(.2)
                await req("prepareRootDraft",**base,option=channel)
                await req("setDraftResetOriginal",**base,category=channel,value=False)
                c=await req("addDraft",**base)
                await observe(ch,channel,later)
                c=await req("setEnabled",**key(c),value=False)
                await observe(ch,channel,later)
                await req("select",**key(c))
                d=await req("setDraftResetOriginal",**base,category=channel,value=True)
                assert d["resetOriginal"],d
                c=await req("updateSelectedDraft",**key(c))
                assert not c["enabled"] and (await req("advancedState",**key(c),category=channel))["resetOriginal"]
                await update(ch,**{prop:original})
                await asyncio.sleep(.2)
                c=await req("setEnabled",**key(c),value=True)
                await observe(ch,channel,later)
                c=await req("setEnabled",**key(c),value=False)
                await observe(ch,channel,original)
                c=await req("setEnabled",**key(c),value=True)
                await observe(ch,channel,later)
                await req("remove",**key(c))
                await observe(ch,channel,original)
                passed("constraint_reset_original_update",channel=channel)
            # Native smoothing uses re-enable/disconnect driver timers for all three channels.
            for channel,original,driven,axis in (
                ("position",[-5,0,0],[5,0,0],0),
                ("rotation",[0,15,0],[0,75,0],1),
                ("scale",[1,1,1],[3,3,3],0),
            ):
                prop={"position":"pos","rotation":"rot","scale":"scale"}[channel]
                await update(p,pos=[0,0,0],rot=[0,0,0],scale=[1,1,1])
                await update(ch,pos=[0,0,0],rot=[0,0,0],scale=[1,1,1])
                await update(p,**{prop:driven})
                await update(ch,**{prop:original})
                await asyncio.sleep(.2)
                base=dict(parentId=p,objectId=ch,name="Smooth_"+channel)
                await req("prepareRootDraft",**base,option=channel)
                await req("setDraftSmoothing",**base,category=channel,vector=[-1,1],expect="invalid_value")
                await req("setDraftSmoothing",**base,category=channel,vector=[4,1],expect="invalid_value")
                inactive=next(x for x in ("position","rotation","scale") if x!=channel)
                await req("setDraftSmoothing",**base,category=inactive,vector=[1,1],expect="control_disabled")
                d=await req("setDraftSmoothing",**base,category=channel,vector=[1.2,1.2])
                assert math.isclose(d["connectionTime"],1.2,abs_tol=.001) and math.isclose(d["disconnectionTime"],1.2,abs_tol=.001),d
                await req("setDraftResetOriginal",**base,category=channel,value=False,expect="unsupported_constraint")
                c=await req("addDraft",**base)
                await observe(ch,channel,driven)
                async def transition(c,start,end,enabling):
                    c=await req("setEnabled",**key(c),value=enabling)
                    timer="connectionRemaining" if enabling else "disconnectionRemaining"
                    first=await req("advancedState",**key(c),category=channel)
                    assert first[timer]>0,first
                    deadline=time.monotonic()+5
                    intermediate=None
                    margin=.1 if channel!="scale" else .04
                    while time.monotonic()<deadline:
                        x=(await req("readRoot",objectId=c["objectId"]))[channel][axis]
                        if min(start[axis],end[axis])+margin<x<max(start[axis],end[axis])-margin:
                            intermediate=x
                            break
                        await asyncio.sleep(.03)
                    assert intermediate is not None,(channel,start,end,first)
                    await observe(c["objectId"],channel,end)
                    deadline=time.monotonic()+4
                    while (await req("advancedState",**key(c),category=channel))[timer]>.001:
                        assert time.monotonic()<deadline,timer
                        await asyncio.sleep(.05)
                    return c,intermediate
                c,mid=await transition(c,driven,original,False)
                passed("constraint_smooth_native_disconnect",channel=channel,intermediate=mid)
                c,mid=await transition(c,original,driven,True)
                passed("constraint_smooth_native_connect",channel=channel,intermediate=mid)
                c,_=await transition(c,driven,original,False)
                c=await reload(c);p,ch=c["parentId"],c["objectId"]
                a=await req("advancedState",**key(c),category=channel)
                assert not c["enabled"] and math.isclose(a["connectionTime"],1.2,abs_tol=.001) and math.isclose(a["disconnectionTime"],1.2,abs_tol=.001),a
                await observe(ch,channel,original)
                c,mid=await transition(c,original,driven,True)
                c,_=await transition(c,driven,original,False)
                passed("constraint_smooth_native_persistence",channel=channel,intermediate=mid)
                await req("select",**key(c))
                base=dict(parentId=p,objectId=ch,name=c["name"])
                await req("setDraftSmoothing",**base,category=channel,vector=[0,0])
                c=await req("updateSelectedDraft",**key(c))
                a=await req("advancedState",**key(c),category=channel)
                assert a["connectionTime"]==a["disconnectionTime"]==0,a
                c=await req("setEnabled",**key(c),value=True)
                await observe(ch,channel,driven)
                await req("remove",**key(c))
                await observe(ch,channel,original)
                passed("constraint_smooth_native_reset",channel=channel)
        finally:
            await req("open");await req("search",search="")
            for c in reversed((await req("constraints"))["items"]):await req("remove",**key(c))
            for n in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=n["objectInfo"]["id"])
                assert r["type"]=="success",r
            await req("search",search=initial["search"])
            if not initial["open"]:await req("close")
            assert (await req("state"))==initial and (await raw(type="tree"))["data"]==[]
            passed("constraint_lifecycle_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
