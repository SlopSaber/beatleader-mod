using System.Collections.Generic;
using System.Linq;
using BeatLeader.Models;
using BeatLeader.Models.AbstractReplay;
using JetBrains.Annotations;
using UnityEngine;
using Replay = BeatLeader.Models.Replay.Replay;
using EyeTrackingData = BeatLeader.Models.Replay.EyeTrackingData;
using RNoteEventType = BeatLeader.Models.Replay.NoteEventType;
using RNoteCutInfo = BeatLeader.Models.Replay.NoteCutInfo;

namespace BeatLeader.Utils {
    [PublicAPI]
    public static class ReplayDataUtils {
        #region Encoding

        private class ReplayNoteComparator
#if !LEGATO_BEFORE_MULTIPLAYER
            (bool acceptLegacyArcTail = false)
#endif
            : IReplayNoteComparator {
            public virtual bool Compare(NoteEvent noteEvent, NoteData noteData) {
                var id = noteEvent.noteId;
                var matches = id == noteData.ComputeNoteId()
                    || id == noteData.ComputeNoteId(true, false)
                    || id == noteData.ComputeNoteId(true, true)
                    || id == noteData.ComputeNoteId(false, true)
                    || id == noteData.ComputeNoteId(false, false, true);
#if LEGATO_BEFORE_MULTIPLAYER
                // Arc endpoints and chain heads are ordinary notes in the projected chart.
                // Chain links have no native note to match.
                var scoringKind = id / 10000;
                return matches || (scoringKind is 4 or 5 or 6 or 8 or 9 or 11 or 12 &&
                    noteData.noteType != NoteType.Bomb && id % 10000 == noteData.ComputeNoteId(noScoring: true));
#else
                return matches || (acceptLegacyArcTail && MatchesLegacyChainHeadArcTail(id, noteData));
#endif
            }
        }

        private class MirroredReplayNoteComparator
#if !LEGATO_BEFORE_MULTIPLAYER
            (bool acceptLegacyArcTail = false) : ReplayNoteComparator(acceptLegacyArcTail) {
#else
            : ReplayNoteComparator {
#endif
            public override bool Compare(NoteEvent noteEvent, NoteData noteData) {
#if LEGATO_BEFORE_MULTIPLAYER
                var mirroredNoteData = (NoteData)noteData.GetCopy();
                mirroredNoteData.MirrorLineIndex(4);
                mirroredNoteData.SwitchNoteType();
                mirroredNoteData.MirrorTransformCutDirection();
#else
                var mirroredNoteData = noteData.CopyWith();

                // It's hardcoded in game as 4 too on level JSON load.
                // But it's a variable for BeatmapData, so could change in future!
                mirroredNoteData.Mirror(4);
#endif

                return base.Compare(noteEvent, mirroredNoteData);
            }
        }

        public static readonly IReplayNoteComparator BasicReplayNoteComparator = new ReplayNoteComparator();
        public static readonly IReplayNoteComparator MirroringReplayNoteComparator = new MirroredReplayNoteComparator();
#if LEGATO_BEFORE_MULTIPLAYER
        private static readonly IReplayNoteComparator LegacyReplayNoteComparator = BasicReplayNoteComparator;
        private static readonly IReplayNoteComparator LegacyMirroringReplayNoteComparator = MirroringReplayNoteComparator;
#else
        private static readonly IReplayNoteComparator LegacyReplayNoteComparator = new ReplayNoteComparator(true);
        private static readonly IReplayNoteComparator LegacyMirroringReplayNoteComparator = new MirroredReplayNoteComparator(true);

        private static bool MatchesLegacyChainHeadArcTail(int id, NoteData noteData) {
            if (noteData.scoringType != Legato.Gameplay.NativeScoring.ChainHeadArcTail) return false;
            var arcTailScoring = ((int)Legato.Gameplay.NativeScoring.ArcTail + 2) * 10000;
            return id == arcTailScoring + noteData.ComputeNoteId(noScoring: true);
        }
#endif

        public static IReplay ConvertToAbstractReplay(Replay replay, IPlayer? player, BattleRoyaleReplayData? optionalData, bool mirrorX) {
            var replayData = replay.info;
            var failed = replayData.failTime is not 0;
            if (mirrorX) {
                replay.info.leftHanded = false;
            }
            var creplayData = new GenericReplayData(
                failed ? replayData.failTime : replay.frames.LastOrDefault()?.time ?? 0,
                failed ? ReplayFinishType.Failed : ReplayFinishType.Cleared,
                int.Parse(replayData.timestamp),
                replayData.leftHanded,
                replayData.jumpDistance,
                replay.heights.Count == 0 ? replayData.height : null,
                replay.GetModifiersFromReplay(),
                player,
                replay.info.GetPracticeSettingsFromInfo()
            ) { RecorderVersion = replayData.version };

            var frames = replay.frames.Select(x => {
                    var frame = new PlayerMovementFrame(
                        x.time,
                        new() {
                            position = (Vector3)x.head.position,
                            rotation = (Quaternion)x.head.rotation
                        },
                        new() {
                            position = (Vector3)x.leftHand.position,
                            rotation = (Quaternion)x.leftHand.rotation
                        },
                        new() {
                            position = (Vector3)x.rightHand.position,
                            rotation = (Quaternion)x.rightHand.rotation
                        }
                    );

                    return mirrorX ? frame.MirrorX() : frame;
                }
            );

            var notes = replay.notes.Select(x => {
                    var evt = new NoteEvent(
                        x.noteID,
                        x.eventTime,
                        x.spawnTime,
                        (NoteEvent.NoteEventType)x.eventType,
                        x.noteCutInfo?.beforeCutRating ?? 0,
                        x.noteCutInfo?.afterCutRating ?? 0,
                        x.eventType == RNoteEventType.bomb ? RNoteCutInfo.BombNoteCutInfo :
                        x.noteCutInfo != null ? RNoteCutInfo.Convert(x.noteCutInfo) : default
                    );

                    return mirrorX ? evt.MirrorX() : evt;
                }
            );

            var walls = replay.walls.Select(static x => new WallEvent(x.wallID, x.energy, x.time, x.spawnTime));
            var pauses = replay.pauses.Select(static x => new PauseEvent(x.time, x.duration));

            var heights = replay.heights.Count is 0 ? null :
                replay.heights.Select(static x => new HeightEvent(x.time, x.height));

            var gameVersion = replayData.gameVersion?.Split('_')[0];
            var acceptLegacyArcTail = System.Version.TryParse(gameVersion, out var version) &&
                (version.Major == 0 || (version.Major == 1 && version.Minor < 40));
            var comparator = acceptLegacyArcTail
                ? (mirrorX ? LegacyMirroringReplayNoteComparator : LegacyReplayNoteComparator)
                : (mirrorX ? MirroringReplayNoteComparator : BasicReplayNoteComparator);

            return new GenericReplay(
                creplayData,
                comparator,
                optionalData,
                frames.ToArray(),
                notes.ToArray(),
                walls.ToArray(),
                pauses.ToArray(),
                heights?.ToArray(),
                mirrorX ? MirrorCustomData(replay.customData) : replay.customData
            );
        }

        private static Dictionary<string, byte[]> MirrorCustomData(Dictionary<string, byte[]> customData) {
            if (!customData.TryGetValue(EyeTrackingData.CustomDataKey, out var bytes) || EyeTrackingData.Decode(bytes) is not { } eyeTracking) {
                return customData;
            }
            eyeTracking.MirrorX();
            return new(customData) { [EyeTrackingData.CustomDataKey] = eyeTracking.Encode() };
        }

        #endregion

        #region Data Management

        private static GameplayModifiers.SongSpeed SongSpeedFromModifiers(string modifiers) {
            // Exact match, custom speed modifiers like BFS and BSF contain the base-game codes
            var codes = modifiers.Split(',');
            if (codes.Contains("SS")) return GameplayModifiers.SongSpeed.Slower;
#if !LEGATO_BEFORE_MULTIPLAYER
            if (codes.Contains("SF")) return GameplayModifiers.SongSpeed.SuperFast;
#endif
            if (codes.Contains("FS")) return GameplayModifiers.SongSpeed.Faster;

            return GameplayModifiers.SongSpeed.Normal;
        }

        private static GameplayModifiers GetModifiersFromReplay(this Replay replay) {
            var modifiers = replay.info.modifiers;

#if LEGATO_BEFORE_MULTIPLAYER
            var codes = new HashSet<string>(modifiers.Split(','));
            return new GameplayModifiers {
                energyType = codes.Contains("BE") ? GameplayModifiers.EnergyType.Battery : GameplayModifiers.EnergyType.Bar,
                noFail = codes.Contains("NF"),
                instaFail = codes.Contains("IF"),
                failOnSaberClash = codes.Contains("CS"),
                enabledObstacleType = codes.Contains("NO") ? GameplayModifiers.EnabledObstacleType.NoObstacles : GameplayModifiers.EnabledObstacleType.All,
                noBombs = codes.Contains("NB"),
                fastNotes = codes.Contains("FN"),
                strictAngles = codes.Contains("SA"),
                disappearingArrows = codes.Contains("DA"),
                songSpeed = SongSpeedFromModifiers(modifiers),
                noArrows = codes.Contains("NA"),
                ghostNotes = codes.Contains("GN")
            };
#else
            return new(
                energyType: modifiers.Contains("BE") ? GameplayModifiers.EnergyType.Battery : GameplayModifiers.EnergyType.Bar,
                noFailOn0Energy: modifiers.Contains("NF"),
                instaFail: modifiers.Contains("IF"),
                failOnSaberClash: modifiers.Contains("CS"),
                enabledObstacleType: modifiers.Contains("NO") ? GameplayModifiers.EnabledObstacleType.NoObstacles : GameplayModifiers.EnabledObstacleType.All,
                noBombs: modifiers.Contains("NB"),
                fastNotes: false,
                strictAngles: modifiers.Contains("SA"),
                disappearingArrows: modifiers.Contains("DA"),
                songSpeed: SongSpeedFromModifiers(modifiers),
                noArrows: modifiers.Contains("NA"),
                ghostNotes: modifiers.Contains("GN"),
                proMode: modifiers.Contains("PM"),
                zenMode: false,
                smallCubes: modifiers.Contains("SC")
            );
#endif
        }

        private static PracticeSettings? GetPracticeSettingsFromInfo(this Models.Replay.ReplayInfo info) {
#if LEGATO_BEFORE_MULTIPLAYER
            if (info.speed == 0f && info.modifiers.Split(',').Contains("SF")) {
                return new PracticeSettings(info.startTime, 1.5f);
            }
#endif
            return info.failTime != 0 || info.startTime != 0 || info.speed != 0 ? new(
                info.startTime,
                info.speed is var speed && speed == 0 ? 1 : speed
            ) : null;
        }

        #endregion

        #region Computing

        public static int ComputeObstacleId(this ObstacleData obstacleData) {
#if LEGATO_BEFORE_MULTIPLAYER
            var type = obstacleData.obstacleType;
#else
            var type = obstacleData.type;
#endif
            return obstacleData.lineIndex * 100 + (int)type * 10 + obstacleData.width;
        }

        public static int ComputeNoteId(
                this NoteData noteData, 
                bool noScoring = false, 
                bool altScoring = false,
                bool legacyScoring = false) {
#if LEGATO_BEFORE_MULTIPLAYER
            var isBomb = noteData.noteType == NoteType.Bomb;
            var colorType = (int)noteData.noteType;
            if (isBomb && !altScoring && !noScoring) colorType = -1;

            // Later recordings add the scoring kind. Stock 1.11.1 notes have no arc or chain scores.
            var scoringPart = noScoring ? 0 : (isBomb ? 20000 : 30000);
#else
            // Bombs may have both correct values as well as default.
            var colorType = altScoring && noteData.colorType == ColorType.None ? 3 : (int)noteData.colorType;
            
            // Pre 1.20 replays has no scoring in ID
            var scoringPart = noScoring ? 0 : ((int)noteData.scoringType + 2) * 10000;

            // Pre 1.40 replays has no V3 combination scoring
            if (legacyScoring) {
                switch (noteData.scoringType) {
                    case Legato.Gameplay.NativeScoring.ArcHeadArcTail:
                        scoringPart = ((int)Legato.Gameplay.NativeScoring.ArcTail + 2) * 10000;
                        break;
                    case Legato.Gameplay.NativeScoring.ChainHeadArcTail:
                        scoringPart = ((int)Legato.Gameplay.NativeScoring.ChainHead + 2) * 10000;
                        break;
                    case Legato.Gameplay.NativeScoring.ChainLinkArcHead:
                        scoringPart = ((int)Legato.Gameplay.NativeScoring.ChainLink + 2) * 10000;
                        break;
                    case Legato.Gameplay.NativeScoring.ChainHeadArcHead:
                        scoringPart = ((int)Legato.Gameplay.NativeScoring.ArcHead + 2) * 10000;
                        break;
                    case Legato.Gameplay.NativeScoring.ChainHeadArcHeadArcTail:
                        scoringPart = ((int)Legato.Gameplay.NativeScoring.ArcTail + 2) * 10000;
                        break;
                    default:
                        break;
                }
            }

            // Notes that are both chain and arc head have undefined scoring type priority
            // Bools are reused for compactness
            if (altScoring) {
                if (noteData.scoringType == Legato.Gameplay.NativeScoring.ChainHeadArcHead) {
                    scoringPart = ((int)Legato.Gameplay.NativeScoring.ChainHead + 2) * 10000;
                }

                if (noteData.scoringType == Legato.Gameplay.NativeScoring.ChainHeadArcHeadArcTail) {
                    scoringPart = ((int)Legato.Gameplay.NativeScoring.ArcHead + 2) * 10000;
                }
            }
#endif

            return scoringPart
                + noteData.lineIndex * 1000
                + (int)noteData.noteLineLayer * 100
                + colorType * 10
                + (int)noteData.cutDirection;
        }

        

        #endregion
    }
}
