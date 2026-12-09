"""One-time, scene-isolated Merged3 setup; never rebuilds shared world prefabs."""
from pathlib import Path
import re
import subprocess
import uuid

ROOT = Path(__file__).resolve().parents[4]
M = ROOT / 'Assets/_Project/merged'
def guid(p):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'echoheart-merged3/' + str(p.relative_to(ROOT))).hex
def blocks(s):
    return {re.match(r'--- !u!\d+ &(\d+)', b)[1]: b for b in re.split(r'(?=^--- !u!)',s,flags=re.M) if re.match(r'--- !u!\d+ &(\d+)',b)}
def main():
    target=M/'Scenes/Echoheart_Merged3.unity'
    if target.exists(): raise SystemExit('Merged3 already exists; edit it directly.')
    pairs=[]
    for name in ['FlowMenu','MenuScreens','UiFactory','UiHud','TitleVista','UiCancel']:
        pairs.append((M/f'Scripts/UI/{name}Merged2.cs',M/f'Scripts/Merged3/{name}Merged3.cs'))
    for name in ['Sigil','Minimap']:
        pairs.append((M/f'Scripts/UI/Merged2{name}.cs',M/f'Scripts/Merged3/Merged3{name}.cs'))
    pairs.append((M/'Scripts/World/Merged2World.cs',M/'Scripts/Merged3/Merged3World.cs'))
    remap={}
    for src,dst in pairs:
        dst.parent.mkdir(parents=True,exist_ok=True)
        dst.write_text(src.read_text().replace('Merged2','Merged3').replace('Merged3Progress','Merged2Progress'))
        remap[re.search(r'guid: (\w+)',src.with_name(src.name+'.meta').read_text())[1]]=guid(dst)
    s=(M/'Scenes/Echoheart_Merged2.unity').read_text()
    # Carry the newer ground/foliage correction forward without touching either previous scene.
    baseline=blocks(subprocess.check_output(['git','show','0cf53e1:Assets/_Project/merged/Scenes/Echoheart_Merged.unity'],cwd=ROOT).decode())
    latest=blocks((M/'Scenes/Echoheart_Merged.unity').read_text())
    current=blocks(s)
    for key,b in latest.items():
        if baseline.get(key)!=b:
            if key not in current:
                s=s.replace('--- !u!1660057539',b+'--- !u!1660057539')
            else:
                if current[key]!=baseline.get(key): raise AssertionError('Review scene conflict '+key)
                s=s.replace(current[key],b)
    for old,new in remap.items(): s=s.replace(old,new)
    s=s.replace('Merged2','Merged3')
    b=blocks(s)
    # Move the complete cave, boss, encounter trigger and local mood 48m west together.
    for key,old,new in [('725603245','{x: 178, y: 4, z: -76}','{x: 130, y: 4, z: -76}'),
                        ('529967975','{x: 120, y: 0, z: -146}','{x: 72, y: 0, z: -146}'),
                        ('1904628506','{x: 175, y: 25, z: -76}','{x: 127, y: 25, z: -76}')]:
        assert old in b[key];s=s.replace(b[key],b[key].replace(old,new))
    # Ice navigation is rebuilt for the relocated ground; do not register its old bake.
    s=s.replace(b['1904628507'],b['1904628507'].replace('m_NavMeshData: {fileID: 23800000, guid: 1397e31d06c832b448047ea642d8d885, type: 2}','m_NavMeshData: {fileID: 0}'))
    for key in ['126897218','383001015','476426579','626361288']:
        s=s.replace(b[key],b[key].replace('m_IsActive: 1','m_IsActive: 0'))
    # New scene-owned systems have explicit references, rather than hierarchy-name searches.
    s=s.replace('  - component: {fileID: 900000003}', '  - component: {fileID: 900000003}\n  - component: {fileID: 900000004}\n  - component: {fileID: 900000005}\n  - component: {fileID: 900000006}\n  - component: {fileID: 900000007}')
    systems=[('900000004','Echoheart.World.Merged3Biome',M/'Scripts/Merged3/Merged3Biome.cs',
        '  _terrain: {fileID: 529967976}\n  _iceNavigation: {fileID: 1904628507}\n  _player: {fileID: 1485685523}\n'),
        ('900000005','Echoheart.Audio.Merged3Music',M/'Scripts/Merged3/Merged3Music.cs',
        '  _world: {fileID: 900000003}\n  _volumes: {fileID: 31000015}\n  _legacy: {fileID: 51000011}\n  _tracks:\n'),
        ('900000006','Echoheart.Player.Merged3Appearance',M/'Scripts/Merged3/Merged3Appearance.cs',
        '  _player: {fileID: 1485685523}\n  _material: {fileID: 2100000, guid: '+guid(M/'Art/Merged3/Hero.mat')+', type: 2}\n'),
        ('900000007','Echoheart.UI.Merged3Options',M/'Scripts/Merged3/Merged3Options.cs','')]
    music=['Polish/Exploration','Jehad/V1_5/Amber','Polish/SafeSpace','Polish/MagicForest','Jehad/V1_5/Alpine',
           'Jehad/V1_5/Pine','Jehad/V1_5/Lake','Polish/Journey','Polish/Battle','Jehad/V1_5/Guardian','Polish/Battle','Jehad/V1_5/Guardian']
    addition=''
    for ident,cls,path,fields in systems:
        if ident=='900000005':
            for clip in music:
                meta=(ROOT/('Assets/_Project/Audio/Music/'+clip+'.ogg.meta')).read_text()
                fields+='  - {fileID: 8300000, guid: '+re.search(r'guid: (\w+)',meta)[1]+', type: 3}\n'
        addition+=f'--- !u!114 &{ident}\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: 900000001}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {guid(path)}, type: 3}}\n  m_Name: \n  m_EditorClassIdentifier: Assembly-CSharp::{cls}\n'+fields
    s=s.replace('--- !u!1660057539',addition+'--- !u!1660057539')
    target.write_text(s)
    print('Created Merged3 with the latest ground correction, relocated Frostveil and isolated presenters.')
if __name__=='__main__': main()
