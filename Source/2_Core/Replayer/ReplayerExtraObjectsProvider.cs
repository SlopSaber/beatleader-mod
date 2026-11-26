using BeatLeader.Utils;
using UnityEngine;
using Zenject;
using System;
using BeatLeader.Models;
using BeatLeader.Models.AbstractReplay;

namespace BeatLeader.Replayer {
    internal class ReplayerExtraObjectsProvider : MonoBehaviour {
#if LEGATO_BEFORE_MULTIPLAYER
        [Inject] private readonly PlayerController _playerController = null!;
#else
        [Inject] private readonly PlayerTransforms _playerTransforms = null!;
        [Inject] private readonly ReplayLaunchData _launchData = null!;
#endif
        [FirstResource]
        private readonly MainSystemInit _mainSystemInit = null!;

        [FirstResource(Name = "VRGameCore", RequireActiveInHierarchy = true)]
        private readonly Transform _origin = null!;

        public Transform ReplayerCore => transform;
        public Transform ReplayerCenterAdjust { get; private set; } = null!;
        public Transform VRGameCore => _origin;
#if LEGATO_BEFORE_MULTIPLAYER
        public Transform ReplayPoseOrigin => Legato.XR.ManualVrControl.PoseOrigin(_playerController);
#else
        public Transform ReplayPoseOrigin {
            get {
                if (UsesLegacyPseudoLocalPoses) {
                    var trackRoot = _playerTransforms._originTransform.parent?.parent;
                    if (trackRoot != null && trackRoot.name == "NoodlePlayerTransformRoot")
                        return trackRoot;
                }
                return _playerTransforms._originParentTransform != null
                    ? _playerTransforms._originParentTransform
                    : VRGameCore;
            }
        }

        private bool? _usesLegacyPseudoLocalPoses;
        private bool UsesLegacyPseudoLocalPoses {
            get {
                if (_usesLegacyPseudoLocalPoses.HasValue)
                    return _usesLegacyPseudoLocalPoses.Value;

                // Replays before v0.9.5 stored pseudo-local poses without Noodle player motion.
                var isLegacy = _launchData.MainReplay.ReplayData is GenericReplayData replayData &&
                    replayData.RecorderVersion != null &&
                    Version.TryParse(replayData.RecorderVersion, out var version) &&
                    version.CompareTo(new Version(0, 9, 5)) < 0;
                _usesLegacyPseudoLocalPoses = isLegacy;
                return isLegacy;
            }
        }
#endif

        private Vector3 _posOffset;
        private Quaternion _rotOffset;

        private void Awake() {
            this.LoadResources();
            ReplayerCore.SetParent(ReplayPoseOrigin, false);
            Plugin.Log.Notice($"[Replayer] Pose origin: {ReplayPoseOrigin.name}");
            name = "ReplayerCore";

            ReplayerCenterAdjust = new GameObject("CenterAdjust").transform;
            ReplayerCenterAdjust.SetParent(ReplayerCore, false);

            _posOffset = Legato.Settings.NativeGameSettings.RoomCenter(_mainSystemInit);
            _rotOffset = Quaternion.Euler(0, Legato.Settings.NativeGameSettings.RoomRotation(_mainSystemInit), 0);
        }

        private void Start() {
            var poseOrigin = ReplayPoseOrigin;
            if (ReplayerCore.parent != poseOrigin)
                ReplayerCore.SetParent(poseOrigin, false);
            ApplyOffsets();
        }

        private void OnEnable() {
            ApplyOffsets();
        }

        private void ApplyOffsets() {
            if (InputUtils.UsesFPFC) return;
            ReplayerCenterAdjust.localPosition = _posOffset;
            ReplayerCenterAdjust.localRotation = _rotOffset;
        }
    }
}
