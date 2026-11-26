#if LEGATO_BEFORE_MULTIPLAYER
using BeatLeader.Models;
using BeatLeader.Utils;
using HarmonyLib;
using Legato.Gameplay;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer {
    public class BeatmapVisualsController : MonoBehaviour {
        [Inject] private readonly IReplayPauseController _playback = null!;
        [Inject] private readonly IBeatmapTimeController _clock = null!;
        [Inject] private readonly IReplayBeatmapEventsProcessor _events = null!;
        [Inject] private readonly ScoreController _score = null!;
        [Inject] private readonly GameEnergyCounter _energy = null!;

        [FirstResource(RequireActiveInHierarchy = true)] private readonly ComboUIController? _combo;
        [FirstResource(RequireActiveInHierarchy = true)] private readonly GameEnergyUIPanel? _energyPanel;
        [FirstResource(RequireActiveInHierarchy = true)] private readonly ObstacleSaberSparkleEffectManager? _obstacleSparkles;
        [FirstResource(RequireActiveInHierarchy = true)] private readonly SaberBurnMarkSparkles? _burnMarkSparkles;

        private static BeatmapVisualsController? _active;
        private HarmonySilencer? _flyingScoreSilencer;
        private HarmonyAutoPatch? _debrisPatch;
        private float _debrisSpeed = 1f;
        private bool _rebuildingCombo;
        private bool _brokeCombo;
        private bool _sparklesPaused;
        private bool _obstacleSparklesWereEnabled;
        private bool _burnMarksWereEnabled;

        private void Awake() {
            this.LoadResources();
            _flyingScoreSilencer = new(AccessTools.DeclaredMethod(typeof(FlyingScoreSpawner), nameof(FlyingScoreSpawner.SpawnFlyingScore)), false);
            _debrisPatch = new HarmonyPatchDescriptor(
                AccessTools.DeclaredMethod(typeof(NoteDebris), nameof(NoteDebris.Init)),
                AccessTools.DeclaredMethod(typeof(BeatmapVisualsController), nameof(BeforeDebrisInit)));
            _active = this;
            _playback.PauseStateChangedEvent += PauseSabersSparkles;
            _clock.SongSpeedWasChangedEvent += ModifyDebrisPhysics;
            _score.comboBreakingEventHappenedEvent += HandleComboBreak;
            _events.EventQueueAdjustStartedEvent += HandleSeekStarted;
            _events.EventQueueAdjustFinishedEvent += HandleSeekFinished;
        }

        private void OnDestroy() {
            if (_active == this) _active = null;
            _events.EventQueueAdjustFinishedEvent -= HandleSeekFinished;
            _events.EventQueueAdjustStartedEvent -= HandleSeekStarted;
            _score.comboBreakingEventHappenedEvent -= HandleComboBreak;
            _clock.SongSpeedWasChangedEvent -= ModifyDebrisPhysics;
            _playback.PauseStateChangedEvent -= PauseSabersSparkles;
            PauseSabersSparkles(false);
            _debrisPatch?.Dispose();
            _flyingScoreSilencer?.Dispose();
        }

        public void PauseCutScoreSpawner(bool pause) {
            if (_flyingScoreSilencer != null) _flyingScoreSilencer.Enabled = pause;
        }

        public void PauseSabersSparkles(bool pause) {
            if (pause == _sparklesPaused) return;
            _sparklesPaused = pause;
            if (pause) {
                _obstacleSparklesWereEnabled = _obstacleSparkles != null && _obstacleSparkles.enabled;
                _burnMarksWereEnabled = _burnMarkSparkles != null && _burnMarkSparkles.enabled;
            }
            if (_obstacleSparkles != null) {
                _obstacleSparkles.enabled = !pause && _obstacleSparklesWereEnabled;
                if (pause) LegacyReplayHud.StopObstacleSparks(_obstacleSparkles);
            }
            if (_burnMarkSparkles != null) {
                _burnMarkSparkles.enabled = !pause && _burnMarksWereEnabled;
                if (pause) LegacyReplayHud.StopBurnMarks(_burnMarkSparkles);
            }
        }

        public void ModifyComboPanel(int combo, int maxCombo, bool shouldBeBroken = false) =>
            LegacyReplayHud.ShowCombo(_score, _combo, combo, maxCombo, shouldBeBroken);

        public void ModifyEnergyPanel(float energy, bool shouldBeLost = false) =>
            LegacyReplayHud.RefreshEnergy(_energyPanel, energy);

        public void ModifyDebrisPhysics(float multiplier) => _debrisSpeed = Mathf.Max(0.01f, multiplier);

        private void HandleComboBreak() {
            if (_rebuildingCombo) _brokeCombo = true;
        }

        private void HandleSeekStarted() {
            _rebuildingCombo = _events.CurrentEventHasTimeMismatch;
            _brokeCombo = false;
            PauseCutScoreSpawner(true);
        }

        private void HandleSeekFinished() {
            if (_rebuildingCombo) LegacyReplayHud.RefreshCombo(_score, _combo, _brokeCombo);
            ModifyEnergyPanel(_energy.energy);
            _rebuildingCombo = false;
            PauseCutScoreSpawner(false);
        }

        private static void BeforeDebrisInit(ref Vector3 force, ref Vector3 torque, ref float lifeTime) {
            var active = _active;
            if (active == null) return;
            force *= active._debrisSpeed;
            torque *= active._debrisSpeed;
            lifeTime /= active._debrisSpeed;
        }
    }
}
#endif
