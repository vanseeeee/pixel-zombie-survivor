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

# Patrol 4x4. One orthographic projection for the axles, panels and glass.
# X runs towards the grille, Y across the chassis and Z up from the road.
def truck():
    def project(x,y,z):
        return round(4+.8*x+.6*y),round(66+.25*x-y/3-math.sqrt(119)*z/12)

    def pts(vertices):
        return [v for point in vertices for v in project(*point)]

    def face(c,*vertices,b=ink):
        poly(c,*pts(vertices),b=b)

    def seam(c,*vertices,w=1):
        line(c,*pts(vertices),w=w)

    def side(c,y,*xz,b=ink):
        face(c,*[(x,y,z) for x,z in xz],b=b)

    def tire(x,y):
        def ring(r,offset):
            return [(x+math.cos(a*math.pi/12)*r,y+offset,14+math.sin(a*math.pi/12)*r)
                    for a in range(24)]
        for t in range(11,-1,-1):
            face(black if t==0 else '#101725',*ring(14,t))
        for a,b in zip(ring(13,0)[::2],ring(13,9)[::2]):
            seam('#293142',a,b,w=2)
        for r,c in [(11,'#181e29'),(8,'#41494b'),(6,'#262c32'),(4,'#67664e')]:
            face(c,*ring(r,0))
        for a in ring(6,0)[::4]:
            d.point(project(*a),'#88856b')

    khaki='#585947'
    moss='#434736'
    dark='#2a302d'
    rim='#909077'
    lit='#b9ac84'
    roof='#75735a'
    glass='#102036'
    sky='#355470'
    # Offset contact shadow hugs both wheel tracks.
    for offset,opacity in [(4,82),(0,173)]:
        face((3,7,17,opacity),(0,-offset,0),(0,64,0),(119,64,0),
             (119,13,0),(104,-offset,0),(18,-offset-2,0),b=None)
    for axle in (21,96):
        tire(axle,48)
    side(black,5,(2,11),(2,29),(116,29),(116,11))
    face(black,(117,0,10),(117,60,10),(117,60,24),(117,0,24))
    for axle in (21,96):
        tire(axle,-1)

    # Hull and the paired wheel wells.
    side(moss,0,(1,15),(1,45),(66,45),(82,31),(117,29),(117,15),
         (114,15),(110,25),(105,30),(87,30),(82,25),(78,14),
         (39,14),(35,25),(30,30),(12,30),(7,25),(3,15))
    for a in (21,96):
        arch=[(a-19,16),(a-15,26),(a-10,31),(a+10,31),(a+15,26),(a+19,16)]
        side(dark,-2,*arch,*[(x,z-3) for x,z in reversed(arch)])
        seam('#777960',*[(x,-2,z) for x,z in arch],w=1)
    side(black,-2,(39,14),(77,14),(75,11),(41,11))
    seam(edge,(40,-2,14),(76,-2,14))
    side('#742f28',-1,(1,20),(5,20),(5,28),(1,28))
    seam('#f36033',(1,-1,26),(5,-1,26))

    # Rear quarter glass and two passenger doors. Follow the front pillar.
    side(dark,0,(4,32),(4,44),(28,44),(28,32))
    side(glass,0,(6,34),(6,42),(26,42),(26,34))
    seam(sky,(7,0,40),(24,0,40))
    for x in (10,22):
        seam(black,(x,0,33),(x,0,44),w=2)
    side(khaki,0,(30,32),(30,45),(53,45),(53,15),(40,15),(36,27))
    side(khaki,0,(54,15),(54,45),(65,45),(80,31),(77,15))
    for a,b,u in [(32,51,51),(56,65,75)]:
        side(glass,0,(a,31),(a,43),(b,43),(u,31))
        seam(sky,(a+1,0,40),(b-1,0,40))
        seam(ink,(a,0,31),(u,0,31),w=2)
        seam(ink,(a+1,0,27),(a+6,0,27),w=2)
        seam(rim,(a+1,0,28),(a+5,0,28))
    for x in (50,75):
        for z in (18,29):
            seam(dark,(x,0,z),(x+3,0,z),w=2)
    face('#c5bb90',*[(65+math.sin(i*math.pi/5)*r,0,22+math.cos(i*math.pi/5)*r)
                      for i in range(10) for r in [7 if i%2==0 else 3]],b=None)
    seam('#453027',(39,0,23),(42,0,20),(48,0,21),w=2)
    seam(ink,(42,0,41),(46,0,37),(43,0,34))
    # Ribbed roof with rails along both sides.
    face(roof,(0,0,46),(0,60,46),(66,60,46),(66,0,46))
    seam(lit,(1,1,46),(1,59,46),(65,59,46))
    for v in (13,24,35,46):
        seam(moss,(7,v,46),(54,v,46),w=2)
        seam(rim,(7,v+2,46),(54,v+2,46))
    for v in (4,55):
        for x in (6,34,56):
            seam(ink,(x,v,46),(x,v,50),w=2)
        seam(black,(2,v,50),(59,v,50),w=3)
        seam('#73766b',(2,v,51),(59,v,51))
    seam('#493828',(14,7,46),(20,13,46),(21,19,46),w=2)
    seam('#503127',(39,32,46),(44,34,46),(48,30,46),w=2)

    # Both panes belong to the same inclined plane.
    def wind(y,t):
        return (66+16*t,y,46-15*t)
    face(black,wind(0,0),wind(60,0),wind(60,1),wind(0,1))
    for a,b in [(2,29),(31,58)]:
        face('#192c41',wind(a,.08),wind(b,.08),wind(b,.94),wind(a,.94))
        seam(sky,wind(a+2,.16),wind(b-1,.16),w=2)
        seam('#284561',wind(a+3,.22),wind(a+3,.65),w=2)
        seam(ink,wind(a+6,.92),wind(b-3,.71))
    for path in [[(3,.19)],[(6,.71),(8,.87)],[(26,.79)],[(20,.36),(24,.32),(23,.11)],
                 [(16,.29),(11,.16)],[(10,.45),(4,.55)]]:
        seam('#92b7cc',wind(14,.51),*[wind(*v) for v in path])
    seam('#627e95',wind(10,.45),wind(11,.35),wind(19,.41),wind(19,.62),wind(13,.59))
    # Hood, sloped down slightly toward the radiator.
    def hood(x,y):
        return (x,y,31-2*(x-82)/35)
    face(roof,hood(82,0),hood(82,60),hood(117,60),hood(117,0))
    seam(lit,hood(83,59),hood(116,59),hood(116,1))
    for y in (9,51):
        seam(moss,hood(85,y),hood(113,y),w=2)
        seam(rim,hood(85,y+2),hood(113,y+2))
    for x in (86,89,92,95):
        seam(dark,hood(x,17),hood(x,43))
    seam('#534233',hood(102,10),hood(104,15),hood(110,19),w=2)
    # Headlamps, radiator, two towing eyes and a wraparound bumper.
    def fascia(c,a,b,low,high,x=117):
        face(c,(x,a,low),(x,b,low),(x,b,high),(x,a,high))
    fascia(khaki,0,60,12,29)
    fascia(ink,12,48,14,27)
    for y in range(15,48,5):
        seam('#757762',(117,y,15),(117,y,26))
    for y in (1,49):
        fascia(black,y,y+10,17,27)
        fascia('#ad7940',y+1,y+9,19,26)
        seam('#ffd678',(117,y+2,24),(117,y+7,24),w=2)
        seam('#fff4ab',(117,y+3,25),(117,y+6,25))
    face(steel,(116,-2,16),(116,62,16),(121,62,16),(121,-2,16))
    fascia('#303746',-2,62,10,16,121)
    side(black,-2,(111,10),(121,10),(121,16),(111,16))
    seam('#7b8890',(112,-2,16),(121,-2,16),(121,62,16))
    for y in (8,50):
        fascia(black,y,y+4,9,14,121)
    # Mirror on a short bracket.
    seam(ink,(76,0,31),(76,-8,33),(76,-8,38),w=2)
    side(steel,-8,(71,33),(79,33),(79,39),(71,39))
    seam(edge,(72,-8,38),(78,-8,38))

start(0,0,144,96)
truck()
end(690)
# Keep the rest of the atlas byte-identical to the first Outpost release.
rng.seed(70931)
rng.getrandbits(32*3335)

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
