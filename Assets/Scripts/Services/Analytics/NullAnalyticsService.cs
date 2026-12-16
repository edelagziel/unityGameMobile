using Game.Services.Config;

namespace Game.Services.Analytics
{
    /// <summary>Explicit no-op for tests that do not exercise Analytics.</summary>
    public sealed class NullAnalyticsService : IAnalyticsService
    {
        public void BattleStarted() { }
        public void BattleCompleted(BattleOutcome outcome, int durationSec, int cashEarned) { }
        public void SkillTreeOpened() { }
        public void ShopOpened() { }
        public void UpgradeBought(string upgradeId, int price, int newLevel) { }
        public void CashEarned(int amount, string source) { }
        public void ConfigAssigned(string assignmentId, int winReward) { }
    }
}
