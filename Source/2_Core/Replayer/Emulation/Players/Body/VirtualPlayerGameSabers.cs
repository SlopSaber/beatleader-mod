using BeatLeader.Models;
using BeatLeader.Utils;
using JetBrains.Annotations;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer.Emulation {
    internal class VirtualPlayerGameSabers : IVirtualPlayerBody
#if LEGATO_BEFORE_MULTIPLAYER
        , System.IDisposable
#endif
    {
#if LEGATO_BEFORE_MULTIPLAYER
        [Inject] private readonly PlayerController _player = null!;
        [Inject] private readonly ReplayerExtraObjectsProvider _extraObjects = null!;
        private Saber _leftSaber = null!;
        private Saber _rightSaber = null!;
        private bool _leftTracking;
        private bool _rightTracking;
        private bool _leftCuttingDisabled;
        private bool _rightCuttingDisabled;
        private BasicBodySettings? _settings;
#else
        [Inject]
        private readonly PlayerVRControllersManager _vrControllersManager = null!;
        
        private Transform _leftController = null!;
        private Transform _rightController = null!;
#if BEAT_SABER_1453
        private BasicBodySettings? _settings;
#endif
#endif

        [Inject, UsedImplicitly]
        private void Init() {
#if LEGATO_BEFORE_MULTIPLAYER
            _leftSaber = _player.leftSaber;
            _rightSaber = _player.rightSaber;
            _leftTracking = _leftSaber._vrController.enabled;
            _rightTracking = _rightSaber._vrController.enabled;
            _leftCuttingDisabled = _leftSaber.disableCutting;
            _rightCuttingDisabled = _rightSaber.disableCutting;
            Legato.XR.ManualVrControl.Prepare(_leftSaber);
            Legato.XR.ManualVrControl.Prepare(_rightSaber);
#else
            _leftController = _vrControllersManager.leftHandVRController.transform;
            _rightController = _vrControllersManager.rightHandVRController.transform;

#if BEAT_SABER_1_29_0
            _vrControllersManager.DisableAllVRControllers();
#else
            var focusCapture = Legato.XR.ManualVrControl.FocusCapture(_vrControllersManager);
            if (focusCapture != null) focusCapture.enabled = false;
            Legato.XR.ManualVrControl.Prepare(_vrControllersManager);
#endif
#endif
        }

        public void ApplySettings(BasicBodySettings basicBodySettings) {
#if LEGATO_BEFORE_MULTIPLAYER || BEAT_SABER_1453
            _settings = basicBodySettings;
#endif
#if LEGATO_BEFORE_MULTIPLAYER
            Legato.XR.ManualVrControl.ApplySaberVisibility(_player, basicBodySettings.LeftSaberEnabled, basicBodySettings.RightSaberEnabled);
#else
            _leftController.gameObject.SetActive(basicBodySettings.LeftSaberEnabled);
            _rightController.gameObject.SetActive(basicBodySettings.RightSaberEnabled);
#endif
        }

#if LEGATO_BEFORE_MULTIPLAYER
        public void Dispose() {
            if (_leftSaber != null) {
                _leftSaber._vrController.enabled = _leftTracking;
                _leftSaber.disableCutting = _leftCuttingDisabled;
            }
            if (_rightSaber != null) {
                _rightSaber._vrController.enabled = _rightTracking;
                _rightSaber.disableCutting = _rightCuttingDisabled;
            }
        }
#endif

#if BEAT_SABER_1_11_1
        internal bool OwnsController(VRController controller) =>
            controller != null && (_leftSaber._vrController == controller || _rightSaber._vrController == controller);

        internal void RestoreReplayControl() {
            Legato.XR.ManualVrControl.Prepare(_leftSaber);
            Legato.XR.ManualVrControl.Prepare(_rightSaber);
            if (_settings != null) ApplySettings(_settings);
        }
#elif BEAT_SABER_1453
        internal void RestoreReplayControl() {
#if BEAT_SABER_1_29_0
            _vrControllersManager.DisableAllVRControllers();
#else
            _vrControllersManager.SetupAutoplayForAllControllers();
#endif
            if (_settings != null) ApplySettings(_settings);
            Plugin.Log.Notice($"[Replayer] Saber visibility: left={_leftController.gameObject.activeInHierarchy}, right={_rightController.gameObject.activeInHierarchy}; tracking left={_vrControllersManager.leftHandVRController.enabled}, right={_vrControllersManager.rightHandVRController.enabled}.");
        }
#endif

        public void ApplyPose(Pose headPose, Pose leftHandPose, Pose rightHandPose) {
#if LEGATO_BEFORE_MULTIPLAYER
            var origin = _extraObjects.ReplayPoseOrigin;
            _leftSaber.transform.SetPositionAndRotation(origin.TransformPoint(leftHandPose.position), origin.rotation * leftHandPose.rotation);
            _rightSaber.transform.SetPositionAndRotation(origin.TransformPoint(rightHandPose.position), origin.rotation * rightHandPose.rotation);
            if (_settings != null) ApplySettings(_settings);
#else
            _leftController.SetLocalPose(leftHandPose);
            _rightController.SetLocalPose(rightHandPose);
#endif
        }
    }
}
