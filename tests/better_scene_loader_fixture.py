"""Qualify BetterSceneLoader category, native row ordering, settings and refresh on owned native saves."""
import asyncio
import hashlib
import json
import os
from pathlib import Path
import re
import stat
import subprocess
import sys
import time

import websockets

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()

def ordinary(path):
    return not (path.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT)

def near(a,b,tolerance=.02):
    return abs(a-b)<tolerance

async def main():
    folder=Path(sys.argv[1])
    assert folder.is_absolute() and re.fullmatch(r"KKStudioSocket_Fixture_[0-9a-f]{32}",folder.name)
    assert folder.parent.name.lower()=="scene" and folder.is_dir() and ordinary(folder) and ordinary(folder.parent)
    assert not list(folder.iterdir())
    owned={}
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),25))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def ui(adapter,action,**p):return await raw(type="ui",adapter=adapter,action=action,**p)
        async def req(action,**p):return await ui("betterSceneLoader",action,**p)
        async def native(action,**p):return await ui("nativeScene",action,**p)
        async def menu(**p):return await ui("nativeWorkspace","setTab",**p)
        async def tree():return await raw(type="tree")
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def until(action,check,seconds=30):
            end=time.monotonic()+seconds
            while True:
                s=await req(action)
                if check(s):return s
                assert time.monotonic()<end,(action,s)
                await asyncio.sleep(.1)
        async def ready(n):
            return await until("fixtureState",lambda s:s["selected"] and s["loading"]==0 and s["rowCount"]==n and s["gridActive"])
        async def save(ids,pos,stamp):
            await menu(option="system")
            await raw(type="update",command="transform",id=ids[0],pos=pos)
            await asyncio.sleep(.2)
            result=await native("saveNew",itemKey=target["itemKey"],objectIds=sorted(ids),value=True)
            path=folder/result["name"]
            assert re.fullmatch(r"KKStudioSocket_[0-9a-f]{32}\.png",path.name)
            assert path.is_file() and ordinary(path) and path.stat().st_size==result["bytes"] and digest(path)==result["sha256"]
            assert path.read_bytes()[:8]==b"\x89PNG\r\n\x1a\n"
            owned[path]=result["sha256"]
            os.utime(path,(stamp,stamp))
            return path
        async def rows(order):
            state=await ready(len(order))
            for i,p in enumerate(order):
                s=await req("hoverFixtureRow",row=i,itemKey=p.name,name=owned[p])
                assert s["selectedName"]==p.name and s["optionsVisible"] and s["infoVisible"] and not s["confirmationVisible"],s
            return state
        assert await tree()==[]
        initial=await req("state")
        c0=await req("configState")
        f0=await req("fixtureState")
        original=await ui("nativeWorkspace","menu")
        assert not initial["open"] and f0["rootSelected"] and f0["fileCount"]==0,f0
        ids=[]
        configured=False
        try:
            await req("setConfig",name="columnAmount",number=5,expect="window_closed")
            await req("open")
            await until("state",lambda s:s["open"] and s["active"])
            await until("fixtureState",lambda s:s["loading"]==0)
            await req("hoverFixtureRow",row=0,itemKey="bad",name="bad",expect="control_disabled")
            folders=await native("folders",limit=200)
            target=next(x for x in folders["items"] if x["name"]==folder.name)
            await req("close")
            await menu(option="system")
            item=await raw(type="add",command="item",group=0,category=0,itemId=1)
            ids.append(item["objectId"])
            p1=await save(ids,[1,2,3],1700000000)
            ids.append((await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"])
            p2=await save(ids,[4,5,6],1700000010)
            assert p1!=p2 and owned[p1]!=owned[p2]
            await req("open")
            await until("state",lambda s:s["open"] and s["active"])
            await req("setConfig",name="defaultSort",option="DateAscending")
            configured=True
            await req("selectFixtureCategory")
            state=await ready(2)
            assert state["sort"]=="DateAscending",state
            await rows([p1,p2])
            passed("better_scene_loader_native_category_default_sort",rows=2,sort=state["sort"])
            await req("hoverFixtureRow",row=0,itemKey=p1.name,name="0"*64,expect="selection_mismatch")
            await req("hoverFixtureRow",row=0,itemKey=p2.name,name=owned[p2],expect="selection_mismatch")
            await rows([p1,p2])
            passed("better_scene_loader_native_owned_row_hover_and_guards")
            await req("setFixtureSort",option="DateDescending")
            await rows([p2,p1])
            await req("setFixtureSort",option="DateAscending")
            await rows([p1,p2])
            await req("setFixtureSort",option="not-a-sort",expect="invalid_value")
            passed("better_scene_loader_native_date_sort",rows=2)
            # Actual grid layout and scroll properties are independent native readbacks.
            for n in (3,9):
                s=await req("setConfig",name="columnAmount",number=n)
                f=await ready(2)
                assert s["columnAmount"]==f["columns"]==n,(s,f)
            await req("setConfig",name="columnAmount",number=2.5,expect="invalid_value")
            passed("better_scene_loader_native_column_amount",values=[3,9])
            for n in (2,8):
                s=await req("setConfig",name="scrollSensitivity",number=n)
                assert near(s["scrollSensitivity"],n) and near(s["actualScrollSensitivity"],30+270*n/10),s
            await req("setConfig",name="scrollSensitivity",number=0,expect="invalid_value")
            passed("better_scene_loader_native_scroll_sensitivity",values=[2,8])
            # Restore original anchors in a safe order after a controlled round trip.
            for name,val in (("left",0),("bottom",0),("right",1),("top",1)):
                await req("setConfig",name=name,number=val)
            for name,val,key,idx in (("left",.12,"anchorMin",0),("bottom",.15,"anchorMin",1),
                                     ("right",.85,"anchorMax",0),("top",.9,"anchorMax",1)):
                s=await req("setConfig",name=name,number=val)
                assert near(s[name],val) and near(s[key][idx],val) and s["width"]>0 and s["height"]>0,s
                passed("better_scene_loader_native_"+name+"_anchor",value=val,actual=s[key][idx])
            await req("setConfig",name="left",number=.99,expect="invalid_value")
            for n in (30,90):
                s=await req("setConfig",name="margin",number=n)
                assert near(s["margin"],n) and all(near(x,n) for x in s["offsetMin"]) and all(near(x,-n) for x in s["offsetMax"]),s
            passed("better_scene_loader_native_margin",values=[30,90])
            # Native toggle may initially disagree with the backing ConfigEntry.
            # Changing both states through actual callbacks establishes native behavior.
            s=await req("configState")
            first=not s["autoCloseToggle"]
            for val in (first,not first):
                s=await req("setAutoClose",value=val)
                assert s["autoClose"]==s["autoCloseToggle"]==val,s
            passed("better_scene_loader_native_auto_close_toggle",values=[first,not first])
            await req("close")
            ids.append((await raw(type="add",command="item",group=0,category=0,itemId=1))["objectId"])
            p3=await save(ids,[7,8,9],1700000020)
            await req("open")
            await until("state",lambda s:s["open"] and s["active"])
            await req("refreshFixture")
            await rows([p1,p2,p3])
            passed("better_scene_loader_native_refresh",before=2,after=3)
            sizes=[p.stat().st_size for p in (p1,p2,p3)]
            if len(set(sizes))<3:
                # Distinct size required to establish independent size-order evidence.
                raise AssertionError(("Fixture sizes not unique",sizes))
            asc=sorted((p1,p2,p3),key=lambda p:p.stat().st_size)
            await req("setFixtureSort",option="SizeAscending")
            await rows(asc)
            await req("setFixtureSort",option="SizeDescending")
            await rows(asc[::-1])
            passed("better_scene_loader_native_size_sort",sizes=[p.stat().st_size for p in asc])
            async def scene_nodes():
                return await tree()
            async def wait_scene(count,positions):
                end=time.monotonic()+25
                while True:
                    ns=await scene_nodes()
                    f=await req("fixtureState")
                    actual=sorted(tuple(round(float(v),2) for v in x["objectInfo"]["transform"]["pos"]) for x in ns)
                    if len(ns)==count and actual==sorted(positions) and not f["busy"]:
                        return ns
                    assert time.monotonic()<end,(ns,f,positions)
                    await asyncio.sleep(.15)
            async def target_args(path):
                f=await ready(len(owned))
                index=asc[::-1].index(path)
                await req("hoverFixtureRow",row=index,itemKey=path.name,name=owned[path])
                return dict(row=index,itemKey=path.name,name=owned[path],objectIds=sorted(n["objectInfo"]["id"] for n in await tree()),value=True)
            args=await target_args(p1)
            await req("loadFixture",**dict(args,value=False),expect="confirmation_required")
            await req("loadFixture",**dict(args,objectIds=[]),expect="selection_mismatch")
            await req("loadFixture",**dict(args,name="0"*64),expect="target_changed")
            await req("setAutoClose",value=True)
            await req("loadFixture",**args)
            loaded=await wait_scene(1,[(1,2,3)])
            loaded_id=loaded[0]["objectInfo"]["id"]
            await until("state",lambda s:not s["open"] and not s["toolbar"])
            node=await ui("nativeWorkspace","readNode",objectId=loaded_id)
            assert node["rendererCount"]>0 and node["itemActive"],node
            passed("better_scene_loader_native_load_and_auto_close",objectCount=1,position=[1,2,3])
            await req("open")
            await ready(3)
            await req("setAutoClose",value=False)
            args=await target_args(p2)
            await req("importFixture",**args)
            ns=await wait_scene(3,[(1,2,3),(4,5,6),(0,0,0)])
            assert loaded_id in {n["objectInfo"]["id"] for n in ns},ns
            assert (await req("state"))["open"]
            passed("better_scene_loader_native_import_preserves_scene",objectCount=3,originalId=loaded_id)
            await req("setConfig",name="confirmDelete",value=True)
            args=await target_args(p3)
            await req("resolveFixtureDelete",**dict(args,option="yes"),expect="control_disabled")
            s=await req("requestFixtureDelete",**args)
            assert s["confirmationVisible"] and p3.is_file() and digest(p3)==owned[p3],s
            passed("better_scene_loader_native_delete_confirmation")
            await req("resolveFixtureDelete",**dict(args,option="no"))
            assert p3.is_file() and digest(p3)==owned[p3] and not (await req("fixtureState"))["confirmationVisible"]
            passed("better_scene_loader_native_delete_cancel")
            args=await target_args(p3)
            await req("requestFixtureDelete",**args)
            s=await req("resolveFixtureDelete",**dict(args,option="yes"))
            assert not p3.exists() and not s["confirmationVisible"] and s["fileCount"]==s["rowCount"]==2,s
            del owned[p3]
            assert all(p.is_file() and digest(p)==sha for p,sha in owned.items())
            passed("better_scene_loader_native_delete_owned_file",remaining=2)
            await req("refreshFixture")
            await rows([p for p in asc[::-1] if p in owned])
            await req("setConfig",name="confirmDelete",value=False)
            remaining=[p for p in asc[::-1] if p in owned]
            chosen=remaining[-1]
            args=dict(row=len(remaining)-1,itemKey=chosen.name,name=owned[chosen],objectIds=sorted(n["objectInfo"]["id"] for n in await tree()),value=True)
            # Even when the native preference permits immediate deletion, the adapter refuses it.
            await req("requestFixtureDelete",**args,expect="control_disabled")
            assert all(p.is_file() and digest(p)==sha for p,sha in owned.items())
            await req("setConfig",name="confirmDelete",value=c0["confirmDelete"])
            passed("better_scene_loader_native_confirm_delete_guard")
            await req("setConfig",name="columnAmount",number=1)
            await ready(2)
            scroll=await until("fixtureScrollState",lambda s:s["scrollable"] and s["rowCount"]==2)
            await req("setFixtureScroll",number=-.1,expect="invalid_value")
            await req("setFixtureScroll",number=1)
            top=await until("fixtureScrollState",lambda s:near(s["position"],1))
            await req("setFixtureScroll",number=0)
            bottom=await until("fixtureScrollState",lambda s:near(s["position"],0))
            extent=bottom["contentHeight"]-bottom["viewportHeight"]
            assert extent>10 and abs(bottom["contentY"]-top["contentY"])>extent*.9,(top,bottom)
            await req("setFixtureScroll",number=.5)
            middle=await until("fixtureScrollState",lambda s:near(s["position"],.5))
            assert abs(middle["contentY"]-(top["contentY"]+bottom["contentY"])/2)<3,(top,middle,bottom)
            await req("setFixtureScroll",number=1)
            passed("better_scene_loader_native_scroll",contentHeight=bottom["contentHeight"],
                   viewportHeight=bottom["viewportHeight"],topY=top["contentY"],bottomY=bottom["contentY"],midY=middle["contentY"])
            await req("openFixtureFilter")
            f=await until("fixtureFilterState",lambda s:s["open"] and s["interactable"] and s["empty"])
            assert f["total"]>=2 and f["active"]==f["total"] and f["fixtureActive"]==1,f
            await req("setFixtureFilter",option="bad",expect="invalid_value")
            await req("setFixtureFilter",option="fixture")
            filtered=await until("fixtureFilterState",lambda s:s["open"] and s["fixtureFilter"] and s["active"]==1+s["reset"])
            assert filtered["fixtureActive"]==1 and filtered["categorySelected"] and filtered["active"]<f["active"],filtered
            await req("closeFixtureFilter",expect="control_disabled")
            await req("clearFixtureFilter")
            cleared=await until("fixtureFilterState",lambda s:s["empty"] and s["active"]==f["total"])
            assert cleared["fixtureActive"]==1,cleared
            await req("closeFixtureFilter")
            await until("fixtureFilterState",lambda s:not s["open"])
            passed("better_scene_loader_native_category_filter",allCount=f["total"],filteredCount=filtered["active"],clearedCount=cleared["active"])
            before=await req("fixtureDragState")
            assert not before["pointerDown"]
            await req("dragFixtureHeader",vector=[101,0],expect="invalid_value")
            moved=await req("dragFixtureHeader",vector=[35,-24])
            assert abs(moved["x"]-before["x"]-35)<2 and abs(moved["y"]-before["y"]+24)<2 and not moved["pointerDown"],(before,moved)
            restored=await req("dragFixtureHeader",vector=[-35,24])
            assert abs(restored["x"]-before["x"])<2 and abs(restored["y"]-before["y"])<2 and not restored["pointerDown"],(before,restored)
            assert near(restored["width"],before["width"]) and near(restored["height"],before["height"])
            passed("better_scene_loader_native_drag_header",before=[before["x"],before["y"]],moved=[moved["x"],moved["y"]],restored=[restored["x"],restored["y"]])
            save_state=await req("fixtureSaveState")
            print(json.dumps(dict(test="better_scene_loader_save_patch_inventory",status="OBSERVED",state=save_state["nativeAbi"])),flush=True)
            assert not save_state["busy"] and save_state["fileCount"]==2,save_state
            assert all(p["allowed"] for m in save_state["nativeAbi"]["methods"] for p in m["patches"]),save_state["nativeAbi"]
            save_args=dict(row=save_state["row"],value=True,
                           objectIds=sorted(n["objectInfo"]["id"] for n in await tree()),
                           option="palette-open" if save_state["paletteVisible"] else "palette-closed")
            root_before={p.name for p in folder.parent.iterdir() if p.is_file()}
            await req("saveFixture",**dict(save_args,value=False),expect="confirmation_required")
            await req("saveFixture",**dict(save_args,row=-1),expect="selection_mismatch")
            assert len(list(folder.iterdir()))==2
            saved=await req("saveFixture",**save_args)
            p4=folder/saved["name"]
            assert re.fullmatch(r"KKStudioSocket_[0-9a-f]{32}\.png",p4.name)
            assert p4.is_file() and ordinary(p4) and digest(p4)==saved["sha256"] and p4.stat().st_size==saved["bytes"],saved
            owned[p4]=saved["sha256"]
            assert saved["nativeSaveCalls"]==1 and saved["scopedHookRemoved"] and saved["notificationRequested"] and saved["objectCount"]==3,saved
            assert {p.name for p in folder.parent.iterdir() if p.is_file()}==root_before
            deadline=time.monotonic()+15
            observed=False
            while True:
                notice=await native("saveNotificationState")
                observed=observed or notice["observed"] or notice["exact"]
                if not notice["pending"] and not notice["visible"]:break
                assert time.monotonic()<deadline,notice
                await asyncio.sleep(.06)
            assert observed,notice
            await req("refreshFixture")
            await ready(3)
            await req("setFixtureSort",option="SizeDescending")
            order=sorted(owned,key=lambda p:p.stat().st_size,reverse=True)
            await rows(order)
            saved_index=order.index(p4)
            await req("hoverFixtureRow",row=saved_index,itemKey=p4.name,name=owned[p4])
            await req("loadFixture",row=saved_index,itemKey=p4.name,name=owned[p4],
                      objectIds=sorted(n["objectInfo"]["id"] for n in await tree()),value=True)
            await wait_scene(3,[(1,2,3),(4,5,6),(0,0,0)])
            passed("better_scene_loader_native_save_redirect",bytes=saved["bytes"],sha256=saved["sha256"],
                   objectCount=3,nativeSaveCalls=1,rootUnchanged=True,notificationObserved=observed)
            # Inspect only Explorer window count and an exact fixture match. Never close a pre-existing window.
            def explorer(close=False):
                command=r"""
$ErrorActionPreference='Stop'
$shell=New-Object -ComObject Shell.Application
$items=@($shell.Windows()|Where-Object {$_.FullName -like '*\explorer.exe'})
$matches=@($items|Where-Object {
    try{[string]::Equals($_.Document.Folder.Self.Path,$env:KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE,[StringComparison]::OrdinalIgnoreCase)}
    catch{$false}
})
if($env:KKSS_TEST_CLOSE_FIXTURE -eq '1' -and $matches.Count -eq 1 -and $items.Count -eq 1){$matches[0].Quit()}
@{total=$items.Count;matching=$matches.Count}|ConvertTo-Json -Compress
"""
                env=dict(os.environ,KKSS_TEST_CLOSE_FIXTURE="1" if close else "0",KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE=str(folder))
                result=subprocess.run(["powershell.exe","-NoProfile","-NonInteractive","-Command",command],
                                      capture_output=True,text=True,timeout=15,check=True,env=env)
                return json.loads(result.stdout)
            initial_explorer=await asyncio.get_event_loop().run_in_executor(None,explorer)
            assert initial_explorer=={"total":0,"matching":0},initial_explorer
            await req("openFixtureFolder",value=False,expect="confirmation_required")
            try:
                requested=await req("openFixtureFolder",value=True)
                assert requested["requested"] and requested["fixtureSelected"],requested
                deadline=time.monotonic()+12
                while True:
                    shell=await asyncio.get_event_loop().run_in_executor(None,explorer)
                    if shell=={"total":1,"matching":1}:break
                    assert time.monotonic()<deadline,shell
                    await asyncio.sleep(.2)
                passed("better_scene_loader_native_folder_shell",exactFixtureWindow=1)
            finally:
                await asyncio.get_event_loop().run_in_executor(None,lambda:explorer(True))
            deadline=time.monotonic()+8
            while True:
                shell=await asyncio.get_event_loop().run_in_executor(None,explorer)
                if shell==initial_explorer:break
                assert time.monotonic()<deadline,shell
                await asyncio.sleep(.2)
            passed("better_scene_loader_fixture_explorer_restored")
        finally:
            try:
                s=await req("state")
                if not s["open"]:await req("open")
                await until("fixtureState",lambda s:s["loading"]==0)
                f=await req("fixtureState")
                if f["selected"]:await req("restoreFixtureCategory")
                await until("fixtureState",lambda s:s["rootSelected"] and s["loading"]==0)
                if configured:
                    for name,val in (("left",0),("bottom",0),("right",1),("top",1)):
                        await req("setConfig",name=name,number=val)
                    for name in ("left","bottom","right","top","margin","columnAmount","scrollSensitivity"):
                        await req("setConfig",name=name,number=c0[name])
                    await req("setConfig",name="defaultSort",option=c0["defaultSort"])
                    await req("setConfig",name="confirmDelete",value=c0["confirmDelete"])
                    s=await req("configState")
                    if s["autoCloseToggle"]!=c0["autoCloseToggle"]:
                        await req("setAutoClose",value=c0["autoCloseToggle"])
                    # The runner restores exact disk config even if startup toggle differed.
                if not initial["open"]:await req("close")
            finally:
                for n in await tree():await raw(type="delete",id=n["objectInfo"]["id"])
                await menu(option=original["tab"])
                assert await tree()==[]
                for p,sha in owned.items():
                    assert p.parent==folder and p.is_file() and ordinary(p) and digest(p)==sha,p
                    p.unlink()
                assert not list(folder.iterdir()),"Unexpected fixture entries preserved"
                passed("better_scene_loader_owned_files_and_scene_restored",files=len(owned))

if __name__=="__main__":asyncio.run(main())
