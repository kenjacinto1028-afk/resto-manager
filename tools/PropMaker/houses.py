"""The row of houses behind your place in each of the five cities, four models of 9 m per city (step 12.2). Same spots as the KayKit houses at home.
Front = -Y, Blender +x = Unity -x. Windows made with `lit` glow after dark (slot "Window"), the others stay dark so that a street looks lived in."""
from street import *
FOLDER, SCALE, ICONS, LIMIT = 'Street', 1.0, None, 14000
FACE = -3.1                      # where the front walls stand; the pavement in front of them runs on to -4.5
GLASS_DAY, GLASS_DARK, SNOW = 0xA9D3E6, 0x4A6478, 0xF7FBFF
FLOWERS = (0xFF7A8A, 0xFFD25E, 0xFF9BD2, 0xFFFFFF)


# ---- parts
def lit(o): o['slot'] = 3; return o


def ground(p, c, edge): p.box(0, 0, 0, 9, 9, .1, c, bev=0); p.box(0, -4.45, .0, 9, .14, .13, edge, bev=0)


def window(p, x, y, z, w, h, frame, rnd, shutter=None, box=None, bars=(1, 1), sill=True, on=.72):
    p.box(x, y, z - .07, w + .18, .1, h + .16, frame, bev=0)
    if rnd.random() < on: lit(p.box(x, y - .05, z, w, .06, h, GLASS_DAY, bev=0))
    else: p.box(x, y - .05, z, w, .06, h, GLASS_DARK, bev=0)
    for i in range(bars[0]): p.box(x - w / 2 + w * (i + 1) / (bars[0] + 1), y - .08, z, .05, .05, h, frame, bev=0)
    for i in range(bars[1]): p.box(x, y - .08, z + h * (i + 1) / (bars[1] + 1) - .02, w, .05, .05, frame, bev=0)
    if sill: p.box(x, y - .1, z - .13, w + .3, .2, .08, frame, bev=0)
    if shutter:
        for s in (-1, 1):
            p.box(x + s * (w / 2 + .27), y - .04, z - .05, .32, .08, h + .1, shutter, bev=0)
            for k in range(3): p.box(x + s * (w / 2 + .27), y - .09, z + .12 + k * h / 3, .22, .03, .06, frame, bev=0)
    if box: flowers(p, x, y - .2, z - .3, w + .2, box)


def flowers(p, x, y, z, w, c):
    p.box(x, y, z, w, .26, .2, c, bev=.02)
    n = max(3, int(w / .22))
    for i in range(n): p.ball(x - w / 2 + w * (i + .5) / n, y - .03, z + .25, .12, 0x5BA552 if i % 3 == 1 else FLOWERS[i % 4], n=8)


def door(p, x, y, c, frame, h=1.95, w=.95, lamp=True, arch=False):
    p.box(x, y, .1, w + .24, .14, h + .14, frame, bev=0); p.box(x, y - .07, .1, w, .08, h, c, bev=.02)
    lit(p.box(x, y - .12, .1 + h * .66, w * .6, .04, h * .24, GLASS_DAY, bev=0)); p.ball(x + w * .34, y - .15, 1.1, .05, GOLD, n=8)
    if arch: disc(p, x, y - .02, h + .1, w / 2 + .12, .12, frame, n=20, bev=0); lit(disc(p, x, y - .08, h + .12, w / 2 - .02, .06, GLASS_DAY, n=20, bev=0))
    p.box(x, y - .32, .1, w + .4, .5, .1, frame, bev=.02)
    if lamp: p.box(x + w / 2 + .32, y - .1, 1.75, .06, .16, .06, DARK, bev=0); p.ball(x + w / 2 + .32, y - .2, 1.72, .11, 0xFFE3A0, n=10, glow=True)


def shop(p, x, y, w, frame, c1, c2, sign, h=1.55):
    """A big shop window under a striped awning, with a lit name board."""
    p.box(x, y, .1, w, .16, h + .55, frame, bev=.02); lit(p.box(x, y - .08, .55, w - .3, .06, h, GLASS_DAY, bev=0))
    for i in (-1, 1): p.box(x + i * w / 6, y - .12, .55, .06, .05, h, frame, bev=0)
    for i in range(4): p.box(x - w / 2 + w * (i + .7) / 4.4, y - .13, .55, .26, .05, .2 + .1 * (i % 2), (RED, GOLD, TEAL, 0xFFF3DC)[i], bev=0)
    awning(p, x, y - .06, h + 1.12, w + .2, .95, .42, max(4, int(w / .42)), c1, c2)
    p.box(x, y - .06, h + 1.16, w - .2, .14, .4, sign, bev=.03)
    for i in range(5): p.box(x + (i - 2) * w * .13, y - .15, h + 1.29, w * .08, .03, .14, 0xFFF0C8, bev=0, glow=True)


GOLD = 0xF2B632


def balcony(p, x, y, z, w, c, floor, plants=False):
    p.box(x, y - .42, z - .1, w, .85, .1, floor, bev=.02); p.box(x, y - .82, z + .62, w, .06, .07, c, bev=0); p.box(x, y - .82, z + .05, w, .05, .05, c, bev=0)
    n = int(w / .2)
    for i in range(n + 1): p.box(x - w / 2 + .03 + (w - .06) * i / n, y - .82, z, .04, .04, .65, c, bev=0)
    for s in (-1, 1): p.box(x + s * (w / 2 - .03), y - .42, z + .62, .06, .8, .07, c, bev=0)
    if plants: flowers(p, x, y - .95, z + .25, w * .8, 0xB9603C)


def solid(p, v, f, c, **k): return p._add(v, f, (0, 0, 0), (0, 0, 0), c, k.get('tint', False), False, smooth=False)


def hip(p, x, y, z, w, d, h, c, rib=None, inset=None):
    """A roof with four slopes; ribs show the rows of tiles on the front."""
    a, b, i = w / 2, d / 2, d / 2 if inset is None else inset; i = min(i, a - .05)
    p.box(x, y, z - .1, w, d, .14, rib or c, bev=0)
    solid(p, [(x - a, y - b, z + .04), (x + a, y - b, z + .04), (x + a, y + b, z + .04), (x - a, y + b, z + .04), (x - a + i, y, z + h), (x + a - i, y, z + h)],
          [(0, 1, 5, 4), (1, 2, 5), (2, 3, 4, 5), (3, 0, 4), (3, 2, 1, 0)], c)
    if rib:
        for k in range(1, 5): t = k / 5; p.box(x, y - b * (1 - t), z + .02 + h * t, w - 2 * i * t, .07, .07, rib, bev=0)
        p.box(x, y, z + h - .03, w - 2 * i + .1, .16, .1, rib, bev=0)


def gable(p, x, y, z, w, d, h, wall, c, over=.35, snow=None, edge=None):
    """A roof whose pointed side faces the street."""
    solid(p, [(x - w / 2, y - d / 2, z), (x + w / 2, y - d / 2, z), (x, y - d / 2, z + h), (x - w / 2, y + d / 2, z), (x + w / 2, y + d / 2, z), (x, y + d / 2, z + h)], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], wall)
    a = math.atan2(h, w / 2); L = math.hypot(h, w / 2) + over
    for s in (-1, 1):
        mx, mz = x + s * math.cos(a) * L / 2, z + h - math.sin(a) * L / 2
        p.box(mx, y - over / 2, mz, L, d + over, .13, c, bev=0, rot=(0, s * a, 0))
        if edge: p.box(mx, y - d / 2 - over - .02, mz - .05, L, .08, .2, edge, bev=0, rot=(0, s * a, 0))
        if snow: p.box(mx + s * math.sin(a) * .13, y - over / 2, mz + math.cos(a) * .13, L - .06, d + over - .1, .2, snow, bev=.07, rot=(0, s * a, 0))


def chimney(p, x, y, z, c, h=.9): p.box(x, y, z, .5, .5, h, c, bev=.02); p.box(x, y, z + h, .6, .6, .1, 0x8FA1AA, bev=0); [p.cyl(x + s * .13, y, z + h + .1, .08, .22, TERRA, n=8, bev=0) for s in (-1, 1)]


def body(p, x, w, h, c, d=6.2, fwd=0): p.box(x, FACE - fwd + d / 2, .1, w, d, h, c, bev=.04); return FACE - fwd


# ---- Port Sol: low beach houses in ice cream colours, flat roofs, balconies, parasols
def _beach(units, seed):
    p = P(); r = random.Random(seed); ground(p, 0xF3E3C2, 0xE2CFA6)
    for x, w, floors, c, a, kind, fwd in units:
        h = 2.75 + (floors - 1) * 2.35; y = body(p, x, w, h, c, fwd=fwd); n = max(1, int(w / 1.55))
        p.box(x, y + 3.1, h + .05, w + .14, 6.4, .3, 0xFFFFFF, bev=.05); p.box(x, y + 3.1, h + .3, w - .3, 5.9, .08, 0xF1DDB8, bev=0)
        p.box(x, y - .02, 2.72, w + .04, .12, .12, 0xFFFFFF, bev=0)
        if kind == 'shop': shop(p, x, y, w - .8, 0xFFFFFF, a, 0xFFFFFF, a)
        else: door(p, x - w / 2 + 1.0, y, a, 0xFFFFFF); [window(p, x - w / 2 + 2.5 + i * 1.45, y, 1.0, .85, 1.1, 0xFFFFFF, r, shutter=None, box=a) for i in range(max(0, int((w - 2.4) / 1.4)))]
        for f in range(1, floors):
            z = 2.95 + (f - 1) * 2.35
            if (f + len(kind)) % 2: balcony(p, x, y, z, w - .7, 0xFFFFFF, 0xFFFFFF)
            for i in range(n): window(p, x - w / 2 + w * (i + .5) / n, y, z + (.1 if (f + len(kind)) % 2 else .5), .85, 1.55 if (f + len(kind)) % 2 else 1.15, 0xFFFFFF, r, shutter=None if (f + len(kind)) % 2 or w / n < 1.7 else a)
        if w > 3.4:   # a roof terrace
            p.cyl(x + .6, y + 1.5, h + .38, .04, 1.9, 0xFFFFFF, n=8, bev=0)
            for i in range(8): q = i * PI / 4; p.prism(x + .6, y + 1.5, h + 2.0, [(0, 0), (1.05 * math.cos(q), 1.05 * math.sin(q)), (1.05 * math.cos(q + PI / 4), 1.05 * math.sin(q + PI / 4))], .06, a if i % 2 else 0xFFFFFF, bev=0)
            p.lathe(x + .6, y + 1.5, h + 2.05, [(1.04, 0), (0, .32)], a, n=8); p.box(x - .7, y + 1.3, h + .38, .55, 1.3, .22, 0xFFD25E, bev=.04)
        else: _palm_pot(p, x, y + 1.0, h + .38)
    return p


def _palm_pot(p, x, y, z):
    p.lathe(x, y, z, [(0, 0), (.24, 0), (.32, .4), (.26, .4), (0, .34)], TERRA, n=12)
    for i in range(7): a = i * .9; p.box(x + .28 * math.cos(a), y + .28 * math.sin(a), z + .62, .62, .15, .04, (0x4FA35F, 0x5DB56B)[i % 2], bev=0, rot=(0, -.5, a))


def house_portsol_a(): return _beach([(-2.25, 4.4, 2, 0xFFB9A3, 0xE4573D, 'shop', .2), (2.25, 4.4, 3, 0x9FDCD0, 0x2F8F9A, 'home', 0)], 1)
def house_portsol_b(): return _beach([(-3.0, 2.9, 3, 0xFFE08A, 0xF08A3C, 'home', 0), (1.45, 5.9, 2, 0xF9F1E2, 0x3E8FC4, 'shop', .25)], 2)
def house_portsol_c(): return _beach([(-1.5, 5.9, 3, 0xA9D4F2, 0x2F6FA8, 'home', .1), (3.0, 2.9, 2, 0xFFC4D2, 0xD9567C, 'shop', .3)], 3)
def house_portsol_d(): return _beach([(-3.0, 2.9, 2, 0xC9E8A8, 0x5BA552, 'shop', .2), (0, 2.9, 3, 0xFFCFA0, 0xE4573D, 'home', 0), (3.0, 2.9, 2, 0xD5C6F0, 0x7A5BD0, 'home', .2)], 4)


# ---- Kirabashi: tall narrow towers with lit signs beside old wooden tea houses
def _tower(p, r, x, w, floors, c, trim, neon, fwd=0, sign=1):
    h = 2.7 + (floors - 1) * 2.0; y = body(p, x, w, h, c, fwd=fwd); n = max(2, int(w / .95))
    p.box(x, y + 3.1, h + .05, w + .12, 6.35, .2, trim, bev=.03); shop(p, x, y, w - .5, trim, neon[0], 0x3D3470, trim)
    for f in range(1, floors):
        z = 3.35 + (f - 1) * 2.0; p.box(x, y - .03, z - .38, w + .04, .12, .1, trim, bev=0)
        for i in range(n): window(p, x - w / 2 + (w - .5 * (sign != 0)) * (i + .5) / n + (.5 if sign < 0 else 0), y, z, .6, 1.15, trim, r, bars=(0, 1), sill=False, on=.68)
    if sign:   # the standing sign on the corner
        sx = x + sign * (w / 2 - .22); sh = min(h - 3.6, 4.6); p.box(sx, y - .42, 3.1, .5, .72, sh, 0x2E2750, bev=.03)
        k = int(sh / .62)
        for i in range(k): p.box(sx, y - .8, 3.22 + i * .62, .34, .04, .42, neon[i % len(neon)], bev=.01, glow=True)
        for i in range(k): p.box(sx - sign * .27, y - .42, 3.22 + i * .62, .04, .46, .42, neon[(i + 1) % len(neon)], bev=.01, glow=True)
    p.box(x - w * .2, y + 2, h + .25, .9, .9, .6, 0x8E8AA0, bev=.03); p.cyl(x + w * .22, y + 2.2, h + .25, .42, .9, 0x8A5D3B, n=14); p.lathe(x + w * .22, y + 2.2, h + 1.15, [(.5, 0), (0, .35)], 0x3D3470, n=14)
    p.tube([(x - w / 2, y - .06, h + .3), (x + w / 2, y - .06, h + .3)], .05, neon[0], m=5, glow=True)


def _teahouse(p, r, x, w, fwd=.3):
    h = 2.7; y = body(p, x, w, h, 0xE9DDC4, fwd=fwd)
    for i in range(int(w / .95) + 1): p.box(x - w / 2 + .08 + i * (w - .16) / int(w / .95), y - .04, .1, .13, .1, h, 0x5E3B2A, bev=0)
    for z in (.12, 1.95, h): p.box(x, y - .04, z, w, .11, .13, 0x5E3B2A, bev=0)
    n = int(w / .95)
    for i in range(n):
        if i == n // 2: p.box(x - w / 2 + w * (i + .5) / n, y - .05, .2, .72, .06, 1.7, 0x3F6FA0, bev=0); p.box(x - w / 2 + w * (i + .5) / n, y - .1, 1.5, .74, .04, .45, 0x33507A, bev=0)
        else: lit(p.box(x - w / 2 + w * (i + .5) / n, y - .03, .75, .72, .06, 1.15, 0xFFF3DC, bev=0)); [p.box(x - w / 2 + w * (i + .5) / n + k * .18, y - .07, .75, .03, .04, 1.15, 0x5E3B2A, bev=0) for k in (-1, 0, 1)]
    hip(p, x, y + 2.6, h + .2, w + .5, 7.2, 1.0, 0x4B5470, 0x5E6886, 2.2); p.box(x, y + 2.7, h + .9, w * .62, 3.6, 1.3, 0xE9DDC4, bev=0)
    [window(p, x + s * w * .16, y + .88, h + 1.25, .7, .65, 0x5E3B2A, r, bars=(2, 0), sill=False, on=1) for s in (-1, 1)]; hip(p, x, y + 2.7, h + 2.3, w * .62 + .8, 4.8, 1.2, 0x4B5470, 0x5E6886, 1.8)
    for s in (-1, 1): p.ball(x + s * w * .36, y - .8, 2.2, .24, 0xFF6A4C, sc=(1, 1, 1.2), n=14, glow=True); [p.cyl(x + s * w * .36, y - .8, z, .1, .05, DARK, n=10, bev=0) for z in (1.9, 2.46)]


PINKN, CYANN, YELL, GREENN = 0xFF7AC2, 0x6FE8F2, 0xFFD36B, 0x9CF2A8


def _neon(parts, seed):
    p = P(); r = random.Random(seed); ground(p, 0x9C98B4, 0x7F7A9C)
    for q in parts: (_tower if len(q) > 3 else _teahouse)(p, r, *q)
    return p


def house_kirabashi_a(): return _neon([(-2.6, 3.7, 5, 0x5A4F96, 0x3D3470, (PINKN, YELL), 0, 1), (1.95, 4.9)], 5)
def house_kirabashi_b(): return _neon([(-3.0, 2.9, 4, 0x8C6BC4, 0x4A3A80, (CYANN, PINKN), .2, -1), (.05, 3.0, 5, 0x3F5C8C, 0x2B3A66, (YELL, CYANN), 0, 1), (3.05, 2.8, 4, 0xC46A9C, 0x6A3560, (GREENN, YELL), .3, 1)], 6)
def house_kirabashi_c(): return _neon([(-1.95, 4.9), (2.6, 3.7, 4, 0x3E8A94, 0x2A5560, (PINKN, CYANN), 0, -1)], 7)
def house_kirabashi_d(): return _neon([(-2.3, 4.2, 4, 0x4A5590, 0x2E3560, (CYANN, YELL), .2, 1), (2.25, 4.4, 5, 0x7A5AA8, 0x46346E, (PINKN, GREENN), 0, -1)], 8)


# ---- Alpenhof: wooden chalets on stone, steep roofs under snow, flower balconies
def _chalet(p, r, x, w, wood, accent, fwd=0, shopc=None, floors=2):
    d = 5.6; y = body(p, x, w, 2.6, 0xE8DDCB, d, fwd); p.box(x, y - .04, .1, w + .04, .16, .75, 0xA79C8E, bev=.03)
    for i in range(int(w / .7)): p.box(x - w / 2 + .4 + i * .7, y - .13, .2 + .3 * (i % 2), .42, .05, .22, 0x8E8478, bev=0)
    h = 2.6 + (floors - 1) * 2.2; p.box(x, y + d / 2, 2.6, w + .12, d + .1, h - 2.5, wood, bev=.03)
    for k in range(1, int((h - 2.6) / .45) + 1): p.box(x, y - .07, 2.6 + k * .45, w + .1, .03, .05, 0x5E3B2A, bev=0)
    if shopc: shop(p, x, y, w - .9, 0x6B4330, shopc, 0xFFFFFF, 0x6B4330)
    else: door(p, x - w * .22, y, accent, 0x6B4330); window(p, x + w * .2, y, 1.05, .95, 1.0, 0x6B4330, r, shutter=accent, on=1)
    n = max(2, int(w / 1.75))
    for f in range(1, floors):
        z = 2.75 + (f - 1) * 2.2; balcony(p, x, y - .05, z, w - .3, 0x6B4330, 0x7E5230, plants=f == 1)
        for i in range(n): window(p, x - w / 2 + w * (i + .5) / n, y - .06, z + .3, .75, 1.2, 0xFFF3DC, r, shutter=accent if w / n > 1.6 else None, on=.85)
    rh = w * .52; gable(p, x, y + d / 2, h + .1, w + .1, d, rh, wood, 0x6B4330, over=.65, snow=SNOW, edge=0x5E3B2A)
    window(p, x, y - .02, h + .55, .8, .85, 0xFFF3DC, r, on=1); p.box(x + w * .25, y + d * .6, h + rh * .3, .55, .55, rh * .75 + .3, 0xA79C8E, bev=.02); p.box(x + w * .25, y + d * .6, h + rh * 1.05 + .3, .7, .7, .16, SNOW, bev=.05)


def _alp(parts, seed):
    p = P(); r = random.Random(seed); ground(p, 0xEAF3F8, 0xD2E2EC)
    for q in parts: _chalet(p, r, *q)
    for i in range(3): p.lathe(-3.4 + i * 3.3, -3.95, .08, [(0, .26), (.35, .2), (.6, 0)], SNOW, n=12)
    return p


def house_alpenhof_a(): return _alp([(-2.0, 4.7, 0xA8774E, 0xC8453A, 0, None, 2), (2.65, 3.4, 0x8E5A35, 0x3F7F5A, .3, 0x3F7F5A, 2)], 9)
def house_alpenhof_b(): return _alp([(0, 6.6, 0x94623E, 0x3E6FA0, 0, 0xC8453A, 2)], 10)
def house_alpenhof_c(): return _alp([(-2.6, 3.4, 0xB88355, 0x3F7F5A, .2, None, 2), (1.95, 4.7, 0x7E5230, 0xD9902F, 0, None, 3)], 11)
def house_alpenhof_d(): return _alp([(-2.2, 4.0, 0x8E5A35, 0xC8453A, .2, 0x3E6FA0, 2), (2.3, 4.0, 0xA8774E, 0x3E6FA0, 0, None, 2)], 12)


# ---- Bellacosta: sun-bleached plaster, clay roofs, green shutters, arches, washing on the line
def _villa(p, r, x, w, floors, c, shut, fwd=0, kind='home', roof=1.1):
    h = 2.8 + (floors - 1) * 2.35; y = body(p, x, w, h, c, fwd=fwd); T = 0xFBF0DA; n = max(1, int(w / 1.75))
    p.box(x, y - .02, .1, w + .04, .09, .5, 0xC9AE86, bev=0); p.box(x, y - .02, 2.78, w + .04, .12, .12, T, bev=0)
    if kind == 'arches':
        k = int(w / 1.45)
        for i in range(k):
            ax = x - w / 2 + w * (i + .5) / k; p.box(ax, y, .1, 1.12, .12, 1.65, T, bev=0); disc(p, ax, y, 1.75, .56, .12, T, n=22, bev=0)
            lit(p.box(ax, y - .06, .1, .86, .08, 1.65, GLASS_DAY, bev=0)); lit(disc(p, ax, y - .055, 1.75, .43, .08, GLASS_DAY, n=22, bev=0)); p.box(ax, y - .12, .1, .05, .05, 1.65, 0x7E5230, bev=0); p.box(ax, y - .12, 1.68, .86, .05, .07, 0x7E5230, bev=0)
    elif kind == 'shop': shop(p, x, y, w - .8, T, shut, 0xFFF3DC, 0x7E5230)
    else: door(p, x - w / 2 + 1.0, y, 0x7E5230, T, arch=True); [window(p, x - w / 2 + 2.6 + i * 1.7, y, 1.05, .8, 1.05, T, r, shutter=shut) for i in range(max(0, int((w - 2.2) / 1.7)))]
    for f in range(1, floors):
        z = 3.35 + (f - 1) * 2.35
        for i in range(n):
            wx = x - w / 2 + w * (i + .5) / n; window(p, wx, y, z, .8, 1.3, T, r, shutter=shut, box=0xB9603C if (i + f) % 2 else None)
    hip(p, x, y + 2.9, h + .15, w + .5, 7.0, roof, 0xC8643C, 0xDB7D50)
    for i in range(int((w + .4) / .36)): p.cyl(x - w / 2 - .1 + i * .36, y - .58, h + .05, .1, .16, 0xDB7D50, n=8, bev=0, rot=(PI / 2, 0, 0))


def _clay(parts, seed, line=None):
    p = P(); r = random.Random(seed); ground(p, 0xDCC49A, 0xC4A878)
    for q in parts: _villa(p, r, *q)
    if line:   # washing between two windows
        x0, x1, z = line; p.tube([(x0, FACE - .75, z), ((x0 + x1) / 2, FACE - .75, z - .14), (x1, FACE - .75, z)], .015, 0xFFFFFF, m=4)
        for x in (x0, x1): p.box(x, FACE - .38, z - .03, .05, .8, .05, DARK, bev=0)
        for i in range(5): t = (i + .7) / 5.4; p.box(x0 + (x1 - x0) * t, FACE - .75, z - .62 - .1 * (i % 2), .34, .03, .55, (0xFFFFFF, 0xE4573D, 0xBFE0F2, 0xFFD25E, 0xFFFFFF)[i], bev=0)
    for s in (-1, 1): p.lathe(s * 4.1, -3.9, .1, [(0, 0), (.22, 0), (.32, .4), (.27, .4), (0, .34)], TERRA, n=12); p.ball(s * 4.1, -3.9, .68, .32, 0x6E9A56, n=12)
    return p


def house_bellacosta_a(): return _clay([(-2.2, 4.3, 3, 0xF4CE8C, 0x4F8A6A, 0), (2.25, 4.3, 2, 0xF6E3C0, 0x3E7FA0, .25, 'shop')], 13, (-3.9, -.6, 5.55))
def house_bellacosta_b(): return _clay([(0, 7.6, 2, 0xE9A585, 0x4F8A6A, .1, 'arches', 1.4)], 14)
def house_bellacosta_c(): return _clay([(-3.0, 2.9, 2, 0xF7EBD2, 0xB9603C, .2, 'shop'), (1.5, 5.8, 3, 0xEBB56E, 0x5A8F5A, 0, 'arches')], 15)
def house_bellacosta_d(): return _clay([(-1.6, 5.6, 2, 0xF2D9B0, 0x4F8A6A, .15), (2.95, 3.0, 3, 0xDE8F70, 0x3E7FA0, 0)], 16, (1.7, 4.2, 5.55))


# ---- Rivermouth: rows of red brick with bay windows, slate roofs, chimneys and painted doors
def _terrace(p, r, x, w, c, dr, fwd=0, kind='bay', floors=2):
    h = 2.7 + (floors - 1) * 2.3; y = body(p, x, w, h, c, fwd=fwd); T = 0xF3EDE0
    p.box(x, y - .03, 2.6, w + .02, .12, .16, T, bev=0); p.box(x, y - .05, h - .05, w + .04, .2, .2, T, bev=0)
    for k in range(int(h / .6)):   # a few paler bricks
        for j in range(int(w / 1.1)): p.box(x - w / 2 + .35 + j * 1.1 + .5 * (k % 2), y - .01, .5 + k * .6, .34, .03, .13, 0xD08A72 if c != 0xD9C39A else 0xC4AB80, bev=0)
    if kind == 'pub': shop(p, x, y, w - .7, 0x2F5A48, 0x2F5A48, 0xE9D9A8, 0x2F5A48); p.box(x + w / 2 - .25, y - .55, 3.35, .08, .7, .75, GOLD, bev=.02); p.box(x + w / 2 - .25, y - .5, 4.15, .05, .95, .06, DARK, bev=0)
    else:
        door(p, x - w / 2 + .85, y, dr, T); bx = x + w / 2 - 1.2
        for z, hh in ((.1, 2.35),) + (((2.75, 1.75),) if kind == 'tall' else ()):
            p.prism(bx, y, z, [(-.95, .05), (-.6, -.55), (.6, -.55), (.95, .05)], hh, T, bev=0); lit(p.box(bx, y - .56, z + .75, .95, .05, hh - 1.05, GLASS_DAY, bev=0)); p.box(bx, y - .6, z + .75, .05, .04, hh - 1.05, T, bev=0)
            for s in (-1, 1): lit(p.box(bx + s * .79, y - .27, z + .75, .4, .05, hh - 1.05, GLASS_DAY, bev=0, rot=(0, 0, s * 1.04)))
        p.prism(bx, y, 2.45 if kind != 'tall' else 4.5, [(-1.05, .05), (-.68, -.65), (.68, -.65), (1.05, .05)], .14, 0x4D5B64, bev=0)
    n = max(1, int(w / 1.4))
    for f in range(1, floors):
        z = 3.25 + (f - 1) * 2.3
        for i in range(n):
            wx = x - w / 2 + w * (i + .5) / n
            if kind == 'tall' and f == 1 and wx > x: continue
            window(p, wx, y, z, .78, 1.25, T, r)
    b = 6.3; solid(p, [(x - w / 2, y - .15, h + .1), (x + w / 2, y - .15, h + .1), (x + w / 2, y + b, h + .1), (x - w / 2, y + b, h + .1), (x - w / 2, y + b / 2, h + 1.9), (x + w / 2, y + b / 2, h + 1.9)], [(0, 1, 5, 4), (2, 3, 4, 5), (1, 2, 5), (3, 0, 4), (3, 2, 1, 0)], 0x5A6B78)
    for k in range(1, 5): t = k / 5; p.box(x, y - .15 + (b / 2 + .15) * t, h + .08 + 1.8 * t, w, .06, .06, 0x6C7E8B, bev=0)
    chimney(p, x + w / 2 - .4, y + b / 2, h + 1.2, c, 1.25)


def _brick(parts, seed):
    p = P(); r = random.Random(seed); ground(p, 0xA9B4B8, 0x8C989E)
    for q in parts: _terrace(p, r, *q)
    for x in (-4.2, 4.2): p.box(x, -3.95, .1, .5, .5, .4, 0x5C6B75, bev=.03); p.ball(x, -3.95, .72, .32, 0x4E8A58, n=12)
    return p


def house_rivermouth_a(): return _brick([(-3.0, 2.95, 0xB8604F, 0x2F5F8A, 0), (0, 2.95, 0xB8604F, 0xD9A32F, 0), (3.0, 2.95, 0xB8604F, 0x3F7F5A, 0)], 17)
def house_rivermouth_b(): return _brick([(-1.55, 5.8, 0x9C5144, 0x2F5A48, .15, 'pub', 3), (2.95, 3.0, 0xC97A5E, 0xC8453A, 0, 'tall', 3)], 18)
def house_rivermouth_c(): return _brick([(-2.25, 4.4, 0xD9C39A, 0x33507A, 0, 'tall', 3), (2.25, 4.4, 0xB05A4A, 0x3F7F5A, .15, 'bay', 2)], 19)
def house_rivermouth_d(): return _brick([(-3.0, 2.95, 0xC97A5E, 0x7A3F6A, 0, 'tall', 3), (0, 2.95, 0xA85648, 0xF3EDE0, 0, 'tall', 3), (3.0, 2.95, 0xC97A5E, 0x2F5F8A, 0, 'tall', 3)], 20)


MODELS = {k: f for k, f in list(globals().items()) if k.startswith('house_')}
