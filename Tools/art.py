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
# Landscape materials, perimeter landmarks and six boss portraits.
for k,base in enumerate([(54,43,48),(38,56,64),(84,110,141),(23,46,57),(65,24,43)]):
 for i in range(8):
  tile(i*48,128+k*48,48,48)
  for y in range(48):
   for x in range(48):
    m=r(-3,4)+int(3*math.sin((y+i)*.3)*math.sin(x*.31))
    im.putpixel((x,y),tuple(c+m for c in base)+(255,))
  if k==1 or k==3:
   for n in [0,24]:
    line((0,n,47,n),dark)
    line((n,0,n,47),dark)
   if k==3:line((4,4,4,19,19,19),'#376874')
  for j in range(7):
   x,y=r(48),r(48)
   if k==4:line((x,y,x+3,y-6,x+8,y-7),'#6b233c',2)
   elif k==2:line((x,y,x+6,y),'#6684a0')
   elif k==0:line((x,y,x-5,y+4,x-2,y+7),'#221f2b')
  finish()
 tile(384,128+k*48,64,48)
 if k==0:
  plate(0,7,63,47,'#413947')
  for x in [6,25,44]:
   plate(x,11,x+12,36,ink)
   for a in range(x+2,x+10):
    line((a,34,a,r(14,32)),'#d94e25')
    line((a,35,a,r(26,35)),gold)
 if k==1:
  plate(0,5,63,47,'#697580')
  plate(5,9,24,30,'#d6d3bf')
  for b in [(8,19,21,19),(15,12,15,26)]:line(b,'#b52e39',5)
  for x in [30,45]:plate(x,11,x+14,47,steel)
 if k==2:
  for x in [17,45,33]:
   box((x-3,33,x+3,47),'#342a2b')
   for j in [17,10,3]:
    d.polygon([(x,j),(x-15,j+21),(x+15,j+21)],'#183547',ink)
    d.polygon([(x,j),(x-12,j+15),(x,j+10),(x+12,j+15)],'#a5c5d8')
 if k==3:
  for x in (4,35):
   plate(x,1,x+24,47)
   plate(x+2,6,x+22,40,'#14626c',cyan)
   oval((x+6,10,x+17,28),'#67c774',ink)
   line((x+4,10,x+4,35),cyan)
 if k==4:
  for j in range(36):
   x,y=r(56),r(36)
   oval((x,y,x+12,y+15),'#79273c','#371528')
   line((x+2,y+6,x+5,y+3),'#e05351',2)
 finish()
for k,col in enumerate(['#a96257','#779d3d','#83568c','#80c6e5','#656f58','#be2941']):
 tile(k*80,368,80,80)
 for x in [17,46]:
  plate(x,50,x+17,75,dark)
  oval((x-2,70,x+19,78),ink)
 oval((12,14,68,66),col,ink,3)
 for s in [-1,1]:
  x=40+26*s
  oval((x-12,22,x+12,51),col,ink,2)
  oval((x-11,39,x+11,59),col,ink,2)
  if k in [2,3]:
   for j in [0,12,24]:
    a=40+(12+j)*s
    d.polygon([(a-8,25),(a,0+j//2),(a+7,27)],'#cbdef3' if k==3 else '#e5c27c',ink)
 oval((24,6,56,36),col,ink,2)
 for x in [31,46]:
  box((x,18,x+5,23),ink)
  line((x+1,19,x+4,19),lamp,2)
 for x in range(33,50,4):plate(x,28,x+4,33,'#f7ce9e')
 if k==0:
  box((28,37,52,61),'#987866',ink)
  line((10,67,16,24),'#633c38',4)
  plate(12,21,29,39,'#9b9091')
 if k==1:
  for x,y in [(15,18),(50,41),(62,14),(33,46),(11,43)]:
   oval((x,y,x+12,y+12),'#afe336','#47592b',2)
   oval((x+4,y+2,x+8,y+5),lamp)
 if k==2:
  for y in [34,43,52]:oval((23,y,58,y+10),'#c28047',ink)
 if k==3:
  for x in range(24,56,8):d.polygon([(x,35),(x+8,35),(x+4,59)],'#d6faff',steel)
 if k==4:
  plate(23,7,58,18)
  for x in [7,56]:
   plate(x,11,x+16,40)
   for y in [15,25]:oval((x+4,y,x+12,y+8),'#f94633',ink)
 if k==5:
  for j in range(12):
   x,y=r(7,61),r(2,56)
   oval((x,y,x+14,y+16),'#a22f43','#520e2a',2)
  oval((17,17,64,56),'#d56b60',ink,3)
  oval((27,21,53,52),gold,ink,3)
  oval((35,23,45,50),ink)
 finish()
tile(0,448,128,64)
for y in [5,51]:plate(54,y,116,y+6)
d.polygon([(1,32),(70,21),(70,43)],steel,ink)
plate(4,17,12,46)
oval((45,7,126,56),'#526052',ink,3)
oval((91,11,122,52),'#21405a',ink,3)
line((108,17,117,25),'#779caa',3)
line((95,32,124,32),ink,3)
plate(59,12,88,51,dark)
for x in [55,91]:box((x,40,x+4,46),gold)
finish()
atlas.save('Assets/PixelZombieSurvivor/Resources/Defence.png')
# Specialist enemies, protecting gear and raised weapons.
base=Image.open('Assets/PixelZombieSurvivor/Resources/Night.png')
atlas=Image.new('RGBA',(512,512))
for k in range(4):
 for j in range(16):
  tile(j*32,k*32,32,32)
  y=336+[4,3,2,1][k]*32
  im.paste(base.crop((32*j,y,32*j+32,y+32)))
  a=1 if j in [1,3,7,12] else 0
  if k==0:
   for x,y in [(5,10),(19,11),(12,17),(5,18),(22,18)]:
    oval((x,y+a,x+6,y+a+6),'#b63142',ink)
    oval((x+1,y+a+1,x+4,y+a+4),gold if j%3 else lamp)
  if k==1:
   plate(14,9+a,29,28,steel)
   plate(16,12+a,27,17+a,dark)
   line((18,15+a,25,15+a),cyan)
   for x in [18,23,28]:line((x,21,x-2,24),gold,2)
  if k==2:
   oval((14,1+a,27,8+a),'#bc702d',ink)
   box((21,4+a,29,6+a),lamp,ink)
   line((4,26,23,13-j%3),'#886345',3)
   line((16,12-j%3,28,16-j%3),rim,3)
  if k==3:
   d.polygon([(3,27),(10,4),(17,0),(24,5),(21,7),(15,5),(12,11),(25,26)],'#573569',ink)
   line((26,27,26,4),'#aa775b',2)
   oval((23,2,29,8),'#76ffce' if j%2 else '#39b69c',ink)
   line((16,9,21,9),cyan)
  finish()
# 3x5 digit glyphs and unique perk emblems.
for i,rows in enumerate(['75557','26227','71747','71717','55711','74717','74757','71111','75757','75717']):
 tile(i*5,128,5,7)
 for y,row in enumerate(rows):
  for x in range(3):
   if int(row)&(4>>x):d.point((x+1,y+1),'white')
 finish()
for i in range(30):
 tile(i*16,144,16,16)
 plate(0,0,15,15,dark)
 for j in range(5):
  if i//6>=j:line((2+2*j,12,2+2*j,13),gold)
 im.alpha_composite(base.crop((i%6*32,496,i%6*32+32,512)).resize((14,8),Image.Resampling.NEAREST),(1,3))
 finish()
# Transparent overlays applied above the current upgrade level.
for stage in range(3):
 tile(stage*24,160,24,24)
 for x,y in [(4,14),(6,15),(14,7)]:
  line((x,y,x+3,y-3),ink)
  line((x,y+1,x+2,y-1),rim)
 if stage>0:
  line((8,4,12,10,9,13,16,19),ink,2)
  line((10,12,16,13,19,10),ink)
 if stage>1:
  oval((7,8,15,16),'#241926',ink)
  line((8,14,12,11,14,14),gold)
  box((10,13,11,14),lamp)
 finish()
# Weathered blast panels, looped razor wire, and wet footprints beneath each lamp.
for k in range(4):
 tile(96*k,192,96,72)
 for x in (0,48):
  plate(x,25,x+47,67,'#343d55','#768399')
  for j in range(92):
   a,b=x+r(2,44),r(28,66)
   box((a,b,a+r(4),b+r(1,4)),rng.choice(['#2b3347','#3d465d','#30374f','#4b5469']))
  for a in range(x+4,x+46,5):
   line((a,29,a,29+r(2,19)),(30,39,58,208))
  plate(x,22,x+47,28,'#505973','#808697')
  for a in [x,x+44]:
   plate(a,9,a+4,67,'#293249','#70778a')
   for b in [24,36,60]:d.point((a+2,b),rim)
  for a in range(x+3,x+43,9):
   oval((a,10,a+12,21),None,ink,2)
   line((a,16,a+4,10,a+8,11),steel)
   line((a+4,9,a+8,13),rim)
  line((x,16,x+47,16),ink)
  if k==1:
   d.polygon([(x+24+math.cos(i*math.pi/5-1.57)*[14,6][i%2],46+math.sin(i*math.pi/5-1.57)*[14,6][i%2]) for i in range(10)],'#586076')
  if k==2:
   line((x+15,24,x+18,36,x+12,42,x+24,47,x+27,62),ink,2)
   line((x+13,42,x+8,46,x+9,53),ink)
  for j in range(18):
   a,b=x+r(2,44),r(58,70)
   line((a,b,a+r(-4,5),b-r(1,10)),rng.choice([ink,'#4e532c','#313825','#797039']))
 finish()
for k in range(4):
 tile(k*64,264,64,64)
 for j in range(135):
  y=r(2,63)
  x=round(rng.gauss(32,3+y*.1))
  w=r(1,8)
  a=int(max(0,1-abs(x-32)/26)*(1-y/70)*r(90,255))
  line((x-w//2,y,x+w//2,y),(255,r(120,215),r(37,95),a))
 finish()
tile(256,264,16,24)
plate(1,14,14,22,'#461d2b')
plate(3,3,12,16,'#a31634','#fe6053')
box((5,5,10,13),'#ff3e32')
box((6,6,9,10),'#ffebae')
finish()
tile(272,264,96,48)
for j in range(86):
 x,y=round(rng.gauss(48,17)),round(rng.gauss(24,7))
 w=r(1,8)
 oval((x-w,y-w//2,x+w,y+w//2),rng.choice(['#49182b','#32182a','#5a1c2a','#341929']))
finish()
tile(368,264,96,48)
for y in range(48):
 for x in range(96):
  t=max(0,1-((x-48)/48)**2-((y-24)/24)**2)
  d.point((x,y),(4,7,17,int(185*t)))
finish()
tile(384,192,128,72)
for y in range(72):
 for x in range(128):
  t=max(0,1-min(x,127-x,(71-y)*1.45,y*1.45)/20)
  d.point((x,y),(3,7,22,int(132*t*t)))
finish()
# 9-slice riveted steel HUD trim, border 12 px.
tile(0,320,40,40)
for inset,col in enumerate([ink,'#080b17','#202635','#9da3ad','#4a5164','#333749','#14172a','#080e1a','#232638']):
 d.rounded_rectangle((inset,inset,39-inset,39-inset),radius=max(0,9-inset),fill=col)
box((9,9,30,30),'#151a2a')
for x in [6,33]:
 for y in [6,33]:
  box((x-1,y-1,x+1,y+1),ink)
  d.point((x,y-1),rim)
finish()
# 48 px soldier. Boots and hips follow movement while the independent gun aims.
olive='#666333'
hi='#a5a350'
lo='#373a24'
for f in range(30):
 tile(f%10*48,368+f//10*48,48,48)
 stride=[0,0,0,3,6,3,0,-3,-6,-3][f%10]
 rush=10<=f<20
 slide=20<=f<23
 dead=f>=25
 dip=(f in [1,3,7,13,17,23,24])+3*rush+7*slide
 x=24+3*rush+5*slide-(f==23)*3
 y=22+dip
 for side in (-1,1):
  a=x+side*5
  foot=24+side*(6+stride)-(3 if rush else 0)
  bottom=45-(side*stride>0)*(5 if rush else 3)
  if slide:foot=8 if side<0 else 37
  knee=(foot+2,bottom-7)
  points=[(a,y+8),knee,(foot,bottom-2)]
  line(points,ink,10)
  line(points,lo,7)
  line([(a-2,y+9),(foot-1,bottom-7)],olive,3)
  plate(foot-3,bottom-11,foot+4,bottom-6,olive,hi)
  plate(foot-4,bottom-5,foot+4,bottom,'#302622','#705343')
  box((foot+3,bottom-3,foot+6,bottom),ink)
  line((foot-2,bottom-2,foot+4,bottom-2),'#5a4130')
 plate(x-19,y-5,x-8,y+11,lo,hi)
 plate(x-18,y-3,x-12,y+5,olive,'#838448')
 for b in [y,y+7]:line((x-18,b,x-12,b),'#272822',2)
 plate(x-11,y-6,x+8,y+11,'#48492b','#918251')
 plate(x-9,y-4,x+7,y+6,'#303130','#777044')
 for a in range(x-9,x+5,5):plate(a,y+4,a+4,y+10,'#665a38','#bc9c64')
 line((x-10,y+11,x+7,y+11),ink,2)
 plate(x-3,y+9,x+2,y+12,'#645747','#b49c73')
 # cheek, ear pad, collar, chin strap and visor
 plate(x-7,y-14,x+10,y-2,'#ac6541','#c78c5d')
 box((x,y-11,x+9,y-5),'#efa766')
 box((x+4,y-8,x+11,y-6),'#f5ba7a')
 line((x-3,y-10,x-3,y-4,x+1,y-2),ink,2)
 box((x+1,y-10,x+3,y-7),ink)
 box((x+8,y-10,x+9,y-7),ink)
 line((x+5,y-4,x+9,y-4),'#592f2b')
 plate(x-9,y-12,x-4,y-4,lo,olive)
 oval((x-12,y-21,x+11,y-4),None,ink,2)
 d.polygon([(x-12,y-11),(x-11,y-16),(x-6,y-21),(x+5,y-21),(x+10,y-17),(x+12,y-11)],olive,ink)
 box((x-8,y-16,x-3,y-15),hi)
 line((x-5,y-19,x+4,y-19),'#b2ad5c')
 line((x+6,y-18,x+9,y-14),lo,3)
 box((x-13,y-14,x+13,y-10),ink)
 box((x-11,y-13,x+11,y-12),'#f8ba18')
 line((x-6,y-13,x+7,y-13),'#ffed59')
 plate(x-12,y-3,x-5,y+4,olive,hi)
 box((x-11,y,x-6,y+1),'#545434')
 if dead:
  frame=f-25
  pose=im.rotate(frame*22,resample=Image.Resampling.NEAREST)
  im=Image.new('RGBA',(48,48))
  im.alpha_composite(pose,(0,frame*2))
 finish()
# Trigger hand and support hand.
for k in range(2):
 tile(480+k*14,368,14,12)
 plate(0,3,9,10,olive,hi)
 plate(5,1,13,9,'#453729','#a18451')
 for x in (7,9,11):line((x,4,x,7),'#231f23')
 box((6,2,10,3),'#ab7b4c')
 finish()
# Optional equipment torn from abandoned base uniforms.
for i in range(8):
 tile(48+i*24,320,24,16)
 if i%4==0:
  oval((3,1,18,12),'#434736',ink)
  box((2,8,21,10),ink)
  box((5,4,10,5),'#797649')
  line((9,3,14,3),'#918468')
 elif i%4==1:
  line((4,10,6,5,9,7,10,1,12,6,15,4,16,10),ink,3)
  line((5,9,6,6,10,8,11,3,13,7,15,6,16,10),'#8f373e',2)
 elif i%4==2:
  plate(3,6,20,10,'#882f36','#d15146')
  line((6,8,2,12,0,11),'#912834',2)
 else:
  plate(4,4,18,10,'#655046','#a58b73')
  for x in [6,11,16]: line((x,5,x-2,9),dark)
 if i>=4:
  line((6,5,12,7,10,10),'#4c192c',2)
  box((14,6,16,7),'#bd9b5b')
 finish()
# Reusable flight sprites for the launcher and repair station.
tile(240,320,32,16)
d.polygon([(0,8),(9,5),(9,11)],gold)
d.polygon([(5,2),(14,6),(26,4),(31,8),(26,12),(14,10),(5,14)],steel,ink)
plate(9,5,25,11,'#767883','#d3c7b1')
line((22,6,22,10),'#c8333d',3)
line((6,7,10,7),lamp,2)
finish()
for frame in range(3):
 tile(272+frame*32,320,32,24)
 for x in [7,24]:
  plate(x-2,7,x+2,15)
  oval((x-6,5,x+6,10),ink,steel)
  line((x-5,6+frame,x+5,9-frame),rim)
  box((x,6,x+1,8),gold)
 plate(9,9,22,19,steel)
 plate(11,10,20,18,dark)
 line((15,11,15,16),cyan,2)
 line((13,14,18,14),cyan,2)
 finish()
atlas.save('Assets/PixelZombieSurvivor/Resources/Mutants.png')
