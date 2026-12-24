"""Dishes: more cafe, American and Japanese."""
from food_parts import *
from kit import _segs
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3000

PASTRY, PASTRY2, GOLDEN, TOAST = 0xE09A40, 0xC4742A, 0xF2B44A, 0xD08A38
CUSTARD, CREAMY, INK, NORI = 0xFFD650, 0xFFF4DA, 0x4A4650, 0x24483A
BLUE, BAMBOO, BAMBOO2, SCALLION, GINGER = 0x3D6FB4, 0xD9AE62, 0xA97B3C, 0x7DBE55, 0xF0587A
SAUCE, MAYO, BONE, TOMATO = 0x6A2412, 0xFFF6D0, 0xFFF0D2, 0xE8382C


class P(P):
    """Fewer sides than the kit's defaults: these dishes are crowded with small pieces."""

    def box(self, *a, seg=1, **k):
        return super().box(*a, seg=seg, **k)

    def ball(self, x, y, z, r, c, sc=(1, 1, 1), rot=(0, 0, 0), n=None, **k):
        n = n or _segs(r, None)
        n = 6 if n <= 8 else max(8, int(n * .8)) if r > .03 else 7
        return super().ball(x, y, z, r, c, sc=sc, rot=rot, n=n, **k)

    def ring(self, x, y, z, R, r, c, rot=(0, 0, 0), n=None, m=8, sc=(1, 1, 1), **k):
        n = n or _segs(R, None)
        return super().ring(x, y, z, R, r, c, rot=rot, n=24 if n >= 24 else max(8, n - 2), m=min(m, 5), sc=sc, **k)

    def cyl(self, x, y, z, r, h, c, n=None, **k):
        n = n or _segs(max(r, k.get('r2') or r), None)
        return super().cyl(x, y, z, r, h, c, n=min(n, 24), **k)


# ---- shared bits -------------------------------------------------------------------------------------------------

def arcpts(r, a0, a1, n, cx=0, cy=0):
    return [(cx + r * math.cos(a0 + (a1 - a0) * i / n), cy + r * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]


def nub(p, x, y, z, r, c, sc=(1, 1, 1), rot=(0, 0, 0)):
    """A tiny cheap ball (crumbs, kernels, berries): z = its middle."""
    p.lathe(x, y, z, [(0, -r), (r * .85, -r * .5), (r * .85, r * .5), (0, r)], c, n=6, sc=sc, rot=rot)


def berry(p, x, y, z, r, c=0xD6243C, cap=True):
    """A strawberry standing on its tip's end, or a plain round berry."""
    p.ball(x, y, z, r, c, sc=(1, 1, 1.05), n=8)
    if cap: nub(p, x, y, z + r * .98, r * .7, 0x4FA83E, sc=(1.2, .7, .3), rot=(0, 0, x * 11))


def mint(p, x, y, z, a=0, s=.07):
    for d in (-.6, .6):
        leaf(p, x + s * .8 * math.cos(a + d), y + s * .8 * math.sin(a + d), z, s, 0x4FB03A, a + d, .1)


def rings(p, z, spots, c=SCALLION, R=.022, r=.01):
    for x, y in spots: p.ring(x, y, z, R, r, c, n=8, m=5)


def chopsticks(p, x, y, z, a=0, c=WOOD2, L=.82):
    ux, uy = math.cos(a), math.sin(a)
    for s in (-.028, .028):
        p.tube([(x - uy * s - ux * L / 2, y + ux * s - uy * L / 2, z), (x - uy * s * .7 + ux * L / 2, y + ux * s * .7 + uy * L / 2, z)], .02, c, m=6, r2=.012)


# ---- cafe --------------------------------------------------------------------------------------------------------

def quiche():
    p = P(); z = plate(p, .6, 0x3F8F86, rim=CREAMY)
    R, gap0, gap1 = .4, -2.0, -1.12

    def part(a0, a1, dx, dy, seed):
        n = max(5, int((a1 - a0) * 3.2))
        p.prism(dx, dy, z, [(0, 0)] + arcpts(R - .02, a0, a1, n), .045, PASTRY2, bev=.008)
        p.prism(dx, dy, z + .045, [(0, 0)] + arcpts(R - .045, a0, a1, n), .11, CUSTARD, bev=.006)
        ring = arcpts(R, a0, a1, n) + arcpts(R - .06, a1, a0, n)
        p.prism(dx, dy, z + .01, ring, .17, PASTRY, bev=.014)
        k = max(2, int((a1 - a0) * R / .15))
        for i in range(k):
            a = a0 + (a1 - a0) * (i + .5) / k
            p.ball(dx + (R - .026) * math.cos(a), dy + (R - .026) * math.sin(a), z + .185, .064, GOLDEN, sc=(1, .85, .7), rot=(0, 0, a), n=8)
        r = random.Random(seed)
        top = z + .155
        for i in range(int((a1 - a0) * 3.3)):
            a, q = r.uniform(a0 + .15, a1 - .15), r.uniform(.08, R - .12)
            x, y = dx + q * math.cos(a), dy + q * math.sin(a)
            k = i % 4
            if k in (0, 2): p.box(x, y, top - .006, .07, .045, .02, 0x3F8F3A, bev=0, rot=(0, 0, r.uniform(0, 3)))
            elif k == 1: p.ball(x, y, top, .042, 0xF0A020, sc=(1.2, 1, .2), n=7)
            else: p.box(x, y, top - .006, .05, .04, .022, TOMATO, bev=0, rot=(0, 0, r.uniform(0, 3)))
        for a, nx in ((a0, -1), (a1, 1)):      # filling seen on the cut faces
            ex, ey = -math.sin(a) * nx, math.cos(a) * nx
            for q, h, c in ((.1, .075, 0x3F8F3A), (.19, .12, TOMATO), (.27, .085, 0x3F8F3A)):
                p.box(dx + q * math.cos(a) + ex * .001, dy + q * math.sin(a) + ey * .001, z + h, .05, .012, .036, c, bev=0, rot=(0, 0, a))

    part(gap1, gap0 + 2 * math.pi, 0, .05, 3)
    am = (gap0 + gap1) / 2
    part(gap0 + .02, gap1 - .02, math.cos(am) * .17 + .05, math.sin(am) * .17 + .05, 8)
    for x, y, a in ((-.4, -.3, .5), (.44, -.22, 2.4)): mint(p, x, y, .075, a, .075)
    return p


def club_sandwich():
    p = P(); z = board(p, 1.2, .86, WOOD2)

    def tri(s, dx=0, dy=0):
        return [(-.29 * s + dx, -.17 * s + dy), (.29 * s + dx, -.17 * s + dy), (0 + dx, .27 * s + dy)]

    def stack(x, y, a, pick):
        q = P()
        def layer(h, th, c, s=1.0, bev=.008):
            q.prism(0, 0, h, tri(s), th, c, bev=bev)
        h = 0
        layer(h, .065, TOAST, 1.0, .018); h += .065
        layer(h, .006, 0xFFE6B0, .94, 0); h += .006
        # lettuce, frilly
        layer(h, .03, 0x6FBF48, 1.08); h += .03
        for i in range(9):
            t = i / 8
            q.ball(-.28 + .56 * t, -.18, h - .016 + .014 * (i % 2), .052, 0x8FD05A, sc=(1.1, .7, .3), rot=(0, .3 if i % 2 else -.3, 0), n=7)
        layer(h, .05, TOMATO, 1.04); h += .05
        layer(h, .06, TOAST, 1.0, .014); h += .06
        layer(h, .055, 0xFFF0CF, 1.03, .014); h += .055                      # chicken
        for i in range(4):                                                    # bacon, wavy
            q.box(-.21 + i * .14, -.174, h + .004 * (i % 2) - .004, .15, .06, .034, 0xB03A28 if i % 2 else 0xC8503A, bev=.01, rot=(0, .14 if i % 2 else -.14, 0))
        layer(h, .026, 0xC8503A, .99); h += .026
        layer(h, .028, 0x6FBF48, 1.07); h += .028
        layer(h, .07, TOAST, 1.0, .022); h += .07
        layer(h - .004, .012, GOLDEN, .8, .004)
        q.cyl(0, 0, h - .05, .012, .2, WOOD3, n=6, bev=0)
        q.ball(0, 0, h + .17, .046, pick, n=10)
        q.ball(0, 0, h + .215, .022, 0xFFF0A0, n=6)
        p.join(q, x, y, z, a)

    stack(-.27, .1, -.16, 0x5E8A20)
    stack(.27, .04, .2, TOMATO)
    for i, (x, y, a) in enumerate(((-.12, -.28, .3), (.0, -.31, -.5), (.12, -.27, .9), (-.02, -.25, 1.8))):
        p.ball(x, y, z + .02 + i * .012, .085, 0xFFCF4A, sc=(1.15, .85, .14), rot=(.15, .1, a), n=10)
    p.cyl(.47, -.28, z, .07, .07, PLATE, n=14, bev=.012); p.cyl(.47, -.28, z + .062, .056, .014, MAYO, n=14, bev=0)
    return p


def cheese_bagel():
    p = P(); z = board(p, 1.04, .88, 0x3F6E7A)
    p.box(0, 0, z - .004, .9, .74, .016, 0xF4EFE6, bev=0, rot=(0, 0, .06))
    z += .012
    BG, BG2 = 0xD98A30, 0xE8A040
    p.ring(-.05, .03, z + .08, .25, .115, BG2, n=26, m=8, sc=(1, 1, .75))
    R = .25
    def wave(q, rr, h, wob, ph):
        pts = []
        for i in range(31):
            a = i * 2 * math.pi / 30
            d = q + wob * math.sin(9 * a + ph)
            pts.append((-.05 + d * math.cos(a), .03 + d * math.sin(a), h + wob * .7 * math.sin(7 * a + ph)))
        p.tube(pts, rr, 0xFFFDF4, m=8, close=False)
    wave(R + .085, .062, z + .155, .016, 0)
    wave(R - .085, .042, z + .155, .008, 2)
    p.ring(-.05, .03, z + .15, R, .1, 0xFFFDF4, n=26, m=8, sc=(1, 1, .55))
    top = z + .235
    p.ring(-.05, .03, top, R, .112, BG, n=26, m=8, sc=(1, 1, .8))
    r = random.Random(4)
    for i in range(34):
        a = i * 2.39996; d = r.uniform(-.065, .065)
        h = top + .8 * math.sqrt(.112 ** 2 - d * d) * .97
        p.box(-.05 + (R + d) * math.cos(a), .03 + (R + d) * math.sin(a), h - .008, .045, .022, .016, 0xFFF4D0, bev=0, rot=(0, 0, r.uniform(0, 3)))
    # knife with a dab
    p.box(.39, -.04, z, .075, .34, .022, STEEL, bev=.01, rot=(0, 0, -.12))
    p.box(.355, -.31, z, .075, .22, .05, WOOD2, bev=.022, rot=(0, 0, -.12))
    p.ball(.396, .03, z + .03, .05, 0xFFFDF4, sc=(.8, 1.5, .5), rot=(0, 0, -.12), n=10)
    for x, y in ((-.39, -.3), (-.33, -.32), (-.36, -.26)): p.ring(x, y, z + .012, .026, .012, 0x5FB84A, n=8, m=5)
    return p


def croissant():
    p = P(); z = plate(p, .53, 0x3D6FB4, rim=CREAMY)
    p.ring(0, 0, .068, .4, .008, CREAMY, n=28, m=5)
    # folds along a crescent, biggest in the middle, each one lapping over the next
    R, cy = .31, -.17
    for da, r, lift in ((0, .19, .03), (.42, .158, .012), (.82, .122, 0), (1.14, .086, 0)):
        for s in ((1,) if da == 0 else (-1, 1)):
            a = math.pi / 2 + s * da
            x, y = R * math.cos(a), cy + R * math.sin(a)
            h = z + r * .72 + lift
            tan = a + math.pi / 2 - s * (.32 if da else 0)
            sx = .7 if da == 0 else .68
            p.ball(x, y, h, r, 0xF2A83C, sc=(sx, 1.15, .86), rot=(0, 0, tan), n=18)
            p.ball(x, y, h + r * .36, r * .8, 0xC87020 if da else 0xD27C24, sc=(sx * .55, 1.2, .72), rot=(0, 0, tan), n=14)
    for s in (-1, 1):
        a0 = math.pi / 2 + s * 1.2
        pts = [(R * math.cos(a0 + s * t), cy + R * math.sin(a0 + s * t), z + .058 - t * .05) for t in (0, .17, .32, .46)]
        p.tube(pts, .062, 0xD98428, m=8, r2=.016)
    p.cyl(.02, -.27, z, .1, .06, CREAMY, n=16, bev=.012); p.cyl(.02, -.27, z + .052, .08, .016, 0xD0283C, n=16, bev=0)
    p.ball(.0, -.26, z + .072, .03, 0xE84A5A, sc=(1.2, 1, .5), n=8)
    return p


def cheesecake():
    p = P(); z = plate(p, .54, 0x35506E, rim=0xF4EFE6)
    A = [(-.36, -.17), (.33, -.19), (.35, .0), (.33, .19), (.24, .3)]   # tip to the left, curved back at the right

    A = [(u * math.cos(.3) - v * math.sin(.3), u * math.sin(.3) + v * math.cos(.3)) for u, v in A]

    def inset(s):
        return [(u * s, v * s) for u, v in A]

    p.prism(0, -.03, z, A, .07, 0xB8702A, bev=.014)
    p.prism(0, -.03, z + .07, inset(.975), .245, 0xFFEBAA, bev=.012)
    p.prism(0, -.03, z + .315, A, .04, 0xC81E46, bev=.012)
    (ax, ay), (bx, by) = A[0], A[1]
    for t, h in ((.2, .09), (.43, .05), (.66, .12), (.86, .06)):
        p.ball(ax + (bx - ax) * t, ay + (by - ay) * t - .03, z + .315 - h / 2, .028, 0xC81E46, sc=(1, .55, h / .05), rot=(0, 0, math.atan2(by - ay, bx - ax)), n=8)
    top = z + .355
    berry(p, .2, .02, top + .075, .085)
    berry(p, .02, -.07, top + .065, .07)
    for x, y in ((.08, .08), (.24, .17), (-.1, -.1), (.13, -.11)):
        p.ball(x, y, top + .032, .045, 0x3E3A8E, n=10); p.ball(x, y, top + .072, .014, 0x8A86D0, sc=(1, 1, .5), n=6)
    mint(p, .09, -.01, top + .02, 2.6, .065)
    for x, y, r in ((-.3, .2, .05), (-.2, .3, .03), (-.38, .11, .022)):
        p.ball(x, y, z + .004, r, 0xC81E46, sc=(1.3, 1, .22), n=10)
    berry(p, .26, -.34, z + .055, .06)
    return p


def brownie():
    p = P(); z = board(p, 1.12, .84, WOOD3)
    p.box(-.1, .02, z - .003, .72, .68, .012, 0xF4EFE6, bev=0, rot=(0, 0, -.08))
    z += .008
    B, TOPC = 0x4A2414, 0x7A4024

    def square(x, y, h, rz, seed):
        q = P()
        q.box(0, 0, 0, .34, .34, .15, B, bev=.03)
        r = random.Random(seed)
        for i, (u, v) in enumerate(((-.08, -.075), (.08, -.085), (-.085, .08), (.075, .07), (.0, .0))):
            s = .062 if i < 4 else .05
            out = [(s * r.uniform(.9, 1.45) * math.cos(k * 1.2566 + i), s * r.uniform(.9, 1.45) * math.sin(k * 1.2566 + i)) for k in range(5)]
            q.prism(u, v, .146 + i * .001, out, .014, TOPC, bev=.004)
        p.join(q, x, y, h, rz)

    square(-.26, .12, z, .12, 1)
    square(.1, .16, z, -.14, 2)
    square(-.11, .1, z + .162, .5, 3)
    square(-.18, -.22, z, -.3, 4)
    def walnut(x, y, h, a):
        for d in (-.022, .022):
            p.ball(x - d * math.sin(a), y + d * math.cos(a), h, .042, 0xD99A52, sc=(1.25, .72, .8), rot=(0, 0, a), n=8)
    walnut(-.14, .09, z + .35, .4); walnut(-.04, .15, z + .34, 2.0); walnut(-.18, -.22, z + .19, 1.1)
    walnut(.06, -.33, z + .03, .2); walnut(-.45, -.15, z + .03, 2.3)
    p.cyl(.31, -.17, z, .13, .045, TEAL, r2=.17, n=20, bev=.012)
    p.ball(.31, -.17, z + .15, .135, 0xFFEEB4, n=18)
    for i in range(9): a = i * .698; p.ball(.31 + .11 * math.cos(a), -.17 + .11 * math.sin(a), z + .085, .045, 0xFFEEB4, n=8)
    p.tube([(.21, -.19, z + .235), (.27, -.2, z + .283), (.33, -.16, z + .29), (.39, -.17, z + .25), (.43, -.19, z + .185)], .016, CHOC, m=6)
    mint(p, .31, -.14, z + .288, 1.2, .05)
    return p


def banana_bread():
    p = P(); z = board(p, 1.24, .82, 0x9A5C34)
    p.box(.69, 0, .004, .18, .15, .052, 0x9A5C34, bev=.022)
    CR, CRUMB = 0x9A4E1C, 0xF2C266

    def profile(s):
        return [(-.17 * s, 0), (.17 * s, 0), (.175 * s, .2), (.22 * s, .235), (.19 * s, .3), (.1 * s, .345), (0, .36), (-.1 * s, .345), (-.19 * s, .3), (-.22 * s, .235), (-.175 * s, .2)]

    up = (math.pi / 2, 0, math.pi / 2)   # outline stands upright, pulled along x

    def slab(x, y, h, th, c, s, bev):
        out = [(u, v - .18) for u, v in profile(s)]
        p.prism(x, y, h + .18 - th / 2, out, th, c, rot=up, bev=bev)

    keep, p = p, P()
    slab(-.2, .1, z, .56, CR, 1.0, .028)
    p.prism(.083, .1, z + .18 - .006, [(u * .86, (v - .18) * .86) for u, v in profile(1)], .014, CRUMB, rot=up, bev=0)
    for u, v in ((-.07, .1), (.06, .2), (-.03, .27), (.08, .09)):
        p.ball(.089, .1 + u, z + v, .026, 0x7A4020, sc=(.3, 1.2, .8), n=8)
    for i, x in enumerate((-.38, -.23, -.08)):
        p.cyl(x, .1 + .025 * (-1) ** i, z + .352, .07, .024, 0xFFE79A, rot=(0, -.06 * (i - 1), 0), n=16, bev=.007)
        for k in range(3):
            a = k * 2.1 + i
            p.ball(x + .02 * math.cos(a), .1 + .025 * (-1) ** i + .02 * math.sin(a), z + .377, .01, 0x9A6A22, sc=(1, 1, .5), n=6)

    loaf, p = p, keep
    c, sn = math.cos(-.5), math.sin(-.5)
    p.join(loaf, -.2 - (c * -.2 - sn * .1), .09 - (sn * -.2 + c * .1), 0, -.5)
    def lying(x, y, rz, h):
        q = P()
        q.prism(0, 0, 0, [(u, v - .18) for u, v in profile(.95)], .075, CR, bev=.018)
        q.prism(0, 0, .068, [(u * .8, (v - .18) * .8) for u, v in profile(.95)], .012, CRUMB, bev=0)
        for u, v in ((-.07, -.07), (.06, .02), (-.04, .08), (.07, -.1)):
            q.ball(u, v, .081, .022, 0x8A4A22, sc=(1.2, .9, .25), n=8)
        p.join(q, x, y, h, rz)

    lying(.37, .06, -.35, z)
    lying(.2, -.19, .25, z + .078)
    p.cyl(-.3, -.27, z, .082, .03, 0xFFE79A, n=16, bev=.008); p.ball(-.3, -.27, z + .033, .025, 0xC89A3A, sc=(1, 1, .2), n=8)
    p.cyl(-.14, -.3, z, .08, .03, 0xFFE79A, n=16, bev=.008); p.ball(-.14, -.3, z + .033, .025, 0xC89A3A, sc=(1, 1, .2), n=8)
    return p


def matcha_latte():
    p = P()
    x, y = -.09, .08
    CUP, MILK, ART = 0xE8708A, 0x9CC452, 0xF6FADC
    p.lathe(x, y, 0, [(0, 0), (.3, 0), (.43, .055), (.4, .07), (.29, .03), (0, .03)], 0xFFF3DC, n=28)
    z = .03
    p.lathe(x, y, z, [(0, 0), (.15, 0), (.17, .03), (.29, .12), (.32, .27), (.285, .27), (.265, .2), (0, .2)], CUP, n=26)
    p.ring(x, y, z + .27, .302, .019, 0xFFF3DC, n=26, m=6)
    top = z + .255
    p.cyl(x, y, top - .05, .278, .05, MILK, bev=0, n=26)
    p.ring(x + .345, y - .02, z + .16, .08, .028, CUP, rot=(math.pi / 2, 0, -.06), n=16)
    # leaf art: a rosetta pointing up the cup
    for i in range(5):
        v = -.12 + i * .058
        w = .1 - i * .015
        for s in (-1, 1):
            p.ball(x + s * w * .62, y + v + .012, top, w * .72, ART, sc=(1.15, .34, .06), rot=(0, 0, s * .55), n=10)
    p.ball(x, y + .185, top, .034, ART, sc=(.8, 1.3, .14), n=10)
    p.box(x, y + .015, top - .002, .016, .34, .008, ART, bev=0)
    # bamboo whisk standing in front, and a little tray with a heap of powder
    wx, wy = .39, -.3
    p.cyl(wx, wy, .075, .1, .08, 0xEAC27E, r2=.05, n=14, bev=0)
    for i in range(14):
        a = i * .4488
        p.tube([(wx + .05 * math.cos(a), wy + .05 * math.sin(a), .14), (wx + .1 * math.cos(a), wy + .1 * math.sin(a), .085), (wx + .11 * math.cos(a), wy + .11 * math.sin(a), .012)], .011, 0xEAC27E, m=4)
    p.cyl(wx, wy, .15, .05, .17, BAMBOO, n=12, bev=.012); p.cyl(wx, wy, .2, .056, .03, 0x4A4650, n=12, bev=0)
    p.box(-.36, -.36, 0, .28, .22, .035, WOOD2, bev=.014, rot=(0, 0, -.3))
    p.cyl(-.37, -.355, .033, .085, .09, 0x6E9E2A, r2=.008, n=14, bev=0)
    p.tube([(-.31, -.4, .042), (-.14, -.46, .03)], .019, BAMBOO, m=6)
    return p


def drumleg(p, x, y, z, lean, a, s=1.0, seed=1):
    """A crumbed drumstick standing meat-down with its bone up; lean = how far the top tips, a = which way."""
    C1, C2, C3 = 0xD98A24, 0xF0AA34, 0xB8661A
    ux, uy = math.sin(lean) * math.cos(a), math.sin(lean) * math.sin(a)
    uz = math.cos(lean)
    at = lambda t: (x + ux * t * s, y + uy * t * s, z + uz * t * s)
    p.tube([at(.03), at(.13), at(.21), at(.29)], .072 * s, C1, m=8, r2=.04 * s)
    p.ball(*at(.06), .13 * s, C1, sc=(1, 1, 1.05), n=12)
    r = random.Random(seed)
    for i in range(5):
        t, b = r.uniform(.0, .15), i * 2.4
        q = .112 * s * (1 - max(0, t - .08) * 2.5)
        c = at(t)
        nub(p, c[0] + q * math.cos(b), c[1] + q * math.sin(b), c[2], .046 * s, (C2, C3)[i % 2])
    p.tube([at(.26), at(.39)], .028 * s, BONE, m=6)
    e = at(.4)
    for k in (-1, 1): nub(p, e[0] - k * .026 * s * math.sin(a), e[1] + k * .026 * s * math.cos(a), e[2], .039 * s, BONE)


def fried_chicken():
    p = P()
    H, r0, r1 = .32, .27, .36
    n = 16
    for i in range(n):                                   # striped bucket
        a, b = 2 * math.pi * (i - .5) / n, 2 * math.pi * (i + .5) / n
        v = [(r0 * math.cos(a), r0 * math.sin(a), 0), (r0 * math.cos(b), r0 * math.sin(b), 0), (r1 * math.cos(b), r1 * math.sin(b), H), (r1 * math.cos(a), r1 * math.sin(a), H)]
        v += [(u * .95, w * .95, h) for u, w, h in v]
        f = [(0, 1, 2, 3), (7, 6, 5, 4), (3, 2, 6, 7), (0, 4, 5, 1), (0, 3, 7, 4), (1, 5, 6, 2)]
        p._add(v, f, (0, 0, 0), (0, 0, 0), 0xE03A30 if i % 2 == 0 else 0xFFF6E6, False, False, smooth=False)
    p.ring(0, 0, H, r1 * .975, .022, 0xFFF6E6, n=24, m=5)
    p.cyl(0, 0, .2, .3, .05, 0xC87820, bev=0, n=20)
    drumleg(p, -.14, .12, .3, .5, 2.4, 1.15, 1)
    drumleg(p, .15, .11, .3, .55, .7, 1.15, 2)
    drumleg(p, .01, .0, .35, .12, 1.6, 1.2, 3)
    drumleg(p, -.17, -.08, .29, .65, 3.8, 1.05, 4)
    drumleg(p, .13, -.13, .29, .72, 5.4, 1.08, 5)
    r = random.Random(6)
    for x, y in ((-.02, -.22), (.25, -.01), (-.26, .03)):
        p.ball(x, y, .29, .09, 0xD98A24, sc=(1.15, 1, .85), rot=(0, 0, r.random() * 3), n=10)
        nub(p, x + .03, y - .02, .35, .045, 0xF0AA34)
    drumleg(p, .47, -.24, .11, 1.62, 3.6, .9, 7)
    p.cyl(-.44, -.25, 0, .085, .09, PLATE, r2=.105, n=16, bev=.012); p.cyl(-.44, -.25, .082, .088, .016, 0xC8281E, n=16, bev=0)
    return p


def bbq_ribs():
    p = P(); z = board(p, 1.26, .9, WOOD)
    G, G2, G3 = 0x9A2A10, 0xD0501C, 0x641A08
    p.box(-.02, .01, z - .002, 1.14, .76, .012, 0xF4EFE6, bev=0, rot=(0, 0, -.03))
    z += .008
    xs = [-.49, -.383, -.276, -.169, -.062, .1]
    hs = [z + .105 + .03 * math.sin(i * .62 + .2) for i in range(6)]
    p.box(-.275, .02, z, .5, .34, .11, G3, bev=.045)
    for i, x in enumerate(xs):
        h = hs[i]
        yaw = .1 if i == 5 else 0
        def at(y, dz=0): return (x - y * math.sin(yaw), y * math.cos(yaw), h + dz)
        p.tube([at(-.2, -.02), at(-.08, .016), at(.1, .016), at(.22, -.02)], .062, G, m=7)
        for y in (-.2, .22): p.ball(*at(y, -.02), .061, G, sc=(1, .55, 1), n=7)
        for y, dx in ((-.055 + .02 * (i % 3), -.012), (.075 - .025 * (i % 2), .014))[:2 if i % 2 == 0 else 1]: nub(p, x + dx - y * math.sin(yaw), y, h + .068, .032, G2, sc=(1, 1.7, .5), rot=(0, 0, yaw - .4))
        for y in (-.13, .01, .14): p.box(x - y * math.sin(yaw), y, h + .056, .09, .02, .016, G3, bev=0, rot=(0, 0, .5))
        p.tube([at(-.22, -.025), at(-.34, -.04)], .024, BONE, m=5)
        for k in (-1, 1): nub(p, x + k * .018 - (-.345) * math.sin(yaw), -.345 * math.cos(yaw), h - .04, .03, BONE)
    r = random.Random(3)
    for i in range(4):
        x = xs[i % 6] + r.uniform(-.025, .025); y = r.uniform(-.14, .17)
        p.box(x, y, hs[i % 6] + .078, .02, .014, .014, 0xFFF0C0, bev=0, rot=(0, 0, i))
    # corn on the cob
    cx, cz, L = .4, z + .097, .4
    p.cyl(cx, .05, cz - L / 2, .08, L, 0xF5B41E, rot=(math.pi / 2, 0, 0), n=12, bev=.03)
    for j in range(6):
        for k in range(-2, 3):
            a = math.pi / 2 + k * .56
            nub(p, cx + .078 * math.cos(a), -.098 + j * .058 + (k % 2) * .012, cz + .078 * math.sin(a), .03, 0xFFE055 if (j + k) % 3 else 0xFFCC24)
    p.box(cx - .005, .06, cz + .09, .08, .075, .032, 0xFFF4B0, bev=.012, rot=(0, .1, .4))
    for y in (-.17, .27): p.cyl(cx, y, cz - .03, .024, .06, 0x6FBF48, rot=(math.pi / 2, 0, 0), n=8, bev=0)
    p.cyl(.48, -.3, z, .075, .08, PLATE, r2=.095, n=16, bev=.012); p.cyl(.48, -.3, z + .072, .078, .016, 0x8A1C10, n=16, bev=0)
    return p


def cheesesteak():
    p = P()
    p.box(0, 0, 0, 1.26, .72, .035, 0xD0332C, bev=.012)
    for i in range(5):
        for j in range(3):
            p.box(-.45 + i * .225 + (.1125 if j == 1 else 0) - .05, -.22 + j * .22, .03, .11, .11, .008, 0xFFF3DC, bev=0, rot=(0, 0, .785))
    BREAD, BREAD2, CRUMB = 0xE8A848, 0xC8822A, 0xFFE9B8
    CHZ = 0xFFD658

    def half(x, y, a, seed):
        q = P()
        L = .48
        q.box(0, 0, 0, L + .04, .28, .1, BREAD2, bev=.045)
        for s in (-1, 1):
            q.tube([(-L / 2, s * .145, .1), (L / 2, s * .145, .1)], .072, BREAD, m=10)
            q.ball(-L / 2, s * .145, .1, .072, BREAD, sc=(1.1, 1, 1), n=8)
            q.cyl(L / 2 + .002, s * .145, .1 - .006, .056, .012, CRUMB, rot=(0, math.pi / 2, 0), n=10, bev=0)
        q.box(L / 2 + .018, 0, .075, .012, .15, .11, 0x8A3E1C, bev=0)
        q.box(L / 2 + .026, .01, .165, .012, .17, .04, CHZ, bev=0, rot=(.12, 0, 0))
        r = random.Random(seed)
        for i in range(12):                     # sliced beef, heaped and ruffled
            u = -.205 + (i // 2) * .082
            v = (-.052 if i % 2 else .052) + r.uniform(-.02, .02)
            q.ball(u, v, .185 + r.uniform(-.008, .035), .072, (0x8A3E1C, 0x6A2410, 0xA8542A)[i % 3], sc=(.65, 1.15, .42), rot=(r.uniform(-.6, .6), r.uniform(-.6, .6), r.uniform(-.7, .7)), n=6)
        out = [(-.23, -.06), (-.17, -.12), (-.1, -.07), (-.03, -.14), (.05, -.08), (.13, -.13), (.22, -.07), (.23, .06), (.14, .1), (.05, .07), (-.04, .12), (-.14, .07), (-.22, .09)]
        q.prism(0, 0, .232, out, .03, CHZ, bev=.012)
        for u, v in ((-.17, -.11), (-.03, -.13), (.13, -.12), (-.04, .11)):
            s_ = 1 if v > 0 else -1
            q.tube([(u, v * .8, .245), (u, s_ * .155, .205), (u, s_ * .2, .165)], .034, CHZ, m=6, r2=.024)
            nub(q, u, s_ * .2, .165, .03, CHZ)
        for u, v, c in ((-.19, .04, 0x3F8F3A), (-.06, -.045, 0x3F8F3A), (.09, .045, 0x3F8F3A), (.2, -.03, 0xFFF3DC), (-.11, .0, 0xFFF3DC)):
            q.box(u, v, .272, .1, .024, .024, c, bev=0, rot=(0, 0, u * 14 + .6))
        p.join(q, x, y, .035, a)

    half(-.29, .06, math.pi + .38, 2)
    half(.29, .0, .4, 5)
    for x, y, a in ((.35, -.27, .5), (.43, -.23, -.4)):
        nub(p, x, y, .065, .047, 0x8CB832, sc=(2.2, .8, .7), rot=(0, 0, a))
    return p


def pancakes():
    p = P(); z = plate(p, .56, 0x4E86C6, rim=CREAMY)
    CAKE, TOPC, SYR = 0xF7D07A, 0xD8882E, 0xA84A0C
    h = z
    r = random.Random(2)
    for i in range(5):
        x, y = r.uniform(-.018, .018), r.uniform(-.018, .018)
        p.cyl(x, y, h, .315, .082, CAKE, bev=.035, n=20)
        p.cyl(x, y, h + .074, .285, .014, TOPC, bev=0, n=20)
        h += .09
    h -= .002
    p.cyl(0, 0, h - .006, .23, .02, SYR, bev=0, n=20)
    for a, L, q in ((-2.5, .2, .31), (-1.85, .34, .318), (-1.1, .14, .31), (-.35, .26, .316), (.6, .17, .31), (2.6, .23, .312)):
        ca, sa = math.cos(a), math.sin(a)
        p.tube([(.2 * ca, .2 * sa, h + .006), (.29 * ca, .29 * sa, h + .004), (q * ca, q * sa, h - .045), (q * ca, q * sa, h - L)], .03, SYR, m=6, r2=.022)
        nub(p, q * ca, q * sa, h - L, .035, SYR)
    p.box(.0, .01, h + .012, .15, .14, .07, 0xFFE860, bev=.018, rot=(0, 0, .4))
    berry(p, -.14, .06, h + .07, .06)
    for x, y in ((.13, .08), (.15, -.04), (-.09, -.11)): nub(p, x, y, h + .048, .042, 0x3E3A8E)
    for x, y in ((-.42, -.1), (-.36, -.22), (.4, .12)): berry(p, x, y, z + .055, .062)
    for x, y in ((-.27, -.34), (.34, -.25), (.42, -.14), (.27, -.33), (-.45, .03)): nub(p, x, y, z + .04, .042, 0x3E3A8E)
    mint(p, -.34, -.14, z + .03, 3.6, .07)
    return p


def corn_dog():
    p = P()
    TRAY, BATTER = 0x3FA796, 0xD8821E
    p.box(0, 0, 0, 1.04, .84, .03, 0xF4EFE6, bev=.008)
    for s in (-1, 1):
        p.box(s * .53, 0, .0, .045, .88, .12, TRAY, bev=.016, rot=(0, s * .34, 0))
        p.box(0, s * .43, .002, 1.04, .045, .115, TRAY, bev=.016, rot=(-s * .34, 0, 0))
    for i in range(6):
        for j in range(2):
            p.box(-.4 + i * .16, -.16 + j * .34 + (i % 2) * .05, .026, .085, .085, .008, 0xF2A0A0, bev=0, rot=(0, 0, .785))

    def dog(x, y, a):
        q = P()
        h = .15
        q.tube([(-.17, 0, h), (.25, 0, h)], .118, BATTER, m=14)
        for u in (-.17, .25): q.ball(u, 0, h, .118, BATTER, rot=(0, math.pi / 2, 0), n=14)
        q.tube([(-.56, 0, h - .03), (-.25, 0, h)], .026, 0xF2D29A, m=8)
        q.ball(-.56, 0, h - .03, .027, 0xF2D29A, n=8)
        q.tube([(-.21 + i * .04, .052 * (-1) ** ((i + 1) // 2), h + .12) for i in range(13)], .024, 0xFFD80A, m=6)
        p.join(q, x, y, .02, a)

    dog(.05, .15, .5)
    dog(.14, -.14, .5)
    p.cyl(-.34, .24, .03, .085, .09, RED, r2=.11, n=16, bev=.012); p.cyl(-.34, .24, .11, .092, .018, 0xB81E14, n=16, bev=0)
    return p


def mac_cheese():
    p = P()
    CROCK, SAUCEC, MAC = 0xC8302A, 0xF5A81C, 0xFFD848
    p.box(0, 0, 0, 1.2, .94, .055, WOOD2, bev=.022)
    z = .055
    p.lathe(0, 0, z, [(0, 0), (.37, 0), (.45, .06), (.49, .2), (.435, .2), (.41, .1), (0, .1)], CROCK, n=28)
    p.ring(0, 0, z + .2, .464, .03, CROCK, n=24, m=5)
    for s in (-1, 1):
        p.tube([(s * .46, -.12, z + .165), (s * .57, -.08, z + .165), (s * .57, .08, z + .165), (s * .46, .12, z + .165)], .033, CROCK, m=8)
    p.cyl(0, 0, z + .1, .43, .07, SAUCEC, bev=0, n=28)
    r = random.Random(4)

    def elbow(x, y, h, a, c):
        R = .058
        pts = [(x + R * math.cos(a + t) - R * .55 * math.cos(a + 1.3), y + R * math.sin(a + t) - R * .55 * math.sin(a + 1.3), h + .006 * t) for t in (0, .65, 1.3, 1.95, 2.6)]
        p.tube(pts, .033, c, m=6)

    p.scatter(5, 24, .345, 0, lambda x, y, q, i: elbow(x, y, z + .185 + .015 * (i % 2), q.uniform(0, 6.28), MAC if i % 3 else 0xFFC22E))
    p.scatter(8, 7, .2, 0, lambda x, y, q, i: elbow(x, y, z + .24, q.uniform(0, 6.28), MAC))
    for x, y in ((-.13, .08), (.15, -.1), (.08, .18), (-.14, -.16)):
        p.ball(x, y, z + .2, .085, SAUCEC, sc=(1.2, 1, .3), rot=(0, 0, x * 9), n=10)
    for i in range(14):
        a, q = i * 2.4, .29 * math.sqrt((i + .5) / 14)
        p.box(q * math.cos(a), q * math.sin(a), z + .26 - q * .12, .03, .022, .018, 0xD9782A if i % 2 else 0x5BA552, bev=0, rot=(0, 0, i))
    p.tube([(.17, -.02, z + .24), (.35, .09, z + .33), (.56, .25, z + .4)], .026, STEEL, m=8, r2=.034)
    return p


def root_beer_float():
    p = P()
    p.cyl(0, 0, 0, .4, .04, 0x3F6E9E, bev=.014, n=24)
    z = .04
    ROOT, GL = 0x5A2210, 0xCDEBF2

    def flute(h0, h1, r0, r1, c, rib):
        n = 24
        v, f = [], []
        for i in range(n):
            a = 2 * math.pi * i / n
            k = 1 + (rib if i % 2 else 0)
            v += [(r0 * k * math.cos(a), r0 * k * math.sin(a), h0), (r1 * k * math.cos(a), r1 * k * math.sin(a), h1)]
        for i in range(n):
            j = (i + 1) % n
            f.append((2 * i, 2 * j, 2 * j + 1, 2 * i + 1))
        f.append(tuple(2 * i for i in reversed(range(n))))
        f.append(tuple(2 * i + 1 for i in range(n)))
        p._add(v, f, (0, 0, 0), (0, 0, 0), c, False, False, smooth=False)

    flute(z, z + .06, .215, .22, GL, .06)
    flute(z + .06, z + .53, .215, .25, ROOT, .09)
    flute(z + .53, z + .59, .268, .272, GL, .03)
    top = z + .59
    p.cyl(0, 0, top - .004, .25, .014, 0xE8C48A, bev=0, n=24)
    hx = .26
    p.tube([(hx - .02, 0, z + .47), (hx + .12, 0, z + .47), (hx + .16, 0, z + .32), (hx + .12, 0, z + .17), (hx - .04, 0, z + .15)], .038, GL, m=8)
    for i in range(10):
        a = i * .628
        p.ball(.19 * math.cos(a), .19 * math.sin(a), top + .025, .065, 0xFFF0CC, sc=(1, 1, .8), n=8)
    for a, L in ((-2.2, .14), (-1.3, .08), (-.5, .11)):
        p.tube([(.245 * math.cos(a), .245 * math.sin(a), top + .02), (.29 * math.cos(a), .29 * math.sin(a), top - .02), (.288 * math.cos(a), .288 * math.sin(a), top - L)], .03, 0xFFF0CC, m=6, r2=.018)
    p.ball(-.03, -.02, top + .14, .17, 0xFFF4C8, n=18)
    p.ball(-.03, -.02, top + .34, .068, 0xD81E30, n=12)
    p.tube([(-.03, -.02, top + .4), (.0, -.01, top + .47), (.06, .0, top + .49)], .011, 0x4A7A22, m=5)
    a, b = Vector((.08, .08, top - .02)), Vector((.24, .16, top + .46))
    for i in range(7):
        p.tube([tuple(a.lerp(b, i / 7)), tuple(a.lerp(b, (i + 1) / 7))], .03, 0xE0302C if i % 2 == 0 else 0xFFF6E6, m=8)
    return p


# ---- Japanese ----------------------------------------------------------------------------------------------------

def udon():
    p = P()
    p.cyl(0, 0, 0, .58, .045, WOOD3, bev=.015, n=24)
    z0 = .045
    q = P()
    z = bowl(q, .52, .28, 0x2E4668, fill=0xE9BC5A, level=.82, rim=0xF4EFE6)
    q.ring(0, 0, .17, .47, .016, 0xF4EFE6, n=28, m=6)
    p.join(q, 0, 0, z0)
    z += z0
    W, W2 = 0xFFFDF2, 0xF2E0B4
    q = P()
    for i, (x, y, rad, a0, span) in enumerate(((-.17, -.02, .15, .3, 4.6), (-.03, -.1, .14, 2.4, 4.4), (-.2, -.13, .11, 4.0, 4.8), (.0, .02, .12, 1.0, 4.2), (-.11, -.06, .085, 5.2, 5.0), (-.11, -.17, .12, 5.9, 3.0))):
        q.tube([(x + rad * math.cos(a0 + span * j / 8), y + rad * .8 * math.sin(a0 + span * j / 8), z + .018 + .012 * i + .016 * math.sin(j * .9 + i)) for j in range(9)], .027, W if i % 2 == 0 else W2, m=6)
    p.join(q)
    half_egg(p, .2, .16, z + .035, -.5, .1)
    for i, (x, y) in enumerate(((.17, -.12), (.29, -.04))):       # kamaboko slices, pink outside
        def dome(s):
            return [(s * .12 * math.cos(math.pi * k / 10), s * .12 * math.sin(math.pi * k / 10)) for k in range(11)]
        rz = -.75
        p.prism(x, y, z + .02 + i * .008, dome(1), .055, 0xF5688A, bev=.012, rot=(.2, 0, rz))
        o = Euler((.2, 0, rz)).to_matrix() @ Vector((0, 0, .03))
        p.prism(x + o.x, y + o.y, z + .02 + i * .008 + o.z, [(u * .76, v * .76 + .002) for u, v in dome(1)], .01, 0xFFFDF4, bev=0, rot=(.2, 0, rz))
    for x, y, a in ((-.24, .17, 1.9), (-.09, .24, 1.45), (.04, .22, 1.0)):
        ca, sa = math.cos(a), math.sin(a)
        p.tube([(x - .1 * ca, y - .1 * sa, z + .025), (x + .02 * ca, y + .02 * sa, z + .045)], .034, 0xE4F4C4, m=8)
        p.ball(x + .09 * ca, y + .09 * sa, z + .05, .1, 0x2F8A36, sc=(1.25, .72, .28), rot=(0, -.15, a), n=12)
        p.box(x + .07 * ca, y + .07 * sa, z + .074, .12, .012, .01, 0xC4E49A, bev=0, rot=(0, -.15, a))
    rings(p, z + .045, ((.08, .11), (.01, .14), (.13, .03)), SCALLION, .03, .013)
    chopsticks(p, .0, -.44, z + .062, .06, WOOD2, 1.04)
    return p


def katsu_curry():
    p = P(); z = oval(p, .7, .5, 0x35506E)
    p.ring(0, 0, .076, 1, .016, 0xF4EFE6, n=28, m=5, sc=(.67, .479, 1))
    CUR, CRUMB, CRUMB2, MEAT = 0xA8520A, 0xD07C14, 0xF0A430, 0xFFF0D8
    p.ball(.2, -.01, z, .34, CUR, sc=(1.15, 1.05, .14), n=18)
    for x, y, c in ((.43, .1, 0xF5852B), (.45, -.12, 0xFFD25E), (.3, .22, 0xFFD25E), (.32, -.24, 0xF5852B), (.5, -.01, 0x7A3010)):
        chunk(p, x, y, z + .02, .085, c, random.Random(int(x * 100 + y * 300)), .7)
    rice(p, -.37, .07, z, .25, .27, 0xFFFDF4, 9, 5)
    r = random.Random(7)
    for i in range(4):                                        # leaning slices: crumb outside, pork on the cut side
        x, y = -.06 + i * .155, -.07 + .016 * i
        L = .38 + .05 * math.sin(math.pi * (i + .5) / 4)
        rot, h = (0, -.62, .1), z + .125
        m = Euler(rot).to_matrix()
        p.box(x, y, h - .09, .085, L, .19, CRUMB, bev=.03, rot=rot)
        c = Vector((x, y, h + .005))
        o = c + m @ Vector((.041, 0, 0))
        p.box(o.x, o.y, o.z - .062, .012, L - .075, .125, MEAT, bev=0, rot=rot)
        for v in (-1, 1):
            for k in (0, 2):
                q = c + m @ Vector((r.uniform(-.02, .02), v * L * .48, -.05 + k * .055))
                nub(p, q.x, q.y, q.z, .032, (CRUMB2, CRUMB)[k % 2])
        for k in range(3):
            q = c + m @ Vector((r.uniform(-.02, .02), (k - 1) * L * .3, .092))
            nub(p, q.x, q.y, q.z, .03, (CRUMB2, CRUMB)[k % 2])
    for i in range(6):
        a = i * 2.4; d = .065 * math.sqrt(i / 6)
        chunk(p, -.44 + d * math.cos(a), -.2 + d * math.sin(a), z + .012 + (.03 if i < 2 else 0), .058, 0xD8283A, r, .7)
    leaf(p, -.37, .07, z + .282, .065, 0x3F8F3A, .5); leaf(p, -.42, .09, z + .28, .055, 0x3F8F3A, 2.4)
    return p


def okonomiyaki():
    p = P()
    p.cyl(0, 0, 0, .56, .07, INK, bev=.022, n=28)
    p.ring(0, 0, .07, .52, .018, 0x6A6674, n=28, m=6)
    z = .07
    p.cyl(0, 0, z, .45, .11, 0xF2B44A, bev=.05, n=24, seg=2)
    r = random.Random(3)
    for i in range(22):                                   # cabbage and prawn peeking at the edge
        a = i * .2856
        nub(p, .43 * math.cos(a), .43 * math.sin(a), z + .055 + r.uniform(-.02, .025), .046, (0xD8E88A, 0xF2B44A, 0xD98A28, 0xFF9A78)[i % 4], sc=(1, 1, .7))
    z += .11
    p.cyl(0, 0, z - .004, .39, .022, 0x5A1E0E, bev=.008, n=24)
    for i in range(10):
        a = i * .628 + .2
        p.ball(.37 * math.cos(a), .37 * math.sin(a), z + .002, .06 + .018 * (i % 3), 0x5A1E0E, sc=(1, 1, .24), n=8)
    z += .02
    for j in range(6):                                    # thin mayo lattice
        v = -.27 + j * .108
        w = math.sqrt(.37 ** 2 - v * v)
        p.tube([(-w, v - .015, z + .004), (w, v + .015, z + .004)], .011, MAYO, m=4)
        p.tube([(v + .015, -w, z + .013), (v - .015, w, z + .013)], .011, MAYO, m=4)
    r = random.Random(9)
    p.scatter(4, 38, .34, 0, lambda x, y, q, i: p.box(x, y, z + .022, .03, .02, .01, 0x4FA83E if i % 3 else 0x2F7A32, bev=0, rot=(0, 0, q.uniform(0, 3))))
    for i in range(16):                                   # pink pickled ginger
        x, y = .13 + r.uniform(-.075, .075), .13 + r.uniform(-.07, .07)
        a = r.uniform(0, 6.28)
        p.box(x, y, z + .016 + (i % 4) * .014, .095, .018, .018, GINGER if i % 3 else 0xFF7A9A, bev=0, rot=(r.uniform(-.3, .3), r.uniform(-.3, .3), a))
    for i, (x, y) in enumerate(((-.17, -.1), (-.08, .17), (-.2, .09), (.09, -.19))):
        p.ball(x, y, z + .034, .075, 0xF5C9A0 if i % 2 else 0xE8A880, sc=(1.2, .6, .12), rot=(.3 * (-1) ** i, .2, i * 1.7), n=8)
    p.box(.52, -.36, .0, .2, .18, .018, STEEL, bev=.006, rot=(0, 0, -.6))
    p.tube([(.56, -.41, .02), (.66, -.54, .03)], .032, WOOD2, m=8)
    return p


def shrimp(p, pts, r, seed):
    """A big battered prawn along pts (head end first) with its red tail fan."""
    BAT, BAT2, BAT3 = 0xF5B93C, 0xFFD466, 0xE09A22
    p.tube(pts, r, BAT, m=8, r2=r * .55)
    p.ball(*pts[0], r, BAT, n=10)
    rnd = random.Random(seed)
    P_ = [Vector(q) for q in pts]
    for i in range(16):
        t = rnd.random() * (len(P_) - 1)
        k = int(t)
        c = P_[k].lerp(P_[k + 1], t - k)
        q = r * (1 - .45 * t / (len(P_) - 1))
        d = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))).normalized()
        nub(p, *(c + d * q * .9), q * .52, (BAT2, BAT, BAT3)[i % 3], rot=(i, i * 2, 0))
    e, d = P_[-1], (P_[-1] - P_[-2]).normalized()
    side = d.cross(Vector((0, -.45, .9))).normalized()
    p.tube([tuple(e - d * .02), tuple(e + d * .06)], r * .45, 0xF5702A, m=6, r2=r * .28)
    for s in (-1, 0, 1):
        tip = e + d * (.16 - .02 * abs(s)) + side * s * .085
        p.tube([tuple(e + d * .04), tuple(e + d * .1 + side * s * .045), tuple(tip)], .036, 0xE8382C, m=5, r2=.012)


def tempura():
    p = P()
    for i in range(9):                              # bamboo slats on two feet
        p.box(-.44 + i * .11, 0, .045, .098, .82, .04, BAMBOO if i % 2 else 0xE8C27A, bev=.012)
    for y in (-.3, .3): p.box(0, y, 0, 1.0, .09, .05, BAMBOO2, bev=.014)
    for s in (-1, 1): p.box(0, s * .42, .035, 1.04, .06, .075, BAMBOO2, bev=.018)
    z = .086
    p.box(-.1, .02, z - .002, .7, .66, .012, 0xFFFAEA, bev=0, rot=(0, 0, .16))
    z += .012
    shrimp(p, [(-.4, -.19, z + .08), (-.29, -.04, z + .13), (-.21, .09, z + .22), (-.17, .17, z + .34)], .09, 1)
    shrimp(p, [(-.15, -.25, z + .08), (-.07, -.08, z + .13), (.0, .06, z + .23), (.02, .14, z + .36)], .09, 2)
    shrimp(p, [(.08, -.27, z + .08), (.17, -.11, z + .12), (.23, .02, z + .2), (.25, .09, z + .32)], .085, 3)
    # a green pepper and a slice of sweet potato leaning at the back
    p.tube([(-.4, .2, z + .045), (-.3, .25, z + .055), (-.17, .29, z + .045)], .05, 0x5BA532, m=8, r2=.02)
    p.cyl(-.01, .29, z, .105, .045, 0xF5B93C, bev=.02, n=14); p.cyl(-.01, .29, z + .038, .068, .012, 0xFF9A2A, bev=0, n=14)
    dip(p, .34, .2, z - .012, 0x6A2E12, .14, .13, 0x2E4668)
    p.cyl(.37, -.22, z - .012, .08, .02, PLATE, n=16, bev=.006); p.cyl(.37, -.22, z, .06, .075, 0xFFFDF4, r2=.014, n=12, bev=0)
    return p


def takoyaki():
    p = P()
    W1, W2 = 0xD9A45A, 0xEFC682
    p.box(0, 0, 0, .9, .52, .045, W1, bev=.012)
    def hull(s):
        out = [(-.62, 0), (-.46, s * .2), (-.3, s * .29), (.3, s * .29), (.46, s * .2), (.62, 0)]
        for a, b in zip(out, out[1:]):
            dx, dy = b[0] - a[0], b[1] - a[1]
            L, ang = math.hypot(dx, dy), math.atan2(dy, dx)
            h = .17 if abs(a[0]) < .5 and abs(b[0]) < .5 else .2
            p.box((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, .002 + (.002 if abs(dy) > .001 else 0), L + .025, .032, h, W2, bev=.01, rot=(0, 0, ang))
    hull(1); hull(-1)
    p.prism(0, 0, .006, [(-.6, 0), (-.45, -.19), (-.3, -.27), (.3, -.27), (.45, -.19), (.6, 0), (.45, .19), (.3, .27), (-.3, .27), (-.45, .19)], .03, W1, bev=0)
    BALL = 0xE0902C
    r = random.Random(5)
    for j, y in enumerate((-.125, .135)):
        for i, x in enumerate((-.27, .0, .27)):
            h = .175
            p.ball(x, y, h, .135, BALL, n=15)
            p.ball(x, y, h + .082, .1, 0x5E200C, sc=(1, 1, .66), n=12)
            for d in (-.6, 1.4, 3.6):
                nub(p, x + .085 * math.cos(d + i), y + .085 * math.sin(d + i), h + .092, .036, 0x5E200C, sc=(1, 1, .7))
            p.tube([(x - .085 + k * .034, y + .04 * (-1) ** k, h + .15 - .038 * (abs(k - 2.5) / 2.5) ** 2) for k in range(6)], .012, MAYO, m=4)
            for k in range(5):
                a, q = r.uniform(0, 6.28), r.uniform(.01, .07)
                p.box(x + q * math.cos(a), y + q * math.sin(a), h + .152 - q * .25, .026, .018, .01, 0x4FA83E if k % 3 else 0xF5C9A0, bev=0, rot=(0, 0, a * 2))
    p.tube([(.27, -.125, .31), (.36, -.2, .53)], .014, 0xF2D29A, m=6)
    p.ball(.365, -.204, .545, .032, TOMATO, n=8)
    for x, y in ((.47, .02), (.47, -.06), (.5, -.01)): p.box(x, y, .03, .09, .022, .022, GINGER, bev=0, rot=(0, 0, x * 40 + y * 30))
    return p


def onigiri():
    p = P()
    p.box(0, 0, 0, 1.18, .72, .06, 0x6A3E26, bev=.024)
    z = .06
    bamboo = [(-.55, 0), (-.34, -.25), (.1, -.3), (.55, -.07), (.57, .1), (.25, .27), (-.3, .26)]
    p.prism(0, .0, z - .003, bamboo, .016, 0x4F9A3C, bev=0)
    for y in (-.13, .0, .13): p.box(0, y, z + .012, .9, .012, .006, 0x8CCB55, bev=0)
    z += .014

    def rice_tri(x, y, rz, s, filling):
        q = P()
        out = []
        for cx, cy, a0 in ((.14, .1, -1.57), (0, .34, .52), (-.14, .1, 2.62)):
            out += [(cx + .085 * math.cos(a0 + i * .52), cy + .085 * math.sin(a0 + i * .52)) for i in range(5)]
        up = (math.pi / 2, 0, 0)
        def face(pts, d, th, c, bev):
            q.prism(0, d, .215 - th / 2, [(u, v - .215) for u, v in pts], th, c, rot=up, bev=bev)
        face(out, 0, .19, 0xFFFCF2, .055)
        r = random.Random(int(x * 100) + 7)
        for i in range(18):
            u, v = r.uniform(-.15, .15), r.uniform(.22, .39)
            if abs(u) > .19 - (v - .1) * .55: u *= .4
            nub(q, u, -.092, v, .023, 0xFFFFFF, sc=(1.4, .6, .9), rot=(0, r.uniform(0, 3), 0))
        for u, v in ((-.05, .415), (.03, .42), (.09, .35), (-.1, .33)):
            nub(q, u, -.02, v, .025, 0xFFFFFF, sc=(1.4, 1, .7))
        q.box(0, 0, .002, .23, .215, .215, NORI, bev=.016)
        if filling:
            q.ball(0, -.095, .29, .048, filling, sc=(1.2, .4, 1), n=8)
        p.join(q, x, y, z, rz, s)

    rice_tri(-.3, .06, .14, 1.0, 0xE8384A)
    rice_tri(.14, .11, -.1, 1.04, 0)
    rice_tri(-.05, -.15, .04, .92, 0xF5802A)
    for i, (x, y) in enumerate(((.38, -.1), (.45, -.06), (.42, -.16))):
        p.cyl(x, y, z + i * .012, .065, .03, 0xFFD21E, bev=.008, n=14)
    p.ball(.39, .1, z + .045, .055, 0xD8283A, n=12); p.ball(.39, .1, z + .095, .014, 0x4A7A22, n=6)
    return p


def taiyaki():
    p = P()
    p.box(0, 0, 0, 1.14, .96, .05, 0x3F5C74, bev=.02)
    p.box(0, 0, .03, 1.0, .82, .03, 0xFFF6E2, bev=.006, rot=(0, 0, .04))
    z = .06
    GOLDC, DARKC, LIGHT, BEAN, BEAN2 = 0xE8A030, 0xB8681A, 0xF5BC48, 0x7A1E28, 0xA02E36
    body = [(-.38, .0), (-.35, .09), (-.26, .16), (-.13, .2), (.02, .185), (.14, .13), (.23, .055), (.3, .1), (.4, .17), (.43, .13), (.38, .0),
            (.43, -.13), (.4, -.17), (.3, -.1), (.23, -.055), (.14, -.13), (.02, -.185), (-.13, -.2), (-.26, -.16), (-.35, -.09)]
    H = .125

    def scale(q, u, v, s=.05):
        q.tube([(u + s * math.cos(t), v + s * math.sin(t), H - .002) for t in (-1.25, -.62, 0, .62, 1.25)], .012, DARKC, m=5)

    def head(q):
        q.ring(-.27, .062, H, .036, .012, DARKC, n=12, m=5)
        q.ball(-.27, .062, H, .022, 0x4A2410, sc=(1, 1, .7), n=8)
        q.tube([(-.17 - .045 * math.sin(t), .125 * math.cos(t), H - .002) for t in (.2, .8, 1.35, 1.9, 2.5, 2.95)], .015, DARKC, m=6)
        q.tube([(-.37, -.012, H - .014), (-.32, -.03, H), (-.28, -.055, H)], .013, DARKC, m=5)

    def tail(q):
        for d in (-1, 0, 1):
            q.tube([(.27, d * .025, H), (.39, d * .12, H - .008)], .011, DARKC, m=5)

    def whole(x, y, a):
        q = P()
        q.prism(0, 0, 0, body, H, GOLDC, bev=.045)
        q.ball(-.07, .0, H - .012, .15, LIGHT, sc=(1.5, .95, .3), n=16)
        head(q); tail(q)
        for u, v in ((-.075, .06), (-.075, -.06), (.015, .0), (.02, .095), (.02, -.095), (.1, .045), (.1, -.045)):
            q.tube([(u + .044 * math.cos(t), v + .044 * math.sin(t), H + .034 - (u + .07) ** 2 * .5 - v * v * .8) for t in (-1.3, -.65, 0, .65, 1.3)], .012, DARKC, m=5)
        for s in (-1, 1):
            q.ball(.0, s * .19, .06, .065, DARKC, sc=(1.5, .7, .6), rot=(0, 0, -s * .3), n=10)
        p.join(q, x, y, z, a, 1.04)

    def halves(x, y):
        front = [(-.38, .0), (-.35, .09), (-.26, .16), (-.13, .2), (.0, .188), (-.035, .11), (.01, .04), (-.03, -.04), (.015, -.11), (-.015, -.186), (-.13, -.2), (-.26, -.16), (-.35, -.09)]
        back = [(.02, .185), (.14, .13), (.23, .055), (.3, .1), (.4, .17), (.43, .13), (.38, .0), (.43, -.13), (.4, -.17), (.3, -.1), (.23, -.055), (.14, -.13), (.005, -.186), (.035, -.11), (-.01, -.04), (.03, .04), (-.015, .11)]
        for pts, part_, dx, a in ((front, 0, -.06, -.03), (back, 1, .13, .14)):
            q = P()
            q.prism(0, 0, 0, pts, H, GOLDC, bev=.02)
            u0 = -.012 if part_ == 0 else .016
            d = -1 if part_ == 0 else 1
            for i, (v, w) in enumerate(((.12, .004), (.045, .025), (-.035, -.016), (-.115, .02))):
                q.ball(u0 + w * .7, v, H * .6, .056, BEAN if i % 2 else BEAN2, sc=(.95, 1.1, 1.05), n=10)
                q.ball(u0 + w * .7 + d * .02, v + .025, H * .82, .024, BEAN2, n=7)
            if part_ == 0:
                head(q); scale(q, -.11, .06); scale(q, -.11, -.065)
            else:
                scale(q, .08, .05); scale(q, .08, -.05); scale(q, .16, .0); tail(q)
            p.join(q, x + dx, y, z, a, 1.04)

    whole(.03, .21, .1)
    halves(-.04, -.2)
    for x, y in ((.02, -.24), (.05, -.16), (-.005, -.31)): nub(p, x, y, z + .018, .024, BEAN)
    return p


_ALL = (quiche, club_sandwich, cheese_bagel, croissant, cheesecake, brownie, banana_bread, matcha_latte,
        fried_chicken, bbq_ribs, cheesesteak, pancakes, corn_dog, mac_cheese, root_beer_float,
        udon, katsu_curry, okonomiyaki, tempura, takoyaki, onigiri, taiyaki)
MODELS = {f.__name__: f for f in _ALL}
