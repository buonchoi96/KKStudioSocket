using System;
using System.Linq;
using System.Collections;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.UI
{
    internal sealed partial class NativeAddUiAdapter
    {
#if KK
        private sealed class MediaRow
        {
            public int id;
            public string file;
            public string key;
            public global::Studio.StudioNode node;
        }
        private static Component MediaList(string kind)
        {
            if(kind=="background")return Active<global::Studio.BackgroundList>();
            if(kind=="frame")return Active<global::Studio.FrameList>();
            throw new UiCommandException("invalid_value","Use background or frame");
        }
        private static string ModelMedia(string kind){return (kind=="background"?Studio().sceneInfo.background:Studio().sceneInfo.frame)??string.Empty;}
        private static string MediaKey(Component c,int row,string file)
        {
            string metadata="";
            if(row>=0)
            {
                if(string.IsNullOrEmpty(file)||Path.GetFileName(file)!=file||file.IndexOfAny(Path.GetInvalidFileNameChars())>=0||!string.Equals(Path.GetExtension(file),".png",StringComparison.OrdinalIgnoreCase))
                    throw new UiCommandException("unsupported_layout","Invalid native media basename");
                var dir=c is global::Studio.BackgroundList?global::Studio.BackgroundList.dirName:"frame";
                var f=new FileInfo(Path.Combine(Path.Combine(global::UserData.Path,dir),file));
                if(!f.Exists)return null;
                metadata=f.Length+":"+f.LastWriteTimeUtc.Ticks;
            }
            using(var sha=SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(c.GetInstanceID()+":"+row+":"+file+":"+metadata))).Replace("-","").ToLowerInvariant();
            }
        }
        private static MediaRow[] MediaRows(Component c)
        {
            var nodes=(IDictionary)Field(c,"dicNode");var paths=(IList)Field(c,"listPath");
            if(nodes==null||paths==null||nodes.Count!=paths.Count+1||!nodes.Contains(-1))
                throw new UiCommandException("not_ready","Native media list not initialized");
            var rows=new System.Collections.Generic.List<MediaRow>();
            foreach(DictionaryEntry e in nodes)
            {
                int id=(int)e.Key;var node=e.Value as global::Studio.StudioNode;
                if(node==null||id< -1||id>=paths.Count||BoundId(node.buttonUI,c,"<CreateNode>c__AnonStorey0","_idx")!=id)
                    throw new UiCommandException("unsupported_layout","Native media row binding mismatch");
                var file=id<0?"":(string)paths[id];
                rows.Add(new MediaRow{id=id,file=file,key=MediaKey(c,id,file),node=node});
            }
            return rows.OrderBy(x=>x.id).ToArray();
        }
        private static object MediaState(Component c,string kind)
        {
            Texture tex;bool visible,renderEnabled;bool? cameraEnabled=null;
            if(kind=="background")
            {
                var ctrl=(global::Studio.BackgroundCtrl)Field(c,"backgroundCtrl");
                var renderer=(MeshRenderer)Field(ctrl,"meshRenderer");
                var mat=renderer.sharedMaterial;
                tex=mat==null?null:mat.GetTexture("_MainTex");
                visible=ctrl.isVisible;renderEnabled=renderer.enabled;
            }
            else
            {
                var ctrl=(global::Studio.FrameCtrl)Field(c,"frameCtrl");
                var image=(RawImage)Field(ctrl,"imageFrame");var cam=(Camera)Field(ctrl,"cameraUI");
                tex=image.texture;visible=image.enabled;renderEnabled=image.enabled;cameraEnabled=cam.enabled;
            }
            return new{kind,selected=Current(c),model=ModelMedia(kind),visible,renderEnabled,cameraEnabled,
                texturePresent=tex!=null,width=tex==null?0:tex.width,height=tex==null?0:tex.height};
        }
        private static object MediaCatalog(UiCommand cmd)
        {
            var c=MediaList(cmd.option);
            var rows=MediaRows(c).Where(r=>string.IsNullOrEmpty(cmd.search)||r.file.IndexOf(cmd.search,StringComparison.OrdinalIgnoreCase)>=0||r.id==-1).ToArray();
            return new{state=MediaState(c,cmd.option),total=rows.Length,items=rows.Skip(cmd.offset).Take(cmd.limit).Select(r=>new{
                row=r.id,name=r.id==-1?r.node.text:r.file,itemKey=r.key,none=r.id==-1,selected=r.node.select,
                green=r.node.imageButton.color==Color.green,enabled=Enabled(r.node.buttonUI)&&r.key!=null}).ToArray()};
        }
        private static object SetMedia(UiCommand cmd)
        {
            var c=MediaList(cmd.option);
            ConfirmCreate(cmd);
            if(cmd.number!=Current(c))throw new UiCommandException("selection_mismatch","Use exact current media row");
            var rows=MediaRows(c);var r=rows.SingleOrDefault(x=>x.id==cmd.row);
            if(r==null||r.key==null||r.key!=cmd.itemKey||cmd.name!=(r.id==-1?r.node.text:r.file))
                throw new UiCommandException("selection_mismatch","Use exact current media row identity");
            Demand(Enabled(r.node.buttonUI));r.node.buttonUI.onClick.Invoke();
            if(Current(c)!=r.id||!r.node.select||r.node.imageButton.color!=Color.green||rows.Any(x=>x!=r&&x.node.select)||ModelMedia(cmd.option)!=r.file)
                throw new UiCommandException("unexpected_readback","Native media selection/model mismatch");
            // Background clear hides the renderer, but the native material can retain its old texture.
            if(cmd.option=="background")
            {
                var ctrl=(global::Studio.BackgroundCtrl)Field(c,"backgroundCtrl");var renderer=(MeshRenderer)Field(ctrl,"meshRenderer");
                var tex=renderer.sharedMaterial==null?null:renderer.sharedMaterial.GetTexture("_MainTex");
                if(ctrl.isVisible!=(r.id>=0)||renderer.enabled!=(r.id>=0)||(r.id>=0&&tex==null))
                    throw new UiCommandException("unexpected_readback","Native background renderer mismatch");
            }
            else
            {
                var ctrl=(global::Studio.FrameCtrl)Field(c,"frameCtrl");var image=(RawImage)Field(ctrl,"imageFrame");var camera=(Camera)Field(ctrl,"cameraUI");
                if(image.enabled!=(r.id>=0)||camera.enabled!=(r.id>=0)||(image.texture!=null)!=(r.id>=0))
                    throw new UiCommandException("unexpected_readback","Native frame texture/camera mismatch");
            }
            return MediaState(c,cmd.option);
        }
#endif
    }
}
