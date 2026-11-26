using BeatLeader.Models;
using IPA.Utilities;
using System;
using System.Collections.Generic;
using BeatLeader.Models.AbstractReplay;
using BeatLeader.Utils;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer.Emulation {
    internal class VirtualPlayersManager : MonoBehaviour, IVirtualPlayersManager {
        #region Injection

        [Inject] private readonly IVirtualPlayerBodySpawner _bodySpawner = null!;
#if LEGATO_BEFORE_MULTIPLAYER
        [Inject] private readonly PlayerController _playerController = null!;
        [Inject] private readonly ReplayerExtraObjectsProvider _extraObjects = null!;
#else
        [Inject] private readonly PlayerTransforms _playerTransforms = null!;
#endif
        [Inject] private readonly VirtualPlayer.Pool _virtualPlayersPool = null!;
        [Inject] private readonly ReplayLaunchData _launchData = null!;

        #endregion

        #region VirtualPlayersManager

        public IReadOnlyList<IVirtualPlayer> Players => _virtualPlayers;
        public IVirtualPlayer PrimaryPlayer { get; private set; } = null!;

        public event Action<IVirtualPlayer>? PrimaryPlayerWasChangedEvent;

        public void SetPrimaryPlayer(IVirtualPlayer player) {
            if (!_virtualPlayers.Contains(player)) {
                return;
            }

            var newPlayer = (VirtualPlayer)player;
            var prevPlayer = (VirtualPlayer)PrimaryPlayer;

            _bodySpawner.DespawnBody(newPlayer.Body);
            _bodySpawner.DespawnBody(prevPlayer.Body);

            PrimaryPlayer = newPlayer;

            newPlayer.LateInit(_bodySpawner.SpawnBody(newPlayer));
            prevPlayer.LateInit(_bodySpawner.SpawnBody(prevPlayer));
            
            prevPlayer.RemoveListener(_poseApplicator);
            newPlayer.AddListener(_poseApplicator);

            PrimaryPlayerWasChangedEvent?.Invoke(player);
        }

        #endregion

        #region Setup

        private void Awake() {
            LoadDummyControllers();

            var first = true;
            foreach (var replay in _launchData.Replays) {
                Spawn(replay, first);

                first = false;
            }
        }

#if LEGATO_BEFORE_MULTIPLAYER
        private void OnDestroy() {
            _poseApplicator?.Restore();
        }
#endif

        #endregion

        #region Spawn & Despawn

        private readonly List<IVirtualPlayer> _virtualPlayers = new();

        private void Spawn(IReplay replay, bool setPrimary) {
            var virtualPlayer = _virtualPlayersPool.Spawn();
            virtualPlayer.Init(replay);

            if (setPrimary) {
                PrimaryPlayer = virtualPlayer;
                virtualPlayer.AddListener(_poseApplicator);
            }

            var body = _bodySpawner.SpawnBody(virtualPlayer);
            virtualPlayer.LateInit(body);

            _virtualPlayers.Add(virtualPlayer);
        }

        private void Despawn(VirtualPlayer player) {
            _bodySpawner.DespawnBody(player.Body);
            _virtualPlayersPool.Despawn(player);
            _virtualPlayers.Remove(player);
        }

        #endregion

        #region Dummies

        private class PoseApplicator : IVirtualPlayerPoseReceiver {
#if LEGATO_BEFORE_MULTIPLAYER
            private readonly PlayerController _player;
            private readonly ReplayerExtraObjectsProvider _extraObjects;
            private readonly bool _wasOverridden;
            private readonly Vector3 _originalHeadPosition;
            private readonly Quaternion _originalHeadRotation;

            public PoseApplicator(PlayerController player, ReplayerExtraObjectsProvider extraObjects) {
                _player = player;
                _extraObjects = extraObjects;
                _wasOverridden = player._overrideHeadPos;
                _originalHeadPosition = player.headPos;
                _originalHeadRotation = player.headRot;
            }

            public void ApplyPose(Pose headPose, Pose leftHandPose, Pose rightHandPose) =>
                Legato.XR.ManualVrControl.ApplyReplayHead(_player, _extraObjects.ReplayPoseOrigin, headPose);

            public void Restore() {
                if (_player == null) return;
                if (_wasOverridden) {
                    _player.OverrideHeadPos(_originalHeadPosition);
                    _player._headRot = _originalHeadRotation;
                }
                _player._overrideHeadPos = _wasOverridden;
            }
#else
            private readonly Transform _head;
            private readonly Transform _leftHand;
            private readonly Transform _rightHand;

            public PoseApplicator(PlayerTransforms transforms) {
                _head = transforms._headTransform;
                _leftHand = transforms._leftHandTransform;
                _rightHand = transforms._rightHandTransform;
            }

            public void ApplyPose(Pose headPose, Pose leftHandPose, Pose rightHandPose) {
                _head.SetLocalPose(headPose);
                _leftHand.SetLocalPose(leftHandPose);
                _rightHand.SetLocalPose(rightHandPose);
            }
#endif
        }

        private PoseApplicator _poseApplicator = null!;

        private void LoadDummyControllers() {
#if LEGATO_BEFORE_MULTIPLAYER
            _poseApplicator = new(_playerController, _extraObjects);
#else
            _playerTransforms._headTransform = CreateDummyController();
            _playerTransforms._leftHandTransform = CreateDummyController();
            _playerTransforms._rightHandTransform = CreateDummyController();

            _poseApplicator = new(_playerTransforms);
#endif
        }

#if !LEGATO_BEFORE_MULTIPLAYER
        private static Transform CreateDummyController() {
            var go = new GameObject("DummyController");
            go.AddComponent<VRController>().enabled = false;
            return go.transform;
        }
#endif

        #endregion
    }
}
