#if !BEAT_SABER_1_29_0
using BeatSaber.BeatAvatarSDK;
#endif
using JetBrains.Annotations;
using UnityEngine;

namespace BeatLeader.Models.AbstractReplay {
    [PublicAPI]
    public readonly struct BattleRoyaleReplayData {
        public BattleRoyaleReplayData(AvatarData? avatarData, Color? accentColor) {
            AvatarData = avatarData;
            AccentColor = accentColor;
        }

        public readonly AvatarData? AvatarData;
        public readonly Color? AccentColor;
    }
}