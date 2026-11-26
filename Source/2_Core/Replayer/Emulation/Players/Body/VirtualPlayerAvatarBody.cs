using BeatLeader.Models;
using BeatLeader.Utils;
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using BeatSaber.BeatAvatarSDK;
#endif
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer.Emulation {
    internal class VirtualPlayerAvatarBody : IVirtualPlayerBody {
        #region Pool

        public class Pool : MemoryPool<IVirtualPlayer, VirtualPlayerAvatarBody> {
            public override void OnCreated(VirtualPlayerAvatarBody item) {
                item.Initialize();
            }

            public override void Reinitialize(IVirtualPlayer avatarData, VirtualPlayerAvatarBody item) {
                item.RefreshVisuals(avatarData);
            }
        }

        #endregion

        #region Injection

        [Inject] private readonly ZenjectMenuResolver _zenjectMenuResolver = null!;
        [Inject] private readonly ReplayerExtraObjectsProvider _extraObjectsProvider = null!;

        #endregion

        #region Setup

        private BeatAvatarController _avatarController = null!;
        private Transform _headTransform = null!;
        private Transform _leftHandTransform = null!;
        private Transform _rightHandTransform = null!;
        private Transform _bodyTransform = null!;

        private IVirtualPlayer _player = null!;
        private BeatAvatarLoader _beatAvatarLoader = null!;
        private AvatarData? _avatarData;

        private void Initialize() {
            _beatAvatarLoader = _zenjectMenuResolver.Resolve<BeatAvatarLoader>();
            _avatarController = _beatAvatarLoader.CreateGameplayAvatar(_extraObjectsProvider.ReplayPoseOrigin);
            LoadBody();
        }

        private void LoadBody() {
            _headTransform = _avatarController.Head;
            _leftHandTransform = _avatarController.LeftHand;
            _rightHandTransform = _avatarController.RightHand;
            _bodyTransform = _avatarController.Body;
        }

        #endregion

        #region VirtualPlayerBody

        private void RefreshVisuals(IVirtualPlayer player) {
            _player = player;
            _avatarData = _player.Replay.OptionalReplayData?.AvatarData ?? AvatarUtils.DefaultAvatarData;

            _avatarController.SetVisuals(_avatarData);
        }

        public void ApplySettings(BasicBodySettings basicBodySettings) {
            _headTransform.gameObject.SetActive(basicBodySettings.HeadEnabled); 
            _bodyTransform.gameObject.SetActive(basicBodySettings.TorsoEnabled);
            _leftHandTransform.gameObject.SetActive(basicBodySettings.LeftHandEnabled);
            _rightHandTransform.gameObject.SetActive(basicBodySettings.RightHandEnabled);
        }

        public void ApplyPose(Pose headPose, Pose leftHandPose, Pose rightHandPose) {
            _headTransform.SetLocalPose(headPose);
            _leftHandTransform.SetLocalPose(leftHandPose);
            _rightHandTransform.SetLocalPose(rightHandPose);
            _avatarController.UpdateBodyPosition();
        }

        #endregion
    }
}
