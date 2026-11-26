#if LEGATO_BEFORE_MULTIPLAYER
using BeatLeader.Models.Replay;
using Legato.Platform;

namespace BeatLeader.Core.Managers.ReplayEnhancer {
    internal static class UserEnhancer {
        internal static void Enhance(Replay replay, UserIdentity? user) {
            replay.info.playerID = string.Empty;
            replay.info.playerName = string.Empty;
            replay.info.platform = string.Empty;
            if (user == null || string.IsNullOrEmpty(user.UserId) || user.UserId == "0") return;
            var platform = user.Platform switch {
                AuthenticationPlatform.Steam => "steam",
                AuthenticationPlatform.Meta => "oculuspc",
                _ => null
            };
            if (platform == null) return;
            replay.info.playerID = user.UserId;
            replay.info.playerName = user.DisplayName ?? string.Empty;
            replay.info.platform = platform;
        }
    }
}
#else
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BeatLeader.Models.Replay;
using IPA.Utilities;
using UnityEngine;

namespace BeatLeader.Core.Managers.ReplayEnhancer
{
    class UserEnhancer
    {
        private static readonly FieldAccessor<PlatformLeaderboardsModel, NativePlatformService>.Accessor AccessPlatformUserModel;
        private static readonly object getUserLock = new object();

        static string userName = null;
        static string userID = null;
        static string userPlatform = null;

        private static UserInfo getUserTask;
        private static NativePlatformService _platformUserModel;

        static UserEnhancer()
        {
            try
            {
                AccessPlatformUserModel = FieldAccessor<PlatformLeaderboardsModel, NativePlatformService>.GetAccessor(
#if LEGATO_PLATFORM_USER_MODEL
                    "_platformUserModel"
#else
                    "_platform"
#endif
                );
            }
            catch (Exception ex)
            {
                Plugin.Log.Error($"Error getting PlatformUserModel, GetUserInfo is unavailable: {ex.Message}");
                Plugin.Log.Debug(ex);
            }
        }

        public static void Enhance(Replay replay)
        {
            GetUser();
            replay.info.playerID = userID;
            replay.info.platform = userPlatform;
            replay.info.playerName = userName;
        }

        public static UserInfo GetUser()
        {
            try
            {
                lock (getUserLock)
                {
                    NativePlatformService platformUserModel = GetPlatformUserModel();
                    if (platformUserModel == null)
                    {
                        Plugin.Log.Error("IPlatformUserModel not found, cannot update user info.");
                        return null;
                    }
                    if (getUserTask == null)
                        getUserTask = InternalGetUser();
                }
                return getUserTask;
            }
            catch (Exception ex)
            {
                Plugin.Log.Error($"Error retrieving UserInfo: {ex.Message}.");
                Plugin.Log.Debug(ex);
                throw;
            }
        }

        private static UserInfo InternalGetUser()
        {
#if LEGATO_PLATFORM_USER_MODEL
#if BEAT_SABER_1_29_0
            var task = _platformUserModel.GetUserInfo();
#else
            var task = _platformUserModel.GetUserInfo(CancellationToken.None);
#endif
            if (!task.IsCompleted) { CompleteUser(task); return null; }
            UserInfo userInfo = task.GetAwaiter().GetResult();
#else
            UserInfo userInfo = new UserInfo(_platformUserModel.key switch {
                "steam" => UserInfo.Platform.Steam,
                "oculus" => UserInfo.Platform.Oculus,
                "oculus-mock" => UserInfo.Platform.Oculus,
                "mock" => UserInfo.Platform.Test,
                _ => throw new NotImplementedException(),
            }, _platformUserModel.user.userId.ToString(), _platformUserModel.user.displayName);
#endif

            if (userInfo != null)
            {
                Plugin.Log.Debug($"UserInfo found: {userInfo.platformUserId}: {userInfo.userName} on {userInfo.platform}");
                userName = userInfo.userName;
                userID = userInfo.platformUserId;
                if (userInfo.platform == UserInfo.Platform.Steam)
                    userPlatform = "steam";
                else if (userInfo.platform == UserInfo.Platform.Oculus)
                    userPlatform = "oculuspc";
            }
            else
                throw new InvalidOperationException("UserInfo is null.");
            return userInfo;
        }

#if LEGATO_PLATFORM_USER_MODEL
        private static async void CompleteUser(Task<UserInfo> task) {
            try {
                var info = await task;
                lock (getUserLock) {
                    getUserTask = info;
                    userName = info.userName;
                    userID = info.platformUserId;
                    userPlatform = info.platform == UserInfo.Platform.Steam ? "steam" : "oculuspc";
                }
            } catch (Exception error) { Plugin.Log.Error(error); }
        }
#endif
        internal static NativePlatformService GetPlatformUserModel()
        {
            if (_platformUserModel != null)
                return _platformUserModel;
            try
            {
                // Need to check for null because there's multiple PlatformLeaderboardsModels (at least sometimes), and one has a null IPlatformUserModel with 'vrmode oculus'
                var leaderboardsModel = Resources.FindObjectsOfTypeAll<PlatformLeaderboardsModel>().Where(p => AccessPlatformUserModel(ref p) != null).LastOrDefault();
                NativePlatformService platformUserModel = null;
                if (leaderboardsModel == null)
                {
                    Plugin.Log.Error("Could not find a 'PlatformLeaderboardsModel', GetUserInfo unavailable.");
                    return null;
                }
                if (AccessPlatformUserModel == null)
                {
                    Plugin.Log.Error("Accessor for 'PlatformLeaderboardsModel._platformUserModel' is null, GetUserInfo unavailable.");
                    return null;
                }

                platformUserModel = AccessPlatformUserModel(ref leaderboardsModel);
                _platformUserModel = platformUserModel;
            }
            catch (Exception ex)
            {
                Plugin.Log.Error($"Error getting 'IPlatformUserModel', GetUserInfo unavailable: {ex.Message}");
                Plugin.Log.Debug(ex);
            }
            return _platformUserModel;
        }
    }
}
#endif
