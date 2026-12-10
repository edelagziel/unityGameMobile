using System;
using System.Threading;
using System.Threading.Tasks;
using Game.Services.Config;
using Unity.Services.RemoteConfig;
using UnityEngine;

namespace Game.Services.Backend
{
    /// <summary>
    /// Fetches the economy keys (win, lose, baseCost) from Remote Config once in Bootstrap, after sign-in.
    /// Missing keys, offline or a failed fetch keep the values from EconomyConfig.asset.
    /// </summary>
    public sealed class UgsRemoteConfigService : IInitializableService
    {
        private struct UserAttributes { }
        private struct AppAttributes { }

        private readonly UgsService ugs;
        private readonly ScriptableObjectConfigService config;

        public UgsRemoteConfigService(UgsService ugs, ScriptableObjectConfigService config)
        {
            this.ugs = ugs ?? throw new ArgumentNullException(nameof(ugs));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public async Task InitializeAsync(CancellationToken cancellation)
        {
            if (cancellation.IsCancellationRequested || !ugs.IsSignedIn) return;
            try
            {
                await RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes());
                if (cancellation.IsCancellationRequested) return;

                var rc = RemoteConfigService.Instance.appConfig;
                if (rc.origin != ConfigOrigin.Remote || RemoteConfigService.Instance.requestStatus != ConfigRequestStatus.Success)
                {
                    Debug.LogWarning("Remote Config: fetch unsuccessful, keeping local economy.");
                    return;
                }

                var defaults = config.Economy;
                config.ApplyRemoteEconomy(
                    rc.GetInt("win", defaults.BattleRewards.Win),
                    rc.GetInt("lose", defaults.BattleRewards.Lose),
                    rc.GetInt("baseCost", defaults.Upgrade.BaseCost));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Remote Config: keeping local economy. {exception.Message}");
            }
        }
    }
}
