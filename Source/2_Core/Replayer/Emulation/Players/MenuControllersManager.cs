using BeatLeader.Utils;
using IPA.Utilities;
using UnityEngine;
using VRUIControls;
using Zenject;

namespace BeatLeader.Replayer {
    public class MenuControllersManager : MonoBehaviour {
        [Inject] private readonly ReplayerExtraObjectsProvider _extraObjects = null!;
        [Inject] private readonly PauseMenuManager _pauseMenuManager = null!;
        [Inject] private readonly DiContainer _diContainer = null!; 
#if !BEAT_SABER_1_11_1
        [Inject] private readonly VRInputModule _vrInputModule = null!;
#endif

        public Transform HandsContainer { get; private set; } = null!;
        public VRController LeftHand { get; private set; } = null!;
        public VRController RightHand { get; private set; } = null!;

        public void ShowHands(bool show = true) {
            LeftHand.gameObject.SetActive(show);
            RightHand.gameObject.SetActive(show);
            HandsContainer.gameObject.SetActive(show);
        }

        private void Awake() {
            this.LoadResources();

            var menuHandsTransform = _pauseMenuManager.transform.Find("MenuControllers");
#if !LEGATO_BEFORE_MULTIPLAYER
            menuHandsTransform.gameObject.GetComponent<DeactivateAnimatorOnInputFocusCapture>().TryDestroy();
#endif
            LeftHand = Instantiate(menuHandsTransform.Find("ControllerLeft")).GetComponent<VRController>();
            RightHand = Instantiate(menuHandsTransform.Find("ControllerRight")).GetComponent<VRController>();

#if !BEAT_SABER_1_29_0 && !LEGATO_BEFORE_MULTIPLAYER
            _diContainer.Inject(LeftHand._transformOffset);
            _diContainer.Inject(RightHand._transformOffset);
#endif

#if LEGATO_BEFORE_MULTIPLAYER
            _diContainer.InjectGameObject(LeftHand.gameObject);
            _diContainer.InjectGameObject(RightHand.gameObject);
#else
            _diContainer.InjectComponentsInChildren(LeftHand.gameObject);
            _diContainer.InjectComponentsInChildren(RightHand.gameObject);
#endif

            HandsContainer = new GameObject("ReplayerHands").transform;
            HandsContainer.SetParent(_extraObjects.ReplayerCenterAdjust, false);

            LeftHand.transform.SetParent(HandsContainer, false);
            RightHand.transform.SetParent(HandsContainer, false);
#if !BEAT_SABER_1_11_1
            SetInputControllers(LeftHand, RightHand);
#endif
            ShowHands(!InputUtils.UsesFPFC);
        }

#if BEAT_SABER_1_11_1
        internal void SetInputControllers(VRPointer pointer) {
            var activeController = pointer.GetField<VRController, VRPointer>("_vrController");
            var rightController = pointer.GetField<VRController, VRPointer>("_rightVRController");
            pointer.SetField("_leftVRController", LeftHand);
            pointer.SetField("_rightVRController", RightHand);
            pointer.SetField("_vrController", activeController == rightController ? RightHand : LeftHand);
        }
#else
        private void SetInputControllers(VRController left, VRController right) {
            var pointer = _vrInputModule.GetField<VRPointer, VRInputModule>("_vrPointer");
            pointer.SetField("_leftVRController", left);
            pointer.SetField("_rightVRController", right);
        }
#endif
    }
}
