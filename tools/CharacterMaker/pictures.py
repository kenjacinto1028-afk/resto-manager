"""Step 4.7b: renders the uniforms.  python pictures.py -- one <png folder> [Name...]   (256 px shop pictures, see-through)
or  python pictures.py -- all <file.png> [samples]   (everyone in two rows, for a look)"""
import sys, math, os, bpy, mathutils
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from chars import *
from styles import *
from uniforms import *
import chars
args = sys.argv[sys.argv.index('--') + 1:]
IDS = {p['name']: 'u_' + p['name'][5:].lower() for p in CREW}; IDS['Cook'] = 'u_classic'
cook = [p for p in CAST if p['name'] == 'Cook'][0]
def build(p): (style_toy if p['name'] == 'Cook' else style_crew)(p)
def stage(cx, cz, scale, w, h, samples):
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = scale; cam.rotation_euler = (math.radians(74), 0, 0)
    cam.location = mathutils.Vector((cx, 0, cz)) + cam.rotation_euler.to_matrix() @ mathutils.Vector((0, 0, 20))
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(48), math.radians(8), math.radians(-35)); sun.data.energy = 3.0; sun.data.angle = 0.25
    wd = bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True
    bg = wd.node_tree.nodes['Background'].inputs; bg[0].default_value = (0.85, 0.88, 0.95, 1); bg[1].default_value = 0.9
    sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x = w; sc.render.resolution_y = h
    return sc
def person(p, acts, x, y=0.0, frame=10, turn=-0.42):
    arm = new_armature('Rig_Medium'); build(p); assemble(arm, p['name']); pose(arm, acts['Idle_A'], frame)
    e = bpy.data.objects.new('spot', None); bpy.context.scene.collection.objects.link(e)
    e.location = (x, y, 0); e.rotation_euler[2] = turn; arm.parent = e
if args[0] == 'one':
    for p in [cook] + CREW:
        if len(args) > 2 and p['name'] not in args[2:]: continue
        reset(); chars._mats.clear(); chars._actions.clear()
        person(p, load_actions(), 0)
        sc = stage(0, 1.22, 2.62, 256, 256, 24); sc.frame_set(10); sc.render.film_transparent = True
        sc.render.image_settings.color_mode = 'RGBA'; sc.render.filepath = os.path.join(args[1], IDS[p['name']] + '.png')
        bpy.ops.render.render(write_still=True)
else:
    reset(); acts = load_actions(); ps = CREW
    for i, p in enumerate(ps):
        row, col = divmod(i, 6)
        person(p, acts, (col - 2.5) * 1.5, row * 4.2, 8 + i * 3)
    bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(mat('Floor', (240, 226, 204)))
    sc = stage(0, 1.75, 9.4, 1800, 1050, int(args[2]) if len(args) > 2 else 12); sc.frame_set(10); sc.render.filepath = args[1]
    bpy.ops.render.render(write_still=True)
