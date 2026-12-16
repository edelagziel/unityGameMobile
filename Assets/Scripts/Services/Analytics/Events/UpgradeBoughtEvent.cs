using System.Collections.Generic;

namespace Game.Services.Analytics
{
    public sealed class UpgradeBoughtEvent : AnalyticsEvent
    {
        public UpgradeBoughtEvent(string upgradeId, int price, int newLevel)
            : base(AnalyticsNames.UpgradeBought, new Dictionary<string, object>
            {
                { AnalyticsNames.UpgradeId, upgradeId },
                { AnalyticsNames.Price, price },
                { AnalyticsNames.NewLevel, newLevel }
            }) { }
    }
}
