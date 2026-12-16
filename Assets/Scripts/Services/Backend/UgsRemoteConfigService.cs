using System;
using System.Threading;
using System.Threading.Tasks;
using Game.Services.Config;
using Game.Services.Analytics;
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

        private readonly IAnalyticsService analytics;
        private bool applied;
        private readonly UgsService ugs;
        private readonly ScriptableObjectConfigService config;

        public UgsRemoteConfigService(UgsService ugs, ScriptableObjectConfigService config, IAnalyticsService analytics)
        {
            this.analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
            this.ugs = ugs ?? throw new ArgumentNullException(nameof(ugs));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
        }

        // Called only for a successful remote response, never for cached settings.
        public bool ApplyAssignment(string assignmentId, int win, int lose, int baseCost)
        {
            if (applied || !config.ApplyRemoteEconomy(win, lose, baseCost)) return false;
            applied = true;
            analytics.ConfigAssigned(assignmentId, config.Economy.BattleRewards.Win);
            return true;
        }

        public async Task InitializeAsync(CancellationToken cancellation)
        {
            if (applied || cancellation.IsCancellationRequested || !ugs.IsSignedIn) return;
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
                ApplyAssignment(rc.assignmentId,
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
