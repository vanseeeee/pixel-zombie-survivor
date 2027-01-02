"""Asset and serialization checks outside Unity. Run from repository root."""
from pathlib import Path
import re
import subprocess
import sys
import unittest
from PIL import Image
import yaml

root = Path('Assets/PixelZombieSurvivor')
resources = root/'Resources'
metas = list(Path('Assets').rglob('*.meta'))
refs = {re.search('^guid: (.+)$', p.read_text(), re.M)[1]:p.with_suffix('') for p in metas}


def asset(path):
    return yaml.safe_load(path.read_text().split('MonoBehaviour:',1)[1])


db = asset(resources/'PixelZombieSurvivor/GameDatabase.asset')


class ProjectChecks(unittest.TestCase):
    def test_metadata(self):
        self.assertEqual(len(metas),len(refs))
        for p in refs.values():
            self.assertTrue(p.exists(),p)
        for p in root.rglob('*'):
            if p.suffix != '.meta':
                self.assertTrue(Path(str(p)+'.meta').exists(),p)

    def test_references(self):
        for p in root.rglob('*'):
            if p.suffix in ('.asset','.unity','.prefab'):
                for guid in re.findall(r'guid: ([a-f0-9]{32})',p.read_text()):
                    if not guid.startswith('0000000000000000'):
                        self.assertIn(guid,refs,p)

    def test_catalogue(self):
        for key,size in [('weapons',6),('buildings',12),('zombies',8),('consumables',2)]:
            entries = db[key]
            self.assertEqual(len({entry['guid'] for entry in entries}),size)
            self.assertEqual(len(entries),size)
        definitions = [asset(refs[e['guid']]) for e in db['buildings']]
        self.assertEqual(set(range(11)),{d['buildingType'] for d in definitions})
        for d in definitions:
            self.assertEqual(5,d['maxLevel'])
            self.assertGreater(d['price'],0)
            self.assertGreater(d['maxHealth'],0)
            prefab=refs[d['prefab']['guid']].read_text()
            self.assertIn('--- !u!1 &'+str(d['prefab']['fileID']),prefab)
            self.assertIn('BuildingBase',prefab)

    def test_sprite_regions(self):
        for name in ['Night','Defence','Mutants']:
            p=resources/(name+'.png')
            self.assertIn('filterMode: 0',Path(str(p)+'.meta').read_text())
            img=Image.open(p)
            self.assertEqual((512,512),img.size)
            def regions(x,y,w,h,cols,count):
                for i in range(count):
                    a,b=x+i%cols*w,y+i//cols*h
                    crop=img.crop((a,b,a+w,b+h))
                    self.assertIsNotNone(crop.getbbox(),(name,a,b))
                    yield crop.tobytes()
            if name=='Night':
                self.assertEqual(len(set(regions(0,0,48,48,8,24))),24)
                for k in range(5):
                    self.assertGreaterEqual(len(set(regions(0,336+k*32,32,32,16,16))),5)
                self.assertEqual(len(set(regions(0,496,32,16,6,6))),6)
            elif name=='Mutants':
                self.assertEqual(len(set(regions(0,192,96,72,4,4))),4)
                self.assertEqual(len(set(regions(0,264,64,64,4,4))),4)
                self.assertTrue(next(regions(0,320,40,40,1,1)))
                self.assertEqual(len(set(regions(48,320,24,16,8,8))),8)
                self.assertGreaterEqual(len(set(regions(0,368,48,48,10,30))),18)
                list(regions(480,368,14,12,2,2))
                list(regions(240,320,32,16,1,1))
                self.assertEqual(len(set(regions(272,320,32,24,3,3))),3)
                for k in range(4):
                    self.assertGreaterEqual(len(set(regions(0,k*32,32,32,16,16))),5)
                self.assertEqual(len(set(regions(0,128,5,7,10,10))),10)
                self.assertEqual(len(set(regions(0,144,16,16,30,30))),30)
            else:
                self.assertEqual(len(set(regions(0,0,24,24,16,55))),55)
                self.assertEqual(len(set(regions(0,96,32,24,5,5))),5)

    def test_routes(self):
        import json
        sectors=json.loads((resources/'SectorLayouts.json').read_text())['sectors']
        self.assertEqual(len(sectors),6)
        arena={(x,y) for x in range(-19,19) for y in range(-11,11)}
        layouts=set()
        for sector in sectors:
            coords=sector['centers']
            self.assertEqual(len(coords)%2,0)
            blocked=set()
            for x,y in zip(coords[::2],coords[1::2]):
                for i in [x-1,x]:
                    for j in [y-1,y]:
                        self.assertIn((i,j),arena)
                        self.assertNotIn((i,j),blocked)
                        self.assertFalse(-2<=i<=1 and -2<=j<=1)
                        blocked.add((i,j))
            layouts.add(frozenset(blocked))
            remaining=arena-blocked
            pending=[(0,0)]
            while pending:
                x,y=pending.pop()
                if (x,y) not in remaining: continue
                remaining.remove((x,y))
                pending.extend([(x-1,y),(x+1,y),(x,y-1),(x,y+1)])
            self.assertFalse(remaining,sector['name'])
        self.assertEqual(len(layouts),6)

    def test_sectors(self):
        image=Image.open(resources/'Defence.png')
        def check_distinct(rects):
            tiles=[image.crop((x,y,x+w,y+h)) for x,y,w,h in rects]
            self.assertTrue(all(tile.getbbox() for tile in tiles))
            self.assertEqual(len(tiles),len(set(tile.tobytes() for tile in tiles)))
        check_distinct((i*80,368,80,80) for i in range(6))
        check_distinct((i*48,128+j*48,48,48) for i in range(8) for j in range(5))
        check_distinct((384,128+j*48,64,48) for j in range(5))

    def test_font(self):
        from fontTools.ttLib import TTFont
        from tempfile import TemporaryDirectory
        with TemporaryDirectory() as work:
            output=Path(work)/'OutpostGrid.ttf'
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('typeface.py'),output],check=True)
            self.assertEqual(output.read_bytes(),(resources/output.name).read_bytes())
            with TTFont(output) as font:
                cmap=font.getBestCmap()
                for code in [*range(1040,1104),1025,1105,*map(ord,'0123456789 /—:')]:
                    self.assertIn(code,cmap)
                    if code!=32:
                        self.assertGreater(font['glyf'][cmap[code]].numberOfContours,0)

    def test_cards(self):
        code=(root/'Scripts/Player/Perks.cs').read_text()
        def entries(name):
            return re.search(name+r'\s*=\s*\{(.*?)\};',code,re.S)[1]
        for name,n in [('Titles',30),('Effects',30),('Labels',6)]:
            parts=re.findall(r'"([^"]+)"',entries(name))
            self.assertEqual(len(parts),n,name)
            self.assertEqual(len(set(parts)),n,name)
        rarities=list(map(int,entries('Rarity').split(',')))
        self.assertEqual(len(rarities),30)
        self.assertEqual(set(rarities),set(range(6)))

    def test_boss_balance(self):
        waves=asset(root/'Data/WaveSettings.asset')
        prefab=(root/'Prefabs/Boss.prefab').read_text()
        hp=float(re.search(r'^  maxHealth: (.+)$',prefab,re.M)[1])
        values=[hp*(waves['firstBossHealthScale']+k*waves['healthPerBoss']) for k in range(7)]
        self.assertAlmostEqual(values[0],3150)
        self.assertTrue(all(a<b for a,b in zip(values,values[1:])))

    def test_boss_attacks(self):
        tuning=asset(root/'Data/WaveSettings.asset')
        for key in ('hazardInterval','acidDamage','rocketDamage','ramDamage','ramSpeed'):
            self.assertGreater(tuning[key],0)
        self.assertGreaterEqual(tuning['warningSeconds']/1.2,.7)
        self.assertGreaterEqual(tuning['hazardSeconds'],3*tuning['hazardInterval'])
        with Image.open(resources/'Commanders.png') as sheet:
            frames=set()
            for y in (0,64):
                for x in (768,832,896):
                    tile=sheet.crop((x,y,x+64,y+64))
                    l,t,r,b=tile.getbbox()
                    self.assertGreater(min(l,t,64-r,64-b),0)
                    self.assertGreater(min(r-l,b-t),52)
                    frames.add(tile.tobytes())
            self.assertEqual(len(frames),6)

    def test_boss_silhouettes(self):
        from PIL import ImageDraw
        for name,rows,cols in [('Butcher',4,4),('Commanders',5,8)]:
            with Image.open(resources/(name+'.png')) as sheet:
                for i in range(rows*cols):
                    x,y=(i%cols)*96,(i//cols)*96
                    tile=sheet.crop((x,y,x+96,y+96))
                    alpha=tile.getchannel('A')
                    self.assertEqual(set(alpha.tobytes()),{0,255})
                    self.assertLess(len(tile.getcolors(256)),48)
                    first=alpha.tobytes().index(255)
                    ImageDraw.floodfill(alpha,(first%96,first//96),0)
                    self.assertIsNone(alpha.getbbox(),(name,i))

    def test_commanders(self):
        path=resources/'Commanders.png'
        self.assertIn('filterMode: 0',Path(str(path)+'.meta').read_text())
        with Image.open(path) as sheet:
            self.assertEqual(sheet.size,(1024,512))
            seen=set()
            for row in range(5):
                for frame in range(8):
                    x,y=frame*96,row*96
                    tile=sheet.crop((x,y,x+96,y+96))
                    left,top,right,bottom=tile.getbbox()
                    self.assertGreater(min(left,top,96-right,96-bottom),0,(row,frame))
                    self.assertGreater(bottom-top,60)
                    self.assertNotIn(tile.tobytes(),seen,(row,frame))
                    seen.add(tile.tobytes())

    def test_butcher(self):
        path=resources/'Butcher.png'
        self.assertIn('filterMode: 0',Path(str(path)+'.meta').read_text())
        with Image.open(path) as sheet:
            self.assertEqual(sheet.size,(512,512))
            frames=set()
            for i in range(16):
                x,y=i%4*96,i//4*96
                frame=sheet.crop((x,y,x+96,y+96))
                left,top,right,bottom=frame.getbbox()
                self.assertGreater(min(left,top,96-right,96-bottom),0,i)
                self.assertGreater(bottom-top,70)
                frames.add(frame.tobytes())
            self.assertEqual(len(frames),16)
            for box in [(384,0,512,128),(0,384,256,448)]:
                self.assertTrue(sheet.crop(box).getbbox())

    def test_enemy_roles(self):
        names=['Walker','Runner','Brute','Spitter','Bomb','Shield','Digger','Necro']
        self.assertEqual({refs[z['guid']].stem for z in db['zombies']},{'Zombie_'+n for n in names})
        for i,name in enumerate(names,1):
            values=asset(root/'Data'/('Zombie_'+name+'.asset'))
            self.assertEqual(values['role'],i)
            self.assertGreater(values['windup'],0)
            self.assertEqual(bool(values['rangedAttack']),name=='Spitter')
            if name=='Bomb':
                self.assertGreater(values['explosionRadius'],values['attackRange'])
                self.assertGreaterEqual(values['windup'],.65)
            elif name=='Digger':
                self.assertGreaterEqual(values['digDelay'],1)
            else:
                self.assertLessEqual(values['windup']+3/values['attackFramesPerSecond'],values['attackCooldown'])

    def test_spawn_roster(self):
        waves=asset(root/'Data/WaveSettings.asset')
        entries=waves['roster']
        self.assertEqual(len(entries),8)
        self.assertEqual({e['zombie']['guid'] for e in entries},{z['guid'] for z in db['zombies']})
        self.assertGreater(waves['spawnInterval'],0)
        self.assertGreater(waves['maxAliveAtOnce'],0)
        for e in entries:
            self.assertGreater(e['weight'],0)
            role=asset(refs[e['zombie']['guid']])
            if role['role']==8:
                self.assertGreaterEqual(role['raiseDuration'],.7)
            if role['role']==1:
                self.assertEqual(e['minimumWave'],1)
        for wave in range(1,31):
            self.assertTrue(any(e['minimumWave']<=wave for e in entries),wave)

    def test_furniture(self):
        path=resources/'Rooms.png'
        meta=Path(str(path)+'.meta').read_text()
        for value in ('nPOTScale: 0','filterMode: 0','enableMipMap: 0'):
            self.assertIn(value,meta)
        with Image.open(path) as sheet:
            self.assertEqual(sheet.size,(144,96))
            seen=set()
            for i in range(6):
                x,y=i%3*48,i//3*48
                tile=sheet.crop((x,y,x+48,y+48))
                l,t,r,b=tile.getbbox()
                self.assertGreater(min(l,t,48-r,48-b),0)
                seen.add(tile.tobytes())
            self.assertEqual(len(seen),6)

    def test_station(self):
        definitions=[asset(refs[e['guid']]) for e in db['buildings']]
        stations=[d for d in definitions if d['buildingType']==10]
        self.assertEqual(len(stations),1)
        station=stations[0]
        self.assertEqual(station['m_Name'],'Building_Station')
        self.assertEqual(station['turretRange'],5)
        self.assertGreater(station['rangePerLevel'],0)
        self.assertEqual(station['sellRefund'],.6)
        with Image.open(resources/'Field.png') as sheet:
            self.assertEqual(len({sheet.crop((x,96,x+32,128)).tobytes() for x in range(0,160,32)}),5)

    def test_field_equipment(self):
        waves=asset(root/'Data/WaveSettings.asset')
        self.assertTrue(0<waves['eliteChance']<1)
        self.assertEqual(waves['hordeSize'],100)
        with Image.open(resources/'Field.png') as sheet:
            self.assertEqual(sheet.size,(256,128))
            for i in range(32):
                x,y=i%8*32,i//8*32
                self.assertIsNotNone(sheet.crop((x,y,x+32,y+32)).getbbox())

    def test_horde(self):
        path=resources/'Horde.png'
        meta=Path(str(path)+'.meta').read_text()
        self.assertIn('filterMode: 0',meta)
        self.assertIn('enableMipMap: 0',meta)
        with Image.open(path) as sheet:
            self.assertEqual(sheet.size,(1024,1024))
            seen=set()
            for row in range(16):
                for frame in range(20):
                    x,y=48*frame,48*row
                    tile=sheet.crop((x,y,x+48,y+48))
                    l,t,r,b=tile.getbbox()
                    self.assertGreater(min(l,t,48-r,48-b),0,(row,frame))
                    self.assertEqual(set(tile.getchannel('A').tobytes()),{0,255})
                    self.assertNotIn(tile.tobytes(),seen,(row,frame))
                    seen.add(tile.tobytes())
            for rect in [(0,768,128,896),(128,768,256,896),(256,768,384,896),(0,896,256,928)]:
                self.assertIsNotNone(sheet.crop(rect).getbbox())

    def test_outpost(self):
        path=resources/'Outpost.png'
        meta=Path(str(path)+'.meta').read_text()
        self.assertIn('filterMode: 0',meta)
        self.assertIn('enableMipMap: 0',meta)
        with Image.open(path) as a:
            self.assertEqual(a.size,(512,512))
            self.assertEqual(a.mode,'RGBA')
            truck=a.crop((0,0,144,96))
            left,top,right,bottom=truck.getbbox()
            self.assertGreater(min(left,top,144-right,96-bottom),0)
            # Axles are 75 model units apart, projected at (0.8, 0.25).
            # Both wheel hubs must be visible and aligned with the chassis.
            for x,y in [(20,59),(80,78)]:
                hub=truck.getpixel((x,y))
                self.assertEqual(hub[3],255)
                self.assertGreater(sum(hub[:3]),2*sum(truck.getpixel((x,y+5))[:3]))
            for x,y,w,h in [(0,0,144,96),(144,0,144,96),(0,96,96,96),
                            (288,0,112,80),(400,0,112,80),(192,96,64,64)]:
                sprite=a.crop((x,y,x+w,y+h))
                self.assertGreater(sprite.getchannel('A').histogram()[255],w*h//2)
                self.assertEqual(sprite.getchannel('A').getextrema(),(0,255))
            for x,y,w,h in [(384,144,32,48),(256,192,64,64)]:
                frames=[a.crop((x+i*w,y,x+(i+1)*w,y+h)) for i in range(4)]
                self.assertEqual(len(set(f.tobytes() for f in frames)),4)
                for f in frames:
                    self.assertIsNotNone(f.getbbox())
                    self.assertEqual(f.getchannel('A').crop((0,h-1,w,h)).getextrema(),(0,0))
            beam=a.getchannel('A').crop((128,192,256,384))
            self.assertGreater(beam.getpixel((64,1)),beam.getpixel((64,155)))
            self.assertEqual(beam.getpixel((0,0)),0)

    def test_ui_sheet(self):
        path=resources/'Signal.png'
        meta=Path(str(path)+'.meta').read_text()
        self.assertIn('filterMode: 0',meta)
        self.assertIn('enableMipMap: 0',meta)
        with Image.open(path) as a:
            self.assertEqual(a.size,(512,512))
            for y,w,h,count in [(120,24,24,16),(152,80,32,6)]:
                icons=[a.crop((x*w,y,(x+1)*w,y+h)) for x in range(count)]
                self.assertEqual(len(set(icon.tobytes() for icon in icons)),count)
                self.assertTrue(all(icon.getbbox() for icon in icons))
            def glyph(i):
                x,y=i%32*8,192+i//32*10
                return a.crop((x,y,x+5,y+7)).getchannel('A').tobytes()
            ru=[glyph(i) for i in range(95,128)]
            self.assertEqual(len(set(ru)),33)
            self.assertNotIn(glyph(ord('?')-32),ru)
            self.assertNotIn(glyph(0),ru)

    def test_rebuild(self):
        from tempfile import TemporaryDirectory
        with TemporaryDirectory() as work:
            dest=Path(work)/resources
            dest.mkdir(parents=True)
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('art.py')],cwd=work,check=True)
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('butcher.py')],cwd=work,check=True)
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('commanders.py')],cwd=work,check=True)
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('horde.py')],cwd=work,check=True)
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('field.py')],cwd=work,check=True)
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('rooms.py')],cwd=work,check=True)
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('outpost.py')],cwd=work,check=True)
            subprocess.run([sys.executable,Path(__file__).resolve().with_name('ui_art.py')],cwd=work,check=True)
            self.assertEqual({p.stem for p in dest.glob('*.png')},{'Night','Defence','Mutants','Butcher','Commanders','Horde','Field','Rooms','Outpost','Signal'})
            for p in dest.glob('*.png'):
                self.assertEqual(Image.open(p).tobytes(),Image.open(resources/p.name).tobytes())

if __name__=='__main__':
    unittest.main()
