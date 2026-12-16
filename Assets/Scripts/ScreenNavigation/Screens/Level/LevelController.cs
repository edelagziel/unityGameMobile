using System;
using Game.Services.Config;
using Game.Services.Analytics;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    public sealed class LevelController : IStartable, IDisposable
    {
        private readonly IAnalyticsService analytics;
        private readonly LevelView view;
        private readonly LevelModel model;
        private readonly IScreenNavigator navigator;
        private readonly BattleRewardGranter rewards;
        private bool started;

        public LevelController(LevelView view, LevelModel model, IScreenNavigator navigator, BattleRewardGranter rewards, IAnalyticsService analytics)
        {
            this.analytics = analytics;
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

        private void OnShown()
        {
            if (model.Completed) model.Leave();
            if (model.Begin()) analytics.BattleStarted();
        }

        private void OnBackPressed() { model.Leave(); navigator.Pop(); }

        private void OnFinished(BattleOutcome outcome)
        {
            if (!model.Complete()) return;
            var reward = rewards.Grant(outcome);
            analytics.BattleCompleted(outcome, model.DurationSec, reward);
            view.ShowResult(outcome, reward);
        }

        private void OnBackToMenuPressed() { model.Leave(); navigator.ResetTo<MainMenuView>(); }
    }
}
