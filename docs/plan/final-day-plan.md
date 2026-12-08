# Echoheart: final-day polish plan (Tue 8 Dec 2026)

**Deadline: today. Presentation: tomorrow (Wed 9 Dec).**

## Decisions (8 Dec)

- Polish what exists first, then add new content.
- 4 bosses in total: Knight, Fire, Ice, Celestial. No purple boss. The knight boss uses the stock rock golem until a
  knight asset is found; it takes the existing Guardian's place in the arena (`CorruptedGuardian.prefab`).
- Tariq writes gameplay code. Muhammad (with Claude) does models, animation, audio and VFX.
- Ready-made animated models only. No custom modelling or rigging.
- Jehad adds Easter eggs only after the above is finished.
- **Approval gate:** every model, animation, sound and effect pack is previewed and approved by Muhammad before
  import or commit.
- KayKit Adventurers is approved for the hero and for the sword enemy (as a knight).
- The Thorn Archer becomes an ice-themed shooter (icicle projectile).
- Quaternius Ultimate Monsters is rejected for style.

> Extra bosses, ability gates, swimming and a minimap are on the proposal's NOT-doing list or outside it
> (`docs/reference/game-design.md`). The final report should say the team added them on purpose.

**Attack shapes:** Fire is a flamethrower cone. Snow shooter fires an icicle or snowball. Sword sweeps a semicircle.

## Where the project stands

| Area | State |
|---|---|
| Playable loop | `Scenes/Echoheart.unity` is the only scene in Build Settings. Tagged `v0.2-milestone2`. |
| Models and animation | All characters are primitives. No Animator, `.anim` or `.fbx` anywhere. |
| Audio | 23 SFX, 6 music loops, 3 ambiences, synthesised by `Tools/Jehad/V1_5/build_audio.py` (added 22 Nov). Quality awaiting Muhammad's listen. |
| VFX | Code-built particle bursts (`WorldParticlesV15`). |
| New mechanics | No roll, swimming, stamina, minimap, ability gates, max-HP increase or volcano. |
| Unity | Correct project open, no console errors (2 name warnings). |
| GitHub | PR #33 (TMP essentials) open. `fix/hud-pause-button-playtest1` has 1 commit and no PR. 12 issues still open. |

## Scene and merge rules

- **From 8 Dec evening: push straight to `main`, with no branches and no PRs** (team decision; this replaces the
  branch and PR rule in `CONTRIBUTING.md` for the final day). Run `git pull --rebase` before every push.
- Visual and audio work goes in `Scenes/AnimationPolish/AnimationPolish_V#.unity`, first copied from
  `Echoheart.unity`. New number on every change; the highest number is current.
- Only commit asset files the game actually uses, never a whole downloaded pack.
- Copy from `Echoheart.unity`, because the collider fixes exist only as overrides in that scene.
- Do **not** rerun the `Tools/Jehad` world builders. They overwrite prefabs.
- Models and animation go **inside the prefabs**, so every scene gets them without a merge.
  Muhammad owns the visual children of those prefabs today; Tariq owns gameplay components. Say before editing the
  same prefab.
- One final integration step adds the polish objects (`Atmosphere`, `GameFeel`, mood zones, bloom volume) to
  `Echoheart.unity` before the build. **Do not copy an AnimationPolish scene over it:** those scenes do not have
  the Spring Grotto dungeon.

## Models

| Character | Model | State |
|---|---|---|
| Player | KayKit Rogue | Approved |
| Sword enemy (was Blade Beetle) | KayKit Knight, tarnished armour, dark gray skin, red eyes with trails | Approved |
| Fire enemy | Stuffin3D Lava Dragonet, rigged by us; flame cone breath | Approved |
| Ice (snow) shooter | KayKit Skeleton Mage, navy robes, glowing cyan eyes; icicle shot | Chosen by Muhammad; in `AnimationPolish_V4` |
| Fire boss, Ice boss, Celestial boss | Stan the Golem in fire, ice and celestial colours | Approved |
| Knight boss | Stan the Golem, stock rock textures | Stand-in until a knight asset is found |

- No humans as enemies, except a corrupted knight.
- KayKit Adventurers 2.0 and KayKit Character Animations 1.1 (both CC0). Stan the Golem (CC0):
  https://shyr.itch.io/stan-the-golem. All logged in `docs/ASSET_CREDITS.md`.
- The proposal describes the player as a round spirit. A humanoid hero changes that; say so in the final report.
- Props: existing bushes and rocks; sword sunk in a rock; target and torches from CC0 packs only if Tariq's gates land.

## Animation

- Enemies and bosses: the packs' own idle, move, attack, hit and death clips, one Animator Controller per rig
  family plus override controllers.
- Player: pack clips where they exist (checked from the files after download); code-driven motion for the rest,
  likely inhale and swim.
- A small visual-driver component reads existing state (`EnemyBrain.Current`, `BossBrain.Current`,
  `PlayerMotor.NormalizedSpeed`). Gameplay timing stays in the gameplay code. No `Core` contract changes.
- Fit death clips to the despawn delays (enemy 0.6 s, boss 1.5 s). Check the hit flash (`ActorFeedbackV15`).

**Hooks for Tariq** (to be added to `contract-changes.md` when built):

```csharp
PlayerVisual.PlayRoll(float duration);
PlayerVisual.SetSwimming(bool swimming);
```

## Audio and VFX

- Replace the existing bank (rejected on 8 Dec) with polished packs; approve samples first. Add inhale, roll and swim/splash.
- New cues are appended to the end of `WorldCueV15` (the bank is index-mapped).
- 8 Dec evening playtest: held cartoon flamethrower, inhale funnel, player hit freeze/flash and picked sounds are in
  `AnimationPolish_V3`. Still old: Relic, Chest, Capture, Fire, RangedWarning, SlamWarning sounds.
- `AnimationPolish_V4` (second playtest): ice mage, dragon flame breath, softer translucent flame, new inhale streaks,
  quieter music and footsteps, bloom, snappier ground slam, boss defeat sound. Still old: Relic, Chest, Capture,
  RangedWarning sounds.
- Third playtest (also `AnimationPolish_V4`, changes live in prefabs and code): ability-coloured inhale, single-hit
  slam, boss disintegration with its defeat sound no longer cut off.
- `AnimationPolish_V5` (waiting for playtest, not pushed): atmosphere per area, bush wobble and rustle, camera
  shake, low-health edge, squash. How to use: `docs/reference/atmosphere.md`.
  Also in V5: painted surfaces, dense grass, new sky and water, four boss themes (F6 to F9 to preview) and an idle
  camera.
- `AnimationPolish_V6` (waiting for playtest, not pushed): walk while inhaling and attacking, upper-body attack
  animations, inhale colour builds with distance, element-themed boss projectiles and ground slams.
- Boss: wants a third attack.
- VFX: inhale swirl, sword and arrow trails, capture poof, hit sparks, boss telegraph rings, splash.
- Post-processing volume: neutral tonemapping, mild bloom, a little saturation, light vignette.
- CC0 or our own assets only. No Asset Store imports (possible redistribution problem in the repo).

## Timeline

| Time | Muhammad + Claude | Cut-off rule |
|---|---|---|
| 16:30–17:15 | Download, import, preview models, list real clip names | Swap any model that looks wrong |
| 17:15–19:00 | Player, 3 enemies, Guardian: prefabs + animation | Must finish before anything below |
| 19:00–20:00 | VFX, audio gaps, post-processing | |
| 20:00–21:00 | Fire, Ice, Knight visual prefabs; integrate Tariq's work | Tariq merges by 20:30 or it is not in the build |
| 21:00 | **Content freeze** | Only blocker fixes after this |
| 21:00–22:30 | Windows build, full playthrough, profiler capture, fallback video | |
| 22:30–24:00 | `final_report.md`, README, credits, tag and release | |

**Cut order if late:** extra boss visuals, player swim/roll animation, post-processing, extra VFX.

## Do not drop: graded work outside visuals

Phase 3 gives 25 points to visual and audio. The other 75 need a working build with run instructions, a fallback
video, profiler evidence with one measured fix, a bug log, PRs and a final tag, and the presentation.
Suggested owner for playtest notes and the report draft: Jehad (not yet agreed).

## Tell Tariq before he codes

- Any `BossDefeated` event unlocks the Heart, and the boss events carry no boss identity.
- There is one arena retry point, and an arena retry would revive defeated bosses.
- HUD name, music and feedback all assume a single Guardian.
- `Health` has no way to raise max HP or grant roll invulnerability.
- Ability gates need `DamageInfo` to carry the ability type.
- The lake is wade-depth with no water volume, so swimming needs deeper terrain and a trigger.
- Most bushes are GPU-instanced; wiggling or burnable bushes must be separate objects.

## Working rule

No sub-agents or side research unless Muhammad asks.
