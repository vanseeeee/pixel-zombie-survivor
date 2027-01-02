"""Original 48px enemy animation cells, two costumes for each of eight roles."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

INK='#090d1c'
BONE='#ffdfa8'
GOLD='#ffbb48'
CYAN='#76ebff'
METAL='#546780'
RIM='#a3bfce'
RED='#f53541'
LIME='#c4ff38'
MINT='#5affa8'
cloths=[('#843e54','#bd6160'),('#b84a34','#ee8153'),('#494368','#776084'),
        ('#395c4a','#709147'),('#874437','#e27c38'),('#30465c','#587188'),
        ('#9a552d','#d78b38'),('#532675','#9e52ae')]
skins=[('#658070','#a8be86'),('#937379','#deb67e'),('#765267','#b57476'),
       ('#5e813a','#acb951'),('#735459','#c17454'),('#507379','#91a494'),
       ('#82705d','#c1a677'),('#656b8f','#bec5bb')]


def paint(k,alt,f):
    im=Image.new('RGBA',(48,48))
    d=ImageDraw.Draw(im)
    def box(x,y,a,b,c): d.rectangle((x,y,a,b),c)
    def poly(pts,c): d.polygon(pts,c)
    def line(pts,c,w=1): d.line(pts,c,w,joint='curve')
    def arm(pts,c,h,w):
        line(pts,INK,w+2)
        line(pts,c,w)
        line([(x-1,y-1) for x,y in pts],h,max(1,w//3))
    def sac(x,y,r,c,h):
        d.ellipse((x-r,y-r,x+r,y+r),c,INK)
        d.ellipse((x-r+1,y-r+1,x+r-2,y+r-2),h)
        box(x-1,y-r+1,x,y-r+1,'#fffebe')
    def plate(x,y,w,h,c):
        box(x,y,x+w,y+h,INK)
        box(x+1,y+1,x+w-1,y+h-1,c)
        box(x+2,y+1,x+w-2,y+1,RIM)
        box(x+1,y+h-2,x+w-1,y+h-1,'#27354c')
    skin,light=skins[k]
    cloth,trim=cloths[k]
    if alt and k in (0,1,2,6): cloth,trim=('#305067','#65859a')
    stride=(0,2,4,2,0,-2,-4,-2)[f%8] if f<8 else 0
    swing=(-1,1,2,2,1,-1,-2,-2)[f%8] if f<8 else 0
    reach=(0,-2,-3,4,6,2)[f-8] if 8<=f<14 else 0
    bob=(0,-1,-2,-1,0,-1,-2,-1,1,-1,-2,0,2,1,1,3,7,10,9,4)[f]
    x=23+int(reach*.5)-(2 if k==1 else 0)
    y=20+bob+(2 if k==1 else 0)
    falling=14<=f<=17
    if falling: x-=(f-13)
    # Stagger the boots. Front knee extends while the trailing heel rises.
    for side in (-1,1):
        a=x+side*(5 if k in (2,3) else 4)
        b=a+side*stride
        foot=39-max(0,side*stride)
        if f in (3,4,7) and side*(4-f)>=0: foot-=1
        if k==1:
            b-=4
            if stride*side<0: foot-=3
        if falling: b+=side*(f-13)
        arm([(a,y+5),(a+2+side*swing,32),(b,foot-2)],'#38374b','#646079',6 if k==2 else 4)
        box(a-1,31,a+1,32,'#84605b' if side>0 else '#495770')
        box(b-2,foot-3,b+2,foot,INK)
        box(b-2,foot-1,b+4,foot+1,INK)
        box(b-1,foot-2,b+1,foot-1,'#795544')
        box(b,foot-1,b+3,foot-1,RIM if k==5 else '#996b4f')
    rear=min(39,x+9+reach-swing)
    arm([(x+3,y),(x+9,y+3),(rear,y+6-reach)],skin,light,4)
    if k==2:
        plate(rear-3,y+1-reach,8,9,skin)
    # Torn clothing, split hem, shoulder and seams.
    wide=[6,5,10,7,7,7,6,6][k]
    poly([(x-wide,y-3),(x+wide-2,y-4),(x+wide,y+6),(x+3,y+10),
          (x,y+8),(x-3,y+11),(x-wide,y+7)],cloth)
    line([(x-wide+1,y+3),(x-wide+1,y-2),(x+wide-3,y-3)],trim,2)
    line([(x-wide+1,y+7),(x+wide-2,y+6)],INK,2)
    box(x+1,y+6,x+3,y+7,GOLD)
    line([(x+2,y),(x+1,y+3),(x+3,y+4)],'#552036',2)
    if alt:
        line([(x-wide+2,y-2),(x+4,y+6)],INK,3)
        line([(x-wide+2,y-3),(x+4,y+5)],'#ab7448',1)
    if k in (0,1,2,5,6):
        line([(x-wide+3,y-1),(x-2,y+2),(x+5,y-1)],'#342339',2)
        box(x-3,y+1,x-2,y+3,trim)
        box(x+3,y+1,x+4,y+2,trim)
        line([(x-3,y+6),(x-5,y+9),(x-4,y+5)],'#4b1f36')
        if k==2:
            line([(x-6,y-2),(x-4,y+4),(x+6,y+3),(x+8,y)],'#392539',2)
            line([(x-3,y+2),(x+5,y+1)],'#c4a386',2)
    if k==3:
        sac(x+2,y+4,9,'#496139','#87a538')
        for u,v in [(3,6),(7,3),(-1,1)]: sac(x+u,y+v,2,'#759631',LIME)
    if k==4:
        plate(x-11,y-6,9,16,'#7e302b')
        for a,b,r in [(-9,-5,5),(-12,1,4),(-4,3,5),(5,5,4)]:
            sac(x+a,y+b,r+(1 if 8<=f<=10 else 0),'#a32136',GOLD if f%3==1 else RED)
    if k==7:
        poly([(x-4,y-6),(x-13,38),(x-7,35),(x-3,40),(x+4,36),(x+9,38),(x+5,y-6)],cloth)
        line([(x-10,35),(x-5,y+1),(x+3,y+7)],trim,2)
        line([(x+2,y+3),(x+2,34)],INK,2)
        box(x-2,y+3,x+1,y+5,MINT)
    # The runner leads with its head. Other heads follow the shoulder.
    hx=x+(7 if k==1 else 2)+(1 if f in (11,12) else 0)
    hy=y-(5 if k in (1,7) else 7)
    if falling: hx-=f-13
    poly([(hx-6,hy-3),(hx-3,hy-6),(hx+4,hy-6),(hx+6,hy-4),
          (hx+6,hy+2),(hx+4,hy+6),(hx-3,hy+5),(hx-6,hy+1)],skin)
    poly([(hx-5,hy-3),(hx-3,hy-5),(hx+3,hy-5),(hx+5,hy-2),(hx+5,hy),
          (hx,hy-1),(hx-2,hy+2),(hx-4,hy+1)],light)
    if k==0:
        poly([(hx-6,hy-3),(hx-4,hy-7),(hx-2,hy-6),(hx,hy-8),(hx+4,hy-5),
              (hx,hy-4),(hx-2,hy-5),(hx-5,hy)],'#384039')
        line([(hx-5,hy),(hx-3,hy-3),(hx-1,hy-3)],'#8b282e')
    if k==1:
        poly([(hx-5,hy),(hx-10,hy-7),(hx-5,hy-6),(hx-6,hy-9),(hx+4,hy-6),
              (hx+6,hy-4),(hx-3,hy-3)],'#8b243c')
        line([(hx-6,hy-8),(hx+3,hy-6)],'#fa5c46',2)
    if k==2:
        line([(hx-6,hy-3),(hx+4,hy-4)],'#622b37',2)
        line([(hx-5,hy-5),(hx-4,hy+2)],'#e5b081')
    if k==3:
        for a,b in [(-6,-3),(-3,-6),(1,-5)]: sac(hx+a,hy+b,3,'#3f6428',LIME)
    if k==4:
        sac(hx-4,hy-4,4,'#a92827','#ff622b')
        if alt: sac(hx+2,hy-6,3,'#ca232e',GOLD)
    if k in (5,6) or (alt and k in (0,2)):
        cap=GOLD if k==6 else ('#505e51' if k!=5 else METAL)
        poly([(hx-7,hy-2),(hx-6,hy-6),(hx-3,hy-8),(hx+3,hy-8),(hx+6,hy-5),
              (hx+6,hy-2),(hx-5,hy-1),(hx-6,hy+2)],cap)
        line([(hx-6,hy-4),(hx-3,hy-7),(hx+1,hy-7)],RIM)
        box(hx-6,hy-3,hx+7,hy-2,INK)
        if k==6: plate(hx,hy-7,6,5,METAL); box(hx+2,hy-6,hx+4,hy-4,'#fff9a7')
    if k==7:
        poly([(hx-9,hy+4),(hx-7,hy-6),(hx-2,hy-10),(hx+5,hy-7),(hx+7,hy+4),
              (hx+1,hy+7)],cloth)
        line([(hx-8,hy),(hx-5,hy-6),(hx-2,hy-8),(hx+4,hy-6)],trim,2)
        poly([(hx-4,hy+4),(hx-3,hy-2),(hx+2,hy-5),(hx+5,hy-2),(hx+5,hy+4)],INK)
    if k!=7:
        line([(hx-5,hy-2),(hx-5,hy+1),(hx-3,hy+4)],'#384050')
        box(hx-4,hy+2,hx-3,hy+2,light)
        d.point((hx+2,hy+2),INK)
        d.point((hx-2,hy+4),'#aa3035')
        if k not in (5,6) and not alt:
            line([(hx-3,hy-3),(hx-1,hy-4),(hx,hy-3)],skin)
    eyes=MINT if k==7 else LIME if k==3 else CYAN if k==5 else GOLD if k==4 else RED
    for a in (-2,3):
        box(hx+a-1,hy-1,hx+a+2,hy+1,INK)
        if f not in (16,17):
            box(hx+a,hy,hx+a+1,hy+1,eyes)
            d.point((hx+a+1,hy),BONE)
    box(hx,hy+3,hx+4,hy+4+(f in (10,11,12)),INK)
    for a in (0,2,4): d.point((hx+a,hy+3),BONE)
    if f in (10,11,12) and k!=7:
        box(hx+2,hy+5,hx+4,hy+5,'#be4644')
    if k==3:
        line([(hx+4,hy+4),(hx+4,hy+8+f%3)],LIME)
        if 9<=f<=12: sac(hx+7,hy+5,3,'#5c9814',LIME)
    if alt and k in (1,3,5,7):
        line([(hx-4,hy+3),(hx+1,hy+6),(hx+5,hy+4)],'#dfbc75',2)
        box(hx-4,hy+1,hx-2,hy+4,METAL)
    # Foreground arm and role-specific tools.
    hand=x-8+swing+reach
    lift=y+8-swing-max(0,reach)
    if k==1: hand-=4; lift-=3
    if k==2: hand-=3; lift-=1
    if k==7: hand-=1; lift-=3
    arm([(x-wide+2,y-1),(x-wide-2,y+3),(hand,lift)],skin,light,7 if k==2 else 4)
    if k==2:
        plate(hand-5,lift-3,11,10,skin)
        for j in range(4):line([(hand-4+2*j,lift+2),(hand-4+2*j,lift+5)],'#492639')
        box(hand-5,lift+1,hand-3,lift+4,light)
        for j in range(4):box(hand-4+2*j,lift+1,hand-3+2*j,lift+3,light)
        plate(hand-5,lift-5,11,4,'#504958')
        for a in (-3,1,4):d.point((hand+a,lift-3),GOLD)
    elif k==5:
        u=x-4+reach
        v=y-4+swing//2
        plate(u,v,17,21,METAL)
        plate(u+2,v+2,13,6,INK)
        box(u+4,v+4,u+13,v+5,CYAN)
        for a in (2,7,12): line([(u+a,v+17),(u+a+3,v+12)],GOLD if not alt else CYAN,2)
        for a in (2,15):d.point((u+a,v+19),RIM)
    elif k==6:
        tx=min(36,hand+17)
        ty=lift-8+reach*2
        line([(hand-3,lift+2),(tx,ty)],INK,4)
        line([(hand-3,lift+2),(tx,ty)],'#af7244',2)
        line([(tx-4,ty-4),(tx+2,ty-1),(tx+6,ty+5)],INK,4)
        line([(tx-4,ty-4),(tx+2,ty-1),(tx+6,ty+5)],RIM,2)
    elif k==7:
        tx=hand-2
        line([(hand-2,37),(tx,lift-12)],'#b08558',3)
        sac(tx,lift-13,4,'#308779',MINT)
        if alt: line([(tx-3,lift-13),(tx,lift-16),(tx+3,lift-13)],BONE)
    else:
        for a in (-2,0,2):
            line([(hand+a,lift-1),(hand+a+1,lift+3)],light,1)
    # Ink follows the silhouette. Emerging frames mask the legs behind broken earth.
    if k==7:
        line([(x-5,y+1),(x-4,y+4),(x,y+6),(x+3,y+4)],'#ecac5f')
        line([(x,y+7),(x-3,36)],'#8d51a2',2)
        box(x-1,y+5,x+1,y+7,MINT)
    if f in (18,19):
        box(0,39,47,47,(0,0,0,0))
        for a in range(10,38,4):box(a,37+(a%3),a+3,40,'#7c5240')
    if falling:
        box(0,41,47,47,(0,0,0,0))
        if f>=16:
            im=im.resize((48,36 if f==16 else 22),0)
            layer=Image.new('RGBA',(48,48))
            layer.paste(im,(0,40-round(im.height*.84)))
            im=layer
    border=Image.new('RGBA',(48,48),INK)
    border.putalpha(im.getchannel('A').filter(ImageFilter.MaxFilter(3)))
    border.alpha_composite(im)
    return border


if __name__=='__main__':
    atlas=Image.new('RGBA',(1024,1024))
    for k in range(8):
        for alt in (0,1):
            for f in range(20):
                atlas.paste(paint(k,alt,f),(f*48,(k*2+alt)*48))
    # Blast perimeter, fuse, fissures, and a dashed aim lane. All are tinted in Unity.
    d=ImageDraw.Draw(atlas)
    d.ellipse((2,770,125,893),(255,255,255,29),'white',2)
    for a in range(0,360,30):
        d.arc((6,774,121,889),a,a+15,'white',3)
    d.ellipse((130,770,253,893),(255,255,255,36),'white',3)
    for a in range(0,360,90):
        d.arc((260,772,379,891),a+5,a+76,'white',4)
    for sx in (-1,1):
        for sy in (-1,1):
            d.line([(320+sx*x,832+sy*y) for x,y in [(0,0),(6,23),(24,17),(39,37)]],'white',4)
    for x in range(0,252,16):
        d.line((x,913,x+9,913),'white',3)
    d.line([(239,906),(250,913),(239,920)],'white',3)
    atlas.save(Path('Assets/PixelZombieSurvivor/Resources/Horde.png'))
