# NeonSling Code Map (read this instead of scanning the repo)

Rules live in `AGENTS.md`. This file only says WHERE things are.

## Assemblies (dependency: Core <- Runtime <- Editor; Core <- Tests)
- `Game.Core` (`Assets/_Project/Scripts/Core`) pure C#, no Unity API
- `Game.Runtime` (`Scripts/Runtime`) MonoBehaviours, ScriptableObjects, UI
- `Game.Editor` (`Scripts/Editor`) scene patcher/builder & sprite importer
- `Game.Tests.EditMode` (`Tests/EditMode`) NUnit

## Core
| File | Purpose |
|---|---|
| `SlingCalculator.cs` | All formulas: launch, bounce, upgrade cost, income/boost multiplier, run coins, ground spacing, ground-settle/stop rules |
| `UpgradeType.cs`, `UpgradeService.cs` | 4 upgrades (Power/Bounce/BoostForce/Income), levels, cost, purchase |
| `CosmeticShopService.cs` | Ball/Launcher skins: unlock by Coins or cumulative Ads, equip per tab |
| `RunRewardTracker.cs` | End-of-run coins + x2 ad bonus (max once per run) |
| `PlayerWallet.cs`, `StateMachine.cs`, `IState.cs` | Wallet, FSM |
| `IAdsService.cs`, `IAnalyticsService.cs` | SDK abstractions |

## Runtime
| Area | Files |
|---|---|
| Config (data) | `Config/SlingBalanceSO.cs` (single balance source, asset: `Resources/SlingBalanceConfig.asset`), `UpgradeDefinitionSO`, `CosmeticSkinSO` (Sprite, Icon, TrailGradient, ParticleColor, EnergyBandColor), `CosmeticCatalogSO` (asset: `Resources/CosmeticCatalog.asset`, 4 Ball + 4 Launcher skins in `Config/Skins/*.asset`) |
| Orchestration | `Gameplay/GameManager.cs` (wires everything: launcher, ball, particle skin colors, upgrades, shop, ads, analytics, save) |
| Launcher & Ball | `Gameplay/SlingLauncherController.cs` (42-deg Cyber Sling-Cannon, dual glowing `LineRenderer` energy bands, pullback & launch recoil; replaces legacy `StrikerController.cs`), `BallController.cs`, `WorldSpawner.cs` (pools), `InfiniteGround.cs`, `*Trigger.cs`, `*Obstacle.cs` |
| Save | `Gameplay/SaveDataService.cs` (PlayerPrefs, backward compatible) |
| States | `States/AimingState.cs` (drives `SlingLauncherController.SetTension` & `PlayLaunch`), `FlyingState.cs`, `ResultUpgradeState.cs` |
| UI | `UI/SafeAreaFitter.cs`, `TactileButtonFX.cs`, `AdSimulationOverlay.cs`, `HudView.cs` (rolling coins, best, mute, Aiming-only SKINS, mid-flight NEW RECORD banner), `PowerMeterView.cs` (thumb zone, glowing PERFECT, pulsing TAP TO FIRE), `UpgradePanelView.cs` (dark scrim, pop-in, x2 ad, 2x2 upgrade cards), `ShopPanelView.cs` (2-tab BALLS/SLINGS 2x2 prefab grid) |
| SDK mocks | `Services/MockAnalyticsService.cs`, `MockRewardedAdsService.cs` (1.2s unscaled progress) |
| Feedback | `Feedback/GameEvents.cs` (static bus), `ParticleFeedback.cs` (skin-colored launch/bounce bursts), `ProceduralSfxPlayer.cs` (mute toggle), camera/hitstop/floating-text scripts |
| Art & UI Assets | `Sprites/Skins/` (4 Ball + 4 Sling PNGs), `Sprites/Icons/` (8 UI & Coin PNGs), `Sprites/UI/` (6 9-slice UI sprites), `Fonts/` (`NeonSling_SDF` or fallback), `Prefabs/UI/` (5 Mobile 9:16 UI Prefabs), `design-system/neon-sling/MASTER.md` |

## Editor
- `NeonSlingScenePatcher.cs`: idempotent in-place patch of `Main.unity` (balance refs, Phase 3 CyberSlingLauncher, 8 cosmetic skin assets, Phase 4 UI Prefabs).
- `NeonSlingUiAssetGenerator.cs`: generates `TMP_FontAsset` (from `Fonts/*.ttf` with safe fallback) and 6 9-slice UI sprites (`Sprites/UI/`).
- `NeonSlingPhase4UiBuilder.cs`: builds 5 Mobile 9:16 UI Prefabs (`Prefabs/UI/`) from `MASTER.md` and patches `Main.unity` safely in-place.
- `NeonSlingSceneBuilder.cs`: **LOCKED** under `Danger Zone (Locked)` when `Main.unity` exists to prevent accidental UI Prefab wipe.
- `NeonSlingSpritePostprocessor.cs`: enforces `Sprite (2D and UI)`, Single mode, clean alpha, and PPU on `Sprites/Skins/` and `Sprites/Icons/`.

## Tests
- `SlingLogicTests.cs` (formulas, upgrades, boost, ground-settle), `CosmeticAndSdkTests.cs` (shop, save, mocks, x2 ads, Phase 3 catalog & `SlingLauncherController` pullback/recoil)
