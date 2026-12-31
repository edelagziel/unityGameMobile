# Battle Forge

**Team:** Eden Lagziel · Alan Zirkiev
**Course:** Mobile Game Development, Shenkar

## Game and platform

Battle Forge is a portrait Android card battler for one-thumb play. The design calls for picking four cards, crafting on a 3×3 table and destroying the enemy base. The prototype demonstrates the Home → battle result → reward → Home loop. [Game pitch](pitch.md)

## Run the prototype

1. Open the project with Unity **6000.6.7f1** and press **Play**. The editor starts from Bootstrap and loads Home.
2. For a phone build, install Android Build Support with its SDK, NDK and OpenJDK. In **File → Build Profiles**, select **Android** and switch platform.
3. Connect an Android 10 (API 29) or newer ARM64 phone with USB debugging enabled, select the device and choose **Build And Run**. Turn on **Development Build**; without it the game sends no Analytics events.

## Architecture
![Scenes, services and init order](docs/architecture.webp)

- **Bootstrap** (scene 0, no UI) starts the services in order, keeps them alive with DontDestroyOnLoad, then opens **Home** (scene 1).
- **Services** initialize in order. `ISaveService` is `CloudSaveService` (Milestone 6): values are saved as JSON on the device first, then pushed to Unity Cloud Save. `IConfigService` reads local defaults from the root asset assigned to Bootstrap. `IWalletService` loads the player's Cash through the save service. `IAdsService` starts last, and nothing waits for it. Screens receive services by constructor injection.
- **Home** holds every screen, including the battle: tabs switch with the screen navigator, Settings and Level open on top and close with Back.
- **Home scopes.** Home has two children of the persistent Bootstrap scope. `HomeLifetimeScope` wires the Cash HUD to the wallet. `ScreenNavigationLifetimeScope` owns screen navigation, the Level screen and its battle reward flow.
- **Runtime assemblies.** `Game` contains Bootstrap and the Cash HUD. `Game.ScreenNavigation` contains the navigator and screens. Both depend on `Services`, which has no dependency on either assembly. [Folder and assembly conventions](AGENTS.md#folder-ownership)

## Milestone 9

A rewarded ad from Google AdMob: after a win, the player can watch an ad and get the win reward again. Test ads only.

**Video:** [win → Watch ad → Google's test ad → the Cash is there](https://drive.google.com/file/d/1IjdV_tUTyMIuuTEbgm9LYYgwJFjSF2dZ/view?usp=sharing)

| Part | Where |
| --- | --- |
| The interface that screens use | [IAdsService](Assets/Scripts/Services/Ads/Interfaces/IAdsService.cs) |
| Android: Google's SDK, the only file that knows it | [AdMobAdsService](Assets/Scripts/Services/Ads/AdMobAdsService.cs) |
| Editor: a pretend ad that always pays | [DummyAdsService](Assets/Scripts/Services/Ads/DummyAdsService.cs) |
| The rules of every "watch an ad for Cash" button | [RewardedOffer](Assets/Scripts/ScreenNavigation/RewardedAds/RewardedOffer.cs) |
| Our place: the Victory screen | [WinAdController](Assets/Scripts/ScreenNavigation/Screens/Level/WinAdController.cs) |

**The rules.** The button is off until an ad is ready. The Cash comes only in Google's reward callback, so closing the ad early pays nothing. One ad shows once, and the next one loads after it closes. Without internet the button stays off and the game still plays.

**Notes.** Version, steps and one AI mistake: [INTEGRATION.md](INTEGRATION.md). What the SDK added to our app: [PERMISSIONS.md](PERMISSIONS.md). Why the ad sits there: [DECISIONS.md](DECISIONS.md).

## Milestone 8

When the phone interrupts: a call, Home, another app, a kill. One component, [AppLifecycle](Assets/Scripts/Bootstrap/AppLifecycle.cs), hears it from Android and tells the rest of the game.

| Android says | The game does |
| --- | --- |
| Focus lost (notification shade, a dialog) | Saves |
| Paused (Home, a call, another app) | Saves, and schedules one reminder |
| Back | Cancels the reminder. In a battle: stops game time and shows the pause screen |
| Killed | Android sends nothing, so everything is already done |

**Survives a kill.** Cash is written to the phone the moment it changes, and `SaveNow()` runs again when the game loses focus and when it is paused. Nothing waits for `OnApplicationQuit`. **Video:** [win a battle → swipe the game away → open it again → the Cash is there](https://drive.google.com/file/d/13YonRZ8lcuyvN4ZD04M9FWmai6z1XrQX/view?usp=sharing)

**Pause on return.** Coming back during a battle shows a pause screen with Resume. The battle timer adds up `Time.deltaTime`, so it does not count time in the background or on the pause screen.

**Return reminder.** After a won battle the game asks "Want a reminder for your next battle?", and only a Yes opens Android's permission dialog. One reminder is scheduled when the player leaves, 24 hours later and only between 09:00 and 22:00, and cancelled when they come back. In a Development Build it comes after about 10 seconds, so it can be tested. [Decision and rule](DECISIONS.md)

<img src="docs/milestone-8/reminder.jpg" width="280" alt="The reminder on a phone">

**Haptics.** [AndroidHaptics](Assets/Scripts/Services/Haptics/AndroidHaptics.cs) calls Android's `VibrationEffect` through `AndroidJavaObject`. Settings has a **Vibration** toggle, on by default and saved.

| Moment | Effect |
| --- | --- |
| A battle starts | `EFFECT_CLICK` |
| Victory | `EFFECT_HEAVY_CLICK` |
| Defeat | `EFFECT_TICK` |
| Vibration turned on | `EFFECT_TICK` |

**Permissions.** Every permission in the final manifest, who added it and why: [PERMISSIONS.md](PERMISSIONS.md)

## Milestone 7

**Analytics architecture.** `Assets/Scripts/Services/Analytics` adds constructor-injected `IAnalyticsService` and `UgsAnalyticsService` in the Services assembly. Typed event payloads and centralized names define the exact [EVENTS.md](EVENTS.md) contract. `UgsAnalyticsClient` alone records through Unity Analytics. Tests replace `IAnalyticsClient` with an in-memory recorder or use an explicit no-op service.

**Startup:** UGS initialization and sign-in → Analytics initialization/consent → Cloud Save → local configuration validation → Remote Config fetch/application and `config_assigned` → wallet → skills → Home. Unity **6000.6.7f1**, Analytics **6.3.0**, Core **1.19.1**, Remote Config **4.3.1** (runtime **4.0.4**). Analytics uses Unity's `EndUserConsent` API, preserving other consent fields. Automatic Analytics consent is limited to Editor/Development Builds in `development`; release builds do not grant it. No new production consent UI is included. [Unity consent API guidance](https://docs.unity.com/en-us/analytics/get-started/get-started).

Analytics exceptions are isolated inside the service, so offline startup, saved purchases and rewards continue. Calls before initialization or while unavailable are dropped; the SDK handles accepted events' batching. No custom player/account details are sent. Scene and prefab wiring remains unchanged.

### Validated in development — 2026-12-16

The team manually tested Unity Editor against the actual Unity Cloud development environment. All seven custom events reached **Valid Events**: battle_started, battle_completed, skill_tree_opened, shop_opened, upgrade_bought, cash_earned and config_assigned. The two Event Browser captures below together show all seven types.

![Valid custom events including shop and config assignment](docs/milestone-7-screenshots/event-browser.png)
*Event Browser: valid shop_opened after enabling its Dashboard schema, plus assignment and progression events.*

![Additional valid events including battle completion](docs/milestone-7-screenshots/event-browser-additional.png)
*Event Browser: battle_completed, cash_earned, upgrade_bought and automatic gameStarted.*

The team inspected battle_completed: won = true (displayed as 1), duration_sec = 2, cash_earned = 200. config_assigned carried a nonempty UUID returned by Remote Config and win_reward = 200; the game showed +200 Cash for victory. These payload checks are team-reported manual results; no separate config_assigned JSON screenshot is supplied. Earlier invalid events, including shop_opened while its schema was disabled, were resolved by Dashboard schema configuration. New shop events were valid after enabling it and re-entering Shop; no code change was required.

### Active Game Override

**Win Reward Experiment**, development: Integer key **win**, published control **150**, treatment **200**, all eligible development players, JEXL condition true, **50% rollout**, one variant. Enabled immediately, runs indefinitely, Medium priority; statistical significance tracking disabled. The old published development win = 210 was replaced with 150; lose = 45 and baseCost = 70 remain unchanged.

![Enabled win reward override](docs/milestone-7-screenshots/game-override.png)
*Enabled override: win = 200, one variant, 50% of the selected audience, indefinite schedule and Medium priority.*

![Published development Remote Config values](docs/milestone-7-screenshots/remote-config.png)
*Published default win = 150, lose = 45 and baseCost = 70, with no unpublished changes.*

Treatment 200 was verified in-game and through config_assigned. Control 150 was verified in Remote Config only, without an independent second player in-game. A single player's assignment does not establish a population split. [Decision and metrics](DECISIONS.md).

### Battle to Upgrade Conversion

Final funnel: gameStarted → battle_started → battle_completed → skill_tree_opened → upgrade_bought, **without a won filter**. It measures session start, battle completion regardless of outcome, opening progression and purchasing an upgrade.

![Battle to Upgrade Conversion funnel](docs/milestone-7-screenshots/funnel.png)
*All five steps completed by one development test user: 100% completion. This is technical classroom validation.*

The original Boolean won = true filter returned 0% despite a valid completion with won displayed as 1. Removing the filter produced the result above; the cause was not established. The Boolean parameter remains in code and the event schema. This single-user result provides no evidence of commercial success or statistically meaningful experiment effects. The supplied capture does not establish the funnel date range or conversion window.

**Android check — 2026-12-17:** a Development Build on a team phone sent all seven custom events to **Valid Events**. `config_assigned` carried platform ANDROID and `win_reward` = 200, and its assignment ID matches the server's `userAssignment` event for the Win Reward Experiment, and Invalid Events was empty. The first uploads failed on mobile data with a certificate error; the SDK kept the events and uploaded them after the phone moved to Wi-Fi.

**Validation limits:** no independent in-game control-player verification, production consent UI or statistically meaningful experiment results. Automated validation and the individual submission checks are recorded in [the milestone report](docs/MILESTONE_7.md). Screenshots were inspected: they expose project/environment identifiers and test-player analytics identifiers, but no credentials or secret keys were observed.

## Milestone 6

**Backend: Unity Gaming Services.** The project is linked to the team's own UGS project (organization Team8-BattleForge, project Battle Forge). In Bootstrap, before Home, `UgsService` starts the services in the `development` environment (`SetEnvironmentName("development")` in code) and signs the player in anonymously. The Settings screen shows the Player ID.

**Cloud Save.** `CloudSaveService` is now the game's `ISaveService`, so the wallet and the Skill Tree did not change. Every save is written to the device first, then the whole save is pushed to Cloud Save under one key, `progress`: the real Cash and every skill purchase. At startup the cloud copy and the device copy are compared with our [conflict rule](DECISIONS.md).

**Offline.** The game starts and plays in airplane mode with the device copy. A push that fails stays "dirty" and is sent again at the next save, when the app loses or gets focus, or at the next launch. When the network is back, the player is signed in again before the push.

**Account.** In Settings, **Create account** adds a username and password to the current player, so the Player ID and the progress stay the same. After a reinstall, **Sign in** signs out the new anonymous player, signs in to the account and restarts from Bootstrap, so every service loads that player's save. Android Auto Backup is off, so a reinstall really starts as a new player. **Video:** [reinstall → sign in → progress back](https://drive.google.com/file/d/1Tm_7ouUMnsH7KJMCteXTq3hxKkTZK_Ib/view?usp=sharing)

**Remote Config.** After sign-in and Cloud Save, Bootstrap fetches the following keys once from `development`. Gameplay reads the resulting in-memory economy through `IConfigService`. The team completed manual Unity verification with these published settings on 2026-12-10.

| Key | Dashboard type | Published in `development` (Cash) | Local default (Cash) | Gameplay use |
| --- | --- | ---: | ---: | --- |
| `win` | Integer | 210 | 150 | Victory payout |
| `lose` | Integer | 45 | 30 | Defeat payout |
| `baseCost` | Integer | 70 | 100 | First level of a curve-priced skill such as Global Training → Army Drills |

Since Milestone 7, `win` is published as 150, with a Game Override of 200 for 50% of players.

Each missing key uses its value from `EconomyConfig.asset`. Offline, signed out, or after a failed fetch, Bootstrap keeps all three local values, including when the SDK has cached settings. If the combined values violate the economy rules (win ≥ 1, 0 ≤ lose ≤ win, baseCost ≥ 1), the whole update is discarded. The authored asset retains its values.

### Data flow v2

One save, from a tap on Phone 1 to a new install. Dashed arrows are what happens without a network.

```mermaid
flowchart TD
    subgraph P1["Phone 1"]
        A["1 · Tap Win<br/>LevelView → BattleRewardGranter"] --> B["2 · WalletService.Add<br/>210 Cash in development, 150 with local defaults"]
        B --> C["3 · Save<br/>CloudSaveService.Save('wallet.account.v1')"]
        C --> D["4 · Device copy, instant<br/>PlayerPrefs 'save.cloud.snapshot.v1'<br/>marked dirty"]
        D --> E{"5 · Push<br/>signed in?"}
    end
    E -->|yes| F[("Cloud Save · development<br/>Player ID LPgpcT82… · key 'progress'<br/>savedAtUnixMs + playerId")]
    E -.->|offline| G["Stays dirty<br/>retry at the next save,<br/>app focus or next launch"]
    G -.-> E
    subgraph P2["Phone 2, or the same phone after a reinstall"]
        H["6 · Bootstrap · UgsService<br/>anonymous sign-in = a new, empty player"] --> I["7 · Settings → Sign in<br/>SignInWithUsernamePasswordAsync<br/>same Player ID as Phone 1"]
        I --> J["8 · Restart from Bootstrap<br/>CloudSaveService loads 'progress'<br/>another player's save never wins, else the newest savedAt"]
        J --> K["9 · Home shows the Cash<br/>WalletService.Cash"]
    end
    F --> J
    H -.->|offline| L["Sign-in fails, caught<br/>play with the device copy"]
```

**Startup order (Bootstrap):** `UgsService` (sign in) → `CloudSaveService` (load and compare) → local config validation → Remote Config → wallet → skills → Home.

## Milestone 5

**A faster game, measured.** We profiled a Development Build on a Samsung Galaxy S20 Ultra. The biggest problem was in the Skill Tree: every tap on the tree title destroyed the map and built the next tree from scratch. That took 25.5 ms and allocated 453.8 KB in one frame. Now each tree is built once and reused, so the same tap takes 3.2 ms and allocates 11.3 KB. The three biggest textures and all other sprites have an Android ASTC override, a Max Size that matches their size on screen and no mipmaps. The frame rate is set on purpose at startup. [Before/after report](PERFORMANCE.md) · [Frame rate decision](DECISIONS.md)

## Milestone 4

**Playable prototype.** From Home, tap **Battle**, then choose **Win** or **Lose** in the level. These buttons simulate the battle outcome. The result panel displays the payout once. Tap **Back to menu** to see the updated Cash balance on Home. The wallet saves each change through the save service, so Cash carries over when the game restarts.

**Economy configuration.** Bootstrap loads `GameConfig.asset`. The battle reads its rewards through `IConfigService.Economy`: 150 Cash for a win and 30 for a loss. Designers can edit both values and the upgrade curve in [EconomyConfig.asset](Assets/Config/EconomyConfig.asset). This is the slides' `Services.Config.Economy`: here `IConfigService` is injected through the constructor by VContainer instead of a static class.

**Skill Tree purchases.** From a fresh balance, win a battle for 150 Cash, open Global Training and buy Army Drills level 1 for 100 Cash. The HUD shows 50 Cash. After restart, the wallet restores the balance and the purchased level. Use the tree title to switch to Swordsman or Archer. Each level uses its authored price or the shared economy curve. [Skill Tree guide](docs/SKILL_TREE.md)

**Art.** Home and the battle use the team's own art: a coin icon next to Cash in the HUD, the Win and Lose buttons, Back to menu on the result panel and the application icon. Sources and tools are in [CREDITS.md](CREDITS.md).

**Economy sheet.** The team models one win and one loss per session, for 180 Cash. Both pacing checks read **Yes**, and the sheet projects 63 sessions to afford all ten upgrades. [Team Economy Sheet](https://docs.google.com/spreadsheets/d/1F4X58x4EBTdsWn25kLN42NWPBHyPkzjbTYCo3uSB7S0/edit?usp=sharing) · [Economy decisions](DECISIONS.md)

## Milestone 2
- Milestone 2 phone recording (21.11), Home → Level → Home


https://github.com/user-attachments/assets/0fc4849c-0829-4a94-8acf-947168882d1f


- Device Simulator, phone and iPad:

<img src="docs/phone_view.png" width="280"> <img src="docs/ipad_view.png" width="280">

## Repo map

| Path | What it contains |
| --- | --- |
| [Composition](Assets/Scripts/Composition) | VContainer scopes, dependency registrations and parent wiring |
| [Bootstrap](Assets/Scripts/Bootstrap) | Service startup sequence and transition to Home |
| [Services](Assets/Scripts/Services) | Save, config and wallet contracts and implementations, economy models and the shared battle outcome |
| [Screen Navigation](Assets/Scripts/ScreenNavigation) | Shared navigation and per-screen MVC folders, including Level and its battle result and reward flow |
| [Cash HUD](Assets/Scripts/Features/Home/CashHud) | Home cash display and controller |
| [Tests](Assets/Tests) | EditMode coverage for services, screen navigation and the battle reward flow |
| `pitch.md` | One-page pitch of the game |
| [PERFORMANCE.md](PERFORMANCE.md) | Milestone 5: phone, problem, cause, fix and before/after Profiler numbers |
| [DECISIONS.md](DECISIONS.md) | Every real decision the team made, and why |
| [PERMISSIONS.md](PERMISSIONS.md) | Milestone 8: every Android permission in the build, who added it and why |
| [CREDITS.md](CREDITS.md) | Where every piece of art, the font and the libraries come from |
| [Config assets](Assets/Config) | Root game configuration and the economy defaults for battle rewards and upgrade prices |
| `AGENTS.md` | Context for AI coding tools: architecture, rules, conventions |
| `CLAUDE.md` | Points Claude Code to `AGENTS.md` |
| `docs/architecture.webp` | The architecture diagram above |
| `docs/phone_view.png`, `docs/ipad_view.png` | Device Simulator screenshots (Milestone 2) |
| `docs/performance/` | Profiler and texture screenshots for Milestone 5 |
