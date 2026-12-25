# ASHFALL: 100 Days — Unity Migration Roadmap

The pure C# simulation engine (`Ashfall.Sim`) and the first playable URP district (*St. Jude Clinic Crossroads*) are complete and verified. Use this roadmap inside your **local Windows Antigravity session** connected to `unityMCP` at `C:\Users\Guest000\Ashfall100days`.

## Phase 2 — Upgraded Art via Prefab Overrides
- Wire high-detail humanoid, zombie, monster, raider, hound, stalker, alien trooper, drone, tripod, disruptor, and landmark prefabs into `Assets/Ashfall/Config/AshfallVisualConfig.asset`.
- `CharacterActorView` and `DistrictBuilder` automatically switch to any assigned prefab without modifying simulation code.
- Upgrade procedural terrain ground with URP Terrain / triplanar weathered asphalt textures and baked lightmaps.

## Phase 3 — Remaining 14 District Themes & 3D World Map Scene
- Expand `DistrictBuilder` to branch visual layouts & prop clutter per `node.Type` (`Rail Yard`, `Metro Depot`, `Observatory`, `Ferry Dock`, `Quarry`, `Cold Storage`, `Radio Relay`, `Greenhouse`, `Suburb`, `Library`, `Water Tower`, `Diner`, `Overpass`, `Signal Peak Sanctuary`).
- Add a dedicated `WorldMap` scene driven directly by `WorldState.Nodes`, `MapGenerator.SampleBaseHeight`, and `TravelState` so players can inspect routes, watch caravans/survivors travel in real time, and click any district to view info or enter its 3D scene.

## Phase 4 — Audio, VFX & Google Play Release
- Add procedural/recorded AudioClips for campfire crackle, alien hover hum, disruptor pulse, barricade slams, ragdoll impacts, and day/night wind ambience.
- Add URP Particle Systems for ashfall, spore drift, violet rift mist, rain/flood ripples, campfire embers, and alien plasma hits.
- Configure Android IL2CPP ARM64 player settings, touch-safe notch layout (`Screen.safeArea`), app icon, and build a signed Google Play `.aab` bundle.

## Ready-to-Paste Local `unityMCP` Starter Prompt

Open `C:\Users\Guest000\Ashfall100days` in a **new local Antigravity Desktop/IDE chat** on Windows and paste:

```text
I have installed ASHFALL: 100 Days into C:\Users\Guest000\Ashfall100days and unityMCP is connected.
Please inspect Assets/Ashfall (Ashfall.Sim, Runtime scripts, AshfallVisualConfig.asset, and AshfallSceneBuilder).
First, confirm the Playable District scene opens and compiles cleanly in Unity with zero console errors.
Then let's start Phase 2: upgrade the lighting/materials/post-processing volume for St. Jude Clinic Crossroads, add particle VFX for campfire embers and scenario weather (spore/rift/ash/ion), and test Play mode live via unityMCP.
```
