"""Qualify reviewed Screencap r21.2 settings via Configuration Manager and native ABI readback."""
import asyncio
import configparser
import json
import math
import pathlib
import sys
import time
import websockets

async def main():
    path=pathlib.Path(sys.argv[1])
    guid="com.bepis.bepinex.screenshotmanager"
    res=dict(guid=guid,category="360 Screenshots",name="360 screenshot resolution")
    half=dict(guid=guid,category="360 Screenshots",name="Use 180 mode instead of 360")
    separation=dict(guid=guid,category="3D Settings",name="3D screenshot image separation offset")
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def req(action,adapter="configurationManager",expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter=adapter,action=action,**p)))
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
        async def persisted(key,expected,parse=str):
            deadline=time.monotonic()+8
            while True:
                actual=parse(disk(key))
                if (math.isclose(actual,expected,abs_tol=1e-5) if isinstance(expected,float) else actual==expected):
                    return
                assert time.monotonic()<deadline,(key,expected,actual)
                await asyncio.sleep(.1)
        async def probe(resolution,is180,offset):
            state=await req("probe",adapter="videoExportCompatibility")
            assert state["pair"]=="r21.2-compatible" and state["configUnchanged"],state
            assert state["resolution360"]==resolution and state["is180"]==is180,state
            assert math.isclose(state["separation"],offset,abs_tol=1e-5),state
            rows={(r["mode"],r["stereo"]):r for r in state["rows"]}
            assert len(rows)==4,rows
            for stereo in (False,True):
                r=rows[(1,stereo)]
                assert r["width"]==resolution/(2 if is180 else 1)*(2 if stereo else 1) and r["height"]==resolution//2,r
            return state
        initial=await req("state")
        original_res=original_half=original_sep=None
        try:
            await req("open")
            await req("search",search="")
            await req("filter",filter="normal",value=True)
            await req("filter",filter="advanced",value=True)
            await req("search",search="Screenshot Manager")
            page=await req("settings",guid=guid,limit=200)
            for key,kind,writable in ((res,"Resolution360Size","scalarWritable"),(half,"Boolean","booleanWritable"),(separation,"Single","scalarWritable")):
                rows=[s for s in page["items"] if s["category"]==key["category"] and s["name"]==key["name"]]
                assert len(rows)==1 and rows[0]["kind"]==kind and rows[0][writable],rows
            original_res=await req("getScalar",**res)
            original_half=(await req("getBoolean",**half))["value"]
            original_sep=await req("getScalar",**separation)
            options=["_1024","_2048","_4096","_8192"]
            assert original_res["kind"]=="enum" and set(original_res["options"])==set(options),original_res
            assert original_res["defaultValue"]=="_4096" and original_res["value"] in options,original_res
            assert original_sep["kind"]=="number" and math.isclose(original_sep["min"],0) and math.isclose(original_sep["max"],.9,abs_tol=1e-5),original_sep
            # Old restored file may use numeric enum storage. Native readback is authoritative before first mutation.
            await probe(int(original_res["value"][1:]),original_half,original_sep["value"])
            passed("screencap_config_discovery",options=options,separationRange=[original_sep["min"],original_sep["max"]])
            for mode in (False,True):
                assert (await req("setBoolean",**half,value=mode))["value"]==mode
                await persisted(half,mode,lambda v:v.lower()=="true")
                for option in options:
                    assert (await req("setScalar",**res,option=option))["value"]==option
                    await persisted(res,option)
                    assert (await req("getScalar",**res))["value"]==option
                    s=await probe(int(option[1:]),mode,original_sep["value"])
                    passed("screencap_panorama_dimensions",resolution=int(option[1:]),is180=mode,rows=[r for r in s["rows"] if r["mode"]==1])
            for invalid in ("1024","_512","_4096,_2048",""):
                await req("setScalar",**res,option=invalid,expect="invalid_value")
            await req("setScalar",**res,number=1024,expect="invalid_value")
            await req("setBoolean",**half,expect="invalid_value")
            assert (await req("getScalar",**res))["value"]=="_8192"
            await persisted(res,"_8192")
            await probe(8192,True,original_sep["value"])
            passed("screencap_panorama_invalid_guards")
            reset=await req("resetScalar",**res)
            assert reset["value"]=="_4096",reset
            await persisted(res,"_4096")
            assert (await req("resetBoolean",**half))["value"] is False
            await persisted(half,False,lambda v:v.lower()=="true")
            await probe(4096,False,original_sep["value"])
            passed("screencap_panorama_reset")
            for value in (.1,.4):
                changed=await req("setScalar",**separation,number=value)
                assert math.isclose(changed["value"],value,abs_tol=1e-5),changed
                await persisted(separation,value,float)
                s=await probe(4096,False,value)
                normal=next(r for r in s["rows"] if r["mode"]==0 and r["stereo"])
                expected=(s["resolutionX"]-int(s["resolutionX"]*s["separation"]))*2
                assert normal["width"]==expected,normal
                passed("screencap_stereo_overlap_dimensions",offset=value,width=normal["width"])
            for value in (-.1,1):
                await req("setScalar",**separation,number=value,expect="invalid_value")
            await persisted(separation,.4,float)
            await probe(4096,False,.4)
            passed("screencap_stereo_overlap_invalid_guard")
            reset=await req("resetScalar",**separation)
            assert math.isclose(reset["value"],original_sep["defaultValue"],abs_tol=1e-5),reset
            await persisted(separation,original_sep["defaultValue"],float)
            await probe(4096,False,original_sep["defaultValue"])
            passed("screencap_stereo_overlap_reset")
        finally:
            if original_sep is not None:
                await req("setScalar",**separation,number=original_sep["value"])
                await persisted(separation,original_sep["value"],float)
            if original_half is not None:
                await req("setBoolean",**half,value=original_half)
                await persisted(half,original_half,lambda v:v.lower()=="true")
            if original_res is not None:
                await req("setScalar",**res,option=original_res["value"])
                await persisted(res,original_res["value"])
            if original_res is not None and original_half is not None and original_sep is not None:
                await probe(int(original_res["value"][1:]),original_half,original_sep["value"])
                passed("screencap_original_values_restored")
            await req("search",search="")
            await req("filter",filter="normal",value=initial["normal"])
            await req("filter",filter="advanced",value=initial["advanced"])
            await req("search",search=initial["search"])
            if not initial["open"]:
                await req("close")
            assert await req("state")==initial
            passed("screencap_config_window_restored")

if __name__=="__main__":
    asyncio.run(main())