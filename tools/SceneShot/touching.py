"""Finds bodies that go through things: python3 touching.py frame.json [frame.json ...] [--deep 0.03] [--all]
For every person in their real pose: how deep the body is inside furniture, machines, walls and other people. One line per pair, deepest first.
Normal: hands on a table, food at the mouth, feet a centimetre into the floor. --all also lists the hands."""
import bpy, json, sys, os
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
a = sys.argv[1:]; ALL = '--all' in a; DEEP = float(a[a.index('--deep') + 1]) if '--deep' in a else .03
files = [f for f in a if f.endswith('.json')]
H = os.path.dirname(os.path.abspath(__file__)); src = open(os.path.join(H, 'draw.py')).read(); RES = os.path.join(H, '..', '..', 'Assets', '_Game', 'Resources')
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; col = sc.collection
def sw(v): return Vector((v[0], v[2], v[1]))
exec(src[src.index('def load('):src.index('def put(')])
SKIP = ('Food/', 'Dishes/', 'Handheld', 'Props/', 'Street', 'Plane', 'Quad')
WAY = [Vector(v).normalized() for v in ((.12, .46, .88), (-.71, .23, .66), (.33, -.81, .48))]
def islands(me):   # a model is many closed pieces stuck together: count each one apart
    par = list(range(len(me.vertices)))
    def f(x):
        while par[x] != x: par[x] = par[par[x]]; x = par[x]
        return x
    first = {}
    for v in me.vertices:
        k = tuple(round(c, 4) for c in v.co); par[f(v.index)] = f(first.setdefault(k, v.index))
    for p in me.polygons:
        for q in p.vertices[1:]: par[f(q)] = f(p.vertices[0])
    out = {}
    for p in me.polygons: out.setdefault(f(p.vertices[0]), []).append(tuple(p.vertices))
    return list(out.values())
parts_of = {}
def pieces(key, mes):
    if key not in parts_of: parts_of[key] = [(me, islands(me)) for me in mes]
    return parts_of[key]
def inside(t, p):
    def odd(d):
        c = 0; o = p.copy()
        for _ in range(30):
            h = t.ray_cast(o, d)
            if h[0] is None: break
            c += 1; o = h[0] + d * 1e-4
        return c % 2 == 1
    return all(odd(d) for d in WAY)
seen = {}
for file in files:
    D = json.load(open(file)); bodies, things = [], []
    for it in D['items']:
        if 'verts' in it or not it.get('model'): continue
        if 'bones' in it:
            names, back, ps = person(it['model']); vs, fs, bone = [], [], []
            for base, _, v, w in ps:
                me = base.copy(); pose(it, me, v, w, names, back); n = len(vs); vs += [x.co.copy() for x in me.vertices]; fs += [tuple(n + q for q in p.vertices) for p in me.polygons]; bone += [names[k] for k in w.argmax(1)]
            V = np.array(vs); bodies.append((it, vs, bone, BVHTree.FromPolygons(vs, fs), V.min(0), V.max(0)))
        elif not any(s in it['model'] for s in SKIP):
            mw = world(it['m']); mes = [prim(it['model'][1:])] if it['model'].startswith('*') else [m for m, _ in model(it['model'])]
            things.append((it, mw, pieces(it['model'], mes)))
    built = {}
    for n, (it, vs, bone, tree, lo, hi) in enumerate(bodies):
        def report(what, t, bmin, bmax):
            if any(lo[c] > bmax[c] or hi[c] < bmin[c] for c in range(3)): return
            for v, b in zip(vs, bone):
                if not ALL and b.startswith(('hand', 'wrist')): continue
                if any(v[c] < bmin[c] or v[c] > bmax[c] for c in range(3)): continue
                near = t.find_nearest(v)
                if near[0] is None or near[3] < DEEP or not inside(t, v): continue
                k = (it.get('clip'), b.split('.')[0], what)
                if near[3] > seen.get(k, (0,))[0]: seen[k] = (near[3], os.path.basename(file), tuple(round(c, 2) for c in (v.x, v.z, v.y)))
        for i, (o, mw, ps) in enumerate(things):
            p = mw.translation
            if (p.xy - Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2))).length > 6: continue
            if i not in built:
                built[i] = []
                for me, isl in ps:
                    W = [mw @ v.co for v in me.vertices]
                    for fs in isl:
                        ids = sorted({q for f in fs for q in f}); m = {q: k for k, q in enumerate(ids)}; P = [W[q] for q in ids]; A = np.array(P)
                        built[i].append((BVHTree.FromPolygons(P, [tuple(m[q] for q in f) for f in fs]), A.min(0), A.max(0)))
            for t, b0, b1 in built[i]: report(o['model'].split('/')[-1] + ' ' + o['name'].split('/')[-1], t, b0, b1)
        for o, ovs, _, ot, olo, ohi in bodies[n + 1:]: report('PERSON ' + str(o.get('clip')), ot, olo, ohi)
print('==', len(files), 'moments')
for k, v in sorted(seen.items(), key=lambda x: -x[1][0]): print('%4.1f cm  %-15s %-9s in %-34s %s at %s' % (v[0] * 100, k[0], k[1], k[2], v[1], v[2]))
