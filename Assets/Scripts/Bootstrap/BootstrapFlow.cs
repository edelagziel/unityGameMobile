using System;
using System.Collections.Generic;
using System.Threading;
using Game.Services;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace Game.Bootstrap
{
    /// <summary>
    /// Starts every service once, in the order they are registered in <see cref="BootstrapLifetimeScope"/>,
    /// then opens the first scene. It runs once per launch, and again after an account sign-in
    /// (<see cref="BootstrapLifetimeScope.Restart"/>).
    /// </summary>
    public sealed class BootstrapFlow : IAsyncStartable
    {
        private readonly IReadOnlyList<IInitializableService> services;
        private readonly string firstScene;

        public BootstrapFlow(IReadOnlyList<IInitializableService> services, string firstScene)
        {
            this.services = services ?? throw new ArgumentNullException(nameof(services));
            if (string.IsNullOrEmpty(firstScene))
                throw new ArgumentException("Set First Scene on BootstrapLifetimeScope.", nameof(firstScene));
            this.firstScene = firstScene;
        }

        public async Awaitable StartAsync(CancellationToken cancellation)
        {
            // 30 FPS on the phone (see DECISIONS.md). The Editor keeps its own pacing:
            // a capped Editor delays UI rendering and breaks the Skill Tree play mode tests.
            if (!Application.isEditor) Application.targetFrameRate = 30;

            for (var i = 0; i < services.Count; i++)
            {
                await services[i].InitializeAsync(cancellation);
                // Play mode stopped or the app quit while a service was waiting (e.g. for the network): stop quietly.
                if (cancellation.IsCancellationRequested) return;
                Debug.Log($"Bootstrap: {i + 1} · {services[i].GetType().Name} ready");
            }

            Debug.Log($"Bootstrap: services ready, opening {firstScene}");
            await SceneManager.LoadSceneAsync(firstScene);
        }
    }
}
