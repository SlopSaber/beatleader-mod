using System.Collections.Generic;
#if LEGATO_BEFORE_MULTIPLAYER
using System.Linq;
#endif
using BeatLeader.Models;
using BeatLeader.Models.AbstractReplay;
using UnityEngine;
using Zenject;

namespace BeatLeader.Replayer {
    internal class ReplayBeatmapData : IInitializable, IReplayBeatmapData {
        #region Injection

#if LEGATO_BEFORE_MULTIPLAYER
        [Inject] private readonly BeatmapData _beatmapData = null!;
#else
        [Inject] private readonly IReadonlyBeatmapData _beatmapData = null!;
#endif

        #endregion

        #region ReplayBeatmapData

        public IReadOnlyCollection<NoteData> NoteDatas {
            get {
                Initialize();
                return _generatedNoteDatas;
            }
        }

        public int FindNoteDataForEvent(NoteEvent noteEvent, IReplayNoteComparator noteComparator, int startIndex, out NoteData? noteData) {
            Initialize();
            const float timeTolerance = 1e-3f;
            var earliest = noteEvent.spawnTime - timeTolerance;
            var lo = 0;
            var hi = _generatedNoteDatas.Count;
            while (lo < hi) {
                var mid = lo + (hi - lo) / 2;
                if (_generatedNoteDatas[mid].time < earliest) lo = mid + 1;
                else hi = mid;
            }

            var latest = noteEvent.spawnTime + timeTolerance;
            for (var i = lo; i < _generatedNoteDatas.Count; i++) {
                var data = _generatedNoteDatas[i];
                if (data.time > latest) break;
                if (!(Mathf.Abs(noteEvent.spawnTime - data.time) < timeTolerance) || !noteComparator.Compare(noteEvent, data)) continue;
                noteData = data;
                return i;
            }

            if (!_missingNoteLogged) {
                _missingNoteLogged = true;
                Plugin.Log.Warn($"[Replayer] Skipping unmatched replay notes. First missing note: {noteEvent.noteId} at {noteEvent.spawnTime:R}s.");
            }
            noteData = null;
            return startIndex;
        }

        #endregion

        #region Setup

        private bool _isInitialized;
        private bool _missingNoteLogged;

        public void Initialize() {
            if (_isInitialized) return;
#if LEGATO_BEFORE_MULTIPLAYER
            var notes = _beatmapData.beatmapLinesData
                .SelectMany(line => line.beatmapObjectsData)
                .OfType<NoteData>()
                .OrderBy(note => note.time);
            _generatedNoteDatas.AddRange(notes);
#else
            var beatmapItems = _beatmapData.allBeatmapDataItems;
            var noteDataList = CreateSortedNoteDataList(beatmapItems);
            _generatedNoteDatas.AddRange(noteDataList);
#endif
            _isInitialized = true;
        }

        #endregion

        #region Note Data

        private readonly List<NoteData> _generatedNoteDatas = new();

#if !LEGATO_BEFORE_MULTIPLAYER
        private class BeatmapDataItemsComparer : IComparer<BeatmapDataItem> {
            public int Compare(BeatmapDataItem left, BeatmapDataItem right) {
                return left.time > right.time ? 1 : left.time < right.time ? -1 : 0;
            }
        }

        private static readonly BeatmapDataItemsComparer beatmapItemsComparer = new();

        private static IEnumerable<NoteData> CreateSortedNoteDataList(IEnumerable<BeatmapDataItem> items) {
            var result = new List<NoteData>();
            foreach (var item in items) {
                switch (item) {
                    case NoteData data:
                        result.Add(data);
                        break;
                    case SliderData sliderData:
                        ConvertAndAddSliderData(sliderData, result);
                        break;
                }
            }
            result.Sort(beatmapItemsComparer);
            return result;

            static void ConvertAndAddSliderData(SliderData sliderData, ICollection<NoteData> list) {
                var sliceCount = sliderData.sliceCount;
                for (var i = 1; i < sliceCount; ++i) {
                    var lineIndex = i < sliceCount - 1 ? sliderData.headLineIndex : sliderData.tailLineIndex;
                    var noteLineLayer = i < sliceCount - 1 ? sliderData.headLineLayer : sliderData.tailLineLayer;
                    var time = Mathf.LerpUnclamped(sliderData.time, sliderData.tailTime, (float)i / (sliceCount - 1));
                    var sliderNoteData = NoteData.CreateBurstSliderNoteData(
                        time,
#if LEGATO_BEATMAP_OBJECT_BEAT
                        sliderData.beat,
#endif
#if LEGATO_BEATMAP_OBJECT_ROTATION
                        sliderData.rotation,
#endif
                        lineIndex,
                        noteLineLayer,
                        sliderData.headBeforeJumpLineLayer,
                        sliderData.colorType,
                        NoteCutDirection.Any,
                        1f
                    );
                    list.Add(sliderNoteData);
                }
            }
        }
#endif

        #endregion
    }
}
