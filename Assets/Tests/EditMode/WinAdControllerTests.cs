using System.Linq;
using System.Reflection;
using System.Threading;
using Game.Services.Analytics;
using Game.Services.Config;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ScreenNavigation.Tests
{
    /// <summary>The rewarded ad on the Victory screen: when the button is on, and when the Cash comes.</summary>
    public sealed class WinAdControllerTests
    {
        private const int Win = 150;

        private GameObject root;
        private LevelView level;
        private Button winButton;
        private Button loseButton;
        private Button backToMenuButton;
        private RewardedAdButton adButton;
        private Button adTap;
        private TMP_Text adLabel;
        private TMP_Text rewardLabel;
        private FakeAds ads;
        private FakeWallet wallet;
        private FakeConfig config;
        private RecordingBattleAnalyticsClient analyticsClient;
        private WinAdController controller;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Win ad tests");
            level = Create<LevelView>(root.transform, "Level");
            winButton = Create<Button>(level.transform, "Win");
            loseButton = Create<Button>(level.transform, "Lose");
            var result = Create<BattleResultPanel>(level.transform, "Result");
            rewardLabel = Create<TextMeshProUGUI>(result.transform, "Reward");
            backToMenuButton = Create<Button>(result.transform, "Back to menu");
            adButton = Create<RewardedAdButton>(result.transform, "Win ad");
            adTap = adButton.gameObject.AddComponent<Button>();
            adLabel = Create<TextMeshProUGUI>(adButton.transform, "Label");
            Assign(level, "backButton", Create<Button>(level.transform, "Back"));
            Assign(level, "winButton", winButton);
            Assign(level, "loseButton", loseButton);
            Assign(level, "resultPanel", result);
            Assign(level, "pausePanel", Create<PausePanel>(level.transform, "Pause"));
            Assign(level, "reminderQuestion", Create<ReminderQuestion>(result.transform, "Reminder question"));
            Assign(level, "winAdButton", adButton);
            Assign(result, "titleLabel", Create<TextMeshProUGUI>(result.transform, "Title"));
            Assign(result, "rewardLabel", rewardLabel);
            Assign(result, "backToMenuButton", backToMenuButton);
            Assign(adButton, "button", adTap);
            Assign(adButton, "label", adLabel);
            // Edit Mode does not run Awake, so call it like Play Mode would.
            InvokeAwake(level);
            InvokeAwake(result);
            InvokeAwake(adButton);
            adButton.Hide(); // hidden until a won battle, as in the scene

            ads = new FakeAds();
            wallet = new FakeWallet();
            config = new FakeConfig(Win, lose: 30);
            analyticsClient = new RecordingBattleAnalyticsClient();
            var analytics = new UgsAnalyticsService(analyticsClient);
            analytics.InitializeAsync(CancellationToken.None).GetAwaiter().GetResult();
            controller = new WinAdController(level, config, new RewardedOffer(ads, wallet, analytics));
            controller.Start();
        }

        [TearDown]
        public void TearDown()
        {
            controller.Dispose();
            config.Dispose();
            Object.DestroyImmediate(root);
        }

        [Test]
        public void TheOfferComesAfterAWinAndNotAfterALoss()
        {
            ads.LoadAd();
            loseButton.onClick.Invoke();
            Assert.IsFalse(adButton.IsShown);

            winButton.onClick.Invoke();

            Assert.IsTrue(adButton.IsShown);
            StringAssert.Contains("150", adLabel.text, "the player sees what the ad pays");
        }

        [Test]
        public void TheButtonIsOnOnlyWhileAnAdIsReady()
        {
            winButton.onClick.Invoke();
            Assert.IsFalse(adButton.IsOn, "no ad yet, for example in airplane mode");

            ads.LoadAd();
            Assert.IsTrue(adButton.IsOn);

            adTap.onClick.Invoke();
            Assert.IsFalse(adButton.IsOn, "no second tap while the ad plays");
        }

        [Test]
        public void TheCashComesInTheRewardCallbackAndNotOnTheTap()
        {
            ads.LoadAd();
            winButton.onClick.Invoke();
            adTap.onClick.Invoke();
            Assert.AreEqual(1, ads.ShowCount);
            Assert.AreEqual(0, wallet.Cash, "a tap pays nothing");

            ads.EarnReward();

            Assert.AreEqual(Win, wallet.Cash);
            StringAssert.Contains("300", rewardLabel.text, "the battle's 150 and the ad's 150");
            Assert.IsFalse(adButton.IsShown, "one ad per win");
            Assert.AreEqual("rewarded_ad", analyticsClient.Events.Last().Parameters["source"]);
        }

        [Test]
        public void ClosingTheAdEarlyPaysNothingAndTheNextAdCanBeWatched()
        {
            ads.LoadAd();
            winButton.onClick.Invoke();
            adTap.onClick.Invoke();
            ads.CloseAd();
            Assert.AreEqual(0, wallet.Cash);
            Assert.IsTrue(adButton.IsShown);
            Assert.IsFalse(adButton.IsOn, "the next ad is still loading");

            ads.LoadAd();
            adTap.onClick.Invoke();
            ads.EarnReward();

            Assert.AreEqual(Win, wallet.Cash);
        }

        [Test]
        public void ASecondRewardCallbackDoesNotPayAgain()
        {
            ads.LoadAd();
            winButton.onClick.Invoke();
            adTap.onClick.Invoke();
            ads.EarnReward();
            ads.EarnReward();

            Assert.AreEqual(1, wallet.AddCount);
        }

        [Test]
        public void LeavingTheScreenHidesTheOfferButAnEarnedRewardIsStillPaid()
        {
            ads.LoadAd();
            winButton.onClick.Invoke();
            adTap.onClick.Invoke();
            backToMenuButton.onClick.Invoke();
            Assert.IsFalse(adButton.IsShown);

            ads.EarnReward();

            Assert.AreEqual(Win, wallet.Cash);
            Assert.IsFalse(adButton.IsShown);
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
