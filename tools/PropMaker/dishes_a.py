"""Dishes: American, drinks, pub and cafe."""
from food_parts import *
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3000


def hotdog():
    p = P()
    p.box(0, 0, 0, .92, .4, .22, BUN, bev=.1, seg=3); p.box(0, 0, .1, .84, .22, .15, 0xF8DDA6, bev=.05)
    p.tube([(-.5, 0, .25), (-.47, 0, .265), (-.4, 0, .27), (.4, 0, .27), (.47, 0, .265), (.5, 0, .25)], .115, 0xC44A2F, m=12)
    p.ball(-.49, 0, .255, .112, 0xC44A2F, n=12); p.ball(.49, 0, .255, .112, 0xC44A2F, n=12)
    p.tube([(-.38 + i * .04, .055 * math.sin(i * 1.05), .385) for i in range(20)], .026, 0xFFCF3D, m=6)
    return p


def burger():
    p = P()
    p.cyl(0, 0, 0, .36, .13, BUN, bev=.05, seg=2); p.cyl(0, 0, .13, .37, .1, BROWN, bev=.035); p.box(0, 0, .225, .6, .6, .03, CHEESE, bev=.01, rot=(0, 0, .78), seg=1); p.cyl(0, 0, .25, .35, .05, RED)
    for i in range(12): a = i * .5236; p.ball(.33 * math.cos(a), .33 * math.sin(a), .315, .085, 0x7DBE55, sc=(1, 1, .4), n=10)
    p.lathe(0, 0, .32, [(0, 0), (.38, 0), (.4, .06), (.36, .17), (.25, .26), (.1, .3), (0, .305)], BUN)
    p.scatter(2, 14, .24, 0, lambda x, y, r, i: p.ball(x, y, .625 - (x * x + y * y) * 1.15, .022, 0xFFF6DF, sc=(1, 1.4, .7), n=6))
    return p


def fries_box():
    p = P(); r = random.Random(4)
    p.box(0, 0, 0, .5, .3, .42, RED, bev=.04); p.box(0, -.155, .1, .24, .02, .2, YELLOW, bev=.008)
    for i in range(20): p.box(-.19 + (i % 7) * .063, -.09 + (i // 7) * .09, .25, .055, .055, .3 + r.random() * .18, r.choice([0xFFD25E, 0xFFC63D, 0xFFDE85]), bev=.01, seg=1, rot=(r.uniform(-.12, .12), r.uniform(-.2, .2), 0))
    return p


def soda():
    p = P(); cup(p, RED, .2, .27, .62); p.lathe(0, 0, .22, [(.224, 0), (.243, .17)], WHITE, n=20)
    p.cyl(0, 0, .6, .29, .05, WHITE, n=20); p.cyl(0, 0, .65, .24, .03, WHITE, n=20); straw(p, RED, .04, 0, .62, .4)
    return p


def coffee():
    p = P(); z = mug(p, TEAL, 0x7A4B2C, saucer=CREAM); p.ball(0, -.02, z, .09, 0xF6E3C5, sc=(1, 1.2, .12), n=12)
    return p


def pizza_base(p, sauce=0xD9432F, cheese=0xFFD98A):
    z = plate(p, .54)
    p.cyl(0, 0, z, .46, .05, BUN, bev=.02, n=28); p.ring(0, 0, z + .05, .43, .04, CRUST, n=28); p.cyl(0, 0, z + .03, .39, .035, sauce, bev=0, n=28); p.cyl(0, 0, z + .04, .36, .035, cheese, n=28)
    return z + .075


def pepperoni_pizza():
    p = P(); z = pizza_base(p)
    for a, r in ((0, .22), (1.05, .25), (2.1, .22), (3.15, .25), (4.2, .22), (5.25, .25), (0, 0)): p.cyl(r * math.cos(a), r * math.sin(a), z - .005, .07, .022, 0xC44A2F, bev=.006, n=14)
    herbs(p, z, 3, 8, .3)
    return p


MODELS = {'hotdog': hotdog, 'burger': burger, 'fries': fries_box, 'soda': soda, 'coffee': coffee, 'pepperoni_pizza': pepperoni_pizza}
