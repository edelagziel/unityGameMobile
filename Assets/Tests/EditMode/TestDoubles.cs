using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Services.Ads;
using Game.Services.Config;
using Game.Services.Haptics;
using Game.Services.Notifications;
using Game.Services.Settings;
using Game.Services.Wallet;
using Object = UnityEngine.Object;

namespace Game.ScreenNavigation.Tests
{
    /// <summary>Counts restarts instead of reloading the Bootstrap scene.</summary>
    internal sealed class RecordingRestart : Game.Services.IGameRestart
    {
        public int Count { get; private set; }
        public void Restart() => Count++;
    }

    /// <summary>Plays the role of Android: the test decides when the player comes back.</summary>
    internal sealed class FakeAppLifecycle : Game.Services.IAppLifecycle
    {
        public event Action Returned;
        public void ComeBack() => Returned?.Invoke();
    }

    /// <summary>Records the moments instead of vibrating.</summary>
    internal sealed class RecordingHaptics : IHapticsService
    {
        public readonly List<Haptic> Played = new();
        public void Play(Haptic haptic) => Played.Add(haptic);
    }

    /// <summary>Settings in memory, with the same defaults as SettingsService.</summary>
    internal sealed class FakeSettings : ISettingsService
    {
        public bool VibrationOn { get; set; } = true;
        public bool RemindersOn { get; set; }
        public DateTime AskReminderAfter { get; set; }
    }

    /// <summary>Counts Android's permission dialogs. <see cref="PlayerAllows"/> is the player's answer.</summary>
    internal sealed class FakeNotifications : INotificationService
    {
        public bool PlayerAllows = true;
        public int DialogCount { get; private set; }

        public Task<bool> AskPermissionAsync()
        {
            DialogCount++;
            return Task.FromResult(PlayerAllows);
        }

        public void ScheduleReminder() { }
        public void CancelAll() { }
    }

    /// <summary>Plays the role of the ad network: the test decides when an ad loads, pays and closes.</summary>
    internal sealed class FakeAds : IAdsService
    {
        private Action reward;

        public bool IsRewardedReady { get; private set; }
        public bool IsShowing => reward != null;
        public int ShowCount { get; private set; }
        public event Action RewardedReadyChanged;

        public void ShowRewarded(Action onReward)
        {
            if (!IsRewardedReady) return;
            ShowCount++;
            reward = onReward;
            SetReady(false);
        }

        public void LoadAd() => SetReady(true);
        public void EarnReward() => reward();
        public void CloseAd() => reward = null;

        private void SetReady(bool ready)
        {
            IsRewardedReady = ready;
            RewardedReadyChanged?.Invoke();
        }
    }

    /// <summary>Records where a controller asked to navigate, instead of showing screens.</summary>
    internal sealed class RecordingNavigator : IScreenNavigator
    {
        public Type LastPushed { get; private set; }
        public Type LastReplaced { get; private set; }
        public Type LastResetTo { get; private set; }
        public int PushCount { get; private set; }
        public int PopCount { get; private set; }

        public bool Push<TView>() where TView : ScreenView
        {
            LastPushed = typeof(TView);
            PushCount++;
            return true;
        }

        public bool Pop()
        {
            PopCount++;
            return true;
        }

        public bool Replace<TView>() where TView : ScreenView
        {
            LastReplaced = typeof(TView);
            return true;
        }

        public bool ResetTo<TView>() where TView : ScreenView
        {
            LastResetTo = typeof(TView);
            return true;
        }
    }

    /// <summary>A wallet in memory, with the same rule as WalletService: only positive amounts.</summary>
    internal sealed class FakeWallet : IWalletService
    {
        public int Cash { get; private set; }
        public int AddCount { get; private set; }
        public event Action<int> CashChanged;

        public void Add(int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), amount, "Cash amounts must be positive.");
            Cash += amount;
            AddCount++;
            CashChanged?.Invoke(Cash);
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), amount, "Cash amounts must be positive.");
            if (amount > Cash) return false;
            Cash -= amount;
            CashChanged?.Invoke(Cash);
            return true;
        }
    }

    /// <summary>A config built in code. Dispose it: domain reload is off, so the asset must be destroyed.</summary>
    internal sealed class FakeConfig : IConfigService, IDisposable
    {
        public FakeConfig(int win, int lose) =>
            Economy = EconomyConfig.Create(new BattleRewards(win, lose), new PriceCurve(baseCost: 100, growth: 1.5f, maxLevel: 10));

        private EconomyConfig Economy { get; }
        IEconomyConfig IConfigService.Economy => Economy;

        public void Dispose()
        {
            if (Economy != null) Object.DestroyImmediate(Economy);
        }
    }
}
