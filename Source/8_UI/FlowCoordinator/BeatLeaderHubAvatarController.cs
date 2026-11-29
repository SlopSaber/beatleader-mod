using System.Threading;
using System.Collections;
using System.Threading.Tasks;
using BeatLeader.API;
using BeatLeader.DataManager;
using BeatLeader.Models;
using BeatLeader.Replayer.Emulation;
using BeatLeader.Utils;
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using BeatSaber.AvatarCore;
#endif
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using BeatSaber.BeatAvatarAdapter.AvatarEditor;
#endif
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using BeatSaber.BeatAvatarSDK;
#endif
#if LEGATO_BEFORE_MULTIPLAYER
using BeatSaberMarkupLanguage;
#endif
using HMUI;
using IPA.Utilities;
using Reactive.BeatSaber;
using UnityEngine;
using Zenject;

namespace BeatLeader.UI.Hub {
    internal class BeatLeaderHubAvatarController : MonoBehaviour {
        #region Injection

        [Inject] private readonly HierarchyManager _hierarchyManager = null!;
        [Inject] private readonly BeatLeaderHubFlowCoordinator _hubFlowCoordinator = null!;
        [Inject] private readonly BeatAvatarLoader _beatAvatarLoader = null!;
        [Inject] private readonly BeatLeaderHubTheme _hubTheme = null!;
#if !LEGATO_BEFORE_MULTIPLAYER
        [Inject] private readonly DiContainer _container = null!;
#endif

        #endregion

        #region Setup

#if LEGATO_BEFORE_MULTIPLAYER
        private LegacyAvatarEditorFlowCoordinator _editAvatarFlowCoordinator = null!;
        private bool _editingAvatar;
#else
        private BeatAvatarEditorFlowCoordinator _editAvatarFlowCoordinator = null!;
        private BeatAvatarEditorViewController _editAvatarViewController = null!;
#endif

        private EditAvatarFloatingButton _editAvatarButton = null!;
        private MenuBeatAvatarController _avatarController = null!;
        private Transform _screenTransform = null!;

        private AvatarData? _avatarData;
        private bool _presented;
        private bool _initializing;

        private void Awake() {
            _hubFlowCoordinator.FlowCoordinatorPresentedEvent += Present;
            _hubFlowCoordinator.FlowCoordinatorDismissedEvent += Dismiss;
        }

        private IEnumerator PrepareOnNextFrame() {
            yield return null;
            if (_presented) {
                InitializeAvatar().RunCatching();
            } else {
                _initializing = false;
            }
        }

        private async Task InitializeAvatar() {
            try {
                if (_editAvatarFlowCoordinator == null) {
#if LEGATO_BEFORE_MULTIPLAYER
                    _editAvatarFlowCoordinator = BeatSaberUI.CreateFlowCoordinator<LegacyAvatarEditorFlowCoordinator>();
                    _editAvatarFlowCoordinator.transform.SetParent(transform, false);
#else
                    _editAvatarFlowCoordinator = await _beatAvatarLoader.CreateEditorFlowCoordinator();
                    if (this == null) return;
                    SetupEditAvatarFlowCoordinator();
#endif
                }
                _screenTransform = _hierarchyManager.GetComponent<ScreenSystem>().mainScreen.transform;
                if (_editAvatarButton == null) CreateEditButton();
                _avatarController = _beatAvatarLoader.CreateMenuAvatar(transform);
                if (_presented) {
                    ShowPreview();
                } else {
                    _avatarController.Hide();
                }
                await LoadAvatar();
            } finally {
                _initializing = false;
            }
        }

        private void CreateEditButton() {
            _editAvatarButton = new EditAvatarFloatingButton {
                ContentTransform = {
                    localPosition = new(0f, 1f, 0.15f),
                    localEulerAngles = new(0f, 180f, 0f),
                    localScale = 0.02f * Vector3.one
                },
                Interactable = false,
                Enabled = false,
                OnClick = PresentEditFlowCoordinator
            };
            _editAvatarButton.Setup(_hubTheme.MenuButtonsTheme);
            _editAvatarButton.Use(transform);
        }

        private void OnDestroy() {
            if (_hubFlowCoordinator == null) return;
            _hubFlowCoordinator.FlowCoordinatorPresentedEvent -= Present;
            _hubFlowCoordinator.FlowCoordinatorDismissedEvent -= Dismiss;
        }

        #endregion

        #region Avatar

        private async Task UploadAvatar() {
            _avatarController.SetVisuals(_avatarData);
            _avatarController.SetLoading(true);

            var player = ProfileManager.Profile!;
            var settings = AvatarSettings.FromAvatarData(_avatarData);

            var request = UpdateAvatarRequest.Send(player.id, settings);
            await request.Join();

            if (request.RequestState is WebRequests.RequestState.Failed) {
                await LoadAvatarFromPlayerAsync(player, true);
            }

            //forcing player to update avatar
            await player.GetBeatAvatarAsync(true, CancellationToken.None);
            _avatarController.SetLoading(false);
        }

        private async Task LoadAvatar() {
            _avatarController.SetLoading(true);

            await ProfileManager.WaitUntilProfileLoad();
            if (this == null) return;
            var player = ProfileManager.Profile;

            if (player != null) {
                await LoadAvatarFromPlayerAsync(player, false);
                if (this == null) return;
                _editAvatarButton.Interactable = true;
            }

            _avatarController.SetLoading(false);
        }

        private async Task LoadAvatarFromPlayerAsync(IPlayer player, bool bypassCache) {
            _avatarData = await player.GetBeatAvatarAsync(bypassCache, CancellationToken.None);
            if (this == null) return;
            _avatarController.SetVisuals(_avatarData, true);
        }

        #endregion

        #region Present & Dismiss

        private void Present() {
            _presented = true;
            if (_avatarController != null) {
                ShowPreview();
            } else if (!_initializing) {
                _initializing = true;
                StartCoroutine(PrepareOnNextFrame());
            }
        }

        private void ShowPreview() {
            _avatarController.Present();
            var screenPos = _screenTransform.position;
            transform.position = new Vector3(screenPos.x - 2f, 0f, screenPos.z - 1f);
            transform.eulerAngles = new(0f, 135f, 0f);
            _editAvatarButton.Present();
        }

        private void Dismiss() {
            _presented = false;
            if (_avatarController == null) return;
#if LEGATO_BEFORE_MULTIPLAYER
            if (!_editingAvatar) {
                _avatarController.Hide();
            }
#else
            _avatarController.Hide();
#endif
            _editAvatarButton.Hide();
        }

        #endregion

        #region EditAvatarFlowCoordinator

#if LEGATO_BEFORE_MULTIPLAYER
        private void PresentEditFlowCoordinator() {
            if (_editingAvatar) return;
            _editAvatarFlowCoordinator.Setup(
                _avatarData ?? AvatarUtils.DefaultAvatarData,
                data => _avatarController.SetVisuals(data),
                FinishLegacyAvatarEdit);
            _editingAvatar = true;
            _hubFlowCoordinator.PresentFlowCoordinator(_editAvatarFlowCoordinator);
        }

        private void FinishLegacyAvatarEdit(AvatarData? edited) {
            _editingAvatar = false;
            _hubFlowCoordinator.DismissFlowCoordinator(_editAvatarFlowCoordinator);
            if (edited == null) {
                _avatarController.SetVisuals(_avatarData);
                return;
            }
            _avatarData = edited;
            UploadAvatar().RunCatching();
        }
#else
#if BEAT_SABER_1_29_0
        private AvatarDataModel _customAvatarDataModel = null!;
#else
        private readonly AvatarDataModel _customAvatarDataModel = new();
#endif

        private void PresentEditFlowCoordinator() {
#if BEAT_SABER_1_29_0
            _customAvatarDataModel.avatarData = _avatarData;
            _editAvatarFlowCoordinator.Setup(EditAvatarFlowCoordinator.EditAvatarType.Edit);
#else
            _customAvatarDataModel._avatarData = _avatarData;
            _editAvatarFlowCoordinator.Setup(AvatarEditorFlowCoordinator.EditMode.Edit);
#endif
            _hubFlowCoordinator.PresentFlowCoordinator(_editAvatarFlowCoordinator);
        }

        private void SetupEditAvatarFlowCoordinator() {
#if BEAT_SABER_1_29_0
            _customAvatarDataModel = _editAvatarFlowCoordinator._avatarDataModel;
            _editAvatarViewController = _editAvatarFlowCoordinator._editAvatarViewController;
#else
            _editAvatarViewController = _editAvatarFlowCoordinator._beatAvatarEditorViewController;
            _container.Inject(_customAvatarDataModel);
#endif
            _editAvatarViewController.SetField("_avatarDataModel", _customAvatarDataModel);
            _editAvatarFlowCoordinator.SetField("_avatarDataModel", _customAvatarDataModel);
#if BEAT_SABER_1_29_0
            _editAvatarViewController.didFinishEvent += HandleFlowCoordinatorEditFinished;
#else
            _editAvatarFlowCoordinator.didFinishEvent += HandleFlowCoordinatorEditFinished;
#endif
        }

        private void HandleFlowCoordinatorEditFinished(
#if BEAT_SABER_1_29_0
            EditAvatarViewController.FinishAction finishAction) {
            if (finishAction is EditAvatarViewController.FinishAction.Apply) {
#else
            AvatarEditorFlowCoordinator _, IAvatarSystemMetadata _1, AvatarEditorFlowCoordinator.FinishAction finishAction) {
            if (finishAction is AvatarEditorFlowCoordinator.FinishAction.Apply) {
#endif
                UploadAvatar().RunCatching();
            }
            _editAvatarFlowCoordinator.DismissSelf();
        }
#endif

        #endregion
    }
}
