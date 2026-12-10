# ECHOHEART - Phase 3 Final Build Report

**SWE 402 Game Programming, KFUPM, Term 261**  
**Team:** Muhammad Jaddoua, Tariq Alothman and Jehad Alharbi  
**Instructor:** Dr. Omar Hammad  
**Report date:** 11 December 2026  
**Release:** [v1.0-final](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/tag/v1.0-final), published 9 December 2026, tagged commit [`d2fa801`](https://github.com/Muhammad-Jaddoua/ECHO-HEART/commit/d2fa801460f579737e0acd24e3b511bf9663a2b0)  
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
| Playable web build (uploaded from the `v1.0-final` web build, so it predates the banner fix) | [ECHOHEART on Unity Play](https://play.unity.com/en/games/64fa2851-1153-43fe-a79e-72d831277c83/echoheart) | Open the page, allow the initial download, and click inside the game to capture the mouse. |
| Web build archive | [Echoheart_Final_Web.zip](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/download/v1.0-final/Echoheart_Final_Web.zip) | Extract and serve through HTTP. Opening `index.html` directly through `file://` is insufficient. |
| Source and build instructions | [Repository README](../../README.md) | Use the pinned Unity version and Git LFS, then open `Echoheart_Final.unity`. |

**Release versus `main`.** After the `v1.0-final` builds were published, one performance fix (the cloth-banner garbage fix in section 5) was committed to `main`. The Windows and web archives above were **not rebuilt** with it, deliberately: the fix reuses a buffer and keeps the same vertex animation maths, so no gameplay or visual change is intended (the banners were not re-inspected in game; the capture runs ended with no exceptions), and the released source, measured as a Development Build of commit `d2fa801` plus the profiling recorder (section 5), already meets the 60 FPS target in every measured area, so the archives cover what is needed to evaluate the game. The updated source's performance was measured in a standalone build made for profiling (section 5): allocation per frame fell from about 25 KB to about 4 KB, and average frame time stayed at 3.9 to 6.6 ms. Anyone who builds from `main` gets that version; the release assets remain the pre-fix snapshot.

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

**In-game stills.** Frames from the [5 min 33 s demo recording](../media/echoheart-demo.mp4) of the final build show the result of the pass (full-size files are in [docs/media/shots](../media/shots/)):

| | | |
|---|---|---|
| ![Start meadow](../media/shots/meadow.jpg)<br>Start meadow | ![Stone Knight arena](../media/shots/stone-knight.jpg)<br>Stone Knight arena, weakness in the boss bar | ![Frost Warden](../media/shots/frost-warden.jpg)<br>Frost Warden in the ice cave |
| ![Snow approach](../media/shots/snow.jpg)<br>Snowy approach with Ice relic puzzle | ![Cinder Colossus](../media/shots/cinder-colossus.jpg)<br>Cinder Colossus, molten mood | ![Celestial Sentinel](../media/shots/celestial-sentinel.jpg)<br>Celestial Sentinel clearing |
| ![Lake gate](../media/shots/lake-gate.jpg)<br>Lake gate with the four Echoes | ![Completion screen](../media/shots/completion.jpg)<br>Completion screen after the tunnel | |

Regional snow and an ice atmosphere extend onto the approach to Frostveil. Solid bridge decks, adjusted scenery placement and the Ice relic puzzle were integrated through the later merged scenes. The final portal tunnel was shortened, capped and faded from gold to black to hide the edge of the world and make completion more deliberate.

Models, textures, sounds and generated/project-authored graphics are listed in [Asset Credits](../ASSET_CREDITS.md). The Echo Heart chamber artwork is identified there as generated imagery fitted to the team's heart outline. The credits still identify missing licence-text confirmation for the TomMusic and Leohpaz audio packs; this provenance gap remains documented rather than being described as fully cleared.

## 4. Audio production pass

**Music integration and mix.** [Merged3Music](../../Assets/_Project/merged/Scripts/Merged3/Merged3Music.cs) owns twelve music sources: eight area slots and four battle slots. [RegionWeights](../../Assets/_Project/merged/Scripts/Merged3/Merged3Rules.cs) computes spatial area contributions, and the music mixer eases toward those weights. Source gain uses the square root of each weight for an equal-power-style blend. A guardian encounter selects its battle slot; ambience is ducked during combat so warnings and attacks stay prominent. Pause and death reduce music level, while Music and SFX remain separately adjustable. External music ownership suppresses the legacy regional music layer to avoid two soundtrack systems playing together.

**Event-driven feedback.** Capture, attacks, hits, hurt, defeat, movement, pickups, chests and UI actions trigger distinct sounds. [WorldAudioV15](../../Assets/_Project/Scripts/Audio/Jehad/V1_5/WorldAudioV15.cs) reuses eight world-SFX voices and has dedicated held-action/ambient channels. Repeated footsteps sit below significant attack, warning and reward cues. Fire and inhale loops follow held actions and stop when their action/state ends.

**Spatial sound.** World effects use 3D sources with distance attenuation; the reusable world voices use a linear rolloff from 2 m to 32 m. Music is non-spatial. Water sound follows the nearest point on the water route, and mood ambience supports local identity. The lake gate adds placement sounds, a strengthening heartbeat, waking/sinking/opening cues and a spatial portal hum. The gate's source events are tied to its stages, and its reset path stops the hum for a new run.

Merged5 gate-audio checks covered cue ordering and hum reset. No final-build loudness measurement or listening capture is attached.

## 5. Performance and optimization report

### Target and recorded conditions

The [proposal-derived design target](../reference/game-design.md) is **60 FPS at 1920 x 1080**, corresponding to a **16.67 ms frame budget**. Final standalone compliance was measured on 11 December 2026 and is reported first, below.

### Final standalone profile (11 December 2026)

Raw data, charts and the method are in [docs/phase3/perf](perf/README.md).

**Setup.** A Windows Development Build of `Echoheart_Final` (the released scene, with the same game code as the release `d2fa801` plus the profiling recorder; the release archives themselves are not instrumented) on an Intel Core i7-14650HX, NVIDIA GeForce RTX 4060 Laptop GPU (Direct3D 12) and 32 GB RAM, **1920 x 1080 windowed**, quality level "PC" with VSync off. A command-line recorder in the player started a new game, switched on developer mode with god mode, teleported to six spots and held the player there (no scripted combat; the arena and cave rows are therefore the cost of each area with whatever enemies are active, not a measured fight sequence). After 6 s of settling at each spot it sampled **every frame for 10 s** per spot (about 11,000 frames per run). It read frame time, CPU and GPU frame time, draw calls, SetPass calls, triangles and GC activity from the player itself.

**Result for the released scene before the fix (run 1, Development Build).**

| Spot | Avg frame ms (fps) | p99 ms | Worst ms | 1% low fps | Frames over 16.7 ms | CPU ms | GPU ms | Draw calls | SetPass |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Start meadow | 7.2 (138) | 15.8 | 57.6 | 63 | 0.9% | 7.2 | 3.3 | 1905 | 206 |
| Amber forest | 6.1 (164) | 8.4 | 11.1 | 119 | 0.0% | 6.1 | 3.1 | 1725 | 175 |
| Knight arena | 4.5 (220) | 8.2 | 10.5 | 122 | 0.0% | 4.5 | 1.9 | 451 | 104 |
| Fire dungeon | 4.2 (235) | 8.2 | 10.2 | 122 | 0.0% | 4.2 | 2.3 | 313 | 89 |
| Ice cave | 6.2 (162) | 11.2 | 26.3 | 89 | 0.2% | 6.2 | 2.7 | 1827 | 156 |
| Lake gate | 5.9 (168) | 10.0 | 34.9 | 100 | 0.3% | 5.9 | 3.1 | 1329 | 131 |

A second run with the same settings agreed within about 0.5 ms on every average (`frames_run2_repeat.csv`). Worst frames were not reproducible between runs: the repeat run had 34.1 ms in the meadow (57.6 ms in run 1) and a single 64.3 ms frame in the Knight arena that run 1 did not show; the after-fix run's worst frame was 25.8 ms in the meadow.

![Frame time per spot](perf/frametime.png)

- **Target.** The 60 FPS / 16.67 ms budget at 1080p is met at every measured spot: averages are 4.2 to 7.2 ms (138 to 235 FPS), the 99th percentile is at most 15.8 ms, and at most 0.9% of frames exceed the budget. The earlier Editor Play-mode figures (40 to 48 FPS) are much slower than the player; the Editor adds overhead of its own, which was not separately measured.
- **Spikes.** The worst frames are isolated: 57.6 ms in the start meadow (two spikes inside 10 s), 34.9 ms at the lake gate and 26.3 ms in the ice cave. They moved between runs (see above), were not attributed to a cause, and are the remaining stability risk.
- **Bottleneck.** The game is **CPU-bound**: CPU frame time equals frame time and the GPU needs only 1.9 to 3.3 ms. Frame time follows draw calls: the meadow, amber forest and ice cave submit about 1,700 to 1,900 draw calls and cost 6 to 7 ms, the arenas about 300 to 450 and cost 4 to 4.5 ms. No draw-call fix was attempted because the 60 FPS target was already met with margin; reducing the 1,700 to 1,900 draw calls in the meadow, forest and ice cave is the next optimisation. Dense scenery is therefore the main cost, which the foliage batching and LODs listed below are aimed at. The ablation corroborates this (single 6 s samples in the meadow, [ablation.md](perf/ablation.md)): switching the whole World group off cut the frame from 6.70 to 4.07 ms and Foliage alone to 5.45 ms, whereas AI, Audio and Combat changed it by 0.2 ms or less, UI by about 0.7 ms and the Merged3 group (minimap, hearts, music, menus) by about 0.8 ms. Differences under about 0.5 ms are within the run-to-run spread, and each ablation sample is a single 6 s run, so only the World and Foliage results are read as meaningful.

![CPU and GPU time per spot](perf/cpu_gpu.png)

**Limits of this evidence.** One machine; the Unity Editor was open and idle; god mode was on and no combat was scripted, so a fight-loaded frame budget was not measured; Development Build overhead is included; the standalone numbers come from in-player counters and charts, and the only Profiler-window capture is the Editor Play-mode screenshot below; the WebGL build was not measured.

**Superseded Editor measurements (history only, not the final result).** The earlier Editor-only measurements below, recorded on **Merged5 on 9 December 2026**, are kept for history and are superseded by the standalone profile. The team recorded them, in Unity Editor Play mode, on an **Intel Core i7-14650HX, NVIDIA GeForce RTX 4060 Laptop GPU and 32 GB RAM**. Game-view resolution was **1453 x 734**, VSync was off, and each location was sampled once per frame for **8 seconds**. These values are carried forward from the [team's recorded report](https://github.com/Muhammad-Jaddoua/ECHO-HEART/blob/534f187ff1f3779886332eec1b33e2979eab5d0d/docs/phase3/final_report.md); they were not re-measured for this revision.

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
| Per-frame garbage from cloth banners | `ThemeScatter` reuses one vertex buffer per banner instead of cloning the mesh vertices every frame (see the measured fix below). | Measured in the standalone build: about 25 KB to about 4 KB allocated per frame. |
| Repeated number formatting | Cached formatted strings when the displayed value is unchanged. | A recorded .NET 8 microbenchmark measured the actual count-text helper; results below. It does not measure Unity UI rebuilds or player frame time. |

**Measured isolated improvement.** The [V1.27 validation record](../jehad/versions/Jehad_V1.27.validation.json) contains 10,000 warmed unchanged-value calls for each formatter case:

| Formatter case | Previous expressions: allocated managed bytes | Cached helper: allocated managed bytes |
|---|---:|---:|
| Display counter | 1,680,000 | 0 |
| Pending counter | 400,000 | 0 |

This earlier component test demonstrates removed repeated string allocations. Construction, changed values and other UI work can still allocate; it is not a final-player benchmark.

**Measured fix: per-frame garbage (standalone build).** Every spot allocated a flat **about 25 KB per frame** (3 to 6 MB/s) and triggered **28 to 47 garbage collections per 10 s**, regardless of scene content. To find the source, the recorder switched whole groups of behaviours off at runtime and re-measured ([ablation.md](perf/ablation.md)): turning off the World group removed the garbage, narrowing it to the snow/theme scripts, and reading their per-frame code showed that `ThemeScatter.Update` cloned the vertex array of every cloth banner and re-assigned the mesh each frame, in all four theme areas whether or not they were visible. The fix keeps one reusable buffer per banner and uses `Mesh.SetVertices`.

![Allocation per frame before and after](perf/alloc_before_after.png)

| Spot | Alloc KB/frame before to after | GC collections per 10 s before to after | Avg frame ms before to after | p99 ms before to after |
|---|---|---|---|---|
| Start meadow | 24.9 to 4.3 | 28 to 5 | 7.2 to 6.6 | 15.8 to 9.3 |
| Amber forest | 24.8 to 3.9 | 33 to 6 | 6.1 to 6.0 | 8.4 to 8.4 |
| Knight arena | 24.8 to 4.1 | 44 to 9 | 4.5 to 4.2 | 8.2 to 8.0 |
| Fire dungeon | 25.9 to 4.6 | 47 to 10 | 4.2 to 3.9 | 8.2 to 8.2 |
| Ice cave | 25.0 to 4.1 | 32 to 7 | 6.2 to 5.7 | 11.2 to 10.1 |
| Lake gate | 24.2 to 4.0 | 33 to 6 | 5.9 to 5.3 | 10.0 to 7.4 |

Allocation fell by about 83% and collections by about 80%, with 0.1 to 0.6 ms off the average frame. The remaining 4 KB per frame includes the recorder's own CSV formatting, so it is an upper bound for the game. **Performance of the updated version (`main`).** After the fix, every measured spot averages 3.9 to 6.6 ms (about 150 to 255 FPS), with a 99th percentile of at most 10.1 ms and allocation of about 4 KB per frame, so the updated source is at least as fast as the release in every area and its worst-case meadow p99 improved from 15.8 to 9.3 ms. **The fix is committed on `main` after the release and the published `v1.0-final` Windows and web archives were not rebuilt:** they still contain the old behaviour (about 25 KB per frame). This is acceptable for evaluation because the fix is not intended to change gameplay or visuals, and the released source, measured as a Development Build in the "before the fix" table above, already meets the 60 FPS target everywhere (the archives themselves are not instrumented, so their frame times were not measured directly). The same ablation also showed that the minimap, hearts, audio, AI, combat and atmosphere code allocate negligibly per frame.

**Profiler-window capture (Editor Play mode).** The Unity Profiler recorded 5,075 frames of Editor Play mode on the same machine:

![Unity Profiler in Editor Play mode](../media/profiler/editor-profiler-playmode.png)

Reading it: in the CPU Usage module the frame time sits mostly below the 16 ms (60 FPS) line, rendering and scripts dominate, and the red markers in the Highlights bar and the occasional taller bars are the isolated spikes (a few cross the 33 ms line). The Rendering module shows steady batch, SetPass and triangle counts, and the Memory module's *GC Allocated In Frame* trace shows recurring allocation spikes; the capture does not say which code allocates them and the project revision it ran was not recorded, so it is not used to claim anything about the fix. The Hierarchy at the bottom shows the last recorded frame, which is an Editor idle frame (0.34 ms), so it is not a gameplay frame. The Editor adds its own overhead, so this capture shows the Profiler views and the spike pattern; the standalone tables above are the performance figures of record.

**Remaining investigation.** [ProjectileAttack](../../Assets/_Project/Scripts/Combat/ProjectileAttack.cs) still instantiates shots and optional use VFX, so complete projectile pooling is not claimed. The ablation found combat code allocating negligibly in the sampled spots, but a combat-loaded capture, a Profiler capture of the built player and a browser (WebGL) measurement are open items ([#44](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues/44)).

### Final-build stability evidence

The build record for the release archives (built 9 December 2026 from `d2fa801`) reports a Windows build completed in **59 s with 0 errors**, with **510 warnings attributed to packages**, and a WebGL build completed in **4 min 46 s with 0 errors**. The Windows player was then left running for **35 seconds**, at approximately **0.9 GB working set**, with no errors or exceptions reported in its log. This is a launch smoke test, not a sustained performance test. End-to-end completion is evidenced separately by the 5 min 33 s demo recording (section 7), which uses Developer-tab shortcuts to compress the tour, and by the owner's problem-free playthrough on 10 December (section 6); neither is a formal test log.

The standalone profile above fills the earlier gap in final-player captures and supplies a controlled before/after result. Final-browser FPS and loading measurements are still missing, and a raw build log is not attached. Browser mouse capture was checked only in an embedded pane; a normal-browser demo check is still needed.

## 6. Bug triage and stability log

Priority uses **P1** for major gameplay/progression risks, **P2** for significant interaction or presentation problems, and **P3** for smaller readability issues. Verification is stated separately from implementation.

| ID | Priority | Issue | Resolution | Recorded verification | Status |
|---|---|---|---|---|---|
| B-01 | P1 | Outside testers could not connect the heart-related goal to a visible objective in the world. | Added the lake gate, placeable Echoes and portal ending to make progress and the finish explicit. | Outside feedback and the resulting changes are recorded retrospectively in the latest team report. | Fixed in the final build |
| B-02 | P1 | Bosses could follow the player outside their arenas. | Added arena confinement for pursuit, charges and return movement. | Present in the final boss/world source and documented in the final integration history; no separate final-build capture is attached. | Fixed in the final build |
| B-03 | P1 | The Ice cave remained enterable/exitable during its encounter. | An icicle seal closes for the fight and releases after defeat/reset. | Merged5 scripted checks covered open-before, sealed-during, blocked passage and open-after behaviour. | Fixed in the final build |
| B-04 | P2 | Expanding woodland atmosphere changed the starting meadow's mood. | Resized the zone and compared the meadow against the earlier atmosphere reference. | Team integration check recorded in the earlier final report. | Fixed in the final build |
| B-05 | P2 | The Ice relic platform's shots hit an invisible obstacle. | Disabled a stale tree-trunk collider and raised the plate by 0.1 m. | Sphere sweeps reached all three targets; the repository owner subsequently confirmed the puzzle working in play. | Fixed in the final build |
| B-06 | P2 | The gate faced away from the bridge and an enemy occupied its approach. | Rotated the gate and moved the enemy to the far bridge approach. | Recorded scene-placement correction. | Fixed in the final build |
| B-07 | P2 | The ending tunnel was too long and exposed the world edge. | Shortened the walk, capped both ends, applied a tunnel-specific black-fog mood and refined the fade. | Included in the final scene; earlier gate/ending checks were run on Merged5. | Fixed in the final build |
| B-08 | P2 | Hints described behaviour the game did not provide. | Checked hints against implementation, shortened them and moved them into a compact side panel. | Original text preserved in the [hint backup](../plan/merged5-hints-backup.md). | Fixed in the final build |
| B-09 | P3 | Boss health UI and the bottom location line obscured play. | Used a slim boss bar with its weakness and removed redundant location text. | Recorded UI revision. | Fixed in the final build |
| B-10 | P3 | Charge warnings overpowered the ground underneath them. | Replaced the bright strip with a translucent aiming/locked warning. | Implemented in the final warning material/script. | Fixed in the final build |
| B-11 | P3 | The red low-health edge appeared too early. | Changed it to appear only on the last heart. | The latest team record confirms in play that it shows only on the last heart. | Fixed in the final build |
| B-12 | P2 | Constant per-frame garbage (about 25 KB per frame, 28 to 47 garbage collections per 10 s) in every area. | Cloth banners in `ThemeScatter` no longer clone their vertex arrays every frame; one buffer is reused. | Standalone before/after capture: about 4 KB per frame and 5 to 10 collections per 10 s afterwards. Committed after the release, so the published archives do not include it (section 5). | Fixed on `main`; not in the release archives |

Recorded Merged5 checks cover the gate/ending (**20**), Ice fight/seal (**6**), all four bosses' charges and the enlarged Fire room/extra enemies. These counts are claims carried from the team's earlier report. Their log files are not in the repository, so they are reported as unverified history, not as evidence for the final binaries.

**Outside playtesting.** External testers did play the game and report unclear goals, world problems and the sinking Ice puzzle platform. Their findings informed the gate/portal ending and world/puzzle fixes. This is retrospective feedback evidence: tester identities, session dates, counts and a structured session log were not preserved, so the original three-tester target cannot be verified from the record. The owner also reported a problem-free playthrough on 10 December.

**Open and known issues.** Each is tracked on the [issue board](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues) under milestone *M3 - Final Build*.

| ID | Priority | Open item | Tracking |
|---|---|---|---|
| K-01 | P2 | Isolated frame spikes of 26 to 64 ms in standalone runs, not attributed to a cause. | Section 5 |
| K-02 | P2 | WebGL/browser FPS and load time, mouse capture in a normal browser, a combat-loaded profile and a Profiler capture of the built player were not measured (one Editor Play-mode Profiler capture is in section 5). | [#44](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues/44) |
| K-03 | P3 | Release archives predate the cloth-banner garbage fix on `main`; the banners were not re-inspected visually in game after it. | [#43](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues/43) |
| K-04 | P3 | `ProjectileAttack` still instantiates shots (no pooling). | Section 5 |
| K-05 | P3 | Licence text for the TomMusic and Leohpaz audio packs is unconfirmed. | [#45](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues/45) |
| K-06 | P3 | No structured playtest log (testers played; findings were fixed in B-01 and B-05). | [#21](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues/21) |

## 7. Final presentation package and repository cleanup

### Live demonstration plan

| Segment | What to show | Technical point |
|---|---|---|
| Opening | Launch the released player, New Game, movement and camera. | Reproducible build and clear controls. |
| Core loop | Inhale an enemy, replace a power, attack and collect a reward. | One-slot ability ownership and immediate feedback. |
| Encounter | Fight the Stone Knight; show weakness, slam/charge warnings, roll and recovery. | Shared boss FSM, hit response and readable VFX. |
| Production tour | Show woodland, Frostveil and water, with an area-music transition. Briefly show settings/map. | Lighting/material/audio integration, animation and usability. |
| Failure and ending | Demonstrate retry, then place four Echoes and enter the lake portal/tunnel. | Fail/win state flow and the guarded completion sequence. |

Normal gameplay is preferred. Any Developer-tab teleport or portal shortcut used for a compressed tour must be disclosed. A timed rehearsal was not recorded; the 5 min 33 s fallback video below is the recorded end-to-end run.

### Fallback media and offline plan

**Fallback demo video URL:** <https://github.com/Muhammad-Jaddoua/ECHO-HEART/blob/main/docs/media/echoheart-demo.mp4>

The recording (5 min 33 s, re-encoded to 1080p, 76 MB) is a playthrough of the final build, committed at `docs/media/echoheart-demo.mp4`. It is stored with Git LFS, so the GitHub link above plays it in the browser, while a clone needs `git lfs pull`. It uses the Developer settings tab (visible at 0:35) to compress the tour, which the demo plan above requires us to disclose. The published Windows ZIP remains the offline executable backup, and the release page lists both archives.

### Release and repository state

- [v1.0-final](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/tag/v1.0-final) publishes both Windows and Web archives and identifies the released source snapshot.
- The [README](../../README.md) supplies the play link, controls, setup, build instructions and team roles. `Echoheart_Final` is the sole enabled build scene; earlier merged scenes remain for comparison rather than being included in the final scene list.
- [Asset Credits](../ASSET_CREDITS.md), the [contract-change log](../reference/contract-changes.md) and the [last polish plan](../plan/merged5-plan.md) retain the production trail and cut work.
- [Issues](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues), [pull requests](https://github.com/Muhammad-Jaddoua/ECHO-HEART/pulls) and commits retain the collaboration record. On 11 December 2026 the delivered Phase 2 issues were closed (the playtest issue #21 stays open and was moved to M3 because no formal log exists), milestone *M3 - Final Build* was created, and Phase 3 work was recorded as issues [#39 to #42](https://github.com/Muhammad-Jaddoua/ECHO-HEART/issues?q=is%3Aissue+milestone%3A%22M3+-+Final+Build+%28Dec+10%29%22) with the open items above. Those four issues are retroactive records (the work was done directly on `main`) and say so; pull request [#33](https://github.com/Muhammad-Jaddoua/ECHO-HEART/pull/33) (TextMesh Pro import) is still open. Earlier work used branches/PRs; final integration moved directly onto `main` by team decision, falling short of the course's teammate-reviewed PR policy.
- This report revision updates documentation. It does not replace the release archives, move the final tag or claim that missing captures were produced.

## 8. Team postmortem

**What worked.** Versioned checkpoints enabled comparison while retaining playable references. Shared contracts separated player, combat, UI and world ownership, and one data-driven charge implementation supported four guardians. Outside feedback exposed the unclear goal and prompted the gate/portal ending. Checks run inside Unity (compilation, scripted scene checks and play tests) caught concrete errors such as an atmosphere boundary affecting the start area. The final scene and published archives provide a clear delivery target.

**What failed.** Growth from one guardian and a small clearing to four encounters, more regions, swimming, roll, a map and a staged ending displaced standalone profiling, formal playtest records, recording and review. Source-only checks missed problems exposed by Unity compilation and gameplay. Direct integration on `main` reduced review discipline. Earlier scene copies also remained coupled when they referenced shared prefabs or scripts.

**What we would change.** Freeze content earlier; use native compile/play checks before polishing; profile the released player from the first complete loop; schedule outside testers and recording before the final week; and keep branch/PR review through release. Near-term work is a combat-loaded and browser (WebGL) profile with Profiler-window captures, rebuilding the release archives from `main` with the garbage fix, a structured playtest log and closure of the audio provenance record (items K-01 to K-06). Additional content comes after these delivery gaps.

**What the data taught us.** Profiling the player late was costly in a specific way: the standalone capture found about 25 KB of garbage per frame in every area, caused by one mesh-clone loop that had shipped in the release unnoticed, and finding it took a systematic ablation (switching behaviour groups off one at a time) rather than a glance. Editor Play-mode measurements had hidden it behind Editor overhead. The lesson we would apply from the first complete loop is to profile the built player with a fixed, repeatable capture script, as `PerfCaptureRun` now does.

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
| Performance optimization and debugging | A standalone 1080p profile of the final scene (two runs plus a fix run), an ablation that isolated and removed 25 KB per frame of garbage, bounded subsystem strategies and severity-based fixes; Profiler-window captures and combat-loaded and browser measurements remain open (sections 5-6). |
| Production and collaboration practices | A tagged release, reproducible scene/build selection, named contributions and production records, with the late PR-workflow deviation stated explicitly (sections 7-9). |
