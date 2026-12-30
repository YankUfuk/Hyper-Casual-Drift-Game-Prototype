# Cone Drift: System Status

Last updated: 2026-12-30 (Phase 02)

**Status:** Functional · Partially Functional · Broken · Missing · Deprecated · Unverified

**Evidence:** *Play* = observed running in the Unity Editor. *Inspected* = read in code or assets only. Nothing has been tested on a physical phone yet.

## Summary

| System | Status | Evidence |
|---|---|---|
| Car controller | Functional | Play |
| Driving input (touch, mouse, keyboard) | Functional | Play (simulated touches); keyboard and mouse Inspected |
| Drift mechanics | Functional | Play |
| Vehicle configuration | Functional | Play |
| Road guidance and curb | Functional | Play |
| Car body and wheel animation | Functional | Play |
| Camera | Functional | Play |
| Collision, lives, game over | Functional | Play |
| Road generation | Partially Functional | Play |
| Object pooling / chunk lifecycle | Functional | Play |
| Dreamteck spline roads | Functional, with a known hazard | Play |
| Environments | Partially Functional | Inspected |
| Obstacles and traffic cones | Partially Functional | Inspected |
| Collectibles | Missing | Inspected |
| Drift score | Functional | Play |
| Combos, near misses, difficulty | Missing | Inspected |
| Game state management | Partially Functional | Play |
| Main menu | Partially Functional | Play |
| HUD | Functional | Play |
| Garage / vehicle shop | Partially Functional | Inspected |
| Save system | Missing | Inspected |
| Economy, missions, achievements | Missing | Inspected |
| Audio | Functional | Play (state checked, not listened to) |
| Drift VFX (smoke, tire marks, impact dust) | Functional | Play |
| Car occlusion outline | Broken on Android | Inspected |
| Drift road painting | Deprecated | Inspected |
| Birds, wrong-way warning | Unverified | Inspected |
| Power-ups, ads, purchases, online services | Missing | Inspected |

## Driving

Details and tuning notes: `PHASE_02_REPORT.md`.

### Car controller and drift
- **Implementation:** Speed, travel direction and slip angle. Steering requests a slip angle, the path follows the slip reached. Runs in `FixedUpdate`. Four wheel rays hold the body above the road; there are no `WheelCollider`s. Gravity is applied once, by the controller.
- **Files:** `Scripts/Car/CarController.cs`, `VehicleCollision.cs`, `Prefabs/Car/Car.prefab`
- **Rules:** Positive is right for steering, slip and turn rate. The car's own collider must stay on layer 2 (Ignore Raycast), or the wheel rays hit it.
- **Known problems:** Not yet judged by a player on a phone.
- **Depends on:** `DriveInput`, `VehicleHandling`, `RoadGuide`, the `Road` layer (6)

### Vehicle configuration
- **Files:** `Scripts/Car/VehicleHandling.cs`, `Shop/Handling/DefaultHandling.asset`
- One tuned vehicle. `CarData.handling` exists, but nothing passes the chosen car into gameplay yet (Phase 07).

### Driving input
- **Implementation:** One component for touch, mouse and keyboard. Default is one-thumb drag, with pull-down to brake; a hold-sides mode is available.
- **Files:** `Scripts/Car/DriveInput.cs`, `Scripts/UI/DrivingHud.cs`
- **Known problems:** No player-facing sensitivity or mode setting (Phase 10).

### Road guidance and curb
- **Implementation:** `RoadPath` samples each chunk's spline once; `RoadGuide` follows the car across linked chunks. The curb is calculated from the center line at `TrackChunk.drivableHalfWidth`, because the road colliders have no edges.
- **Files:** `Scripts/Level/RoadPath.cs`, `Scripts/Car/RoadGuide.cs`
- **Known problems:** The visible sidewalk reaches ±11 m but its collider ends at ±7.8 m. The curb keeps the car away from that gap.

### Camera
- **Implementation:** `ChaseCamera` on the Main Camera, in `LateUpdate`. Follows travel direction and the road ahead.
- **Files:** `Scripts/Camera/ChaseCamera.cs`, `Scripts/Level/OverheadStructure.cs`; menu camera: `CameraMovement.cs`
- **Next:** Extra effects in Phase 05.

### Car animation and effects
- **Files:** `Scripts/Car/CarVisuals.cs`, `DriftEffects.cs`, `DampedSpring.cs`, `Materials/Driving`
- Smoke, tire marks and impact dust are functional, deliberately simple versions. Phase 05 owns the final look.

### Collision, lives and game over
- **Implementation:** `CarController` reports every impact with its strength. `CarHealth` takes a life only for crash-strength hits on the curb or a `Crashable` object (the gameplay scene uses 1 life). Two seconds without road contact also ends the run. Death switches the engine off and the car coasts to a stop.
- **Files:** `Scripts/Car/CarHealth.cs`
- **Known problems:** The game-over panel has a "SCORE:" label but no value.
- **Next:** Phase 04.

## World

### Road generation
- **Implementation:** Starts with 4 chunks. Entering the last chunk's trigger adds one more; beyond 10 active chunks the oldest is reused.
- **Files:** `Scripts/Level/ProceduralLevelGenerator.cs`, `LevelTrigger.cs`, `TrackChunk.cs`
- **Known problems:**
  - Only 2 chunk types are connected. Three more exist but have no sockets or `TrackChunk`.
  - Order is random only when the pool is created; the same 10 chunks then repeat in a fixed cycle. Every run opens on "First Part" (`MapPoolManager.openingChunk`).
  - The world always extends along +X with no floating origin, so precision will degrade on very long runs.
  - New road appears about 100 m ahead and can be seen popping in.
  - The terrain sits about 3.6 m below the road.
- **Next:** Phase 03.

### Object pooling and chunk lifecycle
- **Implementation:** `MapPoolManager` creates 10 chunks. Mesh, colliders and scenery are children of the chunk and switch on and off together.
- **Verified:** 18 consecutive chunk advances, including reuse: 0 stray colliders, 0 missing road meshes, scenery stays with its chunk.
- **Known problems:** Each reuse makes Dreamteck rebuild the mesh and colliders, a likely frame spike on phones. Chunks are heavy (hundreds of objects plus a Terrain each).
- **Next:** Bake road meshes and simplify chunks in Phases 03 and 13.

### Dreamteck spline roads
- **Files:** `Plugins/Dreamteck` (unmodified)
- **Known hazard:** `BoxColliderGenerator` rebuilds inside `OnBeforeSerialize`. When a chunk instance is kept in a scene, saving can leak extra "Collider N" children, and every clone inherits them. This produced 333 leaked colliders in `Demo.unity`.
- **Rule:** Keep chunks as prefabs. Do not store chunk instances in gameplay scenes. The legacy test scenes still contain leaked colliders.

### Environments
- **Implementation:** Japanese City chunks. `First Part` and `Levels/Second Part` are in use. `JapaneseCity/Second`, `Third` and `Fourth Part` are unfinished; their missing asphalt material was repaired.
- **Known problems:** Two different prefabs are named "Second Part of Map". `NightLevel` and `SnowLevel` are empty folders. The snow art is imported but unused.
- **Next:** Phases 03 and 08.

### Obstacles, cones and collectibles
- **Implementation:** Eight loose physics cones in `Demo.unity`, about 450 m from the road and never reachable. `ConeScript` awards points through `GameManager`, which is not in the gameplay scene.
- **Next:** Design properly in Phases 03 and 04. Do not build on `ConeScript` or `GameManager`.

## Game loop and UI

### Score
- **Implementation:** Drift time x angle, now frame-rate independent and frozen on game over.
- **Files:** `Scripts/ScoreMechanics/ScoreCalculator.cs`
- **Known problems:** Points grow quadratically with drift length and are not saved. `GameManager.cs` is an unused second counter.

### Game state management
- No state machine, pause or countdown. `CarHealth` handles crash, restart and return to menu.

### Main menu
- **Works:** Play, tab switching, camera moves, sliding panels.
- **Does not work:** Music/SFX/Other toggles only swap icons. The coin amount is static. The coin shop has no function.

### HUD
- Works in portrait: score, lives, steering hint and brake warning. Its graphics do not block touches. No safe-area handling for notches, although the app renders outside the safe area.

### Garage and vehicles
- `CarShopManager` previews three cars in the menu. `Shop`, `CarShopUI`, `CarManager` and `CarData` form a second, unconnected shop.
- The chosen car never reaches gameplay. Nothing is bought or saved. `CarData.handling` is ready but not passed to `CarController`; the older handling numbers in `CarData` are unused.
- **Next:** Merge into one system in Phase 07.

### Save system
- Missing. No first-party code reads or writes any persistent data.

## Presentation

### Audio
- `AudioManager` plays menu and game music and persists between scenes. Engine and skid sounds change pitch with speed and drift.
- **Known problems:** No mixer, no volume control, no crash or UI sounds. Balance has not been judged by ear.

### Car occlusion outline
- `CarOutlineOcclusion` should outline the car behind trees and buildings. Its render feature exists only in the **Ultra** quality level. Android uses **Medium**, so phones run 15 raycasts ten times per second but show nothing.
- **Next:** Decide in Phase 05 whether to enable it on mobile or replace it with fading.

### Drift road painting (deprecated)
- **Files:** `Assets/_Deprecated/DriftRoadPaint`
- No scene, prefab or road material uses it. `RoadMaskPainter` still calls `Graphics.Blit` with the same texture as source and destination, in both the stamp and decay passes. Its mask covers a fixed 400 x 400 m area, which cannot follow an endless road.
- `Mat_RoadPaint` and `Mat_BrushBlend` from the historical notes do not exist in the project.
- **Next:** Replace, do not repair, in Phase 05.

### Birds and wrong-way warning
- Used only in personal test scenes. `WrongWayChecker` relies on a hard-coded world angle that will not work on a curving endless road.
