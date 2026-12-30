using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Game.Services.Save;
using NUnit.Framework;
using UnityEngine;

namespace Game.Services.Tests
{
    public sealed class CloudSaveServiceTests
    {
        private DeviceSave device;
        private FakeCloud cloud;
        private CloudSaveService save;

        [SetUp]
        public void SetUp()
        {
            device = new DeviceSave();
            cloud = new FakeCloud();
        }

        [TearDown]
        public void TearDown() => save?.Dispose();

        [Test]
        public void ConflictRule_NewerSaveWins()
        {
            var older = new SaveSnapshot { savedAtUnixMs = 100 };
            var newer = new SaveSnapshot { savedAtUnixMs = 200 };

            Assert.IsTrue(SaveSnapshot.CloudWins(older, newer), "cloud is newer");
            Assert.IsFalse(SaveSnapshot.CloudWins(newer, older), "device is newer");
            Assert.IsFalse(SaveSnapshot.CloudWins(newer, null), "no cloud save yet");
            Assert.IsTrue(SaveSnapshot.CloudWins(null, older), "no device save yet");
            Assert.IsFalse(SaveSnapshot.CloudWins(newer, new SaveSnapshot { savedAtUnixMs = 200 }), "same time keeps the device copy");
        }

        [Test]
        public void ConflictRule_AnotherPlayersDeviceSaveNeverWins()
        {
            // After a reinstall: a new anonymous player saved a little, then the player signed in to the account.
            var newAnonymous = new SaveSnapshot { savedAtUnixMs = 900, playerId = "new-anonymous" };
            var account = new SaveSnapshot { savedAtUnixMs = 100, playerId = "account" };

            Assert.IsTrue(SaveSnapshot.CloudWins(newAnonymous, account, currentPlayerId: "account"));
            Assert.IsFalse(SaveSnapshot.CloudWins(newAnonymous, account, currentPlayerId: "new-anonymous"));
        }

        [Test]
        public void SignInToAccount_LoadsTheAccountProgressNotTheNewerDeviceSave()
        {
            cloud.PlayerId = "new-anonymous";
            Start();
            save.Save("coins", 5); // the new, empty player after a reinstall
            save.Dispose();

            cloud.PlayerId = "account"; // signed in with username + password, game restarted
            cloud.Stored = Snapshot(savedAt: 1, "coins", 900);
            cloud.Stored.playerId = "account";
            Start();

            Assert.AreEqual(900, save.Load("coins", 0));
        }

        [Test]
        public void Online_SaveGoesToDeviceAndCloud()
        {
            Start();
            save.Save("coins", 350);

            Assert.AreEqual(350, save.Load("coins", 0));
            Assert.IsFalse(save.IsDirty);
            Assert.AreEqual(1, cloud.Pushes);
            Assert.AreEqual(350, ValueIn(cloud.Stored, "coins"));
        }

        [Test]
        public void Offline_SaveStaysOnDevice_ThenSyncsWhenOnline()
        {
            cloud.Online = false;
            Start();

            save.Save("coins", 350);
            Assert.AreEqual(350, save.Load("coins", 0), "the game keeps playing offline");
            Assert.IsTrue(save.IsDirty, "a failed push is not lost");
            Assert.AreEqual(0, cloud.Pushes);

            cloud.Online = true;
            save.SyncAsync().GetAwaiter().GetResult();

            Assert.IsFalse(save.IsDirty);
            Assert.AreEqual(350, ValueIn(cloud.Stored, "coins"));
        }

        [Test]
        public void DirtyFlagSurvivesRestart_AndIsPushedAtStartup()
        {
            cloud.Online = false;
            Start();
            save.Save("coins", 350);
            save.Dispose();

            cloud.Online = true;
            Start(); // next launch, now online

            Assert.IsFalse(save.IsDirty);
            Assert.AreEqual(350, ValueIn(cloud.Stored, "coins"));
        }

        [Test]
        public void Startup_NewerCloudSaveReplacesTheDeviceCopy()
        {
            Start();
            save.Save("coins", 100);
            save.Dispose();
            cloud.Stored = Snapshot(savedAt: long.MaxValue, "coins", 900); // e.g. saved later on another phone

            Start();

            Assert.AreEqual(900, save.Load("coins", 0));
        }

        [Test]
        public void Startup_NewerDeviceSaveIsPushedToTheCloud()
        {
            cloud.Stored = Snapshot(savedAt: 1, "coins", 900);
            cloud.Online = false;
            Start();
            save.Save("coins", 100); // offline, so this save is newer than the cloud copy
            save.Dispose();

            cloud.Online = true;
            Start();

            Assert.AreEqual(100, save.Load("coins", 0));
            Assert.AreEqual(100, ValueIn(cloud.Stored, "coins"));
        }

        [Test]
        public void FailedLoadAfterSignIn_NeverPushesAnotherPlayersSave()
        {
            cloud.PlayerId = "new-anonymous";
            cloud.Online = false;
            Start();
            save.Save("coins", 5); // the new player after a reinstall, still dirty
            save.Dispose();

            cloud.PlayerId = "account"; // signed in to the account, but loading its cloud save fails
            cloud.Online = true;
            cloud.FailLoad = true;
            cloud.Stored = Snapshot(savedAt: 1, "coins", 900);
            cloud.Stored.playerId = "account";
            Start();
            save.Save("coins", 6); // still the other player's save, so it keeps that owner

            Assert.AreEqual(0, cloud.Pushes);
            Assert.AreEqual(900, ValueIn(cloud.Stored, "coins"));
        }

        [Test]
        public void KeysSavedBeforeCloudSave_AreStillLoaded()
        {
            device.Save("wallet.cash", 77); // written by the old PlayerPrefs save, before Milestone 6
            Start();

            Assert.IsTrue(save.HasKey("wallet.cash"));
            Assert.AreEqual(77, save.Load("wallet.cash", 0));
        }

        [Test]
        public void SaveNow_WritesTheDeviceCopyWithoutANetworkCall()
        {
            cloud.Online = false;
            Start();
            save.Save("coins", 350);

            save.SaveNow(); // the player leaves the game

            Assert.AreEqual(1, device.Flushes);
            Assert.AreEqual(0, cloud.Pushes);
            Assert.AreEqual(350, save.Load("coins", 0));
        }

        [Test]
        public void DiskFailure_ThrowsAndKeepsTheOldValue()
        {
            Start();
            save.Save("coins", 100);
            device.Fail = true;

            Assert.Throws<InvalidOperationException>(() => save.Save("coins", 200));
            Assert.AreEqual(100, save.Load("coins", 0));
        }

        private void Start()
        {
            save = new CloudSaveService(device, cloud);
            save.InitializeAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static SaveSnapshot Snapshot(long savedAt, string key, int value) =>
            new SaveSnapshot().With(key, JsonUtility.ToJson(new IntBox { value = value }), savedAt);

        private static int ValueIn(SaveSnapshot snapshot, string key)
        {
            Assert.IsNotNull(snapshot, "nothing in the cloud");
            Assert.IsTrue(snapshot.TryGet(key, out var json), $"'{key}' not in the cloud");
            return JsonUtility.FromJson<IntBox>(json).value;
        }

        [Serializable]
        private sealed class IntBox
        {
            public int value;
        }

        /// <summary>The device storage, in memory, with the same JSON round trip as PlayerPrefs.</summary>
        private sealed class DeviceSave : ISaveService
        {
            [Serializable] private sealed class Box<T> { public T value; }
            private readonly Dictionary<string, string> values = new();
            public bool Fail;
            public int Flushes;
            public void SaveNow() => Flushes++;
            public bool HasKey(string key) => values.ContainsKey(key);
            public void Delete(string key) => values.Remove(key);
            public T Load<T>(string key, T fallback = default) =>
                values.TryGetValue(key, out var json) ? JsonUtility.FromJson<Box<T>>(json).value : fallback;
            public void Save<T>(string key, T value)
            {
                if (Fail) throw new InvalidOperationException("Simulated disk failure");
                values[key] = JsonUtility.ToJson(new Box<T> { value = value });
            }
        }

        /// <summary>Cloud Save in memory. Offline, it cannot connect, like airplane mode.</summary>
        private sealed class FakeCloud : ICloudSaveStore
        {
            public bool Online = true;
            public SaveSnapshot Stored;
            public string PlayerId { get; set; } = "player";
            public bool FailLoad;
            public int Pushes;
            public Task<bool> TryConnectAsync() => Task.FromResult(Online);
            public Task<SaveSnapshot> LoadAsync() => FailLoad
                ? Task.FromException<SaveSnapshot>(new InvalidOperationException("Simulated load failure"))
                : Task.FromResult(Stored);
            public Task SaveAsync(SaveSnapshot snapshot)
            {
                Stored = snapshot;
                Pushes++;
                return Task.CompletedTask;
            }
        }
    }
}
