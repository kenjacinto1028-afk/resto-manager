"""PropMaker kit: builds one toy-style model from simple shapes and exports it for Unity (Blender Python, `pip install bpy pillow`).

Rules for every model (see README.md):
- Units are metres, origin on the floor in the middle, front = -Y in Blender (= +z in Unity). Blender +x is Unity -x.
- One palette picture colours everything (`Art/Own/palette.png`); a colour is just a 0xRRGGBB number. No textures, no materials per model.
- Four material slots only: `Own` (normal), `Tint` (the part the player's colour choice paints: build it light/white-ish),
  `Glow` (lamps, fire, screens: shines a little at night), `Window` (house windows: warm light after dark, dark again after midnight).
"""
import bpy, bmesh, math, random, os
from mathutils import Vector, Matrix, Euler

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, '..', '..', 'Assets', '_Game', 'Resources', 'Art', 'Own')
PALETTE = os.path.join(ART, 'palette.png')
CELLS, PX = 256, 4      # 256 x 256 colours (every RGB565 colour), 4 x 4 pixels each: exact after Unity's texture compression

# the shared colours
STEEL, STEEL2, DARK, CREAM = 0xC9D1D8, 0x9AA5B0, 0x3B3F4A, 0xFFF3DC
WOOD, WOOD2, WOOD3, RED, TEAL, BRASS = 0xC98A52, 0x8E5A35, 0xE0B27A, 0xE2574C, 0x3FA796, 0xE0AE4A
WHITE, PLATE, GREEN, LEAF, YELLOW, ORANGE = 0xFFFFFF, 0xFFFDF6, 0x74B84C, 0x5BA552, 0xFFD25E, 0xF08A3C
BROWN, CHOC, BUN, CRUST, CHEESE, RICE = 0x7A4229, 0x5A3222, 0xE9A857, 0xD98F45, 0xFFC63D, 0xFFFAEE
BRICK, STONE = 0xB9553F, 0x8C8F98


def cell(c):
    """Which palette cell a 0xRRGGBB colour uses."""
    i = ((c >> 19) & 31) << 11 | ((c >> 10) & 63) << 5 | ((c >> 3) & 31)
    return i % CELLS, i // CELLS


def write_palette():
    from PIL import Image
    im = Image.new('RGB', (CELLS, CELLS))
    px = im.load()
    for i in range(65536):
        r, g, b = i >> 11, (i >> 5) & 63, i & 31
        px[i % CELLS, CELLS - 1 - i // CELLS] = (r << 3 | r >> 2, g << 2 | g >> 4, b << 3 | b >> 2)
    os.makedirs(ART, exist_ok=True)
    im.resize((CELLS * PX, CELLS * PX), Image.NEAREST).save(PALETTE, optimize=True)


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mats.clear()


_mats = {}
SLOTS = ('Own', 'Tint', 'Glow', 'Window')   # Window (step 12.1): glass that is lit from inside after dark


def _mat(slot):
    m = _mats.get(slot)
    if m:
        return m
    m = bpy.data.materials.new(slot)
    m.use_nodes = True
    n = m.node_tree
    pr = n.nodes['Principled BSDF']
    q = n.nodes.new('ShaderNodeTexImage')
    q.image = bpy.data.images.load(PALETTE, check_existing=True)
    q.interpolation = 'Closest'
    n.links.new(q.outputs[0], pr.inputs['Base Color'])
    pr.inputs['Roughness'].default_value = .55
    if slot == 'Glow':
        n.links.new(q.outputs[0], pr.inputs['Emission Color'])
        pr.inputs['Emission Strength'].default_value = .8
    _mats[slot] = m
    return m


def _segs(r, n):
    """Round things get fewer sides when they are small. n = sides asked for, or None for automatic."""
    if n:
        return n
    return 10 if r < .04 else 14 if r < .1 else 18 if r < .2 else 24 if r < .45 else 32


class P:
    """A model being built. Every shape takes (x, y, z) with z = its BOTTOM, then sizes, then the colour.
    Extra keywords on every shape: rot=(rx, ry, rz) in radians, tint=True (painted by the player's colour), glow=True."""

    def __init__(self):
        self.parts = []

    # ---- plumbing
    def _add(self, verts, faces, loc, rot, c, tint, glow, bev=0, seg=2, smooth=True, scale=(1, 1, 1), tris=None):
        me = bpy.data.meshes.new('p')
        me.from_pydata(verts, [], faces)
        me.update()
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me)
        bm.free()
        o = bpy.data.objects.new('p', me)
        bpy.context.scene.collection.objects.link(o)
        o.location, o.rotation_euler, o.scale = loc, rot, scale
        for f in me.polygons:
            f.use_smooth = smooth
        if bev:
            b = o.modifiers.new('b', 'BEVEL')
            b.width, b.segments, b.limit_method, b.angle_limit = bev, seg, 'ANGLE', .6
            w = o.modifiers.new('w', 'WEIGHTED_NORMAL')
            w.keep_sharp = False
        o['c'], o['slot'] = c, 1 if tint else 2 if glow else 0
        self.parts.append(o)
        return o

    # ---- shapes
    def box(self, x, y, z, sx, sy, sz, c, bev=.03, rot=(0, 0, 0), seg=2, tint=False, glow=False):
        a, b, h = sx / 2, sy / 2, sz / 2
        v = [(i * a, j * b, k * h) for k in (-1, 1) for j in (-1, 1) for i in (-1, 1)]
        f = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]
        return self._add(v, f, (x, y, z + h), rot, c, tint, glow, min(bev, min(sx, sy, sz) * .45), seg, smooth=bev > 0)

    def cyl(self, x, y, z, r, h, c, r2=None, bev=.02, rot=(0, 0, 0), n=None, seg=1, sc=(1, 1, 1), tint=False, glow=False):
        """A cylinder or cone (r2 = top radius). Rotation turns it around its own middle."""
        r2 = r if r2 is None else r2
        n = _segs(max(r, r2), n)
        v, f = [], []
        for i in range(n):
            a = 2 * math.pi * i / n
            v += [(r * math.cos(a), r * math.sin(a), -h / 2), (r2 * math.cos(a), r2 * math.sin(a), h / 2)]
        for i in range(n):
            j = (i + 1) % n
            f.append((2 * i, 2 * j, 2 * j + 1, 2 * i + 1))
        f.append(tuple(2 * i for i in reversed(range(n))))
        f.append(tuple(2 * i + 1 for i in range(n)))
        o = self._add(v, f, (x, y, z + h / 2), rot, c, tint, glow, max(0, min(bev, h * .45, max(r, r2) * .45)), seg, scale=sc)
        if not bev:   # keep the rim sharp
            for p in o.data.polygons:
                p.use_smooth = len(p.vertices) == 4
        return o

    def ball(self, x, y, z, r, c, sc=(1, 1, 1), rot=(0, 0, 0), n=None, tint=False, glow=False):
        """A ball; here z = its MIDDLE. sc squashes it."""
        n = n or _segs(r, None)
        m = max(5, n // 2)
        prof = [(r * math.sin(math.pi * j / m), -r * math.cos(math.pi * j / m)) for j in range(m + 1)]
        return self.lathe(x, y, z, prof, c, n=n, rot=rot, sc=sc, tint=tint, glow=glow)

    def lathe(self, x, y, z, prof, c, n=None, rot=(0, 0, 0), sc=(1, 1, 1), tint=False, glow=False):
        """Spins a side profile [(radius, height), ...] around the up axis: bowls, bottles, domes, cups."""
        n = _segs(max(r for r, _ in prof), n)
        v, f, k = [], [], len(prof)
        for i in range(n):
            a = 2 * math.pi * i / n
            v += [(r * math.cos(a), r * math.sin(a), h) for r, h in prof]
        for i in range(n):
            for j in range(k - 1):
                a, b = i * k + j, ((i + 1) % n) * k + j
                f.append((a, b, b + 1, a + 1))
        o = self._add(v, f, (x, y, z), rot, c, tint, glow, scale=sc)
        return o

    def ring(self, x, y, z, R, r, c, rot=(0, 0, 0), n=None, m=8, sc=(1, 1, 1), tint=False, glow=False):
        """A doughnut; z = its middle."""
        n = _segs(R, n)
        v, f = [], []
        for i in range(n):
            a = 2 * math.pi * i / n
            for j in range(m):
                b = 2 * math.pi * j / m
                v.append(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * math.sin(b)))
        for i in range(n):
            for j in range(m):
                f.append((i * m + j, ((i + 1) % n) * m + j, ((i + 1) % n) * m + (j + 1) % m, i * m + (j + 1) % m))
        return self._add(v, f, (x, y, z), rot, c, tint, glow, scale=sc)

    def tube(self, pts, r, c, m=8, tint=False, glow=False, r2=None, close=True):
        """A round tube along points [(x, y, z), ...] (absolute): handles, wires, noodles, sausages. r2 = radius at the end."""
        v, f, k = [], [], len(pts)
        P_ = [Vector(p) for p in pts]
        up = None
        for i, p in enumerate(P_):
            d = (P_[min(i + 1, k - 1)] - P_[max(i - 1, 0)]).normalized()
            if up is None:
                up = d.orthogonal().normalized()
            up = (up - d * up.dot(d)).normalized()
            s = d.cross(up)
            q = r if r2 is None else r + (r2 - r) * i / (k - 1)
            for j in range(m):
                a = 2 * math.pi * j / m
                v.append(tuple(p + (up * math.cos(a) + s * math.sin(a)) * q))
        for i in range(k - 1):
            for j in range(m):
                f.append((i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j))
        if close:
            f.append(tuple(reversed(range(m))))
            f.append(tuple((k - 1) * m + j for j in range(m)))
        return self._add(v, f, (0, 0, 0), (0, 0, 0), c, tint, glow)

    def prism(self, x, y, z, outline, h, c, bev=.015, rot=(0, 0, 0), tint=False, glow=False):
        """A flat outline [(x, y), ...] (counter-clockwise) pulled up by h: slices, signs, arrows, leaves."""
        n = len(outline)
        v = [(a, b, -h / 2) for a, b in outline] + [(a, b, h / 2) for a, b in outline]
        f = [tuple(reversed(range(n))), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
        return self._add(v, f, (x, y, z + h / 2), rot, c, tint, glow, min(bev, h * .45), 1, smooth=bev > 0)

    def scatter(self, seed, count, radius, z, make, x=0, y=0, gap=None):
        """Calls make(x, y, random, index) for `count` spots spread evenly over a round area."""
        rnd = random.Random(seed)
        for i in range(count):
            r = radius * math.sqrt((i + .5) / count)
            a = i * 2.39996 + rnd.uniform(-.25, .25)
            make(x + r * math.cos(a), y + r * math.sin(a), rnd, i)

    def join(self, other, x=0, y=0, z=0, rz=0, sc=1):
        """Puts another finished P into this one."""
        bpy.context.view_layer.update()
        m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Scale(sc, 4)
        for o in other.parts:
            o.matrix_world = m @ o.matrix_world
            for md in o.modifiers:
                pass
            self.parts.append(o)
        return self

    # ---- finish
    def finish(self, name, scale=1.0):
        """Joins everything into one mesh with palette UVs. Returns the object."""
        bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get()
        objs, slots = [], []
        for s in range(len(SLOTS)):
            if any(o['slot'] == s for o in self.parts):
                slots.append(s)
        for o in self.parts:
            ev = o.evaluated_get(dg)
            me = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=dg)
            for l in list(me.uv_layers):
                me.uv_layers.remove(l)
            uv = me.uv_layers.new(name='UVMap')
            cx, cy = cell(o['c'])
            u = ((cx + .5) / CELLS, (cy + .5) / CELLS)
            for d in uv.data:
                d.uv = u
            me.materials.clear()
            for s in slots:
                me.materials.append(_mat(SLOTS[s]))
            idx = slots.index(o['slot'])
            for f in me.polygons:
                f.material_index = idx
            q = bpy.data.objects.new('q', me)
            q.matrix_world = Matrix.Scale(scale, 4) @ o.matrix_world
            bpy.context.scene.collection.objects.link(q)
            objs.append(q)
        for o in self.parts:
            bpy.data.objects.remove(o)
        self.parts = []
        bpy.ops.object.select_all(action='DESELECT')
        for q in objs:
            q.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if len(objs) > 1:
            bpy.ops.object.join()
        r = bpy.context.view_layer.objects.active
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        r.name = r.data.name = name
        return r


def tris(o):
    return sum(len(f.vertices) - 2 for f in o.data.polygons)


def export(o, folder, name):
    d = os.path.join(ART, folder)
    os.makedirs(d, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(d, name + '.fbx'), use_selection=True, object_types={'MESH'}, bake_anim=False,
                             mesh_smooth_type='OFF', path_mode='STRIP', apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                             use_triangles=True, use_custom_props=False)


# ---- pictures -------------------------------------------------------------------------------------------------------

def _hexlin(h):
    return tuple((((h >> s) & 255) / 255) ** 2.2 for s in (16, 8, 0)) + (1,)


def studio(res, lo, hi, transparent=True, samples=24, pitch=58, yaw=28, margin=1.08, bg=0xFFF1DA, power=2.6):
    """Camera and light around the box lo..hi: the same angle for every icon."""
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples, sc.cycles.use_denoising = samples, True
    sc.render.resolution_x, sc.render.resolution_y = res if isinstance(res, tuple) else (res, res)
    sc.render.film_transparent = transparent
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = _hexlin(0xE8EEFF) if transparent else _hexlin(bg)
    w.node_tree.nodes['Background'].inputs[1].default_value = .75
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy, sun.data.angle, sun.data.color = power, .15, (1, .95, .86)
    sun.rotation_euler = (math.radians(42), 0, math.radians(-20))
    sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = 'ORTHO'
    cam.rotation_euler = (math.radians(pitch), 0, math.radians(yaw))
    bpy.context.view_layer.update()
    inv = cam.matrix_world.to_3x3().inverted()
    c = [inv @ Vector((x, y, z)) for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])]
    a = Vector([min(p[i] for p in c) for i in range(3)])
    b = Vector([max(p[i] for p in c) for i in range(3)])
    rx, ry = sc.render.resolution_x, sc.render.resolution_y
    cam.data.ortho_scale = max((b.x - a.x), (b.y - a.y) * rx / ry) * margin
    cam.location = cam.matrix_world.to_3x3() @ Vector(((a.x + b.x) / 2, (a.y + b.y) / 2, b.z + 20))


def shoot(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def bounds(o):
    c = [Vector(v.co) for v in o.data.vertices]
    return [min(v[i] for v in c) for i in range(3)], [max(v[i] for v in c) for i in range(3)]


def icon(o, path, res=256, **k):
    """A see-through picture of one model for the game's windows (tight around the real outline)."""
    lo, hi = bounds(o)
    studio(res, lo, hi, **k)
    # tighten: fit the real points, not the box
    cam = bpy.context.scene.camera
    inv = cam.matrix_world.to_3x3().inverted()
    q = [inv @ v.co for v in o.data.vertices]
    ax, bx = min(p.x for p in q), max(p.x for p in q)
    ay, by = min(p.y for p in q), max(p.y for p in q)
    cam.data.ortho_scale = max(bx - ax, by - ay) * 1.06
    cam.location = cam.matrix_world.to_3x3() @ Vector(((ax + bx) / 2, (ay + by) / 2, max(p.z for p in q) + 20))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    shoot(path)
