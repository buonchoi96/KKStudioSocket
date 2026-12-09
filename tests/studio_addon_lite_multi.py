"""Native multi-root gestures, compound undo/redo and typed StudioAddonLite config."""
import asyncio,json,math
import websockets

def near(a,b,tol=.002):
    return len(a)==len(b) and all(math.isclose(x,y,abs_tol=tol,rel_tol=1e-5) for x,y in zip(a,b))
def transform_equal(a,b):
    return near(a["pos"],b["pos"]) and near(a["scale"],b["scale"]) and all(abs((x-y+180)%360-180)<.1 for x,y in zip(a["rot"],b["rot"]))

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),15))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="studioAddonLite",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r;return
            assert r["type"]=="success",r;return r["data"]
        async def tree(oid):
            r=await raw(type="tree",id=oid);assert r["type"]=="success",r;return r["data"][0]["objectInfo"]["transform"]
        async def snapshots(ids):return {i:await tree(i) for i in ids}
        async def set_transform(oid,pos,rot,scale):
            r=await raw(type="update",command="transform",id=oid,pos=pos,rot=rot,scale=scale);assert r["type"]=="success",r
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        assert (await raw(type="tree"))["data"]==[]
        original=await req("config")
        ratios={x["name"]:x for x in original["ratios"]}
        shortcuts={x["name"]:x for x in original["shortcuts"]}
        assert len(ratios)==3 and len(shortcuts)==12,original
        ids=[]
        try:
            for name,x in ratios.items():
                n=(x["minimum"]+x["maximum"])*.25
                changed=await req("setRatio",name=name,number=n)
                assert next(r for r in changed["ratios"] if r["name"]==name)["value"]==n,changed
                await req("setRatio",name=name,number=x["maximum"]+1,expect="invalid_value")
                reset=await req("resetRatio",name=name)
                assert next(r for r in reset["ratios"] if r["name"]==name)["value"]==x["defaultValue"]
                await req("setRatio",name=name,number=x["value"])
                passed("studio_addon_native_ratio_config",name=name,value=n)
            for name,x in shortcuts.items():
                choice="F10 + LeftControl + LeftShift"
                changed=await req("setShortcut",name=name,option=choice)
                actual=next(r for r in changed["shortcuts"] if r["name"]==name)
                assert set(k.strip() for k in actual["value"].split("+"))==set(k.strip() for k in choice.split("+")),actual
                if x["mode"]=="rotate":assert actual["cached"]==actual["value"],actual
                else:assert "cached" not in actual or actual["cached"] is None
                other=next(r for r in changed["shortcuts"] if r["mode"]==x["mode"] and r["name"]!=name)
                await req("setShortcut",name=other["name"],option=choice,expect="shortcut_conflict")
                await req("setShortcut",name=name,option="F10 + F10",expect="invalid_value")
                reset=await req("resetShortcut",name=name)
                r=next(r for r in reset["shortcuts"] if r["name"]==name)
                assert r["value"]==x["defaultValue"],r
                if x["mode"]=="rotate":assert r["cached"]==r["value"],r
                await req("setShortcut",name=name,option=x["value"])
                passed("studio_addon_native_shortcut_config",name=name,mode=x["mode"],actual=actual["value"])
            # Same key across distinct native modes is intentionally permitted.
            move=next(x for x in shortcuts.values() if x["mode"]=="move")
            scale=next(x for x in shortcuts.values() if x["mode"]=="scale")
            await req("setShortcut",name=move["name"],option="F11")
            await req("setShortcut",name=scale["name"],option="F11")
            await req("setShortcut",name=move["name"],option=move["value"])
            await req("setShortcut",name=scale["name"],option=scale["value"])
            passed("studio_addon_shortcut_mode_scope")
            for _ in range(3):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1);assert r["type"]=="success",r;ids.append(r["objectId"])
            a,b,c=ids
            selected=[a,b]
            await set_transform(a,[1,2,3],[0,0,0],[1,2,3])
            await set_transform(b,[4,2,3],[0,0,0],[2,1,1])
            await set_transform(c,[-7,-8,-9],[10,20,30],[1,1,1])
            await asyncio.sleep(.25)
            await req("selectMany",objectIds=[a,a],expect="invalid_value")
            s=await req("selectMany",objectIds=selected)
            assert set(s["selectedIds"])==set(selected),s
            await req("moveMany",objectIds=[a,c],vector=[0,.2,0],expect="selection_mismatch")
            await req("rotateWorldMany",objectIds=selected,objectId=c,vector=[0,.2,0],expect="selection_mismatch")
            await req("moveMany",objectIds=selected,vector=[.2,.2,0],expect="invalid_value")
            passed("studio_addon_multi_selection_guards")
            await req("setRatio",name="MOVE_RATIO",number=4)
            await req("setRatio",name="ROTATE_RATIO",number=90)
            await req("setRatio",name="SCALE_RATIO",number=.5)
            s=await req("state");speed=s["speed"]
            assert speed>0,s
            untouched=await tree(c)
            async def gesture(action,vector,expected,**kwargs):
                before=await snapshots(selected)
                r=await req(action,objectIds=selected,vector=vector,**kwargs)
                after=await snapshots(selected)
                assert all(transform_equal(after[i],expected[i]) for i in selected),(r,after,expected)
                assert all(transform_equal(row,after[row["objectId"]]) and near(row["worldPosition"],after[row["objectId"]]["pos"]) and near(row["localScale"],after[row["objectId"]]["scale"]) for row in r["items"]),r
                token=r["historyToken"]
                await req("undoMany",objectIds=selected,itemKey="wrong",expect="history_mismatch")
                await req("undoMany",objectIds=selected,itemKey=token)
                assert all(transform_equal(x,before[i]) for i,x in (await snapshots(selected)).items()),before
                await req("redoMany",objectIds=list(reversed(selected)),itemKey=token)
                assert all(transform_equal(x,after[i]) for i,x in (await snapshots(selected)).items()),after
                assert transform_equal(await tree(c),untouched)
                return after,token
            before=await snapshots(selected)
            expected={i:dict(t,pos=[t["pos"][0],t["pos"][1]+.2*4*speed,t["pos"][2]]) for i,t in before.items()}
            after,token=await gesture("moveMany",[0,.2,0],expected)
            passed("studio_addon_native_multi_move_undo_redo",delta=.2*4*speed)
            before=after
            expected={i:dict(t,rot=[0,.2*90*speed,0]) for i,t in before.items()}
            after,token=await gesture("rotateLocalMany",[0,.2,0],expected)
            passed("studio_addon_native_multi_local_rotation_undo_redo")
            before=after
            expected={i:dict(t,scale=[v*(1+.2*.5*speed) for v in t["scale"]]) for i,t in before.items()}
            after,token=await gesture("scaleMany",[.2,.2,.2],expected)
            passed("studio_addon_native_multi_scale_undo_redo")
            # Rotate the two roots about the first exact pivot using the native compound history.
            before=after
            angle=.3*90*speed;rad=math.radians(angle);pivot=before[a]["pos"]
            expected={}
            for i,t in before.items():
                x,y,z=(v-w for v,w in zip(t["pos"],pivot))
                expected[i]=dict(t,pos=[pivot[0]+x*math.cos(rad)+z*math.sin(rad),pivot[1]+y,pivot[2]-x*math.sin(rad)+z*math.cos(rad)],rot=[0,(t["rot"][1]+angle)%360,0])
            after,token=await gesture("rotateWorldMany",[0,.3,0],expected,objectId=a)
            passed("studio_addon_native_multi_world_pivot_compound_undo_redo",pivot=pivot,second=after[b]["pos"],degrees=angle)
            await set_transform(b,[99,98,97],after[b]["rot"],after[b]["scale"])
            await req("undoMany",objectIds=selected,itemKey=token,expect="history_mismatch")
            assert near((await tree(b))["pos"],[99,98,97])
            passed("studio_addon_multi_stale_history_guard")
        finally:
            for x in original["ratios"]:await req("setRatio",name=x["name"],number=x["value"])
            for x in original["shortcuts"]:await req("setShortcut",name=x["name"],option=x["value"])
            restored=await req("config")
            assert restored==original,restored
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid);assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[]
            passed("studio_addon_multi_config_cleanup")
if __name__=="__main__":asyncio.run(main())
