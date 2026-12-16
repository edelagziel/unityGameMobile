using System.Collections.Generic;

namespace Game.Services.Analytics
{
    public sealed class CashEarnedEvent : AnalyticsEvent
    {
        public CashEarnedEvent(int amount, string source)
            : base(AnalyticsNames.CashEarned, new Dictionary<string, object>
            {
                { AnalyticsNames.Amount, amount },
                { AnalyticsNames.Source, source }
            }) { }
    }
}
