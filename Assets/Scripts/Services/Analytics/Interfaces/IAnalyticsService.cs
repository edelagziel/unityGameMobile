using Game.Services.Config;

namespace Game.Services.Analytics
{
    // Implementations must isolate analytics failures from gameplay.
    public interface IAnalyticsService
    {
        void BattleStarted();
        void BattleCompleted(BattleOutcome outcome, int durationSec, int cashEarned);
        void SkillTreeOpened();
        void ShopOpened();
        void UpgradeBought(string upgradeId, int price, int newLevel);
        void CashEarned(int amount, string source);
        void ConfigAssigned(string assignmentId, int winReward);
    }
}
