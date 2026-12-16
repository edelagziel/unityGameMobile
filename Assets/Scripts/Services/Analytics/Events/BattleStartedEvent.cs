namespace Game.Services.Analytics
{
    public sealed class BattleStartedEvent : AnalyticsEvent
    {
        public BattleStartedEvent()
            : base(AnalyticsNames.BattleStarted) { }
    }
}
