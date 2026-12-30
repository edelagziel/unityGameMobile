using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Game.Services.Analytics;
using Game.Services.Config;
using Game.Services.Haptics;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ScreenNavigation.Tests
{
    /// <summary>Battle → reward from the config → result over the dimmed battle → back to the menu.</summary>
    public sealed class BattleLoopTests
    {
        private RecordingBattleAnalyticsClient analyticsClient;
        private UgsAnalyticsService analytics;
        private GameObject root;
        private LevelView level;
        private Button winButton;
        private Button loseButton;
        private BattleResultPanel resultPanel;
        private TMP_Text titleLabel;
        private TMP_Text rewardLabel;
        private Button backToMenuButton;
        private RecordingNavigator navigator;
        private FakeWallet wallet;
        private FakeConfig config;
        private RecordingHaptics haptics;

        [SetUp]
        public void SetUp()
        {
            analyticsClient = new RecordingBattleAnalyticsClient();
            analytics = new UgsAnalyticsService(analyticsClient);
            analytics.InitializeAsync(CancellationToken.None).GetAwaiter().GetResult();
            root = new GameObject("Battle loop tests");
            root.SetActive(false);

            level = Create<LevelView>(root.transform, "Level");
            winButton = Create<Button>(level.transform, "Win");
            loseButton = Create<Button>(level.transform, "Lose");
            resultPanel = Create<BattleResultPanel>(level.transform, "Result");
            titleLabel = Create<TextMeshProUGUI>(resultPanel.transform, "Title");
            rewardLabel = Create<TextMeshProUGUI>(resultPanel.transform, "Reward");
            backToMenuButton = Create<Button>(resultPanel.transform, "Back to menu");
            Assign(level, "backButton", Create<Button>(level.transform, "Back"));
            Assign(level, "winButton", winButton);
            Assign(level, "loseButton", loseButton);
            Assign(level, "resultPanel", resultPanel);
            Assign(level, "reminderQuestion", Create<ReminderQuestion>(resultPanel.transform, "Reminder question"));
            Assign(level, "pausePanel", Create<PausePanel>(level.transform, "Pause"));
            Assign(level, "winAdButton", Create<RewardedAdButton>(level.transform, "Win ad"));
            Assign(resultPanel, "titleLabel", titleLabel);
            Assign(resultPanel, "rewardLabel", rewardLabel);
            Assign(resultPanel, "backToMenuButton", backToMenuButton);

            root.SetActive(true);
            // Edit Mode does not run Awake, so call it like Play Mode would.
            InvokeAwake(level);
            InvokeAwake(resultPanel);
            resultPanel.Hide(); // hidden until the battle ends, as in the scene

            navigator = new RecordingNavigator();
            wallet = new FakeWallet();
            config = new FakeConfig(win: 150, lose: 30);
            haptics = new RecordingHaptics();
        }

        [TearDown]
        public void TearDown()
        {
            config.Dispose();
            Object.DestroyImmediate(root);
        }

        [Test]
        public void AWinPaysTheWinRewardFromTheConfig()
        {
            var paid = new BattleRewardGranter(config, wallet, new Game.Services.Analytics.NullAnalyticsService()).Grant(BattleOutcome.Win);

            Assert.AreEqual(150, paid);
            Assert.AreEqual(150, wallet.Cash);
        }

        [Test]
        public void ALossThatPaysNothingLeavesTheWalletAlone()
        {
            using var freeLoss = new FakeConfig(win: 150, lose: 0);

            var paid = new BattleRewardGranter(freeLoss, wallet, new Game.Services.Analytics.NullAnalyticsService()).Grant(BattleOutcome.Lose);

            Assert.AreEqual(0, paid);
            Assert.AreEqual(0, wallet.AddCount);
        }

        [TestCase(BattleOutcome.Win, 150, "Victory!")]
        [TestCase(BattleOutcome.Lose, 30, "Defeat")]
        public void FinishingABattlePaysAndShowsTheResultOverTheBattle(BattleOutcome outcome, int reward, string title)
        {
            var controller = StartLevel();

            (outcome == BattleOutcome.Win ? winButton : loseButton).onClick.Invoke();

            Assert.AreEqual(reward, wallet.Cash);
            Assert.IsTrue(level.IsResultShown);
            Assert.AreEqual(title, titleLabel.text);
            Assert.AreEqual($"+{reward}", rewardLabel.text);
            Assert.IsNull(navigator.LastPushed, "the battle stays on screen under the result");
            controller.Dispose();
        }

        [Test]
        public void ABattlePaysOnlyOnce()
        {
            var controller = StartLevel();

            winButton.onClick.Invoke();
            winButton.onClick.Invoke();
            loseButton.onClick.Invoke();

            Assert.AreEqual(150, wallet.Cash);
            Assert.AreEqual(1, wallet.AddCount);
            CollectionAssert.AreEqual(new[] { "battle_started", "cash_earned", "battle_completed" }, analyticsClient.Events.Select(e => e.Name));
            Assert.AreEqual(150, analyticsClient.Events[1].Parameters["amount"]);
            Assert.AreEqual("battle", analyticsClient.Events[1].Parameters["source"]);
            Assert.AreEqual(true, analyticsClient.Events[2].Parameters["won"]);
            Assert.AreEqual(150, analyticsClient.Events[2].Parameters["cash_earned"]);
            Assert.GreaterOrEqual((int)analyticsClient.Events[2].Parameters["duration_sec"], 0);
            controller.Dispose();
        }

        [Test]
        public void BackToMenuLeavesTheBattleAndTheNextBattleStartsClean()
        {
            var controller = StartLevel();
            winButton.onClick.Invoke();

            backToMenuButton.onClick.Invoke();
            Assert.AreEqual(typeof(MainMenuView), navigator.LastResetTo);

            level.Show(); // the next battle
            Assert.IsFalse(level.IsResultShown);
            loseButton.onClick.Invoke();
            Assert.AreEqual(180, wallet.Cash);
            Assert.AreEqual(2, analyticsClient.Events.Count(e => e.Name == "battle_started"));
            Assert.AreEqual(2, analyticsClient.Events.Count(e => e.Name == "battle_completed"));
            controller.Dispose();
        }

        [TestCase(BattleOutcome.Win, Haptic.Win)]
        [TestCase(BattleOutcome.Lose, Haptic.Tap)]
        public void TheStartAndTheEndOfABattleAreFeltOnce(BattleOutcome outcome, Haptic end)
        {
            var controller = StartLevel();

            (outcome == BattleOutcome.Win ? winButton : loseButton).onClick.Invoke();
            winButton.onClick.Invoke(); // the battle is over, so this does nothing

            CollectionAssert.AreEqual(new[] { Haptic.BattleStart, end }, haptics.Played);
            controller.Dispose();
        }

        [Test]
        public void ReentrantFinishCannotGrantOrRecordTwice()
        {
            var controller = StartLevel();
            wallet.CashChanged += _ => loseButton.onClick.Invoke();
            winButton.onClick.Invoke();
            Assert.AreEqual(1, wallet.AddCount);
            Assert.AreEqual(1, analyticsClient.Events.Count(e => e.Name == "battle_completed"));
            Assert.AreEqual(1, analyticsClient.Events.Count(e => e.Name == "cash_earned"));
            controller.Dispose();
        }

        [Test]
        public void AnalyticsFailureCannotInterruptRewardOrResult()
        {
            analyticsClient.Fail = true;
            var controller = StartLevel();
            Assert.DoesNotThrow(() => winButton.onClick.Invoke());
            Assert.IsTrue(level.IsResultShown);
            Assert.AreEqual(150, wallet.Cash);
            winButton.onClick.Invoke();
            Assert.AreEqual(1, wallet.AddCount);
            controller.Dispose();
        }

        [Test]
        public void LevelStopsPayingAfterDispose()
        {
            var controller = StartLevel();
            controller.Dispose();

            winButton.onClick.Invoke();

            Assert.AreEqual(0, wallet.Cash);
            Assert.IsFalse(level.IsResultShown);
        }

        private LevelController StartLevel()
        {
            var controller = new LevelController(level, new LevelModel(), navigator, new BattleRewardGranter(config, wallet, analytics), analytics, haptics);
            controller.Start();
            return controller;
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
