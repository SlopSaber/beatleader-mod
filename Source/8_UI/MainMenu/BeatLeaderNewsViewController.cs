using System.Threading.Tasks;
using BeatLeader.API;
using BeatLeader.Models;
using BeatLeader.Utils;
using HMUI;
using Reactive;
using UnityEngine;

namespace BeatLeader.UI.MainMenu {
    internal class BeatLeaderNewsViewController : BeatLeaderViewBase {
        #region Setup

        private NewsViewPanel _newsPanel = null!;

        private void Awake() {
            _newsPanel = new NewsViewPanel();
            _newsPanel.Use(transform);

            LoadPlatformEvents().RunCatching();
#pragma warning disable CS0618 // Type or member is obsolete
            UploadReplayRequest.StateChangedEvent += HandleUploadStateChanged;
#pragma warning restore CS0618 // Type or member is obsolete

            UpdateScreen();
        }

        public override void OnDestroy() {
            base.OnDestroy();
#pragma warning disable CS0618 // Type or member is obsolete
            UploadReplayRequest.StateChangedEvent -= HandleUploadStateChanged;
#pragma warning restore CS0618 // Type or member is obsolete
        }

        private void HandleUploadStateChanged(WebRequests.IWebRequest<ScoreUploadResponse> instance, WebRequests.RequestState state, string? failReason) {
            if (state == WebRequests.RequestState.Finished) _newsPanel.RefreshDanceEvent();
        }

        private void OnEnable() {
            UpdateScreen();
        }

#if !BEAT_SABER_1_11_1
        private void OnDisable() {
            RevertScreenChanges();
        }
#endif

        public override void DidDeactivate(bool removedFromHierarchy, bool screenSystemDisabling) {
#pragma warning disable CS0618 // Type or member is obsolete
            ReeModalSystem.CloseAll();
#pragma warning restore CS0618 // Type or member is obsolete
            gameObject.SetActive(false);
        }

        public override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling) {
            if (addedToHierarchy) {
                UpdateScreen();
            }
            if (!firstActivation) {
                _newsPanel.RefreshDanceEvent();
            }
        }

        #endregion

        #region Data

        public INotifyValueChanged<PlatformEventStatus?> HappeningEvent => _newsPanel.HappeningEvent;
        
        public void RefreshEventsCache() {
            _newsPanel.RefreshEventsCache();
        }
        
        private async Task LoadPlatformEvents() {
            var events = await PlatformEventsRequest.Send().Join();
            var eventsList = events.Result?.data;

            _newsPanel.SetEvents(events.RequestState, eventsList);
        }

        #endregion

        #region Screen Changes

#if !BEAT_SABER_1_11_1
        private static Vector2 TargetScreenSize => new Vector2(186, 80);

        private RectTransform _screenTransform = null!;
        private Vector2 _originalScreenSize;
        private bool _initialized;

        private bool LazyInitializeScreen() {
            if (_initialized) return true;
            if (screen == null) return false;
            _screenTransform = screen.GetComponent<RectTransform>();
            _originalScreenSize = _screenTransform.sizeDelta;
            _initialized = true;
            return true;
        }
#endif

        private void UpdateScreen() {
#if BEAT_SABER_1_11_1
            if (screen == null) return;
            const float padding = 3f;
            var bounds = ((RectTransform)screen.transform).rect;
            if (bounds.width <= padding * 2 || bounds.height <= padding * 2) return;
            float scale = Mathf.Min(
                1f,
                (bounds.width - padding * 2) / NewsViewPanel.NoticeboardWidth,
                (bounds.height - padding * 2) / NewsViewPanel.NoticeboardHeight
            );
            _newsPanel.ContentTransform.localScale = Vector3.one * scale;
#else
            if (!LazyInitializeScreen()) return;
            _screenTransform.sizeDelta = TargetScreenSize;
#endif
        }

#if !BEAT_SABER_1_11_1
        private void RevertScreenChanges() {
            if (!LazyInitializeScreen()) return;
            _screenTransform.sizeDelta = _originalScreenSize;
        }
#endif

        #endregion
    }
}
