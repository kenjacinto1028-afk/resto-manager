"""Building pieces: awnings, doors, windows, counters and signs. Unity x = -Blender x."""
from kit import *
FOLDER, SCALE, ICONS, LIMIT = 'Building', 1.0, None, 6000


def _stripes(p, which, n, w, depth, y0, z0, drop, lip=.22, tint=True):
    """Every second stripe of a sloping striped awning with a scalloped lip. y0 = back edge, going to -y (the street)."""
    a = math.atan2(drop, depth); L = math.hypot(drop, depth)
    for i in range(n):
        if i % 2 != which: continue
        x = -(-n * w / 2 + w * (i + .5))
        p.box(x, y0 - depth / 2, z0 - drop / 2 - .03, w, L, .06, 0xFFFFFF, bev=.012, rot=(a, 0, 0), tint=tint, seg=1)
        r = w / 2; k = 7
        pts = [(-r, 0), (-r, -(lip - r * .8))] + [(-r * math.cos(math.pi * j / k), -(lip - r * .8) - r * .8 * math.sin(math.pi * j / k)) for j in range(1, k)] + [(r, -(lip - r * .8)), (r, 0)]
        p.prism(x, y0 - depth - .005, z0 - drop - .0, pts, .04, 0xFFFFFF, bev=0, rot=(math.pi / 2, 0, 0), tint=tint)
        p.parts[-1].location = (x, y0 - depth + .0, z0 - drop + .02)


def stand_frame():
    """What carries the stand's cloth roof: four posts with metal shoes, beams all round and a rafter. The roof is 6 cm thick and drops .22 over 3.9 m."""
    p = P(); G, SHOE, slope = 0xF4EFE6, 0x4A4F58, .22 / 3.9
    under = lambda y: 2.475 - (.9 - y) * slope          # the underside of the cloth
    F, B, X, a = -2.72, .74, 2.12, math.atan(slope)     # front and back posts; the back ones stand just behind the wall
    for s in (-1, 1):
        for y in (F, B):
            p.box(s * X, y, 0, .13, .13, under(y) - .03, G, bev=.022, tint=True); p.box(s * X, y, 0, .2, .2, .15, SHOE, bev=.03)
        L = B - F; m = (B + F) / 2
        p.box(s * X, m, under(m) - .1, .09, L, .1, G, bev=.018, rot=(a, 0, 0), tint=True)
        p.tube([(s * X, F + .02, 1.78), (s * X, F + .36, under(F) - .06)], .032, G, m=8, tint=True)          # braces
        p.tube([(s * (X - .02), F, 1.78), (s * (X - .36), F, under(F) - .06)], .032, G, m=8, tint=True)
    m = (B + F) / 2
    p.box(0, m, under(m) - .075, .07, B - F, .08, G, bev=.015, rot=(a, 0, 0), tint=True)
    for y in (-1.75, -.65):                              # two hanging lamps, lit after dark
        z = under(y) - .28; p.cyl(0, y, z, .008, .24, DARK, n=6, bev=0); p.lathe(0, y, z - .1, [(.15, 0), (.13, .05), (.04, .12), (0, .125)], TEAL, n=20); p.ball(0, y, z - .09, .062, 0xFFE3A8, n=12, glow=True)
    for y in (F, B): p.box(0, y, under(y) - .11, 2 * X, .1, .11, G, bev=.02, tint=True)
    return p


def stand_awning(which):
    p = P(); _stripes(p, which, 12, .4, 3.9, .9, 2.5, .22, .26); return p


def door_awning(which):
    p = P(); _stripes(p, which, 8, .27, .8, 0, 2.42, .28, .2); return p


def door_frame():
    p = P(); G = 0x2F6F62
    for s in (-1, 1): p.box(s * .8, 0, 0, .17, .2, 2.3, G, bev=.03); p.box(s * .8, 0, 0, .23, .26, .16, 0x265A50, bev=.03)
    p.box(0, 0, 2.24, 1.86, .24, .17, G, bev=.035)
    # the door stands open against the right post, glass with a small sign
    p.box(-.79, .46, .06, .06, .74, 1.95, 0x3B8573, bev=.02); p.box(-.755, .46, .85, .03, .54, .98, 0xCDE9F2, bev=.01); p.box(-.735, .46, 1.35, .03, .3, .16, CREAM, bev=.01)
    p.ball(-.73, .16, .95, .04, BRASS); p.box(0, -.38, .0, 1.2, .62, .025, 0x8A6A4F, bev=.01); p.box(0, -.38, .012, 1.04, .46, .022, 0xC79A6B, bev=.008)
    return p


def sign_board():
    p = P(); p.box(0, 0, 0, 3.24, .1, .74, CREAM, bev=.05); p.box(0, -.035, .06, 3.08, .1, .62, 0xF4EFE6, bev=.04, tint=True)
    for s in (-1, 1): p.cyl(s * 1.2, .02, -1.96, .04, 2.3, DARK); p.cyl(s * 1.2, .02, -1.96, .08, .05, DARK); p.ball(s * 1.44, -.1, .37, .035, BRASS, n=10)
    return p


def counter():
    """The long front counter, 7.4 x 0.6, top at 0.95."""
    p = P(); p.box(0, 0, 0, 7.36, .52, .12, WOOD3 and 0x6B4630, bev=.02); p.box(0, 0, .1, 7.4, .56, .8, 0xF3E3C6, bev=.03)
    for i in range(9): p.box(-3.28 + i * .82, -.275, .2, .68, .05, .56, 0x7FBFAE if i % 2 else 0x8ACBB9, bev=.02)
    for i in range(9): p.box(-3.28 + i * .82, .275, .2, .68, .04, .56, 0xE3CFA9, bev=.02)
    p.box(0, 0, .88, 7.52, .72, .07, 0xB97A47, bev=.03); p.box(0, -.36, .87, 7.52, .03, .05, 0x8E5A35, bev=.01)
    return p


def pastry_case():
    """A small glass cake case for the counter, 0.9 wide."""
    p = P(); p.box(0, 0, 0, .9, .42, .07, WOOD2, bev=.02); p.box(0, .19, .07, .86, .03, .36, CREAM, bev=.01); p.box(0, .0, .41, .9, .42, .035, 0xD8EDF3, bev=.012)
    for s in (-1, 1): p.box(s * .43, 0, .07, .025, .4, .35, 0xBFE0EA, bev=.008)
    p.box(0, .02, .235, .83, .3, .02, 0xE8F4F7, bev=.006)
    for i, c in enumerate((0xF29DB8, 0x7A4229, 0xFFE3A8, 0x8CCB9A)):
        p.cyl(-.3 + i * .2, .0, .07, .075, .07, c, n=14); p.ball(-.3 + i * .2, 0, .15, .022, RED, n=8)
        p.ball(-.3 + i * .2, .0, .285, .06, [BUN, 0xF6B08A, CRUST, BUN][i], sc=(1.2, .8, .7), n=12)
    return p


def window_big():
    """Framed window for the inside of a tall wall: 1.6 x 1.25, origin at the middle of its back."""
    p = P(); p.box(0, -.03, -.64, 1.66, .08, 1.28, 0xFFFBF2, bev=.03); p.box(0, -.06, -.55, 1.46, .05, 1.1, 0xBFE3F0, bev=0)
    p.prism(-.25, -.088, -.45, [(-.35, 0), (-.2, 0), (.15, .9), (0, .9)], .006, 0xE6F6FB, bev=0, rot=(math.pi / 2, 0, 0)); p.parts[-1].location = (-.25, -.09, -.45)
    p.box(0, -.08, -.56, .06, .05, 1.12, 0xFFFBF2, bev=.012); p.box(0, -.08, -.03, 1.48, .05, .06, 0xFFFBF2, bev=.012)
    p.box(0, -.1, -.72, 1.84, .2, .07, 0xFFFBF2, bev=.02)
    return p


def window2():
    """The second serving window over the counter: posts from y 0.95, 0.9 wide."""
    p = P(); G = 0x2F6F62
    for s in (-1, 1): p.box(s * .42, 0, .95, .09, .1, 1.0, G, bev=.02)
    p.box(0, 0, 1.9, .98, .12, .1, G, bev=.02); p.box(0, -.02, 2.0, .62, .08, .26, CREAM, bev=.03); p.ring(-.16, -.07, 2.13, .06, .018, RED, rot=(math.pi / 2, 0, 0)); p.box(.1, -.07, 2.1, .26, .02, .05, TEAL, bev=.008)
    return p


def street_sign():
    """The A-board you buy to pull people in: a big hot dog and an arrow."""
    p = P()
    for s in (-1, 1): p.box(0, s * .17, 0, 1.0, .05, 1.35, WOOD, bev=.02, rot=(s * .17, 0, 0))
    p.box(0, -.2, .1, .84, .05, 1.1, 0x35544A, bev=.015, rot=(-.17, 0, 0))
    def on(z, d=0): return -.265 + (z - .1) * .172 + d
    p.tube([(-.24, on(.86), .86), (.24, on(.86), .86)], .1, BUN, m=10); p.tube([(-.3, on(.89, -.05), .89), (.3, on(.89, -.05), .89)], .06, 0xC44A2F, m=10)
    p.tube([(-.22 + i * .055, on(.9, -.105), .9 + .025 * (-1) ** i) for i in range(9)], .013, 0xFFCF3D, m=6)
    p.box(0, on(.62), .6, .5, .02, .045, CREAM, bev=.006); p.box(0, on(.53), .51, .36, .02, .045, 0xFFD25E, bev=.006)
    p.prism(0, 0, 0, [(-.26, .05), (-.26, -.05), (.05, -.05), (.05, -.13), (.27, 0), (.05, .13), (.05, .05)], .025, RED, bev=.005, rot=(math.pi / 2 - .17, 0, 0)); p.parts[-1].location = (0, on(.3, -.01), .3)
    return p


def menu_card():
    p = P(); p.box(0, 0, 0, .3, .16, .035, WOOD2, bev=.012); p.box(0, .01, .03, .27, .03, .33, CREAM, bev=.012, rot=(-.18, 0, 0))
    for i, c in enumerate((RED, 0x8A6F62, 0x8A6F62, 0x8A6F62)): p.box(0, -.032 + i * -.0 + .012 * (3 - i), .3 - i * .06, [.16, .2, .18, .2][i], .01, .025, c, bev=0, rot=(-.18, 0, 0))
    return p


def corner_post():
    """A slim lamp post for the corner of the dining front, 2.3 m, with a warm globe."""
    p = P(); p.cyl(0, 0, 0, .09, .12, DARK); p.cyl(0, 0, .1, .045, 2.0, DARK); p.ring(0, 0, 2.08, .05, .02, BRASS); p.ball(0, 0, 2.22, .13, 0xFFE3A8, glow=True); p.cyl(0, 0, 2.33, .06, .05, DARK)
    return p


def window_box():
    """The flower box you buy as a decoration, 0.92 wide, hung on the front. The game adds the blossoms in the colours you choose."""
    p = P(); p.box(0, 0, 0, .92, .2, .17, WOOD2, bev=.02); p.box(0, -.1, .115, .96, .025, .06, WOOD3, bev=.01); p.box(0, -.1, .03, .96, .025, .06, WOOD, bev=.01)
    for i in range(7): p.ball(-.36 + i * .12, .02 * (-1) ** i, .185, .085, 0x5FA04E if i % 2 else 0x77B85C, sc=(1, 1, .75), n=12)
    return p


def blossom():
    p = P(); p.ball(0, 0, .02, .03, 0xFFE27A, n=8)
    for i in range(5): a = i * math.tau / 5; p.ball(.036 * math.cos(a), .036 * math.sin(a), 0, .034, CREAM, sc=(1, 1, .7), n=8, tint=True)
    return p


def neon_board():
    """The board behind the OPEN sign, 1.1 x 0.5, middle at the origin, its face to the front."""
    p = P(); p.box(0, .02, -.25, 1.1, .06, .5, 0x2A2438, bev=.028)
    x, z, k = .49, .19, .05
    p.tube([(-x + k, -.03, -z), (x - k, -.03, -z), (x, -.03, -z + k), (x, -.03, z - k), (x - k, -.03, z), (-x + k, -.03, z), (-x, -.03, z - k), (-x, -.03, -z + k), (-x + k, -.03, -z)], .014, 0xFFD98A, m=6, glow=True)
    for s in (-1, 1): p.cyl(s * .4, .02, -.42, .02, .2, DARK)
    return p


MODELS = {'window_box': window_box, 'blossom': blossom, 'neon_board': neon_board, 'stand_frame': stand_frame, 'stand_awning_a': lambda: stand_awning(0), 'stand_awning_b': lambda: stand_awning(1), 'door_awning_a': lambda: door_awning(0), 'door_awning_b': lambda: door_awning(1),
          'door_frame': door_frame, 'sign_board': sign_board, 'counter': counter, 'pastry_case': pastry_case, 'window_big': window_big, 'window2': window2, 'street_sign': street_sign, 'menu_card': menu_card, 'corner_post': corner_post}
