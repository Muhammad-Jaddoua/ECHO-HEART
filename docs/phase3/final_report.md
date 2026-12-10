# ECHOHEART — final build report

**Team:** Muhammad Jaddoua, Tariq Alothman, Jehad Alharbi · SWE 402, KFUPM, Term 261 · Instructor: Dr. Omar Hammad  
**Build:** `Echoheart_Final` (scene `Assets/_Project/Scenes/Echoheart_Final.unity`; Windows 64-bit and WebGL, Unity 6000.3.27f1, URP), release `v1.0-final`  
**Release candidate links:** [GitHub Release v1.0-final](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/tag/v1.0-final) (Windows and web zips) · [Play in the browser (Unity Play)](https://play.unity.com/en/games/64fa2851-1153-43fe-a79e-72d831277c83/echoheart)  
**Report state:** updated on 11 Dec for the final build. Every number below was measured; anything not measured is
listed as *pending* in section 7 and is not claimed. Performance numbers in section 4 were taken on the earlier Merged5 scene
(see the note there).

## 1. Final build summary

**What it is.** A short third-person adventure on one island. The player inhales enemies to copy **Sword**, **Ice** or
**Fire** (one held at a time) and beats four guardians in any order: the Stone Knight, the Cinder Colossus (fire), the
Frost Warden (ice) and the Celestial Sentinel. Each guardian drops an Echo. Placing all four on the lake gate opens a
portal, and walking into it ends the game.

**Run it.** Download `Echoheart_Final_Windows.zip` from the [release](https://github.com/Muhammad-Jaddoua/ECHO-HEART/releases/tag/v1.0-final), unzip and start `Echoheart.exe`
(Windows 10/11, 64-bit, about 170 MB unpacked), or play the web version on [Unity Play](https://play.unity.com/en/games/64fa2851-1153-43fe-a79e-72d831277c83/echoheart).
To build from source: open the repo in Unity 6000.3.27f1, open `Assets/_Project/Scenes/Echoheart_Final.unity`, then
*File → Build Profiles → Windows* with only that scene in the list (it is the one scene in Build Settings).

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

**Web version.** The same scene builds for WebGL (59 MB, Gzip with decompression fallback; zip attached to the release and
published on Unity Play); see the README for how to build and serve it. The earlier Merged5 web build was loaded and played in a
browser on 9 Dec: title, pause, settings and developer mode work. The final web build was uploaded to Unity Play but no frame-rate
measurement was taken in the browser, and mouse-capture behaviour was only checked in an embedded browser pane, so check it in a
normal browser before relying on it for a demo.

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
- **Final-build changes (Merged6x → Merged7 → Final).** The charge-attack ground warning is now translucent like the slam
  warning; the portal tunnel is shorter, closed at both ends and fades from bright gold to pure black (its own mood
  `Mood_Tunnel`, so no island fog shows); the Knight's royal mood now covers the forest within 45 m of the arena so the player
  can tell a guardian area is near; the amber-forest boundary moved slightly so it starts where the amber trees do; the red
  low-health edge shows only on the last heart; the snow spills out of the ice cave through a regional snow box and a
  matching ice mood (teammate work merged in).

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

**Note on the numbers.** The table above was measured on the Merged5 scene on 9 Dec. The final scene adds a regional snow box,
the Ice relic puzzle, a shorter tunnel and a wider Knight mood zone but no new systems that run every frame, and these were
**not re-measured**.

**Build smoke test (final build).** The final Windows player was launched for 35 seconds on 11 Dec: it stayed running
(about 0.9 GB working set) and its log had no errors or exceptions. The final Windows build finished with 0 errors in 59 s
(510 shader warnings from packages, none from project code); the WebGL build finished with 0 errors in 4 min 46 s.

## 5. Bug triage and stability log (9 Dec)

| Severity | Issue | Resolution |
|---|---|---|
| High | Widening the amber-forest mood zone also covered the start meadow, giving it the wrong mood | Zone resized; meadow checked against V6 |
| Medium | Ice cave could be entered or left during the boss fight | `Merged4CaveSeal` closes it with icicles during the fight and opens it when the guardian falls. Tested: open before, sealed during, blocks the way out, open after |
| Medium | Hints promised things the game did not do | Every hint was checked against the code; true ones were shortened and moved to a small left panel, the original wording is saved in `docs/plan/merged5-hints-backup.md` |
| Medium | Enemy standing next to the portal; gate faced away from the bridge | Enemy moved to the bridge start; gate turned to face the shore |
| Low | Boss bar too large, bottom location line distracting | Slim bar with name, health and weakness; location line removed |
| High | Outside playtesters found the game loop made no sense: the goal was about hearts, but there was no heart in the world | Added the lake gate and the portal ending so the four Echoes lead to a clear finish |
| Medium | Ice relic puzzle: snowballs shot from the platform hit an invisible wall | A leftover tree-trunk collider (the tree had been removed) stood 0.5 m from the plate; disabled it and raised the plate 10 cm so it no longer sinks into the snow. Re-checked with sphere sweeps to all three targets, and confirmed working in play by the repo owner |
| Medium | Portal tunnel was long and showed the edge of the world at its end | Shortened to about a 17 m walk, closed both ends with black lids, own black-fog mood, short fade |
| Low | Boss charge warning too bright on the ground | Alpha-blended strip (0.16 aiming, 0.34 locked) |
| Low | Red low-health edge showed from the second hit and was distracting | Now only on the last heart (threshold 2 to 1); confirmed in play that it shows on the last heart only |
| Low | Amber-forest mood started too early on the path | East edge of its zone moved 10 m inward |

Automated play-mode checks run on Merged5: lake gate and ending (20 checks), ice fight and seal (6), the charge attack
for all four bosses, the enlarged fire room with its two dragons and the extra knight. All pass; the Unity console has no
errors.

## 6. Presentation package

- **Demo route.** Title → New Game → fight any guardian (Knight is closest; show its weakness in the bar and a charge
  warning line) → Fire dungeon and Ice cave → collect echoes → place them on the lake gate → walk into the portal → end card.
- **Fallback.** Run the same route from the Windows zip build (also kept unzipped locally), or open the Unity Play page. The recorded
  fallback video is *pending* (section 7).
- **Repo.** README (play link, setup, controls, build, roles), the published `v1.0-final` release with both builds, `docs/ASSET_CREDITS.md`, `docs/reference/contract-changes.md`
  (every shared-contract change) and `docs/plan/merged5-plan.md` (the last big round's plan and status). Earlier scene copies (`merged/` folder, Merged2 to Merged7) are kept for comparison; `Echoheart_Final` is the only scene in Build Settings.

## 7. Not done / pending (stated plainly)

- **No build profiler capture.** Only the Editor frame times above. Capturing the Windows build in the Unity Profiler is
  still to do, as is a before/after number for one optimisation.
- **No recorded fallback video yet** (the team will record it from the Windows build).
- **Outside playtesting happened but was not logged formally.** Outside testers played the game and told the team what confused
  them; the findings were fixed in the final build (the heart-less goal became the lake gate and portal ending, world bugs
  were fixed, and the ice puzzle platform that sank into the ground was raised). There is no written session log.
- **Final tag and GitHub release** are published (`v1.0-final`, Windows and web zips); a recorded fallback video is not linked.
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

## 9. Team contributions in Phase 3

Roles follow the Milestone 2 plan. This section lists what each person added in the final phase, from the commit history.

**Muhammad Jaddoua** (combat, boss AI, health/damage, core contracts, then the polish and final-loop pass)
- *Art and animation:* imported only the used character, boss, weapon and dragon packs (all credited), animated characters,
  bosses and attack effects (AnimationPolish V2 to V6), element boss effects, moving while attacking and inhaling.
- *Atmosphere and look:* the per-area mood system and mood zones, the painted look, boss themes and game feel, smooth ground
  borders and snow line, the ice area rebuild (rim, cave entrance, icicles, snow), the fire entrance and deep passage, the whole
  amber forest on one mood, and the final tuning of zone boundaries (amber nudge, Knight mood out to 45 m).
- *Audio:* picked music and sounds, area music blended along the same gradients as the scenery, boss and water sounds, and the gate,
  echo and portal sounds.
- *Game loop and world:* four independent guardians with weaknesses, the Echo drop on defeat, the lake gate with its four echo
  cavities and the gold-and-black portal ending with its tunnel, three starting hearts, the slim boss bar, left-side hints, the
  ice-cave icicle seal, the larger fire room, and extra enemies in the arenas.
- *Combat:* the third boss attack (a mid-range charge with a ground warning line, shared by all four bosses) and its translucent warning.
- *Player and UI:* swimming with splashes and swim sprint, roll on Left Ctrl, gamepad interact and map, floating hearts with a
  heartbeat, the anatomical Echo Heart, a round minimap, and the relic counter.
- *Release engineering:* developer mode, the final scene (`Echoheart_Final`), the Windows and WebGL builds with a custom page
  template, the GitHub release, the Unity Play page, the README and this report.

**Tariq Alothman** (player movement, camera, inhale, HUD, scene integration): late-phase additions merged into the final
scene include the regional snow and matching ice mood, solid bridge decks, the player slope fix, the Ice relic puzzle,
a developer shortcut to collect every relic, and keeping the bosses inside their arenas.

**Jehad Alharbi** (level layout, collectibles and secrets, game flow and menus, audio): the level, secrets and collectibles,
menu and session flow, and the audio and performance groundwork that the final scene builds on (`docs/jehad/`).

