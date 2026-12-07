# NeonSling Code Map (read this instead of scanning the repo)

Rules live in `AGENTS.md`. This file only says WHERE things are.

## Assemblies (dependency: Core <- Runtime <- Editor; Core <- Tests)
- `Game.Core` (`Assets/_Project/Scripts/Core`) pure C#, no Unity API
- `Game.Runtime` (`Scripts/Runtime`) MonoBehaviours, ScriptableObjects, UI
- `Game.Editor` (`Scripts/Editor`) scene patcher/builder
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
| Config (data) | `Config/SlingBalanceSO.cs` (single balance source, asset: `Resources/SlingBalanceConfig.asset`), `UpgradeDefinitionSO`, `CosmeticSkinSO`, `CosmeticCatalogSO` (asset: `Resources/CosmeticCatalog.asset`) |
| Orchestration | `Gameplay/GameManager.cs` (wires everything: upgrades, shop, ads, analytics, save) |
| Ball / world | `Gameplay/BallController.cs`, `WorldSpawner.cs` (pools), `InfiniteGround.cs`, `*Trigger.cs`, `*Obstacle.cs` |
| Save | `Gameplay/SaveDataService.cs` (PlayerPrefs, backward compatible) |
| States | `States/AimingState.cs`, `FlyingState.cs`, `ResultUpgradeState.cs` |
| UI | `UI/UpgradePanelView.cs`, `ShopPanelView.cs` (builds itself in code), `HudView.cs`, `PowerMeterView.cs` |
| SDK mocks | `Services/MockAnalyticsService.cs`, `MockRewardedAdsService.cs` |
| Feedback | `Feedback/GameEvents.cs` (static bus) + VFX/SFX/camera scripts |

## Editor
- `NeonSlingScenePatcher.cs`: idempotent in-place patch of `Main.unity` (balance refs, Phase 2 buttons, ShopPanel, cosmetic assets). NEVER use `NeonSlingSceneBuilder`.

## Tests
- `SlingLogicTests.cs` (formulas, upgrades, boost, ground-settle), `CosmeticAndSdkTests.cs` (shop, save, mocks, x2 ads)
