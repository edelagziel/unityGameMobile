namespace Game.Services.Analytics
{
    public sealed class SkillTreeOpenedEvent : AnalyticsEvent
    {
        public SkillTreeOpenedEvent()
            : base(AnalyticsNames.SkillTreeOpened) { }
    }
}
