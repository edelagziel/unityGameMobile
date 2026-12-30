using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.Services.Ads
{
    /// <summary>
    /// A pretend ad for the Editor, without Google and without a phone: "loads" for a second,
    /// "plays" for two, and always pays. So the button and the reward can be tested in Play mode.
    /// </summary>
    public sealed class DummyAdsService : MonoBehaviour, IAdsService, IInitializableService
    {
        private const float LoadSec = 1f;
        private const float WatchSec = 2f;

        private Action reward;

        public bool IsRewardedReady { get; private set; }
        public bool IsShowing => reward != null;
        public event Action RewardedReadyChanged;

        public Task InitializeAsync(CancellationToken cancellation)
        {
            Invoke(nameof(OnLoaded), LoadSec);
            return Task.CompletedTask;
        }

        public void ShowRewarded(Action onReward)
        {
            if (onReward == null) throw new ArgumentNullException(nameof(onReward));
            if (!IsRewardedReady) return;
            reward = onReward;
            IsRewardedReady = false;
            Debug.Log("Dummy ad: playing.");
            RewardedReadyChanged?.Invoke();
            Invoke(nameof(OnWatched), WatchSec);
        }

        private void OnLoaded()
        {
            IsRewardedReady = true;
            Debug.Log("Dummy ad: loaded.");
            RewardedReadyChanged?.Invoke();
        }

        private void OnWatched()
        {
            var earned = reward;
            reward = null;
            Debug.Log("Dummy ad: watched to the end.");
            Invoke(nameof(OnLoaded), LoadSec); // the next ad, like the real service
            earned();
        }
    }
}
