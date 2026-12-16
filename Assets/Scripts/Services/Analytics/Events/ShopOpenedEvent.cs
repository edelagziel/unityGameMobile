namespace Game.Services.Analytics
{
    public sealed class ShopOpenedEvent : AnalyticsEvent
    {
        public ShopOpenedEvent()
            : base(AnalyticsNames.ShopOpened) { }
    }
}
