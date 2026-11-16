#if BEAT_SABER_1_29_0
using BeatLeader.UI.Hub;
using HarmonyLib;

namespace BeatLeader {
    [HarmonyPatch(typeof(EditAvatarViewController), "SaveAvatar")]
    internal static class HubAvatarSavePatch {
        private static bool Prefix(EditAvatarViewController __instance) =>
            !__instance._avatarDataModel.GetComponentInParent<BeatLeaderHubAvatarController>();
    }
}
#endif
