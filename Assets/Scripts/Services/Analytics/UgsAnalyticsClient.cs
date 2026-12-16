using Game.Services.Backend;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UnityConsent;

namespace Game.Services.Analytics
{
    public sealed class UgsAnalyticsClient : IAnalyticsClient
    {
        public bool Initialize()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) return false;
            if (DevelopmentConsentAllowed(Application.isEditor, Debug.isDebugBuild, UgsService.EnvironmentName))
            {
                var consent = EndUserConsent.GetConsentState();
                consent.AnalyticsIntent = ConsentStatus.Granted;
                EndUserConsent.SetConsentState(consent);
            }
            // Release builds leave consent to a future explicit player consent flow.
            return EndUserConsent.GetConsentState().AnalyticsIntent == ConsentStatus.Granted;
        }

        public static bool DevelopmentConsentAllowed(bool editor, bool developmentBuild, string environment) =>
            (editor || developmentBuild) && environment == "development";

        public void Record(AnalyticsEvent analyticsEvent)
        {
            var sdkEvent = new CustomEvent(analyticsEvent.Name);
            foreach (var parameter in analyticsEvent.Parameters) sdkEvent.Add(parameter.Key, parameter.Value);
            AnalyticsService.Instance.RecordEvent(sdkEvent);
        }
    }
}
