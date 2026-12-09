# Final polish plan (Wed 9 Dec 2026)

Merged3 gets bug fixes only and stays the fallback. New work goes in `Assets/_Project/merged/Scenes/` as Merged4, Merged5, Merged6.
A scene only versions the layout. Scripts are shared, so map or UI code that would change Merged3 gets a new copy.

## Rule

Make what exists and what was planned work first, then add.

## 0. Fixed and tested, not pushed yet

- `FrostTerrain.asset` repaired (Git had corrupted it) and protected in `.gitattributes`.
- Ice fall-through: the ground built at startup covered only a quarter of Frostveil. 110 drop tests, 0 fall-throughs.
- Hearts and minimap now draw.
- Boss attack, warning and defeat sounds on all four bosses (none had them in Merged3).
- Boss music was quieter than the area sounds; it now sits in front of them.
- Boss retry restarts where the fight began, with the power you brought (it sent you to the island start).

## Play test (9 Dec): what works

Walk, run, jump, pause; title and pause buttons; capture and use all three powers; all three enemy types attack;
death and retry; slippery blue ice; river grate to the grotto; all four bosses start, attack, take damage, reset and
give a piece; +1 health each; lake portal and completion; New Game reset; all 16 relics, 2 chests, 2 puzzles tried.

Not covered by automatic tests: how it looks and sounds, settings screens, a real playthrough on foot, a Windows build.

## Still open

| Item | State |
|---|---|
| Sudden music change | Each area is a hard boundary with a fixed 3 s crossfade |
| Boss tracks | Fire and Celestial use a tiny placeholder loop; Knight and Ice share one |
| Roll | Not there: no key, no movement. Only a sound and an unused animation hook |
| Swim | Not there: nothing ever switches it on. The pack has no swim animation |

## 1. Map (Merged4)

1. **Ice area:** lower it; flow both protruding corners into the main map's border; remove the leftover wall strips;
   turn the entrance into a clear gradual ramp; no grass poking through; snowy ground around the ice circle; better
   icicles; frost increasing as you approach.
2. **Amber forest:** larger radius, same gradual blend in ground and trees.
3. **Celestial arena:** move diagonally out of the corner, equally far from both walls; hide it with more trees.
4. **Fire entrance:** real bars, a deep passage behind them, red glow matching the boss mood.
5. **Rough and steep edges** elsewhere (Jehad's note).

Check: screenshots of each spot, drop tests, walk from spawn to every boss, you look at it.

## 3. Game feel (Merged5)

1. **Music follows the world:** volume blends by position, at the same rate as the mood and colours. A track for every boss.
2. **Roll:** key and movement; no inhale, attack or other action during it; keeps run momentum; uses the pack's
   Dodge clips, blended into the other animations.
3. **Swim:** movement and animation (made by us), swim sound, splash; faster when sprinting; all powers usable
   while swimming. Bubbles only if easy. Lake depth still to be checked.

## 4. UI and ending (Merged6)

1. Redesign HUD and menus around your art (prompts below). The third power gets an ice icon; "no power" stops using it.
2. **Heart gate:** the four boss pieces go into the lake gate, which opens the end portal. I stop here and ask you for
   art direction first. (A heart has four chambers: two atria and two ventricles.)

## 5. Ship

Your test run of all four bosses, then Windows build (Build Settings still lists only the old `Echoheart` scene),
profiler capture, backup video, report, credits.

Each step is tested in play before you see it. No agents unless a job is clearly separate; Sonnet if so.

## 6. Very last, only if everything above is done

- Fire boss: the cracks left in the ground do slight damage (the counterpart to slippery ice).

## Art prompts for ChatGPT

These avoid naming other games so the art stays original. Send back the PNG files.

**Hearts**

```
Game UI icon sheet, transparent background, three icons in one row with wide spacing, each centred in a square.
A heart-shaped health icon for a cosy stylized fantasy survival adventure about a small round spirit.
Soft rounded chunky shape, thick dark teal outline, gentle hand-painted shading, one small glossy highlight,
readable at 32 pixels. Icon 1: full heart, warm coral red. Icon 2: the same heart empty, dark slate inside.
Icon 3: the same heart as a bonus heart, warm gold. Identical size and outline on all three. No text.
```

**Power icons**

```
Game UI icon sheet in the same style as the hearts, transparent background, four icons in one row with wide spacing.
Thick dark teal outline, soft hand-painted shading, bold simple silhouettes readable at 48 pixels.
1: a short rounded sword (silver and mint). 2: a lively flame (orange and gold). 3: an ice crystal shard
(pale blue and white). 4: no power, a soft empty swirl of air (muted grey-green). No text, no frames.
```

**Logo**

```
Logo for an original game called "ECHOHEART". Spell it exactly E-C-H-O-H-E-A-R-T. Cosy stylized fantasy adventure.
Rounded hand-crafted lettering in cream and warm gold with a dark teal outline. A glowing heart split into four
coloured pieces (stone amber, fire orange, frost blue, star violet) sits above or inside the lettering.
Transparent background, wide format, no other text, no characters.
```
