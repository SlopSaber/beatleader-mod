using BeatLeader.Models.Replay;
using ModifiersCore;
using System.Collections.Generic;
using System.Linq;

namespace BeatLeader.Core.Managers.ReplayEnhancer
{
    class MapEnhancer
    {
        public static BeatmapKey beatmapKey;
        public static BeatmapLevel beatmapLevel;
        public static GameplayModifiers gameplayModifiers;
        public static PlayerSpecificSettings playerSpecificSettings;
        public static PracticeSettings practiceSettings;
        public static bool useTestNoteCutSoundEffects;
        public static string environmentName;
        public static ColorScheme colorScheme;
        public static float energy;

        public static void Enhance(Replay replay)
        {
            var info = replay.info;
            info.hash = Legato.Beatmaps.NativeKeyValues.LevelId(beatmapKey).Replace("custom_level_", "");
            info.songName = beatmapLevel.songName;
            info.mapper = string.Join(",", Legato.Beatmaps.NativeLevelAccess.Mappers(beatmapLevel));
            info.difficulty = beatmapKey.difficulty.ToString();

            info.mode = Legato.Beatmaps.NativeKeyValues.Characteristic(beatmapKey).SerializedName();
            info.environment = environmentName;
            info.modifiers = string.Join(",", modifiers());
            info.leftHanded = playerSpecificSettings.leftHanded;
            info.height = playerSpecificSettings.automaticPlayerHeight ? 0 : playerSpecificSettings.playerHeight;

            if (practiceSettings != null)
            {
                info.startTime = practiceSettings.startSongTime;
                info.speed = practiceSettings.songSpeedMul;
            }
        }

        private static List<string> modifiers()
        {
            List<string> result = new();

            // Base-game modifiers come from the level setup rather than ModifiersCore,
            // which only knows the menu selection and can't tell if NF was actually triggered
            if (gameplayModifiers.disappearingArrows) { result.Add("DA"); }
            if (gameplayModifiers.songSpeed == GameplayModifiers.SongSpeed.Faster) { result.Add("FS"); }
            if (gameplayModifiers.songSpeed == GameplayModifiers.SongSpeed.Slower) { result.Add("SS"); }
#if !LEGATO_BEFORE_MULTIPLAYER
            if (gameplayModifiers.songSpeed == GameplayModifiers.SongSpeed.SuperFast) { result.Add("SF"); }
#endif
            if (gameplayModifiers.ghostNotes) { result.Add("GN"); }
            if (gameplayModifiers.noArrows) { result.Add("NA"); }
            if (gameplayModifiers.noBombs) { result.Add("NB"); }
#if LEGATO_BEFORE_MULTIPLAYER
            if (gameplayModifiers.noFail) { result.Add("NF"); }
            if (gameplayModifiers.fastNotes) { result.Add("FN"); }
#else
            if (gameplayModifiers.noFailOn0Energy && energy == 0) { result.Add("NF"); }
#endif
            if (gameplayModifiers.enabledObstacleType == GameplayModifiers.EnabledObstacleType.NoObstacles) { result.Add("NO"); }
            if (gameplayModifiers.strictAngles) { result.Add("SA"); }
#if !LEGATO_BEFORE_MULTIPLAYER
            if (gameplayModifiers.smallCubes) { result.Add("SC"); }
            if (gameplayModifiers.proMode) { result.Add("PM"); }
#endif
            if (gameplayModifiers.failOnSaberClash) { result.Add("CS"); }
            if (gameplayModifiers.instaFail) { result.Add("IF"); }
            if (gameplayModifiers.energyType == GameplayModifiers.EnergyType.Battery) { result.Add("BE"); }

            result.AddRange(ModifiersManager.CustomModifiers
                .Where(m => ModifiersManager.GetModifierState(m.Id) && (m.Id != DanceModifier.Id || DanceModeTracker.IsRunning))
                .Select(m => m.Id));

            return result;
        }
    }
}
