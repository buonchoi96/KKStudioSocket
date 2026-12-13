"""Verify StudioWindowResize startup-only native Add catalog geometry."""
import asyncio
import configparser
import json
import math
import pathlib
import sys
import time

import websockets

GUID="StudioWindowResize"
RATIO="Amount of height expansion"
ENABLED="Item and map lists"
KEY=dict(guid=GUID,category="Expand")


def near(a,b,tol=.1):
    return math.isclose(a,b,abs_tol=tol,rel_tol=0)


def geometry_equal(a,b):
    return len(a)==len(b) and all(x["path"]==y["path"] and x["imageType"]==y["imageType"] and all(
        len(x[k])==len(y[k]) and all(near(u,v) for u,v in zip(x[k],y[k]))
        for k in ("offsetMin","offsetMax","size","viewportSize","viewportAnchorMin","viewportAnchorMax","scrollbarAnchorMin","scrollbarAnchorMax"))
        for x,y in zip(a,b))


async def main():
    phase,cfg_path,prefix=sys.argv[1:]
    assert phase in ("baseline","disabled","changed")
    cfg_path=pathlib.Path(cfg_path)
    def previous(name):
        records=[json.loads(line) for line in pathlib.Path(prefix+"-studio-window-resize-"+name+".jsonl").read_text(encoding="utf-8-sig").splitlines()]
        return next(x for x in records if x["test"]=="window_resize_"+name and x["status"]=="PASS")
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),30))
        async def req(adapter,action,expect=None,**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        async def cfg(action,**p):return await req("configurationManager",action,**p)
        async def add(action,**p):return await req("nativeAdd",action,**p)
        async def work(action,**p):return await req("nativeWorkspace",action,**p)
        async def disk(ratio,enabled):
            end=time.monotonic()+5
            while True:
                c=configparser.ConfigParser(interpolation=None)
                c.read(cfg_path,encoding="utf-8-sig")
                if c.has_option("Expand",RATIO) and c.has_option("Expand",ENABLED):
                    if near(c.getfloat("Expand",RATIO),ratio,.0001) and c.getboolean("Expand",ENABLED) is enabled:return
                assert time.monotonic()<end,(ratio,enabled)
                await asyncio.sleep(.1)
        async def settings():
            return (await cfg("getScalar",**KEY,name=RATIO))["value"],(await cfg("getBoolean",**KEY,name=ENABLED))["value"]
        async def set_settings(ratio,enabled):
            await cfg("open")
            await cfg("search",search="StudioWindowResize")
            assert near((await cfg("setScalar",**KEY,name=RATIO,number=ratio))["value"],ratio,.0001)
            assert (await cfg("setBoolean",**KEY,name=ENABLED,value=enabled))["value"] is enabled
            await disk(ratio,enabled)
            await cfg("close")
        async def select_panel(kind):
            s=await add("panels")
            b=next(x for x in s["panels"] if x["id"]==kind)
            assert b["enabled"] and b["bindingVerified"],b
            if s["selected"]!=b["row"]:
                s=await add("setPanel",row=s["selected"],number=b["row"])
            assert s["selected"]==b["row"],s
            await asyncio.sleep(.2)
        async def observe():
            await work("setTab",option="add")
            out=[]
            for kind in ("item","map"):
                await select_panel(kind)
                if kind=="item":
                    groups=await add("groups",limit=200)
                    group=next(x for x in groups["items"] if x["id"]==0 and x["enabled"])
                    if groups["selected"]!=0:
                        await add("selectGroup",row=0,name=group["name"],number=groups["selected"],limit=200)
                    cats=await add("categories",limit=200)
                    assert cats["group"]==0,cats
                    page=cats["page"]
                    cat=next(x for x in page["items"] if x["id"]==0 and x["enabled"])
                    if page["selected"]!=0:
                        await add("selectCategory",row=0,name=cat["name"],number=page["selected"],parentId=0,limit=200)
                    await asyncio.sleep(.2)
                out+=await add("catalogGeometry",option=kind)
            assert [r["path"] for r in out]==["02_Item/Scroll View Group","02_Item/Scroll View Category","02_Item/Scroll View Item","03_Map"],out
            assert all(r["size"][1]>0 and r["viewportSize"][1]>0 for r in out),out
            return out
        def resized(rows,ratio):
            expected=-300-1100*ratio
            assert all(near(r["offsetMin"][1],expected) and r["imageType"]=="Sliced" and near(r["viewportAnchorMin"][1],0) and near(r["viewportAnchorMax"][1],1) for r in rows),rows
        def passed(**p):print(json.dumps(dict(test="window_resize_"+phase,status="PASS",**p)),flush=True)
        assert (await raw(type="tree"))["data"]==[]
        initial_ui=await cfg("state")
        initial_menu=await work("menu")
        await work("setTab",option="add")
        initial_panel=(await add("panels"))["selected"]
        try:
            await cfg("open")
            await cfg("search",search="StudioWindowResize")
            page=await cfg("settings",guid=GUID,limit=100)
            for name,flag in ((RATIO,"scalarWritable"),(ENABLED,"booleanWritable")):
                items=[x for x in page["items"] if x["category"]=="Expand" and x["name"]==name]
                assert len(items)==1 and items[0][flag],page
            ratio,enabled=await settings()
            await disk(ratio,enabled)
            await cfg("close")
            await add("catalogGeometry",option="invalid",expect="invalid_value")
            rows=await observe()
            if phase=="baseline":
                assert near(ratio,.3,.0001) and enabled, (ratio,enabled)
                resized(rows,ratio)
                await set_settings(ratio,False)
                live=await observe()
                assert geometry_equal(rows,live),(rows,live)
                passed(ratio=ratio,enabled=enabled,rows=rows,afterSetting=live,nextRatio=ratio,nextEnabled=False)
            elif phase=="disabled":
                base=previous("baseline")
                assert near(ratio,base["ratio"],.0001) and not enabled,(ratio,enabled)
                assert all(not near(r["offsetMin"][1],b["offsetMin"][1]) and r["size"][1]<b["size"][1] for r,b in zip(rows,base["rows"])),(rows,base)
                await set_settings(.4,True)
                live=await observe()
                assert geometry_equal(rows,live),(rows,live)
                passed(ratio=ratio,enabled=enabled,rows=rows,afterSetting=live,nextRatio=.4,nextEnabled=True)
            else:
                base=previous("baseline");off=previous("disabled")
                assert near(ratio,.4,.0001) and enabled,(ratio,enabled)
                resized(rows,ratio)
                assert all(near(r["offsetMin"][1]-b["offsetMin"][1],-110) and near(r["size"][1]-b["size"][1],110) and r["size"][1]>d["size"][1] for r,b,d in zip(rows,base["rows"],off["rows"])),(rows,base,off)
                await set_settings(base["ratio"],base["enabled"])
                live=await observe()
                assert geometry_equal(rows,live),(rows,live)
                passed(ratio=ratio,enabled=enabled,rows=rows,afterSetting=live,restoredRatio=base["ratio"],restoredEnabled=base["enabled"])
        finally:
            await work("setTab",option="add")
            current=await add("panels")
            if current["selected"]!=initial_panel:
                await add("setPanel",row=current["selected"],number=initial_panel)
            await work("setTab",option=initial_menu["tab"])
            await cfg("open")
            await cfg("search",search=initial_ui["search"])
            if initial_ui["open"]:
                await cfg("open")
            else:
                await cfg("close")
            assert (await raw(type="tree"))["data"]==[] and await cfg("state")==initial_ui

if __name__=="__main__":asyncio.run(main())
