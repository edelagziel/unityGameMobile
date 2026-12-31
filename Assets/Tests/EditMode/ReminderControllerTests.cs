using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.ScreenNavigation.Tests
{
    /// <summary>When the game may ask for the notification permission (DECISIONS.md, 2026-12-27).</summary>
    public sealed class ReminderControllerTests
    {
        private GameObject root;
        private LevelView level;
        private Button winButton;
        private Button loseButton;
        private Button yesButton;
        private Button notNowButton;
        private FakeSettings settings;
        private FakeNotifications notifications;
        private ReminderController controller;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Reminder tests");
            level = Create<LevelView>(root.transform, "Level");
            winButton = Create<Button>(level.transform, "Win");
            loseButton = Create<Button>(level.transform, "Lose");
            var question = Create<ReminderQuestion>(level.transform, "Reminder question");
            yesButton = Create<Button>(question.transform, "Yes");
            notNowButton = Create<Button>(question.transform, "Not now");
            Assign(level, "backButton", Create<Button>(level.transform, "Back"));
            Assign(level, "winButton", winButton);
            Assign(level, "loseButton", loseButton);
            Assign(level, "resultPanel", Create<BattleResultPanel>(level.transform, "Result"));
            Assign(level, "pausePanel", Create<PausePanel>(level.transform, "Pause"));
            Assign(level, "winAdButton", Create<RewardedAdButton>(level.transform, "Win ad"));
            Assign(level, "reminderQuestion", question);
            Assign(question, "yesButton", yesButton);
            Assign(question, "notNowButton", notNowButton);
            InvokeAwake(level);
            InvokeAwake(question);
            question.Hide();

            settings = new FakeSettings();
            notifications = new FakeNotifications();
            controller = new ReminderController(level, settings, notifications);
            controller.Start();
        }

        [TearDown]
        public void TearDown()
        {
            controller.Dispose();
            Object.DestroyImmediate(root);
        }

        [Test]
        public void TheQuestionComesAfterAWinAndNotAfterALoss()
        {
            Assert.IsFalse(level.IsReminderQuestionShown, "never at launch");
            loseButton.onClick.Invoke();
            Assert.IsFalse(level.IsReminderQuestionShown);

            winButton.onClick.Invoke();

            Assert.IsTrue(level.IsReminderQuestionShown);
            Assert.AreEqual(0, notifications.DialogCount, "Android's dialog waits for our Yes");
        }

        [Test]
        public void YesOpensAndroidsDialogOnceAndTurnsRemindersOn()
        {
            winButton.onClick.Invoke();
            yesButton.onClick.Invoke();

            Assert.AreEqual(1, notifications.DialogCount);
            Assert.IsTrue(settings.RemindersOn);
            Assert.IsFalse(level.IsReminderQuestionShown);

            winButton.onClick.Invoke();
            Assert.IsFalse(level.IsReminderQuestionShown, "reminders are on, nothing to ask");
        }

        [Test]
        public void NotNowCostsNoDialogAndAsksAgainAfterAFewDays()
        {
            winButton.onClick.Invoke();
            notNowButton.onClick.Invoke();
            Assert.AreEqual(0, notifications.DialogCount);
            Assert.IsFalse(settings.RemindersOn);

            winButton.onClick.Invoke();
            Assert.IsFalse(level.IsReminderQuestionShown, "too early");

            settings.AskReminderAfter -= ReminderController.AskAgainAfter; // the days passed
            winButton.onClick.Invoke();
            Assert.IsTrue(level.IsReminderQuestionShown);
        }

        [Test]
        public void DontAllowIsAFinalAnswer()
        {
            notifications.PlayerAllows = false;
            winButton.onClick.Invoke();
            yesButton.onClick.Invoke();

            Assert.IsFalse(settings.RemindersOn);
            Assert.Greater(settings.AskReminderAfter, DateTime.UtcNow.AddYears(1));
            winButton.onClick.Invoke();
            Assert.IsFalse(level.IsReminderQuestionShown);
        }

        private static T Create<T>(Transform parent, string name) where T : Component
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent);
            return gameObject.AddComponent<T>();
        }

        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InvokeAwake(MonoBehaviour behaviour) =>
            behaviour.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(behaviour, null);
    }
}
