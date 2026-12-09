"""Finalize metadata and validate Merged3 isolation, scene bindings and real dependency payloads."""
from pathlib import Path
import hashlib,json,re,subprocess,sys,uuid

ROOT=Path(__file__).resolve().parents[4]
M=ROOT/'Assets/_Project/merged'
BASE='e641113'
def guid(p):return uuid.uuid5(uuid.NAMESPACE_URL,'echoheart-merged3/'+str(p.relative_to(ROOT))).hex
def blocks(s):return {re.match(r'--- !u!\d+ &(\d+)',b)[1]:b for b in re.split(r'(?=^--- !u!)',s,flags=re.M) if re.match(r'--- !u!\d+ &(\d+)',b)}
def finalize():
    path=M/'Scenes/Echoheart_Merged3.unity';s=path.read_text();b=blocks(s)
    if '31000204' in b:
        s=s.replace(b['31000204'],'').replace('  - component: {fileID: 31000204}\n','')
    s=s.replace('_terrain: {fileID: 529967976}','_terrain: {fileID: 529967977}')
    if '_caveRoot:' not in s:
        s=s.replace('  _iceNavigation: {fileID: 1904628507}',
            '  _iceNavigation: {fileID: 1904628507}\n  _caveRoot: {fileID: 725603245}\n  _blend: {fileID: 2100000, guid: '+guid(M/'Art/Merged3/Biome.mat')+', type: 2}\n  _solidTemplate: {fileID: 2100000, guid: '+guid(M/'Art/Merged3/Hero.mat')+', type: 2}')
    b=blocks(s)
    for key,part in b.items():
        if 'Assembly-CSharp::Echoheart.World.MainNavigationV14' in part and '_additionalExclusions:' not in part:
            s=s.replace(part,part+'  _additionalExclusions:\n  - m_Center: {x: 140, y: 30, z: -76}\n    m_Extent: {x: 42, y: 50, z: 70}\n')
    s=s.replace(b['1904628506'],b['1904628506'].replace('{x: 127, y: 25, z: -76}','{x: 140, y: 25, z: -76}'))
    s=s.replace('m_Size: {x: 108, y: 70, z: 138}','m_Size: {x: 84, y: 70, z: 138}')
    path.write_text(s)
    mat=M/'Art/Merged3/Biome.mat';mat.write_text(mat.read_text().replace('BIOME_SHADER_GUID',guid(M/'Art/Merged3/Biome.shader')))
    for p in [M/'Scripts/Merged3',M/'Art/Merged3']+sorted(M.rglob('*')):
        if p.name.startswith('.') or p.name.endswith('.meta') or any(x in p.parts for x in ['bin','obj','__pycache__']):continue
        meta=p.with_name(p.name+'.meta')
        if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+guid(p)+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n' if p.is_dir() else ''))
def main():
    if '--finalize' in sys.argv:finalize()
    checks=0
    def check(v,message):
        nonlocal checks
        checks+=1
        if not v:raise AssertionError(message)
    for rel in ['Scenes/Echoheart_Merged2.unity','Scenes/Echoheart_Merged.unity']:
        expected=subprocess.check_output(['git','show',BASE+':Assets/_Project/merged/'+rel],cwd=ROOT)
        check((M/rel).read_bytes()==expected,'Previous scene changed: '+rel)
    scene=(M/'Scenes/Echoheart_Merged3.unity').read_text();b=blocks(scene)
    for ident in re.findall(r'\{fileID: (\d+)\}',scene):check(ident=='0' or ident in b,'Dangling scene reference '+ident)
    check('Echoheart.World.Merged3World' in scene and 'Echoheart.UI.FlowMenuMerged3' in scene,'New scene presenters are not bound.')
    check('Echoheart.World.Merged2World' not in scene and 'Echoheart.UI.FlowMenuMerged2' not in scene,'Prior presenters remain in Merged3.')
    check('BossTitleOverride' not in scene,'Legacy label replacement remains.')
    check('m_LocalPosition: {x: 130, y: 4, z: -76}' in b['725603245'],'Ice cave was not moved closer.')
    check('_terrain: {fileID: 529967977}' in b['900000004'],'Biome must reference Terrain, not TerrainCollider.')
    check('m_NavMeshData: {fileID: 0}' in b['1904628507'],'Relocated Ice area still loads its old navigation bake.')
    check('_additionalExclusions:' in scene,'Overlapping main/ice navigation was not excluded.')
    check('CreateIceRoute' not in (M/'Scripts/Merged3/Merged3World.cs').read_text(),'Merged3 still creates a bridge.')
    allguids={}
    for p in (ROOT/'Assets').rglob('*.meta'):
        if any(x in p.parts for x in ['bin','obj']):continue
        match=re.search(r'^guid: (\w+)',p.read_text(errors='replace'),re.M)
        if match:check(match[1] not in allguids,'Duplicate metadata GUID: '+str(p));allguids[match[1]]=p
    for p in list((M/'Scripts/Merged3').glob('*.cs'))+list((M/'Art/Merged3').glob('*')):
        if p.suffix=='.meta':continue
        check(p.with_name(p.name+'.meta').exists(),'Missing metadata: '+str(p))
    for part in ['900000004','900000005','900000006','900000007']:
        for g in re.findall(r'guid: (\w+)',b[part]):check(g in allguids,'Missing system dependency '+g)
    tracks=re.findall(r'guid: (\w+)',b['900000005'])[1:]
    check(len(tracks)==12 and len(set(tracks))>=8,'Incomplete area/battle soundtrack assignment.')
    for g in tracks:
        p=allguids[g];clip=p.with_name(p.name[:-5]);check(clip.read_bytes().startswith(b'OggS'),'Missing music payload: '+str(clip))
    manifest=json.loads((M/'Art/Merged3/audio-manifest.json').read_text())['files']
    check(len(manifest)==len(set(tracks)),'Music restore manifest is incomplete.')
    for item in manifest:
        payload=(ROOT/item['path']).read_bytes()
        check(len(payload)==item['size'] and hashlib.sha256(payload).hexdigest()==item['sha256'],'Music restore checksum mismatch.')
    restore=(M/'Editor/Merged3AudioRestore.cs').read_text()
    check('SHA256.Create()' in restore and 'WaitForModels' in restore,'Music restore integrity/queue missing.')
    material=(M/'Art/Merged3/Hero.mat').read_text()
    check('e6934e099fb63b544a2e40efb212020f' in material,'Hero atlas not assigned.')
    check((ROOT/'Assets/ThirdParty/KayKitCharacters/Characters/rogue_texture.png').read_bytes().startswith(b'\x89PNG'),'Hero texture is an unresolved pointer.')
    minimap=(M/'Scripts/Merged3/Merged3Minimap.cs').read_text()
    check('if(i!=1&&' in minimap and '_world.InSecret?1:0' in minimap,'Secret must be absent from island chart and select a local chart on entry.')
    check('Merged3Hearts' in (M/'Scripts/Merged3/UiHudMerged3.cs').read_text(),'Hearts HUD missing.')
    print(json.dumps({'result':'PASS','checks':checks,'soundtrack_slots':len(tracks),'native_unity':'not available; import/playthrough/listening remain pending'},indent=2))
if __name__=='__main__':main()
