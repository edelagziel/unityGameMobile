using System;
using System.Collections.Generic;
using Game.Services.Analytics;

namespace Game.ScreenNavigation.Tests
{
    internal sealed class RecordingBattleAnalyticsClient : IAnalyticsClient
    {
        public readonly List<AnalyticsEvent> Events = new();
        public bool Fail;
        public bool Initialize() => true;
        public void Record(AnalyticsEvent analyticsEvent)
        {
            if (Fail) throw new InvalidOperationException("Simulated Analytics failure");
            Events.Add(analyticsEvent);
        }
    }
}
