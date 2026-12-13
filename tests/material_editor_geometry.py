"""Native Material Editor geometry readback and configuration-driven size changes."""
import asyncio
import configparser
import json
import math
import pathlib
import sys
import time

import websockets

GUID = "com.deathweasel.bepinex.materialeditor"


async def main():
    path = pathlib.Path(sys.argv[1])
    async with websockets.connect("ws://127.0.0.1:8765/ws", open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(), 20))

        async def req(action, adapter="materialEditor", expect=None, **p):
            r = await raw(type="ui", adapter=adapter, action=action, **p)
            if expect:
                assert r["type"] == "error" and r["code"] == expect, r
                return
            assert r["type"] == "success", r
            return r["data"]

        async def cfg(action, **p):
            return await req(action, adapter="configurationManager", **p)

        def near(a, b, tol=.002):
            if isinstance(b, list):
                return len(a) == len(b) and all(near(x, y, tol) for x, y in zip(a, b))
            return math.isclose(a, b, abs_tol=tol, rel_tol=1e-6)

        def key(name):
            return dict(guid=GUID, category="Config", name=name)

        async def disk(name, expected):
            deadline = time.monotonic()+5
            while True:
                c = configparser.ConfigParser(interpolation=None, strict=False)
                c.read(path, encoding="utf-8-sig")
                if c.has_option("Config", name) and near(c.getfloat("Config", name), expected):
                    return
                assert time.monotonic() < deadline, (name, expected)
                await asyncio.sleep(.1)

        def passed(test, **p):
            print(json.dumps(dict(test=test, status="PASS", **p)), flush=True)

        mi = await req("state")
        ci = await cfg("state")
        assert not mi["open"] and (await raw(type="tree"))["data"] == []
        oid = None
        original = {}
        async def geom():
            return await req("windowGeometry", objectId=oid)

        async def settle(w, h, scale):
            deadline = time.monotonic()+8
            while True:
                g = await geom()
                anchors = [.05, .05]
                end = [w*scale, h*scale]
                expected = [g["parentSize"][i]*(end[i]-anchors[i])+g["offsetMax"][i]-g["offsetMin"][i] for i in range(2)]
                if near(g["anchorMin"], anchors) and near(g["anchorMax"], end) and near(g["size"], expected, .1) and near(g["screenRect"][2:], [s*g["canvasScale"] for s in g["size"]], .8):
                    assert near(g["headerRect"][2], g["screenRect"][2], .8), g
                    return g
                assert time.monotonic() < deadline, (g, expected)
                await asyncio.sleep(.15)

        try:
            r = await raw(type="add", command="item", group=0, category=0, itemId=1)
            assert r["type"] == "success", r
            oid = r["objectId"]
            await req("windowGeometry", objectId=oid, expect="window_closed")
            await req("open", objectId=oid)
            await cfg("open")
            await cfg("search", search="Material Editor")
            page = await cfg("settings", guid=GUID, limit=200)
            for name in ("UI Width", "UI Height", "UI Scale"):
                matches = [s for s in page["items"] if s["category"] == "Config" and s["name"] == name]
                assert len(matches) == 1 and matches[0]["scalarWritable"], (name, matches)
                original[name] = (await cfg("getScalar", **key(name)))["value"]
                await disk(name, original[name])
            w, h, scale = (original[n] for n in ("UI Width", "UI Height", "UI Scale"))
            assert min(w, h) > .12 and scale >= 1, original
            initial = await settle(w, h, scale)
            ds = await req("discover")
            assert "windowGeometry" in next(a for a in ds if a["id"] == "materialEditor")["actions"]
            for name, index, alternate in (("UI Width", 0, w-.04), ("UI Height", 1, h-.04)):
                changed = await cfg("setScalar", **key(name), number=alternate)
                assert near(changed["value"], alternate)
                await disk(name, alternate)
                g = await settle(alternate if index == 0 else w, alternate if index == 1 else h, scale)
                assert g["size"][index] < initial["size"][index]-1 and near(g["size"][1-index], initial["size"][1-index], .1), (initial, g)
                assert g["screenRect"][index+2] < initial["screenRect"][index+2]-1 and near(g["screenRect"][3-index], initial["screenRect"][3-index], .8), (initial, g)
                await cfg("setScalar", **key(name), number=1.1, expect="invalid_value")
                assert near((await cfg("getScalar", **key(name)))["value"], alternate)
                await req("close")
                await req("open", objectId=oid)
                reopened = await settle(alternate if index == 0 else w, alternate if index == 1 else h, scale)
                assert near(reopened["size"], g["size"], .1) and near(reopened["screenRect"][2:], g["screenRect"][2:], .8)
                await cfg("setScalar", **key(name), number=original[name])
                await disk(name, original[name])
                restored = await settle(w, h, scale)
                assert near(restored["size"], initial["size"], .1) and near(restored["screenRect"], initial["screenRect"], .8), (initial, restored)
                passed("material_geometry_"+name.lower().replace(" ","_"), baseline=initial, changed=g, reopened=reopened, restored=restored, configured=alternate)
            name="UI Scale"
            alternate=scale-.25 if scale>=1.25 else scale+.25
            assert 1<=alternate<=3
            changed=await cfg("setScalar", **key(name), number=alternate)
            assert near(changed["value"], alternate)
            await disk(name, alternate)
            g=await settle(w,h,alternate)
            assert near(g["referenceResolution"], [1920/alternate,1080/alternate], .1),g
            assert near(g["canvasScale"],initial["canvasScale"]*alternate/scale,.002),g
            expected_screen=[initial["screen"][i]*([w,h][i]*alternate-.05) for i in range(2)]
            assert near(g["screenRect"][2:],expected_screen,.8) and not near(g["screenRect"][2:],initial["screenRect"][2:],1),g
            await cfg("setScalar", **key(name), number=3.1, expect="invalid_value")
            assert near((await cfg("getScalar", **key(name)))["value"],alternate)
            await req("close")
            await req("open",objectId=oid)
            reopened=await settle(w,h,alternate)
            assert near(reopened["screenRect"][2:],g["screenRect"][2:],.8) and near(reopened["referenceResolution"],g["referenceResolution"],.1),reopened
            await cfg("setScalar", **key(name),number=scale)
            await disk(name,scale)
            restored=await settle(w,h,scale)
            # Native UISettingChanged preserves world position while CanvasScaler changes.
            # Focus2 demonstrated a transient screen-origin drift on restoring scale.
            # Assert exact size/scale/anchors, not unsupported position restoration.
            assert near(restored["screenRect"][2:],initial["screenRect"][2:],.8) and near(restored["referenceResolution"],initial["referenceResolution"],.1),restored
            assert near(restored["size"],initial["size"],.1) and near(restored["canvasScale"],initial["canvasScale"]),restored
            assert near(restored["anchorMin"],initial["anchorMin"]) and near(restored["anchorMax"],initial["anchorMax"]),restored
            x,y,rw,rh=restored["screenRect"];sw,sh=restored["screen"]
            assert x>=0 and y>=0 and x+rw<=sw+.8 and y+rh<=sh+.8,restored
            drift=[restored["screenRect"][i]-initial["screenRect"][i] for i in range(2)]
            passed("material_geometry_ui_scale",baseline=initial,changed=g,reopened=reopened,restored=restored,configured=alternate,originDrift=drift,positionRestorationClaim=False)
            # Native scale callback does not restore origin. Use the separately
            # qualified position API and verify the entire original screen rect.
            await req("showLists",objectId=oid,value=False)
            repaired=await req("moveWindow",objectId=oid,vector=initial["screenRect"][:2])
            assert near(repaired["screenRect"],initial["screenRect"],.5),repaired
            await req("close")
            await req("open",objectId=oid)
            final=await settle(w,h,scale)
            assert near(final["screenRect"],initial["screenRect"],.5) and near(final["referenceResolution"],initial["referenceResolution"],.1),final
            passed("material_geometry_scale_position_recovery",baseline=initial,drifted=restored,recovered=repaired,reopened=final,explicitMoveRequired=True)
        finally:
            for name in ("UI Width", "UI Height", "UI Scale"):
                if name in original:
                    await cfg("setScalar", **key(name), number=original[name])
                    await disk(name, original[name])
            await cfg("search", search=ci["search"])
            if not ci["open"]:
                await cfg("close")
            assert await cfg("state") == ci
            if oid is not None and (await req("state"))["open"]:
                await req("showLists",objectId=oid,value=mi["lists"])
            await req("close")
            if oid is not None:
                r = await raw(type="delete", id=oid)
                assert r["type"] == "success", r
            assert (await raw(type="tree"))["data"] == [] and not (await req("state"))["open"]
            passed("material_geometry_cleanup")


if __name__ == "__main__":
    asyncio.run(main())
