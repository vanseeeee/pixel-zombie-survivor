"""Columns 0–3 stride, 4–5 wind-up, 6 release, 7 recovery."""
from PIL import Image, ImageDraw
from pathlib import Path
from boss_frames import pose
import math

atlas=Image.new('RGBA',(1024,512))
for k in range(5):
 for f in range(8):
  atlas.paste(pose(k,f),(f*96,k*96))

def oval(x,y,w,h,c,b=None):
 d.ellipse((x-w,y-h,x+w,y+h),c,b,2)

# The ring marks the damage boundary. Keep the texture inside it.
for row in range(2):
 for frame in range(3):
  im=Image.new('RGBA',(64,64))
  d=ImageDraw.Draw(im)
  def polar(t,r):
   return (round(32+r*math.cos(t)),round(32+r*math.sin(t)))
  pulse=frame*math.tau/3
  for size,colour in zip((28,26,21),(
      ('#651139b0','#380e29d0','#7215369a') if row else
      ('#91c329c0','#387121c0','#608d27a0'))):
   d.polygon([polar(t,size+1.4*math.sin(5*t+pulse)+math.cos(t*9))
              for t in (i*math.pi/48 for i in range(96))],colour)
  if row:
   for i in range(12):
    t=i*math.pi/6
    pts=[polar(t+.16*math.sin(k+pulse),k*5+3) for k in range(6)]
    d.line(pts,'#4e102b',4)
    d.line(pts,'#bb3255',2)
    d.line([pts[3],polar(t+.35,23)],'#fc6772',1)
   for size,c in [(10,'#360d27'),(7,'#c63057'),(5,'#ff746f'),(3,'#ffdd9c')]:
    oval(32,32,size+frame,size+frame,c,None)
  else:
   for i in range(17):
    x,y=polar(i*2.4,5+i)
    r=1+(frame+i)%3
    oval(x,y,r,r,'#37621f',None)
    d.arc((x-r,y-r,x+r,y+r),160,320,'#d7ff70')
    d.point((x-1,y),'#fcffe1')
  atlas.paste(im,(768+frame*64,row*64))
atlas.save(Path('Assets/PixelZombieSurvivor/Resources/Commanders.png'))
