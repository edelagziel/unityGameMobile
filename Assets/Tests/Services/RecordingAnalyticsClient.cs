using System;
using System.Collections.Generic;
using Game.Services.Analytics;

namespace Game.Services.Tests
{
    internal sealed class RecordingAnalyticsClient : IAnalyticsClient
    {
        public readonly List<AnalyticsEvent> Events = new();
        public bool Available = true;
        public bool FailInitialization;
        public bool FailRecording;
        public int Initializations;

        public bool Initialize()
        {
            Initializations++;
            if (FailInitialization) throw new InvalidOperationException("Simulated Analytics initialization failure");
            return Available;
        }

        public void Record(AnalyticsEvent analyticsEvent)
        {
            if (FailRecording) throw new InvalidOperationException("Simulated Analytics recording failure");
            Events.Add(analyticsEvent);
        }
    }
}
