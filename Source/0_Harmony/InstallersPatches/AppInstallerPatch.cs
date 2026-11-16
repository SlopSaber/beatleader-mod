using BeatLeader.Installers;
#if !BEAT_SABER_1_29_0
using BGLib.AppFlow;
#endif
using HarmonyLib;
using JetBrains.Annotations;
using System;

namespace BeatLeader {
    [HarmonyPatch]
    public static class AppInstallerPatch {
        private static System.Reflection.MethodBase TargetMethod() => Legato.Injection.AppBindingAccess.Method;
        [UsedImplicitly]
        // ReSharper disable once InconsistentNaming
        private static void Postfix(object __instance, object[] __args) {
            try {
                OnAppInitInstaller.Install(Legato.Injection.AppBindingAccess.Container(__instance, __args));
            } catch (Exception ex) {
                Plugin.Log.Critical($"---\nAppInstaller exception: {ex.Message}\n{ex.StackTrace}\n---");
            }
        }
    }
}
