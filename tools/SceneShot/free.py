"""Where on the ground is there room? python3 free.py x0 z0 x1 z1 radius scene.json [more.json ...]
Lists round spots of that radius (metres) inside the box that are free in EVERY scene given: nothing between ankle and head height stands there.
Things that move (people, cars, bikes, boats) do not count. Best spots first."""
import bpy, json, sys, os, math
import numpy as np
from mathutils import Matrix, Vector
X0, Z0, X1, Z1, R = map(float, sys.argv[1:6]); STEP = .2; PAD = R + .5
H = os.path.dirname(os.path.abspath(__file__)); src = open(os.path.join(H, 'draw.py')).read(); RES = os.path.join(H, '..', '..', 'Assets', '_Game', 'Resources')
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; col = sc.collection
def sw(v): return Vector((v[0], v[2], v[1]))
exec(src[src.index('def load('):src.index('def put(')])
W, D = int((X1 - X0 + 2 * PAD) / STEP) + 1, int((Z1 - Z0 + 2 * PAD) / STEP) + 1; full = np.zeros((W, D), bool)
for f in sys.argv[6:]:
    for it in json.load(open(f))['items']:
        m = it.get('model')
        if not m or 'bones' in it or any(s in m for s in ('car_', 'road_', 'boat_', 'delivery_', 'Pets/')): continue
        mw = world(it['m'])
        for me in [prim(m[1:])] if m.startswith('*') else [x for x, _ in model(m)]:
            V = np.array([mw @ v.co for v in me.vertices])
            if len(V) == 0 or V[:, 2].max() < .2 or V[:, 0].max() < X0 - PAD or V[:, 0].min() > X1 + PAD or V[:, 1].max() < Z0 - PAD or V[:, 1].min() > Z1 + PAD: continue
            for p in me.polygons:
                q = V[list(p.vertices)]
                if q[:, 2].max() < .2 or q[:, 2].min() > 1.9: continue
                a = np.floor((q[:, :2].min(0) - (X0 - PAD, Z0 - PAD)) / STEP).astype(int); b = np.floor((q[:, :2].max(0) - (X0 - PAD, Z0 - PAD)) / STEP).astype(int)
                full[max(0, a[0]):max(0, b[0] + 1), max(0, a[1]):max(0, b[1] + 1)] = True
taken = np.argwhere(full) * STEP + (X0 - PAD, Z0 - PAD); found = []
for x in np.arange(X0, X1 + .01, .4):
    for z in np.arange(Z0, Z1 + .01, .4):
        r = np.sqrt(((taken - (x, z)) ** 2).sum(1)).min() if len(taken) else 99
        if r >= R: found.append((r, x, z))
found.sort(reverse=True); out = []
for r, x, z in found:
    if all(math.hypot(x - a, z - b) > R for _, a, b in out): out.append((r, x, z))
print(f'{len(out)} spots:', '  '.join(f'({x:.1f}, {z:.1f}) r {r:.1f}' for r, x, z in sorted(out[:14], key=lambda s: s[1])))
