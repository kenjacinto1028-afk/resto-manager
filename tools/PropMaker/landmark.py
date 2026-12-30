"""Step 14.0: the landmark at home. Each stage is one model on the same spot, added on top of the ones before; plus the sale board and the builders'
scaffolding. Origin = the middle of a 15 x 10 m plot, front = -Y (+z in Unity), Blender +x = Unity -x (so the west wing is +x here)."""
import os
from houses import *
FOLDER, SCALE, ICONS, LIMIT = 'Street', 1.0, None, 14000

CREAM_W, TEAL_L, GOLD_D, DECK, COPPER, LEAF = 0xFBF1DC, 0x2F8F86, 0xD99A26, 0xC79A6B, 0xC7784A, 0x5BA552
HALF = 3.5      # half width of the hall
FRONT = -3.6    # the hall's front wall; steps run on to -5


def pane(p, x, y, z, w, h, frame=GOLD):
    """A tall arched window that glows after dark."""
    p.box(x, y, z - .08, w + .18, .1, h + .08, frame, bev=0); disc(p, x, y, z + h, w / 2 + .09, .1, frame, n=18, bev=0)
    lit(p.box(x, y - .05, z, w, .06, h, GLASS_DAY, bev=0)); lit(disc(p, x, y - .05, z + h, w / 2, .06, GLASS_DAY, n=18, bev=0))
    p.box(x, y - .09, z, .05, .04, h + w / 2, frame, bev=0); p.box(x, y - .09, z + h * .55, w, .04, .05, frame, bev=0)


def rail(p, x0, x1, y0, y1, z, c=GOLD):
    for x, y, w, d in ((( x0 + x1) / 2, y0, x1 - x0, .07), ((x0 + x1) / 2, y1, x1 - x0, .07), (x0, (y0 + y1) / 2, .07, y1 - y0), (x1, (y0 + y1) / 2, .07, y1 - y0)):
        p.box(x, y, z + .55, w, d, .08, c, bev=.02)
    for i in range(int((x1 - x0) / .5) + 1):
        for y in (y0, y1): p.box(x0 + i * .5, y, z, .06, .06, .56, c, bev=0)
    for i in range(1, int((y1 - y0) / .5)):
        for x in (x0, x1): p.box(x, y0 + i * .5, z, .06, .06, .56, c, bev=0)


def shrub(p, x, y, z=0):
    p.lathe(x, y, z, [(0, 0), (.22, 0), (.3, .45), (.24, .45), (0, .4)], TERRA, n=12); p.ball(x, y, z + .75, .34, LEAF, n=14); p.ball(x, y, z + 1.12, .22, 0x6DB65B, n=12)


def landmark_1():
    """The Great Hall: wide steps, a red carpet, five arches and a terrace roof."""
    p = P()
    p.box(0, .6, 0, HALF * 2 + .5, 8.9, .35, 0xD8CCB4, bev=.06)
    for i in range(3): p.box(0, FRONT - .3 - i * .35, 0, 5.6 - i * .1, .4, .3 - i * .1, 0xE7DCC4, bev=.03)
    p.box(0, FRONT - .65, .0, 1.5, 1.45, .32, RED, bev=.02)
    p.box(0, .65, .3, HALF * 2, 8.5, 4.4, CREAM_W, bev=.08)
    for i, x in enumerate((-2.75, -1.45, 1.45, 2.75)): pane(p, x, FRONT - .01, 1.05, .85, 2.3)
    door(p, -.45, FRONT, TEAL, GOLD, h=2.3, w=.85, lamp=False); door(p, .45, FRONT, TEAL, GOLD, h=2.3, w=.85, lamp=False)
    for s in (-1, 1):
        for y in (-1.8, .6, 3.0): p.box(s * (HALF + .01), y, 1.0, .08, 1.2, 2.3, GOLD, bev=0); lit(p.box(s * (HALF + .05), y, 1.1, .06, 1.0, 2.1, GLASS_DAY, bev=0))
    disc(p, 0, FRONT - .02, 3.0, 1.05, .14, GOLD, n=28, bev=0); lit(disc(p, 0, FRONT - .1, 3.0, .9, .06, 0xFFE3A8, n=28, bev=0))
    for x in (-3.4, -2.1, -.95, .95, 2.1, 3.4):
        p.cyl(x, FRONT - .2, .35, .14, 3.9, 0xFFFBF2, n=12); p.box(x, FRONT - .2, 4.2, .4, .4, .14, GOLD, bev=.03); p.box(x, FRONT - .2, .3, .4, .4, .16, GOLD, bev=.03)
    p.box(0, .55, 4.35, HALF * 2 + .5, 9.1, .42, TEAL, bev=.08)
    for i in range(14): p.box(-3.25 + i * .5, FRONT - .42, 4.42, .28, .06, .26, GOLD, bev=.01)
    p.box(0, .55, 4.77, HALF * 2, 8.5, .08, DECK, bev=0)
    rail(p, -HALF - .1, HALF + .1, FRONT - .2, 4.7, 4.8)
    for s in (-1, 1):
        shrub(p, s * 2.95, FRONT - .9); p.cyl(s * 1.0, FRONT - 1.15, 0, .05, 1.1, DARK); p.ball(s * 1.0, FRONT - 1.15, 1.2, .14, 0xFFE3A8, n=12, glow=True)
    return p


def landmark_2():
    """The Show Kitchen: a west wing with a glass front, a chef's counter behind it and copper chimneys."""
    p = P(); x, w = 5.5, 3.9
    p.box(x, .9, 0, w + .2, 8.2, .3, 0xD8CCB4, bev=.05)
    p.box(x, 1.5, .28, w, 6.9, 3.3, CREAM_W, bev=.07)
    for s in (-1, 1): p.box(x + s * (w / 2 - .09), -2.9, .28, .18, 2.0, 3.3, CREAM_W, bev=.03)
    p.box(x, -2.9, .28, w, 2.0, .12, 0xB97A47, bev=.02)
    p.box(x, -2.7, .4, w - .5, .55, .9, TEAL_L, bev=.03); p.box(x, -2.7, 1.3, w - .4, .65, .07, 0xF3E3C6, bev=.02)
    for i, dx in enumerate((-1.1, 0, 1.1)):
        p.cyl(x + dx, -2.7, 1.37, .2, .18, COPPER, n=14); p.ball(x + dx, -2.7, 1.62, .07, (RED, GOLD, LEAF)[i], n=8)
        p.box(x + dx * 1.2, -2.2, .4, .42, .34, 1.15, 0xFFFFFF, bev=.14); p.ball(x + dx * 1.2, -2.2, 1.75, .2, 0xF4C9A0, n=14); p.cyl(x + dx * 1.2, -2.2, 1.9, .16, .3, 0xFFFFFF, n=12)
        p.cyl(x + dx, -2.9, 2.75, .012, .6, DARK, n=6, bev=0); p.ball(x + dx, -2.9, 2.72, .16, 0xFFE3A8, n=12, glow=True)
    for i in range(5): p.box(x - w / 2 + .09 + i * (w - .18) / 4, -3.92, .3, .1, .1, 3.0, GOLD, bev=0)
    p.box(x, -3.92, 2.45, w, .09, .08, GOLD, bev=0)
    p.box(x, -2.9, 3.35, w + .3, 2.5, .3, TEAL, bev=.06); p.box(x, 1.5, 3.55, w + .3, 7.2, .3, TEAL, bev=.06)
    awning(p, x, -4.1, 3.35, w, .7, .35, 9, RED, CREAM_W)
    for dx, y, h in ((-.9, 1.0, 1.7), (.3, 2.3, 2.2), (1.2, .2, 1.3)):
        p.cyl(x + dx, y, 3.8, .24, h, COPPER, n=14); p.cyl(x + dx, y, 3.8 + h, .34, .14, 0xA85F36, n=14); p.ring(x + dx, y, 3.85, .26, .06, GOLD)
    return p


def landmark_3():
    """The Winter Garden: an east wing, a round glass house with palms inside and a domed top."""
    p = P(); x, R = -5.5, 1.95
    p.cyl(x, -1.7, 0, R + .15, .35, 0xD8CCB4, n=32); p.box(x, 2.2, 0, 3.9, 5.6, .3, 0xD8CCB4, bev=.05)
    p.box(x, 2.6, .28, 3.9, 4.8, 3.0, CREAM_W, bev=.07); p.box(x, 2.6, 3.25, 4.1, 5.0, .28, TEAL, bev=.06)
    p.cyl(x, -1.7, .34, R, .45, CREAM_W, n=32)
    for i in range(20):
        a = i * math.tau / 20
        p.cyl(x + R * .97 * math.cos(a), -1.7 + R * .97 * math.sin(a), .75, .045, 2.6, GOLD_D, n=8, bev=0)
    for z in (1.9, 3.3): p.ring(x, -1.7, z, R * .97, .06, GOLD, n=40)
    for dx, dy, h in ((-.7, -.3, 2.1), (.6, .2, 1.7), (.05, -.9, 1.3)):
        p.cyl(x + dx, -1.7 + dy, .7, .09, h, TRUNK, r2=.06, n=10)
        for i in range(7):
            a = i * math.tau / 7
            p.box(x + dx + .34 * math.cos(a), -1.7 + dy + .34 * math.sin(a), .7 + h - .06, .72, .2, .05, (0x4FA35F, 0x6DB65B)[i % 2], bev=.02, rot=(0, .45, a))
    for i in range(9):
        a = i * math.tau / 9
        p.ball(x + 1.4 * math.cos(a), -1.7 + 1.4 * math.sin(a), .95, .3, (LEAF, 0x7FC66A, 0xFF9BD2)[i % 3], n=10)
    p.cyl(x, -1.7, 3.33, R + .1, .2, TEAL, n=32)
    for i in range(8):
        a = i * math.pi / 8
        p.tube([(x + R * math.cos(a) * math.cos(t), -1.7 + R * math.sin(a) * math.cos(t), 3.5 + 1.35 * math.sin(t)) for t in [math.pi * k / 10 for k in range(11)]], .05, GOLD, m=6)
    lit(p.lathe(x, -1.7, 3.5, [(1.35, 0), (1.15, .6), (.7, 1.0), (0, 1.18)], GLASS_DAY, n=24))
    p.cyl(x, -1.7, 4.7, .14, .35, GOLD, n=10); p.ball(x, -1.7, 5.15, .17, GOLD, n=12)
    return p


def landmark_4():
    """The Guest Suites: two floors with balconies on top of the hall (its terrace is at 4.8)."""
    p = P(); w, front = 5.8, -2.8
    for f in range(2):
        z = 4.82 + f * 2.45
        p.box(0, .9, z, w, 7.4, 2.3, CREAM_W, bev=.07); p.box(0, .9, z + 2.28, w + .3, 7.7, .18, GOLD if f else TEAL_L, bev=.04)
        balcony(p, 0, front, z + .2, w - .3, GOLD, 0xFFFBF2, plants=f == 0)
        for x in (-2.1, -.7, .7, 2.1): pane(p, x, front - .01, z + .25, .75, 1.35, frame=TEAL_L)
        for s in (-1, 1):
            for y in (-.9, 1.2, 3.3): p.box(s * (w / 2 + .01), y, z + .45, .08, 1.0, 1.4, TEAL_L, bev=0); lit(p.box(s * (w / 2 + .05), y, z + .55, .06, .8, 1.2, GLASS_DAY, bev=0))
    return p


def landmark_5():
    """The Golden Roof: a dome like a serving cover on top of the suites (their roof is at 9.72), corner towers, flags and strings of light."""
    p = P(); z, G = 9.72, 0xF2B632
    p.box(0, .9, z + .05, 6.0, 7.6, .35, TEAL, bev=.08)
    p.cyl(0, .9, z + .4, 2.75, .28, 0xFFF3D0, n=40); p.ring(0, .9, z + .5, 2.75, .11, GOLD_D, n=48)
    p.lathe(0, .9, z + .68, [(2.55, 0), (2.5, .55), (2.25, 1.3), (1.75, 1.95), (1.05, 2.4), (.3, 2.6), (0, 2.62)], G, n=40)
    p.tube([(-1.75 * math.cos(t), .9 - 2.0 * math.sin(t), z + .7 + 2.2 * math.sin(t)) for t in [.25, .55, .85]], .09, 0xFFF0C8, m=8)
    p.cyl(0, .9, z + 3.25, .16, .3, GOLD_D, n=12); p.ball(0, .9, z + 3.85, .42, G, n=18)
    for s in (-1, 1):
        for y in (-2.5, 4.3):
            p.cyl(s * 2.65, y, z + .4, .32, .7, CREAM_W, n=16); p.lathe(s * 2.65, y, z + 1.1, [(.4, 0), (.34, .35), (.14, .6), (0, .66)], G, n=16)
            p.cyl(s * 2.65, y, z + 1.7, .025, 1.0, DARK, n=6, bev=0); p.prism(s * 2.65, y, z + 2.5, [(0, -.17), (s * .62, 0), (0, .17)], .03, RED, bev=0, rot=(math.pi / 2, 0, 0))
    for s in (-1, 1):
        for k in range(1, 12):
            t = k / 12
            p.ball(s * (2.65 - 2.65 * t), -2.5 + 1.0 * t, z + 1.6 + 1.7 * t * t, .075, 0xFFE3A0, n=8, glow=True)
    return p


def landmark_sale():
    """"Grand plot for sale": a painted board on two posts with the outline of a dome."""
    p = P()
    for s in (-1, 1): p.cyl(s * 1.25, 0, 0, .08, 2.0, WOOD, n=10); p.ball(s * 1.25, 0, 2.05, .11, GOLD, n=10)
    p.box(0, 0, .75, 2.75, .1, 1.2, TEAL, bev=.05); p.box(0, -.06, .85, 2.5, .04, 1.0, CREAM_W, bev=.02)
    p.lathe(-.6, -.09, 1.18, [(.38, 0), (.34, .22), (.2, .36), (0, .41)], GOLD, n=20, sc=(1, .15, 1)); p.box(-.6, -.09, 1.1, .9, .04, .08, GOLD_D, bev=0)
    for i, (w, c) in enumerate(((1.05, RED), (.9, 0x35544A), (.7, 0x35544A))): p.box(.48, -.09, 1.55 - i * .27, w, .03, .13 if i == 0 else .09, c, bev=0)
    return p


def landmark_scaffold():
    """Builders: scaffolding with planks across the front and a tall yellow crane behind the west wing, clear of every stage."""
    p = P(); Y = 0xF2C230
    for x in (-3.6, -1.8, 0, 1.8, 3.6):
        for y in (-4.55, -3.95): p.cyl(x, y, 0, .045, 4.6, 0x9AA6B0, n=8, bev=0)
    for z in (1.5, 3.0, 4.5):
        p.box(0, -4.25, z, 7.4, .75, .09, DECK, bev=.02)
        for y in (-4.55,): p.box(0, y, z + .6, 7.3, .05, .05, 0x9AA6B0, bev=0)
    for i, x in enumerate((-2.7, -.9, .9, 2.7)): p.tube([(x - .85, -4.57, 0), (x + .85, -4.57, 1.5)] if i % 2 else [(x + .85, -4.57, 0), (x - .85, -4.57, 1.5)], .03, 0x9AA6B0, m=6)
    X, Yc = 6.6, 5.9
    p.box(X, Yc, 0, 1.3, 1.3, .35, 0x8A8F98, bev=.08)
    for s in (-1, 1):
        for t in (-1, 1): p.box(X + s * .25, Yc + t * .25, .3, .09, .09, 11.5, Y, bev=0)
    for k in range(10): p.tube([(X - .25, Yc - .26, .4 + k * 1.14), (X + .25, Yc - .26, 1.5 + k * 1.14)] if k % 2 else [(X + .25, Yc - .26, .4 + k * 1.14), (X - .25, Yc - .26, 1.5 + k * 1.14)], .035, Y, m=6)
    p.box(X - 2.6, Yc, 11.75, 7.4, .3, .28, Y, bev=.03); p.box(X + 1.5, Yc, 11.6, .9, .6, .6, 0x8A8F98, bev=.05)
    p.box(X - .1, Yc - .45, 11.0, .7, .6, .7, 0xE4573D, bev=.08); p.box(X - .1, Yc - .77, 11.15, .5, .04, .4, GLASS_DAY, bev=0)
    p.cyl(X, Yc, 11.9, .09, 1.3, Y, n=8); p.tube([(X, Yc, 13.15), (X - 5.6, Yc, 12.0)], .03, DARK, m=6); p.tube([(X, Yc, 13.15), (X + 1.7, Yc, 12.1)], .03, DARK, m=6)
    p.cyl(X - 5.4, Yc, 8.9, .015, 2.85, DARK, n=6, bev=0); p.ring(X - 5.4, Yc, 8.8, .13, .035, DARK, rot=(math.pi / 2, 0, 0))
    p.box(X - 5.4, Yc, 8.1, 1.1, .8, .45, 0xC9704A, bev=.04)
    return p


MODELS = {n: globals()[n] for n in ('landmark_1', 'landmark_2', 'landmark_3', 'landmark_4', 'landmark_5', 'landmark_sale', 'landmark_scaffold')}


def pictures():
    """The Landmark screen's pictures, UI/Pics/landmark_0 (the board) to landmark_5, seen from the front."""
    for n in range(6):
        clear(); p = P()
        if n == 0: p.join(landmark_sale())
        for i in range(1, n + 1): p.join(MODELS['landmark_%d' % i]())
        o = p.finish('pic'); icon(o, os.path.join(HERE, '..', '..', 'Assets', '_Game', 'Resources', 'UI', 'Pics', 'landmark_%d.png' % n), 384, yaw=24, pitch=26)


if __name__ == '__main__':
    pictures()
