"""Verify reviewed VideoExport/Screencap native size computation without rendering."""
import asyncio,json,os
import websockets
async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def req(action,expect=None):
            await ws.send(json.dumps(dict(type="ui",adapter="videoExportCompatibility",action=action)))
            r=json.loads(await asyncio.wait_for(ws.recv(),20))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        expected=os.environ["KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR"]
        assert expected in ("baseline","r21.2-compatible"),expected
        await req("capture",expect="unknown_action")
        state=await req("probe")
        assert state["pair"]==expected and state["isolated"] and state["configUnchanged"],state
        assert state["resolutionType"]==("System.Int32" if expected=="baseline" else "Screencap.Resolution360Size"),state
        assert len(state["rows"])==4,state
        for row in state["rows"]:
            if row["mode"]==0:
                x,y=state["resolutionX"],state["resolutionY"]
                w=(x-int(x*state["separation"]))*2 if row["stereo"] else x
            else:
                res=state["resolution360"]
                w=res/(2 if state["is180"] else 1)*(2 if row["stereo"] else 1)
                y=res//2
            assert abs(w-row["width"])<.01 and abs(y-row["height"])<.01,row
            passed("videoexport_native_size",pair=expected,**row)
        assert await req("probe")==state,state
        passed("videoexport_size_readonly_repeatability",pair=expected)
        async def plugin(guid,missing=False):
            await ws.send(json.dumps(dict(type="plugins",guid=guid,detail=True)))
            r=json.loads(await asyncio.wait_for(ws.recv(),8))
            if missing:
                assert r["type"]=="error" and r["code"]=="plugin_not_loaded",r
                return
            assert r["type"]=="success" and r["total"]==1,r
            return r["data"][0]
        active={
            "KK_com.bepis.bepinex.configurationmanager":"ConfigurationManagerKK.dll",
            "com.bepis.bepinex.extendedsave":"ExtensibleSaveFormat.dll",
            "com.bepis.bepinex.inputunlocker":"InputUnlocker.dll",
            "com.bepis.bepinex.screenshotmanager":"Screencap.dll",
            "com.bepis.bepinex.sideloader":"Sideloader.dll",
            "com.bepis.bepinex.sliderunlocker":"SliderUnlocker.dll",
        }
        for guid,filename in active.items():
            p=await plugin(guid)
            assert p["guid"]==guid and p["assembly"]==filename and p["enabled"],p
            actual=tuple(map(int,p["version"].split(".")))
            assert actual+(0,)*(4-len(actual))==((21,1,4,1) if expected=="baseline" else (21,2,0,0)),p
            assert all(d["satisfied"] for d in p["dependencies"] if d["hard"]),p
            passed("bepis_live_plugin",guid=guid,version=p["version"])
        for guid in ("com.bepis.bgmloader","com.bepis.bepinex.colorcorrector"):
            await plugin(guid,missing=True)
        passed("bepis_game_only_process_filter",count=2)
        ve=await plugin("com.joan6694.illusionplugins.videoexport")
        assert ve["version"]==os.environ.get("KKSTUDIOSOCKET_EXPECTED_VIDEOEXPORT_VERSION","2.1.1") and ve["enabled"] and all(d["satisfied"] for d in ve["dependencies"] if d["hard"]),ve
        passed("videoexport_live_dependencies",version=ve["version"])
        print(json.dumps(dict(test="videoexport_abi_probe",status="OBSERVED",state=state)),flush=True)
if __name__=="__main__":asyncio.run(main())