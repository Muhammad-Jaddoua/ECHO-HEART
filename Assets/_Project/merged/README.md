# Echoheart — Merged

The combined island scenes and their supporting assets live here.

- Current scene: Scenes/Echoheart_Merged3.unity
- Previous complete version: Scenes/Echoheart_Merged2.unity
- Previous merged scene: Scenes/Echoheart_Merged.unity
- Editor shortcut: **Echoheart → Merged → Open Merged3**
- Unity version: **6000.3.27f1**, URP.

## Merged3

Merged3 adds a scene-owned biome, soundtrack and interface pass. Both previous
merged scenes are preserved. The latest main-branch ground/foliage correction
is carried into this scene.

- Frostveil's complete cave, boss, encounter trigger and local mood move 48 m
  west. Its terrain starts inside the meadow and is stitched to the existing
  ground on a runtime copy. There is no causeway or Ice waygate in Merged3.
- A green-to-white cedar belt, blue ice patches and a meltwater stream connect
  grassland and snow. Ice reduces the player's acceleration/braking on the
  marked patches, while retaining normal jump and air control.
- Amber woodland receives a feathered ground-color transition, mixed edge
  trees and foothill blending; the Celestial arena remains clear.
- Eight area soundtrack slots and four battle slots use existing project music.
  Region changes have a short settling delay and continuous equal-power fades;
  independent boss encounters take priority. Leaving a battle, defeat, retry,
  pause and returning to title all route back through the same mix.
  Missing music payloads are restored automatically after character restoration,
  including ZIP checkouts. Retry with **Echoheart → Merged → Restore Merged3 music**.
- The hero explicitly uses the original Rogue color atlas before hit feedback
  caches its materials. Damage flashes restore that textured material.
- One heart container represents one health point. Empty hearts and gold-edged
  bonus containers grow with maximum health, wrapping after ten per row.
- The colored, north-up atlas includes relief contours, woodland, water and
  biome colors. The secret area and its guardian are absent from the island
  chart. Entry selects a separate local chart; exit, retry and title teleports
  restore the island chart. No extra rendering camera is used.
- Settings → Adventure adds minimap size, woodland details, music fade duration
  and low-health pulse. These options persist locally. Reduce UI Motion also
  disables the heart pulse. Existing audio, display preview, contrast, scale,
  hints and crosshair options remain available.

Use **Echoheart → Merged → Check Merged3 live systems** during Play to check
the four encounters, relocated navigation and hero texture bindings.
See Tools/validation_merged3.md for automated evidence and the native play route.

## Merged2 foundation

The Stone Knight, Cinder Colossus, Frost Warden and Celestial Sentinel can be
visited and fought independently, in any order. Each gives one Echo Heart piece
and +1 maximum health once per run. Restoring all four awakens the lake portal.
Boss access never depends on those pieces or on another boss.

The Celestial fight wall starts down and rises only when the player is safely
inside its clearing. It lowers after defeat or player death. Ordinary enemies
and other boss areas remain available after fighting the Sentinel first.

Frostveil has a continuous causeway from the east pass and a two-way frostglass
waygate near the east trail (press E inside a gate). The return gate lands outside the departure
trigger. Both routes work from the beginning of a run.

The interface includes an original faceted-heart logo, guardian cards, a
four-guardian checklist, health and power panels, relic count, contextual boss
bars and an island atlas. The archer's power is presented as **ICE**, with a
snowflake icon and cyan colour. Its serialized ability enum remains value 2
(AbilityType.Bow) for compatibility with existing combat, weaknesses and
prefabs. There is no HUD Pause button.

| Input | Action |
|---|---|
| WASD / Shift / Space | Move / run / jump |
| Hold right mouse | Inhale and copy a power |
| Left mouse | Use power; hold for Fire |
| E | Interact |
| M | Expand or close the north-up island atlas |
| Esc | Pause / resume / back |

The atlas marks every guardian, defeated guardians, the lake portal, the
Frostveil shortcut and the player. It samples terrain once and updates markers
at 10 Hz without an additional rendering camera. In Spring Grotto, the player
marker uses the dungeon entrance on the island map.

## Character assets

Art/Models contains the approved model and animation subset, reusing the existing
Git LFS objects. The new scene's character prefabs, animation controllers and
ability/source definitions reference this local set. On opening the project,
the Editor restores any missing model payloads from the pinned approved originals
over HTTPS and verifies their size and SHA-256 before import. Wait for this
initial download to finish before pressing Play. Git LFS checkouts with resolved
models skip the download. To retry after cancellation or a network failure, use
**Echoheart → Merged → Restore character assets**. This also supports ZIP
downloads without installing Git LFS for this character subset.
The shared original assets retain their original storage and GUIDs.
Asset authors and licences remain in docs/ASSET_CREDITS.md.

Original graphics: the faceted-heart logo and ICE/Sword/Fire/relic interface
marks are resolution-independent UI meshes in Scripts/UI/Merged2Sigil.cs.

## Checks

In Unity, use **Echoheart → Merged → Validate portable assets**. During Play
mode, **Check live encounters** reports the four independently configured bosses.

Acceptance route: start a new run; capture each power; visit Frostveil through
both routes; fight the Sentinel first; confirm the other areas still work;
die/retry at each boss; defeat the four in another order; check one reward per
boss and that only a new game resets progress; enter the lake portal; check
ordinary and all-relic completion. Inspect the HUD and map at 1280×720,
1920×1080 and ultrawide, including Esc and the display-settings confirmation.

Source, asset and deterministic progression tests are recorded in
Tools/validation.md. Native Unity playthrough, visuals and performance require
an Editor run; static tests do not establish those results.
