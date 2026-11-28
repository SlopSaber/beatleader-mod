#if LEGATO_BEFORE_MULTIPLAYER
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BeatLeader.Models;
using Reactive;
using Reactive.BeatSaber.Components;
using Reactive.Components;
using Reactive.Yoga;
using TMPro;
using UnityEngine;
using Zenject;

namespace BeatLeader.UI.Hub {
    internal sealed class LevelSelectionViewController : BeatLeaderViewBase {
        public sealed class SongCell : TableCell<BeatmapLevel> {
            private BsPrimaryButton _button = null!;

            protected override void OnInit(BeatmapLevel level) {
                _button.Text = level.songName;
            }

            protected override GameObject Construct() {
                return new BsPrimaryButton {
                    Skew = UIStyle.Skew,
                    OnClick = () => SelectSelf(true)
                }.WithSizeDelta(0f, 8f).Bind(ref _button).Use();
            }
        }

        [Inject] private readonly BeatmapLevelsModel _levelsModel = null!;

        public bool allowDifficultySelection = true;
        public event Action<BeatmapLevelWithKey>? BeatmapSelectedEvent;

        private BeatmapLevel[] _levels = Array.Empty<BeatmapLevel>();
        private CancellationTokenSource? _selectionLoad;
        private BeatmapLevel? _selectedLevel;
        private BeatmapKey[] _keys = Array.Empty<BeatmapKey>();
        private Table<BeatmapLevel, SongCell> _songs = null!;
        private InputField _search = null!;
        private Label _status = null!;
        private TextDropdown<BeatmapKey> _difficulties = null!;
        private BsPrimaryButton _selectButton = null!;

#if BEAT_SABER_1_11_1
        private GameObject? _content;
#else
        private void Awake() => BuildView();
#endif

        private GameObject BuildView() {
            return new Layout {
                Children = {
                    new InputField {
                        Placeholder = "Search songs",
                        Icon = GameResources.Sprites.SearchIcon,
                        Keyboard = new KeyboardModal<Keyboard, InputField> { Offset = new(0f, 28f) }
                    }.AsFlexItem(size: new() { y = 7f })
                        .Bind(ref _search)
                        .WithListener(field => field.Text, _ => RefreshSongs()),
                    new Table<BeatmapLevel, SongCell> {
                        EmptyText = "No songs found",
                        Scrollbar = new Scrollbar()
                    }.AsFlexItem(flexGrow: 1f)
                        .Bind(ref _songs)
                        .WithListener(table => table.SelectedIndexes, HandleSongSelected),
                    new Label {
                        Overflow = TextOverflowModes.Ellipsis
                    }.AsFlexItem(size: new() { y = 6f }).Bind(ref _status),
                    new Layout {
                        Children = {
                            new TextDropdown<BeatmapKey>().AsFlexItem(flexGrow: 1f).Bind(ref _difficulties),
                            new BsPrimaryButton {
                                Text = "SELECT",
                                Interactable = false,
                                OnClick = ConfirmSelection
                            }.AsFlexItem(size: new() { x = 24f }).Bind(ref _selectButton)
                        }
                    }.AsFlexGroup(justifyContent: Justify.Center, gap: 2f).AsFlexItem(size: new() { y = 8f })
                }
            }.AsFlexGroup(direction: FlexDirection.Column, gap: 2f, padding: 3f)
                .WithRectExpand()
                .Use(transform);
        }

        public override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling) {
            base.DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling);
#if BEAT_SABER_1_11_1
            _content ??= BuildView();
            _content.SetActive(true);
#endif
            _levels = (_levelsModel.allLoadedBeatmapLevelPackCollection?.beatmapLevelPacks ?? Array.Empty<IBeatmapLevelPack>())
                .SelectMany(pack => pack.beatmapLevelCollection.beatmapLevels)
                .GroupBy(level => level.levelID)
                .Select(group => group.First())
                .OrderBy(level => level.songName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            _difficulties.Enabled = allowDifficultySelection;
            ResetSelection();
            RefreshSongs();
        }

        public override void DidDeactivate(bool removedFromHierarchy, bool screenSystemDisabling) {
            _selectionLoad?.Cancel();
            base.DidDeactivate(removedFromHierarchy, screenSystemDisabling);
#if BEAT_SABER_1_11_1
            if (_content != null) {
                _content.SetActive(false);
            }
#endif
        }

        private void RefreshSongs() {
            if (_songs == null || _search == null) return;
            string query = _search.Text.Trim();
            _songs.Items.Clear();
            foreach (var level in _levels) {
                if (Matches(level.songName, query) || Matches(level.songAuthorName, query) || Matches(level.levelAuthorName, query)) {
                    _songs.Items.Add(level);
                }
            }
            _songs.Refresh();
        }

        private static bool Matches(string? text, string query) =>
            query.Length == 0 || text?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private void ResetSelection() {
            _selectedLevel = null;
            _keys = Array.Empty<BeatmapKey>();
            _difficulties.Items.Clear();
            _difficulties.Interactable = false;
            _selectButton.Interactable = false;
            _status.Text = "Choose a song";
        }

        private async void HandleSongSelected(IReadOnlyCollection<int> indices) {
            if (indices.Count == 0) return;
            var level = _songs.FilteredItems[indices.First()];
            _selectionLoad?.Cancel();
            ResetSelection();
            _status.Text = $"Loading {level.songName}…";
            var request = new CancellationTokenSource();
            _selectionLoad = request;
            try {
                var loaded = await Legato.Beatmaps.NativeLevelAccess.Load(_levelsModel, level.levelID, request.Token);
                request.Token.ThrowIfCancellationRequested();
                _keys = Legato.Beatmaps.NativeLevelAccess.LoadedKeys(loaded).ToArray();
                if (_keys.Length == 0) {
                    _status.Text = "No difficulties available";
                    return;
                }
                _selectedLevel = loaded;
                _status.Text = loaded.songName;
                if (allowDifficultySelection) {
                    foreach (var key in _keys) {
                        _difficulties.Items.Add(key, $"{key.parentDifficultyBeatmapSet.beatmapCharacteristic.serializedName} · {key.difficulty}");
                    }
                    _difficulties.Select(_keys[0]);
                    _difficulties.Interactable = true;
                }
                _selectButton.Interactable = true;
            } catch (OperationCanceledException) {
            } catch (Exception ex) {
                if (request.IsCancellationRequested) return;
                _status.Text = $"Could not load {level.songName}";
                Plugin.Log.Warn(ex.Message);
            } finally {
                if (_selectionLoad == request) _selectionLoad = null;
                request.Dispose();
            }
        }

        private void ConfirmSelection() {
            if (_selectedLevel == null || _keys.Length == 0) return;
            var key = allowDifficultySelection ? _difficulties.SelectedKey : _keys[0];
            BeatmapSelectedEvent?.Invoke(new BeatmapLevelWithKey(_selectedLevel, key));
        }
    }
}
#endif
