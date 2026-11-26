using BeatLeader.Models;
#if LEGATO_BEFORE_MULTIPLAYER
using HarmonyLib;
#else
using BeatLeader.Utils;
using IPA.Utilities;
#endif
using System;
using BeatLeader.Models.AbstractReplay;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer {
    internal class ReplayFinishController : MonoBehaviour, IReplayFinishController {
#if LEGATO_BEFORE_MULTIPLAYER
        [Inject] private readonly GameEnergyCounter _gameEnergyCounter = null!;
        [Inject] private readonly IReplayBeatmapEventsProcessor _beatmapEvents = null!;
        private HarmonySilencer? _stockSongFinish;
        private HarmonySilencer? _stockLevelFail;
        private bool _finished;
        private bool _leaving;
#else
        [Inject] private readonly StandardLevelGameplayManager.InitData _gameplayManagerInitData = null!;
        [Inject] private readonly StandardLevelGameplayManager _gameplayManager = null!;
        [Inject] private readonly PauseController _pauseController = null!;
        [Inject] private readonly IGameEnergyCounter _gameEnergyCounter = null!;
        [Inject] private readonly IMenuButtonTrigger _pauseButtonTrigger = null!;
#endif
        [Inject] private readonly ReplayLaunchData _launchData = null!;
        [Inject] private readonly GameSongController _songController = null!;
        [Inject] private readonly IReplayTimeController _timeController = null!;

        public bool ExitAutomatically {
            get => _launchData.Settings.ExitReplayAutomatically;
            set => _launchData.Settings.ExitReplayAutomatically = value;
        }

        public event Action? ReplayWasLeftEvent;
        public event Action? ReplayWasFinishedEvent;

        private void Start() {
#if LEGATO_BEFORE_MULTIPLAYER
            _stockSongFinish = new(AccessTools.Method(typeof(StandardLevelGameplayManager), nameof(StandardLevelGameplayManager.HandleSongDidFinish)));
            _stockLevelFail = new(AccessTools.Method(typeof(StandardLevelGameplayManager), nameof(StandardLevelGameplayManager.HandleGameEnergyDidReach0)));
#else
            this.LoadResources();
            _pauseButtonTrigger.menuButtonTriggeredEvent -= _pauseController.HandleMenuButtonTriggered;
            _gameEnergyCounter.gameEnergyDidReach0Event -= _gameplayManager.HandleGameEnergyDidReach0;
            _songController.songDidFinishEvent -= _gameplayManager.HandleSongDidFinish;
#endif
            _gameEnergyCounter.gameEnergyDidReach0Event += HandleLevelFailed;
            _songController.songDidFinishEvent += HandleLevelFinished;
            _timeController.SongWasRewoundEvent += HandleSongRewound;
            _timeController.SongReachedReplayEndEvent += HandleReplayFinished;
        }

        private void OnDestroy() {
            _timeController.SongWasRewoundEvent -= HandleSongRewound;
            _gameEnergyCounter.gameEnergyDidReach0Event -= HandleLevelFailed;
            _songController.songDidFinishEvent -= HandleLevelFinished;
            _timeController.SongReachedReplayEndEvent -= HandleReplayFinished;
#if LEGATO_BEFORE_MULTIPLAYER
            _stockSongFinish?.Dispose();
            _stockLevelFail?.Dispose();
#else
            if (_pauseController != null) {
                _pauseButtonTrigger.menuButtonTriggeredEvent += _pauseController.HandleMenuButtonTriggered;
            }
            if (_gameplayManager != null) {
                _gameEnergyCounter.gameEnergyDidReach0Event += _gameplayManager.HandleGameEnergyDidReach0;
                _songController.songDidFinishEvent += _gameplayManager.HandleSongDidFinish;
            }
#endif
        }

        public void Exit() {
#if LEGATO_BEFORE_MULTIPLAYER
            if (_leaving) return;
            _leaving = true;
#endif
            ReplayWasLeftEvent?.Invoke();
            Plugin.Log.Notice("[Replayer] Returning to menu");
            ReplayerLauncher.ExitReplay();
        }

        private void HandleLevelFinished() {
#if LEGATO_BEFORE_MULTIPLAYER
            if (_finished || _leaving) return;
            _finished = true;
#endif
            ReplayWasFinishedEvent?.Invoke();
            if (ExitAutomatically) Exit();
        }

        private void HandleReplayFinished() {
#if LEGATO_BEFORE_MULTIPLAYER
            if (_launchData.IsBattleRoyale) return;
#else
            if (_launchData.IsBattleRoyale || _launchData.MainReplay.ReplayData.FinishType is ReplayFinishType.Failed) return;
#endif
            HandleLevelFinished();
        }
        
        private void HandleLevelFailed() {
#if LEGATO_BEFORE_MULTIPLAYER
            if (_gameEnergyCounter.noFail || _beatmapEvents.QueueIsBeingAdjusted) return;
#else
            if (Legato.Gameplay.NativeGameState.ContinueWithZeroEnergy(_gameplayManagerInitData)) return;
#endif
            HandleLevelFinished();
        }

        private void HandleSongRewound(float time) {
#if LEGATO_BEFORE_MULTIPLAYER
            _finished = false;
            _songController._songDidFinish = false;
#else
            _songController.SetField("_songDidFinish", false);
#endif
        }
    }
}
