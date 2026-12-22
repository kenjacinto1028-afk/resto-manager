import sys, bpy
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from chars import *
from styles import *
from uniforms import CREW, style_crew
args = sys.argv[sys.argv.index('--') + 1:]
style, outdir = args[:2]
names = args[2:] or ['Cook', 'Marco'] + [p['name'] for p in EXTRA + CREW]   # extra arguments = only these people
for n in names:
    spec = [p for p in CAST + EXTRA + CREW if p['name'] == n][0]
    reset(); import chars; chars._mats.clear()
    arm = new_armature('Rig_Medium')
    (style_crew if n.startswith('Crew_') else STYLES[style])(spec)
    body = assemble(arm, n)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True); body.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f'{outdir}/{n}.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
                             bake_anim=False, use_armature_deform_only=False, mesh_smooth_type='FACE', path_mode='STRIP',
                             apply_scale_options='FBX_SCALE_UNITS')
    print('OUT', n, len(body.data.vertices), [m.name for m in body.data.materials])
