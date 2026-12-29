"""Things of the people who only live on the street (step 12.9): the delivery bike and its wheel, what the buskers play, the open case, the ball.
Front = -Y, Blender +x = Unity -x = the person's LEFT. An instrument's origin is the middle of its body, its neck points to +x."""
from kit import *
FOLDER, SCALE, ICONS, LIMIT = 'Props', 1.0, None, 4000
PI, INK = math.pi, 0x2F3440


def bike_wheel():
    """Origin = the axle, it turns round x. Thick spokes, so that you see it spin."""
    p = P(); p.ring(0, 0, 0, .25, .035, INK, rot=(0, PI / 2, 0), n=22, m=6); p.ring(0, 0, 0, .215, .012, 0xE8EDF2, rot=(0, PI / 2, 0), n=20, m=4)
    p.cyl(0, 0, -.045, .04, .09, STEEL2, n=10, bev=0, rot=(0, PI / 2, 0))
    for i in range(3): p.box(0, 0, -.21, .014, .026, .42, STEEL, bev=0, rot=(i * PI / 3, 0, 0))
    return p


def delivery_bike():
    """Wheels (bike_wheel) go at 0.46 m in front and behind, 0.285 high. Saddle top 0.56, pedals round (0, .02, .34), hands at (.2, -.34, .92)."""
    p = P(); C = 0xF2A63B; F, R = (0, -.46, .285), (0, .46, .285); crank, seat, head = (0, .02, .34), (0, .14, .52), (0, -.30, .70)
    for a, b in ((crank, seat), (crank, head), (seat, head), (crank, R), (seat, R)): p.tube([a, b], .026, C, m=6)
    for s in (-.05, .05): p.tube([(s, F[1], F[2]), (s * .8, -.33, .66)], .018, STEEL2, m=5)
    p.tube([head, (0, -.27, .9)], .024, STEEL2, m=6); p.tube([(-.25, -.24, .92), (-.12, -.31, .91), (.12, -.31, .91), (.25, -.24, .92)], .02, INK, m=6)
    p.box(0, .14, .50, .17, .27, .07, 0x5E3B2A, bev=.03); p.ball(0, -.36, .80, .05, 0xFFF1C4, n=10, glow=True)
    p.cyl(0, .02, .30, .06, .05, STEEL2, n=12, bev=0, rot=(0, PI / 2, 0))
    p.box(0, .53, .575, .30, .40, .03, INK, bev=.01); p.box(0, .55, .605, .42, .42, .36, 0xF4EFE6, bev=.04, tint=True); p.box(0, .55, .955, .44, .44, .06, CREAM, bev=.025)
    p.box(0, .77, .72, .24, .02, .14, CREAM, bev=.008); p.box(0, .768, .60, .08, .03, .05, RED, bev=.01, glow=True)
    return p


def guitar():
    p = P(); T = 0xD98F45
    for x, r in ((-.10, .165), (.07, .13)): p.cyl(x, 0, -.045, r, .09, T, n=22, rot=(PI / 2, 0, 0), bev=.015); p.cyl(x, -.004, -.045, r * .86, .09, 0xF0BE78, n=22, rot=(PI / 2, 0, 0), bev=0)
    p.box(-.01, 0, -.09, .14, .088, .18, T, bev=0); p.cyl(.03, -.008, -.045, .05, .09, 0x4A2A1C, n=16, rot=(PI / 2, 0, 0), bev=0)
    p.box(-.15, -.05, -.05, .03, .02, .10, 0x5E3B2A, bev=.006); p.box(.35, -.035, -.022, .40, .035, .044, 0x5E3B2A, bev=.008); p.box(.59, -.03, -.038, .11, .03, .076, T, bev=.01)
    for i in range(3):
        for s in (-1, 1): p.ball(.555 + i * .035, -.03, s * .05, .013, CREAM, n=6)
    p.box(.20, -.058, -.012, .72, .003, .024, 0xFFF3DC, bev=0); return p


def shamisen():
    p = P(); p.box(-.08, 0, -.13, .25, .09, .26, 0x6B3A28, bev=.04); p.box(-.08, -.047, -.11, .21, .012, .22, 0xFFF3DC, bev=.02)
    p.box(.32, -.02, -.016, .60, .032, .032, 0x3A2320, bev=.008); p.box(.66, -.01, -.026, .10, .04, .052, 0x3A2320, bev=.012)
    for i in range(3): p.cyl(.63 + i * .035, -.01, -.06, .011, .12, 0xFFD25E, n=8, bev=0)
    p.box(.28, -.052, -.010, .72, .003, .020, WHITE, bev=0); return p


def accordion():
    p = P(); R = 0xC8453A
    for s in (-1, 1): p.box(s * .15, 0, -.16, .09, .19, .32, R, bev=.03); p.box(s * .15, -.098, -.12, .05, .01, .24, BRASS, bev=.004)
    for i in range(6): p.box(-.0875 + i * .035, 0, -.145, .022, .165, .29, (0x3B3F4A, 0xFFF3DC)[i % 2], bev=0)
    for i in range(7): p.box(.205, -.045, -.135 + i * .038, .03, .08, .032, WHITE, bev=.004)
    for i in range(6): p.ball(-.2, -.03 - .05 * (i % 2), -.10 + (i // 2) * .09, .014, WHITE, n=7)
    return p


def busker_case():
    """The open guitar case with coins and a few notes."""
    p = P(); O, I = 0x3A2B2B, 0xC8453A
    p.box(0, 0, 0, .92, .36, .10, O, bev=.04); p.box(0, 0, .085, .84, .28, .025, I, bev=.01); p.box(0, .25, .06, .92, .05, .36, O, bev=.02, rot=(-.35, 0, 0)); p.box(0, .222, .10, .84, .03, .28, I, bev=.01, rot=(-.35, 0, 0))
    r = random.Random(4)
    for i in range(12): p.cyl(r.uniform(-.34, .34), r.uniform(-.10, .10), .108, .026, .012, (BRASS, STEEL)[i % 3 == 0], n=9, bev=0)
    for i in range(3): p.box(-.2 + i * .19, .02 - i * .03, .112, .13, .06, .008, 0x8CC48A, bev=0, rot=(0, 0, .5 * i - .4))
    return p


def _ball(cols):
    """Origin = the middle, radius 0.15."""
    p = P(); n, m = 12, 8
    for i in range(6):
        v, f = [], []
        for a in range(3):
            for j in range(m + 1): w, h = 2 * PI * (i * 2 + a) / n, PI * j / m; v.append((.15 * math.sin(h) * math.cos(w), .15 * math.sin(h) * math.sin(w), .15 * math.cos(h)))
        for a in range(2):
            for j in range(m): q = a * (m + 1) + j; f.append((q, q + 1, q + m + 2, q + m + 1))
        p._add(v, f, (0, 0, 0), (0, 0, 0), cols[i % len(cols)], False, False)
    return p
def play_ball(): return _ball((0xE2574C, 0xFFF3DC))
def beach_ball(): return _ball((0xE2574C, 0xFFD25E, 0x3FA7D6))


MODELS = {f.__name__: f for f in (bike_wheel, delivery_bike, guitar, shamisen, accordion, busker_case, play_ball, beach_ball)}
