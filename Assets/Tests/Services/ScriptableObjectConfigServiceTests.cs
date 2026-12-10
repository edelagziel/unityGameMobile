using System;
using System.Threading;
using Game.Services.Config;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEngine.TestTools;
using System.Text.RegularExpressions;
using Object = UnityEngine.Object;

namespace Game.Services.Tests
{
    public sealed class ScriptableObjectConfigServiceTests
    {
        private EconomyConfig economy;
        private GameConfig root;

        [SetUp]
        public void SetUp() => root = ScriptableObject.CreateInstance<GameConfig>();

        private void AssignEconomy()
        {
            var serialized = new SerializedObject(root);
            serialized.FindProperty("economy").objectReferenceValue = economy;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            // Domain reload is off, so destroy what a test created.
            Object.DestroyImmediate(root);
            if (economy != null) Object.DestroyImmediate(economy);
        }

        [Test]
        public void LocalStartupUsesACopyOfTheBootstrapDefaults()
        {
            economy = EconomyConfig.Create(new BattleRewards(150, 30), new PriceCurve(100, 1.5f, 10));
            AssignEconomy();
            var config = new ScriptableObjectConfigService(root);

            config.InitializeAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreNotSame(economy, config.Economy);
            Assert.AreEqual(150, config.Economy.BattleRewards.Win);
            Assert.AreEqual(30, config.Economy.BattleRewards.Lose);
            Assert.AreEqual(100, config.Economy.Upgrade.BaseCost);
            Assert.AreEqual(1.5f, config.Economy.Upgrade.Growth);
        }

        [Test]
        public void RemoteValuesReplaceOnlyTheThreeRuntimeFields()
        {
            economy = EconomyConfig.Create(new BattleRewards(150, 30), new PriceCurve(100, 1.5f, 10));
            AssignEconomy();
            var config = new ScriptableObjectConfigService(root);

            config.ApplyRemoteEconomy(210, 45, 70);

            Assert.AreEqual(210, config.Economy.BattleRewards.Win);
            Assert.AreEqual(45, config.Economy.BattleRewards.Lose);
            Assert.AreEqual(70, config.Economy.Upgrade.BaseCost);
            Assert.AreEqual(1.5f, config.Economy.Upgrade.Growth);
            Assert.AreEqual(10, config.Economy.Upgrade.MaxLevel);
            Assert.AreEqual(150, root.Economy.BattleRewards.Win);
            Assert.AreEqual(30, root.Economy.BattleRewards.Lose);
            Assert.AreEqual(100, root.Economy.Upgrade.BaseCost);
        }

        [TestCase(10, 11, 70)]
        [TestCase(210, 45, 0)]
        public void InvalidRemoteEconomyKeepsAllLocalValues(int win, int lose, int baseCost)
        {
            economy = EconomyConfig.Create(new BattleRewards(150, 30), new PriceCurve(100, 1.5f, 10));
            AssignEconomy();
            var config = new ScriptableObjectConfigService(root);
            var local = config.Economy;

            LogAssert.Expect(LogType.Warning, new Regex("^Remote Config: keeping local economy"));
            config.ApplyRemoteEconomy(win, lose, baseCost);

            Assert.AreSame(local, config.Economy);
        }

        [Test]
        public void AMissingAssetIsReportedAtStartup() =>
            Assert.Throws<ArgumentNullException>(() => new ScriptableObjectConfigService(null));

        [Test]
        public void MissingEconomyIsReportedAtStartup() =>
            Assert.Throws<ArgumentException>(() => new ScriptableObjectConfigService(root));

        [TestCase(0, 0, 0, 0f, 0, "Battle rewards")]
        [TestCase(0, 0, 100, 1.5f, 10, "Battle rewards")]
        [TestCase(150, -1, 100, 1.5f, 10, "Battle rewards")]
        [TestCase(30, 150, 100, 1.5f, 10, "Battle rewards")]
        [TestCase(150, 30, 0, 1.5f, 10, "Upgrade")]
        [TestCase(150, 30, 100, 0.9f, 10, "Upgrade")]
        [TestCase(150, 30, 100, float.NaN, 10, "Upgrade")]
        [TestCase(150, 30, 100, 1.5f, 0, "Upgrade")]
        public void InvalidNumbersAreLoggedAndStartupContinues(
            int win, int lose, int baseCost, float growth, int maxLevel, string problem)
        {
            economy = EconomyConfig.Create(new BattleRewards(win, lose), new PriceCurve(baseCost, growth, maxLevel));
            AssignEconomy();
            var config = new ScriptableObjectConfigService(root);

            LogAssert.Expect(LogType.Error, new Regex($"^EconomyConfig: {problem}"));
            config.InitializeAsync(CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreNotSame(economy, config.Economy);
        }
    }
}
