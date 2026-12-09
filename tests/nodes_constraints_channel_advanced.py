"""Native rotation and scale advanced constraints on isolated disposable roots."""
import asyncio,json,math,time
import websockets
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="nodesConstraints",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def key(c):return {k:c[k] for k in ("row","parentId","objectId","name")}
        def near(a,b,channel):
            return all(abs(((x-y+180)%360)-180)<.06 if channel=="rotation" else math.isclose(x,y,abs_tol=.025) for x,y in zip(a,b))
        async def update(oid,**v):
            r=await raw(type="update",command="transform",id=oid,**v);assert r["type"]=="success",r
        async def observe(oid,channel,target):
            end=time.monotonic()+6
            while True:
                root=await req("readRoot",objectId=oid)
                if near(root[channel],target,channel):break
                assert time.monotonic()<end,(root,target)
                await asyncio.sleep(.06)
            r=await raw(type="tree",id=oid);v=r["data"][0]["objectInfo"]["transform"][{"rotation":"rot","scale":"scale"}[channel]]
            assert near(v,target,channel),(v,target)
            return root[channel]
        initial=await req("state");assert initial["total"]==0 and (await raw(type="tree"))["data"]==[]
        ids=[];await req("open");await req("search",search="")
        try:
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;ids.append(r["objectId"])
            p,ch=ids;await asyncio.sleep(.5)
            for channel in ("rotation","scale"):
                for mode in ("factor","mirror","axes","damping"):
                    parent=dict(pos=[0,0,0],rot=[0,0,0],scale=[1,1,1])
                    baseline=[0,10,0] if channel=="rotation" else [1,1.5,1]
                    child=dict(pos=[1,1,1],rot=baseline if channel=="rotation" else [0,0,0],scale=baseline if channel=="scale" else [1,1,1])
                    await update(p,**parent);await update(ch,**child);await asyncio.sleep(.2)
                    name=channel+"_"+mode;base=dict(parentId=p,objectId=ch,name=name)
                    await req("prepareRootDraft",**base,option=channel)
                    await req("setChannelAdvanced",**base,category="not-a-channel",option="factor",number=1,expect="invalid_value")
                    await req("setChannelAdvanced",**base,category=channel,option="factor",number=5,expect="invalid_value")
                    payload={"factor":dict(number=.5 if channel=="rotation" else 2),"mirror":dict(value=True),"axes":dict(vector=[1,0,1]),"damping":dict(number=2 if channel=="rotation" else 1.5)}[mode]
                    draft=await req("setChannelAdvanced",**base,category=channel,option=mode,**payload)
                    c=await req("addDraft",**base)
                    adv=await req("advancedState",**key(c),category=channel)
                    assert all(draft[k]==adv[k] for k in ("factor","mirror","axes","damping")),(draft,adv)
                    start=[0,10,0] if mode=="axes" and channel=="rotation" else [1,1.5,1] if mode=="axes" else [0,0,0] if channel=="rotation" else [1,1,1]
                    await observe(ch,channel,start)
                    if channel=="rotation":
                        await update(p,rot=[0,30,0])
                        expected={"factor":[0,15,0],"mirror":[0,330,0],"axes":[0,10,0],"damping":[0,30,0]}[mode]
                    else:
                        await update(p,scale=[2,2,2])
                        expected={"factor":[4,4,4],"mirror":[.5,.5,.5],"axes":[2,1.5,2],"damping":[2,2,2]}[mode]
                    if mode=="damping":
                        # Native factor is 1-exp(-damp*deltaTime). Use a wider
                        # observation interval on slow hosts, not a relaxed endpoint.
                        axis=1 if channel=="rotation" else 0
                        margin=.1 if channel=="rotation" else .03
                        deadline=time.monotonic()+4
                        intermediate=None
                        while time.monotonic()<deadline:
                            first=(await req("readRoot",objectId=ch))[channel]
                            if start[axis]+margin<first[axis]<expected[axis]-margin:
                                intermediate=first
                                break
                            assert not near(first,expected,channel),("Missed native damping observation interval",first)
                            await asyncio.sleep(.03)
                        assert intermediate is not None,first
                    actual=await observe(ch,channel,expected)
                    c=await req("setEnabled",**key(c),value=False)
                    await observe(ch,channel,baseline)
                    if mode=="factor":
                        await req("select",**key(c))
                        await req("setChannelAdvanced",**base,category=channel,option="factor",number=1)
                        c=await req("updateSelectedDraft",**key(c))
                        assert not c["enabled"],c
                        c=await req("setEnabled",**key(c),value=True)
                        # Disabled native update re-captures current parent baseline.
                        updated=[0,30,0] if channel=="rotation" else [2,2,2]
                        await observe(ch,channel,updated)
                        passed("native_advanced_disabled_update",channel=channel,readback=updated)
                        c=await req("setEnabled",**key(c),value=False)
                    await req("remove",**key(c))
                    passed("native_advanced_channel_driver",channel=channel,mode=mode,readback=actual)
        finally:
            await req("search",search="")
            for c in reversed((await req("constraints"))["items"]):await req("remove",**key(c))
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            await req("search",search=initial["search"])
            if not initial["open"]:await req("close")
            assert (await req("state"))==initial and (await raw(type="tree"))["data"]==[]
            passed("advanced_channel_fixture_cleanup")
if __name__=="__main__":asyncio.run(main())
