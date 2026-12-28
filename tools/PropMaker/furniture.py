"""Furniture and patio decor. Footprints and heights match FurnitureView.cs and Catalog.cs. Front = -Y (+z in Unity).
Frames are the exception to "origin on the floor": their origin is the middle of the BACK, to hang on a wall."""
import math, random
from kit import *

FOLDER, SCALE, ICONS, LIMIT = 'Furniture', 1.0, None, 6000

PI = math.pi
FRONT, SIDE = (PI / 2, 0, 0), (0, PI / 2, 0)
TINT = 0xF4EFE6                  # near white: the game multiplies the player's colour
TINTWOOD = 0xF1DFC0
POLE, WARM, PINK, SKY, LILAC = 0x6E5248, 0xFFD27A, 0xF79AB5, 0x8FD0F0, 0xC3A6EE
NAVY = 0x3D5A80
FLOWERS = (RED, YELLOW, PINK, WHITE, ORANGE, LILAC)


# ---- shared bits ----------------------------------------------------------------------------------------------------
def disc(p, x, y, z, r, h, c, n=None, **k):
    p.cyl(x, y, z, r, h, c, n=n, bev=min(.012, h * .4), **k)


def glass(p, x, y, z, drink=None):
    p.cyl(x, y, z, .032, .008, 0xCDEBF2, n=14, bev=.002)
    p.cyl(x, y, z + .008, .008, .055, 0xCDEBF2, n=8, bev=0)
    p.lathe(x, y, z + .06, [(0, 0), (.028, .008), (.042, .045), (.038, .085), (.032, .085), (.034, .048), (0, .048)], 0xCDEBF2, n=14)
    if drink:
        p.cyl(x, y, z + .105, .035, .012, drink, n=14, bev=0)


def flower(p, x, y, z, c, r=.04, centre=YELLOW):
    for a in range(5):
        t = a * 2 * PI / 5
        p.ball(x + r * .75 * math.cos(t), y + r * .75 * math.sin(t), z, r * .62, c, sc=(1, 1, .5), n=6)
    p.ball(x, y, z + r * .25, r * .45, centre if c != centre else ORANGE, n=6)


def vase(p, x, y, z, c=TEAL):
    p.lathe(x, y, z, [(0, 0), (.035, 0), (.055, .04), (.045, .085), (.025, .11), (.032, .125), (0, .12)], c, n=16)
    for dx, dy, dz, f in ((0, 0, .21, RED), (.05, .01, .18, YELLOW), (-.045, -.01, .17, PINK)):
        p.tube([(x, y, z + .1), (x + dx, y + dy, z + dz)], .006, GREEN, m=5)
        flower(p, x + dx, y + dy, z + dz, f, .032)


# ---- tables and seats -----------------------------------------------------------------------------------------------
def booth():
    p = P()
    for s in (-1, 1):                              # s = -1 front bench, +1 back bench; backs to the outside
        p.box(0, s * .57, 0, 1.92, .32, .07, CHOC, bev=.02)
        p.box(0, s * .57, .06, 1.9, .34, .23, WOOD2, bev=.03)
        p.box(0, s * .555, .27, 1.84, .33, .13, TINT, bev=.045, tint=True)          # seat top 0.40, as high as every chair: people sit at one height
        p.box(0, s * .71, .06, 1.9, .08, .74, WOOD2, bev=.03)
        for i in range(4):                                                          # padded back rolls
            p.box(-.69 + i * .46, s * .655, .42, .44, .09, .36, TINT, bev=.042, seg=1, tint=True)
        p.box(0, s * .69, .78, 1.96, .12, .07, WOOD3, bev=.03)
        for x in (-.94, .94):                                                       # end posts
            p.box(x, s * .575, .06, .1, .35, .5, WOOD, bev=.035, seg=1)
            p.ball(x, s * .71, .87, .045, BRASS, n=8)
        for i in range(5):                                                          # panelling on the outside
            p.box(-.74 + i * .37, s * .752 - s * .006, .14, .3, .014, .58, WOOD, bev=0)
    # the table between them, top at 0.78
    for x in (-.55, .55):
        p.box(x, 0, 0, .14, .42, .05, CHOC, bev=.018)
        p.cyl(x, 0, .04, .045, .68, WOOD2, n=14)
    p.box(0, 0, .70, 1.66, .50, .03, WOOD2, bev=.008)
    p.box(0, 0, .725, 1.72, .56, .055, WOOD3, bev=.022)
    p.box(0, 0, .776, .5, .565, .008, RED, bev=.002)
    vase(p, 0, .05, .783)
    for x, c in ((-.14, RED), (.14, WHITE)):
        p.cyl(x, -.12, .783, .03, .08, c, n=12); p.ball(x, -.12, .865, .022, STEEL, n=8)
    for x in (-.56, .56):
        for y in (-.13, .13):
            disc(p, x, y, .778, .105, .016, PLATE, n=16)
            p.box(x + .15, y, .779, .03, .13, .008, STEEL, bev=.002)
    return p


def table_square():
    p = P()
    disc(p, 0, 0, 0, .34, .05, CHOC, n=28)
    p.lathe(0, 0, .04, [(.16, 0), (.08, .08), (.06, .3), (.08, .55), (.16, .66)], WOOD2, n=20)
    p.box(0, 0, .69, .9, .9, .045, WOOD2, bev=.015)
    p.box(0, 0, .725, 1.04, 1.04, .065, TINTWOOD, bev=.028, tint=True)          # top 0.79
    p.box(0, 0, .788, .34, .34, .008, CREAM, bev=.002, rot=(0, 0, PI / 4))
    vase(p, 0, 0, .795)
    for x, c in ((-.13, RED), (.13, YELLOW)):
        p.cyl(x, -.1, .79, .028, .075, c, n=12); p.cyl(x, -.1, .862, .02, .025, STEEL, n=10, bev=.006)
    return p


IRON = 0x35404A


def bend(pts, k=4):
    """Rounds a line of points off: k short pieces between every two."""
    q = [Vector(a) for a in [pts[0]] + list(pts) + [pts[-1]]]; out = []
    for i in range(1, len(q) - 2):
        a, b, c, d = q[i - 1:i + 3]
        for j in range(k):
            t = j / k; out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out + [tuple(q[-1])]


def bistro_table():
    """A small Paris cafe table: white marble with a brass rim on one slim iron leg with three curled feet. Top 0.80."""
    p = P()
    for i in range(3):
        a = PI / 2 + i * 2 * PI / 3; u = lambda r, z: (r * math.cos(a), r * math.sin(a), z)
        p.tube(bend([u(.02, .34), u(.1, .3), u(.18, .17), u(.27, .05), u(.35, .035), u(.385, .075), u(.36, .105)], 3), .026, IRON, r2=.016)
        p.ball(*u(.31, .03), .03, IRON, n=8)
    p.cyl(0, 0, .16, .034, .58, IRON, n=14); p.ring(0, 0, .36, .04, .018, BRASS, n=16, m=6); p.ring(0, 0, .62, .036, .014, BRASS, n=16, m=6)
    p.cyl(0, 0, .70, .05, .06, IRON, r2=.2, n=20)
    p.cyl(0, 0, .752, .5, .044, 0xF7F6F2, n=40, bev=.012); p.ring(0, 0, .772, .5, .021, BRASS, n=40, m=8)
    for pts in ([(-.34, .2), (-.12, .1), (.04, .16), (.3, .02)], [(-.2, -.33), (-.06, -.18), (.16, -.22), (.3, -.3)], [(-.12, .1), (-.16, -.08), (-.3, -.12)]):   # marble veins
        p.tube(bend([(x, y, .7945) for x, y in pts]), .004, 0xC9CDD4, m=5)
    # an espresso, a sugar pot and one flower
    p.cyl(.02, -.2, .796, .07, .01, PLATE, n=18, bev=.003); p.lathe(.02, -.2, .806, [(0, 0), (.025, 0), (.04, .045), (.033, .045), (0, .036)], PLATE, n=14); p.cyl(.02, -.2, .838, .031, .006, 0x5A3222, n=12, bev=0)
    p.cyl(-.13, .06, .796, .036, .06, 0xE2574C, n=14); p.ball(-.13, .06, .864, .014, BRASS, n=8)
    p.lathe(.07, .1, .796, [(0, 0), (.03, 0), (.036, .05), (.016, .1), (.02, .125), (0, .12)], 0x3FA796, n=14)
    p.tube([(.07, .1, .9), (.08, .1, 1.0)], .006, GREEN, m=5); flower(p, .08, .1, 1.0, YELLOW, .04, ORANGE)
    return p


def bistro_chair():
    """Bent iron chair with a round woven seat and a heart-round back. Seat 0.40 like the other chairs; the weave takes the colour choice."""
    p = P()
    for x, y in ((-.19, -.17), (.19, -.17)): p.tube([(x * .85, y * .85, .37), (x, y, .18), (x * 1.12, y * 1.12, .0)], .019, IRON)
    side = [(.235, .26, 0), (.2, .2, .2), (.19, .19, .4), (.2, .235, .62), (.185, .27, .8), (.11, .292, .9)]
    p.tube(bend(side + [(0, .3, .935)] + [(-x, y, z) for x, y, z in reversed(side)], 3), .021, IRON)
    p.ring(0, 0, .2, .262, .013, IRON, n=28, m=6)
    p.cyl(0, 0, .355, .245, .045, TINT, n=30, bev=.018, tint=True); p.ring(0, 0, .37, .245, .02, IRON, n=30, m=8)
    for r in (.07, .13, .19): p.ring(0, 0, .3985, r, .006, 0xD9C6A0, n=26, m=5)
    # the woven back sits inside the iron bow
    back = [(-.165, .0), (.165, 0), (.172, .15), (.15, .27), (.08, .35), (0, .372), (-.08, .35), (-.15, .27), (-.172, .15)]
    p.prism(0, .255, .36, back, .03, TINT, bev=.01, rot=(PI / 2 - .2, 0, 0), tint=True); p.parts[-1].location = (0, .222, .545)
    for z in (.62, .7, .78): p.box(0, .222 + (z - .545) * .2 - .02, z, .29, .012, .014, 0xD9C6A0, bev=0, rot=(-.2, 0, 0))
    p.tube([(-.19, .205, .535), (0, .215, .53), (.19, .205, .535)], .015, IRON)
    return p


def picnic_table():
    p = P()
    for s in (-1, 1):
        x = s * .42
        for t in (-1, 1):
            p.tube([(x, t * .48, .012), (x, t * .22, .73)], .045, WOOD2, m=8)
        p.box(x, 0, .30, .08, .76, .07, WOOD2, bev=.02)
        p.box(x, 0, .67, .09, .98, .06, WOOD2, bev=.02)
    p.box(0, 0, .31, .84, .07, .05, WOOD2, bev=.015)
    for i in range(5):                                                          # planks, top 0.79
        p.box(0, -.48 + i * .24, .725, 1.2, .225, .065, TINTWOOD, bev=.022, tint=True)
    for x in (-.45, .45):
        for i in range(5):
            p.cyl(x, -.48 + i * .24, .788, .014, .006, CHOC, n=8, bev=0)
    # a checked runner and a jug of lemonade
    for i in range(6):
        for j in range(2):
            p.box(-.075 + j * .15, -.5 + i * .2, .789 + .0, .148, .198, .008, RED if (i + j) % 2 else CREAM, bev=0)
    p.lathe(0, .02, .797, [(0, 0), (.07, 0), (.085, .05), (.065, .17), (.072, .2), (.062, .2), (.055, .17), (0, .17)], 0xFFE27A, n=18)
    p.tube([(.07, .02, .84), (.125, .02, .87), (.12, .02, .95), (.066, .02, .965)], .014, CREAM)
    p.cyl(0, .02, .965, .058, .012, YELLOW, n=16, bev=0)
    for y in (-.25, .28):
        p.cyl(.05, y, .797, .042, .09, TEAL, r2=.052, n=14)
    return p


def bench():
    p = P()
    for x in (-.66, .66):                                                       # cast side frames
        p.box(x, -.17, 0, .08, .08, .40, NAVY, bev=.025)
        p.box(x, .15, 0, .08, .08, .5, NAVY, bev=.025)
        p.tube([(x, .16, .45), (x, .215, .9)], .035, NAVY)
        p.box(x, -.01, .29, .075, .42, .06, NAVY, bev=.02)
        p.tube([(x, -.18, .4), (x, -.2, .6), (x, -.12, .65), (x, .17, .62)], .03, NAVY)
        p.ball(x, .216, .92, .045, BRASS, n=12)
    for i in range(3):                                                          # seat slats, top 0.40, front edge at 0.17 so that knees bend over it
        p.box(0, -.113 + i * .125, .34, 1.46, .113, .06, TINTWOOD, bev=.022, tint=True)
    for i, (z, y) in enumerate(((.57, .165), (.72, .185))):
        p.box(0, y, z, 1.46, .05, .12, TINTWOOD, bev=.022, rot=(-.13, 0, 0), tint=True)
    return p


def fine_table():
    p = P()
    n, rows = 48, ((.43, .785), (.445, .765), (.425, .70), (.41, .5), (.43, .3), (.445, .045))
    waves = (0, 0, .006, .022, .036, .05)
    v, f, k = [], [], len(rows)
    for i in range(n):
        a = 2 * PI * i / n
        for (r, z), w in zip(rows, waves):
            q = r + w * math.cos(a * 8) - w * .4
            v.append((q * math.cos(a), q * math.sin(a), z))
    for i in range(n):
        for j in range(k - 1):
            a, b = i * k + j, ((i + 1) % n) * k + j
            f.append((a, b, b + 1, a + 1))
    f.append(tuple(i * k for i in range(n)))
    p._add(v, f, (0, 0, 0), (0, 0, 0), 0xFAF6EC, False, False)
    disc(p, 0, 0, 0, .3, .04, CHOC, n=20)
    p.box(0, 0, .784, .2, .84, .006, 0x9C2F3F, bev=.002)
    # candle
    disc(p, 0, .06, .788, .055, .018, BRASS, n=16)
    p.cyl(0, .06, .8, .016, .05, BRASS, n=10)
    p.cyl(0, .06, .848, .026, .012, BRASS, n=12, bev=.003)
    p.cyl(0, .06, .858, .019, .11, CREAM, n=12)
    p.lathe(0, .06, .968, [(0, 0), (.018, .012), (.02, .03), (.01, .052), (0, .07)], 0xFFB53A, n=10, glow=True)
    for s in (-1, 1):
        x = s * .24
        disc(p, x, -.03, .788, .12, .015, PLATE, n=24)
        p.ring(x, -.03, .803, .085, .006, BRASS, n=24, m=5)
        p.prism(x, -.03, .803, [(-.045, -.04), (.045, -.04), (0, .055)], .018, 0x9C2F3F, rot=(0, 0, -s * PI / 2))
        p.box(x, -.175, .787, .15, .022, .008, STEEL, bev=.003)
        glass(p, s * .17, .17, .786, 0x9C2F3F)
    vase(p, 0, -.2, .79, PLATE)
    return p


def ramen_counter():
    """Counter part only, in the back half: top surface 0.86, stools stand at y = -0.25."""
    p = P()
    p.box(0, .29, 0, 1.9, .24, .1, CHOC, bev=.02)                              # the front stands back: room for feet
    p.box(0, .29, .08, 1.9, .24, .73, WOOD2, bev=.025)
    for i in range(13):
        p.box(-.87 + i * .145, .165, .15, .1, .03, .58, WOOD if i % 2 else 0xD59A62, bev=.012, seg=1)
    p.box(0, .155, .73, 1.92, .03, .07, RED, bev=.01)
    p.tube([(-.93, .06, .17), (.93, .06, .17)], .02, BRASS)
    for x in (-.8, 0, .8):
        p.tube([(x, .17, .17), (x, .06, .17)], .014, BRASS)
    p.box(0, .22, .80, 1.96, .4, .06, TINTWOOD, bev=.022, tint=True)
    for x in (-.65, 0, .65):                                                    # a setting at each stool
        p.box(x, .11, .858, .26, .14, .008, NAVY, bev=.002)
        for d in (0, .025):
            p.tube([(x - .1, .08 + d, .872), (x + .1, .085 + d, .872)], .006, CHOC, m=5)
    for x in (-.33, .33):                                                       # condiments along the back
        p.box(x, .33, .858, .24, .12, .018, CHOC, bev=.005)
        p.lathe(x - .06, .33, .875, [(0, 0), (.035, 0), (.038, .07), (.015, .1), (.015, .12), (0, .12)], 0x5A3222, n=12)
        p.ball(x - .06, .33, 1.0, .018, RED, n=8)
        p.cyl(x + .05, .33, .875, .035, .08, TEAL, n=12)
        for k in (-1, 0, 1):
            p.tube([(x + .05, .33, .93), (x + .05 + k * .025, .33 + .01 * k, 1.03)], .006, WOOD3, m=5)
    for x in (-.86, .86):
        p.lathe(x, .27, .858, [(0, 0), (.04, 0), (.085, .05), (.095, .09), (.082, .09), (.075, .07), (0, .07)], RED, n=18)
        p.ring(x, .27, .945, .088, .007, CREAM, n=18, m=5)
    return p


# ---- patio decor ----------------------------------------------------------------------------------------------------
def floor_lamp():
    p = P()
    disc(p, 0, 0, 0, .2, .05, CHOC, n=24)
    p.lathe(0, 0, .04, [(.14, 0), (.05, .05), (.028, .12)], BRASS, n=16)
    p.cyl(0, 0, .12, .022, 1.49, BRASS, n=10)
    p.ball(0, 0, .5, .05, TEAL, sc=(1, 1, 1.4), n=12)
    p.lathe(0, 0, 1.22, [(.24, 0), (.14, .34)], 0xFFE2A0, n=28, glow=True)
    p.lathe(0, 0, 1.56, [(.14, 0), (.11, .025), (0, .035)], TEAL, n=28)
    p.ring(0, 0, 1.22, .24, .018, TEAL, n=28, m=6); p.ring(0, 0, 1.56, .14, .014, TEAL, n=24, m=6)
    p.ball(0, 0, 1.63, .03, BRASS, n=10)
    p.tube([(.13, -.05, 1.23), (.13, -.06, 1.05)], .005, CHOC, m=5); p.ball(.13, -.06, 1.04, .02, BRASS, n=8)
    return p


def flat(p, y, outline, c, t=.006):
    """A painted shape on an upright surface whose front is at y. outline = [(x, z), ...]."""
    p.prism(0, y + t / 2, -t / 2, outline, t, c, bev=0, rot=FRONT)


def circle(x, z, r, n=20, a0=0, a1=2 * PI, rz=None):
    rz = r if rz is None else rz
    full = a1 - a0 >= 2 * PI - .001
    return [(x + r * math.cos(a0 + (a1 - a0) * i / (n if full else n - 1)), z + rz * math.sin(a0 + (a1 - a0) * i / (n if full else n - 1))) for i in range(n)]


def rect(x0, z0, x1, z1):
    return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]


def paint_sunset(p):
    flat(p, -.026, rect(-.3, -.06, .3, .22), 0xF7A45C)
    flat(p, -.027, rect(-.3, .11, .3, .22), 0xF27E77)
    flat(p, -.029, circle(.02, -.04, .11, 16, 0, PI), YELLOW)
    flat(p, -.030, rect(-.3, -.22, .3, -.04), 0x3F88B5)
    for x, z, w in ((0, -.075, .2), (.02, -.11, .14), (-.01, -.145, .09)):
        flat(p, -.032, rect(x - w / 2, z, x + w / 2, z + .012), 0xFFE9A8)
    flat(p, -.034, circle(-.3, -.22, .22, 10, 0, PI / 2, .13), 0x2F6B5E)
    for x, z in ((-.15, .1), (-.07, .14)):
        flat(p, -.034, [(x - .04, z), (x, z - .018), (x + .04, z), (x, z - .006)], NAVY)


def paint_bowl(p):
    flat(p, -.026, rect(-.3, -.22, .3, .22), 0x3FA796)
    flat(p, -.028, rect(-.3, -.22, .3, -.11), 0xE0B27A)
    flat(p, -.030, circle(0, .0, .19, 16, PI, 2 * PI, .13), RED)
    flat(p, -.032, circle(0, .0, .19, 20, rz=.04), CREAM)
    flat(p, -.034, circle(0, .004, .165, 20, rz=.03), 0xF2B86B)
    flat(p, -.036, circle(-.06, .028, .055, 14, rz=.042), WHITE)
    flat(p, -.038, circle(-.06, .028, .022, 10), ORANGE)
    flat(p, -.036, circle(.07, .025, .05, 14, rz=.04), PINK)
    flat(p, -.036, rect(-.01, .01, .03, .06), GREEN)
    flat(p, -.032, rect(-.05, -.15, .05, -.125), CREAM)
    for x in (-.07, .02, .11):
        p.tube([(x, -.033, .07), (x + .025, -.033, .1), (x - .01, -.033, .14), (x + .015, -.033, .18)], .007, CREAM, m=5)
    p.tube([(.05, -.034, .02), (.24, -.034, .16)], .008, CHOC, m=5); p.tube([(.09, -.034, .01), (.27, -.034, .13)], .008, CHOC, m=5)


def paint_hills(p):
    flat(p, -.026, rect(-.3, -.22, .3, .22), 0xA9DDF2)
    flat(p, -.028, circle(.17, .12, .055), YELLOW)
    for x, z, r in ((-.17, .11, .045), (-.11, .13, .055), (-.05, .11, .04)):
        flat(p, -.028 - r * .02, circle(x, z, r, 14), WHITE)
    flat(p, -.030, [(-.3, -.1), (-.08, .09), (.12, -.1)], 0x7A8FC0)
    flat(p, -.031, [(-.14, .04), (-.08, .09), (-.01, .025), (-.05, .045), (-.08, .025), (-.11, .045)], WHITE)
    flat(p, -.033, [(-.02, -.22), (.3, -.22), (.3, .0), (.2, .02), (.08, -.07)], LEAF)
    flat(p, -.035, [(-.3, -.22), (.18, -.22), (.02, -.11), (-.13, -.07), (-.3, -.11)], GREEN)
    flat(p, -.037, rect(.12, -.12, .2, -.06), CREAM)
    flat(p, -.039, [(.11, -.06), (.21, -.06), (.16, -.02)], RED)
    flat(p, -.039, rect(.145, -.12, .175, -.085), WOOD2)


def paint_flowers(p):
    flat(p, -.026, rect(-.3, -.22, .3, .22), 0xFBD9C4)
    flat(p, -.028, rect(-.3, -.22, .3, -.12), 0x8E6FB5)
    for x, z in ((-.13, .08), (.01, .13), (.13, .06)):
        p.tube([(0, -.03, -.09), (x, -.03, z)], .008, 0x3E7A46, m=5)
    for x, z, a in ((-.11, .0, .5), (.1, -.01, -.5)):
        flat(p, -.031, [(x - .07, z), (x, z - .03), (x + .07, z), (x, z + .03)], LEAF)
    flat(p, -.034, [(-.07, -.17), (.07, -.17), (.1, -.09), (.06, -.04), (-.06, -.04), (-.1, -.09)], NAVY)
    flat(p, -.036, rect(-.09, -.11, .09, -.09), CREAM)
    for (x, z, c, m) in ((-.13, .08, RED, YELLOW), (.01, .13, YELLOW, ORANGE), (.13, .06, WHITE, YELLOW)):
        for a in range(5):
            flat(p, -.036 - a * .001, circle(x + .042 * math.cos(a * 1.257 + .3), z + .042 * math.sin(a * 1.257 + .3), .035, 12), c)
        flat(p, -.043, circle(x, z, .028, 12), m)


def framed(p, paint, wood):
    """A 0.70 x 0.55 picture, back face on y = 0, middle of the picture on z = 0."""
    p.box(0, -.0125, -.245, .62, .025, .49, CREAM, bev=0)
    paint(p)
    for s in (-1, 1):
        p.box(0, -.03, s * .2475 - .0275, .70, .06, .055, wood, bev=.018)
        p.box(s * .3225, -.03, -.248, .055, .06, .496, wood, bev=.018)
    return p


def frame_a():
    return framed(P(), paint_sunset, WOOD2)


def frame_b():
    return framed(P(), paint_bowl, BRASS)


def frame_c():
    return framed(P(), paint_hills, CREAM)


def frame_d():
    return framed(P(), paint_flowers, TEAL)


def wall_art():
    """A big painting on an easel."""
    p = P()
    for s in (-1, 1):
        p.tube([(s * .4, -.16, .02), (s * .19, .06, 1.42)], .03, WOOD, m=8)
    p.tube([(0, .22, .02), (0, .07, 1.3)], .03, WOOD2, m=8)
    p.tube([(-.21, .055, 1.33), (.21, .055, 1.33)], .025, WOOD2)
    p.box(0, -.09, .48, .9, .1, .05, WOOD, bev=.018)
    return p.join(framed(P(), paint_sunset, BRASS), y=-.052, z=.862, sc=1.22)


def awning():
    p = P()
    for s in (-1, 1):
        x = s * .95
        disc(p, x, .17, 0, .05, .09, NAVY, n=16)
        p.cyl(x, .17, .07, .035, 2.0, NAVY, n=12)
        p.tube([(x, .17, 1.72), (x, -.12, 2.02)], .018, NAVY)
        p.ball(x, .17, 2.19, .045, BRASS, n=12)
    p.tube([(-.97, .2, 2.13), (.97, .2, 2.13)], .03, NAVY)
    for i in range(8):
        x = -.875 + i * .25
        c = CREAM if i % 2 else RED
        p.box(x, -.01, 2.055, .25, .47, .045, c, bev=.014, rot=(.26, 0, 0), seg=1)
        p.box(x, -.235, 1.93, .25, .03, .07, c, bev=.006, seg=1)
        p.cyl(x, -.235, 1.805, .125, .03, c, rot=FRONT, n=20, bev=.008)
    return p


def patio_heater():
    p = P()
    disc(p, 0, 0, 0, .23, .05, DARK, n=28)
    p.lathe(0, 0, .04, [(.2, 0), (.205, .08), (.19, .5), (.14, .58), (.05, .6)], STEEL, n=28)
    p.box(0, -.197, .18, .16, .03, .26, STEEL2, bev=.012)
    knob = (0, -.215, .36)
    p.cyl(knob[0], knob[1], knob[2], .028, .03, RED, rot=FRONT, n=12)
    p.cyl(0, 0, .6, .038, 1.05, STEEL2, n=14)
    disc(p, 0, 0, 1.62, .12, .06, STEEL, n=20)
    p.cyl(0, 0, 1.68, .085, .22, 0xFF8A2B, n=16, glow=True, bev=0)
    for a in range(8):
        t = a * PI / 4
        p.cyl(.11 * math.cos(t), .11 * math.sin(t), 1.66, .009, .27, DARK, n=6, bev=0)
    p.ring(0, 0, 1.8, .11, .009, DARK, n=20, m=5)
    p.lathe(0, 0, 1.9, [(0, .03), (.12, .03), (.25, .0), (.255, .012), (.13, .07), (0, .095)], RED, n=28)
    p.ball(0, 0, 2.01, .03, BRASS, n=10)
    return p


def neon_sign():
    p = P()
    p.box(0, 0, 0, .6, .36, .07, CHOC, bev=.03)
    for x in (-.24, .24):
        p.cyl(x, .02, .06, .03, 1.15, DARK, n=12)
    p.box(0, .02, 1.14, .96, .08, .66, NAVY, bev=.05)
    y = -.035
    # frame tube, a steaming cup and a heart
    fr = [(-.4, y, 1.2), (.4, y, 1.2), (.43, y, 1.23), (.43, y, 1.71), (.4, y, 1.74), (-.4, y, 1.74), (-.43, y, 1.71), (-.43, y, 1.23), (-.4, y, 1.2)]
    p.tube(fr, .016, 0xFF4FB0, m=6, glow=True)
    c = 0x45EBFF
    p.tube([(-.27, y, 1.49), (-.25, y, 1.37), (-.2, y, 1.31), (-.07, y, 1.31), (-.02, y, 1.37), (0, y, 1.49), (-.27, y, 1.49)], .022, c, glow=True)
    p.tube([(-.01, y, 1.45), (.06, y, 1.46), (.07, y, 1.39), (-.03, y, 1.37)], .018, c, glow=True)
    p.tube([(-.32, y, 1.27), (.05, y, 1.27)], .018, c, glow=True)
    for x in (-.19, -.08):
        p.tube([(x, y, 1.53), (x + .03, y, 1.58), (x - .02, y, 1.63), (x + .02, y, 1.69)], .015, 0xFFF2B0, glow=True, m=6)
    heart = []
    for i in range(25):
        t = 2 * PI * i / 24
        heart.append((.23 + .0095 * 16 * math.sin(t) ** 3, y, 1.485 + .0095 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))))
    p.tube(heart, .022, 0xFF4F7A, glow=True, close=False)
    return p


def music_speaker():
    p = P()
    disc(p, 0, 0, 0, .2, .05, CHOC, n=24)
    p.cyl(0, 0, .04, .035, .42, BRASS, n=12)
    p.box(0, .02, .45, .4, .32, .66, 0x8D5B86, bev=.07)
    p.box(0, -.142, .49, .33, .025, .58, CREAM, bev=.012)
    for z, r in ((.65, .12), (.93, .065)):
        p.cyl(0, -.16, z - .02, r, .04, BRASS, rot=FRONT, n=24)
        p.cyl(0, -.178, z - .02, r * .8, .02, DARK, rot=FRONT, n=24, bev=.006)
        p.ball(0, -.183, z, r * .32, STEEL2, sc=(1, .5, 1), n=12)
    p.ball(.12, -.156, 1.035, .016, GREEN, glow=True, n=8)
    p.tube([(-.13, .02, 1.1), (-.1, .02, 1.17), (.1, .02, 1.17), (.13, .02, 1.1)], .022, BRASS)
    for x, z, c in ((-.14, 1.24, RED), (.12, 1.32, YELLOW)):          # floating notes, joined to the handle by a wire
        p.ball(x, .02, z, .042, c, sc=(1.25, .7, 1), n=10)
        p.tube([(x + .042, .02, z), (x + .042, .02, z + .13), (x + .09, .02, z + .1)], .012, c, m=6)
        p.tube([(x * .7, .02, 1.16), (x, .02, z)], .005, BRASS, m=5)
    return p


def parasol():
    p = P()
    disc(p, 0, 0, 0, .28, .05, STONE, n=28)
    p.cyl(0, 0, .04, .05, .66, WOOD2, n=14)
    disc(p, 0, 0, .69, .34, .05, WOOD3, n=32)
    p.cyl(0, 0, .72, .026, 1.42, CREAM, n=12)
    n, k = 8, 4
    for i in range(n):
        a0, a1 = 2 * PI * i / n, 2 * PI * (i + 1) / n
        v, f = [], []
        rows = ((.04, 2.17), (.34, 2.10), (.62, 1.98), (.86, 1.80))
        for r, z in rows:
            for j in range(k):
                t = j / (k - 1)
                a = a0 + (a1 - a0) * t
                sag = math.sin(PI * t) * r * .04
                v.append((r * math.cos(a), r * math.sin(a), z + sag))
        m = len(v)
        v += [(x, y, z - .022) for x, y, z in v]
        for q in range(len(rows) - 1):
            for j in range(k - 1):
                a = q * k + j
                f += [(a, a + k, a + k + 1, a + 1), (m + a, m + a + 1, m + a + k + 1, m + a + k)]
        edge = list(range(k)) + [q * k + k - 1 for q in range(1, len(rows))] + [(len(rows) - 1) * k + j for j in range(k - 2, -1, -1)] + [q * k for q in range(len(rows) - 2, 0, -1)]
        for e in range(len(edge)):
            a, b = edge[e], edge[(e + 1) % len(edge)]
            f.append((a, b, m + b, m + a))
        tint = i % 2 == 0
        p._add(v, f, (0, 0, 0), (0, 0, 0), 0xFFE6AE if tint else WHITE, tint, False)
        am = (a0 + a1) / 2
        p.ball(.86 * math.cos(a0), .86 * math.sin(a0), 1.775, .03, BRASS, n=8)
        p.cyl(.83 * math.cos(am), .83 * math.sin(am), 1.735, .15, .075, 0xFFE6AE if tint else WHITE, r2=.17, rot=(0, 0, am), sc=(.18, 1, 1), n=14, tint=tint)
    p.ball(0, 0, 2.2, .05, BRASS, n=12)
    vase(p, .12, -.08, .74)
    p.cyl(-.14, .03, .74, .045, .1, RED, r2=.055, n=14); p.tube([(-.14, .03, .82), (-.1, .01, .93)], .009, YELLOW, m=6)
    return p


def lights(colours):
    p = P()
    for s in (-1, 1):
        x = s * .93
        p.box(x, 0, 0, .1, .4, .07, CHOC, bev=.025)
        disc(p, x, 0, .05, .08, .08, POLE, n=16)
        p.cyl(x, 0, .1, .033, 2.08, POLE, n=12)
        p.ball(x, 0, 2.21, .05, BRASS, n=12)
    wire = lambda x: 2.14 - .24 * (1 - (x / .93) ** 2)
    p.tube([(-.93 + 1.86 * i / 20, 0, wire(-.93 + 1.86 * i / 20)) for i in range(21)], .012, DARK, m=6)
    for i in range(9):
        x = -.744 + i * .186
        z = wire(x)
        p.cyl(x, 0, z - .055, .024, .055, DARK, n=10, bev=.005)
        p.lathe(x, 0, z - .165, [(0, 0), (.036, .012), (.055, .05), (.044, .085), (.022, .112), (0, .115)], colours[i % len(colours)], n=14, glow=True)
    return p


def string_lights():
    return lights((WARM, 0xFFE59A))


def string_lights_pastel():
    return lights((0xFFAFCB, 0xA9E0FF, 0xFFF0A0, 0xBDF2C4, 0xD8BCFF))


def flower_box():
    p = P()
    for x in (-.4, .4):
        p.box(x, 0, 0, .1, .4, .06, CHOC, bev=.018)
    p.box(0, 0, .05, .94, .38, .27, WOOD2, bev=.02)
    for i in range(3):
        p.box(0, -.2, .07 + i * .085, .95, .03, .075, (WOOD, 0xD59A62, WOOD)[i], bev=.012, seg=1)
    for x in (-.46, .46):
        for y in (-.19, .19):
            p.box(x, y, .03, .07, .07, .33, WOOD3, bev=.018)
    p.box(0, 0, .30, .97, .43, .05, WOOD3, bev=.018)
    p.box(0, 0, .34, .86, .32, .02, CHOC, bev=.005)
    rnd = random.Random(4)
    for i in range(11):
        x = -.37 + i * .074
        p.ball(x, rnd.uniform(-.07, .09), .39, rnd.uniform(.07, .095), rnd.choice((LEAF, GREEN, 0x6DB65B)), sc=(1, 1, .85), n=8)
    for i in range(12):
        flower(p, -.37 + i * .067, (-.08, .07, .0)[i % 3] + rnd.uniform(-.02, .02), .452 + (i % 3) * .016, (RED, YELLOW, PINK, WHITE)[i % 4], .048)
    return p


def big_planter():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.36, 0), (.40, .06), (.46, .40), (.48, .42), (.48, .49), (.43, .49), (.41, .44), (0, .44)], 0xD07A4E, n=32)
    p.ring(0, 0, .23, .432, .026, CREAM, n=32, m=6)
    p.cyl(0, 0, .43, .40, .03, CHOC, n=28, bev=0)
    p.cyl(0, 0, .45, .05, .4, WOOD2, n=10)
    rnd = random.Random(7)
    balls = [(0, 0, .98, .27), (.22, .06, .72, .21), (-.22, -.02, .74, .22), (0, -.22, .68, .2), (.02, .22, .72, .21), (.2, -.18, .6, .15), (-.2, .2, .6, .15), (-.21, -.2, .58, .15), (.2, .22, .6, .14)]
    for x, y, z, r in balls:
        p.ball(x, y, z, r, rnd.choice((LEAF, GREEN, 0x6DB65B)), sc=(1, 1, .9), n=12)
    for x, y, z, r in balls[:6]:
        for k in range(2):
            a = k * 2.1 + x * 9 + y * 5
            up = .55 + .45 * k
            flower(p, x + r * math.cos(up) * math.cos(a), y + r * math.cos(up) * math.sin(a), z + r * .9 * math.sin(up) + .012, FLOWERS[(k + int(z * 17)) % 4], .055)
    return p


# ---- rugs: 0.012 thick, patterns reach 0.014 and 0.016 ---------------------------------------------------------------
def layer(p, outline, c, top):
    p.prism(0, 0, top - .006, outline, .006, c, bev=0)


def oval(rx, ry, n=48):
    return [(rx * math.cos(2 * PI * i / n), ry * math.sin(2 * PI * i / n)) for i in range(n)]


def box2(x, y, w, h):
    return rect(x - w / 2, y - h / 2, x + w / 2, y + h / 2)


def diamond(x, y, w, h):
    return [(x - w / 2, y), (x, y - h / 2), (x + w / 2, y), (x, y + h / 2)]


def rug_oval():
    p = P()
    p.prism(0, 0, 0, oval(1.0, .7), .012, 0x3FA796, bev=0)
    layer(p, oval(.9, .61), CREAM, .0135)
    layer(p, oval(.82, .53), 0xF08A3C, .015)
    layer(p, oval(.66, .40), CREAM, .0165)
    layer(p, oval(.58, .33), 0x3FA796, .018)
    layer(p, diamond(0, 0, .72, .42), YELLOW, .0195)
    for x in (-.45, .45):
        layer(p, [(a + x, b) for a, b in oval(.055, .055, 16)], CREAM, .0195)
    return p


def rug_rect():
    p = P()
    p.prism(0, 0, 0, box2(0, 0, 1.9, 1.4), .012, 0xB9443F, bev=0)
    layer(p, box2(0, 0, 1.7, 1.2), CREAM, .0135)
    layer(p, box2(0, 0, 1.6, 1.1), NAVY, .015)
    layer(p, box2(0, 0, 1.36, .86), 0xB9443F, .0165)
    layer(p, diamond(0, 0, 1.16, .72), CREAM, .018)
    layer(p, diamond(0, 0, .86, .52), 0xE0AE4A, .0195)
    layer(p, diamond(0, 0, .46, .28), NAVY, .021)
    for x in (-.56, .56):
        for y in (-.31, .31):
            layer(p, diamond(x, y, .15, .15), YELLOW, .018)
    for s in (-1, 1):
        for i in range(17):
            p.box(s * .972, -.64 + i * .08, 0, .058, .028, .008, CREAM, bev=0)
    return p


def rug_stripes():
    p = P()
    cols = (TEAL, CREAM, 0xF4967C, YELLOW, CREAM, NAVY, CREAM, YELLOW, 0xF4967C, CREAM, TEAL)
    widths = (.23, .07, .21, .16, .07, .32, .07, .16, .21, .07, .23)
    x = -sum(widths) / 2
    for c, w in zip(cols, widths):
        p.box(x + w / 2, 0, 0, w, 1.4, .012, c, bev=0)
        x += w
    for i in range(7):
        layer(p, diamond(0, -.57 + i * .19, .18, .14), CREAM, .0145)
    for s in (-1, 1):
        for i in range(17):
            p.box(s * .93, -.64 + i * .08, 0, .07, .028, .008, CREAM, bev=0)
    return p


def rug_round():
    p = P()
    p.prism(0, 0, 0, oval(.8, .8), .012, 0x8E6FB5, bev=0)
    layer(p, oval(.72, .72), 0xFBD9C4, .0135)
    for i in range(12):
        a = i * PI / 6
        p.prism(.56 * math.cos(a), .56 * math.sin(a), .009, oval(.135, .075, 18), .006, 0xF4967C if i % 2 else 0x3FA796, bev=0, rot=(0, 0, a))
    layer(p, oval(.39, .39), YELLOW, .0165)
    layer(p, oval(.31, .31), CREAM, .018)
    for i in range(8):
        a = i * PI / 4
        p.prism(.145 * math.cos(a), .145 * math.sin(a), .0135, oval(.115, .048, 14), .006, PINK, bev=0, rot=(0, 0, a))
    layer(p, oval(.075, .075, 20), ORANGE, .021)
    return p


MODELS = {'booth': booth, 'bistro_table': bistro_table, 'bistro_chair': bistro_chair, 'table_square': table_square, 'picnic_table': picnic_table, 'bench': bench, 'fine_table': fine_table,
          'ramen_counter': ramen_counter, 'floor_lamp': floor_lamp, 'wall_art': wall_art, 'awning': awning, 'patio_heater': patio_heater,
          'neon_sign': neon_sign, 'music_speaker': music_speaker, 'parasol': parasol, 'string_lights': string_lights,
          'string_lights_pastel': string_lights_pastel, 'flower_box': flower_box, 'big_planter': big_planter,
          'rug_oval': rug_oval, 'rug_rect': rug_rect, 'rug_stripes': rug_stripes, 'rug_round': rug_round,
          'frame_a': frame_a, 'frame_b': frame_b, 'frame_c': frame_c, 'frame_d': frame_d}
