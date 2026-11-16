using System;
using System.Linq;
using BeatLeader.EyeTracking;
using HarmonyLib;
using JetBrains.Annotations;

namespace BeatLeader {
    // Features can only be enabled while the loader is down, which after startup only happens when SiraUtil restarts it on SteamVR
    [HarmonyPatch]
    internal static class OpenXRLoaderInitializePatch {
        [HarmonyPrepare]
        private static bool Prepare() => Legato.XR.OpenXrRuntime.LoaderInitializationMethods.Any(method => method != null);
        private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods() => Legato.XR.OpenXrRuntime.LoaderInitializationMethods;
        [UsedImplicitly]
        private static void Prefix() {
            try {
                OpenXREyeGaze.EnableFeatureBeforeLoaderInitialize();
            } catch (Exception ex) {
                Plugin.Log.Error($"[EyeTracking] Failed to enable OpenXR eye gaze: {ex}");
            }
        }

        [UsedImplicitly]
        private static void Postfix() {
            try {
                OpenXREyeGaze.UpdateIsActive();
            } catch (Exception ex) {
                Plugin.Log.Error($"[EyeTracking] Failed to check OpenXR eye gaze: {ex}");
            }
        }
    }
}
