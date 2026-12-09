# Asset Credits

Every third-party asset in the build. Add a row in the same commit that imports it.

Echo Heart HUD (`Assets/_Project/merged/Resources/Merged4/Echo`): the four chamber pieces, normal and
activated, were generated with ChatGPT image generation from the team's own description of the game (9 Dec 2026),
then cut out and fitted into an anatomical heart outline drawn by the project's own script.

Merged2 reuses the approved character and animation subset listed below in
Assets/_Project/merged/Art/Models. These reuse the existing Git LFS payloads;
the Editor can restore missing payloads from pinned, checksum-verified originals.
Their authors and licences are unchanged. The faceted Echoheart
logo, ICE/Sword/Fire/relic UI marks, atlas and interface layout are original
project graphics implemented as resolution-independent UI geometry.

Merged3 reuses the existing project music listed below and the KayKit Rogue
color atlas. Its heart-container graphics, four-echo logo detailing, colored
atlas, biome color mesh, cedar geometry and meltwater surface are original
project work. No new third-party pack or music download is introduced.

| Asset | Author | Source URL | License | Used for | Added in |
|---|---|---|---|---|---|
| Nature Kit 2.1 (15 selected models) | Kenney | https://kenney.nl/assets/nature-kit | CC0 1.0; included LICENSE.txt | Trees, grass, bushes, flowers, mushrooms, rocks, log, stump, grotto arch in Jehad V1.1 | Jehad_V1.1 |
| Forest Nature Pack (18 selected models and shared gradient atlas) | Kay Lousberg | https://kaylousberg.itch.io/kaykit-forest | CC0 1.0; included LICENSE.txt | Textured trees, autumn variants, shrubs, grass and rocks in Jehad V1.2; derived distant tree LODs | Jehad_V1.2 |
| KayKit Adventurers 2.0 (Rogue, Knight, one-handed sword) | Kay Lousberg | https://kaylousberg.itch.io/kaykit-adventurers | CC0 1.0; included License.txt | Player model; sword enemy (retinted, with added eye glow) | AnimationPolish_V1 |
| KayKit Character Animations 1.1 (Rig_Medium) | Kay Lousberg | https://kaylousberg.itch.io/kaykit-character-animations | CC0 1.0 | Player and sword enemy animations | AnimationPolish_V1 |
| Stan - The Golem | Shyr | https://shyr.itch.io/stan-the-golem | CC0 1.0 (stated on the asset page) | Knight boss (stock textures) and fire, ice and celestial boss variants (retinted) | AnimationPolish_V1 |
| Golden Dragon Slayer sword (from "Dragons & Mythical Beasts"); AI-generated (image-to-3D), per the pack's README | Stuffin3D | https://stuffin3dcom.itch.io/free-dragon-3d-models | CC0 1.0; included LICENSE-CC0.txt | Player's sword while holding the Sword power (decimated, 1024 px textures) | AnimationPolish_V1 |
| Lava Dragonet (same pack); AI-generated (image-to-3D), per the pack's README | Stuffin3D | https://stuffin3dcom.itch.io/free-dragon-3d-models | CC0 1.0; included LICENSE-CC0.txt | Fire enemy (decimated; skeleton and animations added by the team in Blender) | AnimationPolish_V1 |
| 80 CC0 creature SFX (2 clips) | rubberduck | https://opengameart.org/content/80-cc0-creature-sfx | CC0 1.0 | Player hurt and enemy warning sounds | AnimationPolish_V3 |
| RPG Essentials SFX (free), 18 clips, silent lead-ins trimmed | Leohpaz | https://leohpaz.itch.io/rpg-essentials-sfx-free | Free download; licence text not confirmed | Attack, movement, power and reward sounds | AnimationPolish_V3 |
| Free Fantasy Music Pack (5 loops) | TomMusic | https://tommusic.itch.io | Free download; licence text not confirmed | Region and boss music | AnimationPolish_V3 |
| KayKit Skeletons 1.1 (Skeleton Mage, staff, texture; cloth recoloured navy, glowing eyes added) | Kay Lousberg | https://kaylousberg.itch.io/kaykit-skeletons | CC0 1.0; included License.txt | Ice enemy | AnimationPolish_V4 |

Sounds in `Assets/_Project/Audio/SFX/Polish` that the team generated or edited (AnimationPolish_V4): `Fire` and
`SlamWarning` are synthesised (no samples). `Slam` is the second hit of Leohpaz's `30_Earth_02`, cut out on its own.
`BossDefeat` mixes four Leohpaz RPG Essentials clips. The three `Step*` clips are filtered to sound softer.


Pinned download mirror, original file checksums, and conversion details:
`Assets/ThirdParty/KenneyNatureKit/PROVENANCE.json`. Source art is Kenney's,
not original team art. Native meshes preserve the OBJ geometry; grass and leaf
materials have warmer green tints, recorded in the provenance file.

KayKit provenance: `Assets/ThirdParty/KayKitForest/PROVENANCE.downloads.json`.
Source geometry, normals and UVs are retained in the full-resolution meshes;
distant tree LODs are derived with Blender. The original forest atlas is unchanged.

Engine/packages: Unity 6 (URP, Input System, Cinemachine, ProBuilder, AI Navigation). Unity Technologies.

Atmosphere (AnimationPolish_V5): the sounds in `Assets/_Project/Audio/SFX/Atmosphere` (4 bush rustles, 10 area loops)
and the sprites in `Assets/_Project/Materials/Atmosphere` were synthesised by script for Echoheart; no third-party
source material.

## Project-original V1.5 presentation

The six environment/Guardian music loops, three ambience loops, and 23 sound effects in
`Assets/_Project/Audio/*/Jehad/V1_5` were generated for Echoheart from original note arrangements,
waveforms and filtered noise. No external recordings, samples, melodies or third-party audio packs
were imported. Reproducible source: `Tools/Jehad/V1_5/build_audio.py` (seed 40215); checksums and
signal-analysis evidence: `docs/jehad/versions/Jehad_V1.5.audio.json`. These are project-original
assets, not an additional third-party license entry. The hinged chest, arched lid/band meshes,
particle shader and effects configuration are also original project work; existing material
colors and nature-pack credits above still apply.
