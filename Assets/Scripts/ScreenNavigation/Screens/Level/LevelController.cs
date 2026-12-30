using System;
using Game.Services.Config;
using Game.Services.Analytics;
using Game.Services.Haptics;
using UnityEngine;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    public sealed class LevelController : IStartable, ITickable, IDisposable
    {
        private readonly IAnalyticsService analytics;
        private readonly IHapticsService haptics;
        private readonly LevelView view;
        private readonly LevelModel model;
        private readonly IScreenNavigator navigator;
        private readonly BattleRewardGranter rewards;
        private bool started;

        public LevelController(LevelView view, LevelModel model, IScreenNavigator navigator, BattleRewardGranter rewards, IAnalyticsService analytics, IHapticsService haptics)
        {
            this.analytics = analytics;
            this.haptics = haptics ?? throw new ArgumentNullException(nameof(haptics));
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
            this.rewards = rewards ?? throw new ArgumentNullException(nameof(rewards));
        }

        public void Start()
        {
            if (started) return;
            started = true;
            view.Shown += OnShown;
            if (view.isActiveAndEnabled) OnShown();
            view.BackPressed += OnBackPressed;
            view.Finished += OnFinished;
            view.BackToMenuPressed += OnBackToMenuPressed;
        }

        public void Dispose()
        {
            if (!started) return;
            started = false;
            view.Shown -= OnShown;
            view.BackPressed -= OnBackPressed;
            view.Finished -= OnFinished;
            view.BackToMenuPressed -= OnBackToMenuPressed;
        }

        // VContainer calls this every frame. The battle timer counts game time only:
        // nothing is added in the background or on the pause screen.
        public void Tick() => model.Tick(Time.deltaTime);

        private void OnShown()
        {
            if (model.Completed) model.Leave();
            if (!model.Begin()) return;
            analytics.BattleStarted();
            haptics.Play(Haptic.BattleStart);
        }

        private void OnBackPressed() { model.Leave(); navigator.Pop(); }

        private void OnFinished(BattleOutcome outcome)
        {
            if (!model.Complete()) return;
            var reward = rewards.Grant(outcome);
            analytics.BattleCompleted(outcome, model.DurationSec, reward);
            view.ShowResult(outcome, reward);
            // Same frame as the result panel. Losing already feels bad, so it gets only a tiny tap.
            haptics.Play(outcome == BattleOutcome.Win ? Haptic.Win : Haptic.Tap);
        }

        private void OnBackToMenuPressed() { model.Leave(); navigator.ResetTo<MainMenuView>(); }
    }
}
