using System.Collections.Generic;

namespace Game.Services.Analytics
{
    public sealed class BattleCompletedEvent : AnalyticsEvent
    {
        public BattleCompletedEvent(bool won, int durationSec, int cashEarned)
            : base(AnalyticsNames.BattleCompleted, new Dictionary<string, object>
            {
                { AnalyticsNames.Won, won },
                { AnalyticsNames.DurationSec, durationSec },
                { AnalyticsNames.CashEarnedParameter, cashEarned }
            }) { }
    }
}
