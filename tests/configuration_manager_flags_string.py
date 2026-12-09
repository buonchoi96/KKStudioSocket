"""Verify ordinary Configuration Manager flags and restricted filename tag against persisted values."""
import asyncio
import configparser
import json
import pathlib
import sys
import time
import websockets

async def main():
    path=pathlib.Path(sys.argv[1])
    guid="com.bepis.bepinex.screenshotmanager"
    flags=dict(guid=guid,category="General",name="Camera guide lines")
    tag=dict(guid=guid,category="General",name="Filename prefix")
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="configurationManager",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        def disk(key):
            parser=configparser.ConfigParser(interpolation=None)
            parser.read(path,encoding="utf-8-sig")
            return parser[key["category"]][key["name"]]
        def names(v):
            return {x.strip() for x in v.split(",")}
        async def verify_flags(value,mask):
            deadline=time.monotonic()+8
            while names(disk(flags))!=names(value):
                assert time.monotonic()<deadline,(disk(flags),value)
                await asyncio.sleep(.1)
            actual=await req("getFlags",**flags)
            assert names(actual["value"])==names(value) and actual["mask"]==mask,actual
        async def verify_tag(value):
            deadline=time.monotonic()+8
            while disk(tag)!=value:
                assert time.monotonic()<deadline,"Native filename tag persistence mismatch"
                await asyncio.sleep(.1)
            assert (await req("getString",**tag))["value"]==value
        initial=await req("state")
        f0=t0=None
        try:
            await req("open")
            await req("search",search="")
            await req("filter",filter="normal",value=True)
            await req("filter",filter="advanced",value=True)
            await req("search",search="Screenshot Manager")
            page=await req("settings",guid=guid,limit=200)
            fs=[r for r in page["items"] if r["category"]==flags["category"] and r["name"]==flags["name"]]
            ts=[r for r in page["items"] if r["category"]==tag["category"] and r["name"]==tag["name"]]
            assert len(fs)==1 and fs[0]["flagsWritable"],fs
            assert len(ts)==1 and ts[0]["stringWritable"],ts
            f0=await req("getFlags",**flags)
            opts={o["name"]:o["mask"] for o in f0["options"]}
            assert opts=={"None":0,"Framing":1,"GridThirds":2,"GridPhi":4,"Border":8,"CrossOut":16,"SideV":32,"CenterLines":64},opts
            await verify_flags(f0["value"],f0["mask"])
            passed("flags_native_discovery",options=opts)
            alternate="Border, CenterLines" if f0["mask"]!=72 else "Framing, GridThirds"
            expected=sum(opts[n] for n in names(alternate))
            changed=await req("setFlags",**flags,option=alternate)
            assert changed["mask"]==expected and names(changed["value"])==names(alternate),changed
            await verify_flags(alternate,expected)
            passed("flags_combination_disk_readback",mask=expected)
            for invalid in ("","128","None, Border","Border, Border","border","Border, Missing"):
                await req("setFlags",**flags,option=invalid,expect="invalid_value")
            await verify_flags(alternate,expected)
            passed("flags_invalid_values_no_mutation")
            cleared=await req("setFlags",**flags,option="None")
            assert cleared["mask"]==0,cleared
            await verify_flags("None",0)
            passed("flags_clear_native")
            reset=await req("resetFlags",**flags)
            assert reset["mask"]==3 and names(reset["value"])==names(f0["defaultValue"]),reset
            await verify_flags(reset["value"],reset["mask"])
            passed("flags_reset_native")
            t0=await req("getString",**tag)
            await verify_tag(t0["value"])
            passed("string_native_discovery")
            text="KKStudioSocket_test-tag"
            if t0["value"]==text:text="KKStudioSocket_test-tag2"
            assert (await req("setString",**tag,option=text))["value"]==text
            await verify_tag(text)
            passed("string_edit_disk_readback",fixture=text)
            for invalid in ("../escape","bad/path","bad\\path","abc\nxyz","x"*65):
                await req("setString",**tag,option=invalid,expect="invalid_value")
            await req("getString",**dict(tag,name="Screenshot filename Name override"),expect="control_disabled")
            await verify_tag(text)
            passed("string_scope_and_invalid_guard")
            reset=await req("resetString",**tag)
            assert reset["value"]==t0["defaultValue"]=="",reset
            await verify_tag("")
            passed("string_reset_native")
        finally:
            if t0 is not None:
                await req("setString",**tag,option=t0["value"])
                await verify_tag(t0["value"])
                passed("string_original_restored")
            if f0 is not None:
                await req("setFlags",**flags,option=f0["value"])
                await verify_flags(f0["value"],f0["mask"])
                passed("flags_original_restored")
            await req("search",search="")
            await req("filter",filter="normal",value=initial["normal"])
            await req("filter",filter="advanced",value=initial["advanced"])
            await req("search",search=initial["search"])
            if not initial["open"]:await req("close")
            assert (await req("state"))==initial
            passed("typed_window_restored")
if __name__=="__main__":
    asyncio.run(main())
