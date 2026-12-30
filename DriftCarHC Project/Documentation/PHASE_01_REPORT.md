# Phase 01 Report: Project Audit & Recovery

Date: 2026-12-30 · Unity 6000.3.10f1 · Result: **complete**, with open items listed below

## 1. Initial condition

- The project compiled and the gameplay scene started, but threw an exception on every launch.
- Git: `main`, two commits, no uncommitted work by the team. The only local changes were made by Unity itself when the project was upgraded from 6000.2.6f2 to 6000.3.10f1 on opening.
- `Demo.unity` is the gameplay scene; `MainMenu.unity` is the menu. The other game scenes are personal or legacy tests.
- The core idea works: the car drives and drifts, and road chunks spawn endlessly. Everything around that core is thin or missing.

## 2. Critical problems found and resolved

| # | Problem | Cause | Fix |
|---|---|---|---|
| 1 | Exception on every launch and every crash | Two `CarHealth` components on the car, one without UI references | Removed the duplicate from `Car.prefab`; missing references now log a clear error |
| 2 | Run could get stuck forever | A car that left the road landed on terrain 3.6 m below with no drive and no game over | Two seconds without road contact ends the run (`offRoadGameOverDelay`) |
| 3 | Car kept driving and scoring after game over | The stop code was commented out | Controls are disabled, score freezes, the car coasts to a stop |
| 4 | Gameplay nearly black | The LightingData asset was missing, so ambient light was zero in both build scenes | Rebuilt environment lighting for both scenes |
| 5 | No music at all | `AudioManager` waited for scenes named `HomeScene` and `GameScene` | Correct scene names, now serialized; shared prefab added to both scenes |
| 6 | 333 leaked road colliders in the gameplay scene; clones carried 135 instead of 45 | Dreamteck's `BoxColliderGenerator` leaks into chunks stored in scenes | Pool now uses prefab assets; leaked templates removed |
| 7 | Two controllers moved one camera | `CarCamera` on both the car and the camera | Merged into one component that reproduces the same framing |
| 8 | Steering could stick after a restart; releasing one thumb cancelled the other | Static input state was never reset | Held buttons are tracked and cleared with the scene |
| 9 | Faster phones scored more | Score was added per rendered frame | Scaled by time, matching the old value at 60 fps |
| 10 | Train scenery returned to old world positions, or vanished, on reused chunks | World-space start point; coroutine killed on disable | Local-space start point, reset on every reuse |
| 11 | Two menu buttons called methods that no longer exist | Renamed code | Reconnected |
| 12 | 67 road pieces had no asphalt material | Deleted material | Restored from the models' own asphalt |

## 3. Historical issues

**Invisible road collider: not present in the current system.** Road mesh and colliders switch together with their chunk. Tested over 18 consecutive chunk advances, including reuse: no stray colliders and no missing meshes. The collider leak (#6) was a related real defect and is fixed.

**Drift road painting: unused and still defective.** Nothing references it, and it still blits a texture onto itself. It is isolated in `Assets/_Deprecated/DriftRoadPaint` for replacement in Phase 05.

## 4. Low-risk improvements

- Pool reduced from 20 to 10 chunks. The generator can never use more than 10, so behavior is unchanged. Together with fix 6, live objects fell from about 10,000 to 4,400.
- Sky textures compressed on Android: about 170-190 MB each in memory down to about 5 MB.
- Music streams; long ambient loops stay compressed in memory.
- Frame rate is set once for the whole app at 60. It was 120 in gameplay and the 30 fps Android default in the menu.
- Ground checks no longer allocate memory, and ignore trigger volumes.
- Product name set to "Cone Drift".

## 5. Files and systems modified

- **Scripts changed:** `CarController`, `CarHealth`, `CarGravity` (class renamed from `Car_Gravity`), `TouchInput`, `MoveAndRespawn`, `CarCamera`, `CameraMovement`, `AudioManager`, `ScoreCalculator`, `MapPoolManager`, `BlinkingEffect`
- **Script added:** `Scripts/Managers/AppBootstrap.cs`
- **Removed (Recycle Bin and git):** `CarRespawn.cs`, a second copy of the life system; `RoadPoolManager.prefab`, empty and unreferenced
- **Moved with GUIDs preserved:** loose scripts from `Assets/` and `Assets/Shop` into `Assets/Scripts`; the paint experiment into `_Deprecated`
- **Prefabs:** Car, Main Camera, five road chunks, Spline; new AudioManager
- **Scenes:** `Demo.unity`, `MainMenu.unity`, plus their new lighting data
- **Settings:** product name; Android import settings for two skies; load type for five audio clips
- **Changed by Unity's upgrade, not by hand:** URP assets and global settings, package versions, `ProjectVersion.txt`

Nothing has been committed.

### Decisions worth knowing

- **Off-road game over** is a small rule change. Set `offRoadGameOverDelay` to 0 on the car to turn it off.
- **Test scenes** use the same car and camera prefabs, so camera experiments in the two `Yankı` scenes now use the gameplay framing, and one button in `Map1-Test` no longer has a target.

## 6. Verification

**Verified in Play Mode**
- Both scenes run with zero errors: menu, game, crash, restart, back to menu.
- An identical scripted drive before and after: position, speed, heading and camera match closely until the car leaves the road, so the feel is preserved.
- Chunk recycling over 18 advances.
- Steering logic, including both thumbs and a restart while holding.
- Music starts and switches between scenes.

**Verified by tools**
- Editor compilation and Android player script compilation: no errors.
- Both build scenes: 0 missing scripts, 0 empty materials, 0 broken button events.

**Not verified**
- No APK was built, and nothing was run on a phone.
- Real multi-touch, device performance and memory.
- Sound balance: playback state was checked, but nobody has listened to it.
- The legacy test scenes were not opened after the changes.

## 7. Licensing concerns

This is an inventory, not legal advice.

### Needs action now

**The GitHub repository can be read by anyone without signing in, and it contains the raw third-party assets.** The car pack's own README forbids redistribution "in a form not used in the game", and Unity Asset Store content generally may not be shared as source files. Consider making the repository private.

### Used by the build

| Asset | License evidence in project | Status |
|---|---|---|
| Simple Japanese Car Pack (Polyeler) | README allows commercial use, forbids redistribution | OK for the game; repository is a problem. Models resemble real cars, so check trademark and design risk |
| LeanTween | MIT | OK, include the notice |
| Dreamteck Splines 3.0.6 | None for Splines (Utilities: Apache 2.0) | Paid asset; confirm someone on the team holds a license |
| **Game Music, Main Menu Music** | None | **Unknown, highest risk** |
| **Car Skid Sound Effect, SupraExhaust** | None | **Unknown, high risk** |
| car-engine-noise-321224, auto-shop-soundscape-68816 | None; names follow Pixabay's pattern | Confirm the source |
| kenney_city-kit-roads | None included; Kenney normally uses CC0 | Likely fine, confirm |
| SimplePoly City, BrokenVector road pack, Low Poly Simple Urban City, Polytope Studio, Stylized Texture Pack | None | Look like Asset Store packs; confirm |
| Skybox Cubemap Extended, Cinema Themes | None | Look like Asset Store packs; confirm |
| `Accepted/*` (BinaSet, Garage, Kullanilir1, simple-building, simple-low-poly sets), bus-stop, carlift, tire-rack, tool-chest, Train | None | Folder layout matches Sketchfab downloads, where licenses vary and some forbid commercial use or need credit |
| UI art (`UI/MainMenuNewUi`, `MainMenuOld`) | None | Confirm who made it |
| LiberationSans | SIL OFL | OK |

### Not used by the build

3D Bus by ajanhallinta (CC0), DOTween, living birds, Zacxophone Birds, the four snow and forest packs, other audio, and the 4K asphalt texture. Verify each before first use, or remove it. Note that living birds still ships in every build (see the roadmap, Phase 13).

No asset was removed or replaced for licensing reasons.

## 8. Remaining issues

The main ones; the full list is in SYSTEM_STATUS.md.

1. Double steering inversion, gravity applied twice, and grip that comes from untuned wheel colliders (Phase 02).
2. Chunk order repeats after 10 chunks; only 2 of 5 chunks are connected (Phase 03).
3. No obstacles, collectibles, pause, final score or saving (Phases 04 and 09).
4. The car outline behind objects does not appear on Android (Phase 05).
5. Two unconnected shop systems; the chosen car never reaches gameplay (Phase 07).
6. Settings toggles do nothing (Phase 10).

## 9. Recommendations for Phase 02

1. Commit the current state first, as a clean starting point.
2. Before tuning: fix the steering direction, apply gravity once, and make grip explicit. The wheel colliders carry the car, so do not simply remove them.
3. Turn on interpolation and rebuild the camera update.
4. Convert drift to real degrees with hysteresis; add a speed cap and speed-sensitive steering.
5. Add keyboard input for editor testing and put handling values in `CarData`.
6. Test on a real phone early.

## 10. Completion criteria

| Criterion | Met |
|---|---|
| Project thoroughly inspected | Yes; legacy test scenes only at file level |
| State of major systems documented | Yes |
| Critical compilation and initialization problems resolved | Yes |
| Scene and prefab references repaired | Yes for the build scenes and road chunks; not in legacy test scenes or third-party demos |
| Historical issues investigated | Yes |
| Main gameplay scene identified and stabilized | Yes |
| Functional gameplay preserved | Yes |
| Technical debt documented | Yes |
| Licensing concerns identified | Yes; answers needed from the owner |
| Ready for Phase 02 | Yes |

## Note for AI-assisted sessions

When more than one Unity Editor is open, the MCP bridge shares a single "active instance" between all sessions, and it can change at any time. Pass `unity_instance` on every call and check `Application.dataPath` before changing anything.
