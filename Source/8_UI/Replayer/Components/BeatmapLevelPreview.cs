#if LEGATO_BEFORE_MULTIPLAYER
using System;
#endif
using Reactive;
using Reactive.BeatSaber.Components;
using Reactive.Components;
using Reactive.Yoga;
using TMPro;
using UnityEngine;

namespace BeatLeader.UI.Replayer {
    internal class BeatmapLevelPreview : ReactiveComponent {
        #region Construct

        private Image _songPreviewImage = null!;
        private Label _songNameLabel = null!;
        private Label _songAuthorLabel = null!;
#if LEGATO_BEFORE_MULTIPLAYER
        private const float CoverSize = 20f;
        private Sprite? _ownedCover;
        private int _coverRequest;
#endif

        protected override GameObject Construct() {
            static ReactiveComponent CreateLabel(ref Label label) {
                return new Background {
                    Children = {
                        new Label {
                            Overflow = TextOverflowModes.Ellipsis,
                            FontSize = 4f
                        }.AsFlexItem(size: "auto").Bind(ref label)
                    }
                }.AsBackground(
                    material: BundleLoader.Materials.tintedBlurredBackgroundMaterial,
                    pixelsPerUnit: 12f
                ).AsFlexGroup(
                    padding: new() { left = 1f, right = 1f },
                    gap: new() { x = 1f },
                    overflow: Overflow.Hidden
                ).AsFlexItem(
                    size: "auto",
                    maxSize: "100%"
                );
            }

            static ReactiveComponent CreateRail(ILayoutItem child) {
                return new Layout {
                    Children = {
                        child
                    }
                }.AsFlexGroup(
                    justifyContent: Justify.FlexStart,
                    gap: new() { x = 0.5f }
                ).AsFlexItem();
            }

            return new Layout {
                Children = {
                    //song image
#if LEGATO_BEFORE_MULTIPLAYER
                    new Image {
                        Sprite = BundleLoader.UnknownIcon,
                        Material = GameResources.UINoGlowMaterial,
                        PreserveAspect = true
                    }.AsFlexItem(size: CoverSize, aspectRatio: 1f).Bind(ref _songPreviewImage),
#else
                    new Image {
                        Material = BundleLoader.RoundTextureMaterial
                    }.AsFlexItem(aspectRatio: 1f).Bind(ref _songPreviewImage),
#endif
                    //labels
                    new Layout {
                        Children = {
                            //song name
                            CreateRail(
                                CreateLabel(ref _songNameLabel)
                            ),
                            //song author
                            CreateRail(
                                CreateLabel(ref _songAuthorLabel)
                            )
                        }
                    }.AsFlexGroup(
                        direction: FlexDirection.Column,
                        justifyContent: Justify.Center,
                        alignItems: Align.FlexStart,
                        gap: new() { y = 1f }
                    ).AsFlexItem(flexGrow: 1f)
                }
            }.AsFlexGroup(
                padding: new() {
                    top = 2f,
                    bottom = 2f,
                    left = 1.5f, 
                    right = 1.5f
                },
                gap: 2f
            ).Use();
        }

        #endregion

        #region Setup

        public void SetBeatmapLevel(BeatmapLevel level) {
            _songNameLabel.Text = level.songName;
            if (Legato.Beatmaps.NativeLevelAccess.Mappers(level) is { Length: > 0 }) {
                _songAuthorLabel.Text = string.Join(", ", Legato.Beatmaps.NativeLevelAccess.Mappers(level));
            }
            LoadAndAssignImage(level);
        }

        private async void LoadAndAssignImage(BeatmapLevel level) {
#if LEGATO_BEFORE_MULTIPLAYER
            var request = ++_coverRequest;
            _songPreviewImage.Sprite = BundleLoader.UnknownIcon;
            UnityEngine.Object.Destroy(_ownedCover);
            _ownedCover = null;

            try {
                var cover = await Legato.Beatmaps.LevelCover.Load(level);
                if (request != _coverRequest || Content == null) {
                    UnityEngine.Object.Destroy(cover);
                    return;
                }

                if (cover != null) {
                    _ownedCover = cover;
                    _songPreviewImage.Sprite = cover;
                }
            } catch (Exception exception) {
                if (request == _coverRequest && Content != null) {
                    Plugin.Log.Warn($"Failed to load replay cover for {level.songName}: {exception.Message}");
                }
            }
#else
            _songPreviewImage.Sprite = await Legato.Beatmaps.LevelCover.Load(level);
#endif
        }

#if LEGATO_BEFORE_MULTIPLAYER
        protected override void OnDestroy() {
            ++_coverRequest;
            UnityEngine.Object.Destroy(_ownedCover);
        }
#endif

        #endregion
    }
}
