using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ScreenNavigation.Tests
{
    /// <summary>A call in the middle of a battle: back to a pause screen, with game time stopped.</summary>
    public sealed class PauseControllerTests
    {
        private GameObject root;
        private LevelView level;
        private Button resumeButton;
        private LevelModel model;
        private FakeAppLifecycle app;
        private PauseController controller;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Pause tests");
            level = Create<LevelView>(root.transform, "Level");
            var pausePanel = Create<PausePanel>(level.transform, "Pause");
            resumeButton = Create<Button>(pausePanel.transform, "Resume");
            Assign(level, "pausePanel", pausePanel);
            Assign(pausePanel, "resumeButton", resumeButton);
            // Edit Mode does not run Awake, so call it like Play Mode would.
            typeof(PausePanel).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(pausePanel, null);
            pausePanel.Hide();

            model = new LevelModel();
            app = new FakeAppLifecycle();
            controller = new PauseController(level, model, app);
            controller.Start();
        }

        [TearDown]
        public void TearDown()
        {
            controller.Dispose();
            Time.timeScale = 1f;
            Object.DestroyImmediate(root);
        }

        [Test]
        public void ComingBackDuringABattleShowsThePauseScreenAndStopsGameTime()
        {
            model.Begin();

            app.ComeBack();
            Assert.IsTrue(level.IsPauseShown);
            Assert.AreEqual(0f, Time.timeScale);

            resumeButton.onClick.Invoke();
            Assert.IsFalse(level.IsPauseShown);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void ComingBackOutsideABattleChangesNothing()
        {
            app.ComeBack(); // on Home, before any battle
            Assert.IsFalse(level.IsPauseShown);

            model.Begin();
            model.Complete();
            app.ComeBack(); // on the battle result
            Assert.IsFalse(level.IsPauseShown);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void DisposeNeverLeavesTheGameFrozen()
        {
            model.Begin();
            app.ComeBack();

            controller.Dispose();

            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void TheBattleTimerCountsOnlyGameTime()
        {
            model.Begin();
            model.Tick(1.5f);
            model.Tick(0f); // paused: Time.deltaTime is 0
            model.Tick(0.75f);
            Assert.AreEqual(2, model.DurationSec);

            model.Complete();
            model.Tick(60f); // reading the result does not count
            Assert.AreEqual(2, model.DurationSec);

            model.Leave();
            model.Begin();
            Assert.AreEqual(0, model.DurationSec, "every battle starts from zero");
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
    }
}
