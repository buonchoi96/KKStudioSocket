using System;
using System.IO;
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
            if(cmd.filter!=null&&cmd.filter!="stock")throw new UiCommandException("invalid_value","Unknown character fixture mode");
            if(cmd.filter=="stock")
            {
                string bundle=sex==0?"custom/presets_m_00.unity3d":"custom/presets_f_00.unity3d";
                string asset=sex==0?"ill_Default_Male":"ill_Default_Female";
                if(!f.LoadFromAssetBundle(bundle,asset,false,true)||f.parameter.sex!=sex)
                    throw new UiCommandException("fixture_failed","Native stock character preset unavailable");
            }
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
            using(var stream=File.OpenRead(path))
            using(var sha=SHA256.Create())
                return new{name,sex,width,height,sha256=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")};
        }
#endif
    }
}
