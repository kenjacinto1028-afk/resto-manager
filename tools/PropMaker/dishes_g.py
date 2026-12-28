"""The ten rare dishes of the food trips (step 11.3)."""
from food_parts import *
from dishes_e import P, sausage, wedge, arc, SCALLION, BASIL, TOMATO, LIME, GOLD
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3000

CRUMB, CRUMB_DARK, CHEESE, SAUCE = 0xF0B44C, 0xD98C2B, 0xFFD35C, 0xC9432B


# ---- Port Sol ----------------------------------------------------------------------------------------------------

def coconut_shrimp():
    p = P(); z = plate(p, .55, 0x4FB3BF, 0xF6E0B0); rnd = random.Random(4)
    for i in range(5):
        a = i * .95 + 1.0; x, y = .28 * math.cos(a), .28 * math.sin(a)
        pts = [(x + .12 * math.cos(a + t), y + .12 * math.sin(a + t), z + .06) for t in (-1.2, -.4, .4, 1.2)]
        p.tube(pts, .07, CRUMB, m=7, r2=.045)
        end = pts[-1]; p.prism(end[0], end[1], end[2] - .02, [(0, -.02), (.09, -.06), (.07, 0), (.09, .06), (0, .02)], .025, 0xFF6F4A, rot=(0, 0, a + 2.6), bev=0)
        for k in range(7): p.box(x + rnd.uniform(-.1, .1) * math.cos(a) , y + rnd.uniform(-.09, .09), z + .115, .032, .012, .012, 0xFFF8E8, bev=0, rot=(0, 0, rnd.uniform(0, 3)))
    dip(p, .02, -.02, z, 0xFF7A2E, .14, .1)
    lemon(p, .27, -.27, z + .03, .5, .09, LIME, 0xE4F5A8)
    return p


def jerk_chicken():
    p = P(); z = oval(p, .6, .42, 0xFFD23F); rnd = random.Random(9)
    rice(p, -.2, .05, z, .22, .13, 0xF6E6C0)
    for i in range(12): p.bead(-.2 + rnd.uniform(-.17, .17), .05 + rnd.uniform(-.15, .15), z + .12 + rnd.uniform(-.02, .02), .028, 0x8C2F2A)
    for x, y, a in ((.18, .08, .5), (.22, -.15, -.2)):
        p.ball(x, y, z + .09, .14, 0x9A4A22, sc=(1.35, .85, .68), rot=(0, 0, a), n=12)
        e = (x + .2 * math.cos(a), y + .2 * math.sin(a))
        p.tube([(x + .1 * math.cos(a), y + .1 * math.sin(a), z + .09), (e[0] + .07 * math.cos(a), e[1] + .07 * math.sin(a), z + .09)], .03, 0xFFF3D6, m=6)
        p.ball(e[0] + .08 * math.cos(a), e[1] + .08 * math.sin(a), z + .09, .045, 0xFFF3D6, n=8)
        for k in (-.08, .0, .08): p.box(x + k * math.cos(a), y + k * math.sin(a), z + .178, .03, .17, .018, 0x4A2414, bev=0, rot=(0, 0, a + .3))
    lemon(p, -.04, -.27, z + .03, -.3, .085, LIME, 0xE4F5A8)
    herbs(p, z + .2, 3, 9, .17, SCALLION, .17, -.02)
    return p


# ---- Kirabashi ---------------------------------------------------------------------------------------------------

def omurice():
    p = P(); z = plate(p, .55, 0xF7F0E0, 0x33507A)
    p.ball(0, 0, z + .03, .34, 0xE8803A, sc=(1.3, .9, .4), n=18)      # the red fried rice showing round the edge
    p.ball(0, .0, z + .1, .31, 0xFFD23F, sc=(1.35, .85, .62), n=22)
    top = z + .1 + .31 * .62
    p.tube([(x, .075 * math.sin(x * 22), top - .19 * (x / .4) ** 2 * .62 + .004) for x in (-.29, -.21, -.13, -.05, .03, .11, .19, .27)], .024, SAUCE, m=6)
    for x, y in ((-.36, -.22), (-.28, -.3), (-.4, -.11)): p.bead(x, y, z + .045, .042, 0x4F8F3F)
    leaf(p, .34, -.24, z + .03, .08, 0x4F9D3A, .5); leaf(p, .39, -.17, z + .03, .07, 0x6FAE45, 1.3)
    return p


def chicken_nanban():
    p = P(); z = plate(p, .55, 0x33507A, 0xF7F0E0); rnd = random.Random(11)
    p.scatter(2, 14, .17, 0, lambda x, y, r, i: p.box(x, y, z + .02 + r.uniform(0, .04), .2, .035, .02, (0xA8CF6A, 0x8CC05A, 0xD8EBB0)[i % 3], bev=0, rot=(r.uniform(-.3, .3), 0, r.uniform(0, 3))), -.2, .14)
    for i in range(5):
        x = -.25 + i * .14
        p.box(x, -.08 + i * .045, z + .04, .12, .34, .11, CRUMB, bev=.04, rot=(0, .16, -.28))
        p.box(x + .006, -.08 + i * .045, z + .147, .085, .2, .025, 0x8C3A1E, bev=.01, rot=(0, .16, -.28))
    for x, y in ((-.11, -.02), (.03, .03), (.17, .08)): p.ball(x, y, z + .165, .08, 0xFFF6D8, sc=(1.2, 1.1, .45), n=10)
    p.scatter(5, 12, .2, 0, lambda x, y, r, i: p.bead(x, y * .5, z + .2, .016, (0xFFB52E, 0x4F9D3A)[i % 2]), .03, .03)
    wedge(p, .34, -.25, z, .6)
    return p


# ---- Alpenhof ----------------------------------------------------------------------------------------------------

def schnitzel():
    p = P(); z = plate(p, .57, 0xF3E4CC, 0x3F6B4A); rnd = random.Random(12)
    outline = [(.4 * math.cos(t) * k, .27 * math.sin(t) * k) for t, k in ((i * math.tau / 14, rnd.uniform(.9, 1.12)) for i in range(14))]
    p.prism(-.04, .04, z, outline, .08, CRUMB, bev=.025)
    p.scatter(8, 26, .23, 0, lambda x, y, r, i: p.ball(x, y, z + .082, r.uniform(.025, .045), (CRUMB_DARK, 0xF8C768)[i % 2], sc=(1, 1, .35), n=7), -.04, .04)
    lemon(p, -.08, .06, z + .1, .2, .1)
    for i in range(3): leaf(p, .06 + .05 * i, .02 + .03 * (i % 2), z + .1, .06, 0x4F9D3A, i * 1.3)
    wedge(p, .3, -.27, z, -.5)
    for x, y in ((-.34, -.24), (-.22, -.3), (-.1, -.33)): p.ball(x, y, z + .05, .06, 0xF2D27C, sc=(1.2, 1, .85), n=10)
    return p


def spaetzle():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.36, 0), (.46, .14), (.47, .17), (.42, .17), (.35, .05), (0, .05)], 0xC93A3A, n=28)
    for s in (-1, 1): p.box(s * .52, 0, .12, .14, .16, .045, 0xC93A3A, bev=.015)
    p.cyl(0, 0, .07, .39, .06, 0xF6CF6E, bev=0, n=24)
    def noodle(x, y, r, i):
        h = .15 + .1 * max(0, 1 - math.hypot(x, y) / .38)
        a = r.uniform(0, 3.14)
        p.tube([(x - .06 * math.cos(a), y - .06 * math.sin(a), h - .015), (x, y, h + .02), (x + .05 * math.cos(a + .7), y + .05 * math.sin(a + .7), h - .01)], .024, (0xF6D98A, 0xFCE6A6, CHEESE)[i % 3], m=5, r2=.017)
    p.scatter(7, 46, .33, 0, noodle)
    p.scatter(3, 9, .24, 0, lambda x, y, r, i: p.ring(x, y, .275 + r.uniform(-.01, .02), r.uniform(.035, .06), .012, 0xA8561E, rot=(r.uniform(-.4, .4), r.uniform(-.4, .4), 0), n=10, m=4))
    herbs(p, .295, 9, 10, .22, SCALLION)
    return p


# ---- Bellacosta --------------------------------------------------------------------------------------------------

def gnocchi():
    p = P(); z = bowl(p, .49, .2, 0xF7F0E0, SAUCE, .55, 0x3F6B4A)
    def one(x, y, r, i):
        h = z + .035 + .075 * max(0, 1 - math.hypot(x, y) / .4)
        a = r.uniform(0, 3.14)
        p.ball(x, y, h, .07, (0xF8DE9A, 0xFCE9B5)[i % 2], sc=(1.25, .9, .72), rot=(0, 0, a), n=10)
        for s in (-.025, .025): p.box(x + s * math.cos(a), y + s * math.sin(a), h + .047, .012, .075, .012, 0xE0B860, bev=0, rot=(0, 0, a))
    p.scatter(4, 17, .32, 0, one)
    for x, y, a in ((.0, .02, .4), (.08, -.05, 2.2), (-.07, -.03, 4.0)): leaf(p, x, y, z + .18, .09, BASIL, a)
    p.scatter(6, 16, .3, 0, lambda x, y, r, i: p.box(x, y, z + .14 + r.uniform(0, .02), .026, .018, .008, 0xFFF3D6, bev=0, rot=(0, 0, r.uniform(0, 3))))
    return p


def cacciatore():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.4, 0), (.49, .16), (.5, .19), (.45, .19), (.39, .06), (0, .06)], 0x4B4B52, n=28)
    p.box(.66, 0, .15, .34, .08, .045, 0x4B4B52, bev=.015)
    p.cyl(0, 0, .08, .43, .06, SAUCE, bev=0, n=26)
    for x, y, a in ((-.17, .12, .6), (.16, .1, -.5), (.01, -.17, 1.7)):
        p.ball(x, y, .17, .13, 0xC4742F, sc=(1.35, .9, .7), rot=(0, 0, a), n=12)
        p.tube([(x + .1 * math.cos(a), y + .1 * math.sin(a), .18), (x + .23 * math.cos(a), y + .23 * math.sin(a), .2)], .028, 0xFFF3D6, m=6)
        p.ball(x, y, .235, .07, 0xD98C3A, sc=(1.4, .8, .4), rot=(0, 0, a), n=9)
    for x, y, c in ((.27, -.1, 0x4F8F3F), (-.28, -.07, 0xFFD23F), (.0, .28, 0x4F8F3F), (.21, -.25, 0xFFD23F), (-.2, -.24, 0x4F8F3F)):
        p.tube([(x - .08, y - .03, .15), (x, y + .03, .19), (x + .08, y - .02, .15)], .026, c, m=6)
    for x, y in ((-.02, .03), (-.31, .11), (.31, .07), (.12, -.02), (-.11, -.06)): p.ball(x, y, .165, .04, 0x2F3350, sc=(1.1, .9, .9), n=8)
    herbs(p, .25, 4, 8, .28, BASIL)
    return p


# ---- Rivermouth --------------------------------------------------------------------------------------------------

def fishcakes():
    p = P(); z = oval(p, .6, .43, 0xF7F0E0); rnd = random.Random(13)
    for x, y, h in ((-.25, .08, 0), (.07, .13, 0), (-.08, -.13, 0)):
        p.cyl(x, y, z + h, .17, .11, CRUMB_DARK, bev=.04, n=16)
        p.cyl(x, y, z + h + .098, .135, .022, CRUMB, bev=.008, n=16)
        for i in range(7): p.box(x + rnd.uniform(-.09, .09), y + rnd.uniform(-.09, .09), z + h + .122, .024, .024, .01, (0x6FAE45, 0xFFE08A)[i % 2], bev=0, rot=(0, 0, rnd.uniform(0, 3)))
    dip(p, .33, -.06, z, 0xFFF6C8, .13, .09, 0x33507A)
    for i in range(14): p.ball(.27 + rnd.uniform(-.09, .09), .19 + rnd.uniform(-.07, .06), z + .025 + rnd.uniform(0, .03), .028, 0x7FBF45, n=7)
    wedge(p, .22, -.27, z, -.3)
    return p


def shepherds_pie():
    p = P()
    p.box(0, 0, 0, .92, .66, .2, 0x3E7FB0, bev=.08)
    for s in (-1, 1): p.box(s * .5, 0, .12, .12, .22, .05, 0x3E7FB0, bev=.02)
    p.box(0, 0, .17, .82, .56, .045, 0x8A4A26, bev=.01)
    p.box(0, 0, .19, .76, .5, .07, 0xF6D47A, bev=.03)
    for j in range(5):
        y = -.19 + j * .095
        p.tube([(-.33 + i * .11, y + (.014 if i % 2 else -.014), .262) for i in range(7)], .03, (0xF9DE8C, 0xEDBE55)[j % 2], m=6)
    rnd = random.Random(14)
    for i in range(12): p.ball(rnd.uniform(-.3, .3), rnd.uniform(-.2, .2), .285, rnd.uniform(.022, .04), 0xC9852E, sc=(1.2, 1, .35), n=7)
    leaf(p, .0, .0, .3, .09, 0x4F9D3A, .5); leaf(p, .07, .04, .3, .07, 0x6FAE45, 2.2)
    return p


MODELS = {f.__name__: f for f in (coconut_shrimp, jerk_chicken, omurice, chicken_nanban, schnitzel, spaetzle, gnocchi, cacciatore, fishcakes, shepherds_pie)}
