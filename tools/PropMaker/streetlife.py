"""What fills the streets (step 12.6): flower beds, bikes, stalls and what belongs to each city, and the street lamp of each city (step 12.2).
Front = -Y, Blender +x = Unity -x. A lamp's glass hangs where the KayKit one hangs (0.74 m along Unity +x, 4.03 m up), so the lights fit all of them."""
from street import *

from cities import SNOW, GOLD, IRON
FOLDER, SCALE, ICONS, LIMIT = 'Street', 1.0, None, 10000
PETALS = (0xFF7A8A, 0xFFD25E, 0xFF9BD2, 0xFFFFFF, 0xB79AF0)
BULB = 0xFFE3A0


def _blooms(p, x, y, z, w, d, n, seed, cols=PETALS):
    r = random.Random(seed)
    for i in range(n):
        a, b = x + r.uniform(-w, w) / 2, y + r.uniform(-d, d) / 2; h = r.uniform(.12, .26)
        p.ball(a, b, z + h * .5, .11, GREENS[i % 3], n=7); p.ball(a, b, z + h + .06, .085, cols[(i * 7) % len(cols)], sc=(1, 1, .7), n=8)


def flower_bed_a():
    """A round bed with a ring of stones and a little tree-shaped bush."""
    p = P(); p.cyl(0, 0, 0, .98, .14, 0x7A5230, n=24)
    for i in range(16): a = i * PI / 8; p.box(1.02 * math.cos(a), 1.02 * math.sin(a), 0, .36, .22, .2, (0xD9D2C4, 0xC9C0B0)[i % 2], bev=.05, seg=1, rot=(0, 0, a + PI / 2))
    r = random.Random(3)
    for ring, n, c in ((.75, 14, 0xFF7A8A), (.5, 10, 0xFFD25E), (.28, 6, 0xFFFFFF)):
        for i in range(n): a = i * 2 * PI / n + ring; x, y = ring * math.cos(a), ring * math.sin(a); p.ball(x, y, .2, .12, GREENS[i % 3], n=7); p.ball(x, y, .33 + r.uniform(0, .05), .095, c, sc=(1, 1, .75), n=8)
    p.ball(0, 0, .5, .26, 0x5BA552, n=12); p.ball(0, 0, .8, .17, 0x7FC66A, n=10)
    return p


def flower_bed_b():
    """A long wooden trough full of flowers."""
    p = P(); p.box(0, 0, .04, 2.2, .56, .36, WOOD, bev=.03); p.box(0, 0, .36, 2.3, .66, .06, WOOD3, bev=.02); p.box(0, 0, .4, 2.05, .44, .04, 0x5E3B2A, bev=0)
    for x in (-.85, .85): p.box(x, 0, 0, .2, .5, .06, WOOD2, bev=0)
    _blooms(p, 0, 0, .42, 1.95, .34, 26, 5); return p


def _bike(p, x, y, c, rz=0, basket=True):
    q = P(); T = 0x2F3440
    for wy in (-.5, .5): q.ring(0, wy, .33, .3, .035, T, rot=(0, PI / 2, 0), n=18, m=5); q.ring(0, wy, .33, .26, .012, 0xE8EDF2, rot=(0, PI / 2, 0), n=16, m=4); q.cyl(0, wy, .31, .04, .05, STEEL2, n=8, bev=0, rot=(0, PI / 2, 0))
    for a, b in (((0, .5, .33), (0, .22, .72)), ((0, .5, .33), (0, .08, .33)), ((0, .08, .33), (0, .24, .8)), ((0, .08, .33), (0, -.34, .7)), ((0, .22, .72), (0, -.34, .74)), ((0, -.5, .33), (0, -.32, .92))): q.tube([a, b], .028, c, m=6)
    q.box(0, .27, .82, .14, .26, .07, 0x5E3B2A, bev=.03); q.tube([(-.24, -.24, .95), (-.12, -.33, .95), (.12, -.33, .95), (.24, -.24, .95)], .022, STEEL2, m=6)
    if basket: q.box(0, -.52, .7, .3, .24, .2, WOOD3, bev=.02); [q.ball(-.08 + i * .08, -.52, .93, .07, PETALS[i], n=7) for i in range(3)]
    return p.join(q, x, y, 0, rz)


def bike_rack():
    p = P()
    for i, c in enumerate((RED, TEAL, 0xFFC63D)): _bike(p, -.75 + i * .75, 0, c, basket=i != 1)
    for i in range(4): p.tube([(-1.12 + i * .75, -.72, 0), (-1.12 + i * .75, -.72, .55), (-1.12 + i * .75, -.3, .55), (-1.12 + i * .75, -.3, 0)], .03, STEEL, m=6)
    p.box(0, -.51, .0, 2.5, .5, .03, 0x8E9AA5, bev=0); return p


def bike_lean():
    """One bike with a flower basket, on its stand."""
    p = _bike(P(), 0, 0, 0x5B9BD5); p.tube([(0, .1, .33), (.2, .16, .02)], .02, STEEL2, m=5); return p


def stall_flower():
    """A flower seller's stall: steps full of buckets under a striped cloth."""
    p = P()
    for k in range(3): p.box(0, -.35 + k * .34, 0, 2.3, .34, .28 + k * .26, (WOOD3, WOOD)[k % 2], bev=.02)
    r = random.Random(4)
    for k in range(3):
        for i in range(5):
            x, y, z = -.9 + i * .45, -.35 + k * .34, .28 + k * .26; c = PETALS[(i * 2 + k) % 5]
            p.cyl(x, y, z, .1, .22, (0x9FB6C2, 0xC9D1D8)[i % 2], r2=.13, n=10, bev=0); p.ball(x, y, z + .28, .15, 0x5BA552, n=8)
            for j in range(5): a = j * 1.26; p.ball(x + .1 * math.cos(a), y + .1 * math.sin(a), z + .4 + r.uniform(-.02, .03), .065, c, n=7)
    for x in (-1.2, 1.2): p.cyl(x, .5, 0, .045, 2.3, WOOD2, n=8); p.cyl(x, -.55, 0, .035, 2.0, WOOD2, n=8)
    awning(p, 0, .6, 2.36, 2.7, 1.35, .34, 9, TINTW, 0xFFFFFF, tint1=True)
    for i in range(6): p.ball(-1.1 + i * .44, -.62, 1.86, .05, BULB, n=7, glow=True)
    return p


def stall_fruit():
    """A greengrocer's stall with slanting crates and hanging bulbs."""
    p = P(); p.box(0, .1, 0, 2.4, .8, .62, WOOD, bev=.02); [p.box(-1.0 + i * .4, -.31, .05, .32, .03, .5, 0xB77A45, bev=0) for i in range(6)]
    kinds = (0xE2574C, 0xF08A3C, 0xFFD25E, 0x74B84C, 0x8E5AA8)
    for i, c in enumerate(kinds):
        x = -.94 + i * .47
        for row in range(2):
            y, z = -.12 + row * .4, .66 + row * .16; p.box(x, y, z, .44, .38, .12, WOOD3, bev=.01, rot=(.3, 0, 0))
            for a in range(3):
                for b in range(3): p.ball(x - .13 + a * .13, y - .12 + b * .12, z + .1 + b * .037 + .02, .072, kinds[(i + row) % 5], n=7)
    for x in (-1.2, 1.2): p.cyl(x, .5, 0, .045, 2.3, WOOD2, n=8); p.cyl(x, -.5, 0, .035, 2.0, WOOD2, n=8)
    awning(p, 0, .6, 2.36, 2.7, 1.3, .34, 9, TINTW, 0xFFFFFF, tint1=True); p.box(.0, -.56, 1.48, .8, .05, .28, 0x2F4A42, bev=.02); p.box(0, -.59, 1.57, .5, .02, .06, 0xF6F3E6, bev=0)
    for x in (-.8, .8): p.ball(x, -.3, 1.78, .075, BULB, n=8, glow=True)
    return p


def news_kiosk():
    """A round green newspaper kiosk with a lit band."""
    p = P(); G = 0x2F6B5C; p.cyl(0, 0, 0, 1.0, .12, 0xC9C0B0, n=8, bev=0); p.cyl(0, 0, .12, .86, .85, G, n=8, bev=.02); p.cyl(0, .06, .97, .74, 1.0, 0x3F3428, n=8, bev=0)
    for i in range(8): p.box(.8 * math.cos(i * PI / 4), .8 * math.sin(i * PI / 4), .95, .08, .08, 1.1, G, bev=0)
    p.cyl(0, 0, 2.0, .92, .3, BULB, n=8, bev=0, glow=True); p.lathe(0, 0, 2.3, [(1.12, 0), (1.05, .1), (.5, .42), (.14, .62), (0, .64)], G, n=8); p.ball(0, 0, 3.0, .11, GOLD, n=10)
    p.box(0, -.86, .92, 1.0, .3, .06, WOOD3, bev=.02)
    for i in range(4): p.box(-.36 + i * .24, -.86, .98, .2, .24, .05 + .03 * (i % 2), (0xFFFFFF, RED, 0xFFD25E, 0x5B9BD5)[i], bev=0)
    for s in (-1, 1): p.box(s * .62, -.68, .25, .42, .04, .55, (0xFFF3DC, 0xFFD9DE)[s > 0], bev=0, rot=(0, 0, s * .785))
    return p


def post_box():
    p = P(); p.box(0, 0, 0, .5, .42, .12, DARK, bev=.02); p.box(0, 0, .12, .44, .36, .82, 0x3E78B8, bev=.04); p.cyl(0, 0, .72, .22, .36, 0x3E78B8, n=18, bev=0, rot=(PI / 2, 0, 0)); p.box(0, -.19, .78, .28, .03, .05, 0x22344A, bev=0); p.box(0, -.19, .4, .24, .02, .18, 0xFFFFFF, bev=0); return p


def picnic():
    """A checked blanket with a basket, a melon and cushions."""
    p = P(); n = 6
    for i in range(n):
        for j in range(n): p.box(-.75 + i * .3, -.75 + j * .3, 0, .3, .3, .03, (0xE2574C, 0xFFFFFF, 0xF5A79F)[0 if i % 2 and j % 2 else 1 if not (i % 2 or j % 2) else 2], bev=0)
    p.box(.35, .35, .03, .6, .4, .26, WOOD3, bev=.04); p.tube([(.08, .35, .28), (.12, .35, .5), (.35, .35, .58), (.58, .35, .5), (.62, .35, .28)], .025, WOOD2, m=6)
    p.ball(-.4, .3, .17, .16, 0x5BA552, sc=(1.25, 1, 1), n=14); p.cyl(-.3, -.35, .03, .17, .02, 0xFFFFFF, n=16, bev=0); [p.ball(-.36 + i * .1, -.35, .09, .05, (RED, GOLD, RED)[i], n=8) for i in range(3)]; p.box(.45, -.42, .03, .42, .42, .14, 0x5B9BD5, bev=.06); return p


def festoon():
    """Bulbs on a sagging wire between two street lamps 9 m apart; hangs from its two ends, 3.7 m up."""
    p = P(); f = lambda t: 3.7 - .62 * (1 - (2 * t - 1) ** 2); p.tube([(-4.5 + 9 * i / 18, 0, f(i / 18)) for i in range(19)], .014, DARK, m=4)
    for i in range(17): t = (i + 1) / 18; p.cyl(-4.5 + 9 * t, 0, f(t) - .07, .028, .07, DARK, n=6, bev=0); p.ball(-4.5 + 9 * t, 0, f(t) - .13, .075, BULB, n=8, glow=True)
    return p


# ---- one or two things per city
def life_portsol_a():
    """A rack of surfboards."""
    p = P(); [p.box(s * 1.0, .1, 0, .09, .5, 1.1, WOOD, bev=.02) for s in (-1, 1)]; p.box(0, .1, .95, 2.1, .08, .08, WOOD, bev=.02); p.box(0, .1, .3, 2.1, .08, .08, WOOD, bev=.02)
    for i, (c, d) in enumerate(((RED, 0xFFFFFF), (0x4FB3BF, 0xFFD25E), (0xFFD25E, RED), (0xFF9BD2, 0xFFFFFF))):
        o = [(.23 * math.cos(a) * (1 if abs(math.sin(a)) < .9 else .9), 1.08 * math.sin(a)) for a in [k * PI / 8 for k in range(16)]]
        p.prism(-.72 + i * .48, -.02, 1.05, o, .07, c, rot=(PI / 2 - .12, 0, 0)); p.box(-.72 + i * .48, -.07, .25, .07, .03, 1.7, d, bev=0, rot=(-.12, 0, 0))
    return p


def life_portsol_b():
    """An ice cream cart."""
    p = P(); p.box(0, 0, .32, 1.4, .72, .7, 0xFFFFFF, bev=.05); p.box(0, -.02, .36, 1.42, .72, .18, 0xFF9BD2, bev=.03); p.box(0, 0, 1.0, 1.5, .8, .07, 0x9FDCD0, bev=.02)
    for x in (-.45, .45): wheel(p, x, -.38, .3)
    for i, c in enumerate((0xFF9BD2, 0xFFF3DC, 0x9C6B4A, 0x9FDCD0)): p.cyl(-.48 + i * .32, 0, 1.05, .13, .06, STEEL, n=14, bev=0); p.ball(-.48 + i * .32, 0, 1.13, .12, c, n=12)
    p.cyl(0, .28, 1.05, .03, 1.3, 0xFFFFFF, n=8, bev=0)
    for i in range(8): q = i * PI / 4; p.prism(0, .28, 2.2, [(0, 0), (1.05 * math.cos(q), 1.05 * math.sin(q)), (1.05 * math.cos(q + PI / 4), 1.05 * math.sin(q + PI / 4))], .05, 0xFF9BD2 if i % 2 else 0xFFFFFF, bev=0)
    p.lathe(0, .28, 2.24, [(1.04, 0), (0, .34)], 0xFF9BD2, n=8); p.lathe(.9, -.1, 0, [(0, 0), (.24, .75), (0, .75)], 0xE0A25A, n=12); p.ball(.9, -.1, .9, .27, 0xFFC4D2, n=14); p.ball(.9, -.1, 1.2, .1, RED, n=8); return p


def life_kirabashi_a():
    """Two lit drink machines and a bin."""
    p = P()
    for x, c in ((-.52, RED), (.48, 0xF4F6FA)):
        p.box(x, 0, 0, .92, .72, 1.9, c, bev=.05); p.box(x, -.35, .82, .74, .05, .9, 0xCFF4FA, bev=.01, glow=True); p.box(x, -.37, .22, .5, .04, .2, DARK, bev=0)
        for r in range(3):
            for k in range(5): p.cyl(x - .28 + k * .14, -.4, .88 + r * .28, .045, .17, (RED, 0x74B84C, GOLD, 0x5B9BD5, 0xFF7AC2)[(k + r) % 5], n=8, bev=0)
    p.cyl(1.25, 0, 0, .2, .8, 0x5B9BD5, n=14); p.cyl(1.25, 0, .8, .14, .02, DARK, n=12, bev=0); return p


def life_kirabashi_b():
    """A noodle cart with a cloth, two stools and a red lantern."""
    p = P(); p.box(0, 0, .35, 1.9, .8, .6, 0x8A4A32, bev=.03); p.box(0, -.05, .95, 2.1, 1.0, .07, WOOD3, bev=.02); [wheel(p, x, -.42, .32) for x in (-.6, .6)]
    for x in (-.92, .92): p.cyl(x, .35, .95, .04, 1.25, 0x5E3B2A, n=8, bev=0); p.cyl(x, -.4, .95, .04, 1.15, 0x5E3B2A, n=8, bev=0)
    p.box(0, 0, 2.12, 2.4, 1.4, .1, 0x4B5470, bev=.03, rot=(.1, 0, 0)); [p.box(-.72 + i * .48, -.55, 1.68, .45, .03, .38, (0x33507A, 0xF4F6FA)[i % 2], bev=0) for i in range(4)]
    p.cyl(-.4, .1, 1.02, .24, .26, STEEL, n=16); [p.lathe(.25 + i * .32, -.1, 1.02, [(0, 0), (.07, 0), (.13, .09), (0, .08)], 0xFFF3DC, n=12) for i in range(2)]
    p.ball(1.15, -.45, 1.75, .19, 0xFF6A4C, sc=(1, 1, 1.25), n=14, glow=True); p.cyl(1.15, -.45, 1.98, .07, .05, DARK, n=8, bev=0); p.tube([(.92, -.4, 2.06), (1.15, -.45, 2.04)], .015, DARK, m=4)
    for x in (-.45, .45): p.cyl(x, -.95, 0, .05, .45, DARK, n=8, bev=0); p.cyl(x, -.95, .45, .18, .07, RED, n=14)
    return p


def life_alpenhof_a():
    """A small wooden hut that sells hot punch."""
    p = P(); p.lathe(0, 0, 0, [(0, .06), (1.4, .05), (1.7, 0)], SNOW, n=20); p.box(0, .1, .04, 2.1, 1.3, .95, 0x94623E, bev=.03); [p.box(0, -.56, .2 + i * .25, 2.12, .03, .04, 0x5E3B2A, bev=0) for i in range(3)]
    p.box(0, .68, .95, 2.1, .12, 1.1, 0x7E5230, bev=.02); [p.box(s * .99, .1, .95, .12, 1.3, 1.1, 0x94623E, bev=.02) for s in (-1, 1)]; p.box(0, -.62, .98, 2.2, .34, .07, WOOD3, bev=.02); p.box(0, .58, 1.1, 1.7, .05, .7, 0xFFD9A0, bev=0, glow=True)
    a = .62
    for s in (-1, 1): p.box(s * .62, 0, 2.32, 1.62, 1.9, .1, 0x5E3B2A, bev=.02, rot=(0, s * a, 0)); p.box(s * .6, 0, 2.44, 1.55, 1.8, .16, SNOW, bev=.06, rot=(0, s * a, 0))
    p.prism(0, -.5, 2.05, [(-1.0, -.0), (1.0, 0), (0, .72)], .1, 0x94623E, rot=(PI / 2, 0, 0), bev=0); p.cyl(-.5, .0, 1.05, .2, .26, 0xC47A3C, n=14)
    for i in range(3): p.cyl(.1 + i * .24, -.62, 1.05, .06, .12, (RED, 0xFFFFFF, 0x3F7F5A)[i], n=8, bev=0)
    for i in range(7): p.ball(-.96 + i * .32, -.96, 1.88 + .11 * (3 - abs(3 - i)) * 1.9, .05, BULB, n=7, glow=True)
    return p


def life_alpenhof_b():
    """A sled with presents beside a small lit fir."""
    p = P(); p.lathe(.1, 0, 0, [(0, .05), (1.1, .04), (1.4, 0)], SNOW, n=18); p.cyl(-.7, .1, 0, .08, .3, TRUNK, n=8)
    for z, r, h in ((.25, .5, .6), (.62, .4, .55), (.98, .28, .5)): p.lathe(-.7, .1, z, [(0, .04), (r, 0), (r * .92, .1), (0, h)], 0x2F7A55, n=14); [p.ball(-.7 + r * .95 * math.cos(i * 1.05 + z), .1 + r * .95 * math.sin(i * 1.05 + z), z + .07, .045, (BULB, 0xFF7A5C)[i % 2], n=6, glow=True) for i in range(6)]
    p.ball(-.7, .1, 1.52, .09, GOLD, n=8, glow=True)
    for y in (-.22, .22): p.tube([(-.05, y, .08), (1.15, y, .08), (1.35, y, .22), (1.3, y, .4)], .03, RED, m=6); [p.box(x, y, .08, .05, .05, .2, WOOD2, bev=0) for x in (.2, .9)]
    [p.box(.55, -.2 + i * .2, .28, 1.2, .15, .04, WOOD3, bev=.01) for i in range(3)]; p.box(.3, 0, .32, .42, .4, .34, 0x3E6FA0, bev=.03); p.box(.3, 0, .32, .1, .42, .35, GOLD, bev=0); p.box(.8, .02, .32, .34, .34, .26, RED, bev=.03); p.box(.8, .02, .32, .08, .36, .27, 0xFFFFFF, bev=0); return p


def life_bellacosta_a():
    """A mint scooter with a crate of lemons."""
    p = P(); M = 0x8FD6BE
    for y in (-.62, .55): p.ring(0, y, .24, .18, .07, TYRE, rot=(0, PI / 2, 0), n=16, m=7); p.cyl(0, y, .2, .11, .09, 0xF4F6FA, n=12, bev=0, rot=(0, PI / 2, 0))
    p.box(0, .42, .26, .42, .8, .42, M, bev=.14); p.box(0, -.12, .2, .4, .55, .08, M, bev=.03); p.box(0, -.42, .22, .46, .1, .72, M, bev=.05, rot=(-.2, 0, 0)); p.ball(0, -.62, .42, .17, M, sc=(.8, 1.3, 1), n=12)
    p.box(0, .3, .68, .34, .68, .12, 0x8E5A35, bev=.05); p.tube([(0, -.46, .85), (0, -.42, 1.02)], .04, M, m=8); p.tube([(-.32, -.36, 1.08), (0, -.46, 1.04), (.32, -.36, 1.08)], .03, STEEL2, m=6); p.ball(0, -.53, 1.0, .1, 0xFFF3C9, n=10, glow=True)
    p.box(0, .82, .7, .46, .34, .22, WOOD3, bev=.02); [p.ball(-.13 + (i % 3) * .13, .75 + (i // 3) * .14, .94, .075, 0xFFDD3C, n=8) for i in range(6)]; return p


def life_bellacosta_b():
    """A café table for two under vines, with big clay pots."""
    p = P()
    for x in (-1.1, 1.1):
        for y in (-.7, .7): p.box(x, y, 0, .1, .1, 2.2, 0xF6E3C0, bev=.02)
    for y in (-.7, .7): p.box(0, y, 2.2, 2.6, .1, .1, 0x8E5A35, bev=.02)
    for i in range(6): p.box(-1.1 + i * .44, 0, 2.3, .07, 1.8, .07, 0x8E5A35, bev=0)
    r = random.Random(8)
    for i in range(24): p.ball(r.uniform(-1.2, 1.2), r.uniform(-.8, .8), 2.4 + r.uniform(-.04, .08), r.uniform(.14, .24), (0x5F9A50, 0x74AE5C, 0x4F8A48)[i % 3], sc=(1, 1, .6), n=8)
    for i in range(6): x, y = r.uniform(-1, 1), -.72; [p.ball(x + (k % 2) * .06, y, 2.16 - k * .07, .055, 0x8E5AA8, n=6) for k in range(4)]
    p.cyl(0, 0, .02, .05, .7, DARK, n=8, bev=0); p.cyl(0, 0, .72, .42, .05, 0xFFFFFF, n=20); p.cyl(0, 0, 0, .25, .04, DARK, n=14, bev=0); p.lathe(0, 0, .77, [(0, 0), (.05, 0), (.05, .16), (.02, .22), (.02, .28), (0, .28)], 0x4F8A48, n=10)
    for s in (-1, 1): p.box(s * .68, 0, .4, .38, .38, .06, 0x3E7FA0, bev=.02); p.box(s * .86, 0, .44, .05, .38, .42, 0x3E7FA0, bev=.02); [p.box(s * .68 + a * .15, b * .15, 0, .04, .04, .4, DARK, bev=0) for a in (-1, 1) for b in (-1, 1)]
    for s in (-1, 1): p.ball(s * .5, -.7, 2.02, .06, BULB, n=8, glow=True)
    return p


def life_rivermouth_a():
    """Barrels and stools in front of a pub, with a chalk board."""
    p = P()
    for x in (-.8, .8):
        p.lathe(x, .1, 0, [(0, 0), (.28, 0), (.36, .3), (.36, .55), (.28, .85), (0, .85)], 0x9A6238, n=16); [p.lathe(x, .1, z, [(r, 0), (r, .06)], 0x4D5B64, n=16) for z, r in ((.12, .325), (.66, .345))]; p.cyl(x, .1, .85, .42, .05, WOOD3, n=18)
        for s in (-1, 1): p.cyl(x + s * .1, .1 - .1 * s, .9, .06, .16, 0xE0A23C, n=10, bev=0); p.cyl(x + s * .1, .1 - .1 * s, 1.06, .065, .04, 0xFFF8EA, n=10, bev=0)
        q = x * 1.6; p.cyl(q, -.4, 0, .04, .5, DARK, n=6, bev=0); p.cyl(q, -.4, .5, .16, .06, 0x2F5A48, n=12)
    p.box(0, -.45, .02, .62, .06, 1.0, WOOD2, bev=.02, rot=(-.16, 0, 0)); p.box(0, -.49, .12, .5, .05, .78, 0x2F4A42, bev=0, rot=(-.16, 0, 0)); [p.box(0, -.545 + i * .032, .36 + i * .18, .34 - .06 * i, .02, .05, 0xF6F3E6, bev=0) for i in range(3)]; return p


def life_rivermouth_b():
    """A narrow boat's flower cart: a painted barrow with milk churns."""
    p = P(); G = 0x33507A; p.box(0, 0, .36, 1.5, .74, .4, G, bev=.03); p.box(0, -.385, .46, 1.2, .02, .2, 0xE0AE4A, bev=0); p.box(0, -.395, .49, 1.12, .02, .14, RED, bev=0); [wheel(p, x, -.4, .28) for x in (-.42, .42)]
    p.tube([(-.75, -.28, .6), (-1.35, -.28, .72)], .035, WOOD, m=6); p.tube([(-.75, .28, .6), (-1.35, .28, .72)], .035, WOOD, m=6); _blooms(p, 0, 0, .74, 1.3, .56, 24, 9, (0xFF9BD2, 0xFFFFFF, 0xB79AF0, RED))
    for x, s in ((1.15, 1), (1.5, .8)): p.lathe(x, .05, 0, [(0, 0), (.19 * s, 0), (.2 * s, .5 * s), (.11 * s, .64 * s), (.14 * s, .74 * s), (0, .76 * s)], 0xC9D1D8, n=14)
    return p


# ---- a street lamp for each city: the glass at x -0.74, z 4.03
def lamp_portsol():
    p = P(); p.cyl(0, 0, 0, .2, .3, 0x4FB3BF, n=14); p.cyl(0, 0, .3, .075, 3.9, 0xFFFFFF, r2=.055, n=12); p.tube([(0, 0, 4.1), (-.08, 0, 4.42), (-.38, 0, 4.58), (-.68, 0, 4.48), (-.74, 0, 4.3)], .045, 0xFFFFFF, m=8)
    p.cyl(-.74, 0, 4.2, .16, .1, 0x4FB3BF, n=14); p.ball(-.74, 0, 4.05, .21, 0xFFF0C8, n=16, glow=True); [p.box(0, 0, 1.2 + i * .55, .17, .17, .12, 0xE4573D, bev=0) for i in range(3)]; return p


def lamp_kirabashi():
    p = P(); D = 0x3D3470; p.box(0, 0, 0, .36, .36, .3, 0x8E8AA0, bev=.03); p.box(0, 0, .3, .13, .13, 4.2, D, bev=.02); p.box(-.38, 0, 4.42, 1.15, .1, .1, D, bev=.02); p.box(-.2, 0, 4.12, .42, .07, .07, D, bev=0, rot=(0, .8, 0))
    p.cyl(-.74, 0, 4.3, .015, .14, D, n=6, bev=0); p.cyl(-.74, 0, 4.26, .13, .06, D, n=12, bev=0); p.lathe(-.74, 0, 3.72, [(0, 0), (.12, 0), (.24, .12), (.27, .27), (.24, .42), (.12, .55), (0, .55)], 0xFF7A5C, n=16, glow=True); p.cyl(-.74, 0, 3.67, .12, .05, D, n=12, bev=0)
    p.box(.11, 0, 2.3, .06, .3, 1.1, 0xFF7AC2, bev=.01, glow=True); return p


def lamp_alpenhof():
    p = P(); W = 0x7E5230; p.lathe(0, 0, 0, [(0, .2), (.3, .16), (.5, 0)], SNOW, n=14); p.box(0, 0, 0, .17, .17, 4.4, W, bev=.03); p.box(-.38, 0, 4.36, 1.1, .13, .13, W, bev=.02); p.box(-.24, 0, 4.02, .62, .09, .09, W, bev=0, rot=(0, .8, 0)); p.box(-.38, 0, 4.48, 1.12, .17, .09, SNOW, bev=.035)
    p.cyl(-.74, 0, 4.24, .015, .14, DARK, n=6, bev=0); p.lathe(-.74, 0, 4.12, [(.22, 0), (0, .17)], DARK, n=4, rot=(0, 0, PI / 4)); p.box(-.74, 0, 3.78, .24, .24, .35, 0xFFD98A, bev=.01, glow=True); p.box(-.74, 0, 3.73, .3, .3, .05, DARK, bev=0); [p.box(-.74 + a * .13, b * .13, 3.77, .03, .03, .36, DARK, bev=0) for a in (-1, 1) for b in (-1, 1)]
    p.ring(0, -.1, 3.2, .2, .06, 0x2F7A55, rot=(PI / 2, 0, 0), n=16, m=6); p.box(0, -.17, 2.92, .16, .05, .12, RED, bev=0); return p


def lamp_bellacosta():
    p = P(); I = 0x3F3A36; p.lathe(0, 0, 0, [(.24, 0), (.24, .12), (.14, .3), (.1, .5), (.07, .6)], I, n=14); p.cyl(0, 0, .55, .06, 3.75, I, n=10); p.ball(0, 0, 4.38, .1, GOLD, n=10)
    p.tube([(0, 0, 3.7), (-.3, 0, 3.98), (-.55, 0, 4.5), (-.74, 0, 4.48)], .035, I, m=7); p.ring(-.3, 0, 4.22, .16, .025, I, rot=(PI / 2, 0, 0), n=16, m=5); p.lathe(-.74, 0, 4.24, [(.2, 0), (.16, .08), (0, .22)], I, n=8)
    p.lathe(-.74, 0, 3.86, [(0, 0), (.11, 0), (.18, .38), (0, .38)], 0xFFE3A0, n=8, glow=True); p.cyl(-.74, 0, 3.81, .1, .05, I, n=8, bev=0); p.lathe(.0, -.0, 2.55, [(0, 0), (.2, .04), (.26, .2), (0, .2)], TERRA, n=12); [p.ball(.2 * math.cos(i), .2 * math.sin(i), 2.8, .12, (0xFF7A8A, 0x5BA552)[i % 2], n=7) for i in range(7)]; return p


def lamp_rivermouth():
    p = P(); G = 0x2F5A48; p.cyl(0, 0, 0, .2, .5, G, n=8); p.cyl(0, 0, .5, .13, .1, GOLD, n=12, bev=0); p.cyl(0, 0, .6, .07, 3.6, G, r2=.055, n=10); p.box(-.36, 0, 4.36, .95, .07, .07, G, bev=0); p.tube([(0, 0, 3.85), (-.2, 0, 4.22), (-.5, 0, 4.36)], .03, G, m=6); p.ball(0, 0, 4.32, .09, GOLD, n=10)
    p.lathe(-.74, 0, 4.18, [(.23, 0), (.1, .16), (.05, .2), (0, .24)], G, n=4, rot=(0, 0, PI / 4)); p.lathe(-.74, 0, 3.78, [(0, 0), (.14, 0), (.22, .4), (0, .4)], 0xFFF0C0, n=4, rot=(0, 0, PI / 4), glow=True); p.box(-.74, 0, 3.73, .22, .22, .05, G, bev=0); p.box(.2, 0, 2.55, .06, .5, .85, 0x33507A, bev=.01); p.box(.2, 0, 3.38, .32, .04, .04, G, bev=0); return p


MODELS = {k: f for k, f in list(globals().items()) if k.startswith(('flower_bed', 'bike_', 'stall_', 'news_', 'post_', 'picnic', 'festoon', 'life_', 'lamp_')) and k not in ('lamp_pole', 'lamp_glass')}
