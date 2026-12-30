using Game.Services;
using Game.Services.Ads;
using Game.Services.Analytics;
using Game.Services.Backend;
using Game.Services.Config;
using Game.Services.Haptics;
using Game.Services.Notifications;
using Game.Services.Save;
using Game.Services.Settings;
using Game.Services.Wallet;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace Game.Bootstrap
{
    /// <summary>
    /// The app's root scope, on the only GameObject of the Bootstrap scene (scene 0 in the Scene List).
    /// Registers every service once, keeps them alive across scene loads (DontDestroyOnLoad),
    /// and starts <see cref="BootstrapFlow"/>.
    /// </summary>
    public sealed class BootstrapLifetimeScope : LifetimeScope
    {
        [SerializeField] private string firstScene = "Home";
        [Tooltip("Local configuration defaults: Assets/Config/GameConfig.asset.")]
        [SerializeField] private GameConfig gameConfig;

        private static BootstrapLifetimeScope instance;

        protected override void Awake()
        {
            // Bootstrap runs once per launch. A second copy would mean a second set of services.
            if (instance != null)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            base.Awake();
        }

        protected override void OnDestroy()
        {
            if (instance == this) instance = null;
            base.OnDestroy();
        }

        /// <summary>
        /// Starts the game again from the Bootstrap scene (scene 0): the old services are disposed
        /// and a new set loads the data of the player who is signed in now. Used after an account sign-in.
        /// </summary>
        public static void Restart()
        {
            if (instance != null)
            {
                Destroy(instance.gameObject);
                instance = null;
            }
            SceneManager.LoadScene(0);
        }

        protected override void Configure(IContainerBuilder builder)
        {
            // Services, in init order: BootstrapFlow starts them from top to bottom.
            // Settings, haptics and reminders need no network, so they start first:
            // an old reminder is cancelled the moment the game opens.
            // Settings belong to this phone, so they get their own PlayerPrefs save, not the cloud one.
            builder.Register<SettingsService>(_ => new SettingsService(new PlayerPrefsSaveService()), Lifetime.Singleton)
                .AsImplementedInterfaces();
#if UNITY_ANDROID && !UNITY_EDITOR
            builder.Register<AndroidHaptics>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AndroidNotificationService>(Lifetime.Singleton).AsImplementedInterfaces();
#else
            // The Editor has no Java: the same calls write a line in the Console.
            builder.Register<LogHaptics>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LogNotificationService>(Lifetime.Singleton).AsImplementedInterfaces();
#endif

            // UGS goes next: Cloud Save and Remote Config need a signed-in player.
            builder.Register<UgsService>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces(); // 0 · UGS: services + anonymous sign-in
            builder.Register<UgsAnalyticsClient>(Lifetime.Singleton).As<IAnalyticsClient>();
            builder.Register<UgsAnalyticsService>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<UgsCloudSaveStore>(Lifetime.Singleton).As<ICloudSaveStore>();
            // 1 · Save: device first, then cloud. Built by hand: CloudSaveService is the game's ISaveService
            // and also needs one (the device copy), so VContainer would see it asking for itself.
            builder.Register<CloudSaveService>(
                    resolver => new CloudSaveService(new PlayerPrefsSaveService(), resolver.Resolve<ICloudSaveStore>()),
                    Lifetime.Singleton)
                .AsImplementedInterfaces();
            builder.Register<ScriptableObjectConfigService>(Lifetime.Singleton)                     // 2 · Config: the asset above
                .WithParameter(gameConfig)
                .AsSelf().AsImplementedInterfaces();
            builder.Register<UgsRemoteConfigService>(Lifetime.Singleton).As<IInitializableService>();
            builder.Register<WalletService>(Lifetime.Singleton).AsImplementedInterfaces();          // Wallet: loads Cash from Save

            // Ads go last: nothing waits for them. MonoBehaviours, because they need Update and Invoke.
#if UNITY_ANDROID && !UNITY_EDITOR
            builder.RegisterComponentOnNewGameObject<AdMobAdsService>(Lifetime.Singleton, nameof(AdMobAdsService))
#else
            // The Editor has no Google SDK: a pretend ad that always pays.
            builder.RegisterComponentOnNewGameObject<DummyAdsService>(Lifetime.Singleton, nameof(DummyAdsService))
#endif
                .UnderTransform(transform)
                .AsImplementedInterfaces();

            // Listens to Android's pause and focus messages. A child of this object, so it lives in every scene.
            // The callback creates it as soon as the container is ready, before any screen asks for it.
            builder.RegisterComponentOnNewGameObject<AppLifecycle>(Lifetime.Singleton, nameof(AppLifecycle))
                .UnderTransform(transform)
                .AsImplementedInterfaces();
            builder.RegisterBuildCallback(container => container.Resolve<Game.Services.IAppLifecycle>());

            builder.Register<GameRestart>(Lifetime.Singleton).As<Game.Services.IGameRestart>();
            builder.RegisterEntryPoint<BootstrapFlow>().WithParameter("firstScene", firstScene);
        }
    }
}
