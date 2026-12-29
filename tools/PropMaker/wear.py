"""What guests wear and carry, and their faces. Every model is made in the place it has on the standing person of tools/CharacterMaker
(arms out, in that person's own units), so the game only has to hang it on the bone: CharacterRig.Hang puts "vest_chest" on the chest bone.
The part after the last _ is the bone (handl = hand.l). Colours: tint = CharacterLook.Trim, Bottom or BagColour."""
import math
from kit import *

FOLDER, SCALE, ICONS, LIMIT = 'Wear', 0.8, None, 1500
PI = math.pi
SOFT = 0xF4EFE6
INK, TONGUE, FURY = 0x32181E, 0xF08A8A, 0xE8402F
HX, HY, HZ, HM = .40, .37, .38, 1.66   # the head: half sizes and the height of its middle


def skin(x, z, out=.0):
    """The front of the face at this spot."""
    return -HY * math.sqrt(max(0, 1 - (x / HX) ** 2 - ((z - HM) / HZ) ** 2)) - out


def line(p, pts, r=.016, c=INK):
    p.tube([(x, skin(x, z, .004), z) for x, z in pts], r, c, m=6)
    for x, z in (pts[0], pts[-1]): p.ball(x, skin(x, z, .004), z, r, c, n=8)


def patch(p, outline, c, out, h=.02):
    """A flat shape on the face, outline = [(x, z)]."""
    z0 = sum(z for _, z in outline) / len(outline)
    p.prism(0, skin(0, z0, out) , z0 - h / 2, [(x, z - z0) for x, z in outline], h, c, bev=.006, rot=(PI / 2 - .32, 0, 0))


def arc(w, z, k, n=7): return [(w * t, z + k * (1 - t * t)) for t in [-1 + 2 * i / (n - 1) for i in range(n)]]


def grin(p, w=.115, d=.105, z=1.545):
    """An open laughing mouth: flat on top, round below, with a tongue."""
    patch(p, [(w * math.cos(a), z + d * math.sin(a)) for a in [PI + PI * i / 12 for i in range(13)]], INK, .004, .03)
    patch(p, [(w * .55 * math.cos(a), z - d * .62 + d * .28 * math.sin(a)) for a in [2 * PI * i / 12 for i in range(12)]], TONGUE, .012, .03)


def calm_head():
    p = P(); line(p, arc(.092, 1.55, -.046), .018); return p


def happy_head():
    p = P(); grin(p); return p


def laugh_head():
    p = P(); grin(p, .125, .12)
    for s in (-1, 1): line(p, [(s * .14 + x, 1.655 + .045 * (1 - (x / .055) ** 2)) for x in (-.055, -.035, 0, .035, .055)], .017)
    return p


def meh_head():
    p = P(); line(p, [(-.07, 1.508), (0, 1.513), (.07, 1.525)])
    for s in (-1, 1): line(p, [(s * .085, 1.752), (s * .195, 1.757)], .015)
    return p


def angry_head():
    p = P(); line(p, arc(.085, 1.485, .045), .018)
    for s in (-1, 1): line(p, [(s * .065, 1.715), (s * .13, 1.745), (s * .215, 1.80)], .022)
    return p


def oh_head():
    p = P(); patch(p, [(.045 * math.cos(a), 1.51 + .05 * math.sin(a)) for a in [2 * PI * i / 14 for i in range(14)]], INK, .004, .03); return p


# over the head: these stand on their own middle and are not hung on a bone
def heart():
    p = P(); n = 28
    o = [(.0105 * 16 * math.sin(a) ** 3, .0105 * (13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a))) for a in [-2 * PI * i / n for i in range(n)]]
    p.prism(0, 0, -.04, o, .08, 0xF2536B, bev=.03, rot=(PI / 2, 0, 0)); return p


def anger():
    """The comic-book cross of four bent lines."""
    p = P()
    for i in range(4):
        a = i * PI / 2 + PI / 4
        q = [(.05, .19), (.055, .10), (.10, .055), (.19, .05)]
        p.tube([(x * math.cos(a) - y * math.sin(a), 0, x * math.sin(a) + y * math.cos(a)) for x, y in q], .027, FURY, m=7)
    return p


# ---- clothes (Tint)
def vest_chest():
    p = P()
    for s in (-1, 1):
        p.box(s * .178, -.197, .915, .20, .035, .33, SOFT, bev=.015, tint=True)
        p.box(s * .178, 0, 1.235, .19, .42, .03, SOFT, bev=.014, tint=True)
        p.box(s * .098, -.216, .96, .035, .02, .27, CREAM, bev=.008)
        p.box(s * .288, 0, .915, .025, .40, .09, SOFT, bev=.01, tint=True)
    p.box(0, .197, .915, .57, .035, .33, SOFT, bev=.015, tint=True)
    return p


def vest_spine():
    p = P()
    for s in (-1, 1):
        p.box(s * .175, -.20, .60, .205, .035, .33, SOFT, bev=.015, tint=True)
        p.box(s * .272, 0, .60, .03, .41, .33, SOFT, bev=.012, tint=True)
        p.box(s * .18, -.22, .66, .12, .02, .09, SOFT, bev=.008, tint=True)
        p.box(s * .18, -.225, .735, .12, .02, .022, CREAM, bev=.006)
    p.box(0, .20, .60, .57, .035, .33, SOFT, bev=.015, tint=True)
    return p


def overalls_spine():
    p = P(); p.box(0, 0, .60, .55, .41, .19, SOFT, bev=.03, tint=True); p.box(0, -.194, .74, .36, .04, .22, SOFT, bev=.015, tint=True); return p


def overalls_chest():
    p = P()
    p.box(0, -.197, .92, .36, .035, .16, SOFT, bev=.014, tint=True)
    p.box(0, -.216, .94, .17, .02, .10, SOFT, bev=.008, tint=True); p.box(0, -.224, 1.025, .17, .016, .018, CREAM, bev=.005)
    for s in (-1, 1):
        p.box(s * .15, -.195, 1.04, .06, .03, .20, SOFT, bev=.01, tint=True); p.box(s * .15, 0, 1.236, .06, .42, .028, SOFT, bev=.01, tint=True)
        p.box(s * .15, .195, .90, .06, .03, .35, SOFT, bev=.01, tint=True); p.ball(s * .15, -.222, 1.06, .024, YELLOW, sc=(1, .6, 1))
    return p


def skirt_hips():
    p = P()
    p.lathe(0, 0, 0, [(.30, .70), (.325, .62), (.43, .36), (.405, .36), (.28, .60)], SOFT, n=20, sc=(1, .84, 1), tint=True)
    p.ring(0, 0, .405, .417, .014, CREAM, n=24, m=5, sc=(1, .84, 1))
    p.box(0, 0, .67, .545, .40, .05, SOFT, bev=.02, tint=True)
    return p


def scarf_chest():
    p = P()
    p.ring(0, 0, 1.255, .215, .06, SOFT, n=22, sc=(1, .9, .85), tint=True)
    p.box(.10, -.225, .90, .105, .045, .34, SOFT, bev=.02, rot=(0, .06, 0), tint=True)
    for z in (.94, 1.0): p.box(.105, -.23, z, .108, .05, .025, CREAM, bev=.006, rot=(0, .06, 0))
    return p


def camera_chest():
    p = P()
    for s in (-1, 1):
        p.tube([(s * .10, -.215, .99), (s * .17, -.205, 1.13), (s * .19, -.17, 1.255), (s * .16, 0, 1.275), (s * .08, .17, 1.255)], .014, WOOD2, m=5)
    p.box(0, -.245, .87, .22, .10, .14, DARK, bev=.025); p.box(0, -.245, .985, .225, .105, .035, STEEL, bev=.01)
    p.cyl(0, -.31, .905, .052, .07, INK, rot=(PI / 2, 0, 0)); p.cyl(0, -.35, .905, .035, .02, 0x8FD3E8, rot=(PI / 2, 0, 0), bev=.006)
    return p


# ---- on the head
def glasses_head():
    p = P()
    for s in (-1, 1):
        p.ring(s * .14, -.372, 1.67, .078, .014, SOFT, rot=(PI / 2, 0, s * .28), n=18, m=6, tint=True)
        p.tube([(s * .215, -.345, 1.68), (s * .36, -.20, 1.69), (s * .41, -.02, 1.69)], .011, SOFT, m=5, tint=True)
    p.tube([(-.064, -.392, 1.68), (0, -.40, 1.69), (.064, -.392, 1.68)], .012, SOFT, m=5, tint=True)
    return p


def headphones_head():
    p = P()
    p.tube([(.465 * math.sin(a), .02, 1.66 + .465 * math.cos(a)) for a in [-1.45 + 2.9 * i / 12 for i in range(13)]], .03, SOFT, m=7, tint=True)
    for s in (-1, 1): p.cyl(s * .445, .02, 1.60, .115, .09, SOFT, rot=(0, PI / 2, 0), bev=.03, tint=True); p.cyl(s * .40, .02, 1.61, .10, .05, DARK, rot=(0, PI / 2, 0), bev=.015)
    return p


def bow_head():
    p = P()
    for s in (-1, 1): p.cyl(.24 + s * .075, -.16, 1.94, .02, .13, SOFT, r2=.085, rot=(0, s * PI / 2 + .55, 0), sc=(1, .7, 1), tint=True)
    p.ball(.24, -.16, 2.005, .04, CREAM)
    return p


# ---- bags (Tint)
def backpack_chest():
    p = P()
    p.box(0, .315, .72, .40, .20, .47, SOFT, bev=.07, seg=3, tint=True)
    p.box(0, .43, .75, .28, .09, .20, SOFT, bev=.035, tint=True); p.box(0, .478, .90, .24, .012, .02, CREAM, bev=.004)
    p.tube([(-.05, .30, 1.18), (-.04, .30, 1.235), (.04, .30, 1.235), (.05, .30, 1.18)], .014, DARK, m=6)
    p.box(0, .425, 1.0, .10, .02, .06, WOOD, bev=.01)
    return p


def straps_chest():
    """The front of the backpack: on its own, because it is not there when the bag stands on the floor."""
    p = P()
    for s in (-1, 1):
        p.box(s * .19, -.20, .86, .055, .028, .36, WOOD2, bev=.01); p.box(s * .19, 0, 1.237, .055, .42, .026, WOOD2, bev=.01)
    return p


def satchel_spine():
    p = P()
    for y in (-.21, .21):
        p.tube([(-.20, y * .95, 1.25), (-.09, y, 1.13), (.10, y, .92), (.30, .17 + y * .5, .72)], .02, WOOD2, m=6)
    p.tube([(-.20, -.20, 1.25), (-.215, 0, 1.27), (-.20, .20, 1.25)], .02, WOOD2, m=6)
    p.box(.35, .17, .48, .12, .34, .26, SOFT, bev=.035, tint=True); p.box(.407, .17, .59, .03, .345, .16, SOFT, bev=.02, tint=True); p.box(.427, .17, .58, .015, .06, .05, YELLOW, bev=.006)
    return p


def tote_handl():
    """Hangs from the left hand: the arm points to +x here, so "down" is +x."""
    p = P()
    for z in (1.06, 1.15): p.tube([(.93, -.09, z), (.82, -.05, z), (.80, 0, z), (.82, .05, z), (.93, .09, z)], .012, WOOD2, m=5)
    p.box(1.035, 0, 1.03, .25, .30, .15, SOFT, bev=.03, tint=True)
    p.ball(1.035, 0, 1.03, .06, CREAM, sc=(1, 1, .15)); p.ball(1.035, 0, 1.18, .06, CREAM, sc=(1, 1, .15))
    return p


MODELS = {f.__name__: f for f in (calm_head, happy_head, laugh_head, meh_head, angry_head, oh_head, heart, anger, vest_chest, vest_spine, overalls_spine, overalls_chest,
                                  skirt_hips, scarf_chest, camera_chest, glasses_head, headphones_head, bow_head, backpack_chest, straps_chest, satchel_spine, tote_handl)}
