"""Validate the scene, portable character dependencies and serialized bindings."""
from pathlib import Path
import hashlib
import json
import re
import sys
import uuid

ROOT = Path(__file__).resolve().parents[4]
MERGED = ROOT / 'Assets/_Project/merged'


def main():
    if '--finalize' in sys.argv:
        scene = MERGED / 'Scenes/Echoheart_Merged2.unity'
        text = scene.read_text()
        for a, b in [('FlowMenuV117', 'FlowMenuMerged2'), ('TitleVistaV117', 'TitleVistaMerged2')]:
            text = text.replace('Echoheart.UI.' + a, 'Echoheart.UI.' + b)
        parts = re.split(r'(?=^--- !u!)', text, flags=re.M)
        removed = set()
        for part in parts:
            if 'Assembly-CSharp::Echoheart.UI.ObjectiveGuideV112' in part:
                removed.add(re.search(r'^--- !u!\d+ &(\d+)', part, re.M)[1])
        kept = []
        for part in parts:
            found = re.match(r'--- !u!\d+ &(\d+)', part)
            if found and found[1] in removed: continue
            for ident in removed:
                part = part.replace('  - component: {fileID: ' + ident + '}\n', '')
            kept.append(part)
        text = ''.join(kept)
        if '_portalSwirl:' not in text:
            text = text.replace('  _portalAwake: {fileID: 481818649}', '  _portalAwake: {fileID: 481818649}\n  _portalSwirl: {fileID: 808908715}')
        scene.write_text(re.sub(r'\bBow\b', 'ICE', text))
        for p in [MERGED] + sorted(MERGED.rglob('*')):
            if p.name.startswith('.') or p.name.endswith('.meta') or '__pycache__' in p.parts or 'bin' in p.parts or 'obj' in p.parts:
                continue
            meta = p.with_name(p.name + '.meta')
            if not meta.exists():
                guid = uuid.uuid5(uuid.NAMESPACE_URL, 'echoheart-merged2/' + str(p.relative_to(ROOT))).hex
                text = 'fileFormatVersion: 2\nguid: ' + guid + '\n'
                if p.is_dir():
                    text += 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'
                meta.write_text(text)

    checks = 0
    def check(value, message):
        nonlocal checks
        checks += 1
        if not value:
            raise AssertionError(message)

    scene = (MERGED / 'Scenes/Echoheart_Merged2.unity').read_text()
    old_scene = (MERGED / 'Scenes/Echoheart_Merged.unity').read_bytes()
    check(hashlib.sha256(old_scene).hexdigest() == 'b99cae2d2bcaf5660b1adb7a7decfc8f0716b71632cc1f9f32ca26765747eea4',
          'Relocated baseline scene changed.')
    metas = {}
    for p in (ROOT / 'Assets').rglob('*.meta'):
        if 'bin' in p.parts or 'obj' in p.parts: continue
        found = re.search(r'^guid: ([a-f0-9]{32})', p.read_text(errors='replace'), re.M)
        if found:
            check(found[1] not in metas, 'Duplicate GUID: ' + str(p))
            metas[found[1]] = p
    for p in MERGED.rglob('*'):
        if p.name.startswith('.') or p.name.endswith('.meta') or '__pycache__' in p.parts or 'bin' in p.parts or 'obj' in p.parts: continue
        check(p.with_name(p.name+'.meta').exists(), 'Missing metadata: '+str(p))

    models = list((MERGED/'Art/Models').rglob('*.fbx'))
    check(len(models) == 13, 'Wrong portable model subset.')
    manifest = json.loads((MERGED/'Art/Models/manifest.json').read_text())['files']
    entries = {item['path']: item for item in manifest}
    check(len(entries) == len(manifest) == 13, 'Wrong character restore manifest.')
    for p in models:
        check(p.read_bytes().startswith(b'Kaydara FBX Binary'), 'LFS pointer or corrupt FBX: '+str(p))
        original = ROOT/'Assets/ThirdParty'/p.relative_to(MERGED/'Art/Models')
        source = original.read_bytes()
        expected = re.search(rb'oid sha256:([a-f0-9]{64})', source)
        expected = expected[1].decode() if expected else hashlib.sha256(source).hexdigest()
        check(hashlib.sha256(p.read_bytes()).hexdigest() == expected, 'Model payload differs: '+str(p))
        entry = entries.get(p.relative_to(MERGED/'Art/Models').as_posix())
        check(entry is not None and entry['sha256'] == expected and entry['size'] == p.stat().st_size,
              'Restore manifest does not match approved payload: '+str(p))
    restore = (MERGED/'Editor/Merged2ModelRestore.cs').read_text()
    check('SHA256.Create()' in restore and '_current.size' in restore and 'GuardPlayMode' in restore,
          'Missing model restore integrity/play guard.')
    check('4e943a860dc85570800c68d0425811e4f0f5d1f6/Assets/ThirdParty/' in restore,
          'Model source is not pinned to the approved originals.')
    oldmodels = {re.search(r'^guid: (\w+)', p.with_name(p.name+'.meta').read_text(), re.M)[1] for p in (ROOT/'Assets/ThirdParty').rglob('*.fbx')}
    for p in list((MERGED/'Prefabs').rglob('*.prefab')) + list((MERGED/'Art/Animations').glob('*.controller')):
        check(not oldmodels.intersection(re.findall(r'guid: (\w+)', p.read_text())), 'Portable prefab/controller references an LFS model: '+str(p))
    # All Unity IDs remain strings (many exceed 2^53).
    blocks = {}
    for b in re.split(r'(?=^--- !u!)', scene, flags=re.M):
        m = re.match(r'--- !u!\d+ &(\d+)', b)
        if m:
            check(m[1] not in blocks, 'Duplicate local file ID.')
            blocks[m[1]] = b
    for ident in re.findall(r'\{fileID: (\d+)\}', scene):
        check(ident == '0' or ident in blocks, 'Dangling scene reference '+ident)
    check('m_IsActive: 0' in blocks['1177212339'], 'Legacy prerequisite barrier starts active.')
    check('m_Enabled: 0' in blocks['31000202'], 'Legacy final-only arena trigger is active.')
    check('_arena: {fileID: 0}' in blocks['31000011'], 'Flow still owns the legacy arena retry latch.')
    for cls in ['Echoheart.World.RealmSeal', 'Echoheart.World.EchoHeartPieces', 'Echoheart.World.EchoPortal']:
        check(cls not in scene, 'Duplicate legacy progression owner: '+cls)
    check('Echoheart.UI.FlowMenuMerged2' in scene, 'New interface is not bound.')
    check('Echoheart.UI.TitleVistaMerged2' in scene, 'New title vista is not bound.')
    check('Echoheart.UI.ObjectiveGuideV112' not in scene, 'Legacy single-boss objective marker remains.')
    world = (MERGED/'Scripts/World/Merged2World.cs').read_text()
    check('.EnterArena(' not in world, 'Independent bosses must not latch final-arena flow.')
    check('progress.Complete' in world and 'GameEvents.RaiseBossDefeated()' in world, 'Missing all-four completion bridge.')
    check('_isMainBoss: 0' in (MERGED/'Prefabs/Boss/CorruptedGuardian.prefab').read_text(), 'Copied boss base is not independent.')
    check('_displayName: ICE' in (MERGED/'Data/Abilities/Ability_ICE.asset').read_text(), 'ICE identity missing.')
    check('_type: 2' in (MERGED/'Data/Abilities/Ability_ICE.asset').read_text(), 'Serialized ability compatibility changed.')
    hud = (MERGED/'Scripts/UI/UiHudMerged2.cs').read_text()
    check('\"ICE\"' in hud and 'Merged2Sigil.Mark.Ice' in hud, 'ICE label/icon missing.')
    check('ui.Button(' not in hud and 'Pause shortcut' not in hud, 'HUD contains a Pause button.')
    check('keyboard.escapeKey.wasPressedThisFrame' in (MERGED/'Scripts/UI/FlowMenuMerged2.cs').read_text(), 'Esc pause is missing.')
    check('Keyboard.current.mKey.wasPressedThisFrame' in hud, 'Map toggle missing.')
    check(not (ROOT/'Assets/_Project/Scenes/Echoheart_Merged.unity').exists(), 'Merged baseline was left outside merged folder.')
    print(json.dumps({'result':'PASS','checks':checks,'binary_models':len(models),'scene_objects':len(blocks),
                      'native_unity_playthrough':'not run; Unity Editor is unavailable in this executor'}, indent=2))


if __name__ == '__main__':
    main()
