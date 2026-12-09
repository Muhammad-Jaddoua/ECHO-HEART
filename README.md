# ECHOHEART

*Borrow their powers. Restore your world.*

A short third-person 3D ability-copying adventure made in Unity for **SWE 402 Game Programming** (KFUPM, Term 261).
An adventurer explores an island, inhales enemies to copy **Sword**, **ICE**, or **Fire**, and finds hidden rewards.
The current merged scene has four independent guardians whose Heart pieces awaken the lake portal.

## Current scene (final build)

Open [Echoheart_Merged5.unity](Assets/_Project/merged/Scenes/Echoheart_Merged5.unity). Four guardians (Stone Knight, Cinder Colossus,
Frost Warden, Celestial Sentinel) can be fought in any order; each has a weakness shown in its health bar and uses the
same three attacks (shot, slam, charge). Their four Echoes open the lake portal, and walking into it ends the game.
Earlier steps (Merged2 to Merged4) stay in the repo for comparison. Scene work is grouped in
[Assets/_Project/merged](Assets/_Project/merged/README.md). Final-build details: [docs/phase3/final_report.md](docs/phase3/final_report.md).

Merged5 is the only scene in Build Settings.

## Team

| Member | Role |
|---|---|
| Muhammad Jaddoua | Combat, enemy & boss AI, health/damage, core contracts |
| Tariq Alothman | Player movement, camera, inhale, HUD, scene integration & builds |
| Jehad Alharbi | Level layout, collectibles & secrets, game flow & menus, audio |

*(Roles per the Milestone 2 plan; final split confirmed at the 14 Nov team meeting.)*

## Controls

| Input | Action |
|---|---|
| WASD / left stick | Move |
| Mouse / right stick | Camera |
| Shift | Run |
| Space | Jump |
| Left Ctrl / gamepad B | Roll |
| Hold right click | Inhale (copy an enemy's power) |
| Left click | Use the held power |
| E | Interact |
| M | Map |
| Esc | Pause |

## Setup

1. Install **Unity 6000.3.27f1** via Unity Hub (with Windows Build Support) and **Git LFS** (`git lfs install`).
2. `git clone https://github.com/Muhammad-Jaddoua/ECHO-HEART`
3. Open the folder in Unity Hub, then open `Assets/_Project/merged/Scenes/Echoheart_Merged5.unity`. Wait for any character restoration/import to finish, then press Play.

## Build

`File → Build Profiles → Windows` → select only `Assets/_Project/merged/Scenes/Echoheart_Merged5.unity` in the scene list → Build into `Builds/` (git-ignored).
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
