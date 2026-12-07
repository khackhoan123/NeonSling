# NeonSling — Mandatory Architecture & Engineering Rules (Unity 6)

> **Target Engine:** Unity `6000.6.7f1` (URP 2D, C# 9 / .NET Standard 2.1)  
> **Scope:** All runtime, core, editor, and test code in `d:\Project\Game\NeonSling`.

---

## 0. Token-Efficient Navigation (`docs/CODEMAP.md`)

- **Read `docs/CODEMAP.md` FIRST** before scanning folders or searching across files — jump directly to the exact target scripts listed there.
- For large files (`>250` lines, such as `WorldSpawner.cs`, `NeonSlingSceneBuilder.cs`, or `.unity` YAML), search for the target method/field or read specific line ranges (`StartLine`–`EndLine`) instead of reading the entire file.
- Whenever you add, remove, or rename a script/asset, update `docs/CODEMAP.md` (1 line per entry) so the map never goes stale.

---

## 1. Assembly Boundaries & Pure C# Core (`Game.Core`)

- **`Game.Core` MUST remain 100% pure C#** (`"noEngineReferences": true` in `Assets/_Project/Scripts/Core/Game.Core.asmdef`).
  - **Forbidden in `Game.Core`:** `UnityEngine.*`, `UnityEditor.*`, `MonoBehaviour`, `ScriptableObject`, `Mathf`, `Vector2`/`Vector3` from Unity.
  - **Required in `Game.Core`:** All gameplay math/formulas (`SlingCalculator`), economy/wallet rules (`PlayerWallet`), finite state machine contracts (`IState`, `StateMachine`), and deterministic domain logic.
- **100% Unit-Testable:** Every formula, economy rule, and state transition in `Game.Core` MUST be deterministic and covered by NUnit EditMode tests (`Assets/_Project/Tests/EditMode`).
- **One-Way Dependency Direction:**
  - `Game.Core` ← `Game.Runtime` ← `Game.Editor`
  - `Game.Core` ← `Game.Tests.EditMode`

---

## 2. Zero-GC Flight Hot Path & Mandatory Object Pooling

During active ball flight (`FlyingState` / `Update` / `FixedUpdate` / `LateUpdate` / physics callbacks):

- **STRICTLY FORBIDDEN in hot paths while the ball is flying:**
  - `Object.Instantiate(...)` and `Object.Destroy(...)`
  - `GetComponent<T>()`, `GetComponentInChildren<T>()`, `FindAnyObjectByType<T>()`, `Camera.main`
  - `System.Linq` (`using System.Linq` is banned in runtime gameplay/feedback scripts)
  - Per-frame heap allocations (`new` class instances, closures/lambda captures, boxing, `foreach` over non-struct enumerators, per-frame string concatenation)
- **MANDATORY `UnityEngine.Pool.ObjectPool<T>`:**
  - All world spawnables (`Coin`, `BoostRing`, `SpringPad`, `DummyDefender`, `MudZone`, `FlyingKeeper`, `DistanceMarker`) and feedback popups (`FloatingText`) MUST be managed through `UnityEngine.Pool.ObjectPool<T>`.
  - Pools MUST prewarm in `Awake()`, cache component references at creation time (never call `GetComponentInChildren` on every spawn), and deterministically reset transient state (`_consumed`, `_hit`, `_triggered`, `_notified`, transforms/velocities) upon retrieval/release.

---

## 3. Single Source of Balance & Data-Driven Extensibility (SOLID Open/Closed)

- **Single Source of Truth for Balance:**
  - Every gameplay, physics, spawning, timing, and economy tunable MUST flow through `SlingBalanceSO`.
  - The canonical asset lives exclusively at `Assets/_Project/Resources/SlingBalanceConfig.asset`. Never duplicate config assets across folders or hardcode magic balance numbers in gameplay controllers.
- **Data-Driven Upgrades & Cosmetics (Open/Closed Principle):**
  - Extending `Upgrade` types or `Ball/Striker Skins` MUST be **Data-Driven** (via `ScriptableObject` definitions/catalogs and pure `Game.Core` evaluators) — open for extension by adding new data assets, closed for modification of `GameManager` or UI view switch/if-else chains.

---

## 4. Unity Lifecycle, Domain Reload & Scene Safety

- **Configurable Enter Play Mode (No Domain Reload Ready):**
  - Static event buses (`GameEvents`) and any static caches MUST reset cleanly via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- **TimeScale & Pause Safety:**
  - Effects that manipulate `Time.timeScale` (e.g., `HitStopController`) MUST capture and restore the pre-freeze `timeScale` and respect active Pause states (`Time.timeScale == 0f`), never hardcoding `Time.timeScale = 1f`.
- **Non-Destructive Scene Editing (`Main.unity`):**
  - **NEVER** run `NeonSlingSceneBuilder.BuildCompleteScene()` to wipe and recreate `Assets/_Project/Scenes/Main.unity` once manual scene work exists.
  - When scene wiring needs updating, write targeted, idempotent Editor patch functions that modify existing scene references in place using `SerializedObject` + `EditorSceneManager.MarkSceneDirty`.
- **`.meta` & Serialization Discipline:**
  - Never delete, move, or rename assets without their matching `.meta` file. Use `[FormerlySerializedAs]` whenever renaming serialized fields.
