#if LEGATO_BEFORE_MULTIPLAYER
using System.Collections.Generic;
using System.Reflection;
using BeatLeader.Interop;
using BeatLeader.Models;
using BeatLeader.Models.AbstractReplay;
using BeatLeader.Utils;
using HarmonyLib;
using Legato.Gameplay;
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
            CountersPlusInterop.SetReplayCounterActive(true);
        }

        private void OnDestroy() {
            CountersPlusInterop.SetReplayCounterActive(false);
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
                    LegacyReplayGameplay.ApplyMiss(_scoreController, _gameEnergyCounter, _note);
                    CountersPlusInterop.HandleLegacyReplayNote(noteData, null);
                } else if (note.CreateLegacyReplayCut() is { } cut) {
                    LegacyReplayGameplay.ApplyCut(_scoreController, _gameEnergyCounter, _note, cut);
                    CountersPlusInterop.HandleLegacyReplayNote(noteData, cut);
                }
            } finally {
                _liveInput.Enabled = true;
            }
        }

        private void HandleWall(LinkedListNode<WallEvent> node) {
            LegacyReplayGameplay.ApplyWall(_scoreController, _gameEnergyCounter, node.Value.energy);
        }

        private void HandleSeek() {
            _noteSearchIndex = 0;
            if (!_beatmapEventsProcessor.CurrentEventHasTimeMismatch) return;
            LegacyReplayGameplay.Reset(_scoreController, _gameEnergyCounter);
            CountersPlusInterop.ResetMissedCounter();
        }
    }
}
#endif
