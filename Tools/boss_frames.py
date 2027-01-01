"""Bake the articulated parts into pixel poses. All coordinates in BossBases pixels."""
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter

BASES = Image.open(Path(__file__).with_name('BossBases.png')).convert('RGBA')
INK = '#0a0a19'


class Parts:
    def __init__(self, index):
        self.body = BASES.crop((96*index, 0, 96*index+96, 96))
        self.image = Image.new('RGBA', (96,96))
        self.pen = ImageDraw.Draw(self.image)

    def cut(self, vertices):
        mask = Image.new('L', self.body.size)
        ImageDraw.Draw(mask).polygon(vertices, 255)
        part = self.body.copy()
        part.putalpha(ImageChops.multiply(part.getchannel('A'), mask))
        self.body.paste((0,0,0,0), mask=mask)
        return part

    def draw(self, part, x=0, y=0, angle=0, pivot=None):
        if angle:
            part = part.rotate(angle, center=pivot, resample=Image.Resampling.NEAREST)
        self.image.alpha_composite(part, (x,y))

    def lamp(self, x, y, color, size=1):
        self.pen.rectangle((x-size,y-1,x+size,y+1),color)
        self.pen.line((x,y,x+1,y),'#fff8c4')

    def finish(self):
        # A coarser logical pixel grid and solid ink keep the silhouettes clear in rain.
        raw = self.image
        coarse = raw.resize((72,72),0).resize((96,96),0)
        alpha = coarse.getchannel('A')
        stroke = Image.new('RGBA',raw.size,INK)
        stroke.putalpha(alpha.filter(ImageFilter.MaxFilter(3)))
        stroke.alpha_composite(coarse)
        return stroke


def feet(rig, left, right, stride):
    for sign, box in ((1,left),(-1,right)):
        x,y,a,b = box
        foot = rig.cut([(x,y),(a,y),(a,b),(x,b)])
        # Underlap keeps the knee connected when the body and boot move apart.
        rig.pen.rectangle((x+5,y-6,a-6,y+6),'#261f29')
        rig.draw(foot, sign*stride, -max(0,sign*stride), sign*stride*2, ((x+a)//2,y))


def pose(index, f):
    rig = Parts(index)
    step = (0,3,0,-3,0,0,2,0)[f]
    dy = (0,-2,1,-2,1,-3,3,2)[f]
    wind = (0,0,0,0,1,2,-1,0)[f]
    if index == 0:
        arm = rig.cut([(0,23),(24,30),(35,43),(30,55),(29,64),(21,72),(0,72)])
        feet(rig,(18,70,43,94),(54,69,82,94),step)
        rig.pen.ellipse((30,55,72,69),'#332428')
        rig.draw(rig.body,0,dy)
        rig.pen.line((23,38+dy,21,49+dy),'#52402e',12)
        rig.draw(arm,0,dy,step-6*wind,(23,38))
        for x in (56,61):
            rig.lamp(x,23+dy,'#d7f326')
        if wind:
            for x,y in [(19,53),(14,44),(31,29),(48,13)]:
                rig.lamp(x,y+dy,'#caff12',2)
            for x in (56,59,61):
                rig.pen.line((x,29+dy,x+1,36+dy+f%3),'#bcf628',2)
        if f==6:
            for x,y in [(60,39),(66,44),(69,49),(62,53),(74,55)]:
                rig.lamp(x,y,'#b0e614')
    elif index == 1:
        wings = [rig.cut(p) for p in (
            [(0,4),(22,5),(42,32),(40,35),(25,43),(0,44)],
            [(65,7),(94,6),(94,45),(69,44),(59,34),(59,29)])]
        for s,wing in zip((1,-1),wings):
            angle = (0,-9,4,8,-9,-11,11,5)[f]
            rig.draw(wing,0,dy,s*angle,(48-s*10,33))
        for s in (1,-1):
            leg = rig.cut([(48-48*s,45),(48-19*s,45),(48-12*s,60),
                           (48-16*s,94),(48-48*s,94)])
            rig.draw(leg,0,dy,s*(step-3*wind),(48-s*18,53))
        rig.draw(rig.body,0,dy)
        for x in (51,57):
            rig.lamp(x,27+dy,'#ff760c')
        for i in range(3):
            if (i+f)%3==0 or f==5:
                rig.pen.line((44+i*3,70-i*6+dy,46+i*3,67-i*6+dy),'#ffdf6b',2)
    elif index == 2:
        fists = [rig.cut(p) for p in (
            [(0,59),(26,54),(43,72),(42,94),(0,94)],
            [(67,58),(95,45),(95,94),(64,94)])]
        rig.draw(rig.body,0,dy)
        rig.pen.ellipse((69,45+dy,82,62+dy),'#243750')
        for s,fist in zip((1,-1),fists):
            x=46-23*s
            lift = (0,0,0,0,4,10,-3,0)[f]+s*step
            rig.pen.ellipse((x-8,49+dy,x+8,66+dy),'#223552')
            rig.draw(fist,0,-lift,s*(step-2*wind),(x,58))
        for x in (66,73):
            rig.lamp(x,39+dy,'#1ad9ff',2)
        if wind:
            for x,y in [(27,18),(36,12),(15,24),(47,11)]:
                rig.pen.line((x-2,y+dy,x,y+dy+4),'#d1ffff',2)
    elif index == 3:
        launcher = rig.cut([(12,1),(41,1),(41,22),(25,25),(11,27)])
        gun = rig.cut([(62,39),(74,36),(95,41),(95,69),(68,64),(59,53)])
        feet(rig,(11,65,41,95),(50,67,75,95),step)
        rig.draw(launcher,0,dy,wind,(29,20))
        rig.draw(rig.body,0,dy)
        rig.pen.ellipse((60,42+dy,71,52+dy),'#302933')
        rig.draw(gun,-max(0,wind),dy,step+6*wind,(65,47))
        for x in (52,58):
            rig.lamp(x,23+dy,'#ff230d')
        for i,(x,y) in enumerate(((29,11),(36,11),(29,18),(36,18))):
            if i==f or f in (4,5):
                rig.lamp(x,y+dy,'#ff4616',2)
        if f==6:
            for x in (29,36):
                rig.pen.polygon([(x-3,18),(x,3),(x+3,17)],'#ff7921')
                rig.pen.line((x,10,x,17),'#ffffc8',2)
    else:
        for s in (1,-1):
            tentacle = rig.cut([(48-48*s,55),(48-19*s,55),(48-5*s,68),
                                (48,95),(48-48*s,90)])
            rig.draw(tentacle,0,dy,s*(step+wind*3),(48-s*20,60))
        rig.draw(rig.body,0,dy)
        # Tighten the pupil, then expose the core at the release frame.
        x,y=52+step//2,40+dy
        w=(5,6,5,4,6,8,7,5)[f]
        rig.pen.ellipse((x-w,y-8,x+w,y+8),'#ff6e0d')
        rig.pen.ellipse((x-w+2,y-7,x+w-2,y+7),'#ffdf42')
        rig.pen.polygon([(x,y-9),(x+2,y),(x,y+9),(x-2,y)],INK if f!=6 else '#ffffff')
        rig.pen.rectangle((x-2,y-4,x-1,y-2),'#ffffbf')
    return rig.finish()


def butcher(f):
    rig=Parts(5)
    step=(0,2,3,2,0,-2,-3,-2,0,0,3,-3,0,0,0,0)[f]
    dy=(0,-1,-2,-1,1,-1,-2,-1,1,3,2,3,-1,-3,6,3)[f]
    angle=(0,-3,-4,-1,3,6,8,4,-35,-52,-38,-30,-66,-96,4,-4)[f]
    arm_angle=(0,1,3,1,0,-1,-3,-1,-4,-7,-3,-3,-6,-10,4,0)[f]
    blade=rig.cut([(0,51),(30,55),(34,58),(35,73),(0,89)])
    arm=rig.cut([(19,21),(43,19),(53,30),(46,41),(37,49),(43,61),(27,64),(14,53)])
    feet(rig,(22,68,51,93),(68,70,90,94),step)
    rig.draw(rig.body,0,dy)
    rig.pen.ellipse((37,26+dy,52,39+dy),'#472831')
    # Rotate the blade independently around the wrist, then apply shoulder rotation.
    # A shorter blade leaves room for the tip as it sweeps across the cell.
    steel=blade.crop((6,51,36,89)).resize((22,31),0)
    blade=Image.new('RGBA',(96,96))
    blade.paste(steel,(13,52))
    held=blade.rotate(angle-arm_angle,center=(35,55))
    held.alpha_composite(arm)
    rig.draw(held,3 if angle<-6 else 0,dy,arm_angle,(47,28))
    for x in (64,70):
        rig.lamp(x,21+dy,'#ff3e0d',2 if f in (9,13) else 1)
    if f==14:
        rig.pen.arc((4,14,87,91),114,169,'#ff9b63',2)
        rig.pen.arc((7,21,82,89),101,144,'#ffefaa',1)
    return rig.finish()
