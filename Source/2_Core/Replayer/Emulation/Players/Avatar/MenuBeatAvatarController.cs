using System.Collections;
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using BeatSaber.BeatAvatarAdapter.AvatarEditor;
#endif
#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
using BeatSaber.BeatAvatarSDK;
#endif
using Reactive;
using Reactive.BeatSaber;
using Reactive.BeatSaber.Components;
using UnityEngine;

namespace BeatLeader.Replayer.Emulation {
    public class MenuBeatAvatarController : BeatAvatarController {
        #region Setup

#if !LEGATO_BEFORE_MULTIPLAYER
        private AvatarTweenController _tweenController = null!;
#endif
        private Spinner _spinner = null!;

        protected override void Awake() {
#if LEGATO_BEFORE_MULTIPLAYER
            _shownScale = transform.localScale;
#else
            _tweenController = GetComponent<AvatarTweenController>();
#endif
            //spinner
            _spinner = new Spinner {
                ContentTransform = {
                    localScale = Vector3.one * 0.02f,
                    localPosition = new(0f, 1.3f, 0.1f)
                },
                Enabled = false
            }.WithSizeDelta(13f, 13f);
            
            BeatSaberUtils.AddCanvas(_spinner);
            
            _spinner.Use(transform);
            gameObject.SetActive(false);
            base.Awake();
        }

        #endregion

        #region Visuals

        public override void SetVisuals(AvatarData? data, bool animated = false) {
#if LEGATO_BEFORE_MULTIPLAYER
            base.SetVisuals(data, animated);
            if (_presented && isActiveAndEnabled && animated) {
                transform.localScale = _shownScale * 0.95f;
                SetScale(_shownScale, false);
            }
#else
            if (isActiveAndEnabled && animated) {
                _tweenController.PopAll();
            }
            base.SetVisuals(data, animated);
#endif
        }

        public void SetLoading(bool loading) {
            _spinner.Enabled = loading;
        }

        #endregion

        #region Present & Hide

#if LEGATO_BEFORE_MULTIPLAYER
        private Vector3 _shownScale;
        private Coroutine? _scaleAnimation;
        private bool _presented;

        public void Present(bool animated = true) {
            gameObject.SetActive(true);
            if (!animated || !isActiveAndEnabled) {
                StopScaleAnimation();
                transform.localScale = _shownScale;
            } else {
                if (!_presented) transform.localScale = _shownScale * 0.8f;
                SetScale(_shownScale, false);
            }
            _presented = true;
        }

        public void Hide() {
            _presented = false;
            if (isActiveAndEnabled) {
                SetScale(_shownScale * 0.8f, true);
            } else {
                gameObject.SetActive(false);
            }
        }

        private void SetScale(Vector3 target, bool hide) {
            StopScaleAnimation();
            _scaleAnimation = StartCoroutine(AnimateScale(target, hide));
        }

        private void StopScaleAnimation() {
            if (_scaleAnimation == null) return;
            StopCoroutine(_scaleAnimation);
            _scaleAnimation = null;
        }

        private IEnumerator AnimateScale(Vector3 target, bool hide) {
            const float duration = 0.22f;
            var initial = transform.localScale;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime) {
                var progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                transform.localScale = Vector3.Lerp(initial, target, progress);
                yield return null;
            }
            transform.localScale = target;
            _scaleAnimation = null;
            if (hide) gameObject.SetActive(false);
        }
#else
        private Coroutine? _hideCoroutine;

        public void Present(bool animated = true) {
            gameObject.SetActive(true);
            
            if (animated) {
                if (_hideCoroutine != null) {
                    Legato.Avatars.AvatarCoroutines.Stop(_tweenController, _hideCoroutine);
                }
                
                _tweenController.PresentAvatar();
            }
        }

        public void Hide() {
            _hideCoroutine = Legato.Avatars.AvatarCoroutines.Start(_tweenController, DisappearAnimationWrapper());
        }

        private IEnumerator DisappearAnimationWrapper() {
            yield return _tweenController.DisappearAnimation();
            _hideCoroutine = null;
        }
#endif

        #endregion
    }
}
