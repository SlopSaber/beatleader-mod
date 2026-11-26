using System;
using System.Linq;
using BeatLeader.Models;
using BeatLeader.Models.AbstractReplay;
#if LEGATO_BEFORE_MULTIPLAYER
using Legato.Gameplay;
#endif
using UnityEngine;
#if !LEGATO_BEFORE_MULTIPLAYER
using static NoteData;
#endif

namespace BeatLeader.Utils {
    internal static class AbstractReplayUtils {
        #region Other

        public static PlayerSpecificSettings GetPlayerSettingsByReplay(this PlayerSpecificSettings settings, IReplay replay) {
#if LEGATO_BEFORE_MULTIPLAYER
            return LegacyReplayLifecycle.PlayerSettings(settings, replay.ReplayData.LeftHanded, replay.ReplayData.FixedHeight);
#else
            return settings.CopyWith(replay.ReplayData.LeftHanded, replay.ReplayData.FixedHeight, replay.ReplayData.FixedHeight is null);
#endif
        }

        #endregion

        #region Playback

#if LEGATO_BEFORE_MULTIPLAYER
        internal static NoteCutInfo? CreateLegacyReplayCut(this NoteEvent note) {
            var cut = note.noteCutInfo;
            var goodCut = note.eventType == NoteEvent.NoteEventType.GoodCut;
            if (cut == null || goodCut != cut.allIsOK) return null;

            return LegacyReplayGameplay.CopyCut(cut, goodCut, note.beforeCutRating, note.afterCutRating);
        }
#else
        public static NoteCutInfo SaturateNoteCutInfo(this NoteCutInfo cutInfo, NoteData data) {
            return new NoteCutInfo(
                data,
                cutInfo.speedOK,
                cutInfo.directionOK,
                cutInfo.saberTypeOK,
                cutInfo.wasCutTooSoon,
                cutInfo.saberSpeed,
                cutInfo.saberDir,
                cutInfo.saberType,
                cutInfo.timeDeviation,
                cutInfo.cutDirDeviation,
                cutInfo.cutPoint,
                cutInfo.cutNormal,
                cutInfo.cutDistanceToCenter,
                cutInfo.cutAngle,
                cutInfo.worldRotation,
                cutInfo.inverseWorldRotation,
                cutInfo.noteRotation,
                cutInfo.notePosition,
                cutInfo.saberMovementData
            );
        }
#endif

        #endregion

#if !LEGATO_BEFORE_MULTIPLAYER
        #region Calculation

        public static int CalculateScoreForNote(NoteEvent note, ScoringType scoringType) {
            if (note.eventType != NoteEvent.NoteEventType.GoodCut) {
                return note.eventType switch {
                    NoteEvent.NoteEventType.BadCut  => -2,
                    NoteEvent.NoteEventType.Miss    => -3,
                    NoteEvent.NoteEventType.BombCut => -4,
                    _                               => -1
                };
            }

            var (before, after, acc) = CalculateCutScoresForNote(note, scoringType);
            return before + after + acc;
        }

        public static (int, int, int) CalculateCutScoresForNote(NoteEvent note, ScoringType scoringType) {
            var cut = note.noteCutInfo;
            double beforeCutRawScore = 0;
            if (scoringType != Legato.Gameplay.NativeScoring.ChainLink) {
                beforeCutRawScore = scoringType switch {
                    Legato.Gameplay.NativeScoring.ArcTail => 70,
                    _                   => Mathf.Clamp(Mathf.Round(70 * note.beforeCutRating), 0, 70)
                };
            }
            double afterCutRawScore = 0;
            if (scoringType != Legato.Gameplay.NativeScoring.ChainLink) {
                afterCutRawScore = scoringType switch {
                    Legato.Gameplay.NativeScoring.ChainHead => 0,
                    Legato.Gameplay.NativeScoring.ArcHead   => 30,
                    _                     => Mathf.Clamp(Mathf.Round(30 * note.afterCutRating), 0, 30)
                };
            }
            double cutDistanceRawScore;
            if (scoringType == Legato.Gameplay.NativeScoring.ChainLink) {
                cutDistanceRawScore = 20;
            } else {
                double num = 1 - Mathf.Clamp01(cut.cutDistanceToCenter / 0.3f);
                cutDistanceRawScore = Math.Round(15 * num);
            }
            return ((int)beforeCutRawScore, (int)afterCutRawScore, (int)cutDistanceRawScore);
        }

        #endregion
#endif
    }
}
