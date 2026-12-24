"""Kitchen machines. Footprints match FurnitureView.cs. Front = -Y (+z in Unity), worktops about 0.9 m."""
import math, random
from kit import *

FOLDER, SCALE, ICONS, LIMIT = 'Machines', 1.0, None, 6000

PI = math.pi
FRONT = (PI / 2, 0, 0)          # lays a cylinder so its flat side faces front
SIDE = (0, PI / 2, 0)           # lays a cylinder along x
FLAME, FIRE, GLASS, BAMBOO = 0xFF8A2B, 0xFF7A2A, 0x9FD8E8, 0xE2BD78
TILE = 0x52BBA9


# ---- shared bits ----------------------------------------------------------------------------------------------------
def feet(p, w, d, x=0):
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.cyl(x + sx * (w / 2 - .08), sy * (d / 2 - .08), 0, .045, .1, DARK, n=10)


def shift(p, dy):
    for o in p.parts:
        o.location.y += dy
    return p


def canopy(p, z, w, d, h, tw, td, ty, c):
    """A hood shape: a wide rectangle that narrows to a small one towards the back."""
    v = [(-w / 2, -d / 2, 0), (w / 2, -d / 2, 0), (w / 2, d / 2, 0), (-w / 2, d / 2, 0),
         (-tw / 2, ty - td / 2, h), (tw / 2, ty - td / 2, h), (tw / 2, ty + td / 2, h), (-tw / 2, ty + td / 2, h)]
    f = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    p._add(v, f, (0, 0, z), (0, 0, 0), c, False, False, .02, 2)


def knob(p, x, y, z, c=DARK, r=.035):
    p.cyl(x, y, z - .02, r, .045, c, rot=FRONT, bev=.01, n=12)


def knobs(p, x, y, z, n, gap, first=RED):
    for i in range(n):
        knob(p, x + (i - (n - 1) / 2) * gap, y, z, first if i == 0 else DARK)


def door(p, x, y, z, w, h, c, handle=BRASS):
    """A raised door panel on a front face at y, with a bar handle near its top."""
    p.box(x, y, z, w, .035, h, c, bev=.015, seg=1)
    p.box(x, y - .035, z + h - .09, min(w * .6, .34), .035, .035, handle, bev=.012, seg=1)


def cabinet(p, w, d, h, c, x=0, y=0):
    """Feet and a rounded body from 0.09 up to 0.09 + h."""
    feet(p, w, d, x)
    p.box(x, y, .09, w, d, h, c, bev=.045)


def spoon(p, x, y, z, dx, dy, dz, c=WOOD, r=.018):
    p.tube([(x, y, z), (x + dx, y + dy, z + dz)], r, c, m=8)
    p.ball(x + dx, y + dy, z + dz, r * 1.35, c, n=8)


def bowl(p, x, y, z, r, c, fill):
    p.lathe(x, y, z, [(0, 0), (r * .6, 0), (r * .95, r * .45), (r, r * .9), (r * .9, r * .9), (r * .82, r * .7), (0, r * .7)], c, n=18)
    p.cyl(x, y, z + r * .65, r * .86, .02, fill, n=18, bev=.006)


def patty(p, x, y, z, r=.085):
    p.cyl(x, y, z, r, .04, 0x8A4A2B, n=16, bev=.015)
    for i in (-1, 1):
        p.box(x + i * r * .35, y, z + .036, .016, r * 1.35, .008, CHOC, bev=0, rot=(0, 0, .6))


# ---- machines -------------------------------------------------------------------------------------------------------
def grill():
    p = P()
    cabinet(p, 1.44, .88, .74, RED, y=-.03)
    p.box(0, -.03, .83, 1.48, .94, .07, STEEL, bev=.025)
    door(p, -.36, -.475, .17, .62, .42, STEEL2, DARK)
    door(p, .36, -.475, .17, .62, .42, STEEL2, DARK)
    p.box(0, -.475, .66, 1.3, .03, .13, CREAM, bev=.012)
    knobs(p, 0, -.505, .725, 6, .2)
    # flat griddle on Blender -x, two open burners on +x
    p.box(-.3, -.04, .895, .78, .7, .035, DARK, bev=.012)
    p.box(-.3, .31, .9, .8, .045, .09, STEEL2, bev=.015)
    for x, y in ((-.52, -.18), (-.29, -.2), (-.06, -.17), (-.45, .1)):
        patty(p, x, y, .93)
    p.cyl(-.17, .13, .93, .075, .012, PLATE, n=16, bev=.004); p.ball(-.17, .13, .945, .03, YELLOW, sc=(1, 1, .6), n=10)
    for y in (-.23, .19):
        p.cyl(.45, y, .895, .17, .02, STEEL2, n=20)
        p.cyl(.45, y, .912, .08, .02, FLAME, glow=True, n=14)
        p.ring(.45, y, .945, .13, .022, DARK, n=20, m=6)
        for a in range(4):
            t = a * PI / 2 + .78
            p.box(.45 + .1 * math.cos(t), y + .1 * math.sin(t), .925, .12, .025, .025, DARK, rot=(0, 0, t), bev=.006, seg=1)
    # a pan with an egg on the back burner
    p.lathe(.45, .19, .965, [(0, 0), (.13, 0), (.165, .06), (.148, .065), (.12, .02), (0, .018)], 0x50586A, n=20)
    p.tube([(.56, .1, 1.01), (.66, .0, 1.03), (.69, -.05, 1.03)], .022, WOOD)
    p.ball(.42, .19, .99, .06, PLATE, sc=(1.2, 1, .25), n=12); p.ball(.42, .19, 1.005, .026, YELLOW, n=8)
    # spatula on the front lip
    p.box(-.62, -.4, .9, .12, .09, .012, STEEL2, bev=.004); p.tube([(-.56, -.4, .91), (-.38, -.42, .93)], .018, WOOD2)
    # hood on two slim legs at the back
    for s in (-1, 1):
        p.cyl(s * .69, .42, .83, .028, .9, STEEL2, n=10)
    p.box(0, .24, 1.66, 1.46, .5, .07, RED, bev=.025)
    canopy(p, 1.72, 1.42, .47, .22, .5, .32, .05, STEEL)
    p.box(0, .29, 1.92, .34, .3, .18, STEEL, bev=.02)
    p.box(0, .29, 2.06, .4, .36, .05, RED, bev=.015)
    p.box(0, .03, 1.645, .9, .06, .02, 0xFFF0B8, glow=True, bev=.005)
    p.box(0, -.012, 1.672, .7, .015, .045, CREAM, bev=.005)
    return shift(p, .026)


def fryer():
    p = P()
    cabinet(p, .94, .9, .7, STEEL)
    p.box(0, 0, .79, .98, .95, .08, RED, bev=.025)
    p.box(0, .41, .85, .98, .12, .34, STEEL, bev=.035)
    for i, x in enumerate((-.21, .21)):
        p.box(x, -.04, .85, .37, .62, .035, STEEL2, bev=.012)
        p.box(x, -.04, .875, .31, .56, .02, 0xF2B233, bev=.004, seg=1)
        z = .9 + i * .05
        # wire basket: two rims, uprights, chips, a bent handle
        for zz in (z, z + .11):
            p.tube([(x - .12, -.22, zz), (x + .12, -.22, zz), (x + .12, .17, zz), (x - .12, .17, zz), (x - .12, -.22, zz)], .012, STEEL2, m=6)
        for bx in (-.12, -.04, .04, .12):
            for by in (-.22, .17):
                p.cyl(x + bx, by, z, .008, .11, STEEL2, n=6, bev=0)
        rnd = random.Random(i + 4)
        for k in range(16):
            p.box(x + rnd.uniform(-.075, .075), -.02 + rnd.uniform(-.13, .12), z + rnd.uniform(.02, .1), .032, .17, .032,
                  rnd.choice((0xFFD25E, 0xF2B233, 0xFFDF80)), bev=0, rot=(rnd.uniform(-.3, .3), rnd.uniform(-.3, .3), rnd.uniform(-.7, .7)))
        p.tube([(x, -.22, z + .11), (x, -.3, z + .2), (x, -.4, z + .2)], .016, STEEL2, m=8)
        p.tube([(x, -.36, z + .2), (x, -.47, z + .2)], .03, DARK, m=8)
        p.tube([(x, .16, z + .11), (x, .25, z + .13), (x, .37, z + .13)], .014, STEEL2, m=8)   # the hook that holds the basket on the back
    door(p, -.22, -.455, .16, .4, .42, CREAM, DARK)
    door(p, .22, -.455, .16, .4, .42, CREAM, DARK)
    knobs(p, 0, -.465, .69, 4, .2)
    p.box(0, .345, .98, .3, .02, .12, CREAM, bev=.008)
    p.ball(-.07, .335, 1.04, .025, RED, n=10); p.ball(.07, .335, 1.04, .025, GREEN, n=10)
    return p


def drinks():
    p = P()
    cabinet(p, .96, .44, .76, TEAL, y=.01)
    p.box(0, 0, .85, 1.0, .5, .06, CREAM, bev=.02)
    door(p, -.23, -.215, .18, .42, .56, TILE)
    door(p, .23, -.215, .18, .42, .56, TILE)
    # soda tower on Blender +x with three spouts
    p.box(.24, .1, .9, .42, .24, .4, RED, bev=.06)
    p.box(.24, -.022, 1.14, .34, .02, .12, CREAM, bev=.008)
    for i, c in enumerate((0x7A4229, ORANGE, YELLOW)):
        x = .13 + i * .11
        p.ball(x, -.035, 1.2, .033, c, sc=(1, .6, 1), n=10)
        p.cyl(x, -.06, 1.07, .022, .07, DARK, n=10)
        p.box(x, -.04, 1.09, .045, .08, .03, DARK, bev=.008, seg=1)
    p.box(.24, -.1, .91, .4, .16, .025, STEEL2, bev=.008)
    p.cyl(.24, -.1, .93, .05, .11, PLATE, r2=.062, n=16); p.cyl(.24, -.1, 1.035, .064, .015, RED, n=16, bev=.004)
    # juice jar and cups
    p.cyl(-.3, .08, .9, .12, .04, DARK, n=20)
    p.cyl(-.3, .08, .94, .115, .24, ORANGE, r2=.13, n=20)
    p.cyl(-.3, .08, 1.18, .13, .07, GLASS, r2=.11, n=20)
    p.cyl(-.3, .08, 1.245, .085, .045, RED, n=16)
    p.cyl(-.3, -.055, .97, .022, .07, DARK, rot=FRONT, n=8)
    for x, y, c in ((-.08, -.07, RED), (-.08, .13, TEAL)):
        p.cyl(x, y, .91, .052, .13, c, r2=.068, n=16)
        p.cyl(x, y, 1.04, .072, .02, PLATE, n=16, bev=.006)
        p.tube([(x, y, 1.05), (x + .035, y - .02, 1.17)], .01, YELLOW, m=6)
    return p


def oven():
    """Pizza oven: tiled dome on a brick base with a glowing mouth (approved sample)."""
    p = P(); rnd = random.Random(3)
    p.box(0, 0, 0, 1.36, .92, .1, STONE); p.box(0, .02, .1, 1.3, .86, .48, BRICK)
    for r in range(4):
        for i in range(7):
            x = -.6 + i * .2 + (r % 2) * .1 - .02
            if abs(x) < .6 and not (abs(x) < .36 and r < 3):
                p.box(x, -.42, .12 + r * .113, .185, .05, .1, rnd.choice((0xC8634A, 0xD27256, BRICK, 0xDB8263)), bev=.015, seg=1)
    p.box(0, -.4, .12, .66, .07, .3, 0x4A2B22)
    for i in range(4):
        p.cyl(-.22 + i * .15, -.4, .13, .06, .12, WOOD, rot=FRONT, n=12)
        p.cyl(-.15 + i * .14, -.4, .23, .055, .12, WOOD2, rot=FRONT, n=12)
    p.box(0, -.01, .58, 1.42, .96, .09, 0xE9DFCC, bev=.035)
    p.ball(0, .06, .66, .62, 0xF1E3CB, sc=(1, .68, 1.02), n=28)
    p.ring(0, -.33, .8, .29, .075, BRICK, rot=FRONT, n=28, m=10)
    p.cyl(0, -.33, .655, .27, .1, 0x2B1712, rot=FRONT, bev=0, n=28)
    p.cyl(0, -.375, .7, .2, .04, FLAME, rot=FRONT, bev=0, glow=True, n=24)
    p.box(0, -.4, .6, .72, .16, .075, 0xCFC4B0)
    p.cyl(0, -.41, .665, .11, .025, 0xF2C14E, n=24); p.cyl(0, -.41, .685, .092, .015, 0xD9432F, n=24, bev=.004)
    for a in range(4):
        p.cyl(.05 * math.cos(a * 1.6), -.41 + .05 * math.sin(a * 1.6), .695, .022, .012, 0xFFF6DF, bev=.004, n=10)
    p.cyl(0, .2, 1.2, .13, .5, BRICK); p.cyl(0, .2, 1.68, .17, .07, 0xE9DFCC)
    return shift(p, .018)


def pasta():
    p = P()
    cabinet(p, .95, .9, .72, CREAM)
    p.box(0, 0, .81, .98, .94, .07, STEEL, bev=.025)
    p.box(0, .42, .86, .98, .09, .3, GREEN, bev=.03)
    door(p, -.23, -.45, .16, .4, .44, RED)
    door(p, .23, -.45, .16, .4, .44, RED)
    knobs(p, 0, -.465, .71, 4, .2)
    # big pasta pot on Blender +x with spaghetti
    x, y = .175, -.01
    p.lathe(x, y, .88, [(0, 0), (.23, 0), (.25, .03), (.25, .27), (.27, .29), (.255, .31), (.23, .29), (.23, .2)], STEEL, n=28)
    p.cyl(x, y, 1.08, .232, .03, 0xBFE6F5, n=28, bev=.005)
    rnd = random.Random(2)
    for i in range(13):
        a = rnd.uniform(0, 6.3); q = rnd.uniform(0, .12)
        px, py = x + q * math.cos(a), y + q * math.sin(a)
        d = rnd.uniform(0, 6.3)
        p.tube([(px - .08 * math.cos(d), py - .08 * math.sin(d), 1.11), (px, py, 1.15 + rnd.uniform(0, .03)),
                (px + .08 * math.cos(d), py + .08 * math.sin(d), 1.11)], .012, 0xFFD97A, m=5)
    for s in (-1, 1):
        p.tube([(x + s * .24, y - .06, 1.11), (x + s * .31, y - .05, 1.12), (x + s * .31, y + .05, 1.12), (x + s * .24, y + .06, 1.11)], .017, DARK, m=8)
    # tomato sauce pan and a basil pot on -x
    p.cyl(-.25, -.12, .875, .16, .02, DARK, n=20)
    p.lathe(-.25, -.12, .89, [(0, 0), (.13, 0), (.15, .03), (.15, .14), (.135, .15), (.13, .11)], 0xD9A066, n=22)
    p.cyl(-.25, -.12, .98, .132, .025, 0xD9432F, n=22, bev=.006)
    p.tube([(-.34, -.22, 1.02), (-.4, -.3, 1.07), (-.43, -.34, 1.07)], .02, DARK)
    spoon(p, -.25, -.1, 1.0, -.06, .12, .16)
    p.cyl(-.3, .24, .87, .075, .13, 0xD07A4E, r2=.095, n=16)
    for dx, dy, dz in ((0, 0, .06), (.06, .02, .02), (-.06, 0, .02), (0, -.05, .03)):
        p.ball(-.3 + dx, .24 + dy, 1.01 + dz, .055, LEAF, sc=(1, 1, .8), n=10)
    return p


def plancha():
    p = P()
    cabinet(p, 1.4, .86, .7, ORANGE, y=-.01)
    p.box(0, -.01, .79, 1.46, .93, .07, STEEL, bev=.025)
    p.box(0, -.02, .855, 1.34, .78, .05, DARK, bev=.015)
    p.box(0, .41, .85, 1.46, .09, .17, STEEL, bev=.025)
    for s in (-1, 1):
        p.box(s * .695, -.02, .85, .06, .82, .09, STEEL, bev=.015)
    for x in (-.46, 0, .46):
        door(p, x, -.445, .16, .42, .42, 0xFFB15E, DARK)
    knobs(p, 0, -.455, .69, 5, .24)
    rnd = random.Random(5)
    for x, y in ((-.42, -.16), (-.4, .18)):
        p.cyl(x, y, .903, .15, .014, 0xF0D08A, n=24, bev=.005)
        for k in range(5):
            p.ball(x + rnd.uniform(-.09, .09), y + rnd.uniform(-.09, .09), .92, .022, 0xC9893F, sc=(1, 1, .25), n=8)
    # a filled taco
    half = [(.14 * math.cos(PI * i / 10), .12 * math.sin(PI * i / 10)) for i in range(11)]
    for dy in (-.055, .055):
        p.prism(-.02, -.1 + dy, .89, half, .025, 0xF2B84B, rot=FRONT)
    for k in range(9):
        p.ball(-.12 + k * .025, -.1 + rnd.uniform(-.02, .02), .99 - abs(k - 4) * .012, .032, (GREEN, RED, BROWN)[k % 3], n=8)
    for k in range(22):
        p.ball(.38 + rnd.uniform(-.17, .17), .05 + rnd.uniform(-.2, .2), .925, rnd.uniform(.025, .038), rnd.choice((BROWN, BROWN, RED, GREEN, YELLOW)), n=8)
    p.box(.57, -.26, .906, .1, .09, .012, STEEL2, bev=.004, rot=(0, 0, .5))
    p.tube([(.58, -.24, .92), (.64, -.1, .98)], .022, WOOD)
    for x, c in ((-.56, GREEN), (.56, RED)):
        bowl(p, x, .28, .9, .085, PLATE, c)
    return p


def rangecooker():
    p = P()
    cabinet(p, 1.42, .88, .72, TEAL, y=-.01)
    p.box(0, -.01, .81, 1.47, .93, .07, STEEL, bev=.025)
    p.box(0, .42, .86, 1.47, .08, .34, STEEL, bev=.025)
    p.box(0, .4, 1.2, 1.47, .15, .05, TEAL, bev=.018)
    # oven door with a warm window on Blender +x, drawers on -x
    p.box(.24, -.46, .15, .84, .04, .48, CREAM, bev=.02)
    p.box(.24, -.485, .24, .6, .012, .26, 0x4A2B22, bev=.004)
    p.box(.24, -.494, .27, .52, .006, .18, FLAME, bev=0, glow=True)
    p.tube([(-.08, -.47, .57), (-.06, -.5, .57), (.54, -.5, .57), (.56, -.47, .57)], .022, BRASS)
    for z in (.16, .41):
        door(p, -.45, -.455, z, .42, .22, TILE)
    knobs(p, 0, -.472, .73, 6, .2)
    for x in (-.34, .3):
        for y in (-.22, .17):
            p.cyl(x, y, .875, .15, .02, DARK, n=22)
            p.ring(x, y, .9, .1, .018, 0x565C69, n=18, m=6)
            p.cyl(x, y, .89, .045, .015, BRASS, n=12, bev=.004)
    # copper pot with a lid, and a saute pan
    p.cyl(-.34, .17, .915, .14, .17, 0xD9824E, n=24)
    p.cyl(-.34, .17, 1.08, .148, .025, BRASS, n=24, bev=.008); p.ball(-.34, .17, 1.125, .032, DARK, n=10)
    for s in (-1, 1):
        p.ring(-.34 + s * .15, .17, 1.04, .038, .012, BRASS, n=12, m=6)
    p.lathe(.3, -.22, .915, [(0, 0), (.14, 0), (.165, .07), (.148, .075), (.13, .025), (0, .022)], 0x50586A, n=22)
    p.tube([(.43, -.3, .975), (.56, -.38, .99), (.62, -.4, .99)], .022, DARK)
    for dx, dy, c in ((-.05, 0, ORANGE), (.04, .04, GREEN), (.02, -.05, RED), (.07, -.01, YELLOW), (-.02, .06, ORANGE)):
        p.ball(.3 + dx, -.22 + dy, .955, .035, c, n=8)
    return shift(p, .02)


def winefridge():
    p = P()
    feet(p, .48, .42)
    W = 0x7E3348
    p.box(0, .185, .07, .48, .05, 1.42, W, bev=.015)
    for s in (-1, 1):
        p.box(s * .215, -.015, .07, .05, .4, 1.42, W, bev=.015)
    p.box(0, -.015, .07, .48, .42, .16, W, bev=.025)
    p.box(0, -.015, 1.4, .48, .42, .14, W, bev=.035)
    p.box(0, .155, .22, .39, .012, 1.19, 0xFFE3B0, bev=0, glow=True)
    for r in range(4):
        z = .25 + r * .285
        p.box(0, -.035, z, .4, .34, .025, WOOD3, bev=.006, seg=1)
        for i in range(3):
            x = -.12 + i * .12
            c = (0x3E7A46, 0x9C2F3F, 0x3E7A46, 0xE0C25A)[(i + r) % 4]
            p.cyl(x, -.05, z + .025, .045, .13, c, n=12)
            p.cyl(x, -.05, z + .155, .045, .045, c, r2=.018, n=12, bev=0)
            p.cyl(x, -.05, z + .195, .018, .05, RED if c == 0xE0C25A else BRASS, n=8, bev=.004)
            p.box(x, -.097, z + .055, .06, .008, .05, PLATE, bev=0)
    # door frame with brass handle
    for s in (-1, 1):
        p.box(s * .185, -.215, .22, .04, .035, 1.2, BRASS, bev=.01, seg=1)
    for z in (.21, 1.4):
        p.box(0, -.215, z, .41, .035, .04, BRASS, bev=.01, seg=1)
    p.tube([(.145, -.22, .65), (.145, -.25, .68), (.145, -.25, .98), (.145, -.22, 1.01)], .016, CREAM)
    p.box(0, -.23, 1.44, .2, .02, .06, CREAM, bev=.008)
    return p


def wok():
    p = P(); feet(p, .95, .86)
    p.box(0, 0, .09, .96, .88, .72, STEEL, bev=.045)
    p.box(0, -.445, .2, .7, .035, .42, STEEL2); p.box(0, -.475, .53, .5, .035, .04, DARK, bev=.012)
    p.box(0, .42, .8, .96, .07, .42, STEEL)
    knobs(p, 0, -.455, .71, 4, .2)
    p.ring(-.16, -.02, .86, .27, .05, DARK, n=28, m=8); p.cyl(-.16, -.02, .815, .2, .03, FLAME, glow=True, n=24)
    p.lathe(-.16, -.02, .86, [(.02, 0), (.17, .03), (.29, .12), (.36, .21), (.34, .21), (.27, .13), (.15, .06), (.01, .05)], 0x33363F, n=32)
    p.tube([(-.36, -.25, 1.05), (-.43, -.33, 1.07)], .022, DARK); p.tube([(-.42, -.32, 1.067), (-.47, -.46, 1.1)], .03, WOOD)
    rnd = random.Random(1)
    for i in range(18):
        a = rnd.random() * 6.3; r = rnd.random() * .2
        p.ball(-.16 + r * math.cos(a), -.02 + r * math.sin(a), .975 + rnd.random() * .05, .045, rnd.choice((GREEN, ORANGE, 0xF5D08A, RED, 0xF5D08A)), n=10)
    p.lathe(.31, .08, .81, [(0, 0), (.12, 0), (.145, .05), (.145, .17), (.13, .2), (.06, .25), (0, .26)], 0xFDF7EA, n=24)
    p.ball(.31, .08, 1.08, .028, RED); p.box(.31, -.065, .86, .09, .03, .05, TEAL, bev=.01)
    return p


def bamboo_basket(p, x, y, z, r=.19):
    p.cyl(x, y, z, r, .115, BAMBOO, bev=.015, n=24)
    p.ring(x, y, z + .105, r, .018, 0xC4934C, n=24, m=6); p.ring(x, y, z + .02, r, .018, 0xC4934C, n=24, m=6)


def bamboo():
    p = P(); feet(p, .95, .45)
    p.box(0, 0, .09, .95, .45, .66, TEAL)
    p.box(-.23, -.225, .18, .38, .03, .48, TILE, seg=1); p.box(.23, -.225, .18, .38, .03, .48, TILE, seg=1)
    p.box(-.07, -.25, .4, .03, .03, .14, BRASS); p.box(.07, -.25, .4, .03, .03, .14, BRASS)
    p.box(0, 0, .75, 1.0, .5, .06, CREAM)
    for i in range(3):
        bamboo_basket(p, -.22, 0, .81 + i * .118)
    p.lathe(-.22, 0, 1.165, [(.2, 0), (.19, .03), (.12, .07), (0, .085)], 0xD2A35C, n=24)
    p.ring(-.22, 0, 1.265, .03, .012, 0x9A6B34, rot=FRONT, n=12, m=6)
    bamboo_basket(p, .22, 0, .81)
    p.cyl(.22, 0, .9, .165, .03, 0xF3E3BC, n=24)
    for a in range(5):
        p.ball(.22 + .095 * math.cos(a * 1.257), .095 * math.sin(a * 1.257), .945, .052, 0xFFFBF2, sc=(1, 1, .85), n=10)
    p.ball(.22, 0, .955, .052, 0xFFFBF2, n=10)
    return p


def kgrill():
    p = P()
    cabinet(p, .95, .45, .66, 0x8E5A35)
    door(p, -.23, -.225, .18, .4, .46, 0xA66B40)
    door(p, .23, -.225, .18, .4, .46, 0xA66B40)
    p.box(0, 0, .74, 1.0, .5, .07, STONE, bev=.022)
    x = .23
    p.lathe(x, 0, .8, [(0, 0), (.19, 0), (.225, .09), (.2, .1), (.185, .06), (0, .06)], DARK, n=28)
    p.cyl(x, 0, .85, .18, .03, FIRE, glow=True, n=24, bev=.005)
    p.lathe(x, 0, .885, [(0, .03), (.09, .024), (.175, 0), (.18, .012), (.09, .044), (0, .052)], 0x767E8C, n=24)
    for a in range(6):
        t = a * 1.047 + .3
        p.box(x + .095 * math.cos(t), .095 * math.sin(t), .925, .1, .055, .022, (0xA9442F, 0x8A4A2B, 0xC05A40)[a % 3], rot=(0, 0, t + .9), bev=.008, seg=1)
    p.ball(x, 0, .945, .035, PLATE, sc=(1, 1, .7), n=10)
    for bx, by, r in ((-.12, .08, .11), (-.34, -.04, .11)):
        p.cyl(bx, by, .805, r * 1.15, .022, WOOD, n=20)
        p.lathe(bx, by, .825, [(0, 0), (r * .75, 0), (r, .04), (r * 1.02, .11), (r * .9, .11), (r * .86, .08), (0, .08)], 0x45414A, n=22)
        p.cyl(bx, by, .9, r * .88, .02, RICE, n=22, bev=.005)
        p.ball(bx, by, .93, .04, YELLOW, sc=(1, 1, .55), n=10)
        for k, c in enumerate((GREEN, ORANGE, BROWN, RED, GREEN)):
            p.ball(bx + .058 * math.cos(k * 1.257), by + .058 * math.sin(k * 1.257), .922, .026, c, sc=(1.2, 1.2, .7), n=8)
    for bx, c in ((-.12, RED), (.0, GREEN)):
        bowl(p, bx, -.16, .81, .055, PLATE, c)
    return p


def tandoor():
    p = P(); x = -.145
    p.cyl(x, 0, 0, .345, .1, STONE, n=28)
    p.lathe(x, 0, .1, [(0, 0), (.31, 0), (.345, .18), (.335, .42), (.27, .66), (.215, .74), (.235, .8), (.195, .82), (.165, .78), (.155, .6)], 0xD07A4E, n=32)
    p.ring(x, 0, .42, .34, .03, 0xF2C14E, n=32, m=8); p.ring(x, 0, .3, .345, .018, TEAL, n=32, m=6)
    p.cyl(x, 0, .72, .17, .03, FIRE, glow=True, n=24)
    for dx, dy, lean in ((-.05, .03, -.25), (.07, -.04, .2)):
        p.tube([(x + dx, dy, .75), (x + dx + lean * .5, dy + .03, 1.1)], .01, STEEL2, m=6)
        for k in (.45, .65, .85):
            p.ball(x + dx + lean * .5 * k, dy + .03 * k, .75 + .35 * k, .035, (0xE2574C, 0xC0562F, 0xE2754C)[int(k * 3) % 3], n=8)
    p.box(.33, 0, 0, .32, .86, .76, 0xF7EBD8); p.box(.33, -.43, .1, .25, .03, .55, TEAL, seg=1); p.box(.33, -.455, .52, .15, .025, .03, BRASS, bev=.01)
    p.box(.33, 0, .76, .34, .9, .06, WOOD)
    for y, c in ((-.22, ORANGE), (.2, GREEN)):
        p.lathe(.33, y, .82, [(0, 0), (.1, 0), (.14, .06), (.145, .15), (.135, .15), (.13, .12), (0, .12)], BRASS, n=24)
        p.cyl(.33, y, .93, .128, .015, c, n=24, bev=.004)
    return p


def stockpot():
    p = P(); feet(p, .9, .9)
    p.box(0, 0, .09, .9, .88, .36, STEEL, bev=.045)
    knob(p, -.2, -.455, .27, RED); knob(p, 0, -.455, .27)
    p.ring(-.05, 0, .47, .28, .035, DARK, n=28, m=8); p.cyl(-.05, 0, .445, .22, .03, 0x5AB4FF, glow=True, n=24)
    p.lathe(-.05, 0, .5, [(0, 0), (.33, 0), (.35, .03), (.35, .56), (.375, .58), (.36, .6), (.33, .58), (.33, .5)], STEEL, n=32)
    p.ring(-.05, 0, .62, .352, .012, STEEL2, n=32, m=6)
    p.cyl(-.05, 0, 1.0, .333, .03, 0xF3DDA0, n=32, bev=.006)
    for s in (-1, 1):
        p.tube([(-.05 + s * .34, -.09, .98), (-.05 + s * .42, -.06, .96), (-.05 + s * .42, .06, .96), (-.05 + s * .34, .09, .98)], .02, DARK)
    for x, y, c in ((-.15, .08, GREEN), (.05, -.1, WHITE), (.03, .14, ORANGE), (-.12, -.13, GREEN), (-.2, -.02, WHITE)):
        p.cyl(x, y, 1.02, .05, .025, c, n=14, bev=.008)
    p.tube([(.08, -.04, .99), (.17, -.07, 1.24), (.23, -.09, 1.33), (.28, -.11, 1.32)], .018, STEEL2)
    return p


def rotisserie():
    p = P(); feet(p, .95, .46)
    p.box(0, 0, .09, .95, .45, .66, DARK); p.box(0, -.215, .2, .8, .04, .42, 0x565C69); p.box(0, -.245, .53, .4, .025, .035, STEEL, bev=.01)
    p.box(0, 0, .75, 1.0, .5, .06, STEEL)
    p.box(0, .19, .81, .62, .08, .82, STEEL2); p.box(0, .14, .88, .5, .03, .66, FIRE, glow=True)
    for i in range(5):
        p.box(0, .118, .95 + i * .13, .5, .012, .016, STEEL2, bev=0)
    p.box(0, .01, 1.62, .62, .45, .07, STEEL2)
    p.cyl(0, -.04, .8, .2, .04, STEEL, n=28)
    p.lathe(0, -.04, .86, [(0, 0), (.1, 0), (.13, .08), (.12, .1), (.155, .2), (.145, .22), (.18, .33), (.17, .35), (.2, .46), (.19, .5), (.19, .58), (.12, .63), (0, .64)], 0xB86A38, n=28)
    p.cyl(0, -.04, 1.45, .02, .2, STEEL2, n=10); p.ball(0, -.04, 1.53, .055, RED)
    for x, c in ((.37, 0x7DBE55), (-.37, RED)):
        p.cyl(x, -.06, .81, .09, .12, WHITE, n=20)
        p.ball(x, -.06, .93, .075, c, n=8)
    return p


def noodle():
    p = P()
    cabinet(p, .96, .45, .68, STEEL)
    p.box(0, 0, .76, 1.0, .5, .08, STEEL, bev=.025)
    p.box(0, .21, .82, 1.0, .08, .22, RED, bev=.025)
    door(p, -.23, -.225, .18, .42, .42, STEEL2, DARK)
    door(p, .23, -.225, .18, .42, .42, STEEL2, DARK)
    knobs(p, 0, -.24, .68, 3, .28)
    p.box(0, -.03, .835, .9, .36, .025, 0x8FD3E8, bev=.006)
    for i, x in enumerate((-.29, 0, .29)):
        z = .86 + (.09 if i == 1 else 0)
        p.lathe(x, -.04, z, [(0, 0), (.07, .005), (.095, .05), (.11, .13)], BRASS, n=18)
        p.ring(x, -.04, z + .13, .11, .013, BRASS, n=18, m=6)
        p.cyl(x, -.04, z + .02, .06, .1, 0xF5CF6E, r2=.09, n=16)   # the noodles fill the basket
        for k in range(7):
            a = k * .9 + i
            r = .05
            p.tube([(x + r * math.cos(a), -.04 + r * math.sin(a), z + .1), (x + .02 * math.cos(a + 1.6), -.04 + .02 * math.sin(a + 1.6), z + .165),
                    (x - r * math.cos(a), -.04 - r * math.sin(a), z + .1)], .012, 0xFFE08A, m=5)
        p.tube([(x, .06, z + .13), (x, .15, z + .19), (x, .2, 1.03)], .016, STEEL2)
        p.tube([(x, .12, z + .175), (x, .19, 1.02)], .027, (RED, TEAL, YELLOW)[i])
    for x, y in ((-.14, -.14), (.17, .08), (.43, -.1), (-.42, .07)):
        p.ball(x, y, .862, .022, WHITE, n=8)
    return p


def steamer():
    p = P()
    cabinet(p, .96, .45, .66, 0xE2754C)
    door(p, -.23, -.225, .18, .4, .46, ORANGE, CREAM)
    door(p, .23, -.225, .18, .4, .46, ORANGE, CREAM)
    p.box(0, 0, .74, 1.0, .5, .07, CREAM, bev=.022)
    p.box(0, .01, .8, .84, .42, .36, STEEL, bev=.06)
    # front window showing tamales
    p.box(0, -.203, .87, .6, .014, .22, 0x4A2B22, bev=.004)
    for i in range(4):
        x = -.215 + i * .143
        p.ball(x, -.21, .97, .05, 0xE8C76A, sc=(1.05, .45, 1.75), n=12)
        p.ring(x, -.212, .95, .049, .013, LEAF, n=12, m=5, sc=(1, .5, 1))
    for s in (-1, 1):
        p.tube([(s * .41, -.09, 1.05), (s * .48, -.08, 1.06), (s * .48, .1, 1.06), (s * .41, .11, 1.05)], .022, DARK)
    p.box(0, .01, 1.15, .89, .47, .06, STEEL2, bev=.025)
    p.lathe(0, .01, 1.2, [(.5, 0), (.42, .06), (.2, .1), (0, .11)], STEEL, n=28, sc=(.82, .44, 1))
    p.cyl(0, .01, 1.295, .025, .045, DARK, n=10); p.ball(0, .01, 1.36, .045, RED, n=12)
    knob(p, .34, -.215, .87, RED, .028)
    return p


def bar():
    p = P()
    p.box(0, .02, 0, 1.42, .4, .1, 0x5A3222, bev=.02)
    p.box(0, .02, .09, 1.44, .42, .82, 0x8E5A35, bev=.025)
    for i in range(4):
        x = -.525 + i * .35
        p.box(x, -.195, .2, .28, .03, .58, 0xA66B40, bev=.02)
        p.box(x, -.212, .28, .18, .015, .42, 0xB97C4C, bev=.008, seg=1)
    p.tube([(-.68, -.22, .13), (.68, -.22, .13)], .022, BRASS)
    p.box(0, 0, .9, 1.49, .49, .07, 0xD9A066, bev=.025)
    for i, (c, lab) in enumerate(((0x3E7A46, CREAM), (0xB8722C, RED), (0x4F86D9, YELLOW))):
        x = .56 - i * .17
        p.lathe(x, .1, .97, [(0, 0), (.058, 0), (.06, .02), (.06, .17), (.022, .23), (.022, .3), (0, .3)], c, n=16)
        p.cyl(x, .1, 1.04, .063, .08, lab, n=16, bev=.004)
        p.cyl(x, .1, 1.265, .027, .03, BRASS, n=10, bev=.006)
    for x, y in ((-.1, -.08), (-.27, .05)):
        p.cyl(x, y, .97, .062, .14, 0xF2B233, n=18)
        p.cyl(x, y, 1.1, .068, .045, 0xFFFBF0, n=18, bev=.018)
        p.ring(x - .075, y, 1.04, .037, .012, 0xF8D88A, rot=FRONT, n=14, m=6)
    bowl(p, -.54, .02, .97, .11, TEAL, 0xC98A52)
    for k in range(8):
        p.ball(-.54 + .055 * math.cos(k * 2.4) * (k / 7), .02 + .055 * math.sin(k * 2.4) * (k / 7), 1.055, .026, (WOOD3, CRUST)[k % 2], n=8)
    p.box(.16, -.1, .97, .16, .16, .012, TEAL, bev=.004, rot=(0, 0, .3))
    return p


def taps():
    p = P()
    p.box(0, 0, 0, .96, .46, .84, WOOD2)
    for i in range(3):
        p.box(-.31 + i * .31, -.23, .1, .26, .025, .6, 0xA66B40, seg=1)
    p.box(0, 0, .84, 1.0, .5, .07, 0xD9A066)
    p.box(0, -.08, .9, .6, .19, .02, STEEL2, bev=.006)
    for x in (-.24, .24):
        p.cyl(x, .07, .9, .045, .28, BRASS, n=14); p.cyl(x, .07, .9, .07, .025, BRASS, n=18)
    p.cyl(0, .07, 1.165 - .35, .062, .7, BRASS, rot=SIDE, n=18)
    for i, c in enumerate((RED, GREEN, 0x4F86D9)):
        x = -.22 + i * .22
        p.tube([(x, .02, 1.17), (x, -.07, 1.16), (x, -.09, 1.1)], .02, BRASS)
        p.cyl(x, .05, 1.21, .022, .05, BRASS, n=10)
        p.lathe(x, .05, 1.25, [(0, 0), (.025, 0), (.05, .16), (.04, .22), (0, .23)], c, n=16)
    for x, y in ((-.38, -.11), (.38, -.13)):
        p.cyl(x, y, .91, .055, .13, 0xF2B233, n=16); p.cyl(x, y, 1.04, .06, .045, 0xFFFBF0, n=16, bev=.018)
        p.ring(x + (.065 if x > 0 else -.065), y, .98, .035, .012, 0xF8D88A, rot=FRONT, n=14, m=6)
    return p


def till():
    p = P()
    p.box(-.045, 0, 0, .39, .42, .13, 0x4B5060); p.box(-.045, -.2, .03, .33, .03, .07, 0x6B7183, bev=.01)
    p.box(-.045, -.225, .06, .09, .02, .02, BRASS, bev=.006)
    p.box(-.045, .02, .12, .26, .22, .07, 0xF7EBD8)
    p.box(-.045, .05, .16, .12, .08, .12, 0x4B5060, bev=.015)   # the neck of the screen
    p.box(-.045, .06, .19, .39, .05, .3, 0x4B5060, rot=(-.3, 0, 0))
    p.box(-.045, .033, .217, .34, .02, .25, 0x8FE3D2, rot=(-.3, 0, 0), bev=.008, glow=True)
    for i, c in enumerate((YELLOW, 0xFF8E72, WHITE)):
        p.box(-.15 + i * .105, .015, .305, .075, .014, .06, c, rot=(-.3, 0, 0), bev=.005, seg=1)
    p.box(.19, -.07, 0, .11, .18, .07, DARK, bev=.025); p.box(.19, -.07, .065, .08, .1, .02, 0x8FE3D2, bev=.008)
    p.box(.17, .12, 0, .1, .1, .09, PLATE, bev=.02); p.box(.17, .12, .08, .07, .015, .09, PLATE, bev=.004)
    return p


def walkin():
    """Cooler box behind the back wall (y -0.45..0.75); the door porch reaches y -0.70 so it shows on the kitchen side."""
    p = P()
    W, PANEL, TRIM = 0xD9E4EA, 0xE9F1F4, 0x6F8FA8
    p.box(0, .15, 0, 2.0, 1.2, .1, TRIM, bev=.02)
    p.box(0, .15, .08, 1.96, 1.16, 1.52, W, bev=.05)
    p.box(0, .15, 1.57, 2.0, 1.2, .11, TRIM, bev=.035)
    for x in (-.73, .73):
        p.box(x, -.435, .18, .4, .035, 1.3, PANEL, bev=.012, seg=1)
    for s in (-1, 1):
        for y in (-.14, .44):
            p.box(s * .985, y, .18, .025, .5, 1.3, PANEL, bev=.008, seg=1)
    for x in (-.6, .1):
        p.box(x, .2, 1.68, .55, .6, .08, STEEL, bev=.025)
        p.ring(x, .2, 1.765, .18, .02, TRIM, n=20, m=6)
        for a in range(3):
            p.box(x, .2, 1.758, .32, .05, .012, STEEL2, bev=0, rot=(0, 0, a * 1.047))
    # door porch
    p.box(0, -.53, 0, 1.0, .24, 1.45, TRIM, bev=.035)
    p.box(0, -.655, .06, .82, .05, 1.3, PANEL, bev=.03)
    p.box(0, -.682, .14, .66, .015, .5, W, bev=.006, seg=1)
    p.cyl(0, -.682, .82, .17, .025, STEEL2, rot=FRONT, n=24); p.cyl(0, -.692, .85, .13, .02, GLASS, rot=FRONT, n=24, bev=.004)
    p.tube([(-.3, -.675, .62), (-.3, -.73, .64), (-.3, -.73, .9), (-.3, -.675, .92)], .025, DARK)
    for z in (.25, 1.1):
        p.box(.39, -.69, z, .09, .03, .1, STEEL2, bev=.008)
    # sign with a snowflake
    p.box(0, -.56, 1.46, .5, .2, .22, TEAL, bev=.04)
    for a in range(3):
        p.box(0, -.668, 1.56, .15, .012, .022, WHITE, bev=0, rot=(0, a * 1.047 + PI / 2, 0))
    p.ball(.17, -.665, 1.57, .025, GREEN, glow=True, n=10)
    return p


def fridge2():
    p = P()
    RC = 0x8FD3C4
    feet(p, .58, .52)
    p.box(0, .02, .06, .6, .5, .8, RC, bev=.07)
    p.box(0, -.245, .1, .55, .05, .5, RC, bev=.03)
    p.box(0, -.245, .62, .55, .05, .21, RC, bev=.03)
    for z0, z1 in ((.38, .55), (.66, .78)):
        p.tube([(-.2, -.265, z0), (-.2, -.3, z0 + .025), (-.2, -.3, z1 - .025), (-.2, -.265, z1)], .017, STEEL)
    p.box(.06, -.272, .71, .16, .008, .045, CREAM, bev=.003)
    p.ball(.12, -.272, .46, .04, RED, sc=(1, .3, 1), n=12); p.ball(.02, -.272, .3, .035, YELLOW, sc=(1, .3, 1), n=12)
    p.box(.16, -.272, .25, .11, .008, .13, PLATE, bev=.003, rot=(0, .15, 0))
    # a basket of lemons on top
    p.lathe(-.08, .02, .855, [(0, 0), (.12, 0), (.16, .07), (.145, .075), (.11, .025), (0, .025)], WOOD, n=18)
    for x, y, z in ((-.13, .0, .915), (-.04, -.02, .915), (-.08, .07, .915), (-.08, .02, .955)):
        p.ball(x, y, z, .05, YELLOW, sc=(1.15, 1, 1), n=10)
    return p


def stove():
    """Street stand griddle: a little cart with a flat top."""
    p = P()
    for s in (-1, 1):
        for y in (-.29, .27):
            p.cyl(s * .52, y, .075, .11, .07, DARK, rot=SIDE, n=18, bev=.02)
            p.cyl(s * .562, y, .1, .045, .02, STEEL, rot=SIDE, n=12, bev=.004)
    p.box(0, 0, .17, 1.2, .72, .6, RED, bev=.06)
    p.box(0, 0, .75, 1.28, .78, .08, STEEL, bev=.025)
    p.box(-.04, -.01, .815, 1.04, .62, .05, DARK, bev=.015)
    p.box(-.04, .31, .84, 1.08, .05, .1, STEEL2, bev=.015)
    for s in (-1, 1):
        p.box(-.04 + s * .54, -.01, .84, .045, .66, .055, STEEL2, bev=.012)
    for x in (-.28, .28):
        door(p, x, -.365, .25, .5, .34, CREAM, DARK)
    knobs(p, -.04, -.375, .68, 4, .22, YELLOW)
    for x, y in ((-.42, -.15), (-.2, -.17), (-.4, .1)):
        patty(p, x, y, .862)
    for y in (-.14, .0, .14):
        p.tube([(-.04, y, .892), (.24, y, .892)], .034, 0xC9603A, m=10)
        for x in (-.04, .24):
            p.ball(x, y, .892, .034, 0xC9603A, n=10)
    rnd = random.Random(8)
    for i in range(14):
        p.ball(.36 + rnd.uniform(-.06, .06), rnd.uniform(-.16, .16), .878, .028, rnd.choice((0xFFE08A, 0xF6E3B4, GREEN)), sc=(1.4, .8, .7), rot=(0, 0, rnd.uniform(0, 3)), n=8)
    for y, c in ((.2, RED), (.06, YELLOW)):
        p.cyl(.57, y, .83, .04, .13, c, n=12); p.cyl(.57, y, .96, .03, .05, c, r2=.006, n=10, bev=0)
    p.tube([(-.64, -.28, .72), (-.66, -.24, .72), (-.66, .24, .72), (-.64, .28, .72)], .022, BRASS)
    return p


def stove_hood():
    p = P()
    p.box(0, 0, 1.7, 1.4, .8, .09, RED, bev=.025)
    canopy(p, 1.78, 1.36, .77, .3, .5, .4, .19, STEEL)
    # chimney stays near the back
    p.box(0, .19, 2.0, .36, .34, .42, STEEL, bev=.025)
    p.box(0, .19, 2.4, .42, .4, .06, RED, bev=.018)
    p.box(0, .185, 2.06, .4, .39, .04, STEEL2, bev=.012)
    p.box(0, -.405, 1.715, .5, .02, .06, CREAM, bev=.006)
    for i, x in enumerate((-.14, 0, .14)):
        p.ball(x, -.418, 1.745, .018, (RED, YELLOW, GREEN)[i], n=8)
    for x in (-.45, .45):
        p.cyl(x, -.05, 1.675, .09, .03, STEEL2, n=16); p.cyl(x, -.05, 1.665, .065, .015, 0xFFF0B8, glow=True, n=16, bev=.003)
    return p


MODELS = {'grill': grill, 'fryer': fryer, 'drinks': drinks, 'oven': oven, 'pasta': pasta, 'plancha': plancha, 'range': rangecooker,
          'winefridge': winefridge, 'wok': wok, 'bamboo': bamboo, 'kgrill': kgrill, 'tandoor': tandoor, 'stockpot': stockpot,
          'rotisserie': rotisserie, 'noodle': noodle, 'steamer': steamer, 'bar': bar, 'taps': taps, 'till': till, 'walkin': walkin,
          'fridge2': fridge2, 'stove': stove, 'stove_hood': stove_hood}
