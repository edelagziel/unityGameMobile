using System;
using System.Collections.Generic;
using Game.Services.Save;
using Game.Services.Settings;
using NUnit.Framework;
using UnityEngine;

namespace Game.Services.Tests
{
    public sealed class SettingsServiceTests
    {
        private DeviceSave device;

        [SetUp]
        public void SetUp() => device = new DeviceSave();

        [Test]
        public void FirstLaunch_VibrationIsOnAndRemindersAreOff()
        {
            var settings = new SettingsService(device);

            Assert.IsTrue(settings.VibrationOn);
            Assert.IsFalse(settings.RemindersOn);
            Assert.IsTrue(DateTime.UtcNow >= settings.AskReminderAfter, "we may ask after the first win");
        }

        [Test]
        public void EveryChoiceSurvivesARestart()
        {
            var askAfter = new DateTime(2026, 12, 30, 18, 0, 0, DateTimeKind.Utc);
            var before = new SettingsService(device);
            before.VibrationOn = false;
            before.RemindersOn = true;
            before.AskReminderAfter = askAfter;

            var afterRestart = new SettingsService(device);

            Assert.IsFalse(afterRestart.VibrationOn);
            Assert.IsTrue(afterRestart.RemindersOn);
            Assert.AreEqual(askAfter, afterRestart.AskReminderAfter);
        }

        /// <summary>The phone's storage in memory, with the same JSON round trip as PlayerPrefs.</summary>
        private sealed class DeviceSave : ISaveService
        {
            [Serializable] private sealed class Box<T> { public T value; }
            private readonly Dictionary<string, string> values = new();
            public bool HasKey(string key) => values.ContainsKey(key);
            public void Delete(string key) => values.Remove(key);
            public void SaveNow() { }
            public T Load<T>(string key, T fallback = default) =>
                values.TryGetValue(key, out var json) ? JsonUtility.FromJson<Box<T>>(json).value : fallback;
            public void Save<T>(string key, T value) => values[key] = JsonUtility.ToJson(new Box<T> { value = value });
        }
    }
}
