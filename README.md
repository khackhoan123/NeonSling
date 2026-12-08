# ⚡ NeonSling — Cyberpunk Hybrid-Casual Arcade

> **A 30-second-loop mobile/WebGL arcade game built with Unity 6 (URP 2D), Pure C# Core Architecture, Zero-GC Object Pooling, and Data-Driven SOLID Systems.**

🎮 **[Play WebGL Build on itch.io](https://your-itch-username.itch.io/neonsling)** *(Replace with your live itch.io URL)*

---

## 🎥 Gameplay Preview & Screenshots

> *20s Gameplay Loop (Aim → Perfect 42° Launch → Combo Boost → 2x2 Upgrade)*  
> ![NeonSling Gameplay GIF](docs/media/gameplay-20s.gif)

| Cyber Sling & 42° Launch | Fire / Ice Ball & Obstacles | 2x2 Upgrade Grid | 2-Tab Cosmetic Shop |
| :---: | :---: | :---: | :---: |
| ![Cyber Sling](docs/media/screen-cyber-sling.png) | ![Fire Ice Ball](docs/media/screen-fire-ice.png) | ![Upgrade Grid](docs/media/screen-upgrade-grid.png) | ![Cosmetic Shop](docs/media/screen-shop-2tab.png) |

---

## 🎯 Game Design & Hybrid-Casual Core Loop

NeonSling is designed around a **tight 30-second hybrid-casual session loop** optimized for portrait (`9:16`) mobile & WebGL play:

1. **Aim & Perfect 42° Launch (`AimingState`):**  
   Players time their tap on the oscillating **Power Meter** to hit the glowing `PERFECT` zone, pulling back the dual energy bands of the **42° Cyber Sling-Cannon** (`SlingLauncherController`) for maximum initial impulse.
2. **Flight & Combo Boost Force (`FlyingState`):**  
   In mid-air, hitting **Boost Rings**, **Spring Pads**, and **Coins** chains **Combo Boost Force** multipliers while dodging **Flying Keepers**, **Dummy Defenders**, and **Mud Zones**.
3. **Economy & Monetization Loop (`ResultUpgradeState`):**  
   - **2x2 Upgrade Grid:** Spend earned coins on **Power**, **Bounce**, **BoostForce**, and **Income** (`SlingBalanceSO` single source of truth).
   - **Rewarded Ad x2 Bonus:** Optional `x2` coin multiplier (capped once per run) via `RunRewardTracker`.
   - **2-Tab Cosmetic Shop:** Unlock **4 Ball Skins** (e.g., Fire, Ice) and **4 Launcher Skins** using Coins or cumulative Rewarded Ads.

---

## 🏗️ Technical Architecture

### Assembly & Dependency Boundaries

```mermaid
flowchart LR
    Core["Game.Core<br/>(Pure C#, noEngineReferences: true)<br/>SlingCalculator, FSM, Wallet, Upgrades, Shop, Interfaces"]
    Runtime["Game.Runtime<br/>(MonoBehaviours, ScriptableObjects, UI)<br/>GameManager, WorldSpawner, States, Views, Feedback"]
    Editor["Game.Editor<br/>(Tooling & Build)<br/>ScenePatcher, UI/BG Generators, BuildValidator"]
    Tests["Game.Tests<br/>(NUnit EditMode & PlayMode)"]

    Runtime --> Core
    Editor --> Runtime
    Tests --> Core
    Tests -.-> Runtime
```

### Key Engineering Highlights
- **Pure C# `Game.Core` (`noEngineReferences: true`):** All physics formulas (`SlingCalculator`), economy (`PlayerWallet`, `UpgradeService`, `RunRewardTracker`), shop logic (`CosmeticShopService`), and FSM contracts (`StateMachine`, `IState`) are 100% decoupled from `UnityEngine` and covered by deterministic NUnit EditMode tests.
- **Zero-GC Flight Hot Path (`ObjectPool<T>`):** During active flight, `Object.Instantiate`/`Destroy`, `GetComponent`, `Camera.main`, `FindAnyObjectByType`, and `System.Linq` are strictly avoided. All world spawnables (`Coin`, `BoostRing`, `SpringPad`, `DummyDefender`, `MudZone`, `FlyingKeeper`, `DistanceMarker`) and `FloatingText` popups use prewarmed `UnityEngine.Pool.ObjectPool<T>` instances.
- **Event-Driven Feedback:** `GameEvents` (static bus with `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` reset for No-Domain-Reload Play Mode) decouples gameplay from `ParticleFeedback`, `ProceduralSfxPlayer`, `HitStopController`, and `CameraShake`.
- **SOLID Open/Closed Cosmetics (`CosmeticCatalogSO`):** Adding new Ball or Launcher skins requires only creating a `CosmeticSkinSO` asset and adding it to `CosmeticCatalogSO` — zero code changes in `GameManager` or `ShopPanelView`.

---

## 🔌 SDK Readiness (Ads & Analytics)

`Game.Core` defines clean abstractions so ad/analytics SDKs can be swapped without touching gameplay code:
- **`IAdsService`:** Currently implemented by `MockRewardedAdsService` (1.2s unscaled progress overlay). Ready for **Unity LevelPlay / ironSource** or **Google AdMob** integration.
- **`IAnalyticsService`:** Currently implemented by `MockAnalyticsService`. Ready for **Firebase Analytics** or **GameAnalytics** event forwarding (run start/end, upgrade purchases, ad impressions, skin unlocks).

---

## 🤖 AI-Assisted Engineering & QA Workflow

This project was built using a structured **AI-Assisted Engineering** workflow:
- **Guardrails (`AGENTS.md` & `docs/CODEMAP.md`):** Strict architectural rules enforced pure C# boundaries, Zero-GC hot paths, single-source balance (`SlingBalanceConfig.asset`), and non-destructive scene patching (`NeonSlingScenePatcher`).
- **Automated Verification:**
  - **NUnit EditMode (`SlingLogicTests`, `CosmeticAndSdkTests`):** Validates launch/bounce math, upgrade scaling, ground-settle rules, shop unlocks, and save backward compatibility.
  - **NUnit PlayMode Smoke Test:** Verifies end-to-end core loop execution in-engine.
  - **Build Validator (`NeonSlingBuildValidator`):** Checks for missing scripts, null references, and enforces WebGL PlayerSettings before building.
- **Real Bugs Caught & Fixed During Self-QA:**
  1. **Parallax Desync from `CameraShake`:** Decoupled parallax offset tracking from transient camera shake offsets so background layers never jitter or drift.
  2. **`TotalRuns` Double-Counting:** Fixed state transition accounting so `TotalRuns` increments strictly once per completed flight.
  3. **`WorldSpawner` Overlap Prevention:** Added deterministic spacing/clearance checks so obstacles and pickups never spawn overlapping each other.

---

## 🛠️ Tech Stack
- **Engine:** Unity `6000.6.7f1` (URP 2D, C# 9 / .NET Standard 2.1)
- **Target Platforms:** WebGL (itch.io) & Mobile (`9:16` Portrait)
- **Testing:** NUnit (Unity Test Framework — EditMode & PlayMode)
