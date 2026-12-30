# Cone Drift: Development Roadmap

Last updated: 2026-12-30

The 14 phases are fixed. "Findings" lists what Phase 01 discovered that the phase must handle.

| # | Phase | Status |
|---|---|---|
| 1 | Project Audit & Recovery | Complete, see PHASE_01_REPORT.md |
| 2 | Driving & Drift Mechanics | **Next** |
| 3 | Endless World Generation | Not started |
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
- Remove the double steering inversion (controller sign and button types) in one change.
- Decide where grip comes from before tuning: today it is default `WheelCollider` friction that the controller never touches. Removing the colliders breaks the car.
- Apply gravity once; Rigidbody gravity and `CarGravity` currently add up.
- Turn on Rigidbody interpolation and move camera work out of `FixedUpdate`.
- Express drift in real degrees, with entry/exit hysteresis.
- Add a speed cap and speed-sensitive steering.
- Add editor keyboard controls so tuning does not need a phone.
- Move handling values into `CarData` so Phase 07 can reuse them.

**3. Endless World Generation**
- True random (weighted) chunk selection instead of a fixed 10-chunk cycle.
- Floating origin, spawn-ahead distance, consistent back blocking.
- Finish the three unconnected Japanese City chunks (sockets + `TrackChunk`).
- Bake road meshes and colliders so reuse does not rebuild them.
- Close the road-edge gaps, or make leaving the road intentional.

**4. Core Gameplay Loop**
- Game states: ready, running, paused, over.
- Show the final and best score on the game-over panel.
- Real obstacles, cones and collectibles, replacing `ConeScript` and `GameManager`.
- A consistent rule for what counts as a crash.

**5. Juiciness & Game Feel**
- *Visual Juice:* replacement for drift road painting; smoke, trails, sparks, cone hits.
- *Camera & Physical Feedback:* shake, speed response, haptics; make the car readable behind objects on Android.
- *Audio Juice:* mixer, crash, UI and combo sounds, music balance.

**6. Power-ups & Combos**: no existing code.

**7. Vehicles & Customization**
- Merge the two shop implementations. Pass the selected car into gameplay.
- Check the real-car likeness of the current models before relying on them (see licensing).

**8. Environments & Art Direction**
- Snow art is imported but unused; night and snow level folders are empty. Night and day skies exist.

**9. Progression & Economy**
- Start with a save system; none exists.

**10. UI/UX & Onboarding**
- Connect the settings toggles, add safe-area support, and rework the control overlay.

**11. Retention & Social Systems**, **12. Monetization**: no existing code.

**13. Optimization & Quality Assurance**
- `living birds/resources` is a Unity Resources folder, so about 42 MB of source assets ship in every build although nothing uses them. Move it out first; it is the cheapest win.
- Medium quality (Android) uses a 250 m shadow distance with a single 1024 shadow map: costly and blurry.
- Remove unused packages: Post Processing v2, Visual Scripting, Multiplayer Center, Timeline, Cinemachine if still unused.
- About 510 MB of the 588 MB in `Assets` is not used by the build scenes.
- `CarOutlineOcclusion` does 15 raycasts and allocates every frame.
- Review bloom, chromatic aberration and color lookup costs on low-end phones.

**14. Google Play Release**
- Final application ID and company name, signing key, app icons (none assigned), App Bundle output (off), target API level, privacy policy.
- Resolve every open licensing item.
