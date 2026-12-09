# Merged3 validation — 9 December 2026

| Check | Result |
|---|---|
| Biome, context, heart layout, traction and music mix | PASS — 26,196 compiled C# assertions, including rapid region reversals, equal-power weight conservation, immediate battle priority, return to exploration and invalid timing. |
| Four independent bosses | PASS — 939 compiled C# assertions over all 24 defeat orders, duplicate rewards, death/retry, new game and legacy Guardian completion. |
| Scene/dependency checks | PASS — over 21,000 checks: scene IDs, metadata uniqueness, system bindings, 12 assigned soundtrack slots with actual Ogg payloads, music restore checksums, hero atlas, relocated navigation and prior-scene isolation. |
| Source syntax and project namespaces | PASS — Editor/Player configurations, zero findings. This does not check Unity API binding. |
| Previous scenes and terrain assets | PASS — Merged and Merged2 match the incoming main revision. Biome changes use cloned runtime data and new meshes. |
| Native Unity compile, shader import, playthrough and listening | NOT RUN — Unity Editor is unavailable in this executor. Visual quality, physics, navigation, audio loudness and crossfade listening require native review. |

Run from the repository root:

- `python Assets/_Project/merged/Tools/validate_merged3.py`
- `dotnet run --project Assets/_Project/merged/Tools/Tests/ProgressTests.csproj --configuration Release`
- `dotnet run --project Assets/_Project/merged/Tools/Audit/Merged2Audit.csproj --configuration Release -- .`

## Native review route

1. Open **Echoheart → Merged → Open Merged3**. Allow character restoration to
   finish. Confirm a clear Console and the hero's colored outfit before/after damage.
2. Walk meadow → Amber grove → foothills from multiple directions. Inspect the
   ground edges, planted tree bases, collision, mountain contact and shadows.
3. Walk into Frostveil directly through the meadow. Inspect the graded ground,
   mixed green/white cedar belt, cave entrance, stream and marked ice. Brake and
   reverse direction on ice, jump off it, leave it and retry after death.
4. Listen while crossing every area border, stopping on the border, quickly
   reversing direction, pausing and setting Music to zero. Start each boss from
   a new run and inspect battle entry, retreat, defeat, death and retry fades.
5. Check heart containers with damage, healing, all four boss rewards and relic
   maximum-health bonuses. Inspect ten-to-eleven wrapping, reduced motion and
   the pulse setting. No health bar or Pause button should appear in the HUD.
6. Expand the colored atlas with M. The secret entrance/layout/guardian must not
   appear on the island chart. Enter the grotto, exit and die/retry inside it;
   the chart must follow the player's current location without leaking the grotto
   into the island chart, including if leaving while a chart is still being built.
7. Test 1280×720, 1920×1080 and ultrawide with minimum/maximum UI and map sizes;
   all settings tabs, saved adventure options and Restore Defaults; keyboard/menu
   focus; Esc pause; all four bosses in two orders; lake completion. Run
   **Check Merged3 live systems** while the hero is idle, then make a Windows build.
