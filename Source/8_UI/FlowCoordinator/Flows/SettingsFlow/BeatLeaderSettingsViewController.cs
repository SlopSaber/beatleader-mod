using HMUI;
using Reactive;
using Reactive.BeatSaber.Components;
using Reactive.Components;
using Reactive.Yoga;
using TMPro;
using Zenject;

namespace BeatLeader.UI.Hub {
    internal class BeatLeaderSettingsViewController : BeatLeaderViewBase {
        #region Injection

        [Inject] private readonly MenuTransitionsHelper _menuTransitionsHelper = null!;
        [Inject] private readonly BeatLeaderHubTheme _hubTheme = null!;

        private BeatLeaderSettingsView _settingsView;

        #endregion

        #region Construct

#if BEAT_SABER_1_11_1
        public override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling) {
            if (firstActivation) {
                CreateSettingsView();
            } else {
                _settingsView.Enabled = true;
            }
        }

        public override void DidDeactivate(bool removedFromHierarchy, bool screenSystemDisabling) {
            _settingsView.Enabled = false;
        }
#else
        private void Awake() => CreateSettingsView();
#endif

        private void CreateSettingsView() {
            _settingsView = new BeatLeaderSettingsView();
            _settingsView.Use(transform);
            _settingsView.Setup(_hubTheme, _menuTransitionsHelper);
        }

        #endregion
    }
}
