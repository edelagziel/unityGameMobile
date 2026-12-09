using System;
using System.Collections.Generic;

namespace Game.Services.Save
{
    /// <summary>
    /// The whole save as one object: every key with its JSON value, plus the time it was saved.
    /// The same object is kept on the device and in Cloud Save (one key, "progress").
    /// </summary>
    [Serializable]
    public sealed class SaveSnapshot
    {
        public int version = 1;
        /// <summary>When this save was made, in Unix milliseconds (UTC). Decides conflicts.</summary>
        public long savedAtUnixMs;
        public List<SaveEntry> entries = new List<SaveEntry>();

        /// <summary>
        /// Our conflict rule (DECISIONS.md): the newer save wins.
        /// With equal times, or no cloud save yet, the device copy stays.
        /// </summary>
        public static bool CloudWins(SaveSnapshot device, SaveSnapshot cloud) =>
            cloud != null && cloud.savedAtUnixMs > (device?.savedAtUnixMs ?? 0);

        public bool Has(string key) => entries.Exists(e => e.key == key);

        public bool TryGet(string key, out string json)
        {
            var entry = entries.Find(e => e.key == key);
            json = entry?.json;
            return entry != null;
        }

        /// <summary>A copy with this key set. The original stays unchanged, so a failed write can be undone.</summary>
        public SaveSnapshot With(string key, string json, long savedAtUnixMs)
        {
            var copy = Without(key, savedAtUnixMs);
            copy.entries.Add(new SaveEntry { key = key, json = json });
            return copy;
        }

        public SaveSnapshot Without(string key, long savedAtUnixMs) => new SaveSnapshot
        {
            version = version,
            savedAtUnixMs = savedAtUnixMs,
            entries = entries.FindAll(e => e.key != key)
        };
    }

    [Serializable]
    public sealed class SaveEntry
    {
        public string key;
        public string json;
    }
}
