using System;
using System.Threading;
using System.Threading.Tasks;
using Game.Services.Config;
using UnityEngine;

namespace Game.Services.Analytics
{
    public sealed class UgsAnalyticsService : IAnalyticsService, IInitializableService
    {
        private readonly IAnalyticsClient client;
        private bool initialized;
        private bool ready;

        public UgsAnalyticsService(IAnalyticsClient client) =>
            this.client = client ?? throw new ArgumentNullException(nameof(client));

        public Task InitializeAsync(CancellationToken cancellation)
        {
            if (initialized || cancellation.IsCancellationRequested) return Task.CompletedTask;
            initialized = true;
            try { ready = client.Initialize(); }
            catch (Exception exception) { Debug.LogWarning($"Analytics: unavailable. {exception.Message}"); }
            return Task.CompletedTask;
        }

        public void BattleStarted() => Record(() => new BattleStartedEvent());
        public void BattleCompleted(BattleOutcome outcome, int durationSec, int cashEarned) =>
            Record(() => new BattleCompletedEvent(outcome == BattleOutcome.Win, durationSec, cashEarned));
        public void SkillTreeOpened() => Record(() => new SkillTreeOpenedEvent());
        public void ShopOpened() => Record(() => new ShopOpenedEvent());
        public void UpgradeBought(string upgradeId, int price, int newLevel) =>
            Record(() => new UpgradeBoughtEvent(upgradeId, price, newLevel));
        public void CashEarned(int amount, string source) => Record(() => new CashEarnedEvent(amount, source));
        public void ConfigAssigned(string assignmentId, int winReward)
        {
            if (!string.IsNullOrWhiteSpace(assignmentId)) Record(() => new ConfigAssignedEvent(assignmentId, winReward));
        }

        private void Record(Func<AnalyticsEvent> create)
        {
            if (!ready) return;
            try { client.Record(create()); }
            catch (Exception exception) { Debug.LogWarning($"Analytics: event dropped. {exception.Message}"); }
        }
    }
}
