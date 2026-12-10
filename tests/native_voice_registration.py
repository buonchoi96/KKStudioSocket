"""Native voice and pose registration verification using runner-owned stock fixtures only."""
import asyncio
import hashlib
import json
import os
import pathlib
import struct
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
                        owned_bytes={expected_data}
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
                            # Use only opaque native metadata IDs, never resolve or play audio assets.
                            metadata=await reg("voiceMetadata",limit=2)
                            assert not metadata["playing"] and metadata["count"]==0 and metadata["catalogTotal"]>=2,metadata
                            first,second=metadata["catalog"]
                            assert first!=second
                            def voice_bytes(display,rows):
                                return serialized_string("\u3010voice\u3011")+serialized_string(display)+struct.pack("<i",len(rows))+b"".join(struct.pack("<iii",*row) for row in rows)
                            labels=[label+"_A",label+"_B"]
                            fixture_paths=[]
                            for suffix,display,rows in zip(("A","B"),labels,([first],[second])):
                                data=voice_bytes(display,rows)
                                owned_bytes.add(data)
                                f=voice_dir/(label+"_"+suffix+".dat")
                                with f.open("xb") as out:out.write(data)
                                fixture_paths.append(f)
                            await change("registration",False)
                            await change("registration",True)
                            async def choose_registration(display):
                                cat=await reg("registrationCatalog",option="voice",search=display,limit=10)
                                item=next(x for x in cat["items"] if x["name"]==display)
                                assert item["bound"] and item["enabled"]
                                await reg("selectRegistration",option="voice",row=item["row"],name=item["name"],itemKey=item["itemKey"],number=cat["selected"])
                                t=await reg("registrationSelected",option="voice")
                                assert t["itemKey"]==item["itemKey"] and t["name"]==display
                                return t
                            async def operation_args(target,method):
                                q=await registration("voice")
                                b=button(q,method);assert b["enabled"] and b["bound"],q
                                return dict(option="voice",row=target["row"],name=target["name"],itemKey=target["itemKey"],filter=target["sha256"],number=b["row"],value=True)
                            t=await choose_registration(labels[0])
                            assert t["sha256"]==digest(fixture_paths[0])
                            args=await operation_args(t,"load")
                            await reg("loadVoiceRegistration",**dict(args,filter="stale"),expect="target_changed")
                            assert (await reg("voiceMetadata",limit=2))["count"]==0
                            q=await reg("loadVoiceRegistration",**args)
                            assert q["count"]==1 and q["previousCount"]==0 and not q["append"] and not q["playing"],q
                            m=await reg("voiceMetadata",limit=2)
                            assert m["rows"]==[first] and not m["playing"] and (await voice())["rowCount"]==1,m
                            passed("native_voice_registration_load_nonempty",sex=sex)
                            t=await choose_registration(labels[1])
                            q=await reg("importVoiceRegistration",**await operation_args(t,"import"))
                            m=await reg("voiceMetadata",limit=3)
                            assert q["count"]==2 and q["previousCount"]==1 and q["append"] and m["rows"]==[first,second] and not m["playing"] and (await voice())["rowCount"]==2,(q,m)
                            passed("native_voice_registration_import",sex=sex)
                            nonempty_label=label+"_Saved"
                            data=voice_bytes(nonempty_label,[first,second]);owned_bytes.add(data)
                            q=await registration("voice")
                            q=await reg("setRegistrationName",option="voice",row=q["nameRow"],search=q["name"],name=nonempty_label)
                            before_save=manifest(voice_dir)
                            saved_nonempty=await reg("saveVoiceRegistration",option="voice",row=button(q,"save")["row"],name=nonempty_label,number=q["rowCount"],value=True)
                            after_save=manifest(voice_dir);added=set(after_save)-set(before_save)
                            assert len(added)==1 and all(after_save[k]==v for k,v in before_save.items())
                            assert saved_nonempty["voiceCount"]==2 and (voice_dir/next(iter(added))).read_bytes()==data
                            passed("native_voice_registration_save_nonempty",sex=sex,bytes=saved_nonempty["bytes"])
                            # Native VoicePlayNode mutations on metadata-only stock rows.
                            # Close registration to expose the row buttons, keeping owned files untouched.
                            await change("registration",False)
                            async def live_rows():return await reg("voiceRows",limit=10)
                            async def row_action(option,state,i,**kw):
                                if option=="deleteAll":
                                    args=dict(option=option,row=state["count"],number=state["deleteAllRow"],itemKey=state["listKey"],value=True,limit=10)
                                else:
                                    item=state["items"][i]
                                    args=dict(option=option,row=i,number=item["selectRow" if option=="select" else "deleteRow"],itemKey=state["listKey"],value=True,limit=10)
                                args.update(kw);return await reg("changeVoiceRow",**args)
                            state=await live_rows()
                            assert state["count"]==2 and state["selectionConsistent"] and state["selected"]==-1 and state["playbackIndex"]==-1 and not state["playing"],state
                            assert all(x["selectBound"] and x["deleteBound"] and x["selectEnabled"] and x["deleteEnabled"] for x in state["items"]),state
                            assert [x["ids"] for x in state["items"]]==[first,second],state
                            page=await reg("voiceRows",offset=1,limit=1)
                            assert page["listKey"]==state["listKey"] and page["items"]==state["items"][1:],page
                            await row_action("select",state,1,itemKey="stale",expect="selection_mismatch")
                            q=await row_action("select",state,1)
                            assert q["selected"]==1 and q["items"][1]["selected"] and not q["items"][0]["selected"],q
                            assert (await row_action("select",q,1))["listKey"]==q["listKey"]
                            passed("native_voice_row_select",sex=sex)
                            await row_action("delete",q,0,expect="unsupported_state")
                            await row_action("deleteAll",q,0,expect="unsupported_state")
                            assert (await live_rows())["listKey"]==q["listKey"]
                            q=await row_action("delete",q,1)
                            assert q["count"]==1 and q["selected"]==-1 and q["items"][0]["nodeId"]==state["items"][0]["nodeId"] and q["items"][0]["ids"]==first,q
                            assert (await reg("voiceMetadata",limit=2))["rows"]==[first]
                            passed("native_voice_row_delete",sex=sex)
                            assert q["deleteAllBound"] and q["deleteAllEnabled"],q
                            q=await row_action("deleteAll",q,0)
                            assert q["count"]==0 and q["selected"]==-1 and not q["items"] and q["selectionConsistent"] and not q["playing"],q
                            assert (await reg("voiceMetadata",limit=2))["rows"]==[]
                            passed("native_voice_row_delete_all",sex=sex)
                            await change("registration",True)
                            t=await choose_registration(nonempty_label)
                            q=await reg("loadVoiceRegistration",**await operation_args(t,"load"))
                            assert q["count"]==2 and (await reg("voiceMetadata",limit=2))["rows"]==[first,second],q
                            t=await choose_registration(label)
                            q=await reg("loadVoiceRegistration",**await operation_args(t,"load"))
                            assert q["previousCount"]==2 and q["count"]==0 and (await voice())["rowCount"]==0 and not (await reg("voiceMetadata",limit=2))["rows"],q
                            passed("native_voice_registration_load_replace",sex=sex)
                            async def modal(visible):
                                for _ in range(80):
                                    d=await reg("registrationDeleteState",option="voice")
                                    if visible and d["visible"] and d["exact"] and d["yesEnabled"] and d["noEnabled"]:return d
                                    if not visible and not d["visible"] and not d["pending"]:return d
                                    await asyncio.sleep(.1)
                                raise AssertionError("Native registration modal did not reach requested state: "+str(d))
                            t=await choose_registration(labels[0]);before_delete=manifest(voice_dir)
                            await reg("beginRegistrationDelete",**await operation_args(t,"delete"))
                            d=await modal(True);assert d["selectionMatches"] and d["sha256"]==t["sha256"],d
                            await reg("resolveRegistrationDelete",option="voice",itemKey="stale",value=True,expect="confirmation_required")
                            q=await reg("resolveRegistrationDelete",option="voice",itemKey=d["token"],value=False)
                            assert not q["confirmed"]
                            await modal(False)
                            assert manifest(voice_dir)==before_delete
                            passed("native_voice_registration_delete_cancel",sex=sex)
                            t=await choose_registration(labels[0]);args=await operation_args(t,"delete")
                            await reg("beginRegistrationDelete",**args)
                            d=await modal(True);assert d["selectionMatches"] and d["itemKey"]==t["itemKey"],d
                            await reg("resolveRegistrationDelete",option="voice",itemKey=d["token"],row=t["row"],name="stale",filter=t["sha256"],value=True,expect="selection_mismatch")
                            q=await reg("resolveRegistrationDelete",option="voice",itemKey=d["token"],row=t["row"],name=t["itemKey"],filter=t["sha256"],value=True)
                            assert q["confirmed"]
                            await modal(False)
                            assert not fixture_paths[0].exists() and manifest(voice_dir)=={k:v for k,v in before_delete.items() if k!=fixture_paths[0].name}
                            cat=await reg("registrationCatalog",option="voice",search=labels[0],limit=10)
                            assert cat["matched"]==0,cat
                            passed("native_voice_registration_delete_confirm",sex=sex)
                        finally:
                            try:
                                # If an owned modal is still visible, cancel before file cleanup.
                                d=await reg("registrationDeleteState",option="voice")
                                if d["exact"] and d["noEnabled"]:
                                    await reg("resolveRegistrationDelete",option="voice",itemKey=d["token"],value=False)
                                    for _ in range(80):
                                        if not (await reg("registrationDeleteState",option="voice"))["visible"]:break
                                        await asyncio.sleep(.1)
                            finally:
                                # Remove only exact newly generated fixture bytes.
                                # Do not touch any preexisting or uncertain file.
                                for relative in set(manifest(voice_dir))-set(files_before):
                                    candidate=voice_dir/relative
                                    if candidate.is_file() and candidate.read_bytes() in owned_bytes:
                                        candidate.unlink()
                                assert manifest(voice_dir)==files_before,"Voice fixture cleanup mismatch"
                        await close("voice")
                        if not original_expanded:await change("expansion",False)
                        # Exclusive test-owned directory; header-only fixture for UI selection/deletion,
                        # never passed to native pose Load. No existing pose folders are entered.
                        pose_dir=directories[1]/("KKStudioSocket_PoseFixture_"+fixture_id[-12:]+"_"+sex)
                        pose_dir.mkdir(exist_ok=False)
                        pose_name="SocketPose_"+fixture_id[-12:]+"_"+sex
                        pose_file=pose_dir/"owned_metadata.dat"
                        saved_pose_path=None; saved_pose_hash=None
                        pose_bytes=serialized_string("\u3010pose\u3011")+struct.pack("<ii",101,0 if sex=="male" else 1)+serialized_string(pose_name)
                        with pose_file.open("xb") as out:out.write(pose_bytes)
                        q=await open_root("pose")
                        print(json.dumps(dict(test="native_pose_root",status="OBSERVED",sex=sex,data=q)),flush=True)
                        assert q["poseBound"] and q["poseEnabled"],q
                        q=await reg("openPoseRegistration",row=q["poseRow"],number=q["kinematic"])
                        assert q["active"] and q["objectId"]==actor,q
                        passed("native_pose_open",sex=sex)
                        q=await reg("registrationCatalog",option="pose",search="KKSS_NoSuchPose_"+fixture_id,limit=1)
                        assert q["total"]==(await registration("pose"))["rowCount"] and not q["items"] and q["matched"]==0,q
                        passed("native_pose_catalog_readonly",sex=sex,rows=q["total"])
                        async def folders():return await reg("poseFolders",limit=100)
                        async def navigate(state,entry,**kw):
                            args=dict(row=entry["row"],number=entry["buttonId"],name=entry["name"],filter=state["folderKey"],itemKey=entry["itemKey"],value=True,limit=100);args.update(kw)
                            return await reg("navigatePoseFolder",**args)
                        try:
                            root_state=await folders()
                            assert root_state["available"] and root_state["atRoot"] and root_state["folderCount"]>=1,"PoseTools root unavailable"
                            item=next(x for x in root_state["items"] if x["name"]=="["+pose_dir.name+"]")
                            assert item["enabled"] and not item["parent"]
                            await navigate(root_state,item,itemKey="stale",expect="selection_mismatch")
                            assert (await folders())["folderKey"]==root_state["folderKey"]
                            q=await navigate(root_state,item)
                            assert not q["atRoot"] and q["fileCount"]==1 and q["folderCount"]==1 and q["selected"]==-1,"Owned pose folder readback differs"
                            assert q["items"][0]["parent"] and q["items"][0]["name"]==".."
                            passed("native_pose_folder_child",sex=sex)
                            cat=await reg("registrationCatalog",option="pose",search=pose_name,limit=5)
                            assert cat["total"]==1 and cat["matched"]==1,cat
                            item=cat["items"][0]
                            assert item["bound"] and item["enabled"] and item["name"]==pose_name,item
                            args=dict(option="pose",row=item["row"],name=pose_name,itemKey=item["itemKey"],number=cat["selected"])
                            await reg("selectRegistration",**dict(args,itemKey="stale"),expect="selection_mismatch")
                            q=await reg("selectRegistration",**args)
                            assert q["selected"]==item["row"] and button(q,"load")["enabled"] and button(q,"delete")["enabled"],q
                            t=await reg("registrationSelected",option="pose")
                            assert t["sha256"]==digest(pose_file) and t["name"]==pose_name,t
                            passed("native_pose_file_select",sex=sex)
                            async def pose_modal(visible):
                                for _ in range(80):
                                    d=await reg("registrationDeleteState",option="pose")
                                    if visible and d["visible"] and d["exact"] and d["yesEnabled"] and d["noEnabled"]:return d
                                    if not visible and not d["visible"] and not d["pending"]:return d
                                    await asyncio.sleep(.1)
                                raise AssertionError("Owned pose modal did not settle")
                            async def begin_pose_delete():
                                t=await reg("registrationSelected",option="pose");q=await registration("pose")
                                await reg("beginRegistrationDelete",option="pose",row=t["row"],name=t["name"],itemKey=t["itemKey"],filter=t["sha256"],number=button(q,"delete")["row"],value=True)
                                d=await pose_modal(True);assert d["selectionMatches"] and d["sha256"]==t["sha256"]
                                return t,d
                            t,d=await begin_pose_delete()
                            await reg("resolveRegistrationDelete",option="pose",itemKey=d["token"],value=False)
                            await pose_modal(False)
                            assert pose_file.read_bytes()==pose_bytes
                            passed("native_pose_delete_cancel",sex=sex)
                            t,d=await begin_pose_delete()
                            await reg("resolveRegistrationDelete",option="pose",itemKey=d["token"],row=t["row"],name="stale",filter=t["sha256"],value=True,expect="selection_mismatch")
                            q=await reg("resolveRegistrationDelete",option="pose",itemKey=d["token"],row=t["row"],name=t["itemKey"],filter=t["sha256"],value=True)
                            assert q["confirmed"]
                            await pose_modal(False)
                            assert not pose_file.exists() and (await folders())["fileCount"]==0
                            passed("native_pose_delete_confirm",sex=sex)
                            # Actual native Save through the installed PoseTools PNG writer.
                            # Verify stable native model, PNG header and selected exact file identity.
                            # Exercise exact native IK controls on stock character before saving.
                            async def ik_panel():
                                roots=await reg("registrationRoots")
                                if roots["selected"]!=1:
                                    await reg("openRegistrationRoot",option="pose",row=roots["poseRootRow"],number=roots["selected"])
                                    roots=await reg("registrationRoots")
                                return await reg("openIKPanel",row=1,number=roots["kinematic"])
                            async def ik_toggle(state,option,value,**kw):
                                t=next(x for x in state["toggles"] if x["option"]==option)
                                assert t["bound"] and t["enabled"],t
                                args=dict(option=option,row=t["row"],number=int(t["value"]),itemKey=state["modelKey"],value=value);args.update(kw)
                                return await reg("setIKToggle",**args)
                            async def reopen_pose():
                                roots=await reg("registrationRoots")
                                q=await reg("openPoseRegistration",row=roots["poseRow"],number=roots["kinematic"])
                                assert q["active"] and q["objectId"]==actor
                            ik=await ik_panel();assert ik["consistent"] and len(ik["flags"])==5,ik
                            original_ik=ik["enabled"]
                            await ik_toggle(ik,"function",not original_ik,itemKey="stale",expect="target_changed")
                            ik=await ik_toggle(ik,"function",True)
                            assert ik["enabled"] and ik["consistent"],ik
                            passed("native_ik_function",sex=sex)
                            original_flags=ik["flags"][:]
                            for idx,option in enumerate(("body","rightLeg","leftLeg","rightHand","leftHand")):
                                prev=ik["flags"][:];expected=prev[:];expected[idx]=not expected[idx]
                                changed=await ik_toggle(ik,option,expected[idx]);assert changed["flags"]==expected and changed["consistent"],changed
                                ik=await ik_toggle(changed,option,prev[idx]);assert ik["flags"]==prev and ik["consistent"],ik
                                passed("native_ik_group",sex=sex,group=option)
                            ik=await ik_toggle(ik,"all",False);assert not any(ik["flags"]) and ik["consistent"],ik
                            ik=await ik_toggle(ik,"all",True);assert all(ik["flags"]) and ik["consistent"],ik
                            for idx,option in enumerate(("body","rightLeg","leftLeg","rightHand","leftHand")):
                                if ik["flags"][idx]!=original_flags[idx]:ik=await ik_toggle(ik,option,original_flags[idx])
                            assert ik["flags"]==original_flags
                            passed("native_ik_all",sex=sex)
                            async def speed_panel():
                                state=await reg("registrationRoots")
                                return await reg("openAnimationPanel",row=2,number=state["selected"])
                            async def set_speed(state,value,**kw):
                                assert state["bound"] and state["enabled"] and state["consistent"],state
                                args=dict(row=state["row"],number=state["speed"],destination=value);args.update(kw)
                                return await reg("setAnimationSpeed",**args)
                            speed=await speed_panel();original_speed=speed["speed"]
                            await set_speed(speed,0,row=0,expect="selection_mismatch")
                            speed=await set_speed(speed,0)
                            assert speed["speed"]==0 and speed["animatorSpeed"]==0 and speed["consistent"],speed
                            passed("native_animation_speed_pause",sex=sex)
                            await asyncio.sleep(.15)
                            rr=await reg("registrationRoots")
                            await reg("openRegistrationRoot",option="pose",row=rr["poseRootRow"],number=rr["selected"])
                            await reopen_pose()
                            model=await reg("poseModel")
                            assert len(model["anime"])==3 and len(model["ik"])==6 and len(model["fk"])==8 and len(model["expression"])==4
                            label=pose_name+"_Native"
                            q=await registration("pose")
                            q=await reg("setRegistrationName",option="pose",row=q["nameRow"],search=q["name"],name=label)
                            d=await folders();b=button(q,"save")
                            save_format=d["saveFormat"];assert save_format in ("png","dat")
                            assert save_format==os.environ.get("KKSTUDIOSOCKET_EXPECT_POSE_FORMAT",save_format),"Unexpected native save format"
                            args=dict(option=save_format,row=b["row"],number=q["rowCount"],name=label,filter=d["folderKey"],itemKey=model["modelKey"],value=True)
                            await reg("savePoseRegistration",**dict(args,itemKey="stale"),expect="target_changed")
                            assert not any(pose_dir.iterdir())
                            saved=await reg("savePoseRegistration",**args)
                            files=list(pose_dir.iterdir());assert len(files)==1 and files[0].is_file()
                            saved_pose_path=files[0];saved_pose_hash=digest(saved_pose_path)
                            assert saved["format"]==save_format and saved["sha256"]==saved_pose_hash and saved["bytes"]==saved_pose_path.stat().st_size and saved["extensionBytes"]>0,saved
                            assert saved["modelKey"]==model["modelKey"] and (await reg("poseModel"))["modelKey"]==model["modelKey"]
                            assert saved_pose_path.suffix=="."+save_format
                            if save_format=="png":
                                assert saved_pose_path.name.startswith(label+"_")
                                with saved_pose_path.open("rb") as f:assert f.read(8)==bytes((137,80,78,71,13,10,26,10))
                            else:
                                assert saved_pose_path.read_bytes().startswith(serialized_string("\u3010pose\u3011"))
                            assert (await folders())["folderKey"]==d["folderKey"]
                            passed("native_pose_save_"+save_format,sex=sex,bytes=saved["bytes"],extensionBytes=saved["extensionBytes"])
                            cat=await reg("registrationCatalog",option="pose",search=label,limit=5)
                            assert cat["total"]==1 and cat["matched"]==1
                            item=cat["items"][0];assert item["bound"] and item["enabled"] and item["itemKey"]==saved["itemKey"]
                            await reg("selectRegistration",option="pose",row=item["row"],name=label,itemKey=item["itemKey"],number=cat["selected"])
                            assert (await reg("registrationSelected",option="pose"))["sha256"]==saved_pose_hash
                            passed("native_pose_"+save_format+"_select",sex=sex)
                            # Change real native IK model after save; return and load exact trusted file.
                            ik=await ik_panel();assert ik["modelKey"]==model["modelKey"],ik
                            changed=await ik_toggle(ik,"body",not ik["flags"][0]);assert changed["modelKey"]!=model["modelKey"]
                            await reopen_pose()
                            live=await reg("poseModel");assert live["modelKey"]==changed["modelKey"]
                            cat=await reg("registrationCatalog",option="pose",search=label,limit=5)
                            item=cat["items"][0]
                            if not item["selected"]:await reg("selectRegistration",option="pose",row=item["row"],name=label,itemKey=item["itemKey"],number=cat["selected"])
                            t=await reg("registrationSelected",option="pose");q=await registration("pose")
                            args=dict(option="pose",row=t["row"],name=t["name"],itemKey=t["itemKey"],filter=t["sha256"],number=button(q,"load")["row"],value=True,search=live["modelKey"])
                            abi=await reg("poseLoadAbi")
                            print(json.dumps(dict(test="native_pose_load_abi",status="OBSERVED",sex=sex,abi=abi)),flush=True)
                            if os.environ.get("KKSTUDIOSOCKET_EXPECT_POSE_FORMAT"):
                                assert abi["supported"] and abi[save_format+"Enabled"] and not abi["trialEnabled"],abi
                            if abi["supported"] and abi[save_format+"Enabled"]:
                                await reg("loadPoseRegistration",**dict(args,search="stale"),expect="target_changed")
                                loaded=await reg("loadPoseRegistration",**args)
                                assert loaded["pending"] and not loaded["verified"],loaded
                                token=loaded["token"]
                                for _ in range(80):
                                    loaded=await reg("poseLoadReadback",itemKey=token)
                                    if not loaded["pending"]:break
                                    await asyncio.sleep(.06)
                                assert loaded["verified"] and loaded["frames"]>=2 and loaded["timeDelta"]<=.001,loaded
                                restored=await reg("poseModel")
                                assert loaded["changed"] and loaded["previousModelKey"]==live["modelKey"] and loaded["modelKey"]==model["modelKey"] and restored["modelKey"]==model["modelKey"],(loaded,restored)
                                assert restored["ik"]==model["ik"] and restored["fk"]==model["fk"] and restored["anime"]==model["anime"] and digest(saved_pose_path)==saved_pose_hash
                                passed("native_pose_load_"+save_format,sex=sex)
                            else:
                                await reg("loadPoseRegistration",**args,expect="unsupported_layout")
                                assert (await reg("poseModel"))["modelKey"]==live["modelKey"]
                                ik=await ik_panel();ik=await ik_toggle(ik,"body",model["ik"][1]);assert ik["modelKey"]==model["modelKey"]
                                await reopen_pose()
                                cat=await reg("registrationCatalog",option="pose",search=label,limit=5);item=cat["items"][0]
                                if not item["selected"]:await reg("selectRegistration",option="pose",row=item["row"],name=label,itemKey=item["itemKey"],number=cat["selected"])
                                print(json.dumps(dict(test="native_pose_load_guard",status="OBSERVED",sex=sex)),flush=True)
                            t,d=await begin_pose_delete()
                            await reg("resolveRegistrationDelete",option="pose",itemKey=d["token"],value=False)
                            await pose_modal(False)
                            assert digest(saved_pose_path)==saved_pose_hash
                            t,d=await begin_pose_delete()
                            await reg("resolveRegistrationDelete",option="pose",itemKey=d["token"],row=t["row"],name=t["itemKey"],filter=t["sha256"],value=True)
                            await pose_modal(False)
                            assert not saved_pose_path.exists() and (await folders())["fileCount"]==0
                            passed("native_pose_"+save_format+"_delete",sex=sex)
                            speed=await speed_panel()
                            speed=await set_speed(speed,original_speed)
                            assert abs(speed["speed"]-original_speed)<.001 and speed["consistent"]
                            passed("native_animation_speed_restore",sex=sex)
                            rr=await reg("registrationRoots")
                            await reg("openRegistrationRoot",option="pose",row=rr["poseRootRow"],number=rr["selected"])
                            await reopen_pose()
                        finally:
                            try:
                                d=await reg("registrationDeleteState",option="pose")
                                if d["exact"] and d["noEnabled"]:
                                    await reg("resolveRegistrationDelete",option="pose",itemKey=d["token"],value=False)
                                    for _ in range(80):
                                        if not (await reg("registrationDeleteState",option="pose"))["visible"]:break
                                        await asyncio.sleep(.1)
                                cleanup_roots=await reg("registrationRoots")
                                if cleanup_roots["selected"]!=1:
                                    await reg("openRegistrationRoot",option="pose",row=cleanup_roots["poseRootRow"],number=cleanup_roots["selected"])
                                    cleanup_roots=await reg("registrationRoots")
                                if cleanup_roots["kinematic"]!=7 or not cleanup_roots["poseActive"]:
                                    await reg("openPoseRegistration",row=cleanup_roots["poseRow"],number=cleanup_roots["kinematic"])
                                q=await folders()
                                if not q["atRoot"]:
                                    assert q["folderCount"]==1 and q["items"][0]["parent"],"Unexpected pose folder; preserve state"
                                    q=await navigate(q,q["items"][0]);assert q["atRoot"],"Root restore failed"
                            finally:
                                if pose_file.exists() and pose_file.read_bytes()==pose_bytes:pose_file.unlink()
                                if saved_pose_path is not None and saved_pose_path.is_file() and digest(saved_pose_path)==saved_pose_hash:saved_pose_path.unlink()
                                if pose_dir.exists() and not any(pose_dir.iterdir()):pose_dir.rmdir()
                        assert not pose_dir.exists()
                        passed("native_pose_folder_parent",sex=sex)
                        await check_name("pose");await close("pose")
                        # Verify native FK callbacks without concurrent IK or arbitrary transform edits.
                        async def fk_panel():
                            rr=await reg("registrationRoots")
                            if rr["selected"]!=1:
                                await reg("openRegistrationRoot",option="pose",row=rr["poseRootRow"],number=rr["selected"])
                                rr=await reg("registrationRoots")
                            return await reg("openFKPanel",row=0,number=rr["kinematic"])
                        async def fk_toggle(state,option,value,**kw):
                            t=next(t for t in state["toggles"] if t["option"]==option)
                            args=dict(option=option,row=t["row"],number=int(t["value"]),itemKey=state["modelKey"],value=value);args.update(kw)
                            return await reg("setFKToggle",**args)
                        ik=await ik_panel();fk_prior_ik=ik["enabled"]
                        if fk_prior_ik:ik=await ik_toggle(ik,"function",False)
                        fk=await fk_panel();print(json.dumps(dict(test="native_fk_kinematic_abi",status="OBSERVED",sex=sex,patches=fk["kinematicPatches"],supported=fk["kinematicAbi"])),flush=True)
                        assert fk["consistent"] and fk["kinematicAbi"] and not fk["ikEnabled"],fk
                        fk_original=fk["enabled"];fk_flags=fk["flags"][:]
                        try:
                            await fk_toggle(fk,"function",not fk_original,itemKey="stale",expect="target_changed")
                            fk=await fk_toggle(fk,"function",True)
                            assert fk["enabled"] and fk["controllerEnabled"] and fk["consistent"] and not fk["ikEnabled"],fk
                            # Native group interactability is refreshed on reopening the panel.
                            await ik_panel();fk=await fk_panel()
                            passed("native_fk_function",sex=sex)
                            for i,name in enumerate(("hair","neck","breast","body","rightHand","leftHand","skirt")):
                                t=next(x for x in fk["toggles"] if x["option"]==name)
                                if not t["enabled"]:
                                    await fk_toggle(fk,name,not t["value"],expect="control_disabled")
                                    print(json.dumps(dict(test="native_fk_group_disabled",status="OBSERVED",sex=sex,group=name)),flush=True)
                                    continue
                                old=fk["flags"][:];expected=old[:];expected[i]=not expected[i]
                                changed=await fk_toggle(fk,name,expected[i]);assert changed["consistent"] and changed["flags"]==expected,changed
                                group=next(x for x in changed["groups"] if x["option"]==name)
                                assert group["total"]>0 and group["active"]==(group["total"] if expected[i] else 0),group
                                fk=await fk_toggle(changed,name,old[i]);assert fk["flags"]==old and fk["consistent"],fk
                                group=next(x for x in fk["groups"] if x["option"]==name)
                                assert group["active"]==(group["total"] if old[i] else 0),group
                                passed("native_fk_group",sex=sex,group=name,bones=group["total"])
                            assert fk["flags"]==fk_flags and not fk["visibilityControl"]["enabled"],fk
                            if os.environ.get("KKSTUDIOSOCKET_VERIFY_FK_LINE")=="1":
                                # The observer must see actual native GL line segments, not just a preference toggle.
                                await work("setTab",option="system")
                                system=await ui("nativeSystem","panels");line_old_system=system["selected"]
                                option_row=next(x["row"] for x in system["panels"] if x["name"]=="Option")
                                if line_old_system!=option_row:await ui("nativeSystem","setPanel",row=line_old_system,number=option_row)
                                async def line_opt(action,**kw):return await ui("nativeOption",action,**kw)
                                line_section=next(x for x in await line_opt("sections") if x["id"]=="charaFKColor")
                                line_prior=None
                                try:
                                    if not line_section["expanded"]:await line_opt("setSection",name="charaFKColor",value=True)
                                    line_prior=await line_opt("fkLine");assert line_prior["enabled"] and line_prior["model"]==line_prior["toggle"]
                                    async def observe_line(value):
                                        state=await line_opt("setFKLine",value=value);assert state["model"]==state["toggle"]==value,state
                                        await work("setTab",option="manipulate");await work("select",objectIds=[actor])
                                        context=await line_opt("fkLineContext");print(json.dumps(dict(test="native_fk_line_context",status="OBSERVED",sex=sex,context=context)),flush=True)
                                        assert context["bound"] and context["enabled"] and context["consistent"],context
                                        async def axis(state,value,**kw):
                                            args=dict(row=state["row"],number=int(state["axis"]),value=value);args.update(kw)
                                            return await line_opt("setAxis",**args)
                                        await axis(context,not context["axis"],row=0,expect="selection_mismatch")
                                        original_axis=context["axis"]
                                        context=await axis(context,True)
                                        assert context["axis"] and context["raycaster"] and context["consistent"],context
                                        try:
                                            ticket=await line_opt("startFKLineObservation",objectId=actor,value=value)
                                            await line_opt("fkLineObservation",objectId=actor,itemKey="stale",expect="selection_mismatch")
                                            for _ in range(100):
                                                state=await line_opt("fkLineObservation",objectId=actor,itemKey=ticket["token"])
                                                if not state["pending"]:break
                                                await asyncio.sleep(.06)
                                            assert state["verified"] and state["clean"] and state["frames"]>=3,state
                                            assert (state["segments"]>0 and state["draws"]>0) if value else (state["segments"]==state["draws"]==0),state
                                        finally:
                                            context=await line_opt("fkLineContext")
                                            restored_axis=await axis(context,original_axis)
                                            assert restored_axis["axis"]==restored_axis["raycaster"]==original_axis and restored_axis["consistent"],restored_axis
                                        await work("setTab",option="system")
                                        current_system=await ui("nativeSystem","panels")
                                        if current_system["selected"]!=option_row:await ui("nativeSystem","setPanel",row=current_system["selected"],number=option_row)
                                        current_section=next(x for x in await line_opt("sections") if x["id"]=="charaFKColor")
                                        if not current_section["expanded"]:await line_opt("setSection",name="charaFKColor",value=True)
                                        return state
                                    on=await observe_line(True);off=await observe_line(False)
                                    passed("native_fk_line_segments",sex=sex,on=on["segments"],off=off["segments"],onFrames=on["originalFrames"],offFrames=off["originalFrames"])
                                    passed("native_axis_restore",sex=sex)
                                finally:
                                    await work("setTab",option="system")
                                    current_system=await ui("nativeSystem","panels")
                                    if current_system["selected"]!=option_row:await ui("nativeSystem","setPanel",row=current_system["selected"],number=option_row)
                                    current_section=next(x for x in await line_opt("sections") if x["id"]=="charaFKColor")
                                    if not current_section["expanded"]:await line_opt("setSection",name="charaFKColor",value=True)
                                    if line_prior is not None:
                                        restored=await line_opt("setFKLine",value=line_prior["model"]);assert restored["model"]==restored["toggle"]==line_prior["model"]
                                    current=next(x for x in await line_opt("sections") if x["id"]=="charaFKColor")
                                    if current["expanded"]!=line_section["expanded"]:await line_opt("setSection",name="charaFKColor",value=line_section["expanded"])
                                    system=await ui("nativeSystem","panels")
                                    if system["selected"]!=line_old_system:await ui("nativeSystem","setPanel",row=system["selected"],number=line_old_system)
                                    await work("setTab",option="manipulate");await work("select",objectIds=[actor])
                        finally:
                            fk=await fk_panel()
                            for i,name in enumerate(("hair","neck","breast","body","rightHand","leftHand","skirt")):
                                if fk["flags"][i]!=fk_flags[i]:fk=await fk_toggle(fk,name,fk_flags[i])
                            if fk["enabled"]!=fk_original:fk=await fk_toggle(fk,"function",fk_original)
                            ik=await ik_panel()
                            if ik["enabled"]!=fk_prior_ik:ik=await ik_toggle(ik,"function",fk_prior_ik)
                        passed("native_fk_restore",sex=sex)
                        # Native FK preference callback -> actual guide renderer on the same disposable stock actor.
                        async def opt(action,**kw):return await ui("nativeOption",action,**kw)
                        await work("setTab",option="system")
                        system=await ui("nativeSystem","panels")
                        old_system=system["selected"]
                        option_row=next(x["row"] for x in system["panels"] if x["name"]=="Option")
                        if old_system!=option_row:await ui("nativeSystem","setPanel",row=old_system,number=option_row)
                        sections=await opt("sections");section=next(x for x in sections if x["id"]=="charaFKColor")
                        palette=None;original_colors=[]
                        try:
                            if not section["expanded"]:await opt("setSection",name="charaFKColor",value=True)
                            original_colors=await opt("fkColors")
                            async def guides(**kw):return await opt("fkCharacterGuides",objectId=actor,**kw)
                            initial=await guides(limit=1)
                            assert initial["mapped"]>0 and initial["total"]>=initial["mapped"] and len(initial["groups"])==7,initial
                            await opt("fkCharacterGuides",objectId=cube,expect="invalid_value")
                            await guides(option="invalid",expect="invalid_value")
                            await guides(limit=201,expect="invalid_pagination")
                            first=await opt("fkItemCatalog",limit=1);page=await opt("fkItemCatalog",limit=2);second=await opt("fkItemCatalog",offset=1,limit=1)
                            assert first["total"]==page["total"]==second["total"] and page["items"]==first["items"]+second["items"]
                            assert all(x["bones"]>0 for x in page["items"])
                            await opt("fkItemCatalog",offset=-1,expect="invalid_pagination")
                            if first["total"]>0:passed("native_fk_item_catalog_pagination",sex=sex,total=first["total"])
                            else:print(json.dumps(dict(test="native_fk_item_catalog_empty",status="OBSERVED",sex=sex)),flush=True)
                            for original_color in original_colors[:7]:
                                name=original_color["id"]
                                group=next(x for x in initial["groups"] if x["id"]==name)
                                if not group["total"] or not original_color["enabled"]:
                                    print(json.dumps(dict(test="native_fk_character_group_unavailable",status="OBSERVED",sex=sex,group=name,total=group["total"],enabled=original_color["enabled"])),flush=True)
                                    continue
                                rgb=original_color["model"][:3]
                                target=[.19,.47,.83] if any(abs(x-y)>.1 for x,y in zip(rgb,[.19,.47,.83])) else [.74,.25,.38]
                                palette=await opt("openFKColor",name=name)
                                assert palette["owned"] and palette["visible"] and palette["id"]==name,palette
                                try:
                                    for value in (target,rgb):
                                        await opt("setFKColor",name=name,itemKey=palette["token"],vector=value)
                                        state=await guides(option=name,limit=1)
                                        current=next(x for x in state["groups"] if x["id"]==name)
                                        assert current["total"]==group["total"] and state["matched"]==group["total"],state
                                        assert current["matches"]==current["total"],dict(group=name,summary=current,sample=state["items"])
                                        sample=state["items"][0]
                                        assert sample["matches"] and all(abs(a-b)<.001 for a,b in zip(sample["normal"],[x*.75 for x in value]+[.25])) and all(abs(a-b)<.001 for a,b in zip(sample["render"],[x*.75 for x in value]+[.25])),sample
                                        assert all(x["model"]==next(c for c in original_colors if c["id"]==x["id"])["model"] for x in state["groups"] if x["id"]!=name),state["groups"]
                                finally:
                                    await opt("setFKColor",name=name,itemKey=palette["token"],vector=rgb)
                                    await opt("closeFKColor",itemKey=palette["token"]);palette=None
                                passed("native_fk_character_renderer",sex=sex,group=name,bones=group["total"])
                            assert await opt("fkColors")==original_colors
                        finally:
                            if palette is not None and palette["owned"]:
                                c=next(x for x in original_colors if x["id"]==palette["id"])
                                await opt("setFKColor",name=c["id"],itemKey=palette["token"],vector=c["model"][:3])
                                await opt("closeFKColor",itemKey=palette["token"])
                            current=next(x for x in await opt("sections") if x["id"]=="charaFKColor")
                            if current["expanded"]!=section["expanded"]:await opt("setSection",name="charaFKColor",value=section["expanded"])
                            system=await ui("nativeSystem","panels")
                            if system["selected"]!=old_system:await ui("nativeSystem","setPanel",row=system["selected"],number=old_system)
                            await work("setTab",option="manipulate")
                            await work("select",objectIds=[actor])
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
