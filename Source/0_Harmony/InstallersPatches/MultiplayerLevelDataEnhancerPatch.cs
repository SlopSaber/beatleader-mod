using BeatLeader.Core.Managers.ReplayEnhancer;
using HarmonyLib;

namespace BeatLeader {
    [HarmonyPatch(typeof(MultiplayerLevelScenesTransitionSetupDataSO), nameof(MultiplayerLevelScenesTransitionSetupDataSO.Init))]
    class MultiplayerLevelDataEnhancerPatch
    {
#if BEAT_SABER_1_29_0
        static void Postfix(MultiplayerLevelScenesTransitionSetupDataSO __instance, ColorScheme overrideColorScheme) {
            var scene = __instance.gameplayCoreSceneSetupData;
            MapEnhancer.beatmapKey = scene.difficultyBeatmap;
            MapEnhancer.beatmapLevel = scene.difficultyBeatmap.level;
            MapEnhancer.gameplayModifiers = scene.gameplayModifiers;
            MapEnhancer.playerSpecificSettings = scene.playerSpecificSettings;
            MapEnhancer.practiceSettings = scene.practiceSettings;
            MapEnhancer.environmentName = scene.environmentInfo.environmentName;
            MapEnhancer.colorScheme = overrideColorScheme;
        }
#else
        static void Postfix(MultiplayerLevelScenesTransitionSetupDataSO __instance, in BeatmapKey beatmapKey, BeatmapLevel beatmapLevel, IBeatmapLevelData beatmapLevelData, ColorScheme overrideColorScheme, GameplayModifiers gameplayModifiers, PlayerSpecificSettings playerSpecificSettings, AudioClipAsyncLoader audioClipAsyncLoader, BeatmapDataLoader beatmapDataLoader)
        {
            Plugin.Log.Debug("MultiplayerLevelDataEnhancerPatch.postfix");
            MapEnhancer.beatmapKey = beatmapKey;
            MapEnhancer.beatmapLevel = beatmapLevel;
            MapEnhancer.gameplayModifiers = gameplayModifiers;
            MapEnhancer.playerSpecificSettings = playerSpecificSettings;
#if BEAT_SABER_1453
            MapEnhancer.environmentName = beatmapLevel.GetEnvironmentName(in beatmapKey);
#else
            MapEnhancer.environmentName = beatmapLevel.GetEnvironmentName(beatmapKey.characteristic, beatmapKey.difficulty);
#endif
            MapEnhancer.colorScheme = overrideColorScheme;
        }
#endif
    }
}
