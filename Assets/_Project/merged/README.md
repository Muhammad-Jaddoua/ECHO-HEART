# Echoheart — Merged

The combined island scenes and their supporting assets live here.

- Current scene: Scenes/Echoheart_Merged2.unity
- Previous merged scene: Scenes/Echoheart_Merged.unity
- Editor shortcut: **Echoheart → Merged → Open Merged2**
- Unity version: **6000.3.27f1**, URP.

## Merged2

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
