# Battle Forge

**Team:** Eden Lagziel · Alan Zirkiev
**Course:** Mobile Game Development, Shenkar

## Game and platform

Battle Forge is a portrait Android card battler for one-thumb play. The design calls for picking four cards, crafting on a 3×3 table and destroying the enemy base. The prototype demonstrates the Home → battle result → reward → Home loop. [Game pitch](pitch.md)

## Run the prototype

1. Open the project with Unity **6000.6.7f1** and press **Play**. The editor starts from Bootstrap and loads Home.
2. For a phone build, install Android Build Support with its SDK, NDK and OpenJDK. In **File → Build Profiles**, select **Android** and switch platform.
3. Connect an Android 10 (API 29) or newer ARM64 phone with USB debugging enabled, select the device and choose **Build And Run**.

## Architecture
![Scenes, services and init order](docs/architecture.webp)

- **Bootstrap** (scene 0, no UI) starts the services in order, keeps them alive with DontDestroyOnLoad, then opens **Home** (scene 1).
- **Services** initialize in order. `ISaveService` is `CloudSaveService` (Milestone 6): values are saved as JSON on the device first, then pushed to Unity Cloud Save. `IConfigService` reads local defaults from the root asset assigned to Bootstrap. `IWalletService` loads the player's Cash through the save service. The skill service initializes after the wallet and uses it to record purchases. Screens receive services by constructor injection.
- **Home** holds every screen, including the battle: tabs switch with the screen navigator, Settings and Level open on top and close with Back.
- **Home scopes.** Home has two children of the persistent Bootstrap scope. `HomeLifetimeScope` wires the Cash HUD to the wallet. `ScreenNavigationLifetimeScope` owns screen navigation, the Level screen and its battle reward flow.
- **Runtime assemblies.** `Game` contains Bootstrap and the Cash HUD. `Game.ScreenNavigation` contains the navigator and screens. Both depend on `Services`, which has no dependency on either assembly. [Folder and assembly conventions](AGENTS.md#folder-ownership)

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
| [CREDITS.md](CREDITS.md) | Where every piece of art, the font and the libraries come from |
| [Config assets](Assets/Config) | Root game configuration and the economy defaults for battle rewards and upgrade prices |
| `AGENTS.md` | Context for AI coding tools: architecture, rules, conventions |
| `CLAUDE.md` | Points Claude Code to `AGENTS.md` |
| `docs/architecture.webp` | The architecture diagram above |
| `docs/phone_view.png`, `docs/ipad_view.png` | Device Simulator screenshots (Milestone 2) |
| `docs/performance/` | Profiler and texture screenshots for Milestone 5 |
