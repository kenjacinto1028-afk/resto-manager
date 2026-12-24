"""Dishes: Chinese, Korean, Japanese, Thai, Vietnamese, Middle Eastern."""
from food_parts import *
from kit import _segs
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3000

SCALLION, CHILI, PRAWN, PRAWN2, NORI = 0x7DBE55, 0xD93426, 0xFF8A66, 0xFFD2BC, 0x24483A
BLUE, BAMBOO, BAMBOO2, INK, GOLD = 0x3D6FB4, 0xD9AE62, 0xA97B3C, 0x4A4650, 0xF2B632
SAUCE_SOY, PEANUT, CARROT, CUKE = 0x5A2A1A, 0xC98A3E, 0xF5852B, 0xBFE08A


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

def dots(p, seed, n, rad, z, r, c, x=0, y=0):
    p.scatter(seed, n, rad, z, lambda a, b, q, i: p.ball(a, b, z, r, c, n=6), x, y)


def rings(p, z, spots, c=SCALLION, R=.022, r=.01):
    for x, y in spots: p.ring(x, y, z, R, r, c, n=8, m=5)


def chopsticks(p, x, y, z, a=0, c=WOOD2, L=.82):
    ux, uy = math.cos(a), math.sin(a)
    for s in (-.028, .028):
        p.tube([(x - uy * s - ux * L / 2, y + ux * s - uy * L / 2, z), (x - uy * s * .7 + ux * L / 2, y + ux * s * .7 + uy * L / 2, z)], .02, c, m=6, r2=.012)


def prawn(p, x, y, z, a=0, s=.09):
    """A curled prawn lying flat."""
    pts = [(x + s * math.cos(a + t), y + s * math.sin(a + t), z) for t in (0, .7, 1.4, 2.1, 2.8, 3.5)]
    p.tube(pts, s * .48, PRAWN, m=8, r2=s * .22)
    p.ball(*pts[0], s * .46, PRAWN, n=8)
    for i in (1, 3): p.ball(pts[i][0], pts[i][1], z + s * .34, s * .2, PRAWN2, sc=(1, 1, .6), n=6)
    e = pts[-1]
    for d in (-.5, .5): p.ball(e[0] + .035 * math.cos(a + 5 + d), e[1] + .035 * math.sin(a + 5 + d), z, .035, CHILI, sc=(1.3, .6, .4), rot=(0, 0, a + 5 + d), n=8)


def sticks(p, x, y, z, n, c, a, L=.2, t=.028, spread=.06, seed=1):
    """A little bundle of cut strips."""
    r = random.Random(seed)
    for i in range(n):
        o = (i - (n - 1) / 2) * spread / max(1, n - 1) * 2
        p.box(x - math.sin(a) * o, y + math.cos(a) * o, z + r.uniform(0, .012), L, t, t, c, bev=.006, seg=1, rot=(0, 0, a + r.uniform(-.2, .2)))


def wedge(p, x, y, z, a=0, c=0x8CC63F, inner=0xE4F5A8, s=.09):
    """A lime / lemon wedge sitting on its skin."""
    half = [(s * math.cos(math.pi * i / 6), s * math.sin(math.pi * i / 6)) for i in range(7)]
    p.prism(x, y, z, half, .06, c, rot=(0, 0, a), bev=.012)
    p.prism(x - .006 * -math.sin(a), y + .006 * math.cos(a), z + .045, [(u * .76, v * .76) for u, v in half], .022, inner, rot=(0, 0, a), bev=0)


def glass(p, layers, r=.17, r2=.23, rim=0xDCEFF5, z0=0):
    """A clear glass seen as its coloured layers [(height, colour), ...]; returns the top of the drink."""
    p.cyl(0, 0, z0, r * 1.02, .05, rim, r2=r * 1.04, bev=.012, n=20)
    z, H = z0 + .05, sum(h for h, _ in layers)
    for h, c in layers:
        a, b = r + (r2 - r) * (z - z0 - .05) / H, r + (r2 - r) * (z - z0 - .05 + h) / H
        p.cyl(0, 0, z, a, h, c, r2=b, bev=0, n=20)
        z += h
    p.lathe(0, 0, z - .005, [(r2 * .99, 0), (r2 * 1.04, .09), (r2 * .96, .09), (r2 * .93, 0)], rim, n=20)
    return z


def deep_bowl(p, r, h, c, broth, rim=None, band=None):
    z = bowl(p, r, h, c, fill=broth, level=.82, rim=rim)
    if band: p.ring(0, 0, h * .66, r * .915, .016, band, n=28, m=6)
    return z


def nest(p, x, y, z, r, c, c2, t=.018):
    """A swirled heap of thin noodles rising out of the broth."""
    p.ball(x, y, z - .01, r * .85, c2, sc=(1, .9, .35), n=14)
    for i in range(6):
        a0, q = i * 2.3, r * (1 - i * .11)
        h = z + .012 + i * .013
        p.tube([(x + q * math.cos(a0 + j * .55), y + q * .85 * math.sin(a0 + j * .55), h + .012 * math.sin(j * 2.1)) for j in range(8)], t, c, m=4)


def bun(p, x, y, z, r, c, fill):
    p.ball(x, y, z + r * .62, r, c, sc=(1, 1, .82), n=16)
    for i in range(3):
        a = i * 2.094 + x * 5
        p.ball(x + r * .22 * math.cos(a), y + r * .22 * math.sin(a), z + r * 1.37, r * .3, c, sc=(1.1, .7, .7), rot=(0, 0, a), n=8)
    p.ball(x, y, z + r * 1.37, r * .24, fill, sc=(1, 1, .7), n=8)


def dumpling(p, x, y, z, a, s, c, top):
    """A crescent dumpling with a pleated ridge."""
    ca, sa = math.cos(a), math.sin(a)
    p.ball(x, y, z + s * .5, s, c, sc=(1.35, .75, .72), rot=(0, 0, a), n=14)
    for i in range(-2, 3):
        t = i * s * .42
        p.ball(x + ca * t, y + sa * t, z + s * (1.14 - .09 * i * i), s * .25, top, sc=(.7, 1, .9), rot=(0, 0, a + .5), n=8)


def lettuce(p, x, y, z, r=.14, a=0, c=0x8FD05A):
    p.ball(x, y, z, r, c, sc=(1.2, .9, .2), rot=(0, 0, a), n=12)
    for i in range(6):
        t = i * 1.047
        p.ball(x + r * math.cos(t), y + r * .75 * math.sin(t), z + .008, r * .38, c, sc=(1, 1, .45), n=8)


# ---- Chinese -----------------------------------------------------------------------------------------------------

def dumplings():
    p = P(); z = plate(p, .54, rim=BLUE)
    p.ring(0, 0, .058, .41, .008, BLUE, n=28, m=5)
    for x, y, a in ((-.24, .15, .5), (.02, .23, .05), (-.29, -.11, 1.2), (-.04, -.02, .6), (-.1, -.27, .1)):
        dumpling(p, x, y, z, a, .11, 0xFFF0CF, 0xF3D69B)
    dip(p, .24, -.08, z, SAUCE_SOY, .13, .1, BLUE)
    dots(p, 3, 4, .06, z + .09, .014, CHILI, .24, -.08)
    return p


def fried_rice():
    p = P(); z = bowl(p, .48, .22, BLUE, rim=PLATE)
    p.cyl(0, 0, .1, .41, .07, 0xF7D978, bev=0, n=28)
    rice(p, 0, 0, .165, .38, .2, 0xFFDF7A, 9, 3)
    r = random.Random(5)
    def bit(x, y, q, i):
        h = .165 + .2 * math.sqrt(max(0, 1 - (x * x + y * y) / .1444))
        k = i % 4
        if k == 0: p.ball(x, y, h, .032, 0x4FA83E, n=8)
        elif k == 1: p.box(x, y, h - .025, .055, .055, .05, CARROT, bev=.01, seg=1, rot=(0, 0, i))
        elif k == 2: chunk(p, x, y, h - .02, .07, 0xFFF0A0, r, .5)
        else: p.ring(x, y, h + .006, .022, .011, SCALLION, n=8, m=5)
    p.scatter(2, 19, .29, 0, bit)
    prawn(p, -.04, .03, .385, .3, .085)
    return p


def chow_mein():
    p = P(); z = oval(p, .6, .44, 0xE2574C); p.lathe(0, 0, .012, [(0, .022), (.82, .022), (.82, .03), (0, .03)], PLATE, n=28, sc=(.6, .44, 1))
    z = .04
    noodles(p, -.02, 0, z + .03, .33, 0xD99A3D, 7, .021, 3, .12)
    for x, y, a in ((-.2, .1, .5), (.17, -.1, 2.4), (.12, .17, 1.2)):
        p.ball(x, y, z + .17, .095, 0x3F8F3A, sc=(1.4, .6, .28), rot=(0, 0, a), n=10)
        p.ball(x - .1 * math.cos(a), y - .1 * math.sin(a), z + .17, .045, 0xE8F5C8, sc=(1.4, .7, .5), rot=(0, 0, a), n=8)
    sticks(p, -.07, -.12, z + .17, 3, CARROT, .3, .2, seed=2)
    sticks(p, .02, .02, z + .2, 3, CHILI, -.9, .18, seed=3)
    for x, y in ((-.1, .02), (.2, .04), (-.02, .15)): chunk(p, x, y, z + .15, .09, 0x9A5524, random.Random(int(x * 90)), .6)
    chopsticks(p, .03, -.37, .095, .06)
    return p


def spring_rolls():
    p = P(); board(p, 1.05, .72, WOOD2)
    lettuce(p, -.15, .03, .075, .27, .2)
    def roll(x, y, z, a, L=.52):
        ca, sa = math.cos(a), math.sin(a)
        p.cyl(x, y, z + .085 - L / 2, .085, L, 0xEFA83A, bev=.035, rot=(0, math.pi / 2, a), n=14, seg=2)
        for t in (-.12, .08): p.ball(x + ca * t, y + sa * t, z + .085 + .075, .045, 0xD9862A, sc=(.5, 1.5, .35), rot=(0, 0, a), n=8)
    roll(-.17, .15, .09, .12); roll(-.19, -.04, .09, .12); roll(-.18, .055, .235, .3)
    p.cyl(-.04, -.23, .06, .085, .2, 0xEFA83A, r2=.085, bev=.01, rot=(.0, 0, 0), n=14)
    p.cyl(-.04, -.23, .26, .068, .012, 0xF7E7B0, bev=0, n=14)
    for i, c in enumerate((CARROT, SCALLION, BROWN, CARROT, SCALLION)): p.ball(-.04 + .035 * math.cos(i * 1.26), -.23 + .035 * math.sin(i * 1.26), .272, .018, c, n=6)
    dip(p, .33, -.02, .06, 0xE8442E, .15, .12, PLATE)
    return p


def mapo_tofu():
    p = P(); z = deep_bowl(p, .46, .25, PLATE, 0xC8301C, rim=CHILI)
    r = random.Random(7)
    for x, y in ((-.2, .1), (0, .2), (.19, .11), (-.22, -.09), (-.02, .02), (.21, -.09), (.02, -.19)):
        p.box(x, y, z - .04, .13, .13, .12, 0xFFF6E0, bev=.02, seg=1, rot=(r.uniform(-.15, .15), r.uniform(-.15, .15), r.uniform(0, 1.5)))
    for x, y in ((-.09, .1), (.11, .0), (-.11, -.09), (.1, -.13), (-.17, .01), (.11, .17)): chunk(p, x, y, z - .012, .055, 0x6B2A16, r)
    rings(p, z + .085, ((-.2, .1), (0, .2), (-.02, .02), (.21, -.09), (.02, -.19)), 0x5FB84A, .028, .013)
    dots(p, 4, 12, .3, z + .008, .014, 0x3A1C14)
    return p


def peking_duck():
    p = P(); z = oval(p, .68, .45, PLATE);
    DUCK, DUCK2 = 0xA8431A, 0xC8601F
    p.ball(-.14, .03, z + .17, .2, DUCK, sc=(1.45, 1.05, .85), n=20)
    p.ball(-.14, .03, z + .24, .14, DUCK2, sc=(1.5, .9, .85), n=16)
    for s in (-1, 1):
        p.ball(.01, .03 + s * .17, z + .14, .095, DUCK2, sc=(1.4, .8, .9), rot=(0, -.35, 0), n=12)
        p.tube([(.09, .03 + s * .17, z + .17), (.2, .03 + s * .14, z + .24)], .032, DUCK, m=8)
        p.ball(.21, .03 + s * .137, z + .248, .036, 0xF7E2BC, n=8)
    p.tube([(-.35, .03, z + .2), (-.45, .04, z + .24), (-.5, -.04, z + .16), (-.45, -.13, z + .08)], .055, DUCK, m=10, r2=.04)
    p.ball(-.42, -.15, z + .065, .065, DUCK, sc=(1.3, .9, .9), rot=(0, 0, .5), n=12)
    p.ball(-.34, -.11, z + .055, .035, GOLD, sc=(1.6, .8, .6), rot=(0, 0, .5), n=8)
    for i in range(4): p.cyl(.36 + i * .012, .08 - i * .01, z + i * .022, .13, .022, 0xF9E3B4, bev=.006, n=18)
    sticks(p, .35, -.17, z + .018, 5, 0x8CCB55, .15, .22, .032, .1)
    sticks(p, .35, -.17, z + .052, 3, 0xF2F7DC, .25, .2, .022, .05, 4)
    return p


def char_siu_bao():
    p = P(); board(p, .96, .84, WOOD)
    for x, y in ((-.21, .15), (.22, .16), (.0, -.18)):
        p.cyl(x, y, .06, .2, .012, 0xF2E6C8, bev=0, n=20)
        bun(p, x, y, .068, .19, 0xFFF8EA, 0xB82E1E)
    return p


def dim_sum():
    p = P()
    p.cyl(0, 0, 0, .52, .2, BAMBOO, bev=.015, n=28)
    p.lathe(0, 0, .2, [(.52, 0), (.52, .08), (.47, .08), (.47, 0)], BAMBOO, n=28)
    for h in (.03, .25): p.ring(0, 0, h, .522, .022, BAMBOO2, n=28, m=6)
    p.cyl(0, 0, .2, .47, .015, 0xF0D696, bev=0, n=28)
    z = .215
    def siu_mai(x, y):
        p.cyl(x, y, z, .11, .12, 0xFFD25E, r2=.095, bev=.02, n=12)
        p.ball(x, y, z + .125, .08, 0xD98A4A, sc=(1, 1, .5), n=10); p.ball(x, y, z + .17, .033, 0xF5622B, n=8)
    def har_gow(x, y, a, c, t):
        dumpling(p, x, y, z, a, .1, c, t)
    siu_mai(-.24, .14); siu_mai(.02, .27)
    har_gow(.24, .14, -.6, 0xFFE4DA, 0xFFB7A0); har_gow(.25, -.14, .9, 0xFFE4DA, 0xFFB7A0)
    har_gow(-.25, -.13, -.9, 0xAEDC7A, 0x86C25A); har_gow(.01, -.27, .0, 0xAEDC7A, 0x86C25A)
    bun(p, .0, .0, z, .12, 0xFFFAF0, 0xB82E1E)
    return p


def egg_tarts():
    p = P(); p.box(0, 0, 0, 1.0, .86, .05, CHILI, bev=.02); p.box(0, 0, .03, .9, .76, .03, 0xB8281E, bev=.008, seg=1)
    for x, y in ((-.23, .18), (.23, .18), (-.23, -.19), (.23, -.19)):
        p.cyl(x, y, .06, .15, .11, 0xE39A3E, r2=.2, bev=0, n=14)
        for i in range(10): a = (i + .5) * .6283; p.ball(x + .185 * math.cos(a), y + .185 * math.sin(a), .17, .046, 0xF2B95A, sc=(1, 1, .8), n=6)
        p.cyl(x, y, .155, .172, .03, 0xFFD027, bev=.008, n=18)
        p.ball(x - .05, y + .04, .186, .045, 0xFFEB8A, sc=(1.3, .7, .12), rot=(0, 0, .6), n=8)
    return p


def jasmine_tea():
    p = P(); board(p, 1.1, .7, WOOD2)
    x = -.2
    p.lathe(x, 0, .06, [(0, 0), (.15, 0), (.25, .08), (.27, .18), (.22, .29), (.12, .34), (0, .34)], PLATE, n=24)
    p.ring(x, 0, .24, .262, .022, BLUE, n=24, m=6)
    p.lathe(x, 0, .39, [(0, 0), (.13, 0), (.11, .04), (0, .055)], PLATE, n=18); p.ball(x, 0, .47, .04, BLUE, n=10)
    p.tube([(x + .22, 0, .18), (x + .33, 0, .22), (x + .39, 0, .33), (x + .43, 0, .39)], .055, PLATE, m=8, r2=.028)
    p.tube([(x - .22, 0, .33), (x - .34, 0, .34), (x - .38, 0, .25), (x - .33, 0, .16), (x - .22, 0, .14)], .032, BLUE, m=8)
    p.lathe(.32, -.08, .06, [(0, 0), (.09, 0), (.14, .15), (.122, .15), (.11, .12), (0, .12)], PLATE, n=20)
    p.cyl(.32, -.08, .165, .115, .02, 0xD6D65A, bev=0, n=20); p.ring(.32, -.08, .15, .133, .012, BLUE, n=20, m=5)
    for i in range(5): a = i * 1.257; p.ball(.32 + .03 * math.cos(a), -.08 + .03 * math.sin(a), .187, .028, WHITE, sc=(1, .65, .3), rot=(0, 0, a), n=8)
    return p


# ---- Korean ------------------------------------------------------------------------------------------------------

def bibimbap():
    p = P(); p.cyl(0, 0, 0, .54, .06, WOOD, bev=.02, n=28)
    p.lathe(0, 0, .06, [(0, 0), (.33, 0), (.45, .14), (.49, .3), (.42, .3), (.39, .2), (0, .2)], INK, n=28)
    z = .29
    p.cyl(0, 0, .25, .405, .03, RICE, bev=0, n=28)
    cols = (CARROT, 0x3F8F3A, 0xF9F0C4, 0x7A4229, 0xC63A24, 0x9CD05A)
    for i, c in enumerate(cols):
        a0 = i * 1.047
        out = [(0, 0)] + [(.39 * math.cos(a0 + .05 + j * .235), .39 * math.sin(a0 + .05 + j * .235)) for j in range(5)]
        p.prism(0, 0, .275, out, .045, c, bev=.012)
        am = a0 + .52
        for k in (-1, 0, 1):
            p.box(.24 * math.cos(am) - .05 * k * math.sin(am), .24 * math.sin(am) + .05 * k * math.cos(am), .31, .2, .03, .03, c, bev=.008, seg=1, rot=(0, 0, am + .12 * k))
    egg(p, 0, 0, .34, .15)
    p.ball(-.1, -.09, .375, .05, 0xC8301C, sc=(1.2, .9, .45), n=10)
    dots(p, 9, 6, .12, .385, .01, 0x3A2A1A)
    return p


def kimchi_fried_rice():
    p = P(); p.lathe(0, 0, 0, [(0, 0), (.4, 0), (.5, .15), (.46, .15), (.38, .06), (0, .06)], INK, n=28)
    p.ring(0, 0, .15, .48, .022, 0x5C5866, n=28, m=6)
    p.box(.61, 0, .11, .3, .09, .05, INK, bev=.02); p.box(.73, 0, .105, .2, .12, .065, WOOD2, bev=.028)
    p.cyl(0, 0, .06, .4, .06, 0xE8602A, bev=0, n=28)
    rice(p, 0, 0, .11, .37, .15, 0xEE6A2A, 16, 4)
    r = random.Random(2)
    p.scatter(8, 14, .29, 0, lambda x, y, q, i: chunk(p, x, y, .11 + .15 * math.sqrt(max(0, 1 - (x * x + y * y) / .137)) - .02, .065, CHILI if i % 3 else 0xF9B04A, r, .5))
    egg(p, -.02, .02, .25, .2)
    sticks(p, .2, -.16, .235, 4, NORI, -.7, .13, .016, .07)
    rings(p, .24, ((-.24, -.08), (.18, .17), (-.14, .22)), SCALLION)
    return p


def tteokbokki():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.44, 0), (.52, .17), (.47, .17), (.42, .07), (0, .07)], 0x2F6F62, n=28)
    p.ring(0, 0, .17, .495, .025, PLATE, n=28, m=6)
    p.cyl(0, 0, .06, .45, .07, 0xE8321C, bev=0, n=28)
    z = .15
    for x, y, a, dz in ((-.25, .09, .9, 0), (-.04, .2, .1, 0), (.19, .15, -.6, 0), (-.17, -.12, -.3, 0), (.07, -.02, .7, .05), (.24, -.09, 1.4, 0), (.01, -.23, .15, 0), (-.08, .05, -1.1, .06)):
        p.tube([(x - .11 * math.cos(a), y - .11 * math.sin(a), z + dz), (x + .11 * math.cos(a), y + .11 * math.sin(a), z + dz)], .056, 0xFF8A50 if dz == 0 else 0xFFB277, m=10)
    for x, y, a in ((.13, .02, .3), (-.27, -.04, 2.0), (.09, -.15, 4.0)):
        p.prism(x, y, .14, [(-.09, -.06), (.09, -.06), (0, .1)], .03, 0xF4CE86, rot=(.15, .1, a))
    half_egg(p, .17, -.24, .16, .5, .075)
    sticks(p, -.13, .12, .2, 4, 0x6FC24A, .5, .11, .022, .09)
    dots(p, 6, 12, .34, .215, .011, 0xFFF3DC)
    return p


def kimchi_plate():
    p = P(); p.box(0, 0, 0, .86, .7, .07, 0x3F5C74, bev=.03); p.box(0, 0, .05, .74, .58, .03, 0xE8F0F0, bev=.008, seg=1)
    r = random.Random(3)
    def leaf_(x, y, z, a):
        p.ball(x, y, z, .15, 0xD4361F, sc=(1.45, .75, .36), rot=(r.uniform(-.2, .2), r.uniform(-.2, .2), a), n=12)
        p.ball(x - .11 * math.cos(a), y - .11 * math.sin(a), z + .012, .08, 0xFFD9A8, sc=(1.5, .7, .55), rot=(0, 0, a), n=10)
        p.ball(x + .08 * math.cos(a), y + .08 * math.sin(a), z + .032, .08, 0xF0582E, sc=(1.5, .8, .4), rot=(0, 0, a + .3), n=10)
    for x, y, a in ((-.13, .11, .3), (.14, .1, 2.7), (-.12, -.11, -.4), (.15, -.1, 3.5)): leaf_(x, y, .125, a)
    for x, y, a in ((-.05, .03, 1.0), (.09, -.01, -2.3)): leaf_(x, y, .21, a)
    leaf_(0, 0, .29, .2)
    dots(p, 3, 10, .14, .345, .011, 0xFFF3DC)
    for x, y in ((-.04, .02), (.08, -.03)): p.box(x, y, .34, .08, .025, .018, 0x5BA552, bev=0, rot=(0, 0, x * 30))
    return p


def korean_chicken():
    p = P(); z = plate(p, .56, 0xF4EFE6, rim=CHILI)
    p.box(0, 0, z, .66, .66, .012, 0xF2D9A6, bev=0, rot=(0, 0, .78))
    z += .012
    RED_, SHINE = 0xC0261A, 0xE8542A
    r = random.Random(11)
    def piece(x, y, h, s):
        p.ball(x, y, h, s, RED_, sc=(1.15, .95, .78), rot=(r.random(), r.random(), r.uniform(0, 3)), n=10)
        for i in range(3): p.ball(x + r.uniform(-.5, .5) * s, y + r.uniform(-.5, .5) * s, h + s * .42, s * .48, SHINE if i == 0 else RED_, n=7)
        for i in range(3): p.ball(x + r.uniform(-.5, .5) * s, y + r.uniform(-.5, .5) * s, h + s * .83, .013, 0xFFF3DC, n=5)
    for x, y in ((-.18, .16), (.08, .2), (-.24, -.08), (.0, -.02)): piece(x, y, z + .09, .12)
    piece(-.09, .07, z + .22, .11)
    p.ball(.08, -.21, z + .1, .12, RED_, sc=(1.25, 1, .85), rot=(0, 0, .3), n=12)
    p.tube([(.17, -.18, z + .11), (.32, -.13, z + .15)], .033, 0xFFF0D0, m=8)
    for s in (-.025, .025): p.ball(.325 - s * .3, -.128 + s, z + .153, .037, 0xFFF0D0, n=8)
    dots(p, 5, 6, .07, z + .198, .013, 0xFFF3DC, .08, -.21)
    for x, y in ((.3, .14), (.34, .04), (.24, .07)): p.box(x, y, z, .085, .085, .085, 0xFFFDF0, bev=.014, seg=1, rot=(0, 0, x * 9))
    return p


def bulgogi():
    p = P(); p.box(0, 0, 0, 1.08, .8, .07, WOOD, bev=.03)
    p.lathe(0, 0, .07, [(0, 0), (.9, 0), (1, .09), (.9, .09), (.84, .04), (0, .04)], INK, n=28, sc=(.5, .37, 1))
    for s in (-1, 1): p.box(s * .5, 0, .115, .09, .16, .04, INK, bev=.015)
    z = .12
    r = random.Random(4)
    def slice_(x, y, q, i):
        p.ball(x * 1.25, y * .85, z + .02 + (i % 3) * .025, .11, (0x8A3A1C, 0xA9502A, 0x6E2A14)[i % 3], sc=(1.3, .75, .3), rot=(r.uniform(-.35, .35), r.uniform(-.35, .35), r.uniform(0, 3)), n=10)
    p.scatter(3, 17, .28, 0, slice_)
    for x, y, t in ((-.2, .07, .2), (.14, -.06, -.3), (.08, .15, .3), (-.08, -.13, -.2)): p.ring(x, y, z + .11, .065, .014, 0xFFF0CF, rot=(t, t * .5, 0), n=14, m=5)
    for x, y in ((-.05, .03), (.22, .08), (-.25, -.06), (.05, -.14), (-.12, .15), (.25, -.08)): p.box(x, y, z + .12, .1, .028, .022, 0x5FB84A, bev=.006, seg=1, rot=(0, 0, x * 17 + y * 9))
    dots(p, 8, 14, .24, z + .125, .012, 0xFFF3DC)
    return p


def japchae():
    p = P(); z = plate(p, .55, 0x3F5C74, rim=0xF4EFE6)
    G1, G2 = 0x9A6B3A, 0xC79A5E
    p.ball(0, 0, z, .33, G1, sc=(1, 1, .42), n=18)
    r = random.Random(6)
    for i in range(13):
        a = r.uniform(0, 6.28); d = r.uniform(0, .2); b = r.uniform(0, 6.28)
        pts = []
        for j in range(6):
            t = (j - 2.5) * .085
            x, y = d * math.cos(a) + t * math.cos(b) - .045 * math.sin(j * 1.5) * math.sin(b), d * math.sin(a) + t * math.sin(b) + .045 * math.sin(j * 1.5) * math.cos(b)
            q = math.hypot(x, y)
            if q > .37: x, y, q = x * .37 / q, y * .37 / q, .37
            pts.append((x, y, z + .02 + .135 * math.sqrt(max(0, 1 - q * q / .12))))
        p.tube(pts, .012, G1 if i % 2 else G2, m=4)
    for x, y, a, c, s in ((-.15, .11, .7, CARROT, 2), (.14, .12, -.5, 0x3F8F3A, 3), (.15, -.11, .9, CHILI, 4), (-.14, -.1, -.4, 0xFFD25E, 5), (.0, .0, .2, CARROT, 6), (-.02, .2, -.2, CHILI, 7), (.03, -.21, .3, 0x3F8F3A, 8)):
        sticks(p, x, y, z + .175 - (x * x + y * y) * .9, 3, c, a, .13, .022, .04, s)
    for x, y in ((-.07, .06), (.09, -.01), (-.04, -.09)): p.ball(x, y, z + .165, .055, 0x4A2A1A, sc=(1.2, .9, .4), rot=(0, 0, x * 20), n=10)
    dots(p, 2, 12, .26, z + .165, .011, 0xFFF3DC)
    return p


def korean_bbq():
    p = P()
    x = -.14
    p.cyl(x, 0, 0, .42, .2, CHILI, r2=.45, bev=.03, n=28); p.box(x, -.435, .07, .16, .04, .06, INK, bev=.012)
    p.ring(x, 0, .21, .41, .04, STEEL, n=28, m=8)
    p.lathe(x, 0, .2, [(0, 0), (.38, 0), (.3, .05), (.16, .08), (0, .09)], INK, n=28)
    for i in range(-2, 3):
        d = i * .12; L = math.sqrt(.36 ** 2 - d * d)
        p.tube([(x - L, d, .24), (x - L * .5, d, .285), (x, d, .305), (x + L * .5, d, .285), (x + L, d, .24)], .011, STEEL2, m=5)
    for a, b, h, rz in ((-.16, .1, .31, .4), (.13, .13, .305, -.5), (-.12, -.13, .31, -.2), (.14, -.1, .305, .9)):
        p.box(x + a, b, h, .2, .11, .035, 0xD9604A, bev=.016, seg=1, rot=(0, 0, rz))
        for s in (-.04, .045): p.box(x + a + s * math.cos(rz), b + s * math.sin(rz), h + .025, .026, .114, .016, 0x7A3418, bev=0, rot=(0, 0, rz))
    p.ball(x, 0, .325, .06, 0xFFF0CF, sc=(1, 1, .45), n=10)
    p.cyl(.48, .1, 0, .22, .04, PLATE, bev=.012, n=20)
    lettuce(p, .48, .14, .055, .14, .4); lettuce(p, .49, .07, .09, .13, 1.6, 0x6FB84A); lettuce(p, .47, .11, .125, .11, -.6)
    dip(p, .45, -.27, 0, 0xB8321C, .12, .09, INK)
    return p


def bingsu():
    p = P(); z = bowl(p, .42, .24, 0x5FB6D9, fill=0xF2FAFF, level=.9, rim=PLATE)
    SNOW = 0xF4FBFF
    p.lathe(0, 0, .2, [(.37, 0), (.34, .1), (.26, .22), (.18, .34), (.09, .43), (0, .46)], SNOW, n=18)
    r = random.Random(3)
    for i in range(11):
        a, t = i * 2.4, (i + 1) / 13
        q = .34 * (1 - t) + .05
        p.ball(q * math.cos(a), q * math.sin(a), .22 + .43 * t, .065, SNOW, sc=(1, 1, .7), n=8)
    for i in range(5):
        a = i * 1.256 + .3
        x, y = .3 * math.cos(a), .3 * math.sin(a)
        p.lathe(x, y, .27, [(0, 0), (.05, .02), (.078, .09), (.06, .125), (0, .135)], 0xE8283A, n=10, rot=(.3 * math.sin(a), -.3 * math.cos(a), 0))
        for d in (-1, 1): p.ball(x * .97 + d * .025 * math.cos(a + 1.57), y * .97 + d * .025 * math.sin(a + 1.57), .395, .03, LEAF, sc=(1.2, .7, .35), rot=(0, 0, a + d), n=6)
        b = a + .63
        p.box(.3 * math.cos(b), .3 * math.sin(b), .28, .095, .095, .095, 0xFFB52E, bev=.02, seg=1, rot=(.2, .2, b))
    p.ball(0, 0, .66, .11, 0x8E2A2A, sc=(1, 1, .6), n=12)
    dots(p, 2, 8, .09, .715, .025, 0x7A2222)
    p.ball(0, 0, .755, .065, 0xFFD25E, n=10)
    return p


def barley_tea():
    p = P(); p.cyl(0, 0, 0, .42, .05, WOOD3, bev=.015, n=24); p.ring(0, 0, .05, .34, .012, WOOD2, n=24, m=5)
    z = glass(p, [(.18, 0xA8561A), (.18, 0xC06C1E), (.14, 0xD48426)], .2, .26, z0=.05)
    ice(p, z + .03, ((.08, -.07), (-.08, .06), (.06, .1)), .12)
    for k, (x, y, lean) in enumerate(((.34, -.12, .12), (.4, .04, .2))):
        top = (x + lean, y, .62 + k * .07)
        p.tube([(x, y, .045), (x + lean * .3, y, .34), top], .017, 0xD9A83C, m=5)
        for i in range(8):
            s = 1 if i % 2 else -1
            p.ball(top[0] + s * .04, top[1], top[2] - .02 + i * .034, .035, 0xF2C24A, sc=(.8, .7, 1.5), rot=(0, s * .45, 0), n=8)
        p.tube([(top[0], y, top[2] + .22), (top[0] + .05, y, top[2] + .4)], .006, 0xD9A83C, m=4)
    return p


# ---- Japanese ----------------------------------------------------------------------------------------------------

def shoyu_ramen():
    p = P(); z = deep_bowl(p, .5, .34, PLATE, 0xA65E1E, rim=CHILI, band=CHILI)
    nest(p, -.11, -.1, z, .24, 0xFFDC7A, 0xE8B24A)
    for x, y in ((-.2, .17), (-.05, .24)):
        p.cyl(x, y, z, .13, .04, 0xB5653A, bev=.012, n=16); p.ring(x, y, z + .04, .065, .014, 0xF5D3A8, n=14, m=5); p.ball(x + .02, y, z + .04, .028, 0xF5D3A8, sc=(1, 1, .4), n=8)
    half_egg(p, .2, -.1, z + .02, .7, .1)
    p.box(.23, .29, z - .08, .27, .03, .36, NORI, bev=.008, seg=1, rot=(-.22, 0, -.5))
    p.cyl(.03, -.24, z + .002, .085, .03, PLATE, bev=.008, n=14)
    p.tube([(.03 + .008 * t * math.cos(t), -.24 + .008 * t * math.sin(t), z + .035) for t in [i * .6 for i in range(13)]], .01, 0xFF6F8E, m=4)
    rings(p, z + .02, ((.08, .06), (.13, .11), (.04, .12), (.13, .03), (-.02, .05)), 0x5FB84A, .027, .012)
    return p


def miso_ramen():
    p = P(); z = deep_bowl(p, .5, .34, INK, 0xE0561A, rim=CHILI, band=0xFFF3DC)
    nest(p, -.11, -.18, z, .21, 0xFFD25E, 0xE8A030)
    r = random.Random(3)
    p.scatter(5, 18, .15, 0, lambda x, y, q, i: p.ball(x, y, z + .025 + .09 * max(0, 1 - ((x + .18) ** 2 + (y - .1) ** 2) / .023), .038, 0xFFD21E, sc=(1, .85, .8), n=8), -.18, .1)
    p.box(-.18, .1, z + .13, .1, .1, .05, 0xFFF0A0, bev=.015, seg=1, rot=(.1, .1, .5))
    for i in range(10):
        a = i * .7
        p.tube([(.14 + .07 * math.cos(a), .13 + .06 * math.sin(a), z + .02), (.14 + .05 * math.cos(a + 2), .13 + .05 * math.sin(a + 2), z + .08), (.14 + .08 * math.cos(a + 3), .13 + .07 * math.sin(a + 3), z + .06 + .004 * i)], .014, 0xF9F4D8, m=4)
    p.ball(.2, -.12, z + .02, .11, 0xC8201A, sc=(1.1, .9, .5), n=12)
    for x, y, a in ((.19, -.13, .4), (.23, -.09, 2.0)): p.tube([(x, y, z + .06), (x + .07 * math.cos(a), y + .07 * math.sin(a), z + .11)], .02, 0xFF3A22, m=6, r2=.006)
    rings(p, z + .02, ((0, -.04), (.04, .02), (-.05, .02), (.37, .05)), SCALLION, .027, .012)
    chopsticks(p, -.02, .37, .368, -.04, WOOD3, 1.02)
    return p


def karaage():
    p = P(); p.box(0, 0, 0, .96, .76, .07, 0x3F5C74, bev=.03)
    p.box(-.02, 0, .07, .76, .62, .012, PLATE, bev=0, rot=(0, 0, .12))
    r = random.Random(9)
    def lump(x, y, z, s):
        p.ball(x, y, z, s, 0xC9761F, sc=(1.1, 1, .85), rot=(0, 0, r.uniform(0, 3)), n=10)
        for i in range(7):
            a, b = i * 2.4, r.uniform(.15, 1.25)
            p.ball(x + s * .85 * math.sin(b) * math.cos(a), y + s * .85 * math.sin(b) * math.sin(a), z + s * .7 * math.cos(b), s * r.uniform(.32, .46), (0xD98A28, 0xE8A23A, 0xB86418)[i % 3], n=6)
    for x, y in ((-.22, .15), (.02, .19), (-.25, -.09), (-.01, -.06)): lump(x, y, .17, .12)
    lump(-.12, .04, .31, .11)
    lettuce(p, .24, .17, .095, .11, .3)
    wedge(p, .27, -.02, .08, 1.9, 0xFFD21E, 0xFFF3A0, .14)
    p.ball(.24, -.2, .115, .08, 0xFFF0B8, sc=(1, 1, .6), n=12); p.ball(.24, -.2, .165, .04, 0xFFF6D0, n=8)
    return p


def gyoza():
    p = P(); p.box(0, 0, 0, 1.12, .66, .06, INK, bev=.025);
    out = [(.47 * math.copysign(abs(math.cos(t)) ** .35, math.cos(t)) * (1 + .035 * math.sin(9 * t)), .23 * math.copysign(abs(math.sin(t)) ** .5, math.sin(t)) * (1 + .08 * math.sin(13 * t))) for t in [i * .1963 for i in range(32)]]
    p.prism(0, .02, .06, out, .022, 0xE89A2E, bev=.006)
    for i in range(5):
        x = -.34 + i * .17
        p.ball(x, .02, .14, .12, 0xFFF0CF, sc=(.72, 1.5, .8), rot=(0, 0, -.12), n=14)
        p.ball(x, .03, .105, .123, 0xE09028, sc=(.73, 1.5, .42), rot=(0, 0, -.12), n=12)
        for j in range(-2, 3): p.ball(x + j * .012, .02 + j * .062, .235 - .009 * j * j, .03, 0xF5D593, sc=(1.3, .8, 1), rot=(0, 0, .5), n=8)
    dip(p, .39, -.24, .06, SAUCE_SOY, .09, .08, PLATE)
    rings(p, .085, ((-.3, -.24), (-.22, -.27), (-.14, -.23)), SCALLION, .025, .012)
    return p


def mochi():
    p = P(); p.box(0, 0, .04, 1.14, .5, .07, WOOD2, bev=.025)
    for x in (-.4, .4): p.box(x, 0, 0, .1, .42, .045, WOOD2, bev=.012)
    for x, c, hi in ((-.35, 0xFF9DB4, 0xFFCBD8), (0, 0xFFF8EC, 0xFFFFFF), (.35, 0x9CCB5A, 0xC4E590)):
        p.cyl(x, 0, .11, .175, .012, 0xF2E6C8, bev=0, n=18)
        p.lathe(x, 0, .12, [(0, 0), (.13, 0), (.165, .05), (.155, .13), (.105, .2), (0, .23)], c, n=20)
        p.ball(x - .05, -.06, .31, .04, hi, sc=(1.4, .8, .4), rot=(.4, -.2, .5), n=8)
    return p


def green_tea():
    p = P(); p.cyl(0, 0, 0, .36, .045, BAMBOO, bev=.012, n=24); p.ring(0, 0, .045, .28, .012, BAMBOO2, n=24, m=5)
    z = glass(p, [(.22, 0x6FA82C), (.22, 0x86C236), (.16, 0xA8DC4E)], .18, .24, z0=.045)
    ice(p, z + .04, ((.07, -.08), (-.09, .02), (.02, .09)), .12)
    straw(p, 0x1F7A4A, .06, .03, z - .15, .5)
    leaf(p, .29, -.16, .06, .11, 0x3F8F3A, .5); leaf(p, .25, -.22, .075, .09, 0x6FB84A, -.6)
    return p


# ---- Thai --------------------------------------------------------------------------------------------------------

def pad_thai():
    p = P(); z = plate(p, .56, 0x3FA796, rim=GOLD)
    p.ball(-.06, .03, z, .3, 0xE8842A, sc=(1, 1, .42), n=16)
    r = random.Random(8)
    for i in range(14):
        a = r.uniform(0, 6.28); d = r.uniform(0, .18); b = r.uniform(0, 6.28)
        pts = []
        for j in range(6):
            t = (j - 2.5) * .08
            x, y = d * math.cos(a) + t * math.cos(b) - .04 * math.sin(j * 1.6) * math.sin(b), d * math.sin(a) + t * math.sin(b) + .04 * math.sin(j * 1.6) * math.cos(b)
            q = math.hypot(x, y)
            if q > .34: x, y, q = x * .34 / q, y * .34 / q, .34
            pts.append((-.06 + x, .03 + y, z + .02 + .125 * math.sqrt(max(0, 1 - q * q / .1))))
        p.tube(pts, .016, (0xF2A03C, 0xF7BC5A, 0xE07A22)[i % 3], m=4)
    prawn(p, -.15, .06, z + .18, .5, .085); prawn(p, .05, .1, z + .17, 2.8, .085)
    for x, y, a in ((-.05, -.09, .4), (-.2, -.1, -.8)): sticks(p, x, y, z + .14, 3, 0x4FA83E, a, .17, .018, .04, 3)
    wedge(p, .34, -.13, z, 1.2, s=.13)
    p.ball(.32, .16, z, .1, 0xD9A05A, sc=(1, 1, .6), n=10); dots(p, 4, 10, .08, z + .055, .025, 0xE8B874, .32, .16)
    sticks(p, .1, -.31, z + .02, 4, 0xFFF8E0, .3, .17, .022, .07)
    return p


def green_curry():
    p = P(); z = deep_bowl(p, .46, .28, 0x2F7A6A, 0xB4D66A, rim=GOLD)
    for x, y in ((-.17, .12), (.04, .22), (.18, -.02), (-.08, -.17)):
        p.ball(x, y, z, .08, 0x6E9E3A, sc=(1, 1, .8), n=12); p.ball(x, y, z + .055, .033, 0xF2F5C0, sc=(1, 1, .4), n=8)
    r = random.Random(2)
    for x, y in ((-.02, .04), (-.22, -.06), (.17, .15), (.12, -.17)): chunk(p, x, y, z - .02, .1, 0xFFF0CF, r)
    for x, y, a in ((.0, -.04, .5), (.07, -.01, 2.4), (.02, .04, 4.4), (-.14, -.02, 1.6)): leaf(p, x, y, z + .06, .08, 0x2F7A32, a)
    for x, y, a in ((-.06, .1, .3), (.08, .08, 1.8), (.0, -.12, -.4)):
        p.ball(x, y, z + .045, .055, CHILI, sc=(1.6, .5, .4), rot=(0, 0, a), n=8)
    for x, y in ((.27, .06), (-.25, .07), (.0, -.27)): p.ball(x, y, z, .06, 0xF4FBDC, sc=(1.4, .7, .12), rot=(0, 0, x * 8), n=10)
    return p


def tom_yum():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.26, 0), (.2, .1), (.3, .14), (0, .14)], STEEL, n=24)
    p.lathe(0, 0, .12, [(0, 0), (.3, 0), (.45, .1), (.5, .23), (.45, .23), (.42, .14), (0, .14)], STEEL, n=28)
    p.ring(0, 0, .35, .478, .028, STEEL2, n=28, m=6)
    for s in (-1, 1): p.ring(s * .52, 0, .3, .07, .022, STEEL2, n=12, m=6)
    p.cyl(0, 0, .26, .44, .06, 0xF0541C, bev=0, n=28)
    z = .32
    prawn(p, -.16, .1, z + .03, .2, .13); prawn(p, .18, -.07, z + .03, 3.4, .13)
    for x, y, a in ((.14, .2, .4), (-.19, -.16, -.6), (.01, -.02, 1.2)):
        p.ball(x, y, z, .085, 0xF4E4C4, sc=(1, 1, .5), n=12); p.ball(x, y, z + .03, .05, 0xC79A6A, sc=(1.3, .5, .5), rot=(0, 0, a), n=8)
    for x, y, a in ((.02, -.24, .25), (.04, .26, -.35)):
        p.tube([(x - .18 * math.cos(a), y - .18 * math.sin(a), z + .025), (x + .18 * math.cos(a), y + .18 * math.sin(a), z + .045)], .032, 0xD8E88A, m=8, r2=.022)
    wedge(p, .29, .12, z - .01, 2.0)
    for x, y, a in ((-.02, .11, .5), (-.04, -.12, 2.6), (.3, -.2, 1.0)): leaf(p, x, y, z + .03, .07, 0x3F8F3A, a)
    for x, y in ((-.3, -.02), (.08, .1), (-.09, .22), (.1, -.13)): p.ring(x, y, z + .012, .028, .012, 0xB81E14, n=8, m=5)
    return p


def massaman():
    p = P(); board(p, 1.08, .94, WOOD3)
    p.lathe(0, 0, .06, [(0, 0), (.3, 0), (.42, .08), (.47, .2), (.43, .27), (.39, .27), (.4, .2), (0, .12)], 0xB9553F, n=28)
    p.ring(0, 0, .33, .41, .035, 0x8E3F2E, n=28, m=6)
    for s in (-1, 1): p.box(s * .47, 0, .23, .11, .18, .06, 0x8E3F2E, bev=.025)
    p.cyl(0, 0, .25, .39, .05, 0xA85A18, bev=0, n=28)
    z = .31
    r = random.Random(5)
    for x, y in ((-.18, .1), (.13, .16), (.17, -.12), (-.14, -.17)): p.box(x, y, z - .05, .15, .13, .12, 0xFFD25E, bev=.04, rot=(r.uniform(-.2, .2), r.uniform(-.2, .2), r.uniform(0, 3)))
    for x, y in ((.0, .03), (-.04, .21), (.01, -.2), (-.24, -.04)): chunk(p, x, y, z - .04, .11, 0x6B2E14, r, .8)
    for x, y in ((-.08, -.04), (.11, .02), (.05, .11), (.21, .04), (-.11, .12), (.08, -.06), (-.18, -.05)): p.ball(x, y, z + .025, .033, 0xF2C98A, sc=(1.4, .9, .8), rot=(0, 0, x * 20), n=8)
    p.tube([(-.04, -.11, z + .06), (.2, -.03, z + .085)], .026, 0x7A3A18, m=8)
    leaf(p, -.02, .11, z + .06, .1, 0x4A7A32, .9)
    p.tube([(-.18, .02, z + .005), (-.1, .06, z + .015), (.0, .0, z + .02), (.09, -.04, z + .01)], .012, 0xFFF3DC, m=5)
    return p


def satay():
    p = P(); p.box(0, 0, 0, 1.18, .82, .055, BAMBOO, bev=.02)
    p.ball(-.14, 0, .058, .4, 0x3F8F3A, sc=(1.1, .92, .03), n=20)
    r = random.Random(4)
    for i in range(4):
        y = .25 - i * .165; x = -.18
        p.tube([(x - .34, y - .02, .11), (x + .42, y + .02, .11)], .016, WOOD3, m=6)
        for j in range(4):
            c = 0xD98A28 if j % 2 else 0xC0701C
            p.box(x - .12 + j * .115, y + (j - 1) * .005, .075, .12, .11, .085, c, bev=.032, seg=2 if i == 3 else 1, rot=(r.uniform(-.2, .2), r.uniform(-.15, .15), r.uniform(-.2, .2)))
            p.box(x - .12 + j * .115, y, .158, .022, .08, .012, 0x6B3410, bev=0, rot=(0, 0, r.uniform(-.3, .3)))
    dip(p, .4, -.17, .055, 0xC98A3E, .16, .13, PLATE)
    dots(p, 2, 9, .09, .15, .018, 0x8E5A22, .4, -.17)
    for i, (x, y) in enumerate(((.36, .23), (.43, .17), (.46, .08))):
        p.cyl(x, y, .055 + i * .03, .09, .028, 0x3F8F3A, bev=.006, n=14); p.cyl(x, y, .072 + i * .03, .072, .016, CUKE, bev=0, n=14)
    return p


def som_tam():
    p = P(); z = plate(p, .56, 0x2F6F3E)
    p.ring(0, 0, .072, .44, .008, 0x6FB84A, n=28, m=5)
    r = random.Random(12)
    p.ball(0, 0, z, .28, 0xD4E896, sc=(1, 1, .35), n=14)
    for i in range(52):
        a = r.uniform(0, 6.28); d = .28 * math.sqrt(r.random()); b = r.uniform(0, 6.28)
        x, y = d * math.cos(a), d * math.sin(a); h = z + .04 + .14 * (1 - d / .3) * r.uniform(.6, 1.1)
        dx, dy = .12 * math.cos(b), .12 * math.sin(b)
        p.tube([(x - dx, y - dy, h - .02), (x + .25 * dy, y - .25 * dx, h + .03), (x + dx, y + dy, h - .02)], .012, (0xE4F2A8, 0xC4E078, 0xF2F8D0, 0xFF9C3A)[i % 4], m=3)
    for x, y, a in ((-.2, .15, .4), (.24, .06, 2.2), (-.1, -.22, 4.0), (.07, .08, 1.0)):
        h = z + .13 if abs(x) < .1 else z + .1
        p.ball(x, y, h, .09, 0xE8352A, sc=(1.2, .85, .7), rot=(0, 0, a), n=12); p.ball(x, y, h + .045, .045, 0xFF8A6A, sc=(1.3, .8, .4), rot=(0, 0, a), n=8)
    for x, y, a in ((.16, -.18, .7), (-.26, -.04, 1.7), (.1, .24, .1)):
        p.tube([(x - .1 * math.cos(a), y - .1 * math.sin(a), z + .09), (x + .1 * math.cos(a), y + .1 * math.sin(a), z + .11)], .025, 0x2F7A32, m=7)
    for x, y in ((-.05, .02), (.13, -.04), (-.12, .1), (.02, -.1), (-.02, .17)): p.ball(x, y, z + .2 - .2 * (x * x + y * y), .032, 0xD9A05A, sc=(1.2, 1, .8), n=8)
    wedge(p, .36, -.2, z - .01, .9)
    p.tube([(-.09, -.08, z + .19), (.02, -.03, z + .215), (.11, -.03, z + .18)], .022, CHILI, m=7, r2=.006)
    return p


def mango_sticky_rice():
    p = P(); z = oval(p, .62, .46, 0xF4EFE6);
    lettuce(p, -.24, 0, z + .012, .22, .1, 0x3F8F3A)
    rice(p, -.23, 0, z + .03, .22, .21, 0xFFFDF4, 18, 6)
    p.tube([(-.36, -.06, z + .19), (-.3, .05, z + .235), (-.22, -.04, z + .25), (-.14, .04, z + .235), (-.09, -.04, z + .19)], .018, 0xF7E9B8, m=6)
    dots(p, 3, 14, .14, z + .235, .012, 0x3A2A1A, -.23, 0)
    for i in range(5):
        x = .06 + i * .098
        half = [(.24 * math.cos(math.pi * j / 8 - math.pi / 2) * .62, .24 * math.sin(math.pi * j / 8 - math.pi / 2)) for j in range(9)]
        p.prism(x, 0, z + .03, half, .1, 0xFFB81E if i % 2 else 0xFFC93A, bev=.03, rot=(0, -.34, 0))
    leaf(p, -.23, .02, z + .27, .08, 0x3FA03A, .4); leaf(p, -.2, -.03, z + .265, .07, 0x5FC04A, -.9)
    return p


def thai_iced_tea():
    p = P()
    z = glass(p, [(.26, 0xE0601A), (.16, 0xF5822A), (.08, 0xF9AE62), (.11, 0xFFF0D4)], .18, .25, z0=0)
    p.ball(0, 0, z, .21, 0xFFF0D4, sc=(1, 1, .28), n=16)
    for a in (.3, 2.4, 4.5): p.ball(.07 * math.cos(a), .07 * math.sin(a), z + .045, .06, 0xF9C68A, sc=(1.3, .7, .3), rot=(0, 0, a + 1.3), n=8)
    straw(p, 0x2F9A6A, .06, .02, z - .12, .48)
    return p


# ---- Vietnamese ---------------------------------------------------------------------------------------------------

def pho():
    p = P(); z = deep_bowl(p, .54, .26, 0xF4F8FA, 0xE8B850, rim=BLUE, band=BLUE)
    for i in range(6): p.tube([(-.36 + j * .075, -.2 + i * .048 + .026 * math.sin(j * 1.7 + i), z + .01) for j in range(8)], .019, 0xFFFDF0, m=5)
    for x, y, a in ((-.2, .2, .3), (-.04, .22, -.2), (-.26, .07, .9), (-.1, .09, .2)):
        p.ball(x, y, z + .025, .105, 0xD9787A, sc=(1.2, .8, .2), rot=(0, 0, a), n=12); p.ball(x, y, z + .042, .06, 0xB85A58, sc=(1.3, .7, .18), rot=(0, 0, a), n=10)
    for x, y, a in ((.23, .14, .5), (.3, .08, -.6), (.19, .07, 2.6), (.27, .2, 1.8), (.17, .17, 3.8)): leaf(p, x, y, z + .06, .09, 0x3F8F3A, a)
    wedge(p, .24, -.17, z - .005, .6, s=.12)
    for x, y in ((.0, .02), (.08, -.06), (-.04, -.1), (.1, .08)): p.ring(x, y, z + .03, .033, .014, CHILI, n=10, m=5)
    rings(p, z + .03, ((-.2, -.08), (-.12, -.02), (.04, -.18)), SCALLION)
    chopsticks(p, .0, -.42, .288, .03, WOOD2, 1.1)
    return p


def banh_mi():
    p = P(); BREAD, CRUMB = 0xD9902F, 0xFFE9B8
    p.box(0, .02, 0, 1.2, .56, .025, 0xF4EFE6, bev=.006, seg=1)
    def loaf(y, z, rx, c, sc, tilt=0):
        p.ball(0, y, z, .6, c, sc=(rx, sc[0], sc[1]), rot=(tilt, 0, 0), n=22)
    loaf(0, .115, 1, BREAD, (.34, .16))
    p.ball(0, 0, .19, .55, CRUMB, sc=(1, .3, .06), n=18)
    loaf(.08, .285, .98, BREAD, (.25, .17), -.35)
    for x in (-.28, -.05, .18, .38): p.ball(x, .085, .381 - x * x * .12, .07, CRUMB, sc=(.4, 1.5, .25), rot=(-.35, 0, -.6), n=8)
    for i in range(6):
        x = -.38 + i * .15
        p.cyl(x, -.13, .2, .08, .026, CUKE, bev=.006, rot=(.45, 0, 0), n=12)
        p.ball(x + .07, -.1, .2, .075, 0x8A3A1C, sc=(1.1, .9, .35), rot=(0, 0, i), n=8)
    for i in range(14):
        x = -.43 + i * .065
        p.box(x, -.15 + .03 * math.sin(i * 2), .23 + .012 * (i % 3), .12, .022, .022, CARROT if i % 2 else 0xFFFDF0, bev=0, rot=(0, .15 * math.sin(i), .5 * math.sin(i * 1.7)))
    for x in (-.34, -.18, .03, .2, .36):
        for d in (-.03, .025): p.ball(x + d, -.155 - abs(d) * .4, .265 + d * .3, .04, 0x3FA03A, sc=(1, 1, .6), n=7)
    for x in (-.25, .1, .29): p.ring(x, -.18, .245, .033, .012, CHILI, rot=(.6, 0, 0), n=10, m=5)
    return p


def summer_rolls():
    p = P(); z = oval(p, .6, .46, 0x5FA8A0)
    SKIN = 0xEEF4E6
    for i, x in enumerate((-.34, -.12, .1)):
        p.tube([(x, -.25, z + .1), (x + .01, .25, z + .1)], .098, SKIN, m=14)
        for y in (-.25, .25):
            p.ball(x + .005, y, z + .1, .098, SKIN, sc=(1, .55, 1), n=14)
        for k, yy in enumerate((-.14, 0, .14)):
            p.ball(x + .004, yy, z + .181, .065, 0xFF8466, sc=(1.15, .85, .34), rot=(0, 0, .5), n=10)
            p.ball(x + .006, yy - .012, z + .197, .03, 0xFFC0A8, sc=(1.5, .5, .4), rot=(0, 0, .5), n=8)
        for s in (-1, 1): p.tube([(x + s * .075, -.24, z + .155), (x + s * .075 + .006, .24, z + .155)], .022, 0x6FBF48, m=6)
        p.ball(x, -.29, z + .13, .05, 0x5BB040, sc=(1.3, .6, .9), n=8)
    dip(p, .38, -.02, z, 0xB86A24, .14, .12, PLATE)
    dots(p, 2, 8, .08, z + .095, .019, 0xF2C98A, .38, -.02)
    return p


def bun_cha():
    p = P(); board(p, 1.2, .86, BAMBOO)
    p.lathe(-.3, .08, .06, [(0, 0), (.14, 0), (.25, .07), (.27, .08), (.23, .08), (0, .05)], BLUE, n=24)
    nest(p, -.3, .08, .16, .18, 0xFFFDF4, 0xF2EAD8, .014)
    q = P(); z = bowl(q, .29, .2, PLATE, fill=0xC8761E, level=.82, rim=BLUE)
    r = random.Random(3)
    for x, y in ((-.11, .07), (.09, .09), (-.02, -.11)):
        q.ball(x, y, z + .012, .09, 0x6B2E14, sc=(1.1, 1, .45), n=10)
        q.box(x, y, z + .04, .1, .024, .014, 0x3A1C0C, bev=0, rot=(0, 0, .6))
    for x, y in ((.13, -.06), (.03, .0), (-.14, -.06)): q.cyl(x, y, z - .005, .045, .022, CARROT, bev=.005, n=8)
    p.join(q, .2, -.07, .06)
    for i in range(11):
        a = i * 2.4; d = .12 * math.sqrt(i / 11)
        leaf(p, -.02 + d * math.cos(a), .28 + d * math.sin(a) * .8, .08 + (1 - d / .12) * .07, .085, (0x3F8F3A, 0x6FBF48, 0x8FD05A)[i % 3], a)
    chopsticks(p, -.22, -.31, .08, .05)
    return p


def banh_xeo():
    p = P(); z = plate(p, .58, 0x3F8F5A, rim=PLATE)
    Y1, Y2 = 0xFFC21E, 0xE89A14
    half = [(.43 * math.cos(math.pi * i / 16), .4 * math.sin(math.pi * i / 16)) for i in range(17)]
    p.prism(0, -.12, z, half, .035, Y2, bev=.008)
    for i in range(9):
        x = -.34 + i * .085
        p.tube([(x, -.15, z + .055), (x + .04 * math.sin(i), -.06, z + .075 + .01 * (i % 2)), (x + .07 * math.sin(i * 2), .02, z + .06)], .013, 0xFFFBE0, m=5)
    prawn(p, -.17, -.09, z + .085, 3.5, .075); prawn(p, .18, -.08, z + .085, 3.9, .075)
    for x in (-.04, .06, .3): p.box(x, -.11, z + .075, .1, .03, .025, 0x5FB84A, bev=.006, seg=1, rot=(0, 0, x * 8))
    p.prism(0, -.04, z + .11, half, .045, Y1, bev=.014, rot=(.2, 0, 0))
    for x, y, s in ((-.2, .08, .08), (.11, .17, .07), (.22, .03, .055), (-.04, .04, .05), (-.03, .24, .045)):
        p.ball(x, y - .02, z + .134 + (y - .02 + .04) * .2, s, Y2, sc=(1.3, 1, .1), rot=(.2, 0, x * 9), n=10)
    lettuce(p, -.19, -.31, z + .02, .12, .3); lettuce(p, .08, -.35, z + .025, .11, -.5, 0x6FB84A)
    for x, y, a in ((.3, -.27, .5), (.33, -.23, 2.4)): leaf(p, x, y, z + .04, .09, 0x2F7A32, a)
    return p


def che():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.22, 0), (.2, .03), (.05, .06), (.045, .17), (.1, .2), (0, .2)], 0xDCEFF5, n=20)
    z = .2
    for h, a, b, c in ((.1, .1, .19, 0x8E2A36), (.1, .19, .23, 0x6FBF48), (.09, .23, .255, 0xFFF3DC), (.1, .255, .27, 0xFFC21E), (.08, .27, .28, 0xC8407A)):
        p.cyl(0, 0, z, a, h, c, r2=b, bev=0, n=20); z += h
    p.lathe(0, 0, z - .005, [(.275, 0), (.295, .075), (.275, .075), (.265, 0)], 0xDCEFF5, n=20)
    r = random.Random(5)
    p.ball(0, 0, z, .2, 0xF4FBFF, sc=(1, 1, .55), n=14)
    for i, c in enumerate((0x3FBF5A, 0xE8283A, 0xFFB81E, 0x3FBF5A, 0xE8283A, 0xFFF8E0)):
        a = i * 1.047
        p.box(.15 * math.cos(a), .15 * math.sin(a), z + .035, .085, .085, .085, c, bev=.02, seg=1, rot=(r.uniform(-.3, .3), r.uniform(-.3, .3), a))
    p.ball(0, 0, z + .14, .065, 0x8E2A36, sc=(1, 1, .8), n=10)
    leaf(p, .04, .02, z + .19, .07, 0x3FA03A, .5)
    p.tube([(.12, .08, z + .05), (.3, .17, z + .34)], .02, STEEL, m=6); p.ball(.31, .176, z + .355, .04, STEEL, sc=(1, 1, 1.3), n=8)
    return p


def viet_coffee():
    p = P(); p.lathe(0, 0, 0, [(0, 0), (.26, 0), (.36, .045), (.34, .055), (.24, .025), (0, .025)], PLATE, n=24)
    z = glass(p, [(.11, 0xFFEFC8), (.04, 0xC98A52), (.19, 0x4A2414)], .17, .2, z0=.025)
    z += .085
    p.cyl(0, 0, z - .005, .27, .035, STEEL, bev=.01, n=24)
    p.cyl(0, 0, z + .03, .16, .2, STEEL, r2=.17, bev=.012, n=20)
    for h in (.07, .19): p.ring(0, 0, z + h, .168, .009, STEEL2, n=20, m=5)
    p.cyl(0, 0, z + .23, .19, .035, STEEL, bev=.012, n=20); p.cyl(0, 0, z + .26, .04, .05, STEEL2, bev=.01, n=10); p.ball(0, 0, z + .325, .04, STEEL2, n=8)
    p.tube([(.31, -.2, .02), (.44, .1, .02)], .02, STEEL, m=6); p.ball(.3, -.22, .03, .055, STEEL, sc=(.8, 1.3, .4), rot=(0, 0, -.4), n=8)
    return p


# ---- Middle Eastern -----------------------------------------------------------------------------------------------

def shawarma():
    p = P(); PITA = 0xF2D08A
    p.cyl(0, 0, 0, .34, .04, STEEL, bev=.012, n=24)
    p.lathe(0, 0, .03, [(0, 0), (.13, 0), (.22, .5), (.2, .5), (0, .42)], 0xF4EFE6, n=18)
    for h, rr in ((.12, .153), (.2, .167), (.28, .182)): p.ring(0, 0, h, rr, .015, CHILI, n=20, m=5)
    p.lathe(0, 0, .45, [(0, 0), (.19, 0), (.22, .24), (.19, .25), (0, .18)], PITA, n=18)
    for x, y, z, a in ((-.09, .04, .69, .3), (.02, .1, .72, 1.4), (.07, -.04, .7, 2.3), (-.03, -.08, .68, .8), (0, .01, .75, 1.9)):
        p.box(x, y, z, .15, .075, .06, 0x8A3A1C, bev=.022, seg=1, rot=(.3 * math.sin(a), .3 * math.cos(a), a))
    for x, y, z in ((-.13, -.07, .69), (.12, .07, .71)): p.ball(x, y, z, .07, 0xE8352A, sc=(1, 1, .7), n=10)
    for x, y, z, a in ((-.12, .11, .72, 2.4), (.12, -.09, .7, -.6), (.02, -.15, .69, -1.5)): lettuce(p, x, y, z, .07, a)
    p.tube([(-.12, -.02, .75), (-.04, .04, .8), (.02, -.04, .81), (.09, .02, .77)], .017, 0xFFF6DF, m=6)
    p.ball(.05, .05, .79, .045, 0xC8407A, sc=(1.3, .7, .6), n=8)
    return p


def falafel_wrap():
    p = P(); z = plate(p, .55, 0xD9623A, rim=PLATE)
    PITA, TOAST = 0xF5D79A, 0xD99A4A
    for x0, y0, rz in ((-.17, .08, .35), (.2, -.08, -.25)):
        q = P()
        half = [(.25 * math.cos(math.pi + math.pi * i / 12), .34 * math.sin(math.pi + math.pi * i / 12) + .34) for i in range(13)]
        for y in (-.085, .085): q.prism(0, y + .02, -.02, half, .04, PITA, bev=.012, rot=(math.pi / 2, 0, 0))
        q.box(0, 0, 0, .3, .16, .12, PITA, bev=.05)
        for x, y, h in ((-.12, 0, .34), (.09, .01, .36), (-.01, -.02, .29)):
            q.ball(x, y, h, .095, 0x9A6A1E, n=10); q.ball(x, y, h + .07, .045, 0x6E9E3A, sc=(1, 1, .5), n=8)
        for x, y in ((-.18, -.04), (.17, -.03), (.0, .05)): q.ball(x, y, .35, .075, 0x8FD05A, sc=(1.2, .9, .4), rot=(0, 0, x * 9))
        for x, y in ((.18, .02), (-.08, .055)): q.ball(x, y, .36, .055, 0xE8352A, n=8)
        q.tube([(-.16, -.05, .39), (-.08, -.02, .45), (.0, -.06, .39), (.08, -.02, .46), (.15, -.05, .41)], .014, 0xFFF6DF, m=5)
        for x, h in ((-.09, .1), (.08, .17)): q.ball(x, -.105, h, .03, TOAST, sc=(1.3, .2, 1), n=8)
        p.join(q, x0, y0, z + .02, rz)
    return p


def hummus():
    p = P(); HUM, HUM2 = 0xE8C078, 0xF6DCA0
    z = bowl(p, .46, .18, 0x2F6FA8, rim=PLATE)
    p.ring(0, 0, .11, .412, .016, PLATE, n=28, m=5)
    p.cyl(0, 0, .09, .4, .08, HUM, bev=0, n=28)
    z = .17
    p.cyl(0, 0, z - .01, .32, .016, 0xD9A81E, bev=0, n=24)
    p.tube([(math.cos(t) * (.04 + .0245 * t), math.sin(t) * (.04 + .0245 * t), z + .012) for t in [i * .4 for i in range(31)]], .042, HUM2, m=6)
    p.ball(0, 0, z + .01, .075, 0xD9A81E, sc=(1, 1, .3), n=12)
    for x, y in ((-.035, .015), (.035, .02), (.0, -.04), (.0, .0)): p.ball(x, y, z + .055 if x == 0 and y == 0 else z + .042, .035, 0xD9A050, n=10)
    dots(p, 7, 12, .26, z + .056, .011, 0xC8361E)
    for x, y, a in ((.14, .14, .4), (.18, .1, -.8)): leaf(p, x, y, z + .07, .06, 0x3F8F3A, a)
    for x, y, a in ((.46, -.2, .5), (.5, -.02, 1.3)):
        p.prism(x, y, .0, [(-.14, -.09), (.14, -.09), (0, .16)], .05, 0xF2D08A, rot=(0, 0, a), bev=.018)
        for dx, dy in ((0, 0), (-.04, -.04), (.04, .02)): p.ball(x + dx, y + dy, .052, .025, 0xC8842E, sc=(1.2, 1, .2), n=8)
    return p


def manakish():
    p = P(); board(p, 1.16, 1.0, WOOD2)
    p.cyl(0, 0, .06, .46, .055, 0xF0C070, bev=.022, n=28)
    p.ring(0, 0, .11, .43, .035, 0xE0A048, n=28, m=8)
    p.cyl(0, 0, .1, .39, .03, 0x5E7028, bev=0, n=28)
    z = .13
    r = random.Random(4)
    p.scatter(3, 20, .35, 0, lambda x, y, q, i: p.ball(x, y, z, r.uniform(.022, .034), (0x44541C, 0x7A8A32, 0x44541C)[i % 3], sc=(1.2, 1, .35), n=6))
    p.scatter(9, 30, .36, 0, lambda x, y, q, i: p.box(x, y, z + .004, .032, .019, .014, 0xFFEFC0, bev=0, rot=(0, 0, i)))
    for a in (.4, .4 + math.pi / 2): p.box(0, 0, z - .002, .86, .022, .012, 0xF0C070, bev=0, rot=(0, 0, a))
    for x, y in ((.44, -.35), (.33, -.41)):
        p.cyl(x, y, .06, .085, .04, 0xE8352A, bev=.012, n=14); p.cyl(x, y, .095, .055, .01, 0xFF8A6A, bev=0, n=14)
    for x, y, a in ((-.44, -.36, .4), (-.39, -.4, -.5), (-.45, -.29, 1.8)): leaf(p, x, y, .08, .08, 0x3FA03A, a)
    return p


def mixed_grill():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.9, 0), (1, .1), (.93, .1), (.84, .04), (0, .04)], STEEL, n=28, sc=(.68, .48, 1))
    p.ring(0, 0, .1, .65, .022, STEEL2, n=28, m=6, sc=(1.02, .72, 1))
    p.cyl(0, 0, .04, .4, .025, 0xF2D08A, bev=.008, n=20, sc=(1.3, .85, 1))
    r = random.Random(7)
    z = .14
    for i, y in enumerate((.2, .02, -.16)):
        p.tube([(-.6, y, z), (.6, y, z)], .014, STEEL, m=6)
        p.ring(-.64, y, z, .042, .012, BRASS, n=10, m=5)
        if i == 1:   # minced kofta
            for x in (-.22, .18): p.tube([(x - .17, y, z), (x - .08, y, z + .008), (x, y, z), (x + .08, y, z + .008), (x + .17, y, z)], .07, 0x7A3418, m=10)
            for x in (-.33, -.22, -.11, .07, .18, .29): p.box(x, y, z + .06, .022, .09, .012, 0x3A1C0C, bev=0, rot=(0, 0, .3))
        else:
            for j, c in enumerate((0xA8481E, 0x4FA83E, 0xC9761F, CHILI, 0xA8481E, 0xFFD25E, 0xC9761F)):
                x = -.36 + j * .12
                if j % 2: p.box(x, y, z - .055, .045, .13, .11, c, bev=.016, seg=1, rot=(r.uniform(-.2, .2), 0, 0))
                else:
                    p.box(x, y, z - .06, .135, .125, .12, c, bev=.035, seg=1, rot=(r.uniform(-.25, .25), 0, r.uniform(-.15, .15)))
                    p.box(x, y, z + .052, .025, .09, .012, 0x4A200C, bev=0, rot=(0, 0, .4))
    p.ball(.38, -.31, .11, .075, 0xE8352A, n=12); p.ball(.38, -.31, .185, .022, 0x3A1C0C, sc=(1, 1, .3), n=8)
    for x, y, a in ((-.36, -.31, .3), (-.29, -.33, -.7), (-.33, -.27, 1.6)): leaf(p, x, y, .08, .09, 0x3FA03A, a)
    wedge(p, .05, -.33, .05, 3.14, 0xFFD21E, 0xFFF3A0, .1)
    return p


def baklava():
    p = P(); z = plate(p, .57, 0x2F7A8A, rim=GOLD)
    def piece(x, y, h, rz):
        dia = [(-.17, 0), (0, -.1), (.17, 0), (0, .1)]
        for k, c in enumerate((0xD98A28, 0xF2B640, 0x8E5A1E, 0xF2B640, 0xE09A30)):
            bv = .006 if k == 4 else 0
            s = 1.0 if k % 2 == 0 else .94
            p.prism(x, y, h + k * .033, [(a * s, b * s) for a, b in dia], .034, c, bev=bv, rot=(0, 0, rz))
        p.ball(x, y, h + .172, .06, 0x8CB832, sc=(1.4, .9, .35), rot=(0, 0, rz), n=10)
        for i in range(2): p.ball(x + .045 * math.cos(i * 2.4), y + .03 * math.sin(i * 2.4), h + .183, .017, 0x5E8A20, n=5)
    for x, y in ((-.18, .2), (.19, .2), (.0, .075), (-.19, -.07), (.18, -.07), (.0, -.21)): piece(x, y, z, 0)
    piece(.0, .075, z + .2, .5)
    return p


def knafeh():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.5, 0), (.57, .09), (.53, .09), (.49, .03), (0, .03)], BRASS, n=28)
    O1, O2 = 0xF58A14, 0xFFA82E
    def sector(a0, a1, r, dx, dy):
        out = [(0, 0)] + [(r * math.cos(a0 + (a1 - a0) * i / 16), r * math.sin(a0 + (a1 - a0) * i / 16)) for i in range(17)]
        p.prism(dx, dy, .03, out, .045, 0xC9661A, bev=.008)
        p.prism(dx, dy, .07, [(a * .985, b * .985) for a, b in out], .05, 0xFFF3CC, bev=.008)
        p.prism(dx, dy, .115, out, .055, O1, bev=.014)
    sector(-.55, 4.95, .44, 0, 0)
    sector(4.99, 5.69, .44, .03, -.09)
    r = random.Random(6)
    def shred(x, y, q, i):
        a = math.atan2(y, x) % 6.283
        if 4.9 < a < 5.75: return
        p.box(x, y, .167, .08, .017, .016, O2 if i % 2 else 0xE8780A, bev=0, rot=(0, 0, r.uniform(0, 3)))
    p.scatter(2, 72, .41, 0, shred)
    p.ball(0, .02, .17, .17, 0x8CB832, sc=(1, 1, .22), n=16)
    p.scatter(4, 16, .17, 0, lambda x, y, q, i: p.ball(x, y + .02, .2, .022, 0x6A9A22 if i % 2 else 0xB4D65A, n=6))
    for x, y in ((.2, -.29), (.25, -.36)): p.ball(x, y, .172, .035, 0x8CB832, sc=(1.3, 1, .5), n=8)
    p.ball(.02, .02, .22, .045, 0xD9486A, sc=(1.2, 1, .4), n=8)
    return p


def mint_tea():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.36, 0), (.44, .05), (.41, .065), (.32, .03), (0, .03)], BRASS, n=28)
    z = .03
    p.cyl(0, 0, z, .13, .04, GOLD, r2=.14, bev=.01, n=20)
    z += .04
    for h, a, b, c in ((.13, .135, .155, 0xC8861A), (.035, .155, .162, GOLD), (.09, .162, .175, 0xD9A21E), (.035, .175, .182, GOLD), (.09, .182, .2, 0xE4BC32)):
        p.cyl(0, 0, z, a, h, c, r2=b, bev=0, n=20); z += h
    p.lathe(0, 0, z - .005, [(.198, 0), (.215, .11), (.195, .11), (.185, 0)], 0xE4F4EC, n=20)
    p.ring(0, 0, z + .105, .205, .018, GOLD, n=20, m=6)
    for i in range(12):
        a = i * .5236; p.ball(.172 * math.cos(a), .172 * math.sin(a), .31, .022, GOLD, n=6)
    p.tube([(-.04, .0, z - .03), (.02, .03, z + .12), (.07, .05, z + .26)], .014, 0x3F8F3A, m=5)
    for x, y, h, a, s in ((-.03, .03, .11, 2.5, .1), (.07, -.02, .14, -.4, .095), (.0, .09, .2, 1.4, .085), (.11, .08, .22, .5, .08), (.05, .04, .29, 3.4, .07), (.09, .06, .3, .2, .065)):
        leaf(p, x, y, z + h, s, 0x4FB03A if s > .08 else 0x7ACF52, a, .3)
    for x, y, a in ((.27, -.18, .6), (.32, -.1, -.5)): leaf(p, x, y, .065, .07, 0x3FA03A, a)
    return p


_ALL = (dumplings, fried_rice, chow_mein, spring_rolls, mapo_tofu, peking_duck, char_siu_bao, dim_sum, egg_tarts, jasmine_tea,
        bibimbap, kimchi_fried_rice, tteokbokki, kimchi_plate, korean_chicken, bulgogi, japchae, korean_bbq, bingsu, barley_tea,
        shoyu_ramen, miso_ramen, karaage, gyoza, mochi, green_tea,
        pad_thai, green_curry, tom_yum, massaman, satay, som_tam, mango_sticky_rice, thai_iced_tea,
        pho, banh_mi, summer_rolls, bun_cha, banh_xeo, che, viet_coffee,
        shawarma, falafel_wrap, hummus, manakish, mixed_grill, baklava, knafeh, mint_tea)
MODELS = {f.__name__: f for f in _ALL}
