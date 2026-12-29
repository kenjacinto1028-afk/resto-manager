"""Pieces of town, about 8.6 x 8.6 m each, that fill the ground around the street: gardens, play parks, squares, groves, and boats (step 12.7).
One model per piece, so a whole park costs the graphics card no more than one stall. Front = -Y, Blender +x = Unity -x. No ground of its own: the city's ground shows."""
from street import *
from cities import tree_palm, tree_cypress, pine_snow, tree_blossom, SNOW, SAND, GOLD
from streetlife import _blooms, _bike, PETALS, BULB
FOLDER, SCALE, ICONS, LIMIT = 'Street', 1.0, None, 14000
PATH, KERB, WATER, WATER2 = 0xE2CFA6, 0xD9D2C4, 0x6FBFD6, 0x9ADBE8
HEDGE, HEDGE_TOP = 0x4E9A50, 0x6DB663     # a hair off tree_b and GREENS: own palette cells, so hedges stay green in autumn (seasons.py)


# ---- parts
def path(p, x, y, w, d, c=PATH, h=.035): p.box(x, y, 0, w, d, h, c, bev=0)
def hedge(p, x, y, w, d, h=.55, c=HEDGE): p.box(x, y, 0, w, d, h, c, bev=.09, seg=1); p.box(x, y, h - .03, w * .94, d * .8, .07, HEDGE_TOP, bev=.02, seg=1)


def bench(p, x, y, rz=0, c=WOOD):
    q = P()
    for i in range(3): q.box(0, -.16 + i * .16, .4, 1.4, .13, .05, c, bev=0)
    for i in range(2): q.box(0, .26, .56 + i * .18, 1.4, .05, .13, c, bev=0)
    for s in (-1, 1): q.box(s * .55, 0, 0, .07, .42, .4, DARK, bev=0); q.box(s * .55, .29, .4, .06, .05, .5, DARK, bev=0)
    p.join(q, x, y, 0, rz)


def tree(p, x, y, kind=0, s=1.0):
    """A tree of few shapes; it does not sway, so it can be part of a bigger model."""
    q = P(); q.cyl(0, 0, 0, .15, 1.4, TRUNK, r2=.1, n=8, bev=0)
    c = ((0x6DB65B, 0x7FC66A), (0x4E9A58, 0x5FAE62), (0x93C956, 0xA6D566), (0xFFB3CF, 0xFFC6DB), (0x8FA06A, 0xA3B37C))[kind]
    for i, (a, b, z, r) in enumerate(((0, 0, 1.95, .8), (.5, .1, 1.75, .55), (-.5, -.1, 1.85, .55), (.05, 0, 2.55, .5))): q.ball(a, b, z, r, c[i % 2], sc=(1, 1, .88), n=12)
    p.join(q, x, y, 0, x * 1.7 + y, s)


def palm(p, x, y, s=1.0, a=0):
    """The city's palm with fewer faces."""
    q = P(); q.tube([(0, 0, 0), (.05, 0, .8), (.16, 0, 1.6), (.34, 0, 2.5)], .15, 0xB08457, r2=.1, m=7)
    for i in range(8):
        b = i * PI / 4 + .2; c, d = math.cos(b), math.sin(b)
        for k in range(3): z = 2.62 + (.1, .06, -.16)[k]; e = .28 + k * .36; q.box(.34 + e * c, e * d, z, .46, .34 - k * .09, .05, (0x4FA35F, 0x5DB56B, 0x459456)[(i + k) % 3], bev=0, rot=(0, (-.12, .25, .7)[k], b))
    q.ball(.4, 0, 2.45, .13, 0x7A5230, n=7); p.join(q, x, y, 0, a, s)


def small(f, p, x, y, s=1.0, rz=0): p.join(f(), x, y, 0, rz, s)


def lamp(p, x, y): p.cyl(x, y, 0, .1, .15, DARK, n=8, bev=0); p.cyl(x, y, .15, .045, 2.1, DARK, n=6, bev=0); p.ball(x, y, 2.4, .19, 0xFFE9B8, n=10, glow=True); p.cyl(x, y, 2.56, .1, .05, DARK, n=8, bev=0)


def fence(p, pts, c=0xFFFFFF, h=.6, gap=.3):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        L = math.hypot(x1 - x0, y1 - y0); a = math.atan2(y1 - y0, x1 - x0); n = int(L / gap)
        for z in (.18, h * .72): p.box((x0 + x1) / 2, (y0 + y1) / 2, z, L, .04, .07, c, bev=0, rot=(0, 0, a))
        for i in range(n + 1): p.box(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n, 0, .09, .05, h, c, bev=0, rot=(0, 0, a))


def beds(p, x, y, w, d, n, seed, cols=PETALS): p.box(x, y, 0, w + .2, d + .2, .12, KERB, bev=.03, seg=1); p.box(x, y, .1, w, d, .04, 0x7A5230, bev=0); _blooms(p, x, y, .12, w - .15, d - .15, n, seed, cols)


def blob(p, x, y, rx, ry, h, c, seed=1, n=22, z=0):
    r = random.Random(seed); pts = []
    for i in range(n): a = 2 * PI * i / n; k = 1 + .1 * math.sin(3 * a + seed) + .06 * math.sin(5 * a + 2 * seed); pts.append((rx * k * math.cos(a), ry * k * math.sin(a)))
    p.prism(x, y, z, pts, h, c, bev=0)


def duck(p, x, y, a=0, c=0xFFFFFF):
    q = P(); q.ball(0, 0, .13, .17, c, sc=(.8, 1.25, .7), n=10); q.ball(0, -.17, .32, .1, c, n=8); q.box(0, -.29, .29, .07, .1, .04, 0xF08A3C, bev=0); p.join(q, x, y, 0, a)


def car(p, x, y, c, rz=0):
    q = P(); q.box(0, 0, .22, 1.55, 3.3, .5, c, bev=.14); q.box(0, .15, .68, 1.35, 1.75, .5, c, bev=.16); q.box(0, .15, .74, 1.38, 1.5, .3, GLASS, bev=.03); q.box(0, .15, .74, 1.1, 1.79, .3, GLASS, bev=.03)
    for sx in (-1, 1):
        for y0 in (-1.02, 1.02): q.cyl(sx * .72, y0, .2, .3, .2, TYRE, n=12, bev=0, rot=(0, PI / 2, 0))
        q.box(sx * .5, -1.64, .45, .3, .06, .14, 0xFFF3C9, bev=0); q.box(sx * .5, 1.64, .45, .3, .06, .12, RED, bev=0)
    p.join(q, x, y, 0, rz)


# ---- home (and wherever green fits)
def plot_pond():
    """A pond with ducks, reeds, a little bridge and a bench."""
    p = P(); blob(p, .3, .2, 3.3, 2.5, .05, 0xD9C79A, 2); blob(p, .3, .2, 3.0, 2.2, .075, WATER, 2); blob(p, .9, .5, 1.5, 1.0, .085, WATER2, 4)
    for i in range(9): t = i / 8; p.box(-2.2 + t * 2.0, -2.1 + t * 4.4, .16 + .5 * math.sin(PI * t), 1.0, .62, .07, WOOD, bev=0, rot=(0, 0, -.42))
    for s in (-1, 1): p.tube([(-2.2 + t * 2.0 + s * .5, -2.1 + t * 4.4 - s * .2, .62 + .5 * math.sin(PI * t)) for t in (0, .25, .5, .75, 1)], .04, WOOD2, m=5); [p.box(-2.2 + t * 2.0 + s * .5, -2.1 + t * 4.4 - s * .2, .1 + .5 * math.sin(PI * t), .06, .06, .52, WOOD2, bev=0) for t in (0, .25, .5, .75, 1)]
    for x, y, a, c in ((1.2, -.6, .5, 0xFFFFFF), (1.8, .1, 1.2, 0xFFFFFF), (.8, .9, 2.4, 0xB98A5A), (2.2, 1.0, 4, 0xFFFFFF)): duck(p, x, y, a, c)
    r = random.Random(5)
    for i in range(16): a = r.uniform(-.6, 2.2); x, y = .3 + 3.0 * math.cos(a), .2 + 2.2 * math.sin(a); p.cyl(x, y, 0, .03, r.uniform(.6, 1.0), 0x6E9A56, n=5, bev=0); p.cyl(x, y, .75, .055, .2, 0x7A4229, n=6, bev=0)
    for x, y in ((.4, -.9), (2.4, -.5), (1.6, 1.5)): p.cyl(x, y, .08, .2, .02, 0x5BA552, n=10, bev=0); p.ball(x, y, .13, .07, 0xFF9BD2, n=6)
    bench(p, 2.0, -3.3, PI); tree(p, -3.3, 2.9, 0, 1.1); tree(p, 3.4, 3.2, 2); lamp(p, -3.4, -3.2); beds(p, -.4, -3.5, 1.8, .5, 14, 3); return p


def plot_play():
    """A play park: slide, swings, seesaw and a sand pit."""
    p = P(); p.box(0, 0, 0, 7.6, 7.0, .04, 0xE9C58A, bev=.02); C = (RED, 0x5B9BD5, 0xFFC63D, 0x74B84C)
    for sx in (-1, 1):
        for sy in (-1, 1): p.cyl(-1.9 + sx * .65, 1.6 + sy * .65, 0, .07, 2.5, C[1], n=8, bev=0)
    p.box(-1.9, 1.6, 1.25, 1.5, 1.5, .1, C[2], bev=.02); p.lathe(-1.9, 1.6, 2.5, [(1.2, 0), (0, .8)], RED, n=4, rot=(0, 0, PI / 4))
    p.box(-1.9, -.35, .42, .7, 2.6, .07, C[2], bev=0, rot=(.52, 0, 0)); [p.box(-1.9 + s * .37, -.35, .46, .07, 2.6, .2, C[0], bev=0, rot=(.52, 0, 0)) for s in (-1, 1)]
    for i in range(5): p.box(-1.9, 2.5 + .0, .2 + i * .24, .7, .06, .06, C[3], bev=0)
    for sx in (-1, 1): p.tube([(2.0 + sx * 1.4, 1.0, 0), (2.0 + sx * 1.2, 1.7, 2.1), (2.0 + sx * 1.4, 2.4, 0)], .06, C[1], m=6)
    p.tube([(.75, 1.7, 2.1), (3.25, 1.7, 2.1)], .06, C[1], m=6)
    for x, k, c in ((1.45, .25, RED), (2.55, -.2, C[2])): [p.tube([(x + s * .2, 1.7, 2.08), (x + s * .2, 1.7 + k, .55)], .015, DARK, m=4) for s in (-1, 1)]; p.box(x, 1.7 + k, .5, .5, .24, .06, c, bev=0)
    p.box(1.6, -.4, .42, 2.6, .24, .08, C[3], bev=.02, rot=(0, .2, 0)); p.lathe(1.6, -.4, 0, [(.28, 0), (0, .5)], RED, n=10); [p.box(1.6 + s * 1.05, -.4, .5 - s * .21, .06, .3, .25, DARK, bev=0) for s in (-1, 1)]
    p.cyl(2.0, -2.3, 0, 1.05, .2, C[1], n=16, bev=0); p.cyl(2.0, -2.3, .1, .93, .13, 0xF7E3AE, n=16, bev=0); p.lathe(1.8, -2.2, .22, [(.3, 0), (.2, .3), (0, .32)], 0xEBCF8E, n=10); p.cyl(2.35, -2.5, .22, .11, .2, RED, r2=.14, n=10, bev=0)
    for x, y, c in ((-2.6, -2.6, C[1]), (-1.7, -2.8, C[2])): p.cyl(x, y, 0, .04, .4, DARK, n=6, bev=0); p.box(x, y, .4, .3, .75, .28, c, bev=.1)
    fence(p, [(-4.1, -3.9), (-4.1, 3.9), (4.1, 3.9), (4.1, -3.9)], 0xFFFFFF, .6, .45); bench(p, 0, -3.6, PI); tree(p, 3.5, 3.3, 2, .9); return p


def plot_plaza():
    """A small square with a fountain, flower quarters, benches and lamps."""
    p = P(); path(p, 0, 0, 8.8, 2.0); path(p, 0, 0, 2.0, 8.8, h=.04); p.cyl(0, 0, 0, 2.5, .05, PATH, n=28, bev=0)
    p.lathe(0, 0, 0, [(0, 0), (1.45, 0), (1.5, .45), (1.32, .47), (1.3, .28), (0, .28)], KERB, n=26); p.cyl(0, 0, .3, 1.3, .05, WATER, n=26, bev=0); p.cyl(0, 0, .3, .16, .85, KERB, n=12); p.lathe(0, 0, 1.0, [(0, 0), (.2, .02), (.65, .22), (.58, .24), (0, .16)], KERB, n=18); p.cyl(0, 0, 1.17, .56, .04, WATER2, n=18, bev=0)
    for i in range(8): a = i * PI / 4; c, s = math.cos(a), math.sin(a); p.tube([(0, 0, 1.4), (.35 * c, .35 * s, 1.62), (.72 * c, .72 * s, 1.15), (.9 * c, .9 * s, .34)], .03, 0xD8F1F6, m=4)
    for i in range(4):
        a = PI / 4 + i * PI / 2; x, y = 2.85 * math.cos(a) * 1.05, 2.85 * math.sin(a) * 1.05; beds(p, x, y, 1.9, 1.9, 16, i + 2, (PETALS[i], 0xFFFFFF, PETALS[(i + 1) % 5])); p.ball(x, y, .6, .42, HEDGE, n=12); hedge(p, x + math.copysign(1.35, x), y, .4, 2.6); hedge(p, x, y + math.copysign(1.35, y), 2.4, .4)
    for x, rz in ((-2.05, PI / 2), (2.05, -PI / 2)): bench(p, x, 0, rz)
    for x, y in ((-1.3, 1.9), (1.3, 1.9), (-1.3, -1.9), (1.3, -1.9)): lamp(p, x, y)
    return p


def plot_garden():
    """A kitchen garden: vegetable rows, a greenhouse, a shed and a scarecrow behind a picket fence."""
    p = P(); r = random.Random(3)
    for k, (c, top) in enumerate(((0x5BA552, 0xF08A3C), (0x7FC66A, None), (0x4E9A58, 0xE2574C), (0x93C956, None), (0x5BA552, 0xFFD25E))):
        x = -3.1 + k * .95; p.box(x, -1.2, 0, .62, 4.0, .13, 0x7A5230, bev=.04, seg=1)
        for i in range(7): y = -2.95 + i * .58; p.ball(x, y, .24, .2, c, n=8); (top and p.ball(x + .08, y - .08, .38, .08, top, n=6))
    p.box(2.6, -1.4, 0, 1.9, 2.9, .3, WOOD3, bev=.02); p.box(2.6, -1.4, .3, 1.8, 2.8, 1.1, 0xCFECF2, bev=0)
    for s in (-1, 1): p.box(2.6 + s * .47, -1.4, 1.58, 1.1, 2.9, .05, 0xDDF3F7, bev=0, rot=(0, s * .5, 0))
    for y in (-2.85, -1.9, -.95, 0): p.box(2.6, y, .3, 1.94, .06, 1.12, 0xFFFFFF, bev=0) if y in (-2.85, 0) else [p.box(2.6 + s * .92, y, .3, .06, .07, 1.12, 0xFFFFFF, bev=0) for s in (-1, 1)]
    p.box(-2.4, 2.6, 0, 2.2, 1.7, 1.7, 0x9C6B4A, bev=.03); [p.box(-2.4 + s * .62, 2.6, 1.9, 1.5, 2.0, .1, 0x5A6B78, bev=0, rot=(0, s * .5, 0)) for s in (-1, 1)]; p.prism(-2.4, 2.6, .85, [(-1.1, .85), (1.1, .85), (0, 1.45)], 1.68, 0x9C6B4A, rot=(PI / 2, 0, 0), bev=0); p.box(-2.4, 1.72, .05, .7, .06, 1.3, 0x3F7F5A, bev=0)
    p.box(.4, 2.2, 0, .08, .08, 1.6, WOOD2, bev=0); p.box(.4, 2.2, 1.1, 1.3, .07, .07, WOOD2, bev=0); p.box(.4, 2.2, .75, .5, .25, .55, 0x5B9BD5, bev=.05); p.ball(.4, 2.2, 1.55, .2, 0xF4D879, n=10); p.lathe(.4, 2.2, 1.66, [(.36, 0), (.2, .05), (.16, .25), (0, .28)], 0xC99A3F, n=12)
    fence(p, [(-4.1, -3.9), (-4.1, 4.0), (4.1, 4.0), (4.1, -3.9), (1.0, -3.9)], 0xFFFFFF, .62, .4); fence(p, [(-.2, -3.9), (-4.1, -3.9)], 0xFFFFFF, .62, .4); tree(p, 3.0, 2.9, 2, .95); [p.ball(3.0 + .7 * math.cos(i * 1.3), 2.9 + .7 * math.sin(i * 1.3), 2.0 + .1 * (i % 3), .1, RED, n=6) for i in range(5)]; return p


def plot_court():
    """A basketball court."""
    p = P(); p.box(0, 0, 0, 7.6, 7.8, .04, 0x4F8FA8, bev=0); p.box(0, 0, .02, 6.6, 6.8, .03, 0xE08A5A, bev=0)
    for x, y, w, d in ((0, 3.3, 6.4, .08), (0, -3.3, 6.4, .08), (3.2, 0, .08, 6.6), (-3.2, 0, .08, 6.6), (0, 0, 6.4, .08)): p.box(x, y, .045, w, d, .02, 0xFFFFFF, bev=0)
    p.ring(0, 0, .055, .95, .04, 0xFFFFFF, n=24, m=4, sc=(1, 1, .3))
    for s in (-1, 1): p.box(0, s * 2.55, .045, 2.0, 1.5, .012, 0x4F8FA8, bev=0); p.cyl(0, s * 3.65, 0, .08, 2.6, DARK, n=8, bev=0); p.box(0, s * 3.42, 2.2, 1.5, .07, .95, 0xFFFFFF, bev=.01); p.box(0, s * 3.37, 2.4, .5, .02, .35, RED, bev=0); p.ring(0, s * 3.1, 2.3, .24, .025, 0xF08A3C, n=14, m=5); p.lathe(0, s * 3.1, 1.95, [(.13, 0), (.23, .34)], 0xFFFFFF, n=8)
    p.ball(1.3, .9, .2, .15, 0xF08A3C, n=12); bench(p, -3.95, 0, PI / 2); [(p.cyl(sx * 3.9, sy * 3.8, 0, .06, 3.2, DARK, n=6, bev=0), p.box(sx * 3.9, sy * 3.8, 3.15, .5, .3, .15, 0xFFF3C9, bev=0, glow=True)) for sx, sy in ((1, 1), (-1, -1))]; return p


def plot_parking():
    """A small car park with trees between the bays."""
    p = P(); p.box(0, 0, 0, 8.4, 8.0, .035, 0x6B7178, bev=0)
    for i in range(5): p.box(-3.6 + i * 1.8, 2.0, .02, .08, 3.4, .025, 0xFFFFFF, bev=0); p.box(-3.6 + i * 1.8, -2.4, .02, .08, 3.0, .025, 0xFFFFFF, bev=0)
    for x, y, c, a in ((-2.7, 2.0, 0x5B9BD5, 0), (-.9, 2.0, 0xFFC63D, 0), (2.7, 2.05, RED, 0), (.9, -2.4, 0xF4F6FA, PI), (-2.7, -2.45, 0x74B84C, PI)): car(p, x, y, c, a)
    hedge(p, 0, 4.1, 8.4, .4); [hedge(p, s * 4.2, 2.0, .3, 3.6) for s in (-1, 1)]; lamp(p, 0, 3.75); lamp(p, 0, -4.0); return p


def plot_grove():
    """Trees, bushes, a winding path and mushrooms."""
    p = P(); [p.box(-4.0 + i * .9, .3 + 1.1 * math.sin(i * .75), 0, 1.15, 1.0, .03 + .006 * (i % 3), PATH, bev=0, rot=(0, 0, .6 * math.cos(i * .75))) for i in range(10)]
    for x, y, k, s in ((-3.0, 3.0, 1, 1.25), (-.6, 3.3, 0, 1.1), (2.2, 3.1, 1, 1.35), (3.6, -1.9, 2, 1.1), (.8, -2.6, 0, 1.3), (-2.2, -2.7, 1, 1.15), (-3.7, -1.3, 2, .9)): tree(p, x, y, k, s)
    r = random.Random(7)
    for i in range(12): x, y = r.uniform(-4, 4), r.choice((-1, 1)) * r.uniform(1.9, 4); p.ball(x, y, .2, r.uniform(.24, .4), GREENS[i % 3], sc=(1, 1, .8), n=8)
    for i in range(10): x, y = r.uniform(-4, 4), r.choice((-1, 1)) * r.uniform(1.8, 4); p.ball(x, y, .16, .09, PETALS[i % 5], n=6); p.cyl(x, y, 0, .02, .14, 0x5BA552, n=4, bev=0)
    bench(p, -.9, 1.75, .1); return p


# ---- Port Sol: beach, pool, palms, and things for the sea
def _parasol(p, x, y, c): p.cyl(x, y, 0, .035, 2.0, 0xFFFFFF, n=6, bev=0); [p.prism(x, y, 1.8, [(0, 0), (1.1 * math.cos(q), 1.1 * math.sin(q)), (1.1 * math.cos(q + PI / 4), 1.1 * math.sin(q + PI / 4))], .05, c if i % 2 else 0xFFFFFF, bev=0) for i in range(8) for q in (i * PI / 4,)]; p.lathe(x, y, 1.84, [(1.08, 0), (0, .3)], c, n=8)
def _towel(p, x, y, c, a=0): p.box(x, y, 0, .8, 1.6, .035, c, bev=0, rot=(0, 0, a)); p.box(x, y, .005, .5, 1.6, .035, 0xFFFFFF, bev=0, rot=(0, 0, a))


def plot_portsol_beach():
    p = P(); r = random.Random(2)
    for x, y, c in ((-2.9, 2.0, RED), (.3, 2.6, 0x4FB3BF), (3.1, 1.6, GOLD), (-1.5, -2.6, 0xFF9BD2)): _parasol(p, x, y, c); _towel(p, x - .7, y - .3, c, .1); _towel(p, x + .7, y - .2, c, -.08)
    for sx in (.4, 3.8): p.cyl(sx, -1.7, 0, .05, 1.9, WOOD2, n=6, bev=0)
    p.box(2.1, -1.7, 1.2, 3.4, .02, .05, 0xFFFFFF, bev=0); p.box(2.1, -1.7, 1.75, 3.4, .02, .05, 0xFFFFFF, bev=0); [p.box(.5 + i * .32, -1.7, 1.2, .02, .015, .6, 0xFFFFFF, bev=0) for i in range(11)]; p.ball(1.3, -2.6, .22, .2, 0xFFFFFF, n=12)
    p.box(-3.2, -.9, 0, .9, .9, .3, 0xEBCF8E, bev=.05); [(p.cyl(-3.2 + sx * .38, -.9 + sy * .38, 0, .17, .55, 0xF0D79C, n=10, bev=0), p.lathe(-3.2 + sx * .38, -.9 + sy * .38, .55, [(.18, 0), (0, .22)], 0xEBCF8E, n=10)) for sx in (-1, 1) for sy in (-1, 1)]; p.box(-3.2, -.9, .3, .02, .02, .5, DARK, bev=0); p.box(-3.08, -.9, .62, .25, .02, .16, RED, bev=0)
    palm(p, 3.6, 3.7, 1.1, 1); palm(p, -3.8, 3.6, .95, 3); p.ball(-.2, -.4, .2, .22, RED, n=12); return p


def plot_portsol_pool():
    p = P(); p.box(0, 0, 0, 8.0, 7.0, .05, 0xF9EFDC, bev=0); blob(p, 0, .2, 2.9, 1.9, .1, 0xFFFFFF, 6); blob(p, 0, .2, 2.7, 1.7, .125, 0x59C9DD, 6); blob(p, .6, .4, 1.4, .8, .135, 0x8FE3EC, 3)
    for i, c in enumerate((RED, 0x4FB3BF, GOLD, 0xFF9BD2)): x = -3.0 + i * 2.0; p.box(x, 2.9, .22, .62, 1.3, .1, c, bev=.02); p.box(x, 3.45, .28, .62, .1, .6, c, bev=.02, rot=(-.5, 0, 0)); [p.box(x + s * .25, 2.9, .05, .06, 1.1, .18, 0xFFFFFF, bev=0) for s in (-1, 1)]
    _parasol(p, -2.0, 2.7, 0x4FB3BF); _parasol(p, 2.0, 2.7, RED); p.ring(-1.0, .3, .2, .34, .13, 0xFF9BD2, n=16, m=7); p.ring(1.4, -.3, .2, .34, .13, GOLD, n=16, m=7)
    p.box(-2.9, -2.6, .05, 1.9, 1.1, 1.0, WOOD, bev=.03); p.box(-2.9, -2.6, 1.05, 2.1, 1.3, .08, WOOD3, bev=.02); [p.cyl(-2.9 + sx * .9, -2.6 + sy * .5, 1.1, .04, 1.0, WOOD2, n=6, bev=0) for sx in (-1, 1) for sy in (-1, 1)]; p.lathe(-2.9, -2.6, 2.05, [(1.6, 0), (1.5, .08), (0, .8)], 0xD9B56A, n=12); [p.cyl(-3.5 + i * .6, -3.4, .05, .15, .6, RED, n=10, bev=0) for i in range(3)]
    palm(p, 3.5, -2.8, 1.1, 2); palm(p, 3.7, 3.7, .9); return p


def plot_portsol_palms():
    p = P(); [palm(p, x, y, s, x * 2) for x, y, s in ((-2.8, 2.4, 1.2), (.4, 3.2, 1.0), (3.0, 1.2, 1.25), (-3.4, -1.8, 1.0), (.2, -1.0, 1.35), (2.8, -3.0, 1.1))]
    p.tube([(-1.9, 2.0, 1.0), (-1.0, 1.0, .62), (-.3, .1, .62), (.1, -.6, 1.0)], .22, 0xFF9BD2, m=6); r = random.Random(3); [p.ball(r.uniform(-4, 4), r.uniform(-4, 4), .1, r.uniform(.15, .35), (0xD9C79A, 0xC9B78A, 0x8FBF6A)[i % 3], sc=(1, 1, .6), n=8) for i in range(12)]; return p


def plot_portsol_pier():
    """A wooden pier on the water with a hut and a boat tied to it. Stands in the sea, its land end to the front."""
    p = P(); p.box(0, -.2, .3, 1.8, 8.6, .12, WOOD3, bev=0); [p.box(0, -4.3 + i * .6, .42, 1.8, .05, .02, WOOD, bev=0) for i in range(15)]; [p.cyl(s * .85, -3.8 + i * 1.9, -.2, .1, 1.1, WOOD2, n=8, bev=0) for s in (-1, 1) for i in range(5)]
    p.box(0, 2.7, .3, 4.2, 2.8, .13, WOOD3, bev=0); p.box(.6, 2.9, .42, 2.0, 1.7, 1.5, 0xFFFFFF, bev=.03); p.box(.6, 2.02, .42, .6, .06, 1.2, 0x4FB3BF, bev=0); lit = p.box(1.25, 2.02, .95, .5, .06, .5, 0xA9D3E6, bev=0); lit['slot'] = 3
    p.lathe(.6, 2.9, 1.9, [(1.65, 0), (0, .85)], RED, n=4, rot=(0, 0, PI / 4)); p.ring(-1.2, 2.0, .75, .28, .08, RED, rot=(PI / 2, 0, 0), n=16, m=6); lamp(p, -1.7, 3.6); p.join(boat_row(), 1.9, -1.6, 0, .1); return p


def boat_row():
    p = P(); p.prism(0, 0, .0, [(-.55, 1.1), (-.6, -.3), (0, -1.5), (.6, -.3), (.55, 1.1)], .42, 0xE4573D, bev=.03); p.prism(0, .02, .2, [(-.42, .95), (-.46, -.28), (0, -1.2), (.46, -.28), (.42, .95)], .24, WOOD3, bev=0); [p.box(0, y, .44, 1.0, .22, .05, WOOD, bev=0) for y in (-.2, .55)]; return p


def boat_sail():
    p = P(); p.prism(0, 0, .0, [(-.75, 1.7), (-.85, -.3), (0, -2.3), (.85, -.3), (.75, 1.7)], .6, 0xFFFFFF, bev=.04); p.prism(0, 0, .16, [(-.77, 1.72), (-.87, -.3), (0, -2.33), (.87, -.3), (.77, 1.72)], .13, 0x4FB3BF, bev=0); p.box(0, .6, .6, .9, 1.2, .35, WOOD3, bev=.05)
    p.cyl(0, -.2, .6, .05, 4.2, WOOD2, n=8, bev=0); p.prism(0, 0, 0, [(.1, 1.0), (1.9, 1.0), (.1, 4.6)], .05, 0xFFF3DC, bev=0, rot=(PI / 2, 0, PI / 2)); p.prism(0, -.4, 0, [(-.05, 1.1), (-1.6, 1.1), (-.05, 4.2)][::-1], .05, RED, bev=0, rot=(PI / 2, 0, PI / 2)); return p


def boat_narrow():
    """A long canal boat, painted, with flower pots on the roof."""
    p = P(); G = 0x2F5A48; p.prism(0, 0, 0, [(-3.4, .7), (-3.4, -.7), (2.9, -.7), (3.9, 0), (2.9, .7)], .55, 0x33363F, bev=.03); p.box(-.3, 0, .5, 5.2, 1.15, .75, G, bev=.04); p.box(-.3, 0, 1.25, 5.3, 1.25, .07, RED, bev=.01); [p.box(-.3, s * .59, .6, 5.0, .02, .08, GOLD, bev=0) for s in (-1, 1)]
    for i in range(5):
        for s in (-1, 1): o = p.box(-2.3 + i * 1.0, s * .585, .78, .42, .05, .32, 0xA9D3E6, bev=0); o['slot'] = 3
    for i in range(4): p.cyl(-1.9 + i * 1.1, 0, 1.32, .14, .18, TERRA, r2=.18, n=8, bev=0); p.ball(-1.9 + i * 1.1, 0, 1.6, .2, PETALS[i], n=8)
    p.cyl(1.9, 0, 1.3, .09, .45, DARK, n=8, bev=0); p.tube([(-3.1, 0, .6), (-3.5, 0, .95)], .03, GOLD, m=5); return p


# ---- Kirabashi
def _stone_lantern(p, x, y): p.cyl(x, y, 0, .26, .14, 0x9C98B4, n=8, bev=0); p.cyl(x, y, .14, .1, .6, 0x9C98B4, n=8, bev=0); p.box(x, y, .72, .36, .36, .3, 0xFFD98A, bev=0, glow=True); p.lathe(x, y, 1.02, [(.4, 0), (0, .28)], 0x7F7A9C, n=6)


def plot_kirabashi_temple():
    """A raked stone garden with a small red pagoda and a koi pond."""
    p = P(); p.box(0, 0, 0, 8.2, 8.0, .05, 0xE9E4DA, bev=0); [p.box(1.9, -3.4 + i * .3, .03, 3.6, .05, .035, 0xCFC8BC, bev=0) for i in range(9)]
    for x, y, r in ((1.2, -2.4, .4), (2.4, -1.7, .28), (3.0, -2.8, .22)): p.ball(x, y, .12, r, 0x8E8AA0, sc=(1.2, 1, .8), n=10)
    for k in range(3):
        s = 1 - k * .22; z = .15 + k * 1.15; p.box(-1.9, 1.9, z, 2.1 * s, 2.1 * s, .85, 0xF4EADB, bev=0); [p.box(-1.9 + sx * 1.02 * s, 1.9 + sy * 1.02 * s, z, .14, .14, .85, RED, bev=0) for sx in (-1, 1) for sy in (-1, 1)]; p.box(-1.9, 1.9 - 1.06 * s, z + .05, .6 * s, .05, .65, 0xFFD98A, bev=0, glow=True); p.lathe(-1.9, 1.9, z + .85, [(2.05 * s, 0), (1.95 * s, .08), (.7 * s, .42)], 0x4B5470, n=4, rot=(0, 0, PI / 4))
    p.lathe(-1.9, 1.9, 3.75, [(.8, 0), (0, .5)], 0x4B5470, n=4, rot=(0, 0, PI / 4)); p.cyl(-1.9, 1.9, 4.2, .04, .7, GOLD, n=6, bev=0); p.box(-1.9, 1.9, 0, 2.6, 2.6, .18, 0x9C98B4, bev=.03)
    blob(p, 2.3, 2.0, 1.6, 1.4, .09, 0x9C98B4, 3); blob(p, 2.3, 2.0, 1.4, 1.2, .11, WATER, 3); [p.ball(2.3 + .7 * math.cos(i * 1.7), 2.0 + .6 * math.sin(i * 1.7), .12, .12, (0xF08A3C, 0xFFFFFF, RED)[i % 3], sc=(.6, 1.4, .3), rot=(0, 0, i), n=7) for i in range(5)]
    _stone_lantern(p, .2, 3.2); _stone_lantern(p, -3.4, -.6); tree(p, 3.4, .1, 3, .9); tree(p, -3.0, -2.9, 3, 1.1); [p.box(-.9 - i * .15, -3.4 + i * .85, .04, .6, .55, .06, 0x9C98B4, bev=.02) for i in range(5)]; return p


def plot_kirabashi_arcade():
    """A paved corner with lit game machines, a big screen and tables."""
    p = P(); p.box(0, 0, 0, 8.4, 8.0, .04, 0x8C86AE, bev=0); [p.box(-3.6 + i * 1.2 + .6 * (j % 2), -3.4 + j * 1.2, .02, .5, .5, .03, (0xFF9BD2, 0x8CF0F0)[(i + j) % 2], bev=0) for i in range(6) for j in range(6)]
    p.box(0, 3.5, 0, 4.4, .4, 3.4, 0x2E2750, bev=.05); p.box(0, 3.27, 1.0, 4.0, .05, 2.1, 0x6FE8F2, bev=0, glow=True); p.ball(-.8, 3.2, 1.9, .55, 0xFF7AC2, sc=(1, .1, 1), n=16, glow=True); p.box(1.0, 3.22, 1.4, 1.0, .05, .9, 0xFFD36B, bev=.02, glow=True)
    for i, c in enumerate((0xFF7AC2, 0x6FE8F2, 0xFFD36B)): x = -3.4; y = -2.4 + i * 1.6; p.box(x, y, 0, .8, 1.0, .75, c, bev=.05); p.box(x, y, .75, .76, .96, .85, 0xD8F7FA, bev=0, glow=True); p.box(x, y, 1.6, .84, 1.04, .2, c, bev=.04); [p.ball(x + .2, y - .25 + k * .25, .9, .13, PETALS[k], n=7) for k in range(3)]
    for x, y in ((1.2, -1.6), (2.8, .4), (.8, .9)): p.cyl(x, y, 0, .05, .7, DARK, n=6, bev=0); p.cyl(x, y, .7, .45, .05, 0xF4F6FA, n=16, bev=0); [p.cyl(x + .7 * math.cos(a), y + .7 * math.sin(a), 0, .18, .42, c, n=10, bev=0) for a, c in ((.5, RED), (2.6, 0x5B4FA0), (4.7, 0x4FB3BF))]
    lamp(p, 3.7, -3.5); tree(p, 3.6, 3.2, 3, 1.0); return p


def plot_kirabashi_bamboo():
    p = P(); r = random.Random(6); path(p, 0, 0, 1.6, 8.8, 0xC9C3DA)
    for i in range(46):
        x, y = r.choice((-1, 1)) * r.uniform(1.4, 4.0), r.uniform(-4, 4); h = r.uniform(2.6, 4.2); p.cyl(x, y, 0, .06, h, (0x7FB069, 0x94C27A)[i % 2], n=6, bev=0)
        for k in range(3): p.box(x + r.uniform(-.2, .2), y + r.uniform(-.2, .2), h * (.7 + k * .13), .7, .18, .03, (0x6DB65B, 0x5BA552)[k % 2], bev=0, rot=(r.uniform(-.3, .3), .3, r.uniform(0, 6)))
    for y in (-3, 0, 3): _stone_lantern(p, 1.05, y)
    return p


# ---- Alpenhof
def plot_alpenhof_rink():
    p = P(); p.box(0, 0, 0, 7.8, 6.4, .06, SNOW, bev=0); p.box(0, 0, .03, 7.0, 5.6, .05, 0xBFE6F5, bev=0); [p.ring(x, y, .075, r, .02, 0xFFFFFF, n=22, m=3, sc=(1, 1, .3)) for x, y, r in ((-1.2, .4, 1.4), (1.6, -.6, 1.0), (.4, .9, .7))]
    for x, y, w, d in ((0, 2.95, 7.4, .2), (3.65, 0, .2, 6), (-3.65, 0, .2, 6), (-2.3, -2.95, 2.8, .2), (2.3, -2.95, 2.8, .2)): p.box(x, y, 0, w, d, .7, 0xF4F6FA, bev=.03); p.box(x, y, .68, w + .04, d + .06, .08, RED, bev=0)
    for sx in (-1, 1):
        for sy in (-1, 1): p.cyl(sx * 3.65, sy * 2.95, 0, .06, 3.0, 0x7E5230, n=6, bev=0)
    for a, b in (((-3.65, -2.95), (3.65, 2.95)), ((-3.65, 2.95), (3.65, -2.95))): f = lambda t: 3.0 - .8 * (1 - (2 * t - 1) ** 2); p.tube([(a[0] + (b[0] - a[0]) * i / 10, a[1] + (b[1] - a[1]) * i / 10, f(i / 10)) for i in range(11)], .015, DARK, m=3); [p.ball(a[0] + (b[0] - a[0]) * (i + .5) / 12, a[1] + (b[1] - a[1]) * (i + .5) / 12, f((i + .5) / 12) - .08, .08, (BULB, 0xFF7A5C)[i % 2], n=6, glow=True) for i in range(12)]
    bench(p, 0, 3.6, 0); small(pine_snow, p, -3.6, 3.9, .7); small(pine_snow, p, 3.7, 3.9, .6); return p


def plot_alpenhof_firs():
    p = P(); [small(pine_snow, p, x, y, s, x) for x, y, s in ((-3.0, 2.8, 1.3), (-.2, 3.2, 1.0), (2.8, 2.6, 1.45), (-1.6, .2, 1.1), (1.6, -.4, 1.25), (-3.3, -2.6, 1.0), (.2, -3.0, 1.4), (3.5, -2.8, .95))]
    r = random.Random(4); [p.lathe(r.uniform(-4, 4), r.uniform(-4, 4), 0, [(0, .3), (.4, .24), (.75, 0)], SNOW, n=10) for i in range(8)]; [p.cyl(-.9 + i * .28, -1.2, .12, .13, .9, WOOD2, n=8, bev=0, rot=(PI / 2, 0, 0)) for i in range(3)]; p.cyl(-.6, -1.2, .36, .13, .9, WOOD, n=8, bev=0, rot=(PI / 2, 0, 0)); return p


def plot_alpenhof_hill():
    """A sledging hill with flags and two sledges."""
    p = P(); p.lathe(0, 1.0, 0, [(0, 2.3), (.8, 2.2), (1.9, 1.5), (3.0, .55), (4.0, 0)], SNOW, n=26); p.lathe(-2.2, -1.6, 0, [(0, .9), (.8, .7), (1.8, 0)], 0xEDF5FA, n=18)
    for i in range(5): z = 1.9 - i * .42; y = -.35 - i * .55; [(p.cyl(s * (.7 + i * .1), y, max(0, z - .3), .03, .9, WOOD2, n=5, bev=0), p.box(s * (.7 + i * .1) + .16, y, max(0, z - .3) + .66, .32, .02, .2, (RED, 0x3E6FA0)[i % 2], bev=0)) for s in (-1, 1)]
    for x, y, z, a, c in ((.1, -1.0, 1.5, .55, RED), (1.6, -3.3, .1, 0, 0x3F7F5A)): p.box(x, y, z, .5, 1.1, .08, c, bev=.02, rot=(a, 0, 0)); [p.box(x + s * .2, y, z - .12, .05, 1.2, .08, WOOD2, bev=0, rot=(a, 0, 0)) for s in (-1, 1)]
    small(pine_snow, p, -3.5, 3.2, 1.0); small(pine_snow, p, 3.6, 3.4, 1.15); p.cyl(0, 1.0, 2.25, .05, 1.6, WOOD2, n=6, bev=0); p.box(.4, 1.0, 3.4, .8, .03, .45, RED, bev=0); return p


# ---- Bellacosta
def plot_bellacosta_vines():
    p = P(); r = random.Random(3)
    for k in range(5):
        x = -3.4 + k * 1.7; [p.box(x, -3.6 + i * 1.8, 0, .1, .1, 1.35, WOOD2, bev=0) for i in range(5)]; [p.box(x, 0, z, .025, 7.3, .025, 0xC9B78A, bev=0) for z in (.7, 1.25)]
        for i in range(10): y = -3.4 + i * .75; p.ball(x, y, 1.0 + r.uniform(-.1, .1), .38, (0x6E9A56, 0x7FAE62, 0x5F8F4C)[i % 3], sc=(.7, 1.1, .85), n=8); (i % 2 == 0 and [p.ball(x - .26, y + q * .09, .82 - (q % 2) * .1, .07, 0x7A4E9C, n=5) for q in range(3)])
    p.lathe(.85, -3.9, 0, [(0, 0), (.3, 0), (.38, .35), (.3, .7), (0, .7)], 0x9A6238, n=14); return p


def plot_bellacosta_boules():
    """A boules court between cypresses, with a long lunch table."""
    p = P(); p.box(0, -1.4, 0, 7.2, 3.4, .05, 0xD9B98A, bev=0); [p.box(0, -1.4 + s * 1.75, 0, 7.4, .16, .22, WOOD, bev=0) for s in (-1, 1)]; [p.box(s * 3.65, -1.4, 0, .16, 3.6, .22, WOOD, bev=0) for s in (-1, 1)]
    for x, y, c in ((1.5, -1.0, STEEL2), (1.9, -1.6, STEEL2), (2.2, -1.1, 0xC98A52), (1.2, -1.8, 0xC98A52), (1.8, -1.25, RED)): p.ball(x, y, .15, .11 if c != RED else .06, c, n=9)
    p.box(0, 2.3, .72, 4.6, 1.0, .07, 0xFFFFFF, bev=.01); [p.box(x, 2.3, 0, .1, .7, .72, WOOD2, bev=0) for x in (-1.9, 0, 1.9)]; [p.box(0, 2.3 + s * .95, .4, 4.4, .34, .07, WOOD, bev=0) for s in (-1, 1)]; [p.box(x, 2.3 + s * .95, 0, .08, .3, .4, WOOD2, bev=0) for s in (-1, 1) for x in (-1.8, 1.8)]
    for i in range(5): x = -1.8 + i * .9; p.cyl(x, 2.05, .79, .16, .02, 0xDB7D50, n=12, bev=0); p.cyl(x, 2.55, .79, .16, .02, 0xDB7D50, n=12, bev=0)
    p.cyl(-.4, 2.3, .79, .06, .3, 0x4F8A48, n=8, bev=0); p.lathe(.5, 2.3, .79, [(0, 0), (.1, 0), (.22, .12), (0, .1)], 0xFFF3DC, n=12); [p.ball(.5 + .09 * math.cos(i * 2), 2.3 + .09 * math.sin(i * 2), .95, .08, 0xFFDD3C, n=7) for i in range(3)]
    for x in (-3.8, 3.8): p.cyl(x, 2.3, 0, .05, 2.6, WOOD2, n=6, bev=0)
    f = lambda t: 2.6 - .4 * (1 - (2 * t - 1) ** 2); p.tube([(-3.8 + 7.6 * i / 10, 2.3, f(i / 10)) for i in range(11)], .015, DARK, m=3); [p.ball(-3.8 + 7.6 * (i + .5) / 12, 2.3, f((i + .5) / 12) - .07, .07, BULB, n=6, glow=True) for i in range(12)]
    small(tree_cypress, p, -3.7, 3.8, 1.0); small(tree_cypress, p, 3.7, 3.8, 1.1); small(tree_cypress, p, 0, 4.0, .9); return p


def plot_bellacosta_olives():
    p = P(); [tree(p, x, y, 4, s) for x, y, s in ((-2.8, 2.6, 1.0), (.3, 2.8, 1.1), (3.1, 2.3, .95), (-3.2, -.4, 1.05), (2.6, -1.0, 1.1), (-.6, -2.9, 1.0))]
    r = random.Random(9); [p.ball(r.uniform(-4, 4), r.uniform(-4, 4), .16, .2, (0x9C86C8, 0xB79AF0)[i % 2], sc=(1, 1, 1.1), n=6) for i in range(26)]
    p.box(.2, .0, 0, 3.0, .45, .6, 0xD9C7A2, bev=.06, rot=(0, 0, .2)); p.lathe(3.2, -3.2, 0, [(0, 0), (.25, 0), (.45, .45), (.3, .85), (.36, 1.0), (0, .95)], TERRA, n=14); p.lathe(-3.4, -3.2, 0, [(0, 0), (.2, 0), (.36, .36), (.24, .7), (.3, .82), (0, .78)], TERRA, n=14); return p


# ---- Rivermouth
def plot_rivermouth_willows():
    """Weeping willows over long grass, with a bench and a swan."""
    p = P(); r = random.Random(4)
    for x, y, s in ((-2.5, 1.9, 1.25), (2.3, 2.6, 1.05), (1.4, -2.2, 1.2)):
        q = P(); q.cyl(0, 0, 0, .2, 1.9, TRUNK, r2=.13, n=8, bev=0); q.ball(0, 0, 2.35, .95, 0x9BBF6A, sc=(1, 1, .75), n=14)
        for i in range(16): a = i * PI / 8; R = .85 + .12 * (i % 2); q.tube([(R * .8 * math.cos(a), R * .8 * math.sin(a), 2.5), (R * 1.12 * math.cos(a), R * 1.12 * math.sin(a), 1.9), (R * 1.16 * math.cos(a), R * 1.16 * math.sin(a), .85 + .3 * (i % 3) * .5)], .13, (0xA9CC78, 0x8FB560)[i % 2], r2=.05, m=5)
        p.join(q, x, y, 0, x, s)
    for i in range(30): x, y = r.uniform(-4.1, 4.1), r.uniform(-4.1, 4.1); p.lathe(x, y, 0, [(.13, 0), (0, r.uniform(.3, .55))], (0x6DB65B, 0x7FC66A, 0x9BBF6A)[i % 3], n=5)
    bench(p, -1.4, -2.9, PI, 0x2F5A48); lamp(p, -3.2, -3.1); beds(p, 3.2, -.3, 1.0, 1.6, 14, 5, (0xFF9BD2, 0xFFFFFF, 0xB79AF0)); return p


def plot_rivermouth_quay():
    """A stretch of stone quay along the river: bollards, crates, a crane. The water side is the back."""
    p = P(); p.box(0, .0, 0, 9.0, 3.0, .12, 0x8FA1AA, bev=0); [p.box(-4.2 + i * 1.2, 0, .1, .04, 3.0, .03, 0x75868F, bev=0) for i in range(8)]; p.box(0, 1.45, 0, 9.0, .3, .26, 0xB9C4C9, bev=0)
    for x in (-3.4, 0, 3.4): p.cyl(x, 1.1, .1, .14, .4, 0x33363F, n=10, bev=0); p.cyl(x, 1.1, .46, .2, .1, 0x33363F, n=10, bev=0)
    for x, y, z in ((-2.2, -.4, .1), (-1.5, -.3, .1), (-1.9, -.4, .7)): p.box(x, y, z, .62, .6, .58, WOOD, bev=.02); p.box(x, y, z + .24, .65, .63, .08, WOOD2, bev=0)
    p.lathe(2.1, -.4, .1, [(0, 0), (.26, 0), (.33, .35), (.26, .75), (0, .75)], 0x9A6238, n=12); lamp(p, 1.0, -.9); bench(p, -3.6, -.6, PI, 0x2F5A48); p.box(3.5, -.3, .1, .8, .8, .3, 0x5C6B75, bev=.03); p.box(3.5, -.3, .4, .22, .22, 2.4, 0xC94B36, bev=.02); p.box(3.5, .5, 2.6, .18, 2.4, .18, 0xC94B36, bev=.02); p.box(3.5, 1.6, 1.5, .03, .03, 1.1, DARK, bev=0); p.box(3.5, 1.6, 1.1, .5, .5, .4, WOOD, bev=.02); return p


MODELS = {k: f for k, f in list(globals().items()) if k.startswith(('plot_', 'boat_'))}
