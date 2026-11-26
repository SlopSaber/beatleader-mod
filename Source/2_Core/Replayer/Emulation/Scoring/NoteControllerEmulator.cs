using System.Linq;
#if !LEGATO_BEFORE_MULTIPLAYER
using IPA.Utilities;
#endif
using UnityEngine;

namespace BeatLeader.Replayer.Emulation {
#if LEGATO_BEFORE_MULTIPLAYER
    public class NoteControllerEmulator(Transform noteTransform) : INoteController {
        public NoteData noteData { get; private set; } = null!;
        public Transform noteTransform { get; } = noteTransform;
        public Quaternion worldRotation => Quaternion.identity;
        public Quaternion inverseWorldRotation => Quaternion.identity;
        public Vector3 jumpMoveVec => Vector3.zero;

        public void Setup(NoteData data) => noteData = data;
    }
#else
    public class NoteControllerEmulator : NoteController {
        public override NoteData? noteData => _noteData;
        public NoteCutInfo CutInfo { get; private set; }

        private NoteController? _prefab;
        private NoteData? _noteData;

        public override void Awake() {
            _prefab = Resources.FindObjectsOfTypeAll<BeatmapObjectsInstaller>()
                .FirstOrDefault().GetField<GameNoteController, BeatmapObjectsInstaller>("_normalBasicNotePrefab");
            _noteMovement = _prefab.GetField<NoteMovement, NoteController>("_noteMovement");
            _noteTransform = transform;
        }
        public void Setup(NoteData noteData, NoteCutInfo cutInfo) {
            _noteData = noteData;
            CutInfo = cutInfo;
        }

        #region Garbage

        public override void ManualUpdate() { }
        public override void OnDestroy() { }
        public override void HiddenStateDidChange(bool _) { }
        public override void Pause(bool _) { }

        #endregion
    }
#endif
}
