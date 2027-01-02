"""Pack the portable Mono build in a new ZIP and verify the player and its relative shortcut."""
from pathlib import Path
import zipfile, struct, uuid, hashlib, sys
root=Path(sys.argv[1])
exe=root/'PixelZombieSurvivor.exe'
data=root/'PixelZombieSurvivor_Data'
assert exe.read_bytes()[:2]==b'MZ'
assert struct.unpack_from('<H',exe.read_bytes(),struct.unpack_from('<I',exe.read_bytes(),60)[0]+4)[0]==0x8664
for f in ['UnityPlayer.dll','MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll','PixelZombieSurvivor_Data/Managed/Assembly-CSharp.dll','PixelZombieSurvivor_Data/level0','PixelZombieSurvivor_Data/globalgamemanagers']:
 assert (root/f).stat().st_size>10000
resources=Path(__file__).resolve().parents[1]/'Assets/PixelZombieSurvivor/Resources'
expected={f.name for f in resources.iterdir() if f.suffix in ('.png','.ttf','.json')}
assert {f.name for f in (data/'StreamingAssets').iterdir()}==expected
for name in expected:
 assert (data/'StreamingAssets'/name).read_bytes()==(resources/name).read_bytes()
# Portable relative shell link with no arguments, absolute paths or machine-specific data.
def string(s):
 raw=s.encode('utf-16le')
 return struct.pack('<H',len(raw)//2)+raw
header=struct.pack('<I16sIIQQQIiIHHII',76,uuid.UUID('00021401-0000-0000-c000-000000000046').bytes_le,0x8c,0x20,0,0,0,exe.stat().st_size,0,1,0,0,0,0)
assert len(header)==76
link=header+string('Pixel Zombie Survivor 2.0')+string('.\\'+exe.name)+bytes(4)
dest=Path(sys.argv[2])
with zipfile.ZipFile(dest,'x',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
 for f in sorted(root.rglob('*')):
  if f.is_file(): z.write(f,f.relative_to(root).as_posix())
 z.writestr('Pixel Zombie Survivor.lnk',link)
with zipfile.ZipFile(dest) as z:
 assert z.testzip() is None
 assert all('\\' not in n and '..' not in n and not n.endswith(('.log','.pdb')) for n in z.namelist())
 assert z.read(exe.name)==exe.read_bytes()
 assert z.read('Pixel Zombie Survivor.lnk')[76:].endswith(string('.\\'+exe.name)+bytes(4))
 print(len(z.namelist()),'files',dest.stat().st_size,hashlib.sha256(dest.read_bytes()).hexdigest())
