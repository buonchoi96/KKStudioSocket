"""Native Configuration Manager shortcut edit, clear, reset, and disk readback."""
import asyncio
import configparser
import json
import pathlib
import sys
import time
import websockets

async def main():
    path=pathlib.Path(sys.argv[1])
    item_layer=len(sys.argv)==3 and sys.argv[2]=="itemLayerEdit"
    key=(dict(guid="keelhauled.itemlayeredit",category="General",name="Change layer") if item_layer
         else dict(guid="MarC0.FPSCounter",category="General",name="Toggle counter and reset stats"))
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
        def disk():
            parser=configparser.ConfigParser(interpolation=None)
            parser.read(path,encoding="utf-8-sig")
            return parser[key["category"]][key["name"]]
        async def verify(value):
            deadline=time.monotonic()+8
            while disk()!=value["serialized"]:
                assert time.monotonic()<deadline,(disk(),value)
                await asyncio.sleep(.1)
            assert (await req("getShortcut",**key))["value"]==value
            if item_layer:
                await ws.send(json.dumps(dict(type="ui",adapter="itemLayerEdit",action="shortcut")))
                native=json.loads(await asyncio.wait_for(ws.recv(),20))
                assert native["type"]=="success" and native["data"]==value,native
        initial=await req("state")
        original=None
        try:
            await req("open")
            await req("search",search="")
            await req("filter",filter="shortcuts",value=True)
            await req("search",search="Item Layer Edit" if item_layer else "FPS Counter")
            page=await req("settings",guid=key["guid"],limit=200)
            rows=[s for s in page["items"] if s["category"]==key["category"] and s["name"]==key["name"]]
            assert len(rows)==1 and rows[0]["kind"]=="KeyboardShortcut" and rows[0]["shortcutWritable"],rows
            state=await req("getShortcut",**key)
            original=state["value"]
            assert not state["captureActive"],state
            await verify(original)
            passed("shortcut_discovery_native_readback",mainKey=original["mainKey"],modifiers=original["modifiers"])
            # Do not press any key: the native configuration setting is changed directly.
            alternate="F11 + LeftControl + LeftShift" if original["mainKey"]!="F11" else "F10 + RightAlt"
            changed=await req("setShortcut",**key,option=alternate)
            assert changed["value"]["mainKey"]==alternate.split(" + ")[0],changed
            assert set(changed["value"]["modifiers"])==set(alternate.split(" + ")[1:]),changed
            await verify(changed["value"])
            passed("shortcut_set_and_disk_readback",serialized=changed["value"]["serialized"])
            for invalid in ("","None","99999","f11","F11 + F11","F11 + A","Mouse0","JoystickButton0","F11 + ","F11 + LeftShift + LeftShift"):
                await req("setShortcut",**key,option=invalid,expect="invalid_value")
            await req("setShortcut",**dict(key,name="__missing__"),option=alternate,expect="setting_not_unique")
            if not item_layer:await req("setShortcut",**dict(key,name="Enable"),option=alternate,expect="unsupported_setting_type")
            await verify(changed["value"])
            passed("shortcut_invalid_values_no_mutation")
            cleared=await req("clearShortcut",**key)
            assert cleared["value"]["mainKey"]=="None" and not cleared["value"]["modifiers"],cleared
            assert cleared["value"]["serialized"] in ("","None"),cleared
            await verify(cleared["value"])
            passed("shortcut_clear_native",serialized=cleared["value"]["serialized"])
            reset=await req("resetShortcut",**key)
            assert reset["value"]==state["defaultValue"],reset
            await verify(reset["value"])
            passed("shortcut_reset_native",serialized=reset["value"]["serialized"])
        finally:
            if original is not None:
                if original["mainKey"]=="None":
                    restored=await req("clearShortcut",**key)
                else:
                    restored=await req("setShortcut",**key,option=original["serialized"])
                assert restored["value"]==original,restored
                await verify(original)
                passed("shortcut_original_restored")
            await req("search",search="")
            await req("filter",filter="shortcuts",value=initial["shortcuts"])
            await req("search",search=initial["search"])
            if not initial["open"]:await req("close")
            assert (await req("state"))==initial
            passed("shortcut_window_restored")
if __name__=="__main__":
    asyncio.run(main())
