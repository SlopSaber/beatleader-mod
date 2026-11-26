using BeatLeader.Core.Managers.ReplayEnhancer;
using HarmonyLib;
using Legato.Beatmaps;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace BeatLeader
{
    [HarmonyPatch]
    class LevelDataEnhancerPatch {
        private static IEnumerable<MethodBase> TargetMethods() =>
            AccessTools.GetDeclaredMethods(typeof(StandardLevelScenesTransitionSetupDataSO))
                .Where(method => method.Name == nameof(StandardLevelScenesTransitionSetupDataSO.Init));

        private static void Postfix(StandardLevelScenesTransitionSetupDataSO __instance,
#if !LEGATO_SINGLE_COLOR_OVERRIDE
            [HarmonyArgument("playerOverrideColorScheme")]
#endif
            ColorScheme overrideColorScheme) {
#if LEGATO_BEFORE_MULTIPLAYER
            var scene = __instance.Get<GameplayCoreSceneSetupData>();
#else
            var scene = __instance.gameplayCoreSceneSetupData;
#endif
#if BEAT_SABER_1_29_0 || LEGATO_BEFORE_MULTIPLAYER
            MapEnhancer.beatmapKey = scene.difficultyBeatmap;
            MapEnhancer.beatmapLevel = scene.difficultyBeatmap.level;
#else
            MapEnhancer.beatmapKey = scene.beatmapKey;
            MapEnhancer.beatmapLevel = scene.beatmapLevel;
#endif
            MapEnhancer.gameplayModifiers = scene.gameplayModifiers;
            MapEnhancer.playerSpecificSettings = scene.playerSpecificSettings;
            MapEnhancer.practiceSettings = scene.practiceSettings;
            MapEnhancer.environmentName = NativeKeyValues.ActiveEnvironmentName(scene);
            MapEnhancer.colorScheme = overrideColorScheme;
            Plugin.Log.Debug($"LevelDataEnhancerPatch.postfix {NativeKeyValues.LevelId(MapEnhancer.beatmapKey)} {MapEnhancer.beatmapLevel.songName}");
        }
    }
}
