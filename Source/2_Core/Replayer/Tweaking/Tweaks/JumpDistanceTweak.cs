using BeatLeader.Interop;
using BeatLeader.Models;
using BeatLeader.Utils;
using Zenject;

namespace BeatLeader.Replayer.Tweaking {
    internal class JumpDistanceTweak : GameTweak {
        [Inject] private readonly ReplayLaunchData _launchData = null!;
#if LEGATO_BEFORE_MULTIPLAYER
        [Inject] private readonly BeatmapObjectSpawnController _spawner = null!;
        private static BeatmapObjectSpawnMovementData? _replayMovement;
        private bool _jdFixerEnabled;
#endif

        public override bool CanBeInstalled => _launchData.Settings.LoadPlayerJumpDistance;

        private static readonly HarmonyPatchDescriptor _movementDataInitPatchDescriptor = new(
            typeof(VariableMovementDataProvider).GetMethod(nameof(
                VariableMovementDataProvider.Init), ReflectionUtils.DefaultFlags)!,
            typeof(JumpDistanceTweak).GetMethod(nameof(
                MovementDataInitPrefix), ReflectionUtils.StaticFlags));

        private static float _desiredJumpDistance;

        private HarmonyAutoPatch _movementDataInitPatch = null!;

        public override void Initialize() {
            //TODO: add br (player switch) support
#if LEGATO_BEFORE_MULTIPLAYER
            _jdFixerEnabled = JDFixerInterop.Enabled;
            _replayMovement = _spawner._beatmapObjectSpawnMovementData;
#endif
            JDFixerInterop.Enabled = false;
            _desiredJumpDistance = _launchData.MainReplay.ReplayData.JumpDistance;
            _movementDataInitPatch = _movementDataInitPatchDescriptor;
        }

        public override void Dispose() {
            _movementDataInitPatch.Dispose();
#if LEGATO_BEFORE_MULTIPLAYER
            _replayMovement = null;
            JDFixerInterop.Enabled = _jdFixerEnabled;
#else
            JDFixerInterop.Enabled = true;
#endif
        }

#if LEGATO_BEFORE_MULTIPLAYER
        private static void MovementDataInitPrefix(BeatmapObjectSpawnMovementData __instance, float startNoteJumpMovementSpeed,
            float startBPM, ref float noteJumpStartBeatOffset) {
            if (!ReferenceEquals(_replayMovement, __instance) || !(_desiredJumpDistance > 0f) || float.IsInfinity(_desiredJumpDistance)
                || !(startNoteJumpMovementSpeed > 0f) || float.IsInfinity(startNoteJumpMovementSpeed)
                || !(startBPM > 0f) || float.IsInfinity(startBPM)) return;
            noteJumpStartBeatOffset = Legato.Gameplay.NativeMovement.ReplayJumpOffset(__instance, _desiredJumpDistance, startNoteJumpMovementSpeed, startBPM);
        }
#else
        private static void MovementDataInitPrefix(ref float noteJumpMovementSpeed, ref BeatmapObjectSpawnMovementData.NoteJumpValueType noteJumpValueType, ref float noteJumpValue) {
            if (_desiredJumpDistance == 0) return;
            noteJumpValueType = BeatmapObjectSpawnMovementData.NoteJumpValueType.JumpDuration;
            noteJumpValue = _desiredJumpDistance / noteJumpMovementSpeed / 2;
            Plugin.Log.Notice($"[JumpDistanceTweak] Applied JD: {_desiredJumpDistance} | NJS: {noteJumpMovementSpeed} | NJV: {noteJumpValue}");
        }
#endif
    }
}
