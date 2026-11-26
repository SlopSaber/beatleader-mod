using System;
using System.Collections.Generic;
#if LEGATO_BEFORE_MULTIPLAYER
using System.Linq;
using Legato.Gameplay;
#endif
using BeatLeader.Models;
using BeatLeader.Models.AbstractReplay;
using BeatLeader.Utils;
using Zenject;
#if !LEGATO_BEFORE_MULTIPLAYER
using static ScoreMultiplierCounter;
using static BeatLeader.Utils.AbstractReplayUtils;
#endif

namespace BeatLeader.Replayer.Emulation {
    internal class ReplayScoreEventsProcessor : TickablePoolItem, IReplayScoreEventsProcessor {
        #region Pool

        public class Pool : MemoryPool<ReplayScoreEventsProcessor> {
            public override void OnSpawned(ReplayScoreEventsProcessor item) => item.HandleInstanceSpawned();

            public override void OnDespawned(ReplayScoreEventsProcessor item) => item.HandleInstanceDespawned();
        }

        private void HandleInstanceSpawned() {
            _beatmapTimeController.SongWasRewoundEvent += HandleSongWasRewound;
            InitializeTickable();
        }

        private void HandleInstanceDespawned() {
            DisposeTickable();
            _beatmapTimeController.SongWasRewoundEvent -= HandleSongWasRewound;
            if (_eventsProcessor is not null) {
                _eventsProcessor.EventDequeuedEvent -= HandleScoreEventDequeued;
                _eventsProcessor.EventQueueAdjustStartedEvent -= HandleQueueAdjustStarted;
            }
            _eventsProcessor = null;
        }

        #endregion

        #region Injection

        [Inject] private readonly IBeatmapTimeController _beatmapTimeController = null!;
        [Inject] private readonly IReplayBeatmapData _replayBeatmapData = null!;

        #endregion

        #region ReplayScoreEventsProcessor

        public bool CurrentEventHasTimeMismatch => _eventsProcessor?.CurrentEventHasTimeMismatch ?? false;
        public bool QueueIsBeingAdjusted => _eventsProcessor?.QueueIsBeingAdjusted ?? false;
        public LinkedListNode<ScoreEvent>? CurrentScoreEvent { get; private set; }

        public event Action<LinkedListNode<ScoreEvent>>? ScoreEventDequeuedEvent;
        public event Action? EventQueueAdjustStartedEvent;
        public event Action? EventQueueAdjustFinishedEvent;

        #endregion

        #region Setup

        private EventsProcessor<ScoreEvent>? _eventsProcessor;

        public void Init(IReplay replay) {
            var scoreEvents = CalculateScoreEvents(replay);
#if !LEGATO_BEFORE_MULTIPLAYER
            _scoreEvents.AddRange(scoreEvents);
#endif
            _eventsProcessor = new(scoreEvents, static x => x.time);
            _eventsProcessor.EventDequeuedEvent += HandleScoreEventDequeued;
            _eventsProcessor.EventQueueAdjustStartedEvent += HandleQueueAdjustStarted;
            _eventsProcessor.EventQueueAdjustFinishedEvent += HandleQueueAdjustFinished;
        }

        #endregion

        #region Score Handling

#if !LEGATO_BEFORE_MULTIPLAYER
        private readonly ScoreMultiplierCounter _multiplierCounter = new();
        private readonly LinkedList<ScoreEvent> _scoreEvents = new();
#endif

        public override void Tick() {
            var time = _beatmapTimeController.SongTime;
            _eventsProcessor!.Tick(time);
        }

#if LEGATO_BEFORE_MULTIPLAYER
        private IReadOnlyList<ScoreEvent> CalculateScoreEvents(IReplay replay) {
            var walls = replay.WallEvents.OrderBy(wall => wall.time).ToArray();
            var score = new LegacyReplayScoreCounter();
            var events = new List<ScoreEvent>(replay.NoteEvents.Count);
            var startIndex = 0;
            var wallIndex = 0;

            foreach (var note in replay.NoteEvents.OrderBy(note => note.CutTime)) {
                var time = note.CutTime;
                // The beatmap dispatcher processes notes before walls at the same time.
                while (wallIndex < walls.Length && walls[wallIndex].time < time) {
                    score.BreakCombo();
                    wallIndex++;
                }

                startIndex = _replayBeatmapData.FindNoteDataForEvent(note, replay.NoteComparator, startIndex, out var noteData);
                if (noteData == null) continue;
                switch (note.eventType) {
                    case NoteEvent.NoteEventType.GoodCut when note.noteCutInfo?.allIsOK == true:
                        score.ApplyCut(note.noteCutInfo);
                        break;
                    case NoteEvent.NoteEventType.BadCut:
                    case NoteEvent.NoteEventType.BombCut:
                    case NoteEvent.NoteEventType.Miss:
                        score.BreakCombo();
                        break;
                    default:
                        continue;
                }
                events.Add(new ScoreEvent(score.Score, time));
            }

            return events;
        }
#else
        private ScoreEvent[] CalculateScoreEvents(IReplay replay) {
            var noteEvents = replay.NoteEvents;
            var array = new ScoreEvent[noteEvents.Count];

            var startIndex = 0;
            var totalScore = 0;
            for (var index = 0; index < noteEvents.Count; index++) {
                var noteEvent = noteEvents[index];

                startIndex = _replayBeatmapData.FindNoteDataForEvent(noteEvent, replay.NoteComparator, startIndex, out var noteData);
                if (noteData is null) continue;

                totalScore += CalculateScoreForNote(noteEvent, noteData.scoringType) * _multiplierCounter.multiplier;
                var multiplierEvent = noteEvent.eventType switch {
                    NoteEvent.NoteEventType.GoodCut => MultiplierEventType.Positive,
                    NoteEvent.NoteEventType.Unknown => MultiplierEventType.Neutral,
                    _ => MultiplierEventType.Negative
                };
                _multiplierCounter.ProcessMultiplierEvent(multiplierEvent);

                var scoreEvent = new ScoreEvent(totalScore, noteEvent.CutTime);
                array[index] = scoreEvent;
            }

            return array;
        }
#endif

        #endregion

        #region Callbacks

        private void HandleSongWasRewound(float time) {
            _eventsProcessor?.AdjustQueue(time);
        } 
        
        private void HandleScoreEventDequeued(LinkedListNode<ScoreEvent> node) {
            CurrentScoreEvent = node;
            ScoreEventDequeuedEvent?.Invoke(node);
        }
        
        private void HandleQueueAdjustStarted() {
            CurrentScoreEvent = null;
            EventQueueAdjustStartedEvent?.Invoke();
        }
        
        private void HandleQueueAdjustFinished() {
            EventQueueAdjustFinishedEvent?.Invoke();
        }

        #endregion
    }
}
