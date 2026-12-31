using System;

namespace Game.Services.Ads
{
    /// <summary>
    /// Rewarded ads: the player chooses to watch an ad and gets something for it.
    /// Screens know only this interface. Bootstrap decides which class is behind it.
    /// </summary>
    public interface IAdsService
    {
        /// <summary>True when an ad is loaded and can be shown now. While it is false, keep the button off.</summary>
        bool IsRewardedReady { get; }

        /// <summary>True from the moment the ad opens until it closes.</summary>
        bool IsShowing { get; }

        /// <summary>An ad became ready, or is not ready anymore.</summary>
        event Action RewardedReadyChanged;

        /// <summary>Shows the ad. Calls <paramref name="onReward"/> only if the player earned the reward.</summary>
        void ShowRewarded(Action onReward);
    }
}
