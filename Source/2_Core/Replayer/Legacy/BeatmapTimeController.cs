#if LEGATO_BEFORE_MULTIPLAYER
using System;
using System.Collections;
using BeatLeader.Interop;
using BeatLeader.Models;
using HarmonyLib;
using Legato.Gameplay;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer {
    internal class BeatmapTimeController : MonoBehaviour, IBeatmapTimeController {
        [Inject] private readonly AudioTimeSyncController _audio = null!;
        [Inject] private readonly AudioManager _audioManager = null!;
        [Inject] private readonly BeatmapObjectManager _objects = null!;
        [Inject] private readonly NoteCutSoundEffectManager _sounds = null!;
        [Inject] private readonly BeatmapObjectCallbackController _callbacks = null!;
        [Inject] private readonly BeatmapObjectSpawnController _spawner = null!;
        [Inject] private readonly PlayerController _player = null!;
        [Inject] private readonly ReplayerExtraObjectsProvider _extraObjects = null!;
        [Inject] private readonly DiContainer _container = null!;

        private static BeatmapTimeController? _active;
        private HarmonyAutoPatch? _resumePatch;
        private HarmonyAutoPatch? _soundPatch;
        private bool _soundCursorNeedsReset;

        public float SongStartTime => _audio._initData.startSongTime;
        public float SongEndTime => _audio.songEndTime;
        public float SongTime => _audio.songTime;
        public float SongStartSpeedMultiplier => _audio._initData.timeScale;
        public float SongSpeedMultiplier => _audio.timeScale;

        public event Action<float>? SongSpeedWasChangedEvent;
        public event Action<float>? EarlySongWasRewoundEvent;
        public event Action<float>? SongWasRewoundEvent;

        protected void Awake() {
            _resumePatch = new HarmonyPatchDescriptor(
                AccessTools.DeclaredMethod(typeof(AudioTimeSyncController), nameof(AudioTimeSyncController.Resume)),
                AccessTools.DeclaredMethod(typeof(BeatmapTimeController), nameof(BeforeResume)));
            _soundPatch = new HarmonyPatchDescriptor(
                AccessTools.DeclaredMethod(typeof(NoteCutSoundEffectManager), nameof(NoteCutSoundEffectManager.BeatmapObjectCallback)),
                AccessTools.DeclaredMethod(typeof(BeatmapTimeController), nameof(BeforeCutSound)));
            _active = this;
        }

        protected void OnDestroy() {
            if (_active == this) _active = null;
            _soundPatch?.Dispose();
            _resumePatch?.Dispose();
        }

        public virtual void Rewind(float time, bool resumeAfterRewind = true) {
            if (float.IsNaN(time) || float.IsInfinity(time) || !LegacyReplayClock.IsReady(_audio)
                || !LegacyReplayCallbacks.IsReady(_callbacks, _spawner)) return;

            var target = LegacyReplayClock.ClampTime(_audio, time);
            if (Math.Abs(target - SongTime) < 0.001f) return;

            var wasPlaying = _audio.state == AudioTimeSyncController.State.Playing;
            _audio.Pause();
            try {
                EarlySongWasRewoundEvent?.Invoke(target);
                LegacyReplayCallbacks.ClearCutSounds(_sounds);
                _soundCursorNeedsReset = true;
                LegacyReplayCallbacks.DespawnObjects(_objects);
                LegacyReplayClock.SeekPaused(_audio, target, SongSpeedMultiplier);
                HeckRewindInterop.NotifyRewind(_container);
                HeckInterop.ResetAnimationsForSeek();
                ChromaInterop.ResetForReplaySeek();
                if (TryGetHeadPose(target, out var pose))
                    Legato.XR.ManualVrControl.ApplyReplayHead(_player, _extraObjects.ReplayPoseOrigin, pose);
                LegacyReplayCallbacks.Seek(_callbacks, _spawner, target, ShouldRespawnNote);
                ChromaInterop.FinishReplaySeek(target);
                SongWasRewoundEvent?.Invoke(target);
                StartCoroutine(ClearTrails());
            } finally {
                if (wasPlaying && resumeAfterRewind) _audio.Resume();
            }
        }

        public virtual void SetSpeedMultiplier(float speedMultiplier, bool resumeAfterSpeedChange = true) {
            if (speedMultiplier <= 0f || float.IsNaN(speedMultiplier) || float.IsInfinity(speedMultiplier)
                || Math.Abs(speedMultiplier - SongSpeedMultiplier) < 0.001f || !LegacyReplayClock.IsReady(_audio)) return;

            var wasPlaying = _audio.state == AudioTimeSyncController.State.Playing;
            _audio.Pause();
            try {
                LegacyReplayCallbacks.ClearCutSounds(_sounds);
                _soundCursorNeedsReset = true;
                LegacyReplayClock.SeekPaused(_audio, LegacyReplayClock.ClampTime(_audio, SongTime), speedMultiplier);
                _audioManager.musicPitch = 1f / speedMultiplier;
                SongSpeedWasChangedEvent?.Invoke(speedMultiplier);
            } finally {
                if (wasPlaying && resumeAfterSpeedChange) _audio.Resume();
            }
        }

        protected virtual bool ShouldRespawnNote(NoteData note) => true;

        protected virtual bool TryGetHeadPose(float time, out Pose pose) {
            pose = default;
            return false;
        }

        private static IEnumerator ClearTrails() {
            for (var i = 0; i < 2; i++) {
                yield return null;
                foreach (var trail in Legato.Unity.ObjectDiscovery.FindActiveUnsorted<TrailRenderer>()) trail.Clear();
            }
        }

        private static void BeforeResume(AudioTimeSyncController __instance) {
            var active = _active;
            if (active == null || active._audio != __instance || !NativeGameState.IsAudioPaused(__instance)) return;
            LegacyReplayClock.PrepareResume(__instance);
            if (!active._soundCursorNeedsReset) return;
            LegacyReplayCallbacks.ResetSoundCursor(active._callbacks, active._sounds, __instance.songTime);
            active._soundCursorNeedsReset = false;
        }

        private static bool BeforeCutSound(NoteCutSoundEffectManager __instance) {
            var active = _active;
            if (active == null || active._sounds != __instance || !NativeGameState.IsAudioPaused(active._audio)) return true;
            active._soundCursorNeedsReset = true;
            return false;
        }
    }
}
#endif
