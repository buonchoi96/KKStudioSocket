using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    // Test-only native serialization bridge. Never accepts a client filesystem path.
    internal sealed class SceneFixtureUiAdapter : IUiAdapter
    {
        private const string EnvironmentKey = "KKSTUDIOSOCKET_FIXTURE_DIR";
        private readonly string _directory = Environment.GetEnvironmentVariable(EnvironmentKey);
        private readonly string _navDirectory=Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_NAV_FIXTURE_DIR");
        private readonly Dictionary<string, string> _hashes = new Dictionary<string, string>();
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        private readonly Dictionary<string, string> _shapes = new Dictionary<string, string>();
        private readonly HashSet<string> _flowSlots=new HashSet<string>();
#if KK
        private readonly HashSet<string> _lightTrackerSlots=new HashSet<string>();
        private Studio.OCIChar _lightFixtureActor;
        private Studio.OCILight _lightFixtureSpot;
#endif
        public string Id { get { return "sceneFixture"; } }

        private bool Available()
        {
#if KK
            return !string.IsNullOrEmpty(_directory) && Path.IsPathRooted(_directory) && Directory.Exists(_directory)
                && (File.GetAttributes(_directory) & FileAttributes.ReparsePoint) == 0;
#else
            return false;
#endif
        }

        public object Describe()
        {
            if (!Available()) return new { id = Id, available = false, code = "fixture_disabled" };
            return new { id = Id, available = true, actions = new[] { "state", "save", "load", "publishNavigationFixture" } };
        }

        private static string Hash(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

#if KK
        private object PublishNavigationFixture(UiCommand cmd)
        {
            // A second explicit runner-created directory, never supplied by the client.
            if(string.IsNullOrEmpty(_navDirectory)||!Path.IsPathRooted(_navDirectory)||!Directory.Exists(_navDirectory))
                throw new UiCommandException("fixture_disabled","Navigation fixture not enabled");
            var d=new DirectoryInfo(_navDirectory);
            var root=Path.GetFullPath(Path.Combine(Path.Combine(UserData.Path,"studio"),"scene")).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if((d.Attributes&FileAttributes.ReparsePoint)!=0||d.Parent==null||
                !d.Parent.FullName.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Equals(root,StringComparison.OrdinalIgnoreCase)||
                !d.Name.StartsWith("KKStudioSocket_Fixture_",StringComparison.Ordinal)||d.GetFileSystemInfos().Length!=0)
                throw new UiCommandException("fixture_mismatch","Expected empty runner-owned ordinary scene fixture directory");
            var slots=new[]{cmd.option,cmd.itemKey};
            if(slots.Any(x=>string.IsNullOrEmpty(x))||slots[0]==slots[1]||
                slots.Any(x=>!_hashes.ContainsKey(x)||_shapes[x]!="cubes:1"))
                throw new UiCommandException("unknown_fixture","Two exact distinct generated stock cube slots required");
            var paths=slots.Select(x=>Path.Combine(_directory,x+".png")).ToArray();
            for(int i=0;i<2;i++)
                if(!File.Exists(paths[i])||(File.GetAttributes(paths[i])&FileAttributes.ReparsePoint)!=0||Hash(paths[i])!=_hashes[slots[i]])
                    throw new UiCommandException("fixture_changed","Source fixture changed");
            // Thirteen scenes exercise the native 12-thumbnail page boundary.
            var published=new List<string>();var stamp=DateTime.UtcNow.AddMinutes(-5);
            try
            {
                for(int i=0;i<13;i++)
                {
                    var path=Path.Combine(d.FullName,"fixture-"+i.ToString("D2")+".png");
                    File.Copy(paths[i%2],path,false);published.Add(path);
                    File.SetLastWriteTimeUtc(path,stamp.AddSeconds(i*2));
                    if(Hash(path)!=_hashes[slots[i%2]])throw new IOException("Fixture copy mismatch");
                }
            }
            catch
            {
                foreach(var path in published)if(File.Exists(path))File.Delete(path);
                throw;
            }
            return new{folder=d.Name,total=published.Count};
        }
        private static bool Cube(Studio.ObjectCtrlInfo o)
        {
            var item=o as Studio.OCIItem;
            return item!=null&&item.treeNodeObject!=null&&item.treeNodeObject.parent==null&&
                item.itemInfo.group==0&&item.itemInfo.category==0&&item.itemInfo.no==1;
        }
        private static bool LightTrackerPair(Studio.ObjectCtrlInfo[] objects,out Studio.OCIChar actor,out Studio.OCILight spot)
        {
            actor=objects.OfType<Studio.OCIChar>().ToArray().SingleOrDefaultSafe();
            spot=objects.OfType<Studio.OCILight>().ToArray().SingleOrDefaultSafe();
            return objects.Length==2&&actor!=null&&spot!=null&&actor.treeNodeObject!=null&&actor.treeNodeObject.parent==null&&
                spot.treeNodeObject!=null&&spot.treeNodeObject.parent==null&&spot.light!=null&&spot.lightType==UnityEngine.LightType.Spot&&
                spot.lightInfo.no==2&&spot.lightTarget.ToString()=="All"&&actor.oiCharInfo.sex==0&&actor.charInfo!=null&&
                actor.charInfo.objBody!=null&&actor.charInfo.chaFile!=null&&actor.charInfo.chaFile.parameter.fullname=="KKSS Fixture Alpha";
        }
        private string LightTrackerShape(Studio.ObjectCtrlInfo[] objects,UiCommand cmd)
        {
            Studio.OCIChar actor;Studio.OCILight spot;
            if(Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_LIGHT_PERSISTENCE")!="1"||cmd.value!=true||
                !LightTrackerPair(objects,out actor,out spot)||cmd.objectId!=spot.objectInfo.dicKey||cmd.parentId!=actor.objectInfo.dicKey)
                throw new UiCommandException("fixture_mismatch","Confirm exact disposable stock actor and spot light");
            if(_lightFixtureActor==null&&_lightFixtureSpot==null)
            {
                var id=Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_CARD_FIXTURE_ID");
                var name=id+"_male_0.png";
                var source=Path.Combine(_directory,name);
                var destination=Path.Combine(Path.Combine(Path.Combine(UserData.Path,"chara"),"male"),name);
                if(cmd.action!="save"||string.IsNullOrEmpty(id)||!System.Text.RegularExpressions.Regex.IsMatch(id,"^KKStudioSocket_Fixture_[a-f0-9]{32}$")||
                    Path.GetFileName(actor.charInfo.chaFile.charaFileName)!=name||!File.Exists(source)||!File.Exists(destination)||
                    (File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0||(File.GetAttributes(destination)&FileAttributes.ReparsePoint)!=0||Hash(source)!=Hash(destination))
                    throw new UiCommandException("fixture_mismatch","Expected runner-generated stock card with matching hash");
                _lightFixtureActor=actor;_lightFixtureSpot=spot;
            }
            if(!ReferenceEquals(_lightFixtureActor,actor)||!ReferenceEquals(_lightFixtureSpot,spot))
                throw new UiCommandException("fixture_mismatch","Expected exact owned light tracker scene pair");
            return "lightTrackerPair";
        }
        private static string Shape(Studio.ObjectCtrlInfo[] objects)
        {
            if(objects.Length>=1&&objects.Length<=2&&objects.All(Cube))return "cubes:"+objects.Length;
            if(objects.Length==1)
            {
                var l=objects[0] as Studio.OCILight;
                if(l!=null&&l.treeNodeObject!=null&&l.treeNodeObject.parent==null&&l.light!=null&&
                    l.lightInfo.no>=0&&l.lightInfo.no<=2&&l.lightTarget.ToString()=="All")
                    return "light:"+l.lightInfo.no;
                var f=objects[0] as Studio.OCIFolder;
                if(StudioCustomMaskingUiAdapter.IsNativeMask(f)&&f.treeNodeObject.parent==null)
                    return "rootMask";
            }
            if(objects.Length==2)
            {
                var cubes=objects.Where(Cube).ToArray();
                var masks=objects.OfType<Studio.OCIFolder>().Where(StudioCustomMaskingUiAdapter.IsNativeMask).ToArray();
                if(cubes.Length==1&&masks.Length==1&&masks[0].treeNodeObject.parent==cubes[0].treeNodeObject)
                    return "childMask";
            }
            return null;
        }
#endif
        public object Execute(UiCommand cmd)
        {
            if (!Available()) throw new UiCommandException("fixture_disabled", "Only enabled in a disposable regression process");
#if KK
            var studio = Studio.Studio.Instance;
            if (studio == null || studio.sceneInfo == null)
                throw new UiCommandException("plugin_not_ready", "Studio is not initialized");
            if (cmd.action == "state") return new { objectCount = studio.dicObjectCtrl.Count, slots = _hashes.Keys.OrderBy(k => k).ToArray() };
            if(cmd.action=="publishNavigationFixture")return PublishNavigationFixture(cmd);
            if (cmd.action != "save" && cmd.action != "load")
                throw new UiCommandException("unknown_action", "Expected state, save or load");
            // Test-only exact stock roots and native mask shapes. Never permit arbitrary scenes.
            var ids = cmd.parentId.HasValue ? new[] { cmd.objectId, cmd.parentId } : new[] { cmd.objectId };
            if(ids.Any(id=>!id.HasValue)||ids.Distinct().Count()!=ids.Length||studio.dicObjectCtrl.Count!=ids.Length||
                studio.dicObjectCtrl.Values.Any(o=>!ids.Contains((int?)o.objectInfo.dicKey)))
                throw new UiCommandException("fixture_mismatch","Expected exact identified disposable objects");
            bool lightTracker=cmd.category=="lightTracker";
            var shape=lightTracker?LightTrackerShape(studio.dicObjectCtrl.Values.ToArray(),cmd):Shape(studio.dicObjectCtrl.Values.ToArray());
            if(shape==null)throw new UiCommandException("fixture_mismatch","Unsupported disposable fixture shape");
            bool flow=cmd.category=="flow";
            if(flow&&(shape!="cubes:1"||cmd.value!=true))throw new UiCommandException("fixture_mismatch","Confirm one exact stock cube for Flow persistence");
            if(cmd.action=="load"&&cmd.option!=null&&_flowSlots.Contains(cmd.option)!=flow)
                throw new UiCommandException("fixture_mismatch","Flow snapshot requires exact category");
            if(cmd.action=="load"&&cmd.option!=null&&_hashes.ContainsKey(cmd.option)&&_lightTrackerSlots.Contains(cmd.option)!=lightTracker)
                throw new UiCommandException("fixture_mismatch","Light tracker snapshot requires exact category");
            if (cmd.action == "save")
            {
                if (_hashes.Count >= 26) throw new UiCommandException("fixture_limit", "At most twenty-six scene snapshots per process");
                var slot = Guid.NewGuid().ToString("N");
                var path = Path.Combine(_directory, slot + ".png");
                if (File.Exists(path)) throw new UiCommandException("fixture_exists", "Refusing to overwrite a file");
                if(flow)TimelineUiAdapter.CheckFlowFixtureSceneSave();
                // Same preprocessing and camera export as Studio.SaveScene, with a private path.
                foreach (var obj in studio.dicObjectCtrl.Values) obj.OnSavePreprocessing();
                studio.sceneInfo.cameraSaveData = studio.cameraCtrl.Export();
                if (!studio.sceneInfo.Save(path) || !File.Exists(path))
                    throw new UiCommandException("save_failed", "Native scene save failed");
                var hash = Hash(path);
                _hashes.Add(slot, hash);
                _counts.Add(slot, ids.Length);
                _shapes.Add(slot,shape);
                if(flow){_flowSlots.Add(slot);TimelineUiAdapter.RecordFlowFixtureSceneSave(slot);}
                if(lightTracker)_lightTrackerSlots.Add(slot);
                return new { slot, sha256 = hash, bytes = new FileInfo(path).Length };
            }
            string expected;
            if (cmd.option == null || !_hashes.TryGetValue(cmd.option, out expected))
                throw new UiCommandException("unknown_fixture", "Only this process's generated snapshots may be loaded");
            if (_counts[cmd.option] != ids.Length || _shapes[cmd.option] != shape) throw new UiCommandException("fixture_mismatch", "Snapshot object count must match current fixture");
            var saved = Path.Combine(_directory, cmd.option + ".png");
            if (!File.Exists(saved) || (File.GetAttributes(saved) & FileAttributes.ReparsePoint) != 0 || Hash(saved) != expected)
                throw new UiCommandException("fixture_changed", "Saved scene is missing or has changed");
            if(flow)TimelineUiAdapter.CheckFlowFixtureSceneLoad(cmd.option);
            if (!studio.LoadScene(saved))
                throw new UiCommandException("load_failed", "Native scene load returned false");
            if(studio.dicObjectCtrl.Count!=ids.Length)throw new UiCommandException("unexpected_readback","Native fixture count mismatch");
            if(flow)TimelineUiAdapter.RecordFlowFixtureSceneLoad();
            if(lightTracker)
            {
                Studio.OCIChar actor;Studio.OCILight spot;
                if(!LightTrackerPair(studio.dicObjectCtrl.Values.ToArray(),out actor,out spot)||ReferenceEquals(actor,_lightFixtureActor)||ReferenceEquals(spot,_lightFixtureSpot))
                    throw new UiCommandException("unexpected_readback","Expected independently loaded light tracker fixture pair");
                _lightFixtureActor=actor;_lightFixtureSpot=spot;
                return new {slot=cmd.option,objectCount=studio.dicObjectCtrl.Count,actorId=actor.objectInfo.dicKey,spotId=spot.objectInfo.dicKey};
            }
            return new { slot = cmd.option, objectCount = studio.dicObjectCtrl.Count };
#else
            throw new UiCommandException("fixture_disabled", "KK runtime only");
#endif
        }
    }

    internal static class FixtureEnumerable
    {
        internal static T SingleOrDefaultSafe<T>(this ICollection<T> items)
        {
            return items.Count == 1 ? items.First() : default(T);
        }
    }
}
