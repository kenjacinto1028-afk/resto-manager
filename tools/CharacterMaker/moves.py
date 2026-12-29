"""Makes our own movements (walk, sit, eat, cook, serve...) on the KayKit skeleton. Spec: docs/specs/9.1-movement.md
  python3 moves.py --export                    writes Art/Own/Moves/Cafe_Moves.fbx and Scripts/Unity/Views/MoveTable.cs
  python3 moves.py --sheet out.png Walk_A ...  a strip of pictures per clip, for checking (nothing is written to the game)

How a clip is written: a function gives, for a moment t (0..1), where the hips, hands and feet are and how the body leans; arms and legs are
bent to reach those spots. Units are the skeleton's own (a person is 2.1 high; the game draws them at 0.8). Front = -y, up = z, the person's
LEFT hand is at +x. Angles in degrees: pitch + = lean forward, yaw + = turn to their left, roll + = tip to their left.
"""
import sys, os, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy
from mathutils import Vector as V, Matrix, Quaternion
import chars
GAME = os.path.join(HERE, '..', '..', 'Assets', '_Game'); FPS, SCALE = 30, .8
sin, cos, pi = math.sin, math.cos, math.pi
def S(x, k=1, p=0): return sin(2 * pi * (x * k + p))          # a wave that fits the loop when k is whole
def C(x, k=1, p=0): return cos(2 * pi * (x * k + p))
def ease(x): x = min(1, max(0, x)); return x * x * (3 - 2 * x)
def mix(a, b, t): return a + (b - a) * t

# ------------------------------------------------------------------ the skeleton: pose from targets
ARM = None; REST = {}
ORDER = ['root', 'hips', 'spine', 'chest', 'head'] + [b + s for s in ('.l', '.r') for b in ('upperarm', 'lowerarm', 'wrist', 'hand', 'upperleg', 'lowerleg', 'foot', 'toes')]
def loose(arm):   # Blender ties the hips to the root bone when it reads the file; then they could not move
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    for b in arm.data.edit_bones: b.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
def setup():
    global ARM
    chars.reset(); ARM = chars.new_armature('Rig_Medium'); loose(ARM); M = ARM.matrix_world
    for b in ARM.data.bones: REST[b.name] = (M @ b.matrix_local).to_3x3().normalized(), M @ b.head_local, M @ b.tail_local, b.parent.name if b.parent else None
def rot(a):   # pitch, yaw, roll
    p, y, r = [math.radians(x) for x in a]
    return Matrix.Rotation(y, 3, 'Z') @ Matrix.Rotation(r, 3, 'Y') @ Matrix.Rotation(p, 3, 'X')
def frame(d, n):   # a turning from a direction and (roughly) a side
    d = d.normalized(); n = (n - d * n.dot(d)).normalized(); return Matrix((d, n, d.cross(n))).transposed()
def turn(d0, n0, d1, n1): return frame(d1, n1) @ frame(d0, n0).transposed()
def bend(a, target, l1, l2, pole):   # where the elbow / knee goes
    d = target - a; L = min(d.length, (l1 + l2) * .999); L = max(L, abs(l1 - l2) * 1.05); d.normalize()
    x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = math.sqrt(max(0, l1 * l1 - x * x)); p = (pole - d * pole.dot(d)).normalized()
    return a + d * x + p * h, a + d * L, d, p

BASE = dict(hip=(0, 0, 0), hr=(0, 0, 0), sp=(0, 0, 0), ch=(0, 0, 0), hd=(0, 0, 0),
            fl=(.2, .01, .15), fr=(-.2, .01, .15), pl=0, pr=0, yl=10, yr=-10, tl=0, tr=0, kl=(.15, -1, 0), kr=(-.15, -1, 0),
            hl=(.46, -.04, .61), hr_=(-.46, -.04, .61), el=(.5, 1, -.2), er=(-.5, 1, -.2), al=None, ar=None)
def solve(p):
    """World turning and place of every bone for the targets p."""
    q = dict(BASE); q.update(p); R, H = {'root': Matrix.Identity(3)}, {'root': V((0, 0, 0))}
    def put(b, r): par = REST[b][3]; R[b] = r; H[b] = H[par] + R[par] @ (REST[b][1] - REST[par][1])
    put('hips', rot(q['hr'])); H['hips'] += V(q['hip'])
    put('spine', R['hips'] @ rot(q['sp'])); put('chest', R['spine'] @ rot(q['ch'])); put('head', R['chest'] @ rot(q['hd']))
    for s, sg in (('.l', 1), ('.r', -1)):
        k = s[1]
        put('upperarm' + s, R['chest']); up, lo, wr, ha = ['%s%s' % (b, s) for b in ('upperarm', 'lowerarm', 'wrist', 'hand')]
        a = H[up]; l1 = (REST[lo][1] - REST[up][1]).length; l2 = (REST[ha][1] - REST[lo][1]).length
        elbow, hand, d, pole = bend(a, V(q['hl' if k == 'l' else 'hr_']), l1, l2, V(q['e' + k])); n = -d.cross(pole); n0 = V((0, 0, -sg))
        R[up] = turn(REST[lo][1] - REST[up][1], n0, elbow - a, n); H[lo] = elbow
        R[lo] = turn(REST[ha][1] - REST[lo][1], n0, hand - elbow, n); H[wr] = H[lo] + R[lo] @ (REST[wr][1] - REST[lo][1]); R[wr] = R[lo]; H[ha] = hand
        aim = q['a' + k]
        R[ha] = turn(V((sg, 0, 0)), V((0, 0, 1)), V(aim[:3]), V(aim[3:])) if aim else R[lo]   # aim = where the fingers point, where the back of the hand looks
        put('upperleg' + s, R['hips']); up, lo, fo, to = ['%s%s' % (b, s) for b in ('upperleg', 'lowerleg', 'foot', 'toes')]
        a = H[up]; l1 = (REST[lo][1] - REST[up][1]).length; l2 = (REST[fo][1] - REST[lo][1]).length
        knee, ankle, d, pole = bend(a, V(q['f' + k]), l1, l2, V(q['k' + k])); n = -d.cross(pole); n0 = V((-1, 0, 0))
        n = n if n.x < 0 else -n
        R[up] = turn(REST[lo][1] - REST[up][1], n0, knee - a, n); H[lo] = knee
        R[lo] = turn(REST[fo][1] - REST[lo][1], n0, ankle - knee, n); H[fo] = ankle
        R[fo] = rot((q['p' + k], q['y' + k], 0)); H[to] = H[fo] + R[fo] @ (REST[to][1] - REST[fo][1]); R[to] = R[fo] @ rot((-q['t' + k], 0, 0))
    return {b: (R[b] @ REST[b][0], H[b]) for b in R}

def keys(ks, over=None):
    """A clip from key poses [(t, {...})...]: every value glides from key to key and stays put where two keys agree."""
    names = {n for _, k in ks for n in k}
    def f(t):
        out = {}
        for n in names:
            pts = [(a, k[n]) for a, k in ks if n in k]
            if len(pts) == 1: out[n] = pts[0][1]; continue
            pts = pts + [(pts[0][0] + 1, pts[0][1])]; u = t if t >= pts[0][0] else t + 1
            for (a, x), (b, y) in zip(pts, pts[1:]):
                if a <= u <= b + 1e-9:
                    e = ease((u - a) / max(1e-6, b - a)); out[n] = tuple(mix(i, j, e) for i, j in zip(x, y)) if isinstance(x, tuple) else mix(x, y, e); break
        if over:
            for n, v in over(t).items():
                b = out.get(n, BASE[n]); out[n] = tuple(i + j for i, j in zip(b, v)) if isinstance(v, tuple) else b + v
        return out
    return f

# ------------------------------------------------------------------ walking
WALK = {}
def walk(name, frames, a=.21, b=.27, s=.43, lift=.13, bob=.026, low=.035, sway=.03, waddle=4, twist=9, arm=.24, elbow=.03, lean=4, nod=2, arms=None, hold=None):
    """a / b: how far the foot lands in front and leaves behind; s: part of the cycle a foot is on the ground."""
    BALL, HEEL = V((0, -.11, -.15)), V((0, .05, -.15))
    def foot(p):
        p %= 1
        def on(y, pitch):   # ankle when the sole touches at ankle-line y
            r = rot((pitch, 0, 0)); piv = BALL if pitch > 0 else HEEL; return V((0, y, .15)) + piv - r @ piv
        def ground(u):
            pitch = -18 * (1 - ease(u / .16)) + 48 * ease((u - .55) / .45) ** 1.3; return on(mix(-a, b - .06, u), pitch), pitch
        if p < s: c, pitch = ground(p / s); return c, pitch, max(0, pitch) * .8
        u = (p - s) / (1 - s); c0, p0 = ground(1); c1, p1 = ground(0); e = mix(u, ease(u), .6)
        c = c0.lerp(c1, e); c.z += lift * sin(pi * min(1, u * 1.05)) ** 1.2 if u < .95 else 0
        return c, mix(p0, p1, ease(u * 1.15)), max(0, p0) * .8 * (1 - ease(u * 2.5))
    def f(t):
        l, pl, tl = foot(t); r, pr, tr = foot(t + .5); up = -C(t, 2, -.03)
        d = dict(hip=(sway * S(t), 0, -low + bob * up), hr=(lean * .5, -twist * C(t), waddle * .5 * S(t)), sp=(lean * .5, twist * .9 * C(t), waddle * .5 * S(t)),
                 ch=(1.5 * C(t, 2, .1), twist * .8 * C(t, 1, -.03), waddle * .4 * S(t)), hd=(-lean * .8 + nod * C(t, 2, .18), -twist * .8 * C(t, 1, -.03), -waddle * 1.1 * S(t, 1, -.04)),
                 fl=(.135 + l.x, l.y, l.z), fr=(-.135 + r.x, r.y, r.z), pl=pl, pr=pr, tl=tl, tr=tr, yl=4, yr=-4)
        for k, sg, ph in (('hl', 1, 0), ('hr_', -1, .5)):
            w = C(t, 1, ph - .04)   # +1 = this side's leg in front, so the arm is behind
            d[k] = (sg * (.46 - .03 * max(0, -w)) + sway * S(t), arm * w - .04, .59 + .11 * max(0, -w) + .08 * max(0, w) + bob * up)
        if arms: d.update(arms(t, up * bob, sway * S(t)))
        return d
    WALK[name] = (a + b - .06) / (s * frames / FPS) * SCALE
    CLIPS[name] = (frames, f, True, hold)

CLIPS = {}
def clip(name, frames, f, loop=True): CLIPS[name] = (frames, f, loop, None)

walk('Walk_A', 20)
walk('Walk_B', 21, waddle=7, sway=.045, arm=.17, twist=6, bob=.034, lean=2, nod=4)                                      # a bouncy waddle
walk('Walk_C', 22, a=.22, b=.28, arm=.31, twist=13, waddle=2.5, sway=.02, lean=6, nod=1.5)                                # long steps, big arms
walk('Walk_Hurry', 15, a=.22, b=.34, s=.36, lift=.17, bob=.05, low=.03, lean=11, arm=.27, twist=13, waddle=3,
     arms=lambda t, u, x: {k: (sg * .37 + x, .19 * C(t, 1, ph) - .13, .86 + .07 * -C(t, 1, ph) + u) for k, sg, ph in (('hl', 1, 0), ('hr_', -1, .5))})

# things held with two hands sit on the body itself (Unity metres / 0.8), so the hands are placed to match them
TRAY, BAG = V((0, -.53, 1.0)), V((0, -.45, .82))
FLAT_L, FLAT_R = (-.3, -1, .1, 0, 0, -1), (.3, -1, .1, 0, 0, -1)     # palm up
def tray(t, u, x): return dict(hl=(.25, TRAY.y + .06, TRAY.z - .05), hr_=(-.25, TRAY.y + .06, TRAY.z - .05), al=FLAT_L, ar=FLAT_R, el=(.6, .6, -1), er=(-.6, .6, -1))
walk('Walk_Tray', 20, waddle=2, sway=.018, bob=.014, twist=5, lean=-1, nod=1, arms=tray)
walk('Walk_Bag', 20, waddle=4, sway=.03, lean=1, arms=lambda t, u, x: dict(hl=(.17, BAG.y + .04, BAG.z), hr_=(-.17, BAG.y + .04, BAG.z), al=(-1, -.4, 0, 0, -1, 0), ar=(1, -.4, 0, 0, -1, 0), el=(1, .5, -.4), er=(-1, .5, -.4)))
# between the counter and the machines: hands in front of the belly, elbows in, so no arm goes through a stove
walk('Walk_Narrow', 20, waddle=2, sway=.015, twist=4, lean=2, arms=lambda t, u, x: dict(hl=(.13, -.27 - .03 * S(t), .84), hr_=(-.13, -.27 + .03 * S(t), .84), al=(-.8, -.5, 0, .2, -.8, .4), ar=(.8, -.5, 0, -.2, -.8, .4), el=(.35, .6, -1), er=(-.35, .6, -1)))
UMB = (-.46, -.24, 1.10); GRIP = (.5, -.8, .1, -.8, -.5, 0)           # a fist around something upright
walk('Walk_Umbrella', 20, waddle=3, sway=.02, arms=lambda t, u, x: dict(hr_=(UMB[0], UMB[1], UMB[2] + u * .5), ar=GRIP, er=(-1, .4, -.8)))
def snack_arm(t, u, x):
    e = ease(t / .2) * (1 - ease((t - .42) / .22)); a, b = V((-.24, -.42, 1.0)), V((-.13, -.47, 1.36))
    return dict(hr_=tuple(a.lerp(b, e) + V((x, 0, u))), ar=SNACK, er=(-1, .5, -.6), hd=(9 * e, 0, 0))
SNACK = (.45, -.8, .35, -.85, -.45, 0)
_w = CLIPS['Walk_A'][1]
def walk_food(t):   # three steps per bite
    d = _w((t * 3) % 1); u = d['hip'][2] + .035; x = d['hip'][0]; k = snack_arm(t, u, x); h = d['hd']; k['hd'] = (h[0] + k['hd'][0], h[1], h[2]); d.update(k); return d
CLIPS['Walk_Food'] = (60, walk_food, True, None); WALK['Walk_Food'] = WALK['Walk_A']

# ------------------------------------------------------------------ standing
def breathe(k=1, a=1.0):
    return lambda t: dict(ch=(-1.6 * a * S(t, k), 0, 0), hd=(1.2 * a * S(t, k, -.06), 0, 0), hl=(0, 0, .010 * a * S(t, k)), hr_=(0, 0, .010 * a * S(t, k)))
def add(*fs):
    def f(t):
        o = {}
        for g in fs:
            for n, v in g(t).items(): o[n] = tuple(i + j for i, j in zip(o[n], v)) if n in o and isinstance(v, tuple) else o.get(n, 0) + v if not isinstance(v, tuple) else v
        return o
    return f
def lean_on(s, a=1.0):   # weight on one leg: s +1 = left
    return dict(hip=(.05 * s * a, 0, -.02 * a), hr=(0, 0, -4 * s * a), sp=(0, 0, 3 * s * a), ch=(0, 0, 3 * s * a), hd=(0, 0, -3 * s * a), hl=(.46 + .03 * s * a, -.04, .61), hr_=(-.46 + .03 * s * a, -.04, .61))
clip('Stand_A', 150, keys([(0, lean_on(1, .7)), (.40, lean_on(1, .7)), (.52, lean_on(-1, .7)), (.9, lean_on(-1, .7))], breathe(3)))
clip('Stand_B', 180, keys([(0, dict(hl=(.36, -.30, .86), hr_=(-.36, -.30, .86), **{k: v for k, v in lean_on(-1).items() if k[0] != 'h' or k in ('hip', 'hr', 'hd')})), (.45, {'hd': (0, 14, 0)}), (.6, {'hd': (2, -10, 0)}), (.8, {'hd': (0, 0, 0)})], breathe(4)))
HIPS = dict(hl=(.41, .02, .74), hr_=(-.41, .02, .74), el=(1, .5, 0), er=(-1, .5, 0), al=(-.7, -.6, -.4, .6, -.5, .6), ar=(.7, -.6, -.4, -.6, -.5, .6))
clip('Queue_Look', 150, keys([(0, dict(lean_on(1), hd=(0, 0, 0))), (.12, dict(hip=(-.05, -.02, -.02), hd=(-4, 38, -6), sp=(3, 14, -7), ch=(0, 10, -4))), (.36, dict(hip=(-.05, -.02, -.02), hd=(-6, 42, -8), sp=(3, 16, -8), ch=(0, 10, -4))),
     (.5, dict(hip=(0, 0, -.01), hd=(0, 0, 0), sp=(0, 0, 0), ch=(0, 0, 0))), (.62, dict(hip=(.04, 0, -.02), hd=(2, -30, 3), sp=(0, -6, 0))), (.78, dict(hd=(2, -32, 3), sp=(0, -6, 0))), (.92, dict(lean_on(1), hd=(0, 0, 0)))], breathe(3)))
PHONE = dict(hr_=(-.13, -.40, 1.0), ar=(.25, -.85, .5, -.35, -.55, -.75), er=(-1, .3, -.7), hl=(.13, -.36, .92), al=(-.6, -.7, .4, .3, -.3, -.9), el=(1, .4, -.7), hd=(17, -3, 0), sp=(3, 0, 0))
clip('Queue_Phone', 120, keys([(0, dict(PHONE, **{'hip': (.05, 0, -.02), 'hr': (0, 0, -4)}))], add(breathe(2, .7), lambda t: dict(hl=(.02 * S(t, 4), 0, .02 * max(0, S(t, 8))), hd=(2 * S(t, 1), 3 * S(t, 2), 0)))))
def tap(t):
    k = max(0, S(t, 4)) if t < .62 else 0; return dict(pr=-20 * k, hd=(0, 0, 0))
clip('Queue_Impatient', 120, keys([(0, dict(HIPS, hip=(.05, 0, -.02), hr=(0, 0, -5), sp=(-2, 0, 4), hd=(0, -8, 4))), (.35, {'hd': (-2, 22, 6)}), (.55, {'hd': (-2, 24, 6)}), (.68, {'hd': (-12, 0, 0), 'ch': (-5, 0, 0)}), (.80, {'hd': (12, 0, 0), 'ch': (6, 0, 0)}), (.95, {'ch': (0, 0, 0)})], tap))
TALK = dict(hl=(.42, -.12, .72), el=(.8, .8, -.5), er=(-.8, .6, -.6))
clip('Order_Talk', 105, keys([(0, dict(TALK, hr_=(-.36, -.32, .92), ar=(.2, -1, .3, -.6, 0, .6), hd=(-3, 0, 0))), (.14, dict(hr_=(-.32, -.46, 1.14), ar=(.1, -1, .5, -.3, .2, .8), hd=(5, 6, 4), sp=(4, 0, 0))), (.26, dict(hr_=(-.30, -.48, 1.10), hd=(-3, 6, 4))), (.4, dict(hr_=(-.48, -.38, 1.08), ar=(-.4, -1, .2, 0, -.2, -1), hd=(4, -8, -4))),
     (.52, dict(hr_=(-.46, -.38, 1.05), hd=(-2, -8, -4), sp=(2, 0, 0))), (.66, dict(hr_=(-.3, -.36, .98), ar=(.2, -1, .3, -.6, 0, .6), hd=(8, 0, 0))), (.76, dict(hd=(-4, 0, 0))), (.86, dict(hd=(7, 0, 0), sp=(0, 0, 0)))], breathe(2)))
clip('Stand_Umbrella', 120, keys([(0, dict(lean_on(1, .6), hr_=UMB, ar=GRIP, er=(-1, .4, -.8))), (.5, lean_on(-1, .6) | dict(hr_=UMB, hd=(-10, 12, 0))), (.7, dict(hd=(-10, 12, 0)))], breathe(2, .6)))
CLIPB = V((-.02, -.42, 1.02))
clip('Inspect_Write', 120, keys([(0, dict(hl=(.17, -.36, .93), al=(-.8, -.6, .1, 0, .3, -1), el=(1, .4, -.6), hr_=(-.12, -.42, 1.12), ar=(.6, -.6, -.6, -.4, -.6, .5), er=(-1, .2, -.3), hd=(18, 0, 0))), (.5, dict(hd=(18, 0, 0))), (.6, dict(hd=(-6, 24, 0), hr_=(-.2, -.4, 1.1))), (.8, dict(hd=(-6, -22, 0), hr_=(-.2, -.4, 1.1))), (.92, dict(hd=(18, 0, 0)))],
     lambda t: dict(hr_=((.035 * S(t, 8) + .03 * S(t, 2), 0, .02 * S(t, 9)) if t < .5 else (0, 0, 0)))))

# ------------------------------------------------------------------ eating and drinking (standing: raised hands; seated: from the table)
STAND_EAT = dict(hl=(.15, -.43, .97), al=(-.55, -.8, .2, .3, 0, -1), el=(1, .4, -.7), er=(-1, .4, -.5))
clip('Stand_Eat', 90, keys([(0, dict(STAND_EAT, hr_=(-.15, -.43, 1.02), ar=SNACK, hd=(8, 0, 0))), (.18, dict(hr_=(-.12, -.47, 1.36), hd=(14, 0, 0), hl=(.13, -.45, 1.12))), (.32, dict(hr_=(-.12, -.47, 1.36), hd=(10, 0, 0), hl=(.13, -.45, 1.12))), (.48, dict(hr_=(-.15, -.43, 1.02), hd=(0, 6, 0), hl=(.15, -.43, .97))), (.88, dict(hr_=(-.15, -.43, 1.02), hd=(0, -6, 0)))],
     add(breathe(2, .5), lambda t: dict(hd=(2.2 * S(t, 7) if .36 < t < .86 else 0, 0, 0)))))

# every seat is 0.40 m (0.5) high: the hips rest ON it, the thighs lie along it and the shins hang in front of its edge, which must be at most
# 0.145 m (0.18) in front of the character's middle (FurnitureView.Chairs and GuestView.SeatForward see to that)
SEAT = dict(hip=(0, -.05, .10), fl=(.17, -.285, .475), fr=(-.17, -.285, .475), pl=22, pr=22, yl=5, yr=-5, kl=(.05, -1, .8), kr=(-.05, -1, .8), el=(1, .5, -.5), er=(-1, .5, -.5), sp=(2, 0, 0))
RL, RR = (.31, -.36, 1.05), (-.31, -.36, 1.05)                       # hands on the edge of the table (its top is 1.0 high)
PALM_L, PALM_R = (-.5, -.8, -.05, .1, 0, 1), (.5, -.8, -.05, -.1, 0, 1)
TABLE = dict(SEAT, hl=RL, hr_=RR, al=PALM_L, ar=PALM_R)
def swing(a=1): return lambda t: dict(pl=4 * a * S(t, 2), pr=4 * a * S(t, 2, .4), fl=(0, -.02 * a * (1 + S(t, 2)), 0), fr=(0, -.02 * a * (1 + S(t, 2, .4)), 0))   # feet that do not reach the floor dangle
def seated(name, frames, ks, *over): clip(name, frames, keys([(ks[0][0], dict(TABLE, **ks[0][1]))] + ks[1:], add(breathe(max(1, round(frames / 60)), .8), *over)))
LAP = dict(hl=(.24, -.28, .84), hr_=(-.24, -.28, .84), al=(-.4, -.8, -.2, .3, 0, 1), ar=(.4, -.8, -.2, -.3, 0, 1))
seated('Sit_Rest', 150, [(0, dict(hd=(0, 8, 0))), (.3, dict(hd=(-2, 12, 3))), (.5, dict(hd=(3, -10, 0), sp=(4, 0, 0))), (.8, dict(hd=(1, -12, -3), sp=(2, 0, 0)))], swing())
seated('Sit_Wait', 150, [(0, dict(hd=(0, 0, 0))), (.12, dict(hd=(-3, 40, 0), sp=(0, 8, 0))), (.32, dict(hd=(-3, 42, 0), sp=(0, 8, 0))), (.46, dict(hd=(8, 0, 0), sp=(5, 0, 0))), (.72, dict(hd=(8, -6, 0), sp=(5, 0, 0))), (.88, dict(hd=(0, 0, 0), sp=(2, 0, 0)))],
       swing(1.6), lambda t: dict(hr_=(0, 0, .035 * max(0, S(t, 10))) if .46 < t < .8 else (0, 0, 0)))
seated('Sit_Lap', 150, [(0, dict(LAP, hd=(0, 0, 0))), (.15, dict(hd=(-3, 34, 0), sp=(0, 6, 0))), (.4, dict(hd=(-3, 36, 0), sp=(0, 6, 0))), (.6, dict(hd=(0, -28, 0), sp=(2, -5, 0))), (.85, dict(hd=(2, -26, 0), sp=(2, -5, 0)))], swing(1.6))   # on a bench: no table to lean on
PLATE = V((-.03, -.52, 1.09))
FORKD, FORKM = (.45, -.55, -.75, -.6, -.6, .3), (.9, .30, .22, -.2, -.75, .6)
def chew(a, b): return lambda t: dict(hd=(2.4 * S(t, 9) if a < t < b else 0, 0, 0))
seated('Sit_Eat', 96, [(0, dict(hr_=(-0.2, -0.42, 1.19), ar=FORKD, hd=(10, 0, 0), sp=(6, 0, 0))), (.10, dict(hr_=(-0.15, -0.45, 1.15), hd=(13, 0, 0))), (.17, dict(hr_=(-0.17, -0.44, 1.18), ar=FORKD)), (.36, dict(hr_=(-0.27, -0.5, 1.48), ar=FORKM, hd=(13, -4, 0), sp=(8, 0, 0))), (.44, dict(hr_=(-0.27, -0.5, 1.48), ar=FORKM, hd=(9, -4, 0))),
       (.60, dict(hr_=(-0.25, -0.4, 1.18), ar=FORKD, hd=(0, 5, 0), sp=(3, 0, 0))), (.86, dict(hr_=(-0.25, -0.4, 1.18), ar=FORKD, hd=(0, -5, 0), sp=(3, 0, 0)))], chew(.46, .84), swing(.7))
HL, HR = (-.5, -.75, .3, .8, -.45, 0), (.5, -.75, .3, -.8, -.45, 0)
seated('Sit_EatHands', 96, [(0, dict(hr_=(-0.13, -0.42, 1.12), hl=(0.13, -0.42, 1.12), al=HL, ar=HR, hd=(8, 0, 0), sp=(5, 0, 0))), (.18, dict(hr_=(-0.11, -0.51, 1.44), hl=(0.11, -0.51, 1.44), hd=(14, 0, 0), sp=(8, 0, 0))), (.30, dict(hr_=(-0.11, -0.51, 1.44), hl=(0.11, -0.51, 1.44), hd=(6, 0, 0))), (.46, dict(hr_=(-0.13, -0.42, 1.12), hl=(0.13, -0.42, 1.12), hd=(0, 7, 0), sp=(3, 0, 0))), (.88, dict(hr_=(-0.13, -0.42, 1.12), hl=(0.13, -0.42, 1.12), hd=(0, -7, 0)))], chew(.34, .82), swing(.7))
CUPD, CUPM = (.15, -1, 0, -1, -.15, 0), (.25, -.80, .60, -1, -.25, 0)
seated('Sit_Drink', 105, [(0, dict(hr_=RR, ar=PALM_R)), (.15, dict(hr_=(-0.27, -0.46, 1.12), ar=CUPD, sp=(5, 0, 0), hd=(6, -8, 0))), (.21, dict(hr_=(-0.27, -0.46, 1.12), ar=CUPD)), (.38, dict(hr_=(-0.17, -0.52, 1.41), ar=CUPM, hd=(-2, 0, 0), sp=(1, 0, 0))), (.50, dict(hr_=(-0.17, -0.52, 1.47), ar=(.25, -.65, .8, -1, -.25, 0), hd=(-14, 0, 0), ch=(-3, 0, 0))), (.60, dict(hr_=(-0.17, -0.52, 1.45), hd=(-12, 0, 0), ch=(-3, 0, 0))),
       (.78, dict(hr_=(-0.27, -0.46, 1.12), ar=CUPD, hd=(5, -6, 0), sp=(5, 0, 0), ch=(0, 0, 0))), (.84, dict(hr_=(-0.27, -0.46, 1.12), ar=CUPD))], swing(.7))
CHAT = [(0, dict(hd=(-2, 6, 0))), (.12, dict(hr_=(-0.36, -0.4, 1.22), ar=(.1, -1, .5, 0, .3, -1), hd=(6, 0, 5))), (.24, dict(hr_=(-0.42, -0.38, 1.18), hd=(-4, -4, 5), sp=(6, 0, 0))), (.36, dict(hr_=(-0.32, -0.42, 1.24), hd=(5, 4, -3))), (.48, dict(hr_=RR, ar=PALM_R, hd=(0, 0, 0))), (.6, dict(hl=(0.4, -0.36, 1.24), al=(.1, -1, .5, 0, .3, -1), hd=(5, 8, -6), sp=(3, 0, 0))), (.74, dict(hl=(0.34, -0.4, 1.2), hd=(-3, 6, -4))), (.88, dict(hl=RL, al=PALM_L, hd=(6, 0, 0)))]
seated('Sit_Chat', 120, CHAT, swing())
seated('Sit_Laugh', 72, [(0, dict(hd=(-4, 0, 0), sp=(0, 0, 0))), (.18, dict(hd=(-20, 0, 6), sp=(-7, 0, 3), hr_=(-0.14, -0.33, 1.07), ar=(.8, -.2, -.1, -.2, -1, .2))), (.6, dict(hd=(-16, 0, -5), sp=(-5, 0, -2), hr_=(-0.14, -0.33, 1.07))), (.8, dict(hd=(8, 0, 0), sp=(8, 0, 0)))], swing(2.4), lambda t: dict(ch=(4 * S(t, 7), 0, 0), hip=(0, 0, .012 * abs(S(t, 3.5))), hl=(0, 0, .02 * S(t, 7)) ) if .1 < t < .75 else {'ch': (0, 0, 0)})
seated('Sit_Photo', 120, [(0, dict(hr_=(-0.14, -0.44, 1.26), hl=(0.14, -0.44, 1.26), ar=(.35, -.75, .55, -.9, -.3, .1), al=(-.35, -.75, .55, .9, -.3, .1), hd=(0, 0, 0), sp=(-2, 0, 0))), (.4, dict(hd=(2, 0, 8), sp=(-3, 0, 4))), (.7, dict(hd=(2, 0, -8), sp=(-3, 0, -4)))], swing(.4))
seated('Sit_Read', 150, [(0, dict(hr_=(-0.3, -0.44, 1.16), hl=(0.3, -0.44, 1.16), ar=(.2, -.7, .7, -.7, -.6, .1), al=(-.2, -.7, .7, .7, -.6, .1), hd=(12, 10, 0))), (.4, dict(hd=(15, -10, 0))), (.45, dict(hd=(9, 11, 0))), (.9, dict(hd=(14, -10, 0)))], swing(.8))
seated('Sit_Cards', 120, [(0, dict(hl=(0.15, -0.42, 1.16), al=(-.4, -.8, .5, .4, -.6, -.6), hr_=RR, hd=(12, 6, 0), sp=(4, 0, 0))), (.35, dict(hr_=RR, ar=PALM_R)), (.48, dict(hr_=(0.05, -0.42, 1.24), ar=(.7, -.6, .1, -.3, -.6, .7), hd=(12, 8, 0))), (.62, dict(hr_=(-0.1, -0.55, 1.08), ar=(.3, -1, -.2, 0, 0, 1), hd=(14, -6, 0), sp=(8, 0, 0))), (.72, dict(hr_=RR, ar=PALM_R, hd=(-3, 0, 0), sp=(2, 0, 0))), (.9, dict(hd=(-2, 0, 5)))], swing())
seated('Sit_Feed', 90, [(0, dict(hr_=(-0.3, -0.3, 1.06), hl=LAP['hl'], al=LAP['al'], hd=(14, 0, 0), sp=(8, 0, 0))), (.2, dict(hr_=(-0.34, -0.18, 1.12), ar=(.2, -.9, .2, 0, 0, -1))), (.34, dict(hr_=(-0.24, -0.52, 1.1), ar=(.1, -1, -.2, 0, 0, 1), sp=(12, 0, 0))), (.5, dict(hr_=(-0.26, -0.48, 1.04), hd=(18, 0, 0))), (.8, dict(hd=(12, 0, 6), sp=(8, 0, 0)))], swing())
seated('Sit_Sing', 60, [(0, dict(hl=(.09, -.46, 1.27), hr_=(-.09, -.46, 1.27), al=(-.2, -.8, .6, 1, -.2, 0), ar=(.2, -.8, .6, -1, -.2, 0), hd=(-8, 0, 0)))],
       lambda t: dict(hip=(.03 * S(t), 0, 0), sp=(0, 0, 7 * S(t)), hd=(3 * C(t, 2), 0, 6 * S(t, 1, -.05)), hl=(.09 * (1 + C(t, 2)) - .06 + .06 * S(t), 0, .05 * S(t)), hr_=(-.09 * (1 + C(t, 2)) + .06 + .06 * S(t), 0, .05 * S(t))), swing(2))
HOP = .42
def hop(u, arms):
    """Between standing and sitting: a small hop with the legs pulled up, so nobody goes through the seat. u 0 = standing, 1 = seated."""
    e = ease(u); up = HOP * sin(pi * min(1, max(0, u))); d = {}
    for k in ('fl', 'fr'): d[k] = tuple(mix(a, b, q) + c for a, b, q, c in zip(BASE[k], SEAT[k], (e, ease(min(1, u * 1.7)) if u > 0 else 0, ease(max(0, min(1, u * 1.1)))), (0, -.03 * up, 1.4 * up)))   # feet forward first, so they clear the seat's front edge
    d.update(hip=(0, mix(0, SEAT['hip'][1], e), mix(0, SEAT['hip'][2], e) + up), pl=mix(0, SEAT['pl'], e) + 20 * up, pr=mix(0, SEAT['pr'], e) + 20 * up, yl=mix(BASE['yl'], SEAT['yl'], e), yr=mix(BASE['yr'], SEAT['yr'], e), kl=SEAT['kl'], kr=SEAT['kr'], el=SEAT['el'], er=SEAT['er'])
    for k, r in (('hl', RL), ('hr_', RR)):
        b, c = V(BASE[k]), V(r); m = b.lerp(c, .5) + V((.16 if k == 'hl' else -.16, .1, .22 + .5 * HOP)); q = ease(arms); d[k] = tuple(b.lerp(m, q).lerp(m.lerp(c, q), q))
    d['al'], d['ar'] = PALM_L, PALM_R; return d
def sit_down(t):   # crouch, hop (0.15 to 0.65), land; GuestView moves the guest over in the same part
    d = hop((t - .15) / .5, t / .85); c = max(0, sin(pi * min(1, t / .18))) if t < .18 else 0; l = max(0, sin(pi * min(1, max(0, (t - .62) / .38))))
    d['hip'] = (0, d['hip'][1], d['hip'][2] - .05 * c); d['sp'] = (2 + 10 * c + 6 * l, 0, 0); d['hd'] = (-6 * c + 6 * l, 0, 0); return d
def sit_up(t):     # the same way back: lean, hop off (0.15 to 0.65), bend the knees on landing
    d = hop(1 - (t - .15) / .5, 1 - t / .7); c = max(0, sin(pi * min(1, t / .2))) if t < .2 else 0; l = max(0, sin(pi * min(1, max(0, (t - .63) / .37))))
    d['hip'] = (0, d['hip'][1], d['hip'][2] - .05 * l); d['sp'] = (2 * (1 - ease(t)) + 10 * c + 6 * l, 0, 0); d['hd'] = (-5 * c, 0, 0); return d
clip('Sit_Down', 24, sit_down, False)
clip('Sit_Up', 20, sit_up, False)

# ------------------------------------------------------------------ staff
STAFF = dict(hd=(8, 0, 0), el=(1, .4, -.4), er=(-1, .4, -.4))
clip('Cook_Rest', 150, keys([(0, dict(STAFF, **{k: v for k, v in HIPS.items()}, hd=(-2, 12, 0), sp=(4, 0, 0), hip=(.03, 0, -.02), hr=(0, 0, -3))), (.35, dict(hd=(-2, 14, 0))), (.5, dict(hd=(-2, -14, 0), hip=(-.03, 0, -.02), hr=(0, 0, 3))), (.85, dict(hd=(-1, -12, 0)))], breathe(3)))
SPAT = (.3, -.9, -.45, -.5, -.3, .8)
clip('Cook_Flip', 84, keys([(0, dict(STAFF, hl=(.38, -.22, .82), al=(-.6, -.6, -.4, .6, -.4, .6), hr_=(-.20, -.44, 1.05), ar=SPAT, hd=(15, 0, 0), sp=(6, 0, 0))), (.12, dict(hr_=(-.14, -.52, 1.02), sp=(9, 0, 0))), (.22, dict(hr_=(-.16, -.46, 1.24), ar=(.3, -.85, .45, -.4, .3, .9), hd=(2, 0, 0), sp=(1, 0, 0), hip=(0, 0, .0))), (.30, dict(hr_=(-.12, -.47, 1.20), ar=(.3, -.85, .1, .8, 0, .6), hd=(4, 0, 0), hip=(0, 0, -.03))), (.42, dict(hr_=(-.20, -.44, 1.05), ar=SPAT, hd=(15, 0, 0), sp=(6, 0, 0), hip=(0, 0, -.01))),
     (.56, dict(hr_=(-.32, -.46, 1.03), hip=(-.04, 0, -.01), hd=(15, -14, 0))), (.66, dict(hr_=(-.30, -.52, 1.01), sp=(9, 0, 0))), (.78, dict(hr_=(-.30, -.44, 1.06), hd=(14, -10, 0), sp=(6, 0, 0)))], breathe(2, .6)))
clip('Cook_Stir', 60, keys([(0, dict(STAFF, hl=(.27, -.46, 1.0), al=(-.3, -1, 0, .9, 0, .4), ar=(.2, -.75, -.7, -.7, -.4, .4), hr_=(-.10, -.45, 1.16), hd=(16, -3, 0), sp=(6, 0, 0)))],
     lambda t: dict(hr_=(.085 * S(t, 2), -.04 * C(t, 2), .012 * S(t, 4)), sp=(1.5 * C(t, 2), 2 * S(t, 2), 0), ch=(0, 3 * S(t, 2, -.05), 0), hip=(.02 * S(t), 0, -.012), hd=(2 * S(t), 0, 2 * S(t)))))
BASK = (.1, -1, -.1, -1, -.1, .1)
def shake(t): w = max(0, sin(pi * min(1, max(0, (t - .30) / .34)))); return dict(hr_=(0, .05 * S(t, 9) * w, .02 * S(t, 9, .2) * w), sp=(1.2 * S(t, 9) * w, 0, 0))
clip('Cook_Fry', 90, keys([(0, dict(STAFF, hl=(.36, -.3, .92), al=PALM_L, hr_=(-.20, -.42, .98), ar=BASK, sp=(8, 0, 0), hd=(14, 0, 0))), (.14, dict(hr_=(-.20, -.42, .98))), (.28, dict(hr_=(-.20, -.42, 1.20), sp=(1, 0, 0), hd=(6, 0, 0))), (.66, dict(hr_=(-.20, -.42, 1.20), sp=(1, 0, 0), hd=(6, 0, 0))), (.82, dict(hr_=(-.20, -.42, .98), sp=(8, 0, 0), hd=(14, 0, 0)))], shake))
def chop(t): k = abs(S(t, 3)) if t < .66 else 0; return dict(hr_=(.05 * t / .66 if t < .66 else 0, 0, .085 * k), ch=(-1.6 * k, 0, 0))
clip('Cook_Prep', 75, keys([(0, dict(STAFF, hl=(.10, -.44, 1.03), al=(-.6, -.7, -.3, .2, -.2, 1), hr_=(-.16, -.44, 1.03), ar=(.25, -.95, -.1, -.6, 0, .7), hd=(17, 0, 0), sp=(7, 0, 0))), (.64, dict(hl=(.18, -.44, 1.03), hr_=(-.16, -.44, 1.03), hd=(17, 4, 0))), (.76, dict(hl=(.22, -.50, 1.05), hr_=(.04, -.48, 1.04), hd=(15, 14, 0), hip=(.03, 0, -.01), sp=(8, 6, 0))), (.92, dict(hl=(.10, -.44, 1.03), hr_=(-.16, -.44, 1.03), hip=(0, 0, 0), sp=(7, 0, 0)))], chop))
clip('Cook_Pour', 90, keys([(0, dict(STAFF, hl=(.14, -.42, 1.0), al=(-.15, -1, 0, 1, -.15, 0), hr_=(-.24, -.42, 1.02), ar=CUPD, hd=(12, 0, 0), sp=(5, 0, 0))), (.2, dict(hr_=(-.16, -.42, 1.28), ar=(.2, -1, 0, -1, -.2, .2), hd=(8, 0, 0))), (.32, dict(hr_=(-.10, -.42, 1.30), ar=(.9, -.6, -.5, -.3, -.4, .9), hd=(12, 4, 6))), (.62, dict(hr_=(-.10, -.42, 1.35), ar=(.8, -.6, -.75, -.3, -.4, .9), hd=(14, 4, 6))), (.76, dict(hr_=(-.20, -.42, 1.15), ar=CUPD, hd=(8, 0, 0))), (.9, dict(hr_=(-.24, -.42, 1.02), ar=CUPD))], breathe(2, .5)))
clip('Till_Take', 105, keys([(0, dict(STAFF, hl=(.33, -.35, .95), al=PALM_L, hr_=(-.20, -.44, 1.05), ar=(.2, -.9, -.4, -.3, -.3, .9), hd=(-2, 0, 0), sp=(5, 0, 0))), (.2, dict(hd=(6, 0, 5))), (.32, dict(hd=(-3, 0, 5))), (.44, dict(hd=(14, -8, 0), hr_=(-.20, -.44, 1.05))), (.80, dict(hd=(14, -8, 0), hr_=(-.20, -.44, 1.05))), (.94, dict(hd=(-2, 0, 0)))],
     add(breathe(2, .7), lambda t: dict(hr_=(.03 * S(t, 3), 0, -.045 * max(0, S(t, 9)))) if .46 < t < .8 else {'hr_': (0, 0, 0)})))
clip('Till_Hand', 36, keys([(0, dict(STAFF, hl=(.15, -.36, .96), hr_=(-.15, -.36, .96), al=FLAT_L, ar=FLAT_R, hd=(8, 0, 0), sp=(2, 0, 0))), (.38, dict(hl=(.15, -.50, 1.12), hr_=(-.15, -.50, 1.12), sp=(13, 0, 0), hd=(-6, 0, 0))), (.62, dict(hl=(.15, -.50, 1.12), hr_=(-.15, -.50, 1.12), sp=(13, 0, 0), hd=(2, 0, 6))), (.96, dict(hl=(.30, -.34, .92), hr_=(-.30, -.34, .92), sp=(2, 0, 0), hd=(0, 0, 0)))]), False)
clip('Waiter_Rest', 150, keys([(0, dict(hl=(.10, .30, .74), hr_=(-.10, .30, .70), el=(1, .3, 0), er=(-1, .3, 0), hip=(.03, 0, -.02), hr=(0, 0, -3), sp=(-2, 0, 2), hd=(0, 16, 0))), (.4, dict(hd=(0, 18, 0), hip=(.03, 0, -.02))), (.55, dict(hd=(0, -16, 0), hip=(-.03, 0, -.02), hr=(0, 0, 3))), (.9, dict(hd=(0, -14, 0)))], breathe(3)))
NOTE = dict(hl=(.13, -.40, 1.02), al=(-.6, -.8, .2, .2, .2, -1), hr_=(-.09, -.43, 1.17), ar=(.6, -.5, -.6, -.5, -.6, .5), el=(1, .4, -.6), er=(-1, .3, -.3))
clip('Waiter_Note', 96, keys([(0, dict(NOTE, hd=(18, 0, 0), sp=(5, 0, 0))), (.5, dict(hd=(18, 0, 0))), (.62, dict(hd=(3, 0, 5))), (.72, dict(hd=(9, 0, 5))), (.82, dict(hd=(3, 0, 5)))], lambda t: dict(hr_=(.03 * S(t, 7) + .02 * S(t, 1), 0, .018 * S(t, 8)) if t < .52 else (0, 0, 0))))
clip('Stand_Tray', 120, keys([(0, dict(tray(0, 0, 0), hip=(.03, 0, -.02), hr=(0, 0, -2), hd=(4, 10, 0))), (.5, dict(hip=(-.03, 0, -.02), hr=(0, 0, 2), hd=(-2, -10, 0)))], breathe(2, .3)))
clip('Stand_Bag', 120, keys([(0, dict(hl=(.17, BAG.y + .04, BAG.z), hr_=(-.17, BAG.y + .04, BAG.z), al=(-1, -.4, 0, 0, -1, 0), ar=(1, -.4, 0, 0, -1, 0), el=(1, .5, -.4), er=(-1, .5, -.4), hip=(.03, 0, -.02), hr=(0, 0, -2), hd=(0, 12, 0))), (.5, dict(hip=(-.03, 0, -.02), hr=(0, 0, 2), hd=(0, -12, 0)))], breathe(2, .3)))
clip('Waiter_Serve', 60, keys([(0, dict(hl=(.25, TRAY.y + .06, TRAY.z - .05), al=FLAT_L, hr_=(-.25, TRAY.y + .06, TRAY.z), ar=FLAT_R, el=(.6, .6, -1), er=(-.8, .4, -.8), sp=(3, 0, 0), hd=(8, 0, 0))), (.2, dict(hr_=(-.12, -.46, 1.10), ar=(.4, -.9, 0, -.6, 0, .8), hd=(12, 0, 0))), (.45, dict(hr_=(-.16, -.54, 1.0), ar=(.2, -1, -.1, -.6, 0, .8), sp=(16, 0, 0), hd=(4, -4, 0))), (.6, dict(hr_=(-.18, -.52, 1.0), sp=(16, 0, 0), hd=(-6, -4, 6))), (.8, dict(sp=(3, 0, 0), hd=(0, 0, 5)))]))

# ------------------------------------------------------------------ people of the street (step 12.9): the bike of tools/PropMaker/streetpeople.py in Unity metres / 0.8
walk('Walk_Leash', 20, waddle=4, arms=lambda t, u, x: dict(hl=(.36 + x, -.30 + .02 * S(t, 2), .82 + u), el=(1, .5, -.4)))
def ride(t):
    d = dict(hip=(0, .17, .30), hr=(8, 0, 2.5 * S(t)), sp=(8, 0, -1.5 * S(t)), ch=(4, 0, -1 * S(t)), hd=(-14, 5 * S(t, 1, .2), 0), hl=(.27, -.38, 1.17), hr_=(-.27, -.38, 1.17), al=(-.1, -1, 0, .2, 0, 1), ar=(.1, -1, 0, -.2, 0, 1), el=(1, .3, -.6), er=(-1, .3, -.6))
    for k, ph in (('l', 0), ('r', .5)): d['f' + k] = ((.17 if k == 'l' else -.17), .025 - .11 * C(t, 1, ph) + .08, .425 + .11 * S(t, 1, ph) + .13); d['p' + k] = 8 - 10 * C(t, 1, ph); d['y' + k] = 0
    d['kl'], d['kr'] = (.35, -1, .3), (-.35, -1, .3); return d
clip('Ride_Bike', 24, ride)
NECK = V((cos(math.radians(18)), 0, sin(math.radians(18))))     # the neck of a guitar goes up to the person's left
STRINGS = V((-.05, -.42, .82))
def strum(t): b = S(t, 4); return dict(hr_=(0, 0, .07 * b), hl=tuple(NECK * (.05 * S(t))), hip=(.035 * S(t), 0, -.012 * abs(S(t, 2))), hr=(0, 0, -3 * S(t)), hd=(3 * S(t, 4, .1), 0, 5 * S(t)), pr=-14 * max(0, S(t, 4)))
clip('Play_Strum', 60, keys([(0, dict(hl=tuple(STRINGS + NECK * .50 + V((0, -.02, -.02))), al=(-.5, -.75, .45, .6, -.6, .3), el=(1, .3, -.8), hr_=(-.08, -.52, .84), ar=(.75, -.55, -.35, -.3, -.8, .4), er=(-1, .5, .1), hd=(8, 14, 0))), (.5, dict(hd=(0, -6, 0))), (.8, dict(hd=(10, 14, 0)))], strum))
def squeeze(t): w = S(t); return dict(hl=(.05 * w, 0, .01 * w), hr_=(-.05 * w, 0, .01 * w), hip=(.04 * S(t, 1, .25), 0, -.012), hr=(0, 0, -4 * S(t, 1, .25)), sp=(0, 5 * S(t, 1, .25), 0), hd=(2 * S(t, 2), 0, 7 * S(t, 1, .2)), pl=-14 * max(0, S(t, 2)))
clip('Play_Squeeze', 60, keys([(0, dict(hl=(.30, -.42, .90), hr_=(-.30, -.42, .90), al=(-.35, -.9, 0, .9, -.35, 0), ar=(.35, -.9, 0, -.9, -.35, 0), el=(1, .4, -.2), er=(-1, .4, -.2), hd=(-6, 0, 0)))], squeeze))
clip('Stand_Clap', 48, keys([(0, dict(hl=(.13, -.44, 1.12), hr_=(-.13, -.44, 1.12), al=(-.25, -.7, .65, .9, -.3, .1), ar=(.25, -.7, .65, -.9, -.3, .1), el=(1, .4, -.5), er=(-1, .4, -.5), hd=(-6, 0, 0)))],
     lambda t: dict(hl=(.09 * C(t, 3) - .03, 0, 0), hr_=(-.09 * C(t, 3) + .03, 0, 0), hip=(.03 * S(t), 0, -.012), hr=(0, 0, -3 * S(t)), hd=(2 * S(t, 3), 0, 5 * S(t)))))
clip('Kick', 24, keys([(0, {'fr': BASE['fr'], 'pr': 0, 'hip': (0, 0, 0), 'sp': (0, 0, 0), 'hl': BASE['hl'], 'hr_': BASE['hr_']}), (.28, {'fr': (-.17, .24, .32), 'pr': 35, 'hip': (.06, .02, -.03), 'sp': (6, 0, 0), 'hl': (.52, -.26, .84), 'hr_': (-.50, .22, .78)}),
     (.46, {'fr': (-.10, -.36, .28), 'pr': -12, 'hip': (.06, -.04, -.02), 'sp': (-7, 0, 0), 'hl': (.52, .20, .84), 'hr_': (-.50, -.24, .84)}), (.8, {'fr': BASE['fr'], 'pr': 0, 'hip': (0, 0, 0), 'sp': (0, 0, 0), 'hl': BASE['hl'], 'hr_': BASE['hr_']})]), False)

# ------------------------------------------------------------------ how things sit in the hand: (bone, clip and moment to measure at, place from the hand or None for a fixed place, turning of the thing)
def R(p=0, y=0, r=0): return rot((p, y, r))
def along(d, side=(1, 0, 0)):   # a long thing whose own up (z) points along d
    d = V(d).normalized(); x = V(side); x = (x - d * x.dot(d)).normalized(); return Matrix((x, d.cross(x), d)).transposed()
U = 1 / SCALE     # props are in real metres
GRIPS = {
    'Fork': ('hand.r', 'Sit_Eat', .10, lambda h, d: (h + d * .05, along(d, (.8, -.3, 0)))),
    'Cup': ('hand.r', 'Sit_Drink', .18, lambda h, d: (h + V((.11, -.05, -.10)), R())),
    'Jug': ('hand.r', 'Cook_Pour', .0, lambda h, d: (h + V((.02, -.05, -.02)), R())),
    'Snack': ('hand.r', 'Stand_Eat', .0, lambda h, d: (h + V((.10, -.05, .0)), R(-10))),
    'SnackBoth': ('', None, 0, None),
    'Phone': ('hand.r', 'Queue_Phone', .0, lambda h, d: (h + V((.05, -.03, .10)), R(-38))),
    'PhoneUp': ('hand.r', 'Sit_Photo', .0, lambda h, d: (h + V((.13, -.04, .06)), R(0))),
    'Paper': ('hand.r', 'Sit_Read', .0, lambda h, d: (V((0, h.y - .05, h.z + .08)), R(-18))),
    'Spatula': ('hand.r', 'Cook_Flip', .0, lambda h, d: (h + d * .05, along((.25, -.9, -.4)))),
    'Ladle': ('hand.r', 'Cook_Stir', .0, lambda h, d: (h + V((.03, -.05, 0)), along((.1, -.35, -.95)))),
    'Knife': ('hand.r', 'Cook_Prep', .0, lambda h, d: (h + V((.02, -.05, 0)), along((.15, -1, -.12), (0, 0, 1)))),
    'Basket': ('hand.r', 'Cook_Fry', .4, lambda h, d: (h + V((.05, -.06, 0)), R())),
    'Umbrella': ('hand.r', 'Stand_Umbrella', .0, lambda h, d: (h + V((.03, -.05, 0)) - (R(0, 0, 6) @ V((0, 0, 1.02 * U))), R(0, 0, 6))),
    'Tray': ('', None, 0, (TRAY, R())), 'Bag': ('', None, 0, (BAG + V((0, 0, -.15)), R())),
    'Guitar': ('chest', 'Play_Strum', .0, lambda h, d: (STRINGS + V((-.05, .02, 0)), R(0, 0, -18))), 'Shamisen': ('chest', 'Play_Strum', .0, lambda h, d: (STRINGS + V((-.05, .02, 0)), R(0, 0, -18))),
    'Accordion': ('chest', 'Play_Squeeze', .25, lambda h, d: (V((0, -.44, .90)), R())),
    'Notepad': ('hand.l', 'Waiter_Note', .0, lambda h, d: (h + V((-.09, -.06, .05)), R(-52))),
    'Clipboard': ('hand.l', 'Inspect_Write', .0, lambda h, d: (h + V((-.17, -.06, .05)), R(-50))),
}
del GRIPS['SnackBoth']
HELD = {'Sit_Drink': (.18, .81), 'Walk_Food': (0, 1)}

def grip(name):
    bone, cl, t, f = GRIPS[name]
    if not bone: pos, r = f[0] * SCALE, f[1]; b = Matrix.Identity(3); o = V((0, 0, 0)); root = True
    else:
        p = solve(CLIPS[cl][1](t)); b, h = p[bone]; d = b.col[1]; at, r = f(h, d); pos = (b.transposed() @ (at - h)) * SCALE; root = False
    loc = b.transposed() @ r
    Cm = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))                 # Blender -> Unity for models: x -x, y = up, z = front
    D = Cm if root else Matrix(((-1, 0, 0), (0, 1, 0), (0, 0, 1)))   # and for the space inside a bone
    return bone, D @ pos, (D @ loc @ Cm.transposed()).to_quaternion()

# ------------------------------------------------------------------ writing
def local(p, last):
    """The bones' own turning (and the hips' move) for a solved pose, as Blender wants it."""
    out = {}
    for b in ORDER:
        r, h = p[b]; par = REST[b][3]
        if par: rl, pr = REST[par][0].transposed() @ REST[b][0], p[par][0].transposed() @ r; hl = REST[par][0].transposed() @ (REST[b][1] - REST[par][1]); ph = p[par][0].transposed() @ (h - p[par][1])
        else: rl, pr, hl, ph = REST[b][0], r, REST[b][1], h
        q = (rl.transposed() @ pr).to_quaternion()
        if b in last and last[b].dot(q) < 0: q.negate()
        last[b] = q; out[b] = q, rl.transposed() @ (ph - hl)
    return out
def at(name, i):
    N, f, loop, _ = CLIPS[name]; return solve(f((i % N if loop else i) / N))
def bake(names):
    ad = ARM.animation_data_create(); out = {}; bpy.context.scene.render.fps = FPS
    for b in ARM.pose.bones: b.rotation_mode = 'QUATERNION'
    for n in names:
        N = CLIPS[n][0]; act = bpy.data.actions.new(n); act.use_fake_user = True; ad.action = act; last = {}; fr = [local(at(n, i), last) for i in range(N + 1)]
        for b in ORDER:
            for path, k, size in (('rotation_quaternion', 0, 4),) + ((('location', 1, 3),) if b == 'hips' else ()):
                for a in range(size):
                    fc = act.fcurve_ensure_for_datablock(ARM, 'pose.bones["%s"].%s' % (b, path), index=a); fc.keyframe_points.add(N + 1)
                    fc.keyframe_points.foreach_set('co', [x for i in range(N + 1) for x in (i, fr[i][b][k][a])]); fc.keyframe_points.foreach_set('interpolation', [1] * (N + 1)); fc.update()
        out[n] = act
    return out
def table():
    f = lambda x: ('%.4f' % x).rstrip('0').rstrip('.').replace('-0', '-0') + 'f'; L = []
    w = L.append
    w('using System.Collections.Generic;'); w('using UnityEngine;'); w(''); w('namespace Cafe.Unity'); w('{')
    w('    /// <summary>Written by tools/CharacterMaker/moves.py together with Cafe_Moves.fbx: do not edit by hand. step 9.1.</summary>')
    w('    public static class MoveTable'); w('    {'); w('        public const string File = "Art/Own/Moves/Cafe_Moves";'); w('')
    w('        /// <summary>How a thing sits in the hand: metres and Unity axes, from the bone ("" = from the character itself).</summary>')
    w('        public struct Grip { public string Bone; public Vector3 Pos; public Quaternion Rot; public Grip(string b, Vector3 p, Quaternion r) { Bone = b; Pos = p; Rot = r; } }'); w('')
    w('        /// <summary>Metres per second the feet of a grown-up cover when the clip plays at speed 1.</summary>')
    w('        public static readonly Dictionary<string, float> WalkSpeed = new Dictionary<string, float>'); w('        {')
    for k, v in WALK.items(): w('            { "%s", %s },' % (k, f(v)))
    w('        };'); w(''); w('        public static readonly Dictionary<string, Grip> Grips = new Dictionary<string, Grip>'); w('        {')
    for k in GRIPS: b, p, q = grip(k); w('            { "%s", new Grip("%s", new Vector3(%s, %s, %s), new Quaternion(%s, %s, %s, %s)) },' % (k, b, f(p.x), f(p.y), f(p.z), f(q.x), f(q.y), f(q.z), f(q.w)))
    w('        };'); w(''); w('        /// <summary>From..to part (0..1) of a clip during which the thing is in the hand. Not listed = the whole clip.</summary>')
    w('        public static readonly Dictionary<string, Vector2> Held = new Dictionary<string, Vector2>'); w('        {')
    for k, (a, b) in HELD.items(): w('            { "%s", new Vector2(%s, %s) },' % (k, f(a), f(b)))
    w('        };'); w('    }'); w('}')
    open(os.path.join(GAME, 'Scripts', 'Unity', 'Views', 'MoveTable.cs'), 'w').write('\n'.join(L) + '\n')
def export():
    acts = bake(list(CLIPS)); ARM.animation_data.action = acts['Stand_A']
    # a tiny skinned triangle: with it the file has the same shape as the KayKit clip files, so Unity gives the bones the same path
    me = bpy.data.meshes.new('Moves'); me.from_pydata([(0, 0, 0), (.01, 0, 0), (0, .01, 0)], [], [(0, 1, 2)]); o = bpy.data.objects.new('Moves', me); bpy.context.scene.collection.objects.link(o)
    for b in ARM.data.bones: o.vertex_groups.new(name=b.name)
    o.vertex_groups['root'].add([0, 1, 2], 1, 'REPLACE'); o.parent = ARM; o.matrix_parent_inverse = ARM.matrix_world.inverted(); o.modifiers.new('a', 'ARMATURE').object = ARM
    for x in bpy.data.objects: x.select_set(x in (ARM, o))
    d = os.path.join(GAME, 'Resources', 'Art', 'Own', 'Moves'); os.makedirs(d, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(d, 'Cafe_Moves.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, use_armature_deform_only=False, path_mode='STRIP', apply_scale_options='FBX_SCALE_UNITS',
                             bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=.3)
    table(); print('OUT', len(acts), 'clips;', {k: round(v, 2) for k, v in WALK.items()})

# ------------------------------------------------------------------ checking pictures
def sheet(path, names, who='Guest_Curly', cols=6, yaw=int(os.environ.get('SHEET_YAW', 35))):
    global ARM
    import math as m
    objs = chars.import_fbx(os.path.join(GAME, 'Resources', 'Art', 'People', who + '.fbx')); body = [o for o in objs if o.type == 'MESH'][0]; arm2 = [o for o in objs if o.type == 'ARMATURE'][0]; loose(arm2)
    COL = dict(Skin=0xD9A47C, Hair=0x5A3222, Top=0x5B84C9, Bottom=0x3B4A6B, Shoes=0xFFFFFF, Hat=0xE2574C, Apron=0xFFF3DC, Accent=0xFFD25E, Eyes=0x222222, Cheek=0xF0968C)
    for s in body.material_slots:
        c = COL.get(s.material.name.split('.')[0], 0xAAAAAA); s.material = chars.mat(s.material.name, chars.hexc(c))
    sc = bpy.context.scene; W, RS = 1.75, 3.0
    wood, met = chars.mat('wood', (201, 138, 82)), chars.mat('met', (240, 240, 250)); gone = [o for o in bpy.data.objects if o.type == 'MESH' and o is not body]
    def cube(c, s, mm): bpy.ops.mesh.primitive_cube_add(size=1, location=c); o = bpy.context.object; o.scale = s; o.data.materials.append(mm); return o
    Ry = Matrix.Rotation(m.radians(yaw), 4, 'Z')
    for r, n in enumerate(names):
        N, f, loop, _ = CLIPS[n]
        for c in range(cols):
            i = round(N * c / (cols if loop else cols - 1))
            for bn, (q, loc) in local(at(n, i), {}).items(): pb = arm2.pose.bones[bn]; pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = q; pb.location = loc
            bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(body.evaluated_get(dg)); at_ = Matrix.Translation((c * W, r * RS * W, 0))
            o = bpy.data.objects.new('p', me); sc.collection.objects.link(o); o.matrix_world = at_ @ Ry @ body.matrix_world
            add = []
            if n.startswith('Sit'): add += [cube((0, .10, .25), (.6, .56, .5), wood), cube((0, -.72, .97), (.9, .55, .06), wood)]
            if n.startswith(('Cook', 'Till')): add += [cube((0, -.68, .45), (1.1, .5, .9), wood)]
            for q in add: bpy.context.view_layer.update(); q.matrix_world = at_ @ Ry @ q.matrix_world
            use = {'Sit_Eat': ['Fork'], 'Sit_Drink': ['Cup'], 'Queue_Phone': ['Phone'], 'Sit_Photo': ['PhoneUp'], 'Cook_Flip': ['Spatula'], 'Cook_Stir': ['Ladle'], 'Cook_Fry': ['Basket'], 'Walk_Tray': ['Tray'], 'Waiter_Serve': ['Tray'], 'Walk_Bag': ['Bag'], 'Walk_Umbrella': ['Umbrella'], 'Stand_Umbrella': ['Umbrella'], 'Walk_Food': ['Snack'], 'Stand_Eat': ['Snack'], 'Sit_Read': ['Paper'], 'Waiter_Note': ['Notepad'], 'Inspect_Write': ['Clipboard'], 'Cook_Prep': ['Knife'], 'Cook_Pour': ['Jug'], 'Sit_EatHands': ['Snack']}.get(n, [])
            SIZE = dict(Jug=(.1, .1, .16, 0), Fork=(.03, .015, .18, .09), Cup=(.09, .09, .14, .07), Snack=(.2, .1, .08, .03), Phone=(.1, .02, .18, 0), PhoneUp=(.1, .02, .18, 0), Paper=(.5, .01, .34, .1), Spatula=(.08, .02, .3, .13), Ladle=(.05, .05, .32, .14), Knife=(.05, .01, .24, .1), Basket=(.2, .2, .1, -.1), Umbrella=(.05, .05, 1.1, 1.5), Tray=(.4, .3, .03, 0), Bag=(.22, .16, .24, .12), Notepad=(.12, .01, .16, .05), Clipboard=(.24, .02, .32, .1))
            p = solve(f((i % N if loop else i) / N))
            for u in use:
                bone, cl, t0, g = GRIPS[u]
                if bone: q = solve(CLIPS[cl][1](t0)); b, h = q[bone]; pos, rr = g(h, b.col[1]); lp, lr = b.transposed() @ (pos - h), b.transposed() @ rr; b2, h2 = p[bone]; mw = Matrix.Translation(h2 + b2 @ lp) @ (b2 @ lr).to_4x4()
                else: mw = Matrix.Translation(g[0]) @ g[1].to_4x4()
                z = SIZE[u]; k = cube((0, 0, 0), (1, 1, 1), met); k.matrix_world = at_ @ Ry @ mw @ Matrix.Translation((0, 0, z[3] * U)) @ Matrix.Diagonal((z[0] * U, z[1] * U, z[2] * U, 1))
    for o in [body] + gone: bpy.data.objects.remove(o)
    g = cube(((cols - 1) * W / 2, len(names) * RS * W / 2, -.05), (cols * W + 30, len(names) * RS * W + 30, .1), chars.mat('floor', (236, 208, 170)))
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; R0 = len(names)
    e = m.radians(28); mid = V(((cols - 1) * W / 2, (R0 - 1) * RS * W / 2, .95)); fwd = V((0, cos(e), -sin(e))); cam.location = mid - fwd * 60; cam.rotation_euler = fwd.to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_end = 300
    Hh = (R0 - 1) * RS * W * sin(e) + 2.6; Ww = cols * W + .2; cam.data.ortho_scale = max(Ww, Hh)
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 3; sun.rotation_euler = (.7, .3, .3); sc.collection.objects.link(sun)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.7, .75, .85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .7
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 4; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 2; sc.render.resolution_x = 1200; sc.render.resolution_y = int(1200 * Hh / Ww); sc.view_settings.view_transform = 'Standard'; sc.render.filepath = os.path.abspath(path); bpy.ops.render.render(write_still=True)

if __name__ == '__main__':
    a = sys.argv[1:]; setup()
    if a and a[0] == '--sheet': sheet(a[1], a[2:] or list(CLIPS))
    elif a and a[0] == '--export': export()
    else: print(__doc__)
