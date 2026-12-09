"""Second process must resume a non-default tracked scene from the private fixture folder."""
import asyncio,json,math,sys,time
import websockets

def near(a,b):return len(a)==len(b) and all(math.isclose(x,y,abs_tol=.005) for x,y in zip(a,b))
async def main(folder):
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p));return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,adapter="studioSceneNavigation",**p):
            r=await raw(type="ui",adapter=adapter,action=action,**p);assert r["type"]=="success",r;return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def until(fn,check,timeout=20):
            end=time.monotonic()+timeout
            while True:
                s=await fn()
                if check(s):return s
                assert time.monotonic()<end,s
                await asyncio.sleep(.2)
        config={x["name"]:x["value"] for x in await req("config") if x["kind"]=="bool"}
        menu=await req("menu",adapter="nativeWorkspace")
        assert (await raw(type="tree"))["data"]==[]
        try:
            await req("setConfig",name="TrackLastLoadedSceneEnabled",value=True)
            await req("setConfig",name="RestoreLoaderPage",value=True)
            await req("setConfig",name="NotificationSoundsEnabled",value=False)
            await req("openBrowser")
            await until(lambda:req("state"),lambda s:s["browserVisible"])
            f=await req("folders",limit=200)
            if not f["atRoot"]:
                await req("setFolder",name=f["currentKey"],itemKey="root")
                f=await req("folders",limit=200)
            dest=next(x for x in f["items"] if x["name"].lower()==folder.lower())
            await req("setFolder",name=f["currentKey"],itemKey=dest["itemKey"])
            s=await until(lambda:req("state"),lambda s:s["total"]==13 and s["pages"]==2)
            assert s["index"]==-1,s
            scenes=(await req("scenes",limit=100))["items"]
            target=next(x for x in scenes if x["name"]=="fixture-01.png")
            oldest=next(x for x in scenes if x["name"]=="fixture-00.png")
            assert target["row"]!=oldest["row"]
            candidate=await req("resumeCandidate")
            assert candidate["available"] and candidate["row"]==target["row"] and candidate["itemKey"]==target["itemKey"],(candidate,target,oldest)
            assert s["page"]==target["page"],s
            passed("gebo_restart_tracked_candidate_and_page",row=candidate["row"],page=s["page"])
            await req("closeBrowser")
            await until(lambda:req("state"),lambda s:not s["browserVisible"] and not s["loaderSceneLoaded"] and not s["busy"])
            await req("navigate",row=-1,option="resume",itemKey=target["itemKey"],value=True)
            await until(lambda:req("state"),lambda s:not s["busy"] and s["index"]==target["row"])
            nodes=(await raw(type="tree"))["data"]
            view=await raw(type="camera",command="getview")
            assert len(nodes)==1 and near(nodes[0]["objectInfo"]["transform"]["pos"],[7,8,9]),nodes
            assert view["type"]=="success" and near(view["pos"],[4,5,6]) and near(view["rot"],[15,35,0]) and abs(view["fov"]-52)<.005,view
            passed("gebo_restart_native_resume",cubePosition=nodes[0]["objectInfo"]["transform"]["pos"],camera=view["pos"],fov=view["fov"])
        finally:
            s=await req("state")
            if s["browserVisible"] and not s["busy"]:
                f=await req("folders")
                if not f["atRoot"]:await req("setFolder",name=f["currentKey"],itemKey="root")
                await req("closeBrowser")
                await until(lambda:req("state"),lambda s:not s["browserVisible"] and not s["loaderSceneLoaded"])
            for node in reversed((await raw(type="tree"))["data"]):
                r=await raw(type="delete",id=node["objectInfo"]["id"]);assert r["type"]=="success",r
            for name,v in config.items():await req("setConfig",name=name,value=v)
            await req("setTab",adapter="nativeWorkspace",option=menu["tab"])
            assert (await raw(type="tree"))["data"]==[]
            passed("gebo_restart_cleanup")
if __name__=="__main__":asyncio.run(main(sys.argv[1]))
