# Cone Drift: Project Overview

Last updated: 2026-12-30 (Phase 02)

## Vision

A colorful, accessible, endless arcade drifting game for Android: the endless structure and replayability of Subway Surfers with arcade drifting inspired by Hyper Drift. The player drifts along a procedurally assembled road, avoids obstacles, collects cones and rewards, builds combos, unlocks cars and comes back for missions and progression. The final goal is a release on Google Play.

## Technical stack

| Item | Value |
|---|---|
| Unity | 6000.3.10f1 |
| Render pipeline | URP 17.3.0, Forward, Linear color space |
| Target platform | Android (active build target), portrait |
| Scripting | IL2CPP, ARMv7 + ARM64, min API 25, target API "highest installed" |
| Input | Legacy Input Manager, read only by `DriveInput`; uGUI for menus |
| UI | uGUI + TextMeshPro |
| Product name / ID | Cone Drift / `com.DefaultCompany.DriftCarHCProject` (placeholder, must change before release) |

## Main scenes

| Build index | Scene | Purpose |
|---|---|---|
| 0 | `Assets/Scenes/UI/MainMenu.unity` | Menu, garage preview, settings and coin panels |
| 1 | `Assets/Scenes/DemoScenes/Demo.unity` | **The gameplay scene** |

Everything else under `Assets/Scenes` (`Alparslan`, `Atakan`, `Hakan`, `Yankı`, `Test&Old`) is a personal or legacy test scene. They are not in the build and are not maintained.

## Architecture

There is no central framework. Gameplay is a handful of MonoBehaviours wired in `Demo.unity`:

```
DriveInput --> CarController --> Rigidbody
                 ^   ^   |
 VehicleHandling-+   |   +--state and events--> CarVisuals, DriftEffects, ChaseCamera, DrivingHud,
 (ScriptableObject)  |                          CarHealth, ScoreCalculator, Motor/DriftSoundController
                 RoadGuide <-- TrackChunk (center line, next, previous)

 MapPoolManager --chunks--> ProceduralLevelGenerator <--tail reached-- LevelTrigger (on each TrackChunk)
 AudioManager (persists across scenes)      AppBootstrap (frame rate, before first scene)
```

New gameplay systems should read `CarController` properties or subscribe to its events rather than add code to it.

### Ownership rules

One owner per responsibility. Phase 01 removed competing duplicates; please keep it that way.

| Responsibility | Owner |
|---|---|
| Lives, crash, game over, restart | `CarHealth`, added on the car **in the scene** because it needs UI references. It is not in `Car.prefab` |
| Player input | `DriveInput`. Nothing else reads touches or driving keys |
| Moving the car, drift state, collision reports | `CarController`. Nothing else writes to the car's Rigidbody |
| Handling values | `VehicleHandling` assets |
| Moving the camera | `ChaseCamera` on the Main Camera |
| Spawning and recycling road | `ProceduralLevelGenerator`; `MapPoolManager` only stores instances |
| Score | `ScoreCalculator`. `GameManager` is an unused older counter |
| Music | `AudioManager` prefab, present in both build scenes |
| Frame rate | `AppBootstrap` |

### Road chunk contract

A chunk prefab has an **inactive** root with one `TrackChunk`, a `StartSocket`, an `EndSocket` and a `LevelTrigger`. Its spline must run along the middle of the asphalt, and `drivableHalfWidth` must match the road, because curb, steering assistance and camera are calculated from them. The road mesh and its colliders are generated at runtime by Dreamteck from the chunk's spline. In `MapPoolManager`, always reference chunk **prefab assets**, never scene objects (see Dreamteck in SYSTEM_STATUS.md).

## Folder guide

| Folder | Contents |
|---|---|
| `Assets/Scripts` | All first-party runtime code |
| `Assets/Prefabs` | Car, camera, managers, road chunks (`Levels`), props |
| `Assets/Shop/CarValues` | `CarData` ScriptableObjects |
| `Assets/Shop/Handling` | `VehicleHandling` ScriptableObjects |
| `Assets/Settings` | One URP asset + renderer per quality level. Android uses **Medium** |
| `Assets/_Deprecated` | Isolated code kept only for reference |
| `Assets/Plugins`, `Assets/VisualAssets`, `Assets/3DModels` | Third-party content |

## Third-party dependencies

| Dependency | Used by the build? | Notes |
|---|---|---|
| Dreamteck Splines 3.0.6 | Yes | Road mesh and colliders. Paid asset |
| LeanTween | Yes | Menu panel animation (`UIController`) |
| DOTween | No | Installed, no first-party code uses it |
| Skybox Cubemap Extended (Boxophobic) | Yes | Both skies |
| Cinema Themes (Cinema Suite) | One asset (color lookup) | |
| Cinemachine, Post Processing v2, Visual Scripting, Timeline, Multiplayer Center | No first-party use found | Candidates for removal in Phase 13 |
| MCP for Unity (`com.coplaydev.unity-mcp`) | No, editor only | Lets AI tools drive the editor. Not included in Android player assemblies |

Model, texture and audio packs, with licensing status, are listed in `PHASE_01_REPORT.md`.
