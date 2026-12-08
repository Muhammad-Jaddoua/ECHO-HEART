# Game-feel and atmosphere plan (draft for review, Tue 8 Dec)

Nothing below is built yet. Mark each part **yes / no / change**, and answer the questions at the end.

## Summary

| Order | Part | You will notice | Rough time | New map affects it? |
|---|---|---|---|---|
| 0 | Setup: one `Atmosphere` prefab | Nothing yet | 10 min | Built for it |
| 1 | Look | Richer colour, smoother edges, depth in the distance | 20 min | Fog distance only |
| 2 | Bush wobble and rustle (new) | Bushes shake and rustle when anything brushes them | 40 min | Depends how bushes are placed |
| 3 | Game feel | Camera shake, low-health warning, squash on jump and land | 30 min | No |
| 4 | Mood | Each region, the boss fight and the Heart have their own atmosphere | 40 min | **Yes: region positions** |
| 5 | Ambience | Cloud shadows, better nature loops, wind in the grass | 15 to 80 min | Wind: yes |

Parts 0 to 3 are about 1 h 40 min. That runs past the 21:00 content freeze, so either the freeze moves or we cut.

## 0. Setup

- Put every scene-level setting in one prefab: post-processing volume, fog, sky, ambient light, camera anti-aliasing
  and (later) region effects. A small component applies them when the scene starts.
- Result: adding the look to Tariq's new map is dragging in one prefab.
- Work in `AnimationPolish_V5`. Take "before" pictures from fixed spots first.

## 1. Look

| Change | Starting value |
|---|---|
| Tonemapping | Neutral |
| Colour | Contrast +10, saturation +12 |
| Split tone | Cool shadows, warm highlights, subtle |
| Vignette | Light (about 0.22) |
| Bloom | Keep as it is |
| Anti-aliasing | SMAA on the camera |
| Fog | Starts about 50 m (now 140 m), ends about 280 m, colour matched to the horizon |
| Sky and ambient | Our own gradient sky; sky, horizon and ground ambient colours instead of one flat colour |

- **You approve:** before and after pictures from the same spots.
- **Risk:** tonemapping shifts colours already tuned (flame, inhale, hit flash). I re-check them.

## 2. Bush wobble and rustle

- **How:** the bushes are drawn by one script (`InstancedFoliageV12`) that knows each bush's position. When a
  character comes close, only those bushes tilt away, spring back and settle. They do not need to become separate
  objects, and untouched bushes cost nothing extra.
- **Who triggers it:** the player, all normal enemies and the boss. Bigger characters shake more.
- **Sound:** a quiet rustle at the bush, with slight pitch variation and a minimum gap so a patch is not noisy.
  A few leaf flecks fly off.
- **No change to movement or collision.** Bushes stay walk-through.
- **You approve:** 2 or 3 rustle sounds by ear before I wire one in. I look in your downloaded packs first.
- **Overlap:** bush wiggle was on Tariq's list. Tell Tariq we are doing it.
- **New map:** if it places bushes as normal objects, I add a small component for those instead.

## 3. Game feel

| Event | Effect |
|---|---|
| Boss slam | Strong, short camera shake |
| Boss defeat | Longer, softer rumble while the body breaks up |
| Player hit | Small sharp shake (on top of the existing freeze and flash) |
| Health 2 or less (of 5) | Red edge that pulses, faster at 1 |
| Jump and land | Squash and stretch on the hero model; slightly bigger landing dust (dust already exists) |

- Shake uses Cinemachine. It never moves the player or changes aim.
- **You approve:** by playing it. All strengths are adjustable numbers.

## 4. Mood

| Where / when | Atmosphere |
|---|---|
| Meadow | Warm, floating pollen |
| Amber woods | Orange tint, falling leaves |
| Lake | Teal tint, fireflies |
| Pine woods | Cooler, thin mist |
| Alpine | Pale and cold, snow |
| Boss fight | Darker, stronger vignette, rising embers; clears on win or retry |
| Heart restored | World starts slightly muted, colour floods back over about 2 s |

- **New map risk:** regions are chosen from hard-coded map positions (`EnvironmentMusicV15`). Music has the same
  problem. Region moods should wait until the new map is in.
- **Heart moment:** the completion screen appears at once and would hide the colour flood. It needs a delay of about
  2.5 s, which touches the session menu code.

## 5. Ambience

| Item | Notes | Time |
|---|---|---|
| Drifting cloud shadows | A moving light pattern on the sun. Cheap. | 15 min |
| Better forest, water and alpine air loops | Replaces the three generated loops. You pick by ear; may need a download. | 20 min |
| Wind in grass and bushes | Needs our own foliage shader. Riskiest; first to cut. | 45 min or more |

## Not doing

Depth of field, motion blur, chromatic aberration (they make fights harder to read). No gameplay changes.

## Checks for every part

- Console clean, Play-mode test, pictures or sounds for your approval before any commit.
- Frame-time comparison before and after part 1 and part 4, which can feed the profiler evidence in the report.

## Questions for you

1. Which parts, and in what order? Suggested if time is short: 0, 1, 2, 3.
2. Heart moment: do you want the world slightly muted until the Heart is restored?
3. Should grass bend underfoot too, or only bushes?
4. Do you want a "camera shake" on/off switch in settings (about 15 min more)?
