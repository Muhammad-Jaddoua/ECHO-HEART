"""Author the isolated Merged2 asset set from the checked-out, LFS-hydrated baseline.

This is a one-time migration, not one of the world/prefab generators. Existing
merged content is relocated without changing GUIDs. New assets get stable GUIDs.
"""
from pathlib import Path
import re
import shutil
import uuid

ROOT = Path(__file__).resolve().parents[4]
OUT = ROOT / 'Assets/_Project/merged'


def guid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'echoheart-merged2/' + str(path)).hex


def meta(path):
    return path.with_name(path.name + '.meta')


def blocks(text):
    return re.split(r'(?=^--- !u!)', text, flags=re.M)


def main():
    if (OUT / 'Scenes/Echoheart_Merged2.unity').exists():
        raise SystemExit('Merged2 already exists; refusing to overwrite its authored scripts or scene.')
    original = ROOT / 'Assets/_Project/Scenes/Echoheart_Merged.unity'
    saved = OUT / 'Scenes/Echoheart_Merged.unity'
    source = original if original.exists() else saved
    scene = source.read_text()
    mapping = {}
    copies = []
    groups = [
        ('Assets/ThirdParty', 'Art/Models', ('*.fbx',)),
        ('Assets/_Project/Animations', 'Art/Animations', ('*.controller', '*.mask')),
        ('Assets/_Project/Prefabs/Player', 'Prefabs/Player', ('*.prefab',)),
        ('Assets/_Project/Prefabs/Enemies', 'Prefabs/Enemies', ('*.prefab',)),
        ('Assets/_Project/Prefabs/Boss', 'Prefabs/Boss', ('*.prefab',)),
        ('Assets/_Project/Prefabs/World/Jehad/V1_4', 'Prefabs/Sources', ('*.prefab',)),
        ('Assets/_Project/Data/Abilities', 'Data/Abilities', ('*.asset',)),
        ('Assets/_Project/Data/Enemies', 'Data/Enemies', ('*.asset',)),
        ('Assets/_Project/Data/Boss', 'Data/Boss', ('*.asset',)),
    ]
    for src, dest, patterns in groups:
        for pattern in patterns:
            for p in sorted((ROOT / src).rglob(pattern)):
                q = OUT / dest / p.relative_to(ROOT / src)
                if q.name == 'Ability_Bow.asset':
                    q = q.with_name('Ability_ICE.asset')
                old = re.search(r'^guid: (\w+)', meta(p).read_text(), re.M)[1]
                mapping[old] = guid(q.relative_to(ROOT))
                copies.append((p, q))

    def rewrite(text):
        return re.sub(r'(?<=guid: )[a-f0-9]{32}', lambda m: mapping.get(m[0], m[0]), text)

    for p, q in copies:
        q.parent.mkdir(parents=True, exist_ok=True)
        if p.suffix == '.fbx':
            if p.read_bytes()[:40].startswith(b'version https://git-lfs'):
                raise SystemExit('Run git lfs install --local and git lfs pull before authoring: ' + str(p))
            shutil.copyfile(p, q)
        else:
            text = rewrite(p.read_text())
            if q.name == 'Ability_ICE.asset':
                text = text.replace('m_Name: Ability_Bow', 'm_Name: Ability_ICE').replace('_displayName: Bow', '_displayName: ICE')
            if q.name == 'CorruptedGuardian.prefab':
                text = text.replace('_isMainBoss: 1', '_isMainBoss: 0')
            q.write_text(text)
        meta(q).write_text(rewrite(meta(p).read_text()))

    # Clone the proven menu controller/settings/navigation, then style the new
    # scene's copies. The previous menus and scene references are unchanged.
    ui = ROOT / 'Assets/_Project/Scripts/UI/Jehad'
    types = {
        'FlowMenuV117': ('V1_17', 'FlowMenuMerged2'),
        'MenuScreensV117': ('V1_17', 'MenuScreensMerged2'),
        'UiCancelV117': ('V1_17', 'UiCancelMerged2'),
        'TitleVistaV117': ('V1_17', 'TitleVistaMerged2'),
        'UiFactoryV17': ('V1_7', 'UiFactoryMerged2'),
    }
    replacements = {a: b for a, (_, b) in types.items()}
    replacements['UiHudV115'] = 'UiHudMerged2'
    for old, (folder, new) in types.items():
        p = ui / folder / (old + '.cs')
        q = OUT / 'Scripts/UI' / (new + '.cs')
        q.parent.mkdir(parents=True, exist_ok=True)
        oldguid = re.search(r'^guid: (\w+)', meta(p).read_text(), re.M)[1]
        mapping[oldguid] = guid(q.relative_to(ROOT))
        text = p.read_text()
        for a, b in replacements.items():
            text = text.replace(a, b)
        text = text.replace('new UiHudMerged2(_ui,_safe,()=>_flow.Pause())', 'new UiHudMerged2(_ui,_safe,_flow)')
        text = text.replace('Corrupted Guardian', 'Celestial Sentinel').replace('CORRUPTED GUARDIAN', 'CELESTIAL SENTINEL')
        text = text.replace('the Guardian', 'the Celestial Sentinel').replace('Restore the Island Heart', 'Return to the lake portal')
        q.write_text(text)

    original_data = ROOT / 'Assets/_Project/Scenes/Echoheart_Merged'
    new_data = OUT / 'World/Echoheart_Merged'
    new_data.parent.mkdir(parents=True, exist_ok=True)
    saved.parent.mkdir(parents=True, exist_ok=True)
    if original.exists():
        shutil.move(original, saved)
        shutil.move(meta(original), meta(saved))
    if original_data.exists():
        shutil.move(original_data, new_data)
        if meta(original_data).exists():
            shutil.move(meta(original_data), meta(new_data))

    scene = rewrite(scene)
    for a, b in replacements.items():
        scene = scene.replace('Echoheart.UI.' + a, 'Echoheart.UI.' + b)
    scene = re.sub(r'\bBow\b', 'ICE', scene)
    parts = blocks(scene)
    removed = set()
    for b in parts:
        if any('Echoheart.' + cls in b for cls in ('World.RealmSeal', 'World.EchoHeartPieces', 'World.EchoPortal', 'UI.BossTitleOverride', 'World.SideBossHealthBar', 'UI.ObjectiveGuideV112')):
            removed.add(re.search(r'^--- !u!\d+ &(\d+)', b, re.M)[1])
    result = []
    for b in parts:
        found = re.search(r'^--- !u!\d+ &(\d+)', b, re.M)
        ident = found[1] if found else ''
        if ident in removed:
            continue
        for rid in removed:
            b = b.replace('  - component: {fileID: ' + rid + '}\n', '')
        if ident == '1177212339':
            b = b.replace('m_IsActive: 1', 'm_IsActive: 0')
        if ident == '31000202':
            b = b.replace('m_Enabled: 1', 'm_Enabled: 0')
        if ident == '31000011':
            b = b.replace('_arena: {fileID: 31000202}', '_arena: {fileID: 0}')
        if 'SceneRoots:' in b:
            b += '  - {fileID: 900000002}\n'
        result.append(b)

    worldpath = Path('Assets/_Project/merged/Scripts/World/Merged2World.cs')
    celestial = next(q for p, q in copies if q.name == 'Boss_Celestial.prefab')
    celestial_guid = guid(celestial.relative_to(ROOT))
    root = '''--- !u!1 &900000001
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 900000002}
  - component: {fileID: 900000003}
  m_Layer: 0
  m_Name: Merged2 Systems
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &900000002
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 900000001}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 0}
--- !u!114 &900000003
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 900000001}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: WORLD_GUID, type: 3}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::Echoheart.World.Merged2World
  _flow: {fileID: 31000011}
  _sideBosses:
  - {fileID: 663180311}
  - {fileID: 1745020444}
  - {fileID: 1780713478}
  _celestialPrefab: {fileID: 8894999837850263139, guid: BOSS_GUID, type: 3}
  _sanctumRoot: {fileID: 1745400358}
  _fightWall: {fileID: 1660071542}
  _portalDormant: {fileID: 1211746028}
  _portalAwake: {fileID: 481818649}
  _portalSwirl: {fileID: 808908715}
  _toast: {fileID: 51000013}
'''.replace('WORLD_GUID', guid(worldpath)).replace('BOSS_GUID', celestial_guid)
    (OUT / 'Scenes/Echoheart_Merged2.unity').write_text(''.join(result) + root)
    for p in sorted(OUT.rglob('*')):
        if p.name.endswith('.meta') or p.name == '.gitattributes':
            continue
        if not meta(p).exists():
            body = 'fileFormatVersion: 2\nguid: ' + guid(p.relative_to(ROOT)) + '\n'
            if p.is_dir():
                body += 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'
            meta(p).write_text(body)
    if not meta(OUT).exists():
        meta(OUT).write_text('fileFormatVersion: 2\nguid: ' + guid(OUT.relative_to(ROOT)) + '\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
    print('Created Merged2; copied', len(copies), 'portable assets; relocated baseline with original GUIDs.')


if __name__ == '__main__':
    main()
