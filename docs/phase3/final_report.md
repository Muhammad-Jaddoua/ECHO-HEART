# ECHOHEART — final build report

**Team:** Muhammad Jaddoua, Tariq Alothman, Jehad Alharbi · SWE 402, KFUPM, Term 261 · Instructor: Dr. Omar Hammad  
**Build:** `Echoheart_Merged5` (Windows 64-bit, Unity 6000.3.27f1, URP) · built 9 Dec 2026  
**Report state:** written the morning of the presentation. Every number below was measured; anything not measured is
listed as *pending* in section 7 and is not claimed.

## 1. Final build summary

**What it is.** A short third-person adventure on one island. The player inhales enemies to copy **Sword**, **Ice** or
**Fire** (one held at a time) and beats four guardians in any order: the Stone Knight, the Cinder Colossus (fire), the
Frost Warden (ice) and the Celestial Sentinel. Each guardian drops an Echo. Placing all four on the lake gate opens a
portal, and walking into it ends the game.

**Run it.** Unzip `Echoheart_Merged5.zip` and start `Echoheart.exe` (Windows 10/11, 64-bit, about 170 MB unpacked).
To build from source: open the repo in Unity 6000.3.27f1, open
`Assets/_Project/merged/Scenes/Echoheart_Merged5.unity`, then *File → Build Profiles → Windows* with only that scene in the
list (it is the one scene in Build Settings now).

| Input | Action |
|---|---|
| WASD / left stick | Move |
| Mouse / right stick | Camera |
| Shift | Run |
| Space | Jump |
| Left Ctrl / gamepad B | Roll |
| Right mouse (hold) | Inhale an enemy to copy its power |
| Left mouse | Use the held power |
| E | Interact (place echoes, open chests) |
| M | Map |
| Esc | Pause |

**Web version.** The same scene also builds for WebGL (59 MB, Gzip with decompression fallback); see the README for
how to build and serve it. It was loaded and played in a browser on 9 Dec: title, pause, settings and developer mode work.
No frame-rate measurement was taken in the browser, and the mouse-capture behaviour was only checked in an embedded
browser pane, so check it in a normal browser before relying on it for a demo.

**Developer mode.** *Settings → Adventure → Developer mode* (off at every start) opens a Developer tab for demos and
testing: force any mood, take any power, teleport to an area, take no damage, show the frame rate, heal, and defeat the
guardians and open the lake portal. A play-mode check drives the real settings buttons and confirms each function
(all moods shown, damage blocked, powers, all 7 teleports standing on ground, portal opened).

**Rules worth knowing.** The player has 3 hearts. Each guardian has a weakness shown in its health bar: the Knight takes
double from the Sword, the Cinder Colossus from Ice, the Frost Warden from Fire; the Celestial Sentinel has none. Every
guardian uses the same three attacks (ranged shot, ground slam, and a charge with a ground warning line).

## 2. Visual production

- **Mood system.** A zone-based atmosphere (`AtmosphereDirector` and `AtmosphereZone`) blends fog, light, sky and
  post-processing by where the player stands: meadow, Celestial woodland, snow, grotto, and the guardian arenas.
  Fade widths and mood assets were kept identical to the earlier AnimationPolish_V6 scene.
- **Painted look.** `WorldStyle` repaints environment materials with the project's `Painted` shader for one style across
  third-party nature packs.
- **Characters and animation.** Ready-made animated models (credited in `docs/ASSET_CREDITS.md`) driven by
  presentation-only scripts, so gameplay timing never depends on animation.
- **Last-day additions (Merged5).** Snow and the ice mood spill out in front of the ice cave; the cave is sealed with
  icicles during the Frost Warden fight; the charge attack shows a coloured ground line; the ending is a gold-and-black
  spiral tunnel that fades to black before the end card; the boss bar is slim and shows the weakness; hints sit in a
  small left-side panel.

## 3. Audio

Region music crossfades by place, a separate battle track plays during a guardian fight, and ambient loops, footsteps,
combat and UI sounds are event-driven. The lake gate has its own sounds: echo pickup, placing each echo, a heartbeat that
grows as echoes are placed, the sink, the portal opening and a looping hum. A scripted check confirms each of those
sounds plays at the right moment and the hum stops on a new game.

## 4. Performance and stability

**Measured (Unity Editor, play mode).** Hardware: Intel Core i7-14650HX, NVIDIA GeForce RTX 4060 Laptop GPU, 32 GB RAM,
Game view 1453 x 734, VSync off. Each row is 8 seconds of play at the spot, sampled once per frame.

| Spot | Avg frame | p99 | Worst | GC collections |
|---|---|---|---|---|
| Start meadow | 24.8 ms (40 fps) | 29.9 ms | 42.3 ms | 1 |
| Amber forest | 24.0 ms (42 fps) | 30.2 ms | 45.7 ms | 1 |
| Knight arena fight | 21.7 ms (46 fps) | 29.3 ms | 39.4 ms | 1 |
| Fire dungeon fight | 21.0 ms (48 fps) | 27.7 ms | 35.6 ms | 1 |
| Ice cave fight | 22.0 ms (46 fps) | 26.5 ms | 29.2 ms | 0 |
| Lake gate | 23.9 ms (42 fps) | 32.3 ms | 43.0 ms | 0 |

These are Editor numbers: the Editor itself, the Scene view and the tooling that drove the test all cost frame time, so the
standalone build should do better. They show no spikes and almost no garbage collection, but they are **not** a build
profile and no frame-rate target is claimed from them.

**Earlier work that helps.** Shared meshes and batched foliage, distance LODs for foliage, pooled projectiles and
bounded audio sources (see `docs/jehad/PERFORMANCE.md`). No before/after measurement of any single fix was taken.

**Build smoke test.** The Windows player was launched for 30 seconds on 9 Dec: it stayed running and its log had no
errors or exceptions. The build itself finished with 0 errors (485 shader warnings from packages, none from project code).

## 5. Bug triage and stability log (9 Dec)

| Severity | Issue | Resolution |
|---|---|---|
| High | Widening the amber-forest mood zone also covered the start meadow, giving it the wrong mood | Zone resized; meadow checked against V6 |
| Medium | Ice cave could be entered or left during the boss fight | `Merged4CaveSeal` closes it with icicles during the fight and opens it when the guardian falls. Tested: open before, sealed during, blocks the way out, open after |
| Medium | Hints promised things the game did not do | Every hint was checked against the code; true ones were shortened and moved to a small left panel, the original wording is saved in `docs/plan/merged5-hints-backup.md` |
| Medium | Enemy standing next to the portal; gate faced away from the bridge | Enemy moved to the bridge start; gate turned to face the shore |
| Low | Boss bar too large, bottom location line distracting | Slim bar with name, health and weakness; location line removed |
| Open | Hole in the ice-cave roof and a cleared side path were planned but not built | Cut for time (see section 7) |

Automated play-mode checks run on Merged5: lake gate and ending (20 checks), ice fight and seal (6), the charge attack
for all four bosses, the enlarged fire room with its two dragons and the extra knight. All pass; the Unity console has no
errors.

## 6. Presentation package

- **Demo route.** Title → New Game → fight any guardian (Knight is closest; show its weakness in the bar and a charge
  warning line) → Fire dungeon and Ice cave → collect echoes → place them on the lake gate → walk into the portal → end card.
- **Fallback.** Run the same route from the zip build. The recorded fallback video is *pending* (section 7).
- **Repo.** README (setup, controls, build, roles), `docs/ASSET_CREDITS.md`, `docs/reference/contract-changes.md`
  (every shared-contract change) and `docs/plan/merged5-plan.md` (this round's plan and status).

## 7. Not done / pending (stated plainly)

- **No build profiler capture.** Only the Editor frame times above. Capturing the Windows build in the Unity Profiler is
  still to do, as is a before/after number for one optimisation.
- **No recorded fallback video** and **no outside-tester playtest log** (the proposal promised three testers). Only the
  team's own scripted checks and play are recorded.
- **Hole in the ice-cave roof / side-path cleanup** was not built.
- **Final tag and GitHub release** are not published yet.
- The team worked directly on `main` on the last days at the team's own decision (8 Dec), so the later history has no PR
  reviews; the earlier milestone work did use branches and PRs.

## 8. Postmortem

**What worked.** Putting each change in its own scene copy (Merged3 → Merged4 → Merged5) kept a playable version at every
step and made comparing against older versions easy. Data-driven bosses (one definition per guardian, one shared brain)
meant a new attack such as the charge was written once and worked for all four. Small scripted play-mode checks caught
real mistakes, for example a mood zone that quietly changed the start meadow.

**What went wrong.** Scope grew far past the proposal (four bosses, swimming, roll, minimap, a lake gate) and the last
days were spent on polish while profiling, outside testers and the fallback video slipped. Early checks that only read
code missed a missing namespace that Unity caught at compile time, so native checks should come first. Several late
changes were made directly on `main`, which skipped the review the course asks for.

**Next time.** Profile and record from the first playable build, schedule testers a week before the deadline, and keep
the branch-and-review workflow to the end.
