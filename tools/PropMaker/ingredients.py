"""Pictures only (no models for the 3D world): the kitchen bench of "My dishes" and the rush hour stage. See README.md.
python3 ingredients.py out_dir [names...]      out_dir = Assets/_Game/Resources/UI/Food
  i_<id>   an ingredient on its button            (tight picture)
  b_<id>   a base on its plate                    (fixed camera: b_ and t_ lie exactly on top of each other)
  t_<id>   the same ingredient as a topping
  k_<tool> pans and other cooking tools           (the cooking spot is the middle of the picture)
  c_<dish> a dish without its plate, for the pan
  w_<taste> a small picture for each taste        fx_* flame, puff, star, drop"""
import sys, os, re, inspect, importlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import food_parts as F
from food_parts import *

Z = .17          # where the toppings lie on every base
OUT = {}         # picture name -> (function, camera)

GR, DKGR, PINK = 0x7DBE55, 0x3E8E46, 0xF59A8A


def reg(name, cam='tight'):
    def d(f): OUT[name] = (f, cam); return f
    return d


# ---- shapes shared below ---------------------------------------------------------------------------------------------

def sauce_bowl(c, pot=0xFFFDF6, bits=None, swirl=None):
    def f():
        p = P(); bowl(p, .3, .24, pot, c, .82)
        p.ring(0, 0, .2, .13, .035, swirl or c, n=20); p.ball(0, 0, .2, .07, swirl or c, sc=(1, 1, .6), n=12)
        if bits: p.scatter(3, 9, .2, .215, lambda x, y, r, i: p.box(x, y, .215, .035, .025, .015, bits, bev=0, rot=(0, 0, i)))
        return p
    return f


def drizzle(c, w=.026, bits=None):
    def f():
        p = P(); a = []
        for i in range(29):
            t = i / 28; x = -.25 + .5 * t; a.append((x, .17 * math.sin(i * math.pi / 3.5) * math.sqrt(max(.05, 1 - (x / .3) ** 2)), Z + .1 + .035 * (1 - (x / .27) ** 2)))
        p.tube(a, w, c, m=8)
        p.ball(.12, -.2, Z + .06, .04, c, sc=(1.2, 1, .6), n=10); p.ball(-.2, .17, Z + .05, .033, c, sc=(1.2, 1, .6), n=10)
        if bits: p.scatter(5, 10, .2, Z + .13, lambda x, y, r, i: p.box(x, y, Z + .13, .03, .02, .015, bits, bev=0, rot=(0, 0, i)))
        return p
    return f


def heap(c, c2=None, s=.13, n=9, r=.2, flat=.75, extra=None):
    """Bites in a round heap."""
    def f():
        p = P(); cols = (c, c2 or c)
        p.scatter(4, n, r, Z, lambda x, y, q, i: chunk(p, x, y, Z + .04 * (1 - math.hypot(x, y) / r), s, cols[i % 2], q, flat))
        for k in range(3): chunk(p, .07 * math.cos(k * 2.1), .07 * math.sin(k * 2.1), Z + .1, s * .95, cols[k % 2], random.Random(k), flat)
        if extra: extra(p)
        return p
    return f


def pile(make, n=7, r=.13, z=0):
    def f():
        p = P(); p.scatter(2, n, r, z, lambda x, y, q, i: make(p, x, y, z + .05 * (1 - math.hypot(x, y) / r), q, i)); return p
    return f


def slab(p, x, y, z, w, d, h, meat, fat=None, a=0, stripes=0, bev=.04):
    p.box(x, y, z, w, d, h, meat, bev=bev, rot=(0, 0, a))
    for i in range(stripes):
        k = (i + .5) / stripes - .5
        p.box(x - k * d * math.sin(a), y + k * d * math.cos(a), z - .002, w * 1.004, d / stripes * .42, h * 1.03, fat, bev=.012, rot=(0, 0, a), seg=1)


def shrimp(p, x, y, z, a=0, s=1.0):
    pts = [(x + s * .11 * math.cos(a + t * .42) , y + s * .11 * math.sin(a + t * .42), z + s * .05) for t in range(11)]
    p.tube(pts, .055 * s, 0xFF9B78, m=10, r2=.022 * s)
    p.ball(*pts[0], .055 * s, 0xFF9B78, n=10)
    for k in (2, 4, 6): p.ball(pts[k][0], pts[k][1], pts[k][2] + .002, .056 * s * (1 - k * .06), 0xFFE0CE, sc=(.45, 1, 1), rot=(0, 0, a + k * .42 + math.pi / 2), n=10)
    for d in (-.35, .35): leaf(p, pts[-1][0] + .035 * s * math.cos(a + 5.7 + d), pts[-1][1] + .035 * s * math.sin(a + 5.7 + d), pts[-1][2], .05 * s, 0xE85D42, a + 5.7 + d, 0)


def sausage(p, x, y, z, a, c=0xB5482E, l=.3, r=.062, marks=0x6E2618):
    dx, dy = math.cos(a), math.sin(a)
    pts = [(x + dx * l * t - dy * .05 * (1 - 4 * t * t), y + dy * l * t + dx * .05 * (1 - 4 * t * t), z + r) for t in (-.5, -.3, -.1, .1, .3, .5)]
    p.tube(pts, r, c, m=12); p.ball(*pts[0], r, c, n=12); p.ball(*pts[-1], r, c, n=12)
    if marks:
        for i in (1, 2, 3, 4): p.box(pts[i][0], pts[i][1], pts[i][2] + r * .86, .02, r * 1.5, .014, marks, bev=0, rot=(0, 0, a + .5))


def slices(c, inner, r=.075, h=.035, n=8, spots=None, R=.19):
    def f():
        p = P()
        def one(x, y, q, i):
            rot = (q.uniform(-.25, .25), q.uniform(-.25, .25), q.uniform(0, 3)); z = Z + .05 * (1 - math.hypot(x, y) / R) + (.03 if i % 2 else 0)
            p.cyl(x, y, z, r, h, c, rot=rot, n=16, bev=.008); o = Euler(rot).to_matrix() @ Vector((0, 0, .008)); p.cyl(x + o.x, y + o.y, z + o.z, r * .84, h, inner, rot=rot, n=16, bev=0)
            if spots:
                for k in range(3): t = Euler(rot).to_matrix() @ Vector((r * .5 * math.cos(k * 2.1), r * .5 * math.sin(k * 2.1), h * .75)); p.ball(x + t.x, y + t.y, z + h / 2 + t.z, .012, spots, n=6)
        p.scatter(6, n, R, Z, one)
        return p
    return f


def lying(top):
    """A topping shown on its own, for its button: the same shapes, on the table."""
    return top


# ---- bases -----------------------------------------------------------------------------------------------------------

def round_bread(c, spots, r=.4, edge=None, wavy=0, dish=PLATE):
    def f():
        p = P(); z = plate(p, .52, dish)
        p.lathe(0, 0, z, [(0, 0), (r * .92, 0), (r, .04), (r * .95, .085), (r * .8, .1), (0, .1)], c, n=30, sc=(1.04, .96, 1))
        if edge: p.ring(0, 0, z + .08, r * .93, .045, edge, n=30, sc=(1.04, .96, 1))
        p.scatter(7, 10, r * .85, 0, lambda x, y, q, i: p.ball(x, y, z + .1, q.uniform(.025, .045), spots, sc=(1.3, .9, .2), rot=(0, 0, i), n=8))
        return p
    return f


def rice_bowl(c, pot, grain=1.0):
    def f():
        p = P(); z = bowl(p, .49, .2, pot, c, .8, 0xFFF3DC); p.ball(0, 0, z - .06, .4, c, sc=(1, 1, .24), n=24)
        r = random.Random(3)
        for i in range(60):
            a, t = i * 2.4, math.sqrt((i + .5) / 60) * .37
            p.ball(t * math.cos(a), t * math.sin(a), z - .05 + .093 * math.sqrt(max(0, 1 - (t / .4) ** 2)), .021, c, sc=(1.7 * grain, .8, .7), rot=(0, 0, r.uniform(0, 3)), n=7)
        return p
    return f


def noodle_bowl(c, pot, thick=.026, loops=16, broth=0xE9B25E):
    def f():
        p = P(); z = bowl(p, .49, .2, pot, broth, .72, 0xFFF3DC); noodles(p, 0, 0, z - .03, .39, c, loops=loops, thick=thick, h=.075, seed=5); return p
    return f


reg('b_flatbread', 'plate')(round_bread(0xF3D79A, 0xC98A4A, .42))
reg('b_naan_dough', 'plate')(round_bread(0xF4D7A0, 0xB97A3C, .4, 0xE9BF7C, dish=0x5E8F8A))
reg('b_jasmine_rice', 'plate')(rice_bowl(0xF2E9DA, 0x3F6E9A))
reg('b_basmati', 'plate')(rice_bowl(0xFBE7A8, 0xC97B2E, 1.35))
reg('b_arborio', 'plate')(rice_bowl(0xF8EBC8, 0x7FA06A, .8))
reg('b_egg_noodles', 'plate')(noodle_bowl(0xF7CE62, 0xC94F3D))
reg('b_rice_noodles', 'plate')(noodle_bowl(0xF2E9DA, 0x3FA796, .03, broth=0xF1DDB0))
reg('b_ramen_noodles', 'plate')(noodle_bowl(0xF6DC93, 0x2F3E63, .022, 20, 0xC9813B))
reg('b_glass_noodles', 'plate')(noodle_bowl(0xDDEBEA, 0x9C6BB5, .02, 20, 0xBFD6D4))
reg('b_pasta', 'plate')(noodle_bowl(0xF6D27A, 0xFFFDF6, .02, 22, 0xF6D27A))
reg('b_udon_noodles', 'plate')(noodle_bowl(0xF2E9DA, 0x6A4A8C, .044, 11, 0xD9A55E))


@reg('b_dough', 'plate')
def _():
    p = P(); z = plate(p, .52); p.cyl(0, 0, z, .46, .07, BUN, bev=.03, n=30); p.ring(0, 0, z + .08, .42, .048, CRUST, n=30); p.cyl(0, 0, z + .05, .38, .045, 0xD9432F, bev=0, n=30)
    p.cyl(0, 0, z + .07, .35, .038, 0xFFD98A, n=30, bev=.01); p.scatter(3, 9, .3, 0, lambda x, y, q, i: p.ball(x, y, z + .105, .05, 0xFFEAB8, sc=(1.2, .9, .2), n=10)); return p


@reg('b_tortillas', 'plate')
def _():
    p = P(); z = plate(p, .52, 0x4F9BB0)
    for k in range(3): p.cyl((k - 1) * .03, (1 - k) * .03, z + k * .035, .4 - k * .005, .034, (0xF2CE7C, 0xF6D88E)[k % 2], bev=.012, n=28)
    p.scatter(5, 9, .33, 0, lambda x, y, q, i: p.ball(x, y, z + .105, .04, 0xD59A47, sc=(1.3, .9, .15), rot=(0, 0, i), n=8)); return p


@reg('b_baguette', 'plate')
def _():
    p = P(); z = board(p, .98, .86)
    for s in (-1, 1):
        p.box(0, s * .18, z, .84, .31, .12, 0xD98F45, bev=.055, seg=3); p.box(0, s * .18, z + .085, .76, .25, .045, 0xFBE6B8, bev=.018)
    return p


@reg('b_bao_buns', 'plate')
def _():
    p = P(); z = plate(p, .52, 0xD9A05B)
    for x, y in ((-.21, .12), (.21, .12), (0, -.2)): p.ball(x, y, z + .06, .235, 0xF2E9DA, sc=(1.05, .95, .42), n=20)
    return p


@reg('b_bagel_dough', 'plate')
def _():
    p = P(); z = board(p, .96, .84, WOOD3); p.ring(0, 0, z + .06, .25, .135, 0xC97B35, n=30, m=14, sc=(1.1, 1.05, .55)); p.ring(0, 0, z + .1, .25, .1, 0xF4D9A2, n=30, m=12, sc=(1.1, 1.05, .45)); return p


@reg('b_butter_pastry', 'plate')
def _():
    p = P(); z = plate(p, .52, 0xF3B8B0); p.box(0, 0, z, .66, .6, .06, 0xE9A857, bev=.02)
    p.box(0, 0, z + .05, .5, .44, .045, 0xFFE3A6, bev=.015)
    for s in (-1, 1): p.box(s * .29, 0, z + .04, .1, .62, .08, 0xE2954A, bev=.035); p.box(0, s * .26, z + .04, .66, .1, .08, 0xE2954A, bev=.035)
    for i in range(5): p.box(-.24 + i * .12, .26, z + .115, .02, .09, .012, 0xF6CE86, bev=0, rot=(0, 0, .5)); p.box(-.24 + i * .12, -.26, z + .115, .02, .09, .012, 0xF6CE86, bev=0, rot=(0, 0, .5))
    return p


@reg('b_macaroni', 'plate')
def _():
    p = P(); z = bowl(p, .49, .2, 0xE8A33A, 0xFFC63D, .75, 0xFFF3DC); r = random.Random(8)
    for i in range(46):
        a, t = i * 2.4, math.sqrt((i + .5) / 46) * .36; q = r.uniform(0, 6); x, y = t * math.cos(a), t * math.sin(a); h = z + .055 * (1 - (t / .4) ** 2)
        p.tube([(x + .06 * math.cos(q + k * .55), y + .06 * math.sin(q + k * .55), h) for k in range(5)], .028, (0xFFD25E, 0xFFC63D)[i % 2], m=8)
    return p


@reg('b_potatoes_mash', 'plate')
def _():
    p = P(); z = bowl(p, .49, .2, 0x8E5A35, 0xFBE9B4, .78, 0xE0B27A); p.ball(0, 0, z - .05, .41, 0xFBE9B4, sc=(1, 1, .22), n=26)
    for k, r in enumerate((.32, .2, .09)): p.ring(0, 0, z + .018 + k * .014, r, .035, 0xF6E3AE, n=28)
    return p


# ---- mains: the button (i_) and the topping (t_) ---------------------------------------------------------------------

@reg('i_chicken')
def _():
    p = P()
    for x, y, a in ((-.12, .1, .5), (.14, -.08, .9)):
        d = Vector((math.cos(a), math.sin(a), 0)); p.ball(x, y, .14, .17, 0xD9853B, sc=(1.25, .95, .85), rot=(0, 0, a), n=20)
        p.tube([tuple(Vector((x, y, .13)) + d * t) for t in (.12, .26, .36)], .075, 0xD9853B, m=12, r2=.04); e = Vector((x, y, .13)) + d * .44
        p.tube([tuple(Vector((x, y, .13)) + d * t) for t in (.34, .45)], .032, 0xF2E9DA, m=10)
        for s in (-1, 1): p.ball(e.x - d.y * s * .035, e.y + d.x * s * .035, .13, .042, 0xF2E9DA, n=10)
        p.ball(x - .05, y - .03, .25, .05, 0xF0AE62, sc=(1.4, .8, .4), rot=(0, 0, a), n=10)
    return p


reg('t_chicken', 'plate')(heap(0xE0954A, 0xEDB064, .13))


@reg('i_pork_belly')
def _():
    p = P()
    for k in range(3): slab(p, (k - 1) * .02, (k - 1) * .19, 0, .56, .15, .2, 0xD9705E, 0xFFE9DA, .05, 0); p.box((k - 1) * .02, (k - 1) * .19, .06, .565, .154, .035, 0xFFE9DA, bev=.01, rot=(0, 0, .05)); p.box((k - 1) * .02, (k - 1) * .19, .12, .565, .154, .04, 0xFFE9DA, bev=.01, rot=(0, 0, .05)); p.box((k - 1) * .02, (k - 1) * .19, .185, .56, .15, .03, 0xB55A2E, bev=.012, rot=(0, 0, .05))
    return p


@reg('t_pork_belly', 'plate')
def _():
    p = P()
    def one(x, y, q, i):
        a = q.uniform(0, 3); z = Z + .05 * (1 - math.hypot(x, y) / .2)
        p.box(x, y, z, .13, .11, .04, 0xD9705E, bev=.01, rot=(0, 0, a)); p.box(x, y, z + .04, .13, .11, .03, 0xFFE3CF, bev=.008, rot=(0, 0, a)); p.box(x, y, z + .068, .13, .11, .035, 0xB55A2E, bev=.012, rot=(0, 0, a))
    p.scatter(4, 9, .2, Z, one); return p


def mince(c, c2, n=34, r=.24, s=.05, z=Z, h=.1):
    def f():
        p = P(); q = random.Random(3); p.ball(0, 0, z, r * .95, c, sc=(1, 1, h / r * .8), n=18)
        for i in range(n): a, t = i * 2.4, math.sqrt((i + .5) / n) * r; p.ball(t * math.cos(a), t * math.sin(a), z + h * (1 - (t / r) ** 2) * .85, s * q.uniform(.75, 1.15), (c, c2)[i % 2], sc=(1.15, .95, .85), rot=(0, 0, i), n=8)
        return p
    return f


def in_bowl(top, pot=PLATE, r=.33, h=.2):
    """A topping heap served in a small bowl, for its button."""
    def f():
        p = P(); bowl(p, r, h, pot, None); q = top(); p.join(q, z=h * .85 - Z); return p
    return f


T = mince(0x8A4A2B, 0xA35C36); reg('t_taco_meat', 'plate')(T); reg('i_taco_meat')(in_bowl(T, 0xE2574C))


@reg('i_bulgogi_beef')
def _():
    p = P(); z = plate(p, .42, 0x3B3F4A)
    for i in range(6): p.box(-.22 + i * .088, .02 * (i % 2), z + .02, .13, .42, .05, (0xC2443A, 0xD25A4A)[i % 2], bev=.02, rot=(0, .45, .06 * (i % 3 - 1))); p.box(-.2 + i * .088, -.05 + .1 * (i % 2), z + .072, .02, .2, .02, 0xFFD9CC, bev=0, rot=(0, .45, .2))
    p.scatter(4, 14, .24, z + .12, lambda x, y, q, i: p.ball(x, y, z + .105, .014, 0xFFF3DC, sc=(1.5, 1, .6), rot=(0, 0, i), n=6)); return p


def strips(c, c2, seeds=None, n=10, s=(.19, .07, .035)):
    def f():
        p = P()
        def one(x, y, q, i):
            z = Z + .07 * (1 - math.hypot(x, y) / .2) + .01 * (i % 3); p.box(x, y, z, s[0], s[1], s[2], (c, c2)[i % 2], bev=.014, rot=(q.uniform(-.25, .25), q.uniform(-.2, .2), q.uniform(0, 3)))
        p.scatter(9, n, .19, Z, one)
        if seeds: p.scatter(2, 14, .18, 0, lambda x, y, q, i: p.ball(x, y, Z + .13 - .2 * math.hypot(x, y), .013, seeds, sc=(1.5, 1, .7), rot=(0, 0, i), n=6))
        return p
    return f


reg('t_bulgogi_beef', 'plate')(strips(0x7A3B24, 0x93492C, 0xFFF3DC))


@reg('i_beef_brisket')
def _():
    p = P(); z = board(p, .74, .5); p.box(-.12, 0, z, .4, .32, .22, 0x4F2A1C, bev=.06, seg=3); p.box(.075, 0, z + .015, .03, .27, .18, 0xB05A48, bev=.01)
    for i in range(2): p.box(.17 + i * .09, -.01, z + .005, .045, .28, .16, 0x5A3222, bev=.015, rot=(0, .7, 0)); p.box(.183 + i * .09, -.01, z + .02, .035, .24, .12, 0xC46A55, bev=.01, rot=(0, .7, 0))
    return p


@reg('t_beef_brisket', 'plate')
def _():
    p = P()
    for i in range(5): x = -.17 + i * .085; p.box(x, 0, Z + .01, .05, .34, .14, 0x5A3222, bev=.02, rot=(0, .85, .05)); p.box(x - .014, 0, Z + .02, .045, .29, .11, 0xC46A55, bev=.012, rot=(0, .85, .05))
    return p


def chop(p, x, y, z, a, s=1.0):
    d = Vector((math.cos(a), math.sin(a))); p.ball(x, y, z + .07 * s, .15 * s, 0xA94F3C, sc=(1.1, .95, .5), rot=(0, 0, a), n=18); p.ball(x, y, z + .1 * s, .1 * s, 0xC96A52, sc=(1.1, .95, .5), rot=(0, 0, a), n=16)
    p.tube([(x + d.x * t * s, y + d.y * t * s, z + (.07 + t * .12) * s) for t in (.1, .25, .42)], .032 * s, 0xFFF3DC, m=10); p.ball(x + d.x * .43 * s, y + d.y * .43 * s, z + .125 * s, .04 * s, 0xFFF3DC, n=10)


@reg('i_lamb')
def _():
    p = P(); chop(p, -.16, .1, 0, .3); chop(p, -.02, -.16, .02, .55); leaf(p, .2, -.22, .03, .07, DKGR, .3); leaf(p, .28, -.16, .03, .06, DKGR, 1.4); return p


@reg('t_lamb', 'plate')
def _():
    p = P(); chop(p, -.12, -.04, Z, .9, .72); chop(p, .06, -.1, Z + .02, .6, .72); chop(p, -.02, .1, Z, 1.5, .62); return p


@reg('i_white_fish')
def _():
    p = P(); p.ball(-.03, 0, .1, .25, 0x8FC1D6, sc=(1.35, .72, .4), n=24); p.ball(-.05, -.04, .085, .22, 0xF2FAFB, sc=(1.3, .7, .38), n=20)
    p.prism(.38, 0, .07, [(-.12, -.03), (.1, -.17), (.06, 0), (.1, .17), (-.12, .03)], .05, 0x6FA9C4, bev=.015); p.prism(.0, .15, .1, [(-.12, 0), (.1, 0), (.12, .1), (-.02, .09)], .03, 0x6FA9C4, bev=.01)
    p.ball(-.24, -.03, .19, .035, WHITE, n=12); p.ball(-.245, -.04, .212, .02, 0x2B2B33, n=10)
    for i in range(4): p.ring(-.06 + i * .08, -.02, .185 - i * .012, .035, .008, 0x6FA9C4, n=12, m=5)
    return p


@reg('t_white_fish', 'plate')
def _():
    p = P()
    for y, a in ((-.09, .1), (.09, -.12)):
        p.box(0, y, Z, .4, .15, .08, 0xFFF7EA, bev=.035, seg=3, rot=(0, 0, a)); p.box(0, y, Z + .062, .36, .12, .025, 0xF0C987, bev=.01, rot=(0, 0, a))
        for i in range(3): p.box(-.1 + i * .1, y, Z + .083, .018, .11, .01, 0xC98A4A, bev=0, rot=(0, 0, a + .4))
    return p


@reg('i_shrimp')
def _():
    p = P(); shrimp(p, -.14, .06, 0, .4, 1.5); shrimp(p, .15, -.06, 0, 2.6, 1.5); return p


@reg('t_shrimp', 'plate')
def _():
    p = P()
    for i, (x, y) in enumerate(((-.14, -.08), (.13, -.1), (0, .12), (.17, .09), (-.17, .1))): shrimp(p, x, y, Z + .02, i * 1.3, .9)
    return p


@reg('i_duck')
def _():
    p = P(); z = plate(p, .5, 0x3B5F7A); p.ball(0, 0, z + .15, .26, 0xB5582A, sc=(1.25, .95, .72), n=26); p.ball(-.05, -.05, z + .28, .1, 0xE08A4A, sc=(1.5, .9, .4), n=14)
    for s in (-1, 1): p.ball(.18, s * .2, z + .13, .11, 0xA34C22, sc=(1.4, .8, .8), rot=(0, 0, -s * .3), n=14); p.tube([(.28, s * .17, z + .14), (.4, s * .13, z + .17)], .025, 0xFFF3DC, m=8); p.ball(.41, s * .125, z + .173, .035, 0xFFF3DC, n=8)
    for i in range(3): leaf(p, -.36 + i * .05, -.2 - i * .06, z + .03, .07, GR, i)
    return p


@reg('t_duck', 'plate')
def _():
    p = P()
    for i in range(6): x = -.2 + i * .08; p.box(x, .01 * (i % 2), Z + .01, .055, .28, .11, 0xE7A58C, bev=.018, rot=(0, .9, .04)); p.box(x + .02, .01 * (i % 2), Z + .05, .028, .285, .115, 0x9A4420, bev=.012, rot=(0, .9, .04))
    return p


def steak(p, x, y, z, a=0, s=1.0, c=0x9A4630, fat=0xFFE6D2):
    o = [(-.24, -.05), (-.19, -.14), (-.02, -.16), (.18, -.13), (.25, -.02), (.2, .11), (.04, .15), (-.1, .11), (-.21, .09)]
    p.prism(x, y, z, [(u * s * 1.1, v * s * 1.14) for u, v in o], .09 * s, fat, bev=.03, rot=(0, 0, a)); p.prism(x, y, z + .02 * s, [(u * s, v * s) for u, v in o], .09 * s, c, bev=.03, rot=(0, 0, a))
    for k in (-.12, 0, .12): p.box(x + k * s * math.cos(a), y + k * s * math.sin(a), z + .103 * s, .026 * s, .2 * s, .014, 0x4A2417, bev=0, rot=(0, 0, a - .5))


@reg('i_steak')
def _(): p = P(); steak(p, 0, 0, 0, .2, 1.3, 0xC2443A); return p


@reg('t_steak', 'plate')
def _():
    p = P()
    for i in range(6): x = -.2 + i * .08; p.box(x, 0, Z + .01, .06, .27 - abs(i - 2.5) * .03, .1, 0x5A2E1E, bev=.018, rot=(0, .75, .1)); p.box(x - .02, 0, Z + .02, .045, .23 - abs(i - 2.5) * .03, .08, 0xD8685C, bev=.01, rot=(0, .75, .1))
    return p


def cubes(c, c2, s=.15, n=8, brown=None):
    def f():
        p = P()
        def one(x, y, q, i):
            a = q.uniform(0, 1.5); z = Z + (.02 if i > 2 else .07); p.box(x, y, z, s, s, s * .8, c, bev=.022, rot=(0, 0, a))
            if brown: p.box(x, y, z + s * .73, s * .94, s * .94, .018, c2, bev=.008, rot=(0, 0, a))
        p.scatter(3, n, .2, Z, one); return p
    return f


reg('t_tofu', 'plate')(cubes(0xF2E9DA, 0xEDC07A, .14, 8, True)); reg('t_paneer', 'plate')(cubes(0xF2E9DA, 0xE39A3C, .14, 8, True))


@reg('i_tofu')
def _():
    p = P(); z = plate(p, .42, 0x5E8F8A); p.box(-.03, .05, z, .4, .3, .19, 0xF2E9DA, bev=.03); p.box(.1, -.2, z, .16, .14, .12, 0xF2E9DA, bev=.022, rot=(0, 0, .4)); p.box(-.12, -.2, z, .15, .14, .12, 0xF2E9DA, bev=.022, rot=(0, 0, -.2))
    p.scatter(3, 6, .1, 0, lambda x, y, q, i: p.cyl(x - .03, y + .05, z + .185, .028, .02, GR, n=10, bev=0)); return p


@reg('i_paneer')
def _():
    p = P(); z = board(p, .72, .54, WOOD2); p.box(-.07, .03, z, .38, .34, .2, 0xF2E9DA, bev=.02)
    for i in range(3): p.box(.2, -.13 + i * .13, z, .12, .11, .11, 0xF2E9DA, bev=.018, rot=(0, 0, .3 * i))
    p.box(-.07, .03, z + .195, .3, .015, .01, 0xE9DDB8, bev=0); p.box(-.07, .03, z + .195, .015, .26, .01, 0xE9DDB8, bev=0); return p


T = pile(lambda p, x, y, z, q, i: p.ball(x, y, z + .05, .085, (0xC98A3C, 0xB5752E)[i % 2], sc=(1, 1, .8), n=14), 8, .2, Z); reg('t_chickpea_mix', 'plate')(T)


@reg('i_chickpea_mix')
def _():
    p = P(); z = bowl(p, .34, .22, 0x5E8F8A, 0xD9B064, .7)
    p.scatter(3, 30, .26, 0, lambda x, y, q, i: (p.ball(x, y, z + .03 + .05 * (1 - math.hypot(x, y) / .3), .05, (0xF0CE8A, 0xE6BC70)[i % 2], n=10), p.ball(x + .03, y - .02, z + .05 + .05 * (1 - math.hypot(x, y) / .3), .02, 0xE6BC70, n=6))); return p


T = mince(0xC9672E, 0xE08A3C, 60, .24, .034, h=.08); reg('t_lentils', 'plate')(T); reg('i_lentils')(in_bowl(T, 0x3F6E9A))


@reg('i_mozzarella')
def _():
    p = P(); p.ball(-.08, .05, .17, .2, 0xF2E9DA, sc=(1, 1, .86), n=26)
    for i in range(2): p.cyl(.15 + i * .05, -.12 - i * .1, .02 + i * .02, .13, .045, 0xF2E9DA, bev=.018, n=22, rot=(.15, .12, 0))
    leaf(p, -.05, .02, .35, .08, DKGR, .4); leaf(p, -.15, .05, .34, .07, DKGR, 2.4); return p


@reg('t_mozzarella', 'plate')
def _():
    p = P()
    for i in range(6): a = i * 1.047; p.cyl(.15 * math.cos(a), .15 * math.sin(a), Z + .01 * (i % 2), .105, .045, 0xF2E9DA, bev=.02, n=18, rot=(.1 * math.sin(a), -.1 * math.cos(a), 0))
    p.cyl(0, 0, Z + .05, .105, .045, 0xF2E9DA, bev=.02, n=18); return p


def rack(p, x, y, z, n, s=1.0, c=0x8E3B22):
    for i in range(n): u = x + (i - (n - 1) / 2) * .115 * s; p.box(u, y, z, .125 * s, .36 * s, .11 * s, (c, 0x9C4528)[i % 2], bev=.04 * s, seg=3); p.tube([(u, y - .16 * s, z + .055 * s), (u, y - .26 * s, z + .055 * s)], .025 * s, 0xFFF3DC, m=8); p.ball(u, y - .265 * s, z + .055 * s, .032 * s, 0xFFF3DC, n=8); p.ball(u - .02 * s, y + .05 * s, z + .11 * s, .035 * s, 0xD0713C, sc=(.8, 2.4, .25), n=8)


@reg('i_ribs')
def _(): p = P(); rack(p, 0, 0, 0, 5, 1.1); return p


@reg('t_ribs', 'plate')
def _(): p = P(); rack(p, 0, .03, Z, 4, .92); return p


@reg('i_longganisa')
def _():
    p = P(); r, c = .1, 0xC2322E
    for i, (x, y) in enumerate(((-.24, .1), (-.02, .13), (.2, .06), (.05, -.12), (-.17, -.13))):
        a = (0, -.1, -.3, 2.9, 3.3)[i]; sausage(p, x, y, 0, a, (0xC2322E, 0xD2453A)[i % 2], .15, .085, None)
        for s in (-1, 1): p.ball(x + s * .155 * math.cos(a), y + s * .155 * math.sin(a), .085, .024, 0xFFF3DC, n=8)
    return p


@reg('t_longganisa', 'plate')
def _():
    p = P()
    for i, (x, y) in enumerate(((-.13, .1), (.12, .11), (-.12, -.08), (.13, -.08))): sausage(p, x, y, Z, .4 - i * .25, 0xB8302A, .13, .065, 0x7A1C1A)
    return p


@reg('i_sausages')
def _():
    p = P()
    for i in range(3): sausage(p, (i - 1) * .03, (i - 1) * .17, 0, .15, (0xC46A3C, 0xB5582E)[i % 2], .48, .08)
    return p


reg('t_sausages', 'plate')(slices(0x9A4426, 0xE59A72, .08, .045, 9, 0xFFD9C0))


# ---- extras ----------------------------------------------------------------------------------------------------------

for k, c, pot, bits, sw in (('tomato_sauce', 0xE0412F, PLATE, GR, 0xF05A45), ('cream', 0xF2E9DA, 0x6FA9D6, None, 0xF7F0E4), ('gochujang', 0xB3201C, 0x3B3F4A, 0xFFF3DC, 0xCC3328), ('miso', 0xC98A45, 0x2F3E63, None, 0xDDA35E),
                            ('thai_curry_paste', 0xD9502A, 0x3E8E46, 0x8E1F16, 0xE86A3C), ('coconut_milk', 0xF2E9DA, 0x7A4A2E, None, 0xF7F0E4), ('peanut_sauce', 0xC98238, 0xE0AE4A, 0xF6DDA8, 0xDB9A50),
                            ('tahini', 0xE9D2A2, 0x5E8F8A, None, 0xF6E6C2), ('sweet_sour', 0xF0622E, 0xFFFDF6, 0xFFD25E, 0xFF8450)):
    reg('i_' + k)(sauce_bowl(c, pot, bits, sw)); reg('t_' + k, 'plate')(drizzle(c, .018, bits))


def sprinkle(cols, n=26, s=.022, r=.24):
    def f():
        p = P(); p.scatter(8, n, r, 0, lambda x, y, q, i: p.box(x, y, Z + .13 - .22 * math.hypot(x, y), s * 1.5, s, s * .7, cols[i % len(cols)], bev=0, rot=(0, 0, q.uniform(0, 3)))); return p
    return f


def powder_bowl(c, pot, c2, h=.12):
    def f():
        p = P(); z = bowl(p, .3, .2, pot, c, .8); p.lathe(0, 0, z - .02, [(.25, 0), (.17, h * .5), (.05, h * .95), (0, h)], c, n=20); p.scatter(3, 16, .2, 0, lambda x, y, q, i: p.ball(x, y, z + h * (1 - math.hypot(x, y) / .25) * .95, .018, c2, n=6)); return p
    return f


reg('i_curry_spices')(powder_bowl(0xE59A1F, 0x8E3B2E, 0xC2551A)); reg('t_curry_spices', 'plate')(sprinkle((0xE59A1F, 0xC2551A, 0xF6B42C), 34))
reg('i_panko')(powder_bowl(0xF1CC86, 0x3FA796, 0xFFE9BF, .1)); reg('t_panko', 'plate')(sprinkle((0xF1CC86, 0xE0A958, 0xFFE3AE), 40, .026))


@reg('i_kimchi')
def _():
    p = P(); z = bowl(p, .34, .2, 0x3B3F4A, 0xC93A24, .8); p.scatter(5, 12, .24, 0, lambda x, y, q, i: p.box(x, y, z + .03 + .06 * (1 - math.hypot(x, y) / .25), .16, .1, .035, (0xE2502F, 0xF6D9A8, 0xD23A24)[i % 3], bev=.014, rot=(q.uniform(-.5, .5), q.uniform(-.5, .5), i))); return p


@reg('t_kimchi', 'side')
def _():
    p = P(); p.scatter(5, 9, .12, 0, lambda x, y, q, i: p.box(x, y, Z + .05 + .05 * (1 - math.hypot(x, y) / .12), .11, .07, .028, (0xE2502F, 0xF6D9A8, 0xD23A24)[i % 3], bev=.01, rot=(q.uniform(-.5, .5), q.uniform(-.5, .5), i))); return p


def veg_sticks(z, R, s):
    def f(p):
        for g, c in enumerate((0xF08A3C, 0x5BA552, 0xFFF3C8)):
            a = g * 2.094 + .5
            for i in range(6): x, y = R * math.cos(a), R * math.sin(a); p.box(x + (i - 2.5) * s * .32 * math.cos(a + 1.2), y + (i - 2.5) * s * .32 * math.sin(a + 1.2), z + .012 * (i % 2) * s * 6, s * 1.6, s * .26, s * .26, c, bev=.006, seg=1, rot=(0, .15 * (i % 3 - 1), a + .2 * (i % 3 - 1)))
    return f


@reg('i_namul')
def _(): p = P(); z = bowl(p, .36, .16, 0xC9A06A, 0xFFF3DC, .8); veg_sticks(z + .02, .15, .14)(p); return p


@reg('t_namul', 'side')
def _(): p = P(); veg_sticks(Z + .06, .07, .1)(p); return p


def bokchoy(p, x, y, z, a, s=1.0):
    for k in (-1, 1, 0):
        q = a + k * .38; d = Vector((math.cos(q), math.sin(q))); p.ball(x + d.x * .1 * s, y + d.y * .1 * s, z + .05 * s, .085 * s, 0xEFF7DC, sc=(1.7, .75, .5), rot=(0, 0, q), n=14); p.ball(x + d.x * .3 * s, y + d.y * .3 * s, z + .07 * s, .13 * s, (0x4E9E45, 0x62B050)[k == 0], sc=(1.25, .85, .35), rot=(0, 0, q), n=16); p.tube([(x + d.x * t * s, y + d.y * t * s, z + (.1 if t < .3 else .118) * s) for t in (.12, .25, .38)], .012 * s, 0xDDF0C0, m=6)


@reg('i_bok_choy')
def _(): p = P(); bokchoy(p, -.2, .08, 0, .2); bokchoy(p, -.1, -.2, .01, .45); return p


@reg('t_bok_choy', 'side')
def _(): p = P(); bokchoy(p, -.12, .04, Z + .05, .1, .55); bokchoy(p, -.1, -.07, Z + .06, .4, .55); return p


def avo(p, x, y, z, a, s=1.0, stone=True, rot=0):
    p.ball(x, y, z + .06 * s, .17 * s, 0x3E6B33, sc=(1.25, .92, .5), rot=(0, 0, a), n=20); p.cyl(x, y, z + .115 * s, .15 * s, .04 * s, 0xB8DB6A, sc=(1.28, .95, 1), rot=(0, 0, a), n=24, bev=.01); p.cyl(x, y, z + .133 * s, .11 * s, .03 * s, 0xE9F2A6, sc=(1.28, .95, 1), rot=(0, 0, a), n=22, bev=.006)
    if stone: p.ball(x + .03 * s * math.cos(a), y + .03 * s * math.sin(a), z + .165 * s, .06 * s, 0x8E5A35, n=14)


@reg('i_avocados')
def _(): p = P(); avo(p, -.12, .1, 0, .5, 1.1); avo(p, .16, -.08, .0, .9, 1.1, False); return p


@reg('t_avocados', 'side')
def _():
    p = P()
    for i in range(5):
        a = -.5 + i * .25; x = -.1 + i * .05; p.tube([(x + .11 * math.sin(t) , -.09 + .18 * (t / 2.2) , Z + .06 + i * .008) for t in (0, .5, 1.1, 1.7, 2.2)], .028, 0xCBE27C, m=8); p.tube([(x + .11 * math.sin(t) + .018, -.09 + .18 * (t / 2.2), Z + .056 + i * .008) for t in (0, .5, 1.1, 1.7, 2.2)], .024, 0x6FA044, m=8)
    return p


@reg('i_corn')
def _():
    p = P(); r = .1
    for row in range(9):
        for i in range(12): a = i * math.pi / 6 + (row % 2) * .26; t = r * (1 - max(0, row - 5) * .09); p.ball(-.2 + row * .062, t * math.cos(a), .12 + t * math.sin(a), .036, (0xFFD23C, 0xFFC42B)[(i + row) % 2], n=7)
    p.tube([(-.22, 0, .12), (.32, 0, .12)], .09, 0xF6B42C, m=12)
    for s in (-1, 1): p.ball(-.2, s * .1, .08, .2, GR, sc=(1.3, .35, .4), rot=(0, 0, s * .28), n=16)
    p.ball(-.22, 0, .05, .2, 0x9AD16E, sc=(1.3, .7, .22), n=14); return p


T = lambda cols, s, n=16, r=.11, sc=(1, 1, .8): pile(lambda p, x, y, z, q, i: p.ball(x, y, z + .06, s, cols[i % len(cols)], sc=sc, rot=(0, 0, i), n=8), n, r, Z)
reg('t_corn', 'side')(T((0xFFD23C, 0xFFC42B), .032, 20)); reg('t_hominy', 'side')(T((0xFFF6DA, 0xF6E4B4), .04, 14))


@reg('i_hominy')
def _(): p = P(); z = bowl(p, .33, .2, 0xB9553F, 0xF6E4B4, .75); p.scatter(3, 26, .25, 0, lambda x, y, q, i: p.ball(x, y, z + .04 + .05 * (1 - math.hypot(x, y) / .25), .055, (0xFFF8E2, 0xF6E4B4)[i % 2], sc=(1.1, .9, .8), rot=(0, 0, i), n=9)); return p


@reg('i_vegetables')
def _():
    p = P(); p.ball(-.17, .08, .15, .16, 0xE2432F, sc=(1, 1, .86), n=22)
    for i in range(5): leaf(p, -.17 + .05 * math.cos(i * 1.257), .08 + .05 * math.sin(i * 1.257), .29, .055, DKGR, i * 1.257, 0)
    p.tube([(.0, -.18, .06), (.12, -.14, .07), (.34, -.06, .06)], .035, 0xF08A3C, m=12, r2=.085)
    for k in range(3): leaf(p, .42, -.03 + (k - 1) * .05, .09, .08, GR, .3 + (k - 1) * .5)
    p.cyl(.13, .17, 0, .045, .14, 0xCBE8A0, n=12)
    for i in range(7): a = i * .9; p.ball(.13 + .075 * math.cos(a) * (i > 0), .17 + .075 * math.sin(a) * (i > 0), .19 + .04 * (i == 0), .07, (0x4E9E45, 0x62B050)[i % 2], n=10)
    return p


@reg('t_vegetables', 'side')
def _():
    p = P()
    for i, c in enumerate((0xE2432F, 0x5BA552, 0xFFC63D, 0xE2432F, 0x5BA552, 0xF08A3C, 0xFFC63D)): a = i * 2.4; r = .035 * i ** .6; p.box(r * 1.1 * math.cos(a), r * 1.1 * math.sin(a), Z + .05 + .008 * i, .085, .06, .035, c, bev=.014, rot=(.2, .15 * (i % 3 - 1), i))
    return p


def bunch(c, c2, flower=None, narrow=.55):
    def f():
        p = P()
        for i in range(7):
            a = 1.1 + (i - 3) * .17; d = Vector((math.cos(a), math.sin(a))); l = .5 - .03 * abs(i - 3); z = .05 + .012 * (i % 3)
            p.tube([(-.1 + d.x * t, -.28 + d.y * t, z) for t in (0, l * .5, l)], .012, 0x7DBE55, m=6)
            for k in range(4):
                t = l * (.45 + k * .18)
                for s in (-1, 1): p.ball(-.1 + d.x * t - d.y * s * .045, -.28 + d.y * t + d.x * s * .045, z + .02, .055, (c, c2)[(i + k) % 2], sc=(1, narrow, .25), rot=(0, 0, a + s * .7), n=9)
            if flower: p.ball(-.1 + d.x * (l + .05), -.28 + d.y * (l + .05), z + .03, .03, flower, n=8)
        p.ring(-.06, -.17, .055, .045, .014, 0xE2574C, rot=(math.pi / 2, 0, .2), n=14, m=6); return p
    return f


reg('i_viet_herbs')(bunch(0x5BB04E, 0x7DCB5E, None, .6)); reg('i_thai_herbs')(bunch(0x3E8E46, 0x57A84C, 0xA25BB5, .45))


def leaves(c, c2, bits=None):
    def f():
        p = P(); p.scatter(8, 12, .21, 0, lambda x, y, q, i: leaf(p, x, y, Z + .13 - .2 * math.hypot(x, y), q.uniform(.045, .065), (c, c2)[i % 2], q.uniform(0, 6), .25))
        if bits: p.scatter(3, 7, .18, 0, lambda x, y, q, i: p.ring(x, y, Z + .14 - .2 * math.hypot(x, y), .022, .009, bits, n=10, m=5))
        return p
    return f


reg('t_viet_herbs', 'plate')(leaves(0x5BB04E, 0x7DCB5E)); reg('t_thai_herbs', 'plate')(leaves(0x3E8E46, 0x57A84C, 0xE2432F))


@reg('i_mango')
def _():
    p = P(); p.ball(-.12, .06, .15, .2, 0xF6A62B, sc=(1.15, .9, .75), rot=(0, 0, .4), n=22); p.ball(-.19, .11, .19, .13, 0xE8603C, sc=(1.1, .9, .75), rot=(0, 0, .4), n=16); p.tube([(-.3, .02, .2), (-.34, .0, .25)], .014, 0x7A4229, m=6); leaf(p, -.38, .06, .26, .08, DKGR, 2.6)
    for i in range(3):
        for j in range(3): p.box(.12 + (i - 1) * .085 + .06, -.13 + (j - 1) * .085, .07 + .03 * (1 - abs(i - 1)) + .03 * (1 - abs(j - 1)), .075, .075, .075, 0xFFB62E, bev=.018)
    p.ball(.18, -.13, .07, .17, 0xF08A2B, sc=(1, 1, .4), n=18); return p


reg('t_mango', 'side')(pile(lambda p, x, y, z, q, i: p.box(x, y, z + .03, .075, .075, .065, (0xFFB62E, 0xFFC84C)[i % 2], bev=.016, rot=(0, 0, i)), 8, .11, Z))


@reg('i_eggs')
def _():
    p = P(); p.ball(-.16, .1, .15, .13, 0xF3C79C, sc=(1, 1, 1.2), n=22); p.ball(.09, .15, .15, .13, 0xFFF3E2, sc=(1, 1, 1.2), n=22)
    egg(p, .05, -.14, 0, .2); return p


@reg('t_eggs', 'side')
def _(): p = P(); egg(p, 0, 0, Z + .07, .135); return p


@reg('i_zaatar_cheese')
def _():
    p = P(); z = plate(p, .38, 0x3F6E9A); p.box(0, .02, z, .36, .28, .15, 0xF2E9DA, bev=.025); p.scatter(4, 30, .15, 0, lambda x, y, q, i: p.box(x, y * .8 + .02, z + .148, .032, .02, .012, (0x5F7A2E, 0x8A9A3E, 0xFFF3DC, 0xA3502C)[i % 4], bev=0, rot=(0, 0, i))); return p


@reg('t_zaatar_cheese', 'plate')
def _():
    p = P(); p.scatter(8, 10, .21, 0, lambda x, y, q, i: p.box(x, y, Z + .1 - .15 * math.hypot(x, y), .06, .05, .045, 0xF2E9DA, bev=.012, rot=(.2, .1, i))); p.scatter(5, 22, .23, 0, lambda x, y, q, i: p.box(x, y, Z + .135 - .18 * math.hypot(x, y), .028, .018, .012, (0x5F7A2E, 0x8A9A3E)[i % 2], bev=0, rot=(0, 0, i))); return p


@reg('i_pepperoni')
def _():
    p = P(); p.tube([(-.3, .12, .11), (.06, .16, .11)], .11, 0xA32B20, m=18); p.cyl(.065, .1605, 0.05, .1, .02, 0xD2503A, rot=(0, math.pi / 2, .1), n=18, bev=0); p.parts[-1].location = (.066, .1605, .11)
    for i in range(3): p.cyl(.02 + i * .12, -.12 - (i % 2) * .05, .01 + i * .012, .115, .025, 0xB8322A, n=20, bev=.008); p.scatter(i, 5, .08, 0, lambda x, y, q, k: p.ball(.02 + i * .12 + x, -.12 - (i % 2) * .05 + y, .037 + i * .012, .013, 0xF08A70, n=6))
    return p


@reg('t_pepperoni', 'side')
def _():
    p = P()
    for i, (x, y) in enumerate(((-.08, -.04), (.07, -.06), (0, .08))): p.cyl(x, y, Z + .06 + i * .008, .078, .024, 0xB8322A, n=18, bev=.008, rot=(.12 * (i - 1), .1, 0)); p.scatter(i, 4, .05, 0, lambda u, v, q, k: p.ball(x + u, y + v, Z + .086 + i * .008, .011, 0xF08A70, n=6))
    return p


def rasher(p, x, y, z, a, l=.5, w=.1):
    for k, c in enumerate((0xC9453A, 0xFFE3D2, 0xC9453A, 0xFFE3D2, 0xB5382E)):
        o = (k - 2) * w * .2
        for i in range(8): t = -.5 + (i + .5) / 8; u, v = t * l, o; p.box(x + u * math.cos(a) - v * math.sin(a), y + u * math.sin(a) + v * math.cos(a), z + .022 * math.sin(i * 1.57), l / 7.2, w * .21, .026, c, bev=0, rot=(0, -.32 * math.cos(i * 1.57), a))


@reg('i_pancetta')
def _():
    p = P()
    for i in range(3): rasher(p, 0, (i - 1) * .19, .03, .12 * (i - 1), .6, .17)
    return p


@reg('t_pancetta', 'side')
def _():
    p = P(); rasher(p, 0, .05, Z + .08, .3, .24, .08); rasher(p, .02, -.05, Z + .09, -.35, .24, .08); return p


@reg('i_green_papaya')
def _():
    p = P(); p.ball(-.1, .1, .14, .18, 0x7DB347, sc=(1.45, .9, .78), rot=(0, 0, .25), n=22); p.ball(.13, -.12, .08, .17, 0x7DB347, sc=(1.35, .9, .5), rot=(0, 0, .25), n=20); p.cyl(.13, -.12, .125, .145, .045, 0xEAF0B4, sc=(1.4, .92, 1), rot=(0, 0, .25), n=22, bev=.01); p.cyl(.13, -.12, .158, .07, .02, 0xC9DB7E, sc=(1.7, .7, 1), rot=(0, 0, .25), n=16, bev=0)
    for i in range(5): p.ball(.05 + i * .04, -.14 + i * .01, .18, .017, 0xF2E9DA, n=7)
    return p


@reg('t_green_papaya', 'side')
def _():
    p = P(); r = random.Random(2)
    for i in range(14): a = r.uniform(0, 3.1); t = .012 * i ** .8; p.box(t * math.cos(i * 2.4) * .8, t * math.sin(i * 2.4) * .8, Z + .06 + .004 * (14 - i), .19, .02, .02, (0xE3F0B2, 0xF3F8D6, 0xF6B45A)[i % 3], bev=0, rot=(0, r.uniform(-.2, .2), a))
    return p


@reg('i_cream_cheese')
def _():
    p = P(); p.box(0, .06, 0, .46, .28, .16, 0xE8EEF6, bev=.025); p.box(-.09, .06, -.004, .29, .29, .168, 0x4F9BE0, bev=.02); p.box(.16, .06, .012, .16, .262, .142, 0xF2E9DA, bev=.02); p.ball(.12, -.2, .05, .1, 0xF2E9DA, sc=(1.5, .8, .5), rot=(0, 0, .3), n=16); p.ball(.17, -.19, .085, .06, WHITE, sc=(1.4, .7, .5), rot=(0, 0, .3), n=12); return p


@reg('t_cream_cheese', 'side')
def _():
    p = P()
    for i, (x, y) in enumerate(((-.07, -.03), (.07, -.04), (0, .07))): p.ball(x, y, Z + .08, .07, 0xF2E9DA, sc=(1.2, .9, .6), rot=(0, 0, i), n=14); p.ball(x + .01, y, Z + .12, .035, WHITE, sc=(1.2, .9, .6), n=10)
    return p


# ---- tastes ----------------------------------------------------------------------------------------------------------

@reg('w_rich')
def _(): p = P(); z = plate(p, .4, 0x8FC1E0); p.box(0, 0, z, .4, .24, .19, 0xFFD94F, bev=.03); p.box(.13, 0, z + .001, .03, .25, .195, 0xF6C12E, bev=.01); return p


@reg('w_fresh')
def _(): p = P(); [p.ball(.17 * math.cos(a), .17 * math.sin(a), .1, .2, c, sc=(1, .58, .22), rot=(0, -.25, a), n=18) for a, c in ((.3, 0x5BB04E), (2.1, 0x7DCB5E), (4.2, 0x4E9E45))]; return p


@reg('w_spicy')
def _(): p = P(); p.tube([(-.24, .1, .1), (-.12, .06, .12), (.04, -.04, .12), (.17, -.17, .1), (.24, -.29, .07)], .105, 0xE23A2B, m=16, r2=.012); p.ball(-.24, .1, .1, .105, 0xE23A2B, n=16); p.ball(-.28, .12, .11, .09, 0x4E9E45, sc=(.7, 1.1, 1.05), rot=(0, 0, -.4), n=14); p.tube([(-.32, .13, .13), (-.4, .2, .2)], .024, 0x4E9E45, m=8); return p


@reg('w_sour')
def _(): p = P(); lemon(p, 0, 0, .1, 0, .28); [p.box(.12 * math.cos(i * 1.047), .12 * math.sin(i * 1.047), .125, .2, .018, .012, 0xFFFBE0, bev=0, rot=(0, 0, i * 1.047)) for i in range(6)]; return p


@reg('w_sweet')
def _(): p = P(); p.lathe(0, 0, 0, [(0, 0), (.17, 0), (.23, .08), (.23, .24), (.16, .3), (0, .3)], 0xF6A62B, n=24); p.cyl(0, 0, .29, .18, .07, 0xFFFDF6, n=22); p.cyl(0, 0, .35, .19, .05, 0xE2574C, n=22); p.ball(-.02, -.21, .15, .08, 0xFFD25E, sc=(1, .4, 1), n=12); return p


@reg('w_savoury')
def _(): p = P(); p.lathe(0, 0, 0, [(0, 0), (.1, 0), (.085, .1), (.1, .2), (0, .2)], 0xFFF3DC, n=18); p.lathe(0, 0, .16, [(0, .02), (.25, 0), (.27, .05), (.22, .15), (.1, .21), (0, .22)], 0xA8643A, n=26); [p.ball(x, y, z, .04, 0xE9C79A, sc=(1, 1, .5), n=10) for x, y, z in ((-.08, -.12, .34), (.1, -.05, .355), (0, .1, .36))]; return p


@reg('w_creamy')
def _(): p = P(); p.lathe(0, 0, 0, [(0, 0), (.16, 0), (.16, .27), (.09, .38), (.09, .47), (0, .47)], 0xFFFFFF, n=22); p.lathe(0, 0, .1, [(.163, 0), (.163, .12)], 0x4F9BE0, n=22); p.cyl(0, 0, .46, .105, .06, 0x4F9BE0, n=18); return p


# ---- cooking tools: the cooking spot is at height .1, radius about .42 -------------------------------------------------

IRON, IRON2 = 0x3B3F4A, 0x555B69


def handle(p, a=-.35, z=.16, c=WOOD2, r=.6):
    d = Vector((math.cos(a), math.sin(a))); p.tube([(d.x * r, d.y * r, z), (d.x * (r + .12), d.y * (r + .12), z + .04)], .035, STEEL2, m=10); p.tube([(d.x * (r + .1), d.y * (r + .1), z + .035), (d.x * (r + .45), d.y * (r + .45), z + .1)], .055, c, m=12); p.ball(d.x * (r + .45), d.y * (r + .45), z + .1, .055, c, n=12)


@reg('k_pan', 'tool')
def _(): p = P(); p.lathe(0, 0, 0, [(0, 0), (.48, 0), (.6, .17), (.565, .17), (.45, .04), (0, .04)], IRON, n=40); p.cyl(0, 0, .03, .445, .02, IRON2, bev=0, n=40); handle(p); return p


@reg('k_wok', 'tool')
def _():
    p = P(); p.lathe(0, 0, 0, [(0, 0), (.2, .01), (.42, .09), (.58, .22), (.64, .32), (.61, .32), (.54, .22), (.38, .11), (.18, .05), (0, .045)], 0x4A4F5C, n=44); handle(p, z=.3, r=.63)
    for s in (0,): p.ring(-.66, .24, .29, .08, .024, STEEL2, rot=(.3, .3, 0), n=16)
    return p


@reg('k_grill', 'tool')
def _():
    p = P(); p.box(0, 0, 0, 1.3, .96, .16, IRON, bev=.05); p.box(0, 0, .12, 1.16, .82, .05, 0x2B2D36, bev=.02); p.scatter(4, 26, .5, 0, lambda x, y, q, i: p.ball(x * 1.05, y * .74, .17, q.uniform(.04, .065), (0xFF7A2B, 0xE24A22, 0x6E2A1C, 0xFFB03C)[i % 4], n=8, glow=i % 4 != 2))
    for i in range(11): p.tube([(-.55 + i * .11, -.41, .235), (-.55 + i * .11, .41, .235)], .02, STEEL, m=8)
    for s in (-1, 1): p.tube([(-.6, s * .41, .235), (.6, s * .41, .235)], .026, STEEL2, m=8); p.tube([(s * .66, -.16, .1), (s * .74, -.16, .13), (s * .74, .16, .13), (s * .66, .16, .1)], .028, WOOD2, m=8)
    return p


@reg('k_basket', 'tool')
def _():
    p = P(); p.box(0, 0, 0, 1.24, .96, .3, STEEL, bev=.05); p.box(0, 0, .22, 1.1, .82, .09, 0xF2B33C, bev=.02)
    p.scatter(4, 26, .5, 0, lambda x, y, q, i: p.ball(x * 1.02, y * .72, .31, q.uniform(.018, .04), 0xFFDE8A, sc=(1, 1, .6), n=8))
    for s in (-1, 1): p.tube([(-.56, s * .42, .33), (.56, s * .42, .33)], .024, STEEL2, m=8); p.tube([(s * .56, -.42, .33), (s * .56, .42, .33)], .024, STEEL2, m=8)
    p.tube([(.56, -.06, .33), (.74, -.06, .42), (.95, -.06, .44)], .03, STEEL2, m=8); p.tube([(.8, -.06, .43), (1.0, -.06, .445)], .05, RED, m=10); return p


@reg('k_tray', 'tool')
def _():
    p = P(); p.box(0, 0, 0, 1.3, .98, .07, STEEL2, bev=.03); p.box(0, 0, .05, 1.16, .84, .03, 0xB4BEC8, bev=.012); p.box(0, 0, .068, 1.04, .74, .02, 0xE6D8BC, bev=0)
    for s in (-1, 1): p.tube([(-.62, s * .47, .08), (.62, s * .47, .08)], .03, STEEL, m=8); p.tube([(s * .63, -.47, .08), (s * .63, .47, .08)], .03, STEEL, m=8)
    for x, a in ((-.42, .3), (.46, -.5)): p.box(x, -.52, .05, .3, .14, .06, 0xE2574C, bev=.028, rot=(0, 0, a * .3))
    return p


@reg('k_pot', 'tool')
def _():
    p = P(); p.lathe(0, 0, 0, [(0, 0), (.5, 0), (.54, .04), (.56, .36), (.59, .38), (.55, .39), (.51, .36), (.5, .3), (0, .3)], 0xD8574A, n=44); p.cyl(0, 0, .28, .505, .03, 0xF3D48A, bev=0, n=40); p.scatter(3, 16, .44, 0, lambda x, y, q, i: p.ball(x, y, .31, q.uniform(.025, .06), 0xFFEDB8, sc=(1, 1, .5), n=10)); p.ring(0, 0, .38, .565, .02, STEEL, n=40)
    for a in (-.35, math.pi - .35): d = Vector((math.cos(a), math.sin(a))); p.ring(d.x * .62, d.y * .62, .27, .09, .03, STEEL, n=18)
    return p


@reg('k_steamer', 'tool')
def _():
    p = P(); p.lathe(0, 0, 0, [(0, 0), (.58, 0), (.6, .02), (.6, .24), (.54, .24), (.54, .12), (0, .12)], 0xE0B27A, n=44)
    for z in (.05, .2): p.ring(0, 0, z, .6, .018, 0xB9824C, n=44, m=6)
    for i in range(9): x = -.44 + i * .11; l = math.sqrt(max(.01, .53 ** 2 - x * x)); p.box(x, 0, .12, .08, l * 1.98, .02, (0xF0CE98, 0xE6BE82)[i % 2], bev=0)
    p.cyl(0, 0, .135, .42, .012, 0xF2E9DA, bev=0, n=32); return p


@reg('k_tap', 'tap')
def _():
    p = P(); p.box(0, .06, .55, .3, .22, .34, BRASS, bev=.07, seg=3); p.cyl(0, .06, .87, .05, .06, STEEL, n=14); p.tube([(0, .06, .9), (0, .02, 1.02), (0, -.03, 1.12)], .05, RED, m=14, r2=.085); p.ball(0, -.033, 1.13, .088, RED, n=16)
    p.tube([(0, -.04, .7), (0, -.2, .7), (0, -.27, .66), (0, -.29, .56), (0, -.29, .42)], .065, 0xE9BE62, m=16); p.cyl(0, -.29, .4, .08, .05, BRASS, n=18); return p


def smooth(pts, s=1.0, k=5):
    """A round curve (Catmull-Rom) through the points of a side profile."""
    q = [pts[0]] + pts + [pts[-1]]; out = []
    for a, b, c, d in zip(q, q[1:], q[2:], q[3:]):
        for i in range(k):
            t = i / k; out.append(tuple(max(0, s * .5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3)) for j in (0, 1)))
    return out + [(pts[-1][0] * s, pts[-1][1] * s)]


# ---- effects ---------------------------------------------------------------------------------------------------------

@reg('fx_flame', 'front')
def _():
    p = P(); prof = lambda s: smooth([(0, 0), (.17, .03), (.27, .2), (.22, .38), (.12, .55), (.03, .74), (0, .8)], s)
    p.lathe(0, 0, 0, prof(1), 0xFF7A1F, n=40, glow=True); p.lathe(0, -.16, .02, prof(.68), 0xFFB52E, n=40, glow=True); p.lathe(0, -.28, .04, prof(.38), 0xFFF0A8, n=36, glow=True); return p


@reg('fx_puff', 'front')
def _(): p = P(); [p.ball(x, 0, z, r, 0xFFFFFF, n=22) for x, z, r in ((0, .3, .24), (-.22, .24, .17), (.22, .23, .18), (.08, .45, .16), (-.12, .42, .14))]; return p


@reg('fx_star', 'front')
def _():
    p = P(); o = [((.34 if i % 2 == 0 else .16) * math.cos(math.pi / 2 + i * math.pi / 5), (.34 if i % 2 == 0 else .16) * math.sin(math.pi / 2 + i * math.pi / 5)) for i in range(10)]
    p.prism(0, 0, .3, o, .14, 0xFFC52E, bev=.05, rot=(math.pi / 2, 0, 0)); return p


@reg('fx_drop', 'front')
def _(): p = P(); p.lathe(0, 0, 0, smooth([(0, 0), (.12, .02), (.18, .14), (.13, .27), (.04, .42), (0, .47)]), 0xFFD25E, n=36); p.ball(-.06, -.13, .16, .035, 0xFFF6D0, n=8); return p


# ---- dishes without a plate, for the pan ------------------------------------------------------------------------------

def bare_dishes():
    """Every food of the dish files again, with the plate, board or bowl left out (the soup itself stays)."""
    out = {}
    drinks = set(open(os.path.join(HERE, 'drinks.txt')).read().split())
    for m in 'abcdefg':
        mod = importlib.import_module('dishes_' + m)
        mod.plate = lambda p, *a, **k: .03
        mod.oval = lambda p, *a, **k: .03
        mod.board = lambda p, *a, **k: .06
        mod.fancy = lambda p, *a, **k: .03

        def bowl_(p, r=.42, h=.3, c=PLATE, fill=None, level=.8, rim=None):
            if fill is not None: p.cyl(0, 0, h * level - .05, r * (.80 + .14 * (level - .52) / .48), .05, fill, bev=.02, n=28)
            return h * level
        mod.bowl = bowl_
        for k, f in mod.MODELS.items():
            if k not in drinks and re.search(r'\b(plate|oval|board|fancy|bowl)\(', inspect.getsource(f)): out['c_' + k] = f   # the others look the same as on the menu
    return out


# ---- camera ----------------------------------------------------------------------------------------------------------

def fixed(res, scale, aim, pitch=58, yaw=28):
    studio(res, (-1, -1, 0), (1, 1, 1), pitch=pitch, yaw=yaw)
    cam = bpy.context.scene.camera; cam.data.ortho_scale = scale; cam.location = Vector(aim) + cam.matrix_world.to_3x3() @ Vector((0, 0, 20))


def draw(name, out):
    f, cam = OUT[name]; clear(); o = f().finish(name); path = os.path.abspath(os.path.join(out, name + '.png'))
    if cam == 'tight': icon(o, path, 160)
    else:
        if name[0] == 'b': fixed(256, 1.16, (0, 0, .1))
        elif cam == 'plate': fixed(256, .83, (0, 0, .12))     # toppings a bit larger than life, their middle on the middle of the base
        elif cam == 'side': fixed(256, .76, (0, 0, .125))      # the game moves these to their own spot on the plate
        elif cam == 'tool': fixed(512, 1.75, (0, 0, .16))
        elif cam == 'front': icon(o, path, 128, pitch=90, yaw=0); return
        elif cam == 'tap': icon(o, path, 192, pitch=84, yaw=20); return
        elif cam == 'dish': icon(o, path, 256); return
        shoot(path)


if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    OUT.update({k: (f, 'dish') for k, f in bare_dishes().items()})
    names = sys.argv[2:]
    if names and names[0].startswith('part='):      # part=0/4: every 4th picture, to run several at once
        a, b = map(int, names[0][5:].split('/')); names = sorted(OUT)[a::b]
    for n in names or sorted(OUT):
        try: draw(n, out)
        except Exception as e: print('FAILED', n, repr(e))
