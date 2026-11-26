#if !LEGATO_BEFORE_MULTIPLAYER
using BeatLeader.Core.Managers.ReplayEnhancer;
using HarmonyLib;
using Legato.Beatmaps;

namespace BeatLeader {
    [HarmonyPatch(typeof(MultiplayerLevelScenesTransitionSetupDataSO), nameof(MultiplayerLevelScenesTransitionSetupDataSO.Init))]
    class MultiplayerLevelDataEnhancerPatch
    {
        static void Postfix(MultiplayerLevelScenesTransitionSetupDataSO __instance, ColorScheme overrideColorScheme) {
            var scene = __instance.gameplayCoreSceneSetupData;
#if BEAT_SABER_1_29_0
            MapEnhancer.beatmapKey = scene.difficultyBeatmap;
            MapEnhancer.beatmapLevel = scene.difficultyBeatmap.level;
            MapEnhancer.environmentName = NativeKeyValues.ActiveEnvironmentName(scene);
#else
            MapEnhancer.beatmapKey = scene.beatmapKey;
            MapEnhancer.beatmapLevel = scene.beatmapLevel;
            MapEnhancer.environmentName = NativeKeyValues.EnvironmentName(scene.beatmapLevel, scene.beatmapKey);
#endif
            MapEnhancer.gameplayModifiers = scene.gameplayModifiers;
            MapEnhancer.playerSpecificSettings = scene.playerSpecificSettings;
            MapEnhancer.practiceSettings = scene.practiceSettings;
            MapEnhancer.colorScheme = overrideColorScheme;
            Plugin.Log.Debug("MultiplayerLevelDataEnhancerPatch.postfix");
        }
    }
}
#endif
