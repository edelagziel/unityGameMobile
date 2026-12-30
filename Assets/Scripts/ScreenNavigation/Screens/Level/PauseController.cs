using System;
using Game.Services;
using UnityEngine;
using VContainer.Unity;

namespace Game.ScreenNavigation
{
    /// <summary>
    /// Back from a call in the middle of a battle: stop the game and show the pause screen,
    /// so the player does not lose before their thumb is on the screen again.
    /// </summary>
    public sealed class PauseController : IStartable, IDisposable
    {
        private readonly LevelView view;
        private readonly LevelModel model;
        private readonly IAppLifecycle app;
        private bool started;

        public PauseController(LevelView view, LevelModel model, IAppLifecycle app)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            this.app = app ?? throw new ArgumentNullException(nameof(app));
        }

        public void Start()
        {
            if (started) return;
            started = true;
            app.Returned += OnReturned;
            view.ResumePressed += OnResumePressed;
        }

        // The app lifecycle outlives this scene, so unsubscribe. And never leave the game frozen.
        public void Dispose()
        {
            if (!started) return;
            started = false;
            app.Returned -= OnReturned;
            view.ResumePressed -= OnResumePressed;
            Time.timeScale = 1f;
        }

        private void OnReturned()
        {
            if (!model.Running) return; // on Home or on the battle result there is nothing to pause
            Time.timeScale = 0f;        // Time.deltaTime becomes 0, so every game-time timer stops
            view.ShowPause();
        }

        private void OnResumePressed()
        {
            view.HidePause();
            Time.timeScale = 1f;
        }
    }
}
