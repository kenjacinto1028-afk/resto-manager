"""Small things people hold, wear or leave lying about. Front = -Y (= the way the holder or the prop faces in Unity +z)."""
import math, random
from kit import *

FOLDER, SCALE, ICONS, LIMIT = 'Props', 1.0, None, 1500
PI = math.pi
INK, SCREEN, PAPER, KRAFT, KRAFT2, POLE = 0x3B3F4A, 0x8FE3D2, 0xFFF8EA, 0xD2A066, 0xB9854F, 0x454B5C


def star(R, r=None):
    r = r or R * .45
    return [((R if i % 2 == 0 else r) * math.cos(PI / 2 + i * PI / 5), (R if i % 2 == 0 else r) * math.sin(PI / 2 + i * PI / 5)) for i in range(10)]


def _canopy(p, z, R, h, n=8, per=4, rings=4, col=0xF4EFE6, tint=True):
    """A domed umbrella cloth with a scalloped edge; z = the height of the rim points. Two skins so it reads from below."""
    N = n * per
    for skin, c in ((0, col), (1, 0xD9D2C6)):
        v, f = [(0, 0, z + h - skin * .012)], []
        for j in range(1, rings + 1):
            t = j / rings
            for i in range(N):
                a = 2 * PI * i / N
                s = math.sin(PI * (i % per) / per)
                r = R * math.sin(t * PI / 2) * (1 - (.07 * t ** 3) * s)
                v.append((r * math.cos(a), r * math.sin(a), z + h * math.cos(t * PI / 2) ** .8 + s * h * .16 * t ** 4 - skin * .012))
        for i in range(N):
            k = (i + 1) % N
            f.append((0, 1 + i, 1 + k))
            for j in range(rings - 1):
                a, b = 1 + j * N, 1 + (j + 1) * N
                f.append((a + i, b + i, b + k, a + k))
        o = p._add(v, f, (0, 0, 0), (0, 0, 0), c, tint and skin == 0, False)
        if skin:
            import bmesh
            bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    for i in range(n):     # ribs end in little tips
        a = 2 * PI * i / n
        p.ball(R * math.cos(a), R * math.sin(a), z, R * .03, POLE, n=6)


def umbrella():
    p = P()
    _canopy(p, 1.9, .6, .25)
    p.tube([(0, 0, 1.0), (0, 0, 2.18)], .018, POLE, m=8)
    p.ball(0, 0, 2.19, .035, BRASS, n=10)
    p.tube([(0, 0, 1.12), (0, 0, 1.01), (0, -.02, .97), (0, -.055, .95), (0, -.09, .97), (0, -.1, 1.01)], .027, WOOD2, m=8)
    return p


def umbrella_small():
    p = P()
    _canopy(p, .29, .37, .15)
    p.tube([(0, 0, -.33), (0, 0, .45)], .012, POLE, m=6)
    p.ball(0, 0, .46, .022, BRASS, n=8)
    p.tube([(0, 0, -.25), (0, 0, -.33), (0, -.015, -.36), (0, -.04, -.37), (0, -.065, -.35)], .018, WOOD2, m=6)
    return p


def clipboard():
    p = P()
    p.box(0, -.32, .87, .28, .025, .36, 0xA8703F, bev=.012)
    p.box(0, -.3355, .89, .23, .01, .30, PAPER, bev=.003)
    p.box(0, -.345, 1.205, .11, .018, .05, STEEL2, bev=.008)
    p.ring(0, -.345, 1.262, .022, .007, STEEL2, rot=(PI / 2, 0, 0), n=10, m=6)
    for i, w in enumerate((.11, .15, .15, .12)):
        z = 1.14 - i * .057
        p.box(-.08, -.342, z, .025, .004, .025, GREEN if i < 2 else 0xD9D2C6, bev=0)
        p.box(-.055 + w / 2, -.342, z + .007, w, .004, .012, 0x8C8F98, bev=0)
    return p


def phone():
    """Centred like the box it replaces. The screen faces the holder (+Y), the camera faces away (-Y)."""
    p = P()
    p.box(0, 0, -.09, .1, .022, .18, TEAL, bev=.01)
    p.box(0, .0108, -.078, .086, .003, .156, SCREEN, bev=0, glow=True)
    p.box(0, .0125, .058, .032, .002, .009, INK, bev=0)
    p.box(-.022, -.012, .033, .042, .006, .042, INK, bev=.004)
    p.cyl(-.022, -.017, .044, .012, .006, 0xBFE6F5, rot=(PI / 2, 0, 0), n=12, bev=0)
    p.ball(.016, -.011, .064, .006, CREAM, n=6)
    return p


def pigeon():
    p = P(); grey, dk = 0xA9B0C2, 0x6E7590
    p.ball(0, .01, .12, .09, grey, sc=(.95, 1.25, .9), n=16)
    p.ball(0, -.06, .17, .055, 0x5FA39A, sc=(1, 1, 1.25), n=12)     # shiny neck
    p.ball(0, -.078, .232, .055, dk, n=14)
    for s in (-1, 1):
        p.ball(s * .034, -.115, .245, .015, WHITE, n=8); p.ball(s * .037, -.127, .246, .008, INK, n=6)
        p.ball(s * .074, .035, .132, .06, dk, sc=(.35, 1.35, .7), rot=(-.2, 0, 0), n=12)
        p.tube([(s * .032, .01, .065), (s * .035, 0, .008)], .009, ORANGE, m=6)
        for d in (-.028, 0, .028):
            p.tube([(s * .035, 0, .008), (s * .035 + d, -.04, .006)], .006, ORANGE, m=5)
    p.cyl(0, -.142, .212, .018, .05, YELLOW, r2=.002, rot=(PI / 2 + .15, 0, 0), n=8)
    p.ball(0, -.125, .235, .013, CREAM, n=6)
    p.prism(0, .15, .095, [(-.025, -.06), (.025, -.06), (.055, .055), (0, .04), (-.055, .055)], .022, dk, bev=.008, rot=(.3, 0, 0))
    return p


def _card(p, x, y, z, a, pip, back=False):
    w, h = .075, .11
    p.box(x, y, z, w, h, .004, RED if back else PAPER, bev=.0015, rot=(0, 0, a), seg=1)
    if back:
        p.box(x, y, z + .0035, w - .018, h - .018, .001, CREAM, bev=0, rot=(0, 0, a))
        p.box(x, y, z + .0042, w - .032, h - .032, .001, RED, bev=0, rot=(0, 0, a))
        return
    c = RED if pip in ('heart', 'diamond') else INK
    s = .022
    shape = {'diamond': [(0, -s * 1.3), (s, 0), (0, s * 1.3), (-s, 0)],
             'heart': [(0, -s * 1.2), (s * 1.1, 0), (s, s * .8), (s * .45, s), (0, s * .45), (-s * .45, s), (-s, s * .8), (-s * 1.1, 0)],
             'spade': [(0, s * 1.3), (-s * 1.1, 0), (-s, -s * .8), (-s * .2, -s * .5), (-s * .5, -s * 1.3), (s * .5, -s * 1.3), (s * .2, -s * .5), (s, -s * .8), (s * 1.1, 0)],
             'star': star(s * 1.4)}[pip]
    p.prism(x, y, z + .0035, shape, .0012, c, bev=0, rot=(0, 0, a))
    ca, sa = math.cos(a), math.sin(a)
    p.box(x - .024 * ca - .04 * sa, y - .024 * sa + .04 * ca, z + .0035, .01, .014, .0012, c, bev=0, rot=(0, 0, a))


def cards():
    p = P()
    for i, pip in enumerate(('spade', 'heart', 'star', 'diamond')):     # a fan
        a = .55 - i * .32
        _card(p, -.085 - .09 * math.sin(a), -.07 + .09 * math.cos(a), i * .0052, a, pip)
    for i in range(5):
        _card(p, .1 + (i % 2) * .002, .02, i * .0052, -.25 + i * .012, 'star', back=True)
    _card(p, .075, -.11, 0, .4, 'heart')
    return p


def fries_hand():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.057, 0), (.082, .1), (.072, .1), (.066, .082), (0, .082)], RED, n=4, rot=(0, 0, PI / 4), sc=(1.2, .85, 1))
    for o in p.parts:
        for f in o.data.polygons:
            f.use_smooth = False
    p.cyl(0, -.052, .03, .022, .006, YELLOW, rot=(PI / 2 - .17, 0, 0), n=12, bev=0)
    rnd = random.Random(4)
    for i in range(17):
        x = -.048 + (i % 6) * .019 + rnd.uniform(-.005, .005)
        y = -.028 + (i // 6) * .027 + rnd.uniform(-.005, .005)
        p.box(x, y, .07, .017, .017, .075 + rnd.uniform(0, .04), 0xFFD25E if i % 3 else 0xF5B942, bev=.003, seg=1, rot=(rnd.uniform(-.15, .15) - y * 3, x * 4, rnd.uniform(-.3, .3)))
    return p


def tray():
    p = P()
    p.box(0, 0, 0, .44, .32, .012, TEAL, bev=.004)
    for y in (-.152, .152):
        p.box(0, y, .004, .44, .018, .026, TEAL, bev=.007)
    for x in (-.212, .212):
        p.box(x, 0, .004, .018, .29, .026, TEAL, bev=.007)
    p.box(0, 0, .009, .36, .24, .005, CREAM, bev=.002)
    return p


def courier_bag():
    """Centred like the box it replaces; it hangs behind the courier, so the straps are on the front (-Y)."""
    p = P(); g, dk = 0x2FA84A, 0x1E7A34
    p.box(0, 0, -.225, .45, .25, .43, g, bev=.06, seg=2)
    p.box(0, .003, .105, .47, .275, .125, dk, bev=.05)
    p.box(0, .138, -.17, .34, .03, .2, dk, bev=.015)
    p.cyl(0, .139, .045, .07, .016, CREAM, rot=(PI / 2, 0, 0), n=18)
    p.box(0, .162, -.14, .07, .006, .09, CREAM, bev=.003)
    p.box(0, .14, .09, .4, .012, .025, YELLOW, bev=.004)
    p.tube([(-.08, 0, .22), (-.05, 0, .265), (.05, 0, .265), (.08, 0, .22)], .018, INK, m=6)
    for x in (-.13, .13):
        p.tube([(x, -.11, .17), (x, -.175, .1), (x, -.18, -.08), (x, -.11, -.18)], .025, INK, m=6)
    return p


def paper_bag():
    """Centred like the box it replaces (0.22 x 0.24 x 0.16)."""
    p = P()
    p.box(0, 0, -.12, .22, .16, .2, KRAFT, bev=.018)
    p.box(0, 0, .07, .212, .11, .035, KRAFT, bev=.012)            # folded-over top
    p.box(0, -.03, .098, .22, .085, .016, KRAFT2, bev=.005, rot=(.25, 0, 0))
    p.box(0, -.072, .045, .21, .012, .055, KRAFT2, bev=.004)
    p.cyl(0, -.0815, -.063, .052, .006, CREAM, rot=(PI / 2, 0, 0), n=18, bev=0)
    p.prism(0, -.087, -.062, star(.036), .004, RED, bev=0, rot=(PI / 2, 0, 0))
    for y in (-.02, .025):
        p.tube([(-.055, y, .095), (-.04, y, .135), (.04, y, .135), (.055, y, .095)], .008, WOOD2, m=5)
    return p


def brand_cup():
    """6.10: a take-away cup, 0.32 tall with the straw. The sleeve (radius 0.075, from 0.065 to 0.17) takes the main colour; BrandArt bends
    the logo onto its front. Origin under the middle."""
    p = P(); W = 0xF4EFE6
    p.lathe(0, 0, 0, [(0, 0), (.054, 0), (.057, .008), (.072, .2), (.075, .21), (0, .21)], CREAM, n=28)
    p.cyl(0, 0, .065, .075, .106, W, n=28, bev=.004, tint=True)                       # sleeve
    p.cyl(0, 0, .205, .081, .02, WHITE, n=28, bev=.006)                               # lid
    p.cyl(0, 0, .222, .072, .022, WHITE, r2=.058, n=28, bev=.008)
    p.cyl(.025, 0, .236, .008, .086, W, n=8, bev=.002, rot=(0, .22, 0), tint=True)    # straw
    return p


def brand_bag():
    """6.10: a paper take-away bag, 0.32 tall with its handles. Cream with a band and handles in the main colour; the flat front (y = -0.075)
    takes the logo. Origin under the middle."""
    p = P(); W = 0xF4EFE6
    p.box(0, 0, 0, .23, .15, .24, CREAM, bev=.012)
    p.box(0, 0, .022, .233, .153, .034, W, bev=.002, tint=True)                       # band
    p.box(0, 0, .228, .236, .156, .04, W, bev=.008, tint=True)                        # folded-over top
    for y in (-.035, .035):
        p.tube([(-.055, y, .26), (-.047, y, .295), (-.022, y, .312), (.022, y, .312), (.047, y, .295), (.055, y, .26)], .008, W, m=8, tint=True)
    return p


def tablet():
    """Lies flat, centred like the box it replaces."""
    p = P()
    p.box(0, 0, -.025, .3, .22, .032, INK, bev=.012)
    p.box(0, 0, .006, .262, .182, .004, SCREEN, bev=0, glow=True)
    p.box(0, .066, .009, .24, .028, .002, TEAL, bev=0)
    for i, c in enumerate((ORANGE, YELLOW, 0xFF8E72)):
        y = .025 - i * .045
        p.box(-.09, y - .015, .009, .035, .03, .002, c, bev=0)
        p.box(0, y - .006, .009, .11, .012, .002, WHITE, bev=0)
        p.cyl(.1, y, .009, .014, .002, GREEN, n=10, bev=0)
    return p


def till_receipt():
    p = P()
    w = .09
    pts = [(.0, .008), (.06, .004), (.12, .006), (.17, .018), (.2, .045), (.19, .068), (.17, .066)]
    for i in range(len(pts) - 1):
        (y0, z0), (y1, z1) = pts[i], pts[i + 1]
        p.box(0, -.1 + (y0 + y1) / 2, (z0 + z1) / 2 - .002, w, math.hypot(y1 - y0, z1 - z0) + .002, .004, PAPER, bev=0, rot=(math.atan2(z1 - z0, y1 - y0), 0, 0))
    for y, wd in ((-.082, .06), (-.06, .07), (-.04, .045), (-.018, .068), (.004, .055)):
        p.box(-(.07 - wd) / 2, y, .011 - (y + .1) * .03, wd, .007, .002, 0x8C8F98, bev=0)
    p.box(0, .034, .0095, .072, .014, .002, RED, bev=0)
    for i in range(5):
        p.prism(-.036 + i * .018, -.1, .0062, [(-.009, 0), (0, -.012), (.009, 0)], .004, PAPER, bev=0)
    return p


def mug_dev():
    p = P(); blue = 0x3F6FC0
    p.lathe(0, 0, 0, [(0, 0), (.062, 0), (.078, .014), (.082, .16), (.076, .167), (.068, .16), (.065, .13), (0, .13)], blue, n=18)
    p.cyl(0, 0, .13, .066, .012, CHOC, n=18, bev=0)
    p.tube([(-.072, 0, .132), (-.115, 0, .13), (-.135, 0, .095), (-.12, 0, .05), (-.072, 0, .04)], .017, blue, m=8)
    p.ring(0, 0, .04, .0805, .006, CREAM, n=18, m=6)
    p.prism(0, -.084, .082, star(.036), .006, YELLOW, bev=0, rot=(PI / 2, 0, 0))
    return p


def sign_tunde():
    """Origin = middle of the board, as in KeepsakeView; the chains go up to 0.4."""
    p = P()
    p.box(0, 0, -.21, 1.5, .07, .42, WOOD2, bev=.03)
    p.box(0, -.03, -.17, 1.38, .025, .34, CREAM, bev=.01)
    for x in (-.6, .6):
        for i in range(2):
            p.ring(x, 0, .24 + i * .07, .033, .009, STEEL2, rot=(PI / 2, 0, 0 if i else PI / 2), n=8, m=5)
        p.ring(x, 0, .385, .04, .012, BRASS, rot=(PI / 2, 0, 0), n=10, m=5)
    # a folded newspaper and bold bars for the name
    p.box(-.48, -.047, -.12, .24, .012, .24, WHITE, bev=.004, rot=(0, -.12, 0))
    p.box(-.48, -.056, .055, .18, .006, .03, INK, bev=0, rot=(0, -.12, 0))
    p.box(-.525, -.056, -.07, .075, .006, .085, 0x5B9CC4, bev=0, rot=(0, -.12, 0))
    for z in (-.06, -.02, .02):
        p.box(-.43, -.056, z, .07, .006, .014, 0x8C8F98, bev=0, rot=(0, -.12, 0))
    p.box(.14, -.047, .015, .72, .014, .09, RED, bev=.006)
    p.box(.14, -.047, -.11, .56, .014, .055, 0x2F6E52, bev=.006)
    for x in (-.645, .645):
        p.ball(x, -.045, -.0, .022, BRASS, n=8)
    return p


def easel_pip():
    p = P()
    for x in (-1, 1):
        p.tube([(x * .36, -.02, 0), (x * .06, .03, 1.38)], .026, WOOD, m=6)
    p.tube([(0, .42, 0), (0, .04, 1.3)], .024, WOOD2, m=6)
    p.box(0, -.04, .58, .9, .1, .05, WOOD2, bev=.012)
    p.box(0, -.045, .63, .8, .045, .62, PAPER, bev=.012)
    y = -.071
    p.box(0, y, .66, .72, .008, .56, 0xF7A45A, bev=0)
    p.box(0, y - .002, 1.06, .72, .008, .16, 0xF48A7A, bev=0)
    p.cyl(.18, y - .009, .905, .1, .008, YELLOW, rot=(PI / 2, 0, 0), n=18, bev=0)
    p.box(0, y - .008, .66, .72, .008, .24, 0x6E5A96, bev=0)
    # the little stand, painted
    p.box(-.12, y - .016, .72, .34, .008, .16, RED, bev=0)
    for i in range(5):
        p.box(-.26 + i * .07, y - .022, .9, .07, .008, .07, CREAM if i % 2 else RED, bev=0)
    p.box(-.12, y - .022, .77, .2, .008, .08, 0xFFE3A8, bev=0)
    p.ball(.19, y - .016, .755, .04, TEAL, sc=(1, .15, 1.4), n=10); p.ball(.19, y - .016, .835, .028, 0xF2C9A0, sc=(1, .15, 1), n=8)
    p.box(0, -.01, 1.27, .14, .09, .05, WOOD2, bev=.012)
    return p


def spatula_sal():
    """Origin as the KeepsakeView group: hook at +0.2, blade at -0.2, hangs just in front of the wall."""
    p = P()
    p.cyl(0, .02, .2, .035, .02, BRASS, rot=(PI / 2, 0, 0), n=12)
    p.tube([(0, .02, .21), (0, -.035, .21), (0, -.045, .235)], .01, BRASS, m=6)
    p.ring(0, -.03, .185, .028, .009, STEEL2, rot=(PI / 2, 0, 0), n=12, m=6)
    p.box(0, -.03, -.03, .055, .032, .19, WOOD2, bev=.014)
    for z in (.01, .11):
        p.cyl(0, -.048, z, .01, .006, BRASS, rot=(PI / 2, 0, 0), n=8, bev=0)
    p.box(0, -.03, -.13, .026, .016, .11, STEEL, bev=.006)
    p.prism(0, -.03, -.208, [(-.085, -.075), (.085, -.075), (.07, .045), (.022, .08), (-.022, .08), (-.07, .045)], .016, STEEL, bev=.005, rot=(PI / 2, 0, 0))
    for x in (-.035, 0, .035):
        p.box(x, -.039, -.265, .013, .004, .08, 0x6B7183, bev=0)
    return p


def lantern_nina():
    p = P(); iron = 0x2F6E62
    p.cyl(0, 0, 0, .1, .04, iron, n=8)
    p.lathe(0, 0, .04, [(0, 0), (.062, 0), (.085, .06), (.085, .14), (.062, .2), (0, .2)], 0xFFD98A, n=16, glow=True)
    for i in range(4):
        a = i * PI / 2 + PI / 4
        c, s = math.cos(a), math.sin(a)
        p.tube([(.08 * c, .08 * s, .035), (.096 * c, .096 * s, .14), (.08 * c, .08 * s, .245)], .008, iron, m=5)
    p.cyl(0, 0, .235, .1, .025, iron, n=8)
    p.lathe(0, 0, .258, [(.092, 0), (.05, .035), (.022, .045), (0, .048)], iron, n=8)
    p.tube([(-.065, 0, .275), (-.045, 0, .34), (0, 0, .36), (.045, 0, .34), (.065, 0, .275)], .008, BRASS, m=6)
    p.ball(0, -.074, .14, .022, ORANGE, sc=(1, .7, 1.7), n=8, glow=True)
    return p


def puddle():
    p = P(); rnd = random.Random(7)
    pts = []
    for i in range(28):
        a = 2 * PI * i / 28
        r = .36 + .045 * math.sin(3 * a + 1) + .03 * math.sin(5 * a)
        pts.append((r * math.cos(a), r * math.sin(a)))
    p.prism(0, 0, 0, pts, .009, 0x8A5A34, bev=.004)
    p.prism(.02, -.02, .004, [(x * .62, y * .58) for x, y in pts], .007, 0x74492B, bev=.002)
    for x, y, r in ((.43, .17, .03), (-.34, -.24, .032), (-.4, .08, .022)):
        p.cyl(x, y, 0, r, .007, 0x8A5A34, n=12, bev=.003)
    p.ball(-.1, .08, .011, .055, 0xD9B48A, sc=(1.4, .6, .03), rot=(0, 0, .5), n=10)
    return p


def scrap_a():
    """A crumpled napkin."""
    p = P(); rnd = random.Random(11)
    p.ball(0, 0, .035, .05, PAPER, n=8, sc=(1.1, 1, .8))
    for o in p.parts:
        for v in o.data.vertices:
            v.co *= 1 + rnd.uniform(-.28, .22)
        for f in o.data.polygons:
            f.use_smooth = False
    p.prism(.045, -.02, 0, [(-.05, -.04), (.055, -.05), (.07, .03), (.005, .055), (-.04, .025)], .006, 0xF2EBDC, bev=0, rot=(0, 0, .3))
    p.box(.075, -.035, .005, .045, .009, .002, RED, bev=0, rot=(0, 0, .5))
    return p


def scrap_b():
    """A dropped cup lid and a bent straw."""
    p = P()
    p.lathe(0, 0, 0, [(.075, 0), (.072, .012), (.055, .015), (.05, .03), (.03, .034), (0, .034)], WHITE, n=16)
    p.cyl(.018, -.018, .033, .012, .004, RED, n=8, bev=0)
    p.tube([(-.11, -.05, .008), (-.02, -.085, .008), (.07, -.075, .008), (.105, -.045, .008)], .008, RED, m=6)
    return p


def trophy():
    p = P(); gold, gold2 = 0xFFC63D, 0xE8A22C
    p.box(0, 0, 0, .46, .4, .1, WOOD2, bev=.025)
    p.box(0, 0, .09, .36, .31, .17, WOOD, bev=.02)
    p.box(0, -.158, .125, .22, .012, .1, gold, bev=.006)
    p.box(0, -.166, .165, .14, .004, .016, gold2, bev=0)
    p.lathe(0, 0, .25, [(0, 0), (.14, 0), (.13, .04), (.05, .08), (.045, .16), (.075, .19), (.05, .22), (.11, .25), (.22, .34), (.27, .5), (.285, .68), (.3, .7), (.29, .72), (.25, .7), (.23, .66), (0, .66)], gold, n=20)
    for s in (-1, 1):
        p.tube([(s * .27, 0, .9), (s * .38, 0, .92), (s * .42, 0, .83), (s * .39, 0, .72), (s * .3, 0, .64), (s * .21, 0, .6)], .03, gold, m=8)
    p.prism(0, -.29, .73, star(.135), .035, CREAM, bev=.008, rot=(PI / 2, 0, 0))
    p.ring(0, 0, .9, .284, .012, gold2, n=24, m=6)
    return p


# ---- step 9.1: things in the hand. The origin is where the hand holds them; long things point up (+z), things you read face the holder (+Y).

def fork():
    p = P()
    p.tube([(0, 0, -.05), (0, 0, .085)], .0075, STEEL, m=6)
    p.box(0, 0, .08, .036, .009, .03, STEEL, bev=.004)
    for x in (-.0135, 0, .0135): p.box(x, 0, .105, .007, .008, .05, STEEL, bev=.002)
    p.ball(0, 0, .15, .02, 0xE9A857, sc=(1.1, .9, .8), n=10)      # a bite on it
    return p


def knife():
    p = P()
    p.box(0, 0, -.06, .022, .03, .11, WOOD2, bev=.008)
    p.prism(0, 0, .05, [(-.02, 0), (.028, 0), (.028, .1), (-.02, .16)], .007, STEEL, bev=.002, rot=(PI / 2, 0, PI / 2))
    return p


def spatula():
    p = P()
    p.tube([(0, 0, -.07), (0, 0, .06)], .014, WOOD2, m=8)
    p.tube([(0, 0, .06), (0, 0, .2)], .008, STEEL2, m=6)
    p.box(0, .004, .19, .085, .008, .10, STEEL, bev=.004)
    for x in (-.022, 0, .022): p.box(x, .0045, .215, .008, .0095, .05, DARK, bev=0)
    return p


def ladle():
    p = P()
    p.tube([(0, 0, -.09), (0, 0, .23)], .011, WOOD, m=8)
    p.ball(0, 0, .25, .042, WOOD, sc=(1, .55, 1.25), n=14)
    return p


def fry_basket():
    p = P()
    p.tube([(0, .05, 0), (0, -.10, 0)], .016, RED, m=8)
    p.tube([(0, -.10, 0), (0, -.17, -.01)], .009, STEEL2, m=6)
    y, w, d, h = -.27, .17, .2, .1
    for z in (-.01, -h):
        for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            p.tube([(a[0] * w / 2, y + a[1] * d / 2, z), (b[0] * w / 2, y + b[1] * d / 2, z)], .008, STEEL2, m=4)
    for i in range(4):
        x = (i - 1.5) * w / 3
        for s in (-1, 1): p.tube([(x, y + s * d / 2, -.01), (x, y + s * d / 2, -h)], .005, STEEL2, m=4)
        q = y + (i - 1.5) * d / 3
        for s in (-1, 1): p.tube([(s * w / 2, q, -.01), (s * w / 2, q, -h)], .005, STEEL2, m=4)
    rnd = random.Random(3)
    for i in range(14):
        p.box(rnd.uniform(-.055, .055), y + rnd.uniform(-.07, .07), -h + .01 + (i % 4) * .02, .017, .085, .017, YELLOW if i % 3 else 0xF6BE45, bev=0, rot=(rnd.uniform(-.5, .5), 0, rnd.uniform(0, 3)))
    return p


def jug():
    """The handle is at the origin, the body to its left (+x), like a jug in the right hand."""
    p = P()
    p.lathe(.095, 0, -.1, [(0, 0), (.05, 0), (.062, .02), (.06, .1), (.045, .15), (.05, .19), (.04, .19), (.036, .15), (.036, .14), (0, .14)], TEAL, n=18)
    p.cyl(.095, 0, .035, .037, .006, YELLOW, n=16, bev=0)
    p.tube([(.05, 0, .05), (.01, 0, .05), (-.004, 0, .02), (-.004, 0, -.03), (.01, 0, -.055), (.045, 0, -.055)], .009, TEAL, m=7)
    return p


def newspaper():
    """Open and upright: the two halves fold away from the reader. Origin = the middle of the bottom edge."""
    p = P()
    for s in (-1, 1):
        c, k = s * .135, s * .22
        p.box(c, -.03, 0, .275, .008, .36, 0xF4EFE3, bev=.002, rot=(0, 0, k))
        def on(u, z, w, h, col, side):   # a block printed on this half: u = across, side = +1 reader's side
            n = side * .0052; p.box(c + math.cos(k) * u - math.sin(k) * n, -.03 + math.sin(k) * u + math.cos(k) * n, z, w, .0015, h, col, bev=0, rot=(0, 0, k))
        for side in (-1, 1):
            on(0, .30, .22, .03, INK, side)
            on(-.055, .17, .10, .11, 0x9FB4C4 if s * side > 0 else 0xD9B48A, side)
            for i in range(5): on(.055, .27 - i * .025, .09, .007, 0xA9A396, side)
            for i in range(5): on(0, .14 - i * .025, .21, .007, 0xA9A396, side)
    return p


def notepad():
    p = P()
    p.box(0, -.006, 0, .12, .012, .16, TEAL, bev=.004)
    p.box(0, .002, .006, .108, .008, .14, PAPER, bev=.002)
    for i in range(4): p.box(-.01, .0062, .115 - i * .026, .07, .0015, .006, 0x8C8F98, bev=0)
    for i in range(5): p.ring(-.04 + i * .02, 0, .16, .008, .003, STEEL2, rot=(0, PI / 2, 0), n=8, m=5)
    return p


def clipboard_hand():
    p = P()
    p.box(0, 0, -.04, .27, .022, .35, 0xA8703F, bev=.012)
    p.box(0, .0135, -.02, .22, .008, .29, PAPER, bev=.003)
    p.box(0, .02, .285, .11, .018, .045, STEEL2, bev=.008)
    for i, w in enumerate((.11, .15, .15, .12)):
        z = .235 - i * .057
        p.box(.08, .0185, z, .025, .003, .025, GREEN if i < 2 else 0xD9D2C6, bev=0)
        p.box(.055 - w / 2, .0185, z + .007, w, .003, .012, 0x8C8F98, bev=0)
    return p


def line_spot():
    """A round sticker on the ground with two shoe prints: where the next person in the line stands. The toes point to -Y."""
    p = P()
    p.cyl(0, 0, 0, .33, .006, WHITE, n=32, bev=0); p.cyl(0, 0, .004, .30, .006, WHITE, n=32, bev=0, tint=True)
    for s in (-1, 1):
        p.cyl(s * .085, -.06, .008, .055, .006, WHITE, n=16, bev=0, sc=(1, 1.7, 1)); p.cyl(s * .085, .10, .008, .046, .006, WHITE, n=14, bev=0)
    return p


MODELS = {f.__name__: f for f in (
    umbrella, umbrella_small, clipboard, phone, pigeon, cards, fries_hand, tray, courier_bag, paper_bag, brand_cup, brand_bag, tablet, till_receipt,
    mug_dev, sign_tunde, easel_pip, spatula_sal, lantern_nina, puddle, scrap_a, scrap_b, trophy,
    line_spot, fork, knife, spatula, ladle, fry_basket, jug, newspaper, notepad, clipboard_hand)}
