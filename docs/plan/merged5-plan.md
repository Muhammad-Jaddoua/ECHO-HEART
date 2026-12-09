# Echoheart_Merged5: last polish plan

Scene: `Assets/_Project/merged/Scenes/Echoheart_Merged5.unity` (a copy of Merged4, which is pushed at `1d05a37`).
Presentation: Wed 9 Dec 2026, 12:30. Order is by importance; **the last two groups are cut first** if time runs short.

## What the code already does (checked)

- **Weaknesses are real.** `ElementWeakness` doubles damage on the Knight (Sword), the Fire boss (Ice) and the Frost
  Warden (Fire). The Celestial boss has none. The hint lines ("The Sword cuts the knight twice as deep!") are shown by
  `ElementWeakness` and by zone toasts, so they stay, but are shrunk to a small left-side label.
- **The portal facing and the bridge-side enemy** are scene placements, so they are fixed in the scene.
- Player health is `_maxHealth: 5` in `merged/Prefabs/Player/Player.prefab`; each boss adds +1 (`Merged3World.Claim`).

## Group A: quick wins (about 40 min)

| # | Change | How |
|---|---|---|
| A1 | Health 5 to 3 hearts at the start | Player prefab `_maxHealth` 3 (max is then 7 after four bosses). |
| A2 | Slim boss bar, weakness inside it | `UiHudMerged3` boss panel: height 76 to about 40, name + health + weakness on one slim bar, same width. |
| A3 | Remove "weakness" line at the bottom and the "Meadow clearing, choose any guardian" line | Delete the objective text for those cases in `UiHudMerged3`. |
| A4 | Hints become a small left-side label | Toast text smaller, anchored left, short wording. Original strings saved in `docs/plan/merged5-hints-backup.md`. |
| A5 | Celestial boss keeps "no weakness" | Already true; label reads "No weakness". |

**Group A done:** health is 3 (the Player prefab is shared, so Merged4 now also starts at 3), boss bar slimmed with the weakness inside
it, hints are a small left-side label (`WorldToastV110._compact`), the bottom journey panel only shows once all four
echoes are collected. Original hint texts are in `merged5-hints-backup.md`.

## Group B: portal (about 30 min)

| # | Change | How |
|---|---|---|
| B1 | Flip the portal to face the bridge | Rotate "Merged4 Gate" 180 degrees and re-check the echo-placing prompt distance. |
| B2 | Remove the enemy next to the portal | Delete it there; place one at the start of the bridge on the far side. |

## Group C: ice boss (about 50 min)

| # | Change | How |
|---|---|---|
| C1 | Seal the cave when the fight starts | Icicle prefab (`Merged4Icicle`) wall that grows across the entrance on `BossEncounterStarted` and opens on defeat or retry. |
| C2 | Two ice mages in the arena | Spawn the existing ice mage enemy twice; reset on retry. |
| C3 | Ice mood and snow in front of the entrance | Snow ground tint and the ice mood zone move from beside the arena to the approach between the cave and the lake: snow about halfway, mood starting a little before. Fade widths stay as in V6 (12 m). |

## Group D: moods (about 20 min)

| # | Change | How |
|---|---|---|
| D1 | Whole amber forest uses the Celestial mood | Changed from the earlier idea of a wider fade: the forest zone now simply uses `Mood_Celestial`, so there is no amber mood. Zone box and 12 m fade stay as they were. Undo by setting the zone back to `Mood_Amber`. |

## Group E: boss combat (about 70 min)

| # | Change | How |
|---|---|---|
| E1 | Third attack for all four bosses: the **charge** | Middle range (about 4 to 12 m): a ground line shows for about 0.5 s, then the boss rushes along it and stops; about 1 s of recovery. One implementation in `BossBrain`, same numbers for all bosses, coloured by element. |

## Group F: ending (about 45 min)

| # | Change | How |
|---|---|---|
| F1 | Walk into the portal | Chosen: a black-gold tunnel built far under the map. As you cross the disc the player and camera are placed inside it, with no visible cut. After a few seconds of walking, fade to black and show the end card. |

## Group G: cut first (only if time allows)

| # | Change | How |
|---|---|---|
| G1 | Hole in the cave roof, cleaner side path | Path up the side cleared and widened; hole in the roof; dropping in lands in the arena with no damage and starts the fight. |
| G2 | Extra enemies | Fire boss room doubled in size, plus 2 dragons; 1 knight in the Knight arena. |

## Rules for this round

- Work only in Merged5. Shared assets that Merged4 also uses (terrain data in `merged/World/Echoheart_Merged4`) are
  copied before editing.
- After each group: compile, check the console, run the ending and boss tests, commit locally. Push only when approved.
- No change to mood assets. Fade widths stay as in AnimationPolish_V6.

## Status (9 Dec)

- A, B, C, D, E: done and tested.
- F: done. The tunnel is at (500, 40, 500), far from the island; the gate calls `Merged4Tunnel.Begin()`, which dips to black, places the player at the mouth, lets them walk about 7 s, then fades to black and shows the end card.
- G2: done. Fire boss room is 42 x 42 (was 30 x 30) with 2 dragons (new navmesh asset in `merged/World/Echoheart_Merged5`); one extra knight in the Knight arena.
- G1 (cave roof hole, side path): not done. Cut for time.
