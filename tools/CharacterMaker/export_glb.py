import sys, bpy
sys.path.insert(0, __import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from chars import *
from styles import *
import chars
style, outdir = sys.argv[sys.argv.index('--') + 1:][:2]
for n in ['Cook', 'Marco'] + [p['name'] for p in EXTRA]:
    spec = [p for p in CAST + EXTRA if p['name'] == n][0]
    reset(); chars._mats.clear()
    arm = new_armature('Rig_Medium'); STYLES[style](spec); body = assemble(arm, n)
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    body.select_set(True)
    bpy.ops.export_scene.gltf(filepath=f'{outdir}/{n}.glb', use_selection=True, export_animations=False)
