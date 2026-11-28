using HMUI;
using Reactive;
using Reactive.BeatSaber.Components;
using Reactive.Components;
using Reactive.Yoga;
using UnityEngine;
using Zenject;

namespace BeatLeader.UI.Hub {
    internal class BattleRoyaleBattleSetupViewController : ViewController {
        #region Injection

        [Inject] private readonly IBattleRoyaleHost _battleRoyaleHost = null!;

        #endregion

        #region Setup

#if BEAT_SABER_1_11_1
        private GameObject? _content;

        public override void DidActivate(bool firstActivation, ActivationType activationType) {
            base.DidActivate(firstActivation, activationType);
            _content ??= BuildView();
            _content.SetActive(true);
        }

        public override void DidDeactivate(DeactivationType deactivationType) {
            base.DidDeactivate(deactivationType);
            if (_content != null) {
                _content.SetActive(false);
            }
        }
#else
        private void Awake() => BuildView();
#endif

        private GameObject BuildView() {
            return new Layout {
                Children = {
                    //header
                    new BattleRoyaleViewHeader {
                        Text = "Battle Setup"
                    },
                    //info
                    new Label {
                        Text = "Unfortunately Monke didn't know what to put in this section. " +
                            "If you think that you do, you can tell us about it on our Discord!",
                        EnableWrapping = true
                    }.AsFlexItem()
                }
            }.AsFlexGroup(
                direction: FlexDirection.Column,
                justifyContent: Justify.SpaceAround
            )
#if BEAT_SABER_1_11_1
                .WithRectExpand()
#endif
                .Use(transform);
        }

        #endregion
    }
}
