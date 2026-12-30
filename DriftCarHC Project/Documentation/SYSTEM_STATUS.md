# Cone Drift: System Status

Last updated: 2026-12-30 (Phase 01)

**Status:** Functional · Partially Functional · Broken · Missing · Deprecated · Unverified

**Evidence:** *Play* = observed running in the Unity Editor. *Inspected* = read in code or assets only. Nothing has been tested on a physical phone yet.

## Summary

| System | Status | Evidence |
|---|---|---|
| Car controller | Functional | Play |
| Touch input | Functional | Play (simulated presses) |
| Drift detection | Functional | Play |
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
| Drift VFX (smoke, trails) | Functional | Play |
| Car occlusion outline | Broken on Android | Inspected |
| Drift road painting | Deprecated | Inspected |
| Birds, wrong-way warning | Unverified | Inspected |
| Power-ups, ads, purchases, online services | Missing | Inspected |

## Driving

### Car controller
- **Implementation:** Rigidbody driven by forces: constant drive force, quadratic drag, steering as angular acceleration, brake with slow reverse. The car rests on four `WheelCollider`s, which supply suspension and sideways grip; the controller itself never references them.
- **Files:** `Scripts/Car/CarController.cs`, `CarGravity.cs`, `Prefabs/Car/Car.prefab`
- **Known problems:**
  - Steering sign is inverted twice: the controller negates the value and the right-hand button is configured as `Left`. It works, but both must be fixed together.
  - Grip comes from default `WheelCollider` friction that nobody tunes in code. **Do not remove the wheel colliders** without replacing suspension and grip.
  - Gravity is applied twice: Rigidbody gravity is on, and `CarGravity` adds its own.
  - No speed cap. The tuning implies a terminal speed near 67 m/s on a long straight.
  - Steering strength does not depend on speed.
  - `screenUse` and `activeVisualSteeringAngleEffect` are unused.
  - Rigidbody interpolation is off, so motion updates at 50 Hz while rendering at 60 fps.
- **Depends on:** `TouchInput`, the `Road` layer (6)
- **Next:** Phase 02.

### Touch input
- **Implementation:** Two half-screen steering buttons and a brake button publish static state. The latest press wins and falls back to the other thumb on release. State clears on scene change.
- **Files:** `Scripts/Car/TouchInput.cs`
- **Known problems:** Digital only (-1/0/1). No keyboard input for editor testing.
- **Next:** Analog or eased steering, plus editor keys, in Phase 02.

### Drift detection
- **Implementation:** `angle x sin(angle)` between velocity and heading, compared with a threshold of 3. That equals roughly **13 degrees**, not 3.
- **Known problems:** The unit is misleading when tuning. Duplicated logic existed in the deprecated painter.
- **Next:** Return real degrees and add entry/exit hysteresis in Phase 02.

### Camera
- **Implementation:** `CarCamera` follows a point ahead of the car, then applies a constant pull-back in camera space. The pull-back reproduces the look that previously came from two controllers fighting.
- **Files:** `Scripts/Camera/CarCamera.cs`; menu camera: `CameraMovement.cs`
- **Known problems:** Runs in `FixedUpdate`, which can judder at 60 fps. Pitch changes with speed as a side effect of the math.
- **Next:** Purpose-built camera in Phase 02, effects in Phase 05.

### Collision, lives and game over
- **Implementation:** Hitting a collider tagged `Crashable` costs a life (the gameplay scene uses 1). Two seconds without road contact also ends the run. Death disables the controller and lets the car coast to a stop.
- **Files:** `Scripts/Car/CarHealth.cs`
- **Known problems:** The game-over panel has a "SCORE:" label but no value. Some sidewalk pieces are untagged, so crashes are inconsistent. There are gaps where the car can leave the road.
- **Next:** Phase 04.

## World

### Road generation
- **Implementation:** Starts with 4 chunks. Entering the last chunk's trigger adds one more; beyond 10 active chunks the oldest is reused.
- **Files:** `Scripts/Level/ProceduralLevelGenerator.cs`, `LevelTrigger.cs`, `TrackChunk.cs`
- **Known problems:**
  - Only 2 chunk types are connected. Three more exist but have no sockets or `TrackChunk`.
  - Order is random only when the pool is created; the same 10 chunks then repeat in a fixed cycle.
  - The world always extends along +X with no floating origin, so precision will degrade on very long runs.
  - New road appears about 100 m ahead and can be seen popping in.
  - Only the "First Part" chunk has a back blocker, so the player can sometimes drive backwards.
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
- Works in portrait: each steering button covers half the screen. No safe-area handling for notches, although the app renders outside the safe area.

### Garage and vehicles
- `CarShopManager` previews three cars in the menu. `Shop`, `CarShopUI`, `CarManager` and `CarData` form a second, unconnected shop.
- The chosen car never reaches gameplay. Nothing is bought or saved. `CarData` handling values are not read by `CarController`.
- **Next:** Merge into one system in Phase 07.

### Save system
- Missing. No first-party code reads or writes any persistent data.

## Presentation

### Audio
- `AudioManager` plays menu and game music and persists between scenes. Engine and skid sounds change pitch with speed and drift.
- **Known problems:** No mixer, no volume control, no crash or UI sounds. Balance has not been judged by ear.

### Car occlusion outline
- `CarOutlineOcclusion` should outline the car behind trees and buildings. Its render feature exists only in the **Ultra** quality level. Android uses **Medium**, so phones run the raycasts every frame but show nothing.
- **Next:** Decide in Phase 05 whether to enable it on mobile or replace it with fading.

### Drift road painting (deprecated)
- **Files:** `Assets/_Deprecated/DriftRoadPaint`
- No scene, prefab or road material uses it. `RoadMaskPainter` still calls `Graphics.Blit` with the same texture as source and destination, in both the stamp and decay passes. Its mask covers a fixed 400 x 400 m area, which cannot follow an endless road.
- `Mat_RoadPaint` and `Mat_BrushBlend` from the historical notes do not exist in the project.
- **Next:** Replace, do not repair, in Phase 05.

### Birds and wrong-way warning
- Used only in personal test scenes. `WrongWayChecker` relies on a hard-coded world angle that will not work on a curving endless road.
