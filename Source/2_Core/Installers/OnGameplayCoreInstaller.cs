using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BeatLeader.Replayer;
using BeatLeader.Core.Managers.ReplayEnhancer;
using BeatLeader.Interop;
using BeatLeader.EyeTracking;
using BeatLeader.Utils;
using HarmonyLib;
using SiraUtil.Submissions;
using Zenject;
using BeatLeader.Replayer.Emulation;
using BeatLeader.Components;
using BeatLeader.ViewControllers;
using System;
using BeatLeader.Replayer.Tweaking;
using BeatLeader.Replayer.Binding;
using BeatLeader.UI;
using BeatLeader.Models;
using BeatLeader.Models.AbstractReplay;
using BeatLeader.UI.Replayer;
using BeatLeader.UI.Replayer.Desktop;
using IPA.Loader;
using ModifiersCore;

namespace BeatLeader.Installers {
    public class OnGameplayCoreInstaller : Installer<OnGameplayCoreInstaller> {
        private static Ticket? _speedSubmissionTicket;
        public override void InstallBindings() {
            Plugin.Log.Debug("OnGameplayCoreInstaller");
            if (ReplayerLauncher.IsStartedAsReplay) InitReplayer();
            else InitRecorder();

            ScoreUtil.SiraSubmissionService = Container.Resolve<Submission>();
            if (SpeedModifiers.SongSpeed() != 1f) {
                _speedSubmissionTicket = ScoreUtil.SiraSubmissionService?.DisableScoreSubmission(ScoreUtil.SpeedTicketSource, ScoreUtil.SpeedTicketReason);
            }
        }

        #region Recorder

#if !LEGATO_BEFORE_MULTIPLAYER
        private static readonly List<string> modes = new() { "Solo", "Multiplayer" };
#endif

        private void InitRecorder() {
            RecorderUtils.buffer = RecorderUtils.shouldRecord;
            DanceModeTracker.LastResult = null;
            DanceDreadController.LastSummary = null;

            if (RecorderUtils.shouldRecord) {
                RecorderUtils.shouldRecord = false;

                #region Gates

                if (PluginManager.GetPluginFromId("ScoreSaber") != null && ScoreSaber_playbackEnabled != null && (bool)ScoreSaber_playbackEnabled.Invoke(null, null) == false) {
                    Plugin.Log.Debug("SS replay is running, BL Replay Recorder will not be started!");
                    return;
                }
#if LEGATO_BEFORE_MULTIPLAYER
                var transition = Legato.GameModes.FindStandardTransition(Container.TryResolve<GameplayCoreSceneSetupData>());
                if (transition == null || !Legato.GameModes.IsSoloOrPractice(transition)) {
#else
                var gameMode = GetGameMode();
                if (gameMode != null && !modes.Contains(gameMode)) {
#endif
                    Plugin.Log.Debug("Not allowed game mode, BL Replay Recorder will not be started!");
                    return;
                }
#if LEGATO_BEFORE_MULTIPLAYER
                Container.Bind<StandardLevelScenesTransitionSetupDataSO>().FromInstance(transition).WhenInjectedInto<ReplayRecorder>();
#endif

                #endregion

                Plugin.Log.Debug("Starting a BL Replay Recorder...");

                Container.BindInterfacesAndSelfTo<ReplayRecorder>().AsSingle();
                Container.BindInterfacesAndSelfTo<TrackingDeviceEnhancer>().AsTransient();

                if (NegativeModifiers.HasNegativeModifiers(DanceModifier.Id)) {
                    Plugin.Log.Warn("Dance Mode can't be combined with negative modifiers, playing without it");
                } else if (ModifiersManager.HasModifierWithId(DanceModifier.Id) && ModifiersManager.GetModifierState(DanceModifier.Id)) {
                    Container.BindInterfacesAndSelfTo<DanceModeTracker>().AsSingle();
                    Container.BindInterfacesAndSelfTo<DanceDreadController>().AsSingle();
                }

                if (EyeTrackingManager.ShouldRecord) {
                    Container.BindInterfacesTo<EyeTrackingRecorder>().AsSingle();
                }
            } else {
                //Plugin.Log.Info("Unknown flow detected, recording would not be started.");
            }
        }

        #endregion

        #region Replayer

        private void InitReplayer() {
            DisableScoreSubmission();

            //Dependencies
            var launchData = ReplayerLauncher.LaunchData!;
            var replaysCount = launchData.Replays.Count;

            Container.Bind<ReplayLaunchData>().FromInstance(launchData).AsSingle();
            Container.BindInterfacesTo<ReplayBeatmapData>().AsSingle();
            Container.Bind<ReplayerExtraObjectsProvider>().FromNewComponentOnNewGameObject().AsSingle();
            Container.Bind<ZenjectMenuResolver>().AsSingle();

            //Playback
            Container.BindInterfacesAndSelfTo<ReplayPauseController>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<ReplayFinishController>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<ReplayTimeController>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            HeckRewindInterop.BindReLoader(Container);

            //Controllers
#if LEGATO_BEFORE_MULTIPLAYER
            Container.Bind(typeof(VirtualPlayerGameSabers), typeof(IDisposable)).To<VirtualPlayerGameSabers>().AsSingle();
#else
            Container.Bind<VirtualPlayerGameSabers>().AsSingle();
#endif
            Container.BindMemoryPool<VirtualPlayerAvatarBody, VirtualPlayerAvatarBody.Pool>().WithInitialSize(replaysCount - 1);
            Container.BindMemoryPool<VirtualPlayerBattleRoyaleSabers, VirtualPlayerBattleRoyaleSabers.Pool>().WithInitialSize(replaysCount - 1);
#if BEAT_SABER_1_11_1
            if (!InputUtils.UsesFPFC) {
                Container.Bind<MenuControllersManager>().FromNewComponentOnNewGameObject().AsSingle();
            }
#else
            Container.Bind<MenuControllersManager>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
#endif

            InitReplayerOverridable(launchData.ReplayerBindings);

            //Players
            Container.BindMemoryPool<VirtualPlayer, VirtualPlayer.Pool>().WithInitialSize(replaysCount);
            Container.BindInterfacesTo<VirtualPlayersManager>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            if (launchData.Replays.Any(EyeTrackingPlayer.HasData)) {
                Container.Bind<EyeTrackingPlayer>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            }

            //Event Processing
            Container.BindMemoryPool<ReplayBeatmapEventsProcessor, ReplayBeatmapEventsProcessor.Pool>().WithInitialSize(replaysCount);
            Container.BindMemoryPool<ReplayScoreEventsProcessor, ReplayScoreEventsProcessor.Pool>().WithInitialSize(replaysCount);
            Container.BindInterfacesTo<ReplayBeatmapEventsProcessorProxy>().AsSingle();
            Container.Bind<ReplayHeightsProcessor>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();

            //Notes handling
            Container.Bind<ReplayerScoreProcessor>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.Bind<ReplayerNotesCutter>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();

            //Tweaks and tools
            Container.Bind<BeatmapVisualsController>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.BindInterfacesTo<ReplayerCameraController>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.Bind<TweaksHandler>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.Bind<HotkeysHandler>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<ReplayWatermark>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();

            //UI
            if (InputUtils.UsesFPFC) {
                Container.Bind<ReplayerDesktopScreenSystem>().FromNewComponentOnNewGameObject().AsSingle();
                Container.Bind<ReplayerDesktopViewController>().FromNewComponentAsViewController().AsSingle();
                Container.Bind<ReplayerDesktopUIRenderer>().FromNewComponentOnNewGameObject().AsSingle().Lazy();
                Container.Bind<ReplayerDesktopUIBinder>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            } else {
                Container.Bind<ReplayerFloatingViewController>().FromNewComponentAsViewController().AsSingle();
                Container.Bind<ReplayerFloatingUIBinder>().FromNewComponentOnNewGameObject().AsSingle().NonLazy();
            }

            Plugin.Log.Notice("[Installer] Replays system successfully installed!");
        }

        private void InitReplayerOverridable(ReplayerBindings? bindings) {
            // Body Settings 
            if (bindings?.BodySettingsFactory is { HasValue: true} bodySettings) {
                if (bodySettings.Value != null) {
                    LoadLazyBinding(bodySettings.Value);
                } else {
                    Container.BindInterfacesTo<EmptyAvatarSettingsViewFactory>().AsSingle();
                }
            } else {
                Container.BindInterfacesTo<BasicAvatarSettingsViewFactory>().AsSingle();
            }
            
            // Body
            if (bindings?.BodySpawner is { } bodySpawner) {
                LoadLazyBinding(bodySpawner);
            } else {
                Container.BindInterfacesTo<VirtualPlayerBodySpawner>().FromNewComponentOnNewGameObject().AsSingle();
            }
        }

        private void LoadLazyBinding<T>(LazyBinding<T> binding) {
            var binder = Container.Bind<T>();
            binding(binder);
        }

        #endregion

        #region Submission

        private static Ticket _submissionTicket;

        private void DisableScoreSubmission() {
            _submissionTicket = Container.Resolve<Submission>()?.DisableScoreSubmission("BeatLeaderReplayer", "Playback");
#if LEGATO_BEFORE_MULTIPLAYER
            if (_submissionTicket == null) {
                throw new InvalidOperationException("Replay playback requires score submission protection.");
            }
#endif
            ReplayerLauncher.LaunchData.ReplayWasFinishedEvent += HandleReplayWasFinished;
        }
        private void HandleReplayWasFinished(StandardLevelScenesTransitionSetupDataSO data, Models.ReplayLaunchData launchData) {
            launchData.ReplayWasFinishedEvent -= HandleReplayWasFinished;
            if (_submissionTicket != null) {
                Container.Resolve<Submission>()?.Remove(_submissionTicket);
                _submissionTicket = null;
            }
            if (_speedSubmissionTicket != null) {
                Container.Resolve<Submission>()?.Remove(_speedSubmissionTicket);
                _speedSubmissionTicket = null;
            }
        }

        #endregion

#if !LEGATO_BEFORE_MULTIPLAYER
        #region Game mode stuff

        private string GetGameMode() {
#if BEAT_SABER_1453
            string singleGM = GetStandardDataSO()?.gameMode.ToString();
            string multiGM = GetMultiDataSO()?.gameMode.ToString();
#else
            string singleGM = GetStandardDataSO()?.gameMode;
            string multiGM = GetMultiDataSO()?.gameMode;
#endif

            foreach (string mode in new[] { singleGM, multiGM }) {
                if (mode != null && mode.Length > 0) {
                    return mode;
                }
            }

            return null;
        }

        private StandardLevelScenesTransitionSetupDataSO GetStandardDataSO() {
            try {
                return Container.TryResolve<StandardLevelScenesTransitionSetupDataSO>();
            } catch {
                return null;
            }
        }
        private MultiplayerLevelScenesTransitionSetupDataSO GetMultiDataSO() {
            try {
                return Container.TryResolve<MultiplayerLevelScenesTransitionSetupDataSO>();
            } catch {
                return null;
            }
        }

        #endregion
#endif

        // TODO: remove this after verifying of an "allowed flows" strategy
        private static readonly MethodBase ScoreSaber_playbackEnabled = AccessTools.Method("ScoreSaber.Core.ReplaySystem.HarmonyPatches.PatchHandleHMDUnmounted:Prefix");
    }
}
