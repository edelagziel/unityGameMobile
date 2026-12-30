using System;
using Game.Services.Config;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    /// <summary>
    /// Where our rewarded ad sits (DECISIONS.md, 2026-12-30): on the Victory screen,
    /// "watch an ad and get the win reward again". A loss has no offer.
    /// </summary>
    public sealed class WinAdController : IStartable, IDisposable
    {
        private const string Source = "rewarded_ad"; // in the cash_earned event

        private readonly LevelView view;
        private readonly IConfigService config;
        private readonly RewardedOffer offer;
        private bool started;

        public WinAdController(LevelView view, IConfigService config, RewardedOffer offer)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.offer = offer ?? throw new ArgumentNullException(nameof(offer));
        }

        public void Start()
        {
            if (started) return;
            started = true;
            view.Shown += offer.Close;
            view.Finished += OnBattleFinished;
            view.BackToMenuPressed += offer.Close;
        }

        public void Dispose()
        {
            if (!started) return;
            started = false;
            view.Shown -= offer.Close;
            view.Finished -= OnBattleFinished;
            view.BackToMenuPressed -= offer.Close;
            offer.Close();
        }

        private void OnBattleFinished(BattleOutcome outcome)
        {
            if (outcome != BattleOutcome.Win) return;
            int reward = config.Economy.BattleRewards.Win;
            offer.Open(view.WinAdButton, reward, Source,
                onPaid: () => view.ShowResult(BattleOutcome.Win, reward * 2)); // "+200" becomes "+400"
        }
    }
}
