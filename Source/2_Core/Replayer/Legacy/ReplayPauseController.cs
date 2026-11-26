#if LEGATO_BEFORE_MULTIPLAYER
using System;
using BeatLeader.Models;
using HarmonyLib;
using Legato.Gameplay;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer {
    internal class ReplayPauseController : MonoBehaviour, IReplayPauseController {
        [Inject] private readonly PauseController _pauseController = null!;
        [Inject] private readonly PlayerController _playerController = null!;

        private static ReplayPauseController? _active;
        private HarmonyAutoPatch? _pausePatch;
        private HarmonyAutoPatch? _triggerPatch;

        public bool LockUnpause { get; set; }
        public bool IsPaused => LegacyReplayLifecycle.IsPaused(_pauseController);
        public event Action<bool>? PauseStateChangedEvent;

        private void Awake() {
            _pausePatch = new HarmonyPatchDescriptor(
                AccessTools.Method(typeof(PauseController), nameof(PauseController.Pause)),
                AccessTools.Method(typeof(ReplayPauseController), nameof(HandleNativePause)));
            _triggerPatch = new HarmonyPatchDescriptor(
                AccessTools.Method(typeof(PauseController), nameof(PauseController.HandlePauseTriggered)),
                AccessTools.Method(typeof(ReplayPauseController), nameof(HandleNativeTrigger)));
            _active = this;
        }

        private void OnDestroy() {
            if (_active == this) _active = null;
            _triggerPatch?.Dispose();
            _pausePatch?.Dispose();
        }

        public void Pause(bool notifyListeners = true, bool forcePause = false) {
            if (IsPaused && !forcePause) return;
            LegacyReplayLifecycle.SetPaused(_pauseController, _playerController, true, notifyListeners);
            PauseStateChangedEvent?.Invoke(true);
        }

        public void Resume(bool notifyListeners = true, bool forceResume = false) {
            if (LockUnpause || (!IsPaused && !forceResume)) return;
            LegacyReplayLifecycle.SetPaused(_pauseController, _playerController, false, notifyListeners);
            PauseStateChangedEvent?.Invoke(false);
        }

        private static bool HandleNativePause(PauseController __instance) {
            var active = _active;
            if (active == null || active._pauseController != __instance) return true;
            if (LegacyReplayLifecycle.CanPause(__instance)) active.Pause();
            return false;
        }

        private static bool HandleNativeTrigger(PauseController __instance) {
            var active = _active;
            if (active == null || active._pauseController != __instance) return true;
            if (active.IsPaused) active.Resume();
            else if (LegacyReplayLifecycle.CanPause(__instance)) active.Pause();
            return false;
        }
    }
}
#endif
