# Battle Forge events — Milestone 7

The names and types below are the Unity Dashboard contract. Integers are C# `int` values (Dashboard **Integer**), `bool` is **Boolean**, and `string` is **String**. Custom payloads contain gameplay identifiers and numbers only; no account names, Player IDs, passwords, or other personal information are added. Unity supplies its own standard event metadata.

| Event | When / recording location | Parameters | Question answered |
| --- | --- | --- | --- |
| `battle_started` | `LevelController`: once when a new Level battle is shown, including an initially visible Level | None | How many players begin a battle? |
| `battle_completed` | `LevelController`: once after the result is accepted and its reward granted | `won: bool`, `duration_sec: int`, `cash_earned: int` | Do players win, how long do battles take, and what do they earn? |
| `shop_opened` | `ShopController.OnShown`: when the Shop becomes visible | None | Do players visit the Shop placeholder? |
| `upgrade_bought` | Nothing records it since the Skill Tree was removed; the future Upgrade system should record it only after the wallet saves a successful purchase receipt | `upgrade_id: string`, `price: int`, `new_level: int` | Which permanent upgrades are bought, at what price and resulting level? |
| `cash_earned` | `BattleRewardGranter.Grant` and `RewardedOffer`: after a positive gameplay reward is saved | `amount: int`, `source: string` | How much Cash enters the economy, and from where? |
| `config_assigned` | `UgsRemoteConfigService`: after a successful **remote** fetch passes validation and is applied | `assignment_id: string`, `win_reward: int` | Which real Remote Config assignment and effective win reward did this session receive? |

`upgrade_id` is the receipted product ID (the removed Skill Tree used IDs such as `skill/global/player/drill`; the new system defines its own). `new_level` and `price` are the accepted target and quoted Cash price, not values recomputed after the purchase.

`source` is `battle` for a battle reward, or `rewarded_ad` for the Cash a watched ad pays (Milestone 9). Loading/restoring balances, spending, and purchases do not emit `cash_earned`. Zero rewards emit completion with `cash_earned = 0` and no income event. Cash amounts use the actual balance increase, including saturation at the wallet's integer limit.

`duration_sec` is game time from battle entry to the first accepted completion: the sum of `Time.deltaTime`, truncated to whole seconds. Since Milestone 8 it does not include time in the background or on the pause screen; before that it was wall time (`Stopwatch`), so older events can be longer. The current Win/Lose buttons are stand-ins, so this measures time spent in the prototype battle screen, not implemented combat. Leaving with Back abandons the attempt without a completion event; another entry starts a new attempt. Repeated finish callbacks (including synchronous reward observers) cannot pay or record again. Starting controllers twice does not resubscribe.

`assignment_id` comes from the SDK's `appConfig.assignmentId`. Failed/cached fetches, invalid merged economies, repeated initialization and absent/blank metadata emit no assignment event. Missing metadata does not prevent applying a valid economy. No assignment ID is fabricated. All values remain in memory; authored ScriptableObjects are unchanged. The existing win-reward Remote Config key is **`win`**, alongside unchanged `lose` and `baseCost` keys.

## Funnel

`gameStarted` → `battle_started` → `battle_completed` → `upgrade_bought` (`skill_tree_opened` was removed with the Skill Tree; the Dashboard funnel may still list it)

The development funnel **Battle to Upgrade Conversion** measures session start → battle completion regardless of outcome → skill tree → upgrade purchase, without a Boolean filter. On 2026-12-16 it showed 100% across five steps for one development user. The original won = true filter showed 0% despite a valid event displaying won as 1; the cause was not established. The Boolean parameter remains in the schema and production code. The supplied capture does not establish date range or conversion window. `gameStarted` is an automatic Unity standard event; the game must not record a duplicate custom event. [Unity standard events](https://docs.unity.com/en-us/analytics/events/standard-events).

This funnel demonstrates technical instrumentation. It does not prove the reward experiment improves daily play time or retention. The Shop is a placeholder; no purchases or new gameplay have been added for measurement. See [setup and manual evidence](README.md#milestone-7) and [the experiment decision](DECISIONS.md).

## Collection and failures

Bootstrap initializes UGS, then `UgsAnalyticsService`, before Remote Config or gameplay can emit an event. `UgsAnalyticsClient` is the only SDK recording boundary. Typed service methods create immutable, typed event payloads with centralized names. A replaceable `IAnalyticsClient` supports deterministic tests without sending data.

With Unity 6000.6.7f1 and Analytics 6.3.0, the client uses `EndUserConsent` after UGS initialization. Only the Editor or a Development Build in the `development` environment automatically grants Analytics consent for the exercise. Other builds do not grant consent; a production consent UI is outside this milestone. Existing explicit granted consent can be honored by the SDK. See [Unity consent guidance](https://docs.unity.com/en-us/analytics/get-started/get-started).

Initialization and recording exceptions are caught inside the Analytics service. When unavailable, events are dropped without blocking startup, rewards, purchases or offline play. There is no application-level replay queue; when the SDK accepts an event it handles its own batching and delivery. Successful local recording does not prove Dashboard ingestion. An unavailable service is retried on the next Bootstrap lifecycle, not on every gameplay callback.
