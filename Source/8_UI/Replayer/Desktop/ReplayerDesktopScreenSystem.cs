using System.Collections;
using BeatLeader.Utils;
using UnityEngine;
using UnityEngine.UI;
using Screen = HMUI.Screen;

namespace BeatLeader.UI.Replayer.Desktop {
    internal class ReplayerDesktopScreenSystem : MonoBehaviour {
        private static readonly Vector2 ReferenceCanvasSize = new(384f, 240f);

        internal static float GetViewportScale(Vector2 resolution) {
            return Mathf.Min(resolution.x / ReferenceCanvasSize.x, resolution.y / ReferenceCanvasSize.y);
        }

        #region Camera

        public void SetRenderCamera(Camera camera) {
            _screenCanvas.worldCamera = camera;
            _screenCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            _screenCanvas.sortingOrder = 1000;
        }

        public void SetOverlayMode() {
            _screenCanvas.worldCamera = null;
            _screenCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _screenCanvas.sortingOrder = 1000;
            _screenCanvas.transform.SetParent(null, false);
        }

        #endregion

        #region Setup

        public float ScaleFactor {
            get => _screenCanvas.scaleFactor;
            set => _screenCanvas.scaleFactor = value;
        }

        public Screen Screen { get; private set; } = null!;

        private Canvas _screenCanvas = null!;
        private CanvasGroup _canvasGroup = null!;

        public void SetUIEnabled(bool enabled) {
            if (_screenCanvas.transform.parent == null) {
                _screenCanvas.gameObject.SetActive(enabled);
            } else {
                gameObject.SetActive(enabled);
            }
        }

        public void ShowImmediate() {
            StopAllCoroutines();
            _canvasGroup.alpha = 1f;
        }
        
        private void Awake() {
            CreateViewController();
            gameObject.layer = 5;
            _canvasGroup.alpha = 0;
        }

        private void Start() {
            StartCoroutine(FadeAnimationCoroutine(0f, 1f));
        }

        private void OnDestroy() {
            if (_screenCanvas != null && _screenCanvas.transform.parent == null) {
                Destroy(_screenCanvas.gameObject);
            }
        }

        private void CreateViewController() {
            var go = gameObject.CreateChild("Screen");
            go.layer = 5;

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            
            _screenCanvas = go.AddComponent<Canvas>();
            _screenCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            
            _screenCanvas.scaleFactor = GetViewportScale(new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height));
            _screenCanvas.planeDistance = 0.1f;
            _canvasGroup = go.AddComponent<CanvasGroup>();

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceCanvasSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.dynamicPixelsPerUnit = 3.44f;
            scaler.referencePixelsPerUnit = 10;
            go.AddComponent<GraphicRaycaster>();

            Screen = go.AddComponent<Screen>();
        }

        #endregion

        #region Animation

        private float _animationTime = 0.4f;
        private float _animationFramerate = 120f;

        private IEnumerator FadeAnimationCoroutine(float startValue, float endValue) {
            var totalFrames = _animationTime * _animationFramerate;
            var timePerFrame = _animationTime / _animationFramerate;
            var delta = endValue - startValue;
            var sum = delta / totalFrames;

            for (var i = 0; i < totalFrames; i++) {
                yield return new WaitForSeconds(timePerFrame);
                _canvasGroup.alpha += sum;
            }

            _canvasGroup.alpha = endValue;
        }

        #endregion
    }
}
