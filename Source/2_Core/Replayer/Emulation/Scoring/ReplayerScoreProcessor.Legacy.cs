#if LEGATO_BEFORE_MULTIPLAYER
using System;
using System.Collections.Generic;
using System.Reflection;
using BeatLeader.Interop;
using BeatLeader.Models;
using BeatLeader.Models.AbstractReplay;
using BeatLeader.Utils;
using HarmonyLib;
using IPA.Utilities;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer.Emulation {
    public class ReplayerScoreProcessor : MonoBehaviour {
        [Inject] private readonly ScoreController _scoreController = null!;
        [Inject] private readonly GameEnergyCounter _gameEnergyCounter = null!;
        [Inject] private readonly IReplayBeatmapEventsProcessor _beatmapEventsProcessor = null!;
        [Inject] private readonly IReplayBeatmapData _replayBeatmapData = null!;

        private static readonly MethodInfo[] LiveInputMethods = {
            AccessTools.DeclaredMethod(typeof(ScoreController), nameof(ScoreController.Update)),
            AccessTools.DeclaredMethod(typeof(ScoreController), nameof(ScoreController.HandleNoteWasCutEvent)),
            AccessTools.DeclaredMethod(typeof(ScoreController), nameof(ScoreController.HandleNoteWasMissedEvent)),
            AccessTools.DeclaredMethod(typeof(GameEnergyCounter), nameof(GameEnergyCounter.Update)),
            AccessTools.DeclaredMethod(typeof(GameEnergyCounter), nameof(GameEnergyCounter.HandleNoteWasCutEvent)),
            AccessTools.DeclaredMethod(typeof(GameEnergyCounter), nameof(GameEnergyCounter.HandleNoteWasMissedEvent))
        };

        private NoteControllerEmulator _note = null!;
        private HarmonyMultisilencer _liveInput = null!;
        private int _noteSearchIndex;

        private void Awake() {
            _note = new NoteControllerEmulator(transform);
            _liveInput = new HarmonyMultisilencer(LiveInputMethods);
            _beatmapEventsProcessor.NoteEventDequeuedEvent += HandleNote;
            _beatmapEventsProcessor.WallEventDequeuedEvent += HandleWall;
            _beatmapEventsProcessor.EventQueueAdjustStartedEvent += HandleSeek;
        }

        private void OnDestroy() {
            _beatmapEventsProcessor.NoteEventDequeuedEvent -= HandleNote;
            _beatmapEventsProcessor.WallEventDequeuedEvent -= HandleWall;
            _beatmapEventsProcessor.EventQueueAdjustStartedEvent -= HandleSeek;
            _liveInput?.Dispose();
        }

        private void HandleNote(LinkedListNode<NoteEvent> node, IReplayNoteComparator comparator) {
            var note = node.Value;
            if (note.eventType == NoteEvent.NoteEventType.Unknown) return;
            _noteSearchIndex = _replayBeatmapData.FindNoteDataForEvent(note, comparator, _noteSearchIndex, out var noteData);
            if (noteData == null) return;
            _note.Setup(noteData);

            _liveInput.Enabled = false;
            try {
                if (note.eventType == NoteEvent.NoteEventType.Miss) {
                    _scoreController.HandleNoteWasMissedEvent(_note);
                    _gameEnergyCounter.HandleNoteWasMissedEvent(_note);
                } else if (note.CreateLegacyReplayCut() is { } cut) {
                    _scoreController.HandleNoteWasCutEvent(_note, cut);
                    cut.FinishLegacyReplayCut();
                    _gameEnergyCounter.HandleNoteWasCutEvent(_note, cut);
                    if (_beatmapEventsProcessor.QueueIsBeingAdjusted) {
                        CountersPlusInterop.HandleMissedCounterNoteWasCut(cut);
                    }
                }
                _scoreController.LateUpdate();
            } finally {
                _liveInput.Enabled = true;
            }
        }

        private void HandleWall(LinkedListNode<WallEvent> node) {
            _scoreController.LoseMultiplier(out var comboChanged, out var multiplierChanged);
            _scoreController.NotifyForChange(comboChanged, multiplierChanged);
            var energy = node.Value.energy;
            if (!_gameEnergyCounter.noFail && energy is >= 0f and <= 1f) RestoreEnergy(energy);
        }

        private void HandleSeek() {
            _noteSearchIndex = 0;
            if (!_beatmapEventsProcessor.CurrentEventHasTimeMismatch) return;
            _scoreController._baseRawScore = 0;
            _scoreController._multiplier = 1;
            _scoreController._multiplierIncreaseProgress = 0;
            _scoreController._multiplierIncreaseMaxProgress = 2;
            _scoreController._combo = 0;
            _scoreController._maxCombo = 0;
            _scoreController._cutOrMissedNotes = 0;
            _scoreController._cutScoreBuffers.Clear();
            _scoreController.NotifyForChange(comboChanged: true, multiplierChanged: true);
            _scoreController.LateUpdate();
            RestoreEnergy(_gameEnergyCounter.energyType == GameplayModifiers.EnergyType.Battery ? 1f : 0.5f);
            CountersPlusInterop.ResetMissedCounter();
        }

        private void RestoreEnergy(float value) {
            _gameEnergyCounter.energy = value;
            _gameEnergyCounter.GetField<Action<float>, GameEnergyCounter>("gameEnergyDidChangeEvent")?.Invoke(value);
        }
    }
}
#endif
