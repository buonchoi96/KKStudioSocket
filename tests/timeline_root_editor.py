"""Qualify Timeline root transform editor on ordinary disposable Cube and Folder fixtures."""
import asyncio
import json
import math
import time
import websockets

def near(a,b,tol=.015):
    return len(a)==len(b) and all(abs(x-y)<tol for x,y in zip(a,b))

def evaluate(keys,t):
    for a,b in zip(keys,keys[1:]):
        if a["time"]<=t<=b["time"]:
            dt=b["time"]-a["time"]; u=(t-a["time"])/dt
            return (2*u**3-3*u*u+1)*a["value"]+(u**3-2*u*u+u)*dt*a["outTangent"]+(-2*u**3+3*u*u)*b["value"]+(u**3-u*u)*dt*b["inTangent"]
    raise AssertionError(t)

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p)); r=json.loads(await asyncio.wait_for(ws.recv(),15))
            assert r["type"]=="success",r
            return r
        async def req(action,adapter="timeline",expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter=adapter,action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),15))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        async def state(oid):
            r=await req("readTransform",adapter="nativeWorkspace",objectId=oid)
            assert r["root"],r
            return r
        model_only_scale_ids=set()
        async def check(oid,model,expected):
            key,actual={"position":("modelPosition","localPosition"),"rotation":("modelRotation","localEulerAngles"),"scale":("modelScale","localScale")}[model]
            deadline=time.monotonic()+3
            while True:
                r=await state(oid)
                if model=="scale" and oid in model_only_scale_ids:
                    # Native AddObjectFolder.Load explicitly disables scaling.
                    if near(r[key],expected) and near(r[actual],[1,1,1]):return r[key]
                elif near(r[key],expected) and near(r[actual],expected):return r[actual]
                assert time.monotonic()<deadline,(model,expected,r)
                await asyncio.sleep(.05)
        async def update(oid,model,value):
            key={"position":"pos","rotation":"rot","scale":"scale"}[model]
            await raw(type="update",command="transform",id=oid,**{key:value})
            await check(oid,model,value)
        async def seek(t):
            await req("seek",number=0 if t else 1)
            await req("seek",number=t)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        initial=await req("state")
        assert not initial["playing"] and initial["tracks"]==0 and (await raw(type="tree"))["data"]==[],initial
        menu=await req("menu",adapter="nativeWorkspace")
        ids=[]; tracks=[]
        try:
            await req("open")
            await req("keyframeEditorState",expect="control_disabled")
            for kind,create in [
                ("cube",dict(type="add",command="item",group=0,category=0,itemId=1)),
                ("folder",dict(type="add",command="folder",name="TimelineRootEditorFixture"))
            ]:
                oid=(await raw(**create))["objectId"]
                ids.append(oid)
                if kind=="folder":model_only_scale_ids.add(oid)
                await req("selectObject",objectId=oid)
                deadline=time.monotonic()+5
                while (await req("state")).get("selectedObjectId")!=oid:
                    assert time.monotonic()<deadline,"Native selection did not propagate"
                    await asyncio.sleep(.05)
                for model,a,b,c in [
                    ("position",[0,0,0],[2,4,6],[4,8,12]),
                    ("rotation",[0,0,0],[0,90,0],[0,120,0]),
                    ("scale",[1,1,1],[2,3,4],[3,4,5])
                ]:
                    t=await req("addObjectTransformTrack",objectId=oid,option=model)
                    tid=t["trackId"];tracks.append(tid)
                    assert t["objectId"]==oid and t["writable"],t
                    for tm,v in [(0,a),(2,b)]:
                        await update(oid,model,v)
                        await req("addKeyframe",trackId=tid,number=tm)
                    async def at(f,end=b,duration=2):
                        await seek(f*duration)
                        return await check(oid,model,[x+(y-x)*f for x,y in zip(a,end)])
                    async def interp(f,normalized,end=b,duration=2):
                        await seek(f*duration)
                        return await check(oid,model,[x+(y-x)*normalized for x,y in zip(a,end)])
                    await req("selectKeyframe",trackId=tid,number=0)
                    for preset,factor in [("line",.25),("top",.4375),("bottom",.0625),("hermite",.15625),("stairs",0)]:
                        s=await req("applyCurvePreset",option=preset)
                        assert abs(s["samples"][1]-factor)<.001,(preset,s)
                        await interp(.25,factor)
                    await req("applyCurvePreset",option="not-a-preset",expect="invalid_value")
                    top=await req("applyCurvePreset",option="top")
                    await req("copyCurve")
                    await req("applyCurvePreset",option="bottom")
                    s=await req("pasteCurve")
                    assert s["curve"]==top["curve"],s
                    await interp(.25,.4375)
                    s=await req("invertCurve")
                    assert abs(s["samples"][1]-.0625)<.001,s
                    await interp(.25,.0625)
                    passed("root_editor_native_presets_clipboard_invert",fixture=kind,model=model)
                    await req("applyCurvePreset",option="line")
                    k=dict(trackId=tid,number=0)
                    await req("addCurvePoint",trackId=tid,number=2,vector=[.5,.2],expect="keyframe_not_found")
                    s=await req("addCurvePoint",**k,vector=[.5,.2])
                    assert s["selectedPoint"]==1 and len(s["curve"])==3,s
                    await interp(.5,.2)
                    await req("addCurvePoint",**k,vector=[.5,.3],expect="point_exists")
                    await req("selectCurvePoint",**k,row=0,destination=0)
                    await req("removeCurvePoint",**k,row=0,destination=0,expect="control_disabled")
                    await req("setCurvePoint",**k,row=1,destination=.5,option="value",vector=[.8],expect="control_disabled")
                    await req("selectCurvePoint",**k,row=1,destination=.5)
                    await req("selectCurvePoint",**k,row=1,destination=.7,expect="row_mismatch")
                    s=await req("setCurvePoint",**k,row=1,destination=.5,option="time",vector=[.75])
                    assert abs(s["curve"][1]["time"]-.75)<.001,s
                    await interp(.75,.2)
                    s=await req("setCurvePoint",**k,row=1,destination=.75,option="value",vector=[.8])
                    await interp(.75,.8)
                    for option,angle,slope in [("inTangent",45,1),("outTangent",-45,-1)]:
                        s=await req("setCurvePoint",**k,row=1,destination=.75,option=option,vector=[angle])
                        assert abs(s["curve"][1][option]-slope)<.001,s
                    for f in (.375,.875):
                        await interp(f,evaluate(s["curve"],f))
                    s=await req("removeCurvePoint",**k,row=1,destination=.75)
                    assert len(s["curve"])==2 and s["selectedPoint"]==-1,s
                    await at(.5)
                    passed("root_editor_native_curve_points",fixture=kind,model=model)
                    await req("selectKeyframe",trackId=tid,number=2)
                    await update(oid,model,c)
                    s=await req("useCurrentKeyframeValue")
                    assert s["trackId"]==tid and s["time"]==2,s
                    await at(.5,end=c)
                    await seek(0)
                    await req("useCurrentKeyframeTime",expect="keyframe_exists")
                    assert [k["time"] for k in (await req("keyframes",trackId=tid))["items"]]==[0,2]
                    await seek(3)
                    s=await req("useCurrentKeyframeTime")
                    assert s["time"]==3 and s["trackId"]==tid,s
                    assert [k["time"] for k in (await req("keyframes",trackId=tid))["items"]]==[0,3]
                    actual=await at(.5,end=c,duration=3)
                    passed("root_editor_native_capture_value_time",fixture=kind,model=model,midpoint=actual)
                    if kind=="folder" and model=="scale":
                        r=await state(oid)
                        assert near(r["modelScale"],[2,2.5,3]) and near(r["localScale"],[1,1,1]),r
                        print(json.dumps(dict(test="root_folder_scale_native_limit",status="OBSERVED",modelScale=r["modelScale"],localScale=r["localScale"])),flush=True)
                    await req("removeTrack",trackId=tid)
                    tracks.remove(tid)
                model_only_scale_ids.discard(oid)
                await raw(type="delete",id=oid);ids.remove(oid)
        finally:
            await req("open");await req("pause")
            for t in (await req("tracks"))["items"]:
                if t["trackId"] in tracks:await req("removeTrack",trackId=t["trackId"])
            for oid in ids:await raw(type="delete",id=oid)
            await req("seek",number=initial["time"])
            await req("setTab",adapter="nativeWorkspace",option=menu["tab"])
            if not initial["open"]:await req("close")
            final=await req("state")
            assert final["tracks"]==0 and final["open"]==initial["open"] and (await raw(type="tree"))["data"]==[],final
            passed("root_editor_fixture_restored")
if __name__=="__main__":asyncio.run(main())
