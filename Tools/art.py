"""Rebuild original point-filtered night atlas with Pillow. Coordinates start at top left."""
from PIL import Image,ImageDraw
from random import Random
import math
rng=Random(620)
r=rng.randrange
atlas=Image.new('RGBA',(512,512))
ink='#080f1d'
steel='#42516a'
rim='#8691a3'
dark='#1b263b'
gold='#ffb643'
lamp='#fff5ab'
def tile(x,y,w,h):
 global im,d,box,line,oval,origin
 origin=x,y
 im=Image.new('RGBA',(w,h))
 d=ImageDraw.Draw(im)
 box=d.rectangle
 line=d.line
 oval=d.ellipse
def finish():
 atlas.paste(im,origin)
def plate(a,b,c,e,color=steel,edge=rim):
 box((a,b,c,e),color,ink)
 line((a+1,b+1,c-1,b+1),edge)
 line((a+1,e-1,c-1,e-1),dark)
for i in range(24):
 tile(i%8*48,i//8*48,48,48)
 for y in range(48):
  for x in range(48):
   k=r(-3,4)+int(2*math.sin(x*.31+i)*math.sin(y*.19))
   im.putpixel((x,y),(29+k,41+k,62+k,255))
 for j in range(80):
  x,y=r(48),r(48)
  line((x,y,x+r(1,4),y),rng.choice(['#1a2639','#24334b','#162338','#293751']))
 if i%3==0:
  x,y=0,r(12,36)
  for j in range(12):
   u,v=x+r(2,7),y+r(-5,6)
   line((x,y+1,u,v+1),'#35435b')
   line((x,y,u,v),ink)
   if j%4==0:line((u,v,u-3,v-5,u,v-8),ink)
   x,y=u,v
 if i%5==1:
  oval((12,20,33,26),'#111b2c')
  for j in range(15):
   x,y=r(10,31),r(17,26)
   line((x,y,x+r(2,8),y),'#131f32')
 if i%4==2:
  for j in range(8):
   x,y=r(9,24),r(9,23)
   line((x,y,x+1,y),rng.choice([ink,steel,'#574d40']))
 finish()
tile(0,144,192,160)
oval((3,4,188,155),None,'#8e7646',4)
for x in [55,118]:box((x,34,x+17,125),'#907b50')
box((65,70,126,87),'#907b50')
for j in range(11300):
 x,y=r(192),r(160)
 if im.getpixel((x,y))[3]:line((x,y,x+r(3),y),rng.choice(['#685e49','#595546','#ae8d50',(0,0,0,0)]))
finish()
tile(192,144,96,64)
for x in range(0,96,48):
 plate(x,25,x+47,62,'#353e52','#697489')
 for j in range(62):
  a,b=x+r(1,45),r(28,60)
  line((a,b,a+r(3),b),rng.choice([dark,'#404a5b','#515b68']))
 for a in [x,x+44]:
  plate(a,9,a+4,62)
 for y in [13,20]:
  line((x,y,x+47,y),ink)
  for a in range(x+4,x+47,8):
   line((a-2,y-2,a+2,y+2),rim)
   line((a-2,y+2,a+2,y-2),ink)
finish()
tile(288,144,96,64)
for i in range(-48,96,8):
 for s in [1,-1]:
  for j in range(48):
   x=i+j
   if 0<=x<96:d.point((x,36+s*(j-24)),steel if s==1 else ink)
for x in [1,88]:
 plate(x,10,x+6,63)
 box((x,6,x+6,11),'#e63433',ink)
 box((x+2,7,x+4,9),'#ffedbc')
for y in [13,57]:line((0,y,95,y),ink,2)
finish()
tile(384,144,64,64)
plate(4,8,59,61)
for y in range(16,60,8):
 for x in range(6+y%16,52,16):box((x,y,x+12,y+5),'#32394a')
plate(0,4,63,13)
plate(8,19,55,42,ink)
for x in [11,25,39]:
 box((x,22,x+11,38),'#d77b29')
 box((x+2,23,x+9,34),gold)
 line((x+2,23,x+2,33),lamp,2)
plate(41,32,55,61)
box((45,39,50,41),'#6bdeff')
finish()
tile(448,144,64,64)
plate(1,32,62,41,'#a8a6a0')
for x in range(8,60,16):line((x,34,x-5,39),'#922a32',6)
plate(1,27,10,57,'#ac6828')
box((3,23,8,28),lamp)
finish()
tile(192,208,96,80)
for x in [7,36,68]:
 oval((x,48,x+18,75),ink)
 oval((x+3,52,x+15,70),steel,dark,3)
plate(3,18,57,57,'#514f42')
d.polygon([(3,18),(14,7),(50,7),(58,18)],'#69685a',ink)
for x in [7,22,37]:
 plate(x,22,x+13,37,ink)
 plate(x,38,x+13,54,'#47473d','#666555')
d.polygon([(43,19),(59,19),(71,37),(50,37)],'#101e31',ink)
line((46,24,57,31,53,24,56,30,65,27),rim)
d.polygon([(49,37),(70,36),(92,44),(64,46)],'#696458',ink)
plate(53,45,93,61,'#444439')
for x in range(64,85,3):line((x,49,x,58),ink,2)
for x in [56,86]:box((x,48,x+5,53),'#a7804c',ink)
plate(49,60,95,65)
for j in range(40):
 x,y=r(8,47),r(10,18)
 line((x,y,x+2,y),'#382e2c')
finish()
for k in range(6):
 tile(192+k*48,288,48,48)
 if k==0:
  for y in [31,23,15]:
   for x in [1+y%3,23+y%3]:
    box((x,y,x+20,y+9),'#655547',ink)
    line((x+3,y+1,x+16,y+1),'#9d8767')
    line((x+2,y+6,x+18,y+7),'#453a36')
 if k==1:
  plate(14,11,33,41,'#792f38','#c77658')
  for y in [15,30]:plate(14,y,33,y+5,'#c4a688')
  oval((14,6,33,13),'#603442',ink)
  oval((18,8,22,11),ink)
 if k==2:
  plate(6,9,41,42,'#584838','#997655')
  for x in range(12,40,6):line((x,12,x,40),'#392b26')
  for x in [10,37]:line((x,12,47-x,39),'#927859',3)
 if k==3:
  plate(20,5,26,45)
  plate(13,9,34,25,'#af5f23')
  box((16,12,31,21),lamp)
  line((23,10,23,24),'#996624')
 if k==4:
  for j in range(38):
   x,y=r(6,42),r(33,45)
   line((x,y,x+r(-6,7),y-r(4,19)),rng.choice(['#434b27','#777137','#2f401f',ink]),2)
 if k==5:
  plate(4,11,44,40)
  plate(8,16,40,37,dark)
  for x in [11,33]:plate(x,11,x+4,40)
  box((18,24,29,26),'#59d9f6')
 finish()
tile(288,208,96,64)
for j in range(55):
 x,y=r(9,78),r(21,42)
 line((x,y,x+r(4,19),y),'#101e31',3)
for j in range(36):
 x,y=r(10,80),r(22,42)
 line((x,y,x+r(1,9),y),rng.choice([steel,'#263f60','#294564']))
finish()
tile(384,208,128,80)
for y in range(80):
 for x in range(128):
  t=max(0,1-math.hypot((x-64)/64,(y-40)/40))
  im.putpixel((x,y),(255,255,255,int(t*t*255)))
finish()
tile(384,0,128,144)
for x in (4,115):
 for y in range(0,144,4):
  line((x,y,x+6,y+2),(5,10,18,105),2)
for y in range(0,144,36):box((62,y,65,y+21),'#777a79')
for j in range(220):
 x,y=r(61,67),r(144)
 d.point((x,y),(0,0,0,0))
finish()
def save():
 atlas.save('Assets/PixelZombieSurvivor/Resources/Night.png')
# Two idle poses, eight strides and six attack poses per actor.
for kind in range(5):
 for f in range(16):
  tile(f*32,336+kind*32,32,32)
  player,runner,brute,acid=kind==0,kind==2,kind==3,kind==4
  step=[0,0,0,2,4,2,0,-2,-4,-2,0,1,2,1,0,0][f]
  swing=[0]*10+[0,2,5,5,3,1]
  reach=swing[f]
  y=13+(f in [1,3,7,12])-(kind==3)
  x=15+(2 if runner else 0)+reach//2
  skin=['#efaf77','#a2a577','#d19a87','#956476','#91a34c'][kind]
  coat=['#6c7039','#813948','#914344','#6a485c','#707b39'][kind]
  shade=['#38402c','#482638','#44202f','#503049','#404e28'][kind]
  def limb(points,col,w):
   line(points,ink,w+2)
   line(points,col,w)
  for sign in [-1,1]:
   foot=14+sign*(4+step)-(3 if runner else 0)
   b=29-(sign*step>0)*2
   limb([(x+sign*3,y+6),(foot,b-2)],dark if sign<0 else '#494956',4 if brute else 3)
   box((foot-2,b-2,foot+3,b),ink)
   line((foot,b-1,foot+2,b-1),'#685a50')
  w=8 if brute or acid else 4 if runner else 6
  if player:plate(4,11,11,22,'#615332','#a59052')
  oval((x-w,y-3,x+w,y+10),coat,ink)
  box((x-w+2,y+5,x+w-2,y+8),shade)
  if player:
   for j in [11,15,19]:plate(j,15,j+3,21,'#544b30','#b8a46c')
  if acid:
   oval((11,y,26,y+11),'#9b9553',ink)
   for a,b in [(18,19),(22,15),(10,12),(21,21)]:oval((a,b,a+2,b+2),'#c3fc34','#587529')
  for sign in [-1,1]:
   a=x+sign*w
   e=min(29,a+sign*2+reach-(step*sign//2))
   b=y+(3 if player else 7)-reach
   width=6 if brute else 2 if runner else 3
   limb([(a,y),(a+sign*2,y+2),(e,b)],skin if not player else coat,width)
   oval((e-width//2-1,b-1,e+width//2+1,b+3),skin if not player else dark,ink)
  h=x+(3 if runner else 1)
  t=y-(9 if player or brute else 8)
  oval((h-5,t,h+5,t+10),skin,ink)
  box((h-2,t+6,h+4,t+10),skin,ink)
  for j in [-1,3]:
   box((h+j-1,t+4,h+j+1,t+6),ink)
   d.point((h+j,t+5),lamp if not player else '#a7ceeb')
  line((h,t+8,h+3,t+8),ink)
  if not player:
   d.point((h+1,t+8),'#f8e6ab')
   line((h-3,t+6,h-2,t+8),'#883338')
   line((h-2,t+1,h+1,t+1),'#c3be91')
  else:
   oval((h-8,t-3,h+7,t+4),'#626833',ink)
   line((h-5,t,h+3,t),'#a6a64c',2)
   box((h-8,t+2,h+8,t+4),ink)
   line((h-6,t+3,h+7,t+3),gold)
   line((h-2,t+3,h+4,t+3),lamp)
  finish()
for k in range(6):
 tile(k*32,496,32,16)
 end=[20,25,30,31,31,31][k]
 plate(9,4,end,7)
 plate(9,4,16,9)
 line((11,9,10,13),ink,4)
 line((11,9,10,13),'#594740',2)
 if k:
  plate(1,5,9,9,'#895130' if k in [2,5] else steel)
  plate(17,5,end-5,8,'#955b33' if k in [2,5] else dark)
  if k!=5:plate(15,8,22 if k==4 else 18,14)
  if k in [3,4]:plate(11,1,18,4)
  line((end-2,3,end-2,6),ink)
 finish()
for i in range(4):
 tile(192+i*16,496,16,16)
 if i==0:
  d.polygon([(1,3),(5,2),(8,5),(11,2),(14,3),(15,7),(8,14),(1,8)],'#d52337',ink)
  line((3,5,5,4),'#ffb294',2)
 if i==1:
  d.polygon([(1,3),(8,1),(14,3),(13,10),(8,15),(2,10)],rim,ink)
  box((4,4,8,10),steel)
 if i==2:
  oval((1,1,14,14),gold,ink)
  oval((4,3,11,12),'#d68a1c',lamp)
  line((8,5,8,10),lamp,2)
 if i==3:
  oval((1,1,14,12),'#ded5b9',ink)
  box((5,10,10,13),'#ded5b9')
  for x in [4,9]:box((x,6,x+2,8),ink)
 finish()
tile(256,496,32,16)
d.polygon([(0,8),(10,4),(7,0),(17,5),(31,7),(17,9),(9,14),(10,10)],'#ff9124')
line((1,7,23,7),lamp,3)
finish()
tile(288,496,16,16)
oval((1,1,14,14),None,'white')
finish()
save()
atlas=Image.new("RGBA",(512,512))
cyan='#55eaff'
for k in range(11):
 for lv in range(5):
  i=k*5+lv
  tile(i%16*24,i//16*24,24,24)
  plate(0,9,23,22,steel if lv else '#614c37')
  for x in range(2,22,6):line((x,20,x+2,17),gold,2)
  if k in [0,10]:
   plate(4,4,19,17)
   oval((6,3,17,14),'#50607a',ink)
   box((9,6,14,11),dark,ink)
   if k==10:line((5,14,18,14),gold,2)
  if k in [1,2]:
   plate(2,2,21,17)
   plate(5,5,18,15,dark)
   if k==1:
    for y in range(7,15,3):line((7,y,16,y),cyan,2)
   else:
    line((12,6,12,14),'#57ef9a',3)
    line((8,10,16,10),'#57ef9a',3)
  if k==3:
   plate(0,5,23,19,'#696979','#9998a3')
   for x in [5,15,23]:line((x,7,x-5,13),'#973b45',4)
  if k==4:
   for x in [1,18]:plate(x,2,x+4,18)
   for y in [6,12]:line((4,y,9,y-2,12,y+2,19,y),cyan)
  if k==5:
   for x in [3,15]:plate(x,4,x+5,17,'#ac4133')
   plate(8,7,15,14)
   box((10,9,13,12),gold)
  if k==6:
   for x,y in [(8,6),(2,12),(14,12)]:
    oval((x,y,x+7,y+6),dark,ink)
    box((x+3,y+1,x+4,y+2),'#ff343c')
  if k==7:
   for a in range(3):oval((3+a*2,2+a*2,20-a*2,17-a*2),None,cyan)
  if k==8:
   for x in [3,10,17]:
    plate(x,2,x+4,15)
    box((x+1,3,x+3,6),'#ed5342')
  if k==9:
   for x in [0,15]:oval((x,2,x+8,8),steel,ink)
   plate(5,5,18,14)
   line((12,7,12,12),'#55f9b9',2)
   line((9,9,15,9),'#55f9b9',2)
  if lv>=3:
   for x in [0,19]:plate(x,6,x+4,20)
  for x in range(lv+1):line((3+x*4,21,4+x*4,21),lamp)
  finish()
for lv in range(5):
 tile(lv*32,96,32,24)
 for y in ([10] if lv<2 else [7,13] if lv<4 else [5,10,15]):
  plate(14,y,29,y+3)
  box((26,y,28,y+2),gold)
 plate(9,8-lv,19,16+lv,steel if lv else '#89694b')
 line((11,10,16,10),gold)
 finish()
atlas.save('Assets/PixelZombieSurvivor/Resources/Defence.png')
