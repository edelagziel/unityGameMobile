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
        /// <summary>The player this save belongs to (empty when saved offline before any sign-in).</summary>
        public string playerId = "";
        public List<SaveEntry> entries = new List<SaveEntry>();

        /// <summary>
        /// Our conflict rule (DECISIONS.md): the newer save wins.
        /// With equal times, or no cloud save yet, the device copy stays.
        /// A device save of another player never wins: after a reinstall the game first signs in
        /// a new, empty anonymous player, and its newer save must not replace the account's progress.
        /// </summary>
        public static bool CloudWins(SaveSnapshot device, SaveSnapshot cloud, string currentPlayerId = null)
        {
            if (cloud == null) return false;
            if (device == null) return true;
            bool otherPlayer = !string.IsNullOrEmpty(device.playerId) && !string.IsNullOrEmpty(currentPlayerId)
                               && device.playerId != currentPlayerId;
            return otherPlayer || cloud.savedAtUnixMs > device.savedAtUnixMs;
        }

        public bool Has(string key) => entries.Exists(e => e.key == key);

        public bool TryGet(string key, out string json)
        {
            var entry = entries.Find(e => e.key == key);
            json = entry?.json;
            return entry != null;
        }

        /// <summary>A copy with this key set. The original stays unchanged, so a failed write can be undone.</summary>
        public SaveSnapshot With(string key, string json, long savedAtUnixMs, string playerId = null)
        {
            var copy = Without(key, savedAtUnixMs, playerId);
            copy.entries.Add(new SaveEntry { key = key, json = json });
            return copy;
        }

        /// <param name="playerId">Who saves it now; null keeps the current owner (e.g. offline).</param>
        public SaveSnapshot Without(string key, long savedAtUnixMs, string playerId = null) => new SaveSnapshot
        {
            version = version,
            savedAtUnixMs = savedAtUnixMs,
            playerId = string.IsNullOrEmpty(playerId) ? this.playerId : playerId,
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
