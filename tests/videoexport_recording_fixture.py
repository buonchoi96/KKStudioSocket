"""Verify actual VideoExport native recording with an isolated stock Cube and owned outputs."""
import asyncio
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import time
from PIL import Image, ImageStat
import websockets

async def main():
    root=Path(os.environ["KKSTUDIOSOCKET_VIDEOEXPORT_TEST_ROOT"]).resolve(strict=True)
    assert root.name.startswith("kkss-videoexport-fixture-")
    frames,output=root/"frames",root/"output"
    assert frames.is_dir() and output.is_dir() and not list(frames.iterdir()) and not list(output.iterdir())
    ffprobe=shutil.which("ffprobe")
    ffmpeg=shutil.which("ffmpeg")
    assert ffprobe and ffmpeg,"Independent ffprobe/ffmpeg required"
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=4) as ws:
        async def raw(expect=None,**p):
            await ws.send(json.dumps(p))
            r=json.loads(await asyncio.wait_for(ws.recv(),25))
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r.get("data",r)
        async def req(action,expect=None,**p):
            return await raw(expect,type="ui",adapter="videoExport",action=action,**p)
        async def add(action,**p):
            return await raw(type="ui",adapter="nativeAdd",action=action,**p)
        async def workspace(action,**p):
            return await raw(type="ui",adapter="nativeWorkspace",action=action,**p)
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def until(action,predicate,seconds=12):
            deadline=time.monotonic()+seconds
            while True:
                s=await req(action)
                if predicate(s):return s
                assert time.monotonic()<deadline,(action,s)
                await asyncio.sleep(.08)
        async def settle_fps():
            return await until("captureState",lambda s:1<=s["exportFps"]<=s["fps"] and (not s["sameAsCapture"] or s["fps"]==s["exportFps"]))
        async def select_source(row):
            await req("setSource",row=row["index"],option=row["type"])
            return await req("sourceSettingsState")
        async def select_format(fmt):
            await req("setVideoExpanded",value=True)
            await req("setAutoGenerate",value=True)
            await req("setVideoFormat",option=fmt)
        async def read_frames(expected=None):
            dirs=list(frames.iterdir())
            assert len(dirs)==1 and dirs[0].is_dir() and not dirs[0].is_symlink(),dirs
            paths=sorted(dirs[0].iterdir(),key=lambda p:int(p.stem))
            assert paths and all(p.is_file() and p.suffix==".png" and not p.is_symlink() for p in paths),paths
            assert [int(p.stem) for p in paths]==list(range(len(paths))),paths
            if expected is not None:assert len(paths)==expected,paths
            evidence=[]
            for path in paths:
                with Image.open(path) as image:
                    image.load()
                    assert image.format=="PNG" and image.size==(int(source["width"]),int(source["height"])),(path,image.size)
                    rgb=image.convert("RGB")
                    extrema=rgb.getextrema()
                    var=ImageStat.Stat(rgb).var
                    assert any(v>1 for v in var),(path,var,extrema)
                    evidence.append(dict(name=path.name,size=list(image.size),bytes=path.stat().st_size,
                                         sha256=hashlib.sha256(path.read_bytes()).hexdigest(),variance=var))
            return dirs[0],evidence
        def archive(path,label):
            target=root/label
            assert not target.exists() and not path.is_symlink()
            path.rename(target)
        async def done(baseline):
            s=await until("recordingState",lambda s:not s["recording"] and not s["generating"] and not s["stopRequested"],seconds=60)
            for k in ("captureFramerate","targetFramerate","vSync","cameraTarget"):
                assert s[k]==baseline[k],(k,s,baseline)
            assert not s["armed"],s
            return s

        assert await raw(type="tree")==[],"Disposable Studio must start empty"
        initial=await req("state")
        base=await req("recordingState")
        c0=await req("captureState")
        v0=await req("videoState")
        a0=await req("audioState")
        d0=await req("durationState")
        sources=await req("sourceState")
        assert not any(initial[k] for k in ("recording","generating","armed")),initial
        source_rows={r["type"]:r for r in sources["items"] if r["reviewed"]}
        builtin=source_rows["VideoExport.ScreenshotPlugins.Builtin"]
        original_source=next(r for r in sources["items"] if r["index"]==sources["selected"])
        oid=None
        view0=None
        original_builtin=None
        mp4=None
        configured=False
        try:
            await req("open")
            await until("state",lambda s:s["open"] and s["backgroundActive"])
            await req("configureFixtureOutput",objectId=999,expect="control_disabled")
            await workspace("setTab",option="add")
            panel=await add("panels")
            item=next(x for x in panel["panels"] if x["id"]=="item")
            assert item["enabled"] and item["bindingVerified"],item
            await add("setPanel",row=panel["selected"],number=item["row"])
            groups=await add("groups",limit=200)
            g=next(x for x in groups["items"] if x["id"]==0)
            await add("selectGroup",row=0,name=g["name"],number=groups["selected"],limit=200)
            categories=await add("categories",limit=200)
            cat=next(x for x in categories["page"]["items"] if x["id"]==0)
            await add("selectCategory",row=0,name=cat["name"],number=categories["page"]["selected"],parentId=0,limit=200)
            items=await add("items",limit=200)
            cube=next(x for x in items["page"]["items"] if x["id"]==1)
            q=await add("addItem",row=1,name=cube["name"],parentId=0,number=0,value=True,objectIds=[])
            oid=q["objectId"]
            assert q["type"]=="OCIItem" and q["group"]==q["category"]==0 and q["catalogId"]==1 and q["rendererCount"]>0,q
            assert len(await raw(type="tree"))==1
            camera=await req("fixtureCameraState",objectId=oid)
            print(json.dumps(dict(test="videoexport_camera_before",status="OBSERVED",state=camera)),flush=True)
            view0=await raw(type="camera",command="getview")
            await raw(type="camera",command="setview",pos=camera["center"],rot=[15,25,0],fov=30)
            await asyncio.sleep(.6)
            camera=await req("fixtureCameraState",objectId=oid)
            print(json.dumps(dict(test="videoexport_camera_after",status="OBSERVED",state=camera)),flush=True)
            assert camera["cameraEnabled"] and camera["rendererEnabled"] and camera["active"],camera
            assert 0<camera["viewport"][0]<1 and 0<camera["viewport"][1]<1 and camera["near"]<camera["viewport"][2]<camera["far"],camera
            await req("startFixtureRecording",objectId=oid,expect="control_disabled")
            await req("configureFixtureOutput",objectId=oid)
            configured=True
            assert (await req("recordingState"))["fixtureConfigured"]
            await req("configureFixtureOutput",objectId=oid,expect="control_disabled")
            await req("stopFixtureRecording",expect="control_disabled")
            passed("videoexport_owned_fixture_output_configured",catalogId=1,rendererCount=q["rendererCount"])

            await req("setCaptureExpanded",value=True)
            original_builtin=await select_source(builtin)
            await req("setBuiltinMode",option="Normal")
            await req("setBuiltinFormat",option="PNG")
            source=await req("setBuiltinMultiplier",number=1)
            await settle_fps()
            await req("setExportFpsSame",value=True)
            await settle_fps()
            await req("setCaptureFps",number=12)
            await until("captureState",lambda s:s["fps"]==s["exportFps"]==12)
            await req("setLimitDuration",value=True)
            await req("setDurationMode",option="Frames")
            await req("setDurationCount",number=3)
            await select_format("MP4")
            mp4=await req("mp4State")
            await req("setMp4VendorFolded",value=True)
            await req("setMp4Hardware",value=False)
            await req("setMp4Codec",option="H264")
            await req("setMp4Preset",option="Faster")
            await req("setMp4Quality",number=23)
            await req("setMp4Rotation",option="None")
            await req("setAudioExpanded",value=True)
            await req("setIncludeAudio",value=False)
            await req("setAutoGenerate",value=False)
            await req("setLimitDuration",value=False)
            await req("startFixtureRecording",objectId=oid,expect="control_disabled")
            await req("setLimitDuration",value=True)
            await req("setDurationCount",number=3)
            b=await req("recordingState")
            start=await req("startFixtureRecording",objectId=oid)
            assert start["recording"] and start["fixtureOwnsRecording"],start
            s=await done(b)
            assert s["frame"]==s["frameLimit"]==3,s
            directory,files=await read_frames(3)
            assert not list(output.iterdir()),list(output.iterdir())
            passed("videoexport_native_bounded_png_capture",frames=files,frameLimit=s["frameLimit"],mode="Normal",restoredTiming=True)
            await req("startFixtureRecording",objectId=oid,expect="control_disabled")
            archive(directory,"bounded-png")
            await req("setBuiltinMode",option="Immediate")
            passed("videoexport_nonempty_output_guard")

            await req("setDurationCount",number=60)
            b=await req("recordingState")
            start=await req("startFixtureRecording",objectId=oid)
            assert start["recording"],start
            active=await until("recordingState",lambda s:s["recording"] and s["frame"]>=1,seconds=4)
            await req("setCaptureFps",number=24,expect="control_disabled")
            stopped=await req("stopFixtureRecording")
            assert stopped["stopRequested"],stopped
            s=await done(b)
            assert 1<=s["frame"]<60 and s["frameLimit"]==60,s
            directory,files=await read_frames(s["frame"])
            assert not list(output.iterdir())
            passed("videoexport_native_stop_recording",frameCount=s["frame"],limit=s["frameLimit"],first=files[0],last=files[-1],mode="Immediate",restoredTiming=True)
            archive(directory,"stopped-png")

            await req("setAutoGenerate",value=True)
            await req("setResize",value=True)
            await req("setResizeDimensions",number=640,destination=360)
            await req("setDurationCount",number=12)
            b=await req("recordingState")
            start=await req("startFixtureRecording",objectId=oid)
            assert start["recording"],start
            s=await done(b)
            assert s["frame"]==s["frameLimit"]==12,s
            paths=list(output.iterdir())
            assert len(paths)==1 and paths[0].is_file() and paths[0].suffix==".mp4" and not paths[0].is_symlink(),paths
            path=paths[0]
            assert path.stat().st_size>1024
            result=subprocess.run([ffprobe,"-v","error","-count_frames","-show_streams","-show_format","-of","json",str(path)],
                                  check=True,capture_output=True,text=True,timeout=30)
            metadata=json.loads(result.stdout)
            video=[x for x in metadata["streams"] if x["codec_type"]=="video"]
            assert len(video)==1 and len(metadata["streams"])==1,metadata
            stream=video[0]
            assert stream["codec_name"]=="h264" and (stream["width"],stream["height"])==(640,360),stream
            assert int(stream["nb_read_frames"])==12 and stream["avg_frame_rate"]=="12/1",stream
            assert abs(float(metadata["format"]["duration"])-1.0)<.15,metadata["format"]
            assert not list(frames.iterdir()),list(frames.iterdir())
            decoded=subprocess.run([ffmpeg,"-v","error","-i",str(path),"-frames:v","1","-f","rawvideo","-pix_fmt","rgb24","-"],
                                   check=True,capture_output=True,timeout=30).stdout
            assert len(decoded)==640*360*3,len(decoded)
            image=Image.frombytes("RGB",(640,360),decoded)
            video_variance=ImageStat.Stat(image).var
            assert any(v>1 for v in video_variance),video_variance
            passed("videoexport_native_mp4_encoding",codec=stream["codec_name"],width=stream["width"],height=stream["height"],
                   frames=int(stream["nb_read_frames"]),fps=stream["avg_frame_rate"],duration=metadata["format"]["duration"],
                   bytes=path.stat().st_size,sha256=hashlib.sha256(path.read_bytes()).hexdigest(),decodedVariance=video_variance,restoredTiming=True)
            archive(path,"encoded.mp4")
        finally:
            state=await req("recordingState")
            if state["recording"] and state["fixtureOwnsRecording"]:
                await req("stopFixtureRecording")
                await done(base)
            if configured:
                await req("restoreFixtureOutput")
                assert not (await req("recordingState"))["fixtureConfigured"]
            if original_builtin is not None:
                await req("setCaptureExpanded",value=True)
                await select_source(builtin)
                await req("setBuiltinMultiplier",number=original_builtin["multiplier"])
                await req("setBuiltinMode",option=original_builtin["mode"])
                await req("setBuiltinFormat",option=original_builtin["format"])
                await select_source(original_source)
                await settle_fps()
                await req("setExportFpsSame",value=False)
                await settle_fps()
                await req("setCaptureFps",number=c0["fps"])
                await settle_fps()
                await req("setExportFps",number=c0["exportFps"])
                await req("setExportFpsSame",value=c0["sameAsCapture"])
                await settle_fps()
                await req("setLimitDuration",value=True)
                await req("setDurationMode",option=d0["mode"])
                if d0["count"]>0:await req("setDurationCount",number=d0["count"])
                await req("setLimitDuration",value=d0["enabled"])
                await req("setCaptureExpanded",value=c0["expanded"])
            if mp4 is not None:
                await select_format("MP4")
                await req("setMp4VendorFolded",value=True)
                await req("setMp4Hardware",value=mp4["hardware"])
                await req("setMp4VendorFolded",value=mp4["folded"])
                await req("setMp4Codec",option=mp4["codec"])
                await req("setMp4Preset",option=mp4["preset"])
                await req("setMp4Quality",number=mp4["quality"])
                await req("setMp4Rotation",option=mp4["rotation"])
                await req("setResize",value=True)
                await req("setResizeDimensions",number=v0["width"],destination=v0["height"])
                await req("setResize",value=v0["resize"])
                await req("setVideoFormat",option=v0["format"])
                await req("setAudioExpanded",value=True)
                await req("setIncludeAudio",value=a0["includeAudio"])
                await req("setAudioExpanded",value=a0["expanded"])
                await req("setAutoGenerate",value=v0["autoGenerate"])
                await req("setVideoExpanded",value=v0["expanded"])
            if oid is not None:await raw(type="delete",id=oid)
            if view0 is not None:await raw(type="camera",command="setview",**{k:view0[k] for k in ("pos","rot","fov")})
            assert await raw(type="tree")==[]
            await req("open" if initial["open"] else "close")
            await until("state",lambda s:s["open"]==initial["open"] and s["backgroundActive"]==initial["open"])
            await done(base)
            passed("videoexport_recording_fixture_original_scene_and_runtime_restored")
if __name__=="__main__":
    asyncio.run(main())
