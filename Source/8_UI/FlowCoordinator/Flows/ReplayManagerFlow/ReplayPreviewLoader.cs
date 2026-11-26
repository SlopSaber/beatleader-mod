using System;
#if LEGATO_BEFORE_MULTIPLAYER
using System.Threading;
#endif
using BeatLeader.Models;
using HarmonyLib;
using Zenject;

namespace BeatLeader.UI.Hub {
    [HarmonyPatch]
    internal class ReplayPreviewLoader {
        #region Loader

        [Inject] private readonly SongPreviewPlayer _songPreviewPlayer = null!;
#if LEGATO_BEFORE_MULTIPLAYER
        private CancellationTokenSource? _nativePreviewLoad;
#else
        [Inject] private readonly AudioClipAsyncLoader _audioClipAsyncLoader = null!;
        [Inject] private readonly PerceivedLoudnessPerLevelModel _perceivedLoudnessPerLevelModel = null!;
#endif
        [Inject] private readonly BeatmapLevelsModel _beatmapLevelsModel = null!;
        [Inject] private readonly LevelCollectionViewController _levelCollectionViewController = null!;

        private string? _currentPreviewedLevelId;

        public async void LoadPreview(IReplayHeader header) {
            var hash = header.ReplayInfo.SongHash;
            if (_currentPreviewedLevelId == hash) return;
            //attempting to load
            var level = Legato.Beatmaps.NativeLevelAccess.Preview(_beatmapLevelsModel, hash);
            level ??= Legato.Beatmaps.NativeLevelAccess.Preview(_beatmapLevelsModel, CustomLevelLoader.kCustomLevelPrefixId + hash);
            //returning if failed
            if (level == null) return;
            _currentPreviewedLevelId = hash;
#if LEGATO_BEFORE_MULTIPLAYER
            _nativePreviewLoad?.Cancel();
            var load = new CancellationTokenSource();
            _nativePreviewLoad = load;
            try {
                var preview = await level.GetPreviewAudioClipAsync(load.Token);
                load.Token.ThrowIfCancellationRequested();
                if (preview == null) {
                    _currentPreviewedLevelId = null;
                    return;
                }

                _songPreviewPlayer.CrossfadeTo(preview, level.previewStartTime, level.previewDuration);
                InvokePatches(level);
            } catch (OperationCanceledException) {
                if (_nativePreviewLoad == load) _currentPreviewedLevelId = null;
            } catch (Exception ex) {
                if (_nativePreviewLoad == load) _currentPreviewedLevelId = null;
                Plugin.Log.Error(ex);
            } finally {
                if (_nativePreviewLoad == load) _nativePreviewLoad = null;
                load.Dispose();
            }
#else
            try {
                var preview = await _audioClipAsyncLoader.LoadPreview(level);
                var loudnessCorrection = _perceivedLoudnessPerLevelModel.GetLoudnessCorrectionByLevelId(level.levelID);
                _songPreviewPlayer.CrossfadeTo(
                    preview,
                    loudnessCorrection,
                    level.previewStartTime,
                    level.previewDuration,
                    () => _audioClipAsyncLoader.UnloadPreview(level)
                );
                InvokePatches(level);
            } catch (OperationCanceledException) {
                _currentPreviewedLevelId = null;
            }
#endif
        }

        public void StopPreview() {
#if LEGATO_BEFORE_MULTIPLAYER
            _nativePreviewLoad?.Cancel();
#endif
            _songPreviewPlayer.CrossfadeToDefault();
            _currentPreviewedLevelId = null;
        }

        #endregion

        #region Patches

        private static bool _blockInvocation;
        
        private void InvokePatches(BeatmapLevel beatmapLevel) {
            _blockInvocation = true;
            try {
                _levelCollectionViewController.HandleLevelCollectionTableViewDidSelectLevel(null, beatmapLevel);
            } finally {
                _blockInvocation = false;
            }
        }

        [HarmonyPatch(typeof(LevelCollectionViewController), nameof(LevelCollectionViewController.HandleLevelCollectionTableViewDidSelectLevel))]
        private static bool DidSelectLevelPrefix() {
            return !_blockInvocation;
        }

        #endregion
    }
}
