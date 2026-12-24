"""Shapes for dishes the player invents (step 6.14): one per base. The filling is tint=True: the game paints it in the colour of the main ingredient. Plus the two stand-ins for a dish without a model."""
from food_parts import *
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3800
F = 0xF6EADB   # the painted part, near white
PICTURE = {'F': 0xDB9A55}   # its colour in the menu picture


def filling(p, x, y, z, r, seed=1, n=9, s=.1):
    p.scatter(seed, n, r, z, lambda a, b, q, i: chunk(p, a, b, z, s, F, q) or None, x, y)
    for o in p.parts[-n:]: o['slot'] = 1


def own_wrap(bread=0xF3D79A):
    p = P(); z = board(p, 1.0, .62)
    for y, a in ((.13, .12), (-.14, -.1)):
        p.tube([(-.34, y, z + .13), (.34, y, z + .13)], .13, bread, m=12); p.cyl(.35, y, z + .02, .112, .02, 0x7DBE55, rot=(0, math.pi / 2, 0), n=14, bev=0); p.parts[-1].location = (.345, y, z + .13)
        p.cyl(.35, y, z, .08, .03, F, rot=(0, math.pi / 2, 0), n=12, bev=0, tint=True); p.parts[-1].location = (.355, y, z + .13)
        p.tube([(-.36, y, z + .13), (-.02, y, z + .13)], .137, 0xF4F1EA, m=12)
    return p


def own_tortilla():
    p = P(); z = plate(p, .52)
    for y in (-.2, .02, .24):
        for s in (-1, 1): p.cyl(0, y, 0, .27, .025, 0xF6C860, rot=(math.pi / 2 + s * -.2, 0, 0), n=20, bev=.006); p.parts[-1].location = (0, y + s * .055, z + .2)
        r = random.Random(int(y * 100))
        for i in range(5): p.ball(-.2 + i * .1, y, z + .36 + .05 * math.sin(i * .8), .055, F, n=8, tint=True)
        for i in range(4): p.ball(-.15 + i * .1, y + .02, z + .43 - abs(i - 1.5) * .02, .035, [0x7DBE55, RED][i % 2], n=7)
    return p


def own_baguette():
    p = P(); z = board(p, 1.1, .5)
    p.tube([(-.46, 0, z + .1), (-.4, 0, z + .11), (.4, 0, z + .11), (.46, 0, z + .1)], .12, 0xE2A24F, m=12); p.box(0, -.03, z + .15, .82, .24, .07, 0x7DBE55, bev=.03, rot=(.12, 0, 0))
    for i in range(6): p.ball(-.33 + i * .132, -.05, z + .235, .075, F, sc=(1.1, 1, .7), n=10, tint=True)
    p.tube([(-.45, .05, z + .27), (-.38, .05, z + .29), (.38, .05, z + .29), (.45, .05, z + .27)], .105, 0xE9B25E, m=12)
    for i in range(4): p.box(-.27 + i * .18, .045, z + .385, .03, .13, .016, 0xF8DFA8, bev=.005, rot=(0, 0, .5), seg=1)
    return p


def own_naan():
    p = P(); z = plate(p, .54, 0x5E8F8A)
    p.lathe(0, 0, z, [(0, 0), (.36, 0), (.42, .03), (.36, .065), (0, .06)], 0xF0CF93, n=24, sc=(1.08, .86, 1))
    for x, y in ((-.27, .12), (.25, .17), (.3, -.13), (-.1, -.29), (-.33, -.08)): p.ball(x, y, z + .055, .045, 0xB97A3C, sc=(1.2, .8, .3), n=8)
    filling(p, 0, 0, z + .06, .21, 3, 10, .1); herbs(p, z + .15, 4, 8, .2)
    return p


def own_pizza():
    p = P(); z = plate(p, .54); p.cyl(0, 0, z, .46, .05, BUN, bev=.02, n=28); p.ring(0, 0, z + .05, .43, .04, CRUST, n=28); p.cyl(0, 0, z + .03, .39, .035, 0xD9432F, bev=0, n=28); p.cyl(0, 0, z + .04, .36, .035, 0xFFD98A, n=28)
    filling(p, 0, 0, z + .07, .3, 5, 11, .085); herbs(p, z + .08, 6, 9, .3)
    return p


def own_bao():
    p = P(); z = plate(p, .52, 0xD9A05B)
    for x, y in ((-.2, .1), (.2, .1), (0, -.18)):
        for s in (-1, 1): p.ball(x, y + s * .045, z + .13, .17, 0xFFF8EC, sc=(1, .4, .8), rot=(s * -.12, 0, 0), n=16)
        p.ball(x, y, z + .2, .125, F, sc=(1.05, .42, .7), n=12, tint=True); p.ball(x - .06, y - .015, z + .285, .035, 0x7DBE55, n=8); p.ball(x + .05, y, z + .285, .032, 0xF08A3C, n=8)
    return p


def own_rice():
    p = P(); z = bowl(p, .46, .27, 0x3F6E9A, 0xFFFAEE, .78, 0xF7EBD8); rice(p, 0, .03, z - .05, .34, .17); filling(p, .1, -.08, z + .09, .15, 7, 7, .11); herbs(p, z + .14, 8, 7, .2, x=-.1, y=.1)
    for i in range(3): p.cyl(-.24 + i * .05, -.12 + i * .035, z + .08, .06, .02, 0xDFF0C8, rot=(.4, -.3, 0), n=12, bev=.004)
    return p


def own_noodles():
    p = P(); z = bowl(p, .47, .3, 0xC94F3D, 0xD98B3A, .72, 0xFFF3DC); noodles(p, 0, .02, z - .03, .33, h=.1); filling(p, .12, -.1, z + .08, .13, 9, 6, .11); half_egg(p, -.2, -.1, z + .09, .5); herbs(p, z + .1, 3, 6, .16, x=-.05, y=.17)
    for s in (-1, 1): p.box(.1, .3 + s * .025, z + .13, .95, .025, .025, 0x8E3B2E, bev=.006, rot=(0, -.06, .25), seg=1)
    return p


def any_food():
    p = P(); plate(p, .52); p.lathe(0, 0, .06, [(.4, 0), (.4, .05), (.36, .2), (.25, .32), (.1, .38), (0, .39)], STEEL, n=26); p.ring(0, 0, .08, .4, .022, BRASS, n=26); p.ball(0, 0, .48, .05, BRASS, n=12); return p


def any_drink():
    p = P(); cup(p, 0xF7EBD8, .19, .25, .55, 0x9A5B34); p.lathe(0, 0, .18, [(.212, 0), (.232, .17)], TEAL, n=20); straw(p, RED); return p


MODELS = {f.__name__: f for f in (own_wrap, own_tortilla, own_baguette, own_naan, own_pizza, own_bao, own_rice, own_noodles, any_food, any_drink)}
