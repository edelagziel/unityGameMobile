Battle Forge — Decisions Log

Record real design and technical decisions, with the newest entries first.

2026-12-30 — Milestone 9: the rewarded ad sits on the Victory screen

Options: On the Victory screen, "watch an ad and get the win reward again" / after every battle, also after a loss / a permanent "free Cash" button on Home or in the Shop.

Chose: The Victory screen. After a win the player sees "Watch ad: +150" between the reward and Back to menu. The player keeps the original reward either way and can earn one extra payout per win. The amount comes from `IConfigService`, so players with the 200-Cash reward get another 200.

Why: The player just won and sees exactly what the ad gives, and can ignore it and go back to the menu. A loss pays much less (30 Cash, or 45 from Remote Config), so doubling it is not worth watching an ad. A permanent button has no natural moment, needs a daily limit, and the Shop is still empty. We do not show ads the player did not ask for, and there is no offer at launch. "Continue after a loss" does not fit yet, because the battle is still the Win and Lose buttons.

Rules: The button is off until an ad is ready. Only the first reward callback pays the bonus. If the player closes the ad before earning it, they can try again when the next ad loads.

Trade-off: A player who watches every ad earns twice as much Cash, so the upgrade prices must take that into account. It also adds Cash on top of the Win Reward Experiment, so `cash_earned` reports it with its own source, `rewarded_ad`.

Later: The rules are in one reusable class, `RewardedOffer`, so a second place needs only a button and one call.

Code: [WinAdController.cs](Assets/Scripts/ScreenNavigation/Screens/Level/WinAdController.cs) (where and how much), [RewardedOffer.cs](Assets/Scripts/ScreenNavigation/RewardedAds/RewardedOffer.cs) (the rules).

AI: Claude read the Lesson 9 slides and Google's docs, listed the options, and wrote the code and the tests. Alan chose the place and asked to keep it reusable.

Who: Alan (placement and implementation) and Eden (confirmed the Victory screen and one bonus per win on 2026-12-31).

2026-12-27 — Milestone 8: when we ask for notifications, and our reminder rule

Options: Ask at launch / after a won battle, behind our own question / only from Settings. Remind every few hours / once, 24 hours after leaving / on days 1, 3 and 7.

Chose, the permission: Never at launch. After a won battle the result panel asks "Want a reminder for your next battle?". Only **Yes** opens Android's permission dialog. After **Not now** we ask again at the first win at least 3 days later. After **Don't allow** in Android's dialog we do not ask again.

Chose, the reminder:

- **When:** In release builds, schedule one reminder for the same local time the next day. From 22:00 until 09:00, defer it to the next 09:00. Android Development Builds use a 10-second delay for testing.
- **What text:** "150 Cash is waiting" / "Win your next battle to earn it." The number is the player's real win reward from `IConfigService`, so it is also true for the 200-Cash group of the Win Reward Experiment.
- **How often:** One. Leaving replaces the old reminder, coming back cancels it, and an ignored reminder is not repeated.

Why: At launch the player does not know the game yet, and Android shows its dialog only twice, so asking there wastes a chance. After a win the player knows what they would come back for. One true, specific reminder helps the player; several, or one at night, make them mute the game or uninstall it. We did not build the day 1 / 3 / 7 ladder: without a daily reward we would have nothing new to say on day 3. "Around the same time tomorrow" does not need an exact alarm, so we do not ask for that permission.

Trade-off: A player who tapped "Don't allow" by mistake has no switch inside the game yet. A Reminders toggle in Settings is the next step.

Code: [ReminderRule.cs](Assets/Scripts/Services/Notifications/ReminderRule.cs) (when and what text), [ReminderController.cs](Assets/Scripts/ScreenNavigation/Screens/Level/ReminderController.cs) (when we ask).

AI: Claude read the Lesson 8 slides and our code, proposed this rule and wrote the code and the tests.

Who: Alan (implementation) and Eden (reminder rule confirmed on 2026-12-30).

2026-12-24 — Target 60 FPS on mobile

We raised the target from 30 to 60 FPS to make motion smoother and show feedback sooner after a tap. This halves the frame budget to about 16.7 ms and can increase battery use and heat. The Editor keeps its own pacing.

2026-12-24 — Remove the Skill Tree

We removed the tree so we can design the new Upgrade system without having to fit upgrades into the old map and prerequisite rules. The Upgrades tab stays empty for now. Existing saves still load, and we kept the shared upgrade price curve.

2026-12-16 — Milestone 7: Win Reward Experiment

Chose: Constructor-injected IAnalyticsService / UgsAnalyticsService, initialized through Bootstrap after UGS with development-only automatic consent. VContainer supplies the wrapper to consumers; screens never record through the SDK. See [EVENTS.md](EVENTS.md) for schemas and recording locations.

Configuration: **development**, Integer key **win**, control **150 Cash**, treatment **200 Cash**; target audience **all eligible development players**; rollout **50%**. Enabled Game Override “Win Reward Experiment”: JEXL condition true, one variant, immediate start, indefinite end, Medium priority, statistical significance tracking disabled. Published base win changed from 210 to 150; lose = 45 and baseCost = 70 remain unchanged.

Hypothesis: Increasing the battle victory reward encourages progression and increases daily play time.

Primary success metric: **Average daily play time per player**. Guard metric: **D1 retention must not decrease**. Compare assigned cohorts using actual assignment_id and win_reward; define day boundaries, eligibility, sample size and analysis before drawing conclusions. A production experiment needs at least seven days and sufficient player volume.

Technical classroom validation on this date: the team verified all seven custom event types in Valid Events, treatment win_reward = 200 with an actual Remote Config assignment UUID, and +200 Cash in-game. The control 150 was checked in Remote Config only, without independent in-game verification with a second player. The final Battle to Upgrade Conversion funnel has no won filter and showed 100% for one user; the unexplained Boolean-filter issue is documented in [README.md](README.md#milestone-7). This establishes instrumentation, not a statistically meaningful production experiment, increased play time, improved retention or commercial success. On 2026-12-17 an Android Development Build also sent a valid config_assigned with win_reward = 200. Production consent UI remains outstanding.

2026-12-10 — Milestone 6 save conflicts

On a successful startup read, compare the device snapshot with the authenticated player's Cloud Save `progress`. For the same owner, the greater `savedAtUnixMs` wins. Equal timestamps keep the device copy. If the device snapshot has a different, nonempty `playerId` and the account has cloud progress, the account's cloud copy wins regardless of time. After reinstall, signing back into the original account restarts Bootstrap. This check protects the account's progress even when the new anonymous player has a more recent device save.

A whole-snapshot choice keeps Cash and purchases together and works offline. For a single-player game without trading or leaderboards, that simplicity is worth the trade-off. Concurrent play on two devices can lose progress from one session. Timestamps come from device clocks, so an incorrect clock can make older progress win.

Uploads follow the same ownership rule. Before every push, `CloudSaveService` checks the snapshot's `playerId`: a device save of another player is never pushed into the signed-in player's slot, even when the cloud load fails right after an account sign-in, and new saves keep that other owner. A save made offline before any sign-in has no owner yet; it becomes the signed-in player's on its first push. If the account has no cloud snapshot, the device copy can seed it.

2026-12-02 — Milestone 5: target 30 FPS on mobile (superseded on 2026-12-24)

Chose: Target 30 FPS on mobile. This gives the game a performance budget of approximately 33.33 ms per frame.

Why: Battle Forge is mostly menus and screens that stay still between taps, so 60 FPS would mostly redraw the same picture and cost battery and heat. On the Galaxy S20 Ultra, normal frames finish well inside the 33.3 ms budget, and after the Milestone 5 fix the busiest tap frame needs about 11 ms, so 30 FPS stays stable with room for slower phones. Unity already runs Android at 30 FPS by default; setting it in code makes the choice explicit and easy to change.

Trade-off: 30 FPS is less fluid than 60 FPS, but it reduces battery consumption and thermal load.

Validation: Verify frame rate stability using the Unity Profiler on an Android device.

2026-11-25 — Milestone 4: reward a loss while keeping a win worth five times as much

A win awards 150 Cash and a loss awards 30. Paying for both outcomes lets a player progress after a defeat. A win alone covers the first 100-Cash upgrade in the economy model. A player starting at zero would need four losses to reach the same price. The team uses one win and one loss as its two-battle pacing benchmark, giving 180 Cash per session. [Economy configuration](Assets/Config/EconomyConfig.asset) · [Team Economy Sheet](https://docs.google.com/spreadsheets/d/1F4X58x4EBTdsWn25kLN42NWPBHyPkzjbTYCo3uSB7S0/edit?usp=sharing)

2026-11-24 — Restore the Screen Navigation module

Group the seven screens and shared navigation under `ScreenNavigation`. Keep the battle result panel and reward granter beside Level. The navigation scope stays under `Composition` and the Cash HUD stays under Home.

2026-11-24 — Give Bootstrap one game configuration asset

Bootstrap supplies `GameConfig.asset` to the configuration service. The root links to the existing economy asset, so designers still edit rewards and prices in one place. Adding a domain extends the root and the typed service API while keeping Bootstrap's Inspector wiring stable.

Gameplay reads `IConfigService.Economy` through the read-only `IEconomyConfig` interface. This lets a future provider publish validated overrides during initialization while keeping the same battle reward code. The current provider uses the local assets. [Configuration conventions](AGENTS.md#game-configuration)

2026-11-24 — Organize scripts by feature and preserve assembly ownership

Group LifetimeScopes under `Composition` so developers can find dependency registrations in one place. Keep each screen's MVC files together. The Level screen, result panel and reward grant belong in `Features/Battle`, even though the screen runs in Home and its dependencies live in the navigation scope.

Keep shared services and configuration in the `Services` assembly. Both battle presentation and economy configuration consume `BattleOutcome`, so its source lives in `Services/Domain/Battle`.

Two GUID-based assembly references preserve the existing dependency graph across folder boundaries. The Cash HUD under Home compiles into `Game`, and the navigation scope under Composition compiles into `Game.ScreenNavigation`. The refactor preserved namespaces, Unity asset GUIDs and DI lifetimes. [Implementation in 76fabee](https://github.com/edelagziel/unityGameMobile/commit/76fabee)

2026-11-24 — Keep Screen Navigation independent and give Home its own scope

Options: Combine navigation and HUD registrations in one Home container / Keep Screen Navigation independent and broaden the existing HUD scope to cover Home-specific dependencies.

Chose: Keep `BootstrapLifetimeScope` as the parent of two sibling scopes in Home. `ScreenNavigationLifetimeScope` keeps its existing screen registrations and serialized references. `HomeLifetimeScope` replaces `HudLifetimeScope` and registers `CashView` and `CashController`. The HUD receives the global wallet from Bootstrap.

Why: Screen Navigation owns the screens and their history. The HUD needs the wallet and can operate independently of navigation. Level already runs as a screen in Home, with `LevelModel`, `LevelController`, and `BattleRewardGranter` registered in Screen Navigation. Introduce a `BattleLifetimeScope` only when a concrete dependency needs to be created and disposed for each battle.

AI: Codex verified the two containers against the existing registrations and checked the shared wallet and Level navigation in Play Mode.

Who: Eden

2026-11-24 — Economy: a win pays 150, a loss 30, upgrades cost 100 × 1.5 per level

Options: Upgrade price growth 1.3 / 1.5 / 2.0 (base cost 100, max level 10, 180 Cash per session)

Chose: A win pays 150 Cash and a loss 30. The Skill tree upgrade costs 100 × 1.5^level (level = upgrades already bought), up to level 10. The numbers live in `Assets/Config/EconomyConfig.asset` and in our economy sheet, linked in the README.

Why: A session is 2 battles, and the sheet counts it as 1 win and 1 loss (180 Cash) on purpose: if the economy works at a 50% win rate, a stronger player only gets there faster. The first upgrade costs less than one win, so a new player buys it in the first session (0.6 sessions). With 1.5, upgrades 2–4 come every 0.8–1.9 sessions and the last one after about 63 sessions: quick wins first, then a long goal and a reason to come back. With 1.3 all 10 upgrades are bought in about 24 sessions and Cash soon has nothing left to buy; with 2.0 upgrade 4 alone takes 4.4 sessions, a wall, and the sheet's second check fails. A loss pays a fifth of a win, so a bad session still moves the meta (as in the pitch) while winning stays worth five times more.

AI: Claude computed the curve for growth 1.3, 1.5 and 2.0 and proposed counting a session as one win and one loss. We filled in the sheet ourselves (both checks Yes) and checked the game: Win pays +150 from the config.

Who: Alan (economy sheet and numbers); Eden (pending confirmation)

2026-11-21 — Package name com.edenalan.battleforge and minimum API 29 (decided 2026-11-13)

Options: Unity default com.DefaultCompany.unityGameMobile / com.edenalan.battleforge; minimum API 23 (Unity default) / 26 / 29

Chose: com.edenalan.battleforge, minimum API level 29 (Android 10), IL2CPP + ARM64, portrait.

Why: The package name is the app's permanent ID on the phone and on Google Play and cannot change after publishing, so it names our team and our game instead of Unity's default. API 29 is the course target and still covers most Android phones in use. Google Play requires 64-bit builds, so IL2CPP + ARM64.

AI: Claude explained the reverse-domain format and that the package name can't change after publishing; we chose the name.

Who: Alan (set the Player Settings), Eden

2026-11-19 — Services behind interfaces, started by a Bootstrap scope (VContainer)

Options: Static `Services` class (as in Lesson 3) / VContainer root scope with constructor injection / Singleton MonoBehaviours

Chose: Every service is an interface in its own Services assembly (`ISaveService`, `IWalletService`) with one implementation registered in `BootstrapLifetimeScope`. Bootstrap initializes the services in registration order, then loads Home. Scene scopes take the Bootstrap scope as their parent, and controllers get the services in their constructors.

Why: Our screens already use VContainer, so services arrive the same way as everything else: one way to get dependencies and no global state. A controller's constructor shows exactly what it needs, and tests can pass a fake (`WalletServiceTests` uses an in-memory save). Save goes through `ISaveService`, so moving from PlayerPrefs to a cloud save later is one new class and one line in Bootstrap, with no change to any screen. The generic `Save<T>` / `Load<T>` stores any serializable data (Cash, settings, progress) with the same methods.

AI: Claude proposed the VContainer root scope and the generic save API instead of the lesson's static `Services` class. We checked the VContainer APIs against its source, and the EditMode tests and Play mode confirmed it works.

Who: Alan (implemented); Eden (screen architecture with VContainer)

2026-11-19 — One game scene: Level becomes a screen in Home

Options: Separate Home and Level scenes with a scene flow / Level as a screen inside Home

Chose: Keep one game scene. `LevelView` is a screen in Home: Battle pushes it and Back pops it, through the same screen navigator as the menu tabs. The Level scene and `ScreenFlow` were removed; the Scene List is Bootstrap, Home.

Why: The navigator already handles every other screen, so the battle uses the same system instead of a second one. A battle will be reset by its own logic rather than by reloading a scene, and nothing has to be passed between scenes.

AI: Claude first built Home and Level as two scenes, following the lesson slides. Eden pointed out that `ScreenFlow` needed a new method for every new scene and that a reset should come from logic; we merged Eden's per-screen MVC refactor and moved Level into Home.

Who: Eden (proposed); Alan (agreed, wired the scene)

2026-11-09 — Add Basic Units to reduce crafting pressure

Options: Crafting-only army / Reusable Basic Units / Pause combat during crafting

Chose: Add two reusable Basic Unit buttons. Basic Units are regular soldiers that can attack and defend without crafting. Each summon costs Gold, and the price increases with repeated summons of the same unit type. Prices reset each battle.

Why: Crafting during real-time combat may be stressful on a portrait phone. Basic Units give players a quick way to respond to enemies while preserving crafting for more advanced troops and tactical cards. Increasing costs discourage relying only on Basic Units.

AI: Suggested testing Basic Units as a way to reduce crafting pressure, initially recommending simple defensive units. We refined the idea so they can also attack and destroy the enemy base, with increasing Gold costs to maintain balance.

Who: Eden (proposed); Alan (pending confirmation)

2026-11-09 — Expand Meta progression beyond recipe purchases

Options: Recipes only / Recipes and unit upgrades / Additional currencies and progression systems

Chose: Allow players to spend earned Cash on both crafting recipes and permanent soldier-level upgrades. Each soldier type has its own level, with small HP and attack-damage increases. Cosmetic skins are reserved for future development.

Why: The instructor pointed out that Cash would become useless after purchasing every recipe. Unit upgrades provide another reason to earn Cash and improve progression without introducing a second currency.

AI: Suggested additional uses for Cash, including permanent base and income upgrades. We chose individual soldier leveling instead to make progression more directly connected to combat.

Who: Eden (proposed); Alan (pending confirmation)

2026-11-09 — Add reward chests and advertising integration

Options: Battle rewards only / Reward chests / Reward chests with optional rewarded ads

Chose: Plan free reward chests for gameplay achievements and optional ad chests opened by watching rewarded ads. Chests initially reward Cash or other existing progression rewards. Skins may be added as future rewards.

Why: Chests add variety to progression and provide a natural way to integrate the rewarded advertisements required later in the course. Ads should remain optional for chest rewards.

AI: Suggested separating free chests, rewarded-ad chests and special boss chests. It also recommended postponing chest implementation until the core gameplay works.

Who: Eden (proposed); Alan (pending confirmation)

2026-11-09 — Build a smaller first playable version

Options: Build the complete game immediately / Build a smaller playable version first / Reduce the final game vision permanently

Chose: Keep the planned full game while developing a smaller first playable version: 3 stages, 4 materials and 6–9 recipes. Keep the 3×3 crafting algorithm with position-independent matching and horizontal mirroring from the beginning. Defer Recent Recipes and the in-battle Recipe Book.

Why: The instructor approved the concept but warned that balancing all the planned content could take too much time. A smaller version lets us verify the core gameplay before expanding to more stages and recipes.

AI: Recommended separating the Greybox prototype, first playable version and full game vision, while prioritizing one-thumb usability testing.

Who: Instructor (recommended); Eden and Alan (implementation decision pending confirmation)

2026-11-09 — Prioritize one-thumb crafting usability testing

Options: Continue combat normally / Slow combat during crafting / Pause combat during crafting

Chose: Start by testing crafting while combat continues normally. Build an early Greybox with a 3×3 table, three material buttons and moving soldiers. Consider slowing or pausing combat only if playtesting shows that the interaction is uncomfortable.

Why: Real-time crafting is central to the concept, but dragging materials while fighting could be difficult on a portrait mobile screen. Testing before polishing the interface reduces development risk.

AI: Supported testing the real-time interaction first rather than changing the combat speed without evidence.

Who: Instructor (recommended test); Eden (preferred real-time combat); Alan (pending confirmation)

2026-11-09 — Keep event-based traps and rare material drops

Options: Position-triggered traps / Event-based traps; Shop-only materials / Rare materials from enemies

Chose: Traps activate in response to specific battlefield events rather than only when enemies step on a fixed location. Common materials can be purchased, while certain rare materials may drop from defeated enemies and cannot be bought in the shop. The exact number of material types remains undecided.

Why: Event-based traps create more tactical possibilities. Rare drops give players reasons to adapt crafting choices based on what happens during combat, rather than relying exclusively on Gold purchases.

AI: Recommended sharing effect logic between Spells and Traps to reduce implementation complexity, while keeping the event triggers configurable. It also advised postponing more complicated drop behavior if necessary for the first version.

Who: Eden (proposed); Alan (pending confirmation)
