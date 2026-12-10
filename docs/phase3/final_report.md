# ECHOHEART - Phase 3 Final Build Report

**SWE 402 Game Programming, KFUPM, Term 261**  
**Team:** Muhammad Jaddoua, Tariq Alothman and Jehad Alharbi  
**Instructor:** Dr. Omar Hammad  
**Report date:** 11 December 2026  
**Release:** [v1.0-final](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/tag/v1.0-final), tagged commit [`d2fa801`](https://github.com/Muhammad-Jaddoua/ECHO-HEART/commit/d2fa801460f579737e0acd24e3b511bf9663a2b0)  
**Production scene:** `Assets/_Project/Scenes/Echoheart_Final.unity`  
**Engine and pipeline:** Unity 6000.3.27f1, Universal Render Pipeline (URP)

Prepared against the [Phase 3 requirements and rubric](https://github.com/gamedevkfupm/swe402/blob/main/project/Phase3_Final_Build_Description.md).

## 1. Final build summary

### Playable experience

ECHOHEART is a single-player, third-person action adventure on one island. The player explores woodland, lakeside, snow and dungeon areas; inhales ordinary enemies to borrow **Sword**, **ICE** or **Fire**; and holds one power at a time. Capturing an enemy replaces the current power, while defeating it by attacking does not grant that power.

Four guardians can be challenged in any order. Each uses ranged shots, a ground slam and a telegraphed charge, followed by recovery windows. Defeating a guardian yields an Echo and adds one maximum-health point. The player starts with three hearts. The Stone Knight is weak to Sword, the Cinder Colossus to ICE, and the Frost Warden to Fire; the Celestial Sentinel has no elemental weakness.

The final objective is to bring the four Echoes to the lake gate and press **E** to place them. The completed gate wakes, sinks and opens a portal. Walking through the portal leads into a short gold-to-black tunnel and then the completion screen. A separate ending message rewards finding every relic.

New Game, pause/resume, death, retry and completion are integrated with movement, combat, roll and swimming. Retry restores the player through the session-flow system; a new game resets the run. All areas belong to one playable Unity scene.

### Release candidate and run instructions

| Delivery | Link or location | How to run |
|---|---|---|
| Windows 64-bit player | [Echoheart_Final_Windows.zip](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/download/v1.0-final/Echoheart_Final_Windows.zip) | Extract the entire ZIP and run `Echoheart.exe`. Keep its data folder and bundled libraries beside the executable. |
| Playable web build | [ECHOHEART on Unity Play](https://play.unity.com/en/games/64fa2851-1153-43fe-a79e-72d831277c83/echoheart) | Open the page, allow the initial download, and click inside the game to capture the mouse. |
| Web build archive | [Echoheart_Final_Web.zip](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/download/v1.0-final/Echoheart_Final_Web.zip) | Extract and serve through HTTP. Opening `index.html` directly through `file://` is insufficient. |
| Source and build instructions | [Repository README](../../README.md) | Use the pinned Unity version and Git LFS, then open `Echoheart_Final.unity`. |

To reproduce the released source:

```bash
git lfs install
git clone https://github.com/Muhammad-Jaddoua/ECHO-HEART
cd ECHO-HEART
git checkout v1.0-final
git lfs pull
```

Open the project in Unity **6000.3.27f1**, allow imports/restoration to finish, and open `Echoheart_Final.unity`. It is the only enabled scene in [Build Settings](../../ProjectSettings/EditorBuildSettings.asset). In **File > Build Profiles**, select Windows or Web and build into `Builds/`. Web uses the project's full-window template, Gzip and decompression fallback.

For a local web preview, serve the extracted web-build directory:

```bash
python -m http.server 8000
```

Visit `http://localhost:8000`. The web ZIP is approximately 59 MiB; loading time was not measured. Web builds hide Quit.

### Controls

| Input | Action |
|---|---|
| WASD / left stick | Camera-relative movement |
| Mouse / right stick | Orbit camera |
| Left Shift | Run |
| Space | Jump |
| Left Ctrl / gamepad B | Roll |
| Hold right mouse | Inhale an enemy and copy its power |
| Left mouse | Use the current power; hold for Fire |
| E | Interact with chests and place Echoes at the gate |
| M | Open or close the map |
| Esc | Pause, resume or go back in menus |

Swimming activates through the water system. Settings offer Music/SFX volume, reverting display previews, UI scale, contrast, reduced motion, hints, crosshair and map options. Developer mode starts off and adds inspection shortcuts for moods, powers, teleports, health, relics and the portal.

## 2. Gameplay, physics and AI integration

**Player and flow.** [PlayerMotor](../../Assets/_Project/Scripts/Player/PlayerMotor.cs) owns movement, while [PlayerAbilityHolder](../../Assets/_Project/Scripts/Player/PlayerAbilityHolder.cs) owns the single power slot. [SessionFlowV13](../../Assets/_Project/Scripts/World/Jehad/V1_3/SessionFlowV13.cs) coordinates state changes and retry transactions. This separation lets menus and presentation observe gameplay without becoming damage or progression owners.

**Collision and hit accounting.** [MeleeHitbox](../../Assets/_Project/Scripts/Combat/MeleeHitbox.cs) uses a timed volume, a reusable non-allocating overlap buffer and a per-swing target set. [Projectile](../../Assets/_Project/Scripts/Combat/Projectile.cs) sphere-casts its travelled segment to catch hits between frames. Explicit masks, teams and attack identifiers prevent self-hits and duplicate damage from the same attack.

**State-driven challenge.** Ordinary enemies share an [EnemyBrain](../../Assets/_Project/Scripts/AI/EnemyBrain.cs) with variant attack behaviour. [BossBrain](../../Assets/_Project/Scripts/AI/BossBrain.cs) uses `Idle`, `Telegraph`, `Attack`, `Recover` and `Defeated` states. It chooses slam, ranged shot or charge according to range and attack rules. A charge stops tracking the player partway through its warning so that a committed line can be dodged. Arena confinement stops pursuit and charges from carrying bosses outside their encounter spaces. Definitions hold tuning data, so the same implementation supports all four guardians.

**Progression.** [Merged3World](../../Assets/_Project/merged/Scripts/Merged3/Merged3World.cs) records one reward per guardian and delegates final activation to [Merged4Gate](../../Assets/_Project/merged/Scripts/Merged3/Merged4Gate.cs). The gate has explicit closed, waking, sinking, blinding and open stages, with guarded Echo placement and one completion path. This keeps rewards, presentation and completion from independently advancing the same objective twice.

## 3. Visual production pass

| Area of production | Final decision and purpose |
|---|---|
| Lighting and atmosphere | [AtmosphereDirector](../../Assets/_Project/Scripts/World/Atmosphere/AtmosphereDirector.cs) blends directional light, ambient color, fog, sky and mood parameters through spatial zones. Meadow, woodland, snow, grotto and guardian areas have distinct identities. The Knight mood reaches into the surrounding forest, while the woodland boundary was aligned with the actual trees. |
| Materials and shaders | [WorldStyle](../../Assets/_Project/Scripts/World/Atmosphere/WorldStyle.cs) applies a consistent painted treatment to environment materials from different asset packs. The custom [Painted shader](../../Assets/_Project/Materials/Atmosphere/Painted.shader) supplies the surface style with shadow and depth passes. [PaintedWater](../../Assets/_Project/Materials/Atmosphere/PaintedWater.shader) adds ripples, reflection/glitter and shore foam, with mood-dependent frozen or molten variations. |
| Combat VFX and readability | Element colors identify attacks and copied powers. Slam areas and charge lines communicate danger before damage. The final charge warning is translucent so it remains visible without covering the ground. Capture, hits, rewards and defeat have separate feedback. |
| Animation | [PlayerVisual](../../Assets/_Project/Scripts/Player/PlayerVisual.cs) selects locomotion, attack, inhale, hurt, defeat and roll presentation from gameplay state. Upper-body masking lets arms act while legs continue moving. Swimming combines movement-dependent body lean/lift with procedural strokes because the imported animation pack has no dedicated swim clip. Damage and attack timing remain gameplay-driven. |
| Camera | [PlayerCameraInput](../../Assets/_Project/Scripts/Player/PlayerCameraInput.cs) drives the Cinemachine orbit from the same input reader as movement, with separate mouse/stick handling and pause-aware cursor control. Respawn and teleport reset the camera behind the player rather than sweeping across the island. Scenic title framing and bounded game-feel effects add presentation without changing the control model. |
| Post-processing | A runtime URP volume uses neutral tonemapping, color adjustments, bloom and vignette. Parameters follow the current mood. The tunnel has its own black-fog mood so island atmosphere does not leak into the ending. The red low-health edge is restricted to the last heart. |
| HUD and usability | Heart-based health, power identification, relic/Echo progress, map, interaction prompts and a slim contextual boss bar expose the current state. Weakness appears inside the boss bar. Hints were shortened and moved into a small side panel; redundant bottom-of-screen information was removed. |

Regional snow and an ice atmosphere extend onto the approach to Frostveil. Solid bridge decks, adjusted scenery placement and the Ice relic puzzle were integrated through the later merged scenes. The final portal tunnel was shortened, capped and faded from gold to black to hide the edge of the world and make completion more deliberate.

Models, textures, sounds and generated/project-authored graphics are listed in [Asset Credits](../ASSET_CREDITS.md). The Echo Heart chamber artwork is identified there as generated imagery fitted to the team's heart outline. The credits still identify missing licence-text confirmation for the TomMusic and Leohpaz audio packs; this provenance gap remains documented rather than being described as fully cleared.

## 4. Audio production pass

**Music integration and mix.** [Merged3Music](../../Assets/_Project/merged/Scripts/Merged3/Merged3Music.cs) owns twelve music sources: eight area slots and four battle slots. [RegionWeights](../../Assets/_Project/merged/Scripts/Merged3/Merged3Rules.cs) computes spatial area contributions, and the music mixer eases toward those weights. Source gain uses the square root of each weight for an equal-power-style blend. A guardian encounter selects its battle slot; ambience is ducked during combat so warnings and attacks stay prominent. Pause and death reduce music level, while Music and SFX remain separately adjustable. External music ownership suppresses the legacy regional music layer to avoid two soundtrack systems playing together.

**Event-driven feedback.** Capture, attacks, hits, hurt, defeat, movement, pickups, chests and UI actions trigger distinct sounds. [WorldAudioV15](../../Assets/_Project/Scripts/Audio/Jehad/V1_5/WorldAudioV15.cs) reuses eight world-SFX voices and has dedicated held-action/ambient channels. Repeated footsteps sit below significant attack, warning and reward cues. Fire and inhale loops follow held actions and stop when their action/state ends.

**Spatial sound.** World effects use 3D sources with distance attenuation; the reusable world voices use a linear rolloff from 2 m to 32 m. Music is non-spatial. Water sound follows the nearest point on the water route, and mood ambience supports local identity. The lake gate adds placement sounds, a strengthening heartbeat, waking/sinking/opening cues and a spatial portal hum. The gate's source events are tied to its stages, and its reset path stops the hum for a new run.

Merged5 gate-audio checks covered cue ordering and hum reset. No final-build loudness measurement or listening capture is attached.

## 5. Performance and optimization report

### Target and recorded conditions

The [proposal-derived design target](../reference/game-design.md) is **60 FPS at 1920 x 1080**, corresponding to a **16.67 ms frame budget**. Final standalone compliance with that target has not been established.

The team recorded the following measurements on **Merged5 on 9 December 2026**, in Unity Editor Play mode, on an **Intel Core i7-14650HX, NVIDIA GeForce RTX 4060 Laptop GPU and 32 GB RAM**. Game-view resolution was **1453 x 734**, VSync was off, and each location was sampled once per frame for **8 seconds**. These values are carried forward from the [team's recorded report](https://github.com/Muhammad-Jaddoua/ECHO-HEART/blob/534f187ff1f3779886332eec1b33e2979eab5d0d/docs/phase3/final_report.md); they were not re-measured for this revision.

| Workload | Average frame (ms) | 99th percentile (ms) | Worst frame (ms) | GC collections |
|---|---:|---:|---:|---:|
| Start meadow | 24.8 | 29.9 | 42.3 | 1 |
| Amber forest | 24.0 | 30.2 | 45.7 | 1 |
| Knight arena fight | 21.7 | 29.3 | 39.4 | 1 |
| Fire dungeon fight | 21.0 | 27.7 | 35.6 | 1 |
| Ice cave fight | 22.0 | 26.5 | 29.2 | 0 |
| Lake gate | 23.9 | 32.3 | 43.0 | 0 |

These Editor averages correspond to approximately **40-48 FPS** and all exceed the 16.67 ms target budget. The 45.7 ms worst frame shows a spike; low collection counts do not establish zero allocation. Missing CPU/GPU timings, allocation call stacks, rendering counters and profiler screenshots prevent attribution to a dominant bottleneck. The short Editor samples do not verify final-player performance at 1080p.

### Optimization work and measured scope

| Pressure point | Implemented response | Evidence and limit |
|---|---|---|
| Dense scenery and repeated vegetation | Shared foliage meshes, spatial batches, cached matrices/frustum planes, visibility bounds and distant tree LODs. | [Performance notes](../jehad/PERFORMANCE.md). Intended to reduce duplicated geometry and off-screen work; no isolated native before/after timing was captured. |
| Repeated combat queries | Reusable buffers in melee overlap and projectile sweep queries; per-attack hit tracking. | Combat source linked in section 2. The query buffers avoid repeatedly allocating result arrays; their final-frame benefit is not separately measured. |
| Audio/VFX object growth | Eight reusable world-SFX voices and bounded feedback/sparkle systems. | Audio source and performance notes. This bounds those subsystems, not every sound or particle source in the game. |
| Repeated number formatting | Cached formatted strings when the displayed value is unchanged. | A recorded .NET 8 microbenchmark measured the actual count-text helper; results below. It does not measure Unity UI rebuilds or player frame time. |

**Measured isolated improvement.** The [V1.27 validation record](../jehad/versions/Jehad_V1.27.validation.json) contains 10,000 warmed unchanged-value calls for each formatter case:

| Formatter case | Previous expressions: allocated managed bytes | Cached helper: allocated managed bytes |
|---|---:|---:|
| Display counter | 1,680,000 | 0 |
| Pending counter | 400,000 | 0 |

This earlier component test demonstrates removed repeated string allocations. Construction, changed values and other UI work can still allocate; it is not a final-player benchmark.

**Remaining investigation.** [ProjectileAttack](../../Assets/_Project/Scripts/Combat/ProjectileAttack.cs) still instantiates shots and optional use VFX, so complete projectile pooling is not claimed. Profiling the released player should establish the dominant markers before comparing individual fixes.

### Final-build stability evidence

The team's 11 December record reports a Windows build completed in **59 s with 0 errors**, with **510 warnings attributed to packages**, and a WebGL build completed in **4 min 46 s with 0 errors**. The Windows player was then left running for **35 seconds**, at approximately **0.9 GB working set**, with no errors or exceptions reported in its log. This is a launch smoke test, not a sustained performance test or proof of a full end-to-end playthrough.

Changes after Merged5 were not re-profiled. Final-player captures, controlled native before/after results, final-browser FPS/loading measurements and raw build/runtime logs remain missing. Browser mouse capture was checked only in an embedded pane; a normal-browser demo check is still needed.

## 6. Bug triage and stability log

Priority uses **P1** for major gameplay/progression risks, **P2** for significant interaction or presentation problems, and **P3** for smaller readability issues. Verification is stated separately from implementation.

| Priority | Issue | Resolution | Recorded verification |
|---|---|---|---|
| P1 | Outside testers could not connect the heart-related goal to a visible objective in the world. | Added the lake gate, placeable Echoes and portal ending to make progress and the finish explicit. | Outside feedback and the resulting changes are recorded retrospectively in the latest team report. |
| P1 | Bosses could follow the player outside their arenas. | Added arena confinement for pursuit, charges and return movement. | Present in the final boss/world source and documented in the final integration history; no separate final-build capture is attached. |
| P1 | The Ice cave remained enterable/exitable during its encounter. | An icicle seal closes for the fight and releases after defeat/reset. | Merged5 scripted checks covered open-before, sealed-during, blocked passage and open-after behaviour. |
| P2 | Expanding woodland atmosphere changed the starting meadow's mood. | Resized the zone and compared the meadow against the earlier atmosphere reference. | Team integration check recorded in the earlier final report. |
| P2 | The Ice relic platform's shots hit an invisible obstacle. | Disabled a stale tree-trunk collider and raised the plate by 0.1 m. | Sphere sweeps reached all three targets; the repository owner subsequently confirmed the puzzle working in play. |
| P2 | The gate faced away from the bridge and an enemy occupied its approach. | Rotated the gate and moved the enemy to the far bridge approach. | Recorded scene-placement correction. |
| P2 | The ending tunnel was too long and exposed the world edge. | Shortened the walk, capped both ends, applied a tunnel-specific black-fog mood and refined the fade. | Included in the final scene; earlier gate/ending checks were run on Merged5. |
| P2 | Hints described behaviour the game did not provide. | Checked hints against implementation, shortened them and moved them into a compact side panel. | Original text preserved in the [hint backup](../plan/merged5-hints-backup.md). |
| P3 | Boss health UI and the bottom location line obscured play. | Used a slim boss bar with its weakness and removed redundant location text. | Recorded UI revision. |
| P3 | Charge warnings overpowered the ground underneath them. | Replaced the bright strip with a translucent aiming/locked warning. | Implemented in the final warning material/script. |
| P3 | The red low-health edge appeared too early. | Changed it to appear only on the last heart. | The latest team record confirms in play that it shows only on the last heart. |

Recorded Merged5 checks cover the gate/ending (**20**), Ice fight/seal (**6**), all four bosses' charges and the enlarged Fire room/extra enemies. These are earlier integration checks, not a fresh run of the final binaries.

**Outside playtesting.** External testers did play the game and report unclear goals, world problems and the sinking Ice puzzle platform. Their findings informed the gate/portal ending and world/puzzle fixes. This is retrospective feedback evidence: tester identities, session dates, counts and a structured session log were not preserved, so the original three-tester target cannot be verified from the record. The owner also reported a problem-free playthrough on 10 December.

**Carry-over and known limits:** final standalone profiling, formal playtest documentation, the video recording and audio licence-text confirmations remain open.

## 7. Final presentation package and repository cleanup

### Live demonstration plan

| Segment | What to show | Technical point |
|---|---|---|
| Opening | Launch the released player, New Game, movement and camera. | Reproducible build and clear controls. |
| Core loop | Inhale an enemy, replace a power, attack and collect a reward. | One-slot ability ownership and immediate feedback. |
| Encounter | Fight the Stone Knight; show weakness, slam/charge warnings, roll and recovery. | Shared boss FSM, hit response and readable VFX. |
| Production tour | Show woodland, Frostveil and water, with an area-music transition. Briefly show settings/map. | Lighting/material/audio integration, animation and usability. |
| Failure and ending | Demonstrate retry, then place four Echoes and enter the lake portal/tunnel. | Fail/win state flow and the guarded completion sequence. |

Normal gameplay is preferred. Any Developer-tab teleport or portal shortcut used for a compressed tour must be disclosed. No rehearsal record is attached.

### Fallback media and offline plan

**Fallback demo video URL:**
<!-- Paste the final-build recording URL on the line above before submission. Intentionally blank for the team's upcoming recording. -->

The recording is pending. It will follow the released build from title to ending, with controls and any shortcuts identified. The published Windows ZIP is the offline executable backup; the rubric still requires the separate recording.

### Release and repository state

- [v1.0-final](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/tag/v1.0-final) publishes both Windows and Web archives and identifies the released source snapshot.
- The [README](../../README.md) supplies the play link, controls, setup, build instructions and team roles. `Echoheart_Final` is the sole enabled build scene; earlier merged scenes remain for comparison rather than being included in the final scene list.
- [Asset Credits](../ASSET_CREDITS.md), the [contract-change log](../reference/contract-changes.md) and the [last polish plan](../plan/merged5-plan.md) retain the production trail and cut work.
- [Issues](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues), [pull requests](https://github.com/Muhammad-Jaddoua/ECHO-HEART/pulls) and commits retain the collaboration record. Earlier work used branches/PRs; final integration moved directly onto `main` by team decision, falling short of the course's teammate-reviewed PR policy.
- This report revision updates documentation. It does not replace the release archives, move the final tag or claim that missing captures were produced.

## 8. Team postmortem

**What worked.** Versioned checkpoints enabled comparison while retaining playable references. Shared contracts separated player, combat, UI and world ownership, and one data-driven charge implementation supported four guardians. Outside feedback exposed the unclear goal and prompted the gate/portal ending. Native checks caught concrete errors such as an atmosphere boundary affecting the start area. The final scene and published archives provide a clear delivery target.

**What failed.** Growth from one guardian and a small clearing to four encounters, more regions, swimming, roll, a map and a staged ending displaced standalone profiling, formal playtest records, recording and review. Source-only checks missed problems exposed by Unity compilation and gameplay. Direct integration on `main` reduced review discipline. Earlier scene copies also remained coupled when they referenced shared prefabs or scripts.

**What we would change.** Freeze content earlier; use native compile/play checks before polishing; profile the released player from the first complete loop; schedule outside testers and recording before the final week; and keep branch/PR review through release. Near-term work is a final-player 1080p profile on the declared hardware, a controlled optimization comparison guided by that capture, completion of the fallback recording, and closure of the remaining playtest/provenance records. Additional content comes after these delivery gaps.

## 9. Team contributions in Phase 3

The following preserves the [team's latest contribution record](https://github.com/Muhammad-Jaddoua/ECHO-HEART/blob/f26c19d4deca7cf09fd3176a1e12e3ebf544462e/docs/phase3/final_report.md#9-team-contributions-in-phase-3), extending the original milestone roles to reflect the final production work.

**Muhammad Jaddoua** led the Phase 3 polish and final-loop pass alongside combat, boss AI, health/damage and core contracts. His work covered the selected character/boss/weapon/dragon imports and animation, elemental attack effects, the painted look, area moods and boss themes, game feel, ground/snow transitions and Ice/Fire/woodland presentation. He selected/integrated music and sound, blended area music, and added gate/Echo/portal audio. Final-loop work included four independent guardians and weaknesses, Echo drops, the lake gate and tunnel ending, three starting hearts, the slim boss bar, compact hints, the cave seal, the larger Fire room and extra enemies. He also implemented the shared charge and warning, swimming/splashes/sprint, roll, gamepad interaction/map support, floating health hearts, anatomical Echo Heart, round minimap and relic counter. Release work included developer mode, the final scene, Windows/WebGL builds, web template, release, Unity Play page and documentation.

**Tariq Alothman** owned the player movement, camera, inhale, HUD and integration foundation. His late-phase contributions merged into the final scene included regional snow and its matching mood, solid bridge decks, the player slope fix, the Ice relic puzzle, the collect-all-relics developer shortcut and boss arena confinement.

**Jehad Alharbi** provided the level-layout, collectibles/secrets, menu/session-flow, audio and performance groundwork used by the final scene, documented in [the Jehad handoff](../jehad/README.md).

## 10. Course competency coverage

| Required competency | Demonstrated implementation or evidence |
|---|---|
| Core gameplay systems engineering | Camera-relative movement, inhale/copy, a single held power, interaction, retry and the gate-to-ending flow (sections 1-2). |
| Physics and collision systems | Layer/team masks, swept projectile hits, timed melee volumes and per-attack de-duplication (section 2). |
| AI behaviour design | Shared enemy logic and the boss Idle/Telegraph/Attack/Recover/Defeated FSM, range-based decisions and arena confinement (section 2). |
| Real-time graphics pipeline | URP, custom painted/water shaders, lighting, fog and spatial mood blending (section 3). |
| Technical art and polish | Layered animation, procedural swimming, elemental VFX, camera handling and post-processing (section 3). |
| Audio systems design | Spatial SFX, event/stage-driven cues, regional music weights, battle mixing and separate volume controls (section 4). |
| UI/UX feedback | Hearts, power/progress indicators, map, compact prompts, boss weakness and reverting display settings (sections 1 and 3). |
| Performance optimization and debugging | Editor measurements, the scoped allocation comparison, bounded subsystem strategies and severity-based fixes; final-player evidence remains incomplete (sections 5-6). |
| Production and collaboration practices | A tagged release, reproducible scene/build selection, named contributions and production records, with the late PR-workflow deviation stated explicitly (sections 7-9). |
