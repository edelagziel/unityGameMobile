namespace Game.Services.Analytics
{
    /// <summary>SDK boundary; tests can record events without network access or consent.</summary>
    public interface IAnalyticsClient
    {
        bool Initialize();
        void Record(AnalyticsEvent analyticsEvent);
    }
}
