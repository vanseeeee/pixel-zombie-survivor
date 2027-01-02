"""Recompile the 2.0 runtime for the project's own unchanged Mono player and Arena.
Usage: python Tools/assemble_win64.py player.zip /path/to/dotnet /path/to/csc.dll output
Requires fontTools, PyYAML and the original v1.2 Windows zip from this repo. Use PlayerBuilder
instead if scenes, serialized components, prefabs, Unity version or packages change.
"""
import base64
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

import yaml
from typeface import rows

root = Path(__file__).resolve().parents[1]
project = root/'Assets/PixelZombieSurvivor'
resources = project/'Resources'
release_hash = 'a9fbb0734d02909dd7ec47c67a9abd2fa5dd2cae7a6a85a81060a2fa739314aa'


def asset(path):
    return yaml.safe_load(path.read_text(encoding='utf-8').split('MonoBehaviour:',1)[1])


def literal(value, kind):
    if kind=='Color':
        return 'new Color('+','.join(str(value[k])+'f' for k in 'rgba')+')'
    if kind=='bool':
        return 'true' if value else 'false'
    if kind=='string':
        return json.dumps(value,ensure_ascii=False)
    if kind=='float':
        return str(value)+'f'
    if kind in ('ZombieRole','BuildingType'):
        return f'({kind}){int(value)}'
    if kind=='int':
        return str(int(value))
    raise ValueError(kind)


def catalogue():
    # Keep prefab, sprite and animation references from the serialized originals.
    # Load new configurations on clones, assigning all scalar values from YAML.
    paths={yaml.safe_load(p.with_suffix('.asset.meta').read_text())['guid']:p
           for p in (project/'Data').glob('*.asset')}
    db=asset(resources/'PixelZombieSurvivor/GameDatabase.asset')
    body=[]
    classes=[]
    for group,kind,count in [('buildings','BuildingDataSO',5),('zombies','ZombieDataSO',4)]:
        items=[asset(paths[ref['guid']]) for ref in db[group]]
        source=(project/'Scripts/Data'/f'{kind}.cs').read_text()
        fields=dict((name,t) for t,name in re.findall(r'private (\w+) (\w+)\s*[;=]',source))
        config=[]
        for i,item in enumerate(items):
            name=item['m_Name']
            if i>=count:
                base=next(j for j,old in enumerate(items[:count])
                          if group=='zombies' or old['prefab']==item['prefab'])
                body.append(f'{group}.Add(Instantiate({group}[{base}]));')
            body.append(f'{group}[{i}].name="{name}"; {group}[{i}].ConfigurePlayer({i});')
            config.append(f'case {i}:')
            for key,v in item.items():
                if key.startswith('m_') or key in ('prefab','icon','sprite','walkFrames','attackFrames'):
                    continue
                config.append(f'{key}={literal(v,fields[key])};')
            config.append('break;')
        classes.append('public sealed partial class '+kind+
                       '{internal void ConfigurePlayer(int n){switch(n){'+'\n'.join(config)+'}}}')
    settings=asset(paths[db['waveSettings']['guid']])
    zombie_ids=[e['guid'] for e in db['zombies']]
    assignments=['roster.Clear();']
    for entry in settings['roster']:
        i=zombie_ids.index(entry['zombie']['guid'])
        assignments.append('roster.Add(new ZombieSpawnEntry(z[%d],%d,%sf));'%(
            i,entry['minimumWave'],entry['weight']))
    for k,v in settings.items():
        if not k.startswith('m_') and k!='roster':
            assignments.append(f'{k}={v}'+('f' if isinstance(v,float) else '')+';')
    classes.append('public sealed partial class WaveSettingsSO{internal void ConfigurePlayer('
                   'List<ZombieDataSO> z){'+'\n'.join(assignments)+'}}')
    body.append('waveSettings.ConfigurePlayer(zombies);')
    body.append('Debug.Log("PZS 2.0: "+buildings.Count+" buildings, "+zombies.Count+" enemies");')
    classes.append('public sealed partial class GameDatabaseSO{private void ConfigurePlayer(){'+
                   '\n'.join(body)+'}}')
    return ('using System.Collections.Generic; using UnityEngine; namespace PixelZombieSurvivor.Data {'
            +'\n'.join(classes)+'}')


def prepare(src, data):
    shutil.copytree(project/'Scripts',src)
    assets=data/'StreamingAssets'
    assets.mkdir()
    for path in resources.iterdir():
        if path.suffix in ('.png','.ttf','.json'):
            shutil.copyfile(path,assets/path.name)
    (src/'PlayerContent.cs').write_text(r"""
using UnityEngine;
using System.IO;
using System.Collections.Generic;
internal static class PlayerContent
{
    private static readonly Dictionary<string,Object> cache=new Dictionary<string,Object>();
    public static T Load<T>(string id) where T:Object
    {
        if(cache.TryGetValue(id,out Object saved) && saved) return (T)saved;
        var path=Path.Combine(Application.streamingAssetsPath,id);
        Object result;
        if(typeof(T)==typeof(Texture2D)){
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!tex.LoadImage(File.ReadAllBytes(path+".png"),true)) throw new InvalidDataException(id);
            tex.filterMode=FilterMode.Point;
            tex.wrapMode=TextureWrapMode.Clamp;
            result=tex;
        }
        else if(typeof(T)==typeof(TextAsset)) result=new TextAsset(File.ReadAllText(path+".json"));
        else if(typeof(T)==typeof(Font)){
            var font=new Font(path+".ttf");
            result=font && font.HasCharacter('Я') ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        else throw new InvalidDataException(id);
        if(!(result is Font)) result.name=id;
        cache[id]=result;
        return (T)result;
    }
}
""",encoding='utf-8')
    # Preserve the exact Unity serialization layout of the unchanged v1.2 player.
    extra='eliteChance hordeSize firstBossHealthScale healthPerBoss warningSeconds hazardSeconds hazardInterval acidDamage rocketDamage ramDamage ramSpeed criticalChance criticalMultiplier role windup explosionRadius digDelay raiseDuration'.split()
    found=0
    for p in src.rglob('*.cs'):
        code=p.read_text(encoding='utf-8-sig')
        if p.parent.name=='Data':
            code,n=re.subn(r'\[SerializeField[^\]]*\]( private \w+ (?:'+'|'.join(extra)+r')\b)',
                           r'[System.NonSerialized]\1',code)
            found+=n
            code=re.sub(r'public sealed class (GameDatabaseSO|WaveSettingsSO|BuildingDataSO|ZombieDataSO)\b',
                        r'public sealed partial class \1',code)
        if p.stem=='StartMenu':
            # Both screens use the embedded bitmap alphabet in this build.
            code=code.replace('titleFace=Resources.Load<Font>("OutpostGrid");','titleFace=null;')
        if p.stem in ('StartMenu','Shelter','Extraction'):
            code=re.sub(r'\bGUI(?:Layout)?\.(Label|Button|Toggle|Box)\(',r'PlayerLetters.\1(',code)
        if p.stem=='UIFactory':
            code=code.replace('AddComponent<Text>()','AddComponent<PlayerPixelText>()')
        if p.stem=='GameDatabaseSO':
            code=code.replace('cached = Resources.Load<GameDatabaseSO>(ResourcePath);',
                              'cached = Resources.Load<GameDatabaseSO>(ResourcePath); cached.ConfigurePlayer();')
        if p.stem=='WaveSettingsSO':
            code=code.replace('#if UNITY_EDITOR','#if true',1)
        if p.stem=='WaveManager':
            code=code.replace('private Extraction extraction;', '[SerializeField] private int bossWave=25;\n        private Extraction extraction;')
        code=re.sub(r'Resources\.Load<(Texture2D|TextAsset|Font)>',r'PlayerContent.Load<\1>',code)
        p.write_text(code,encoding='utf-8')
    if found!=len(extra):
        raise ValueError('Recheck serialization layout')
    glyphs={k:v for k,v in rows.items() if k==k.upper()}
    glyphs.update({'→':[0,4,2,31,2,4,0],'←':[0,4,8,31,8,4,0],
                   '=':[0,0,31,0,31,0,0],'|':[4]*7,'<':[0,2,4,8,4,2,0],'>':[0,8,4,2,4,8,0]})
    assert len(glyphs)<=192
    bits=bytes(n for v in glyphs.values() for n in v)
    letters=(root/'Tools/PlayerLetters.cs').read_text(encoding='utf-8')
    letters=letters.replace('ALPHABET_SOURCE',json.dumps(''.join(glyphs),ensure_ascii=False))
    letters=letters.replace('PIXEL_SOURCE',json.dumps(base64.b64encode(bits).decode()))
    (src/'PlayerPixelText.cs').write_text(letters,encoding='utf-8')
    (src/'PlayerCatalogue.cs').write_text(catalogue(),encoding='utf-8')
    # 2.0 now installs these components directly from GameManager.Start.
    (data/'RuntimeInitializeOnLoads.json').write_text('{"root":[]}')


def build(release, dotnet, csc, output):
    if hashlib.sha256(release.read_bytes()).hexdigest()!=release_hash:
        raise ValueError('Expected the original project v1.2 Win64 player')
    if output.exists():
        raise FileExistsError(output)
    with tempfile.TemporaryDirectory() as work:
        staging=Path(work)/'Windows'
        with zipfile.ZipFile(release) as archive:
            for entry in archive.infolist():
                path=staging/entry.filename.replace('\\','/')
                if path.suffix.lower()=='.lnk' or entry.filename.endswith(('\\','/')):
                    continue
                path.parent.mkdir(parents=True,exist_ok=True)
                path.write_bytes(archive.read(entry))
        data=staging/'PixelZombieSurvivor_Data'
        src=Path(work)/'Scripts'
        prepare(src,data)
        managed=data/'Managed'
        target=managed/'Assembly-CSharp.dll'
        target.unlink()
        subprocess.run([str(dotnet),str(csc),'-target:library','-nologo','-out:'+str(target),
                        '-nostdlib+','-langversion:9','-optimize+','-deterministic+',
                        '-define:UNITY_STANDALONE_WIN,UNITY_STANDALONE,UNITY_6000_0_OR_NEWER,ENABLE_MONO',
                        *['-reference:'+str(p) for p in sorted(managed.glob('*.dll'))],
                        *map(str,sorted(src.rglob('*.cs')))],check=True)
        shutil.copytree(staging,output)


if __name__=='__main__':
    build(*map(Path,sys.argv[1:]))
