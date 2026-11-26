using BeatLeader.Installers;
using HarmonyLib;
using JetBrains.Annotations;
using System;

namespace BeatLeader {
    [HarmonyPatch]
    public static class AppInstallerPatch {
        private static System.Reflection.MethodBase TargetMethod() =>
#if BEAT_SABER_1_29_0 || LEGATO_BEFORE_MULTIPLAYER
            Legato.Injection.AppBindingAccess.Method;
#else
            AccessTools.DeclaredMethod(typeof(FeatureAsyncInstaller), nameof(FeatureAsyncInstaller.InstallBindings));
#endif
        [UsedImplicitly]
        // ReSharper disable once InconsistentNaming
        private static void Postfix(object __instance, object[] __args) {
            try {
                OnAppInitInstaller.Install(
#if BEAT_SABER_1_29_0 || LEGATO_BEFORE_MULTIPLAYER
                    Legato.Injection.AppBindingAccess.Container(__instance, __args)
#else
                    ((FeatureAsyncInstaller)__instance).Container
#endif
                );
            } catch (Exception ex) {
                Plugin.Log.Critical($"---\nAppInstaller exception: {ex.Message}\n{ex.StackTrace}\n---");
            }
        }
    }
}
