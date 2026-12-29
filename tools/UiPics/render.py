"""Renders the UI pictures from models already in Resources/Art. See README.md."""
import math, os, re, sys, bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
ART = ROOT + '/Assets/_Game/Resources/Art/'
OUT = ROOT + '/Assets/_Game/Resources/UI/Pics/'
FILL = 0.85

# picture name -> (pack, model)
PROPS = {
    'burger': ('Restaurant', 'food_burger'),
    'dish_burger': ('Restaurant', 'food_burger'),
    'dish_wagyu_burger': ('Restaurant', 'food_burger'),
    'dish_soup_day': ('Restaurant', 'food_stew'),
    'crate': ('Restaurant', 'crate_tomatoes'),
    'armchair': ('Furniture', 'armchair_pillows'),
    'building': ('City', 'building_B'),
}
JOBS = {k: ('prop',) + v for k, v in PROPS.items()}
JOBS['cook'] = ('head', 'People', 'Cook')
JOBS['regular'] = ('head', 'People', 'Okafor')
for f in os.listdir(ART + 'People'):
    if f.endswith('.fbx'):
        JOBS['person_' + f[:-4].lower()] = ('head', 'People', f[:-4])
# the regulars who wear a guest model: same model and colours as on the street (CharacterLook.ForRegular)
COLOURS = {}
for who, model, rest in re.findall(r'case "(\w+)": return new CharacterLook \{ Model = "(Guest_\w+)"(.*?)\}',
                                   open(ROOT + '/Assets/_Game/Scripts/Unity/Views/CharacterLooks.cs', encoding='utf-8').read()):
    JOBS['person_' + who] = ('head', 'People', model)
    COLOURS['person_' + who] = dict(re.findall(r'(\w+) = Hex\(0x(\w{6})\)', rest))


def paint(colours):
    for m in bpy.data.materials:
        c = colours.get(m.name.split('.')[0])
        p = c and m.use_nodes and m.node_tree.nodes.get('Principled BSDF')
        if p:
            rgb = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
            p.inputs['Base Color'].default_value = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in rgb] + [1]


def load(pack, name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    folder = 'People/' if pack == 'People' else 'KayKit/' + pack + '/'
    bpy.ops.import_scene.fbx(filepath=ART + folder + name + '.fbx')
    if pack == 'People':   # step 12.3: with the small smile everybody has in the game
        body = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=ART + 'Own/Wear/calm_head.fbx')
        for o in set(bpy.data.objects) - body:
            o.scale = [v / 0.8 for v in o.scale]
            for s in o.material_slots:
                s.material.use_nodes = True
                n = s.material.node_tree
                t = n.nodes.new('ShaderNodeTexImage')
                t.image = bpy.data.images.load(ART + 'Own/palette.png')
                n.links.new(t.outputs[0], n.nodes['Principled BSDF'].inputs['Base Color'])
        return
    tex = bpy.data.images.load(ART + 'KayKit/%s/%sbits_texture.png' % (pack, pack.lower()))
    for m in bpy.data.materials:
        m.use_nodes = True
        nodes = m.node_tree
        p = nodes.nodes.get('Principled BSDF')
        if not p:
            continue
        for link in list(p.inputs['Base Color'].links):
            nodes.links.remove(link)
        t = nodes.nodes.new('ShaderNodeTexImage')
        t.image = tex
        nodes.links.new(t.outputs[0], p.inputs['Base Color'])
        p.inputs['Roughness'].default_value = 0.8
        p.inputs['Metallic'].default_value = 0


def vertices():
    dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    for o in bpy.data.objects:
        if o.type != 'MESH' or o.hide_render:
            continue
        e = o.evaluated_get(dg)
        mesh = e.to_mesh()
        pts += [e.matrix_world @ v.co for v in mesh.vertices]
        e.to_mesh_clear()
    return pts


def lower_arms():
    """Bring T-pose arms down so they stay out of the portrait."""
    for arm in [o for o in bpy.data.objects if o.type == 'ARMATURE']:
        arm.animation_data_clear()
        for side in 'lr':
            b = arm.pose.bones.get('upperarm.' + side)
            if not b:
                continue
            bpy.context.view_layer.update()
            m = arm.matrix_world @ b.matrix
            have = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
            out = 1 if m.translation.x > 0 else -1
            turn = have.rotation_difference(Vector((0.35 * out, 0, -1)).normalized()).to_matrix().to_4x4()
            pivot = m.translation.copy()
            from mathutils import Matrix
            new = Matrix.Translation(pivot) @ turn @ Matrix.Translation(-pivot) @ m
            b.matrix = arm.matrix_world.inverted() @ new


def neck_height():
    for arm in [o for o in bpy.data.objects if o.type == 'ARMATURE']:
        b = arm.pose.bones.get('head')
        if b:
            return (arm.matrix_world @ b.head).z
    return None


def render(name):
    kind, pack, model = JOBS[name]
    load(pack, model)
    paint(COLOURS.get(name, {}))
    head = kind == 'head'
    if head:
        lower_arms()
    bpy.context.view_layer.update()
    pts = vertices()
    scene = bpy.context.scene
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c'))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = 'ORTHO'
    cam.rotation_euler = (math.radians(78 if head else 60), 0, math.radians((50 if name in COLOURS and 'Ponytail' in model else 24) if head else 30))
    R = cam.rotation_euler.to_matrix()
    u, v, d = R @ Vector((1, 0, 0)), R @ Vector((0, 1, 0)), R @ Vector((0, 0, 1))
    fit = pts
    if head:
        neck = neck_height()
        top = max(p.z for p in pts)
        fit = [p for p in pts if p.z >= neck]
    us = [p.dot(u) for p in fit]
    vs = [p.dot(v) for p in fit]
    du, dv = max(us) - min(us), max(vs) - min(vs)
    cu, cv = (max(us) + min(us)) / 2, (max(vs) + min(vs)) / 2
    if head:
        # head fills most of the frame; the shoulders run off the bottom edge
        scale = max(du / FILL, dv / 0.76)
        cv = max(vs) + 0.05 * scale - scale / 2
    else:
        scale = max(du, dv) / FILL
    far = max(p.length for p in pts) * 4 + 5
    cam.location = u * cu + v * cv + d * far
    cam.data.clip_end = far * 3
    cam.data.ortho_scale = scale

    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN'))
    scene.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(46), 0, math.radians(-12))
    sun.data.energy = 2.2
    sun.data.angle = 0.6
    world = bpy.data.worlds.new('w')
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes['Background']
    bg.inputs[0].default_value = (0.9, 0.92, 1, 1)
    bg.inputs[1].default_value = 0.75
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 48
    scene.cycles.use_denoising = True
    scene.render.film_transparent = True
    scene.view_settings.view_transform = 'Standard'
    scene.render.threads_mode = 'FIXED'
    scene.render.threads = 1
    scene.render.resolution_x = scene.render.resolution_y = 256
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.filepath = OUT + name + '.png'
    bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    names = sys.argv[1:] or sorted(JOBS)
    for n in names:
        render(n)
