"""Dishes: American, drinks, pub and cafe."""
from food_parts import *
FOLDER, SCALE, ICONS, LIMIT = 'Food', .38, 'UI/Dishes', 3000


def hotdog():
    p = P()
    p.box(0, 0, 0, .92, .4, .22, BUN, bev=.1, seg=3); p.box(0, 0, .1, .84, .22, .15, 0xF8DDA6, bev=.05)
    p.tube([(-.46, 0, .258), (-.36, 0, .27), (.36, 0, .27), (.46, 0, .258)], .115, 0xC44A2F, m=14)
    for s in (-1, 1): p.ball(s * .46, 0, .258, .115, 0xC44A2F, rot=(0, s * (math.pi / 2 + .12), 0), n=14)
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


# ---- shared by the drinks and the chef dishes -------------------------------------------------------------------------

ICE, GLASS, FOAM, CREAMY, GOLD, GOLDEN = 0xEAF7FF, 0xCBE6EE, 0xFFF6DC, 0xFFFBF0, 0xE8B84A, 0xE89A35


def glass(p, drink, rb, rt, h, fill=.84, x=0, y=0, z=0, n=20, rim=GLASS):
    """A see-through looking glass: pale thick foot, the drink's colour as its wall, pale empty top. Returns the drink's height."""
    at = lambda t: rb + (rt - rb) * t
    p.lathe(x, y, z, [(0, 0), (rb, 0), (rb * 1.02, .015), (at(.09), h * .09)], GLASS, n=n)
    p.lathe(x, y, z, [(at(.09), h * .09), (at(fill), h * fill)], drink, n=n)
    p.lathe(x, y, z, [(at(fill), h * fill), (rt, h), (rt * .93, h), (at(fill) * .93, h * fill)], GLASS, n=n)
    p.cyl(x, y, z + h * fill - .03, at(fill) * .95, .03, drink, bev=0, n=n)
    p.ring(x, y, z + h, rt * .965, .012, rim, n=n, m=6)
    return z + h * fill


def foam(p, z, r, c=FOAM, seed=1):
    """A head of froth standing over the rim."""
    p.cyl(0, 0, z, r, .08, c, bev=.035, n=22)
    for i in range(7):
        a = i * .9
        p.ball(r * .62 * math.cos(a), r * .62 * math.sin(a), z + .07, r * .4, c, sc=(1, 1, .75), n=10)
    p.ball(0, 0, z + .09, r * .55, c, sc=(1, 1, .75), n=12)


def cream_swirl(p, z, r, c=CREAMY):
    """Whipped cream: three shrinking rings and a tip."""
    for k, (q, t) in enumerate(((.74, .29), (.48, .27), (.24, .23))):
        p.ring(0, 0, z + r * (.14 + k * .34), r * q, r * t, c, n=18, m=7, rot=(.05 * k, -.04 * k, 0))
    p.cyl(0, 0, z, r * .7, r * .8, c, r2=r * .12, bev=0, n=14)
    p.cyl(.0, 0, z + r * .8, r * .2, r * .45, c, r2=.004, bev=0, n=10, rot=(0, .25, 0))


def fancy(p, c, r=.55, rim=GOLD):
    return plate(p, r, c, rim=rim)


def steak(p, x, y, z, a=0, s=1.0, c=0x8A4228, h=.1):
    """A thick steak with dark grill marks."""
    out = [(-.24, -.05), (-.19, -.14), (-.02, -.16), (.18, -.13), (.25, -.02), (.2, .11), (.04, .15), (-.1, .11), (-.21, .09)]
    p.prism(x, y, z, [(u * s, v * s) for u, v in out], h, c, bev=.035, rot=(0, 0, a))
    for k in (-.11, 0, .11):
        p.box(x + k * s * math.cos(a), y + k * s * math.sin(a), z + h - .008, .028 * s, .2 * s, .014, 0x4A2417, bev=0, rot=(0, 0, a - .5))


def sprig(p, x, y, z, a=0, c=LEAF, s=.055):
    for k in (-1, 0, 1):
        q = a + k * .8
        leaf(p, x + s * .8 * math.cos(q), y + s * .8 * math.sin(q), z, s, c, q, .15)


def wedge(p, x, y, z, a=0, r=.11):
    """A lemon wedge lying on its rind."""
    out = [(r * math.cos(t * math.pi / 6), r * .75 * math.sin(t * math.pi / 6)) for t in range(7)]
    p.prism(x, y, z, out, .07, 0xFFD426, bev=.012, rot=(0, 0, a))
    p.prism(x - .006 * math.sin(a), y + .006 * math.cos(a), z + .065, [(u * .76, v * .76) for u, v in out], .012, 0xFFF3A8, bev=0, rot=(0, 0, a))


def berry(p, x, y, z, r, c=0xC92F55):
    p.ball(x, y, z, r, c, n=8)


# ---- drinks ----------------------------------------------------------------------------------------------------------

def lemonade():
    p = P(); z = glass(p, 0xFFE04A, .18, .25, .66)
    ice(p, z + .03, ((.08, -.08), (-.09, .02)), .12)
    p.cyl(-.03, .08, .45, .024, .48, 0x3FA796, rot=(-.15, -.2, 0), n=8, bev=0)
    lemon(p, .215, -.09, .68, a=-.4 + math.pi / 2, r=.14, stand=True)
    leaf(p, .0, -.05, z + .03, .075, a=.5); leaf(p, -.04, -.1, z + .03, .065, a=2.2)
    lemon(p, -.33, -.16, 0, r=.13)
    return p


def cocoa():
    p = P(); z = mug(p, RED, 0x7A4229, r=.28, h=.36)
    p.ring(0, 0, .11, .272, .016, CREAM, n=22, m=6)
    cream_swirl(p, z - .02, .17)
    # marshmallows round the cream and one on top
    for x, y, h, c in ((.17, -.07, .03, 0xFF9FB4), (-.15, -.11, .025, WHITE), (.02, -.19, .02, 0xFF9FB4), (-.17, .1, .03, 0xFF9FB4), (.14, .14, .03, WHITE)):
        p.cyl(x, y, z + h - .03, .062, .085, c, bev=.022, n=10, rot=(.25, .2, x * 7))
    for x, y, h in ((.05, -.09, .13), (-.07, -.05, .15), (.02, -.04, .2), (-.02, .08, .15), (.09, .01, .14)):
        p.box(x, y, z + h, .032, .024, .016, CHOC, bev=0, rot=(.4, .3, x * 30))
    for x, y in ((-.34, -.2), (-.25, -.3)): p.cyl(x, y, 0, .07, .1, 0xFF9FB4 if x < -.3 else WHITE, bev=.025, n=12)
    return p


def iced_coffee():
    p = P(); z = glass(p, 0xC28A55, .17, .24, .72, .86)
    p.lathe(0, 0, 0, [(.179, .09), (.193, .23)], 0xEBCFA4, n=20)
    ice(p, z + .045, ((.09, -.07), (-.09, -.02), (.02, .1)), .13)
    p.tube([(-.02, .0, z), (.0, .0, .86), (.02, 0, .98), (.12, 0, 1.02)], .024, CHOC, m=8)
    for x, y, a in ((-.33, -.12, .4), (-.29, -.23, 1.7), (.31, -.17, 2.6)):   # coffee beans
        p.ball(x, y, .03, .05, CHOC, sc=(1.35, .95, .65), rot=(0, 0, a), n=10)
        p.box(x, y, .056, .1, .012, .012, 0xC28A55, bev=0, rot=(0, 0, a))
    return p


def berry_tea():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.3, 0), (.46, .05), (.44, .065), (.28, .028), (0, .028)], PLATE, n=28)
    p.ring(0, 0, .058, .44, .012, 0xE88BA0, n=28, m=6)
    z = glass(p, 0xC92F55, .15, .29, .32, .82, z=.028, rim=0xE8F6FA)
    p.ring(.3, 0, .2, .085, .022, GLASS, rot=(math.pi / 2, 0, 0), n=16)
    for x, y, c in ((-.07, -.04, 0x5A3A8E), (.08, -.08, 0xE2457A), (.04, .09, 0x8E2340)): berry(p, x, y, z + .01, .055, c)
    leaf(p, -.02, .06, z + .035, .08, a=2.4); leaf(p, .07, .03, z + .035, .07, a=.4)
    for x, y, c in ((-.33, -.17, 0xD6335C), (-.24, -.27, 0x5A3A8E), (-.37, -.05, 0x5A3A8E), (-.14, -.33, 0xD6335C)): berry(p, x, y, .095, .058, c)
    return p


def pumpkin_lemonade():
    p = P(); J = 0xFF9D2E
    p.lathe(0, 0, 0, [(0, 0), (.21, 0), (.25, .04), (.25, .1)], GLASS, n=20)
    p.lathe(0, 0, .1, [(.25, 0), (.25, .34), (.21, .4)], J, n=20)
    p.lathe(0, 0, .5, [(.21, 0), (.19, .03), (.19, .1), (.165, .1), (.165, .05)], GLASS, n=20)
    for h in (.545, .585): p.ring(0, 0, h, .192, .012, 0xAFC8D2, n=20, m=6)
    p.cyl(0, 0, .52, .175, .03, J, bev=0, n=20)
    p.ring(.26, 0, .3, .1, .028, GLASS, rot=(math.pi / 2, 0, 0), n=16)
    ice(p, .59, ((.06, -.05),), .1); straw(p, 0x4E8A3A, -.07, .02, .42, .46)
    lemon(p, -.17, -.07, .61, a=.4 + math.pi / 2, r=.11, c=0xFFC01E, stand=True)
    x, y = -.31, -.24   # little pumpkin
    for i in range(6):
        a = i * math.pi / 3
        p.ball(x + .06 * math.cos(a), y + .06 * math.sin(a), .1, .1, 0xF07A22, sc=(1, .75, 1), rot=(0, 0, a), n=10)
    p.cyl(x, y, .17, .03, .09, 0x5C7A2E, r2=.018, rot=(.2, .25, 0), n=8, bev=.005)
    return p


def peppermint_cocoa():
    p = P(); z = mug(p, 0x2F7D62, 0x6B3A26, r=.27, h=.38)
    for h in (.12, .2): p.ring(0, 0, h, .262 + h * .03, .016, WHITE, n=22, m=6)
    cream_swirl(p, z - .02, .2)
    # candy cane: red and white pieces along a hook
    path = [(-.12, 0, z - .03), (-.17, 0, z + .14), (-.21, 0, z + .28), (-.23, 0, z + .37)]
    path += [(-.33 + .1 * math.cos(t), 0, z + .37 + .1 * math.sin(t)) for t in (.55, 1.1, 1.65, 2.2, 2.75, 3.3)]
    for i in range(len(path) - 1): p.tube([path[i], path[i + 1]], .043, RED if i % 2 == 0 else WHITE, m=8)
    for x, y, h in ((.06, -.14, .06), (.14, .03, .09), (-.02, -.07, .19), (.04, .1, .13)):
        p.box(x, y, z + h, .035, .035, .022, RED, bev=0, rot=(.3, .2, x * 20))
    x, y = .3, -.27   # a peppermint sweet on the table
    p.cyl(x, y, 0, .1, .045, WHITE, bev=.014, n=18)
    for i in range(4):
        a = i * math.pi / 2
        p.prism(x, y, .042, [(0, 0), (.085 * math.cos(a), .085 * math.sin(a)), (.085 * math.cos(a + .7), .085 * math.sin(a + .7))], .008, RED, bev=0)
    return p


def draft_beer():
    p = P(); B = 0xF5A81C
    p.lathe(0, 0, 0, [(0, 0), (.25, 0), (.27, .03), (.26, .09)], GLASS, n=16)
    p.lathe(0, 0, .09, [(.255, 0), (.255, .45)], B, n=16)
    p.lathe(0, 0, .54, [(.255, 0), (.27, .03), (.27, .08), (.24, .08)], GLASS, n=16)
    for i in range(10):   # the mug's glass ribs
        a = i * math.pi / 5 + .3
        p.box(.256 * math.cos(a), .256 * math.sin(a), .13, .02, .06, .36, 0xFFCB55, bev=.008, seg=1, rot=(0, 0, a))
    p.tube([(.25, 0, .49), (.38, 0, .49), (.44, 0, .42), (.44, 0, .25), (.38, 0, .17), (.25, 0, .15)], .045, GLASS, m=8)
    foam(p, .59, .275)
    p.ball(-.19, -.19, .59, .075, FOAM, sc=(1, 1, 1.2), n=10); p.ball(-.19, -.195, .52, .045, FOAM, sc=(1, 1, 1.4), n=8)
    return p


def cider():
    p = P(); z = glass(p, 0xD9701C, .2, .245, .48, .83, x=.08)
    ice(p, z + .02, ((.14, -.05),), .11)
    for k in (0, 1): p.cyl(.02 + k * .045, .06, .4, .028, .46, 0x9A5A2C, rot=(-.15, -.35 + k * .1, 0), n=8, bev=.006)
    x, y = -.29, -.1   # apple
    p.lathe(x, y, 0, [(0, .03), (.07, 0), (.15, .05), (.175, .15), (.14, .25), (.07, .28), (0, .245)], 0xD8362F, n=18)
    p.cyl(x, y, .24, .014, .1, WOOD2, rot=(0, .25, 0), n=6, bev=0)
    leaf(p, x + .09, y, .31, .075, a=.2)
    out = [(.13 * math.cos(t * math.pi / 6), .11 * math.sin(t * math.pi / 6)) for t in range(7)]   # apple slice on the rim
    p.prism(.3, -.1, .47, out, .035, 0xFFF0C4, bev=0, rot=(math.pi / 2, 0, -.5))
    p.tube([(.3 + u * math.cos(-.5), -.1 + u * math.sin(-.5), .488 + v) for u, v in out], .016, 0xD8362F, m=6)
    return p


def house_brew():
    p = P(); B = 0x4A2417
    p.lathe(0, 0, 0, [(0, 0), (.21, 0), (.2, .025), (.06, .05), (.045, .15), (.08, .18)], GLASS, n=20)
    p.lathe(0, 0, .18, [(.08, 0), (.21, .07), (.265, .19), (.245, .31), (.2, .42)], B, n=20)
    p.lathe(0, 0, .6, [(.2, 0), (.205, .05), (.225, .11), (.2, .11), (.18, .05)], GLASS, n=20)
    p.lathe(0, 0, .65, [(.19, 0), (.215, .05), (.21, .075), (.16, .085), (0, .09)], 0xF3DDB0, n=20)
    for x, y, q in ((-.08, -.09, .032), (.05, -.12, .022), (.1, .02, .028), (-.03, .07, .02)): p.ball(x, y, .735, q, 0xFFF0CF, sc=(1, 1, .6), n=8)
    p.ring(0, 0, .39, .265, .012, GOLD, n=20, m=6)
    p.cyl(-.33, -.17, 0, .15, .03, WOOD3, bev=.01, n=18)   # coaster with hops
    for k, (x, y) in enumerate(((-.35, -.15), (-.28, -.21))):
        p.lathe(x, y, .03, [(0, 0), (.05, .02), (.055, .055), (.035, .095), (0, .12)], 0x9CC34A, n=8)
    leaf(p, -.38, -.22, .05, .07, a=.8)
    return p


def craft_soda():
    p = P(); G = 0x2FA58E
    p.lathe(0, 0, 0, [(0, 0), (.17, 0), (.19, .03), (.19, .46), (.16, .55), (.075, .66), (.065, .82), (.08, .83), (.08, .86), (0, .86)], G, n=20)
    p.lathe(0, 0, .13, [(.19, 0), (.197, .005), (.197, .24), (.19, .245)], CREAM, n=20)
    p.cyl(0, -.19, .19, .075, .025, ORANGE, rot=(math.pi / 2, 0, 0), n=16, bev=.006)
    leaf(p, .02, -.205, .29, .05, a=.5, tilt=1.4)
    p.cyl(0, 0, .85, .09, .06, RED, bev=.012, n=14)
    p.box(-.11, -.13, .42, .025, .025, .17, 0x8FDCCB, bev=.008, seg=1, rot=(0, 0, .8))
    lemon(p, .27, -.15, 0, r=.12, c=ORANGE, inner=0xFFC36B)
    return p


def house_wine():
    p = P(); W = 0x9E1F3D
    p.lathe(0, 0, 0, [(0, 0), (.23, 0), (.22, .02), (.05, .045), (.03, .09), (.027, .38), (.07, .42)], GLASS, n=20)
    p.lathe(0, 0, .42, [(.07, 0), (.19, .06), (.25, .16), (.252, .23)], W, n=20)
    p.lathe(0, 0, .65, [(.252, 0), (.235, .12), (.2, .24), (.185, .24), (.218, .12), (.233, 0)], GLASS, n=20)
    p.cyl(0, 0, .625, .24, .025, 0xB8324F, bev=0, n=20)
    p.ring(0, 0, .89, .193, .011, WHITE, n=20, m=6)
    for i, (x, y, h) in enumerate(((-.3, -.14, .06), (-.22, -.17, .06), (-.27, -.24, .06), (-.19, -.26, .055), (-.25, -.18, .13), (-.34, -.22, .055))):   # grapes
        p.ball(x, y, h, .058, 0x6B3A7E if i % 2 else 0x834A96, n=10)
    leaf(p, -.33, -.09, .09, .1, a=2.3)
    return p


# ---- plates of food ----------------------------------------------------------------------------------------------------

def herb_fries():
    p = P(); G = 0x4E9A45; r = random.Random(7)
    p.box(0, 0, 0, .52, .32, .4, G, bev=.04); p.cyl(0, -.162, .19, .095, .02, CREAM, rot=(math.pi / 2, 0, 0), n=18, bev=.005)
    leaf(p, 0, -.175, .19, .06, a=0, tilt=1.45)
    tops = []
    for i in range(18):
        x, y, h = -.19 + (i % 6) * .076, -.09 + (i // 6) * .09, .24 + r.random() * .17
        p.box(x, y, .25, .057, .057, h, r.choice([0xFFD25E, 0xFFC63D, 0xFFDE85]), bev=.01, seg=1, rot=(r.uniform(-.1, .1), r.uniform(-.18, .18), 0))
        tops.append((x, y, .25 + h))
    for x, y, h in tops[::2]: p.box(x, y - .01, h - .02, .05, .045, .028, 0x3F8F3A, bev=0, rot=(.2, .2, r.random() * 3))
    sprig(p, -.14, -.08, .66, 2.4, s=.09); sprig(p, .15, .02, .64, .4, s=.085)
    dip(p, .39, -.18, 0, 0xF6EFC8, r=.12, h=.11, pot=G)
    herbs(p, .095, 2, 5, .06, x=.39, y=-.18, s=.018)
    return p


def wings():
    p = P(); r = random.Random(3)
    p.lathe(0, 0, 0, [(0, 0), (.82, 0), (1, .15), (.94, .155), (.8, .04), (0, .04)], RED, n=24, sc=(.62, .44, 1))
    p.ring(0, 0, .15, .97, .03, 0xB93A32, n=24, m=6, sc=(.62, .44, 1))
    p.box(0, 0, .035, .8, .5, .022, CREAM, bev=0, rot=(0, 0, .12))
    def wing(x, y, z, a):
        d = Vector((math.cos(a), math.sin(a), 0)); o = Vector((x, y, z))
        at = lambda t, h=0: tuple(o + d * t + Vector((0, 0, h)))
        p.tube([at(-.09), at(.1, .015)], .085, 0xB8501C, m=10, r2=.045)
        p.ball(*at(-.09), .086, 0xB8501C, n=12)
        p.tube([at(.09, .012), at(.17, .035)], .022, CREAM, m=6); p.ball(*at(.175, .038), .036, CREAM, n=8)
        p.box(*at(-.08, .068), .05, .025, .016, 0xF0A04A, bev=0, rot=(0, 0, a + .4))
    for x, y, z, a in ((-.3, .1, .13, .5), (-.06, .14, .13, 2.3), (-.27, -.11, .13, 3.6), (-.03, -.08, .13, -.9), (-.15, .02, .24, .9)):
        wing(x, y, z, a)
    dip(p, .3, .11, .05, 0xFFF3DC, r=.13, h=.12, pot=0x4A78B8)
    for k in range(3):
        x, y = .27 + k * .065, -.13 + k * .012
        p.tube([(x - .08, y - .08, .09 + k * .004), (x + .07, y + .06, .14 + k * .004)], .031, 0x9CCB5A, m=7)
    for k in range(3): leaf(p, .36 + k * .055, -.04 + .01 * k, .15, .055, 0x6FAE3E, a=1 - k * .6)
    herbs(p, .325, 5, 6, .1, x=-.15, y=.02, s=.016)
    return p


def fish_chips():
    p = P(); r = random.Random(5); z = board(p, 1.08, .72, WOOD)
    p.box(-.04, 0, z - .005, .9, .62, .02, 0xF1ECDD, bev=0, rot=(0, 0, .06)); z += .015
    for k, c in enumerate((0x9AA5B0,) * 4): p.box(-.3 + .02 * k, -.29 + .026 * k, z - .003, .22 - .03 * k, .008, .006, c, bev=0, rot=(0, 0, .06))
    fries(p, .24, .06, z + .03, seed=6, count=24, spread=.2, h=.16)
    for x, y, a in ((-.23, .14, .22), (-.17, -.12, -.06)):
        out = [(-.27, 0), (-.2, -.075), (-.05, -.095), (.1, -.065), (.19, -.022), (.28, -.075), (.26, 0), (.28, .075), (.19, .025), (.08, .07), (-.08, .09), (-.21, .07)]
        p.prism(x, y, z, out, .09, 0xD98A27, bev=.038, rot=(0, 0, a))
        for i in range(5):   # crispy batter
            u, v = -.18 + i * .068, r.uniform(-.025, .025)
            p.ball(x + u * math.cos(a) - v * math.sin(a), y + u * math.sin(a) + v * math.cos(a), z + .08, .035, 0xF2B23C, sc=(1.3, 1.05, .55), rot=(0, 0, r.random() * 3), n=8)
    wedge(p, .2, -.23, z, a=.15, r=.12)
    dip(p, .42, -.18, z, 0xF3F0CE, r=.095, h=.1, pot=0x4A78B8)
    herbs(p, z + .09, 2, 4, .045, x=.42, y=-.18, s=.014)
    return p


def pub_fries():
    p = P(); z = board(p, 1.02, .76, WOOD2); r = random.Random(9)
    I = 0x555B68
    p.box(0, 0, z, .68, .5, .04, I, bev=.012)
    for s in (-1, 1):
        p.box(0, s * .25, z, .72, .03, .17, I, bev=.012); p.box(s * .345, 0, z, .03, .5, .17, I, bev=.012)
        p.tube([(s * .35, -.11, z + .14), (s * .44, -.08, z + .17), (s * .44, .08, z + .17), (s * .35, .11, z + .14)], .022, STEEL2, m=6)
    for k in range(5): p.box(-.24 + k * .12, -.268, z + .035, .035, .012, .1, STEEL2, bev=0, seg=1)
    fries(p, 0, 0, z + .1, seed=2, count=30, spread=.29, h=.2)
    CH = 0xFF9F1C
    for x, y, h, s in ((0, .0, .33, .15), (-.15, .06, .27, .11), (.15, -.05, .27, .12), (.05, .13, .25, .09), (-.08, -.11, .26, .1)):
        p.ball(x, y, z + h, s, CH, sc=(1.15, 1, .3), n=12)
    for x, y, h in ((-.19, -.08, .2), (.2, .05, .2), (.08, -.15, .19)): p.tube([(x * .8, y * .8, z + h + .08), (x, y, z + h + .05), (x * 1.08, y * 1.1, z + h - .02)], .03, CH, m=6, r2=.018)
    for i in range(12):
        a, q = i * 2.4, .2 * math.sqrt((i + .5) / 12)
        x, y = q * math.cos(a), q * math.sin(a)
        p.box(x, y, z + .37 - q * .3, .045, .035, .03, 0xA83A28 if i % 2 else 0x4FA04A, bev=0, rot=(.2, .2, r.random() * 3))
    return p


def wagyu_burger():
    p = P(); S, BUN2 = 0x4B5260, 0x6B3524
    p.box(0, 0, 0, 1.02, .76, .055, S, bev=.012)
    z = .055; x = -.08
    p.cyl(x, 0, z, .28, .11, BUN2, bev=.045, seg=1, n=22)
    for k, h in enumerate((0, .17)):
        p.cyl(x, 0, z + .105 + h, .3, .1, 0x8A4228, bev=.035, n=18)
        p.box(x, 0, z + .2 + h, .47, .47, .025, CHEESE, bev=.008, rot=(0, 0, .78 - k * .5), seg=1)
        for i in range(4):
            a = .5 + i * 1.57
            p.box(x + .28 * math.cos(a), .28 * math.sin(a), z + .15 + h, .06, .09, .075, CHEESE, bev=0, rot=(0, 0, a))
    for i in range(9):
        a = i * .698
        p.ball(x + .25 * math.cos(a), .25 * math.sin(a), z + .455, .075, 0x6DAE4A, sc=(1, 1, .4), n=8)
    p.cyl(x, 0, z + .455, .27, .045, 0xD63E36, bev=.012, n=20)
    p.lathe(x, 0, z + .5, [(0, 0), (.29, 0), (.31, .05), (.28, .13), (.19, .2), (.08, .23), (0, .235)], BUN2, n=22)
    p.scatter(4, 8, .17, 0, lambda u, v, r, i: p.ball(u, v, z + .733 - ((u - x) ** 2 + v * v) * 1.55, .019, 0xF2C75C, sc=(1, 1.4, .7), n=6), x=x)
    p.cyl(x, 0, z + .7, .012, .25, WOOD3, n=6, bev=0); p.ball(x, 0, z + .96, .04, GOLD, n=8)
    p.ball(x, 0, z + .8, .045, 0x5C7A2E, sc=(1.2, 1.2, .8), n=10)
    dip(p, .36, -.17, z, 0xE8842E, r=.1, h=.09, pot=0x2F3542)
    for k in range(3): p.ball(.33 + k * .055, .14 - k * .07, z + .035, .05, 0x6E9E3A, sc=(1, 1.7, .75), rot=(0, 0, .6), n=10)
    return p


def soup_day():
    p = P(); plate(p, .53, 0x4A78B8, rim=CREAM)
    B = CREAM; z = .03
    p.lathe(-.07, .03, z, [(0, 0), (.18, 0), (.21, .03), (.33, .12), (.37, .23), (.33, .23), (.29, .15), (0, .1)], B, n=26)
    p.ring(-.07, .03, z + .23, .35, .022, ORANGE, n=26, m=6)
    for s in (-1, 1): p.ring(-.07 + s * .385, .03, z + .19, .065, .025, B, n=14, m=6)
    p.cyl(-.07, .03, z + .17, .335, .035, 0xF2861F, bev=0, n=26)
    top = z + .207
    p.tube([(-.07 + (.03 + t * .014) * math.cos(t * .62), .03 + (.03 + t * .014) * math.sin(t * .62), top) for t in range(17)], .019, CREAMY, m=5)
    sprig(p, -.07, .03, top + .022, 1.2, 0x3F8F3A, .055)
    for x, y in ((.08, .13), (-.2, .15), (-.24, -.07), (.1, -.07)): p.box(x, y, top - .01, .055, .055, .04, 0xD98F45, bev=.008, seg=1, rot=(0, 0, x * 9))
    def bread(x, y, h, tx, a):
        out = [(-.1, -.11), (.1, -.11), (.1, .04), (.125, .08), (.09, .13), (0, .15), (-.09, .13), (-.125, .08), (-.1, .04)]
        p.prism(x, y, h, out, .06, CRUST, bev=.018, rot=(tx, 0, a))
        p.prism(x, y, h + .048, [(u * .78, v * .78) for u, v in out], .02, 0xFFE7B0, bev=0, rot=(tx, 0, a))
    bread(.34, -.15, .06, 0, -.5); bread(.3, -.23, .12, .12, .15)
    return p


def roast_chicken():
    p = P(); oval(p, .66, .47, PLATE); p.ring(0, 0, .076, .96, .03, TEAL, n=28, m=5, sc=(.66, .47, 1))
    S, D = GOLDEN, 0xC8701F
    p.ball(-.02, .03, .21, .24, S, sc=(1.2, 1, .8), n=20)
    p.ball(-.1, .03, .28, .15, 0xF2AE45, sc=(1.4, 1.05, .7), n=16)
    for s in (-1, 1):
        p.ball(-.08, .03 + s * .21, .2, .09, D, sc=(1.6, .65, .75), rot=(0, 0, -s * .2), n=12)   # wings
        p.tube([(.1, .03 + s * .17, .18), (.3, .03 + s * .07, .34)], .1, S, m=10, r2=.045)        # legs
        p.ball(.1, .03 + s * .17, .18, .1, S, n=10)
        p.tube([(.29, .03 + s * .075, .33), (.37, .03 + s * .035, .4)], .022, CREAM, m=6)
        p.ball(.375, .03 + s * .032, .405, .037, CREAM, n=8)
    p.tube([(.29, -.05, .34), (.29, .11, .34)], .018, RED, m=6)
    r = random.Random(8)
    for x, y in ((-.47, -.06), (-.4, -.22), (-.23, -.3), (-.02, -.33), (.45, -.1), (.36, -.23), (-.46, .14)):
        p.ball(x, y, .11, .082, 0xF4C04E, sc=(1.2, .95, .85), rot=(0, 0, r.random() * 3), n=8)
    for x, y, a in ((.2, -.29, 0), (.49, .08, 1.6), (-.36, .26, 2.5)): leaf(p, x, y, .1, .085, 0x3F8F3A, a); leaf(p, x + .04, y + .03, .105, .065, 0x4E9A45, a + 1)
    for x, y in ((.13, -.3), (.43, .19)): p.ball(x, y, .11, .055, 0xD63E36, n=8)
    herbs(p, .405, 6, 8, .14, x=-.08, y=.03, s=.017, c=0x3F8F3A)
    return p


def steak_frites():
    p = P(); z = plate(p, .56, PLATE, rim=0x4A78B8)
    steak(p, -.14, -.05, z, a=.25, s=1.15, h=.11)
    p.box(-.15, -.05, z + .11, .1, .085, .04, 0xFFE27A, bev=.012, rot=(0, 0, .3))
    herbs(p, z + .152, 3, 4, .04, x=-.15, y=-.05, s=.015, c=0x3F8F3A)
    fries(p, .22, .08, z + .025, seed=11, count=26, spread=.19, h=.19)
    for i, (x, y) in enumerate(((-.22, .24), (-.11, .28), (-.14, .19), (-.02, .24))):
        leaf(p, x, y, z + .03 + (i == 2) * .03, .095, 0x6DAE4A if i % 2 else 0x4C9140, a=i * 1.9)
    p.ball(-.29, .17, z + .045, .048, 0xD63E36, n=10)
    dip(p, .2, -.28, z, 0xF0D78C, r=.09, h=.08, pot=STEEL)
    return p


def creme_brulee():
    p = P(); z = plate(p, .5, PLATE, rim=0xE88BA0)
    x, y = -.05, .04
    p.lathe(x, y, z, [(0, 0), (.25, 0), (.3, .03), (.31, .17), (.33, .2), (.29, .2), (.27, .17), (0, .17)], WHITE, n=28)
    for i in range(16):   # fluted side
        a = i * math.pi / 8
        p.box(x + .305 * math.cos(a), y + .305 * math.sin(a), z + .025, .03, .05, .14, 0xF3E6CE, bev=0, rot=(0, 0, a))
    p.cyl(x, y, z + .155, .285, .035, 0xE89A2E, bev=.01, n=28)
    for u, v, s in ((-.1, .07, .085), (.09, .1, .06), (.03, -.05, .11), (-.12, -.11, .05), (.15, -.05, .055)):
        p.cyl(x + u, y + v, z + .183 + s * .03, s, .01, 0xA4501C if s < .1 else 0xC06A1E, bev=0, n=10)
    for u, v in ((-.04, .02), (.05, .06)):
        for k in range(4):
            a = k * 1.57
            berry(p, x + u + .025 * math.cos(a), y + v + .025 * math.sin(a), z + .22, .028, 0xD6335C)
        berry(p, x + u, y + v, z + .248, .028, 0xD6335C)
    leaf(p, x + .0, y + .12, z + .215, .075, a=1.9); leaf(p, x - .09, y + .06, z + .215, .065, a=2.9)
    berry(p, .3, -.22, z + .04, .048, 0xD6335C); berry(p, .23, -.3, z + .036, .042, 0x5A3A8E)
    p.tube([(.12, -.37, z + .025), (.4, -.14, z + .025)], .018, GOLD, m=6); p.ball(.11, -.378, z + .025, .05, GOLD, sc=(1.4, 1, .35), rot=(0, 0, .69), n=10)
    return p


# ---- the chef's specials: dark rimmed plates -----------------------------------------------------------------------------

def special_short_rib():
    p = P(); z = fancy(p, 0x3B3F4A, .56)
    p.ball(-.07, .05, z, .25, 0xFFE9A8, sc=(1.1, 1, .45), n=20)   # mash
    p.cyl(0, -.03, z, .34, .012, 0x7A2A20, bev=0, n=24, sc=(1.15, .85, 1))
    p.box(-.05, .02, z + .09, .34, .24, .17, 0x7A3320, bev=.07, rot=(0, 0, .25), seg=2)
    p.box(-.06, .02, z + .235, .27, .18, .035, 0xA04A28, bev=.015, rot=(0, 0, .25), seg=1)
    p.tube([(.07, .05, z + .18), (.27, .1, z + .3)], .04, CREAM, m=8); p.ball(.28, .103, z + .307, .056, CREAM, n=10)
    for x, y, a in ((-.29, -.17, .2), (-.2, -.25, .5), (.2, -.23, 2.5)):
        p.tube([(x - .08 * math.cos(a), y - .08 * math.sin(a), z + .045), (x + .09 * math.cos(a), y + .09 * math.sin(a), z + .04)], .048, 0xF08A2C, m=8, r2=.022)
        leaf(p, x - .11 * math.cos(a), y - .11 * math.sin(a), z + .06, .04, a=a)
    sprig(p, -.07, .02, z + .285, 2.6, 0x6DAE4A, .06)
    for x, y in ((.0, -.3), (.08, -.28), (.33, -.11)): p.ball(x, y, z + .02, .032, 0xF3E3C0, sc=(1, 1, .8), n=8)
    return p


def special_herb_chicken():
    p = P(); z = fancy(p, 0x2F5A4E, .56)
    p.cyl(0, -.02, z, .36, .012, 0xF2D27A, bev=0, n=24, sc=(1.1, .85, 1))
    for i in range(4):   # sliced breast, fanned
        x, a = -.25 + i * .135, .18 - i * .05
        out = [(-.052, -.17), (.052, -.17), (.062, 0), (.045, .14), (0, .175), (-.045, .14), (-.062, 0)]
        k = .82 + .18 * math.sin((i + .6) * .8)
        out = [(u, v * k) for u, v in out]
        t = (0, .28, a)
        p.prism(x, .02, z + .035, out, .1, 0xFFF0CC, bev=.015, rot=t)
        o = Euler(t).to_matrix() @ Vector((0, 0, .062))
        p.prism(x + o.x, .02 + o.y, z + .072 + o.z, [(u * 1.02, v * 1.02) for u, v in out], .035, 0xC8761F, bev=.012, rot=t)
        for j, v in enumerate((-.08, .02, .1)):
            q = Euler(t).to_matrix() @ Vector((.012 * (-1) ** j, v * k, .09))
            p.box(x + q.x, .02 + q.y, z + .085 + q.z, .042, .032, .014, 0x3F8F3A, bev=0, rot=(0, .28, j * 1.3 + i))
    for k in range(5): p.tube([(-.19 + k * .012, -.29 + k * .032, z + .03), (.14 + k * .012, -.33 + k * .032, z + .035)], .018, 0x74B84C, m=6)
    p.box(-.02, -.245, z + .025, .045, .19, .045, RED, bev=.01, rot=(0, 0, -.1))
    for x, y in ((.33, -.13), (.38, .0), (.31, .24)):
        p.ball(x, y, z + .06, .062, 0xD63E36, n=12); leaf(p, x, y, z + .12, .032, a=x * 9)
    sprig(p, -.2, .27, z + .04, 2.0, 0x8CC65A, .085)
    return p


def special_steak_poivre():
    p = P(); z = fancy(p, 0x6B2737, .56)
    p.cyl(-.07, -.04, z, .32, .022, 0xE3B878, bev=.008, n=24, sc=(1.05, .9, 1))   # pepper sauce
    steak(p, -.09, -.04, z + .02, a=-.15, s=1.05, c=0x7A3520, h=.14)
    p.ball(-.09, -.04, z + .16, .12, 0xEFCB8C, sc=(1.35, .8, .22), rot=(0, 0, .5), n=14)
    r = random.Random(12)
    for i in range(13):
        a, q = i * 2.4, .13 * math.sqrt((i + .5) / 13)
        p.ball(-.09 + q * math.cos(a) * 1.3, -.04 + q * math.sin(a) * .8, z + .19 - q * .08, .019, r.choice((0x2E2A2E, 0x5A3222, 0x6E8F3A)), n=6)
    for k in range(5):   # asparagus
        x = .14 + k * .058
        p.tube([(x - .05, -.17 + .012 * k, z + .035), (x + .03, .22 + .012 * k, z + .045)], .025, 0x6DAE4A, m=7)
        p.ball(x + .033, .235 + .012 * k, z + .046, .033, 0x3F7A34, sc=(.9, 1.6, .9), rot=(0, 0, -.2), n=8)
    p.box(.22, -.02, z + .045, .33, .04, .03, 0xE2574C, bev=.008, rot=(0, 0, -.2))
    for x, y in ((-.31, .22), (-.2, .3)):
        p.ball(x, y, z + .05, .075, 0xF4BC4E, sc=(1.1, 1, .8), n=12); herbs(p, z + .108, 3, 3, .03, x=x, y=y, s=.015, c=0x3F8F3A)
    return p


def special_risotto():
    p = P(); C = 0x3F4A72
    p.lathe(0, 0, 0, [(0, 0), (.3, 0), (.38, .07), (.56, .13), (.55, .15), (.37, .12), (.28, .07), (0, .07)], C, n=30)
    p.ring(0, 0, .147, .545, .012, GOLD, n=30, m=6)
    p.ball(0, 0, .07, .34, 0xFBE7A6, sc=(1, 1, .34), n=24)
    r = random.Random(13)
    for i in range(34):
        a, q = i * 2.4, .31 * math.sqrt((i + .5) / 34)
        p.box(q * math.cos(a), q * math.sin(a), .06 + .115 * math.sqrt(1 - (q / .34) ** 2), .05, .026, .022, 0xFFF4CC, bev=0, rot=(0, 0, r.random() * 3))
    def shroom(x, y, h, a, s=1.0):
        cap = [(s * .095 * math.cos(t * math.pi / 8), s * .08 * math.sin(t * math.pi / 8)) for t in range(9)]
        p.prism(x, y, h, cap, .035, 0x8E5A35, bev=.01, rot=(0, 0, a))
        p.prism(x, y, h + .028, [(u * .72, v * .62 + .006) for u, v in cap], .012, 0xE8C79A, bev=0, rot=(0, 0, a))
        p.box(x + s * .038 * math.sin(a), y - s * .038 * math.cos(a), h, s * .05, s * .085, .037, 0xE8C79A, bev=.01, rot=(0, 0, a), seg=1)
    shroom(-.13, .08, .175, .5, 1.15); shroom(.13, .09, .17, -.9); shroom(.02, -.12, .175, .15, 1.2); shroom(-.16, -.1, .15, 2.0, .85); shroom(.18, -.07, .145, -2.2, .85)
    for x, y, a in ((.0, .03, .3), (.05, .15, 1.5), (-.04, -.01, 2.3)):
        p.box(x, y, .2, .11, .045, .009, 0xFFFDF0, bev=0, rot=(.25, .15, a))
    sprig(p, .03, .02, .215, 1.0, 0x3F8F3A, .055)
    herbs(p, .165, 14, 9, .26, s=.014, c=0x4E9A45)
    return p


def special_fish():
    p = P(); z = fancy(p, 0x2E5C86, .56, rim=0xE9EEF2)
    p.tube([(-.34, .14, z), (-.3, -.1, z), (-.1, -.25, z), (.18, -.25, z), (.34, -.14, z)], .09, 0x9CCB5A, m=8, r2=.012)
    out = [(-.25, -.07), (-.16, -.13), (.1, -.11), (.25, -.05), (.25, .06), (.08, .12), (-.16, .13), (-.26, .06)]
    p.prism(-.03, .03, z + .03, out, .12, 0xFFF1DC, bev=.04, rot=(0, 0, .2))
    p.prism(-.03, .03, z + .14, [(u * .93, v * .9) for u, v in out], .04, 0xD98A2B, bev=.015, rot=(0, 0, .2))
    for k in (-.11, 0, .11): p.box(-.03 + k * .98, .03 + k * .2, z + .174, .022, .16, .012, 0x8A4A1E, bev=0, rot=(0, 0, -.3))
    lemon(p, -.09, .02, z + .2, r=.085)
    sprig(p, .07, .06, z + .2, .6, 0x3F8F3A, .06)
    wedge(p, .27, .2, z, a=.5, r=.12)
    for x, y in ((.36, -.02), (.32, .09), (-.27, .27)):
        p.ball(x, y, z + .052, .054, 0xD63E36, n=10); leaf(p, x, y, z + .104, .03, a=y * 9)
    for x, y in ((-.12, -.245), (.02, -.268), (.15, -.25)): p.ball(x, y, z + .085, .03, CREAMY, sc=(1, 1, .7), n=8)
    return p


MODELS = {f.__name__: f for f in (
    hotdog, burger, fries_box, soda, coffee, lemonade, cocoa, iced_coffee, herb_fries, berry_tea, pumpkin_lemonade, peppermint_cocoa,
    wings, fish_chips, pub_fries, draft_beer, cider, house_brew, wagyu_burger, craft_soda, soup_day, roast_chicken, steak_frites,
    house_wine, special_short_rib, special_herb_chicken, special_steak_poivre, special_risotto, special_fish, creme_brulee)}
MODELS = {('fries' if k == 'fries_box' else k): v for k, v in MODELS.items()}
