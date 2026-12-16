using System.Collections.Generic;

namespace Game.Services.Analytics
{
    public sealed class ConfigAssignedEvent : AnalyticsEvent
    {
        public ConfigAssignedEvent(string assignmentId, int winReward)
            : base(AnalyticsNames.ConfigAssigned, new Dictionary<string, object>
            {
                { AnalyticsNames.AssignmentId, assignmentId },
                { AnalyticsNames.WinReward, winReward }
            }) { }
    }
}
