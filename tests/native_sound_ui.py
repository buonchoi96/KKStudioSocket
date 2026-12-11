"""Native Sound panels, stock catalogs and actual AudioSource playback."""
import asyncio,json,time,os
import websockets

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
        async def req(action,**p):return await raw(type="ui",adapter="nativeSound",action=action,**p)
        async def root(action,**p):return await raw(type="ui",adapter="nativeWorkspace",action=action,**p)
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def until(name,check,timeout=12):
            end=time.monotonic()+timeout
            while True:
                s=await req("state",name=name)
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.15)
        assert await raw(type="tree")==[]
        original=await root("menu")
        await root("setTab",option="none")
        await req("panels",expect="window_closed")
        await root("setTab",option="sound")
        p0=await req("panels")
        initial={}
        panel_ids={p["id"]:p["row"] for p in p0["panels"]}
        print(json.dumps(dict(test="native_sound_panel_inventory",status="OBSERVED",panels=p0)),flush=True)
        async def open_panel(name):
            p=await req("panels")
            return await req("setPanel",row=p["selected"],number=panel_ids[name])
        async def choose(name,target):
            cat=await req("catalog",name=name,limit=200)
            item=next(x for x in cat["items"] if x["id"]==target)
            return await req("select",name=name,row=cat["current"],objectId=target,itemKey=item["itemKey"])
        try:
            assert {"bgm","env","outside"}<=set(panel_ids),p0
            await req("setPanel",row=999,number=0,expect="selection_mismatch")
            await req("setPanel",row=p0["selected"],number=len(p0["panels"]),expect="invalid_value")
            for p in p0["panels"]:
                current=await req("panels")
                if not p["apiEnabled"]:
                    await req("setPanel",row=current["selected"],number=p["row"],expect="control_disabled")
                    passed("native_sound_panel_disabled_guard",panel=p["id"])
                    continue
                if not p["enabled"]:assert p["bindingVerified"] and p["interactable"],p
                s=await open_panel(p["id"])
                assert s["selected"]==p["row"] and s["panels"][p["row"]]["visible"],s
                s=await req("setPanel",row=s["selected"],number=-1)
                assert s["selected"]==-1 and not any(x["visible"] for x in s["panels"]),s
                passed("native_sound_panel_transition",panel=p["id"])
            for name in ("bgm","env","outside"):
                if not p0["panels"][panel_ids[name]]["apiEnabled"]:continue
                await open_panel(name)
                s=await req("state",name=name);initial[name]=s
                print(json.dumps(dict(test="native_sound_initial",status="OBSERVED",channel=name,state=s)),flush=True)
                assert not s["modelPlaying"],"Do not mutate a non-disposable playback session"
                assert not s["sourcePlaying"],s
                s=await req("setExpanded",name=name,value=False)
                assert not s["expanded"] and s["expansionSpriteMatches"],s
                s=await req("setExpanded",name=name,value=True)
                assert s["expanded"] and s["expansionSpriteMatches"],s
                passed("native_sound_expansion",channel=name)
                if s["eventControls"]["repeat"]["apiEnabled"]:
                    for v in (not initial[name]["repeat"],initial[name]["repeat"]):
                        s=await req("setRepeat",name=name,value=v)
                        assert s["repeat"]==v and s["repeatSpriteMatches"],s
                    passed("native_sound_repeat",channel=name)
                else:
                    await req("setRepeat",name=name,value=not s["repeat"],expect="control_disabled")
                    passed("native_sound_repeat_disabled_guard",channel=name)
                if name=="outside" and os.environ.get("KKSTUDIOSOCKET_VERIFY_EXTERNAL_AUDIO")=="1":
                    fixture=os.environ["KKSTUDIOSOCKET_AUDIO_FIXTURE_NAME"]
                    cat=await req("catalog",name=name,limit=200)
                    matches=[x for x in cat["items"] if x["asset"]==fixture]
                    assert len(matches)==1 and matches[0]["itemKey"] and matches[0]["enabled"],cat
                    item=matches[0]
                    assert s["row"]==-1 and not s["externalFile"] and s["externalManagerSources"]==0,s
                    args=dict(name=name,row=item["id"],itemKey=item["itemKey"])
                    await req("select",name=name,row=s["row"],objectId=item["id"],itemKey="stale",expect="selection_mismatch")
                    try:
                        s=await req("select",name=name,row=s["row"],objectId=item["id"],itemKey=item["itemKey"])
                        assert s["row"]==item["id"] and s["selectedIds"]==[item["id"]] and s["externalFile"]==fixture and not s["modelPlaying"],s
                        passed("native_external_audio_selection")
                        await req("play",name=name,row=item["id"],itemKey="stale",expect="selection_mismatch")
                        if s["eventControls"]["repeat"]["apiEnabled"]:
                            await req("setRepeat",name=name,value=False)
                        await req("play",**args)
                        s=await until(name,lambda x:x["modelPlaying"] and x["sourcePlaying"] and x["indicator"] and x["externalActiveSources"]==1)
                        assert s["clip"]==fixture[:-4] and abs(s["clipLength"]-5)<.05 and s["externalManagerSources"]==1 and s["sourceLoop"]==s["repeat"],s
                        t=s["time"]
                        s=await until(name,lambda x:x["sourcePlaying"] and x["time"]>t+.05)
                        passed("native_external_audio_play",duration=s["clipLength"],time=s["time"])
                        if s["eventControls"]["repeat"]["apiEnabled"]:
                            await req("setRepeat",name=name,value=True,row=item["id"],itemKey="stale",expect="selection_mismatch")
                            for repeat in (True, False, initial[name]["repeat"]):
                                s=await req("setRepeat",**args,value=repeat)
                                assert s["repeat"]==repeat and s["sourceLoop"]==repeat and s["repeatSpriteMatches"],s
                            passed("native_external_audio_live_repeat")
                        await req("pause",**args,expect="unsupported_control")
                        await req("stop",**args)
                        s=await until(name,lambda x:not x["modelPlaying"] and not x["sourcePlaying"] and not x["indicator"] and x["externalManagerSources"]==0)
                        passed("native_external_audio_stop")
                    finally:
                        s=await req("state",name=name)
                        if s["modelPlaying"]:
                            await req("stop",**args)
                            s=await until(name,lambda x:not x["modelPlaying"] and x["externalManagerSources"]==0)
                        if s["row"]==item["id"]:
                            s=await req("select",**args,objectId=-1)
                        assert s["row"]==-1 and not s["externalFile"] and not s["selectedIds"] and not s["modelPlaying"] and s["externalManagerSources"]==0,s
                    passed("native_external_audio_restore")
                    continue
                if name=="outside":
                    await req("play",name=name,row=s["row"],expect="unsupported_control")
                    await req("pause",name=name,row=s["row"],expect="unsupported_control")
                    passed("native_sound_external_guard")
                    continue
                cat=await req("catalog",name=name,limit=200)
                availability=await req("catalogAvailability",name=name)
                assert availability["id"]==name and availability["uiCount"]==cat["total"] and availability["current"]==cat["current"],availability
                assert availability["identicalIds"] and availability["matchingRows"]==cat["total"]==availability["modelCount"],availability
                assert availability["enabledRows"]==sum(x["enabled"] for x in cat["items"]),availability
                assert availability["selectedAsset"]==any(x["id"]==cat["current"] for x in cat["items"]),availability
                assert availability["playBinding"] and availability["stopBinding"],availability
                assert availability["panelActive"] and availability["expanded"],availability
                assert availability["reason"]==("catalog_present" if cat["total"] else "empty_native_catalog"),availability
                assert await req("catalog",name=name,limit=200)==cat
                print(json.dumps(dict(test="native_sound_catalog_availability",status="OBSERVED",channel=name,availability=availability)),flush=True)
                passed("native_sound_catalog_availability",channel=name,modelCount=availability["modelCount"])
                if name=="env" and not cat["total"]:
                    before=await req("state",name=name)
                    await req("play",name=name,row=cat["current"],expect="invalid_value")
                    await req("select",name=name,row=cat["current"],objectId=0,itemKey="missing",expect="invalid_value")
                    assert await req("state",name=name)==before
                    passed("native_sound_empty_env_guards")
                if name=="env" and cat["total"]<2:
                    print(json.dumps(dict(test="native_sound_env_catalog_limited",status="OBSERVED",catalog=cat)),flush=True)
                    continue
                assert cat["total"]>=2 and all(x["asset"] for x in cat["items"]),cat
                page=await req("catalog",name=name,offset=1,limit=1)
                assert page["items"]==cat["items"][1:2] and page["total"]==cat["total"],page
                item=next(x for x in cat["items"] if x["id"]!=cat["current"] and x["enabled"])
                await req("select",name=name,row=999,objectId=item["id"],itemKey=item["itemKey"],expect="selection_mismatch")
                await req("select",name=name,row=cat["current"],objectId=item["id"],itemKey="stale",expect="selection_mismatch")
                s=await choose(name,item["id"])
                assert s["row"]==item["id"] and s["selectedIds"]==[item["id"]] and not s["modelPlaying"],s
                passed("native_sound_catalog_selection",channel=name,rows=cat["total"],selected=item["id"])
                await req("play",name=name,row=-123,expect="selection_mismatch")
                if s["eventControls"]["repeat"]["apiEnabled"]:await req("setRepeat",name=name,value=True)
                await req("play",name=name,row=item["id"])
                s=await until(name,lambda x:x["modelPlaying"] and x["sourcePlaying"] and x["hasClip"] and x["indicator"])
                assert s["clipLength"]>0 and s["sourceLoop"]==s["repeat"] and s["clip"],s
                assert s["clip"].lower()==item["asset"].lower(),(s,item)
                t=s["time"]
                s=await until(name,lambda x:x["sourcePlaying"] and x["time"]>t+.05)
                passed("native_sound_play",channel=name,clip=s["clip"],seconds=s["clipLength"])
                if s["eventControls"]["repeat"]["apiEnabled"]:
                    s=await req("setRepeat",name=name,value=False)
                    assert not s["repeat"] and s["sourceLoop"] is False and s["repeatSpriteMatches"],s
                    s=await req("setRepeat",name=name,value=True)
                    assert s["sourceLoop"] and s["repeatSpriteMatches"],s
                    passed("native_sound_live_repeat",channel=name)
                if name=="bgm" and s["eventControls"]["pause"]["apiEnabled"]:
                    await req("pause",name=name,row=item["id"])
                    s=await until(name,lambda x:x["paused"] and x["modelPlaying"] and not x["sourcePlaying"])
                    await req("play",name=name,row=item["id"])
                    s=await until(name,lambda x:x["sourcePlaying"] and not x["paused"])
                    passed("native_sound_pause_resume",channel=name)
                elif name=="bgm":
                    await req("pause",name=name,row=item["id"],expect="control_disabled")
                    assert (await req("state",name=name))["sourcePlaying"]
                    passed("native_sound_pause_disabled_guard",channel=name)
                else:
                    await req("pause",name=name,row=item["id"],expect="unsupported_control")
                    assert (await req("state",name=name))["sourcePlaying"]
                    passed("native_sound_env_pause_guard")
                await req("stop",name=name,row=item["id"])
                s=await until(name,lambda x:not x["modelPlaying"] and not x["sourcePlaying"] and not x["indicator"])
                assert not s["paused"],s
                passed("native_sound_stop",channel=name)
        finally:
            for name,s0 in initial.items():
                await open_panel(name)
                await req("setExpanded",name=name,value=True)
                s=await req("state",name=name)
                if s["modelPlaying"] and name!="outside":
                    await req("stop",name=name,row=s["row"])
                    await until(name,lambda x:not x["modelPlaying"] and not x["sourcePlaying"])
                if name!="outside" and s["row"]!=s0["row"]:
                    await choose(name,s0["row"])
                if s["repeat"]!=s0["repeat"]:await req("setRepeat",name=name,value=s0["repeat"])
                await req("setExpanded",name=name,value=s0["expanded"])
                s=await req("state",name=name)
                assert s["row"]==s0["row"] and s["repeat"]==s0["repeat"] and s["expanded"]==s0["expanded"] and s["modelPlaying"]==s0["modelPlaying"],(s0,s)
            p=await req("panels")
            await req("setPanel",row=p["selected"],number=p0["selected"])
            await root("setTab",option=original["tab"])
            assert await raw(type="tree")==[]
        passed("native_sound_restoration")
if __name__=="__main__":asyncio.run(main())
