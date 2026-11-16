using BeatLeader.Core.Managers.ReplayEnhancer;
using HarmonyLib;
using System.Linq;
using System.Reflection;

namespace BeatLeader
{
    [HarmonyPatch(typeof(StandardLevelScenesTransitionSetupDataSO), "Init")]

    class LevelDataEnhancerPatch {
#if BEAT_SABER_1_29_0
        static void Postfix(StandardLevelScenesTransitionSetupDataSO __instance, ColorScheme overrideColorScheme) {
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
        public static void Postfix(
        ref BeatmapKey beatmapKey,
        BeatmapLevel beatmapLevel,
        OverrideEnvironmentSettings? overrideEnvironmentSettings,
        ColorScheme? playerOverrideColorScheme,
        bool playerOverrideLightshowColors,
        GameplayModifiers gameplayModifiers,
        PlayerSpecificSettings playerSpecificSettings,
        PracticeSettings? practiceSettings,
        EnvironmentsListModel environmentsListModel) {
            Plugin.Log.Debug($"LevelDataEnhancerPatch.postfix {Legato.Beatmaps.NativeKeyValues.LevelId(beatmapKey)} {beatmapLevel.songName}");

#if BEAT_SABER_1453
            string environmentName = beatmapLevel.GetEnvironmentName(in beatmapKey);
#else
            string environmentName = beatmapLevel.GetEnvironmentName(beatmapKey.characteristic, beatmapKey.difficulty);
#endif

            if (overrideEnvironmentSettings?.overrideEnvironments == true) {
                environmentName = overrideEnvironmentSettings
                    .GetOverrideEnvironmentInfoForType(
                        environmentsListModel
                            .GetEnvironmentInfoBySerializedName(environmentName)
                            .environmentType)
                    .environmentName;
            }

            MapEnhancer.beatmapKey = beatmapKey;
            MapEnhancer.beatmapLevel = beatmapLevel;
            MapEnhancer.gameplayModifiers = gameplayModifiers;
            MapEnhancer.playerSpecificSettings = playerSpecificSettings;
            MapEnhancer.practiceSettings = practiceSettings;
            MapEnhancer.environmentName = environmentName;
            MapEnhancer.colorScheme = playerOverrideColorScheme;
        }
#endif
    }
}
