"""Eight walk and eight combat poses with ground warnings."""
from pathlib import Path
from PIL import Image, ImageDraw
from boss_frames import butcher

out=Image.new('RGBA',(512,512))
for f in range(16):
    out.paste(butcher(f),(f%4*96,f//4*96))

# Ground warning ring and a chevron lane in the unused atlas margin.
p=ImageDraw.Draw(out)
p.ellipse((386,2,509,125),fill=(255,255,255,30),outline='white',width=2)
for a in range(0,360,30):p.arc((390,6,505,121),a,a+15,fill='white',width=2)
p.rectangle((0,384,255,447),fill=(255,255,255,38))
for y in [384,446]:p.line((0,y,255,y),'white',2)
for x in range(8,252,31):p.line((x,404,x+10,416,x,428),'white',3)
out.save(Path('Assets/PixelZombieSurvivor/Resources/Butcher.png'))
