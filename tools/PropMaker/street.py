"""Street things: trees, planters, stalls, the trucks, the rival shops and the boards. Front = -Y, Blender +x = Unity -x.
Shops and trucks are built with the serving side to the front; a stand across the road is turned 180 degrees in the game."""
import math, random
from kit import *

FOLDER, SCALE, ICONS, LIMIT = 'Street', 1.0, None, 10000
PI = math.pi
TERRA, TERRA2, TRUNK, GLASS, TINTW, CHALK, SLATE, TYRE = 0xD07A4E, 0xB9603C, 0x8A5D3B, 0xBFE6F5, 0xF4EFE6, 0xF6F3E6, 0x2F4A42, 0x3B3F4A
GREENS = (0x6DB65B, 0x7FC66A, 0x5BA552)


# ---- helpers
def disc(p, x, y, zc, r, t, c, **k):
    """A flat round facing the front; zc = its middle."""
    return p.cyl(x, y, zc - t / 2, r, t, c, rot=(PI / 2, 0, 0), **k)


def awning(p, xc, y, z, w, depth, drop, n, c1, c2, tint1=False, tint2=False):
    """Striped awning with a scalloped front edge; (y, z) is its back edge."""
    ang = math.atan2(drop, depth)
    L, s = math.hypot(depth, drop), w / n
    for i in range(n):
        x = xc - w / 2 + s * (i + .5)
        c, t = (c1, tint1) if i % 2 == 0 else (c2, tint2)
        p.box(x, y - depth / 2, z - drop / 2 - .025, s + .004, L, .05, c, bev=.012, rot=(ang, 0, 0), tint=t)
        disc(p, x, y - depth, z - drop - .02, s / 2, .045, c, n=14, bev=.008, tint=t)


def wheel(p, x, y, r=.36, front=-1):
    disc(p, x, y, r, r, .26, TYRE, bev=.07, n=24)
    disc(p, x, y + front * .14, r, r * .48, .05, CREAM, n=18)
    disc(p, x, y + front * .17, r, r * .16, .04, STEEL2, n=10)


# ---- trees and green things
def _tree(balls, leaf=GREENS, seed=1, trunk_h=1.3, branch=True):
    p = P(); rnd = random.Random(seed)
    p.cyl(0, 0, 0, .15, trunk_h, TRUNK, r2=.1)
    if branch:
        p.tube([(0, 0, trunk_h * .65), (.18, 0, trunk_h * .85), (.34, 0, trunk_h + .2)], .065, TRUNK, r2=.04)
    for i, (x, y, z, r) in enumerate(balls):
        p.ball(x, y, z, r, leaf[0] if i == 0 else rnd.choice(leaf), sc=(1, 1, .88), n=22)
    return p


def tree_a():
    return _tree([(0, 0, 2.0, .78), (.5, .1, 1.75, .52), (-.5, -.05, 1.8, .55), (.1, -.45, 1.75, .5), (-.05, .4, 1.85, .5), (.15, 0, 2.55, .5)])


def tree_b():
    return _tree([(0, 0, 1.85, .7), (.3, -.1, 2.25, .5), (-.28, .1, 2.35, .48), (0, 0, 2.75, .45), (-.4, -.2, 1.7, .4), (.42, .2, 1.72, .4)],
                 (0x4E9A58, 0x5FAE62, 0x438A50), 4, 1.35, False)


def tree_c():
    return _tree([(0, 0, 1.95, .72), (.65, 0, 1.75, .55), (-.65, .05, 1.8, .55), (.3, -.35, 2.2, .5), (-.3, .25, 2.25, .5), (0, -.5, 1.7, .45)],
                 (0x93C956, 0xA6D566, 0x7DB94A), 7, 1.25)


def tree_autumn():
    p = _tree([(0, 0, 2.0, .76), (.52, .05, 1.78, .52), (-.5, -.05, 1.82, .54), (.05, -.45, 1.75, .48), (-.05, .4, 1.9, .5), (-.12, 0, 2.55, .52)],
              (0xF08A3C, 0xF4A340, 0xE0662E), 9)
    for x, y, c in ((.45, -.35, 0xF4A340), (-.5, -.2, 0xE0662E), (.2, .45, 0xF08A3C), (-.15, -.55, 0xFFC63D)):
        p.prism(x, y, .002, [(-.09, 0), (0, -.055), (.09, 0), (0, .055)], .015, c, bev=0, rot=(0, 0, x * 7))
    return p


def pine():
    p = P()
    p.cyl(0, 0, 0, .17, .6, TRUNK, r2=.13)
    for z, r, h, c in ((.45, .85, .95, 0x2F7A55), (1.05, .68, .85, 0x388A5E), (1.6, .52, .75, 0x43996A), (2.1, .35, .65, 0x4FA876)):
        p.lathe(0, 0, z, [(0, .04), (r * .8, 0), (r, .07), (r * .93, .13), (.06, h - .03), (0, h)], c, n=20)
    p.ball(0, 0, 2.77, .06, 0x6CC08A)
    return p


def _pot(p, r=.23):
    p.lathe(0, 0, 0, [(0, 0), (r * .72, 0), (r, .3), (r * 1.14, .31), (r * 1.14, .4), (r * .95, .4), (r * .92, .36), (0, .36)], TERRA)
    p.cyl(0, 0, .35, r * .9, .03, 0x6B4330, bev=0)


def bush_a():
    p = P(); _pot(p)
    for x, y, z, r, c in ((0, 0, .62, .29, GREENS[0]), (.15, -.06, .55, .18, GREENS[1]), (-.16, .02, .56, .19, GREENS[2]), (.02, .05, .8, .17, GREENS[1])):
        p.ball(x, y, z, r, c, n=18)
    return p


def bush_b():
    p = P(); _pot(p)
    p.ball(0, 0, .6, .29, LEAF, n=20); p.ball(.14, .05, .52, .18, 0x4E9A48); p.ball(-.14, -.04, .55, .19, GREENS[0])
    rnd = random.Random(5)
    for i in range(16):
        a, t = i * 2.4, .2 + (i % 5) * .27
        x, y, z = .29 * math.sin(t) * math.cos(a), .29 * math.sin(t) * math.sin(a), .6 + .29 * math.cos(t)
        c = (0xFF7A9C, 0xFFD25E, 0xFFFDF6)[i % 3]
        p.ball(x * 1.05, y * 1.05, z + .005, .05, c, sc=(1, 1, .75), n=10)
    return p


def bush_c():
    p = P(); _pot(p, .22)
    p.cyl(0, 0, .36, .05, .12, TRUNK)
    p.lathe(0, 0, .42, [(0, 0), (.2, .015), (.25, .1), (.2, .25), (.19, .24), (.15, .4), (.14, .39), (.08, .55), (0, .62)], 0x4E9A48, n=20)
    return p


def hedge_box():
    p = P(); rnd = random.Random(2)
    p.box(0, 0, 0, 1.6, .4, .3, WOOD, bev=.03)
    for z in (.1, .2):
        p.box(0, -.2, z, 1.52, .012, .012, WOOD2, bev=0)
    for x in (-.78, .78):
        p.box(x, 0, 0, .08, .43, .34, WOOD2, bev=.015)
    for i in range(8):
        p.ball(-.66 + i * .19, rnd.uniform(-.02, .05), .32, .13, GREENS[i % 3], sc=(1, 1.15, .8), n=14)
    for i in range(11):
        x = -.68 + i * .136; y = -.08 if i % 2 else .07; h = .5 + rnd.uniform(-.02, .07)
        c = (0xE2574C, 0xFFD25E, 0xFF7A9C, 0xF08A3C, 0xFFFDF6)[i % 5]
        p.tube([(x, y, .34), (x, y, h)], .012, 0x4E9A48, m=6)
        p.lathe(x, y, h - .02, [(0, 0), (.042, .025), (.052, .07), (.045, .11), (.022, .085), (0, .1)], c, n=10)
    return p


# ---- small street things
def litter_bin():
    p = P(); green, dk = 0x3F8F6A, 0x2F6E52
    p.cyl(0, 0, 0, .2, .06, dk, n=20)
    p.cyl(0, 0, .05, .2, .57, green, r2=.23, n=20)
    for i in range(10):
        a = i * PI / 5
        p.box(.215 * math.cos(a), .215 * math.sin(a), .1, .02, .07, .48, dk, bev=.008, rot=(0, .052, a))
    p.cyl(0, 0, .6, .25, .06, dk, n=20)
    p.lathe(0, 0, .72, [(.25, 0), (.22, .05), (.13, .1), (0, .12)], green, n=20)
    for a in (0, 2.1, 4.2):
        p.cyl(.17 * math.cos(a - 1.2), .17 * math.sin(a - 1.2), .65, .018, .09, dk, n=8)
    p.cyl(0, 0, .65, .15, .02, 0x233F34, bev=0)
    disc(p, 0, -.232, .42, .065, .015, CREAM)
    return p


def _bag(p, x, y, r, c, lean=0):
    p.lathe(x, y, 0, [(0, 0), (r * .8, 0), (r, r * .45), (r * .95, r * .9), (r * .6, r * 1.35), (r * .16, r * 1.6), (r * .12, r * 1.68), (0, r * 1.68)], c, n=14)
    z = r * 1.66
    p.ring(x, y, z, r * .14, .022, YELLOW)
    for s in (-1, 1):
        p.tube([(x, y, z), (x + s * r * .2, y, z + r * .22), (x + s * r * .38, y, z + r * .18)], .03, c, m=8, r2=.008)


def trash_a():
    p = P()
    _bag(p, -.14, .04, .27, 0x4A5270); _bag(p, .24, -.04, .22, 0x56607F); _bag(p, .04, -.25, .15, 0x3F8F6A)
    return p


def trash_b():
    p = P()
    p.box(-.15, .08, 0, .44, .36, .32, 0xD2A066, bev=.015)
    p.box(-.15, -.103, .0, .09, .01, .32, 0xE9CF9C, bev=0)
    p.box(-.15, -.14, .3, .42, .025, .17, 0xC08C54, bev=.006, rot=(.9, 0, 0))
    p.box(-.39, .08, .3, .025, .34, .16, 0xE0B27A, bev=.006, rot=(0, -.8, 0))
    p.box(-.15, .08, .317, .38, .3, .008, 0x8E5A35, bev=0)
    p.ball(-.2, .06, .34, .08, 0xE8E4DA, n=8); p.cyl(-.06, .1, .29, .04, .16, RED, rot=(.3, .4, 0), n=12)
    _bag(p, .27, .05, .2, 0x4A5270)
    bx, by = .02, -.32
    p.ball(bx, by, .035, .05, 0xFFF1B0, sc=(1, 1, .7), n=10)
    for a in (.2, 1.75, 3.4, 4.9):
        c, s = math.cos(a), math.sin(a)
        p.tube([(bx, by, .06), (bx + c * .08, by + s * .08, .045), (bx + c * .17, by + s * .17, .014)], .04, 0xFFD23F, m=8, r2=.012)
    return p


def lamp_pole():
    p = P(); iron = 0x454B5C
    p.cyl(0, 0, 0, .16, .12, iron); p.cyl(0, 0, .11, .1, .18, iron, r2=.07)
    p.cyl(0, 0, .25, .055, 2.55, iron, r2=.045)
    p.ring(0, 0, .55, .065, .025, iron); p.ring(0, 0, 2.55, .055, .022, iron)
    p.cyl(0, 0, 2.78, .1, .06, iron, r2=.15)
    p.cyl(0, 0, 2.83, .14, .32, 0xFFE3A8, r2=.19, n=12, glow=True)
    for i in range(4):
        a = i * PI / 2 + PI / 4
        p.tube([(.145 * math.cos(a), .145 * math.sin(a), 2.83), (.195 * math.cos(a), .195 * math.sin(a), 3.15)], .014, iron, m=6)
    p.lathe(0, 0, 3.14, [(.25, 0), (.23, .04), (.1, .12), (0, .14)], iron, n=16)
    p.ball(0, 0, 3.3, .04, BRASS)
    return p


def flag_pole():
    p = P()
    p.cyl(0, 0, 0, .15, .12, STONE); p.cyl(0, 0, .1, .04, 2.72, CREAM)
    p.ball(0, 0, 2.86, .07, BRASS)
    xs = [0, -.2, -.4, -.6, -.82]
    for i in range(4):
        x0, x1 = xs[i], xs[i + 1]
        y0, y1 = .06 * math.sin(i * 1.6), .06 * math.sin((i + 1) * 1.6)
        p.box((x0 + x1) / 2, (y0 + y1) / 2, 2.27, math.hypot(x1 - x0, y1 - y0) + .025, .035, .47, TINTW, bev=.006, rot=(0, 0, math.atan2(y1 - y0, x1 - x0)), tint=True)
    return p


def _pumpkin(p, x, y, r, c, z=0):
    zc = z + r * .72
    for i in range(8):
        a = i * PI / 4
        p.ball(x + r * .38 * math.cos(a), y + r * .38 * math.sin(a), zc, r * .66, c if i % 2 else 0xF59B3F, sc=(1, 1, 1.08), n=12)
    p.tube([(x, y, zc + r * .55), (x + .02, y, zc + r * .86), (x + .09, y, zc + r * .98)], r * .13, 0x6E8B3A, r2=r * .07)


def pumpkins():
    p = P()
    _pumpkin(p, -.2, .08, .34, 0xE8791F); _pumpkin(p, .33, .02, .27, 0xF08A2C); _pumpkin(p, .05, -.3, .2, 0xF5A52E)
    p.prism(.2, -.42, .002, [(-.1, 0), (0, -.06), (.12, 0), (0, .06)], .02, GREEN, rot=(0, 0, .5))
    return p


def hay():
    p = P(); straw, straw2 = 0xE5BC4E, 0xD2A23C
    p.box(0, 0, 0, 1.2, .7, .7, straw, bev=.09)
    for x in (-.32, .32):
        p.box(x, 0, -.002, .07, .73, .722, 0xB9553F, bev=.04)
    rnd = random.Random(8)
    for i in range(46):
        x, y = rnd.uniform(-.52, .52), rnd.uniform(-.28, .28)
        if abs(abs(x) - .32) < .13: x *= .35
        if i < 22:
            p.box(x, y, .692 + i * .0006, .17, .022, .016, rnd.choice((straw2, 0xF4D879)), bev=0, rot=(0, 0, rnd.uniform(-.5, .5)))
        else:
            p.box(x, -.352 - i * .0002, rnd.uniform(.06, .62), .17, .012, .02, rnd.choice((straw2, 0xF4D879)), bev=0, rot=(0, rnd.uniform(-.35, .35), 0))
    for i in range(4):
        p.tube([(rnd.uniform(-.55, .55), rnd.uniform(-.38, -.3), .02), (rnd.uniform(-.65, .65), rnd.uniform(-.55, -.42), .012)], .011, straw2, m=5)
    return p


# ---- market and festival
def market_stall():
    p = P()
    p.box(0, 0, .0, 1.5, .62, .84, WOOD, bev=.02)
    for i in range(5):
        p.box(-.6 + i * .3, -.31, .06, .27, .025, .72, 0xB77A45, bev=.008)
    p.box(0, 0, .83, 1.66, .74, .07, WOOD3)
    for x in (-.75, .75):
        p.cyl(x, .3, 0, .042, 2.07, WOOD2)
        p.cyl(x, -.34, .8, .03, 1.08, WOOD2)
    awning(p, 0, .42, 2.12, 1.92, 1.0, .3, 8, TINTW, WHITE, tint1=True)
    p.box(0, .43, 2.08, 1.96, .07, .08, WOOD2)
    rnd = random.Random(3)
    for k, (c, r) in enumerate(((0xE2574C, .07), (0xF08A3C, .075), (0x74B84C, .085))):
        x = -.52 + k * .52
        p.box(x, -.08, .9, .46, .44, .04, WOOD2, bev=.008)
        for s in (-1, 1):
            p.box(x, -.08 + s * .22, .9, .48, .035, .13, WOOD, bev=.008)
            p.box(x + s * .23, -.08, .9, .035, .44, .13, WOOD, bev=.008)
        for i in range(3):
            for j in range(3):
                p.ball(x - .13 + i * .13, -.2 + j * .12, 1.0 + j * .02 + rnd.uniform(0, .015), r, c, n=10)
    return p


def _speaker(p, x, y, z):
    p.box(x, y, z, .55, .45, .95, 0x454B5C, bev=.05)
    for zc, r in ((z + .3, .19), (z + .72, .11)):
        disc(p, x, y - .23, zc, r, .03, 0x6B7183, n=18); disc(p, x, y - .245, zc, r * .5, .03, 0x2E3240, n=14)


def festival_stage():
    p = P(); purple, red = 0x6E5A96, 0xC9443F
    p.box(0, 0, 0, 6.0, 3.0, .92, purple, bev=.05)
    p.box(0, 0, .9, 6.06, 3.06, .1, WOOD3, bev=.02)
    for i in range(9):
        p.box(-2.64 + i * .66, -1.5, .14, .5, .05, .62, 0x8F6AD0, bev=.02)
        disc(p, -2.64 + i * .66, -1.54, .45, .07, .03, YELLOW, n=10, glow=True)
    p.box(0, 1.4, .98, 5.9, .12, 2.4, 0x463A62)
    for i in range(23):     # curtain folds
        x = -2.75 + i * .25
        p.cyl(x, 1.3, 1.0, .14, 2.22, red if i % 2 else 0xB53A3C, n=10, bev=0)
    for x in (-2.95, 2.95):
        p.cyl(x, -1.25, .98, .08, 2.45, STEEL2); p.cyl(x, 1.25, .98, .08, 2.45, STEEL2)
    p.box(0, 1.22, 3.2, 6.1, .2, .28, 0x8F6AD0, bev=.06)
    for i in range(14):
        disc(p, -2.6 + i * .4, 1.1, 3.18, .14, .05, red, n=14)
    p.box(0, -1.25, 3.38, 6.05, .14, .14, STEEL, bev=.03)
    for i, c in enumerate((0xFFD25E, 0xFF7A9C, 0x7FE0E8, 0xFFD25E, 0xFF7A9C, 0x7FE0E8)):
        x = -2.3 + i * .92
        p.cyl(x, -1.25, 3.14, .14, .24, 0x454B5C, r2=.08, rot=(.5, 0, 0))
        p.cyl(x, -1.315, 3.13, .11, .025, c, rot=(.5, 0, 0), glow=True)
    for x in (-2.4, 2.4):
        _speaker(p, x, -.7, .98)
    # steps and a microphone
    p.box(0, -1.68, 0, 1.2, .36, .33, WOOD); p.box(0, -1.58, .32, 1.2, .18, .33, WOOD2)
    p.cyl(0, -.5, .99, .17, .04, TYRE); p.cyl(0, -.5, 1.0, .02, 1.05, STEEL)
    p.ball(0, -.5, 2.08, .08, TYRE, sc=(1, 1, 1.25))
    p.prism(0, 1.145, 2.0, [(.36 * math.cos(PI / 2 + i * PI / 5) * (1 if i % 2 == 0 else .45), .36 * math.sin(PI / 2 + i * PI / 5) * (1 if i % 2 == 0 else .45)) for i in range(10)], .05, YELLOW, rot=(PI / 2, 0, 0), glow=True)
    return p


# ---- trucks

def my_truck():
    p = P(); W = TINTW
    def body(*a, **k): k['tint'] = True; return p.box(*a, **k)
    p.box(0, -.6, .28, 3.5, 1.55, .2, 0x565C69)                        # chassis
    body(0, -.6, .45, 3.66, 1.84, .2, W)                               # floor
    body(0, .3, .6, 3.6, .14, 2.2, W, bev=.05)                         # back wall
    for x in (-1.74, 1.74):
        body(x, -.6, .6, .16, 1.86, 2.2, W, bev=.07)                   # ends
    body(0, -1.45, .6, 3.4, .12, .74, W)                               # front low
    body(0, -1.45, 2.48, 3.4, .12, .32, W)                             # header over the hatch
    p.box(0, -1.515, .46, 3.64, .05, .46, CREAM, bev=.02)              # cream lower band
    p.box(-1.83, -.6, .46, .05, 1.82, .46, CREAM, bev=.02)
    p.box(0, .375, .46, 3.64, .05, .46, CREAM, bev=.02)
    p.box(0, -1.525, .98, 3.3, .03, .07, RED, bev=.008)
    p.box(0, .22, .7, 3.2, .03, 1.95, 0xFFE3B8, bev=0)                # warm lining, flat on the back wall
    # cab (Unity -x)
    body(2.45, -.6, .45, 1.2, 1.72, .92, W, bev=.18)
    body(2.3, -.6, 1.2, .95, 1.66, .95, W, bev=.24)
    p.box(2.45, -.6, .46, 1.24, 1.76, .34, CREAM, bev=.1)
    p.box(2.765, -.6, 1.42, .06, 1.3, .55, GLASS, bev=.02, rot=(0, -.04, 0))
    for y in (-1.435, .235):
        p.box(2.3, y, 1.42, .66, .03, .52, GLASS, bev=.012)
    p.box(2.17, -1.447, 1.57, .05, .01, .3, WHITE, bev=0, rot=(0, .6, 0))
    p.box(2.55, -1.47, 1.16, .16, .05, .05, STEEL2)
    p.box(3.07, -.6, .4, .14, 1.74, .2, STEEL, bev=.05)
    p.box(-1.87, -.6, .4, .12, 1.74, .18, STEEL, bev=.04)
    for y in (-1.15, -.05):
        p.cyl(3.0, y, .72, .13, .08, 0xFFF6CF, rot=(0, PI / 2, 0), glow=True)
        p.box(-1.84, y, .95, .04, .14, .2, RED, glow=True)
    for x in (-1.15, 2.4):
        wheel(p, x, -1.46); wheel(p, x, .26, front=1)
        for y in (-1.5, .3):
            p.tube([(x + .43 * math.cos(a), y, .36 + .43 * math.sin(a)) for a in [i * PI / 8 for i in range(9)]], .055, 0x565C69)
    return p


def my_truck_counter():
    p = P()
    p.box(0, -1.57, 1.31, 3.3, .34, .06, TINTW, bev=.02, tint=True)    # serving shelf
    for x in (-1.45, 0, 1.45):
        p.box(x, -1.56, 1.17, .06, .22, .15, TINTW, bev=.015, tint=True)
    p.cyl(-1.3, -1.6, 1.36, .06, .2, RED, r2=.08); p.tube([(-1.3, -1.6, 1.5), (-1.27, -1.6, 1.74)], .012, WHITE, m=6)
    p.cyl(-1.05, -1.6, 1.36, .035, .17, RED); p.cyl(-1.05, -1.6, 1.52, .015, .06, RED, r2=.005)
    p.cyl(-.82, -1.6, 1.36, .035, .17, CREAM); p.cyl(-.82, -1.6, 1.52, .015, .06, CREAM, r2=.005)
    p.cyl(1.2, -1.6, 1.36, .14, .02, CREAM)
    p.ball(1.2, -1.6, 1.42, .12, BUN, sc=(1, 1, .5)); p.cyl(1.2, -1.6, 1.43, .13, .035, CHOC); p.ball(1.2, -1.6, 1.49, .12, BUN, sc=(1, 1, .6))
    p.box(.8, -1.6, 1.36, .18, .12, .16, RED, bev=.02)
    for i in range(5):
        p.box(.74 + i * .03, -1.6, 1.48, .024, .035, .11 + (i % 2) * .03, CHEESE, bev=.005, rot=(0, (i - 2) * .12, 0))
    return p


def my_truck_roof():
    p = P()
    p.box(0, -.6, 2.77, 3.82, 2.02, .17, TINTW, bev=.07, tint=True)    # roof panel
    awning(p, 0, -1.56, 2.82, 3.42, .76, .27, 12, TINTW, WHITE, tint1=True)
    for x in (-.65, .65):
        p.cyl(x, -1.0, 2.9, .04, .2, STEEL2)
    p.box(0, -1.0, 3.04, 1.95, .14, .56, TINTW, bev=.07, tint=True)    # sign board: a burger and two bars
    p.box(0, -1.075, 3.1, 1.75, .02, .44, CREAM, bev=.01)
    disc(p, -.52, -1.09, 3.32, .19, .02, RED)
    p.ball(-.52, -1.11, 3.37, .12, BUN, sc=(1, .35, .65))
    p.box(-.52, -1.12, 3.3, .24, .03, .04, CHOC, bev=.012); p.box(-.52, -1.12, 3.27, .26, .03, .025, GREEN, bev=.008)
    p.box(-.52, -1.11, 3.21, .22, .03, .055, BUN, bev=.02)
    p.box(.25, -1.095, 3.34, .9, .02, .09, RED, bev=.008); p.box(.18, -1.095, 3.19, .7, .02, .06, 0x8E5A35, bev=.008)
    p.cyl(1.2, -.15, 2.93, .2, .2, STEEL2); p.cyl(1.2, -.15, 3.12, .27, .07, STEEL)    # vent
    return p


def tina_truck():
    p = P(); O, O2 = 0xF08A2C, 0xD9601A
    p.box(.35, 0, .28, 2.55, 1.2, .2, 0x565C69)
    p.box(.45, 0, .42, 2.45, 1.45, 1.85, O, bev=.2)
    p.box(.45, 0, .42, 2.49, 1.49, .45, CREAM, bev=.12)
    p.box(.45, -.726, 1.14, 1.8, .05, .82, 0x5A3A2A, bev=.015)        # hatch
    p.box(.45, -.752, 1.66, 1.68, .012, .24, 0xFFE3A8, bev=0, glow=True)
    for x, c in ((-.15, RED), (.15, YELLOW), (1.05, GREEN)):
        p.cyl(x, -.77, 1.3, .06, .18, c, n=10)
    p.box(.45, -.86, 1.08, 1.98, .34, .07, WOOD)
    awning(p, .45, -.68, 2.1, 2.04, .54, .17, 8, 0x3FA796, CREAM)
    for x in (.0, .34):     # tacos on the counter
        p.lathe(x + .35, -.86, 1.15, [(0, 0), (.09, .02), (.12, .11), (.09, .1), (0, .07)], CHEESE, sc=(1, .55, 1), n=12)
        p.ball(x + .35, -.86, 1.24, .065, GREEN, sc=(1.2, .6, .6), n=10); p.ball(x + .37, -.89, 1.26, .032, RED, n=8)
    # cab
    p.box(-1.15, 0, .42, 1.05, 1.38, .85, O2, bev=.17)
    p.box(-1.02, 0, 1.1, .82, 1.32, .8, O2, bev=.22)
    p.box(-1.42, 0, 1.28, .05, 1.0, .45, GLASS)
    p.box(-1.0, -.665, 1.28, .52, .03, .45, GLASS); p.box(-1.0, .665, 1.28, .52, .03, .45, GLASS)
    p.box(-1.66, 0, .38, .12, 1.4, .18, STEEL, bev=.04)
    for y in (-.45, .45):
        p.cyl(-1.71, y, .68, .11, .07, 0xFFF6CF, rot=(0, PI / 2, 0), glow=True)
    for x in (-1.1, 1.1):
        wheel(p, x, -.69, .34); wheel(p, x, .69, .34, front=1)
    # a big taco on the roof
    p.box(.45, 0, 2.24, 1.7, .9, .07, CREAM)
    shell = [(.62 * math.cos(i * PI / 12), .5 * math.sin(i * PI / 12)) for i in range(13)]
    for y in (-.17, .17):
        p.prism(.45, y, 2.3, [(a, b) for a, b in shell], .09, CHEESE, rot=(PI / 2, 0, 0), bev=.02)
    for i in range(9):
        a = .25 + i * (PI - .5) / 8
        p.ball(.45 + .56 * math.cos(a), 0, 2.33 + .47 * math.sin(a), .12, (GREEN, RED, GREEN, CHOC)[i % 4], n=10)
    return p


# ---- the rival shops (4 x 2.6, serving side to the front)
def _base(floor, front, top, panel):
    p = P()
    p.box(0, 0, 0, 4.0, 2.6, .12, floor, bev=.025)
    p.box(0, -.95, .11, 3.6, .55, .93, front, bev=.04)
    p.box(0, -.97, 1.02, 3.76, .72, .08, top, bev=.025)
    for i in range(4):
        p.box(-1.32 + i * .88, -1.228, .28, .72, .03, .6, panel, bev=.012)
    return p


def _walls(main, trim, inside):
    p = P()
    p.box(0, 1.2, .1, 3.96, .14, 2.3, main, bev=.03)
    for x in (-1.91, 1.91):
        p.box(x, .57, .1, .14, 1.14, 2.3, main, bev=.03)
        p.box(x, -.02, .1, .2, .1, 2.3, trim, bev=.025)
    p.box(0, 1.12, .12, 3.7, .03, .9, inside, bev=0)
    p.box(0, 1.1, 1.0, 3.7, .06, .07, trim)
    return p


def _roof(c, edge, c1, c2, posts):
    p = P()
    for x in (-1.93, 1.93):
        p.cyl(x, -1.2, .1, .055, 2.3, posts)
    p.box(0, .05, 2.38, 4.2, 2.8, .14, c, bev=.05)
    p.box(0, .05, 2.51, 3.9, 2.5, .05, edge, bev=.02)
    awning(p, 0, -1.33, 2.44, 4.2, .42, .15, 12, c1, c2)
    return p


def shop_bigbun():
    p = _base(0xC98A52, RED, CREAM, 0xF4807A)
    for i in range(3):     # burgers ready on the counter
        x = -1.2 + i * .42
        p.cyl(x, -.98, 1.1, .15, .05, BUN, n=16); p.cyl(x, -.98, 1.15, .165, .045, CHOC, n=16)
        p.box(x, -.98, 1.19, .24, .24, .018, CHEESE, bev=.004, rot=(0, 0, .5)); p.ball(x, -.98, 1.22, .15, BUN, sc=(1, 1, .6), n=14)
    for x, c in ((.55, RED), (.85, YELLOW)):
        p.cyl(x, -.95, 1.1, .065, .2, c); p.cyl(x, -.95, 1.29, .022, .09, c, r2=.006)
    p.box(1.4, -.98, 1.1, .28, .18, .2, RED)
    for i in range(7):
        p.box(1.3 + i * .033, -.98, 1.22, .028, .05, .2 + (i % 3) * .03, CHEESE, bev=.006, rot=(0, (i - 3) * .09, 0))
    return p


def shop_bigbun_walls():
    p = _walls(0xD9493F, CREAM, 0xFFF3DC)
    for x in (-1.0, 0, 1.0):
        p.box(x, 1.1, 1.35, .72, .04, .72, CREAM); p.box(x, 1.075, 1.4, .62, .02, .62, 0x5A3A2A, bev=.005)
        p.ball(x, 1.06, 1.76, .2, BUN, sc=(1, .25, .65)); p.box(x, 1.05, 1.64, .42, .03, .07, CHOC); p.box(x, 1.05, 1.6, .45, .03, .04, GREEN)
        p.box(x, 1.055, 1.5, .38, .03, .09, BUN)
    p.box(-1.2, 1.0, .11, .9, .26, .9, STEEL, bev=.04); p.box(1.2, 1.0, .11, .9, .26, .9, STEEL, bev=.04)
    return p


def shop_bigbun_roof():
    p = _roof(0xD9493F, 0xF4807A, RED, WHITE, CREAM)
    p.cyl(0, 0, 2.54, .98, .1, CREAM)
    p.lathe(0, 0, 2.63, [(0, 0), (.72, 0), (.86, .1), (.86, .22), (.75, .28), (0, .28)], BUN, n=28)
    rnd = random.Random(2)
    pts = []
    for i in range(48):     # wavy lettuce
        a = i * PI / 24
        r = .9 + .06 * math.sin(a * 9)
        pts.append((r * math.cos(a), r * math.sin(a), 2.95 + .035 * math.sin(a * 12)))
    p.tube(pts + [pts[0]], .075, 0x74B84C, m=6, close=False)
    p.cyl(0, 0, 2.93, .9, .2, CHOC, bev=.09, n=28)
    p.box(0, 0, 3.13, 1.34, 1.34, .05, CHEESE, bev=.015, rot=(0, 0, .6))
    p.cyl(0, 0, 3.17, .82, .07, RED, bev=.025)
    p.lathe(0, 0, 3.23, [(0, 0), (.85, 0), (.88, .1), (.8, .3), (.58, .48), (.3, .58), (0, .62)], BUN, n=28)
    for i in range(24):
        a, t = i * 2.4, .12 + .62 * math.sqrt(i / 24)
        r = t
        z = 3.23 + float(__import__('numpy').interp(r, [0, .3, .58, .8, .88], [.62, .58, .48, .3, .1]))
        p.ball(r * math.cos(a), r * math.sin(a), z, .04, 0xFFF3DC, sc=(1.4, .8, .55), rot=(0, 0, a), n=8)
    return p


def shop_quicktrack():
    p = _base(0xAEB8C4, 0x3D7FA8, CREAM, 0x5B9CC4)
    for i, c in enumerate((0x74B84C, ORANGE, RED, YELLOW)):    # snack racks
        x = -1.45 + i * .3
        p.box(x, -.95, 1.1, .24, .28, .1, WOOD2); p.box(x, -.98, 1.18, .2, .2, .12, c, bev=.03, rot=(-.25, 0, 0))
    for x in (.3, .55):
        p.cyl(x, -.98, 1.1, .08, .18, CREAM, r2=.1); p.cyl(x, -.98, 1.28, .11, .035, 0x8E5A35)
    p.box(1.3, -.92, 1.1, .5, .4, .42, STEEL, bev=.05); p.box(1.3, -1.13, 1.3, .3, .02, .16, 0x8FE3D2, bev=.006, glow=True)
    p.box(1.3, -1.12, 1.14, .34, .05, .06, TYRE)
    return p


def shop_quicktrack_walls():
    p = _walls(0x3D7FA8, CREAM, 0xDCE9F2)
    p.box(-.85, 1.1, 1.2, 1.5, .05, .95, CREAM)
    p.box(-.85, 1.075, 1.27, 1.36, .02, .8, 0x2E3A55, bev=.005)
    for i in range(4):     # departures board
        z = 1.9 - i * .17
        p.box(-1.28, 1.055, z, .3, .02, .08, YELLOW, bev=.004, glow=True); p.box(-.72, 1.055, z, .6, .02, .08, CREAM, bev=.004, glow=True)
    p.box(.95, 1.1, 1.2, 1.2, .05, .95, CREAM); p.box(.95, 1.075, 1.27, 1.06, .02, .8, GLASS, bev=.005)
    p.box(.95, 1.06, 1.27, .05, .02, .8, CREAM, bev=0)
    return p


def shop_quicktrack_roof():
    p = _roof(0x2F6488, 0x3D7FA8, 0x3D7FA8, WHITE, CREAM)
    p.box(0, -.55, 2.54, 1.5, .5, .62, CREAM, bev=.05)
    top = [(.75 * math.cos(i * PI / 16), .55 * math.sin(i * PI / 16)) for i in range(17)]
    q = P(); q.prism(0, 0, -.25, top, .5, CREAM, rot=(PI / 2, 0, 0), bev=.02); p.join(q, 0, -.55, 3.14)
    p.tube([(.78 * math.cos(i * PI / 16), -.55, 3.15 + .58 * math.sin(i * PI / 16)) for i in range(17)], .08, 0x2F6488)
    disc(p, 0, -.82, 3.18, .44, .06, BRASS); disc(p, 0, -.85, 3.18, .37, .04, WHITE, bev=0)
    for i in range(12):
        a = i * PI / 6
        disc(p, .29 * math.sin(a), -.875, 3.18 + .29 * math.cos(a), .03 if i % 3 == 0 else .018, .012, TYRE, n=8, bev=0)
    p.box(0, -.885, 3.16, .045, .015, .24, TYRE, bev=.006)
    p.box(.09, -.89, 3.155, .2, .015, .05, TYRE, bev=.006)
    disc(p, 0, -.9, 3.18, .04, .015, RED, n=10)
    for x in (-1.5, 1.5):
        p.box(x, -.9, 2.54, .8, .1, .3, CREAM, bev=.04); p.box(x, -.96, 2.64, .55, .02, .09, RED, bev=.005)
    return p


def shop_velvet():
    p = _base(0x6E3A4A, 0x8E2440, BRASS, 0xB03A55)
    for i in range(2):     # popcorn tubs
        x = -1.25 + i * .5
        p.cyl(x, -.98, 1.1, .12, .28, RED, r2=.16, n=12)
        for j in range(4):
            a = j * PI / 2
            p.box(x + .14 * math.cos(a), -.98 + .14 * math.sin(a), 1.11, .015, .06, .25, WHITE, bev=0, rot=(0, .14, a))
        p.scatter(i, 11, .13, 0, lambda px, py, r, k: p.ball(px, py, 1.39 + r.uniform(0, .07), .06, 0xFFF0B8, n=8), x=x, y=-.98)
    for x in (.45, .75):
        p.lathe(x, -.98, 1.1, [(0, 0), (.08, 0), (.02, .03), (.02, .12), (.09, .24), (.08, .25), (0, .2)], 0xF6C95A, n=12)
    p.box(1.35, -.98, 1.1, .46, .3, .12, BRASS); p.box(1.35, -.98, 1.22, .36, .22, .03, RED)
    return p


def shop_velvet_walls():
    p = _walls(0x7A2038, BRASS, 0x4A1F33)
    for i in range(17):
        x = -1.68 + i * .21
        if abs(x) > .55:
            p.cyl(x, 1.07, .14, .12, 2.02, 0xC9364F if i % 2 else 0xA82A42, n=10, bev=0)
    for s in (-1, 1):
        p.ring(s * 1.12, .93, 1.05, .09, .035, BRASS, rot=(PI / 2, 0, 0))
    p.box(0, 1.06, 2.05, 3.6, .14, .2, 0x8E2440, bev=.05)
    for i in range(12):
        disc(p, -1.65 + i * .3, .99, 2.05, .13, .05, 0xA82A42, n=14)
    p.box(0, 1.1, 1.15, .9, .04, .8, BRASS); p.box(0, 1.075, 1.2, .8, .02, .7, 0x2E2340, bev=.005)
    star = [(.24 * math.cos(PI / 2 + i * PI / 5) * (1 if i % 2 == 0 else .45), .24 * math.sin(PI / 2 + i * PI / 5) * (1 if i % 2 == 0 else .45)) for i in range(10)]
    p.prism(0, 1.05, 1.54, star, .03, YELLOW, rot=(PI / 2, 0, 0), glow=True)
    return p


def shop_velvet_roof():
    p = _roof(0x7A2038, 0x8E2440, 0xA82A42, 0xF6C95A, BRASS)
    p.box(0, -.95, 2.54, 2.8, .3, .7, 0x8E2440, bev=.08)
    arch = [(1.0 * math.cos(i * PI / 16), .5 * math.sin(i * PI / 16)) for i in range(17)]
    q = P(); q.prism(0, 0, -.13, arch, .26, 0x8E2440, rot=(PI / 2, 0, 0), bev=.02); p.join(q, 0, -.95, 3.22)
    p.box(0, -1.11, 2.64, 2.4, .03, .5, CREAM, bev=.015)
    p.box(0, -1.135, 2.92, 1.8, .02, .1, 0x8E2440, bev=.006); p.box(0, -1.135, 2.74, 1.3, .02, .08, BRASS, bev=.006)
    pts = [(-1.3 + i * .325, 2.6) for i in range(9)] + [(-1.3 + i * .325, 3.18) for i in range(9)]
    pts += [(x, 2.89) for x in (-1.3, 1.3)] + [(1.02 * math.cos(i * PI / 8), 3.23 + .52 * math.sin(i * PI / 8)) for i in range(1, 8)]
    for x, z in pts:
        p.ball(x, -1.13, z, .06, 0xFFE9A8, n=8, glow=True)
    star = [(.2 * math.cos(PI / 2 + i * PI / 5) * (1 if i % 2 == 0 else .45), .2 * math.sin(PI / 2 + i * PI / 5) * (1 if i % 2 == 0 else .45)) for i in range(10)]
    p.prism(0, -1.12, 3.43, star, .05, YELLOW, rot=(PI / 2, 0, 0), glow=True)
    return p


def shop_generic():
    p = _base(0xD9B98A, 0xFFF0D0, WOOD, 0xF2D7A5)
    p.lathe(-1.15, -.98, 1.1, [(0, 0), (.24, 0), (.26, .04), (0, .04)], WHITE, n=18)   # cake
    p.cyl(-1.15, -.98, 1.14, .2, .14, 0xFF9AB0); p.cyl(-1.15, -.98, 1.27, .205, .04, CREAM)
    for i in range(5):
        p.ball(-1.15 + .13 * math.cos(i * 1.256), -.98 + .13 * math.sin(i * 1.256), 1.33, .035, RED, n=8)
    for i in range(3):     # croissants
        x = -.45 + i * .28
        p.tube([(x - .09, -1.02, 1.12), (x - .05, -.96, 1.15), (x, -.94, 1.16), (x + .05, -.96, 1.15), (x + .09, -1.02, 1.12)], .045, CRUST)
    p.box(1.2, -.9, 1.1, .6, .4, .45, STEEL, bev=.07)
    for x in (1.05, 1.35):
        p.cyl(x, -1.14, 1.12, .06, .1, WHITE); p.box(x, -1.11, 1.3, .08, .06, .06, TYRE)
    p.ball(1.2, -.95, 1.62, .07, RED)
    return p


def shop_generic_walls():
    p = _walls(0xF5E2BC, TEAL, 0xFFF6E4)
    for z in (1.35, 1.85):
        p.box(-.8, 1.04, z, 1.7, .18, .05, WOOD)
        for i, c in enumerate((TEAL, WHITE, RED, YELLOW, WHITE, TEAL)):
            p.cyl(-1.5 + i * .28, 1.03, z + .05, .065, .13, c, r2=.08, n=12)
    p.box(.95, 1.1, 1.2, 1.2, .05, 1.0, WOOD); p.box(.95, 1.075, 1.27, 1.06, .02, .86, GLASS, bev=.005)
    p.box(.95, 1.06, 1.27, .05, .02, .86, WOOD, bev=0); p.box(.95, 1.06, 1.68, 1.06, .02, .05, WOOD, bev=0)
    return p


def shop_generic_roof():
    p = _roof(0xC9674E, 0xD97C60, TEAL, CREAM, WOOD)
    p.box(0, -.75, 2.54, 2.2, .24, .2, CREAM, bev=.07)
    p.lathe(0, -.75, 2.73, [(0, 0), (.45, 0), (.55, .06), (0, .06)], WHITE, n=24)
    p.lathe(0, -.75, 2.79, [(0, 0), (.24, 0), (.36, .2), (.39, .55), (.33, .55), (0, .5)], TEAL, n=22)
    p.cyl(0, -.75, 3.3, .32, .03, CHOC, n=22)
    p.ring(.42, -.75, 3.08, .15, .055, TEAL, rot=(PI / 2, 0, 0))
    for x in (-.12, .14):
        p.tube([(x, -.75, 3.42), (x + .08, -.75, 3.56), (x - .03, -.75, 3.71), (x + .06, -.75, 3.85)], .045, WHITE, r2=.018)
    p.cyl(1.3, .5, 2.52, .14, .5, BRICK); p.cyl(1.3, .5, 3.0, .18, .08, CREAM)
    return p


# ---- boards
def _aframe(p):
    lean = .2
    for s in (-1, 1):     # s = -1 front leaf
        rot = (s * lean, 0, 0)
        yc = s * .14
        p.box(0, yc, .02, 1.0, .07, 1.19, WOOD, bev=.03, rot=rot)
        p.box(0, yc + s * .032, .14, .84, .02, .94, SLATE, bev=.006, rot=rot)
    for x in (-.45, .45):
        p.tube([(x, -.23, .06), (x, .23, .06)], .012, STEEL2, m=6)
    p.box(0, 0, 1.15, 1.02, .1, .07, WOOD2, bev=.025)

    def draw(x, z, w, h, c, a=0):
        """A chalk stroke on the front leaf; z = its middle."""
        y = -.14 - .046 + (z - .615) * math.sin(lean) / math.cos(lean)
        p.box(x, y - .002, z - h / 2, w, .012, h, c, bev=.004, rot=(-lean, a, 0))

    def dot(x, z, r, c, sc=(1, .2, 1)):
        y = -.14 - .046 + (z - .615) * math.tan(lean)
        p.ball(x, y - .002, z, r, c, sc=sc, n=14)
    return draw, dot


def combo_board():
    p = P(); draw, dot = _aframe(p)
    draw(0, .99, .56, .075, YELLOW)
    # burger + fries + cup
    dot(-.24, .72, .13, BUN, (1, .2, .7)); draw(-.24, .665, .28, .035, GREEN); draw(-.24, .625, .26, .04, CHOC); draw(-.24, .575, .25, .05, BUN)
    draw(.03, .68, .09, .025, CHALK); draw(.03, .68, .025, .09, CHALK)
    for i in range(4):
        draw(.17 + i * .032, .72, .02, .15, CHEESE, (i - 1.5) * .14)
    draw(.22, .6, .15, .11, RED)
    draw(-.14, .43, .4, .03, CHALK); draw(-.2, .34, .28, .03, CHALK)
    dot(.21, .37, .12, YELLOW); draw(.21, .37, .1, .03, RED, .6)
    return p


def specials_board():
    p = P(); draw, dot = _aframe(p)
    draw(0, .99, .6, .07, 0xFF9AB0)
    # a steaming bowl
    for i, w in enumerate((.46, .42, .33, .2)):
        draw(-.06, .65 - i * .045, w, .047, TEAL)
    draw(-.06, .685, .5, .025, CHALK)
    for k, x in enumerate((-.18, -.06, .06)):
        for j in range(3):
            draw(x + (.016 if j % 2 else -.016), .74 + j * .05, .022, .065, CHALK, .5 if j % 2 else -.5)
    for a in range(5):
        dot(.3 + .065 * math.cos(a * 1.256 + .3), .77 + .065 * math.sin(a * 1.256 + .3), .033, YELLOW)
    draw(-.08, .4, .5, .03, CHALK); draw(-.14, .31, .38, .03, CHALK); draw(.29, .35, .14, .07, YELLOW)
    return p


def menu_board():
    """6.10: the brand's standing menu, 0.6 x 1.0 m. The front leaf has a flat, empty face 0.50 x 0.75 that BrandArt covers with the menu
    picture (BrandArt.MenuFaceCentre and MenuFaceLeanDegrees follow from the numbers here). The frame takes the main colour."""
    p = P(); lean = .17; s_, c_ = math.sin(lean), math.cos(lean)
    for s in (-1, 1):     # s = -1 front leaf
        p.box(0, s * .1, -.003, .6, .045, 1.0, TINTW, bev=.018, rot=(s * lean, 0, 0), tint=True)
    # the face: a thin panel on the front leaf, its middle 3 cm above the leaf's
    h, out = .03, .0225 + .002
    y, z = -.1 + h * s_ - out * c_, .497 + h * c_ + out * s_
    p.box(0, y, z - .38, .515, .008, .76, SLATE, bev=.002, rot=(-lean, 0, 0))
    p.cyl(0, 0, .985 - .28, .018, .56, WOOD2, rot=(0, PI / 2, 0), n=10)     # the hinge (cyl takes the bottom of the upright rod)
    for x in (-.27, .27):
        p.tube([(x, -.135, .28), (x, .135, .28)], .008, STEEL2, m=6)
    return p


def lamp_glass():
    """The glass under the head of a street lamp; origin = its top."""
    p = P(); p.ball(0, 0, 0, .13, 0xFFE0A0, sc=(1.7, .85, .6), n=16, glow=True); return p


def closed_sign():
    p = P()
    for x in (-.62, .62):
        for i in range(4):
            p.ring(x, 0, 1.83 + i * .1, .045, .014, STEEL2, rot=(PI / 2, 0, 0) if i % 2 else (PI / 2, 0, PI / 2), n=10, m=6)
    p.box(0, 0, 1.38, 1.64, .08, .44, 0xC9443F, bev=.035)
    p.box(0, -.045, 1.41, 1.54, .012, .38, CREAM, bev=.005)
    p.box(0, -.053, 1.435, 1.49, .012, .33, 0xD9493F, bev=.005)
    p.box(0, -.062, 1.55, 1.1, .02, .1, WHITE, bev=.008)
    for x in (-.64, .64):
        disc(p, x, -.06, 1.6, .06, .03, WHITE); p.box(x, -.078, 1.588, .08, .01, .024, RED, bev=0)
    return p


MODELS = {f.__name__: f for f in (
    tree_a, tree_b, tree_c, tree_autumn, pine, bush_a, bush_b, bush_c, hedge_box,
    litter_bin, trash_a, trash_b, lamp_pole, lamp_glass, flag_pole, pumpkins, hay, closed_sign, combo_board, specials_board, menu_board,
    market_stall, festival_stage, my_truck, my_truck_counter, my_truck_roof, tina_truck,
    shop_bigbun, shop_bigbun_walls, shop_bigbun_roof, shop_quicktrack, shop_quicktrack_walls, shop_quicktrack_roof,
    shop_velvet, shop_velvet_walls, shop_velvet_roof, shop_generic, shop_generic_walls, shop_generic_roof)}
