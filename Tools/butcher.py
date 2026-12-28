"""Original 96px butcher animation. Eight walk and eight combat poses."""
from PIL import Image,ImageDraw
from pathlib import Path
out=Image.new('RGBA',(512,512))
black='#0c0b19'; shadow='#391c32'; skin='#af5860'; light='#e48a72'; bruise='#743548'
steel='#42465a'; edge='#9197aa'; shine='#ecdebf'; blood='#8c142d'; red='#ff4827'
for f in range(16):
    im=Image.new('RGBA',(96,96))
    d=ImageDraw.Draw(im)
    def poly(pts,c,b=black,w=2):
        d.polygon(pts,c)
        if b:d.line([*pts,pts[0]],b,w)
    def box(x,y,a,b,c):d.rectangle((x,y,a,b),c)
    def line(points,c,w=1):d.line(points,c,w)
    def rivet(x,y):
        box(x-1,y-1,x+1,y+1,black);box(x-1,y-1,x,y,edge)
    def strap(x,y,w):
        box(x,y,x+w,y+5,black);box(x+1,y+1,x+w-1,y+3,'#58352f')
        for a in range(x+3,x+w-1,5):rivet(a,y+2)
    foot=[0,2,4,2,0,-2,-4,-2,0,1,3,-4,0,0,0,0][f]
    dy=[0,-1,-2,-1,0,-1,-2,-1,1,4,6,6,-3,-5,9,5][f]
    for side in (-1,1):
        a=45+side*15+foot
        y=90-(3 if side*foot>0 else 0)
        poly([(a-11,53),(a+11,54),(a+10,y-11),(a+14,y-6),(a+14,y),(a-9,y),(a-11,y-13)],steel)
        box(a-8,63,a-4,y-8,'#252137')
        box(a-9,y-9,a+8,y-3,'#282032')
        box(a-8,y-3,a+12,y-2,'#191628')
        line([(a-4,y-7),(a+6,y-7),(a+10,y-5)],'#716355',2)
        strap(a-10,y-17,20)
    # Hunched shoulders and torn hide
    y=dy
    poly([(10,36+y),(14,20+y),(25,13+y),(40,11+y),(50,13+y),(64,14+y),(77,24+y),(76,39+y),(65,50+y),(65,63+y),(27,65+y),(20,46+y)],bruise)
    poly([(15,30+y),(21,19+y),(35,15+y),(53,18+y),(65,16+y),(73,24+y),(62,37+y),(43,38+y),(30,32+y)],skin,None)
    line([(19,23+y),(25,18+y),(33,17+y)],light,2)
    # Tall black leather harness and mottled canvas apron
    for a,b in [(24,33),(64,55)]:
        line([(a,18+y),(b,41+y)],black,7);line([(a,18+y),(b,41+y)],'#644130',4)
        rivet(a,21+y)
    poly([(31,35+y),(58,35+y),(65,68+y),(58,73+y),(52,70+y),(48,74+y),(39,71+y),(34,73+y),(24,68+y)],'#735245')
    poly([(33,38+y),(55,38+y),(60,66+y),(54,69+y),(46,66+y),(43,70+y),(30,65+y)],'#baa07a',None)
    line([(33,39+y),(54,39+y)],shine)
    strap(26,51+y,38)
    box(42,51+y,49,56+y,'#b67e3e');box(44,52+y,47,54+y,black)
    for a,b,w in [(33,47,2),(40,42,3),(46,45,1),(39,44,2),(48,59,5),(51,63,3),(31,62,2),(36,60,1)]:
        box(a,b+y,a+w,b+y+w//2+1,blood);line([(a,b+y),(a,b+2*w+y)],'#651f2b')
    # Exposed left arm, sutures and iron cuff
    h=dy+foot//2
    poly([(20,21+y),(9,24+h),(4,36+h),(7,44+h),(3,56+h),(8,64+h),(20,66+h),(26,60+h),(25,48+h),(23,39+h),(28,29+h)],bruise)
    poly([(19,23+y),(10,27+h),(7,36+h),(12,42+h),(18,39+h),(24,33+h)],skin,None)
    line([(10,34+h),(12,28+h),(18,25+h)],light,2)
    line([(11,30+h),(20,38+h)],shadow,2)
    for n in (0,3,6):line([(10+n,32+h+n),(14+n,29+h+n)],shine)
    strap(5,43+h,20)
    for x in (7,11,15,19):
        box(x,54+h,x+2,61+h,skin);box(x,54+h,x+2,55+h,light)
    # Iron jaw guard, respirator vents, orange eye slits
    x=44+(4 if f in (9,10,11,14) else 0)
    t=8+y+(3 if f in (9,10,11) else 0)
    poly([(x-13,t+8),(x-9,t+1),(x+3,t-1),(x+12,t+4),(x+14,t+17),(x+9,t+29),(x-4,t+30),(x-12,t+20)],'#242235')
    poly([(x-10,t+9),(x-6,t+3),(x+4,t+2),(x+10,t+6),(x+11,t+14),(x-8,t+16)],steel,None)
    line([(x-9,t+7),(x-5,t+3),(x+4,t+3)],edge,2)
    box(x-9,t+11,x+11,t+17,black)
    for a in [x-7,x+4]:
        box(a-1,t+12,a+6,t+16,blood);box(a,t+13,a+5,t+15,red);box(a+1,t+13,a+4,t+14,'#fff479')
    poly([(x-8,t+19),(x+2,t+16),(x+12,t+19),(x+8,t+28),(x-3,t+28)],steel,black,1)
    line([(x-7,t+19),(x+2,t+17),(x+10,t+19)],edge)
    for a in range(x-4,x+9,3):box(a,t+21,a+1,t+25,black)
    for a,b in [(-10,10),(10,8),(-7,21),(8,22),(1,6)]:rivet(x+a,t+b)
    # Weapon arm and cleaver. Blade is rotated about the grip.
    a,b=67,51+dy-foot//2
    angle=[-7,-3,1,4,6,3,0,-4,20,36,-32,-28,9,17,-115,-82][f]
    if f in (12,13): a,b=71,47
    if f in (10,11): a,b=53,55
    if f in (14,15): a,b=49,54
    line([(67,28+y),(76,39+y),(a,b)],black,19)
    line([(67,28+y),(76,39+y),(a,b)],bruise,15)
    line([(66,25+y),(78,35+y),(a+1,b-4)],skin,8)
    line([(66,22+y),(76,30+y)],light,2)
    blade=Image.new('RGBA',(100,100));q=ImageDraw.Draw(blade)
    q.rectangle((47,24,53,65),black);q.rectangle((49,26,51,63),'#94543d')
    for j in range(33,63,5):q.line((48,j,52,j+2),shadow,2)
    q.polygon([(45,10),(69,10),(73,14),(73,37),(50,34),(45,32)],black)
    q.polygon([(47,12),(68,12),(71,15),(71,34),(48,31)],edge)
    q.polygon([(48,13),(65,13),(69,16),(69,23),(61,28),(48,28)],steel)
    q.line((49,30,70,33),shine,2)
    q.rectangle((63,15,66,18),black)
    for u,v in [(52,30),(57,29),(60,31),(67,32),(69,31)]:q.line((u,v-4,u,v+3),blood,2)
    im.alpha_composite(blade.rotate(angle,resample=Image.Resampling.NEAREST),(a-50,b-50))
    box(a-7,b-4,a+6,b+6,black)
    for j in range(-5,6,3):
        box(a+j,b-3,a+j+1,b+3,skin);box(a+j,b-3,a+j+1,b-2,light)
    out.paste(im,(f%4*96,f//4*96))
# Ground warning ring and a chevron lane in the unused atlas margin.
p=ImageDraw.Draw(out)
p.ellipse((386,2,509,125),fill=(255,255,255,30),outline='white',width=2)
for a in range(0,360,30):p.arc((390,6,505,121),a,a+15,fill='white',width=2)
p.rectangle((0,384,255,447),fill=(255,255,255,38))
for y in [384,446]:p.line((0,y,255,y),'white',2)
for x in range(8,252,31):p.line((x,404,x+10,416,x,428),'white',3)
out.save(Path('Assets/PixelZombieSurvivor/Resources/Butcher.png'))
