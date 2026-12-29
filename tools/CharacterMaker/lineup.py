import sys, math, bpy, mathutils
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from chars import *
from styles import *
style, out = sys.argv[sys.argv.index('--') + 1:][:2]
reset()
acts = load_actions()
names = ['Cook', 'Marco', 'Okafor', 'Dev', 'Pip', 'Sal', 'Critic', 'Musician'] + [p['name'] for p in EXTRA if p['name'].startswith('Guest_')]
sc = bpy.context.scene
for i, n in enumerate(names):
    spec = [p for p in CAST + EXTRA if p['name'] == n][0]
    arm = new_armature('Rig_Medium')
    STYLES[style](spec)
    assemble(arm, n)
    pose(arm, acts['Idle_A'], 8 + i * 3)
    e = bpy.data.objects.new('spot', None); sc.collection.objects.link(e)
    row, col = divmod(i, 8)
    e.location = (col * 1.35 - 4.7 + row * 0.6, row * 2.2, 0); e.rotation_euler[2] = -0.45
    arm.parent = e
sc.frame_set(10)
bpy.ops.mesh.primitive_plane_add(size=40); bpy.context.object.data.materials.append(mat('Floor', (226, 205, 176)))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
cam.data.type = 'ORTHO'; cam.data.ortho_scale = 11.5
cam.rotation_euler = (math.radians(62), 0, math.radians(-20))
d = cam.rotation_euler.to_matrix() @ mathutils.Vector((0, 0, 1))
cam.location = mathutils.Vector((0.3, 1.0, 1.1)) + d * 25
sc.camera = cam
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-60)); sun.data.energy = 3.2; sun.data.angle = 0.2
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.75, 0.82, 0.95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.9
sc.render.engine = 'CYCLES'; sc.cycles.samples = 40; sc.cycles.use_denoising = True
sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = 1600; sc.render.resolution_y = 820; sc.render.filepath = out
bpy.ops.render.render(write_still=True)
