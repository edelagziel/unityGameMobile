using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Services.Analytics
{
    public abstract class AnalyticsEvent
    {
        public string Name { get; }
        public IReadOnlyDictionary<string, object> Parameters { get; }

        protected AnalyticsEvent(string name, Dictionary<string, object> parameters = null)
        {
            Name = name;
            Parameters = new ReadOnlyDictionary<string, object>(parameters ?? new Dictionary<string, object>());
        }
    }
}
