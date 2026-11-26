using BeatLeader.Models;
using System;
using System.Linq;
using BeatLeader.Utils;
#if LEGATO_BEFORE_MULTIPLAYER
using Legato.Gameplay;
#endif
#if LEGATO_APPLY_PERFORMANCE_PRESET
using BeatSaber.GameSettings;
#endif
using JetBrains.Annotations;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer {
    [PublicAPI]
    public class ReplayerLauncher : MonoBehaviour {
        #region Injection

        [Inject] private readonly GameScenesManager _gameScenesManager = null!;
        [Inject] private readonly PlayerDataModel _playerDataModel = null!;
#if !LEGATO_BEFORE_MULTIPLAYER
        [NativeLevelServiceInject] private readonly EnvironmentsListModel _environmentsListModel = null!;
        [NativeLevelServiceInject] private readonly BeatmapDataLoader _beatmapDataLoader = null!;
        [NativeLevelServiceInject] private readonly AudioClipAsyncLoader _audioClipAsyncLoader = null!;
        [InjectOptional] private readonly BeatmapLevelsModel _beatmapLevelsModel = null!;
        [InjectOptional] private readonly BeatmapLevelsEntitlementModel _beatmapLevelsEntitlementModel = null!;
#endif
        #endregion

        #region StartReplay

        public static ReplayLaunchData? LaunchData { get; private set; }
        public static bool IsStartedAsReplay { get; private set; }
        private static StandardLevelScenesTransitionSetupDataSO? _activeTransitionData;

        public static event Action<ReplayLaunchData>? ReplayWasStartedEvent;
        public static event Action<ReplayLaunchData>? ReplayWasFinishedEvent;

        public static byte[]? GetMainReplayCustomData(string key) {
            var dictionary = LaunchData?.MainReplay?.CustomData;

            if (!IsStartedAsReplay || dictionary == null || !dictionary.ContainsKey(key)) {
                return default;
            }

            return dictionary[key];
        }

        public bool StartReplay(ReplayLaunchData data, Action? afterTransitionCallback = null) {
            if (data.Replays.Count == 0) return false;
#if LEGATO_BEFORE_MULTIPLAYER
            if (IsStartedAsReplay || _gameScenesManager.isInTransition) return false;
#endif

            Plugin.Log.Notice("[Launcher] Loading replay data...");
            var transitionData = CreateTransitionData(data);
            if (transitionData == null) {
                Plugin.Log.Error("[Launcher] Cannot create transition data");
                return false;
            }
            transitionData.didFinishEvent += HandleLevelFinish;
            _activeTransitionData = transitionData;
            IsStartedAsReplay = true;
            LaunchData = data;

            Plugin.Log.Notice("[Launcher] Starting replay...");
            _gameScenesManager.PushScenes(transitionData, 0.7f, afterTransitionCallback);
            ReplayWasStartedEvent?.Invoke(data);

            return true;
        }

        #endregion

        #region CreateTransitionData

#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
        private static readonly EnvironmentType normalEnvironmentType = EnvironmentType.Normal;
#endif
        private static StandardLevelScenesTransitionSetupDataSO? _standardLevelScenesTransitionSetupDataSo;
#if LEGATO_APPLY_PERFORMANCE_PRESET
        private static GraphicSettingsHandler? _graphicSettingsHandler;
#elif !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
        private static SettingsManager? _settingsManager;
#endif

        private void Awake() {
#if LEGATO_BEFORE_MULTIPLAYER
            var menu = Resources.FindObjectsOfTypeAll<MenuTransitionsHelper>().FirstOrDefault();
            if (menu != null) _standardLevelScenesTransitionSetupDataSo ??= Instantiate(menu._standardLevelScenesTransitionSetupData);
#elif LEGATO_SCRIPTABLE_SCENE_TRANSITIONS
            _standardLevelScenesTransitionSetupDataSo ??= Instantiate(Resources.FindObjectsOfTypeAll<MenuTransitionsHelper>().First()._standardLevelScenesTransitionSetupData);
#else
            _standardLevelScenesTransitionSetupDataSo ??= new StandardLevelScenesTransitionSetupData();
#endif
#if LEGATO_APPLY_PERFORMANCE_PRESET
            _graphicSettingsHandler ??= Resources.FindObjectsOfTypeAll<MainSystemInit>().First()._graphicSettingsHandler;
#elif !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
            _settingsManager ??= Resources.FindObjectsOfTypeAll<MainSystemInit>().First()._settingsManager;
#endif
        }

        private StandardLevelScenesTransitionSetupDataSO? CreateTransitionData(ReplayLaunchData launchData) {
            var transitionData = _standardLevelScenesTransitionSetupDataSo;
            var playerData = _playerDataModel.playerData;

#if !LEGATO_BEFORE_MULTIPLAYER
            var overrideEnv = launchData.EnvironmentInfo != null;
            var envSettings = playerData.overrideEnvironmentSettings;
            if (overrideEnv) {
                envSettings = new() { overrideEnvironments = true };
                envSettings.SetEnvironmentInfoForType(
#if BEAT_SABER_1_29_0
                    launchData.EnvironmentInfo.environmentType,
#else
                    normalEnvironmentType,
#endif
                    launchData.EnvironmentInfo
                );
            }
#endif

            var replay = launchData.MainReplay;
            var practiceSettings = launchData.IsBattleRoyale ? null : replay.ReplayData.PracticeSettings;
            var replayModifiers = replay.ReplayData.GameplayModifiers;

            var level = launchData.BeatmapLevel;

            if (transitionData != null) {
#if LEGATO_BEFORE_MULTIPLAYER
                if (!level.HasValue || level.Key?.level?.beatmapLevelData?.audioClip == null) return null;
                LegacyReplayLifecycle.InitializeTransition(transitionData, level.Key, playerData, launchData.EnvironmentInfo,
                    launchData.Settings.IgnoreModifiers ? CreateDisabledModifiers(replayModifiers) : replayModifiers,
                    playerData.playerSpecificSettings.GetPlayerSettingsByReplay(replay), practiceSettings);
#elif BEAT_SABER_1_29_0
                transitionData.Init("Solo", level.Key, level.Level, envSettings,
                    playerData.colorSchemesSettings.GetOverrideColorScheme(),
                    launchData.Settings.IgnoreModifiers ? CreateDisabledModifiers(replayModifiers) : replayModifiers,
                    playerData.playerSpecificSettings.GetPlayerSettingsByReplay(replay), practiceSettings,
                    "Menu", false, false, null);
#else
#if LEGATO_APPLY_PERFORMANCE_PRESET
                if (!_graphicSettingsHandler!.TryGetCurrentPerformancePreset(out var performancePreset)) return null;
#endif
                transitionData.Init(
#if BEAT_SABER_1453
                    gameMode: GameMode.Solo,
#else
                    gameMode: "Solo",
#endif
                    beatmapKey: launchData.BeatmapLevel.Key,
                    beatmapLevel: launchData.BeatmapLevel.Level,
                    overrideEnvironmentSettings: envSettings,
#if !LEGATO_SINGLE_COLOR_OVERRIDE
                    playerOverrideColorScheme: playerData.colorSchemesSettings.GetOverrideColorScheme(),
                    playerOverrideLightshowColors: playerData.colorSchemesSettings.ShouldOverrideLightshowColors(),
#else
                    overrideColorScheme: playerData.colorSchemesSettings.GetOverrideColorScheme(),
#endif
#if LEGATO_GAMEPLAY_WITHOUT_ADDITIONAL_INFORMATION
                    beatmapOverrideColorScheme: null,
#endif
                    gameplayModifiers: launchData.Settings.IgnoreModifiers ? CreateDisabledModifiers(replayModifiers) : replayModifiers,
                    playerSpecificSettings: playerData.playerSpecificSettings.GetPlayerSettingsByReplay(replay),
                    practiceSettings: practiceSettings,
                    environmentsListModel: _environmentsListModel,
                    audioClipAsyncLoader: _audioClipAsyncLoader,
#if LEGATO_APPLY_PERFORMANCE_PRESET
                    performancePreset: performancePreset,
#else
                    settingsManager: _settingsManager,
#endif
                    beatmapDataLoader: _beatmapDataLoader,
                    beatmapLevelsEntitlementModel: _beatmapLevelsEntitlementModel,
#if LEGATO_GAMEPLAY_WITHOUT_ADDITIONAL_INFORMATION
                    backButtonText: "Menu",
                    useTestNoteCutSoundEffects: false,
                    startPaused: false,
                    beatmapLevelsModel: _beatmapLevelsModel
#else
                    gameplayAdditionalInformation: new GameplayAdditionalInformation(
                    backButtonText: "Menu",
                    useTestNoteCutSoundEffects: false,
                    startPaused: false),
                    beatmapLevelsModel: _beatmapLevelsModel,
                    beatmapLevelData: null
#endif
                );
#endif
            }

            return transitionData;
        }

        private static GameplayModifiers CreateDisabledModifiers(GameplayModifiers replayModifiers) {
#if LEGATO_BEFORE_MULTIPLAYER
            return new GameplayModifiers {
                instaFail = replayModifiers.instaFail,
                energyType = replayModifiers.energyType,
                noFail = replayModifiers.noFail
            };
#else
            return new GameplayModifiers().CopyWith(
                instaFail: replayModifiers.instaFail,
                energyType: replayModifiers.energyType,
                noFailOn0Energy: replayModifiers.noFailOn0Energy
            );
#endif
        }

        #endregion

        #region Callbacks

        public static void ExitReplay() {
            if (_activeTransitionData != null) FinishReplay(_activeTransitionData);
        }

        private static void HandleLevelFinish(
            StandardLevelScenesTransitionSetupDataSO transitionData,
            LevelCompletionResults completionResults
        ) {
            FinishReplay(transitionData);
        }

        private static void FinishReplay(StandardLevelScenesTransitionSetupDataSO transitionData) {
            Plugin.Log.Notice("[Replayer] Level finish received");
            transitionData.didFinishEvent -= HandleLevelFinish;
            LaunchData?.FinishReplay(transitionData);
            ReplayWasFinishedEvent?.Invoke(LaunchData!);

            _activeTransitionData = null;
            LaunchData = null;
            IsStartedAsReplay = false;
        }

        #endregion
    }
}
