using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using BeatLeader.Models;
using BeatLeader.Utils;
using BeatLeader.WebRequests;
#if !LEGATO_BEFORE_MULTIPLAYER
using BS_Utils.Gameplay;
#endif
using IPA.Utilities.Async;
using UnityEngine;

namespace BeatLeader.API {
    internal static class Authentication {
        #region Platform

        public enum AuthPlatform {
            Undefined,
            Steam,
            OculusPC
        }

        public static AuthPlatform Platform { get; private set; }

        public static void SetPlatform(AuthPlatform platform) {
            Platform = platform;
        }

        public static Task<string?> PlatformTicket() {
            // platform APIs are accessible from the main thread only
            return UnityMainThreadTaskScheduler.Factory.StartNew(PlatformTicketInternal).Unwrap();
        }

        private static async Task<string?> PlatformTicketInternal() {
#if !LEGATO_BEFORE_MULTIPLAYER
            await GetUserInfo.GetUserAsync();
#endif

            var platform = Resources.FindObjectsOfTypeAll<PlatformLeaderboardsModel>()
                .Select(Legato.Platform.PlatformAuthentication.FromLeaderboards)
                .Last(model => model.Available);
            return (await platform.GetCredentials()).Proof;
        }

        #endregion

        #region Login

        private static TaskCompletionSource<bool> _taskSource = new();
        private static bool _signedIn;
        private static Task? _loginTask;

        public static void ResetLogin() {
            WebRequestFactory.CookieContainer.SetCookies(new Uri(BLConstants.BEATLEADER_API_URL), "");
            _signedIn = false;
            // Preserve existing waiters while a login attempt is still running.
            if (_taskSource.Task.IsCompleted) _taskSource = new();
        }

        public static Task<bool> WaitLogin() {
            return _taskSource.Task;
        }

        public static Task Login() {
            if (_signedIn) return Task.CompletedTask;
            if (_loginTask is { IsCompleted: false }) return _loginTask;
            if (_taskSource.Task.IsCompleted) _taskSource = new();
            return _loginTask = CompleteLogin();
        }

        private static async Task CompleteLogin() {
            try {
                await LoginInternal();
            } catch (Exception exception) {
                Plugin.Log.Warn($"Login failed: {exception.Message}");
            } finally {
                _taskSource.TrySetResult(_signedIn);
            }
        }

        private static async Task LoginInternal() {

            if (!TryGetPlatformProvider(Platform, out var provider)) {
                Plugin.Log.Debug("Login failed! Unknown platform");
                return;
            }

            IWebRequest<object> result;
            if (Platform == AuthPlatform.Steam) {
                result = await SendSteamLogin(provider!);
            } else {
                var authToken = await PlatformTicket();
                if (authToken == null) {
                    Plugin.Log.Debug("Login failed! No auth token");
                    return;
                }
                result = await AuthRequest.Send(authToken, provider!).Join();
            }

            switch ((int)result.RequestStatusCode) {
                case 200:
                    Plugin.Log.Info("Login successful!");
                    ShareCookiesBetweenServers();
                    _signedIn = true;
                    _taskSource.TrySetResult(true);
                    break;
                
                case BLConstants.MaintenanceStatus:
                    Plugin.Log.Debug("Login failed! Maintenance");
                    break;
                
                default:
                    Plugin.Log.Debug($"Login failed! status: {result.RequestStatusCode} error: {result.FailReason}");
                    break;
            }
        }

        // The session cookie is bound to the host it was issued for,
        // so it is copied to the other servers to keep the session alive after a domain switch
        private static void ShareCookiesBetweenServers() {
            var container = WebRequestFactory.CookieContainer;
            var sourceUri = new Uri(BLConstants.BEATLEADER_API_URL);
            var cookies = container.GetCookies(sourceUri);

            foreach (var server in BeatLeaderServerUtils.ServerOptions) {
                var targetUri = new Uri(server.GetAPIUrl());
                if (targetUri.Host == sourceUri.Host) continue;

                foreach (Cookie cookie in cookies) {
                    container.Add(targetUri, new Cookie(cookie.Name, cookie.Value, cookie.Path) {
                        Secure = cookie.Secure,
                        HttpOnly = cookie.HttpOnly,
                        Expires = cookie.Expires
                    });
                }
            }
        }

        private static async Task<IWebRequest<object>> SendSteamLogin(string provider) {
            using var ticket = await Legato.Platform.SteamWebTicket.Create(string.Empty, TimeSpan.FromSeconds(15));
            return await AuthRequest.Send(ticket.Token, provider).Join();
        }

        private static bool TryGetPlatformProvider(AuthPlatform platform, out string? provider) {
            switch (platform) {
                case AuthPlatform.Steam:
                    provider = "steamTicket";
                    return true;
                
                case AuthPlatform.OculusPC:
                    provider = "oculusTicket";
                    return true;
                
                case AuthPlatform.Undefined:
                default:
                    provider = null;
                    return false;
            }
        }

        #endregion
    }
}
