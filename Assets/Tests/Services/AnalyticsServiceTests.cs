using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Game.Services.Analytics;
using Game.Services.Backend;
using Game.Services.Config;
using NUnit.Framework;
using UnityEditor;

namespace Game.Services.Tests
{
    public sealed class AnalyticsServiceTests
    {
        private RecordingAnalyticsClient client;
        private UgsAnalyticsService analytics;

        [SetUp]
        public void SetUp()
        {
            client = new RecordingAnalyticsClient();
            analytics = new UgsAnalyticsService(client);
        }

        private void Initialize() => analytics.InitializeAsync(CancellationToken.None).GetAwaiter().GetResult();

        [TestCase(BattleOutcome.Win, true)]
        [TestCase(BattleOutcome.Lose, false)]
        public void CompletionConvertsTheDomainOutcomeAndKeepsIntegerRuntimeValues(BattleOutcome outcome, bool won)
        {
            Initialize();
            analytics.BattleCompleted(outcome, 127, 210);
            var e = client.Events.Single();
            Assert.IsInstanceOf<BattleCompletedEvent>(e);
            Assert.AreEqual("battle_completed", e.Name);
            CollectionAssert.AreEquivalent(new[] { "won", "duration_sec", "cash_earned" }, e.Parameters.Keys);
            Assert.AreEqual(won, e.Parameters["won"]);
            Assert.IsInstanceOf<bool>(e.Parameters["won"]);
            Assert.AreEqual(127, e.Parameters["duration_sec"]);
            Assert.IsInstanceOf<int>(e.Parameters["duration_sec"]);
            Assert.AreEqual(210, e.Parameters["cash_earned"]);
            Assert.IsInstanceOf<int>(e.Parameters["cash_earned"]);
        }

        [Test]
        public void OtherEventsMatchTheExactDashboardSchema()
        {
            Initialize();
            analytics.BattleStarted();
            analytics.SkillTreeOpened();
            analytics.ShopOpened();
            analytics.UpgradeBought("skill/global/player/drill", 100, 1);
            analytics.CashEarned(200, "battle");
            analytics.ConfigAssigned("sdk-assignment", 200);
            CollectionAssert.AreEqual(new[] { "battle_started", "skill_tree_opened", "shop_opened", "upgrade_bought", "cash_earned", "config_assigned" }, client.Events.Select(e => e.Name));
            foreach (var e in client.Events.Take(3)) Assert.IsEmpty(e.Parameters);
            CollectionAssert.AreEquivalent(new[] { "upgrade_id", "price", "new_level" }, client.Events[3].Parameters.Keys);
            Assert.AreEqual("skill/global/player/drill", client.Events[3].Parameters["upgrade_id"]);
            Assert.AreEqual(100, client.Events[3].Parameters["price"]);
            Assert.AreEqual(1, client.Events[3].Parameters["new_level"]);
            CollectionAssert.AreEquivalent(new[] { "amount", "source" }, client.Events[4].Parameters.Keys);
            Assert.AreEqual(200, client.Events[4].Parameters["amount"]);
            Assert.AreEqual("battle", client.Events[4].Parameters["source"]);
            CollectionAssert.AreEquivalent(new[] { "assignment_id", "win_reward" }, client.Events[5].Parameters.Keys);
            Assert.AreEqual("sdk-assignment", client.Events[5].Parameters["assignment_id"]);
            Assert.AreEqual(200, client.Events[5].Parameters["win_reward"]);
        }

        [Test]
        public void NoEventsBeforeInitializationAndNoFabricatedAssignmentIds()
        {
            analytics.BattleStarted();
            Assert.IsEmpty(client.Events);
            Initialize();
            Initialize();
            analytics.ConfigAssigned(null, 200);
            analytics.ConfigAssigned(" ", 200);
            Assert.IsEmpty(client.Events);
            Assert.AreEqual(1, client.Initializations);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void UnavailableOrFailingAnalyticsNeverThrows(bool failInitialization, bool failRecording)
        {
            client.Available = failInitialization || failRecording;
            client.FailInitialization = failInitialization;
            client.FailRecording = failRecording;
            Assert.DoesNotThrow(Initialize);
            Assert.DoesNotThrow(() => analytics.BattleStarted());
            Assert.IsEmpty(client.Events);
        }

        [TestCase(true, false, "development", true)]
        [TestCase(false, true, "development", true)]
        [TestCase(false, false, "development", false)]
        [TestCase(true, true, "production", false)]
        [TestCase(false, true, "production", false)]
        public void AutomaticConsentIsRestrictedToDevelopment(bool editor, bool build, string environment, bool expected) =>
            Assert.AreEqual(expected, UgsAnalyticsClient.DevelopmentConsentAllowed(editor, build, environment));

        [Test]
        public async Task CancelledRemoteConfigPreservesDefaultsWithoutAnAssignment()
        {
            Initialize();
            var root = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Config/GameConfig.asset");
            var config = new ScriptableObjectConfigService(root);
            var remote = new UgsRemoteConfigService(new UgsService(), config, analytics);
            var before = config.Economy;
            // Cancellation also prevents a live fetch if another test initialized UGS.
            await remote.InitializeAsync(new CancellationToken(true));
            Assert.AreSame(before, config.Economy);
            Assert.IsEmpty(client.Events);
        }

        [Test]
        public void OnlyAnAppliedValidAssignmentRecordsOnceAndAssetsStayUnchanged()
        {
            Initialize();
            var root = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Config/GameConfig.asset");
            int authoredWin = root.Economy.BattleRewards.Win;
            var config = new ScriptableObjectConfigService(root);
            var remote = new UgsRemoteConfigService(new UgsService(), config, analytics);
            Assert.IsFalse(remote.ApplyAssignment("invalid", 0, 30, 100));
            Assert.IsEmpty(client.Events);
            Assert.IsTrue(remote.ApplyAssignment("actual-sdk-metadata", 200, 30, 100));
            Assert.IsFalse(remote.ApplyAssignment("actual-sdk-metadata", 200, 30, 100));
            Assert.AreEqual("actual-sdk-metadata", client.Events.Single().Parameters["assignment_id"]);
            Assert.AreEqual(200, client.Events.Single().Parameters["win_reward"]);
            Assert.AreEqual(authoredWin, root.Economy.BattleRewards.Win);
        }

        [Test]
        public void MissingMetadataStillAppliesConfigAndRecordingFailureDoesNotUndoIt()
        {
            Initialize();
            var root = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Config/GameConfig.asset");
            var config = new ScriptableObjectConfigService(root);
            Assert.IsTrue(new UgsRemoteConfigService(new UgsService(), config, analytics).ApplyAssignment(null, 200, 30, 100));
            Assert.IsEmpty(client.Events);
            client.FailRecording = true;
            Assert.DoesNotThrow(() => new UgsRemoteConfigService(new UgsService(), config, analytics).ApplyAssignment("sdk-metadata", 210, 30, 100));
            Assert.AreEqual(210, config.Economy.BattleRewards.Win);
        }
    }
}
