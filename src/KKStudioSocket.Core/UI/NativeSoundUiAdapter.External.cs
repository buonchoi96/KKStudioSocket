using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
using KKStudioSocket.Models.Requests;
using Studio;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeSoundUiAdapter
    {
#if KK
        private static string ExternalModelFile(Channel c){return (string)Field(c.model,"m_FileName")??"";}
        private static FileInfo ExternalInfo(Channel c,int row)
        {
            var paths=Field(c.ui,"listPath") as List<string>;
            if(paths==null||row<0||row>=paths.Count||!c.nodes.ContainsKey(row))return null;
            string file=paths[row];
            if(string.IsNullOrEmpty(file)||Path.GetFileName(file)!=file||file.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
                !string.Equals(Path.GetExtension(file),".wav",StringComparison.OrdinalIgnoreCase)||
                c.nodes[row].text!=Path.GetFileNameWithoutExtension(file))return null;
            var dir=new DirectoryInfo(Path.GetFullPath(Path.Combine(global::UserData.Path,"audio")));
            for(var d=dir;d!=null;d=d.Parent)
                if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            var f=new FileInfo(Path.Combine(dir.FullName,file));
            return f.Exists&&(f.Attributes&FileAttributes.ReparsePoint)==0&&f.Length>=46&&f.Length<=16*1024*1024?f:null;
        }
        private static string ExternalFile(Channel c,int row)
        {
            var f=ExternalInfo(c,row);return f==null?null:f.Name;
        }
        private static string ExternalKey(Channel c,int row)
        {
            var f=ExternalInfo(c,row);if(f==null)return null;
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Key(c.nodes[row],row)+":"+f.Name+":"+f.Length+":"+f.LastWriteTimeUtc.Ticks))).Replace("-","").ToLowerInvariant();
        }
        private static void ValidateExternalWave(FileInfo f)
        {
            if(f==null)throw new UiCommandException("invalid_value","Select an existing bounded native WAV catalog entry");
            using(var stream=File.OpenRead(f.FullName))using(var b=new BinaryReader(stream))
            {
                // Restrict native decoder input to canonical bounded 16-bit PCM.
                if(stream.Length!=f.Length||Encoding.ASCII.GetString(b.ReadBytes(4))!="RIFF"||
                    b.ReadUInt32()!=stream.Length-8||Encoding.ASCII.GetString(b.ReadBytes(4))!="WAVE"||
                    Encoding.ASCII.GetString(b.ReadBytes(4))!="fmt "||b.ReadUInt32()!=16||b.ReadUInt16()!=1)
                    throw new UiCommandException("invalid_value","Unsupported external WAV header");
                int channels=b.ReadUInt16();uint rate=b.ReadUInt32(),bytesPerSecond=b.ReadUInt32();int align=b.ReadUInt16(),bits=b.ReadUInt16();
                if((channels!=1&&channels!=2)||rate<8000||rate>48000||bits!=16||align!=channels*2||bytesPerSecond!=rate*align||
                    Encoding.ASCII.GetString(b.ReadBytes(4))!="data")
                    throw new UiCommandException("invalid_value","Use bounded mono/stereo PCM16 WAV");
                uint bytes=b.ReadUInt32();
                if(bytes==0||bytes%align!=0||bytes!=stream.Length-44)
                    throw new UiCommandException("invalid_value","Invalid WAV sample length");
            }
        }
        private static AudioSource[] ManagerBgmSources()
        {
            if(Manager.Sound.Instance==null)throw new UiCommandException("plugin_not_ready","Native sound manager unavailable");
            var list=Manager.Sound.Instance.GetPlayingList(Manager.Sound.Type.BGM);
            if(list==null)throw new UiCommandException("unsupported_layout","Native BGM sources unavailable");
            return list.Where(x=>x!=null&&x.clip!=null).ToArray();
        }
        private static AudioSource ExternalSource(Channel c)
        {
            if(!c.Playing)return null;
            var file=ExternalModelFile(c);
            if(string.IsNullOrEmpty(file))return null;
            var rows=ManagerBgmSources().Where(x=>x.clip.name==Path.GetFileNameWithoutExtension(file)).ToArray();
            return rows.Length==1?rows[0]:null;
        }
        private static MethodInfo ExternalMethod(Type t,string name,params Type[] parameters)
        {
            var m=t==null?null:t.GetMethod(name,BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly,null,parameters,null);
            if(m==null||m.Module.ModuleVersionId!=new Guid("24b68f41-fe8c-4fca-8a8e-43730a27bc25"))
                throw new UiCommandException("unsupported_layout","Unreviewed native sound ABI: "+name);
            var p=HarmonyLib.Harmony.GetPatchInfo(m);
            if(p!=null&&(p.Prefixes.Count+p.Postfixes.Count+p.Transpilers.Count+p.Finalizers.Count!=0))
                throw new UiCommandException("unsupported_layout","Unreviewed native sound patch: "+name);
            return m;
        }
        private static bool NativeBgmPlaying(){return (bool)Field(Field(Instance().sceneInfo,"bgmCtrl"),"m_Play");}
        private static object SetExternalRepeat(Channel c,UiCommand cmd)
        {
            Demand(cmd.value.HasValue&&SoundEventEnabled(c,"buttonRepeat","OnClickRepeat"));
            if(c.ui.GetType()!=typeof(OutsideSoundControl)||c.model.GetType()!=typeof(OutsideSoundCtrl)||
                !object.ReferenceEquals(c.model,Instance().outsideSoundCtrl))
                throw new UiCommandException("unsupported_layout","Exact native external audio owner required");
            ExternalMethod(c.ui.GetType(),"OnClickRepeat");
            ExternalMethod(c.model.GetType(),"set_repeat",typeof(BGMCtrl.Repeat));
            ExternalMethod(typeof(Manager.Sound),"GetPlayingList",typeof(Manager.Sound.Type));
            Demand(!NativeBgmPlaying());
            var sources=ManagerBgmSources();
            AudioSource source=null;
            if(c.Playing)
            {
                if(cmd.row!=c.Current||cmd.itemKey!=ExternalKey(c,c.Current)||ExternalFile(c,c.Current)!=ExternalModelFile(c))
                    throw new UiCommandException("selection_mismatch","Use exact selected external WAV identity");
                source=ExternalSource(c);
                if(source==null||sources.Length!=1||sources[0]!=source)
                    throw new UiCommandException("unexpected_readback","External source ownership is ambiguous");
            }
            else Demand(sources.Length==0);
            if(c.Source!=null&&c.Source!=source)
                throw new UiCommandException("unsupported_layout","Native external cached source differs from owned source");
            if(c.Repeat!=cmd.value.Value)c.Button("buttonRepeat").onClick.Invoke();
            if(c.Repeat!=cmd.value.Value)
                throw new UiCommandException("unexpected_readback","External repeat model mismatch");
            // The native Play(string) discards Manager.Sound.Play's return value;
            // its repeat setter consequently cannot update the actual manager-owned source.
            if(source!=null)
            {
                var actual=ManagerBgmSources();
                if(!c.Playing||actual.Length!=1||actual[0]!=source||ExternalSource(c)!=source)
                    throw new UiCommandException("unexpected_readback","External source ownership changed");
                source.loop=c.Repeat;
                if(source.loop!=c.Repeat)throw new UiCommandException("unexpected_readback","External source repeat mismatch");
            }
            return State(c);
        }

        private static object ChangeExternal(Channel c,UiCommand cmd)
        {
            if(cmd.action=="pause"||!new[]{"select","play","stop"}.Contains(cmd.action))
                throw new UiCommandException("unsupported_control","External pause is not implemented by native KK");
            if(c.ui.GetType()!=typeof(OutsideSoundControl)||c.model.GetType()!=typeof(OutsideSoundCtrl)||
                !object.ReferenceEquals(c.model,Instance().outsideSoundCtrl))
                throw new UiCommandException("unsupported_layout","Exact native external audio owner required");
            if(cmd.action=="play"&&c.Current<0)throw new UiCommandException("unsupported_control","Select a native WAV entry first");
            if(cmd.row!=c.Current)throw new UiCommandException("selection_mismatch","Use current external audio row");
            var uiType=c.ui.GetType();var modelType=c.model.GetType();
            ExternalMethod(typeof(Manager.Sound),"GetPlayingList",typeof(Manager.Sound.Type));
            if(cmd.action=="select")
            {
                Demand(!c.Playing&&!NativeBgmPlaying()&&ManagerBgmSources().Length==0);
                if(!cmd.objectId.HasValue)throw new UiCommandException("invalid_value","Explicit external row required");
                int row=cmd.objectId.Value,identity=row==-1?c.Current:row;
                string key=ExternalKey(c,identity);
                if(key==null||cmd.itemKey!=key)throw new UiCommandException("selection_mismatch","Use exact live external WAV item key");
                Demand(Enabled(c.nodes[identity].buttonUI));
                if(row!=-1)ValidateExternalWave(ExternalInfo(c,row));
                var select=ExternalMethod(uiType,"OnClickSelect",typeof(int));
                var setFile=ExternalMethod(modelType,"set_fileName",typeof(string));
                ExternalMethod(modelType,"Play",typeof(string));
                select.Invoke(c.ui,new object[]{row});
                if(row==-1)setFile.Invoke(c.model,new object[]{""});
                if(c.Current!=row||ExternalModelFile(c)!=(row==-1?"":ExternalFile(c,row))||
                    c.nodes.Count(x=>x.Value.select)!=(row==-1?0:1)||(row!=-1&&!c.nodes[row].select)||c.Playing)
                    throw new UiCommandException("unexpected_readback","External audio selection/model mismatch");
                return State(c);
            }
            var filename=ExternalFile(c,c.Current);
            if(filename==null||ExternalModelFile(c)!=filename||cmd.itemKey!=ExternalKey(c,c.Current))
                throw new UiCommandException("selection_mismatch","Use exact selected external WAV identity");
            Demand(!NativeBgmPlaying());
            var stop=ExternalMethod(uiType,"OnClickStop");
            ExternalMethod(modelType,"Stop");
            ExternalMethod(typeof(Manager.Sound),"Stop",typeof(Manager.Sound.Type));
            var sources=ManagerBgmSources();
            if(cmd.action=="stop")
            {
                Demand(Enabled(c.Button("buttonStop")));
                if(!c.Playing)return State(c);
                if(sources.Length!=1||sources[0]!=ExternalSource(c))
                    throw new UiCommandException("unexpected_readback","External source ownership is ambiguous");
                stop.Invoke(c.ui,null);
                if(c.Playing)throw new UiCommandException("unexpected_readback","Native external stop flag mismatch");
                return State(c);
            }
            Demand(Enabled(c.Button("buttonPlay"))&&!c.Playing&&sources.Length==0);
            ValidateExternalWave(ExternalInfo(c,c.Current));
            var play=ExternalMethod(uiType,"OnClickPlay");
            ExternalMethod(modelType,"Play");ExternalMethod(modelType,"Play",typeof(string));
            ExternalMethod(typeof(Manager.Sound),"StopBGM",typeof(float));
            ExternalMethod(typeof(Manager.Sound),"Play",typeof(Manager.Sound.Type),typeof(AudioClip),typeof(float));
            ExternalMethod(modelType.Assembly.GetType("ExternalAudioClip"),"Load",typeof(string));
            try
            {
                play.Invoke(c.ui,null);
                var actual=ManagerBgmSources();
                if(!c.Playing||actual.Length!=1||actual[0]!=ExternalSource(c))
                    throw new UiCommandException("unexpected_readback","Native external playback source mismatch");
                actual[0].loop=c.Repeat;
                if(actual[0].loop!=c.Repeat)throw new UiCommandException("unexpected_readback","External initial repeat mismatch");
                return State(c);
            }
            catch
            {
                // Native Play sets its flag before loading; undo only if no unrelated source exists.
                if(!NativeBgmPlaying()&&ManagerBgmSources().All(x=>x.clip.name==Path.GetFileNameWithoutExtension(filename)))
                    stop.Invoke(c.ui,null);
                throw;
            }
        }
#endif
    }
}
