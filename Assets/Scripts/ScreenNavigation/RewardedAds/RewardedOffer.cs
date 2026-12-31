using System;
using Game.Services.Ads;
using Game.Services.Analytics;
using Game.Services.Wallet;

namespace Game.ScreenNavigation
{
    /// <summary>
    /// One deal: "watch an ad, get this much Cash". The same rules for every screen:
    /// the button is on only while an ad is ready, the Cash comes only when the ad was earned, and only once.
    /// To put an ad somewhere new, add a <see cref="RewardedAdButton"/> there and call <see cref="Open"/>.
    /// </summary>
    public sealed class RewardedOffer
    {
        private readonly IAdsService ads;
        private readonly IWalletService wallet;
        private readonly IAnalyticsService analytics;
        private Deal current;

        public RewardedOffer(IAdsService ads, IWalletService wallet, IAnalyticsService analytics)
        {
            this.ads = ads ?? throw new ArgumentNullException(nameof(ads));
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
        }

        /// <param name="source">Where the Cash came from, for the cash_earned event.</param>
        /// <param name="onPaid">Runs after the Cash is in the wallet, if the offer is still open.</param>
        public void Open(RewardedAdButton button, int cash, string source, Action onPaid = null)
        {
            Close();
            if (button == null || cash <= 0) return;
            current = new Deal { Button = button, Cash = cash, Source = source, OnPaid = onPaid };
            button.Pressed += OnPressed;
            ads.RewardedReadyChanged += Refresh;
            button.Show(cash);
            Refresh();
        }

        public void Close()
        {
            if (current == null) return;
            ads.RewardedReadyChanged -= Refresh;
            current.Button.Pressed -= OnPressed;
            current.Button.Hide();
            current = null;
        }

        private void Refresh() => current.Button.SetOn(ads.IsRewardedReady);

        private void OnPressed()
        {
            current.Button.SetOn(false); // no second tap. Closed early? It turns on again with the next ad.
            var deal = current;
            ads.ShowRewarded(() => Pay(deal));
        }

        private void Pay(Deal deal)
        {
            if (deal.Paid) return;
            deal.Paid = true;
            int before = wallet.Cash;
            wallet.Add(deal.Cash); // the wallet saves at once
            int granted = wallet.Cash - before;
            if (granted > 0) analytics.CashEarned(granted, deal.Source);
            if (deal != current) return; // the player already left this screen: paid, nothing to update
            Close();
            deal.OnPaid?.Invoke();
        }

        private sealed class Deal
        {
            public RewardedAdButton Button;
            public int Cash;
            public string Source;
            public Action OnPaid;
            public bool Paid;
        }
    }
}
