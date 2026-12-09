"""Native voice and pose registration verification using runner-owned stock fixtures only."""
import asyncio
import hashlib
import json
import pathlib
import shutil
import sys

import websockets


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


async def main():
    fixture_id, stage_arg, game_arg = sys.argv[1:]
    stage, game = pathlib.Path(stage_arg), pathlib.Path(game_arg)
    assert fixture_id.startswith("KKStudioSocket_Fixture_")
    directories=[game/"UserData"/"studio"/x for x in ("voicelist","pose")]
    def manifest(path):return {str(p.relative_to(path)):digest(p) for p in path.rglob("*") if p.is_file()} if path.exists() else {}
    original_files=[manifest(p) for p in directories]
    original_exists=[p.exists() for p in directories]
    try:
        async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=4) as ws:
            async def raw(expect=None, **p):
                await ws.send(json.dumps(p))
                r = json.loads(await asyncio.wait_for(ws.recv(), 35))
                if expect:
                    assert r["type"] == "error" and r["code"] == expect, r
                    return
                assert r["type"] == "success", r
                return r.get("data", r)

            async def ui(adapter, action, **p):
                return await raw(type="ui", adapter=adapter, action=action, **p)

            async def add(action, **p):
                return await ui("nativeAdd", action, **p)

            async def work(action, **p):
                return await ui("nativeWorkspace", action, **p)

            async def status(action, **p):
                return await ui("nativeCharacterStatus", action, **p)

            def passed(test, **p):
                print(json.dumps(dict(test=test, status="PASS", **p)), flush=True)

            assert await raw(type="tree") == []
            original = await work("menu")
            await work("setTab", option="add")
            original_panel = (await add("panels"))["selected"]
            try:
                # Publish both fixture cards before initializing either native browser.
                for sex in ("male", "female"):
                    expected = f"{fixture_id}_{sex}_0.png"
                    src, dest = stage / expected, game / "UserData" / "chara" / sex / expected
                    if src.exists() or dest.exists():
                        assert src.is_file() and dest.is_file() and digest(src) == digest(dest)
                    else:
                        q = await add("generateCardFixture", option=sex, row=0, filter="stock", value=True, objectIds=[])
                        assert q["name"] == expected and digest(src) == q["sha256"]
                        with src.open("rb") as a, dest.open("xb") as b:
                            shutil.copyfileobj(a, b)
                        assert digest(src) == digest(dest)
                for sex in ("male", "female"):
                    actor = None
                    cube = None
                    expected = f"{fixture_id}_{sex}_0.png"
                    await work("setTab", option="add")
                    panels = await add("panels")
                    row = next(x["row"] for x in panels["panels"] if x["id"] == "character:" + str(int(sex == "female")))
                    if panels["selected"] != row:
                        await add("setPanel", row=panels["selected"], number=row)
                    for _ in range(40):
                        try:
                            cat = await add("characterCatalog", option=sex, search=fixture_id, limit=10)
                            if not cat["state"]["delayed"]:
                                break
                        except AssertionError as err:
                            if "not_ready" not in str(err):
                                raise
                        await asyncio.sleep(.25)
                    else:
                        raise AssertionError("Native browser not ready")
                    selected = (await work("selection"))["objectIds"]
                    if selected:
                        await work("clearSelection", objectIds=selected)
                    # Native list initialization or another native selection transition can
                    # rebuild rows. Acquire the exact live token only after selection clears.
                    # Retry only an explicit stale-token rejection, never a load mutation.
                    for attempt in range(8):
                        cat = await add("characterCatalog", option=sex, search=fixture_id, limit=10)
                        card = next(x for x in cat["items"] if x["file"] == expected)
                        if cat["state"]["delayed"] or not card["bound"] or not card["enabled"] or not card.get("itemKey"):
                            await asyncio.sleep(.25)
                            continue
                        args = dict(option=sex, row=card["row"], name=card["file"], itemKey=card["itemKey"])
                        try:
                            await add("selectCharacter", **args, number=cat["state"]["selected"])
                        except AssertionError as err:
                            if "selection_mismatch" not in str(err) or attempt == 7:
                                raise
                            await asyncio.sleep(.25)
                            continue
                        break
                    else:
                        raise AssertionError("Exact native stock card row did not become selectable")
                    # Select starts a native delay/coroutine. The previous test called Load
                    # while it was still active. Poll the exact readiness/readback, not a
                    # fixed sleep, and never retry a mutating load after dispatch.
                    for _ in range(80):
                        cat = await add("characterCatalog", option=sex, search=fixture_id, limit=10)
                        card = next((x for x in cat["items"] if x["file"] == expected), None)
                        state = cat["state"]
                        if (card and card["selected"] and card["bound"] and card["enabled"]
                                and card.get("itemKey") and not state["delayed"] and state["loadEnabled"]
                                and state["selected"] == card["row"]):
                            break
                        await asyncio.sleep(.25)
                    else:
                        raise AssertionError("Native stock card Load never became ready")
                    # Independently observe both selection systems and the exact empty scene.
                    sel = await work("selection")
                    assert not sel["objectIds"] and not sel["guideIds"], sel
                    assert await raw(type="tree") == []
                    print(json.dumps(dict(test="native_registration_load_ready", status="OBSERVED",
                                          sex=sex, selected=state["selected"],
                                          delayed=state["delayed"], loadEnabled=state["loadEnabled"])), flush=True)
                    args = dict(option=sex, row=card["row"], name=card["file"], itemKey=card["itemKey"])
                    actor = (await add("loadCharacter", **args, number=card["row"], value=True, objectIds=[]))["objectId"]
                    try:
                        for _ in range(40):
                            model = await add("characterObjectState", objectId=actor)
                            if model["rendererCount"] > 0 and model["bodyRendererCount"] > 0:
                                break
                            await asyncio.sleep(.25)
                        else:
                            raise AssertionError("Stock character model not ready")
                        cube = (await raw(type="add", command="item", group=0, category=0, itemId=1))["objectId"]
                        await raw(type="update", command="transform", id=cube, pos=[3, 7, -2])
                        sentinel = await work("readNode", objectId=cube)
                        await work("select", objectIds=[cube])
                        await work("setTab", option="manipulate")
                        await status("roots", objectId=actor, expect="selection_mismatch")
                        await status("roots", objectId=cube, expect="object_not_found")
                        await work("select", objectIds=[actor])
                        await work("setTab", option="manipulate")
                        async def reg(action, **p):
                            return await status(action, objectId=actor, **p)
                        async def roots(): return await reg("registrationRoots")
                        def button(state, name): return next(b for b in state["buttons"] if b["option"]==name)
                        async def open_root(option):
                            q=await roots()
                            return await reg("openRegistrationRoot",option=option,row=q["voiceRow"] if option=="voice" else q["poseRootRow"],number=q["selected"])
                        async def voice(): return await reg("voiceState")
                        async def change(option, value, **kw):
                            q=await voice()
                            name="save" if option=="registration" else option
                            old=q["repeat"] if option=="repeat" else int(q["registrationActive"] if option=="registration" else q["expanded"])
                            b=button(q,name)
                            assert b["bound"] and b["enabled"],(option,q)
                            args=dict(option=option,value=value,row=b["row"],number=old);args.update(kw)
                            return await reg("changeVoice",**args)
                        async def registration(option):return await reg("registrationState",option=option)
                        async def check_name(option):
                            initial=await registration(option)
                            assert initial["active"] and initial["nameBound"] and initial["nameEnabled"],initial
                            assert initial["rowCount"]==initial["nodeCount"],initial
                            assert all(x["bound"] for x in initial["buttons"]),initial
                            async def set_name(value,**kw):
                                q=await registration(option)
                                args=dict(option=option,row=q["nameRow"],search=q["name"],name=value);args.update(kw)
                                return await reg("setRegistrationName",**args)
                            try:
                                await set_name("Fixture",search=initial["name"]+" stale",expect="selection_mismatch")
                                assert (await registration(option))["name"]==initial["name"]
                                q=await set_name("Socket registration fixture")
                                assert q["name"]=="Socket registration fixture" and button(q,"save")["enabled"],q
                                q=await set_name("")
                                assert q["name"]=="" and not button(q,"save")["enabled"],q
                            finally:
                                await set_name(initial["name"])
                            passed("native_registration_name",sex=sex,kind=option)
                        async def close(option):
                            q=await registration(option);b=button(q,"close")
                            if not b["enabled"]:
                                assert option=="pose" and b["bound"],q
                                await reg("closeRegistration",option=option,row=b["row"],value=True,expect="control_disabled")
                                assert (await registration(option))["active"]
                                q=await open_root("voice")
                                assert not q["poseActive"] and q["voiceActive"],q
                                passed("native_pose_close_disabled_guard",sex=sex)
                                return
                            await reg("closeRegistration",option=option,row=b["row"],value=False,expect="selection_mismatch")
                            q=await reg("closeRegistration",option=option,row=b["row"],value=True)
                            assert not q["voiceRegistrationActive" if option=="voice" else "poseActive"],q
                            await reg("registrationState",option=option,expect="window_closed")
                            passed("native_registration_close",sex=sex,kind=option)
                        q=await roots()
                        print(json.dumps(dict(test="native_registration_roots",status="OBSERVED",sex=sex,data=q)),flush=True)
                        await reg("openRegistrationRoot",option="voice",row=q["voiceRow"],number=999,expect="selection_mismatch")
                        q=await open_root("voice");assert q["voiceActive"],q
                        for _ in range(20):
                            v=await voice()
                            if all(x["bound"] for x in v["buttons"]):break
                            await asyncio.sleep(.25)
                        else:raise AssertionError(v)
                        assert v["objectId"]==actor and v["rowCount"]==0,v
                        passed("native_voice_root",sex=sex)
                        original_expanded=v["expanded"]
                        q=await change("expansion",not original_expanded)
                        assert q["expanded"]!=original_expanded and q["expansionSpriteMatches"],q
                        q=await change("expansion",original_expanded)
                        assert q["expanded"]==original_expanded and q["expansionSpriteMatches"],q
                        passed("native_voice_expansion",sex=sex)
                        if not original_expanded:await change("expansion",True)
                        v=await voice();original_repeat=v["repeat"]
                        if button(v,"repeat")["enabled"]:
                            await change("repeat",True,number=999,expect="selection_mismatch")
                            for i in range(v["repeatCount"]):
                                q=await change("repeat",True)
                                assert q["repeat"]==(original_repeat+i+1)%v["repeatCount"] and q["repeatSpriteMatches"],q
                            assert q["repeat"]==original_repeat
                            passed("native_voice_repeat",sex=sex)
                        else:
                            print(json.dumps(dict(test="native_voice_repeat_disabled",status="OBSERVED",sex=sex)),flush=True)
                        q=await change("registration",True);assert q["registrationActive"],q
                        passed("native_voice_registration_open",sex=sex)
                        await check_name("voice")
                        # Native SaveList writes a timestamped .dat via its original callback.
                        # Test only an empty stock voice list, never play or load user audio.
                        voice_dir=directories[0]
                        files_before=manifest(voice_dir)
                        label="SocketVoice_"+fixture_id[-12:]+"_"+sex
                        def serialized_string(value):
                            b=value.encode("utf-8");assert len(b)<128
                            return bytes([len(b)])+b
                        expected_data=serialized_string("【voice】")+serialized_string(label)+bytes(4)
                        try:
                            q=await registration("voice")
                            q=await reg("setRegistrationName",option="voice",row=q["nameRow"],search=q["name"],name=label)
                            b=button(q,"save");assert b["bound"] and b["enabled"],q
                            args=dict(option="voice",row=b["row"],name=label,number=q["rowCount"],value=True)
                            await reg("saveVoiceRegistration",**dict(args,number=999999),expect="selection_mismatch")
                            assert manifest(voice_dir)==files_before
                            saved=await reg("saveVoiceRegistration",**args)
                            assert saved["name"]==label and saved["voiceCount"]==0 and saved["bytes"]==len(expected_data),saved
                            after=manifest(voice_dir);added=set(after)-set(files_before)
                            assert len(added)==1 and all(after[k]==v for k,v in files_before.items())
                            path=voice_dir/next(iter(added));assert path.read_bytes()==expected_data
                            passed("native_voice_registration_save",sex=sex,bytes=saved["bytes"])
                            cat=await reg("registrationCatalog",option="voice",search=label,limit=1)
                            assert cat["matched"]==1 and len(cat["items"])==1,cat
                            item=cat["items"][0]
                            assert item["name"]==label and item["itemKey"]==saved["itemKey"] and item["bound"] and item["enabled"],item
                            page=await reg("registrationCatalog",option="voice",search=label,offset=1,limit=1)
                            assert page["matched"]==1 and not page["items"],page
                            select_args=dict(option="voice",row=item["row"],name=label,itemKey=item["itemKey"],number=cat["selected"])
                            await reg("selectRegistration",**dict(select_args,itemKey="stale"),expect="selection_mismatch")
                            q=await reg("selectRegistration",**select_args)
                            assert q["selected"]==item["row"] and all(button(q,k)["enabled"] for k in ("load","import","delete")),q
                            q=await reg("registrationCatalog",option="voice",search=label,limit=1)
                            assert q["items"][0]["selected"] and q["items"][0]["itemKey"]==item["itemKey"],q
                            passed("native_voice_registration_select",sex=sex)
                        finally:
                            # Remove only the exact newly generated empty-list fixture bytes.
                            # Do not touch any preexisting or uncertain file.
                            for relative in set(manifest(voice_dir))-set(files_before):
                                candidate=voice_dir/relative
                                if candidate.is_file() and candidate.read_bytes()==expected_data:
                                    candidate.unlink()
                            assert manifest(voice_dir)==files_before,"Voice fixture cleanup mismatch"
                        await close("voice")
                        if not original_expanded:await change("expansion",False)
                        q=await open_root("pose")
                        print(json.dumps(dict(test="native_pose_root",status="OBSERVED",sex=sex,data=q)),flush=True)
                        assert q["poseBound"] and q["poseEnabled"],q
                        q=await reg("openPoseRegistration",row=q["poseRow"],number=q["kinematic"])
                        assert q["active"] and q["objectId"]==actor,q
                        passed("native_pose_open",sex=sex)
                        q=await reg("registrationCatalog",option="pose",search="KKSS_NoSuchPose_"+fixture_id,limit=1)
                        assert q["total"]==(await registration("pose"))["rowCount"] and not q["items"] and q["matched"]==0,q
                        passed("native_pose_catalog_readonly",sex=sex,rows=q["total"])
                        await check_name("pose");await close("pose")
                        assert (await work("readNode", objectId=cube))["worldPosition"] == sentinel["worldPosition"]
                        await work("select", objectIds=[actor, cube])
                        await status("registrationRoots", objectId=actor, expect="selection_mismatch")
                        passed("native_registration_selection_guard", sex=sex)
                    finally:
                        if cube is not None:
                            await raw(type="delete", id=cube)
                        if actor is not None:
                            await raw(type="delete", id=actor)
                    assert await raw(type="tree") == []
            finally:
                await work("setTab", option="add")
                panel = await add("panels")
                if panel["selected"] != original_panel:
                    await add("setPanel", row=panel["selected"], number=original_panel)
                await work("setTab", option=original["tab"])
            passed("native_registration_cleanup")
    finally:
        for p,before,existed in zip(directories,original_files,original_exists):
            assert manifest(p)==before,"Registration file manifest changed"
            if not existed and p.exists():
                assert not any(p.iterdir()),"Unexpected generated registration data"
                p.rmdir()
            assert p.exists()==existed
    print(json.dumps(dict(test="native_registration_manifest",status="PASS",counts=[len(m) for m in original_files])),flush=True)


if __name__ == "__main__":
    asyncio.run(main())
