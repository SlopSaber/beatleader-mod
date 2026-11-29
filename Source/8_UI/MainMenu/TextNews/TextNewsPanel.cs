using BeatLeader.API;
using System.Threading.Tasks;
using BeatLeader.Models;
using BeatLeader.Utils;
using Reactive;
using Reactive.BeatSaber.Components;
using UnityEngine;
using Reactive.Yoga;

namespace BeatLeader.UI.MainMenu {
    internal class TextNewsPanel : ReactiveComponent {
        #region Request

        protected override void OnInitialize() => LoadNews().RunCatching();

        private async Task LoadNews() {
            var response = await NewsRequest.Fetch().Join();
            if (!IsDestroyed) {
                _newsPanel.UpdateFromRequest(response.RequestState, response.Result?.data);
            }
        }

        #endregion

        #region Construct

        private NewsPanel<NewsPost, TextNewsPostPanel> _newsPanel = null!;

        protected override GameObject Construct() {
            return new Background {
                    Children = {
                        new NewsPanel<NewsPost, TextNewsPostPanel> {
                                EmptyMessage = "There is no news"
                            }
                            .AsFlexGroup(gap: 2f, constrainVertical: false)
                            .AsFlexItem(flexGrow: 1f)
                            .Bind(ref _newsPanel)
                    }
                }
                .AsFlexGroup(
                    padding: 1f,
                    justifyContent: Justify.Center
                )
                .AsBackground(
                    color: Color.black.ColorWithAlpha(0.33f),
                    pixelsPerUnit: 7f
                )
                .AsFlexItem(size: new() { x = 60, y = 70 })
                .Use();
        }

        #endregion
    }
}
