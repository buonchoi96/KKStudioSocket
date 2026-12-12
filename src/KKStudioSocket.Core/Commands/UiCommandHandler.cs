using System;
using System.Linq;
using Newtonsoft.Json;
using KKStudioSocket.Models.Requests;
using KKStudioSocket.UI;

namespace KKStudioSocket.Commands
{
    internal sealed class UiCommandHandler : BaseCommandHandler
    {
        private static readonly IUiAdapter[] Adapters = { new ConfigurationManagerUiAdapter(), new TimelineUiAdapter(), new QuickAccessBoxUiAdapter(), new MaterialEditorUiAdapter(), new SceneFixtureUiAdapter(), new NodesConstraintsUiAdapter(), new ItemLayerEditUiAdapter(), new StudioSceneSettingsUiAdapter(), new RendererEditorUiAdapter(), new StudioAddonLiteUiAdapter(), new CameraFrameMaskUiAdapter(), new VideoExportCompatibilityUiAdapter(), new VideoExportUiAdapter(), new BetterSceneLoaderUiAdapter(), new NativeLightingUiAdapter(), new LightingTweaksUiAdapter(), new RuntimeUnityEditorUiAdapter(), new StudioCustomMaskingUiAdapter(), new LightManagerUiAdapter(), new NativeWorkspaceUiAdapter(), new NativeCharacterStatusUiAdapter(), NativeSceneUiAdapter.Shared, new NativeSystemUiAdapter(), new NativeSoundUiAdapter(), new NativeConfigUiAdapter(), new NativeOptionUiAdapter(), new NativeRouteUiAdapter(), new NativeAddUiAdapter(), new NativeCameraLightUiAdapter(), new NativeExitUiAdapter(), new StudioInitialCameraUiAdapter(), new StudioSceneNavigationUiAdapter() };
        private static readonly JsonSerializerSettings Compact = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
        internal UiCommandHandler(Action<string> send) : base(send) { }
        internal void Handle(UiCommand cmd)
        {
            try
            {
                if (cmd.offset < 0 || cmd.limit < 1 || cmd.limit > 200)
                    throw new UiCommandException("invalid_pagination", "offset must be nonnegative and limit must be 1..200");
                object data;
                if (cmd.action == "discover") data = Adapters.Select(a => a.Describe()).ToArray();
                else
                {
                    var adapter = Adapters.FirstOrDefault(a => a.Id == cmd.adapter);
                    if (adapter == null) throw new UiCommandException("unknown_adapter", "Use ui discover");
                    data = adapter.Execute(cmd);
                }
                Send(JsonConvert.SerializeObject(new { type = "success", command = "ui", requestId = cmd.requestId, adapter = cmd.adapter, action = cmd.action, data }, Compact));
            }
            catch (UiCommandException e) { Error(cmd, e.Code, e.Message); }
            catch (Exception e)
            {
                KKStudioSocketPlugin.Logger.LogError("UI adapter failed: " + e);
                Error(cmd, "adapter_failed", e.GetBaseException().Message);
            }
        }
        private void Error(UiCommand cmd, string code, string message)
        {
            Send(JsonConvert.SerializeObject(new { type = "error", command = "ui", requestId = cmd.requestId, adapter = cmd.adapter, action = cmd.action, code, message }, Compact));
        }
    }
}
