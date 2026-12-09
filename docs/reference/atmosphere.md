# Atmosphere and game feel: how to use it

Two prefabs, no wiring. Both find the player, camera, sun and boss by themselves and undo their changes when removed.
The look only shows in **Play mode**. Try it in `Scenes/AnimationPolish/AnimationPolish_V6.unity`.

## Which mood goes where

**Merged3:** Frostveil's complete cave and mood zone move 48 m west with its
boss and encounter trigger. The new meadow-to-snow seam spans x 72–118 around
z -76. Its navigation volume is centered at (140, 25, -76), with a matching
exclusion in the main-world build. Merged3Music supplies eight area selections
and four independent battle selections with continuous crossfades; the older
WorldAudioV15 retains sound effects and nature ambience. Prior scenes keep the
coordinate-based music routing described below.

**Merged4:** mood assets are unchanged from `AnimationPolish_V6`, and every zone fades over the same distance as its
V6 prefab. Only positions follow the new map: Amber (-70, 6, -54) / 112 x 60 x 144, ending short of the start
meadow; Ice (133.5, 12, -70) / 71 x 34 x 84, fading in where the snow takes over.

**Read this before changing the map.** A mood is an asset (`Data/Atmosphere/Mood_*`). A zone is a box in the scene
that applies one mood. Moving terrain does not move zones, so move the zone with its area.

| Place | Mood | Zone to use | Where it is now (position / size) | Priority |
|---|---|---|---|---|
| Title screen | Title | none, set on the `Atmosphere` prefab | | |
| First area and everywhere without a zone | Meadow | none, it is the base mood | | |
| West autumn grove | Amber | in `AtmosphereZones_Island` | (-80, 6, -50) / 90 x 60 x 150 | 1 |
| North woods | Pine | in `AtmosphereZones_Island` | (0, 6, 76) / 240 x 60 x 88 | 0 |
| Lake | Lake | in `AtmosphereZones_Island` | (52, 6, -3) / 74 x 40 x 84 | 2 |
| Mountain (above 26 m) | Alpine | in `AtmosphereZones_Island` | (0, 48, 0) / 260 x 44 x 260 | 3 |
| Guardian arena | Arena | in `AtmosphereZones_Island` | (42, 14, 104) / 32 x 20 x 32 | 4 |
| Any boss fight without its own theme | BossFight | none, automatic | | |

Boss areas. Match the zone to the boss prefab:

| Boss prefab (`Prefabs/Boss`) | Element effects | Zone prefab | Where in `Echoheart.unity` |
|---|---|---|---|
| `CorruptedGuardian`, `Boss_Knight` | Stone | `AtmosphereZone_Knight` | Placed: Guardian arena, (42, 14, 104) / 32 x 20 x 32 |
| `Boss_Fire` | Fire | `AtmosphereZone_Volcano` with `Mood_Grotto` | Placed: `Dungeon_SpringGrotto`, (320, 25, 28) / 40 x 20 x 72 |
| `Boss_Ice` | Ice | `AtmosphereZone_Ice` | No area yet |
| `Boss_Celestial` | Celestial | `AtmosphereZone_Celestial` | No area yet |

- Theme zones have priority 5, so a Knight zone placed on the arena wins over the Arena mood.
- `Echoheart.unity` already has `Atmosphere`, `GameFeel`, the island zones and the two boss zones above.
- The grotto uses `Mood_Grotto`, a calmer copy of Volcano, so the fire boss's warning circles stay readable. Its
  `ThemeScatter` Count is 0 so no spires grow inside the walls.
- The arena's banners stand at the edge (`ThemeScatter` radius 12 to 15.5) with **Open Back Degrees** 65, which
  keeps the entrance clear.
- `AtmosphereZone_Desert` is a spare preset with no area.
- If you move or add an area, update these two tables in the same commit.

## Boss element effects

`BossElementEffects` on each boss prefab draws the ground slam (rocks, ice spikes, lava cracks or a rippling star
disc) at the boss's own `SlamRadius`. `ElementProjectileLook` on `BossShot` and `BossFireball` dresses the shot to
match whoever fired it. Both are visual only: damage, timing and hit areas are unchanged. A new boss needs
`BossElementEffects` with its **Element** set (copy it from an existing boss prefab).

## Add it to any scene

1. Menu **Echoheart > Add Atmosphere And Game Feel**.
2. On the original island only: menu **Echoheart > Add Island Mood Zones**.
3. If the scene has its own global post-processing volume (for example `Polish Volume`), delete it. The
   `Atmosphere` prefab brings its own.

What a scene needs: a `PlayerMotor`, a camera tagged `MainCamera`, and one directional light. Without zones the whole
map uses the base mood. Menus, music hooks and the boss are optional.

## New map or new area

- **Desert or volcano:** drag `AtmosphereZone_Desert` or `AtmosphereZone_Volcano` from `Prefabs/Atmosphere` into the
  scene, then move it and set its **Size** (the box is drawn in the Scene view).
- **Any other area:** copy a zone, resize it and give it a mood. Where zones overlap, the higher **Priority** wins.
  **Blend** is how many metres the change takes.
- The old island zones are positioned for the old map. Delete them on a new one.
- The **music track** still changes by hard-coded map position (`EnvironmentMusicV15.Select`). Zones change only how
  loud it is.

## Change how an area looks or sounds

Each area is one asset in `Assets/_Project/Data/Atmosphere`. Select it and edit; changes made during Play mode are
kept.

| To change | Edit |
|---|---|
| Brighter or darker | Exposure, Sun Intensity, the three ambient light colours |
| Colour feel | Sun Color, Color Filter, Warmth, Saturation, Shadow/Highlight Tint |
| Haze | Fog Color, Fog Start, Fog End |
| Sky | Sky Top/Horizon/Bottom, Cloud Color, Cloud Amount |
| Sun rays | Ray Strength, Ray Color (how many and how wide: `SunShafts` on the prefab) |
| Wind in the grass | Wind |
| Moving cloud shadows | Cloud Shadow |
| Heat shimmer | Heat |
| Sound | Ambience, Detail and their volumes; Music Level; World Ambience Level |
| Floating things | Particles list (pollen, leaves, snow, ash...) |

| Mood | Where | Character |
|---|---|---|
| Title | Behind the title screen | Golden evening over the island |
| Meadow | Base mood, first area | Shaded, strong sun rays, quiet music |
| Amber | West grove | Warm, falling orange leaves |
| Lake | Lake | Cool, fireflies, crickets |
| Pine | North woods | Cold mist |
| Alpine | Mountain, above 26 m | Bright, windy, snow |
| Arena | Boss arena | Violet dusk |
| BossFight | While a boss fight runs | Dark red, embers |
| Desert, Volcano | Presets, not on the island | Searing heat / heavy ash |

Whole-game settings are on the `Atmosphere` prefab: blend time, how muted the colour is before the Heart is restored
and how strong it returns, and switches for letting it control the sun, fog, sky and camera.

## Bushes and grass

Any mesh whose name contains `bush`, `shrub`, `grass`, `flower`, `fern` or `plant` sways; bushes and shrubs also shake,
rustle and drop leaves. Names are set on `FoliageWind` and `FoliageRustle`. Objects marked **Batching Static** are
skipped, so leave plants non-static. Collision is unchanged.

## Game feel

On the `GameFeel` prefab: shake for the boss slam, taking a hit and boss defeat (set Strength to 0 to turn one off),
the red edge at health 2 or lower, and the stretch/squash on jump and landing (`SquashStretch`). Squash needs a child
of the player called `Visual`.

## Known limits

- The rustles and area loops are synthesised placeholders. Swap clips in the mood assets or on `FoliageRustle`.
- Sun rays are soft beams placed in the world, not true volumetric light, so leaves do not cut them.
- Mood assets are shared: editing one changes every scene that uses it.

## Idle camera

`IdleCinematic` on the `GameFeel` prefab: after 14 s without input during normal play (not in a boss fight) the HUD
hides, cinema bars slide in and the camera circles the spirit with a soft background. Any key, mouse movement,
gamepad input or hit ends it. Delay, speed, distance and height are on the component.

## Painted look and boss themes

The `Atmosphere` prefab also repaints environment materials at runtime (`WorldStyle`) and grows grass on ground
materials named Meadow, MeadowLight, Pine or Amber (`GrassField`; edit those names for a new map).

For a boss area on the new map, drag in one prefab from `Assets/_Project/Prefabs/Atmosphere/`, put it at ground
height in the middle of the arena and resize its box: `AtmosphereZone_Volcano`, `AtmosphereZone_Knight`,
`AtmosphereZone_Ice` or `AtmosphereZone_Celestial`. Each brings its sky, light, ground cover, particles, sound and
landmarks, and keeps them during the boss fight. Landmark count and radius are on `ThemeScatter`; the ground needs
colliders on the Environment layer.

Preview in Play mode (Editor or development build): F6 volcano, F7 knight, F8 ice, F9 celestial, F5 off.
The theme loops (bells, chimes, stars and the rest) are synthesised in-house placeholders.
