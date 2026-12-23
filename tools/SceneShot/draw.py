"""Draws what Shot.cs wrote down: python3 draw.py in.json out.png [width] [height] [zoom] [x z of the middle]
The light is worked out the way Unity's Standard shader does it (sun, shade colour by direction, no bounced light), so brightness is a fair guess, not a promise."""
import bpy, json, sys, os, math
from mathutils import Matrix, Vector
H = os.path.dirname(os.path.abspath(__file__)); RES = os.path.join(H, '..', '..', 'Assets', '_Game', 'Resources')
D = json.load(open(sys.argv[1])); W, HT = int(sys.argv[3]) if len(sys.argv) > 3 else 1600, int(sys.argv[4]) if len(sys.argv) > 4 else 900
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; col = sc.collection
OWN = ['Own', 'Tint', 'Glow']; PEOPLE = ['Skin', 'Hair', 'Top', 'Bottom', 'Shoes', 'Hat', 'Apron', 'Accent', 'Eyes', 'Cheek']
def lin(c): return tuple((max(0, v) / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4) for v in c[:3]) + (1,)
def sw(v): return Vector((v[0], v[2], v[1]))

mats = {}
def mat(m):
    key = json.dumps([m['c'], m['tex'], m['glow'], m['map']])
    if key in mats: return mats[key]
    M = bpy.data.materials.new('m'); M.use_nodes = True; n = M.node_tree; n.nodes.clear(); N, L = n.nodes.new, n.links.new
    base = N('ShaderNodeRGB'); base.outputs[0].default_value = lin(m['c']); out = base.outputs[0]
    def tex(p):
        q = N('ShaderNodeTexImage'); q.image = bpy.data.images.load(os.path.join(RES, p + '.png'), check_existing=True); q.interpolation = 'Closest' if 'palette' in p else 'Linear'; return q.outputs[0]
    def mul(a, b): q = N('ShaderNodeMix'); q.data_type = 'RGBA'; q.blend_type = 'MULTIPLY'; q.inputs[0].default_value = 1; L(a, q.inputs[6]); L(b, q.inputs[7]); return q.outputs[2]
    def rgb(c): q = N('ShaderNodeRGB'); q.outputs[0].default_value = c; return q.outputs[0]
    if m['tex'] and os.path.exists(os.path.join(RES, m['tex'] + '.png')): out = mul(out, tex(m['tex']))
    # shade: up colour, side colour, down colour by the way the surface faces
    g = N('ShaderNodeNewGeometry'); s = N('ShaderNodeSeparateXYZ'); L(g.outputs['Normal'], s.inputs[0]); r = N('ShaderNodeMapRange'); r.inputs[1].default_value = -1; L(s.outputs[2], r.inputs[0])
    ramp = N('ShaderNodeValToRGB'); e = ramp.color_ramp.elements; e[0].color = lin(D['ground']); e[1].color = lin(D['sky']); k = e.new(.5); k.color = lin(D['side']); L(r.outputs[0], ramp.inputs[0])
    em = N('ShaderNodeEmission'); L(mul(out, ramp.outputs[0]), em.inputs[0]); df = N('ShaderNodeBsdfDiffuse'); L(out, df.inputs[0]); add = N('ShaderNodeAddShader'); L(em.outputs[0], add.inputs[0]); L(df.outputs[0], add.inputs[1]); end = add
    if m['glow']:
        e2 = N('ShaderNodeEmission'); c = rgb(lin(m['glow'])); L(mul(c, tex(m['map'])) if m['map'] else c, e2.inputs[0]); a2 = N('ShaderNodeAddShader'); L(end.outputs[0], a2.inputs[0]); L(e2.outputs[0], a2.inputs[1]); end = a2
    if m['c'][3] < .99:
        tr = N('ShaderNodeBsdfTransparent'); mx = N('ShaderNodeMixShader'); mx.inputs[0].default_value = m['c'][3]; L(tr.outputs[0], mx.inputs[1]); L(end.outputs[0], mx.inputs[2]); end = mx
    o = N('ShaderNodeOutputMaterial'); L(end.outputs[0], o.inputs[0]); mats[key] = M; return M

actions = {}
def clips():
    if actions: return
    for f in ('Rig_Medium_General', 'Rig_Medium_MovementBasic', 'Rig_Medium_Simulation', 'Rig_Medium_Tools'):
        old = set(bpy.data.actions); keep = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(RES, 'Art/KayKit/Characters', f + '.fbx'))
        for a in set(bpy.data.actions) - old: a.use_fake_user = True; actions.setdefault(a.name.split('|')[1] if '|' in a.name else a.name, a)
        for o in set(bpy.data.objects) - keep: bpy.data.objects.remove(o)

models = {}
def model(path, clip):
    if (path, clip) in models: return models[path, clip]
    if clip: clips()
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(RES, path + '.fbx')); new = [o for o in bpy.data.objects if o not in old]
    a = actions.get(clip)
    for o in new:
        if a and o.type == 'ARMATURE':
            o.animation_data_create(); o.animation_data.action = a
            if getattr(a, 'slots', None): o.animation_data.action_slot = a.slots[0]
            sc.frame_set(int((a.frame_range[0] + a.frame_range[1]) * .4))
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); parts = []
    for o in new:
        if o.type != 'MESH': continue
        e = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); names = [s.material.name.split('.')[0].split('_')[0] if s.material else '' for s in o.material_slots]
        # the model's own space in Unity, already swapped to Blender's axes
        e.transform(Matrix(((-1, 0, 0, 0), (0, -1, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1))) @ o.matrix_world); parts.append((e, names))
    for o in new: bpy.data.objects.remove(o)
    models[path, clip] = parts; return parts

def world(m):
    p, x, y, z = [sw(v) for v in m]
    return Matrix(((x.x, z.x, y.x, p.x), (x.y, z.y, y.y, p.y), (x.z, z.z, y.z, p.z), (0, 0, 0, 1)))   # columns: Unity x, z, y
prims = {}
def prim(kind):
    if kind in prims: return prims[kind]
    o = bpy.ops.mesh
    {'Cube': lambda: o.primitive_cube_add(size=1), 'Sphere': lambda: o.primitive_uv_sphere_add(radius=.5), 'Cylinder': lambda: o.primitive_cylinder_add(radius=.5, depth=2, vertices=24), 'Capsule': lambda: o.primitive_cylinder_add(radius=.5, depth=2), 'Plane': lambda: o.primitive_plane_add(size=10), 'Quad': lambda: o.primitive_plane_add(size=1, rotation=(math.pi / 2, 0, 0))}[kind]()
    ob = bpy.context.object; me = ob.data
    if kind == 'Quad': me.transform(Matrix.Rotation(math.pi / 2, 4, 'X'))
    if kind in ('Sphere', 'Cylinder', 'Capsule'): me.shade_smooth() if kind == 'Sphere' else me.shade_auto_smooth() if hasattr(me, 'shade_auto_smooth') else None
    bpy.data.objects.remove(ob); prims[kind] = me; return me
def put(me, mw, ms, shadow=True):
    o = bpy.data.objects.new('o', me); col.objects.link(o); o.matrix_world = mw
    if not me.materials: me.materials.append(None)
    for i, s in enumerate(o.material_slots): s.link = 'OBJECT'; s.material = mat(ms[min(i, len(ms) - 1)])
    if not shadow: o.visible_shadow = False
for it in D['items']:
    ms = it['mats']; mw = world(it['m'])
    if not ms: continue
    if 'verts' in it:
        me = bpy.data.meshes.new('q'); t = it['tris']; me.from_pydata([sw(v) for v in it['verts']], [], [(t[i], t[i + 2], t[i + 1]) for i in range(0, len(t), 3)]); me.update()
        if 'uv' in it and it['uv']:
            uv = me.uv_layers.new(); [setattr(uv.data[l.index], 'uv', it['uv'][l.vertex_index]) for l in me.loops]
        put(me, mw, ms, it['shadow'])
    elif it['model'].startswith('*'): put(prim(it['model'][1:]), mw, ms, it['shadow'])
    else:
        order = OWN if '/Own/' in it['model'] else PEOPLE if '/People/' in it['model'] else None
        for me, names in model(it['model'], it.get('clip')): put(me, mw, [ms[order.index(n)] if order and n in order else ms[0] for n in names] or ms, it['shadow'])
for t in D['texts']:
    c = bpy.data.curves.new('t', 'FONT'); c.body = t['text']; c.size = t['size'] * 1.0; c.align_x = 'CENTER'; c.align_y = 'CENTER'; o = bpy.data.objects.new('t', c); col.objects.link(o)
    M = bpy.data.materials.new('t'); M.use_nodes = True; b = M.node_tree; b.nodes.clear(); e = b.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = lin(t['c']); q = b.nodes.new('ShaderNodeOutputMaterial'); b.links.new(e.outputs[0], q.inputs[0]); c.materials.append(M)
    p, x, y, z = [sw(v) for v in t['m']]; o.matrix_world = Matrix(((x.x, y.x, z.x, p.x), (x.y, y.y, z.y, p.y), (x.z, y.z, z.z, p.z), (0, 0, 0, 1)))
def light(kind, power, l, shadow, **k):
    d = bpy.data.lights.new('l', kind); d.color = [v for v in lin([a * l['power'] for a in l['c'][:3]])[:3]]; d.energy = power; d.use_shadow = shadow
    [setattr(d, a, b) for a, b in k.items()]; o = bpy.data.objects.new('l', d); col.objects.link(o); o.location = sw(l['m'][0]); o.rotation_euler = sw(l['dir']).to_track_quat('-Z', 'Y').to_euler()
for l in D['lights']:
    if l['type'] == 'Directional':
        light('SUN', math.pi * l['shadow'], l, True, angle=.03); light('SUN', math.pi * (1 - l['shadow']), l, False)
    elif l['type'] == 'Point': light('POINT', 4 * math.pi ** 2 * l['range'] ** 2 / 25, l, False, shadow_soft_size=.5)
    else: light('SPOT', 4 * math.pi ** 2 * l['range'] ** 2 / 25, l, False, spot_size=math.radians(80), shadow_soft_size=.3)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = lin(D['back'])
if hasattr(w, 'cycles_visibility'): w.cycles_visibility.diffuse = False
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); col.objects.link(cam); sc.camera = cam; f, u = sw(D['fwd']), sw(D['up']); look = sw(D['look'])
zoom = float(sys.argv[5]) if len(sys.argv) > 5 else D['zoom']
if len(sys.argv) > 7: look = Vector((float(sys.argv[6]), float(sys.argv[7]), 0))
# the game's lens (Cafe.Core CameraLens); a zoom given here keeps the angle of view and moves the camera
fov = math.radians(D['fov']); dist = D['dist'] * zoom / D['zoom']; look = Vector((look.x, look.y, D['lookY']))
rt = f.cross(u); cam.matrix_world = Matrix(((rt.x, u.x, -f.x, look.x - f.x * dist), (rt.y, u.y, -f.y, look.y - f.y * dist), (rt.z, u.z, -f.z, look.z - f.z * dist), (0, 0, 0, 1)))
cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = fov; cam.data.clip_start = max(.05, min(1, dist * .02)); cam.data.clip_end = dist + 150
if os.environ.get('EYE'):   # EYE=x,y,z AT=x,y,z (Unity metres): stand somewhere and look, for close-ups with perspective. FOV in degrees
    e, a = [sw([float(v) for v in os.environ[k].split(',')]) for k in ('EYE', 'AT')]; cam.data.type = 'PERSP'; cam.data.angle = math.radians(float(os.environ.get('FOV', 50))); cam.data.clip_start = .05
    cam.matrix_world = Matrix.Translation(e) @ (a - e).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
sc.render.engine = 'CYCLES'; c = sc.cycles; c.samples = int(os.environ.get("SAMPLES", 24)); c.use_denoising = True; c.max_bounces = 0; c.transparent_max_bounces = 8; sc.render.resolution_x, sc.render.resolution_y = W, HT; sc.view_settings.view_transform = 'Standard'
sc.render.filepath = os.path.abspath(sys.argv[2])
if not os.environ.get("ITEMS"): bpy.ops.render.render(write_still=True)


# ITEMS=folder with the scene "furniture": one see-through picture per thing the Shop sells, for its card (Resources/UI/Pics/item_<id>.png)
if os.environ.get('ITEMS') and 'names' in D:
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
if 'night' in D and not os.environ.get('PLAIN'):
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
