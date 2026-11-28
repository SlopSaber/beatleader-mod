using BeatLeader.Utils;
using Reactive;
using UnityEngine.EventSystems;
using UnityEngine;
#if BEAT_SABER_1_11_1
using IPA.Utilities;
using UnityEngine.SceneManagement;
#endif
using VRUIControls;
using Zenject;

namespace BeatLeader.Replayer.Tweaking
{
    internal class InputSystemTweak : GameTweak
    {
#if !BEAT_SABER_1_11_1
        [Inject] private readonly VRInputModule _inputModule;
#endif
        [Inject] private readonly DiContainer _container;

        private EventSystem _baseEventSystem;
        private EventSystem _customEventSystem;

        public override void Initialize()
        {
            _baseEventSystem = EventSystem.current;

            GameObject inputSystemContainer;
            if (InputUtils.UsesFPFC)
            {
                inputSystemContainer = new GameObject("2DEventSystem");
                inputSystemContainer.AddComponent<StandaloneInputModule>();
                InputUtils.EnableCursor(true);
            }
            else
            {
#if BEAT_SABER_1_11_1
                var inputModule = FindLegacyInputModule();
                if (inputModule == null) {
                    Plugin.Log.Warn("[Replayer] Could not find a native VR event system");
                    return;
                }

                var controllers = _container.Resolve<MenuControllersManager>();
                inputSystemContainer = GameObject.Instantiate(inputModule.gameObject);
                var replayInput = inputSystemContainer.GetComponent<VRInputModule>();
                _container.Inject(replayInput);
                controllers.SetInputControllers(replayInput.GetField<VRPointer, VRInputModule>("_vrPointer"));
                inputSystemContainer.SetActive(true);
#else
                inputSystemContainer = GameObject.Instantiate(_inputModule.gameObject);
                _container.Inject(inputSystemContainer.GetComponent<VRInputModule>());
#endif
            }

            _customEventSystem = inputSystemContainer.GetOrAddComponent<EventSystem>();
            EventSystem.current = _customEventSystem;
        }

#if BEAT_SABER_1_11_1
        private VRInputModule? FindLegacyInputModule()
        {
            if (_baseEventSystem != null && _baseEventSystem.TryGetComponent<VRInputModule>(out var current)
                && OwnsPointer(current)) {
                return current;
            }

            var menuScene = SceneManager.GetSceneByName("MenuCore");
            if (!menuScene.IsValid() || !menuScene.isLoaded) return null;
            foreach (var root in menuScene.GetRootGameObjects()) {
                var inputModule = root.GetComponentInChildren<VRInputModule>(true);
                if (inputModule != null && OwnsPointer(inputModule)) return inputModule;
            }
            return null;
        }

        private static bool OwnsPointer(VRInputModule module)
        {
            var pointer = module.GetField<VRPointer, VRInputModule>("_vrPointer");
            return pointer != null && pointer.gameObject == module.gameObject;
        }
#endif

        public override void Dispose()
        {
            if (_customEventSystem != null) {
                _customEventSystem.gameObject.TryDestroy();
            }
            _customEventSystem = null;
            if (_baseEventSystem != null && _baseEventSystem.ToString() != "unknown") {
                EventSystem.current = _baseEventSystem;
            }
            if (InputUtils.UsesFPFC) InputUtils.EnableCursor(false);
        }
    }
}
