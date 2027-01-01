"""Five original boss sheets. Columns 0–3 stride, 4–5 wind-up, 6 release, 7 recovery."""
from PIL import Image,ImageDraw
from pathlib import Path
import math
ink='#0b0d20'
metal='#47475c'
rim='#96a1ab'
atlas=Image.new('RGBA',(1024,512))
def oval(x,y,w,h,c,b=ink):
 d.ellipse((x-w,y-h,x+w,y+h),c,b,2)
def rect(x,y,w,h,c):
 d.rectangle((x,y,x+w,y+h),c,ink,2)
def poly(points,c):
 d.polygon(points,c)
 d.line(points+[points[0]],ink,2)
def limb(points,w,c,hi):
 d.line(points,ink,w+4,joint='curve')
 d.line(points,c,w,joint='curve')
 d.line([(x-2,y-2) for x,y in points],hi,max(2,w//3),joint='curve')
def blister(x,y,r):
 oval(x,y,r,r,'#728337')
 oval(x-1,y-1,r-2,r-2,'#bada32',None)
 d.line((x-2,y-2,x,y-3),'#ffffba',2)
def spike(x,y,a,b,w):
 poly([(x-w,y),(a,b),(x+w,y+3)],'#4c8eb5')
 d.polygon([(x-w+2,y-1),(a,b+4),(x,y-3)],'#bcf7fc')
def plate(x,y,w,h,col=metal):
 rect(x,y,w,h,col)
 d.line((x+2,y+2,x+w-2,y+2),rim)
 d.line((x+2,y+h-2,x+w-2,y+h-2),'#282439',2)
def eyes(x,y,c):
 for a in [-7,6]:
  rect(x+a-3,y-2,8,7,ink)
  d.rectangle((x+a-1,y,x+a+3,y+2),c)
  d.point((x+a,y+1),'#ffffe2')
for k in range(5):
 for f in range(8):
  im=Image.new('RGBA',(96,96));d=ImageDraw.Draw(im)
  y=[0,-2,0,-1,2,-3,4,1][f]
  swing=[0,2,0,-2,5,10,-4,-1][f]
  stride=[-4,0,4,1,0,-1,1,2][f]
  for s in [-1,1]:
   a=48+s*17+stride
   b=87-(s*stride>0)*4
   if k in [0,2,3]:
    limb([(48+14*s,57),(a,71),(a,b)],14,metal if k!=2 else '#305470','#667088')
    plate(a-8,b-4,19,8)
    d.line((a-6,b+1,a+8,b+1),'#241e34',2)
  if k==0:
   for s in [-1,1]:
    x=48+32*s
    limb([(48+16*s,36+y),(x,43+y),(x+s*4,63+y-swing)],14,'#5d5839','#95924e')
    oval(x+s*4,65+y-swing,9,10,'#7c733e')
    for j in [-5,0,5]:d.line((x+s*4+j,66+y-swing,x+s*4+j,72+y-swing),'#3b3426',2)
   oval(46,45+y,30,34,'#525137')
   oval(49,53+y,24,24,'#8e8646')
   oval(51,55+y,18,19,'#b6b048',None)
   for a,b,r in [(27,31,9),(20,38,5),(31,48,5),(62,36,7),(61,56,6),(52,65,4),(73,24,9),(81,33,5),(37,19,6)]:
    blister(a,b+y,r+(f==5))
   oval(47,24+y,16,15,'#74743e')
   eyes(48,17+y,'#fff364')
   oval(49,32+y,11,6+max(0,swing//2),ink)
   for x in range(41,58,4):d.line((x,28+y,x,31+y),'#f4d8aa',2)
   for x in [45,51,54]:d.line((x,35+y,x,42+y+(x+f)%7),'#bdfe33',2)
  if k==1:
   for s in [-1,1]:
    for j in range(3):
     end=48+s*(38-j*7)
     limb([(48+s*11,46+y),(end,39+j*12+y),(end+s*3,59+j*12+s*stride)],4,'#532743','#ad556d')
    for j in [0,1]:
     x=48+s*(43-j*6);h=14+12*j+y+swing
     poly([(48+s*6,43+y),(x,h),(x-s*2,h+19),(48+s*22,53+y)],'#773658')
     d.line((48+s*13,42+y,x-s*3,h+6),'#ed997c',2)
   oval(48,56+y,20,27,'#522442')
   for j in range(4):
    a=16-j*2
    oval(48,47+y+j*9,a,6,'#a44561')
    d.line((48-a+4,46+y+j*9,48+a-4,46+y+j*9),'#ffbc5f',2)
   for s in [-1,1]:
    for j in (0,1,2):
     x=48+s*(7+j*6)
     poly([(x-5,33+y),(x+s*3,7+y+j*5),(x+6,32+y)],'#e4ae61')
   oval(48,31+y,15,14,'#362037')
   eyes(48,26+y,'#ffb045')
   for s in [-1,1]:
    poly([(48+s*4,35+y),(48+s*14,32+y),(48+s*7,49+y)],'#e8c699')
  if k==2:
   oval(46,48+y,35,27,'#254061')
   for s in [-1,1]:
    for j in range(3):
     x=48+s*(13+j*9)
     spike(x,37+y,x+s*8,7+j*7+y,10)
    x=48+s*32
    limb([(x,42+y),(x+3*s,64+y-swing)],15,'#365476','#89bfda')
    spike(x,67+y-swing,x+6*s,40+y-swing,10)
   oval(48,43+y,22,22,'#446482')
   for s in [-1,1]:
    x=48+s*15
    poly([(x,45+y),(x+s*16,37+y),(x+s*19,22+y),(x+s*10,26+y),(x,34+y)],'#c6eef4')
   eyes(48,39+y,'#7dffff')
   for j in range(5):
    x=32+j*8
    poly([(x-5,50+y),(x+4,49+y),(x,64+y+8*(j==2))],'#a2e8fc')
   spike(48,36+y,48,12+y,8)
  if k==3:
   for s in [-1,1]:
    x=48+s*29
    plate(x-11,13+y,22,29,'#494c40')
    for j in [0,1]:
     for m in [0,1]:
      oval(x-5+10*m,21+y+j*11,4,4,'#bd362c')
      d.point((x-6+10*m,20+y+j*11),'#ffe9a8')
    plate(x-10,42+y,20,19,'#535841')
    b=53+y-swing//2
    for j in [-6,0,6]:
     plate(x+j-3,b,6,20)
     d.line((x+j,b+15,x+j,b+18),'#ff8124',2)
   plate(26,30+y,44,40,'#4e523c')
   for j in range(3):plate(32,44+y+j*8,32,8,'#383c34')
   for j in range(7):
    x=30+j*5
    d.line((x,63+y-j*3,x+3,68+y-j*3),'#dca456',3)
   plate(35,13+y,26,26)
   plate(32,8+y,32,12,'#666642')
   rect(36,21+y,24,9,ink)
   d.line((39,25+y,57,25+y),'#ee4f38',3)
   d.line((40+f,25+y,44+f,25+y),'#ffe8af',2)
  if k==4:
   for j in range(10):
    t=j*math.pi/5
    a,b=math.cos(t),math.sin(t)
    pts=[(48+int(a*18),48+int(b*18)),(48+int(a*36-b*9),48+int(b*36+a*9)),(48+int(a*40+b*swing),48+int(b*40-a*swing))]
    limb(pts,5,'#711c40','#d24850')
    oval(*pts[-1],3,3,'#ec7568')
   for s in (-1,1):
    for j in range(4):
     oval(48+s*(19-j),29+j*12+y,12,12,'#832345')
   oval(48,48+y,24,30,'#ad2e46')
   oval(48,48+y,20,24,'#451331')
   for s in [-1,1]:
    for j in range(4):
     x=48+s*20;b=29+j*12+y
     poly([(x,b),(x-s*12,b+6),(x,b+11)],'#dca188')
   oval(48,48+y,14,12+max(0,swing//2),'#ff6333')
   oval(48,48+y,8,10,'#ffcf53',None)
   oval(48+stride//2,48+y,3,10,ink)
   box=(45,42+y,48,45+y)
   d.rectangle(box,'#fff4c2')
  atlas.paste(im,(f*96,k*96))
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
