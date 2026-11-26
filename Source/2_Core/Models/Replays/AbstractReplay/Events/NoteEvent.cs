using System.Runtime.InteropServices;

namespace BeatLeader.Models.AbstractReplay {
    [StructLayout(LayoutKind.Auto)]
    public readonly struct NoteEvent {
        public enum NoteEventType {
            Unknown = -1,
            GoodCut = 0,
            BadCut = 1,
            Miss = 2,
            BombCut = 3,
        }

        public NoteEvent(
            int noteId,
            float eventTime,
            float spawnTime,
            NoteEventType eventType,
            float beforeCutRating,
            float afterCutRating,
            NoteCutInfo noteCutInfo
        ) {
            this.noteId = noteId;
            this.eventTime = eventTime;
            this.spawnTime = spawnTime;
            this.eventType = eventType;
            this.beforeCutRating = beforeCutRating;
            this.afterCutRating = afterCutRating;
            this.noteCutInfo = noteCutInfo;
        }

#if LEGATO_BEFORE_MULTIPLAYER
        public float CutTime => noteCutInfo == null || eventType == NoteEventType.BombCut
            ? eventTime
            : spawnTime - noteCutInfo.timeDeviation;
#else
        public float CutTime => spawnTime - noteCutInfo.timeDeviation;
#endif

        public readonly int noteId;
        public readonly float eventTime;
        public readonly float spawnTime;
        public readonly NoteEventType eventType;
        public readonly float beforeCutRating;
        public readonly float afterCutRating;
        public readonly NoteCutInfo noteCutInfo;

        public NoteEvent MirrorX() {
            var nci = noteCutInfo;

#if LEGATO_BEFORE_MULTIPLAYER
            if (nci == null) return this;
            var saberType = nci.saberType == SaberType.SaberA ? SaberType.SaberB : SaberType.SaberA;
            var mirroredCutInfo = new NoteCutInfo(
                nci.speedOK, nci.directionOK, nci.saberTypeOK, nci.wasCutTooSoon,
                nci.saberSpeed, Legato.Geometry.VectorMirroring.MirrorX(nci.saberDir),
                saberType, nci.timeDeviation, -nci.cutDirDeviation,
                Legato.Geometry.VectorMirroring.MirrorX(nci.cutPoint),
                Legato.Geometry.VectorMirroring.MirrorX(nci.cutNormal),
                nci.swingRatingCounter, nci.cutDistanceToCenter);
#else
            var cutPoint = Legato.Geometry.VectorMirroring.MirrorX(nci.cutPoint);
            var cutNormal = Legato.Geometry.VectorMirroring.MirrorX(nci.cutNormal);
            var notePosition = Legato.Geometry.VectorMirroring.MirrorX(nci.notePosition);

            var cutDirDeviation = -nci.cutDirDeviation;
            var cutAngle = -nci.cutAngle;

            var saberDir = Legato.Geometry.VectorMirroring.MirrorX(nci.saberDir);
            var saberType = nci.saberType is SaberType.SaberB ? SaberType.SaberA : nci.saberType;

            var mirroredCutInfo = new NoteCutInfo(
                nci.noteData,
                nci.speedOK,
                nci.directionOK,
                nci.saberTypeOK,
                nci.wasCutTooSoon,
                nci.saberSpeed,
                saberDir,
                saberType,
                nci.timeDeviation,
                cutDirDeviation,
                cutPoint,
                cutNormal,
                nci.cutDistanceToCenter,
                cutAngle,
                nci.worldRotation,
                nci.inverseWorldRotation,
                nci.noteRotation,
                notePosition,
                nci.saberMovementData
            );
#endif

            return new NoteEvent(
                noteId,
                eventTime,
                spawnTime,
                eventType,
                beforeCutRating,
                afterCutRating,
                mirroredCutInfo
            );
        }
    }
}
