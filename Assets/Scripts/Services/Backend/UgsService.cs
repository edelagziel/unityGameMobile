using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;

namespace Game.Services.Backend
{
    /// <summary>
    /// Connects the game to Unity Gaming Services (UGS): starts the services in the
    /// development environment and signs the player in anonymously.
    /// Runs first in Bootstrap, because Cloud Save and Remote Config need a signed-in player.
    /// Never throws for network problems: offline, the game goes on with the local save.
    /// </summary>
    public sealed class UgsService : IInitializableService
    {
        // Must match the environment name in the Unity Dashboard exactly. No name = production.
        private const string EnvironmentName = "development";

        private Task<bool> signingIn;

        public bool IsSignedIn =>
            UnityServices.State == ServicesInitializationState.Initialized
            && AuthenticationService.Instance.IsSignedIn;

        /// <summary>The player's ID from Authentication, or null when not signed in (offline).</summary>
        public string PlayerId => IsSignedIn ? AuthenticationService.Instance.PlayerId : null;

        public Task InitializeAsync(CancellationToken cancellation) => TrySignInAsync();

        /// <summary>
        /// Starts the services and signs in, if that has not happened yet. Returns false when offline.
        /// Called at startup, and again before a cloud save after the game started offline.
        /// </summary>
        public Task<bool> TrySignInAsync()
        {
            if (IsSignedIn) return Task.FromResult(true);
            // One attempt at a time: a second caller waits for the attempt already running.
            if (signingIn == null || signingIn.IsCompleted) signingIn = SignInAsync();
            return signingIn;
        }

        /// <summary>
        /// Adds a username and password to the player who is signed in now (slide 18).
        /// The Player ID stays the same, so the progress is kept. Returns an error message, or null.
        /// </summary>
        public async Task<string> AddUsernamePasswordAsync(string username, string password)
        {
            if (!await TrySignInAsync()) return OfflineMessage;
            try
            {
                await AuthenticationService.Instance.AddUsernamePasswordAsync(username, password);
                Debug.Log($"UGS: username '{username}' added to player {PlayerId}");
                return null;
            }
            catch (Exception exception)
            {
                return ErrorMessage(exception);
            }
        }

        /// <summary>
        /// Switches to the account with this username and password, e.g. after a reinstall (slide 18).
        /// The game has already signed in a new anonymous player, so it signs out first.
        /// Returns an error message, or null. On failure the anonymous player of this install comes back.
        /// </summary>
        public async Task<string> SignInWithUsernamePasswordAsync(string username, string password)
        {
            if (!await TrySignInAsync()) return OfflineMessage;
            var auth = AuthenticationService.Instance;
            try
            {
                auth.SignOut(); // keeps this install's session token, so we can come back to it
                await auth.SignInWithUsernamePasswordAsync(username, password);
                Debug.Log($"UGS: signed in to '{username}', player {auth.PlayerId}");
                return null;
            }
            catch (Exception exception)
            {
                try
                {
                    if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
                }
                catch (Exception again)
                {
                    Debug.LogWarning($"UGS: could not sign the anonymous player back in. {again.Message}");
                }
                return ErrorMessage(exception);
            }
        }

        private const string OfflineMessage = "Offline: connect to the internet and try again.";

        private static string ErrorMessage(Exception exception)
        {
            Debug.LogWarning($"UGS: account request failed. {exception.Message}");
            return exception is RequestFailedException failed && failed.ErrorCode == CommonErrorCodes.TransportError
                ? OfflineMessage
                : exception.Message;
        }

        private static async Task<bool> SignInAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    var options = new InitializationOptions().SetEnvironmentName(EnvironmentName);
                    await UnityServices.InitializeAsync(options);
                }

                // The session token from the last launch is kept on the device,
                // so after the first launch this signs in the same player again.
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                Debug.Log($"UGS: signed in as {AuthenticationService.Instance.PlayerId} ({EnvironmentName})");
                return true;
            }
            catch (Exception exception)
            {
                // Offline is normal (airplane mode, no Wi-Fi, services down): log it and keep playing.
                Debug.LogWarning($"UGS: offline, playing with the local save. {exception.Message}");
                return false;
            }
        }
    }
}
