using System;
using Game.Services.Analytics;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    public sealed class ShopController : IStartable, IDisposable
    {
        private readonly ShopView view;
        private readonly ShopModel model;
        private readonly IScreenNavigator navigator;
        private readonly IAnalyticsService analytics;
        private bool started;

        public ShopController(ShopView view, ShopModel model, IScreenNavigator navigator, IAnalyticsService analytics)
        {
            this.analytics = analytics;
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        }

        public void Start()
        {
            if (started) return;
            started = true;
            view.TabPressed += OnShopPressed;
            view.Shown += OnShown;
            if (view.isActiveAndEnabled) OnShown();
        }

        public void Dispose()
        {
            if (!started) return;
            started = false;
            view.TabPressed -= OnShopPressed;
            view.Shown -= OnShown;
        }

        private void OnShown() { view.SelectTab(); analytics.ShopOpened(); }

        private void OnShopPressed() => navigator.ResetTo<ShopView>();
    }
}
