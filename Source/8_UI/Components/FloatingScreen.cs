using HMUI;
using Reactive;
using Reactive.BeatSaber;
using UnityEngine;
using VRUIControls;
using Zenject;
using Screen = HMUI.Screen;

namespace BeatLeader.UI {
    internal class FloatingScreen : MonoBehaviour {
        #region Props

        public bool BlockRaycasts {
            get => !_raycaster.enabled;
            set {
                _raycaster.enabled = !value;
                if (_viewControllerRaycaster != null) {
                    _viewControllerRaycaster.enabled = !value;
                }
            }
        }

#if !LEGATO_HMUI_PLAIN_TMP
        public float CurvatureRadius {
            get => _curvedCanvasSettings.radius;
            set => _curvedCanvasSettings.SetRadius(value);
        }
#endif

        public float Alpha {
            get => _canvasGroup.alpha;
            set => _canvasGroup.alpha = value;
        }

        #endregion

        #region Setup

#if !LEGATO_HMUI_PLAIN_TMP
        private CurvedCanvasSettings _curvedCanvasSettings = null!;
#endif
        private VRGraphicRaycaster _raycaster = null!;
        private VRGraphicRaycaster _viewControllerRaycaster = null!;
        private Screen _screen = null!;
        private CanvasGroup _canvasGroup = null!;

        private void Awake() {
            BeatSaberUtils.AddCanvas(gameObject);
            _screen = gameObject.AddComponent<Screen>();
            _canvasGroup = gameObject.GetOrAddComponent<CanvasGroup>();
#if !LEGATO_HMUI_PLAIN_TMP
            _curvedCanvasSettings = gameObject.AddComponent<CurvedCanvasSettings>();
            CurvatureRadius = 0f;
#endif
            
            _raycaster = gameObject.AddComponent<VRGraphicRaycaster>();
            BeatSaberUtils.MenuContainer.Inject(_raycaster);
            
            transform.localScale = Vector3.one * 0.02f;
        }

        public void SetRootViewController(ViewController controller) {
#if LEGATO_HMUI_ACTIVATION_ENUMS
            _screen.SetRootViewController(controller, true);
#else
            _screen.SetRootViewController(controller, ViewController.AnimationType.None);
#endif
            _viewControllerRaycaster = controller.GetComponent<VRGraphicRaycaster>();
        }

        #endregion
    }
}
