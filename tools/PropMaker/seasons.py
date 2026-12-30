"""The seasons: holiday decorations, leaf piles and snowmen, and the season palettes. Front = -Y, Blender +x = Unity -x.
python3 make.py seasons --export      the models (strings and lamp things under 2500 triangles, the rest under 6000)
python3 seasons.py --palettes         palette_spring/summer/autumn/winter.png beside palette.png (only plants use them)"""
import colorsys, os, sys
from street import *
from street import _pot, _pumpkin
from cities import SNOW, GOLD, IRON
from streetlife import festoon, _blooms, PETALS, BULB

FOLDER, SCALE, ICONS, LIMIT = 'Street', 1.0, None, 6000
LEAFD, LEAFM, LEAFL = 0x2F7A55, 0x5BA552, 0x7FC66A
MARIGOLD, MARIGOLD2, PINK, HOLRED, SILVER, STRAW, PUMPKIN = 0xFFA31A, 0xFFCC22, 0xFF7AC2, 0xD8342C, 0xDCE6F2, 0xE8C35A, 0xF5821F
PASTELS = (0xFF9EB5, 0xFFE27A, 0x9BD8FF, 0xB9EC8C, 0xC9A8FF)


# ---- helpers
def flag(p, x, y, z, outline, c, t=.02, glow=False):
    """A flat shape standing upright, facing front and back; outline [(x, up), ...] around (x, z)."""
    p.prism(x, y, z - t / 2, outline, t, c, bev=0, rot=(PI / 2, 0, 0), glow=glow)


def star(p, x, y, z, R, c, t=.05, glow=True):
    pts = [((R if i % 2 == 0 else R * .48) * math.sin(i * PI / 5), (R if i % 2 == 0 else R * .48) * math.cos(i * PI / 5)) for i in range(10)]
    flag(p, x, y, z, pts[::-1], c, t, glow)


def bow(p, x, y, z, c, s=1.0):
    for k in (-1, 1):
        flag(p, x, y, z, [(0, 0), (k * .2 * s, .11 * s), (k * .2 * s, -.09 * s)][::k], c, .06)
        flag(p, x, y + .01, z, [(0, 0), (k * .15 * s, -.3 * s), (k * .03 * s, -.28 * s)][::k], c, .03)
    p.ball(x, y, z, .065 * s, c, n=7)


def lantern(p, x, y, z, r, c, cap=0x5E3B2A, tassel=None, glow=True):
    """A round paper lantern; z = its middle."""
    p.ball(x, y, z, r, c, sc=(1, 1, .9), n=10, glow=glow)
    for s in (-1, 1): p.cyl(x, y, z + s * r * .88 - .025, r * .45, .05, cap, n=8, bev=0)
    if tassel:
        p.cyl(x, y, z - r * .9 - .09, .025, .08, tassel, n=5, bev=0); p.lathe(x, y, z - r * .9 - .24, [(0, 0), (.065, 0), (.03, .16), (0, .17)], tassel, n=6)


def wire():
    """The festoon's own wire (streetlife.py) without its bulbs, and the height of the wire at 0..1 along it."""
    p = festoon()
    for o in p.parts[1:]: bpy.data.objects.remove(o)
    p.parts = p.parts[:1]
    return p, lambda t: 3.7 - .62 * (1 - (2 * t - 1) ** 2)


def hang(n, f, margin=.0):
    """n spots evenly along the wire: (i, x, z)."""
    for i in range(n):
        t = margin + (1 - 2 * margin) * (i + .5) / n
        yield i, -4.5 + 9 * t, f(t)


# ---- strings between two lamps, 9 m
def holi_string_fair():
    p, f = wire()
    for i, x, z in hang(19, f): flag(p, x, 0, z, [(-.21, 0), (0, -.52), (.21, 0)], PASTELS[i % 5], .03)
    return p


def holi_string_summer():
    p, f = wire()
    for i, x, z in hang(11, f, .02): lantern(p, x, 0, z - .3, .24, PASTELS[(i * 2) % 5])
    return p


def holi_string_diwali():
    p, f = wire()
    for i in range(30): t = (i + .5) / 30; p.ball(-4.5 + 9 * t, 0, f(t) - .03, .155, (MARIGOLD, MARIGOLD2)[i % 2], n=5)
    for i, x, z in hang(6, f):
        for k in range(1, 3): p.ball(x, 0, z - .06 - k * .19, .1, (MARIGOLD2, MARIGOLD)[k % 2], n=5)
        p.lathe(x, 0, z - .62, [(0, 0), (.1, .02), (.13, .1), (0, .09)], 0xC2572E, n=7)
        p.ball(x, 0, z - .47, .055, 0xFFF0A0, sc=(1, 1, 1.5), n=6, glow=True)
    return p


def holi_string_harvest():
    p, f = wire()
    for i, x, z in hang(11, f, .02):
        if i % 2 == 0:
            p.ball(x, 0, z - .27, .22, PUMPKIN, sc=(1.1, 1, .85), n=9); p.cyl(x, 0, z - .1, .035, .1, 0x4F6B2A, n=5, bev=0)
        else:
            wing = [(0, .07), (.14, .17), (.42, .12), (.33, .02), (.3, -.1), (.2, -.01), (.11, -.12), (0, -.09)]
            for k in (-1, 1): flag(p, x, 0, z - .25, [(k * a, b) for a, b in wing][::-k], 0x3A2A55, .04)
            p.ball(x, 0, z - .24, .09, 0x3A2A55, n=7)
            for k in (-1, 1): flag(p, x + k * .05, 0, z - .15, [(-.035, 0), (.035, 0), (k * .02, .09)], 0x3A2A55, .03)
    return p


def holi_string_lunar():
    p, f = wire()
    for i, x, z in hang(9, f, .02): lantern(p, x, 0, z - .35, .28, 0xF0352A, GOLD, GOLD)
    return p


def holi_string_winter():
    p, f = wire()
    for i, x, z in hang(23, f):
        p.cyl(x, 0, z - .09, .045, .09, 0x2F5A48, n=6, bev=0)
        p.ball(x, 0, z - .2, .12, (0xFF3B30, 0x2FD35A, 0xFFC928, 0x3AA0FF, 0xFF5FC0)[i % 5], sc=(1, 1, 1.3), n=7, glow=True)
    return p


def holi_string_newyear():
    p, f = wire()
    for i, x, z in hang(13, f):
        drop = (.3, .55)[i % 2]
        p.box(x, 0, z - drop, .018, .018, drop, SILVER, bev=0)
        star(p, x, 0, z - drop - .18, (.24, .2)[i % 2], (0xFFCB30, SILVER)[i % 2], .06)
    return p


# ---- things on lamp posts (origin = foot of the post, the post is about .1 m thick)
def holi_lamp_fair():
    """A flower basket all round the post."""
    p = P()
    p.lathe(0, 0, 2.3, [(.09, 0), (.3, .04), (.4, .24), (.36, .25), (.09, .2)], 0xB07A45, n=16); p.ring(0, 0, 2.54, .39, .035, WOOD2, n=18, m=5)
    for i in range(10):
        a = i * PI / 5
        p.ball(.3 * math.cos(a), .3 * math.sin(a), 2.57, .11, (LEAFM, LEAFL)[i % 2], n=6)
        p.ball(.32 * math.cos(a + .3), .32 * math.sin(a + .3), 2.68, .095, (0xFF7A8A, 0xFFD25E, 0xFF9BD2, 0xFFFFFF, 0xB79AF0)[i % 5], n=7)
        if i % 2 == 0: p.tube([(.38 * math.cos(a), .38 * math.sin(a), 2.5), (.43 * math.cos(a), .43 * math.sin(a), 2.28), (.41 * math.cos(a), .41 * math.sin(a), 2.08)], .03, LEAFM, m=5, r2=.01); p.ball(.42 * math.cos(a), .42 * math.sin(a), 2.22, .055, PINK, n=6)
    for i in range(5): a = i * 1.26; p.ball(.15 * math.cos(a), .15 * math.sin(a), 2.78, .09, PETALS[(i + 2) % 5], n=7)
    return p


def holi_lamp_summer():
    p = P(); p.tube([(0, 0, 2.9), (0, -.12, 3.0), (0, -.22, 2.96)], .025, 0x5E3B2A, m=5); p.ring(0, 0, 2.9, .11, .025, 0x5E3B2A, n=12, m=5)
    p.box(0, -.22, 2.85, .015, .015, .12, DARK, bev=0); lantern(p, 0, -.22, 2.64, .22, 0xFF9EB5, tassel=0xFFE27A)
    return p


def holi_lamp_diwali():
    p = P()
    for i in range(34):
        a, z = i * .75, 2.15 + i * .025
        p.ball(.16 * math.cos(a), .16 * math.sin(a), z, .09, (MARIGOLD, MARIGOLD, MARIGOLD2)[i % 3], n=6)
    for i in range(10):
        a = i * PI / 5
        p.ball(.27 * math.cos(a), .27 * math.sin(a), 3.03, .095, (MARIGOLD2, MARIGOLD)[i % 2], n=6)
    for a in (-PI / 2, PI / 2):
        for k in range(4): p.ball(.3 * math.cos(a), .3 * math.sin(a), 2.92 - k * .12, .07, (HOLRED, MARIGOLD2)[k % 2], n=6)
    return p


def holi_lamp_harvest():
    p = P()
    for a in (-PI / 2, PI / 2):     # a sheaf on each side of the post
        y = .17 * math.sin(a)
        for i in range(7):
            d = (i - 3) * .085
            p.tube([(d * .9, y + .03 * math.sin(a), 2.0 + .03 * (i % 2)), (d * .25, y, 2.5), (d, y + .06 * math.sin(a), 2.92 - abs(d) * .4)], .03, (STRAW, 0xD4A53F)[i % 2], m=4)
            p.ball(d, y + .06 * math.sin(a), 2.95 - abs(d) * .4, .055, (STRAW, 0xF2D67A)[i % 2], sc=(1, 1, 2), n=6)
        for k in (-1, 1): p.ball(k * .14, y * 1.45, 2.74, .065, 0xFFC93C, sc=(1, 1, 2.2), rot=(0, k * .4, 0), n=7)
        bow(p, 0, y * 1.9, 2.46, HOLRED, 1.1)
    p.cyl(0, 0, 2.42, .16, .09, HOLRED, n=10, bev=0)
    return p


def holi_lamp_lunar():
    p = P(); p.tube([(0, 0, 2.92), (0, -.12, 3.03), (0, -.21, 2.98)], .028, GOLD, m=5); p.ring(0, 0, 2.92, .11, .028, GOLD, n=12, m=5)
    p.box(0, -.21, 2.86, .015, .015, .13, GOLD, bev=0); lantern(p, 0, -.21, 2.64, .24, 0xF0352A, GOLD, GOLD)
    return p


def holi_lamp_winter():
    p = P()
    for s in (-1, 1):
        p.ring(0, s * .17, 2.66, .26, .085, LEAFD, rot=(PI / 2, 0, 0), n=16, m=7)
        for i in range(12):
            a = i * PI / 6
            p.ball(.29 * math.cos(a), s * .22, 2.66 + .29 * math.sin(a), .065, (0x388A5E, 0x43996A)[i % 2], n=6)
            if i % 3 == 1: p.ball(.23 * math.cos(a), s * .28, 2.66 + .23 * math.sin(a), .045, HOLRED, n=6)
        bow(p, 0, s * .29, 2.41, HOLRED, 1.2)
    return p


def holi_lamp_newyear():
    p = P()
    for s in (-1, 1):
        star(p, 0, s * .16, 2.72, .34, 0xFFCB30, .07)
        for k, c in ((-1, SILVER), (0, 0xFF6FB0), (1, 0x5FD6E8)):
            p.tube([(k * .05, s * .17, 2.5), (k * .13 + .04, s * .19, 2.32), (k * .19 - .03, s * .18, 2.14), (k * .24 + .02, s * .19, 1.98)], .028, c, m=4)
    return p


# ---- pieces on the lawns
def holi_arch():
    """A flower arch."""
    p = P(); R, z = 1.15, 1.45
    pts = [(-R, 0, 0), (-R, 0, z)] + [(-R * math.cos(i * PI / 12), 0, z + R * math.sin(i * PI / 12)) for i in range(1, 12)] + [(R, 0, z), (R, 0, 0)]
    for y in (-.2, .2): p.tube([(a, y, c) for a, _, c in pts], .06, 0xF4EFE6, m=6)
    r = random.Random(11)
    path_ = [(-R, .1 + k * .3) for k in range(5)] + [(-R * math.cos(i * PI / 14), z + R * math.sin(i * PI / 14)) for i in range(15)] + [(R, .1 + k * .3) for k in range(5)]
    for i, (x, h) in enumerate(path_):
        p.ball(x, r.uniform(-.1, .1), h + .08, .22, (LEAFM, LEAFL, 0x6DB65B)[i % 3], n=7)
        for s in (-1, 1): p.ball(x + r.uniform(-.1, .1), s * r.uniform(.2, .27), h + r.uniform(0, .18), .12, (0xFF7A8A, 0xFFFFFF, 0xFF9BD2, 0xFFD25E, 0xB79AF0)[(i + (s > 0) * 2) % 5], n=7)
    for s in (-1, 1): p.box(s * R, 0, 0, .55, .6, .3, TERRA, bev=.06); _blooms(p, s * R, 0, .26, .45, .5, 5, 3 + s)
    return p


def holi_maypole():
    p = P(); p.cyl(0, 0, 0, .55, .14, LEAFM, n=20); p.cyl(0, 0, .1, .08, 3.1, 0xFFFFFF, n=10, bev=0)
    for k in range(9): p.cyl(0, 0, .3 + k * .32, .088, .12, (0xFF7A8A, 0x5B9BD5)[k % 2], n=10, bev=0)
    for i in range(8):
        a = i * PI / 4; c = (0xFF7A8A, 0xFFD25E, 0x5B9BD5, 0xB9EC8C)[i % 4]
        p.tube([(R * math.cos(a + t), R * math.sin(a + t), h) for R, h, t in ((.1, 3.1, 0), (.42, 2.35, .08), (.72, 1.6, .16), (.98, .9, .2), (1.12, .1, .22))], .045, c, m=5)
        p.cyl(1.12 * math.cos(a + .22), 1.12 * math.sin(a + .22), 0, .05, .2, WOOD2, n=6, bev=0)
    p.ring(0, 0, 3.02, .36, .1, LEAFM, n=18, m=7)
    for i in range(12): a = i * PI / 6; p.ball(.38 * math.cos(a), .38 * math.sin(a), 3.1, .1, PETALS[i % 5], n=7)
    p.ball(0, 0, 3.32, .15, GOLD, n=10)
    return p


def holi_lantern_stand():
    """A wooden frame with paper lanterns."""
    p = P(); W = 0x8E4A32
    for x in (-1.05, 1.05): p.box(x, 0, 0, .14, .14, 2.3, W, bev=.02); p.box(x, 0, 0, .24, .8, .14, W, bev=.03)
    for z in (1.3, 2.25): p.box(0, 0, z, 2.4, .12, .12, W, bev=.02)
    p.box(0, 0, 2.37, 2.4, .42, .09, 0x5E3B2A, bev=.03)
    for row, (n, z, r) in enumerate(((4, 1.93, .23), (3, .96, .22))):
        for i in range(n):
            x = (i - (n - 1) / 2) * .52
            p.box(x, 0, z + r * .8, .016, .016, .18, DARK, bev=0)
            lantern(p, x, 0, z, r, PASTELS[(i + row * 2) % 5], tassel=(0xFFE27A, 0xFF9EB5)[row])
    return p


def _diya(p, x, y, r, z=0):
    p.lathe(x, y, z, [(0, 0), (r * .6, 0), (r, r * .5), (r * .82, r * .55), (0, r * .4)], 0xC2572E, n=14)
    p.lathe(x, y - r * .5, z + r * .5, [(0, 0), (r * .24, r * .2), (r * .2, r * .45), (0, r * .9)], 0xFFC928, n=8, glow=True)


def holi_rangoli():
    """A flat many-coloured flower pattern with clay lamps."""
    p = P()
    def petals(n, R, w, c, z, off=0):
        for i in range(n):
            a = i * 2 * PI / n + off; u, v = math.cos(a), math.sin(a)
            p.prism(0, 0, 0, [(0, 0), (R * .65 * u + w * v, R * .65 * v - w * u), (R * u, R * v), (R * .65 * u - w * v, R * .65 * v + w * u)], z, c, bev=0)
    p.cyl(0, 0, 0, 1.18, .025, 0x7A2E6A, n=32, bev=0); p.cyl(0, 0, 0, 1.08, .032, 0xFFF3DC, n=32, bev=0); p.cyl(0, 0, 0, 1.0, .038, 0x1F8F8A, n=32, bev=0)
    petals(12, 1.02, .2, PINK, .045); petals(12, .85, .16, MARIGOLD2, .052, PI / 12); petals(8, .72, .2, HOLRED, .06)
    p.cyl(0, 0, 0, .38, .068, 0xFFF3DC, n=24, bev=0); petals(8, .36, .1, 0x5B4FA0, .076, PI / 8); p.cyl(0, 0, 0, .13, .084, MARIGOLD, n=16, bev=0)
    for i in range(8): a = i * PI / 4 + PI / 8; _diya(p, 1.02 * math.cos(a), 1.02 * math.sin(a), .17, .03)
    return p


def holi_diyas():
    """Three steps of clay lamps with marigolds."""
    p = P()
    for k, (R, c) in enumerate(((1.0, 0xC9577A), (.66, 0x1F8F8A), (.33, 0x7A2E6A))): p.cyl(0, 0, k * .26, R, .26, c, n=24, bev=.03); p.ring(0, 0, k * .26 + .25, R - .02, .03, GOLD, n=28, m=4)
    for R, n, z, r in ((.83, 9, .26, .17), (.49, 6, .52, .15)):
        for i in range(n):
            a = i * 2 * PI / n + n; _diya(p, R * math.cos(a), R * math.sin(a), r, z)
    _diya(p, 0, 0, .28, .78)
    for i in range(16): a = i * PI / 8; p.ball(1.1 * math.cos(a), 1.1 * math.sin(a), .08, .11, (MARIGOLD, MARIGOLD2)[i % 2], sc=(1, 1, .8), n=7)
    return p


def _jack(p, x, y, r, z=0):
    for i in range(6):
        a = i * PI / 3; p.ball(x + r * .38 * math.cos(a), y + r * .38 * math.sin(a), z + r * .78, r * .72, (PUMPKIN, 0xE8741A)[i % 2], sc=(1, 1, 1.08), n=12)
    p.tube([(x, y, z + r * 1.45), (x + r * .06, y, z + r * 1.75), (x + r * .25, y, z + r * 1.86)], r * .12, 0x4F6B2A, m=6)
    f = y - r * 1.1; G = 0xFFE14A
    for k in (-1, 1): flag(p, x + k * r * .36, f, z + r * 1.08, [(-r * .22, 0), (r * .22, 0), (0, r * .32)], G, .08, True)
    m = [(-.6, .12), (-.35, -.2), (0, -.32), (.35, -.2), (.6, .12), (.28, -.02), (.12, .1), (-.08, -.04), (-.3, .08)]
    flag(p, x, f, z + r * .77, [(a * r, b * r) for a, b in m], G, .08, True)


def holi_jack():
    """Carved pumpkins with glowing faces."""
    p = P(); _jack(p, -.2, .05, .56); _jack(p, .78, -.15, .36); _jack(p, -.88, -.3, .3)
    _pumpkin(p, .55, .55, .28, 0xF2D67A); _pumpkin(p, -.8, .45, .22, PUMPKIN)
    return p


def holi_scarecrow():
    p = P()
    p.box(0, .1, 0, .12, .12, 1.7, WOOD2, bev=.02); p.box(0, .1, 1.35, 1.9, .1, .1, WOOD2, bev=.02)
    p.lathe(0, .05, .72, [(0, 0), (.4, 0), (.3, .4), (.34, .72), (.14, .86), (0, .86)], 0xC8432F, n=12)
    for k in (-1, 1):
        p.tube([(k * .2, .07, 1.42), (k * .78, .07, 1.4)], .14, 0xC8432F, m=8, r2=.1)
        for i in range(5): p.tube([(k * .8, .07, 1.4), (k * (1.02 + .03 * (i % 2)), .07 + (i - 2) * .035, 1.4 + (i - 2) * .09)], .028, STRAW, m=4)
        p.cyl(k * .17, .05, .3, .14, .55, 0x3E6FA0, r2=.17, n=8, bev=0)
        for i in range(4): p.tube([(k * .17, .05, .33), (k * .17 + (i - 1.5) * .09, .05 - .08 * (i % 2), .1)], .028, STRAW, m=4)
    p.box(.08, -.3, .95, .18, .03, .2, 0x3E6FA0, bev=.01); p.box(-.12, -.27, 1.3, .14, .03, .14, MARIGOLD2, bev=.01)
    p.ball(0, .03, 1.82, .33, 0xF2D9A0, n=16)
    for k in (-1, 1): p.ball(k * .12, -.28, 1.88, .05, DARK, n=8)
    p.ball(0, -.31, 1.79, .06, PUMPKIN, n=8); p.tube([(-.13, -.26, 1.69), (0, -.29, 1.65), (.13, -.26, 1.69)], .018, DARK, m=4)
    p.lathe(0, .03, 2.03, [(.58, 0), (.56, .05), (.3, .08), (.24, .36), (0, .4)], 0xB9863A, n=16); p.ring(0, .03, 2.14, .29, .045, HOLRED, n=16, m=5)
    for i in range(10): a = i * PI / 5; p.tube([(.2 * math.cos(a), .03 + .2 * math.sin(a), 2.05), (.4 * math.cos(a), .03 + .4 * math.sin(a), 1.9)], .025, STRAW, m=4)
    _pumpkin(p, .6, -.25, .26, PUMPKIN); _pumpkin(p, -.62, -.1, .2, 0xF2D67A)
    return p


def holi_lunar_gate():
    """A red and gold gate with lanterns."""
    p = P(); R, G, ROOF = 0xD8261E, 0xFFC22E, 0x9C1B22
    for x in (-1.1, 1.1):
        p.box(x, 0, 0, .5, .6, .28, G, bev=.06); p.cyl(x, 0, .28, .16, 2.3, R, n=14, bev=0)
        for z in (.5, 2.35): p.cyl(x, 0, z, .18, .1, G, n=14, bev=0)
        lantern(p, x * .66, -.02, 1.75, .22, 0xF0352A, G, G, glow=True)
        p.box(x * .66, -.02, 1.95, .02, .02, .35, G, bev=0)
    p.box(0, 0, 2.25, 2.75, .26, .24, R, bev=.03); p.box(0, 0, 2.49, 2.4, .22, .42, G, bev=.03)
    p.box(0, -.12, 2.53, 1.0, .03, .34, R, bev=.01); p.box(0, .12, 2.53, 1.0, .03, .34, R, bev=.01)
    for s in (-1, 1):
        for x in (-.25, 0, .25): p.box(x, s * .14, 2.6, .13, .02, .2, G, bev=0)
    p.box(0, 0, 2.91, 2.7, .3, .1, R, bev=.02)
    roof = [(-1.44, .14), (-1.14, 0), (1.14, 0), (1.44, .14), (.95, .2), (.6, .38), (-.6, .38), (-.95, .2)]
    flag(p, 0, 0, 3.0, roof, ROOF, .7)
    p.box(0, 0, 3.36, 1.3, .2, .1, G, bev=.04)
    for x in (-.65, .65): p.ball(x, 0, 3.48, .11, G, n=10)
    for x in (-1.41, 1.41): p.ball(x, 0, 3.16, .09, G, n=8)
    return p


def holi_kumquat():
    """A little orange tree in a pot, hung with red envelopes."""
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.4, 0), (.58, .55), (.66, .56), (.66, .68), (0, .62)], 0xD8261E, n=18); p.ring(0, 0, .3, .5, .035, GOLD, n=22, m=5)
    for s in (-1, 1): p.box(0, s * .52, .22, .3, .04, .3, GOLD, bev=.02, rot=(0, PI / 4, 0))
    p.cyl(0, 0, .6, .09, .5, TRUNK, n=8, bev=0)
    balls = ((0, 0, 1.45, .62), (0, 0, 2.0, .45), (.35, .1, 1.25, .36), (-.35, -.05, 1.3, .38))
    for x, y, z, r in balls: p.ball(x, y, z, r, 0x3F8F3A if r > .4 else 0x4F9F42, n=14)
    n = 0
    for x, y, z, R in balls:    # oranges all over the outside of the crown
        for i in range(16):
            u = 1 - (i + .5) / 9; q = math.sqrt(1 - u * u); t = i * 2.39996
            v = (x + R * q * math.cos(t), y + R * q * math.sin(t), z + R * u)
            if u < -.6 or any(math.dist(v, b[:3]) < b[3] - .02 for b in balls): continue
            p.ball(*v, .105, (0xFF9A1F, 0xFFB52A)[n % 2], n=7); n += 1
    for x, y, z in ((0, -.7, 1.36), (-.52, -.5, 1.62), (.54, -.45, 1.12), (.05, .7, 1.4), (-.76, .05, 1.14), (.75, .12, 1.5)):
        a = math.atan2(x, -y)
        p.tube([(x, y, z - .08), (x * .62, y * .62, z + .08)], .012, GOLD, m=4)
        p.box(x, y, z - .42, .24, .04, .36, 0xE8262A, bev=.01, rot=(0, 0, a)); p.box(x * 1.04, y * 1.04, z - .31, .12, .035, .13, GOLD, bev=0, rot=(0, 0, a))
    return p


def holi_tree():
    """A big decorated fir with a glowing star."""
    p = P(); p.cyl(0, 0, 0, .55, .45, HOLRED, r2=.65, n=16); p.ring(0, 0, .43, .65, .05, GOLD, n=20, m=5); p.cyl(0, 0, .4, .16, .5, TRUNK, n=10, bev=0)
    tiers = ((.65, 1.13, 1.2, 0x246B48), (1.4, .98, 1.1, 0x2F7A55), (2.1, .77, 1.0, 0x388A5E), (2.75, .55, .95, 0x43996A))
    for z, r, h, c in tiers: p.lathe(0, 0, z, [(0, .06), (r * .8, 0), (r, .09), (r * .9, .18), (.08, h - .03), (0, h)], c, n=18)
    cols = ((0xFF3B30, False), (0xFFC928, True), (0x3AA0FF, False), (0xFF5FC0, False), (0xFFF0A0, True))
    for k, (z, r, h, c) in enumerate(tiers):
        n = 11 - k * 2
        for i in range(n):
            a = i * 2 * PI / n + k * .5; col, glow = cols[(i + k * 2) % 5]
            p.ball(r * .97 * math.cos(a), r * .97 * math.sin(a), z + .08, .12, col, n=8, glow=glow)
        for i in range(n * 2 - 2):      # a golden garland winding up the tier
            a = i * PI / n + k; t = .22 + .28 * i / (n * 2); q = r * .9 * (1 - (t * h - .18) / (h - .21)) + .05
            p.ball(q * math.cos(a), q * math.sin(a), z + t * h, .05, GOLD, n=6)
    p.cyl(0, 0, 3.65, .03, .2, GOLD, n=6, bev=0); star(p, 0, 0, 4.12, .42, 0xFFD83A, .14)
    return p


def _gift(p, x, y, w, d, h, c, r, rz=0, z=0):
    q = P(); q.box(0, 0, 0, w, d, h, c, bev=.04); q.box(0, 0, h - .1, w + .06, d + .06, .14, c, bev=.03)
    q.box(0, 0, .005, w * .18, d + .08, h + .05, r, bev=0); q.box(0, 0, .005, w + .08, d * .18, h + .045, r, bev=0)
    for k in (-1, 1): q.ring(k * w * .13, 0, h + .11, w * .11, .045, r, rot=(PI / 2, k * .5, 0), n=12, m=5)
    q.ball(0, 0, h + .07, .07, r, n=7); p.join(q, x, y, z, rz)


def holi_gifts():
    p = P()
    _gift(p, -.45, .2, .85, .8, .7, HOLRED, GOLD, .25); _gift(p, .55, .25, .7, .7, .5, 0x2F8F5A, 0xFFFFFF, -.3); _gift(p, .1, -.55, .65, .55, .4, 0x3A7BD5, SILVER, .1)
    _gift(p, .58, .27, .45, .45, .4, PINK, 0xFFE27A, .4, .5); _gift(p, -.75, -.55, .4, .4, .36, 0xFFC928, HOLRED, -.4); _gift(p, .85, -.45, .34, .34, .5, 0x8E5AC8, GOLD, .5)
    return p


def holi_balloons():
    """Two bunches of balloons on weights."""
    p = P(); cols = (0xFF3B30, 0xFFC928, 0x3AA0FF, 0xFF5FC0, 0x2FD35A, 0x9B6BEA, SILVER)
    r = random.Random(2)
    for bx, by, top, n, off in ((-.6, .15, 2.4, 6, 0), (.68, -.2, 1.85, 5, 3)):
        p.box(bx, by, 0, .28, .28, .24, GOLD, bev=.06)
        for i in range(n):
            a = i * 2 * PI / (n - 1); R = 0 if i == n - 1 else .34
            x, y, z = bx + R * math.cos(a), by + R * math.sin(a), top + (.42 if i == n - 1 else r.uniform(-.14, .14))
            p.tube([(bx, by, .22), (bx + (x - bx) * .3, by + (y - by) * .3, z * .55), (x, y, z - .3)], .011, SILVER, m=4)
            p.ball(x, y, z, .28, cols[(i + off) % 7], sc=(1, 1, 1.2), n=14); p.lathe(x, y, z - .39, [(0, 0), (.06, 0), (.015, .07), (0, .07)], cols[(i + off) % 7], n=6)
    for i in range(22): p.box(r.uniform(-1.05, 1.05), r.uniform(-.8, .8), 0, .1, .06, .015, cols[i % 6], bev=0, rot=(0, 0, r.uniform(0, 3)))
    return p


# ---- autumn and winter
def _leaf(p, x, y, z, s, c, rz, tilt=0, tilt2=0):
    p.prism(x, y, z, [(-s, 0), (-s * .25, -s * .6), (s * .9, -s * .15), (s * .9, s * .15), (-s * .25, s * .6)], .025, c, bev=0, rot=(tilt, tilt2, rz))


def _pile(p, x, y, R, H, seed):
    r = random.Random(seed); cols = (0xF08A3C, 0xD9452F, 0xFFC63D, 0xB5622A, 0xF4A340)
    p.lathe(x, y, 0, [(R, 0), (R * .8, H * .5), (R * .45, H * .85), (0, H)], 0xD9702C, n=14)
    for i in range(int(110 * R)):
        a, t = i * 2.39996, math.sqrt((i + .5) / int(110 * R)); q = R * t; u, v = math.cos(a), math.sin(a)
        h = H * (1 - t * t) + .02
        slope = math.atan(2 * H * t / R) * .8
        _leaf(p, x + q * u, y + q * v, max(0, h - .02) + (i % 7) * .004, r.uniform(.11, .16), cols[r.randrange(5)], a + r.uniform(-1, 1), v * -slope, u * slope)
    for i in range(9):
        a = r.uniform(0, 2 * PI); q = R * r.uniform(1.05, 1.45)
        _leaf(p, x + q * math.cos(a), y + q * math.sin(a), .005 + i * .003, .12, cols[i % 5], a * 3)


def leaf_pile_a():
    p = P(); _pile(p, 0, 0, .8, .45, 3); return p


def leaf_pile_b():
    """Two smaller heaps with a rake."""
    p = P(); _pile(p, -.3, .15, .57, .38, 8); _pile(p, .62, -.25, .36, .22, 12)
    p.tube([(.2, .5, .1), (.95, .25, 1.15)], .035, WOOD, m=6); p.box(.17, .51, .07, .12, .5, .07, 0x4D5B64, bev=.01, rot=(0, 0, -.32))
    for i in range(6): d = -.2 + i * .08; p.box(.17 + d * .31, .51 + d * .95, 0, .025, .025, .09, 0x4D5B64, bev=0)
    return p


def _snowman(p, k, hat, scarf):
    for z, r in ((.45, .5), (1.12, .37), (1.64, .28)): p.ball(0, 0, z * k, r * k, SNOW, n=18)
    p.lathe(0, -.24 * k, 1.64 * k, [(.07 * k, 0), (0, .33 * k)], 0xF5821F, n=8, rot=(PI / 2, 0, 0))
    for s in (-1, 1):
        p.ball(s * .1 * k, -.25 * k, 1.73 * k, .042 * k, DARK, n=8)
        p.tube([(s * .3 * k, 0, 1.2 * k), (s * .72 * k, -.04, 1.45 * k)], .035 * k, TRUNK, m=5); p.tube([(s * .58 * k, -.03, 1.37 * k), (s * .66 * k, -.03, 1.57 * k)], .024 * k, TRUNK, m=4)
    for z, f in ((.55, .5), (1.0, .34), (1.17, .37)): p.ball(0, -f * k, z * k, .05 * k, DARK, n=8)
    p.ring(0, 0, 1.4 * k, .24 * k, .085 * k, scarf, n=18, m=7); p.box(.14 * k, -.33 * k, .95 * k, .15 * k, .07, .48 * k, scarf, bev=.03, rot=(-.14, 0, 0))
    if hat:
        p.cyl(0, 0, 1.84 * k, .34 * k, .05 * k, hat, n=18); p.cyl(0, 0, 1.87 * k, .22 * k, .32 * k, hat, n=18); p.cyl(0, 0, 1.91 * k, .228 * k, .08 * k, HOLRED, n=18, bev=0)
    else:
        p.lathe(0, 0, 1.79 * k, [(.28 * k, 0), (.24 * k, .17 * k), (0, .3 * k)], scarf, n=16); p.ring(0, 0, 1.8 * k, .26 * k, .045 * k, 0xFFD25E, n=18, m=6); p.ball(0, 0, 2.12 * k, .09 * k, 0xFFD25E, n=10)


def snowman_a():
    p = P(); _snowman(p, 1.0, 0x2E3550, HOLRED); return p


def snowman_b():
    """A small one with a woolly cap, beside a little pile of snowballs."""
    p = P(); _snowman(p, .78, None, 0x2F9FA8)
    for x, y, z in ((.6, -.15, .13), (.86, -.1, .13), (.72, .12, .13), (.72, -.05, .33)): p.ball(x, y, z, .14, SNOW, n=12)
    return p


MODELS = {k: f for k, f in list(globals().items()) if k.startswith(('holi_', 'leaf_pile_', 'snowman_'))}


# ---- the season palettes: the palette of kit.write_palette with the leaf colours swapped
CROWN_A, CROWN_B, CROWN_C = GREENS, (0x4E9A58, 0x5FAE62, 0x438A50), (0x93C956, 0xA6D566, 0x7DB94A)     # street.py tree_a, tree_b, tree_c
BLOSSOM = (0xFFB3CF, 0xFFC6DB, 0xFF9DBF)                                                                 # cities.py tree_blossom
KEEP = (0x2F7A55, 0x388A5E, 0x43996A, 0x4FA876, 0x6CC08A,       # pine
        0x4B7F4A, 0x5C9457, 0x4FA35F, 0x5DB56B, 0x459456,       # cypress, palm
        0x8FA06A, 0xA3B37C, 0x7FB069, 0x94C27A, 0x4F8F3F, 0x5FA54B,   # olive, bamboo, lemon tree
        0x74B84C, 0x4F8A48, 0x3F7F5A, 0x3F8F6A, 0x2F5A48)       # paint: GREEN, bottles, doors, bins, iron
HEDGES = (0x4E9A50, 0x6DB663)                                                                            # plots.py HEDGE, HEDGE_TOP
WINTER_PETALS = (0xFF7A8A, 0xFF7A9C, 0xFF9BD2, 0xB79AF0)
LEAF_HUES = (70, 142)   # degrees: greens in this range (not too grey or dark) are leaves


def _hsv(c): return colorsys.rgb_to_hsv(((c >> 16) & 255) / 255, ((c >> 8) & 255) / 255, (c & 255) / 255)


def _rgb(h, s, v):
    r, g, b = colorsys.hsv_to_rgb(h % 1, min(1, max(0, s)), min(1, max(0, v)))
    return round(r * 255) << 16 | round(g * 255) << 8 | round(b * 255)


def _spring(c, h, s, v): return _rgb((h * 360 * .8 + 95 * .2) / 360, s * 1.04, v * 1.08)


def _autumn(c, h, s, v):
    lum = (.3 * ((c >> 16) & 255) + .59 * ((c >> 8) & 255) + .11 * (c & 255)) / 255      # darker leaves turn redder
    k = min(1, max(0, (lum - .3) / .45))
    return _rgb((20 + 24 * k) / 360, .62 + .5 * (s - .4), .28 + .92 * v)


def _winter(c, h, s, v): return _rgb(145 / 360, s * .34, v * .84 + .08)


def cells_of(season):
    """{palette index: new colour} for a season."""
    index = lambda c: (lambda x, y: y * CELLS + x)(*cell(c))
    keep = {index(c) for c in KEEP}
    swap = {
        'spring': {CROWN_B: (0xFFAFCB, 0xFFC9DC, 0xF78FB4)},
        'summer': {BLOSSOM: (0x86CB62, 0x9AD873, 0x70B852)},
        'autumn': {CROWN_A: (0xF08A3C, 0xF4A340, 0xE0662E), CROWN_B: (0xB5342F, 0xCC4332, 0x98272C), CROWN_C: (0xF2B632, 0xFFCB45, 0xE0A020), BLOSSOM: (0xD9452F, 0xE85C38, 0xC2342C),
                   HEDGES: (0x6E8C44, 0x87A352)},     # evergreen, a little olive
        'winter': {BLOSSOM: (0x8E9E94, 0x9DABA2, 0x808F86)},
    }[season]
    out = {}
    rule = {'spring': _spring, 'autumn': _autumn, 'winter': _winter}.get(season)
    if rule:
        for i in range(65536):
            r, g, b = i >> 11, (i >> 5) & 63, i & 31
            c = (r << 3 | r >> 2) << 16 | (g << 2 | g >> 4) << 8 | (b << 3 | b >> 2)
            h, s, v = _hsv(c)
            if i not in keep and LEAF_HUES[0] <= h * 360 <= LEAF_HUES[1] and s >= .25 and v >= .3:
                out[i] = rule(c, h, s, v)
    if season == 'winter':
        for c in WINTER_PETALS:
            h, s, v = _hsv(c); out[index(c)] = _rgb(h, s * .45, v * .85)
    for olds, news in swap.items():
        for a, b in zip(olds, news):
            assert index(a) not in keep, 'a kept colour and a changed one share the cell of %06X' % a
            out[index(a)] = b
    return out


def write_palettes():
    from PIL import Image
    base = Image.open(PALETTE).convert('RGB')
    for season in ('spring', 'summer', 'autumn', 'winter'):
        im = base.copy(); changed = cells_of(season)
        for i, c in changed.items():
            x, y = i % CELLS * PX, (CELLS - 1 - i // CELLS) * PX
            im.paste(((c >> 16) & 255, (c >> 8) & 255, c & 255), (x, y, x + PX, y + PX))
        im.save(os.path.join(ART, f'palette_{season}.png'), optimize=True)
        print(f'palette_{season}.png: {len(changed)} cells changed')


if __name__ == '__main__' and '--palettes' in sys.argv:
    write_palettes()
