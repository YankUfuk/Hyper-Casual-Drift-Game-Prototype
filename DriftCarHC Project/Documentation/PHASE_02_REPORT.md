# Phase 02 Report: Driving & Drift Mechanics

Date: 2026-12-30 · Unity 6000.3.10f1 · Result: **complete in the editor**; feel on a phone is still to be judged

## 1. Previous implementation

- The car was a Rigidbody pushed by forces and resting on four `WheelCollider`s, whose default friction was the only source of grip. A drift was whatever that friction happened to produce.
- Two half-screen buttons gave full left or full right; a third button braked. There was no keyboard or mouse steering.
- The camera followed a point on the car in `FixedUpdate`.

## 2. Problems identified

| Problem | Effect |
|---|---|
| Grip, slip and steering were side effects of each other | Drifts could not be tuned, held or reversed on purpose |
| No speed cap; steering ignored speed | Behavior changed the longer a straight lasted |
| Steering inverted twice, gravity applied twice | Fragile code |
| Drift measured as angle x sin(angle), one threshold | Flicker at the limit, misleading numbers |
| Digital input only | No fine control, no way to test at a desk |
| Camera stepped at 50 Hz and showed little road | Judder, corners appeared too late |
| "First Part" had **invisible crash walls 4-6 m from the center, inside the asphalt**, and "Second Part" had no walls at all | Crashes with nothing to see; on the other chunk the car could leave the road |
| 36 props stood on the asphalt, including a building and a tree | Unfair crashes |

## 3. Architecture

```
DriveInput --Steer, Brake--> CarController --state + events--> CarVisuals, DriftEffects, ChaseCamera,
(touch, mouse,                 ^        ^                      CarHealth, ScoreCalculator, sounds, DrivingHud
 keyboard, scripted)           |        |
                     VehicleHandling   RoadGuide <-- TrackChunk.Path / Next / Previous
                     (ScriptableObject)
```

- `CarController` only drives and publishes state. It knows nothing about lives, score, camera, effects or UI.
- Everything else reads its properties or subscribes to its events, so later systems can be added without editing it.
- `RoadPath` is a light copy of each chunk's center line. `RoadGuide` uses it to answer "where is the road, and where is it going".

**State:** `Speed`, `NormalizedSpeed`, `SteeringInput`, `BrakeInput`, `MoveDirection`, `DriftAngle` (real degrees, right is positive), `IsDrifting`, `DriftDirection`, `DriftIntensity`, `DriftDuration`, `IsGrounded`, `IsOnRoad`, `HasControl`, `EngineOn`, `LastCollision`.

**Events:** `DriftStarted`, `DriftDirectionChanged`, `DriftEnded(seconds)`, `Collided(VehicleCollision)`, `BecameAirborne`, `Landed(speed)`, `ControlLost`, `ControlRegained`.

## 4. Driving and drift behavior

The car is described by speed, direction of travel and **slip angle** (where the nose points relative to travel). Steering requests a slip angle, a damped spring swings the nose there, and the path bends according to the slip actually reached. The nose leads and the path follows. Because the slip angle is controlled directly, the car cannot spin out.

- **Speed:** automatic acceleration to 22 m/s; braking stops at 7 m/s so the run keeps moving.
- **Tap:** a small lane correction without a drift.
- **Hold (about 0.13 s at 60% steering or more):** starts a drift. More steering means more angle, 14° to 40°.
- **Flick or brake while steering:** starts a drift at once.
- **Steer the other way:** the car swings through into a drift on the other side, in under half a second.
- **Release:** the nose returns to the direction of travel; the drift ends below 7°.
- **Assistance, kept subtle:** gentle straightening with hands off, a nudge towards the road's own arc when already steering into it, and light resistance near the curb. None of it takes a corner for the player.
- **Curb:** derived from the center line at ±7 m, identical on every chunk. A shallow hit scrapes off speed and slides along; an impact of 12 m/s or more towards the curb is a crash. After an impact the nose swings back to the road.

## 5. Input

- **Touch and mouse:** press anywhere and drag sideways. The center follows the thumb, so reversing direction reacts immediately. Pull down to brake.
- **Keyboard:** A/D or arrows steer; S, Down or Space brakes.
- Travel is measured in physical size, so it feels equal on different screens. Sensitivity, dead zone, response curve and a "hold left/right side" mode are on the `DriveInput` object.
- A press that began on a UI button never steers, even after sliding off it. Input is released on focus loss, pause and cancelled touches.
- `DriveInput.Scripted` replaces player input for tutorials, replays and checks.

## 6. Camera

`ChaseCamera` replaces `CarCamera`. It looks along the travel direction blended with the road ahead, not along the nose, so a drift reads as the car turning inside a steady frame. It adds look-ahead by speed, FOV 50 to 58, a small tilt and shift in drifts, lag under power and braking, and impulses on impact and landing. A custom component was chosen over Cinemachine because the road anticipation needs `RoadGuide`, and one small script is cheaper and simpler here.

`OverheadStructure` hides the railway bridge while it would cover the car; its shadow stays.

## 7. Visual feedback

- `CarVisuals`: wheels roll with speed, front wheels steer and visibly counter-steer in a drift; body roll, pitch, suspension movement, landing and impact reactions.
- `DriftEffects`: tire smoke, tire marks and impact dust, scaled by drift intensity. Smoke is emitted per meter, so it looks the same at any frame rate.
- `DrivingHud`: a steering hint until the player first steers, and the existing warning sign while braking.

## 8. Vehicle configuration

`VehicleHandling` (Create > Cone Drift > Vehicle Handling) holds every handling value with tooltips. The tuned default is `Assets/Shop/Handling/DefaultHandling.asset`. `CarData` has a new `handling` field and `CarController.SetHandling()` switches cars, ready for Phase 07. Values can be changed while playing.

**First values to try when tuning:** `maxSpeed`, `turnRateHighSpeed`, `driftTurnRate`, `maximumDriftAngle`, `crashImpactSpeed`, `cornerAssist`.

## 9. Integration changes

- **CarHealth** listens to `Collided`. Only crash-strength hits on the curb or a `Crashable` object cost a life.
- **ScoreCalculator** and the sound controllers use the new properties. The score scale is unchanged.
- **Road generation** links each chunk to its neighbors, and every run opens on "First Part", which starts with a 70 m straight.
- **Car.prefab:** `WheelCollider`s, `CarGravity` and `FollowPoint` removed; one frictionless body collider on layer 2 (Ignore Raycast), required because the wheel rays would otherwise hit the car itself.
- **Road chunks:** invisible walls switched off, 36 props moved off the asphalt.
- **Demo.unity:** old control overlay removed, `DriveInput` and `DrivingHud` added. HUD graphics no longer block touches. The score and lives texts now stay on one line and centered.
- **CarOutlineOcclusion** checks ten times per second instead of every frame, and no longer allocates memory.
- **Moved to `_Deprecated/LegacyControls`:** `TouchInput`, `CarCamera`, `FadeCanvas`. **Deleted:** `CarGravity`.

## 10. Verification

All runs were in the Unity Editor on the development PC, driven by simulated players. The rows marked * were measured just before a last small adjustment (drift start 0.16 to 0.13 s, crash limit 13 to 12 m/s, faster recovery after an impact) and not repeated.

| Check | Result |
|---|---|
| Compilation, editor and Android player scripts | Pass, no errors |
| Initialization, automatic forward movement | Pass |
| Drift start, hold, direction change, recovery | Pass, up to 38° slip, no spins |
| Tap without drift, braking 22 to 7 m/s | Pass |
| Long run, 140 s | Pass: about 2,100 m of forward progress across recycled chunks, one light scrape |
| Clumsy players: slow reactions, all-or-nothing steering | Pass: 40-45 s runs, light scrapes only |
| No input at all | Scrapes along the curbs and crashes: after 14 s in one run, after roughly 25 s (400 m) in the final build |
| 30, 60 and 120 fps with the same inputs * | Pass: same events within 0.05 s |
| Airborne and landing | Pass, by lifting the car 2 m |
| Solid obstacles | Pass: a `Crashable` box ends the run, an untagged one only costs control briefly |
| Touch: drag, reversal, brake, second finger, cancel, sliding off a button | Pass with simulated touches |
| Crash, game over, restart, menu | Pass, no errors or warnings |
| Memory allocated per frame by the new scripts | 0 bytes for input, camera, body and effects; the controller averaged 2 bytes, during drift events the test tool was logging |
| Missing scripts or broken references in both build scenes and changed prefabs | None |

**Inspected in code only:** focus loss and app pause, the hold-sides mode, off-road dust, `SetHandling` at runtime.

**Needs a person:** whether the handling is fun, camera comfort, sound balance, keyboard and mouse by hand.

**Needs an Android phone:** frame rate, heat, thumb travel, notch overlap. No APK was built, so **mobile performance is not verified**. In the editor, the car controller took about 0.05 ms per frame.

## 11. Remaining issues

- A player who never steers can still get 200-400 m before crashing. Forgiving on purpose for now; obstacles will change this. To make it stricter, lower `crashImpactSpeed` or `edgeAssist`.
- `CarHealth.maxLives` is 1 in the gameplay scene, so one hard crash ends the run. Raise it there for a softer game.
- Points still grow quadratically with drift length: about 14,000 in 20 s (Phase 04).
- The game-over panel has a "SCORE:" label without a value (Phase 04).
- Only two road chunks exist, and hairpins of 9-17 m radius leave as little as 0.5 s of visible road at worst.
- Old personal test scenes have no `DriveInput` or `ChaseCamera`, so their cars no longer drive.
- The car outline behind objects still works only at Ultra quality, not on Android (Phase 05).

## 12. Recommended priorities for Phase 03

1. Design new chunks for this handling: 14 m wide road, corner radius of 15 m or more, a straight between opposite corners.
2. Every chunk needs a spline through the middle of the asphalt and a correct `drivableHalfWidth`; curb, assistance and camera then work by themselves.
3. Weighted random chunk choice instead of a fixed cycle, with difficulty rising over distance.
4. Bake road meshes and colliders, and add a floating origin.
5. Place obstacles with the `Crashable` tag and a collider; the car already reports the impact.
