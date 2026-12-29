# Builds custom cafe people on the KayKit Rig_Medium skeleton (same bone names -> same animations).
import bpy, bmesh, math
from mathutils import Vector, Matrix

import os
K = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Game', 'Resources', 'Art', 'KayKit') + '/'
CH = K + 'Characters/'

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o not in before]

_actions = {}
def load_actions():
    if _actions: return _actions
    for f in ['Rig_Medium_General', 'Rig_Medium_MovementBasic', 'Rig_Medium_Simulation', 'Rig_Medium_Tools']:
        objs = import_fbx(CH + f + '.fbx')
        for o in objs: bpy.data.objects.remove(o, do_unlink=True)
    for a in bpy.data.actions:
        n = a.name.split('|')[-1]
        a.use_fake_user = True
        _actions.setdefault(n, a)
    return _actions

def new_armature(name='Rig_Medium'):
    objs = import_fbx(CH + 'Mannequin_Medium.fbx')
    arm = None
    for o in objs:
        if o.type == 'ARMATURE': arm = o
    for o in objs:
        if o.type == 'MESH': bpy.data.objects.remove(o, do_unlink=True)
    arm.name = name
    return arm

def bw(arm, bone):
    b = arm.data.bones[bone]
    return arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local

# ---------------------------------------------------------------- materials
_mats = {}
def mat(name, rgb, rough=0.85):
    key = name + str(rgb)
    if key in _mats: return _mats[key]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    c = tuple(pow(v / 255.0, 2.2) for v in rgb) + (1,)
    p.inputs['Base Color'].default_value = c
    p.inputs['Roughness'].default_value = rough
    m.diffuse_color = c
    _mats[key] = m
    return m

def hexc(h):
    return ((h >> 16) & 255, (h >> 8) & 255, h & 255)

# ---------------------------------------------------------------- primitives
PARTS = []

def _finish(o, bone, m, smooth=True, bevel=0.0, subdiv=0):
    if bevel > 0:
        md = o.modifiers.new('b', 'BEVEL'); md.width = bevel; md.segments = 3; md.limit_method = 'NONE'
    if subdiv:
        md = o.modifiers.new('s', 'SUBSURF'); md.levels = subdiv; md.render_levels = subdiv
    o.data.materials.append(m)
    if smooth:
        for p in o.data.polygons: p.use_smooth = True
    o['bone'] = bone
    PARTS.append(o)
    return o

def sphere(c, r, bone, m, seg=20, rot=(0, 0, 0), smooth=True):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=max(8, seg // 2), radius=1, location=c, rotation=rot)
    o = bpy.context.object
    o.scale = r if isinstance(r, (tuple, list)) else (r, r, r)
    return _finish(o, bone, m, smooth)

def box(c, size, bone, m, bevel=0.03, rot=(0, 0, 0), smooth=False):
    bpy.ops.mesh.primitive_cube_add(size=1, location=c, rotation=rot)
    o = bpy.context.object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    return _finish(o, bone, m, smooth=smooth, bevel=bevel)

def rbox(c, size, bone, m, sub=2, rot=(0, 0, 0)):
    """soft rounded box (subdivided cube)"""
    bpy.ops.mesh.primitive_cube_add(size=1, location=c, rotation=rot)
    o = bpy.context.object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    md = o.modifiers.new('b', 'BEVEL'); md.width = min(size) * 0.18; md.segments = 2; md.limit_method = 'NONE'
    return _finish(o, bone, m, smooth=True, subdiv=sub)

def _orient(a, b):
    d = Vector(b) - Vector(a)
    return (Vector(a) + Vector(b)) / 2, d.length, d.to_track_quat('Z', 'Y').to_euler()

def tube(a, b, r, bone, m, r2=None, seg=16, caps=True, smooth=True):
    """cylinder (or cone when r2 given) from a to b, with round caps"""
    c, L, e = _orient(a, b)
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=seg, radius=r, depth=L, location=c, rotation=e)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r, radius2=r2, depth=L, location=c, rotation=e)
    o = _finish(bpy.context.object, bone, m, smooth)
    if caps:
        sphere(a, r, bone, m, seg)
        sphere(b, r2 if r2 is not None else r, bone, m, seg)
    return o

def cyl(c, r, h, bone, m, seg=20, rot=(0, 0, 0), r2=None, smooth=True, bevel=0.0):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=seg, radius=r, depth=h, location=c, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r, radius2=r2, depth=h, location=c, rotation=rot)
    o = bpy.context.object
    if bevel:
        md = o.modifiers.new('b', 'BEVEL'); md.width = bevel; md.segments = 3; md.limit_method = 'ANGLE'
    return _finish(o, bone, m, smooth)

# ---------------------------------------------------------------- assembly
def assemble(arm, name):
    """apply modifiers, join every part into one skinned mesh parented to the armature"""

    dg = bpy.context.evaluated_depsgraph_get()
    objs = []
    for o in PARTS:
        bpy.ops.object.select_all(action='DESELECT')
        o.select_set(True); bpy.context.view_layer.objects.active = o
        for md in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=md.name)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        vg = o.vertex_groups.new(name=o['bone'])
        vg.add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
        objs.append(o)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    body = bpy.context.object
    body.name = name
    body.data.name = name
    # merge duplicate material slots (same material appended many times)
    seen = {}
    me = body.data
    remap = []
    uniq = []
    for i, m in enumerate(me.materials):
        if m.name not in seen:
            seen[m.name] = len(uniq); uniq.append(m)
        remap.append(seen[m.name])
    idx = [remap[p.material_index] for p in me.polygons]
    me.materials.clear()
    for m in uniq: me.materials.append(m)
    for p, k in zip(me.polygons, idx): p.material_index = k
    cloth_uv(body)
    # every bone gets a group so Unity's skin has them all
    for b in arm.data.bones:
        if b.name not in body.vertex_groups: body.vertex_groups.new(name=b.name)
    body.parent = arm
    body.matrix_parent_inverse = arm.matrix_world.inverted()
    md = body.modifiers.new('Armature', 'ARMATURE'); md.object = arm
    PARTS.clear()
    return body

TILE = 0.30   # one pattern picture covers this many of the person's own units

def cloth_uv(body):
    """Where the shirt pattern (OutfitArt.cs) lands: upright on the body, in rings around the arms."""
    me = body.data
    for l in list(me.uv_layers): me.uv_layers.remove(l)
    uv = me.uv_layers.new(name='UVMap').data
    names = {g.index: g.name for g in body.vertex_groups}
    for p in me.polygons:
        arm = 'arm' in names[me.vertices[p.vertices[0]].groups[0].group]
        side = abs(p.normal.x) > abs(p.normal.y)
        for i in p.loop_indices:
            x, y, z = me.vertices[me.loops[i].vertex_index].co
            if arm: u, v = (z if abs(p.normal.y) > abs(p.normal.z) else y), abs(x)
            else: u, v = (y if side else x), z
            uv[i].uv = (u / TILE + .5, v / TILE)

def pose(arm, action, frame):
    arm.animation_data_create()
    arm.animation_data.action = action
    if hasattr(arm.animation_data, 'action_slot') and action.slots:
        arm.animation_data.action_slot = action.slots[0]
    bpy.context.scene.frame_set(frame)
