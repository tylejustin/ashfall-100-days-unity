# ASHFALL: 100 Days — Unity 6 URP Foundation

Clean, engine-independent **C# v3 simulation engine** + **1 playable 76×76 URP district foundation** (*St. Jude Clinic Crossroads*) for **Unity 6 (`6000.7.1f1` URP)**.

All scripts compile cleanly under **C# 9.0** using Unity's built-in `"Universal Render Pipeline/Lit"` and `"Universal Render Pipeline/Unlit"` shaders (zero custom HLSL pink-shader risk), `LegacyRuntime.ttf` (zero TextMeshPro import popup risk), and `#if ENABLE_INPUT_SYSTEM` guards with legacy fallbacks.

## What's Included

- **Pure C# Simulation (`Assets/Ashfall/Scripts/Sim/`, `Ashfall.Sim.asmdef`)**
  - Deterministic Mulberry32 PRNG & FNV-1a seed hashing (`SimMath.cs`)
  - 4 focused scenarios (**Zombies**, **Monsters**, **Natural Disasters**, **Aliens**) + legacy ID migration + 20 enemy archetypes across 8 species + 11 Watcher powers (`GameData.cs`)
  - 4 procedural map layouts & 15-node connected MST world graph (`MapGenerator.cs`)
  - Zero-phasing spatial-hashed AABB/OBB/Circle colliders + baked 56×56 A* pathfinder (`TownPhysicsWorld.cs`)
  - 8-joint Verlet articulated ragdolls with wall/vehicle bounce, fatal fade & knockdown recovery (`VerletRagdoll.cs`)
  - Watcher Tether threat loop, pulsing Disruptors, Stabilize Anchor, 20-day Cataclysm Waves & weekly disaster rotation (`WatcherThreatSystem.cs`)
  - 3-chapter Hero ambitions, Chapter 2 Moral Crossroads (`sister_elena` spawns `Elena Delgado`), NPC alignment agendas & trauma mutations (`GoalsEngine.cs`)
  - Revolving personality-driven dialogue with 15-point priority window, cross-town rumor propagation & anti-repetition (`DialogueEngine.cs`)
  - Core loop, daily Hero encounters, campfire warmth, garden harvests, and `JsonUtility`-compatible save codec (`AshfallEngine.cs`)
- **Unity 6 URP Playable District Foundation (`Assets/Ashfall/Scripts/Runtime/`)**
  - Optional prefab-override hooks for local `unityMCP` art upgrades (`AshfallVisualConfig.cs`)
  - Cached URP Lit/Unlit material library (`UrpMaterialLibrary.cs`) & multi-submesh procedural geometry builder (`ProceduralMeshUtil.cs`)
  - 76×76 St. Jude Clinic Crossroads builder syncing Unity `BoxCollider`/`CapsuleCollider` with `TownPhysicsWorld`, vehicles (`car_3` yellow school bus, ambulance, pickups, sedans), campfire/benches, tightened A-frame tents, Disruptor beacon beam, and orbiting dual-ring Alien Scout Saucers (`DistrictBuilder.cs`)
  - Stylized 1:6.5 procedural articulated rigs, hollow golden Hero ring (hidden when resting/sleeping), 8 enemy species rigs, and pooled Verlet ragdoll renderer (`CharacterActorView.cs`)
  - Orthographic isometric camera with Desktop WASD/Drag/Scroll/Q-E + Mobile 1-finger pan / 2-finger pinch zoom (`IsometricCameraRig.cs`)
  - Responsive uGUI HUD with Day/Clock, speed pills, Tether % bar + red low-Tether vignette, Disruptor alert pill, non-overlapping speech bubbles, Watcher Powers dock, Inspector/Chronicle card, and Moral Crossroad modal (`AshfallHudController.cs`)
- **1-Click Editor Scene Builder (`Assets/Ashfall/Editor/AshfallSceneBuilder.cs`)**
  - Menu: **`Ashfall → Build & Open Playable District`**
  - Menu: **`Ashfall → Create Default Visual Config Asset`**
- **Standalone Verification (outside `Assets/`, ignored by Unity)**
  - `tests/Ashfall.Sim.Tests/` — `.NET 8` headless sim & balance test suite (`ALL_UNITY_SIM_ASSERTIONS_PASS`)
  - `tools/UnityCompileCheck/` — `.NET 8` Unity API stub compile check (`0 Warning(s), 0 Error(s)`)

## Quick Start on Windows (`C:\Users\Guest000\Ashfall100days`)

```powershell
git clone https://github.com/tylejustin/ashfall-100-days-unity.git
cd ashfall-100-days-unity
.\install_into_unity.ps1
```

Then inside Unity (`C:\Users\Guest000\Ashfall100days`):
1. Wait for Unity to import `Assets\Ashfall`.
2. Click **`Ashfall → Build & Open Playable District`** in the top menu bar.
3. Press **Play**.

> Re-running `.\install_into_unity.ps1` automatically preserves any customized `Assets\Ashfall\Config\AshfallVisualConfig.asset`. You can also pass a different path: `.\install_into_unity.ps1 -TargetProject "D:\Path\To\UnityProject"`.

## Controls

- **Desktop**: `WASD` / Arrow keys or Right/Middle-mouse drag to pan, Mouse wheel to zoom, `Q`/`E` to rotate, `Space` to pause, `1`/`2`/`3` for `1×`/`2×`/`4×` speed, Left-click a survivor to inspect.
- **Mobile / Touch**: 1-finger drag to pan, 2-finger pinch to zoom, tap a survivor to inspect.
- **Built-in Demo Buttons** (bottom dock): Switch **Zombies / Monsters / Disasters / Aliens** at top right, or click **`+Raid`**, **`Ragdoll`**, **`Choice`**, and **`Save`** to test every system immediately.

## Continuing Live with Local `unityMCP`

Because cloud remote chats cannot reach `http://127.0.0.1:8080/mcp` on your Windows PC, open **`C:\Users\Guest000\Ashfall100days`** in a **new local conversation** inside Antigravity Desktop App / IDE on Windows (which loads your local `mcp_config.json`). See [UNITY_MIGRATION_ROADMAP.md](./UNITY_MIGRATION_ROADMAP.md) for a ready-to-paste starter prompt.

## Running Headless `.NET` Checks Locally

```bash
dotnet run --project tests/Ashfall.Sim.Tests/Ashfall.Sim.Tests.csproj
dotnet build tools/UnityCompileCheck/UnityCompileCheck.csproj
```
