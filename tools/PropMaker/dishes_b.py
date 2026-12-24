"""Dishes: Italian, Mexican, Filipino and Indian."""
from food_parts import *
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3000

SLATE, NAVY, TERRA, COPPER, IRON = 0x4A5263, 0x35608F, 0xC4673F, 0xD07A45, 0x383B45
TOMATO, BASIL, MOZZ, GOLD, COCOA = 0xD9432F, 0x3F8F3A, 0xFFF8E8, 0xE9A23B, 0x6B3A22


def V3(*a): return Vector(a)


def chunk(p, x, y, z, s, c, rnd, flat=.75):
    """One bite, with a single bevel step: a third of the triangles of the shared one."""
    p.box(x, y, z, s * rnd.uniform(.9, 1.3), s * rnd.uniform(.8, 1.1), s * flat, c, bev=s * .28, seg=1, rot=(rnd.uniform(-.2, .2), rnd.uniform(-.2, .2), rnd.uniform(0, 3)))


def log(p, x, y, z, r, length, c, a=0, n=14, bev=.015, sc=(1, 1, 1)):
    """A cylinder lying down along the angle a; z = its BOTTOM."""
    p.cyl(x, y, z + r - length / 2, r, length, c, rot=(0, math.pi / 2, a), n=n, bev=bev, sc=sc)


def slab(p, pts, th, c, smooth=False):
    """A flat shape standing upright: pts [(x, z), ...] given counter-clockwise seen from the front, thickness th along y. Returns it."""
    n = len(pts)
    v = [(a, -th / 2, b) for a, b in pts] + [(a, th / 2, b) for a, b in pts]
    f = [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]
    return p._add(v, f, (0, 0, 0), (0, 0, 0), c, False, False, smooth=smooth)


def arc(cx, cy, r, a0, a1, n):
    return [(cx + r * math.cos(a0 + (a1 - a0) * i / n), cy + r * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]


def glass(p, layers, r=.19, r2=.27, h=.66):
    """A tall glass seen from outside: layers = colours from the bottom up, [(colour, part of height)]."""
    p.cyl(0, 0, 0, r * 1.05, .04, 0xD8F0F7, bev=.012, n=20)
    z, at = .04, lambda zz: r + (r2 - r) * zz / h
    total = sum(q for _, q in layers)
    for c, q in layers:
        dz = (h - .11) * q / total
        p.lathe(0, 0, 0, [(at(z), z), (at(z + dz), z + dz)], c, n=20)
        z += dz
    p.cyl(0, 0, z - .03, at(z) * .98, .03, layers[-1][0], bev=0, n=20)
    p.lathe(0, 0, 0, [(at(z), z), (r2, h), (r2 * .93, h), (at(z) * .97, z)], 0xD8F0F7, n=20)
    return z


def sprig(p, x, y, z, s=.07, c=BASIL, a=0):
    for k in (-1, 1): leaf(p, x + k * s * .7 * math.cos(a), y + k * s * .7 * math.sin(a), z, s, c, a, tilt=.15)


def tile(p, w, d, c, rim=None, h=.05):
    """A square plate."""
    p.box(0, 0, 0, w, d, h, c, bev=.022)
    if rim is not None: p.box(0, 0, h - .012, w * .86, d * .86, .018, rim, bev=.006, seg=1)
    return h + .006 if rim is not None else h


# ---- Italian --------------------------------------------------------------------------------------------------------

def pizza_base(p, sauce=0xD9432F, cheese=0xFFD98A):
    z = plate(p, .54)
    p.cyl(0, 0, z, .46, .05, BUN, bev=.02, n=28); p.ring(0, 0, z + .05, .43, .04, CRUST, n=28); p.cyl(0, 0, z + .03, .39, .035, sauce, bev=0, n=28); p.cyl(0, 0, z + .04, .36, .035, cheese, n=28)
    return z + .075


def pepperoni_pizza():
    p = P(); z = pizza_base(p)
    for a, r in ((0, .22), (1.05, .25), (2.1, .22), (3.15, .25), (4.2, .22), (5.25, .25), (0, 0)): p.cyl(r * math.cos(a), r * math.sin(a), z - .005, .07, .022, 0xC44A2F, bev=.006, n=14)
    herbs(p, z, 3, 8, .3)
    return p


def margherita():
    p = P()
    p.cyl(0, 0, 0, .55, .05, WOOD3, bev=.015, n=28); p.box(.68, 0, 0, .34, .15, .05, WOOD3, bev=.02)
    z = .05
    p.cyl(0, 0, z, .49, .05, BUN, bev=.02, n=28); p.ring(0, 0, z + .05, .45, .05, CRUST, n=28); p.cyl(0, 0, z + .03, .42, .04, TOMATO, bev=0, n=28)
    z += .07
    for x, y in ((-.19, -.17), (.2, -.12), (-.22, .17), (.13, .22), (0, .0)):
        p.cyl(x, y, z - .006, .1, .026, MOZZ, bev=.01, n=14)
    for x, y, a in ((-.03, -.23, .3), (.24, .08, 1.7), (-.2, 0, 1.2), (-.04, .2, -.2), (.08, -.02, .8)):
        leaf(p, x, y, z + .03, .09, BASIL, a, tilt=.1)
    return p


def spaghetti():
    p = P(); z = plate(p, .54, PLATE, NAVY)
    noodles(p, 0, 0, z + .02, .34, 0xF7D57A, loops=6, thick=.022, seed=4, h=.14)
    p.ball(0, 0, z + .14, .2, TOMATO, sc=(1.05, 1, .45), n=18)
    for i in range(4): a = i * 1.57 + .8; p.ball(.14 * math.cos(a), .14 * math.sin(a), z + .15, .07, TOMATO, sc=(1.2, .9, .45), n=8)
    sprig(p, 0, 0, z + .245, .085)
    for x, y in ((-.1, -.06), (.09, .08), (.11, -.07)): p.box(x, y, z + .2, .035, .02, .012, MOZZ, bev=0, rot=(0, 0, x * 20))
    return p


def garlic_bread():
    p = P(); z = board(p, 1.05, .6, WOOD2)
    for i in range(4):
        x = -.33 + i * .22
        t = (0, -.3, .12)
        p.cyl(x, 0, z + .025, .165, .1, CRUST, rot=t, n=20, bev=.03, sc=(.85, 1.35, 1))
        o = Euler(t).to_matrix() @ V3(0, 0, .048)
        p.cyl(x + o.x, o.y, z + .025 + o.z + .037, .14, .03, 0xFFE9A6, rot=t, n=20, bev=.008, sc=(.8, 1.35, 1))
        for dx, dy in ((-.02, -.09), (.03, .02), (-.03, .11), (.02, -.02)):
            p.box(x + o.x * 1.45 + dx, dy, z + .025 + o.z + .06 + dx * .3, .035, .024, .012, BASIL, bev=0, rot=(0, -.3, dy * 30))
    return p


def half_dome(p, x, y, z, rx, ry, h, c, n=16, m=5):
    """Half a squashed ball cut flat along x: the flat side faces +y."""
    v, f = [], []
    for j in range(m + 1):
        t = math.pi / 2 * j / m
        for i in range(n + 1):
            a = math.pi + math.pi * i / n
            v.append((rx * math.cos(a) * math.cos(t), ry * math.sin(a) * math.cos(t), h * math.sin(t)))
    for j in range(m):
        for i in range(n):
            a, b = j * (n + 1) + i, (j + 1) * (n + 1) + i
            f.append((a, a + 1, b + 1, b))
    f.append(tuple(j * (n + 1) for j in range(m + 1)) + tuple(j * (n + 1) + n for j in reversed(range(m + 1))))
    f.append(tuple(reversed(range(n + 1))))
    p._add(v, f, (x, y, z), (0, 0, 0), c, False, False)


def calzone():
    p = P(); z = plate(p, .56, SLATE)
    half_dome(p, -.04, .17, z, .42, .42, .24, 0xF0B257)
    for i in range(13):
        a = math.pi + math.pi * i / 12
        p.ball(-.04 + .42 * math.cos(a), .17 + .42 * math.sin(a), z + .035, .055, CRUST, sc=(1, 1, .7), n=10)
    log(p, -.04, .17, z, .04, .84, CRUST, n=10)
    for x, y in ((-.16, .02), (.02, -.03), (.17, .04)):
        p.tube([(x - .03, y - .07, z + .205 - abs(x) * .2), (x, y, z + .235 - abs(x) * .2), (x + .03, y + .07, z + .205 - abs(x) * .2)], .016, COCOA, m=6)
    dip(p, .3, .27, z, TOMATO, .13, .11)
    sprig(p, -.3, .3, z + .02, .07)
    return p


def tiramisu():
    p = P(); z = tile(p, .9, .78, 0x3E6E8E)
    for i, c in enumerate((0xC98A52, 0xFFF1CF, 0x8E5A35, 0xFFF1CF)):
        p.box(-.05, 0, z + i * .085, .56, .42, .087, c, bev=.012, seg=1)
    p.box(-.05, 0, z + .34, .575, .435, .035, COCOA, bev=.014)
    for i in range(4): p.ball(-.24 + i * .127, 0, z + .375, .05, 0xFFF1CF, sc=(1, 1, .75), n=10)
    p.ball(-.11, .0, z + .42, .035, COCOA, sc=(1.3, .9, .6), n=10)
    leaf(p, .06, .03, z + .43, .065, BASIL, .5)
    for x, y in ((.33, -.2), (.3, .22), (-.38, -.28)): p.ball(x, y, z, .022, COCOA, sc=(1, 1, .3), n=8)
    return p


def carbonara():
    p = P()
    bowl(p, .52, .17, NAVY, fill=0x4B78A8, level=.5)
    noodles(p, 0, 0, .1, .33, 0xFFE08A, loops=6, thick=.022, seed=7, h=.15)
    p.ring(0, 0, .25, .085, .024, 0xFFE9A8, n=14, m=6)
    p.ball(0, 0, .26, .085, 0xFFA51F, sc=(1, 1, .7), n=14)
    r = random.Random(3)
    for i in range(8):
        a = i * .79 + .2; q = .16 + (i % 3) * .045
        chunk(p, q * math.cos(a), q * math.sin(a), .215 - q * .25, .065, 0xC85A4A if i % 3 else 0xE7897A, r)
    herbs(p, .245, 9, 10, .24, IRON, s=.014)
    return p


def minestrone():
    p = P(); z = bowl(p, .46, .3, TERRA, fill=0xE0592F, level=.82, rim=0xE0935F)
    for k in (-1, 1): p.ring(k * .48, 0, .25, .08, .03, TERRA, n=14, m=6)
    r = random.Random(5)
    cols = (0x7DBE55, 0xF9A13C, 0xFFF0C4, 0xFFD25E, 0x4C9A45, 0xF9A13C)
    p.scatter(8, 17, .33, z, lambda x, y, q, i: chunk(p, x, y, z - .015, .08, cols[i % len(cols)], q, .65))
    for x, y in ((-.14, .08), (.12, -.14), (.17, .13)): p.ring(x, y, z + .045, .04, .016, 0xF6D98A, n=12, m=6)
    sprig(p, 0, 0, z + .085, .075)
    return p


def bruschetta():
    p = P(); oval(p, .66, .42, WOOD)
    z = .03; r = random.Random(2)
    for i, x in enumerate((-.38, 0, .38)):
        a = math.pi / 2 + (i - 1) * .12
        p.cyl(x, 0, z, .16, .09, CRUST, rot=(0, 0, a), n=20, bev=.025, sc=(1.85, .95, 1))
        p.cyl(x, 0, z + .07, .14, .03, 0xFFE3A3, rot=(0, 0, a), n=20, bev=0, sc=(1.85, .95, 1))
        for j in range(10):
            dx, dy = r.uniform(-.075, .075), -.2 + j * .044
            chunk(p, x + dx, dy, z + .095 + .02 * (j % 2), .065, (TOMATO, 0xE8603C, TOMATO)[j % 3], r, .7)
        leaf(p, x - .02, -.07, z + .18, .065, BASIL, i * 1.3)
        leaf(p, x + .03, .08, z + .18, .055, BASIL, i * 2.1)
    return p


def panna_cotta():
    p = P(); z = plate(p, .48, PLATE, 0xD9647A)
    p.cyl(0, 0, z, .36, .012, 0xC22B4E, bev=0, n=28)
    p.lathe(0, 0, z, [(0, 0), (.27, 0), (.255, .05), (.215, .27), (.19, .32), (.12, .34), (0, .34)], 0xFFF6E2, n=24)
    p.lathe(0, 0, z, [(.222, .26), (.198, .325), (.122, .347), (0, .35)], 0xC22B4E, n=24)
    for a, d in ((4.4, .11), (5.2, .16), (3.6, .08), (.3, .1), (1.9, .07)):
        p.tube([(.215 * math.cos(a), .215 * math.sin(a), z + .285), (.226 * math.cos(a), .226 * math.sin(a), z + .27 - d)], .028, 0xC22B4E, m=6)
    for x, y, c in ((-.05, 0, 0xE0324B), (.06, .04, 0x8E2457), (.04, -.06, 0xE0324B)): p.ball(x, y, z + .39, .058, c, n=12)
    sprig(p, -.01, .08, z + .37, .055)
    for x, y, c in ((.3, -.16, 0x4A4B9A), (.36, -.04, 0xE0324B), (-.32, -.14, 0x8E2457)): p.ball(x, y, z + .045, .048, c, n=10)
    return p


# ---- Mexican --------------------------------------------------------------------------------------------------------

def tacos():
    p = P(); z = tile(p, 1.12, .84, 0x2F9C8E, 0x57BFAE)
    r = random.Random(6)
    for x, y, rz in ((-.1, -.17, .08), (.1, .2, -.06)):
        t = P()
        outer = arc(0, .34, .36, math.pi, 2 * math.pi, 12)
        for side in (-1, 1):
            o = slab(t, outer, .04, 0xFFC54A)
            o.rotation_euler = (-side * .2, 0, 0); o.location = (0, side * .11, 0)
        t.box(0, 0, .02, .46, .17, .2, 0x8E4A2A, bev=.07, seg=1)
        t.box(0, 0, .18, .6, .17, .08, 0x8E4A2A, bev=.03, seg=1)
        for i in range(8):
            t.ball(-.28 + i * .08, r.uniform(-.06, .06), .31, .068, 0x7DBE55 if i % 2 else 0x5BA552, sc=(1, 1.1, .9), n=8)
        for i in range(6):
            chunk(t, -.24 + i * .095, r.uniform(-.05, .05), .34, .065, TOMATO, r)
        for i in range(9):
            t.box(-.27 + i * .067, r.uniform(-.06, .06), .385 + .02 * (i % 2), .11, .022, .022, 0xFFE070, bev=0, rot=(0, r.uniform(-.3, .3), r.uniform(0, 3)))
        for dx, dz in ((-.18, .15), (.14, .23)):
            for side in (-1, 1): t.ball(dx, side * (.132 + (dz - .17) * .2), dz, .022, 0xD9902E, sc=(1.2, .3, 1), n=6)
        p.join(t, x, y, z, rz)
    lemon(p, .43, -.28, z + .0, .6, .1, 0x7DBE55, 0xCFEA8C)
    return p


def burrito():
    p = P(); z = plate(p, .6, 0xD9573F, 0xF08A6A)
    def face(t, h):
        t.cyl(0, 0, h - .01, .19, .025, 0xF3D29A, bev=.006, n=20)
        t.cyl(0, 0, h, .155, .025, 0xFFF6E0, bev=0, n=20)
        r = random.Random(3)
        for x, y, c, s in ((-.07, .04, 0x6E3426, .08), (.05, .06, 0x6DB848, .08), (.06, -.05, TOMATO, .08), (-.04, -.07, 0x8E5A35, .08), (0, 0, 0xFFC63D, .065)):
            chunk(t, x, y, h + .012, s, c, r, .45)
    def half(foil):
        t = P()
        t.cyl(0, 0, 0, .19, .46, 0xEFC583, bev=.07, seg=1, n=18)
        for a, h in ((3.9, .34), (4.9, .36)):
            t.ball(.188 * math.cos(a), .188 * math.sin(a), h, .035, 0xC98A45, sc=(.25, 1, .7), rot=(0, 0, a), n=8)
        face(t, .45)
        t.lathe(0, 0, 0, [(0, -.004), (.17, -.004), (.21, .05), (.205, foil), (.188, foil)], 0xC9D1D8, n=10)
        t.ring(0, 0, foil, .202, .014, 0xE6ECF0, n=12, m=4)
        for a in (.3, 1.5, 2.9, 4.4, 5.3):
            t.box(.2 * math.cos(a), .2 * math.sin(a), foil - .06, .1, .012, .12, 0xE6ECF0, bev=0, rot=(0, .5, a + math.pi / 2))
        return t
    t = half(.24); p.join(t, -.22, .12, z)
    t = half(.2)
    bpy.context.view_layer.update()
    m = Matrix.Translation((.2, .06, z + .17)) @ Matrix.Rotation(.35, 4, 'Z') @ Matrix.Rotation(math.radians(68), 4, 'X') @ Matrix.Translation((0, 0, -.25))
    for o in t.parts: o.matrix_world = m @ o.matrix_world
    p.parts += t.parts
    for x, y in ((-.3, -.3), (-.17, -.36), (-.05, -.29)): leaf(p, x, y, z + .03, .075, LEAF, x * 9)
    return p


def chip(p, x, y, z, s, a, tx=0, ty=0, c=0xF6B93B):
    p.prism(x, y, z, [(s * math.cos(a0), s * math.sin(a0)) for a0 in (0, 2.09, 4.19)], .028, c, bev=.008, rot=(tx, ty, a))


def nachos():
    p = P()
    # a red checked basket with slanted walls
    p.box(0, 0, 0, .9, .66, .04, 0xF4EFE6, bev=.012)
    for k in (-1, 1):
        p.box(0, k * .37, .0, 1.02, .05, .16, 0xD9433A, bev=.018, rot=(-k * .4, 0, 0))
        p.box(k * .49, 0, .0, .05, .76, .16, 0xD9433A, bev=.018, rot=(0, k * .4, 0))
    r = random.Random(11)
    for layer, count, rad, z in ((0, 11, .33, .04), (1, 8, .24, .12), (2, 4, .13, .2)):
        for i in range(count):
            q = rad * math.sqrt((i + .5) / count); a = i * 2.4 + layer
            chip(p, q * math.cos(a) * 1.15, q * math.sin(a) * .85, z + r.uniform(0, .02), .17, r.uniform(0, 6), r.uniform(-.3, .3), r.uniform(-.3, .3), (0xF6B93B, 0xFFCB52, 0xE9A23B)[i % 3])
    p.tube([(-.3, -.1, .19), (-.17, .11, .27), (-.04, -.1, .31), (.08, .1, .31), (.19, -.11, .27), (.32, .08, .18)], .032, 0xFFD02E, m=6)
    for x, y, zz in ((-.16, .06, .3), (.03, -.02, .34), (.2, -.03, .29), (-.02, .17, .27), (-.19, -.14, .22)):
        p.ring(x, y, zz, .042, .018, 0x4C9A45, n=10, m=6)
    for i, (x, y, zz) in enumerate(((.1, .06, .33), (-.08, -.08, .32), (.14, -.15, .23), (-.25, .1, .24), (.27, .11, .2), (0, .07, .32))):
        chunk(p, x, y, zz, .06, TOMATO if i % 2 == 0 else 0xF4EFE6, r)
    p.ball(.02, .04, .35, .075, 0xFFFDF6, sc=(1.2, 1, .5), n=12)
    return p


def wedge(p, x, y, z, a, r=.42, span=.95):
    pts = [(0, 0)] + arc(0, 0, r, -span / 2, span / 2, 6)
    def part(h, th, c, grow=1.0, bev=.012):
        p.prism(x, y, z + h, [(u * grow - (grow - 1) * r * .6, v * grow) for u, v in pts], th, c, bev=bev, rot=(0, 0, a))
    part(0, .045, 0xEDBB6B); part(.045, .045, 0xFFC125, 1.035, .018); part(.09, .045, 0xF3CB82)
    ca, sa = math.cos(a), math.sin(a)
    for d in (.14, .23, .32):
        w = d * math.tan(span / 2) * .72
        p.box(x + d * ca, y + d * sa, z + .132, .03, w * 2, .008, 0xA85F2C, bev=0, rot=(0, 0, a + .25))


def quesadilla():
    p = P()
    p.cyl(0, 0, 0, .56, .055, WOOD2, bev=.018, n=28)
    z = .055
    for a, q in ((-2.55, .04), (-1.45, .06), (-.35, .04)):
        wedge(p, q * math.cos(a), .02 + q * math.sin(a), z, a, .45, .9)
    wedge(p, .1, .12, z, .85, .38, .9)
    dip(p, -.25, .23, z, TOMATO, .16, .11, NAVY)
    herbs(p, z + .09, 2, 8, .09, BASIL, -.25, .23, .025)
    return p


def churro(p, x, y, z, a, length=.72, r=.062, tilt=0):
    pts = [((r if i % 2 == 0 else r * .72) * math.cos(i * math.pi / 8), (r if i % 2 == 0 else r * .72) * math.sin(i * math.pi / 8)) for i in range(16)]
    p.prism(x, y, z - length / 2 + r, pts, length, 0xD9902E, bev=0, rot=(0, math.pi / 2 - tilt, a))
    d = Euler((0, math.pi / 2 - tilt, a)).to_matrix() @ V3(0, 0, length / 2)
    for k in (-1, 1):
        p.ball(x + k * d.x, y + k * d.y, z + r + k * d.z, r * .75, 0xE9A23B, n=8)
    for i in range(7):
        t = -.8 + i * .27
        p.box(x + t * d.x, y + t * d.y, z + r * 1.82 + t * d.z, .018, .018, .012, 0xFFF6E0, bev=0, rot=(0, 0, i))


def churros():
    p = P(); z = oval(p, .68, .48, 0x5B8FB0)
    for i, y in enumerate((-.25, -.11, .03)):
        churro(p, -.13 + i * .03, y, z + .012, .1 - i * .05)
    churro(p, -.12, -.1, z + .13, .28, tilt=.0)
    p.lathe(.34, .18, z, [(0, 0), (.13, 0), (.185, .2), (.165, .2), (.15, .15), (0, .15)], 0xFFF3DC, n=20)
    p.cyl(.34, .18, z + .14, .162, .035, 0x54291A, bev=0, n=20)
    churro(p, .33, .2, z + .1, -.5, .42, .055, tilt=1.05)
    return p


def horchata():
    p = P()
    p.cyl(0, 0, 0, .36, .035, TERRA, bev=.012, n=24)
    t = P(); h = glass(t, [(0xF1DDBA, 1), (0xF8E8CB, 1)], .2, .27, .66)
    for x, y in ((-.09, -.06), (.08, .07), (.09, -.08)):
        t.box(x, y, h - .05, .11, .11, .11, 0xEAF7FF, bev=.022, rot=(.25, .2, x * 9))
    for dx, c in ((0, 0x9A4E24),):
        t.cyl(-.07, .03, h - .22, .037, .66, c, rot=(.05, -.34, 0), n=10, bev=.012)
        t.cyl(-.026, .033, h - .225, .02, .665, 0x6E3418, rot=(.05, -.34, 0), n=8, bev=0)
    herbs(t, h + .002, 4, 12, .2, 0xA85F2C, s=.014)
    t.ring(0, 0, .2, .222, .014, TOMATO, n=20, m=6); t.ring(0, 0, .26, .229, .014, 0x2F9C8E, n=20, m=6)
    p.join(t, 0, 0, .035)
    for x, a in ((.0, .2), (.06, .35)): log(p, .2 + x * .4, -.28 + x, .035, .028, .26, 0x9A4E24, a)
    return p


def enchiladas():
    p = P()
    oval(p, .66, .5, TERRA); p.ring(0, 0, .085, 1, .045, 0xE0855A, n=28, m=6, sc=(.63, .48, .9))
    p.cyl(0, 0, .02, 1, .03, 0xB23320, bev=0, n=28, sc=(.53, .39, 1))
    for x in (-.29, 0, .29):
        log(p, x, 0, .045, .12, .66, 0xEDB566, math.pi / 2, n=16, bev=.035)
        p.box(x, 0, .19, .2, .48, .11, 0xC93A24, bev=.052, seg=2)
    p.tube([(-.43 + i * .066, (.15 if i % 2 else -.15), .308) for i in range(14)], .02, 0xFFFDF6, m=6)
    r = random.Random(8)
    for i in range(10):
        leaf(p, r.uniform(-.36, .36), r.uniform(-.14, .14), .325, .035, LEAF, r.uniform(0, 3))
    for x in (-.29, 0, .29):
        p.ring(x, -.01, .325, .03, .012, 0xF4EFE6, n=10, m=4)
    return p


def husk(p, x, y, z, a):
    t = P()
    t.ball(0, 0, .11, .15, 0xE3D08A, sc=(2.1, .95, .72), n=16)
    for k in (-1, 1):
        t.cyl(k * .34, 0, .035, .06, .14, 0xD3BC70, r2=.125, rot=(0, -k * math.pi / 2, 0), n=10, bev=0, sc=(.7, 1, 1))
        t.ring(k * .3, 0, .11, .07, .018, 0x8E7A35, rot=(0, math.pi / 2, 0), n=12, m=6)
    for dy in (-.07, 0, .07):
        t.tube([(-.24, dy, .175), (-.1, dy * 1.35, .214 - abs(dy) * .35), (.1, dy * 1.35, .214 - abs(dy) * .35), (.24, dy, .175)], .008, 0xC2AC5E, m=4)
    p.join(t, x, y, z, a)


def tamales():
    p = P(); z = plate(p, .62, 0x2F7F86, 0x5BB5B0)
    husk(p, -.02, .24, z, .08)
    husk(p, -.1, .0, z, -.28)
    # one opened: flat husk with the masa and filling
    leafpts = [(-.42, 0), (-.25, -.16), (.15, -.18), (.45, 0), (.15, .18), (-.25, .16)]
    p.prism(.04, -.27, z, leafpts, .025, 0xEAD99A, bev=.006, rot=(0, 0, .08))
    log(p, .02, -.27, z + .02, .095, .46, 0xF7C95C, .08, n=14, bev=.06)
    p.ball(.25, -.25, z + .115, .072, 0xA83A22, sc=(.35, 1, 1), n=12)
    r = random.Random(4)
    for i in range(3): chunk(p, -.08 + i * .1, -.28 + i * .008, z + .2, .045, TOMATO if i != 1 else LEAF, r)
    return p


def elote():
    p = P()
    p.box(0, 0, 0, 1.15, .58, .035, 0xF4EFE6, bev=.012)
    p.box(0, 0, .03, .98, .42, .012, TOMATO, bev=.004, seg=1)
    z = .045; R = .17; cz = z + R
    stations = [(-.36, .11), (-.29, .15), (-.18, .165), (-.06, .17), (.06, .168), (.18, .155), (.29, .125), (.38, .07)]
    p.lathe(-.0, 0, cz, [(0, -.39)] + [(rr * .82, x) for x, rr in stations] + [(0, .42)], 0xF2AE22, n=12, rot=(0, math.pi / 2, 0))
    for i, (x, rr) in enumerate(stations[:-1]):
        for j in range(10):
            a = j * math.pi / 5 + (i % 2) * math.pi / 10
            if math.sin(a) < -.5: continue
            q = rr * .83
            p.ball(x + .02, q * math.cos(a), cz + q * math.sin(a), .045, 0xFFD23A if (i + j) % 3 else 0xFFC220, sc=(1.1, 1, 1), n=6)
    p.tube([(-.3, -.07, cz + .15), (-.2, .06, cz + .175), (-.09, -.07, cz + .19), (.03, .07, cz + .19), (.13, -.06, cz + .175), (.23, .05, cz + .15), (.3, -.03, cz + .12)], .024, 0xFFFDF6, m=6)
    r = random.Random(9)
    for i in range(13):
        x = -.26 + i * .043; y = r.uniform(-.07, .07)
        p.box(x, y, cz + .19 - abs(x) * .12 - y * y * 2, .022, .022, .014, 0xC92A1E, bev=0, rot=(0, 0, i))
    log(p, -.52, 0, cz - .035, .035, .3, WOOD3, n=8)
    lemon(p, .43, -.17, .045, .4, .09, 0x7DBE55, 0xCFEA8C)
    return p


def guacamole():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.27, 0), (.3, .09), (.4, .2), (.42, .32), (.4, .34), (.33, .34), (.31, .26), (0, .24)], 0x777B86, n=20)
    for a in (.5, 2.6, 4.7): p.ball(.26 * math.cos(a), .26 * math.sin(a), .045, .07, 0x666A76, sc=(1, 1, .8), n=8)
    p.ball(0, 0, .26, .32, 0x9CC545, sc=(1, 1, .32), n=18)
    for i in range(7): a = i * .9; p.ball(.17 * math.cos(a), .17 * math.sin(a), .325, .09, (0xAFD455, 0x8BB83C)[i % 2], sc=(1, 1, .55), n=10)
    r = random.Random(3)
    for x, y in ((0, -.05), (.1, .06), (-.12, .04), (.04, -.17), (-.04, .15)): chunk(p, x, y, .355, .05, TOMATO, r)
    herbs(p, .375, 4, 8, .16, BASIL, s=.018)
    for x, y, a, ty in ((-.2, .14, .5, -1.0), (.2, .14, 2.4, -1.05), (.02, .22, 1.57, -1.25)):
        chip(p, x, y, .42, .19, a, ty=ty * .8)
    for i, (x, y) in enumerate(((.5, -.14), (.42, -.33), (.54, .09), (-.47, -.2))):
        chip(p, x, y, .0 + (i % 2) * .012, .17, i * 1.3, c=(0xF6B93B, 0xFFCB52)[i % 2])
    return p


def tres_leches():
    p = P(); z = plate(p, .52, 0x8CC4D8, 0xF4EFE6)
    p.cyl(0, 0, z, .38, .012, 0xFFF3D0, bev=0, n=28)
    p.box(-.02, .0, z, .5, .38, .25, 0xF5C45E, bev=.025, rot=(0, 0, .25))
    p.box(-.02, .0, z + .04, .508, .388, .04, 0xFFEDB4, bev=.008, rot=(0, 0, .25), seg=1)
    p.box(-.02, .0, z + .25, .52, .4, .085, 0xFFFDF8, bev=.035, rot=(0, 0, .25))
    for i, (u, v) in enumerate(((-.15, -.08), (.02, -.09), (.17, -.07), (-.14, .09), (.16, .09))):
        c, s = math.cos(.25), math.sin(.25)
        p.ball(-.02 + u * c - v * s, u * s + v * c, z + .34, .048, 0xFFFDF8, sc=(1, 1, .8), n=10)
    p.cyl(0, 0, z + .325, .075, .14, 0xE0324B, r2=.012, n=14, bev=.02)
    p.ball(0, 0, z + .34, .072, 0xE0324B, sc=(1, 1, .7), n=12)
    for i in range(5): a = i * 1.26; leaf(p, .06 * math.cos(a), .06 * math.sin(a), z + .333, .038, LEAF, a, tilt=0)
    herbs(p, z + .333, 6, 10, .2, 0xB5642C, s=.012)
    return p


# ---- Filipino -------------------------------------------------------------------------------------------------------

def bananaleaf(p, z, a=.5, l=.5, w=.34):
    pts = arc(0, -w * .9, l * 1.02, 1.0, 2.14, 8) + arc(0, w * .9, l * 1.02, 4.14, 5.28, 8)
    p.prism(0, 0, z, [(u, v) for u, v in pts], .014, 0x3E8A3C, bev=0, rot=(0, 0, a))
    p.box(0, 0, z + .01, l * 1.1, .018, .01, 0x7DBE55, bev=0, rot=(0, 0, a))


def drumstick(p, x, y, z, a):
    t = P()
    t.ball(0, 0, .1, .13, 0x6B2A14, sc=(1.35, 1, .78), n=14)
    t.cyl(.21, 0, .03, .065, .2, 0x6B2A14, r2=.04, rot=(0, math.pi / 2, 0), n=10, bev=0)
    log(t, .34, 0, .1, .03, .12, 0xFFF0D2, 0, n=8)
    for k in (-1, 1): t.ball(.4, k * .022, .13, .034, 0xFFF0D2, n=8)
    t.ball(-.04, -.03, .185, .04, 0xD98F5A, sc=(1.5, .7, .35), n=8)
    p.join(t, x, y, z, a)


def adobo():
    p = P(); z = plate(p, .6, 0xF4EFE6, 0xC4673F)
    rice(p, -.23, .13, z, .22, .2, seed=3, grains=6)
    p.cyl(.14, -.08, z, .32, .022, 0x4A1C0C, bev=.008, n=24)
    drumstick(p, .12, .13, z + .015, -.35)
    drumstick(p, -.05, -.22, z + .015, -.12)
    p.box(.29, -.09, z + .02, .15, .13, .12, 0x6B2A14, bev=.045, rot=(0, 0, .5))
    for x, y, zz, a in ((.04, -.02, .21, .7), (.25, -.2, .12, -.5)):
        p.ball(x, y, z + zz, .11, 0x6F8F3C, sc=(1, .45, .1), rot=(.1, .1, a), n=12)
        p.box(x, y, z + zz + .006, .18, .009, .007, 0xB5C46A, bev=0, rot=(.1, -.1, a))
    for x, y in ((.2, .02), (-.12, -.08), (.12, -.3)): p.ball(x, y, z + .035, .025, IRON, n=6)
    return p


def pancit():
    p = P(); oval(p, .68, .48, PLATE); p.ring(0, 0, .078, 1, .014, TOMATO, n=28, m=4, sc=(.65, .46, 1))
    p.ball(0, 0, .035, .3, 0xC8862E, sc=(1.55, 1.05, .45), n=16)
    r = random.Random(14)
    for i in range(30):
        a, q = r.uniform(0, 6.28), math.sqrt(r.random()) * .75
        cx, cy = q * .38 * math.cos(a), q * .25 * math.sin(a)
        d = r.uniform(0, 3.14)
        pts = []
        for k in range(5):
            u = (k - 2) * .065
            x, y = cx + u * math.cos(d) - (.03 if k % 2 else 0) * math.sin(d), cy + u * math.sin(d) + (.03 if k % 2 else 0) * math.cos(d)
            pts.append((x, y, .045 + .135 * math.sqrt(max(.05, 1 - (x / .48) ** 2 - (y / .33) ** 2))))
        p.tube(pts, .0125, (0xFFE9A8, 0xFFF2C4, 0xF2C25C)[i % 3], m=4, close=False)
    for i in range(11):
        a = i * 2.4; q = .07 + .022 * i
        x, y = q * 1.2 * math.cos(a), q * .8 * math.sin(a)
        zz = .06 + .135 * math.sqrt(max(.05, 1 - (x / .48) ** 2 - (y / .33) ** 2))
        if i % 3 == 0: p.box(x, y, zz, .13, .032, .025, 0xF58220, bev=.006, seg=1, rot=(0, 0, a * 1.7))
        elif i % 3 == 1: p.box(x, y, zz, .12, .035, .03, 0x4C9A45, bev=.01, seg=1, rot=(0, 0, a))
        else: p.ball(x, y, zz + .015, .048, 0xF0A58A, sc=(1.2, .9, .5), n=10)
    for x, y in ((-.47, -.2), (.47, .17), (.45, -.21)):
        p.ball(x, y, .09, .085, 0x6FAE3A, sc=(1, 1, .75), n=12)
        p.cyl(x, y, .13, .065, .03, 0xD9E877, bev=.006, n=12)
    return p


def lumpia():
    p = P(); z = board(p, 1.16, .72, WOOD)
    p.box(-.14, 0, z, .76, .6, .012, 0x3E8A3C, bev=.004, seg=1)
    def roll(x, y, zz, a):
        log(p, x, y, zz, .07, .56, 0xE9A23B, a, n=12, bev=.025)
        d = V3(math.cos(a), math.sin(a), 0) * .278
        for k in (-1, 1): p.ball(x + k * d.x, y + k * d.y, zz + .07, .048, 0xC9762A, sc=(.45, 1, 1), rot=(0, 0, a), n=8)
        for t in (-.55, .1, .6):
            p.box(x + d.x * t, y + d.y * t, zz + .137, .03, .08, .008, 0xD4852E, bev=0, rot=(0, 0, a + .5))
    for i, x in enumerate((-.36, -.21, -.06, .09)): roll(x, -.01, z + .012, math.pi / 2 + (.03 if i % 2 else -.03))
    for i, x in enumerate((-.285, -.135, .015)): roll(x, .0, z + .135, math.pi / 2 + (-.05 if i % 2 else .04))
    dip(p, .39, .02, z, 0xE4462A, .17, .13, PLATE)
    for i in range(9):
        a = i * 2.4; q = .1 * math.sqrt((i + .5) / 9)
        p.box(.39 + q * math.cos(a), .02 + q * math.sin(a), z + .1, .022, .022, .014, 0xFFE28A if i % 3 else 0x8E1F14, bev=0, rot=(0, 0, i))
    return p


def garlic_rice():
    p = P(); z = bowl(p, .46, .26, 0x3F74A8, fill=RICE, level=.86, rim=PLATE)
    p.ring(0, 0, .15, .41, .014, PLATE, n=28, m=4)
    p.ball(0, 0, z - .03, .37, 0xFFF4D6, sc=(1, 1, .66), n=16)
    top = lambda x, y: z - .03 + .244 * math.sqrt(max(0, 1 - (x * x + y * y) / .1369))
    r = random.Random(7)
    for i in range(14):
        a = i * 2.4; q = .33 * math.sqrt((i + .5) / 14)
        x, y = q * math.cos(a), q * math.sin(a)
        p.ball(x, y, top(x, y), .024, 0xFFFAEE, sc=(1.6, .8, .8), rot=(0, 0, r.uniform(0, 3)), n=6)
    for i in range(13):
        a = i * 2.4 + 1; q = .28 * math.sqrt((i + .5) / 13)
        x, y = q * math.cos(a), q * math.sin(a)
        p.box(x, y, top(x, y) + .006, .055, .04, .025, (0xB5651D, 0xE9A23B, 0x8E4A14)[i % 3], bev=.01, seg=1, rot=(0, 0, i))
    for x, y in ((-.06, .05), (.08, -.02), (0, -.12), (.14, .12), (-.17, -.03), (-.02, .16)):
        p.ring(x, y, top(x, y) + .02, .022, .011, 0x4C9A45, n=8, m=4)
    return p


def lechon_kawali():
    p = P(); z = tile(p, 1.14, .8, 0x5A3222)
    bananaleaf(p, z, .15, .62, .5)
    z += .012
    for i in range(3):
        t = P()
        t.box(0, 0, 0, .56, .12, .065, 0xA8603A, bev=.015, seg=1)
        t.box(0, 0, .06, .56, .12, .055, 0xFFF0CF, bev=.008, seg=1)
        t.box(0, 0, .11, .56, .12, .055, 0xD08252, bev=.008, seg=1)
        t.box(0, 0, .16, .56, .12, .04, 0xFFF0CF, bev=.008, seg=1)
        t.box(0, 0, .195, .57, .135, .07, 0xD9861F, bev=.025)
        for j in range(6): t.ball(-.22 + j * .09, .02 * (j % 2) - .01, .262, .033, 0xF2AC38, sc=(1, 1, .7), n=8)
        for x in (-.14, .0, .14): t.box(x, -.062, .0, .012, .008, .2, 0x8E4A22, bev=0)
        p.join(t, -.14 + (i % 2) * .03, .21 - i * .21, z, (.06, -.05, .03)[i])
    dip(p, .39, .05, z - .012, 0x6B3418, .15, .12, PLATE)
    for x, y in ((.36, .03), (.43, .09), (.42, -.01)): p.box(x, y, z + .068, .03, .03, .012, TOMATO, bev=0, rot=(0, 0, x * 30))
    return p


def sisig():
    p = P()
    p.box(0, 0, 0, 1.16, .74, .07, WOOD2, bev=.03)
    p.cyl(0, 0, .065, 1, .055, IRON, bev=.02, n=28, sc=(.52, .34, 1))
    p.ring(0, 0, .125, 1, .032, 0x4C505C, n=28, m=6, sc=(.5, .32, 1))
    for k in (-1, 1): p.box(k * .53, 0, .075, .1, .16, .035, IRON, bev=.012)
    r = random.Random(21)
    cols = (0xA8622C, 0xC98A45, 0x8E4A22, 0xD9A066, 0xB57035)
    p.scatter(5, 22, .29, 0, lambda x, y, q, i: chunk(p, x * 1.25, y * .85, .11, .085, cols[i % 5], q, .7))
    p.scatter(6, 8, .18, 0, lambda x, y, q, i: chunk(p, x * 1.2, y * .85, .165, .075, cols[(i + 2) % 5], q, .7))
    egg(p, -.02, 0, .22, .16)
    for i, (x, y) in enumerate(((-.3, .06), (.24, -.09), (.2, .15), (-.18, -.17), (.33, .03), (-.22, .15))):
        p.box(x, y, .21, .05, .035, .025, (TOMATO, 0x4C9A45, 0xF4EFE6)[i % 3], bev=.008, seg=1, rot=(0, 0, i * 1.3))
    p.ring(.14, -.14, .235, .035, .015, TOMATO, n=10, m=6)
    lemon(p, .42, -.24, .07, .3, .095, 0x7DBE55, 0xCFEA8C)
    return p


def prawn(p, x, y, z, a, s=1.0):
    pts = arc(0, 0, .11 * s, -.3, 3.9, 8)
    t = P()
    t.tube([(u, v, .045) for u, v in pts], .055 * s, 0xFF7F50, m=6, r2=.02 * s)
    for i in (1, 3, 5): t.ring(pts[i][0], pts[i][1], .045, (.055 - i * .004) * s, .01, 0xFFD2B8, rot=(math.pi / 2, 0, math.atan2(pts[i + 1][1] - pts[i - 1][1], pts[i + 1][0] - pts[i - 1][0]) + math.pi / 2), n=10, m=4)
    u, v = pts[-1]
    for k in (-.5, .5): t.ball(u + .045 * math.cos(-.6 + k), v + .045 * math.sin(-.6 + k), .045, .045 * s, 0xE4532F, sc=(1.2, .5, .3), rot=(0, 0, -.6 + k), n=8)
    t.ball(pts[0][0], pts[0][1], .045, .056 * s, 0xFF7F50, n=10)
    p.join(t, x, y, z, a)


def sinigang():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.3, 0), (.44, .1), (.5, .24), (.48, .34), (.52, .36), (.46, .37), (.43, .3), (0, .28)], 0x3FA796, n=28)
    for k in (-1, 1): p.box(k * .55, 0, .29, .12, .2, .06, 0x2F8578, bev=.025)
    p.cyl(0, 0, .29, .438, .025, 0xF3BE62, bev=0, n=28)
    z = .315
    prawn(p, -.17, -.13, z - .015, .6, 1.15)
    prawn(p, .19, .05, z - .015, 2.9, 1.1)
    for x, y, a, s in ((.02, .2, .3, .2), (-.24, .11, 2.2, .18), (.12, -.2, -.7, .17), (.0, .02, 1.3, .13)):
        p.ball(x, y, z + .015, s, 0x4C9A45, sc=(1, .42, .12), rot=(.08, .05, a), n=10)
        p.box(x, y, z + .033, s * 1.6, .012, .008, 0xA8D468, bev=0, rot=(.08, -.05, a))
    for x, y in ((-.05, -.27), (.29, -.13)):
        p.ball(x, y, z + .01, .07, TOMATO, sc=(1, 1, .5), n=12); p.ball(x, y, z + .045, .028, 0xFF9A70, sc=(1, 1, .3), n=8)
    for x, y, a in ((-.29, -.02, .4), (.24, .24, -.6)):
        log(p, x, y, z - .02, .032, .19, 0x8FC34A, a, n=8)
    for x, y in ((-.1, .1),): p.ring(x, y, z + .02, .045, .016, 0xF8EEDC, n=12, m=4)
    return p


def tapsilog():
    p = P(); z = plate(p, .62, 0xF4EFE6, 0x3F74A8)
    rice(p, .2, .18, z, .2, .19, 0xFFF4D6, grains=12, seed=5)
    for i in range(6): a = i * 2.4; p.box(.2 + .1 * math.cos(a), .18 + .1 * math.sin(a), z + .165, .032, .027, .016, 0xB5651D, bev=0, rot=(0, 0, a))
    r = random.Random(17)
    for i in range(10):
        x, y = -.2 + r.uniform(-.14, .14), .08 + r.uniform(-.17, .17)
        p.box(x, y, z + (i // 4) * .035, .24, .085, .055, (0x7A2E18, 0x5F2414, 0x93401F)[i % 3], bev=.022, seg=1, rot=(r.uniform(-.2, .2), r.uniform(-.15, .15), r.uniform(0, 3)))
    herbs(p, z + .15, 3, 7, .14, 0xFFE9A6, -.2, .08, .018)
    egg(p, .1, -.24, z, .2)
    for i, x in enumerate((-.34, -.24)):
        p.cyl(x, -.27 + i * .03, z, .082, .03, TOMATO, rot=(0, -.15, 0), n=14, bev=.008)
        p.cyl(x, -.27 + i * .03, z + .022, .05, .012, 0xFF9A70, rot=(0, -.15, 0), n=12, bev=0)
    return p


def halo_halo():
    p = P()
    p.cyl(0, 0, 0, .17, .03, 0xD8F0F7, bev=.01, n=20); p.cyl(0, 0, .02, .045, .11, 0xD8F0F7, bev=0, n=12)
    t = P()
    h = glass(t, [(0x8E3A2E, .7), (0x4FA85A, .8), (0xFFC63D, .8), (0xE0466A, .7), (0xF4F8FF, 1.2)], .17, .31, .62)
    for i, c in enumerate((0xFFD25E, 0xE0466A, 0x4FA85A, 0xFFFFFF, 0xE9A23B, 0xC93A6A)):
        a = i * 1.047; chunk(t, .2 * math.cos(a), .2 * math.sin(a), h - .01, .085, c, random.Random(i), .8)
    t.ball(0, 0, h + .03, .21, 0xFFFDF8, sc=(1, 1, .6), n=16)
    t.ball(-.08, .03, h + .2, .145, 0x8A4FBF, n=16)
    for i in range(6): a = i * 1.05; t.ball(-.08 + .12 * math.cos(a), .03 + .12 * math.sin(a), h + .14, .045, 0x8A4FBF, n=8)
    t.box(.12, -.07, h + .1, .17, .14, .1, 0xFFC23A, bev=.028, rot=(.25, .25, .4))
    t.box(.143, -.07, h + .195, .172, .142, .03, 0xB5651D, bev=.01, rot=(.25, .25, .4), seg=1)
    t.cyl(.12, .09, h - .05, .032, .52, 0xF4C27A, rot=(-.12, .32, 0), n=10, bev=.01)
    t.cyl(.12, .09, h - .05, .034, .5, 0xA8602A, rot=(-.12, .32, 0), n=6, bev=0, sc=(1, .4, 1))
    p.join(t, 0, 0, .12)
    return p


def calamansi():
    p = P()
    p.cyl(0, 0, 0, .48, .04, WOOD3, bev=.015, n=24)
    t = P(); h = glass(t, [(0xDCD94A, 1), (0xEEE96A, 1)], .17, .22, .56)
    for x, y in ((-.07, -.05), (.07, .06)):
        t.box(x, y, h - .05, .1, .1, .1, 0xEAF7FF, bev=.02, rot=(.25, .2, x * 9))
    straw(t, 0x2F9C8E, .06, .03, h - .14, .48)
    t.cyl(-.2, -.05, .47, .11, .035, 0x3E8A3C, rot=(math.pi / 2 - .15, 0, -.5), n=16, bev=.008)
    t.cyl(-.206, -.062, .47, .088, .033, 0xF6E85A, rot=(math.pi / 2 - .15, 0, -.5), n=16, bev=0)
    p.join(t, -.05, .08, .04)
    for x, y, r in ((.24, -.12, .105), (.3, .12, .095)):
        p.ball(x, y, .04 + r * .92, r, 0x4F9A2E, sc=(1, 1, .92), n=14)
        p.ball(x, y, .04 + r * 1.82, .022, 0x8E7A35, n=8)
    leaf(p, .34, .02, .06, .09, BASIL, .9, tilt=0)
    p.cyl(.02, -.29, .04, .11, .065, 0x4F9A2E, r2=.12, n=16, bev=.02); p.cyl(.02, -.29, .1, .098, .012, 0xFFB53A, bev=0, n=16)
    for i in range(6): p.box(.02, -.29, .11, .19, .012, .004, 0xFFF2B8, bev=0, rot=(0, 0, i * .524))
    return p


# ---- Indian ---------------------------------------------------------------------------------------------------------

def butter_chicken():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.33, 0), (.42, .08), (.48, .28), (.52, .3), (.51, .33), (.45, .33), (.42, .25), (0, .22)], COPPER, n=28)
    for k in (-1, 1): p.ring(k * .55, 0, .25, .1, .028, BRASS, n=16, m=6)
    for i in range(10):
        a = i * .628; p.ball(.458 * math.cos(a), .458 * math.sin(a), .2, .022, BRASS, n=8)
    p.cyl(0, 0, .24, .44, .045, 0xF26A1B, bev=0, n=28)
    z = .285; r = random.Random(12)
    for x, y in ((-.22, .1), (.2, .17), (.24, -.1), (-.16, -.2), (.02, .24), (-.28, -.05), (.07, -.25)):
        chunk(p, x, y, z - .035, .12, 0xD4481A, r, .7)
    pts = [((.015 + i * .0065) * math.cos(i * .5), (.015 + i * .0065) * math.sin(i * .5), z + .012) for i in range(30)]
    p.tube(pts, .022, 0xFFF4DC, m=6)
    for x, y, a in ((.0, .0, .3), (.04, .03, 1.8), (-.03, .03, 4)): leaf(p, x, y, z + .045, .06, BASIL, a)
    return p


def dal():
    p = P()
    z = bowl(p, .43, .27, 0x2F4F7F, fill=0xF9C21D, level=.84, rim=0xF4EFE6)
    p.lathe(0, 0, 0, [(0, 0), (.3, 0), (.33, .025), (.2, .03)], 0x2F4F7F, n=24)
    p.ball(0, 0, z, .12, 0xE8891A, sc=(1.3, 1, .08), n=16)
    for x, y, a in ((-.04, .02, .6), (.07, -.05, 2.2)):
        p.tube([(x + .11 * math.cos(a) * t, y + .11 * math.sin(a) * t, z + .025) for t in (-1, 0, 1)], .028, 0xB5241A, m=8, r2=.008)
    p.scatter(5, 14, .22, z + .012, lambda x, y, r, i: p.ball(x, y, z + .012, .014, COCOA, sc=(1.6, .8, .6), rot=(0, 0, i), n=6))
    for x, y, a in ((.0, .12, .2), (.04, .14, 2), (-.04, .13, 4), (-.18, -.1, 1)): leaf(p, x, y, z + .022, .052, LEAF, a)
    return p


def naan():
    p = P()
    # a woven basket with a red cloth
    p.lathe(0, 0, 0, [(0, 0), (.44, 0), (.56, .15), (.52, .16), (.42, .045), (0, .045)], 0xB57A3E, n=24)
    for zz, rr in ((.04, .475), (.09, .513)): p.ring(0, 0, zz, rr, .016, 0x8E5A35, n=24, m=4)
    p.ring(0, 0, .155, .545, .03, 0x8E5A35, n=24, m=6)
    p.box(0, 0, .045, .62, .62, .012, TOMATO, bev=.004, seg=1, rot=(0, 0, .78))
    drop = [(-.42, 0), (-.36, -.1), (-.18, -.2), (.08, -.24), (.28, -.19), (.37, -.06), (.37, .07), (.28, .2), (.08, .24), (-.18, .18), (-.36, .09)]
    r = random.Random(19)
    for i, (x, y, z, a, ty) in enumerate(((-.03, .13, .07, .3, 0), (.05, -.08, .13, -.45, .05), (-.04, -.02, .2, 2.5, -.08))):
        p.prism(x, y, z, drop, .065, 0xF4C878, bev=.028, rot=(0, ty, a))
        if i == 2:
            for j, (u, v) in enumerate(((-.2, 0), (-.04, -.09), (.0, .08), (.17, -.04), (.2, .1), (.08, -.15), (-.12, .09), (.27, .0))):
                c, s = math.cos(a), math.sin(a)
                q = x + (u * c - v * s), y + (u * s + v * c)
                zz = z + .065 + u * math.sin(-ty) + .002
                p.ball(q[0], q[1], zz, r.uniform(.035, .055), (0xB5651D, 0x8E4A22)[j % 2], sc=(1.2, .9, .18), rot=(0, ty, j), n=8)
                if j % 2: p.box(q[0] + .05, q[1] + .03, zz, .03, .02, .012, BASIL, bev=0, rot=(0, ty, j))
    return p


def samosa(p, x, y, z, s, a):
    v = [(s * math.cos(t), s * math.sin(t), 0) for t in (math.pi / 2, math.pi * 7 / 6, math.pi * 11 / 6)] + [(0, .02, s * 1.2)]
    f = [(0, 2, 1), (0, 1, 3), (1, 2, 3), (2, 0, 3)]
    p._add(v, f, (x, y, z), (0, 0, a), 0xE59A32, False, False, bev=.055, seg=3)
    t = P()
    for k in (0, 1):
        q = Vector(v[k + 1])
        for i in range(1, 5):
            u = q.lerp(Vector(v[3]), .1 + i * .16)
            t.ball(u.x * .93, u.y * .93, u.z * .97, .028, 0xC9762A, n=6)
    for u, w in ((-.05, .1), (.06, .06), (.0, .2)):
        t.ball(u, -s * .5 * (1 - w / (s * 1.2)) + .006, w, .022, 0xC9762A, sc=(1, .35, 1), n=6)
    p.join(t, x, y, z, a)


def samosas():
    p = P(); z = plate(p, .6, 0x4FA87A, 0xF4EFE6)
    samosa(p, -.24, .1, z, .25, .25)
    samosa(p, .14, .2, z, .25, -.35)
    samosa(p, -.08, -.21, z, .26, .05)
    dip(p, .33, -.14, z, 0x5BA52C, .14, .11)
    herbs(p, z + .095, 3, 6, .07, BASIL, .33, -.14)
    return p


def biryani():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.3, 0), (.46, .09), (.52, .22), (.46, .34), (.4, .36), (.46, .39), (.45, .42), (.39, .42), (.37, .33), (0, .3)], TERRA, n=28)
    p.ring(0, 0, .22, .515, .018, 0xF4EFE6, n=28, m=6)
    p.ball(0, 0, .34, .39, 0xFFE9A8, sc=(1, 1, .52), n=20)
    top = lambda x, y: .34 + .2 * math.sqrt(max(0, 1 - (x * x + y * y) / .152))
    r = random.Random(23)
    for i in range(55):
        a = i * 2.4; q = .36 * math.sqrt((i + .5) / 55)
        x, y = q * math.cos(a), q * math.sin(a)
        p.box(x, y, top(x, y) - .008, .06, .022, .022, (0xFFFAEE, 0xF58220, 0xFFC63D, 0xFFFAEE)[i % 4], bev=0, rot=(0, 0, r.uniform(0, 3)))
    for x, y in ((-.18, -.1), (.16, .14), (.2, -.14)): chunk(p, x, y, top(x, y) - .03, .13, 0xA8491F, r, .7)
    half_egg(p, -.05, .08, top(-.05, .08) + .02, .4, .085)
    for x, y, a in ((.0, -.12, .3), (.05, -.1, 2.2), (-.01, -.07, 4.4), (-.2, .1, 1)): leaf(p, x, y, top(x, y) + .02, .065, BASIL, a)
    return p


def paneer_tikka():
    p = P(); oval(p, .66, .48, IRON)
    r = random.Random(31)
    for k, (y, a) in enumerate(((-.2, .08), (.0, -.05), (.2, .06))):
        t = P()
        log(t, 0, 0, .065, .012, 1.16, STEEL, 0, n=8, bev=0)
        t.ring(-.62, 0, .077, .035, .012, STEEL, n=10, m=4)
        for i, c in enumerate(('p', 0x4C9A45, 'p', TOMATO, 'p', 0x9C4A8C, 'p')):
            x = -.36 + i * .12
            if c == 'p':
                t.box(x, 0, .0, .135, .14, .14, 0xFF9A2E, bev=.028, rot=(r.uniform(-.2, .2), 0, r.uniform(-.15, .15)))
                t.box(x + r.uniform(-.02, .02), r.uniform(-.02, .02), .132, .07, .03, .014, 0x9A3B14, bev=0, rot=(0, 0, r.uniform(0, 3)))
            else:
                t.box(x, 0, .012, .07, .15, .125, c, bev=.025, seg=1, rot=(.15, 0, 0))
        p.join(t, (k - 1) * .02, y, .035, a)
    lemon(p, .48, -.2, .05, .4, .085, 0x7DBE55, 0xCFEA8C)
    for x, y in ((-.5, -.14), (-.45, .18)): p.ring(x, y, .06, .055, .012, 0xE8A8D0, n=14, m=4)
    return p


def thali():
    p = P()
    p.cyl(0, 0, 0, .66, .035, STEEL, bev=.012, n=32)
    p.ring(0, 0, .055, .645, .026, 0xDDE4EA, n=32, m=6)
    p.cyl(0, 0, .028, .6, .012, 0xAEB8C2, bev=0, n=32)
    z = .04
    for a, c in ((.35, 0xF9C21D), (1.15, 0xF26A1B), (1.95, 0x5B8F2E), (2.75, 0xFFFDF6)):
        x, y = .44 * math.cos(a), .44 * math.sin(a)
        p.lathe(x, y, z, [(0, 0), (.1, 0), (.14, .11), (.125, .11), (.11, .08), (0, .08)], 0xDDE4EA, n=14)
        p.cyl(x, y, z + .075, .122, .015, c, bev=0, n=14)
        if c == 0xFFFDF6: herbs(p, z + .092, 2, 5, .06, LEAF, x, y)
        elif c == 0xF26A1B:
            for dx in (-.04, .045): p.box(x + dx, y, z + .075, .06, .06, .04, 0xFFF0C4, bev=.012, seg=1)
        else: leaf(p, x, y, z + .095, .045, BASIL if c == 0xF9C21D else 0xF4EFE6, a)
    rice(p, -.02, -.12, z, .18, .14, grains=5, seed=2)
    for i, (dx, a) in enumerate(((0, -.3), (.03, -.15))):
        pts = [(0, 0)] + arc(0, 0, .28, math.pi, math.pi * 1.62, 7)
        p.prism(-.16 + dx, -.14 + i * .02, z + i * .028, pts, .026, 0xE8B66A, bev=.008, rot=(0, 0, a))
    for x, y in ((-.34, -.27), (-.25, -.3), (-.38, -.2)): p.ball(x, y, z + .062, .025, 0x9A4E1E, sc=(1.3, 1, .3), n=6)
    p.lathe(.34, -.24, z, [(0, 0), (.09, 0), (.12, .06), (.105, .06), (0, .05)], 0xDDE4EA, n=14)
    for i, (dx, dy) in enumerate(((-.035, -.01), (.035, .015))): p.ball(.34 + dx, -.24 + dy, z + .09, .05, 0x8E3A1E, n=10)
    return p


def gulab_jamun():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.46, 0), (.56, .045), (.54, .055), (.4, .025), (0, .025)], 0xD9647A, n=28)
    p.lathe(0, 0, .025, [(0, 0), (.24, 0), (.27, .04), (.42, .2), (.43, .23), (.39, .23), (.36, .18), (0, .1)], 0xF4EFE6, n=28)
    p.ring(0, 0, .255, .41, .016, BRASS, n=28, m=6)
    p.cyl(0, 0, .17, .36, .035, 0xE9A23B, bev=0, n=28)
    spots = ((-.17, -.11, .245), (.14, -.15, .245), (.2, .12, .245), (-.12, .17, .245), (.01, .01, .29))
    for i, (x, y, z) in enumerate(spots):
        p.ball(x, y, z, .14, 0x8A3A16 if i % 2 else 0x7A2E12, n=16)
        for j in range(4):
            a = j * 1.6 + i
            p.box(x + .035 * math.cos(a), y + .035 * math.sin(a), z + .128, .028, .022, .018, 0x9CC545 if j % 2 else 0xFFF3DC, bev=0, rot=(0, 0, a))
    for x, y in ((-.38, -.32), (.4, -.28)): p.ball(x, y, .045, .04, 0xE0466A, sc=(1.4, 1, .35), rot=(0, 0, x * 4), n=8)
    return p


def mango_lassi():
    p = P()
    p.cyl(0, 0, 0, .42, .035, 0x2F4F7F, bev=.012, n=24)
    t = P(); h = glass(t, [(0xF58A12, 1), (0xFFA21C, 1.4)], .17, .27, .64)
    t.ball(0, 0, h - .005, .24, 0xFFC54A, sc=(1, 1, .3), n=18)
    t.ball(-.03, .0, h + .06, .09, 0xFFF4DC, sc=(1.2, 1.1, .5), n=12)
    for i in range(7):
        a = i * 2.4
        t.box(.12 * math.cos(a), .12 * math.sin(a), h + .05, .028, .02, .016, 0x6FA82E if i % 2 else 0xC92A1E, bev=0, rot=(0, 0, a))
    straw(t, 0x3FA796, .09, .04, h - .08, .45)
    p.join(t, 0, 0, .035)
    r = random.Random(2)
    for x, y in ((.27, -.11), (.3, .06), (.19, -.25)): p.box(x, y, .035, .11, .1, .09, 0xFFB01E, bev=.025, rot=(0, 0, x * 7 + y * 3))
    leaf(p, -.28, -.17, .05, .1, BASIL, .7, tilt=0)
    return p


def masala_chai():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.38, 0), (.54, .05), (.52, .065), (.36, .03), (0, .03)], BRASS, n=28)
    p.lathe(-.07, .05, .03, [(0, 0), (.17, 0), (.21, .08), (.29, .5), (.31, .53), (.27, .54), (.258, .5), (0, .48)], TERRA, n=24)
    for zz, rr in ((.14, .228), (.19, .237)): p.ring(-.07, .05, zz, rr, .012, 0x8E4426, n=24, m=4)
    p.cyl(-.07, .05, .485, .262, .025, 0xD9A066, bev=0, n=24)
    p.ball(-.07, .05, .51, .2, 0xEBC795, sc=(1, 1, .08), n=14)
    for x, y in ((-.14, .09), (-.01, .02), (-.03, .13)): p.ball(x, y, .525, .025, 0xFFF0D6, sc=(1, 1, .4), n=8)
    log(p, -.02, .03, .505, .022, .3, 0x9A4E24, .7, n=8)
    log(p, .25, -.17, .038, .032, .34, 0x9A4E24, .5)
    log(p, .28, -.1, .038, .028, .3, 0xA85A2C, .35)
    for i in range(8):
        a = i * .785
        p.ball(-.26 + .055 * math.cos(a), -.27 + .055 * math.sin(a), .055, .055, 0x6E3418, sc=(1, .35, .3), rot=(0, 0, a), n=8)
    p.ball(-.26, -.27, .07, .025, 0xB5651D, n=8)
    for x, y, a in ((.06, -.33, .3), (.14, -.3, 1.4)): p.ball(x, y, .06, .04, 0x8FB04A, sc=(1.6, .9, .8), rot=(0, 0, a), n=8)
    return p


MODELS = {f.__name__: f for f in (
    margherita, pepperoni_pizza, spaghetti, garlic_bread, calzone, tiramisu, carbonara, minestrone, bruschetta, panna_cotta,
    tacos, burrito, nachos, quesadilla, churros, horchata, enchiladas, tamales, elote, guacamole, tres_leches,
    adobo, pancit, lumpia, garlic_rice, lechon_kawali, sisig, sinigang, tapsilog, halo_halo, calamansi,
    butter_chicken, dal, naan, samosas, biryani, paneer_tikka, thali, gulab_jamun, mango_lassi, masala_chai)}
