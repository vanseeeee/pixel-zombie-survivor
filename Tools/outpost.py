"""Original 24 px/unit scenery. All sprite rectangles use upper-left coordinates."""
import math
import random
from PIL import Image, ImageDraw

rng=random.Random(70931)
atlas=Image.new("RGBA",(512,512))
ink='#090f1c'
black='#151d2b'
steel='#354458'
edge='#63748a'
gleam='#96acbc'
sun='#ffb535'
cream='#fff4a1'
rust='#873b29'
paint='#d09843'
olive='#60624d'

def start(x,y,w,h):
    global im,d,xy
    im=Image.new('RGBA',(w,h))
    d=ImageDraw.Draw(im)
    xy=x,y

def end(wear=0):
    for _ in range(wear):
        x=rng.randrange(im.width-3)
        y=rng.randrange(im.height)
        col=im.getpixel((x,y))
        if col[3]!=255 or col[0]<25: continue
        v=rng.choice([-24,-15,14,9])
        for k in range(rng.choice([1,1,2,3])):
            if im.getpixel((x+k,y))==col:
                im.putpixel((x+k,y),tuple(max(0,min(i+v,255)) for i in col[:3])+(255,))
    atlas.paste(im,xy)

def line(c,*pts,w=1): d.line(pts,c,w)
def poly(c,*pts,b=ink): d.polygon(pts,c,b)
def box(x,y,r,b,c,hi=None,stroke=ink):
    d.rectangle((x,y,r,b),c,stroke)
    if hi: line(hi,x+1,y+1,r-1,y+1)

def star(x,y,r,c):
    pts=[]
    for i in range(10):
        a=i*math.pi/5
        l=r if i%2==0 else .44*r
        pts.extend((round(x+l*math.sin(a)),round(y-l*math.cos(a))))
    poly(c,*pts,b=None)

def wheel(x,y,r):
    for i in (0,-5):
        d.ellipse((x-r+i,y-r,x+r+i,y+r),black,ink,2)
    for k in range(10):
        a=math.pi*k/5
        u,v=round((r-2)*math.sin(a))+x-5,round((r-2)*math.cos(a))+y
        line('#30394a',u,v,u+2,v)
    for j,c in [(7,steel),(5,ink),(3,olive)]:
        d.ellipse((x-j-5,y-j,x+j-5,y+j),c)
    line(edge,x-7,y-2,x-4,y-2)

# A stripped patrol truck, dented passenger door, broken safety glass.
start(0,0,144,96)
d.ellipse((1,59,142,94),(3,7,17,160))
wheel(121,72,13)
box(12,50,133,74,black)
wheel(30,75,14)
wheel(87,75,14)
poly('#464939',7,28,25,9,83,10,102,40,130,45,138,58,136,68,99,68,92,57,72,57,63,69,41,69,35,57,12,57,7,53)
poly('#76765e',7,27,24,7,78,7,89,16,75,28)
line('#aaa17a',11,25,25,9,77,9)
for i in range(3): line('#4a4937',20+i*17,23,29+i*17,13,35+i*17,13,w=2)
poly(ink,72,26,89,15,104,39,86,46)
poly('#1e3046',76,26,89,19,100,38,86,42,b=None)
line('#6883a0',80,26,90,22,93,26)
for p in [(80,26),(84,37),(96,37),(91,23),(87,32,93,31)]:
    line('#87a2b3',89,32,*p)
for i in (12,34,55):
    box(i-2,28,i+18,57 if i==12 else 65,'#474837','#86856c')
    box(i,31,i+16,46,ink,steel)
    line('#243045',i+1,36,i+14,36)
    line(ink,i+2,49,i+7,49,w=2)
star(43,56,6,'#a1a182')
line(ink,49,32,39,39,47,38,43,44)
poly(olive,84,45,104,39,130,44,114,52)
line('#9a9979',87,46,113,51,128,45)
box(103,51,138,68,'#454736','#848569')
for i in range(111,131,3):line(ink,i,54,i,65,w=2)
for i in (105,131):
    box(i,54,i+5,61,'#937146',sun)
    line(cream,i+1,56,i+3,56)
box(98,66,141,72,steel,edge)
line(ink,62,54,67,51,76,51,87,53,92,57,w=2)
box(71,39,80,46,steel,edge)
for i in (11,29,53): box(i,10,i+2,29,black,edge)
line(ink,13,10,69,10,w=3)
line(edge,13,9,69,9)
for p in [(38,17,43,19,47,17),(58,12,61,17,73,17),(26,48,32,53)]:
    line('#4a3026',*p,w=3)
end(750)

# Tracked carrier with sloped plates, external fuel tanks, tow cable and cannon.
start(144,0,144,96)
d.ellipse((5,57,143,93),(3,8,18,170))
poly(black,6,56,123,54,137,69,122,87,25,87,8,76)
for i in range(29,125,16):
    for r,c in [(9,ink),(7,steel),(5,'#41493f'),(3,ink)]:
        d.ellipse((i-r,75-r,i+r,75+r),c)
    line('#8d906e',i-2,71,i+2,71)
for i in range(24,127,5): line(steel,i,85,i+2,85,w=2)
poly('#474f45',5,55,26,31,116,31,134,50,131,67,13,67)
poly('#6a725e',5,55,27,30,119,31,127,42,37,43)
poly('#39433f',5,56,38,42,126,42,137,62,33,63)
line('#9d9e7d',9,54,36,43,124,43)
for i in range(39,131,19):
    box(i,45,i+17,65,'#505848','#8e9479')
    box(i+3,50,i+14,54,'#2c3735',olive)
    for j in (i+2,i+14):line('#a1a481',j,61,j+1,61)
line(ink,13,60,136,60,w=3)
line(steel,13,59,136,59)
for i in range(6):line(black,91+i*4,34,88+i*4,39,w=2)
box(24,52,30,57,sun,cream)
for x in (93,111):line(ink,x,30,x-1,4,w=2)
poly(olive,36,32,46,17,84,17,98,33,90,40,50,40)
poly('#81886e',45,19,53,13,84,13,92,21)
box(59,10,80,15,olive,'#979676')
box(33,24,55,34,black,edge)
box(6,23,43,30,steel,gleam)
box(1,21,14,32,black,edge)
box(28,22,32,31,black,edge)
box(82,22,94,34,black,olive)
for i in range(84,94,4):line(edge,i,24,i,33)
star(67,30,8,'#bbb294')
box(122,46,130,53,'#bf3d29','#ff7859')
line('#2a3535',45,58,64,67,83,65,99,55,w=2)
end(630)

# Pairs of ISO containers. Stacked corrugated panels, numbered freight seals.
for i,(body,hi,shadow) in enumerate([('#284358','#517281','#192d40'),('#663533','#9f5541','#40202a')]):
    start(288+i*112,0,112,80)
    poly((1,7,17,145),1,19,99,17,111,39,111,77,12,77,1,62,b=None)
    box(2,26,108,70,body,hi)
    poly(body,2,27,13,7,100,7,108,27)
    for x in range(16,100,7):
        line(hi,x,10,x-5,24)
        line(shadow,x+1,10,x-4,24,w=2)
    for x in range(7,103,7):
        box(x,32,x+4,65,shadow,body,body)
        line(hi,x+4,34,x+4,64)
    for y in (26,65):box(2,y,108,y+5,body,hi)
    for x in (3,102):
        box(x,27,x+5,70,body,hi)
        for y in (28,66):box(x+1,y,x+4,y+2,ink)
    box(12,37,28,51,'#c0bd9b')
    line(rust,14,47,20,39,26,47,14,47,w=2)
    line(ink,20,42,20,45)
    for x in range(78,96,3):line('#bab391',x,38,x,43)
    line(edge,78,46,93,46)
    end(560)

# Reinforced checkpoint with louvers, light over the door and insulated wiring.
start(0,96,96,96)
box(9,24,86,90,steel,edge)
for y in range(30,87,8):line('#232f42',10,y,85,y)
box(13,40,59,69,black,edge)
for x in (16,30,44):
    box(x,43,x+13,65,'#c26c30',sun)
    box(x+2,46,x+11,61,sun,cream,None)
    line(cream,x+3,47,x+3,55,w=2)
    line('#693824',x+1,49,x+12,49)
box(13,65,61,70,black,edge)
box(62,37,81,90,black,edge)
box(65,39,78,87,'#364354',edge)
box(67,43,76,56,'#5e422c',sun)
line(paint,68,69,71,69,w=2)
box(22,74,41,85,ink,edge)
for y in range(77,85,2):line(steel,24,y,39,y)
box(3,21,92,32,black,edge)
poly(steel,3,22,14,10,84,10,92,22)
line(gleam,5,21,90,21)
for x in range(12,89,7): line(black,x,24,x,30,w=2)
box(58,27,83,35,rust,sun)
line(cream,62,31,79,31,w=3)
line(ink,14,24,23,34,39,37,58,28,w=2)
end(400)

# A broken concrete roadblock and one exposed rebar end.
start(96,96,96,48)
box(4,36,94,42,(4,8,16,155),stroke=None)
line(black,64,16,84,14,87,11,w=3)
line(edge,64,15,84,13,87,10)
poly('#596070',3,39,4,30,9,13,72,13,70,22,83,24,89,39)
line(gleam,10,14,70,14,w=2)
box(8,19,69,31,'#b3aca1',stroke=None)
for x in range(9,63,17): poly('#8c3541',x,31,x+8,19,x+16,19,x+8,31,b=None)
line(black,50,14,47,22,53,26,49,36)
line('#292e41',6,35,85,35,w=2)
for x in (13,67): box(x,14,x+3,17,ink)
end(240)

# Louvered radio power unit.
start(192,96,64,64)
d.ellipse((2,42,63,62),(4,9,19,170))
box(4,17,58,55,black,edge)
poly(olive,4,20,13,8,52,8,58,20)
for x in range(16,51,4):line(ink,x,11,x-3,17,w=2)
box(8,22,55,51,'#ad712c','#ffc959')
box(17,24,47,52,steel,gleam)
box(20,27,44,49,ink)
for y in range(30,47,5):
    line('#178695',22,y,42,y,w=3)
    line('#5afee4',23,y,41,y)
for x in (5,51):
    box(x,17,x+5,55,black,edge)
    box(x-1,50,x+7,56,steel,edge)
box(10,33,17,46,black,edge)
line('#81fff4',13,39,14,39,w=2)
end(150)

start(256,96,96,64)
for shift,col,w in [(1,ink,5),(0,steel,2),(-1,edge,1)]:
    line(col,1,47+shift,28,47+shift,38,43+shift,44,32+shift,60,29+shift,66,13+shift,73,9+shift,95,9+shift,w=w)
end()
start(352,96,48,48)
d.ellipse((3,36,45,46),(1,5,13,158))
box(10,11,38,39,'#763131','#bd4a3c')
d.ellipse((10,5,38,16),rust,ink)
d.ellipse((13,7,35,14),black,ink)
line('#c56744',14,16,14,37,w=2)
for y in (18,33):box(9,y,39,y+3,black,edge)
star(23,27,5,'#c99663')
end(65)
# Four independent key frames of burning refuse.
for k in range(4):
    start(384+32*k,144,32,48)
    for c,h,w in [('#c84221',37,12),('#fa8224',24,10),('#ffd54e',17,8),('#fff5b0',9,5)]:
        for i in range(-w,w+1):
            t=(1-abs(i)/w)**.6
            peak=round((.59+.30*math.sin(.52*i+k*1.6)+rng.random()*.32)*h*t)
            line(c,16+i,42,16+i,41-peak,16+i+peak//6,41-peak)
    for j in range(6):
        x=rng.randint(4,28)
        y=rng.randint(1,25)
        line(sun,x,y,x,y+1)
    end()

# Edge furniture and inset runway lamps.
start(400,96,24,32)
box(6,17,17,31,steel,edge)
box(4,14,19,21,black,edge)
box(6,5,17,16,'#a31e2d','#ff7760')
box(8,7,15,14,'#ff453d',cream,None)
line('#ffedbf',11,8,11,13,w=2)
end()
start(424,96,16,16)
d.ellipse((1,5,14,13),black,ink)
box(3,5,12,10,steel,edge)
line(sun,5,7,10,7,w=2)
end()
start(440,96,48,48)
for j in range(53):
    x=rng.randint(9,39)
    y=rng.randint(31,43)
    c=rng.choice(['#434b2c','#657036','#2a3927','#232938'])
    a=x+rng.randint(-8,8)
    b=y-rng.randint(3,22)
    line(ink,x,y,a,b,w=3)
    line(c,x,y,a,b)
end()

# Pool of light, feathered beam, reflected window and wet ground sheen.
start(0,192,128,128)
for y in range(128):
    for x in range(128):
        r=math.hypot(x-63.5,y-63.5)/64
        im.putpixel((x,y),(255,255,255,int(255*max(0,1-r)**2.5)))
end()
start(128,192,128,192)
for y in range(192):
    t=y/191
    for x in range(128):
        r=abs(x-63.5)/(6+58*t)
        a=max(0,min(1,(1-r)*4))*(.92-.34*r)*(1-t)**.81
        im.putpixel((x,y),(255,227,169,round(75*a)))
end()
for k in range(4):
    start(256+k*64,192,64,64)
    for i in range(145):
        y=rng.randrange(1,63)
        x=int(rng.gauss(32,5+y*.115))
        if not 3<x<60:continue
        opacity=int(max(0,(1-y/70)*(1-abs(x-32)/32))*rng.randint(95,254))
        line((255,rng.randint(136,226),rng.randint(42,112),opacity),x-3,y,x+rng.randint(1,7),y)
    end()
start(256,256,128,64)
for j in range(68):
    x,y=rng.randint(18,107),rng.randint(15,49)
    if math.hypot((x-64)/48,(y-32)/19)>1:continue
    d.ellipse((x-15,y-4,x+13,y+4),(6,15,28,155))
for j in range(86):
    x,y=rng.randint(5,119),rng.randint(10,55)
    if im.getpixel((x,y))[3]:
        line((81,127,161,rng.randint(32,117)),x-3,y,x+5,y)
end()
start(384,256,64,48)
box(7,12,57,38,black,edge)
box(10,15,54,35,ink,steel)
for x in range(13,54,5):line(steel,x,17,x-1,33,w=2)
line(steel,11,25,53,25)
end(90)
start(448,256,64,64)
for j in range(90):
    x=rng.randrange(8,56)
    y=rng.randrange(9,59)
    if math.hypot((x-32)/26,(y-32)/23)>1: continue
    line(ink,x,y,x+4,y,w=3)
    line(rng.choice([steel,black,olive,edge]),x,y-1,x+3,y-1)
end()
# Screen-printed yard markings. Erode the pigment, leave the asphalt showing.
def worn(opacity):
    for y in range(im.height):
        for x in range(im.width):
            c=im.getpixel((x,y))
            if c[3]: im.putpixel((x,y),c[:3]+(rng.randint(opacity//2,opacity) if rng.random()>.13 else 0,))
    for j in range(im.width//2):
        x=rng.randrange(im.width)
        y=rng.randrange(im.height)
        line((0,0,0,0),x,y,x+rng.randrange(2,9),y)
    end()
start(256,320,192,112)
line(paint,2,2,2,109,189,109,189,2,w=3)
line(paint,2,89,189,89,w=2)
for x in range(4,167,18):line(paint,x,107,x+14,90,w=6)
for x in (2,157):line(paint,x,2,x+31,2,w=3)
worn(163)
start(448,320,64,64)
for y in (16,33):line('#d4c7a6',10,y+12,32,y,54,y+12,w=6)
worn(141)
start(448,384,64,48)
d.rounded_rectangle((5,5,27,41),radius=6,outline='#c6c2a3',width=6)
line('#c6c2a3',34,8,56,8,43,41,w=7)
line((0,0,0,0),1,24,63,24,w=2)
worn(157)
start(0,320,128,192)
for y in range(0,186,6):
    for x in (11,96):
        line('#080d16',x,y,x+8,y+4,x+16,y,w=4)
worn(128)
start(256,432,128,80)
for y in range(0,80,40):
    line('#d4d7cc',64,y+5,64,y+25,w=5)
worn(168)
start(384,432,128,80)
for j in range(16):
    x,y=rng.randrange(15,113),rng.randrange(6,74)
    d.ellipse((x-10,y-4,x+10,y+5),(13,20,30,125))
    for k in range(6):
        a,b=x+rng.randrange(-12,13),y+rng.randrange(-5,7)
        line((92,81,66,100),a,b,a+rng.randrange(1,6),b)
end()
atlas.save('Assets/PixelZombieSurvivor/Resources/Outpost.png')
