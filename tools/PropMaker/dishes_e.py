"""Dishes: the last Italian, Mexican, Filipino, Chinese, Pub and Chef ones."""
from food_parts import *
from kit import _segs
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3000

SCALLION, BASIL, TOMATO, LIME, GOLD = 0x7DBE55, 0x3F8F3A, 0xD9432F, 0x8CC63F, 0xF2B632
BLUE, TERRA, GLASS, COCOA = 0x3D6FB4, 0xC4673F, 0xD8F0F7, 0x6B3A22


class P(P):
    """Fewer sides than the kit's defaults: these dishes are crowded with small pieces."""

    def box(self, *a, seg=1, **k):
        return super().box(*a, seg=seg, **k)

    def bead(self, x, y, z, r, c, sc=(1, 1, 1), rot=(0, 0, 0), n=5):
        """A very small ball (30 triangles) for grains, lentils and crumbs."""
        return self.lathe(x, y, z, [(0, -r), (r, -r * .4), (r * .85, r * .55), (0, r)], c, n=n, rot=rot, sc=sc)

    def ball(self, x, y, z, r, c, sc=(1, 1, 1), rot=(0, 0, 0), n=None, **k):
        if r <= .03 and not k: return self.bead(x, y, z, r, c, sc, rot)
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

def loft(p, rings, c, smooth=True):
    """A closed solid through rings of points (all the same length), capped at both ends."""
    m, k = len(rings[0]), len(rings)
    v = [tuple(q) for ring in rings for q in ring]
    f = [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(k - 1) for j in range(m)]
    f += [tuple(reversed(range(m))), tuple((k - 1) * m + j for j in range(m))]
    return p._add(v, f, (0, 0, 0), (0, 0, 0), c, False, False, smooth=smooth)


def sausage(p, pts, r, c, m=10):
    """A plump sausage along the points, with round ends."""
    P_ = [Vector(q) for q in pts]
    d0, d1 = (P_[0] - P_[1]).normalized(), (P_[-1] - P_[-2]).normalized()
    path = [(P_[0] + d0 * r * .8, .4), (P_[0] + d0 * r * .5, .8)] + [(q, 1) for q in P_] + [(P_[-1] + d1 * r * .5, .8), (P_[-1] + d1 * r * .8, .4)]
    rings, up = [], Vector((0, 0, 1))
    for i, (q, s) in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)][0] - path[max(i - 1, 0)][0]).normalized()
        up = (up - d * up.dot(d)).normalized()
        side = d.cross(up)
        rings.append([q + (up * math.cos(2 * math.pi * j / m) + side * math.sin(2 * math.pi * j / m)) * r * s for j in range(m)])
    return loft(p, rings, c)


def arc(cx, cy, r, a0, a1, n):
    return [(cx + r * math.cos(a0 + (a1 - a0) * i / n), cy + r * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]


def wedge(p, x, y, z, a=0, c=LIME, inner=0xE4F5A8, s=.09):
    """A lime wedge sitting on its skin."""
    half = arc(0, 0, s, 0, math.pi, 6)
    p.prism(x, y, z, half, .06, c, rot=(0, 0, a), bev=.012)
    p.prism(x - .006 * -math.sin(a), y + .006 * math.cos(a), z + .045, [(u * .76, v * .76) for u, v in half], .022, inner, rot=(0, 0, a), bev=0)


def flecks(p, seed, n, rad, z, c, x=0, y=0, s=.022, sy=1.0):
    """Tiny flat bits of herb or spice. z = a height or a function of (x, y)."""
    def one(a, b, r, i):
        h = z(a, b) if callable(z) else z
        p.box(a, b, h, s * 1.5, s, s * .5, c, bev=0, rot=(0, 0, r.uniform(0, 3)))
    p.scatter(seed, n, rad, 0, one, x, y)


def dome(x0, y0, z0, rx, h, ry=None):
    """The height of a squashed ball's top at (x, y)."""
    ry = ry or rx
    return lambda x, y: z0 + h * math.sqrt(max(0, 1 - ((x - x0) / rx) ** 2 - ((y - y0) / ry) ** 2))


def spoon(p, a, b, c=PLATE, r=.075):
    """A china spoon: scoop at a, handle up to b."""
    A, B = Vector(a), Vector(b)
    d = B - A
    yaw = math.atan2(d.y, d.x)
    p.ball(A.x, A.y, A.z, r, c, sc=(1.3, .95, .45), rot=(0, 0, yaw), n=12)
    loft(p, [[q + Vector((-math.sin(yaw) * w * i, math.cos(yaw) * w * i, t * j)) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
             for q, w, t in ((A + d * .12, .028, .014), (A + d * .5, .024, .012), (B, .04, .012))], c, smooth=False)


def mushroom(p, x, y, z, a, s=1.0, tx=0, ty=0):
    """A slice of mushroom lying flat: brown outline, pale heart."""
    cap = arc(0, .0, .1 * s, -.15, math.pi + .15, 8)
    out = [(-.032 * s, -.1 * s), (.032 * s, -.1 * s), (.03 * s, -.02 * s)] + cap + [(-.03 * s, -.02 * s)]
    p.prism(x, y, z, out, .03, 0x8E5A35, bev=.008, rot=(tx, ty, a))
    inner = [(u * .7, v * .66 + .005 * s if v > -.03 * s else v * .9) for u, v in out]
    p.prism(x, y, z + .024, inner, .014, 0xE8C79A, bev=0, rot=(tx, ty, a))


def raspberry(p, x, y, z, r=.055, c=0xD9284E):
    p.bead(x, y, z, r * .8, c, n=7)
    for i in range(4):
        a = i * 1.571 + .6
        p.ball(x + r * .55 * math.cos(a), y + r * .55 * math.sin(a), z + r * .15, r * .45, c, n=6)
    p.ball(x, y, z + r * .65, r * .42, c, n=6)


def tile(p, w, d, c, rim=None, h=.05):
    """A square plate."""
    p.box(0, 0, 0, w, d, h, c, bev=.022)
    if rim is not None: p.box(0, 0, h - .012, w * .86, d * .86, .018, rim, bev=.006, seg=1)
    return h + .006 if rim is not None else h


def log(p, x, y, z, r, length, c, a=0, n=8, bev=.01):
    """A cylinder lying down along the angle a; z = its BOTTOM."""
    p.cyl(x, y, z + r - length / 2, r, length, c, rot=(0, math.pi / 2, a), n=n, bev=bev)


# ---- Italian and Mexican ------------------------------------------------------------------------------------------

def risotto():
    p = P(); C = 0x3F7A58
    p.lathe(0, 0, 0, [(0, 0), (.28, 0), (.36, .05), (.57, .12), (.565, .14), (.53, .145), (.39, .12), (.3, .065), (0, .065)], C, n=28)
    p.ring(0, 0, .14, .525, .011, CREAM, n=28, m=4)
    p.ball(0, 0, .08, .36, 0xF6DC9A, sc=(1, 1, .34), n=22)
    top = dome(0, 0, .08, .36, .122)
    r = random.Random(13)
    for i in range(20):
        a, q = i * 2.4, .33 * math.sqrt((i + .5) / 20)
        x, y = q * math.cos(a), q * math.sin(a)
        p.ball(x, y, top(x, y) - .006, .022, 0xFFECB8, sc=(1.7, 1, .8), rot=(0, 0, r.uniform(0, 3)), n=6)
    for x, y, a, s in ((-.17, .08, .5, 1.1), (.15, .13, -.8, 1.05), (.03, -.14, .2, 1.2), (-.19, -.11, 2.1, .9), (.2, -.07, -2.0, .95), (-.02, .2, .1, .85)):
        mushroom(p, x, y, top(x, y) - .012, a, s, tx=-y * .7, ty=x * .7)
    for x, y, a in ((.0, .03, .4), (.06, .0, 1.9), (-.05, -.01, 2.7), (.01, .06, -.6)):
        p.box(x, y, .2 + a * .004, .12, .045, .009, 0xFFFCEB, bev=0, rot=(.25, .15, a))
    for i, a in enumerate((.2, 2.3, 4.4)):
        leaf(p, .045 * math.cos(a), .03 + .045 * math.sin(a), .225, .055, BASIL, a, tilt=.12)
    flecks(p, 5, 12, .29, lambda x, y: top(x, y) + .004, 0x4E9A45, s=.018)
    return p


def lasagna():
    p = P(); z = plate(p, .55, PLATE, BASIL)
    p.cyl(0, 0, z, .42, .014, 0xD9432F, bev=0, n=24, sc=(1, .92, 1))
    z += .012
    t = P()
    PASTA, RAGU, BECH = 0xF4C65A, 0xB0361F, 0xFFF3D6
    h = 0
    for i, (c, th) in enumerate(((PASTA, .04), (RAGU, .06), (BECH, .032), (PASTA, .034), (RAGU, .06), (BECH, .032), (PASTA, .034), (RAGU, .04))):
        g = (.0, .008)[i % 2]
        t.box(0, 0, h, .54 + g, .46 + g, th + .006, c, bev=.012)
        h += th
    t.box(0, 0, h, .57, .49, .065, 0xFFC94A, bev=.028, seg=2)
    top = h + .065
    for x, y, s in ((-.14, .1, .085), (.13, -.08, .1), (.16, .13, .06), (-.13, -.12, .065), (.0, .03, .05)):
        t.ball(x, y, top - .006, s, 0xE8892A, sc=(1.15, .9, .2), n=12)
    for x, y, l, c in ((-.18, -.25, .14, 0xFFC94A), (.1, -.25, .09, 0xFFC94A), (.22, -.249, .18, 0xFFC94A)):
        t.tube([(x, y + .03, top - .02), (x, y - .004, top - .05), (x, y - .006, top - .05 - l)], .03, c, m=8, r2=.022)
        t.ball(x, y - .006, top - .05 - l, .024, c, n=8)
    for x, y, a in ((-.03, .03, .3), (.07, .07, 2.4)):
        leaf(t, x, y, top + .02, .1, BASIL, a, tilt=.15)
    p.join(t, 0, .01, z, .22)
    for x, y in ((-.4, -.14), (.39, .12), (.36, -.22)): leaf(p, x, y, z + .012, .05, BASIL, x * 9)
    return p


def arancini():
    p = P(); z = tile(p, 1.06, .84, 0x3B4250)
    CRUMB, CRUMB2, CRUMB3 = 0xE8A23A, 0xF6C35A, 0xC9781F
    def crumbs(x, y, zc, r, seed, top=1.0):
        rnd = random.Random(seed)
        n = 38
        for i in range(n):
            h = 1 - 1.65 * (i + .5) / n          # -0.65 .. 1
            if h > top: continue
            a = i * 2.39996
            q = math.sqrt(1 - h * h)
            p.box(x + r * q * math.cos(a), y + r * q * math.sin(a), zc + r * h - .016, .045, .04, .032, (CRUMB2, CRUMB3, CRUMB2)[i % 3],
                  bev=0, rot=(rnd.uniform(-.6, .6), rnd.uniform(-.6, .6), a))
    for i, (x, y) in enumerate(((-.2, .16), (.21, .18))):
        p.ball(x, y, z + .185, .2, CRUMB, n=18)
        crumbs(x, y, z + .185, .2, i)
    # the open one: a half ball with its cut face tipped to the front
    x, y, r = -.04, -.17, .2
    t = P()
    t.lathe(0, 0, 0, [(0, -r), (r * .5, -r * .87), (r * .87, -r * .5), (r, 0), (r * .9, .004), (0, .004)], CRUMB, n=20)
    t.cyl(0, 0, -.004, r * .87, .024, 0xFFF4D2, bev=.006, n=20)
    rnd = random.Random(8)
    for i in range(16):
        a, q = i * 2.4, r * .8 * math.sqrt((i + .5) / 16)
        t.box(q * math.cos(a), q * math.sin(a), .016, .046, .024, .014, 0xFFFCF0, bev=0, rot=(0, 0, rnd.uniform(0, 3)))
    t.ball(.0, .0, .02, .095, 0xC9421F, sc=(1.1, 1, .28), n=14)
    t.ball(.01, .0, .036, .062, 0xFFD23A, sc=(1.15, 1, .38), n=12)
    for x_, y_ in ((-.05, .02), (.05, -.04), (.03, .05)): t.ball(x_, y_, .042, .016, 0x6FAE3A, n=6)
    bpy.context.view_layer.update()
    m = Matrix.Translation((x, y, z + .165)) @ Matrix.Rotation(.62, 4, 'X')
    for o in t.parts: o.matrix_world = m @ o.matrix_world
    p.parts += t.parts
    p.tube([(x + .03, y - .03, z + .2), (x + .07, y - .14, z + .09), (x + .13, y - .19, z + .012)], .018, 0xFFD23A, m=6, r2=.028)
    dip(p, .35, -.18, z, TOMATO, .13, .1, PLATE)
    for x, y, a in ((-.38, -.24, .7), (-.33, -.29, 2.5)): leaf(p, x, y, z + .02, .075, 0x4E9A45, a)
    return p


def rosemary(p, x, y, z, a, L=.17):
    ux, uy = math.cos(a), math.sin(a)
    p.tube([(x - ux * L / 2, y - uy * L / 2, z), (x + ux * L / 2, y + uy * L / 2, z + .012)], .008, 0x6B5A2A, m=4)
    for i in range(5):
        t = -L * .4 + i * L * .2
        for s in (-1, 1):
            p.box(x + ux * t - uy * s * .022, y + uy * t + ux * s * .022, z, .058, .016, .014, 0x2F6B3A, bev=0, rot=(0, -.15, a + s * .7))


def focaccia():
    p = P()
    p.box(-.04, 0, 0, 1.04, .78, .06, WOOD2, bev=.025)
    p.box(.57, 0, 0, .26, .16, .06, WOOD2, bev=.025)
    z = .06
    x0 = -.14
    p.box(x0, .02, z, .66, .64, .06, CRUST, bev=.028, seg=2)
    p.box(x0, .02, z + .035, .65, .63, .13, 0xF2BC55, bev=.06, seg=3)
    top = z + .165
    for x, y in ((-.22, .2), (-.02, .23), (.17, .19), (-.12, .09), (.08, .08), (-.22, -.04), (.16, -.03), (-.08, -.12), (.07, -.18), (-.19, -.2), (.2, -.19), (-.0, -.02)):
        p.ball(x0 + x, .02 + y, top - .004, .045, 0xD68A2E, sc=(1.15, 1, .2), n=8)
    for x, y in ((-.16, .15), (.11, .17), (-.03, .04), (.17, -.11), (-.16, -.11)):
        p.ball(x0 + x, .02 + y, top + .022, .056, TOMATO, sc=(1, 1, .8), n=12)
        p.ball(x0 + x - .016, .02 + y + .012, top + .06, .013, 0xFF9A80, n=8)
    for x, y, a in ((.08, .0, .2), (-.09, .21, 1.1), (-.21, .06, 2.0), (.02, -.14, -.4), (.19, .09, .9)):
        p.ring(x0 + x, .02 + y, top + .012, .032, .019, 0x4A2F55, rot=(0, 0, a), n=10, m=4, sc=(1.15, 1, 1))
    for x, y, a in ((-.08, .13, .5), (.1, -.08, 2.2), (-.1, -.2, -.2), (.13, .22, 2.8), (-.22, -.06, 1.4)):
        rosemary(p, x0 + x, .02 + y, top + .006, a)
    # a cut finger showing the airy crumb
    t = P()
    t.box(0, .0, 0, .18, .52, .05, CRUST, bev=.022)
    t.box(0, .0, .03, .175, .515, .12, 0xF2BC55, bev=.05, seg=2)
    t.box(0, -.255, .035, .13, .02, .085, 0xFFE9AE, bev=.008)
    for dx, h in ((-.03, .06), (.025, .09), (.04, .055)):
        t.ball(dx, -.265, h, .017, 0xD9A04A, sc=(1.3, .35, 1), n=8)
    for y in (-.13, .03, .17):
        t.ball(0, y, .146, .038, 0xD68A2E, sc=(1.15, 1, .2), n=8)
    rosemary(t, .0, -.05, .156, 1.3, .12)
    p.join(t, .33, -.04, z, -.14)
    return p


def affogato():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.36, 0), (.52, .04), (.5, .055), (.34, .025), (0, .025)], 0x3B4A66, n=28)
    z = .025
    t = P()
    # a footed tumbler, half full of espresso
    t.lathe(0, 0, 0, [(0, 0), (.2, 0), (.19, .025), (.08, .045), (.075, .08), (.19, .1), (0, .1)], GLASS, n=20)
    t.lathe(0, 0, .095, [(0, 0), (.195, .006), (.238, .19), (0, .19)], 0x4A2412, n=24)                  # espresso seen through the glass
    t.lathe(0, 0, .285, [(.238, 0), (.248, .045), (0, .045)], 0xC98A45, n=24)                           # its crema
    t.lathe(0, 0, .33, [(.248, 0), (.272, .11), (.255, .11), (.233, .004)], GLASS, n=24)
    c = .46
    t.ball(0, .01, c, .2, 0xFFEFC2, n=24)
    for i in range(9):
        a = i * .698
        t.ball(.17 * math.cos(a), .01 + .17 * math.sin(a), c - .09, .065, 0xFFEFC2, sc=(1, 1, .8), n=8)
    # espresso poured over the top
    R = .207
    t.lathe(0, .01, c, [(R * math.cos(q), R * math.sin(q)) for q in (.62, .85, 1.1, 1.35)] + [(0, R)], 0x6B3410, n=24)
    for a, low in ((4.0, -.02), (4.85, .06), (5.7, -.05), (.6, .03), (2.6, .0)):
        q = [.72, .4, .12, low / R]
        pts = [(R * 1.0 * math.cos(e) * math.cos(a), .01 + R * math.cos(e) * math.sin(a), c + R * math.sin(e)) for e in q]
        t.tube(pts, .03, 0x6B3410, m=6, r2=.02)
        t.ball(*pts[-1], .027, 0x6B3410, n=8)
    t.ball(-.05, -.05, c + .19, .025, 0xD9A066, sc=(1.5, 1, .4), n=8)
    leaf(t, .05, .03, c + .205, .065, BASIL, .6)
    leaf(t, .04, .08, c + .2, .055, BASIL, 2.2)
    p.join(t, -.07, .04, z)
    # the little jug the coffee came from, and a spoon
    p.lathe(.34, -.1, .03, [(0, 0), (.085, 0), (.1, .03), (.1, .17), (.11, .2), (.092, .2), (.085, .17), (0, .17)], PLATE, n=16)
    p.cyl(.34, -.1, .175, .086, .016, 0x4A2412, bev=0, n=16)
    p.ring(.455, -.1, .13, .046, .018, PLATE, rot=(math.pi / 2, 0, 0), n=14, m=6)
    spoon(p, (-.3, -.25, .07), (.08, -.37, .07), STEEL, .06)
    for x, y, a in ((.2, -.3, .5), (.29, -.27, 1.9), (-.37, -.09, 2.6)):   # coffee beans
        p.ball(x, y, .052, .046, COCOA, sc=(1.35, .95, .65), rot=(0, 0, a), n=10)
        p.box(x, y, .08, .09, .011, .01, 0xC28A55, bev=0, rot=(0, 0, a))
    return p


def pozole():
    p = P(); C = 0x2F5FA8
    z = bowl(p, .52, .28, C, fill=0xB3261A, level=.84, rim=GOLD)
    p.ring(0, 0, .17, .468, .016, 0xF4EFE6, n=28, m=5)
    r = random.Random(4)
    for x, y in ((-.04, .25), (.14, .22), (.27, .09), (.09, .1), (-.11, .12), (-.25, .17), (.3, -.08), (.17, -.04), (.03, -.04), (.19, .09), (-.32, .01), (.02, .18)):
        p.bead(x, y, z + .02, .064, 0xFFF2C4, (1.1, .95, .85), (0, 0, r.uniform(0, 3)), n=7)
        p.box(x + .012, y - .008, z + .064, .03, .024, .012, 0xFFFDF2, bev=0, rot=(0, 0, x * 30))
    for x, y in ((-.04, -.17), (.22, -.22), (-.3, -.14)):
        chunk(p, x, y, z - .02, .1, 0x8E4A2A, r, .6)
    # a heap of shredded cabbage
    p.ball(-.16, -.02, z, .15, 0xC6E58A, sc=(1.1, 1, .5), n=12)
    for i in range(24):
        a, q = i * 2.4, .16 * math.sqrt((i + .5) / 24)
        x, y = -.16 + q * math.cos(a), -.02 + q * math.sin(a)
        p.box(x, y, z + .075 * math.sqrt(max(0, 1 - (q / .18) ** 2)) + r.uniform(-.008, .012), .12, .018, .016, (0xE4F5B0, 0xB9DE74, 0xF2FAD6)[i % 3], bev=0,
              rot=(r.uniform(-.3, .3), r.uniform(-.3, .3), r.uniform(0, 3)))
    for x, y, a, t in ((.1, -.17, .3, .35), (.17, -.11, -.5, .25), (.04, -.25, 1.0, .3)):
        rot = (t, -.1, a)
        p.cyl(x, y, z + .03, .08, .02, 0xD9305A, rot=rot, n=16, bev=.004)
        o = Euler(rot).to_matrix() @ Vector((0, 0, .009))
        p.cyl(x + o.x, y + o.y, z + .03 + o.z, .062, .016, 0xFFF8F0, rot=rot, n=14, bev=0)
    wedge(p, .4, -.2, .265, a=-.5 - math.pi, s=.14)
    flecks(p, 7, 14, .36, z + .012, 0x4E7A2A, s=.016)
    return p


def half_dome(p, rx, ry, h, z, c, n=14, m=4):
    """Half a squashed ball: flat cut face at y = 0 looking to the front (-y), round side behind."""
    rings = []
    for j in range(m + 1):
        t = math.pi / 2 * j / m * .96
        rings.append([(rx * math.cos(math.pi * i / n) * math.cos(t), ry * math.sin(math.pi * i / n) * math.cos(t), z + h * math.sin(t)) for i in range(n + 1)])
    return loft(p, rings, c)


def tortas():
    p = P(); z = plate(p, .62, 0x3FA796, CREAM)
    R = .29
    def half(seed):
        t = P(); r = random.Random(seed)
        half_dome(t, R, .23, .06, 0, CRUST, n=12, m=3)
        half = arc(0, 0, R * .93, 0, math.pi, 9)
        t.prism(0, .006, .055, [(u, v * .74) for u, v in half], .035, 0x7A3A26, bev=.008)   # beans
        for i in range(6):                                                                   # beef
            x = -.215 + i * .086
            t.box(x, .02 + r.uniform(0, .015), .08 + r.uniform(0, .012), .115, .075, .07, (0x8E4222, 0x6E2E18, 0xA8542A)[i % 3], bev=.022, rot=(r.uniform(-.2, .2), r.uniform(-.25, .25), r.uniform(-.4, .4)))
        for x in (-.15, .02, .17):                                                           # tomato
            t.box(x, .012, .148, .15, .07, .034, TOMATO, bev=0)
        for i in range(5):                                                                   # avocado
            x = -.19 + i * .095
            t.box(x, .012, .178, .12, .085, .048, 0xB8D94A, bev=0, rot=(0, -.25, 0))
            t.box(x, -.032, .19, .08, .01, .022, 0xE4EE8A, bev=0, rot=(0, -.25, 0))
        for i in range(7):                                                                   # lettuce and onion
            x = -.24 + i * .08
            t.bead(x, .01 + .02 * (i % 2), .228, .05, (0x5BA552, 0x74B84C)[i % 2], (1.2, 1, .55), n=7)
        t.prism(0, .012, .238, [(u * 1.02, v * .76) for u, v in half], .025, 0xFFE2A0, bev=.006)   # cut face of the top bun
        half_dome(t, R * 1.02, .235, .15, .262, 0xEBA545, n=12)
        for x, y in ((-.13, .06), (-.02, .11), (.09, .07), (.02, .04), (.15, .045)):
            top = .262 + .15 * math.sqrt(max(0, 1 - (x / (R * 1.02)) ** 2 - (y / .235) ** 2))
            t.box(x, y, top - .006, .045, .026, .014, 0xFFF0C8, bev=0, rot=(0, 0, x * 20))
        return t
    p.join(half(1), -.24, .06, z, -.38)
    p.join(half(2), .27, -.04, z, .34)
    for x, y, a in ((.0, -.34, .2), (.08, -.37, 1.4)): leaf(p, x, y, z + .02, .06, BASIL, a)
    lemon(p, -.34, -.27, z, .3, .09, LIME, 0xCFEA8C)
    p.ball(.02, .34, z + .03, .1, 0x4F8A2E, sc=(1.9, .5, .45), rot=(0, 0, -.1), n=8)
    return p


def melon(p, x, y, z, a, s=.17, lean=0):
    """A triangle slice of watermelon standing up."""
    def part(h, outline, th, c):
        t = p.prism(0, 0, 0, outline, th, c, bev=.008)
        t.rotation_euler = (math.pi / 2, lean, a)
        t.location = (x, y, z + h)
    out = arc(0, s, s, math.pi * 1.22, math.pi * 1.78, 7) + [(0, s * .98)]
    part(0, out, .07, 0xF0405A)
    rind = arc(0, s, s * 1.0, math.pi * 1.22, math.pi * 1.78, 7)
    white = rind + list(reversed(arc(0, s, s * .87, math.pi * 1.22, math.pi * 1.78, 7)))
    part(0, [(u, v) for u, v in white], .076, 0xF2F6D0)
    green = arc(0, s, s * 1.1, math.pi * 1.22, math.pi * 1.78, 7) + list(reversed(arc(0, s, s * .985, math.pi * 1.22, math.pi * 1.78, 7)))
    part(0, green, .082, 0x3F8F3A)
    for u, v in ((-.03, .42), (.04, .5), (0, .66)):
        o = Euler((math.pi / 2, lean, a)).to_matrix() @ Vector((u * s / .17, v * s, .038))
        p.ball(x + o.x, y + o.y, z + o.z, .012, 0x3B2430, n=6)


def agua_fresca():
    p = P(); JUICE = 0xF2496E
    p.cyl(0, 0, 0, .5, .045, WOOD3, bev=.015, n=24)
    z = .045
    t = P()
    t.lathe(0, 0, 0, [(0, 0), (.2, 0), (.235, .02), (.235, .05)], GLASS, n=24)
    t.lathe(0, 0, .05, [(.235, 0), (.31, .1), (.325, .22), (.3, .36), (.235, .45), (0, .45)], JUICE, n=24)
    t.lathe(0, 0, .5, [(.235, 0), (.225, .05), (.255, .11), (.225, .11), (.2, .05), (.2, .0)], GLASS, n=24)
    t.ring(0, 0, .61, .24, .022, BLUE, n=24, m=5)
    t.cyl(0, 0, .535, .207, .02, 0xFF6E8A, bev=0, n=24)
    for x, y, w in ((-.08, -.06, .5), (.07, -.07, 1.2), (-.06, .08, 2.0)):
        t.box(x, y, .53, .09, .09, .075, 0xFF3D5E, bev=.016, rot=(.25, .2, w))
    for x, y in ((.05, .05), (-.13, .02)):
        t.box(x, y, .545, .085, .085, .06, 0xEAF7FF, bev=.018, rot=(.2, -.2, x * 20))
    for a, h in ((4.2, .26), (4.75, .17), (5.3, .29), (5.05, .39)):     # seeds seen through the glass
        rr = .325 if h < .32 else .29
        t.ball(rr * math.cos(a), rr * math.sin(a), h, .018, 0x5A2438, sc=(.6, 1, 1.4), rot=(0, 0, a), n=6)
    t.ring(0, 0, .1, .31, .012, GLASS, n=24, m=4)
    straw(t, 0x3FA796, .07, .08, .42, .48)
    melon(t, .2, -.05, .5, -.2, .24, .3)
    rot = (math.pi / 2, .2, -.9)
    t.cyl(-.215, -.06, .6, .11, .032, LIME, rot=rot, n=16, bev=.008)
    o = Euler(rot).to_matrix() @ Vector((0, 0, .008))
    t.cyl(-.215 + o.x, -.06 + o.y, .6 + o.z, .088, .024, 0xE4F5A8, rot=rot, n=14, bev=0)
    p.join(t, -.04, .06, z)
    melon(p, .29, -.27, z, .25, .2)
    wedge(p, -.3, -.25, z, a=.5, s=.11)
    return p


# ---- Filipino and Chinese ----------------------------------------------------------------------------------------

def longsilog():
    p = P(); z = plate(p, .62, 0xF6C453, 0xE8783A)
    # garlic rice
    rice(p, .2, .17, z, .22, .2, 0xFFF4D6, grains=14, seed=5)
    top = dome(.2, .17, z, .22, .2)
    for i in range(8):
        a = i * 2.4; q = .15 * math.sqrt((i + .5) / 8)
        x, y = .2 + q * math.cos(a), .17 + q * math.sin(a)
        p.box(x, y, top(x, y) - .004, .032, .026, .018, 0xB5651D, bev=0, rot=(0, 0, a))
    flecks(p, 3, 6, .11, lambda x, y: top(x, y) + .004, SCALLION, .2, .17)
    # three short fat sausages tied at the ends
    for i, (x, y, a) in enumerate(((-.27, .25, .12), (-.23, .06, -.02), (-.2, -.13, -.14))):
        ux, uy = math.cos(a), math.sin(a)
        pts = [(x + ux * t, y + uy * t - abs(t) * .12 + .012, z + .09) for t in (-.11, -.04, .04, .11)]
        sausage(p, pts, .088, 0xB8321E)
        for e, s in ((pts[0], -1), (pts[-1], 1)):
            p.ball(e[0] + ux * s * .085, e[1] + uy * s * .085, e[2], .024, 0x8E2414, n=8)
        for t in (-.07, .01, .08):
            p.box(x + ux * t, y + uy * t - abs(t) * .12 + .012, z + .171, .022, .11, .012, 0x6E1C10, bev=0, rot=(0, 0, a + .5))
        p.ball(x - .02 * ux, y + .045, z + .16, .022, 0xF2886A, sc=(2.6, .7, .5), rot=(0, 0, a), n=8)
    egg(p, .18, -.21, z, .2)
    for i, x in enumerate((.4, .43)):
        p.cyl(x, -.03 - i * .09, z + i * .012, .07, .028, TOMATO, rot=(0, -.15, 0), n=14, bev=.008)
        p.cyl(x, -.03 - i * .09, z + .022 + i * .012, .042, .012, 0xFF9A70, rot=(0, -.15, 0), n=12, bev=0)
    dip(p, -.17, -.38, z, 0xF0E4B0, .1, .075, BLUE)
    for x, y in ((-.2, -.39), (-.14, -.36)): p.box(x, y, z + .068, .03, .022, .012, TOMATO, bev=0, rot=(0, 0, x * 30))
    return p


def bok_choy(p, x, y, z, a, s=1.0):
    ca, sa = math.cos(a), math.sin(a)
    def at(u, v): return x + u * ca - v * sa, y + u * sa + v * ca
    for v in (-.035, 0, .035):
        p.tube([(*at(-.13 * s, v * s * .5), z), (*at(-.04 * s, v * s), z + .018), (*at(.05 * s, v * s * 1.4), z + .02)], .026 * s, 0xF2F8DC, m=6, r2=.018 * s)
    for v, w in ((-.055, -.35), (0, 0), (.055, .35)):
        p.ball(*at((.1 - abs(v) * .4) * s, v * s), z + .028 + (.01 if v == 0 else 0), .078 * s, 0x3F8F3A if v else 0x5BA552, sc=(1.25, .72, .26), rot=(0, 0, a + w), n=10)


def kare_kare():
    p = P(); CLAY, CLAY2 = 0xA8552F, 0x8E4426
    p.box(0, 0, 0, 1.22, .86, .025, 0xD9AE62, bev=.006)
    for x in (-.5, -.3, .3, .5): p.box(x, 0, .018, .03, .84, .012, 0xB98A45, bev=0)
    z = .032
    t = P()
    t.lathe(0, 0, 0, [(0, 0), (.27, 0), (.4, .07), (.45, .18), (.41, .27), (.44, .31), (.385, .315), (.37, .26), (0, .24)], CLAY, n=26)
    t.ring(0, 0, .305, .415, .032, CLAY2, n=26, m=5)
    for k in (-1, 1): t.ring(k * .47, 0, .22, .075, .032, CLAY2, n=14, m=6)
    t.cyl(0, 0, .25, .39, .035, 0xE8921E, bev=0, n=26)
    s = .285; r = random.Random(6)
    for x, y in ((-.17, .09), (.04, .02), (-.04, -.19), (.18, .15)):
        t.box(x, y, s - .035, .15, .13, .12, 0x7A3418, bev=.04, rot=(r.uniform(-.2, .2), r.uniform(-.2, .2), r.uniform(0, 3)))
        t.ball(x, y - .01, s + .082, .045, 0xE8921E, sc=(1.4, 1, .25), rot=(0, 0, x * 9), n=8)
    bok_choy(t, .19, -.07, s + .005, -.35, 1.15)
    bok_choy(t, -.05, .24, s + .005, 2.7, .95)
    for x, y, a in ((-.23, -.09, .9), (-.19, -.13, .75)):
        log(t, x, y, s - .005, .024, .26, 0x5BA552, a)
    for x, y in ((.26, .07), (-.27, .03)):
        t.cyl(x, y, s - .01, .065, .05, 0x6B3A7A, rot=(.15, .1, 0), n=12, bev=.012)
        t.cyl(x, y, s + .025, .045, .02, 0xF2E2B0, rot=(.15, .1, 0), n=12, bev=0)
    flecks(t, 9, 12, .3, s + .008, 0xF6C35A, s=.02)
    p.join(t, -.1, .06, z)
    # shrimp paste on the side
    dip(p, .42, -.25, z, 0x9A3A5A, .15, .11, PLATE)
    r = random.Random(3)
    for i in range(7):
        a = i * 2.4; q = .085 * math.sqrt((i + .5) / 7)
        p.ball(.42 + q * math.cos(a), -.25 + q * math.sin(a), z + .09, .027, (0xB8506A, 0x7A2A44)[i % 2], sc=(1.3, 1, .7), n=6)
    return p


def ube_cake():
    p = P(); z = plate(p, .58, 0xFFFDF6, GOLD)
    UBE, UBE2, CRM, DEEP = 0x8A55C0, 0xA878D8, 0xFFF4DE, 0x6A3AA0
    R, span, a = .66, .84, -.08
    tip = Vector((-.34, -.1, 0))
    ca, sa = math.cos(a), math.sin(a)
    def outline(grow): return [(-(grow - 1) * .5, 0)] + arc(0, 0, R * grow, -span / 2, span / 2, 8)
    h = z
    for i, (c, th) in enumerate(((UBE, .085), (CRM, .042), (UBE2, .085), (CRM, .042), (UBE, .085))):
        g = (1.0, 1.012)[i % 2]
        p.prism(tip.x, tip.y, h, outline(g), th + .006, c, bev=.01, rot=(0, 0, a))
        h += th
    p.prism(tip.x, tip.y, h, outline(1.03), .055, DEEP, bev=.022, rot=(0, 0, a))
    top = h + .055
    def at(d, side): return tip.x + d * ca - side * sa, tip.y + d * sa + side * ca
    for d, side in ((.56, -.15), (.6, .0), (.56, .15)):
        x, y = at(d, side)
        p.ball(x, y, top + .018, .065, 0xC9A0EC, sc=(1, 1, .6), n=12)
        for i in range(5):
            b = i * 1.256
            p.ball(x + .045 * math.cos(b), y + .045 * math.sin(b), top + .008, .028, 0xC9A0EC, n=8)
        p.ball(x, y, top + .065, .028, 0xE8D0FA, n=8)
    r = random.Random(5)
    for i in range(26):
        d = r.uniform(.14, .47); side = r.uniform(-.8, .8) * d * math.tan(span / 2)
        x, y = at(d, side)
        p.box(x, y, top - .006, .028, .025, .022, (0xC9A0EC, 0xE8D0FA, 0x8A55C0)[i % 3], bev=0, rot=(r.random(), r.random(), r.random() * 3))
    x, y = at(.33, .0)
    leaf(p, x, y, top + .025, .075, BASIL, .4)
    for x, y in ((-.3, -.27), (-.23, -.33), (-.12, -.32), (.02, -.38), (-.4, -.2), (.12, -.34)):
        p.box(x, y, z - .004, .035, .03, .028, (UBE, 0xC9A0EC)[int(x * 50) % 2], bev=0, rot=(.3, .3, x * 20))
    return p


def bibingka():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.46, 0), (.6, .05), (.57, .07), (.44, .035), (0, .035)], TERRA, n=28)
    # banana leaf: a square with a midrib and ribs
    a = .72
    p.box(0, 0, .035, .8, .8, .038, 0x3E8A3C, bev=.008, rot=(0, 0, a))
    for i in range(-3, 4):
        d = i * .11
        p.box(-d * math.sin(a), d * math.cos(a), .069, .77, .01, .009, 0x5BA552 if i else 0x8FCB5A, bev=0, rot=(0, 0, a))
    z = .074
    p.lathe(0, 0, z, [(0, 0), (.33, 0), (.375, .05), (.378, .11), (.345, .14), (0, .15)], 0xF6B93B, n=28)
    p.ring(0, 0, z + .12, .355, .028, 0xD9861F, n=28, m=5)
    top = z + .147
    for x, y, s in ((-.2, .12, .09), (.14, .17, .075), (.19, -.14, .09), (-.12, -.19, .07), (.0, .24, .05), (-.26, -.04, .055)):
        p.ball(x, y, top - .008, s, 0xC9701E, sc=(1.2, .9, .16), rot=(0, 0, x * 9), n=10)
    # salted egg slices
    for x, y, rz in ((-.17, .1, .9), (.17, -.07, -.5), (-.08, -.19, .1)):
        p.ball(x, y, top + .012, .1, 0xFFFDF4, sc=(1.25, .85, .24), rot=(0, 0, rz), n=18)
        p.ball(x, y, top + .032, .056, 0xF2741C, sc=(1.1, 1, .45), n=12)
    for x, y, rz in ((.17, .14, .25), (.11, .18, 1.0), (.2, .1, -.45)):
        p.box(x, y, top + .002 + rz * .006, .17, .05, .022, 0xFFD94A, bev=.007, rot=(0, 0, rz))
    r = random.Random(9)
    for i in range(34):
        q, b = r.uniform(.03, .16), r.uniform(0, 6.28)
        x, y = q * math.cos(b) * .75, q * math.sin(b) * .75
        p.box(x, y, top + r.uniform(-.002, .025), .06, .014, .012, 0xFFFFFF, bev=0, rot=(r.uniform(-.3, .3), r.uniform(-.3, .3), r.uniform(0, 3)))
    return p


def sweet_sour_pork():
    p = P(); oval(p, .68, .5, 0x2E5C86); p.ring(0, 0, .077, 1, .014, CREAM, n=28, m=4, sc=(.655, .48, 1))
    z = .03
    p.ball(0, 0, z, .4, 0xC92E16, sc=(1.15, .8, .09), n=20)
    r = random.Random(12)
    def pork(x, y, h):
        p.box(x, y, h, .15, .13, .11, r.choice((0xE8481C, 0xD93A14, 0xF2621E)), bev=.045, rot=(r.uniform(-.3, .3), r.uniform(-.3, .3), r.uniform(0, 3)))
        p.ball(x - .02, y + .018, h + .1, .022, 0xFFA45A, sc=(1.6, .9, .5), rot=(0, 0, x * 9), n=8)
    def pine(x, y, h, a):
        out = arc(0, 0, .11, .35, math.pi - .35, 4) + list(reversed(arc(0, 0, .035, .35, math.pi - .35, 3)))
        p.prism(x, y, h, out, .07, 0xFFD23A, bev=.016, rot=(r.uniform(-.2, .2), r.uniform(-.2, .2), a))
    def pep(x, y, h, c):
        p.box(x, y, h, .13, .1, .04, c, bev=.014, rot=(r.uniform(-.45, .45), r.uniform(-.45, .45), r.uniform(0, 3)))
    for x, y in ((-.3, .06), (-.14, .17), (.1, .2), (.29, .08), (.22, -.14), (-.02, -.19), (-.22, -.13), (.0, .01)):
        pork(x, y, z + .02)
    for x, y in ((-.14, .03), (.12, .06), (.0, -.09)):
        pork(x, y, z + .12)
    pine(-.02, .08, z + .14, .3); pine(.21, -.02, z + .1, -1.6); pine(-.27, -.04, z + .09, 1.5); pine(.07, -.21, z + .09, -.3); pine(.2, .15, z + .09, 2.6)
    for x, y, h, c in ((-.07, -.06, .2, 0x4C9A45), (.1, -.07, .18, 0xD6221E), (-.23, .11, .13, 0x4C9A45), (-.12, -.19, .09, 0xD6221E),
                       (.06, .14, .14, 0x4C9A45), (.34, -.05, .06, 0x4C9A45), (-.02, .2, .09, 0xD6221E), (.02, .0, .23, 0x74B84C)):
        pep(x, y, z + h, c)
    flecks(p, 4, 10, .19, z + .235, 0xFFF4DC, s=.012)
    for x, y, a in ((-.46, -.16, .5), (-.5, -.08, 2.0)): leaf(p, x, y, .09, .075, BASIL, a)
    return p


def wonton(p, x, y, z, a, s=1.0):
    ca, sa = math.cos(a), math.sin(a)
    def at(u, v, h): return (x + u * ca - v * sa, y + u * sa + v * ca, z + h)
    # a ruffled skirt of wrapper behind a plump belly
    n = 14
    def ring(k, h, lift):
        return [at((k + (.18 if i % 2 else 0) * k) * .13 * s * math.cos(2 * math.pi * i / n) - .02 * s,
                   (k + (.18 if i % 2 else 0) * k) * .1 * s * math.sin(2 * math.pi * i / n),
                   h + (lift if i % 2 else 0)) for i in range(n)]
    loft(p, [ring(.6, -.01, 0), ring(1.0, .012, .022), ring(.97, .024, .022), ring(.5, .035, 0)], 0xFFF2CC, smooth=False)
    p.ball(*at(.02 * s, 0, .045), .068 * s, 0xFFF3CE, sc=(1.15, 1, .8), rot=(0, 0, a), n=14)
    p.bead(*at(.035 * s, 0, .09), .032 * s, 0xF0A070, (1.2, 1, .4), (0, 0, a), n=6)
    for v in (-.03, .03):
        p.bead(*at(-.05 * s, v * s, .075), .037 * s, 0xFFF6DA, (1.4, .7, .8), (0, 0, a + v * 12), n=6)


def wonton_soup():
    p = P(); C = 0xC7372F
    z = bowl(p, .52, .28, C, fill=0xF0CE7E, level=.82, rim=GOLD)
    for x, y, a, s in ((-.21, .1, 2.5, 1.1), (.07, .22, 1.2, 1.05), (-.19, -.17, 3.9, 1.1), (.09, -.19, 5.2, 1.1), (.02, .03, .3, 1.0)):
        wonton(p, x, y, z + .006, a, s)
    bok_choy(p, .24, .03, z, .35, 1.35)
    for x, y in ((-.05, .14), (-.08, -.06), (.2, .18), (-.33, -.03), (.21, -.09)):
        p.ring(x, y, z + .018, .028, .013, 0x4FA83A, rot=(.2, .1, x * 9), n=10, m=4)
    spoon(p, (.29, -.19, z + .02), (.56, -.36, .37), CREAM)
    return p


def congee():
    p = P(); C = 0x35608F
    z = bowl(p, .52, .28, C, fill=0xF7EFDA, level=.84, rim=CREAM)
    top = dome(0, 0, z - .03, .43, .06)
    p.ball(0, 0, z - .03, .43, 0xFFFBEF, sc=(1, 1, .14), n=26)
    r = random.Random(2)
    for i in range(18):
        a, q = i * 2.4, .37 * math.sqrt((i + .5) / 18)
        x, y = q * math.cos(a), q * math.sin(a)
        p.ball(x, y, top(x, y) - .006, .022, 0xFFFFFF, sc=(1.6, 1, .7), rot=(0, 0, r.uniform(0, 3)), n=6)
    half_egg(p, -.15, .09, z + .04, .5, .11, 0xFFA01E)
    # fried dough stick pieces
    for x, y, a, h in ((.18, .11, .5, .0), (.22, -.06, -.35, .005), (.14, .03, 1.5, .065)):
        ux, uy = math.cos(a), math.sin(a)
        for s in (-.033, .033):
            sausage(p, [(x - uy * s + ux * t, y + ux * s + uy * t, z + .068 + h) for t in (-.07, 0, .07)], .04, 0xF2B54A, m=6)
        p.box(x, y, z + .1 + h, .13, .01, .008, 0xC9822A, bev=0, rot=(0, 0, a))
    for i in range(8):
        a, q = i * 2.4, .12 * math.sqrt((i + .5) / 8)
        x, y = -.03 + q * math.cos(a), -.14 + q * math.sin(a)
        p.ring(x, y, top(x, y) + .016 + .012 * (i % 2), .03, .013, (0x4FA83A, 0x8FD05A)[i % 2], rot=(r.uniform(-.3, .3), r.uniform(-.3, .3), 0), n=10, m=4)
    for i in range(7):
        x, y = .02 + r.uniform(-.08, .08), .23 + r.uniform(-.05, .05)
        p.box(x, y, top(x, y) + .006, .09, .016, .014, 0xF2C25C, bev=0, rot=(0, 0, r.uniform(-.5, .9)))
    for x, y in ((-.05, .0), (.04, -.02), (-.27, -.06)): p.ball(x, y, top(x, y) + .012, .022, 0xC92E1E, sc=(1.4, 1, .5), rot=(0, 0, x * 20), n=6)
    spoon(p, (-.24, -.17, z + .045), (-.53, -.37, .37), 0x3FA796, .095)
    return p


# ---- Pub and Chef ------------------------------------------------------------------------------------------------

def bangers_mash():
    p = P(); z = plate(p, .62, 0x4A6FA5, CREAM)
    GRAVY = 0x7A3A18
    p.ball(.03, -.04, z, .4, GRAVY, sc=(1.1, .92, .09), n=20)
    MASH = 0xFFE7A0
    p.ball(-.02, .15, z + .05, .26, MASH, sc=(1.05, .95, .72), n=20)
    p.ball(-.02, .15, z + .19, .17, MASH, sc=(1, 1, .65), n=16)
    pts = [(-.02 + (.11 - i * .009) * math.cos(i * .75), .15 + (.11 - i * .009) * math.sin(i * .75), z + .25 + i * .006) for i in range(13)]
    p.tube(pts, .035, 0xFFEDB4, m=6, r2=.012)
    # gravy over the top
    p.ball(-.03, .12, z + .315, .08, GRAVY, sc=(1.2, 1.05, .3), n=14)
    for d in ((-.1, -.08), (.07, -.1)):
        p.tube([(-.03, .11, z + .325), (-.03 + d[0] * .9, .12 + d[1] * .9, z + .295), (-.03 + d[0] * 1.6, .12 + d[1] * 1.6, z + .2)], .028, GRAVY, m=6, r2=.018)
    # three sausages leaning on the mash
    for i, (x, a) in enumerate(((-.23, -.3), (-.015, .02), (.2, .33))):
        ux, uy = math.sin(a), math.cos(a)
        y0 = -.3 + abs(a) * .12
        pts = [(x + ux * d, y0 + uy * d, z + h) for d, h in ((-.0, .085), (.09, .11), (.18, .155), (.26, .215))]
        sausage(p, pts, .072, 0xA9501F)
        for k, (d, h) in enumerate(((.05, .097), (.135, .13), (.22, .183))):
            p.box(x + ux * d, y0 + uy * d, z + h + .067, .1, .022, .012, 0x5E2A10, bev=0, rot=(.4, 0, -a + .45))
        p.ball(x + ux * .1 - .022, y0 + uy * .1, z + .18, .018, 0xE8975A, sc=(.8, 3, .5), rot=(.4, 0, -a), n=8)
    for x, y, a in ((.3, -.2, .4), (-.3, -.17, 2.1), (.09, -.34, 1.2), (-.14, -.33, .2)):
        p.ring(x, y, z + .05, .052, .013, 0xE8A848, rot=(0, 0, a), n=12, m=4, sc=(1.2, .85, 1))
    r = random.Random(4)
    for x, y, h in ((.3, .14, 0), (.37, .08, 0), (.3, .04, 0), (.38, -.01, 0), (.34, .2, 0), (.42, .15, 0), (.33, .11, .06), (.37, .03, .055), (.25, .23, 0), (.45, .05, 0), (.34, -.08, 0)):
        p.ball(x, y, z + .05 + h, .042, r.choice((0x6DB83C, 0x58A632)), n=8)
    return p


def beef_pie():
    p = P()
    E, RIM = 0xF4EFE6, 0x2F5FA8
    p.lathe(0, 0, 0, [(0, 0), (.4, 0), (.45, .03), (.54, .2), (.5, .2), (.43, .06), (0, .06)], E, n=30)
    p.ring(0, 0, .2, .52, .028, RIM, n=30, m=6)
    for k in (-1, 1): p.box(k * .58, 0, .17, .13, .22, .045, RIM, bev=.02)
    GAP0, GAP1 = -1.75, -.75
    n = 24
    def sector(r, a0=GAP1, a1=GAP0 + 2 * math.pi): return [(0, 0)] + arc(0, 0, r, a0, a1, n)
    PASTRY, BAKED, FILL = 0xF2AE42, 0xD9862A, 0x6E2E14
    p.cyl(0, 0, .05, .44, .06, FILL, bev=0, n=28)                                  # gravy on the dish floor
    p.prism(0, 0, .1, sector(.455), .14, FILL, bev=0)
    # domed lid: a loft of shrinking sectors
    rings = []
    for r_, h in ((.485, .235), (.495, .262), (.45, .3), (.32, .34), (.16, .362), (.02, .37)):
        rings.append([(u, v, h) for u, v in sector(r_)])
    loft(p, rings, PASTRY, smooth=False)
    for i in range(20):                                                            # crimped edge
        a = GAP1 + .06 + (2 * math.pi - (GAP1 - GAP0) - .12) * i / 19
        p.bead(.47 * math.cos(a), .47 * math.sin(a), .268, .055, BAKED, (1.15, .95, .75), (0, 0, a), n=7)
    # the cut faces show meat and vegetables
    r = random.Random(7)
    for a, s in ((GAP0, 1), (GAP1, -1)):
        nx, ny = -math.sin(a) * s * -1, math.cos(a) * s * -1
        for i, (d, h) in enumerate(((.12, .14), (.24, .2), (.33, .13), (.41, .19), (.2, .12), (.37, .24), (.1, .22))):
            x, y = d * math.cos(a) + nx * .012, d * math.sin(a) + ny * .012
            p.box(x, y, h - .03, .075, .045, .06, (0x8E3A1C, 0xF5852B, 0x8E3A1C, 0xA84A22, 0x6DB83C, 0x4A1C0C, 0xF5852B)[i], bev=.016, rot=(0, 0, a))
    for x, y, c in ((.1, -.29, 0x8E3A1C), (.19, -.36, 0xF5852B), (.05, -.39, 0x6DB83C), (.17, -.22, 0x6DB83C), (.07, -.19, 0x8E3A1C), (.0, -.31, 0xF5852B), (.12, -.4, 0x8E3A1C)):
        p.box(x, y, .09, .085, .075, .07, c, bev=.025, rot=(.2, .2, x * 20))
    # pastry leaves and a steam slit
    for x, y, a in ((-.16, .14, 2.4), (-.02, .2, 1.4), (-.22, -.0, -2.9)):
        h = .357 - (x * x + y * y) * .2
        out = [(-.12, 0), (-.06, -.052), (.03, -.052), (.12, 0), (.03, .052), (-.06, .052)]
        p.prism(x, y, h, out, .03, 0xFFC763, bev=.012, rot=(y * .25, -x * .25, a))
        p.box(x, y, h + .026, .17, .009, .008, BAKED, bev=0, rot=(y * .25, -x * .25, a))
    for a in (.0, 1.25, -1.0):
        p.box(.14 + .03 * math.cos(a + 1.57), .07 + .03 * math.sin(a + 1.57), .347, .12, .022, .016, 0x6E2E14, bev=0, rot=(0, .14, a * .5 + .2))
    return p


def potato(p, x, y, z, a, L=.36, w=.085, roll=0, pitch=0):
    """A potato wedge: two pale cut faces meeting in an edge on top, brown skin underneath."""
    M = Matrix.Translation((x, y, z + w * .9)) @ Euler((0, pitch, a)).to_matrix().to_4x4() @ Matrix.Rotation(roll, 4, 'X')
    flesh, skin = [], []
    for i, k in enumerate((.14, .78, 1, .78, .14)):
        u = -L / 2 + L * i / 4
        arc_ = [(w * math.cos(t), w * math.sin(t)) for t in (math.pi * (1.0 + j / 4) for j in range(5))]
        flesh.append([M @ Vector((u, v * k * .9, h * k * .78)) for v, h in arc_[1:-1]] + [M @ Vector((u, w * k, .0)), M @ Vector((u, 0, w * k * .9)), M @ Vector((u, -w * k, 0))])
        skin.append([M @ Vector((u, v * k, h * k * .95)) for v, h in arc_] + [M @ Vector((u, v * k * .8, h * k * .66)) for v, h in reversed(arc_[::2])])
    loft(p, flesh, 0xFFCF5A, smooth=False)
    loft(p, skin, 0x9A4E1A)


def loaded_wedges():
    p = P(); oval(p, .68, .52, 0xA8332C); p.ring(0, 0, .077, 1, .016, CREAM, n=24, m=3, sc=(.65, .5, 1))
    z = .03; r = random.Random(15)
    for x, y, a in ((-.36, .08, 1.9), (-.24, -.19, .6), (.05, -.27, -.1), (.31, -.17, -.8), (.37, .1, 1.45), (.14, .26, .25), (-.15, .25, -.4)):
        potato(p, x, y, z, a, .37, .098, -math.copysign(.95 if y < .12 else .55, math.cos(a)))
    for x, y, a in ((-.17, .03, 1.2), (.15, .03, 2.0), (.0, -.11, .1), (.02, .14, -.2)):
        potato(p, x, y, z + .09, a, .36, .092, r.uniform(-.3, .3), r.uniform(-.2, .2))
    CH = 0xFF9F1C
    for x, y, h, s in ((-.02, .02, .23, .17), (-.17, .02, .2, .09), (.16, .06, .19, .1), (.02, -.14, .19, .09), (.04, .17, .19, .08)):
        p.ball(x, y, z + h, s, CH, sc=(1.15, 1, .28), rot=(0, 0, x * 9), n=10)
    for x, y, h in ((-.26, -.05, .2), (.2, -.11, .17), (.07, -.24, .17), (.26, .11, .18), (-.13, .2, .18)):
        p.tube([(x * .55, y * .55, z + .26), (x * .85, y * .85, z + h + .045), (x, y, z + h - .03)], .032, CH, m=5, r2=.016)
    p.ball(.0, .02, z + .3, .11, 0xFFFDF6, sc=(1.15, 1.05, .5), n=16)
    p.ball(.01, .02, z + .355, .06, 0xFFFDF6, sc=(1, 1, .7), n=10)
    for i in range(11):
        a = i * 2.4; q = .12 + .14 * ((i * 5) % 11) / 11
        x, y = q * math.cos(a), q * math.sin(a) * .85
        p.box(x, y, z + .285 - q * .25, .06, .045, .032, (0xB8321E, 0x8E2414)[i % 2], bev=0, rot=(r.uniform(-.3, .3), r.uniform(-.3, .3), r.uniform(0, 3)))
    for i in range(9):
        a = i * 2.4 + 1.1; q = .05 + .19 * ((i * 4) % 9) / 9
        x, y = q * math.cos(a), q * math.sin(a) * .85
        h = z + .4 - q * .7 if q < .12 else z + .315 - q * .25
        if i % 3: p.box(x, y, h, .038, .03, .02, 0x6DBE45, bev=0, rot=(r.uniform(-.4, .4), r.uniform(-.4, .4), a))
        else: p.ring(x, y, h, .028, .013, 0x4FA83A, rot=(r.uniform(-.4, .4), r.uniform(-.4, .4), 0), n=10, m=4)
    return p


def cocktail():
    p = P()
    p.cyl(0, 0, 0, .4, .04, 0x2F3A55, bev=.014, n=24)
    p.ring(0, 0, .04, .34, .008, GOLD, n=24, m=4)
    z = .04
    t = P()
    t.lathe(0, 0, 0, [(0, 0), (.2, 0), (.19, .018), (.05, .04), (.028, .08), (.028, .35), (.05, .37), (0, .37)], GLASS, n=20)
    t.lathe(0, 0, .36, [(0, 0), (.13, .012), (.215, .07), (.25, .15), (0, .15)], 0xE8245E, n=24)     # pink below
    t.lathe(0, 0, .51, [(.25, 0), (.272, .055), (.282, .1), (0, .1)], 0xFF8A2A, n=24)                # orange above
    t.lathe(0, 0, .61, [(.282, 0), (.29, .05), (.274, .05), (.268, .002)], GLASS, n=24)
    t.ring(0, 0, .66, .282, .009, 0xF4FCFF, n=24, m=4)
    top = .61
    # a long citrus twist curling over the rim
    pts = []
    for i in range(22):
        s = i / 21; a = s * math.pi * 5
        pts.append((-.06 - .3 * s + .045 * math.cos(a) * .5, -.03 - .09 * s + .045 * math.cos(a), top + .09 + .045 * math.sin(a) - .12 * s * s))
    t.tube(pts, .022, 0xFFD02E, m=6, r2=.016)
    # cherry on a pick
    t.tube([(-.02, .0, top - .02), (.1, .0, top + .11), (.2, .0, top + .21)], .011, WOOD3, m=5)
    t.ball(.09, 0, top + .085, .078, 0xC8102E, n=16)
    t.ball(.067, -.035, top + .135, .018, 0xFF8A9A, n=6)
    t.ball(.19, 0, top + .2, .026, GOLD, n=8)
    rot = (math.pi / 2 - .15, 0, .35)
    t.cyl(.23, -.15, .66, .125, .03, 0xFF8A1E, rot=rot, n=18, bev=.008)
    o = Euler(rot).to_matrix() @ Vector((0, 0, .009))
    t.cyl(.23 + o.x, -.15 + o.y, .66 + o.z, .104, .022, 0xFFC04A, rot=rot, n=16, bev=0)
    for k in range(4):
        e = Euler(rot).to_matrix() @ Vector((0, 0, .022))
        t.box(.23 + e.x, -.15 + e.y, .66 + e.z - .003, .19, .008, .006, 0xFFE9B0, bev=0, rot=(rot[0] - math.pi / 2, k * math.pi / 4, rot[2]))
    p.join(t, 0, .03, z)
    for x, y in ((.25, -.19), (.3, -.08)):
        p.ball(x, y, z + .05, .055, 0xC8102E, n=12)
        p.tube([(x, y, z + .095), (x + .02, y + .02, z + .15), (x + .065, y + .03, z + .17)], .009, 0x5C7A2E, m=4)
    return p


def duck_confit():
    p = P(); C = 0x4A2F55
    p.lathe(0, 0, 0, [(0, 0), (.4, 0), (.58, .055), (.6, .075), (.56, .082), (.39, .032), (0, .032)], C, n=28)
    p.ring(0, 0, .078, .575, .012, GOLD, n=28, m=5)
    z = .032
    p.ball(-.03, .0, z, .34, 0x7C8A34, sc=(1.1, .95, .22), n=20)
    top = dome(-.03, 0, z, .374, .075, .323)
    r = random.Random(4)
    for i in range(26):
        a, q = i * 2.4, .33 * math.sqrt((i + .5) / 26)
        x, y = -.03 + q * math.cos(a) * 1.1, q * math.sin(a) * .95
        p.ball(x, y, top(x, y), .027, (0x9AA63C, 0x6E7A2A, 0xC0A040, 0x9AA63C)[i % 4], sc=(1, 1, .6), n=6)
    for x, y, a in ((-.3, .17, 2.5), (-.36, .04, 3.3), (-.22, .25, 1.9), (.25, .2, .7)):
        p.ball(x, y, z + .085, .11, 0x4C9A45, sc=(1.3, .7, .2), rot=(.1, .1, a), n=10)
        p.box(x, y, z + .108, .2, .009, .008, 0xB5D46A, bev=0, rot=(.1, -.1, a))
    # the leg: fat thigh, narrowing drumstick, bare bone
    D = Vector((.82, -.44, .36)).normalized()
    base = Vector((-.17, .12, z + .17))
    side = D.orthogonal().normalized(); other = D.cross(side)
    def ring(d, ry, rz_):
        s = Vector((-D.y, D.x, 0)).normalized(); u = D.cross(s) * -1
        if u.z < 0: u = -u
        return [base + D * d + s * ry * math.cos(2 * math.pi * j / 14) + u * rz_ * math.sin(2 * math.pi * j / 14) for j in range(14)]
    SKIN = 0xB04E14
    loft(p, [ring(-.14, .03, .025), ring(-.11, .12, .085), ring(-.02, .18, .12), ring(.09, .172, .115), ring(.2, .11, .09), ring(.31, .065, .062), ring(.38, .055, .052), ring(.4, .025, .024)], SKIN)
    loft(p, [ring(.37, .032, .03), ring(.53, .028, .028), ring(.55, .03, .03)], 0xFFF0D2)
    e = base + D * .56
    s = Vector((-D.y, D.x, 0)).normalized()
    for k in (-1, 1): p.ball(e.x + s.x * k * .03, e.y + s.y * k * .03, e.z, .043, 0xFFF0D2, n=10)
    # crisp golden patches on the skin
    for d, sd, h, sz in ((-.04, -.05, .112, .08), (.08, .03, .107, .07), (-.02, .09, .09, .055), (.18, -.02, .087, .05), (.05, -.1, .082, .045)):
        q = base + D * d + s * sd
        p.ball(q.x, q.y, q.z + h, sz, 0xE08A24, sc=(1.2, .85, .2), rot=(0, -.2, -.5 + sd * 6), n=10)
        p.ball(q.x + .03, q.y + .01, q.z + h + .012, .018, 0x8A3408, sc=(1.4, 1, .5), n=6)
    for x, y, a in ((.34, .13, .2), (.4, .0, -.6)):
        out = arc(0, 0, .11, 0, math.pi, 7)
        p.prism(x, y, z + .02, out, .035, 0xFF8A1E, bev=.01, rot=(.15, 0, a))
        p.prism(x - .007 * -math.sin(a), y + .007 * math.cos(a), z + .048, [(u * .78, v * .78) for u, v in out], .014, 0xFFC04A, bev=0, rot=(.15, 0, a))
    for x, y in ((-.14, -.34), (-.04, -.39), (.08, -.4), (.2, -.36)): p.ball(x, y, z + .02 + abs(x) * .03, .032, 0x8E1F3A, sc=(1.4, 1, .45), rot=(0, 0, x * 2), n=8)
    for a in (.3, 1.4, 2.5): leaf(p, .3 + .04 * math.cos(a), .15 + .04 * math.sin(a), z + .075, .05, 0x3F8F3A, a)
    return p


def beef_wellington():
    p = P()
    p.box(0, 0, 0, 1.24, .86, .055, 0x454C5C, bev=.016)
    z = .055
    PASTRY, BAKED = 0xF0A836, 0xFFC864
    # the log, flat underneath
    def section(u, k, grow=1.0):
        ry, rz_ = .2 * k * grow, .27 * k * grow
        return [(u, ry * math.cos(t), rz_ * math.sin(t)) for t in (math.pi * j / 10 for j in range(11))]
    t = P()
    us = (-.34, -.32, -.27, -.18, .2, .24)
    ks = (.35, .66, .9, 1.0, 1.0, .99)
    loft(t, [section(u, k) for u, k in zip(us, ks)], PASTRY)
    # lattice: crossing strips laid over the back of the log
    for k in (-1, 1):
        for i in range(4):
            u0 = -.27 + i * .145
            pts = []
            for j in range(7):
                a = math.pi * (.06 + .88 * j / 6)
                u = u0 + k * (j / 6 - .5) * .2
                u = max(-.29, min(.215, u))
                q = 1.0 if u > -.22 else .93
                pts.append((u, .207 * q * math.cos(a), .277 * q * math.sin(a)))
            t.tube(pts, .016, BAKED, m=4)
    def face(f, h0, ry, rz_):
        def half(s, n=12): return [(ry * s * math.cos(math.pi * j / n), rz_ * s * math.sin(math.pi * j / n)) for j in range(n + 1)]
        for k, (s, c, lift, dz) in enumerate(((.88, 0x5A3A1E, .012, .012), (.73, 0xC0564A, .022, .03), (.5, 0xE8606A, .03, .055))):
            loft(f, [[(h0 + d, v, w + dz) for v, w in half(s)] for d in (-.004, lift)], c, smooth=False)
    face(t, .24, .198, .268)
    p.join(t, -.2, .17, z, -.1)
    # two slices leaning back, cut faces toward the front
    def cut(x, y, lean, rz):
        s = P()
        R = .2
        def disc(r, y0, y1, c, n=20):
            loft(s, [[(r * math.cos(2 * math.pi * j / n), yy, R + r * .98 * math.sin(2 * math.pi * j / n)) for j in range(n)] for yy in (y0, y1)], c, smooth=False)
        disc(R, -.04, .04, PASTRY)
        disc(R * .84, -.048, .04 - .01, 0x5A3A1E)
        disc(R * .7, -.055, .02, 0x9A4A38)
        disc(R * .56, -.061, .012, 0xF06A74, 18)
        s.ball(.01, -.062, R - .005, R * .3, 0xFF8A90, sc=(1.2, .12, 1), n=12)
        for i in range(8):
            a = i * .785
            s.ball(R * .92 * math.cos(a), -.04, R + R * .9 * math.sin(a), .018, BAKED, n=6)
        bpy.context.view_layer.update()
        m = Matrix.Translation((x, y, z - .004 + .04 * math.sin(lean))) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Rotation(-lean, 4, 'X')
        for o in s.parts: o.matrix_world = m @ o.matrix_world
        p.parts.extend(s.parts)
    cut(.12, -.13, .75, -.12)
    cut(.42, .0, .6, .28)
    for i, (x, y) in enumerate(((-.45, -.22), (-.39, -.28), (-.32, -.24))):
        p.ball(x, y, z + .045, .05, TOMATO, n=10); leaf(p, x, y, z + .098, .028, BASIL, i * 2)
    rosemary(p, -.13, -.29, z + .012, .35, .28)
    rosemary(p, .35, .29, z + .012, -.3, .24)
    return p


def chocolate_fondant():
    p = P(); z = plate(p, .6, PLATE, GOLD)
    p.ring(0, 0, .058, .43, .007, GOLD, n=28, m=4)
    CAKE, MOLTEN, SHINE = 0x7E4020, 0x47200C, 0xC07A48
    p.ball(.0, -.11, z, .22, MOLTEN, sc=(1.3, .95, .1), n=20)
    for x, y, s in ((-.17, -.25, .1), (.14, -.27, .075), (.24, -.19, .05), (.03, -.3, .09)):
        p.ball(x, y, z, s, MOLTEN, sc=(1.2, .9, .22), n=12)
    cx, cy = -.07, .09
    # the cake: a little pudding with a V split open at the front
    n = 24
    gap = lambda i, h: .5 * max(0, 1 - min(abs(i - 18) / 3, 1)) * max(0, (h - .03) / .3)
    rings = []
    for r_, h in ((.2, 0), (.24, .02), (.235, .16), (.215, .27), (.185, .305), (.1, .31)):
        rings.append([(cx + r_ * (1 - gap(i, h) * .55) * math.cos(2 * math.pi * i / n), cy + r_ * (1 - gap(i, h) * .55) * math.sin(2 * math.pi * i / n), z + h - gap(i, h) * .18) for i in range(n)])
    loft(p, rings, CAKE, smooth=False)
    # molten centre welling up and running out of the split
    p.ball(cx, cy, z + .3, .12, MOLTEN, sc=(1.1, 1.05, .28), n=18)
    path = [(cx + .0, cy - .03, z + .31), (cx + .0, cy - .12, z + .27), (cx + .0, cy - .175, z + .2), (cx + .005, cy - .225, z + .07), (cx + .02, cy - .28, z + .025)]
    p.tube(path, .05, MOLTEN, m=10, r2=.068)
    p.ball(cx + .02, cy - .29, z + .02, .095, MOLTEN, sc=(1.25, 1, .28), n=14)
    p.ball(cx - .035, cy - .0, z + .332, .025, SHINE, sc=(1.8, 1, .35), n=8)
    p.ball(cx - .005, cy - .29, z + .048, .022, SHINE, sc=(2, 1, .3), n=8)
    p.tube([(x_ - .022, y_ - .04, z_ + .032) for x_, y_, z_ in path[1:4]], .01, SHINE, m=4)
    p.scatter(6, 11, .17, 0, lambda x, y, q, i: p.ball(x, y, z + .308, .012, 0xFFF6E8, sc=(1, 1, .45), n=6) if y > cy + .06 or abs(x - cx) > .12 else None, cx, cy)
    # ice cream quenelle on a few crumbs
    for i in range(7):
        a = i * 2.4; q = .07 * math.sqrt((i + .5) / 7)
        p.box(.27 + q * math.cos(a), .06 + q * math.sin(a), z - .004, .04, .035, .025, 0xC98A45, bev=0, rot=(.3, .2, a))
    p.ball(.27, .06, z + .085, .095, 0xFFEFC0, sc=(1.55, .95, .85), rot=(0, -.1, .65), n=20)
    p.tube([(.19, .0, z + .14), (.26, .055, z + .172), (.33, .11, z + .155)], .011, 0xF6D98A, m=5, r2=.004)
    leaf(p, .28, .07, z + .18, .06, BASIL, 2.0)
    raspberry(p, .32, -.14, z + .05, .065)
    raspberry(p, .23, -.07, z + .045, .055)
    raspberry(p, -.35, -.09, z + .05, .062)
    p.ball(-.36, -.2, z + .035, .048, 0x4A4B9A, n=10)
    for x, y, a in ((-.33, .01, 2.6), (.39, -.11, .1)): leaf(p, x, y, z + .022, .06, 0x3F8F3A, a)
    return p


MODELS = {f.__name__: f for f in (
    risotto, lasagna, arancini, focaccia, affogato, pozole, tortas, agua_fresca,
    longsilog, kare_kare, ube_cake, bibingka, sweet_sour_pork, wonton_soup, congee,
    bangers_mash, beef_pie, loaded_wedges, cocktail, duck_confit, beef_wellington, chocolate_fondant)}
