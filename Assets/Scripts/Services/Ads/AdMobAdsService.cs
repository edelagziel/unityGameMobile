using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using UnityEngine;

namespace Game.Services.Ads
{
    /// <summary>
    /// Rewarded ads from Google AdMob, on the phone. The only file that uses Google's classes.
    /// Google answers on its own background thread, and Unity objects work only on the main thread.
    /// So every answer goes into a queue, and Update runs it.
    /// </summary>
    public sealed class AdMobAdsService : MonoBehaviour, IAdsService, IInitializableService
    {
        // Google's public TEST ad unit for rewarded ads. Never put a real ID in this repo.
        private const string TestRewardedUnitId = "ca-app-pub-3940256099942544/5224354917";
        private const int MaxRetries = 3;
        private const float RetryDelaySec = 30f;
        private static readonly TimeSpan MaxAdAge = TimeSpan.FromMinutes(55); // Google's ads expire after an hour

        private static bool sdkStarted; // the SDK starts once per launch, even if Bootstrap runs again after a sign-in

        private readonly ConcurrentQueue<Action> mainThread = new();
        private RewardedAd ad;
        private DateTime loadedAt;
        private bool mayLoad;
        private bool loading;
        private int retries;

        public bool IsRewardedReady => ad != null && ad.CanShowAd();
        public bool IsShowing { get; private set; }
        public event Action RewardedReadyChanged;

        public Task InitializeAsync(CancellationToken cancellation)
        {
            try
            {
                if (sdkStarted) OnSdkReady();
                else MobileAds.Initialize(_ => mainThread.Enqueue(OnSdkReady));
                sdkStarted = true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception); // the game works without ads too
            }
            return Task.CompletedTask; // nobody waits for an ad: Home opens at once
        }

        /// <summary>The player taps, the ad covers the screen, and the reward comes only from Google's reward callback.</summary>
        public void ShowRewarded(Action onReward)
        {
            if (onReward == null) throw new ArgumentNullException(nameof(onReward));
            if (!IsRewardedReady) return;
            IsShowing = true;
            ad.Show(_ => mainThread.Enqueue(onReward));
            RewardedReadyChanged?.Invoke();
        }

        private void Update()
        {
            while (mainThread.TryDequeue(out var action)) action();
            if (ad != null && !IsShowing && DateTime.UtcNow - loadedAt > MaxAdAge) Load();
        }

        // Back in the game and still no ad, for example after airplane mode: try again.
        private void OnApplicationPause(bool paused)
        {
            if (paused || !mayLoad || ad != null) return;
            retries = 0;
            Load();
        }

        private void OnDestroy()
        {
            RewardedReadyChanged = null;
            ad?.Destroy();
        }

        private void OnSdkReady()
        {
            mayLoad = true;
            Load();
        }

        private void Load()
        {
            if (loading) return;
            loading = true;
            CancelInvoke(nameof(Load)); // this load replaces a waiting retry
            DropAd();
            RewardedAd.Load(TestRewardedUnitId, new AdRequest(),
                (loaded, error) => mainThread.Enqueue(() => OnLoaded(loaded, error)));
        }

        private void OnLoaded(RewardedAd loaded, LoadAdError error)
        {
            loading = false;
            if (error != null || loaded == null)
            {
                Debug.LogWarning($"Rewarded ad did not load: {error}");
                // A few slow retries, then stop: Google warns against loading in a loop.
                if (retries++ < MaxRetries) Invoke(nameof(Load), RetryDelaySec);
                return;
            }

            retries = 0;
            loadedAt = DateTime.UtcNow;
            ad = loaded;
            ad.OnAdFullScreenContentClosed += () => mainThread.Enqueue(OnClosed);
            ad.OnAdFullScreenContentFailed += failure => mainThread.Enqueue(() => OnFailedToShow(failure));
            Debug.Log("Rewarded ad loaded.");
            RewardedReadyChanged?.Invoke();
        }

        // Closed at the end or in the middle: no reward here. One ad shows once, so load the next one.
        private void OnClosed()
        {
            IsShowing = false;
            Load();
        }

        private void OnFailedToShow(AdError failure)
        {
            Debug.LogWarning($"Rewarded ad did not show: {failure}");
            OnClosed();
        }

        // Google keeps an ad in memory until we destroy it.
        private void DropAd()
        {
            if (ad == null) return;
            ad.Destroy();
            ad = null;
            RewardedReadyChanged?.Invoke();
        }
    }
}
