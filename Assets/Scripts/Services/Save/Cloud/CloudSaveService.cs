using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.Services.Save
{
    /// <summary>
    /// The game's <see cref="ISaveService"/>: device first, cloud second (Lesson 6).
    /// Save writes to the device at once and then pushes the whole save to the cloud in the background.
    /// At startup the newer of the two copies wins (DECISIONS.md).
    /// Offline, the save stays "dirty" and is pushed at the next save, or when the app loses or gets focus.
    /// </summary>
    public sealed class CloudSaveService : ISaveService, IInitializableService, IDisposable
    {
        private const string SnapshotKey = "cloud.snapshot.v1";
        private const string DirtyKey = "cloud.dirty.v1";

        private readonly ISaveService device;
        private readonly ICloudSaveStore cloud;
        private SaveSnapshot snapshot = new SaveSnapshot();
        private bool dirty;
        private bool pushing;
        private bool pushAgain;
        private bool initialized;

        /// <param name="device">The device copy (PlayerPrefs in the game). Also holds saves from before Milestone 6.</param>
        public CloudSaveService(ISaveService device, ICloudSaveStore cloud)
        {
            this.device = device ?? throw new ArgumentNullException(nameof(device));
            this.cloud = cloud ?? throw new ArgumentNullException(nameof(cloud));
        }

        /// <summary>True while the device has a save the cloud does not have yet.</summary>
        public bool IsDirty => dirty;

        public async Task InitializeAsync(CancellationToken cancellation)
        {
            snapshot = device.Load<SaveSnapshot>(SnapshotKey) ?? new SaveSnapshot();
            dirty = device.Load(DirtyKey, false);
            if (!initialized) Application.focusChanged += OnFocusChanged;
            initialized = true;

            try
            {
                if (await cloud.TryConnectAsync())
                {
                    var remote = await cloud.LoadAsync();
                    if (cancellation.IsCancellationRequested) return;

                    if (SaveSnapshot.CloudWins(snapshot, remote, cloud.PlayerId))
                    {
                        device.Save(SnapshotKey, remote);
                        snapshot = remote;
                        SetDirty(false);
                        Debug.Log($"Cloud save: loaded the cloud copy ({remote.entries.Count} keys)");
                        return;
                    }

                    // The device copy is newer, or this player has no cloud save yet: send it up.
                    // A save made offline before any sign-in now belongs to this player.
                    if (string.IsNullOrEmpty(snapshot.playerId) && snapshot.entries.Count > 0)
                    {
                        snapshot = snapshot.Without(key: null, snapshot.savedAtUnixMs, cloud.PlayerId);
                        device.Save(SnapshotKey, snapshot);
                    }
                    bool cloudIsBehind = remote == null || remote.savedAtUnixMs != snapshot.savedAtUnixMs;
                    if (snapshot.entries.Count > 0 && cloudIsBehind) SetDirty(true);
                }
            }
            catch (Exception exception)
            {
                // Offline is normal: play with the device copy and push later.
                Debug.LogWarning($"Cloud save: could not load, using the device copy. {exception.Message}");
            }

            await SyncAsync();
        }

        public void Dispose()
        {
            if (initialized) Application.focusChanged -= OnFocusChanged;
            initialized = false;
        }

        public bool HasKey(string key) => snapshot.Has(key) || device.HasKey(key);

        public T Load<T>(string key, T fallback = default)
        {
            // Keys saved before Milestone 6 are only in the device storage: read them from there.
            if (!snapshot.TryGet(key, out var json)) return device.Load(key, fallback);
            try
            {
                return JsonUtility.FromJson<Box<T>>(json).value;
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"Save: could not read '{key}', using the default. {exception.Message}");
                return fallback;
            }
        }

        public void Save<T>(string key, T value)
        {
            string json = JsonUtility.ToJson(new Box<T> { value = value });
            Commit(snapshot.With(key, json, Now(), Owner));
        }

        public void Delete(string key)
        {
            Commit(snapshot.Without(key, Now(), Owner));
            device.Delete(key);
        }

        // Every change is already on the device (Commit). This makes sure it is on the disk before a kill.
        // The cloud copy is pushed separately, in OnFocusChanged or at the next launch.
        public void SaveNow() => device.SaveNow();

        /// <summary>Pushes the save to the cloud if it is dirty. Never throws: on failure it stays dirty.</summary>
        public async Task SyncAsync()
        {
            if (pushing)
            {
                pushAgain = true;
                return;
            }

            pushing = true;
            try
            {
                do
                {
                    pushAgain = false;
                    if (!dirty || !await cloud.TryConnectAsync()) return;

                    // Our conflict rule on the upload path too: another player's save never goes
                    // into this player's cloud slot (e.g. the load after an account sign-in failed).
                    if (BelongsToAnotherPlayer())
                    {
                        Debug.LogWarning("Cloud save: the device save belongs to another player, not pushing it.");
                        return;
                    }

                    // A save made offline before any sign-in now belongs to this player.
                    if (string.IsNullOrEmpty(snapshot.playerId))
                    {
                        snapshot = snapshot.Without(key: null, snapshot.savedAtUnixMs, cloud.PlayerId);
                        device.Save(SnapshotKey, snapshot);
                    }

                    var sent = snapshot;
                    await cloud.SaveAsync(sent);
                    // Something saved while the request was on its way is newer: keep it dirty.
                    if (ReferenceEquals(sent, snapshot)) SetDirty(false);
                    Debug.Log($"Cloud save: pushed ({sent.entries.Count} keys)");
                } while (pushAgain || dirty);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Cloud save: push failed, will try again later. {exception.Message}");
            }
            finally
            {
                pushing = false;
            }
        }

        // Who a new save belongs to: the current owner, or the signed-in player if nobody owns it yet.
        // A save of another player keeps its owner, so it can never be pushed into this player's slot.
        private string Owner => string.IsNullOrEmpty(snapshot.playerId) ? cloud.PlayerId : snapshot.playerId;

        private bool BelongsToAnotherPlayer() =>
            !string.IsNullOrEmpty(snapshot.playerId) && !string.IsNullOrEmpty(cloud.PlayerId)
            && snapshot.playerId != cloud.PlayerId;

        private void Commit(SaveSnapshot next)
        {
            // Device first. If the disk write throws, nothing changes and the caller sees the error.
            device.Save(SnapshotKey, next);
            snapshot = next;
            SetDirty(true);
            _ = SyncAsync();
        }

        private void SetDirty(bool value)
        {
            dirty = value;
            try
            {
                device.Save(DirtyKey, value);
            }
            catch (Exception exception)
            {
                // The flag is a hint for the next launch; the save itself is already on the device.
                Debug.LogWarning($"Cloud save: could not store the dirty flag. {exception.Message}");
            }
        }

        // Going to the background (and coming back) is a checkpoint: try to push what is waiting.
        private void OnFocusChanged(bool focused) => _ = SyncAsync();

        private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        // JsonUtility serializes objects only, so a bare int or bool is wrapped in a box.
        [Serializable]
        private sealed class Box<T>
        {
            public T value;
        }
    }
}
