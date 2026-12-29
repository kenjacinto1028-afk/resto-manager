"""Draws what Shot.cs wrote down: python3 draw.py in.json out.png [width] [height] [zoom] [x z of the middle]
The light is worked out the way Unity's Standard shader does it (sun, shade colour by direction, no bounced light), so brightness is a fair guess, not a promise."""
import bpy, json, sys, os, math, time, argparse
import numpy as np
from mathutils import Matrix, Vector
H = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(H, '..', '..', 'Assets', '_Game', 'Resources')

def xyz(s): return [float(v) for v in s.split(',')]
ap = argparse.ArgumentParser(description='draw what Shot.cs wrote')
ap.add_argument('src', help='out.json, or with --film the folder of frames'); ap.add_argument('out', help='picture, or with --film the folder for PNGs')
ap.add_argument('more', nargs='*', help='[width] [height] [zoom] [x z of the middle]')
ap.add_argument('--film', action='store_true'); ap.add_argument('--size', nargs=2, type=int); ap.add_argument('--zoom', type=float); ap.add_argument('--look', nargs=2, type=float, help='x z in Unity metres')
ap.add_argument('--eye', type=xyz, help='x,y,z in Unity metres: a perspective camera'); ap.add_argument('--target', type=xyz); ap.add_argument('--fov', type=float, default=40.0, help='vertical, degrees')
ap.add_argument('--frames', help='first:end (end not drawn)'); ap.add_argument('--samples', type=int); ap.add_argument('--threads', type=int, default=0)
A = ap.parse_args(); n = A.more
W, HT = A.size or ((int(n[0]), int(n[1])) if len(n) > 1 else ((640, 400) if A.film else (1600, 900)))
if len(n) > 2: A.zoom = float(n[2])
if len(n) > 4: A.look = [float(n[3]), float(n[4])]
if os.environ.get('EYE'):   # EYE=x,y,z AT=x,y,z FOV=degrees across: the same as --eye and --target
    A.eye, A.target = xyz(os.environ['EYE']), xyz(os.environ['AT']); A.fov = math.degrees(2 * math.atan(math.tan(math.radians(float(os.environ.get('FOV', 50))) / 2) * HT / W))
if (A.eye is None) != (A.target is None): ap.error('--eye and --target go together')

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; col = sc.collection
OWN = ['Own', 'Tint', 'Glow', 'Window']; PEOPLE = ['Skin', 'Hair', 'Top', 'Bottom', 'Shoes', 'Hat', 'Apron', 'Accent', 'Eyes', 'Cheek', 'Frame']
def lin(c): return tuple((max(0, v) / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4) for v in c[:3]) + (1,)
def sw(v): return Vector((v[0], v[2], v[1]))

# shade: up colour, side colour, down colour by the way the surface faces. One group for every material, so the colours can change during a film.
shade = bpy.data.node_groups.new('shade', 'ShaderNodeTree'); shade.interface.new_socket('c', in_out='OUTPUT', socket_type='NodeSocketColor')
g = shade.nodes.new('ShaderNodeNewGeometry'); s = shade.nodes.new('ShaderNodeSeparateXYZ'); shade.links.new(g.outputs['Normal'], s.inputs[0]); r = shade.nodes.new('ShaderNodeMapRange'); r.inputs[1].default_value = -1; shade.links.new(s.outputs[2], r.inputs[0])
ramp = shade.nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements.new(.5); shade.links.new(r.outputs[0], ramp.inputs[0]); o = shade.nodes.new('NodeGroupOutput'); shade.links.new(ramp.outputs[0], o.inputs[0])

mats = {}
def noise():
    if 'noise' in bpy.data.images: return bpy.data.images['noise']
    im = bpy.data.images.new('noise', 256, 256, alpha=True, float_buffer=True); im.colorspace_settings.name = 'Non-Color'
    px = np.ones((256, 256, 4), np.float32); px[..., :3] = np.random.default_rng(1).random((256, 256, 1)); im.pixels.foreach_set(px.ravel()); return im
def mat(m):
    key = json.dumps([m['c'], m['tex'], m['glow'], m['map'], m.get('pool'), m.get('snow')])
    if key in mats: return mats[key]
    M = bpy.data.materials.new('m'); M.use_nodes = True; n = M.node_tree; n.nodes.clear(); N, L = n.nodes.new, n.links.new
    if m.get('pool'):   # step 12.1: light on the ground (Shaders/CafeGlow.shader): adds the colour, strongest in the middle
        u = N('ShaderNodeUVMap'); v = N('ShaderNodeVectorMath'); v.operation = 'DISTANCE'; v.inputs[1].default_value = (.5, .5, 0); L(u.outputs[0], v.inputs[0]); q = N('ShaderNodeMapRange'); q.interpolation_type = 'SMOOTHSTEP'
        q.inputs[1].default_value, q.inputs[2].default_value, q.inputs[3].default_value, q.inputs[4].default_value = 0, .5, 1, 0; L(v.outputs['Value'], q.inputs[0])
        e = N('ShaderNodeEmission'); e.inputs[0].default_value = lin(m['c']); L(q.outputs[0], e.inputs[1]); t = N('ShaderNodeBsdfTransparent'); a = N('ShaderNodeAddShader'); L(e.outputs[0], a.inputs[0]); L(t.outputs[0], a.inputs[1]); o = N('ShaderNodeOutputMaterial'); L(a.outputs[0], o.inputs[0]); mats[key] = M; return M
    base = N('ShaderNodeRGB'); base.outputs[0].default_value = lin(m['c']); out = base.outputs[0]
    def tex(p):
        q = N('ShaderNodeTexImage'); q.image = bpy.data.images.load(os.path.join(RES, p + '.png'), check_existing=True); q.interpolation = 'Closest' if 'palette' in p else 'Linear'
        if '.json_tex' in p: q.image.alpha_mode = 'CHANNEL_PACKED'   # pictures made in code: opaque materials take the colour as it is
        return q.outputs[0]
    def mul(a, b): q = N('ShaderNodeMix'); q.data_type = 'RGBA'; q.blend_type = 'MULTIPLY'; q.inputs[0].default_value = 1; L(a, q.inputs[6]); L(b, q.inputs[7]); return q.outputs[2]
    def rgb(c): q = N('ShaderNodeRGB'); q.outputs[0].default_value = c; return q.outputs[0]
    if m['tex'] and os.path.exists(os.path.join(RES, m['tex'] + '.png')): out = mul(out, tex(m['tex']))
    bare = None
    if m.get('snow'):   # Shaders/CafeSnow.shader: white on what faces up, in patches until it is closed
        def math_(op, a, b=None, clamp=False):
            q = N('ShaderNodeMath'); q.operation = op; q.use_clamp = clamp
            for i, v in enumerate((a, b)):
                if isinstance(v, (int, float)): q.inputs[i].default_value = v
                elif v is not None: L(v, q.inputs[i])
            return q.outputs[0]
        geo = N('ShaderNodeNewGeometry'); at = N('ShaderNodeSeparateXYZ'); L(geo.outputs['Position'], at.inputs[0]); up_ = N('ShaderNodeSeparateXYZ'); L(geo.outputs['Normal'], up_.inputs[0])
        def patches(scale):   # soft blobs: a picture of random dots, smoothed between them
            v = N('ShaderNodeVectorMath'); v.operation = 'SCALE'; L(geo.outputs['Position'], v.inputs[0]); v.inputs[3].default_value = scale / noise().size[0]
            q = N('ShaderNodeTexImage'); q.image = noise(); q.interpolation = 'Linear'; L(v.outputs[0], q.inputs[0]); return q.outputs[0]
        def split(c): q = N('ShaderNodeSeparateColor'); L(c, q.inputs[0]); return q.outputs[0]
        blob = math_('ADD', math_('MULTIPLY', split(patches(1.1)), .7), math_('MULTIPLY', split(patches(3.3)), .3))
        lies = math_('MULTIPLY', math_('SUBTRACT', m['snow'] * 1.2, blob), 8.0, True)
        r = N('ShaderNodeMapRange'); r.interpolation_type = 'SMOOTHSTEP'; r.inputs[1].default_value, r.inputs[2].default_value = .35, .6
        L(math_('ADD', up_.outputs[2], math_('MULTIPLY', math_('SUBTRACT', blob, .5), .12)), r.inputs[0])
        white = math_('MULTIPLY', lies, r.outputs[0]); q = N('ShaderNodeMix'); q.data_type = 'RGBA'; L(white, q.inputs[0]); L(out, q.inputs[6]); q.inputs[7].default_value = lin((.87, .91, .97)); out = q.outputs[2]
        bare = math_('SUBTRACT', 1.0, white)
    sh = N('ShaderNodeGroup'); sh.node_tree = shade
    em = N('ShaderNodeEmission'); L(mul(out, sh.outputs[0]), em.inputs[0]); df = N('ShaderNodeBsdfDiffuse'); L(out, df.inputs[0]); add = N('ShaderNodeAddShader'); L(em.outputs[0], add.inputs[0]); L(df.outputs[0], add.inputs[1]); end = add
    if m['glow']:
        e2 = N('ShaderNodeEmission'); c = rgb(lin(m['glow'])); L(mul(c, tex(m['map'])) if m['map'] else c, e2.inputs[0]); bare and L(bare, e2.inputs[1]); a2 = N('ShaderNodeAddShader'); L(end.outputs[0], a2.inputs[0]); L(e2.outputs[0], a2.inputs[1]); end = a2
    if m['c'][3] < .99:
        tr = N('ShaderNodeBsdfTransparent'); mx = N('ShaderNodeMixShader'); mx.inputs[0].default_value = m['c'][3]; L(tr.outputs[0], mx.inputs[1]); L(end.outputs[0], mx.inputs[2]); end = mx
    o = N('ShaderNodeOutputMaterial'); L(end.outputs[0], o.inputs[0]); mats[key] = M; return M

def load(path):
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(RES, path + '.fbx')); new = [o for o in bpy.data.objects if o not in old]
    bpy.context.view_layer.update(); return new
def part_names(o): return [s.material.name.split('.')[0].split('_')[0] if s.material else '' for s in o.material_slots]
FLIP = Matrix.Diagonal((-1, 1, 1, 1))   # Unity's import mirrors X

models = {}
def model(path):
    if path in models: return models[path]
    new = load(path); parts = []
    for o in new:
        if o.type != 'MESH': continue
        e = o.data.copy(); names = part_names(o)
        # the model's own space in Unity, already swapped to Blender's axes
        e.transform(Matrix(((-1, 0, 0, 0), (0, -1, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1))) @ o.matrix_world); parts.append((e, names))
    for o in new: bpy.data.objects.remove(o)
    models[path] = parts; return parts

people = {}
def person(path):
    """The meshes of a person model in armature space, with a weight for every bone and the way back from each bone's rest pose."""
    if path in people: return people[path]
    new = load(path); arm = next(o for o in new if o.type == 'ARMATURE'); names = [b.name for b in arm.data.bones]
    back = {b.name: FLIP @ b.matrix_local.inverted() for b in arm.data.bones}; parts = []
    for o in new:
        if o.type != 'MESH': continue
        me = o.data.copy(); me.transform(arm.matrix_world.inverted() @ o.matrix_world); co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co)
        v = np.ones((len(me.vertices), 4), np.float32); v[:, :3] = co.reshape(-1, 3); w = np.zeros((len(v), len(names)), np.float32)
        col_of = [names.index(g.name) if g.name in names else -1 for g in o.vertex_groups]
        for i, vert in enumerate(o.data.vertices):
            for g in vert.groups:
                if col_of[g.group] >= 0: w[i, col_of[g.group]] += g.weight
        total = w.sum(1, keepdims=True); w[total[:, 0] <= 0, 0] = 1; w /= w.sum(1, keepdims=True)
        parts.append((me, part_names(o), v, w))
    for o in new: bpy.data.objects.remove(o)
    people[path] = (names, back, parts); return people[path]

def world(m):
    p, x, y, z = [sw(v) for v in m]
    return Matrix(((x.x, z.x, y.x, p.x), (x.y, z.y, y.y, p.y), (x.z, z.z, y.z, p.z), (0, 0, 0, 1)))   # columns: Unity x, z, y
def bone_world(m):
    p, x, y, z = [sw(v) for v in m]
    return Matrix(((x.x, y.x, z.x, p.x), (x.y, y.y, z.y, p.y), (x.z, y.z, z.z, p.z), (0, 0, 0, 1)))   # from Unity's axes to Blender's world
def pose(it, me, v, w, names, back):
    D = np.array([bone_world(it['bones'][n]) @ back[n] if n in it['bones'] else Matrix() for n in names], np.float32)
    co = np.einsum('nb,bij,nj->ni', w, D[:, :3, :], v, optimize=True)
    me.vertices.foreach_set('co', co.astype(np.float32).ravel()); me.update()

prims = {}
def prim(kind):
    if kind in prims: return prims[kind]
    o = bpy.ops.mesh
    {'Cube': lambda: o.primitive_cube_add(size=1), 'Sphere': lambda: o.primitive_uv_sphere_add(radius=.5), 'Cylinder': lambda: o.primitive_cylinder_add(radius=.5, depth=2, vertices=24), 'Capsule': lambda: o.primitive_cylinder_add(radius=.5, depth=2), 'Plane': lambda: o.primitive_plane_add(size=10), 'Quad': lambda: o.primitive_plane_add(size=1, rotation=(math.pi / 2, 0, 0))}[kind]()
    ob = bpy.context.object; me = ob.data
    if kind == 'Quad': me.transform(Matrix.Rotation(math.pi / 2, 4, 'X'))
    if kind in ('Sphere', 'Cylinder', 'Capsule'): me.shade_smooth() if kind == 'Sphere' else me.shade_auto_smooth() if hasattr(me, 'shade_auto_smooth') else None
    bpy.data.objects.remove(ob); prims[kind] = me; return me
def dress(o, ms):
    if not o.data.materials: o.data.materials.append(None)
    for i, s in enumerate(o.material_slots): s.link = 'OBJECT'; s.material = mat(ms[min(i, len(ms) - 1)])
def put(me, mw, ms, shadow=True):
    o = bpy.data.objects.new('o', me); col.objects.link(o); o.matrix_world = mw; dress(o, ms)
    if not shadow: o.visible_shadow = False
    return o
def slots(ms, names, order): return [ms[order.index(n)] if order and n in order else ms[0] for n in names] or ms

def make(it):
    """The Blender objects for one item: [(object, material names, extra)]."""
    ms = it['mats']; mw = world(it['m'])
    if not ms: return []
    if 'verts' in it:
        me = bpy.data.meshes.new('q'); t = it['tris']; me.from_pydata([sw(v) for v in it['verts']], [], [(t[i], t[i + 2], t[i + 1]) for i in range(0, len(t), 3)]); me.update()
        if 'uv' in it and it['uv']:
            uv = me.uv_layers.new(); [setattr(uv.data[l.index], 'uv', it['uv'][l.vertex_index]) for l in me.loops]
        return [(put(me, mw, ms, it['shadow']), None)]
    if it['model'].startswith('*'): return [(put(prim(it['model'][1:]), mw, ms, it['shadow']), None)]
    if 'bones' in it:
        names, back, parts = person(it['model']); made = []
        for base, parts_of, v, w in parts:
            me = base.copy(); pose(it, me, v, w, names, back)
            made.append((put(me, Matrix(), slots(ms, parts_of, PEOPLE), it['shadow']), (parts_of, v, w, names, back)))
        return made
    order = OWN if '/Own/' in it['model'] else PEOPLE if '/People/' in it['model'] else None
    return [(put(me, mw, slots(ms, names, order), it['shadow']), names) for me, names in model(it['model'])]

def remove(made):
    for o, extra in made:
        me = o.data; bpy.data.objects.remove(o)
        if me.users == 0 and me.name.startswith(('q', 'Guest', 'Crew')) | isinstance(extra, tuple): bpy.data.meshes.remove(me)

def change(old, it, made):
    """Move or re-pose what is already there. False = it has to be built again."""
    if any(old.get(k) != it.get(k) for k in ('model', 'verts', 'tris', 'uv', 'shadow')) or not made: return False
    ms = it['mats']
    for o, extra in made:
        if isinstance(extra, tuple):
            parts_of, v, w, names, back = extra
            if old['bones'] != it['bones']: pose(it, o.data, v, w, names, back)
            if old['mats'] != ms: dress(o, slots(ms, parts_of, PEOPLE))
        else:
            if old['m'] != it['m']: o.matrix_world = world(it['m'])
            if old['mats'] != ms:
                order = None if extra is None else OWN if '/Own/' in it['model'] else PEOPLE if '/People/' in it['model'] else None
                dress(o, ms if extra is None else slots(ms, extra, order))
    return True

def text(t):
    c = bpy.data.curves.new('t', 'FONT'); c.body = t['text']; c.size = t['size'] * 1.0; c.align_x = 'CENTER'; c.align_y = 'CENTER'; o = bpy.data.objects.new('t', c); col.objects.link(o)
    M = bpy.data.materials.new('t'); M.use_nodes = True; b = M.node_tree; b.nodes.clear(); e = b.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = lin(t['c']); q = b.nodes.new('ShaderNodeOutputMaterial'); b.links.new(e.outputs[0], q.inputs[0]); c.materials.append(M)
    p, x, y, z = [sw(v) for v in t['m']]; o.matrix_world = Matrix(((x.x, y.x, z.x, p.x), (x.y, y.y, z.y, p.y), (x.z, y.z, z.z, p.z), (0, 0, 0, 1))); return o
def light(kind, power, l, shadow, **k):
    d = bpy.data.lights.new('l', kind); d.color = [v for v in lin([a * l['power'] for a in l['c'][:3]])[:3]]; d.energy = power; d.use_shadow = shadow
    [setattr(d, a, b) for a, b in k.items()]; o = bpy.data.objects.new('l', d); col.objects.link(o); o.location = sw(l['m'][0]); o.rotation_euler = sw(l['dir']).to_track_quat('-Z', 'Y').to_euler(); return o
def lamp(l):
    if l['type'] == 'Directional': return [light('SUN', math.pi * l['shadow'], l, True, angle=.03), light('SUN', math.pi * (1 - l['shadow']), l, False)]
    if l['type'] == 'Point': return [light('POINT', 4 * math.pi ** 2 * l['range'] ** 2 / 25, l, False, shadow_soft_size=.5)]
    return [light('SPOT', 4 * math.pi ** 2 * l['range'] ** 2 / 25, l, False, spot_size=math.radians(80), shadow_soft_size=.3)]

wd = bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True
if hasattr(wd, 'cycles_visibility'): wd.cycles_visibility.diffuse = False
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); col.objects.link(cam); sc.camera = cam; cam.data.clip_end = 200
def aim(D):
    if A.eye:   # close up, as a perspective camera in the game would see it
        eye, to = sw(A.eye), sw(A.target); cam.matrix_world = Matrix.LocRotScale(eye, (to - eye).to_track_quat('-Z', 'Y'), None)
        cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(A.fov); cam.data.clip_start = .05; return
    f, u = sw(D['fwd']), sw(D['up']); look = Vector((A.look[0], A.look[1], 0)) if A.look else sw(D['look'])
    if 'ortho' in D:   # step 6.10: the brand stage; a zoom given here is half the height seen
        look = Vector((A.look[0], A.look[1], D['look'][1])) if A.look else sw(D['look']); rt = f.cross(u); p = look - f * 25
        cam.matrix_world = Matrix(((rt.x, u.x, -f.x, p.x), (rt.y, u.y, -f.y, p.y), (rt.z, u.z, -f.z, p.z), (0, 0, 0, 1)))
        cam.data.type = 'ORTHO'; cam.data.sensor_fit = 'VERTICAL'; cam.data.ortho_scale = 2 * (A.zoom or D['ortho']); cam.data.clip_start = .5; cam.data.clip_end = 60; return
    # the game's lens (Cafe.Core CameraLens); a zoom given here keeps the angle of view and moves the camera
    dist = D['dist'] * (A.zoom or D['zoom']) / D['zoom']; look = Vector((look.x, look.y, D['lookY']))
    rt = f.cross(u); cam.matrix_world = Matrix(((rt.x, u.x, -f.x, look.x - f.x * dist), (rt.y, u.y, -f.y, look.y - f.y * dist), (rt.z, u.z, -f.z, look.z - f.z * dist), (0, 0, 0, 1)))
    cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(D['fov']); cam.data.clip_start = max(.05, min(1, dist * .02)); cam.data.clip_end = dist + 150

sc.render.engine = 'CYCLES'; c = sc.cycles; c.samples = A.samples or int(os.environ.get("SAMPLES", 4 if A.film else 24)); c.use_denoising = True; c.max_bounces = 0; c.transparent_max_bounces = 8; sc.render.resolution_x, sc.render.resolution_y = W, HT; sc.view_settings.view_transform = 'Standard'
sc.render.use_persistent_data = A.film   # keep what did not change from frame to frame
if A.film: c.denoising_prefilter = 'NONE'; c.denoising_quality = 'BALANCED'; c.use_adaptive_sampling = False   # a few samples and a quick clean-up
if A.threads: sc.render.threads_mode = 'FIXED'; sc.render.threads = A.threads

# ITEMS=folder with the scene "furniture": one see-through picture per thing the Shop sells, for its card (Resources/UI/Pics/item_<id>.png)
def cards(D):
    sc.render.film_transparent = True; sc.render.resolution_x, sc.render.resolution_y = 256, 192; c.samples = 32; sc.render.use_persistent_data = True; cam.data.type = 'ORTHO'
    bpy.context.view_layer.update(); obs = [o for o in col.objects if o.type == 'MESH']; inv = cam.matrix_world.to_3x3().inverted(); cells = {}
    for o in obs: cells.setdefault((round(o.matrix_world.translation.x / 2.5), round(o.matrix_world.translation.y / 2.5)), []).append(o); o.hide_render = True
    only = os.environ.get('ONLY', '').split(','); D.pop('night', None)
    for i, name in enumerate(D['names']):
        if only != [''] and name not in only: continue
        mine = cells[(i % 8, i // 8)]; q = [inv @ (o.matrix_world @ v.co) for o in mine for v in o.data.vertices]
        a, b = [min(p[k] for p in q) for k in range(3)], [max(p[k] for p in q) for k in range(3)]
        cam.data.ortho_scale = max(b[0] - a[0], (b[1] - a[1]) * 256 / 192) * 1.05; cam.location = cam.matrix_world.to_3x3() @ Vector(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, b[2] + 20))
        for o in mine: o.hide_render = False
        sc.render.filepath = os.path.abspath(os.path.join(os.environ['ITEMS'], 'item_' + name + '.png')); bpy.ops.render.render(write_still=True)
        for o in mine: o.hide_render = True

# the finishing touch, the same sums as Resources/Shaders/CafeLook.shader with the numbers of Views/PictureLook.cs. PLAIN=1 leaves it out
def finish(D):
    if 'night' not in D or os.environ.get('PLAIN'): return
    import numpy as np
    from PIL import Image, ImageFilter
    f = sc.render.filepath; im = Image.open(f).convert('RGB'); c = np.asarray(im) / 255.; n, gold = D['night'], D['golden']; mixf = lambda a, b, t: a + (b - a) * t
    back = lambda v: np.where(v <= .04045, v / 12.92, ((v + .055) / 1.055) ** 2.4); there = lambda v: np.where(v <= .0031308, v * 12.92, 1.055 * np.maximum(v, 1e-9) ** (1 / 2.4) - .055)
    l = back(c); hi = l.max(2, keepdims=True); fr = mixf(.93, .62, n); b = l * np.clip((hi - fr) / max(1 - fr, .01), 0, 1)
    b = np.asarray(Image.fromarray((there(b) * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(HT / 1080 * 22))) / 255.
    l = 1 - (1 - l) * (1 - np.clip(back(b) * mixf(.10, .60, n), 0, 1)); c = there(l); g = (c @ np.array([.299, .587, .114]))[..., None]
    c = np.clip(g + (c - g) * 1.10, 0, 1); c = c + (c * c * (3 - 2 * c) - c) * .22; c *= 1 + (np.array([1 + .03 * gold, 1 - .015 * gold, 1 - .06 * gold]) - 1) * g
    y, x = np.mgrid[0:HT, 0:W]; d = ((x / W - .5) ** 2 + (y / HT - .5) ** 2) * 1.25; t = np.clip((d - .18) / .44, 0, 1); c *= (1 - mixf(.10, .24, n) * t * t * (3 - 2 * t))[..., None]
    Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype('uint8')).save(f)

shown, others = {}, {'texts': (None, []), 'lights': (None, [])}
def show(D, out):
    for e, colour, at in zip(sorted(ramp.color_ramp.elements, key=lambda e: e.position), (D['ground'], D['side'], D['sky']), (0, .5, 1)): e.position = at; e.color = lin(colour)
    wd.node_tree.nodes['Background'].inputs[0].default_value = lin(D['back'])
    now = {it.get('id', i): it for i, it in enumerate(D['items'])}
    for k in [k for k in shown if k not in now]: remove(shown.pop(k)[1])
    for k, it in now.items():
        was = shown.get(k)
        if was and (was[0] == it or change(was[0], it, was[1])): shown[k] = (it, was[1]); continue
        if was: remove(was[1])
        shown[k] = (it, make(it))
    for key, build in (('texts', lambda t: [text(t)]), ('lights', lamp)):
        if others[key][0] != D[key]:
            for o in others[key][1]:
                data = o.data; bpy.data.objects.remove(o); (bpy.data.curves if key == 'texts' else bpy.data.lights).remove(data)
            others[key] = (D[key], [o for t in D[key] for o in build(t)])
    aim(D); sc.render.filepath = out
    if os.environ.get('ITEMS') and 'names' in D: return cards(D)
    bpy.ops.render.render(write_still=True); finish(D)

if not A.film: show(json.load(open(A.src)), os.path.abspath(A.out))
else:
    files = sorted(f for f in os.listdir(A.src) if f.startswith('frame_') and f.endswith('.json'))
    a, b = (A.frames or ':').split(':'); files = files[int(a or 0):int(b) if b else None]
    os.makedirs(A.out, exist_ok=True); t0 = None
    for i, f in enumerate(files):
        with open(os.path.join(A.src, f)) as h: show(json.load(h), os.path.abspath(os.path.join(A.out, f[:-5] + '.png')))
        if i == 0: t0 = time.time()
    if len(files) > 1: print('drew %d frames, %.2f s each after the first' % (len(files), (time.time() - t0) / (len(files) - 1)))
