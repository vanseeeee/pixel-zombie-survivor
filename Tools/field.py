"""Small field equipment, wildlife and traces. Each sprite occupies a 32px cell."""
from PIL import Image,ImageDraw
from pathlib import Path
out=Image.new('RGBA',(256,128))
ink='#0b1020'
steel='#587083'
rim='#afc3c4'
gold='#ffbc45'
lime='#bde97a'
red='#ff5151'
for i in range(32):
    im=Image.new('RGBA',(32,32))
    d=ImageDraw.Draw(im)
    def plate(x,y,r,b,c):
        d.rectangle((x,y,r,b),c,ink)
        d.line((x+1,y+1,r-1,y+1),rim)
    def l(p,c,w=1):d.line(p,c,w)
    if i==0:
        plate(3,9,28,26,'#54673e')
        plate(2,7,29,14,'#738559')
        for x in (6,22):plate(x,7,x+3,26,steel)
        l((16,16,16,23),gold,3);l((12,19,20,19),gold,3)
    elif i==1:
        for x in range(1,28,7):
            l((x,13,16,30),rim)
            d.pieslice((x,3,x+7,20),180,360,gold if x%2 else red,ink)
    elif i in (2,3,4):
        c=[gold,red,lime][i-2]
        d.polygon([(3,9),(10,15),(16,6),(22,15),(29,9),(25,23),(7,23)],c,ink)
        plate(6,22,26,25,c)
        d.rectangle((14,16,18,19),ink)
    elif i==5:
        for a in range(0,360,90):d.arc((1,1,30,30),a,a+64,lime,2)
        d.polygon([(11,13),(16,18),(21,13),(16,23)],gold,ink)
    elif i==6:
        d.ellipse((1,1,30,30),(152,232,44,80),lime,2)
        for x,y in [(10,12),(21,14),(15,22)]:d.ellipse((x-2,y-2,x+2,y+2),'#799b28',lime)
    elif i==7:
        for x in (4,20):plate(x,18,x+7,25,ink)
        plate(1,10,30,21,'#64724d');plate(2,6,16,18,'#465538')
        plate(17,7,27,15,steel)
        l((23,9,26,9),rim,2);l((29,17,29,19),gold,2)
        for x in (5,10,15):l((x,8,x,16),ink)
    elif 8<=i<12:
        for x,y in [(12,13),(20,21)]:
            if i>=10:x=32-x
            for z in range(3):l((x-2,y-5+z*2,x+2,y-5+z*2),'white',1)
            l((x-2,y+2,x+1,y+2),'white',2)
    elif 12<=i<16:
        y=(3,9,16,23)[i-12]
        for s in (-1,1):
            d.polygon([(16,14),(16+s*7,y),(16+s*15,y+2),(16+s*9,y+4),(16,19)],ink)
            l((16,14,16+s*7,y),steel)
        d.ellipse((13,12,20,20),ink);l((20,13,23,14),gold)
    elif i<20:
        a=i%4
        l((12,17,6,14+a,2,18-a),'#ab7771',2)
        d.ellipse((8,11,24,20),'#81625b',ink)
        d.ellipse((18,10,22,14),'#c78c88',ink)
        l((23,15,27,18),rim,2);d.point((22,15),red)
        for x in (13,20):l((x,19,x+a-1,21),ink,2)
    elif i<24:
        plate(8,9,23,25,steel)
        if i==20:
            plate(11,5,21,24,'#353945')
            for x in (13,17):l((x,10,x,19),gold,2)
        if i==21:
            d.ellipse((8,6,24,22),'#174360',rim,2)
            l((10,14,22,14),lime);l((16,8,16,20),lime)
        if i==22:
            plate(4,11,28,18,'#303a45')
            for x in range(7,28,4):l((x,13,x,17),steel)
        if i==23:
            for x in (10,15,20):plate(x,6,x+4,21,gold)
    else:
        plate(5,9,26,25,'#494c44')
        for x in (6,21):plate(x,4,x+4,24,steel)
        l((10,20,17,7,14,15,22,11,15,22),[gold,lime,red,rim][i%4],3)
        for j in range(i-23):d.point((8+j*2,23),gold)
    out.paste(im,(i%8*32,i//8*32))
out.save(Path('Assets/PixelZombieSurvivor/Resources/Field.png'))
