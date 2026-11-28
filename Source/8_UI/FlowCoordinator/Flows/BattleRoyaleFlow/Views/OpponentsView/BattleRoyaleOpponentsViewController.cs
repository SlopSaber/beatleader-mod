using BeatLeader.UI.Reactive;
using HMUI;
using Reactive;
using Reactive.Components;
using Reactive.Yoga;
using UnityEngine;
using Zenject;

namespace BeatLeader.UI.Hub {
    internal class BattleRoyaleOpponentsViewController : ViewController {
        #region Injection

        [Inject] private readonly IBattleRoyaleHost _battleRoyaleHost = null!;

        #endregion

        #region Construct

        private BattleRoyaleOpponentsList _opponentsList = null!;
        private CanvasGroup _localCanvasGroup = null!;

#if BEAT_SABER_1_11_1
        public override void DidActivate(bool firstActivation, ActivationType activationType) {
            base.DidActivate(firstActivation, activationType);
            if (_localCanvasGroup == null) {
                BuildView();
            }
            _localCanvasGroup.gameObject.SetActive(true);
        }

        public override void DidDeactivate(DeactivationType deactivationType) {
            base.DidDeactivate(deactivationType);
            if (_localCanvasGroup != null) {
                _localCanvasGroup.gameObject.SetActive(false);
            }
        }
#else
        private void Awake() => BuildView();
#endif

        private void BuildView() {
            new Layout {
                Children = {
                    //header
                    new BattleRoyaleViewHeader {
                        Text = "Battle Opponents"
                    },
                    //list
                    new BattleRoyaleOpponentsList()
                        .AsFlexItem(flexGrow: 1f, margin: new() { top = 10f })
                        .Bind(ref _opponentsList)
                }
            }.AsFlexGroup(direction: FlexDirection.Column).WithNativeComponent(out _localCanvasGroup).Use(transform);

            _battleRoyaleHost.ReplayAddedEvent += HandleReplayAdded;
            _battleRoyaleHost.ReplayRemovedEvent += HandleReplayRemoved;
            _opponentsList.Setup(_battleRoyaleHost);

            _alphaAnimator.SetProgress(0f);
            _alphaAnimator.SetTarget(0f);
#if BEAT_SABER_1_11_1
            _replaysCount = _battleRoyaleHost.PendingReplays.Count;
            RefreshVisibility();
#endif
        }

        public override void OnDestroy() {
            base.OnDestroy();
            _opponentsList?.Setup(null);
            _battleRoyaleHost.ReplayAddedEvent -= HandleReplayAdded;
            _battleRoyaleHost.ReplayRemovedEvent -= HandleReplayRemoved;
        }

        #endregion

        #region Animation

        private readonly ValueAnimator _alphaAnimator = new() { LerpCoefficient = 20f };
        private int _replaysCount;
        private bool _isViewPresented;

        private void RefreshVisibility() {
            if (_replaysCount > 0 && !_isViewPresented) {
                PresentView();
            } else if (_replaysCount == 0 && _isViewPresented) {
                DismissView();
            }
        }

        private void PresentView() {
            _alphaAnimator.Push();
            _isViewPresented = true;
        }

        private void DismissView() {
            _alphaAnimator.Pull();
            _isViewPresented = false;
        }

        private void Update() {
#if BEAT_SABER_1_11_1
            if (_localCanvasGroup == null) return;
#endif
            _alphaAnimator.Update();
            _localCanvasGroup.alpha = _alphaAnimator.Progress;
        }

        #endregion

        #region Callbacks

        private void HandleReplayAdded(BattleRoyaleReplay replay, object caller) {
            _replaysCount++;
            RefreshVisibility();
        }

        private void HandleReplayRemoved(BattleRoyaleReplay replay, object caller) {
            _replaysCount--;
            RefreshVisibility();
        }

        #endregion
    }
}
