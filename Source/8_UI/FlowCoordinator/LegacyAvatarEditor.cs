#if LEGATO_BEFORE_MULTIPLAYER
using System;
using System.Collections.Generic;
using System.ComponentModel;
using BeatLeader.Models;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components.Settings;
using HMUI;
using UnityEngine;

namespace BeatLeader.UI.Hub {
    internal sealed class LegacyAvatarEditorFlowCoordinator : BeatLeaderFlowBase {
        private LegacyAvatarEditorViewController? _view;

        internal void Setup(AvatarData current, Action<AvatarData> preview, Action<AvatarData?> finish) {
            _view ??= BeatSaberUI.CreateViewController<LegacyAvatarEditorViewController>();
            _view.Setup(current, preview, finish);
        }

        public override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling) {
            if (!firstActivation) return;
            SetTitle("Edit Avatar");
            showBackButton = true;
            ProvideInitialViewControllers(_view);
        }

        public override void BackButtonWasPressed(ViewController topController) => _view?.Cancel();
    }

    internal sealed class LegacyAvatarEditorViewController : BeatLeaderViewBase, INotifyPropertyChanged {
        private const string LayoutResource = "BeatLeader._9_Resources.BSML.Hub.LegacyAvatarEditor.bsml";

        private AvatarData _draft = null!;
        private Action<AvatarData>? _preview;
        private Action<AvatarData?>? _finish;

        public event PropertyChangedEventHandler? PropertyChanged;

        [UIValue("parts")]
        private readonly List<object> _parts = new() { "Headwear", "Glasses", "Eyes", "Facial hair", "Mouth", "Hands", "Clothes" };

        [UIComponent("primary")]
        private ColorSetting? _primary;
        [UIComponent("secondary")]
        private ColorSetting? _secondary;
        [UIComponent("detail")]
        private ColorSetting? _detail;

        private string _part = "Headwear";

        [UIValue("selected-part")]
        private string Part {
            get => _part;
            set {
                if (_part == value) return;
                _part = value;
                RefreshPartFields();
            }
        }

        private AvatarPartSettings CurrentPart => _part switch {
            "Glasses" => _draft.glasses,
            "Eyes" => _draft.eyes,
            "Facial hair" => _draft.facialHair,
            "Mouth" => _draft.mouth,
            "Hands" => _draft.hands,
            "Clothes" => _draft.clothes,
            _ => _draft.headTop
        };

        [UIValue("model-id")]
        private string ModelId {
            get => CurrentPart.modelId ?? "";
            set {
                CurrentPart.modelId = value;
                _preview?.Invoke(_draft);
            }
        }

        [UIValue("skin-id")]
        private string SkinId {
            get => _draft.skinColorId ?? "";
            set {
                _draft.skinColorId = value;
                _preview?.Invoke(_draft);
            }
        }

        [UIValue("primary-color")]
        private Color PrimaryColor {
            get => ReadColor(CurrentPart.primaryColor);
            set {
                CurrentPart.primaryColor = value;
                _preview?.Invoke(_draft);
            }
        }

        [UIValue("secondary-color")]
        private Color SecondaryColor {
            get => ReadColor(CurrentPart.secondaryColor);
            set {
                CurrentPart.secondaryColor = value;
                _preview?.Invoke(_draft);
            }
        }

        [UIValue("detail-color")]
        private Color DetailColor {
            get => ReadColor(CurrentPart.detailColor);
            set {
                CurrentPart.detailColor = value;
                _preview?.Invoke(_draft);
            }
        }

        internal void Setup(AvatarData current, Action<AvatarData> preview, Action<AvatarData?> finish) {
            _draft = current.ToAvatarData();
            _preview = preview;
            _finish = finish;
            RefreshPartFields();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SkinId)));
        }

        public override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling) {
            if (!firstActivation) return;
            var markup = BeatSaberMarkupLanguage.Utilities.GetResourceContent(typeof(LegacyAvatarEditorViewController).Assembly, LayoutResource);
            BSMLParser.Instance.Parse(markup, gameObject, this);
            RefreshPartFields();
        }

        private static Color ReadColor(SerializableColor stored) => stored.a > 0f ? (Color)stored : Color.white;

        private void RefreshPartFields() {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ModelId)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PrimaryColor)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SecondaryColor)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DetailColor)));
            if (_primary != null) _primary.Interactable = _part is not ("Eyes" or "Mouth");
            if (_secondary != null) _secondary.Interactable = _part is "Headwear" or "Clothes";
            if (_detail != null) _detail.Interactable = _part == "Clothes";
        }

        [UIAction("save")]
        private void Save() => Finish(_draft);

        [UIAction("cancel")]
        internal void Cancel() => Finish(null);

        private void Finish(AvatarData? result) {
            var finish = _finish;
            _finish = null;
            _preview = null;
            finish?.Invoke(result);
        }
    }
}
#endif
