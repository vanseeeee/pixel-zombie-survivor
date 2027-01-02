"""Draw the command screen atlas. Coordinates are top-left in all source files."""
from PIL import Image,ImageDraw,ImageColor
from pathlib import Path
from typeface import rows
import random, math
out=Image.new('RGBA',(512,512))
rng=random.Random(9217)
ink='#080f1c'
light='#f3efdc'
gold='#ffb437'
shadow='#172338'
edge='#637995'
steel='#425975'
cyan='#55dcd7'

def tile(x,y,w,h):
    global im,d,at
    at=x,y
    im=Image.new('RGBA',(w,h))
    d=ImageDraw.Draw(im)
def end(): out.paste(im,at)
def rect(c,*p): d.rectangle(p,c)
def line(c,*p,w=1): d.line(p,c,w)
def poly(c,*p): d.polygon(p,c)
def dot(c,x,y):d.point((x,y),c)
def rgb(c):return ImageColor.getrgb(c)

# Worn double-line title. A solid slab typeface with a punched stencil cut.
tile(0,0,320,112)
for word,top,advance,scale,hi,mid,lo in [('PIXEL ZOMBIE',5,26,6,'#fffae6','#eae6d6','#a9aeae'),
                                      ('SURVIVOR',55,39,7,'#ffdf78','#ffae28','#ce501c')]:
    mask=Image.new('L',im.size)
    m=ImageDraw.Draw(mask)
    for index,c in enumerate(word):
        for j,r in enumerate(rows[c]):
            for k in range(5):
                if not r&(16>>k):continue
                step=4 if top==5 else 6
                x=4+index*advance+k*step
                y=top+j*scale
                m.rectangle((x,y,x+step+2,y+scale-1),255)
    for y in range(top,top+7*scale):
        for x in range(320):
            if not mask.getpixel((x,y)): continue
            rect(ink,x-1,y-1,x+1,y+5)
            line('#6e301d' if top>5 else '#404c55',x,y+1,x,y+3)
    for y in range(top,top+7*scale):
        for x in range(320):
            if not mask.getpixel((x,y)): continue
            col=hi if not mask.getpixel((x,y-1)) else lo if not mask.getpixel((x,y+1)) else mid
            if (y-top)%12==10 and rng.random()<.36:col=lo
            if rng.random()<.03:col=shadow if rng.random()<.42 else lo
            dot(col,x,y)
end()
def rim(i,c):
    a=47-i
    t=max(0,6-i)
    poly(c,i+t,i,a-t,i,a,i+t,a,a-t,a-t,a,i+t,a,i,a-t,i,i+t)
for i in range(3):
    tile(320+48*i,0,48,48)
    if i==0:
        for j,c in enumerate([ink,'#0c1826',edge,'#314059','#0a1120','#142135']):rim(j,c)
        line('#adc1c9',6,2,41,2)
        line('#2c3d53',6,6,41,6)
        for x in (5,40):
            for y in (5,40):
                rect(ink,x-1,y-1,x+2,y+2)
                rect(edge,x,y,x+1,y+1)
    else:
        for j,c in enumerate(['#15151b','#46454d','#ffffff','#dadada','#e7e7e7']):rim(j,c)
        line('#ffffff',5,5,42,5)
        line('#ababab',4,43,43,43,w=2)
        if i==2:
            for x in range(8,41,9):line('#a1a1a1',x,41,x+3,38,w=2)
    end()
tile(464,0,48,48)
for j in range(48):
    c=240 if j<6 else 204 if j<26 else 166
    line((c,c,c),0,j,47,j)
end()
# Silhouettes for navigation and status.
for i in range(16):
    tile(i*24,120,24,24)
    if i==0:poly('white',5,3,20,12,5,21)
    if i==1:
        poly('white',2,9,10,2,10,7,18,7,22,11,22,17,18,21,8,21,8,17,16,17,18,15,18,13,16,11,10,11,10,16)
    if i==2:
        for x in (7,17):d.ellipse((x-6,6,x+5,17),outline='white',width=3)
    if i==3:
        poly('white',1,11,12,2,23,11,20,11,20,21,14,21,14,14,10,14,10,21,4,21,4,11)
    if i==4:
        poly('white',5,3,19,3,19,11,14,16,14,18,18,18,18,21,6,21,6,18,10,18,10,16,5,11)
        line('white',6,5,2,5,2,10,8,14,w=2)
        line('white',17,5,21,5,21,10,16,14,w=2)
    if i==5:
        for x,y in [(3,14),(10,8),(17,3)]:rect('white',x,y,x+4,20)
    if i==6:
        for j in range(8):
            a=math.pi*j/4
            line('white',12,12,round(12+10*math.cos(a)),round(12+10*math.sin(a)),w=4)
        d.ellipse((4,4,20,20),'white')
        d.ellipse((9,9,15,15),(0,0,0,0))
    if i==7:
        line('white',9,3,3,3,3,21,10,21,w=3)
        line('white',8,12,21,12,w=3)
        poly('white',15,5,22,12,15,19)
    if i==8:
        for shift,c in [(2,ink),(0,'#7c142c')]:
            poly(c,1,6+shift,5,2+shift,9,2+shift,12,5+shift,15,2+shift,19,2+shift,23,6+shift,23,11+shift,12,21+shift,1,11+shift)
        poly('#ff3d49',3,6,6,4,9,4,12,7,15,4,19,4,21,6,21,10,12,18,3,10)
        line('#fff0dd',5,9,5,7,7,6,8,6,w=2)
        line('#e21d3c',12,16,19,10,w=3)
    if i==9:
        poly(ink,2,4,12,1,22,4,21,15,12,23,3,15)
        poly('#73daff',4,5,12,3,20,5,19,14,12,20,5,14)
        poly('#266ac0',12,5,18,7,17,13,12,18)
        line('white',6,11,6,7,11,5)
    if i==10:
        for r,c in [(11,'#783520'),(10,'#ffbe31'),(8,'#fff291'),(6,'#ca6e1d'),(5,'#ffb32e')]:
            d.ellipse((12-r,12-r,12+r,12+r),c)
        line('#fff5b4',12,9,12,15,w=3)
        line('white',5,4,5,9,w=2)
        line('white',3,6,8,6,w=2)
    if i==11:
        d.ellipse((2,2,21,18),light)
        rect(light,5,12,18,21)
        for x in (5,14):rect(ink,x,9,x+4,13)
        for x in (8,12,16):line(ink,x,18,x,21,w=2)
        dot(ink,12,15)
    if i==12:
        for x in (4,13):
            poly(gold,x,8,x+3,2,x+6,8,x+6,18,x,18)
            rect('#ffd57e',x,20,x+6,21)
    if i==13:
        line('white',4,4,20,20,w=4)
        line('white',4,20,20,4,w=4)
    if i==14:
        poly('white',2,8,7,3,15,3,18,6,12,6,12,10,16,10,16,15,9,15,9,10,6,8)
        line('white',9,9,20,20,w=4)
    if i==15:
        d.ellipse((2,2,21,21),outline='white',width=2)
        d.ellipse((9,9,14,14),'white')
        for x,y in [(12,0),(0,12),(23,12),(12,23)]:line('white',x,y,(x+12)//2,(y+12)//2,w=2)
    end()

# Weapon portraits. Silhouettes, stock, receiver, magazine and furniture.
for i in range(6):
    tile(i*80,152,80,32)
    def plate(x,y,r,b,body,hi):
        d.rectangle((x,y,r,b),body,ink)
        line(hi,x+1,y+1,r-1,y+1)
    def grip(x,y):
        poly(ink,x,y,x+9,y,x+6,y+12,x-4,y+12)
        poly('#524839',x+1,y+1,x+6,y+1,x+4,y+10,x-2,y+10)
        for j in range(3): line('#a07541',x+2-j,y+3+3*j,x+4-j,y+3+3*j)
        line(ink,x+7,y+6,x+13,y+6,x+15,y,w=2)
    wood='#905232'
    if i==0:
        grip(26,15)
        plate(23,6,58,16,steel,'#cad7da')
        plate(21,12,53,18,'#39485b',edge)
        rect(ink,26,4,30,6)
        rect(ink,53,4,56,6)
        for x in range(26,34,3):line(ink,x,9,x-1,12)
        plate(38,7,49,11,shadow,edge)
        line(gold,47,15,51,15,w=2)
    else:
        poly(ink,2,8,21,9,24,15,13,16,4,22,1,22)
        poly(wood if i in (2,5) else steel,4,10,19,11,19,13,12,14,4,19)
        line('#bd8d56' if i in (2,5) else edge,4,10,18,11)
        if i!=5:grip(22,16)
        plate(28,9,76 if i!=1 else 62,13,steel,'#a9bdc9')
        plate(19,7,43,17,steel,'#9bafbf')
        line(ink,22,14,40,14)
        line('#bbc9ce',25,10,32,10)
        line(gold,36,11,40,11,w=2)
        plate(43,8,57,15,wood if i in (2,5) else shadow,'#e1974b' if i in (2,5) else edge)
        for x in range(46,57,3):line(ink,x,11,x,14)
        if i==1:plate(32,16,38,30,steel,edge)
        if i==2:
            poly(ink,34,16,43,16,46,22,51,25,48,30,40,27,36,22)
            line(edge,37,18,41,24,47,27,w=2)
        if i==3:
            plate(34,16,42,27,steel,edge)
            plate(22,3,39,7,shadow,'#8eabbc')
            rect(cyan,36,5,38,6)
        if i==4:
            plate(29,15,44,28,'#5e6041','#9a9e65')
            for x in range(31,43,3):line(gold,x,17,x,21)
            line(ink,58,14,66,23,w=2)
        if i==5:
            plate(44,14,66,17,steel,edge)
            line(ink,20,16,25,21,32,21,34,16,w=2)
        tip=63 if i==1 else 76
        plate(tip-4,8,tip+1,14,shadow,edge)
        rect(ink,tip-9,6,tip-8,9)
    end()

# Cyrillic bitmap font. Small sizes stay at one physical pixel per stem.
alphabet=''.join(chr(c) for c in range(32,127))+''.join(chr(c) for c in range(1040,1072))+'Ё•×→←—№'
extra={'→':[0,4,2,31,2,4,0],'←':[0,4,8,31,8,4,0],'=':[0,31,0,31,0,0,0],
       '|':[4]*7,'<':[0,2,4,8,4,2,0],'>':[0,8,4,2,4,8,0],'№':[19,29,19,25,21,19,17],
       '_':[0,0,0,0,0,0,31],'*':[0,21,14,31,14,21,0],"'":[4,4,8,0,0,0,0],
       '"':[10,10,0,0,0,0,0],'#':[10,31,10,10,31,10,0],'~':[0,0,8,21,2,0,0],
       '0':[14,17,17,17,17,17,14],'1':[4,12,20,4,4,4,31],
       '3':[30,1,1,14,1,1,30],'Д':[7,10,10,10,10,31,17],
       'Л':[7,9,9,9,9,17,17],'У':[17,17,17,15,1,2,28]}
for i,c in enumerate(alphabet):
    x,y=i%32*8,192+i//32*10
    for j,bits in enumerate(extra.get(c,rows.get(c,rows['?']))):
        for k in range(5):
            if bits&(16>>k):out.putpixel((x+k,y+j),(255,255,255,255))

# Side screen, dotted grid and diagonal strip of warning paint.
tile(0,256,256,256)
for y in range(256):
    right=254-y//12
    line((7,13,24,239),0,y,right,y)
    if y%8==0:
        for x in range(3,right-5,8):dot('#223040',x,y)
    dot('#465772',right,y)
    dot('#0f1822',right-2,y)
    if y<39 or y>214:line(gold,right-1,y,right,y)
    if (y+right)%12<6:line('#78512b',right-6,y,right-4,y)
end()
tile(256,256,128,64)
for y in range(64):
    for x in range(128):
        r=math.hypot((x-64)*.65,y-32)
        col='#0a1c24'
        if x%16==0 or y%16==0:col='#12303a'
        if abs(r-14)<.5 or abs(r-26)<.5 or x==64 or y==32:col='#15404a'
        if x in (0,127) or y in (0,63): col='#406374'
        dot(col,x,y)
end()
tile(256,320,128,16)
for x in range(-10,138,14):poly('white',x,15,x+7,15,x+16,0,x+9,0)
end()
out.save(Path('Assets/PixelZombieSurvivor/Resources/Signal.png'))
