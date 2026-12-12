using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace KKStudioSocket.UI
{
    // KKPE schedules blendshape refreshes on the persistent main window after reparenting.
    // The owner can be destroyed before that coroutine executes.
    internal static class PoseEditorLifetimeFix
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static FieldInfo _owner;
        private static bool _installed;
        private static bool _reported;

        internal static void Install()
        {
            if (_installed) return;
            PluginInfo plugin;
            if (!Chainloader.PluginInfos.TryGetValue("com.joan6694.kkplugins.kkpe", out plugin) ||
                plugin.Instance == null || plugin.Instance.GetType().FullName != "HSPE.HSPE") return;
            var assembly = plugin.Instance.GetType().Assembly;
            var version = assembly.GetName().Version;
            var mvid = assembly.ManifestModule.ModuleVersionId;
            if (assembly.GetName().Name != "KKPE" ||
                !((version == new Version(2, 22, 0, 0) && mvid == new Guid("af6652aa-e40a-4576-84ee-fc050706b5ea")) ||
                  (version == new Version(2, 22, 1, 0) && mvid == new Guid("08f8db9c-a5e1-4a73-af02-05b94f282302")))) return;
            try
            {
                var editor = assembly.GetType("HSPE.AMModules.BlendShapesEditor");
                var controller = assembly.GetType("HSPE.PoseController");
                var module = assembly.GetType("HSPE.AMModules.AdvancedModeModule");
                var method = editor == null ? null : editor.GetMethod("RefreshSkinnedMeshRendererList", Instance, null, Type.EmptyTypes, null);
                var owner = module == null ? null : module.GetField("_parent", Instance | BindingFlags.DeclaredOnly);
                if (method == null || method.DeclaringType != editor || method.ReturnType != typeof(void) ||
                    owner == null || owner.FieldType != controller || controller == null ||
                    !typeof(Component).IsAssignableFrom(controller) || !module.IsAssignableFrom(editor))
                    throw new InvalidOperationException("Unexpected native blendshape refresh ABI");
                _owner = owner;
                var prefix = typeof(PoseEditorLifetimeFix).GetMethod("SkipDestroyedOwner", BindingFlags.Static | BindingFlags.NonPublic);
                new Harmony("KKStudioSocket.KKPELifetime").Patch(method, prefix: new HarmonyMethod(prefix));
                _installed = true;
                KKStudioSocketPlugin.Logger.LogInfo("Installed KKPE " + version + " destroyed-owner refresh guard");
            }
            catch (Exception e)
            {
                KKStudioSocketPlugin.Logger.LogWarning("KKPE refresh guard unavailable: " + e.GetBaseException().Message);
            }
        }

        private static bool SkipDestroyedOwner(object __instance)
        {
            // Unity's overloaded equality detects destroyed native components, not just CLR nulls.
            var owner = _owner.GetValue(__instance) as Component;
            if (owner != null) return true;
            if (!_reported)
            {
                KKStudioSocketPlugin.Logger.LogInfo("Skipped KKPE delayed blendshape refresh for destroyed owner");
                _reported = true;
            }
            return false;
        }
    }
}
