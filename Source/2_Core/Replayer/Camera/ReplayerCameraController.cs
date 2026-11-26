using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Zenject;
using BeatLeader.Utils;
using BeatLeader.Models;
#if !LEGATO_BUILT_IN_RENDERING
using UnityEngine.Rendering.Universal;
#endif
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using UnityEngine.SpatialTracking;
#endif

namespace BeatLeader.Replayer {
    public class ReplayerCameraController : MonoBehaviour, ICameraController {
        #region Injection

        [Inject] private readonly IVirtualPlayersManager _playersManager = null!;
        [Inject] private readonly ReplayerExtraObjectsProvider _extraObjects = null!;
        [Inject] private readonly ReplayLaunchData _launchData = null!;
        [Inject] private readonly PlayerDataModel _playerDataModel = null!;
        [Inject] private readonly DiContainer _diContainer = null!;

        #endregion

        #region Impl

        public IReadOnlyList<ICameraView> Views => _views;
        public ICameraView SelectedView => _cameraView ?? throw new InvalidOperationException();

        public Camera Camera { get; private set; } = null!;

        public event Action<ICameraView>? CameraViewChangedEvent;
        public event Action<int>? CameraFovChangedEvent;

        private IVirtualPlayer? _primaryPlayer;

        public void SetFov(int fov) {
            Camera.fieldOfView = fov;
            _launchData.Settings.CameraSettings!.CameraFOV = fov;
            CameraFovChangedEvent?.Invoke(fov);
        }

        #endregion

        #region Views

        private readonly List<ICameraView> _views = new();
        private ICameraView? _cameraView;

        public void SetView(ICameraView view) {
            _cameraView?.OnDisable();
            _cameraView = view;
            _cameraView.OnEnable();
            _launchData.Settings.CameraSettings!.CameraView = view.Name;
            CameraViewChangedEvent?.Invoke(view);
        }

        private void Update() {
            if (_cameraView == null) return;
            var pose = _primaryPlayer?.MovementProcessor.CurrentMovementFrame.headPose ?? Pose.identity;
            pose = SelectedView.ProcessPose(pose);
            _extraObjects.ReplayerCore.SetLocalPose(pose);
        }

        #endregion

        #region Camera Instantiation

#if LEGATO_BEFORE_MULTIPLAYER
        [FirstResource(Name = "SmoothCamera", RequireActiveInHierarchy = true)]
#else
        [FirstResource(ParentName = "LocalPlayerGameCore", RequireActiveInHierarchy = true)]
#endif
        private SmoothCamera _smoothCamera = null!;

#if !LEGATO_BEFORE_MULTIPLAYER
        private readonly MainCamera _fakeCamera = new();
#endif
        private MainCamera _originalCamera = null!;

        private Camera CreateCamera() {
            var camera = Instantiate(_smoothCamera.GetComponent<Camera>(), null, true);
            camera.gameObject.SetActive(false);

            DestroyImmediate(camera.GetComponent<SmoothCameraController>());
            DestroyImmediate(camera.GetComponent<SmoothCamera>());

            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 20000;
            //appending avatar layer
            camera.cullingMask |= 1 << 10;
            camera.gameObject.SetActive(true);
            camera.name = "ReplayerViewCamera";

            if (InputUtils.UsesFPFC) {
                _smoothCamera.gameObject.SetActive(false);
                camera.stereoTargetEye = StereoTargetEyeMask.None;
                camera.fieldOfView = 90;
            } else {
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
                var trackedPoseDriver = camera.gameObject.AddComponent<TrackedPoseDriver>();
                trackedPoseDriver.SetPoseSource(TrackedPoseDriver.DeviceType.GenericXRDevice, TrackedPoseDriver.TrackedPose.Center);
                trackedPoseDriver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
#endif

                camera.stereoTargetEye = StereoTargetEyeMask.Both;
            }

            return camera;
        }

        private void PatchSmoothCamera() {
#if LEGATO_BEFORE_MULTIPLAYER
            _smoothCamera._mainCamera = Camera.gameObject.AddComponent<MainCamera>();
#else
            _fakeCamera._camera = Camera;
            _fakeCamera._transform = Camera.transform;

            _smoothCamera._mainCamera = _fakeCamera;
#endif
            _smoothCamera.gameObject.SetActive(true);
        }

        private void UnpatchSmoothCamera() {
            if (_originalCamera != null && _smoothCamera != null) {
                _smoothCamera._mainCamera = _originalCamera;
            }
        }

        #endregion

        #region Setup

        private void LoadSettings() {
            var cameraSettings = _launchData.Settings.CameraSettings;
            var views = cameraSettings.CameraViews;
           
            foreach (var view in views) {
                _diContainer.Inject(view);
                _views.Add(view);
            }
            if (cameraSettings.CameraView != null) {
                _cameraView = views.FirstOrDefault(x => x.Name == cameraSettings.CameraView);
            }
            if (InputUtils.UsesFPFC) {
                Camera.fieldOfView = _launchData.Settings.CameraSettings!.CameraFOV;
            }
        }

        private void Awake() {
            if (_launchData.DisableBuiltinCamera) {
                // Prevent Start from being called
                enabled = false;
                return;
            }
            
            UnityResourcesHelper.LoadResources(this);

            Camera = CreateCamera();
            Camera.transform.SetParent(transform, false);

            HandlePrimaryPlayerChanged(_playersManager.PrimaryPlayer);
            transform.SetParent(_extraObjects.ReplayerCenterAdjust, false);
            Camera.enabled = true;

            LoadSettings();
            _cameraView ??= _views.FirstOrDefault();
            if (_cameraView != null) SetView(_cameraView);
        }

        private void Start() {
            _playersManager.PrimaryPlayerWasChangedEvent += HandlePrimaryPlayerChanged;

            _originalCamera = _smoothCamera._mainCamera;
            var mainCamera = _originalCamera.GetComponent<Camera>();
            Camera.depthTextureMode = mainCamera.depthTextureMode;
#if !LEGATO_BUILT_IN_RENDERING
            if (mainCamera.TryGetComponent<UniversalAdditionalCameraData>(out var mainCameraData)) {
                Camera.GetUniversalAdditionalCameraData().requiresDepthTexture = mainCameraData.requiresDepthTexture;
            }
#endif
            if (!InputUtils.UsesFPFC) {
                PatchSmoothCamera();
            }

            var playerSettings = _playerDataModel.playerData.playerSpecificSettings;
            var reduceDebris = playerSettings.reduceDebris;
            var mask = Camera.cullingMask;
            mask.SetMaskBit(LayerMasks.noteDebrisLayer, reduceDebris);
            Camera.cullingMask = mask;
        }

        private void OnDestroy() {
            _playersManager.PrimaryPlayerWasChangedEvent -= HandlePrimaryPlayerChanged;
            if (!InputUtils.UsesFPFC) {
                UnpatchSmoothCamera();
            }
        }

        #endregion

        #region Callbacks

        private void HandlePrimaryPlayerChanged(IVirtualPlayer player) {
            _primaryPlayer = player;
        }

        #endregion
    }
}
