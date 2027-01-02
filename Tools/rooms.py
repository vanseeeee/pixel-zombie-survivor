"""Destructible scenery. One tile spans exactly two grid squares."""
from PIL import Image,ImageDraw
from pathlib import Path
out=Image.new("RGBA",(144,96))
ink='#0d1322'
metal='#48596c'
rim='#96aebb'
white='#cbd6cb'
red='#dc4843'
cyan='#55eed2'
gold='#f4ac43'
for i in range(6):
    im=Image.new('RGBA',(48,48))
    d=ImageDraw.Draw(im)
    def line(c,*p,w=1):d.line(p,c,w)
    def box(x,y,r,b,c,edge=ink,shine=None):
        d.rectangle((x,y,r,b),c,edge)
        if shine:line(shine,x+1,y+1,r-1,y+1)
    def oval(x,y,r,b,c,edge=ink):d.ellipse((x,y,r,b),c,edge)
    d.ellipse((2,32,46,46),'#08122496')
    if i<2: # city wrecks
        body=['#976141','#42596c'][i]
        hi=['#d39153','#698ca1'][i]
        for x in (4,35):
            box(x,28,x+8,43,ink)
            for y in range(31,43,3):line(metal,x+1,y,x+7,y)
        d.polygon((2,36,2,24,7,18,11,6,36,6,41,20,45,24,45,36),body,ink)
        box(12,5,35,10,body,ink,hi)
        d.polygon((8,20,12,10,35,10,39,20),'#1e2a41',ink)
        line(metal,11,18,14,11,24,11,17,18,11,18)
        line(rim,32,11,27,15,32,18,25,17,21,19)
        line(metal,30,16,36,14)
        box(2,22,45,36,body,ink,hi)
        box(10,21,37,29,body,ink,hi)
        line(ink,25,21,23,24,28,25,27,28)
        box(12,29,35,36,ink)
        for x in range(14,35,4):line(metal,x,30,x,34,w=2)
        box(4,29,10,33,gold,ink,white)
        box(37,29,43,33,metal)
        box(2,36,45,39,metal,ink,rim)
        if i:box(16,3,31,7,red,ink,'#ffbca8');box(24,4,30,6,'#468ae0',None)
        for x,y in [(5,26),(31,26),(19,23),(14,25),(40,32),(36,24)]:
            line('#431f23',x,y,x+1,y+2,x+2,y)
    elif i==2: # emergency bed
        for x in (7,35):
            box(x,29,x+4,40,metal)
            oval(x-1,36,x+5,43,ink);oval(x+1,38,x+3,41,rim)
        line(rim,10,36,36,24,w=2);line(rim,35,36,9,24,w=2)
        box(3,14,44,31,metal,ink,rim)
        box(5,11,42,26,'#729095',ink,white)
        box(7,12,16,23,white,rim)
        box(19,11,39,28,'#497b80',ink,'#88bbb2')
        for x in (22,30,36):line('#29555d',x,25,x+1,18,x+1,26)
        line('#792636',13,17,20,20,22,25,25,24,w=3)
        line(rim,6,28,6,22,40,22,40,28,w=2)
        line(ink,44,30,44,3,35,3,35,7,w=2)
        box(32,5,38,12,'#ba4745',ink,white)
    elif i==3: # medicine cabinet
        box(5,6,42,43,metal,ink,rim)
        box(7,8,40,25,'#253950',ink,'#7aa7ae')
        for x in (10,16,25,30,35):
            box(x,17-x%3,x+3,23,white if x%2==0 else '#56b4a1',None)
            line(red,x,19,x+3,19)
        line(rim,22,9,22,24,w=2)
        for y in (26,34):
            box(8,y,39,y+7,'#708692',ink,rim)
            line(ink,19,y+3,27,y+3,w=2)
        box(14,2,31,13,white)
        line(red,23,4,23,11,w=3);line(red,19,8,27,8,w=3)
    elif i==4: # lab containment
        for x in (3,25):
            box(x,6,x+19,40,metal,ink,rim)
            box(x+2,9,x+17,35,'#0e404c',ink,cyan)
            oval(x+4,13,x+15,29,'#208675')
            oval(x+7,17,x+13,24,'#17324a')
            line('#15223b',x+5,29,x+10,23,x+14,28,w=2)
            line(cyan,x+4,12,x+4,23)
            for y in (3,34):box(x-1,y,x+20,y+7,metal,ink,rim)
            for j in range(3):line(ink,x+4+j*3,37,x+4+j*3,39)
            line(gold,x+14,37,x+16,37,w=2)
    else:
        box(4,17,43,42,metal,ink,rim)
        box(7,5,40,26,metal,ink,rim)
        box(10,8,37,23,'#0c2731')
        for y in (10,14,18,21):line('#154a4b',11,y,36,y)
        line(cyan,11,17,16,17,19,13,21,21,24,10,26,17,34,17)
        box(2,26,45,35,'#5e7285',ink,rim)
        for x in range(5,32,4):
            for y in (29,32):line(ink,x,y,x+2,y)
        for x,c in [(34,red),(39,cyan)]:oval(x,29,x+3,32,c)
        line(ink,8,38,29,38,w=2)
        line(gold,36,38,40,38)
    out.paste(im,(i%3*48,i//3*48))
out.save(Path('Assets/PixelZombieSurvivor/Resources/Rooms.png'))
