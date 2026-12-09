# ECHOHEART

*Borrow their powers. Restore your world.*

A short third-person 3D ability-copying adventure made in Unity for **SWE 402 Game Programming** (KFUPM, Term 261).
An adventurer explores an island, inhales enemies to copy **Sword**, **ICE**, or **Fire**, and finds hidden rewards.
The current merged scene has four independent guardians whose Heart pieces awaken the lake portal.

## Current merged scene

Open [Echoheart_Merged3.unity](Assets/_Project/merged/Scenes/Echoheart_Merged3.unity),
or use **Echoheart → Merged → Open Merged3** in Unity. Four independent guardians,
Sword / ICE / Fire, region and battle music with crossfades, a connected snow biome,
heart containers and a colored atlas are included. Merged2 remains available.
Combined scene work is grouped in
[Assets/_Project/merged](Assets/_Project/merged/README.md).

The published v0.2 milestone release and the default Build Settings still use
the earlier Echoheart.unity scene. Select Merged3 explicitly when making a build.

## Team

| Member | Role |
|---|---|
| Muhammad Jaddoua | Combat, enemy & boss AI, health/damage, core contracts |
| Tariq Alothman | Player movement, camera, inhale, HUD, scene integration & builds |
| Jehad Alharbi | Level layout, collectibles & secrets, game flow & menus, audio |

*(Roles per the Milestone 2 plan; final split confirmed at the 14 Nov team meeting.)*

## Controls (planned)

| Input | Action |
|---|---|
| WASD | Move |
| Mouse | Camera |
| Space | Jump |
| Left click | Attack with current power |
| Hold right click | Inhale (copy an enemy's power) |
| E | Interact |
| Esc | Pause |

## Setup

1. Install **Unity 6000.3.27f1** via Unity Hub (with Windows Build Support) and **Git LFS** (`git lfs install`).
2. `git clone https://github.com/Muhammad-Jaddoua/ECHO-HEART`
3. Open the folder in Unity Hub → **Echoheart → Merged → Open Merged3**. Wait for any character restoration/import to finish, then press Play.

## Build

`File → Build Profiles → Windows` → select only `Assets/_Project/merged/Scenes/Echoheart_Merged3.unity` in the scene list → Build into `Builds/` (git-ignored).
Builds for each milestone are attached to the GitHub Release for that tag.

## Jehad world, UI and audio checkpoint

The combined review scene is [`Jehad_V1.27.unity`](Assets/_Project/Scenes/Jehad/Jehad_V1.27.unity).
It contains Jehad's world, collectibles/secrets, flow, menus, music, SFX and VFX
with the historical movement-only review player. The production player is
integrated in Echoheart, Merged2 and Merged3; see the merged folder for current scene work.

Contribution, validation evidence and integration details: [`docs/jehad/README.md`](docs/jehad/README.md).

Tariq and Mohammed: start with the [integration handoff](docs/jehad/INTEGRATION.md) for player/combat bindings, event ownership, retry rules and joint tests.

## Docs

- Proposal: [`docs/phase1/echoheart_proposal.pdf`](docs/phase1/echoheart_proposal.pdf)
- Design reference: [`docs/reference/game-design.md`](docs/reference/game-design.md)
- Architecture: [`docs/reference/architecture.md`](docs/reference/architecture.md)
- Milestone 2 plan: [`docs/plan/milestone2-plan.md`](docs/plan/milestone2-plan.md)
- Contributing / workflow: [`CONTRIBUTING.md`](CONTRIBUTING.md)
- Asset credits: [`docs/ASSET_CREDITS.md`](docs/ASSET_CREDITS.md)
