"""The café pet (step 8.8): a cat and a dog in loose parts that PetView turns in code, their basket and bowl.

Every part's origin is its joint. Joints in Unity metres, the pet stands on the floor and looks to +z:
  body (hip)      cat (0, .23, -.13)   dog (0, .27, -.14)     child of the pet
  head            cat (0, .10, .31)    dog (0, .12, .33)      child of the body, like all below
  tail            cat (0, .05, -.10)   dog (0, .07, -.11)
  front legs      cat (+-.075, -.05, .24)  dog (+-.085, -.06, .26)
  back legs       cat (+-.080, -.05, .00)  dog (+-.090, -.06, .00)
Legs reach the floor when the body is level.
Good poses (radians): sit = body front up .45 and hip .115 lower, head back level, front legs upright,
back legs flat forward; sleep = hip .135 lower, front legs flat forward, back legs flat backward, tail turned to the side along the body. Only the fur is tinted. python3 pets.py --sheet out.png shows them put together."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

FOLDER, SCALE, LIMIT = 'Pets', 1.0, 2500
FUR = 0xF4EFE6      # near white: the game multiplies the pet's colour
LIGHT, EYE, NOSE, CHEEK, COLLAR = 0xFFF6E6, 0x2F2A33, 0xE8808A, 0xF7A6A0, 0xE2574C

JOINTS = {   # body, head, tail, front leg, back leg (Unity x, y, z)
    'cat': ((0, .23, -.13), (0, .10, .31), (0, .05, -.10), (.075, -.05, .24), (.080, -.05, 0)),
    'dog': ((0, .27, -.14), (0, .12, .33), (0, .07, -.11), (.085, -.06, .26), (.090, -.06, 0)),
}


def fur(f, *a, **k): return f(*a, FUR, tint=True, **k)


def body(r, length, collar):
    p = P()
    n, m = 9, 7
    prof = [(0, -r)] + [(r * math.cos(a), -r * .75 + r * .75 * math.sin(a)) for a in [math.pi * (-.5 + .5 * i / m) for i in range(1, m)]]
    prof += [(r, 0), (r * .97, length * .5), (r * .9, length)] + [(r * .9 * math.cos(a), length + r * .7 * math.sin(a)) for a in [math.pi * .5 * i / m for i in range(1, m)]] + [(0, length + r * .7)]
    fur(p.lathe, 0, 0, .01, prof, rot=(math.pi / 2, 0, 0), sc=(1, .95, 1), n=22)
    p.ball(0, -length * .62, -r * .28, r * .8, LIGHT, sc=(.8, 1.25, .95))
    p.ring(0, -length - r * .22, r * .42, r * .78, .02, collar, rot=(math.radians(62), 0, 0), n=22)
    p.ball(0, -length - r * .98, r * .02, .024, BRASS)
    return p


def face(p, y, z, dx, er, cheek):
    for s in (-1, 1):
        p.ball(s * dx, y, z, er, EYE, sc=(.8, .5, 1.2), n=12)
        p.ball(s * (dx - er * .25), y - er * .42, z + er * .5, er * .28, WHITE, n=8)
        p.ball(s * cheek[0], cheek[1], cheek[2], .022, CHEEK, sc=(1.2, .5, .8), n=10)


def cat_body(): return body(.135, .24, COLLAR)
def dog_body(): return body(.150, .26, TEAL)


def cat_head():
    p = P()
    fur(p.ball, 0, -.05, .085, .165, sc=(1.08, .93, .93), n=24)
    for s in (-1, 1):
        fur(p.cyl, s * .095, -.035, .175, .066, .125, r2=.012, n=14, sc=(1, .6, 1), rot=(math.radians(4), s * math.radians(17), 0), bev=.008)
        p.cyl(s * .096, -.063, .182, .042, .088, CHEEK, r2=.006, n=12, sc=(1, .5, 1), rot=(math.radians(4), s * math.radians(17), 0), bev=0)
    for s in (-1, 1): p.ball(s * .032, -.188, .038, .045, LIGHT, sc=(1, .7, .8), n=14)
    p.ball(0, -.222, .064, .015, NOSE, sc=(1.25, .7, .85), n=10)
    face(p, -.188, .103, .075, .026, (.122, -.165, .052))
    return p


def dog_head():
    p = P()
    fur(p.ball, 0, -.05, .09, .170, sc=(1.02, .95, .98), n=24)
    p.ball(0, -.185, .050, .078, LIGHT, sc=(1.05, 1.05, .78), n=18)
    p.ball(0, -.262, .082, .028, EYE, sc=(1.2, .8, .85), n=12)
    for s in (-1, 1):
        fur(p.ball, s * .165, -.025, .075, .092, sc=(.42, .72, 1.25), rot=(0, s * math.radians(-14), 0), n=16)
    p.ball(0, -.188, .150, .05, LIGHT, sc=(.55, .55, 1.3), n=12)
    face(p, -.196, .118, .072, .025, (.118, -.170, .062))
    return p


def cat_tail():
    p = P()
    pts = [(0, .30 * t, .02 + .30 * t * t) for t in [i / 10 for i in range(11)]]
    fur(lambda c, **k: p.tube(pts, .034, c, m=12, r2=.030, **k))
    p.ball(0, .30, .32, .036, LIGHT, n=12)
    return p


def dog_tail():
    p = P()
    pts = [(0, .16 * t, .20 * t * (.5 + .5 * t)) for t in [i / 8 for i in range(9)]]
    fur(lambda c, **k: p.tube(pts, .042, c, m=12, r2=.026, **k))
    p.ball(0, .16, .20, .030, LIGHT, n=12)
    return p


def leg(h, r):
    p = P()
    fur(p.cyl, 0, 0, -h + .03, r, h - .01, r2=r * 1.15, n=14, bev=.01)
    p.ball(0, -.012, -h + r * .72, r * 1.18, LIGHT, sc=(1, 1.2, .61), n=14)
    return p


def cat_leg(): return leg(.18, .040)
def dog_leg(): return leg(.21, .046)


def basket():
    p = P()
    p.cyl(0, 0, 0, .36, .06, WOOD, n=28, bev=.02)
    for i, (R, z) in enumerate(((.36, .07), (.375, .125), (.385, .18))):
        if i == 2: p.ring(0, 0, z, R, .036, WOOD3, n=28, m=8)
        else: p.ring(0, 0, z, R, .036, WOOD if i else BROWN, n=28, m=8)
    fur(p.lathe, 0, 0, .05, [(0, 0), (.31, 0), (.335, .05), (.29, .09), (.12, .07), (0, .065)], n=28)
    return p


def bowl():
    p = P()
    p.lathe(0, 0, 0, [(0, 0), (.115, 0), (.125, .012), (.10, .065), (.085, .065), (.075, .03), (0, .03)], TEAL, n=22)
    p.scatter(3, 14, .062, .035, lambda x, y, rnd, i: p.ball(x, y, .04 + rnd.uniform(0, .012), .017, BROWN, n=8))
    return p


MODELS = {f.__name__: f for f in (cat_body, cat_head, cat_tail, cat_leg, dog_body, dog_head, dog_tail, dog_leg, basket, bowl)}


# ---- pictures of a whole pet
def whole(kind, colour, at=(0, 0), pose='stand', rz=0.0):
    """Puts the parts together the way PetView does and returns the objects."""
    global FUR
    keep, FUR = FUR, colour
    b, h, t, fl, bl = JOINTS[kind]
    v = lambda u: Vector((-u[0], -u[2], u[1]))      # Unity to Blender
    pitch, headp, legf, legb, drop = {'stand': (0, 0, 0, 0, 0), 'walk': (0, 0, .5, -.5, 0), 'sit': (-.45, .4, -.45, .95, -.115), 'sleep': (0, .25, 1.45, -1.45, -.135)}[pose]
    root = Matrix.Translation((at[0], at[1], 0)) @ Matrix.Rotation(rz, 4, 'Z')
    bm = root @ Matrix.Translation(v(b) + Vector((0, 0, drop))) @ Matrix.Rotation(pitch, 4, 'X')
    parts = [('_body', Matrix()), ('_head', Matrix.Translation(v(h)) @ Matrix.Rotation(headp, 4, 'X')), ('_tail', Matrix.Translation(v(t)) @ (Matrix.Rotation(1.1, 4, 'Z') @ Matrix.Rotation(-.9, 4, 'X') if pose == 'sleep' else Matrix()))]
    for i, (j, a) in enumerate(((fl, legf), (fl, -legf if pose == 'walk' else legf), (bl, legb), (bl, -legb if pose == 'walk' else legb))):
        parts.append(('_leg', Matrix.Translation(v(((-1) ** i * j[0], j[1], j[2]))) @ Matrix.Rotation(-a, 4, 'X')))
    out = []
    for name, m in parts:
        o = MODELS[kind + name]().finish(kind + name)
        o.data.transform(bm @ m)
        out.append(o)
    FUR = keep
    return out


def joined(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    return bpy.context.view_layer.objects.active


if __name__ == '__main__':
    clear()
    if '--sheet' in sys.argv:
        rows = [('cat', (0xF0A04B, 0x5E5A66, 0xF4EFE6, 0xB98A62)), ('dog', (0xB9794A, 0xF2D3A0, 0x5E5A66, 0xF4EFE6))]
        objs = []
        for r, (k, cs) in enumerate(rows):
            for i, (c, pose) in enumerate(zip(cs, ('stand', 'walk', 'sit', 'sleep'))): objs += whole(k, c, (i * .95, -r * 1.0), pose, .5)
        b = basket().finish('b'); b.location = (3.9, 0, 0); q = bowl().finish('q'); q.location = (3.9, -1, 0); objs += [b, q]
        g = bpy.data.meshes.new('g'); g.from_pydata([(-9, -9, -.002), (13, -9, -.002), (13, 9, -.002), (-9, 9, -.002)], [], [(0, 1, 2, 3)])
        go = bpy.data.objects.new('g', g); bpy.context.scene.collection.objects.link(go)
        m = bpy.data.materials.new('g'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.75, .62, .45, 1); g.materials.append(m)
        studio((1700, 900), (-.4, -1.4, 0), (4.3, .4, .5), transparent=False, samples=16, pitch=62, yaw=8)
        shoot(os.path.abspath(sys.argv[sys.argv.index('--sheet') + 1]))
    if '--icons' in sys.argv:
        for k, name, c in (('cat', 'ginger', 0xF0A04B), ('cat', 'smoke', 0x5E5A66), ('cat', 'snow', 0xF4EFE6), ('cat', 'cocoa', 0xB98A62),      # as in PetBook
                           ('dog', 'chestnut', 0xB9794A), ('dog', 'honey', 0xF2D3A0), ('dog', 'smoke', 0x5E5A66), ('dog', 'snow', 0xF4EFE6)):
            clear()
            icon(joined(whole(k, c, pose='sit')), os.path.join(HERE, '..', '..', 'Assets', '_Game', 'Resources', 'UI', 'Pics', 'pet_' + k + '_' + name + '.png'), 256, pitch=74, yaw=26)
