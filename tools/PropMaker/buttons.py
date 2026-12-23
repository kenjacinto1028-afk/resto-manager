"""Pictures for the 8 bottom-bar buttons: python3 buttons.py [names...]  ->  Assets/_Game/Resources/UI/Buttons/<name>.png (256 x 256, see-through).
Made from models that are already in the game, so the buttons match the world."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _hexlin
from mathutils import Matrix
RES = os.path.join(HERE, '..', '..', 'Assets', '_Game', 'Resources')
ART = os.path.join(RES, 'Art')
COOK = dict(Skin=0xF2C9A0, Hair=0x4A3326, Top=0xFFFFFF, Bottom=0x3F5A8A, Shoes=0x3A3A3A, Hat=0xFFFFFF, Apron=0x3FA796, Accent=0xE2574C)
OKAFOR = dict(Skin=0x6E4630, Hair=0xC9C4BE, Top=0xA78BCA, Bottom=0x5A4E6E, Shoes=0x3A3A3A, Accent=0xE07A5F)
WHAT = {'food': ('Own/Food/burger', None, {}), 'stock': ('KayKit/Restaurant/crate_tomatoes', 'Restaurant/restaurantbits', {}), 'team': ('People/Cook', COOK, dict(pitch=80, yaw=18)),
        'build': ('KayKit/Furniture/armchair', 'Furniture/furniturebits', dict(yaw=-28)), 'guests': ('People/Okafor', OKAFOR, dict(pitch=80, yaw=18)),
        'town': ('KayKit/City/building_B', 'City/citybits', dict(pitch=66)), 'money': ('Own/Machines/till', None, {}), 'goals': ('Own/Props/trophy', None, {})}


def paint(m, colour=None, image=None):
    m.use_nodes = True
    n = m.node_tree
    pr = n.nodes.get('Principled BSDF') or n.nodes.new('ShaderNodeBsdfPrincipled')
    for l in list(pr.inputs['Base Color'].links): n.links.remove(l)
    pr.inputs['Roughness'].default_value = .55
    if image:
        q = n.nodes.new('ShaderNodeTexImage'); q.image = bpy.data.images.load(image, check_existing=True); q.interpolation = 'Closest' if 'palette' in image else 'Linear'
        n.links.new(q.outputs[0], pr.inputs['Base Color'])
    else: pr.inputs['Base Color'].default_value = _hexlin(colour)


for name in sys.argv[1:] or WHAT:
    path, look, view = WHAT[name]
    clear()
    bpy.ops.import_scene.fbx(filepath=os.path.join(ART, path + '.fbx'))
    for a in [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']:   # arms down
        for b in a.pose.bones:
            if b.name.startswith('upperarm'):
                bpy.context.view_layer.update()
                w = a.matrix_world @ b.matrix; side = 1 if w.translation.x > 0 else -1
                turn = Matrix.Translation(w.translation) @ Matrix.Rotation(side * math.radians(68), 4, 'Y') @ Matrix.Translation(-w.translation)
                b.matrix = a.matrix_world.inverted() @ turn @ w
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    parts = []
    for o in [o for o in bpy.context.scene.objects if o.type == 'MESH']:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        parts.append(bpy.data.objects.new('p', me))
    for o in list(bpy.context.scene.objects): bpy.data.objects.remove(o)
    for o in parts: bpy.context.scene.collection.objects.link(o); o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    for s in o.material_slots:
        m, part = s.material, s.material.name.split('.')[0].split('_')[0]
        if isinstance(look, dict): paint(m, look.get(part, {'Eyes': 0x2A2020, 'Cheek': 0xE99A8B}.get(part, 0xFFFFFF)))
        else: paint(m, image=os.path.join(ART, 'KayKit', look + '_texture.png') if look else PALETTE)
    if 'People' in path:   # head and shoulders: a small button has no room for legs
        top = max(v.co.z for v in o.data.vertices); bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, top * .36), plane_no=(0, 0, 1), clear_inner=True)
        bm.to_mesh(o.data); bm.free()
    icon(o, os.path.join(RES, 'UI', 'Buttons', name + '.png'), 256, **view)
    print(name, 'done')
