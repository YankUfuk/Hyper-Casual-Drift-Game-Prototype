# Cone Drift: Development Roadmap

Last updated: 2026-12-30

The 14 phases are fixed. "Findings" lists what earlier phases discovered that the phase must handle.

| # | Phase | Status |
|---|---|---|
| 1 | Project Audit & Recovery | Complete, see PHASE_01_REPORT.md |
| 2 | Driving & Drift Mechanics | Complete in the editor, phone playtest open, see PHASE_02_REPORT.md |
| 3 | Endless World Generation | **Next** |
| 4 | Core Gameplay Loop | Not started |
| 5 | Juiciness & Game Feel | Not started |
| 6 | Power-ups & Combos | Not started |
| 7 | Vehicles & Customization | Not started |
| 8 | Environments & Art Direction | Not started |
| 9 | Progression & Economy | Not started |
| 10 | UI/UX & Onboarding | Not started |
| 11 | Retention & Social Systems | Not started |
| 12 | Monetization | Not started |
| 13 | Optimization & Quality Assurance | Not started |
| 14 | Google Play Release | Not started |

## Findings by phase

**2. Driving & Drift Mechanics**
- Done: all Phase 01 findings for this phase are resolved.
- Open: playtest on a phone, then adjust `DefaultHandling.asset`, the `DriveInput` object and the camera values.

**3. Endless World Generation**
- Build chunks for the new handling: 14 m wide road, corner radius of 15 m or more, a straight between opposite corners. The current hairpins (9-17 m) are the hardest part of the drive.
- Each chunk needs a spline through the middle of the asphalt and a correct `TrackChunk.drivableHalfWidth`. Curb, assistance and camera depend on it.
- Weighted random chunk selection instead of a fixed 10-chunk cycle, with difficulty rising over distance.
- Floating origin and spawn-ahead distance. A floating origin must also shift `ChaseCamera` and the tire marks. Back blockers may be obsolete: steering now resists driving against the road.
- Finish the three unconnected Japanese City chunks (sockets + `TrackChunk`).
- Bake road meshes and colliders so reuse does not rebuild them.
- Give the "Second Part" chunk visible barriers; the curb works there, but only the painted line shows it.

**4. Core Gameplay Loop**
- Game states: ready, running, paused, over.
- Show the final and best score on the game-over panel.
- Real obstacles, cones and collectibles, replacing `ConeScript` and `GameManager`.
- Crash rule exists (impact strength in `VehicleHandling`, `Crashable` tag); decide on lives, shields and near misses on top of it.
- Rebalance the score: it grows quadratically, about 14,000 points in 20 s of driving.

**5. Juiciness & Game Feel**
- *Visual Juice:* final smoke, tire marks and sparks on top of `DriftEffects`; cone hits; replacement for drift road painting. The strong color fringing at the screen edges hurts readability.
- *Camera & Physical Feedback:* build on `ChaseCamera` impulses; haptics; make the car readable behind objects on Android.
- *Audio Juice:* mixer, crash, UI and combo sounds, music balance.

**6. Power-ups & Combos**: no existing code.

**7. Vehicles & Customization**
- Merge the two shop implementations. Pass the selected car into gameplay with `CarController.SetHandling(carData.handling)`.
- Check the real-car likeness of the current models before relying on them (see licensing).

**8. Environments & Art Direction**
- Snow art is imported but unused; night and snow level folders are empty. Night and day skies exist.

**9. Progression & Economy**
- Start with a save system; none exists.

**10. UI/UX & Onboarding**
- Connect the settings toggles, add safe-area support, offer steering mode and sensitivity as settings.

**11. Retention & Social Systems**, **12. Monetization**: no existing code.

**13. Optimization & Quality Assurance**
- `living birds/resources` is a Unity Resources folder, so about 42 MB of source assets ship in every build although nothing uses them. Move it out first; it is the cheapest win.
- Medium quality (Android) uses a 250 m shadow distance with a single 1024 shadow map: costly and blurry.
- Remove unused packages: Post Processing v2, Visual Scripting, Multiplayer Center, Timeline, Cinemachine if still unused.
- About 510 MB of the 588 MB in `Assets` is not used by the build scenes.
- `CarOutlineOcclusion` does 15 raycasts ten times per second for an effect Android does not show.
- Profile Phase 02 on a real phone: smoke overdraw, chunk reuse spikes.
- Review bloom, chromatic aberration and color lookup costs on low-end phones.

**14. Google Play Release**
- Final application ID and company name, signing key, app icons (none assigned), App Bundle output (off), target API level, privacy policy.
- Resolve every open licensing item.
