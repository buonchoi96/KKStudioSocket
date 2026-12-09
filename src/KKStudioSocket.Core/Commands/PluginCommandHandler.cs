using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using Newtonsoft.Json;
using KKStudioSocket.Models.Requests;

namespace KKStudioSocket.Commands
{
    /// <summary>Read-only discovery of the live BepInEx registry. Runs on Unity's main thread.</summary>
    internal sealed class PluginCommandHandler : BaseCommandHandler
    {
        private static readonly JsonSerializerSettings CompactSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore
        };

        internal PluginCommandHandler(Action<string> sendCallback) : base(sendCallback) { }

        internal void Handle(PluginCommand cmd)
        {
            try
            {
                if (cmd.offset < 0 || cmd.limit < 1 || cmd.limit > 200)
                {
                    Error(cmd, "invalid_pagination", "offset must be nonnegative and limit must be 1..200");
                    return;
                }
                if (!string.IsNullOrEmpty(cmd.guid) && !string.IsNullOrEmpty(cmd.query))
                {
                    Error(cmd, "invalid_filter", "guid and query are mutually exclusive");
                    return;
                }

                // The registry is the source of truth for loaded plugin instances, not the on-disk DLL list.
                var live = Chainloader.PluginInfos.Values
                    .Where(p => p != null && p.Metadata != null && p.Instance != null)
                    .OrderBy(p => p.Metadata.GUID, StringComparer.Ordinal)
                    .ToList();
                var byGuid = live.ToDictionary(p => p.Metadata.GUID, StringComparer.Ordinal);
                IEnumerable<PluginInfo> filtered = live;
                if (!string.IsNullOrEmpty(cmd.guid))
                {
                    filtered = filtered.Where(p => string.Equals(p.Metadata.GUID, cmd.guid, StringComparison.Ordinal));
                }
                else if (!string.IsNullOrEmpty(cmd.query))
                {
                    filtered = filtered.Where(p =>
                        p.Metadata.GUID.IndexOf(cmd.query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        p.Metadata.Name.IndexOf(cmd.query, StringComparison.OrdinalIgnoreCase) >= 0);
                }
                var matches = filtered.ToList();
                if (!string.IsNullOrEmpty(cmd.guid) && matches.Count == 0)
                {
                    Error(cmd, "plugin_not_loaded", "No live plugin with the specified GUID");
                    return;
                }
                var page = matches.Skip(cmd.offset).Take(cmd.limit).ToList();
                var items = page.Select(p => Describe(p, cmd.detail, byGuid)).ToArray();
                var next = cmd.offset < matches.Count && page.Count < matches.Count - cmd.offset
                    ? (int?)(cmd.offset + page.Count) : null;
                Send(JsonConvert.SerializeObject(new
                {
                    type = "success",
                    requestId = cmd.requestId,
                    command = "plugins",
                    total = matches.Count,
                    loaded = live.Count,
                    offset = cmd.offset,
                    nextOffset = next,
                    data = items
                }, CompactSettings));
            }
            catch (Exception ex)
            {
                KKStudioSocketPlugin.Logger.LogError("Plugin discovery failed: " + ex);
                Error(cmd, "discovery_failed", ex.Message);
            }
        }

        private static object Describe(PluginInfo p, bool detail, Dictionary<string, PluginInfo> byGuid)
        {
            var info = new PluginDescription
            {
                guid = p.Metadata.GUID,
                name = p.Metadata.Name,
                version = p.Metadata.Version.ToString(),
                enabled = p.Instance.enabled
            };
            if (detail)
            {
                info.assembly = Path.GetFileName(p.Location);
                info.pluginType = p.Instance.GetType().FullName;
                info.dependencies = (p.Dependencies ?? new BepInDependency[0])
                    .OrderBy(d => d.DependencyGUID, StringComparer.Ordinal)
                    .Select(d =>
                    {
                        PluginInfo target;
                        bool loaded = byGuid.TryGetValue(d.DependencyGUID, out target);
                        var minimum = d.MinimumVersion;
                        bool hard = (d.Flags & BepInDependency.DependencyFlags.HardDependency) != 0;
                        return new DependencyDescription
                        {
                            guid = d.DependencyGUID,
                            minimumVersion = minimum == null ? null : minimum.ToString(),
                            hard = hard,
                            loaded = loaded,
                            version = loaded ? target.Metadata.Version.ToString() : null,
                            satisfied = loaded ? minimum == null || target.Metadata.Version.CompareTo(minimum) >= 0 : !hard
                        };
                    }).ToArray();
            }
            return info;
        }

        private void Error(PluginCommand cmd, string code, string message)
        {
            Send(JsonConvert.SerializeObject(new { type = "error", requestId = cmd.requestId, command = "plugins", code = code, message = message }, CompactSettings));
        }

        private sealed class PluginDescription
        {
            public string guid;
            public string name;
            public string version;
            public bool enabled;
            public string assembly;
            public string pluginType;
            public DependencyDescription[] dependencies;
        }

        private sealed class DependencyDescription
        {
            public string guid;
            public string minimumVersion;
            public bool hard;
            public bool loaded;
            public string version;
            public bool satisfied;
        }
    }
}
