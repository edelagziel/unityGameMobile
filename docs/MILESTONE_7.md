# Milestone 7 release validation — 2026-12-16

Team: **Team8-BattleForge**. Implementation prepared on feature/m7-analytics from develop at 0be389d. Final documentation includes the team’s 2026-12-16 manual development validation and five inspected Dashboard screenshots. No gameplay refactoring or Dashboard changes were made during release finalization.

## Architecture and startup

Unity 6000.6.7f1 resolves Analytics 6.3.0 with the existing Core 1.19.1, Remote Config 4.3.1/runtime 4.0.4 and VContainer 1.19.0. The manifest and Unity-generated package lock add Analytics without changing other resolved dependency versions. Services adds only the Analytics assembly reference.

The existing `BootstrapFlow` initializes, in registration order:

1. `UgsService`: UGS initialization and anonymous sign-in, retaining its offline behavior.
2. `UgsAnalyticsService`: initializes the SDK client and sets development-only consent after UGS initialization.
3. `CloudSaveService`: existing device-first save and cloud synchronization.
4. `ScriptableObjectConfigService`: existing local validation.
5. `UgsRemoteConfigService`: existing fetch, merged validation and in-memory application, followed by assignment analytics.
6. `WalletService`, then `SkillService`, then Home.

No new scope, static service locator or singleton mechanism was added. Controllers and the skill service use constructor-injected `IAnalyticsService`. `UgsAnalyticsClient` is the sole SDK recording boundary; `UgsAnalyticsService` provides typed methods, outcome conversion, initialization guards and exception isolation. The immutable event classes and centralized names remain in Services. Tests use an injectable client or explicit no-op implementation.

`EndUserConsent` automatically grants Analytics intent only when running in the Editor or a Development Build **and** the UGS environment is `development`. It preserves the other consent fields. Release builds do not automatically grant production consent. A player consent UI is outside the requested scope. This follows Unity's [current consent API guidance](https://docs.unity.com/en-us/analytics/get-started/get-started).

## Event contract and integration

| Event | Exact parameters | Recording location |
| --- | --- | --- |
| `battle_started` | None | `LevelController`, on a new battle entry |
| `battle_completed` | `won: bool`, `duration_sec: int`, `cash_earned: int` | `LevelController`, after the first accepted completion and reward |
| `skill_tree_opened` | None | `SkillTreeController.OnShown` |
| `shop_opened` | None | `ShopController.OnShown` |
| `upgrade_bought` | `upgrade_id: string`, `price: int`, `new_level: int` | `SkillService.Purchase`, after the successful saved receipt |
| `cash_earned` | `amount: int`, `source: string` | `BattleRewardGranter.Grant`, after a positive gameplay grant; current source `battle` |
| `config_assigned` | `assignment_id: string`, `win_reward: int` | `UgsRemoteConfigService`, after valid remote application |

`BattleOutcome.Win`/`Lose` are reused; only Analytics converts the outcome to `won`. A monotonic stopwatch measures whole seconds spent in the prototype battle, including suspended time. The model marks completion before reward observers run, preventing repeated or reentrant callbacks from granting or recording twice. A new entry resets the completed attempt; Back abandons it. Opening events are independent of selection, tree changes and balance/purchase refreshes. Existing navigation behavior and registrations are preserved.

The exact existing Remote Config win-reward key is **`win`**, an Integer. `lose` and `baseCost` retain their names and behavior. Metadata comes from `appConfig.assignmentId`, never a generated value. Failed/cached responses and invalid economies do not emit assignments. Missing metadata still permits valid application but emits no assignment event. The application method returns success so analytics can follow validation; authored assets retain their values. [EVENTS.md](../EVENTS.md) contains the complete questions, schema semantics, duplicate rules and funnel.

Analytics initialization/recording failures are caught by the service and do not fail a purchase, reward, result panel or startup. When initialization is unavailable, calls are dropped for that Bootstrap lifecycle; the SDK manages delivery of accepted events. Save loading/restoration does not emit income. No custom personal information is added.

## Automated validation

Fresh release run on 2026-12-16 with Unity 6000.6.7f1 in the existing isolated Temp/M7Validation project: **153 total, 153 passed, 0 failed, 0 skipped**, runner exit code 0. No C# compilation errors were reported. This uses the existing import cache; the earlier full compilation succeeded with the known UAC1001 test input warning.

All **338 files** under Assets/Scripts, Assets/Tests and Packages matched the tested copy byte-for-byte at release verification. Coverage includes event payloads, consent eligibility, failure isolation, purchases, duplicate/reentrant battle completion, screen visibility and assignment validation/fallback. No Android build or device test was part of this run; the Android check of 2026-12-17 is in the [README](../README.md#milestone-7).

Local ignored evidence: Temp/m7-release-tests.xml and Temp/m7-release-rerun.log. The first sandbox attempt could not connect to Unity licensing; only that agent-launched process was stopped, and the retry with license access succeeded. Existing user Editors were preserved.

README image paths and script/.meta pairing passed. New Unity folder metadata contains Unity-generated trailing spaces in empty fields; this is the only whitespace-check finding on the complete implementation diff. No secrets or generated IDE/test artifacts are included in the release commits.

## Completed manual validation and limits

See [README evidence](../README.md#milestone-7) for five actual screenshots and the team-reported payload checks. All seven event types were manually verified in Valid Events on 2026-12-16. Disabled/unconfigured schemas caused earlier invalid events; these Dashboard configuration issues were resolved without code changes.

The enabled development Win Reward Experiment uses win 150 control / 200 treatment at 50% rollout. Treatment and actual assignment UUID were verified in-game/event payload; control was verified only in Remote Config. Final funnel: gameStarted → battle_started → battle_completed → skill_tree_opened → upgrade_bought, without won filter. One user completed all steps (100%); Boolean filter failure cause remains unknown. Keep won in code and schema. Date range/conversion window are not established by the supplied screenshot.

Outstanding: independent in-game control player, production consent UI, sufficient population/duration to measure daily play time and D1 retention. Classroom checks provide no statistically meaningful experiment result. [Dated decision](../DECISIONS.md).

## Submission requirements (100 points; evidence checklist, not an awarded grade)

| Category | Points | Individual checks |
| --- | ---: | --- |
| Event plan | 15 | Root EVENTS.md; seven events; exact parameter types; question per event; final funnel documented |
| Events recorded | 25 | Seven development custom types defined and sent; team verified all seven; two real Event Browser captures embedded in README |
| Consent and wrapper | 15 | Bootstrap development consent; IAnalyticsService wrapper; screens use injected interface; SDK recording confined to UgsAnalyticsClient |
| Funnel | 10 | Dashboard funnel created; real screenshot embedded; five steps with no Boolean filter |
| Game Override | 25 | Enabled development override on win; SDK assignmentId mapped to assignment_id; treatment 200 verified; screenshot included |
| Decision | 10 | Dated 2026-12-16 entry; key/values/audience/rationale; average daily play time primary metric; D1 retention guard |

## File inventory by responsibility

The inventory below includes every created/modified repository file. New `.meta` files belong to their adjacent new assets; existing asset GUIDs were preserved. Temporary downloads, validation copies and logs are excluded from Git.

### Analytics contracts, event payloads and SDK boundary

| Change | File |
| --- | --- |
| Created | [Assets/Scripts/Services/Analytics.meta](../Assets/Scripts/Services/Analytics.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events.meta](../Assets/Scripts/Services/Analytics/Events.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/AnalyticsEvent.cs](../Assets/Scripts/Services/Analytics/Events/AnalyticsEvent.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/AnalyticsEvent.cs.meta](../Assets/Scripts/Services/Analytics/Events/AnalyticsEvent.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/AnalyticsNames.cs](../Assets/Scripts/Services/Analytics/Events/AnalyticsNames.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/AnalyticsNames.cs.meta](../Assets/Scripts/Services/Analytics/Events/AnalyticsNames.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/BattleCompletedEvent.cs](../Assets/Scripts/Services/Analytics/Events/BattleCompletedEvent.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/BattleCompletedEvent.cs.meta](../Assets/Scripts/Services/Analytics/Events/BattleCompletedEvent.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/BattleStartedEvent.cs](../Assets/Scripts/Services/Analytics/Events/BattleStartedEvent.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/BattleStartedEvent.cs.meta](../Assets/Scripts/Services/Analytics/Events/BattleStartedEvent.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/CashEarnedEvent.cs](../Assets/Scripts/Services/Analytics/Events/CashEarnedEvent.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/CashEarnedEvent.cs.meta](../Assets/Scripts/Services/Analytics/Events/CashEarnedEvent.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/ConfigAssignedEvent.cs](../Assets/Scripts/Services/Analytics/Events/ConfigAssignedEvent.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/ConfigAssignedEvent.cs.meta](../Assets/Scripts/Services/Analytics/Events/ConfigAssignedEvent.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/ShopOpenedEvent.cs](../Assets/Scripts/Services/Analytics/Events/ShopOpenedEvent.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/ShopOpenedEvent.cs.meta](../Assets/Scripts/Services/Analytics/Events/ShopOpenedEvent.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/SkillTreeOpenedEvent.cs](../Assets/Scripts/Services/Analytics/Events/SkillTreeOpenedEvent.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/SkillTreeOpenedEvent.cs.meta](../Assets/Scripts/Services/Analytics/Events/SkillTreeOpenedEvent.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Events/UpgradeBoughtEvent.cs](../Assets/Scripts/Services/Analytics/Events/UpgradeBoughtEvent.cs) |
| Created | [Assets/Scripts/Services/Analytics/Events/UpgradeBoughtEvent.cs.meta](../Assets/Scripts/Services/Analytics/Events/UpgradeBoughtEvent.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Interfaces.meta](../Assets/Scripts/Services/Analytics/Interfaces.meta) |
| Created | [Assets/Scripts/Services/Analytics/Interfaces/IAnalyticsClient.cs](../Assets/Scripts/Services/Analytics/Interfaces/IAnalyticsClient.cs) |
| Created | [Assets/Scripts/Services/Analytics/Interfaces/IAnalyticsClient.cs.meta](../Assets/Scripts/Services/Analytics/Interfaces/IAnalyticsClient.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/Interfaces/IAnalyticsService.cs](../Assets/Scripts/Services/Analytics/Interfaces/IAnalyticsService.cs) |
| Created | [Assets/Scripts/Services/Analytics/Interfaces/IAnalyticsService.cs.meta](../Assets/Scripts/Services/Analytics/Interfaces/IAnalyticsService.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/NullAnalyticsService.cs](../Assets/Scripts/Services/Analytics/NullAnalyticsService.cs) |
| Created | [Assets/Scripts/Services/Analytics/NullAnalyticsService.cs.meta](../Assets/Scripts/Services/Analytics/NullAnalyticsService.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/UgsAnalyticsClient.cs](../Assets/Scripts/Services/Analytics/UgsAnalyticsClient.cs) |
| Created | [Assets/Scripts/Services/Analytics/UgsAnalyticsClient.cs.meta](../Assets/Scripts/Services/Analytics/UgsAnalyticsClient.cs.meta) |
| Created | [Assets/Scripts/Services/Analytics/UgsAnalyticsService.cs](../Assets/Scripts/Services/Analytics/UgsAnalyticsService.cs) |
| Created | [Assets/Scripts/Services/Analytics/UgsAnalyticsService.cs.meta](../Assets/Scripts/Services/Analytics/UgsAnalyticsService.cs.meta) |
| Created | [Assets/Tests/Services/AnalyticsServiceTests.cs](../Assets/Tests/Services/AnalyticsServiceTests.cs) |
| Created | [Assets/Tests/Services/AnalyticsServiceTests.cs.meta](../Assets/Tests/Services/AnalyticsServiceTests.cs.meta) |

### Regression tests and test dependencies

| Change | File |
| --- | --- |
| Modified | [Assets/Tests/EditMode/BattleLoopTests.cs](../Assets/Tests/EditMode/BattleLoopTests.cs) |
| Modified | [Assets/Tests/EditMode/BattleRewardGranterTests.cs](../Assets/Tests/EditMode/BattleRewardGranterTests.cs) |
| Created | [Assets/Tests/EditMode/RecordingBattleAnalyticsClient.cs](../Assets/Tests/EditMode/RecordingBattleAnalyticsClient.cs) |
| Created | [Assets/Tests/EditMode/RecordingBattleAnalyticsClient.cs.meta](../Assets/Tests/EditMode/RecordingBattleAnalyticsClient.cs.meta) |
| Modified | [Assets/Tests/EditMode/ScreenControllerTests.cs](../Assets/Tests/EditMode/ScreenControllerTests.cs) |
| Modified | [Assets/Tests/EditMode/ScreenMvpRegistrationTests.cs](../Assets/Tests/EditMode/ScreenMvpRegistrationTests.cs) |
| Modified | [Assets/Tests/EditMode/SkillTreeHomeTests.cs](../Assets/Tests/EditMode/SkillTreeHomeTests.cs) |
| Modified | [Assets/Tests/EditMode/TabBarNavigationTests.cs](../Assets/Tests/EditMode/TabBarNavigationTests.cs) |
| Created | [Assets/Tests/Services/RecordingAnalyticsClient.cs](../Assets/Tests/Services/RecordingAnalyticsClient.cs) |
| Created | [Assets/Tests/Services/RecordingAnalyticsClient.cs.meta](../Assets/Tests/Services/RecordingAnalyticsClient.cs.meta) |
| Modified | [Assets/Tests/Services/SkillServiceTests.cs](../Assets/Tests/Services/SkillServiceTests.cs) |

### Architecture, setup, experiment and handoff documentation

| Change | File |
| --- | --- |
| Modified | [AGENTS.md](../AGENTS.md) |
| Modified | [CREDITS.md](../CREDITS.md) |
| Modified | [DECISIONS.md](../DECISIONS.md) |
| Created | [docs/MILESTONE_7.md](../docs/MILESTONE_7.md) |
| Created | [EVENTS.md](../EVENTS.md) |
| Modified | [README.md](../README.md) |

### Package, assembly and Bootstrap wiring

| Change | File |
| --- | --- |
| Modified | [Assets/Scripts/Composition/BootstrapLifetimeScope.cs](../Assets/Scripts/Composition/BootstrapLifetimeScope.cs) |
| Modified | [Assets/Scripts/Services/Services.asmdef](../Assets/Scripts/Services/Services.asmdef) |
| Modified | [Packages/manifest.json](../Packages/manifest.json) |
| Modified | [Packages/packages-lock.json](../Packages/packages-lock.json) |

### Battle, reward and screen event integration

| Change | File |
| --- | --- |
| Modified | [Assets/Scripts/ScreenNavigation/Screens/Level/BattleRewardGranter.cs](../Assets/Scripts/ScreenNavigation/Screens/Level/BattleRewardGranter.cs) |
| Modified | [Assets/Scripts/ScreenNavigation/Screens/Level/LevelController.cs](../Assets/Scripts/ScreenNavigation/Screens/Level/LevelController.cs) |
| Modified | [Assets/Scripts/ScreenNavigation/Screens/Level/LevelModel.cs](../Assets/Scripts/ScreenNavigation/Screens/Level/LevelModel.cs) |
| Modified | [Assets/Scripts/ScreenNavigation/Screens/Level/LevelView.cs](../Assets/Scripts/ScreenNavigation/Screens/Level/LevelView.cs) |
| Modified | [Assets/Scripts/ScreenNavigation/Screens/Shop/ShopController.cs](../Assets/Scripts/ScreenNavigation/Screens/Shop/ShopController.cs) |
| Modified | [Assets/Scripts/ScreenNavigation/Screens/SkillTree/SkillTreeController.cs](../Assets/Scripts/ScreenNavigation/Screens/SkillTree/SkillTreeController.cs) |

### Configuration, assignment and purchase integration

| Change | File |
| --- | --- |
| Modified | [Assets/Scripts/Services/Backend/UgsRemoteConfigService.cs](../Assets/Scripts/Services/Backend/UgsRemoteConfigService.cs) |
| Modified | [Assets/Scripts/Services/Backend/UgsService.cs](../Assets/Scripts/Services/Backend/UgsService.cs) |
| Modified | [Assets/Scripts/Services/Config/Local/ScriptableObjectConfigService.cs](../Assets/Scripts/Services/Config/Local/ScriptableObjectConfigService.cs) |
| Modified | [Assets/Scripts/Services/Skills/SkillService.cs](../Assets/Scripts/Services/Skills/SkillService.cs) |
