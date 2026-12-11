using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using UnityEngine;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        private static bool CardFixtureEnabled()
        {
            var d=Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_FIXTURE_DIR");
            var id=Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_CARD_FIXTURE_ID");
            return !string.IsNullOrEmpty(d)&&Path.IsPathRooted(d)&&Directory.Exists(d)&&
                (File.GetAttributes(d)&FileAttributes.ReparsePoint)==0&&
                !string.IsNullOrEmpty(id)&&Regex.IsMatch(id,"^KKStudioSocket_Fixture_[a-f0-9]{32}$");
        }
        // Fixture discovery only; no card load, asset instantiation or character mutation.
        private static object OrdinaryAccessoryFixtureCatalog(UiCommand cmd)
        {
            if(!CardFixtureEnabled())throw new UiCommandException("fixture_disabled","Character fixture disabled");
            var manager=Singleton<Manager.Character>.Instance;
            if(manager==null||manager.chaListCtrl==null)throw new UiCommandException("plugin_not_ready","Character catalog not ready");
            var list=manager.chaListCtrl.GetCategoryInfo(ChaListDefine.CategoryNo.ao_face);
            if(list==null)throw new UiCommandException("plugin_not_ready","Face accessory catalog not ready");
            var matches=list.Where(x=>x.Value!=null).Select(x=>new{id=x.Key,name=x.Value.Name,
                bundle=x.Value.GetInfo(ChaListDefine.KeyType.MainAB),asset=x.Value.GetInfo(ChaListDefine.KeyType.MainData),
                manifest=x.Value.GetInfo(ChaListDefine.KeyType.MainManifest),parent=x.Value.GetInfo(ChaListDefine.KeyType.Parent)})
                .Where(x=>!string.IsNullOrEmpty(x.bundle)&&x.bundle.StartsWith("chara/ao_face",StringComparison.OrdinalIgnoreCase)&&
                    !string.IsNullOrEmpty(x.asset)&&x.asset.IndexOf("megane",StringComparison.OrdinalIgnoreCase)>=0)
                .OrderBy(x=>x.id).ToArray();
            return new{category=(int)ChaListDefine.CategoryNo.ao_face,total=matches.Length,scope="stock_eyewear_candidates_only",items=matches.Skip(cmd.offset).Take(cmd.limit).ToArray()};
        }
        internal static bool ReviewedSquareGlasses(ChaFileAccessory.PartsInfo part)
        {
            if(part==null||part.type!=(int)ChaListDefine.CategoryNo.ao_face||part.id!=0||part.parentKey!="a_n_megane")return false;
            var manager=Singleton<Manager.Character>.Instance;
            if(manager==null||manager.chaListCtrl==null)return false;
            var list=manager.chaListCtrl.GetCategoryInfo(ChaListDefine.CategoryNo.ao_face);
            if(list==null||!list.ContainsKey(0)||list[0]==null)return false;
            var item=list[0];
            return item.Name=="Square Glasses"&&item.GetInfo(ChaListDefine.KeyType.MainAB)=="chara/ao_face_00.unity3d"&&
                item.GetInfo(ChaListDefine.KeyType.MainData)=="p_acs_megane01"&&item.GetInfo(ChaListDefine.KeyType.MainManifest)=="abdata"&&
                item.GetInfo(ChaListDefine.KeyType.Parent)=="a_n_megane";
        }
        private static void AddStockEyewear(ChaFileControl f)
        {
            if(Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_VERIFY_STOCK_EYEWEAR")!="1"||f.parameter.sex!=0)
                throw new UiCommandException("fixture_disabled","Opt-in male stock eyewear fixture required");
            var bundle=new FileInfo(Path.Combine(Path.GetDirectoryName(Application.dataPath),"abdata/chara/ao_face_00.unity3d"));
            for(var d=bundle.Directory;d!=null;d=d.Parent)
                if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new UiCommandException("fixture_mismatch","Ordinary bundle path required");
            if(!bundle.Exists||(bundle.Attributes&FileAttributes.ReparsePoint)!=0)throw new UiCommandException("fixture_mismatch","Reviewed eyewear bundle unavailable");
            using(var stream=bundle.OpenRead())using(var sha=SHA256.Create())
                if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!="383FB3A53BD25070F3531C7E369857DBD8A5B1CD1E453B9773B7E7D654A3A877")
                    throw new UiCommandException("fixture_mismatch","Eyewear bundle differs");
            int coordinate=f.status.coordinateType;
            if(coordinate<0||coordinate>=f.coordinate.Length||f.coordinate[coordinate].accessory.parts.Length!=20||f.status.showAccessory.Length!=20)
                throw new UiCommandException("fixture_mismatch","Stock coordinate layout differs");
            var part=f.coordinate[coordinate].accessory.parts[0];
            if(part==null||part.type!=120)throw new UiCommandException("fixture_mismatch","Stock accessory slot must be empty");
            part.type=(int)ChaListDefine.CategoryNo.ao_face;part.id=0;part.parentKey="a_n_megane";
            if(!ReviewedSquareGlasses(part))throw new UiCommandException("fixture_mismatch","Exact eyewear catalog identity differs");
            f.status.showAccessory[0]=true;
        }
        // Generate only native metadata fixtures in the private runner directory. No user cards read.
        private static object GenerateCardFixture(UiCommand cmd)
        {
            if(!CardFixtureEnabled())throw new UiCommandException("fixture_disabled","Character fixture disabled");
            if(ConfirmCreate(cmd).Length!=0)throw new UiCommandException("fixture_mismatch","Empty test scene required");
            var d=Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_FIXTURE_DIR");
            var id=Environment.GetEnvironmentVariable("KKSTUDIOSOCKET_CARD_FIXTURE_ID");
            if(cmd.option!="male"&&cmd.option!="female"||cmd.row!=0&&cmd.row!=1)
                throw new UiCommandException("invalid_value","Use male/female and slot 0/1");
            byte sex=(byte)(cmd.option=="female"?1:0);
            var name=id+"_"+cmd.option+"_"+cmd.row+".png";
            var path=Path.Combine(d,name);
            var f=new global::ChaFileControl();
            if(cmd.filter!=null&&cmd.filter!="stock"&&cmd.filter!="stock-eyewear")throw new UiCommandException("invalid_value","Unknown character fixture mode");
            if(cmd.filter=="stock"||cmd.filter=="stock-eyewear")
            {
                string bundle=sex==0?"custom/presets_m_00.unity3d":"custom/presets_f_00.unity3d";
                string asset=sex==0?"ill_Default_Male":"ill_Default_Female";
                if(!f.LoadFromAssetBundle(bundle,asset,false,true)||f.parameter.sex!=sex)
                    throw new UiCommandException("fixture_failed","Native stock character preset unavailable");
            }
            if(cmd.filter=="stock-eyewear")AddStockEyewear(f);
            f.parameter.sex=sex;f.parameter.lastname="KKSS Fixture";f.parameter.firstname=cmd.row==0?"Alpha":"Zulu";
            int width=sex==0?15:21,height=cmd.row==0?19:25;
            var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try
            {
                for(int x=0;x<width;x++)for(int y=0;y<height;y++)tex.SetPixel(x,y,new Color(x/(float)width,y/(float)height,.4f,1));
                tex.Apply();f.pngData=tex.EncodeToPNG();
            }
            finally{UnityEngine.Object.Destroy(tex);}
            f.charaFileName=name;
            using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
                if(!f.SaveCharaFile(stream,true))throw new UiCommandException("save_failed","Native fixture serialization failed");
            var read=new global::ChaFileControl();
            using(var stream=File.OpenRead(path))
                if(!read.LoadCharaFile(stream,false,true)||read.parameter.sex!=sex||read.parameter.fullname!=f.parameter.fullname)
                    throw new UiCommandException("unexpected_readback","Native generated card metadata mismatch");
            if(cmd.filter=="stock-eyewear"&&(!ReviewedSquareGlasses(read.coordinate[read.status.coordinateType].accessory.parts[0])||!read.status.showAccessory[0]))
                throw new UiCommandException("unexpected_readback","Serialized eyewear fixture differs");
            using(var stream=File.OpenRead(path))
            using(var sha=SHA256.Create())
                return new{name,sex,width,height,sha256=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")};
        }
#endif
    }
}
