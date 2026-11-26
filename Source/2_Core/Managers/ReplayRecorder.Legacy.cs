#if LEGATO_BEFORE_MULTIPLAYER
using System.Collections.Generic;
using BeatLeader.Models.Replay;
using BeatLeader.Utils;
using RecordedCut = BeatLeader.Models.Replay.NoteCutInfo;

namespace BeatLeader {
    public partial class ReplayRecorder {
        private readonly Dictionary<SaberSwingRatingCounter, RecordedCut> _pendingLegacyRatings = new();

        private void OnLegacyNoteWasCut(INoteController controller, global::NoteCutInfo cut) {
            if (_stopRecording) return;

            var data = controller.noteData;
            var type = data.noteType == NoteType.Bomb ? NoteEventType.bomb
                : cut.allIsOK ? NoteEventType.good : NoteEventType.bad;
            RecordedCut recordedCut = cut;
            recordedCut.cutDistanceToCenterPositive =
                UnityEngine.Vector3.Dot(cut.cutNormal, cut.cutPoint - controller.noteTransform.position) <= 0f;
            _replay.notes.Add(new NoteEvent {
                noteID = data.ComputeNoteId(noScoring: true),
                eventTime = _timeSyncController.songTime,
                spawnTime = data.time,
                eventType = type,
                noteCutInfo = recordedCut
            });

            var counter = cut.swingRatingCounter;
            if (type != NoteEventType.good || counter == null || counter.didFinish) return;
            _pendingLegacyRatings.Add(counter, recordedCut);
            counter.didFinishEvent += OnLegacyRatingFinished;
        }

        private void OnLegacyNoteWasMissed(INoteController controller) {
            var data = controller.noteData;
            if (_stopRecording || !data.noteType.IsBasicNote()) return;
            _replay.notes.Add(new NoteEvent {
                noteID = data.ComputeNoteId(noScoring: true),
                eventTime = _timeSyncController.songTime,
                spawnTime = data.time,
                eventType = NoteEventType.miss
            });
        }

        private void OnLegacyRatingFinished(SaberSwingRatingCounter counter) {
            if (!_pendingLegacyRatings.TryGetValue(counter, out var recordedCut)) return;
            counter.didFinishEvent -= OnLegacyRatingFinished;
            _pendingLegacyRatings.Remove(counter);
            ReadLegacyRatings(counter, recordedCut);
        }

        private void FinishLegacyCutRatings() {
            // The stock score total includes buffers that still have a pending swing.
            foreach (var entry in _pendingLegacyRatings) {
                entry.Key.didFinishEvent -= OnLegacyRatingFinished;
                ReadLegacyRatings(entry.Key, entry.Value);
            }
            _pendingLegacyRatings.Clear();
        }

        private static void ReadLegacyRatings(SaberSwingRatingCounter counter, RecordedCut recordedCut) {
            recordedCut.beforeCutRating = counter.beforeCutRating;
            recordedCut.afterCutRating = counter.afterCutRating;
        }

        private void RecordLegacyWallContact() {
            var obstacles = _phaoi.intersectingObstacles;
            if (obstacles.Count == 0) {
                if (_currentWallEvent == null) return;
                _currentWallEvent.energy = _gameEnergyCounter.energy;
                _currentWallEvent = null;
                return;
            }

            if (_currentWallEvent != null) return;
            var obstacle = obstacles[0].obstacleData;
            _currentWallEvent = new WallEvent {
                wallID = obstacle.ComputeObstacleId(),
                spawnTime = obstacle.time,
                time = _timeSyncController.songTime
            };
            _replay.walls.Add(_currentWallEvent);
        }
    }
}
#endif
