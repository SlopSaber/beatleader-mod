using BeatLeader.Utils;
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using BeatSaber.BeatAvatarSDK;
#endif
using UnityEngine;

namespace BeatLeader.Replayer.Emulation {
    public class BeatAvatarController : MonoBehaviour {
#if LEGATO_BEFORE_MULTIPLAYER
        private LegacyBeatAvatarRig _rig = null!;

        internal Transform Head => _rig.Head;
        internal Transform Body => _rig.Body;
        internal Transform LeftHand => _rig.LeftHand;
        internal Transform RightHand => _rig.RightHand;
        internal void UpdateBodyPosition() => _rig.FollowHead();
#else
        public BeatAvatarPoseController PoseController { get; private set; } = null!;

        private BeatAvatarVisualController _visualController = null!;

        internal Transform Head => PoseController._headTransform;
        internal Transform Body => PoseController._bodyTransform;
        internal Transform LeftHand => PoseController._leftHandTransform;
        internal Transform RightHand => PoseController._rightHandTransform;
        internal void UpdateBodyPosition() => PoseController.UpdateBodyPosition();
#endif

        protected virtual void Awake() {
#if LEGATO_BEFORE_MULTIPLAYER
            _rig = new LegacyBeatAvatarRig(transform);
#else
            _visualController = GetComponentInChildren<BeatAvatarVisualController>();
            PoseController = GetComponentInChildren<BeatAvatarPoseController>();
#endif
            SetVisuals(null);
        }

        public virtual void SetVisuals(AvatarData? data, bool animated = false) {
#if LEGATO_BEFORE_MULTIPLAYER
            _rig.ApplyAppearance(data ?? AvatarUtils.DefaultAvatarData);
#else
            _visualController.UpdateAvatarVisual(data ?? AvatarUtils.DefaultAvatarData);
#endif
        }
    }
}
