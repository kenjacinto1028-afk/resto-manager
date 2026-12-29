import sys, math, bpy
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from chars import *
from styles import *
style = sys.argv[sys.argv.index('--') + 1]; out = sys.argv[sys.argv.index('--') + 2]
reset()
acts = load_actions()
R = K + 'Restaurant/'
def prop(f, loc, rz=0, s=1.0):
    objs = import_fbx(f)
    for o in objs:
        if o.parent is None:
            o.location = loc; o.rotation_euler[2] = rz; o.scale = (s * o.scale[0], s * o.scale[1], s * o.scale[2])
    return objs
# floor
bpy.ops.mesh.primitive_plane_add(size=30); fl = bpy.context.object
fl.data.materials.append(mat('Floor', (226, 205, 176)))
S = 1.0  # props are authored at 1 unit = 1 m; characters ~2.2 tall
prop(R + 'table_round_A_small_decorated.fbx', (2.3, 0.6, 0))
prop(R + 'chair_A.fbx', (3.3, 0.6, 0), -math.pi / 2)
prop(R + 'stove_single.fbx', (0.25, 1.35, 0), math.pi / 2)
SIT = (3.25, 0.6, 0)
poses = [('Idle_A', 10), ('Waving', 22), ('Working_A', 12), ('Idle_B', 30), ('Sit_Chair_Idle', 20)]
spots = [(-3.0, -0.2, 0), (-1.6, -0.7, 0), (-0.75, 1.35, 0), (0.6, -1.0, 0), SIT]
rots = [-0.9, -0.3, 1.5708, -0.75, 0]
for i, p in enumerate(CAST):
    arm = new_armature('Rig_Medium')
    STYLES[style](p)
    body = assemble(arm, p['name'])
    a, f = poses[i]
    pose(arm, acts[a], f)
    e = bpy.data.objects.new('spot', None); sc0 = bpy.context.scene; sc0.collection.objects.link(e)
    e.location = spots[i]; e.rotation_euler[2] = rots[i]
    if a == 'Sit_Chair_Idle':
        e.rotation_euler[2] = -math.pi / 2; e.location = SIT
    arm.parent = e
    sc0.frame_set(f)
sc = bpy.context.scene
# KayKit chairs/table are scaled ~1:1 to the mannequin in game (0.8 both), so compare at the same scale
for o in bpy.data.objects:
    pass
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 8.2
cam.rotation_euler = (math.radians(58), 0, math.radians(-35))
import mathutils
d = cam.rotation_euler.to_matrix() @ mathutils.Vector((0, 0, 1))
cam.location = mathutils.Vector((-0.2, 0.1, 1.0)) + d * 20
sc.camera = cam
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-60)); sun.data.energy = 3.2; sun.data.angle = 0.2
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.75, 0.82, 0.95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.9
sc.render.engine = 'CYCLES'; sc.cycles.samples = 48; sc.cycles.use_denoising = True; sc.cycles.device = 'CPU'
sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = 1400; sc.render.resolution_y = 860; sc.render.filepath = out
bpy.ops.render.render(write_still=True)
