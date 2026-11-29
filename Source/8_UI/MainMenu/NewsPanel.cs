using System;
using System.Collections;
using System.Collections.Generic;
using BeatLeader.WebRequests;
using Reactive;
using Reactive.BeatSaber.Components;
using Reactive.Components;
using Reactive.Yoga;
using UnityEngine;
using static BeatLeader.WebRequests.RequestState;

namespace BeatLeader.UI.MainMenu {
    internal class NewsPanel<TItem, TCell> : ReactiveComponent, ILayoutDriver where TCell : IListCell<TItem>, IReactiveComponent, new() {
        #region Props

        public string EmptyMessage { get; set; } = "Nothing to show";
        public Action<TCell>? OnCellConstructed { get; set; }

        public void UpdateFromRequest(RequestState state, IReadOnlyList<TItem>? items) {
            _requestState.Value = state;
            var nextItems = items ?? Array.Empty<TItem>();
            if (state is Failed) {
                _message.Text = "<color=#ff8888>Failed to load";
                _message.Enabled = true;
            } else if (state is Finished && nextItems.Count == 0) {
                _message.Text = EmptyMessage;
                _message.Enabled = true;
            } else {
                _message.Enabled = false;
            }
            if (ReferenceEquals(_items, nextItems)) return;

            _items = nextItems;
            _nextRow = 0;
            _replaceRows = true;
            ScheduleRows();
        }

        #endregion

        #region Rows

        private readonly ReactivePool<TCell> _cells = new() { DetachOnDespawn = true };
        private IReadOnlyList<TItem> _items = Array.Empty<TItem>();
        private IEnumerator? _renderRows;
        private int _nextRow;
        private bool _replaceRows;

        protected override void OnEnable() => ScheduleRows();

        protected override void OnDisable() {
            if (_renderRows == null) return;
            StopCoroutine(_renderRows);
            _renderRows = null;
        }

        private void ScheduleRows() {
            if (_renderRows != null || (!_replaceRows && _nextRow == _items.Count) ||
                !ContentTransform.gameObject.activeInHierarchy) return;
            _renderRows = RenderRows();
            StartCoroutine(_renderRows);
        }

        private IEnumerator RenderRows() {
            while (_replaceRows || _nextRow < _items.Count) {
                yield return null;
                if (_replaceRows) {
                    _cells.DespawnAll();
                    _replaceRows = false;
                }
                if (_nextRow >= _items.Count) continue;

                var cell = _cells.Spawn(false);
                cell.Init(_items[_nextRow++]);
                cell.Enabled = true;
                OnCellConstructed?.Invoke(cell);
                _listView.Children.Add(cell);
            }
            _renderRows = null;
        }

        #endregion

        #region Layout Driver

        public ICollection<ILayoutItem> Children => _listView.Children;
        
        public ILayoutController? LayoutController {
            get => _listView.LayoutController;
            set => _listView.LayoutController = value;
        }

        #endregion

        #region Construct

        private ObservableValue<RequestState> _requestState = null!;
        private Label _message = null!;
        private Layout _listView = null!;

        protected override GameObject Construct() {
            _requestState = Remember(Uninitialized);

            var transitionAlpha = RememberAnimated(0f, 200.ms());

            _requestState.ValueChangedEvent += x => {
                transitionAlpha.Value = x is Finished or Failed ? 1f : 0f;
            };

            return new Layout {
                Children = {
                    new Spinner {
                            Image = {
                                RaycastTarget = false
                            }
                        }
                        .Animate(transitionAlpha, (spinner, val) => spinner.Image.Color = Color.white.ColorWithAlpha(1f - val))
                        .AsFlexItem(
                            size: 8f,
                            alignSelf: Align.Center,
                            positionType: PositionType.Absolute
                        ),

                    new Layout {
                            Children = {
                                new Label { RichText = true, Enabled = false }
                                    .Bind(ref _message)
                                    .AsFlexItem(
                                        alignSelf: Align.Center,
                                        positionType: PositionType.Absolute
                                    ),

                                new ScrollArea {
                                        ScrollContent =
                                            new Layout()
                                                .AsFlexGroup(
                                                    direction: FlexDirection.Column,
                                                    constrainVertical: false
                                                )
                                                .Bind(ref _listView),
                                    }
                                    .AsFlexItem(flexGrow: 1)
                                    .Export(out var scrollArea),

                                new Scrollbar()
                                    .AsFlexItem()
                                    .With(x => scrollArea.Scrollbar = x)
                            }
                        }
                        .WithNativeComponent(out CanvasGroup group)
                        .Animate(transitionAlpha, (_, y) => group.alpha = y, applyImmediately: true)
                        .AsFlexItem(flexGrow: 1f)
                        .AsFlexGroup(gap: 1f, justifyContent: Justify.Center)
                }
            }.AsFlexGroup(justifyContent: Justify.Center).Use();
        }

        #endregion
    }
}
