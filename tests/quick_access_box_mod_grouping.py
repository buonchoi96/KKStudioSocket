"""Verify native whole-mod favorite/hide grouping against a bounded ordinary prop catalog."""
import asyncio
import json
import websockets

async def main():
    async with websockets.connect("ws://127.0.0.1:8765/ws",open_timeout=3) as ws:
        async def request(action,**p):
            await ws.send(json.dumps(dict(type="ui",adapter="quickAccessBox",action=action,**p)))
            return json.loads(await asyncio.wait_for(ws.recv(),20))
        async def req(action,expect=None,**p):
            r=await request(action,**p)
            if expect:
                assert r["type"]=="error" and r["code"]==expect,r
                return
            assert r["type"]=="success",r
            return r["data"]
        def passed(test,**p):
            print(json.dumps(dict(test=test,status="PASS",**p)),flush=True)
        async def rows():
            out=[]
            offset=0
            while True:
                page=await req("results",offset=offset,limit=200)
                out.extend(page["items"])
                if page.get("nextOffset") is None:
                    return out
                offset=page["nextOffset"]
                assert offset<2000,"Unexpectedly large exact search"
        initial=await req("state")
        fixture=None
        original={}
        try:
            await req("open")
            await req("filter",filter="All")
            await req("search",search="cube")
            stock=next(r for r in (await req("results",limit=200))["items"] if r["stock"] and r["slot"]==1 and r["groupNo"]==0 and r["categoryNo"]==0)
            await req("modGroupingState",itemKey=stock["itemKey"],guid="",category="favorite",expect="invalid_value")
            await req("modGroupingState",itemKey=stock["itemKey"],guid="not-stock",category="favorite",expect="selection_mismatch")
            await req("modGroupingState",itemKey=stock["itemKey"],guid="not-stock",category="wrong",expect="invalid_value")
            await req("modGroupingState",itemKey="stale",guid="not-stock",category="favorite",expect="item_not_visible")
            # Choose only a small exact ordinary prop group with no pre-existing grouping.
            seen=set()
            for term in ("chair","table","bookshelf","sofa","lamp","desk","stool","cabinet"):
                await req("search",search=term)
                candidates=(await req("results",limit=200))["items"]
                for item in candidates:
                    guid=item.get("modGuid")
                    if not guid or guid in seen or item["sfx"] or term not in item["name"].lower():
                        continue
                    seen.add(guid)
                    if len(seen)>60:
                        break
                    p=dict(itemKey=item["itemKey"],guid=guid)
                    response=await request("modGroupingState",**p,category="favorite")
                    if response["type"]=="error":
                        assert response["code"] in ("unsupported_group_size","unsupported_layout"),response
                        continue
                    f=response["data"]
                    if not 2<=len(f["catalogKeys"])<=200 or f["hasEntry"]:
                        continue
                    h=await req("modGroupingState",**p,category="hidden")
                    if h["hasEntry"]:
                        continue
                    await req("searchMod",itemKey=item["itemKey"])
                    live=[r for r in await rows() if r.get("modGuid")==guid]
                    if set(r["itemKey"] for r in live)!=set(f["catalogKeys"]):
                        await req("search",search=term)
                        continue
                    fixture=p
                    original=dict(favorite=f,hidden=h)
                    break
                if fixture or len(seen)>60:break
            assert fixture,"No bounded ordinary multi-item mod grouping fixture with empty initial membership"
            async def state(category):
                return await req("modGroupingState",**fixture,category=category)
            async def mutate(category,value,token):
                return await req("setModGrouping",**fixture,category=category,value=value,option=token)
            async def filter_keys(filter):
                await req("filter",filter=filter)
                return {r["itemKey"] for r in await rows() if r.get("modGuid")==fixture["guid"]}
            catalog=set(original["favorite"]["catalogKeys"])
            assert catalog==set(original["hidden"]["catalogKeys"])
            assert await filter_keys("All")==catalog
            await req("setModGrouping",**fixture,category="favorite",expect="invalid_value")
            await req("setModGrouping",**fixture,category="favorite",value=True,option="stale",expect="selection_mismatch")
            assert await state("favorite")==original["favorite"]
            passed("mod_grouping_exact_identity_and_stale_guard",catalogCount=len(catalog))
            for category,action,visible_filter in (("favorite","setFavorite","Favorites"),("hidden","setHidden","Hidden")):
                other="hidden" if category=="favorite" else "favorite"
                before=await state(category)
                assert before==original[category]
                # Establish a partial membership through the existing native single-item action.
                await req(action,itemKey=fixture["itemKey"],value=True)
                partial=await state(category)
                assert partial["memberKeys"]==[fixture["itemKey"]] and partial["token"]!=before["token"],partial
                await req("setModGrouping",**fixture,category=category,value=True,option=before["token"],expect="selection_mismatch")
                full=await mutate(category,True,partial["token"])
                assert set(full["memberKeys"])==catalog and full["hasEntry"] and full["staleCount"]==0,full
                assert await state(category)==full
                assert await mutate(category,True,full["token"])==full
                assert await state(other)==original[other]
                assert await filter_keys(visible_filter)==catalog
                if category=="hidden":
                    assert not await filter_keys("Filtered")
                await req("filter",filter="All")
                passed("native_mod_group_add",category=category,catalogCount=len(catalog))
                empty=await mutate(category,False,full["token"])
                assert empty==before and not empty["hasEntry"],empty
                assert await mutate(category,False,empty["token"])==empty
                assert await state(other)==original[other]
                assert not await filter_keys(visible_filter)
                if category=="hidden":
                    assert await filter_keys("Filtered")==catalog
                await req("filter",filter="All")
                passed("native_mod_group_remove",category=category,catalogCount=len(catalog))
            passed("mod_grouping_exact_restore",catalogCount=len(catalog))
        finally:
            await req("open")
            await req("filter",filter="All")
            if fixture:
                await req("search",search=fixture["guid"].replace(" ","_"))
                for category in ("favorite","hidden"):
                    s=await req("modGroupingState",**fixture,category=category)
                    if s!=original[category]:
                        # Fixture was selected only when both native groups had no key.
                        s=await req("setModGrouping",**fixture,category=category,value=False,option=s["token"])
                    assert s==original[category],s
            await req("closeContext")
            await req("filter",filter=initial["filter"])
            await req("search",search=initial["search"])
            if not initial["open"]:
                await req("close")
            final=await req("state")
            assert all(initial[k]==final[k] for k in ("open","filter","search")),(initial,final)
            passed("mod_grouping_fixture_cleanup")
if __name__=="__main__":
    asyncio.run(main())
