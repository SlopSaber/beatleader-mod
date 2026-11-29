using System.Collections.Generic;
using BeatLeader.Models.AbstractReplay;
#if LEGATO_BEFORE_MULTIPLAYER
using System.Linq;
using Legato.Gameplay;
#endif
using BeatLeader.Models;
using BeatLeader.Utils;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer.Emulation {
    public class ReplayerNotesCutter : MonoBehaviour {
        #region Injection

        [Inject] private readonly BeatmapObjectManager _beatmapObjectManager = null!;
        [Inject] private readonly IReplayBeatmapEventsProcessor _beatmapEventsProcessor = null!;
        
        #endregion

        #region Setup
        
        private void Awake() {
#if LEGATO_BEFORE_MULTIPLAYER
            _notePools = new[] {
                _beatmapObjectManager._noteAPool,
                _beatmapObjectManager._noteBPool,
                _beatmapObjectManager._bombNotePool
            };
#else
            _beatmapObjectManager.noteWasSpawnedEvent += HandleNoteWasSpawned;
            _beatmapObjectManager.noteWasDespawnedEvent += HandleNoteWasDespawned;
#endif
            _beatmapEventsProcessor.NoteEventDequeuedEvent += HandleNoteBeatmapEventDequeued;
        }

        private void OnDestroy() {
#if !LEGATO_BEFORE_MULTIPLAYER
            _beatmapObjectManager.noteWasSpawnedEvent -= HandleNoteWasSpawned;
            _beatmapObjectManager.noteWasDespawnedEvent -= HandleNoteWasDespawned;
#endif
            _beatmapEventsProcessor.NoteEventDequeuedEvent -= HandleNoteBeatmapEventDequeued;
        }

        #endregion

        #region ProcessNote

        private bool _missingControllerLogged;

        private void ProcessNote(NoteEvent noteEvent, IReplayNoteComparator noteComparator) {
#if LEGATO_BEFORE_MULTIPLAYER
            if (noteEvent.eventType is NoteEvent.NoteEventType.Miss or NoteEvent.NoteEventType.Unknown) return;
#endif
            if (!TryFindSpawnedNote(noteEvent, noteComparator, out var noteController)) {
                if (!_missingControllerLogged && !_beatmapEventsProcessor.QueueIsBeingAdjusted) {
                    _missingControllerLogged = true;
                    Plugin.Log.Warn($"[Replayer] Skipping cuts without spawned notes. First missing note: {noteEvent.noteId} at {noteEvent.spawnTime:R}s.");
                }
                return;
            }
#if LEGATO_BEFORE_MULTIPLAYER
            var replayCut = noteEvent.CreateLegacyReplayCut();
            if (replayCut == null) return;
            noteController!.SendNoteWasCutEvent(replayCut);
            LegacyReplayGameplay.FinishCut(replayCut);
#else
            //no need to cut if event has miss type
            if (noteEvent.eventType == NoteEvent.NoteEventType.Miss) return;
            //invoking the note cut listeners
            var noteCutInfo = noteEvent.noteCutInfo.SaturateNoteCutInfo(noteController!.noteData);
            var cutEvents = ((LazyCopyHashSet<INoteControllerNoteWasCutEvent>)noteController!.noteWasCutEvent).items;
            cutEvents.ForEach(x => x.HandleNoteControllerNoteWasCut(noteController, noteCutInfo));
#endif
        }

        #endregion

        #region NotesHash

#if LEGATO_BEFORE_MULTIPLAYER
        private NoteController.Pool[] _notePools = null!;
#else
        private readonly HashSet<NoteController> _spawnedNotes = new();
#endif

        private bool TryFindSpawnedNote(NoteEvent replayNote, IReplayNoteComparator noteComparator, out NoteController? noteController, float timeMargin = 0.2f) {
            var minTimeDifference = float.MaxValue;
            noteController = null;
#if LEGATO_BEFORE_MULTIPLAYER
            var spawnedNotes = _notePools.SelectMany(pool => pool.activeItems);
#else
            var spawnedNotes = _spawnedNotes;
#endif
            foreach (var item in spawnedNotes) {
                if (!noteComparator.Compare(replayNote, item.noteData)) continue;
                var timeDifference = Mathf.Abs(replayNote.spawnTime - item.noteData.time);
                if (timeDifference > minTimeDifference) continue;
                
                minTimeDifference = timeDifference;
                if (minTimeDifference > timeMargin) continue;
                noteController = item;
            }

            return noteController != null;
        }

        #endregion

        #region Callbacks
        
        private void HandleNoteBeatmapEventDequeued(LinkedListNode<NoteEvent> noteEvent, IReplayNoteComparator noteComparator) {
            ProcessNote(noteEvent.Value, noteComparator);
        }

#if !LEGATO_BEFORE_MULTIPLAYER
        private void HandleNoteWasSpawned(NoteController noteController) {
            _spawnedNotes.Add(noteController);
        }

        private void HandleNoteWasDespawned(NoteController noteController) {
            _spawnedNotes.Remove(noteController);
        }
#endif

        #endregion
    }
}
