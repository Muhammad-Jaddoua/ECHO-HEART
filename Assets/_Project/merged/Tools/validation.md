# Merged2 validation — 9 December 2026

| Check | Result |
|---|---|
| Independent guardian progression | PASS — 939 compiled C# assertions across all 24 defeat orders, duplicate events, main-area retry, new game and one-shot completion. The original Guardian completion rule is checked separately. |
| Existing compiled regression suites | PASS — all 15 suites, 9,436 assertions (flow, world/audio/chests, menus/navigation, layout, notifications, telegraphs, objectives, relics, preferences, vitality, title vista, chest reveal, movement/hurt feedback and formatting). |
| New/changed source syntax and project namespaces | PASS — Editor and Player C# 9 configurations, no syntax/import findings. This is not Unity API binding. |
| Character payloads | PASS — 13 local binary FBX files; SHA-256 and size match the restore manifest and existing approved originals/LFS object IDs. Git reuses those LFS objects. The pinned HTTPS source returned HTTP 200 for the Rogue model. |
| Editor model restoration | Source checked — restores missing/LFS-pointer files, verifies size and checksum, preserves metadata and provides cancellation/retry. Native Editor download/import behavior remains unverified. |
| Scene and asset references | PASS — local scene IDs resolve; GUIDs are unique; metadata exists; portable prefabs/controllers reference the local model subset. |
| Scene isolation | PASS — the prior merged scene is byte-identical after relocation; the original Echoheart scene, existing character prefabs and Build Settings were not changed. |
| Progression ownership | PASS — no RealmSeal, legacy EchoHeartPieces or legacy EchoPortal in Merged2; old final-arena trigger disabled and detached from flow. The single-boss objective arrow is removed. |
| Interface requirements | PASS — ICE identity retains serialized enum value 2; snowflake presentation; no HUD Pause button; Esc handling and M atlas toggle present. |

The archived V1.27 aggregate snapshot validator stops at its hardcoded
pre-December-8 WorldFeedback source hash. That shared feedback file is unchanged
by Merged2. Its 15 compiled model suites and namespace audit completed
successfully; the obsolete aggregate snapshot is not reported as passing.

The Unity Editor is unavailable in this executor. Native compilation, imported
mesh rendering, Play mode physics/navigation, UI appearance, audio, performance
and Windows builds have not been verified here. The Editor validation commands
and the ordered playthrough route are documented in the merged README.

Reproducible checks, from the repository root:

- python Assets/_Project/merged/Tools/validate_merged2.py
- dotnet run --project Assets/_Project/merged/Tools/Tests/ProgressTests.csproj --configuration Release
- dotnet run --project Assets/_Project/merged/Tools/Audit/Merged2Audit.csproj --configuration Release -- .
