"""Qualify a real native ConfigEntry<Double> with runner-owned temporary config."""
import asyncio
import configparser
import json
import math
import pathlib
import struct
import sys
import time
import websockets

KEY = dict(guid="KKStudioSocket", category="KKSS E2E Double Fixture", name="Precision")
DEFAULT = 0.125
VALUE = 0.12345678901234

def close(a,b):
    return math.isclose(float(a), b, rel_tol=0, abs_tol=1e-14)

async def main():
    path=pathlib.Path(sys.argv[1])
    assert abs(VALUE-struct.unpack("f",struct.pack("f",VALUE))[0])>1e-10
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=5) as ws:
        async def req(action,expect=None,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="configurationManager",action=action,**p)))
            r=json.loads(await asyncio.wait_for(ws.recv(),15))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def verify_disk(wanted):
            end=time.monotonic()+5
            while True:
                parser=configparser.ConfigParser(interpolation=None)
                parser.read(path,encoding="utf-8-sig")
                value=parser.get(KEY["category"],KEY["name"],fallback=None)
                if value is not None and close(value,wanted):return value
                assert time.monotonic()<end,(wanted,value)
                await asyncio.sleep(.1)
        initial=await req("state")
        original=None
        try:
            await req("open")
            await req("search",search="KKStudioSocket")
            page=await req("settings",guid=KEY["guid"],limit=200)
            rows=[r for r in page["items"] if r["category"]==KEY["category"] and r["name"]==KEY["name"]]
            assert len(rows)==1 and rows[0]["kind"]=="Double" and rows[0]["scalarWritable"],rows
            original=await req("getScalar",**KEY)
            assert original["kind"]=="number" and original["min"]==0 and original["max"]==1 and original["defaultValue"]==DEFAULT and original["value"]==DEFAULT,original
            disk=await verify_disk(DEFAULT)
            passed("config_double_native_discovery",row=rows[0],native=original,disk=disk)
            changed=await req("setScalar",**KEY,number=VALUE)
            assert close(changed["value"],VALUE),changed
            read=await req("getScalar",**KEY)
            assert close(read["value"],VALUE),read
            disk=await verify_disk(VALUE)
            passed("config_double_precision_readback",expected=VALUE,native=read["value"],disk=disk)
            for extra in (dict(number=-.01),dict(number=1.01),dict(option="bad"),{}):
                await req("setScalar",**KEY,expect="invalid_value",**extra)
            assert close((await req("getScalar",**KEY))["value"],VALUE)
            assert close(await verify_disk(VALUE),VALUE)
            passed("config_double_range_guards")
            reset=await req("resetScalar",**KEY)
            assert reset["value"]==DEFAULT and (await req("getScalar",**KEY))["value"]==DEFAULT,reset
            disk=await verify_disk(DEFAULT)
            passed("config_double_native_reset",native=reset["value"],disk=disk)
        finally:
            if original is not None:
                await req("setScalar",**KEY,number=original["value"])
                await verify_disk(original["value"])
            await req("search",search=initial["search"])
            if not initial["open"]:await req("close")
            final=await req("state")
            assert final==initial,(initial,final)
            passed("config_double_window_restored")

if __name__=="__main__":asyncio.run(main())
