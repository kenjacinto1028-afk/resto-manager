"""The look of the five cities (steps 9.3 and 9.4): their trees, one big thing behind the restaurant and one small thing beside it. Front = -Y, Blender +x = Unity -x."""
from street import *
from street import _tree, _pot
FOLDER, SCALE, ICONS, LIMIT = 'Street', 1.0, None, 10000
SNOW, SAND, RED, TEAL, GOLD, IRON, WOODD = 0xF7FBFF, 0xF2DDAE, 0xE4573D, 0x4FB3BF, 0xF2B632, 0x5C6B75, 0x8A5D3B
PINK, CYAN, VIOLET = 0xFF9BD2, 0x8CF0F0, 0x5A4F96


def tree_palm():
    p = P()
    pts = [(0, 0, 0), (.05, 0, .8), (.16, 0, 1.6), (.34, 0, 2.5)]
    p.tube(pts, .15, 0xB08457, r2=.1, m=10)
    for i in range(7): t = (i + .5) / 7; p.ring(.34 * t * t, 0, 2.45 * t, .145 - .04 * t, .02, 0x94693F, n=12, m=5)
    for i in range(8):
        a = i * PI / 4 + .2; c, s = math.cos(a), math.sin(a)
        for k in range(3):
            r, z = .28 + k * .36, 2.62 + (.1, .06, -.16)[k]
            p.box(.34 + r * c, r * s, z, .46, .34 - k * .09, .05, (0x4FA35F, 0x5DB56B, 0x459456)[(i + k) % 3], bev=.02, rot=(0, (-.12, .25, .7)[k], a))
    for i in range(3): p.ball(.34 + .13 * math.cos(i * 2.1), .13 * math.sin(i * 2.1), 2.45, .1, 0x7A5230, n=10)
    return p


def pine_snow():
    p = P(); p.cyl(0, 0, 0, .17, .6, TRUNK, r2=.13)
    for z, r, h, c in ((.45, .85, .95, 0x2F7A55), (1.05, .68, .85, 0x388A5E), (1.6, .52, .75, 0x43996A), (2.1, .35, .65, 0x4FA876)):
        p.lathe(0, 0, z, [(0, .04), (r * .8, 0), (r, .07), (r * .93, .13), (.06, h - .03), (0, h)], c, n=20)
        p.lathe(0, 0, z + .03, [(r * .8, .22), (r * .84, .17), (r * .62, .36), (.09, h - .02), (0, h + .02)], SNOW, n=20)
    p.lathe(0, 0, 0, [(0, .1), (.35, .08), (.6, 0)], SNOW, n=18)
    return p


def tree_cypress():
    p = P(); p.cyl(0, 0, 0, .11, .4, TRUNK)
    p.lathe(0, 0, .25, [(0, 0), (.32, .1), (.42, .55), (.38, 1.3), (.24, 2.2), (.08, 2.9), (0, 3.05)], 0x4B7F4A, n=16)
    p.lathe(.05, -.06, .4, [(0, 0), (.3, .15), (.38, .6), (.32, 1.3), (.16, 2.1), (0, 2.6)], 0x5C9457, n=16)
    return p


def tree_blossom():
    p = _tree([(0, 0, 1.95, .74), (.6, .05, 1.75, .52), (-.6, 0, 1.85, .55), (.1, -.42, 2.0, .5), (-.1, .38, 2.2, .48), (.2, 0, 2.5, .42)], (0xFFB3CF, 0xFFC6DB, 0xFF9DBF), 3)
    for i in range(9): a = i * 2.4; r = .3 + i * .08; p.cyl(r * math.cos(a), r * math.sin(a), .003, .06, .012, 0xFFC6DB, n=6, bev=0)
    return p


# ---- one big thing per city (about 4 m wide, stands behind the restaurant)
def city_portsol():
    """A ferris wheel."""
    p = P(); R, z = 1.9, 2.55
    p.box(0, 0, 0, 3.4, 1.7, .16, 0xD9A066, bev=.04)
    for i in range(6): p.box(-1.4 + i * .56, -.86, .16, .1, .06, .4, 0xFFFFFF, bev=.01)
    p.box(0, -.86, .5, 3.1, .05, .06, 0xFFFFFF, bev=.01)
    for y in (-.42, .42):
        for s in (-1, 1): p.tube([(s * 1.15, y, .12), (0, y, z)], .07, 0xFFFFFF)
        p.ring(0, y, z, R, .06, RED, rot=(PI / 2, 0, 0), n=32, m=6); p.ring(0, y, z, R * .62, .035, GOLD, rot=(PI / 2, 0, 0), n=26, m=5)
        for i in range(8): a = i * PI / 4; p.tube([(0, y, z), (R * math.cos(a), y, z + R * math.sin(a))], .03, 0xFFFFFF, m=5)
        disc(p, 0, y * 1.15, z, .24, .1, GOLD, n=16)
    for i in range(8):
        a = i * PI / 4 + PI / 8; x, zz = R * math.cos(a), z + R * math.sin(a); c = (TEAL, GOLD, RED, 0xFFFFFF)[i % 4]
        p.tube([(x, -.42, zz), (x, .42, zz)], .03, IRON, m=5)
        p.lathe(x, 0, zz - .44, [(0, 0), (.2, .02), (.26, .2), (.24, .2), (0, .12)], c, n=12); p.lathe(x, 0, zz - .1, [(.3, 0), (0, .16)], c, n=12)
    return p


def city_kirabashi():
    """A red gate in front of a small neon tower."""
    p = P()
    p.box(.0, .55, 0, 2.6, 1.0, 3.9, VIOLET, bev=.05); p.box(0, .55, 3.9, 2.75, 1.15, .14, 0x3D3470, bev=.03)
    for r in range(4):
        for c in range(3):
            if r == 0 and c == 1: continue
            p.box(-.75 + c * .75, .04, .75 + r * .78, .42, .04, .42, (PINK, CYAN, 0xFFD36B)[(r + c) % 3], bev=.01, glow=True)
    p.box(1.55, .1, 1.5, .5, .16, 2.3, RED, bev=.04)
    for i in range(4): p.box(1.55, .01, 1.7 + i * .52, .3, .03, .3, 0xFFF3C9, bev=.01, glow=True)
    disc(p, -.0, .55, 4.55, .5, .16, 0x3D3470, n=20); p.ring(0, .45, 4.55, .5, .05, PINK, rot=(PI / 2, 0, 0), n=22, m=6, glow=True); p.ring(0, .45, 4.55, .28, .04, CYAN, rot=(PI / 2, 0, 0), n=18, m=6, glow=True)
    for s in (-1, 1): p.cyl(s * 1.15, -1.0, 0, .13, 2.3, RED, n=14); p.cyl(s * 1.15, -1.0, 0, .2, .2, 0x3B3F4A, n=14)
    p.box(0, -1.0, 1.75, 2.75, .16, .16, RED, bev=.03); p.box(0, -1.0, 2.25, 3.2, .26, .18, RED, bev=.04); p.box(0, -1.0, 2.43, 3.4, .34, .1, 0x3B3F4A, bev=.03)
    p.box(0, -1.0, 1.9, .34, .1, .36, GOLD, bev=.02)
    for s in (-.6, .6): p.ball(s, -1.0, 1.5, .17, 0xFF7A5C, sc=(1, 1, 1.15), glow=True); p.cyl(s, -1.0, 1.68, .08, .05, 0x3B3F4A, n=10)
    return p


def city_alpenhof():
    """A ski lift pylon with two cabins beside a snowy hut."""
    p = P()
    p.lathe(0, 0, 0, [(0, .12), (1.6, .1), (2.2, 0)], SNOW, n=24)
    p.box(-.75, .2, .05, 1.7, 1.5, .5, 0xB9A48C, bev=.04); p.box(-.75, .2, .55, 1.75, 1.55, .85, 0xA8774E, bev=.03)
    for s in (-1, 1): p.box(-.75 + s * .52, .2, 1.56, 1.35, 2.0, .12, 0x7E5230, bev=.03, rot=(0, s * .62, 0)); p.box(-.75 + s * .5, .2, 1.68, 1.3, 1.95, .14, SNOW, bev=.06, rot=(0, s * .62, 0))
    p.prism(-.75, .2, .65, [(-.85, 0), (.85, 0), (0, .62)], 1.5, 0xA8774E, rot=(PI / 2, 0, 0), bev=0)
    p.box(-.75, -.6, .1, .42, .06, .85, 0x6B4330, bev=.02)
    for x in (-1.3, -.2): p.box(x, -.6, .75, .34, .06, .34, 0xFFE9A8, bev=.02, glow=True); p.box(x, -.63, .68, .42, .08, .07, RED, bev=.02)
    p.cyl(1.35, .2, 0, .17, 4.1, IRON, r2=.12, n=14); p.box(1.35, .2, 4.05, .24, 1.7, .14, IRON, bev=.03)
    for y in (-.55, .95): p.tube([(-2.2, y, 3.6), (1.35, y, 4.02), (2.2, y, 4.3)], .025, 0x3B3F4A, m=5); disc(p, 1.35, y, 4.06, .14, .1, 0x3B3F4A, n=12)
    for x, y, c, z in ((-.9, -.55, RED, 3.76), (.4, .95, GOLD, 3.9)):
        p.box(x, y, z - .5, .05, .05, .5, 0x3B3F4A, bev=0); p.box(x, y, z - 1.15, .72, .56, .66, c, bev=.12); p.box(x, y, z - .92, .75, .4, .28, 0xBFE6F5, bev=.03); p.box(x, y, z - .5, .5, .44, .06, SNOW, bev=.02)
    return p


def city_bellacosta():
    """A bell tower with a round fountain in front."""
    p = P()
    p.box(0, .75, 0, 1.25, 1.25, 3.3, 0xF6D9B0, bev=.04)
    for z in (1.5, 3.2): p.box(0, .75, z, 1.42, 1.42, .12, 0xD9B07C, bev=.03)
    p.box(0, .11, 0, .5, .08, .95, 0x7E5230, bev=.03); p.box(0, .1, 2.0, .32, .06, .6, 0x6B7F8C, bev=.03)
    for x in (-.48, .48):
        for y in (.27, 1.23): p.box(x, y, 3.32, .22, .22, .8, 0xF6D9B0, bev=.02)
    p.lathe(0, .75, 3.42, [(0, .5), (.12, .48), (.2, .25), (.28, .05), (0, .05)], GOLD, n=16)
    p.box(0, .75, 4.1, 1.42, 1.42, .1, 0xD9B07C, bev=.03); p.lathe(0, .75, 4.2, [(1.02, 0), (.98, .06), (0, .85)], 0xC8643C, n=4, rot=(0, 0, PI / 4)); p.ball(0, .75, 5.08, .08, GOLD)
    p.lathe(0, -.95, 0, [(0, 0), (1.05, 0), (1.1, .4), (.97, .42), (.94, .26), (0, .26)], 0xE8DCC4, n=28); p.cyl(0, -.95, .28, .95, .05, 0x74C3C9, bev=0, n=28)
    p.cyl(0, -.95, .3, .13, .75, 0xE8DCC4, n=14); p.lathe(0, -.95, .95, [(0, 0), (.15, .02), (.5, .2), (.45, .22), (0, .14)], 0xE8DCC4, n=20); p.cyl(0, -.95, 1.09, .42, .04, 0x74C3C9, bev=0, n=20)
    p.ball(0, -.95, 1.28, .13, 0xE8DCC4)
    for i in range(6): a = i * PI / 3; c, s = math.cos(a), math.sin(a); p.tube([(.05 * c, -.95 + .05 * s, 1.36), (.28 * c, -.95 + .28 * s, 1.55), (.55 * c, -.95 + .55 * s, 1.15), (.66 * c, -.95 + .66 * s, .34)], .03, 0xBFE8EE, m=5)
    return p


def city_rivermouth():
    """A clock tower in red brick beside the arch of the old bridge."""
    p = P()
    p.box(-1.1, .3, 0, 1.2, 1.2, 3.5, 0xB8685A, bev=.03); p.box(-1.1, .3, 0, 1.35, 1.35, .3, 0x8FA1AA, bev=.03)
    for z in (1.15, 2.2, 3.5): p.box(-1.1, .3, z, 1.32, 1.32, .12, 0xD9D2C4, bev=.02)
    for z in (.5, 1.45): p.box(-1.1, -.32, z, .34, .05, .5, 0xFFE9A8, bev=.02, glow=True)
    disc(p, -1.1, -.33, 2.85, .44, .08, 0xD9D2C4, n=24); disc(p, -1.1, -.38, 2.85, .37, .05, 0xFFFDF4, n=24, glow=True)
    p.box(-1.1, -.42, 2.83, .05, .03, .28, 0x3B3F4A, bev=0); p.box(-1.0, -.42, 2.82, .22, .03, .05, 0x3B3F4A, bev=0)
    p.lathe(-1.1, .3, 3.62, [(.95, 0), (.9, .08), (.25, 1.0), (0, 1.25)], 0x4D5B64, n=4, rot=(0, 0, PI / 4)); p.ball(-1.1, .3, 4.9, .08, GOLD)
    arch = [(-.4 + 2.6 * i / 12, 2.35 * math.sin(PI * i / 12) + .35) for i in range(13)]
    for y in (-.35, .6):
        p.tube([(x, y, z) for x, z in arch], .085, 0xC94B36, m=8)
        for i in range(2, 11): p.tube([(arch[i][0], y, .55), (arch[i][0], y, arch[i][1])], .03, 0xC94B36, m=5)
    p.box(.9, .12, .42, 2.8, 1.15, .16, 0x5C6B75, bev=.03)
    for x in (-.35, 2.15): p.box(x, .12, 0, .34, 1.25, .5, 0x8FA1AA, bev=.04)
    p.box(.9, .12, .0, 2.1, 1.5, .06, 0x6FA9B8, bev=.02)
    return p


# ---- one small thing per city (stands beside the path)
def bit_portsol():
    """Two beach chairs under a parasol."""
    p = P(); p.cyl(0, 0, 0, 1.0, .04, SAND, n=20, bev=.01); p.cyl(0, .1, 0, .035, 2.1, 0xFFFFFF, n=10)
    for i in range(8): a = i * PI / 4; p.prism(0, .1, 1.9, [(0, 0), (1.0 * math.cos(a), 1.0 * math.sin(a)), (1.0 * math.cos(a + PI / 4), 1.0 * math.sin(a + PI / 4))], .05, RED if i % 2 else 0xFFFFFF, bev=0)
    p.lathe(0, .1, 1.94, [(1.0, 0), (.6, .2), (0, .32)], RED, n=8); p.ball(0, .1, 2.3, .05, GOLD)
    for x, c in ((-.5, TEAL), (.5, GOLD)): p.box(x, -.15, .18, .42, .8, .07, c, bev=.02); p.box(x, .42, .2, .42, .07, .62, c, bev=.02, rot=(-.5, 0, 0)); [p.box(x + sx * .17, y, .02, .05, .05, .2, 0xFFFFFF, bev=0) for sx in (-1, 1) for y in (-.48, .2)]
    return p


def bit_kirabashi():
    """A string of paper lanterns between two poles."""
    p = P()
    for s in (-1, 1): p.cyl(s * 1.1, 0, 0, .06, 2.3, 0x3B3F4A, n=10); p.box(s * 1.1, 0, 0, .3, .3, .16, 0x8E8AA0, bev=.03)
    p.tube([(-1.1, 0, 2.25), (-.5, 0, 2.05), (0, 0, 1.99), (.5, 0, 2.05), (1.1, 0, 2.25)], .018, 0x3B3F4A, m=5)
    for i, x in enumerate((-.75, -.25, .25, .75)): z = 1.82 + .1 * abs(x); p.ball(x, 0, z, .17, (0xFF7A5C, 0xFFD36B)[i % 2], sc=(1, 1, 1.15), glow=True, n=14); p.cyl(x, 0, z + .17, .08, .05, 0x3B3F4A, n=10, bev=0); p.cyl(x, 0, z - .22, .08, .05, 0x3B3F4A, n=10, bev=0)
    return p


def bit_alpenhof():
    """A snowman and a pair of skis."""
    p = P(); p.lathe(0, 0, 0, [(0, .08), (.7, .05), (.95, 0)], SNOW, n=20)
    for z, r in ((.38, .4), (.95, .3), (1.38, .22)): p.ball(-.1, 0, z, r, SNOW, n=18)
    p.lathe(-.1, -.2, 1.38, [(.05, 0), (0, .24)], 0xF28C28, n=8, rot=(PI / 2, 0, 0)); p.ring(-.1, 0, 1.18, .22, .06, RED, n=16, m=6); p.box(.06, -.22, .8, .1, .06, .34, RED, bev=.02)
    for s in (-1, 1): p.ball(-.1 + s * .08, -.19, 1.45, .03, 0x3B3F4A, n=8); p.tube([(-.1 + s * .25, 0, 1.02), (-.1 + s * .6, -.05, 1.28)], .025, WOODD, m=5)
    for z in (.85, 1.02): p.ball(-.1, -.29, z, .03, 0x3B3F4A, n=8)
    p.cyl(-.1, 0, 1.55, .19, .22, TEAL, n=14); p.cyl(-.1, 0, 1.54, .28, .05, TEAL, n=16)
    for s in (0, .17): p.box(.62 + s, .1, .02, .11, .05, 1.75, (GOLD, RED)[s > 0], bev=.02, rot=(-.1, .05, 0))
    return p


def bit_bellacosta():
    """A lemon tree in a big clay pot, with a crate of lemons."""
    p = P(); _pot(p, .42); p.cyl(0, 0, .4, .07, .75, TRUNK, n=10)
    for x, y, z, r in ((0, 0, 1.55, .5), (.3, -.05, 1.35, .32), (-.3, .05, 1.4, .34), (0, -.2, 1.85, .3)): p.ball(x, y, z, r, (0x4F8F3F, 0x5FA54B)[r < .4], n=18)
    for i in range(10): a, t = i * 2.4, .5 + (i % 4) * .35; p.ball(.52 * math.sin(t) * math.cos(a), .52 * math.sin(t) * math.sin(a) - .05, 1.55 + .5 * math.cos(t), .085, 0xFFDD3C, sc=(1, 1, 1.2), n=10)
    p.box(.8, -.1, 0, .6, .45, .26, 0xC99A63, bev=.02); [p.ball(.62 + (i % 3) * .18, -.2 + (i // 3) * .19, .28, .1, 0xFFDD3C, n=10) for i in range(6)]
    return p


def bit_rivermouth():
    """A red phone box and an umbrella stand."""
    p = P(); p.box(0, 0, 0, .86, .86, .12, 0x8FA1AA, bev=.02); p.box(0, 0, .12, .76, .76, 1.95, RED, bev=.03); p.box(0, 0, 2.05, .84, .84, .16, RED, bev=.03); p.lathe(0, 0, 2.2, [(.42, 0), (.3, .1), (0, .16)], RED, n=16)
    p.box(0, -.4, 2.07, .6, .04, .12, 0xFFFDF4, bev=.01, glow=True)
    for y, x, sx, sy in ((-.385, 0, .5, .03), (0, .385, .03, .5), (0, -.385, .03, .5)):
        for r in range(4): p.box(x, y, .42 + r * .4, sx, sy, .32, 0xCFEAF2, bev=.01)
    p.cyl(.85, -.05, 0, .16, .45, 0x5C6B75, n=14)
    for i, c in enumerate((TEAL, GOLD, 0x33507A)): a = i * 2.1; p.tube([(.85 + .05 * math.cos(a), -.05 + .05 * math.sin(a), .1), (.85 + .12 * math.cos(a), -.05 + .12 * math.sin(a), .95)], .035, c, m=6, r2=.05)
    return p


MODELS = {f.__name__: f for f in (tree_palm, pine_snow, tree_cypress, tree_blossom, city_portsol, city_kirabashi, city_alpenhof, city_bellacosta, city_rivermouth,
                                  bit_portsol, bit_kirabashi, bit_alpenhof, bit_bellacosta, bit_rivermouth)}
