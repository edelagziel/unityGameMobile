using System;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    public sealed class UpgradesController : IStartable, IDisposable
    {
        private readonly UpgradesView view;
        private readonly UpgradesModel model;
        private readonly IScreenNavigator navigator;
        private bool started;

        public UpgradesController(UpgradesView view, UpgradesModel model, IScreenNavigator navigator)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        }

        public void Start()
        {
            if (started) return;
            started = true;
            view.TabPressed += OnUpgradesPressed;
            view.Shown += view.SelectTab;
            if (view.isActiveAndEnabled) view.SelectTab();
        }

        public void Dispose()
        {
            if (!started) return;
            started = false;
            view.TabPressed -= OnUpgradesPressed;
            view.Shown -= view.SelectTab;
        }

        private void OnUpgradesPressed() => navigator.ResetTo<UpgradesView>();
    }
}
