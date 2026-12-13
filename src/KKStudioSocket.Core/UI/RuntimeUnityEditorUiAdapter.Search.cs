using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class RuntimeUnityEditorUiAdapter
    {
        private const string SearchHookId="KKStudioSocket.RuntimeUnityEditorSearch";
        private static object _searchViewer;
        private static bool _searchHooked,_searchPending,_searchDrawing,_searchBoxDrawn;
        private static int _searchArmedAt=-1,_searchRepaint=-1,_searchRoots,_searchExact;
        private static string _searchExpected,_searchObserved;
        private static string _searchFinalizeQuery;
        private static bool _searchFinalizePending,_searchFinalizeComponents;
        private static int _searchObservedRoots,_searchObservedExact;

        private static FieldInfo SearchField(object owner,string name)
        {
            var f=owner.GetType().GetField(name,All);
            if(f==null)throw new UiCommandException("unsupported_layout","Expected native browser field "+name);
            return f;
        }
        private static object Browser(object core)
        {
            var p=core.GetType().GetProperty("InitializedFeatures",All);
            var features=p==null?null:p.GetValue(core,null) as IEnumerable;
            if(features==null)throw new UiCommandException("unsupported_layout","Native feature collection unavailable");
            var type=core.GetType().Assembly.GetType("RuntimeUnityEditor.Core.ObjectTree.ObjectTreeViewer");
            var matches=features.Cast<object>().Where(f=>f!=null&&f.GetType()==type).ToArray();
            if(matches.Length!=1)throw new UiCommandException("plugin_not_ready","Expected one initialized native Object Browser");
            return matches[0];
        }
        private static bool BrowserVisible(object viewer)
        {
            return (bool)Property(viewer.GetType(),"Visible",typeof(bool)).GetValue(viewer,null);
        }
        private static bool SearchOption(object viewer,string field)
        {
            var setting=SearchField(viewer,field).GetValue(viewer);
            if(setting==null)throw new UiCommandException("unsupported_layout","Native search setting unavailable");
            return (bool)Property(setting.GetType(),"Value",typeof(bool)).GetValue(setting,null);
        }
        private static object Searcher(object viewer)
        {
            var s=SearchField(viewer,"_gameObjectSearcher").GetValue(viewer);
            if(s==null||s.GetType().FullName!="RuntimeUnityEditor.Core.ObjectTree.RootGameObjectSearcher"||s.GetType().Assembly!=viewer.GetType().Assembly)
                throw new UiCommandException("unsupported_layout","Expected reviewed native searcher");
            return s;
        }
        private static string Query(object viewer)
        {
            return (string)SearchField(viewer,"_searchText").GetValue(viewer)??string.Empty;
        }
        private static bool Busy(object viewer)
        {
            var s=Searcher(viewer);
            return (bool)Property(s.GetType(),"BusyIndexing",typeof(bool)).GetValue(s,null);
        }
        private static bool IndexingActive(object viewer)
        {
            var searcher=Searcher(viewer);var field=SearchField(searcher,"_indexingCo");
            if(field.FieldType!=typeof(Coroutine))throw new UiCommandException("unsupported_layout","Native indexing coroutine ABI changed");
            return field.GetValue(searcher)!=null;
        }
        private static void NativeUpdateSearch(object viewer)
        {
            var update=viewer.GetType().GetMethod("UpdateSearch",All,null,Type.EmptyTypes,null);
            if(update==null||update.ReturnType!=typeof(void))throw new UiCommandException("unsupported_layout","Native UpdateSearch unavailable");
            update.Invoke(viewer,null);
        }
        private static void StopOwnedIndex(object viewer)
        {
            var searcher=Searcher(viewer);
            var stop=searcher.GetType().GetMethod("StopIndexing",All,null,Type.EmptyTypes,null);
            if(stop==null||stop.ReturnType!=typeof(void))throw new UiCommandException("unsupported_layout","Native StopIndexing unavailable");
            if(IndexingActive(viewer))stop.Invoke(searcher,null);
            if(IndexingActive(viewer))throw new UiCommandException("unexpected_readback","Owned indexing did not stop");
        }
        private static bool OwnPendingSearch(object viewer)
        {
            return _searchFinalizePending&&Query(viewer)==_searchFinalizeQuery&&
                (bool)SearchField(viewer,"_searchNames").GetValue(viewer)&&!SearchOption(viewer,"_searchProperties")&&
                SearchOption(viewer,"_searchComponents")==_searchFinalizeComponents;
        }
        private static void FinalizeOwnedSearch(object viewer)
        {
            if(!_searchFinalizePending)return;
            if(!OwnPendingSearch(viewer)){_searchFinalizePending=false;return;}
            if(IndexingActive(viewer))return;
            // Native DoSearch starts a coroutine before reading its current index. After the original
            // coroutine finishes, run the same native search against the completed index, then stop
            // only the fresh coroutine started by this exact call. No results are fabricated.
            NativeUpdateSearch(viewer);
            StopOwnedIndex(viewer);
            _searchFinalizePending=false;
            ArmSearch(Query(viewer));
        }
        private static void EnsureSearchHooks(object viewer)
        {
            if(_searchHooked&&ReferenceEquals(_searchViewer,viewer))return;
            if(_searchHooked)throw new UiCommandException("unsupported_layout","Native browser identity changed");
            var type=viewer.GetType();
            var tree=type.GetMethod("DisplayObjectTree",All,null,Type.EmptyTypes,null);
            var box=type.GetMethod("DisplayTreeSearchBox",All,null,Type.EmptyTypes,null);
            var row=type.GetMethod("DisplayObjectTreeHelper",All,null,new[]{typeof(GameObject),typeof(int),typeof(int).MakeByRefType(),typeof(int).MakeByRefType()},null);
            if(tree==null||box==null||row==null||tree.ReturnType!=typeof(void)||box.ReturnType!=typeof(void)||row.ReturnType!=typeof(void))
                throw new UiCommandException("unsupported_layout","Native browser Repaint ABI unavailable");
            var h=new Harmony(SearchHookId);
            var flags=BindingFlags.Static|BindingFlags.NonPublic;
            Func<string,HarmonyMethod> patch=name=>new HarmonyMethod(typeof(RuntimeUnityEditorUiAdapter).GetMethod(name,flags));
            try
            {
                h.Patch(tree,prefix:patch("ObserveSearchTreeBegin"),postfix:patch("ObserveSearchTreeEnd"));
                h.Patch(box,postfix:patch("ObserveSearchBox"));
                h.Patch(row,prefix:patch("ObserveSearchRow"));
                _searchViewer=viewer;_searchHooked=true;
            }
            catch
            {
                foreach(var method in new[]{tree,box,row})h.Unpatch(method,HarmonyPatchType.All,SearchHookId);
                throw new UiCommandException("unsupported_layout","Native browser observation hook unavailable");
            }
        }
        private static void ArmSearch(string query)
        {
            _searchExpected=query;_searchPending=true;_searchDrawing=false;_searchArmedAt=Time.frameCount;
            _searchRepaint=-1;_searchObserved=null;_searchObservedRoots=0;_searchObservedExact=0;
        }
        private static bool SearchPending()
        {
            if(_searchPending&&Time.frameCount-_searchArmedAt>120){_searchPending=false;_searchDrawing=false;}
            return _searchPending;
        }
        private static void ObserveSearchTreeBegin(object __instance)
        {
            if(!SearchPending()||!ReferenceEquals(__instance,_searchViewer)||Event.current==null||Event.current.type!=EventType.Repaint)return;
            _searchDrawing=true;_searchRoots=0;_searchExact=0;_searchBoxDrawn=false;
        }
        private static void ObserveSearchBox(object __instance)
        {
            if(!_searchDrawing||!ReferenceEquals(__instance,_searchViewer))return;
            _searchBoxDrawn=Query(__instance)==_searchExpected;
        }
        private static void ObserveSearchRow(object __instance,GameObject __0,int __1)
        {
            if(!_searchDrawing||!ReferenceEquals(__instance,_searchViewer)||__1!=0||__0==null)return;
            _searchRoots++;
            if(!string.IsNullOrEmpty(_searchExpected)&&string.Equals(__0.name,_searchExpected,StringComparison.OrdinalIgnoreCase))_searchExact++;
        }
        private static void ObserveSearchTreeEnd(object __instance)
        {
            if(!_searchDrawing||!ReferenceEquals(__instance,_searchViewer))return;
            _searchDrawing=false;
            if(!_searchBoxDrawn||IndexingActive(__instance)||_searchFinalizePending||Query(__instance)!=_searchExpected)return;
            _searchObserved=_searchExpected;_searchObservedRoots=_searchRoots;_searchObservedExact=_searchExact;
            _searchRepaint=Time.frameCount;_searchPending=false;
        }
        private static object BrowserSearchState(object viewer)
        {
            FinalizeOwnedSearch(viewer);
            var searcher=Searcher(viewer);var q=Query(viewer);
            var method=searcher.GetType().GetMethod("IsSearching",All,null,Type.EmptyTypes,null);
            if(method==null||method.ReturnType!=typeof(bool))throw new UiCommandException("unsupported_layout","Native filter status unavailable");
            bool searching=(bool)method.Invoke(searcher,null);
            var nativeQuery=(string)SearchField(searcher,"_lastSearchString").GetValue(searcher)??string.Empty;
            bool names=(bool)SearchField(viewer,"_searchNames").GetValue(viewer);
            bool components=SearchOption(viewer,"_searchComponents"),properties=SearchOption(viewer,"_searchProperties"),busy=IndexingActive(viewer);
            bool settled=BrowserVisible(viewer)&&!busy&&!_searchFinalizePending&&_searchRepaint>=0&&_searchObserved==q&&nativeQuery==q.ToLowerInvariant()&&searching==!string.IsNullOrEmpty(q);
            if(BrowserVisible(viewer)&&!properties&&!settled&&(!SearchPending()||_searchExpected!=q))ArmSearch(q);
            return new {visible=BrowserVisible(viewer),query=q,filterQuery=nativeQuery,searching,names,components,properties,busy,
                nativeBusy=Busy(viewer),finalizePending=_searchFinalizePending,
                settled,observationPending=SearchPending(),repaintFrame=_searchRepaint,
                rootCount=settled?(int?)_searchObservedRoots:null,exactNameMatches=settled?(int?)_searchObservedExact:null};
        }
        private static object SearchAction(object core,UiCommand cmd)
        {
            var viewer=Browser(core);
            if(!Show(core)||!BrowserVisible(viewer))throw new UiCommandException("control_disabled","Open the native Object Browser first");
            if(SearchOption(viewer,"_searchProperties"))throw new UiCommandException("control_disabled","Property-value search is not exposed");
            EnsureSearchHooks(viewer);
            if(cmd.action=="searchState")return BrowserSearchState(viewer);
            var q=cmd.search;
            if(q==null||q.Length>80||q.Any(c=>char.IsControl(c)))throw new UiCommandException("invalid_value","Expected bounded object search text or empty string");
            if(!(bool)SearchField(viewer,"_searchNames").GetValue(viewer))throw new UiCommandException("control_disabled","Enable native object-name filtering first");
            var searcher=Searcher(viewer);
            var nativeQuery=(string)SearchField(searcher,"_lastSearchString").GetValue(searcher)??string.Empty;
            bool nativeFiltering=SearchField(searcher,"_searchResults").GetValue(searcher)!=null;
            if(q!=Query(viewer)||nativeQuery!=q.ToLowerInvariant()||nativeFiltering!=!string.IsNullOrEmpty(q))
            {
                if(IndexingActive(viewer))
                {
                    if(!OwnPendingSearch(viewer))throw new UiCommandException("control_disabled","Wait for native indexing before changing query");
                    StopOwnedIndex(viewer);
                }
                _searchFinalizePending=false;
                SearchField(viewer,"_searchText").SetValue(viewer,q);
                NativeUpdateSearch(viewer);
                if(!string.IsNullOrEmpty(q))
                {
                    _searchFinalizeQuery=q;_searchFinalizeComponents=SearchOption(viewer,"_searchComponents");_searchFinalizePending=true;
                }
                ArmSearch(q);
            }
            return BrowserSearchState(viewer);
        }
    }
}
