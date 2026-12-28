"""Shared pieces for the dishes, so all of them look like one family. Dish scale: a dinner plate is 1.0 wide (the maker shrinks it for the game)."""
from kit import *


def plate(p, r=.5, c=PLATE, rim=None):
    p.lathe(0, 0, 0, [(0, .0), (r * .62, .0), (r * .97, .055), (r, .075), (r * .95, .08), (r * .64, .03), (0, .03)], c, n=28)
    if rim: p.ring(0, 0, .076, r * .96, .012, rim, n=28, m=6)
    return .03   # height of the food side


def oval(p, rx=.55, ry=.36, c=PLATE):
    p.lathe(0, 0, 0, [(0, .0), (.62, .0), (.97, .055), (1, .075), (.95, .08), (.64, .03), (0, .03)], c, n=28, sc=(rx, ry, 1))
    return .03


def board(p, w=.95, d=.6, c=WOOD):
    p.box(0, 0, 0, w, d, .06, c, bev=.025)
    return .06


def bowl(p, r=.42, h=.3, c=PLATE, fill=None, level=.8, rim=None):
    """A bowl with something flat in it (soup, sauce, rice bed). Returns the height of the fill."""
    p.lathe(0, 0, 0, [(0, 0), (r * .45, 0), (r * .5, .03), (r * .85, h * .5), (r, h), (r * .94, h), (r * .8, h * .52), (r * .4, .07), (0, .07)], c, n=28)
    if rim: p.ring(0, 0, h, r * .97, .016, rim, n=28, m=6)
    z = h * level
    if fill is not None:
        t = r * (.80 + .14 * (level - .52) / .48)
        p.cyl(0, 0, z - .03, t, .03, fill, bev=0, n=28)
    return z


def cup(p, c, r=.19, r2=.25, h=.58, drink=None, rim=None):
    """A tall cup or glass; drink = colour of the drink's top. Returns the height of the drink."""
    p.lathe(0, 0, 0, [(0, 0), (r, 0), (r2, h), (r2 * .9, h), (r2 * .88, h - .05), (0, h - .05)], c, n=20)
    p.cyl(0, 0, h - .06, r2 * .885, .03, c if drink is None else drink, bev=0, n=20)
    if rim is not None: p.ring(0, 0, h, r2 * .95, .014, rim, n=20, m=6)
    return h - .03


def mug(p, c, drink, r=.24, h=.3, saucer=None):
    z = 0
    if saucer is not None:
        p.lathe(0, 0, 0, [(0, 0), (.26, 0), (.4, .05), (.38, .06), (.24, .025), (0, .025)], saucer, n=24)
        z = .025
    p.lathe(0, 0, z, [(0, 0), (r * .75, 0), (r, h * .3), (r, h), (r * .9, h), (r * .88, h - .05), (0, h - .05)], c, n=22)
    p.cyl(0, 0, z + h - .06, r * .89, .03, drink, bev=0, n=22)
    p.ring(r + .05, 0, z + h * .55, .085, .026, c, rot=(math.pi / 2, 0, 0), n=16)
    return z + h - .03


def straw(p, c=RED, x=.05, y=.02, z=.5, h=.42):
    p.cyl(x, y, z, .022, h, c, rot=(.08, .22, 0), n=10, bev=0)


def ice(p, z, spots=((.07, -.07), (-.06, .06)), s=.11):
    for i, (x, y) in enumerate(spots): p.box(x, y, z - s * .55, s, s, s, 0xEAF7FF, rot=(.25, .2 + i, .6 * i), bev=.02)


def rice(p, x, y, z, r=.2, h=.13, c=RICE, grains=9, seed=1):
    """A rounded mound of rice with a few grains standing out."""
    p.ball(x, y, z, r, c, sc=(1, 1, h / r), n=18)
    rnd = random.Random(seed)
    for i in range(grains):
        a, t = i * 2.4, rnd.uniform(.25, .8)
        p.ball(x + r * t * math.cos(a), y + r * t * math.sin(a), z + h * math.sqrt(1 - t * t), .024, c, sc=(1.6, .8, .7), rot=(0, 0, a), n=8)


def noodles(p, x, y, z, r=.28, c=0xF6D98A, loops=7, thick=.028, seed=1, h=.1):
    """A nest of thick noodles."""
    rnd = random.Random(seed)
    p.ball(x, y, z, r * .9, c, sc=(1, 1, h / r * .8), n=18)
    for i in range(loops):
        a = i * 2.4
        q = rnd.uniform(.35, .95) * r
        off = r - q
        p.ring(x + off * .7 * math.cos(a), y + off * .7 * math.sin(a), z + h * (1 - (off * .7 / r)) * .8, q * .8, thick, c, rot=(rnd.uniform(-.25, .25), rnd.uniform(-.25, .25), 0), n=18, m=6)


def leaf(p, x, y, z, s=.08, c=LEAF, a=0, tilt=.2):
    """A small basil / mint / garnish leaf."""
    p.ball(x, y, z, s, c, sc=(1, .55, .22), rot=(tilt, tilt, a), n=10)


def herbs(p, z, seed=1, count=8, radius=.25, c=LEAF, x=0, y=0, s=.022):
    p.scatter(seed, count, radius, z, lambda a, b, r, i: p.box(a, b, z, s * 1.6, s, s * .5, c, bev=0, rot=(0, 0, r.uniform(0, 3))), x, y)


def chunk(p, x, y, z, s, c, rnd, flat=.75):
    """One bite of meat, potato or vegetable."""
    p.box(x, y, z, s * rnd.uniform(.9, 1.3), s * rnd.uniform(.8, 1.1), s * flat, c, bev=s * .28, rot=(rnd.uniform(-.2, .2), rnd.uniform(-.2, .2), rnd.uniform(0, 3)))


def egg(p, x, y, z, r=.15):
    p.lathe(x, y, z, [(0, 0), (r, 0), (r * 1.02, .015), (r * .85, .03), (0, .035)], 0xFFFFFF, n=16, sc=(1.1, .95, 1))
    p.ball(x + r * .1, y, z + .03, r * .42, 0xFFB52E, sc=(1, 1, .6), n=12)


def half_egg(p, x, y, z, a=0, r=.09, yolk=0xFFA62B):
    p.ball(x, y, z, r, 0xFFFDF4, sc=(1.3, 1, .7), rot=(0, 0, a), n=14)
    p.ball(x, y, z + r * .52, r * .5, yolk, sc=(1.1, 1, .5), rot=(0, 0, a), n=10)


def lemon(p, x, y, z, a=0, r=.08, c=0xFFDD3C, inner=0xFFF2A0, stand=False):
    rot = (math.pi / 2, 0, a) if stand else (0, 0, a)
    p.cyl(x, y, z, r, .03, c, rot=rot, n=14, bev=.006)
    o = Euler(rot).to_matrix() @ Vector((0, 0, .012))
    p.cyl(x + o.x, y + o.y, z + o.z, r * .8, .022, inner, rot=rot, n=14, bev=0)


def dip(p, x, y, z, c, r=.1, h=.08, pot=PLATE):
    """A little pot of sauce."""
    p.lathe(x, y, z, [(0, 0), (r * .8, 0), (r, h), (r * .88, h), (r * .85, h * .75), (0, h * .75)], pot, n=16)
    p.cyl(x, y, z + h * .7, r * .86, .015, c, bev=0, n=16)


def fries(p, x, y, z, seed=1, count=16, spread=.16, h=.2, cols=(0xFFD25E, 0xFFC63D, 0xFFDE85)):
    """A loose pile of fries lying down."""
    r = random.Random(seed)
    for i in range(count):
        a = r.uniform(0, 3.14)
        q = spread * math.sqrt((i + .5) / count)
        p.box(x + q * math.cos(i * 2.4), y + q * math.sin(i * 2.4), z + (1 - q / spread) * h * .55, .05, h * 1.25, .05, r.choice(cols), bev=.01, seg=1, rot=(r.uniform(-.3, .3), 0, a))
