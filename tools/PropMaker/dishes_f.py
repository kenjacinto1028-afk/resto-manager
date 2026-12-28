"""Dishes of the five cities (steps 9.3 and 9.4)."""
from food_parts import *
from dishes_e import P, sausage, wedge, arc, SCALLION, BASIL, TOMATO, LIME, GOLD
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3000

TEAL, NAVY, LACQUER, SALMON, TUNA, NORI, CHEESE = 0x4FB3BF, 0x33507A, 0x8C2F2A, 0xFF8E5E, 0xD6394A, 0x2F4A3A, 0xFFD35C
FISH, SHRIMP, RED_ONION, BAKED_, SLATE = 0xFFF1DC, 0xFF9A6B, 0xB85C9E, 0xC98545, 0x5C6B75


# ---- Port Sol ----------------------------------------------------------------------------------------------------

def port_fish_tacos():
    p = P(); z = board(p, 1.12, .72, 0xC99A63); rnd = random.Random(3)
    for k, at in enumerate((-.3, .02, .34)):
        q = P()   # one taco along y, then turned so its side shows
        for s in (-1, 1): q.prism(s * .06, 0, .12, arc(0, -.12, .25, 0, math.pi, 10), .028, 0xF6D58B, rot=(math.pi / 2, 0, math.pi / 2), bev=0)
        q.box(0, 0, 0, .1, .4, .1, 0xF0C873, bev=.03)
        for i, y in enumerate((-.13, 0, .13)): q.box(0, y, .1, .1, .12, .14, 0xE9A94B, bev=.03, rot=(.2, 0, rnd.uniform(-.3, .3)))
        for i in range(6): q.box(rnd.uniform(-.05, .05), -.17 + i * .065, .22, .05, .07, .03, (RED_ONION, SCALLION, 0xE8F2C8)[i % 3], bev=0, rot=(.3, .2, i))
        q.tube([(-.03, -.16, .255), (.03, -.06, .275), (-.03, .04, .275), (.03, .14, .255)], .013, 0xFFFDF4, m=5)
        p.join(q, at, .04, z, 1.05)
    wedge(p, -.42, -.24, z, .3); wedge(p, .3, -.28, z, -.4)
    return p


def ceviche():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.24, 0), (.22, .03), (.06, .06), (.06, .14), (.25, .22), (.4, .42), (.37, .42), (.22, .25), (0, .22)], 0xD8F0F7, n=24)
    p.cyl(0, 0, .35, .34, .03, 0xEAF6C9, bev=0, n=24)
    def bit(x, y, r, i): p.box(x, y, .36, .1, .09, .07, (FISH, FISH, SHRIMP, 0xFFFFFF, CHEESE)[i % 5], bev=.02, rot=(.2, .2, r.uniform(0, 3)))
    p.scatter(4, 17, .3, 0, bit)
    for i in range(4): a = i * 1.6; p.ring(.13 * math.cos(a), .13 * math.sin(a), .45, .065, .012, RED_ONION, rot=(.5, .3, a), n=12, m=4)
    for i in range(5): a = i * 1.3 + .5; leaf(p, .18 * math.cos(a), .18 * math.sin(a), .46, .045, 0x4F9D3A, a)
    lemon(p, .3, .02, .44, .4, .1, LIME, 0xE4F5A8, stand=True)
    return p


def paella():
    p = P(); r = .56
    p.lathe(0, 0, 0, [(0, 0), (r * .9, 0), (r, .1), (r * .96, .1), (r * .87, .03), (0, .03)], 0x4B4B52, n=28)
    for s in (-1, 1): p.ring(s * (r + .05), 0, .09, .08, .018, GOLD, n=14, m=5, sc=(.8, 1.2, 1))
    p.cyl(0, 0, .03, r * .92, .05, 0xF6B93B, bev=.01, n=28)
    p.scatter(5, 34, r * .86, 0, lambda x, y, q, i: p.box(x, y, .078, .05, .022, .02, (0xFFD36B, 0xF0A62B)[i % 2], bev=0, rot=(0, 0, q.uniform(0, 3))))
    for i in range(5):
        a = i * 1.257 + .3; x, y = .33 * math.cos(a), .33 * math.sin(a)
        p.tube([(x + .1 * math.cos(a + t), y + .1 * math.sin(a + t), .12) for t in (-1.6, -.8, 0, .8, 1.5)], .042, SHRIMP, m=6, r2=.018)
    for i in range(5):
        a = i * 1.257 + .95; x, y = .3 * math.cos(a), .3 * math.sin(a)
        for s in (-1, 1): p.ball(x + s * .02, y, .115, .08, 0x2F3350, sc=(.42, 1, .5), rot=(0, s * .7, a), n=8)
        p.ball(x, y, .13, .045, 0xFFA13D, sc=(.7, 1.1, .5), rot=(0, 0, a), n=8)
    p.scatter(8, 12, .22, 0, lambda x, y, q, i: p.bead(x, y, .1, .026, 0x6FAE45) if i % 3 else p.box(x, y, .08, .12, .035, .02, TOMATO, bev=0, rot=(0, 0, q.uniform(0, 3))))
    for a in (0, 2.1, 4.2): lemon(p, .43 * math.cos(a), .43 * math.sin(a), .1, a, .085)
    herbs(p, .1, 4, 9, .4, SCALLION)
    return p


def shaved_ice():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.2, 0), (.19, .03), (.05, .06), (.05, .12), (.24, .2), (.32, .34), (.29, .34), (.2, .22), (0, .2)], 0xBFE8F2, n=22)
    p.ball(0, 0, .36, .29, 0xFFFFFF, sc=(1, 1, 1.05), n=20)
    p.ball(-.09, -.06, .4, .25, 0xFF6F7D, sc=(.85, .95, 1.05), n=16)
    p.ball(.12, -.05, .41, .235, 0x59C1E8, sc=(.8, .95, 1.05), n=16)
    p.ball(.03, .1, .43, .235, 0xFFD23F, sc=(.9, .8, 1.02), n=16)
    p.scatter(3, 16, .24, 0, lambda x, y, r, i: p.box(x, y, .36 + .3 * math.sqrt(max(0, 1 - (x * x + y * y) / .085)), .035, .035, .03, 0xFFFFFF, bev=0, rot=(r.random(), r.random(), i)))
    p.ball(0, 0, .7, .055, 0xD6294A, n=10); p.tube([(0, 0, .74), (.03, 0, .8), (.07, .01, .83)], .008, 0x4F7F3A, m=4)
    p.box(.24, .12, .34, .03, .012, .34, 0xE8A33D, bev=.005, rot=(-.2, .35, 0))
    return p


# ---- Kirabashi ---------------------------------------------------------------------------------------------------

def soy(p, x, y, z): dip(p, x, y, z, 0x4A2414, .085, .06, NAVY)
def ginger(p, x, y, z):
    for i in range(4): p.ball(x + .03 * math.cos(i * 1.6), y + .03 * math.sin(i * 1.6), z + .025 + i * .012, .055, 0xFFB7C2, sc=(1.1, .8, .28), rot=(.3, .2, i), n=8)
def wasabi(p, x, y, z): p.ball(x, y, z + .02, .05, 0x9CC95A, sc=(1, 1, .75), n=9)


def geta(p, w=1.05, d=.62, c=0xD9A66B):
    for y in (-d * .28, d * .28): p.box(0, y, 0, w * .86, .07, .07, 0xB98249, bev=0)
    p.box(0, 0, .06, w, d, .055, c, bev=.02)
    return .115


def nigiri():
    p = P(); z = geta(p)
    for i, x in enumerate((-.34, -.115, .11, .335)):
        y = .03
        p.ball(x, y, z + .06, .105, RICE, sc=(.8, 1.55, .72), rot=(0, 0, -.25), n=12)
        p.ball(x, y, z + .125, .115, SALMON, sc=(.86, 1.75, .42), rot=(0, 0, -.25), n=14)
        for k in (-.1, -.03, .04, .11): p.box(x + k * .25, y + k, z + .165 - abs(k) * .12, .15, .013, .012, 0xFFD2B8, bev=0, rot=(0, 0, .35))
    ginger(p, -.4, -.22, z); wasabi(p, -.24, -.23, z); soy(p, .36, -.2, z)
    return p


def tuna_roll():
    p = P(); z = 0
    p.box(0, 0, 0, 1.06, .62, .05, SLATE, bev=.02); z = .05
    for r in range(2):
        for i in range(4):
            x, y = -.34 + i * .2 + r * .06, .13 - r * .23
            p.cyl(x, y, z, .092, .13, NORI, bev=.008, n=16)
            p.cyl(x, y, z + .122, .078, .016, RICE, bev=0, n=14)
            p.box(x, y, z + .128, .058, .058, .018, TUNA, bev=.008, rot=(0, 0, .4 + i))
    ginger(p, .41, .14, z); wasabi(p, .42, -.02, z); soy(p, .4, -.19, z)
    return p


def chirashi():
    p = P(); z = bowl(p, .45, .3, LACQUER, RICE, .8, GOLD)
    p.ball(0, 0, z - .03, .37, RICE, sc=(1, 1, .16), n=20)
    for i in range(4): a = 1.9 + i * .3; p.box(.24 * math.cos(a), .24 * math.sin(a), z + .03, .19, .08, .05, SALMON, bev=.02, rot=(.35, 0, a)); p.box(.24 * math.cos(a), .24 * math.sin(a), z + .078, .16, .012, .012, 0xFFD2B8, bev=0, rot=(.35, 0, a))
    for i in range(4): a = 3.7 + i * .3; p.box(.24 * math.cos(a), .24 * math.sin(a), z + .03, .19, .08, .05, TUNA, bev=.02, rot=(.35, 0, a))
    for i in range(3): p.box(.17 + i * .06, -.18 + i * .05, z + .03, .12, .07, .07, 0xFFD23F, bev=.012, rot=(.2, 0, .7))
    for i in range(4): a = i * .32 - .05; p.cyl(.28 * math.cos(a), .28 * math.sin(a), z + .03, .065, .016, 0x8CC05A, rot=(.4, 0, a), n=12, bev=0); p.cyl(.275 * math.cos(a), .275 * math.sin(a), z + .045, .048, .014, 0xDDF0B4, rot=(.4, 0, a), n=10, bev=0)
    p.scatter(6, 14, .08, 0, lambda x, y, r, i: p.bead(x, y, z + .06 + r.uniform(0, .03), .026, 0xFF7A2E), .06, .26)
    p.ball(0, 0, z + .06, .1, 0xFFFFFF, sc=(1, 1, .5), n=12); wasabi(p, 0, 0, z + .09)
    for s in (-.05, .05): p.box(-.1, .2 + s * 1.3, z + .03, .16, .1, .012, NORI, bev=0, rot=(.9, 0, s * 4))
    p.tube([(.2, .5, .34), (-.55, .3, .34)], .014, 0xB5533A, m=5, r2=.008); p.tube([(.2, .55, .34), (-.55, .36, .34)], .014, 0xB5533A, m=5, r2=.008)
    return p


def yakitori():
    p = P(); oval(p, .58, .36, 0x4F6A8C); z = .03; rnd = random.Random(5)
    for k, y in enumerate((-.15, .0, .15)):
        p.tube([(-.55, y - .04, z + .08), (.5, y + .04, z + .08)], .014, 0xE8C58A, m=5)
        for i in range(5):
            x = -.3 + i * .15; yy = y + x * .08
            if i % 2: p.cyl(x, yy, z + .02, .05, .12, SCALLION, rot=(0, math.pi / 2, .08), n=10, bev=.01); p.ball(x, yy, z + .1, .03, 0xDDF0B4, n=6)
            else: p.box(x, yy, z + .02, .125, .125, .11, (0xB4612B, 0xC4742F)[k % 2], bev=.03, rot=(rnd.uniform(-.2, .2), 0, rnd.uniform(-.2, .2))); p.box(x, yy, z + .125, .09, .03, .012, 0xF0A850, bev=0, rot=(0, 0, .5))
    p.scatter(4, 12, .36, 0, lambda x, y, r, i: p.bead(x, y * .5, z + .155, .012, 0xFFF3D6))
    lemon(p, .4, -.17, z + .02, .4, .08)
    return p


# ---- Alpenhof ----------------------------------------------------------------------------------------------------

def fondue():
    p = P()
    p.cyl(0, 0, 0, .3, .03, 0xA8774E, n=22)
    for i in range(3): a = i * 2.094 + .5; p.tube([(.24 * math.cos(a), .24 * math.sin(a), .02), (.17 * math.cos(a), .17 * math.sin(a), .24)], .018, 0x4B4B52, m=5)
    p.ball(0, 0, .07, .05, 0xF28C28, sc=(1, 1, 1.4), n=8, glow=True)
    p.lathe(0, 0, .22, [(0, 0), (.22, 0), (.33, .1), (.35, .24), (.32, .25), (.3, .19), (0, .19)], 0xC93A3A, n=24)
    p.ring(0, 0, .46, .335, .02, 0xE86A5A, n=24, m=5)
    p.cyl(0, 0, .4, .305, .03, CHEESE, bev=0, n=22)
    p.tube([(.3, 0, .38), (.45, .02, .4), (.58, .03, .42)], .035, 0xC93A3A, m=7)
    for x, y in ((-.12, .1), (.1, .14), (.02, -.13)): p.ball(x, y, .43, .045, 0xFFE48A, sc=(1, 1, .4), n=8)
    for a, c in ((2.4, 0x3E7FB0), (4.0, 0x5F9279)):
        x, y = math.cos(a), math.sin(a)
        p.tube([(.1 * x, .1 * y, .42), (.5 * x, .5 * y, .78)], .012, 0xC9D3D6, m=5); p.tube([(.42 * x, .42 * y, .708), (.56 * x, .56 * y, .834)], .022, c, m=6)
        p.box(.12 * x, .12 * y, .4, .11, .11, .1, 0xE8B870, bev=.02, rot=(.3, .3, a))
    p.tube([(-.2, -.265, .44), (-.215, -.3, .36), (-.2, -.285, .28)], .028, CHEESE, m=6, r2=.018)
    rnd = random.Random(2)
    for i in range(7): a = -1.9 + i * .26; p.box(.47 * math.cos(a), .47 * math.sin(a), 0, .11, .1, .09, (0xE8B870, 0xF6E0B0)[i % 2], bev=.02, rot=(0, 0, rnd.uniform(0, 3)))
    return p


def raclette():
    p = P(); z = plate(p, .54, 0xF3E4CC, 0x8D5A4C); rnd = random.Random(8)
    for i, (x, y) in enumerate(((-.17, .12), (.05, .18), (.2, .03), (-.05, -.03), (-.23, -.08), (.12, -.14))): p.ball(x, y, z + .07, .115, 0xF2D27C, sc=(1.15, .9, .8), rot=(0, 0, i), n=11)
    p.ball(0, .04, z + .13, .27, CHEESE, sc=(1.1, .9, .3), n=18)
    for x, y, s in ((-.27, -.08, .1), (.25, -.04, .11), (.05, -.2, .1), (-.1, .25, .09), (-.12, -.2, .07)): p.ball(x, y, z + .06, s, CHEESE, sc=(1, 1.1, .5), n=10)
    for i in range(6): a = i * 1.05; p.ball(.14 * math.cos(a), .04 + .11 * math.sin(a), z + .2, .035, 0xE8A33D, sc=(1.3, 1, .3), n=7)
    for i in range(3): sausage(p, [(.3 + i * .05, -.3 + i * .07, z + .035), (.38 + i * .05, -.22 + i * .07, z + .04)], .032, 0x6FA04B, m=7)
    for x, y in ((-.36, .16), (-.4, .06), (-.33, .25)): p.ball(x, y, z + .035, .042, 0xFFF6EE, n=9)
    for i in range(3): p.ball(-.3 + i * .085, -.33 + i * .01, z + .035, .1, 0xC4505A, sc=(1, .75, .22), rot=(.4, 0, .3), n=10)
    herbs(p, z + .215, 5, 9, .2, SCALLION, 0, .04)
    return p


def rosti():
    p = P(); z = board(p, .98, .72, 0x9A6A3F); rnd = random.Random(6)
    p.lathe(0, 0, z, [(0, 0), (.36, 0), (.39, .06), (.355, .06), (.34, .025), (0, .025)], 0x4B4B52, n=24); p.box(.47, 0, z + .03, .22, .07, .03, 0x4B4B52, bev=.01)
    p.cyl(0, 0, z + .025, .325, .075, 0xE0A03C, bev=.03, n=22)
    p.scatter(7, 44, .3, 0, lambda x, y, r, i: p.box(x, y, z + .092, .13, .022, .018, (0xF6CF6E, 0xD98C2B, 0xEDB64B)[i % 3], bev=0, rot=(0, r.uniform(-.1, .1), r.uniform(0, 3))))
    egg(p, -.02, .02, z + .108, .17)
    herbs(p, z + .13, 5, 12, .27, SCALLION)
    return p


def alpine_chocolate():
    p = P(); z = mug(p, 0xC93A3A, 0x6B3A22, .26, .36, 0xF3E4CC)
    for i in range(6): a = i * 1.047; p.box(.245 * math.cos(a) * 1.06, .245 * math.sin(a) * 1.06, .2, .05, .05, .05, 0xFFFFFF, bev=0, rot=(0, .78, a))
    p.ball(0, 0, z + .01, .2, 0xFFFDF4, sc=(1, 1, .5), n=16); p.ball(.02, .01, z + .1, .14, 0xFFFDF4, sc=(1, 1, .6), n=14); p.ball(.0, .02, z + .18, .075, 0xFFFDF4, n=10)
    p.scatter(4, 12, .15, 0, lambda x, y, r, i: p.box(x, y, z + .1 + .1 * (1 - math.hypot(x, y) / .16), .05, .016, .016, 0x6B3A22, bev=0, rot=(.3, .3, i)))
    p.tube([(-.1, .1, z), (-.17, .16, z + .32)], .025, 0xB5703A, m=7)
    p.box(.3, -.24, .05, .12, .09, .035, 0x6B3A22, bev=.01, rot=(0, 0, .5)); p.ball(-.29, -.2, .07, .045, 0xFFFFFF, n=8)
    return p


# ---- Bellacosta --------------------------------------------------------------------------------------------------

def orecchiette():
    p = P(); z = bowl(p, .47, .2, 0xF7F0E0, 0xE8D08A, .55, TEAL)
    def ear(x, y, r, i): p.lathe(x, y, z + .02 + .1 * (1 - math.hypot(x, y) / .4) + r.uniform(0, .02), [(0, .0), (.05, .012), (.075, .045), (.066, .048), (.04, .026), (0, .018)], (0xF6D98A, 0xFCE6A6)[i % 2], n=8, rot=(r.uniform(-.7, .7), r.uniform(-.7, .7), 0))
    p.scatter(9, 24, .34, 0, ear)
    def broc(x, y, r, i):
        h = z + .11 + .06 * (1 - math.hypot(x, y) / .35)
        for k in range(3): p.bead(x + .035 * math.cos(k * 2.1), y + .035 * math.sin(k * 2.1), h, .035, 0x4F8F3F)
    p.scatter(3, 6, .27, 0, broc)
    p.scatter(5, 5, .25, 0, lambda x, y, r, i: p.ball(x, y, z + .15, .045, TOMATO, sc=(1, 1, .7), n=8), .03, .02)
    p.scatter(7, 10, .28, 0, lambda x, y, r, i: p.box(x, y, z + .17, .06, .035, .008, 0xFFFBEA, bev=0, rot=(.4, .3, r.uniform(0, 3))))
    return p


def parmigiana():
    p = P(); z = plate(p, .54, 0xF7F0E0, 0x3E7FB0)
    p.ball(0, 0, z, .36, TOMATO, sc=(1.15, .85, .08), n=20)
    for k, (c, h) in enumerate(((0x7A4A82, .05), (TOMATO, .03), (0xFFF6DD, .03), (0x7A4A82, .05), (TOMATO, .03), (0xFFF6DD, .035))):
        zz = z + .015 + sum((.05, .03, .03, .05, .03, .035)[:k])
        p.box(.012 * math.sin(k * 2), 0, zz, .5 - k * .01, .36 - k * .008, h, c, bev=.014, rot=(0, 0, .04 * math.sin(k * 3)))
    t = z + .24
    p.ball(0, 0, t, .2, 0xFFE9A8, sc=(1.15, .8, .16), n=16)
    for x, y, s in ((-.12, .05, .05), (.1, -.04, .06), (.0, .09, .04), (.15, .08, .035)): p.ball(x, y, t + .022, s, 0xD9822E, sc=(1.2, 1, .25), n=8)
    for x, y in ((-.22, -.18), (.2, -.185), (.255, .05)): p.ball(x, y, z + .12, .04, 0xFFE9A8, sc=(1, .5, 2.2), n=8)
    for i in range(3): leaf(p, .06 * math.cos(i * 2.1), .06 * math.sin(i * 2.1), t + .06, .07, BASIL, i * 2.1, .3)
    herbs(p, z + .03, 3, 7, .42, BASIL)
    return p


def caprese():
    p = P(); oval(p, .6, .38, 0xF7F0E0); z = .035
    for i in range(9):
        x = -.4 + i * .1; y = .07 * math.sin(i * .8)
        if i % 2 == 0: p.cyl(x, y, z + .02, .155, .042, 0xE2452F, rot=(-.3, .42, .2), n=16, bev=.012); p.cyl(x + .02, y, z + .043, .125, .02, 0xF47A5C, rot=(-.3, .42, .2), n=14, bev=0)
        else: p.cyl(x, y, z + .02, .15, .05, 0xFFFDF4, rot=(-.3, .42, .2), n=16, bev=.016)
        if i in (1, 3, 5, 7): leaf(p, x + .03, y + .02, z + .115, .075, BASIL, 1.2 + i, .4)
    for x, y in ((-.3, -.23), (-.12, -.26), (.1, -.25), (.3, -.22), (.42, -.12)): p.ball(x, y, z + .005, .035, 0xC9B23A, sc=(1.4, 1, .25), n=8)
    for x, y in ((-.22, -.26), (.0, -.27), (.2, -.25)): p.ball(x, y, z + .008, .022, 0x5A2A22, sc=(1.3, 1, .3), n=7)
    p.scatter(4, 9, .3, 0, lambda x, y, r, i: p.box(x, y * .2, z + .095, .014, .014, .012, 0x4B3A33, bev=0))
    return p


def granita():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.2, 0), (.19, .025), (.045, .05), (.045, .2), (.2, .3), (.26, .56), (.235, .56), (.18, .33), (0, .29)], 0xD8F0F7, n=22)
    p.lathe(0, 0, .3, [(0, 0), (.165, .0), (.232, .25), (0, .25)], 0xFFE27A, n=18)
    p.scatter(6, 30, .2, 0, lambda x, y, r, i: p.box(x, y, .54 + .13 * (1 - math.hypot(x, y) / .21), .07, .06, .05, (0xFFF3B0, 0xFFE27A, 0xFFFBE0)[i % 3], bev=0, rot=(r.random() * 2, r.random() * 2, i)))
    lemon(p, .2, .02, .58, .3, .1, stand=True)
    for i in range(3): leaf(p, -.05 + .04 * math.cos(i * 2.1), -.02 + .04 * math.sin(i * 2.1), .71, .06, 0x5FAE4B, i * 2.1, .35)
    p.tube([(-.06, .08, .5), (-.17, .17, .95)], .01, 0xC9D3D6, m=5); p.ball(-.175, .175, .97, .035, 0xC9D3D6, sc=(1, .4, 1.4), n=8)
    return p


# ---- Rivermouth --------------------------------------------------------------------------------------------------

def breakfast_plate():
    p = P(); z = plate(p, .58, 0xF4F1EA, SLATE)
    egg(p, -.2, .2, z + .005, .16); egg(p, .06, .26, z + .008, .15)
    p.ball(.27, .06, z + .0, .16, 0xE0762E, sc=(1, 1.15, .2), n=14)
    p.scatter(5, 19, .14, 0, lambda x, y, r, i: p.bead(x, y, z + .045, .032, (0xE8914A, 0xD97A34)[i % 2], sc=(1.3, .9, .8), rot=(0, 0, i)), .27, .06)
    for k in range(2):
        y = -.02 - k * .09
        p.tube([(-.42 + i * .07, y + .015 * math.sin(i * 2), z + .045 + .02 * math.sin(i * 1.6)) for i in range(7)], .034, 0xC9483C, m=5); p.tube([(-.42 + i * .07, y + .028 + .015 * math.sin(i * 2), z + .062 + .02 * math.sin(i * 1.6)) for i in range(7)], .014, 0xFFD9C2, m=4)
    sausage(p, [(-.3, -.26, z + .055), (-.16, -.3, z + .055), (-.04, -.28, z + .055)], .055, 0xA85A2C); sausage(p, [(-.2, -.38, z + .055), (-.07, -.41, z + .055), (.05, -.38, z + .055)], .05, 0xB5652F)
    for x, y in ((.13, -.13), (.03, -.13)): p.cyl(x, y, z, .062, .05, 0xE2452F, n=12, bev=.015); p.cyl(x, y, z + .045, .045, .012, 0xF58A6A, n=10, bev=0)
    for x, a in ((.3, .35), (.36, .35)): p.prism(x, -.26, z + .02 + (x - .3) * .8, [(-.17, -.13), (.17, -.13), (0, .17)], .055, 0xE0A860, rot=(0, .12, a), bev=.015); p.prism(x, -.257, z + .072 + (x - .3) * .8, [(-.125, -.1), (.125, -.1), (0, .125)], .012, 0xFBE3B0, rot=(0, .12, a), bev=0)
    return p


def toastie():
    p = P(); z = board(p, .98, .62, 0x9A6A3F)
    def half(x, y, a, zz):
        tri = [(-.27, -.16), (.27, -.16), (0, .2)]
        p.prism(x, y, zz, tri, .07, 0xD9964A, rot=(0, 0, a), bev=.02)
        p.prism(x, y, zz + .062, [(u * 1.05, v * 1.05) for u, v in tri], .05, CHEESE, rot=(0, 0, a), bev=.015)
        p.prism(x, y, zz + .105, tri, .07, 0xD9964A, rot=(0, 0, a), bev=.02)
        for k in (-.08, 0, .08):
            c, s = math.cos(a), math.sin(a); u, v = k, -.05
            p.box(x + u * c - v * s, y + u * s + v * c, zz + .168, .022, .15, .012, 0x8A4F22, bev=0, rot=(0, 0, a + .35))
        for u in (-.15, .02, .16):
            c, s = math.cos(a), math.sin(a); p.ball(x + u * c + .165 * s, y + u * s - .165 * c, zz + .05, .035, CHEESE, sc=(1, .6, 1.9), n=8)
    half(-.2, -.06, 0, z); half(.2, .04, math.pi + .25, z)
    dip(p, .39, -.2, z, TOMATO, .09, .08); leaf(p, -.42, .2, z + .03, .06, BASIL, .5); leaf(p, -.36, .23, z + .03, .05, BASIL, 2)
    return p


def scone():
    p = P(); z = plate(p, .5, 0xF7DDE0, GOLD)
    def one(x, y, zz):
        p.cyl(x, y, zz, .17, .12, 0xE8B56A, r2=.165, bev=.03, n=18); p.cyl(x, y, zz + .11, .172, .025, 0xFFF1CF, bev=0, n=18)
        p.ball(x, y, zz + .14, .15, 0xFFFDF4, sc=(1.05, 1, .3), n=14); p.ball(x, y, zz + .175, .115, 0xD6294A, sc=(1.05, 1, .3), n=12)
    one(-.13, -.06, z)
    lid = (.17, .05)
    p.cyl(*lid, z, .17, .12, 0xE8B56A, bev=.03, n=18); p.ball(lid[0], lid[1], z + .11, .165, 0xD0873A, sc=(1, 1, .32), n=16)
    for i, (x, y) in enumerate(((.12, .08), (.22, .0), (.2, .12))): p.bead(x, y, z + .155, .02, 0x5A3426)
    dip(p, -.2, .25, z, 0xFFFDF4, .1, .08, 0xBFD8E2); dip(p, .05, -.31, z, 0xD6294A, .085, .07, 0xBFD8E2)
    p.ball(.3, -.2, z + .04, .055, 0xE23B4B, sc=(1, 1, 1.15), n=9); leaf(p, .3, -.2, z + .1, .04, BASIL, .4)
    return p


def flat_white():
    p = P(); z = mug(p, 0x5CA8A0, 0xC98F5C, .28, .25, 0x5CA8A0)
    p.cyl(0, 0, z - .002, .225, .012, 0xB5763F, bev=0, n=22)
    for i, (y, s) in enumerate(((-.1, .12), (-.03, .11), (.04, .09), (.1, .065))): p.ball(0, y, z + .008, s, 0xFFF6E6, sc=(1.15, .45, .06), n=12)
    p.ball(0, .155, z + .008, .035, 0xFFF6E6, sc=(1, 1.2, .15), n=8); p.box(0, .02, z + .012, .012, .26, .008, 0xB5763F, bev=0)
    p.tube([(-.32, -.16, .075), (-.1, -.34, .075)], .014, 0xD9E0E2, m=5); p.ball(-.34, -.145, .078, .045, 0xD9E0E2, sc=(1.3, .8, .35), rot=(0, 0, -.7), n=9)
    p.box(.24, -.24, .055, .1, .07, .03, 0xC98545, bev=.012, rot=(0, 0, .5))
    return p


MODELS = {f.__name__: f for f in (
    port_fish_tacos, ceviche, paella, shaved_ice, nigiri, tuna_roll, chirashi, yakitori,
    fondue, raclette, rosti, alpine_chocolate, orecchiette, parmigiana, caprese, granita,
    breakfast_plate, toastie, scone, flat_white)}
