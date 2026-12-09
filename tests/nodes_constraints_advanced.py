"""Position advanced controls and rotation/scale draft callbacks on disposable roots."""
import asyncio,json,math,time
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="nodesConstraints",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p): print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def key(c): return {k:c[k] for k in ("row","parentId","objectId","name")}
        async def update(oid,**v):
            r=await raw(type="update",command="transform",id=oid,**v)
            assert r["type"]=="success",r
        def near(a,b,tol=.02): return all(math.isclose(x,y,abs_tol=tol) for x,y in zip(a,b))
        async def observe(oid,channel,v,timeout=5):
            end=time.monotonic()+timeout
            while True:
                t=await req("readRoot",objectId=oid)
                if near(t[channel],v): break
                assert time.monotonic()<end,(t,v)
                await asyncio.sleep(.05)
            tree=(await raw(type="tree",id=oid))["data"][0]["objectInfo"]["transform"]
            assert near(tree[{"position":"pos","rotation":"rot","scale":"scale"}[channel]],v),tree
            return t[channel]
        initial=await req("state")
        assert initial["total"]==0 and (await raw(type="tree"))["data"]==[]
        ids=[]
        await req("open")
        await req("search",search="")
        try:
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            p,ch=ids
            await asyncio.sleep(.5)
            base=dict(parentId=p,objectId=ch)
            for mode,value,change,expected in [
                ("rotation",[0,15,0],dict(rot=[0,45,0]),[0,60,0]),
                ("scale",[1.5,2,2.5],dict(scale=[2,2,2]),[3,4,5])]:
                await update(p,pos=[0,0,0],rot=[0,0,0],scale=[1,1,1])
                await update(ch,pos=[0,0,0],rot=[0,0,0],scale=[1,1,1])
                await asyncio.sleep(.2)
                await req("prepareRootDraft",**base,option=mode,name=mode)
                await req("setDraftOffset",**base,option=mode,vector=value)
                c=await req("addDraft",**base,name=mode)
                await update(p,**change)
                v=await observe(ch,mode,expected)
                await req("setEnabled",**key(c),value=False)
                await req("select",**key(c))
                offset=[0,30,0] if mode=="rotation" else [2,2,2]
                await req("setDraftOffset",**base,option=mode,vector=offset)
                c=await req("updateSelectedDraft",**key(c))
                assert not c["enabled"],c
                await req("setEnabled",**key(c),value=True)
                expected2=[0,75,0] if mode=="rotation" else [4,4,4]
                await observe(ch,mode,expected2)
                await req("remove",**key(c))
                passed("rotation_scale_draft_update",mode=mode,readback=v,updated=expected2)
            for mode in ("factor","mirror","axes","damping"):
                await update(p,pos=[1,2,3],rot=[0,0,0],scale=[1,1,1])
                await update(ch,pos=[-2,-1,0],rot=[0,0,0],scale=[1,1,1])
                await asyncio.sleep(.25)
                args=dict(base,name=mode)
                await req("prepareRootDraft",**args,option="position")
                await req("setPositionAdvanced",**args,option="factor",number=5,expect="invalid_value")
                await req("setPositionAdvanced",**args,option="axes",vector=[1,2,0],expect="invalid_value")
                payload={"factor":dict(number=2),"mirror":dict(value=True),"axes":dict(vector=[1,0,1]),"damping":dict(number=4)}[mode]
                a=await req("setPositionAdvanced",**args,option=mode,**payload)
                c=await req("addDraft",**args)
                actual=await req("advancedState",**key(c))
                for k in ("mirror","factor","damping","axes"): assert a[k]==actual[k],(a,actual)
                await observe(ch,"position",[1,-1,3] if mode=="axes" else [1,2,3])
                await update(p,pos=[4,5,6])
                if mode=="damping":
                    first=(await req("readRoot",objectId=ch))["position"]
                    assert 1<=first[0]<3.99,first
                    expected=[4,5,6]
                else:
                    expected={"factor":[7,8,9],"mirror":[-2,-1,0],"axes":[4,-1,6]}[mode]
                v=await observe(ch,"position",expected)
                await req("setEnabled",**key(c),value=False)
                await observe(ch,"position",[-2,-1,0])
                await req("remove",**key(c))
                passed("advanced_position_native_driver",mode=mode,readback=v)
        finally:
            await req("search",search="")
            for r in reversed((await req("constraints"))["items"]): await req("remove",**key(r))
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            await req("search",search=initial["search"])
            if not initial["open"]: await req("close")
            assert (await req("state"))==initial and (await raw(type="tree"))["data"]==[]
            passed("advanced_fixture_cleanup")
if __name__=="__main__": asyncio.run(main())
