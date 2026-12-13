"""Verify native Material Editor PersistSearch toggle, disk state, and cross-item filter."""
import asyncio
import configparser
import json
import pathlib
import sys
import time
import websockets

async def main():
    config=pathlib.Path(sys.argv[1])
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=5) as ws:
        async def raw(**p):
            await ws.send(json.dumps(p))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,expect=None,**p):
            r=await raw(type="ui",adapter="materialEditor",action=action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def disk(wanted):
            deadline=time.monotonic()+5
            while True:
                c=configparser.ConfigParser(interpolation=None,strict=False)
                c.read(config,encoding="utf-8-sig")
                if c.has_option("Config","Persist Filter") and c.getboolean("Config","Persist Filter")==wanted:return wanted
                assert time.monotonic()<deadline,(wanted,c.sections())
                await asyncio.sleep(.1)
        async def read(oid,wanted,query):
            v=await req("persistSearchState",objectId=oid)
            assert v["enabled"] is wanted and v["configured"] is wanted and v["interactable"] and v["search"]==v["input"]==query,v
            return v
        async def open_item(oid):
            return await req("open",objectId=oid)
        async def count(oid):
            return (await req("rows",objectId=oid,offset=0,limit=200))["total"]
        initial=await req("state")
        assert not initial["open"] and (await raw(type="tree"))["data"]==[]
        ds=await req("discover")
        adapter=next(x for x in ds if x["id"]=="materialEditor")
        assert adapter["available"] and all(a in adapter["actions"] for a in ("persistSearchState","setPersistSearch")),adapter
        ids=[];original=None
        try:
            for _ in range(2):
                r=await raw(type="add",command="item",group=0,category=0,itemId=1)
                assert r["type"]=="success",r
                ids.append(r["objectId"])
            source,target=ids
            await req("setPersistSearch",objectId=source,value=True,expect="window_closed")
            await open_item(source)
            original=await req("persistSearchState",objectId=source)
            await disk(original["enabled"])
            await req("setPersistSearch",objectId=source,expect="invalid_value")
            await req("setPersistSearch",objectId=target,value=True,expect="object_mismatch")
            assert await req("persistSearchState",objectId=source)==original
            await req("setPersistSearch",objectId=source,value=False)
            await disk(False)
            await req("search",objectId=source,search="")
            before=await count(source)
            assert before>0,before
            query="KKSS_ABSENT_PERSIST_SEARCH_147"
            await req("search",objectId=source,search=query)
            filtered=await read(source,False,query)
            filtered_count=await count(source)
            assert filtered_count<before,(before,filtered_count)
            await req("close")
            await open_item(target)
            cleared=await read(target,False,"")
            clear_count=await count(target)
            assert clear_count==before,(clear_count,before)
            passed("material_persist_search_disabled",filtered=filtered,after=cleared,counts=[before,filtered_count,clear_count],disk=False)
            await req("setPersistSearch",objectId=target,value=True)
            await disk(True)
            await req("search",objectId=target,search=query)
            await read(target,True,query)
            await req("close")
            await open_item(source)
            retained=await read(source,True,query)
            retain_count=await count(source)
            assert retain_count==filtered_count,(retain_count,filtered_count)
            await req("search",objectId=source,search="")
            assert await count(source)==before
            passed("material_persist_search_enabled",after=retained,counts=[before,retain_count,before],disk=True)
            await req("setPersistSearch",objectId=source,value=True)
            await read(source,True,"")
            passed("material_persist_search_native_guards_and_idempotence")
        finally:
            if original is not None:
                await open_item(ids[0])
                await req("setPersistSearch",objectId=ids[0],value=original["enabled"])
                await req("search",objectId=ids[0],search=initial["search"])
                restored=await read(ids[0],original["enabled"],initial["search"])
                await disk(original["enabled"])
                passed("material_persist_search_restore",restored=restored,disk=original["enabled"])
            await req("close")
            for oid in reversed(ids):
                r=await raw(type="delete",id=oid)
                assert r["type"]=="success",r
            assert (await raw(type="tree"))["data"]==[] and not (await req("state"))["open"]
            passed("material_persist_search_cleanup")

if __name__=="__main__":asyncio.run(main())
