"""Reads the animation clips out of the FBX files into a cache that FakeUnity.cs plays: python3 bones.py [cache folder]
Writes <folder>/bones.json (default folder: <system temp>/sceneshot). Does nothing if the cache is newer than every FBX.
Values are each bone's LOCAL position and rotation in Unity's axes (Unity mirrors X: position (-x,y,z), rotation (x,-y,-z,w)), 30 frames a second."""
import glob, json, os, sys, tempfile
H = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(H, '..', '..', 'Assets', '_Game', 'Resources', 'Art')
OUT = os.path.join(sys.argv[1] if len(sys.argv) > 1 else os.path.join(tempfile.gettempdir(), 'sceneshot'), 'bones.json')
PERSON = os.path.join(ART, 'People', 'Guest_Cap.fbx')   # every person has the same skeleton and rest pose
FILES = sorted(glob.glob(os.path.join(ART, 'KayKit', 'Characters', 'Rig_Medium_*.fbx'))) + glob.glob(os.path.join(ART, 'Own', 'Moves', 'Cafe_Moves.fbx'))
STAMP = [[os.path.basename(f), os.path.getmtime(f)] for f in FILES + [PERSON, os.path.abspath(__file__)]]
try:
    with open(OUT) as f:
        if json.loads(f.readline().rstrip(',\n') + '}')['stamp'] == STAMP: sys.exit(0)
except (OSError, ValueError, KeyError): pass

import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

def load(path):
    old = set(bpy.data.objects); olda = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in old]
    arm = next(o for o in new if o.type == 'ARMATURE')
    # Blender's import ties some bones (the hips) to their parent, which makes it drop their location keys: untie them all
    bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
    for bone in arm.data.edit_bones: bone.use_connect = False
    bpy.ops.object.mode_set(mode='OBJECT')
    return new, sorted(set(bpy.data.actions) - olda, key=lambda a: a.name), arm

def drop(new, actions):
    for o in new: bpy.data.objects.remove(o)
    for a in actions: bpy.data.actions.remove(a)

def local(m):
    p, q = m.translation, m.to_quaternion()
    return [round(v, 6) for v in (-p.x, p.y, p.z, q.x, -q.y, -q.z, q.w)]

new, actions, arm = load(PERSON)
bones = [b.name for b in arm.data.bones]   # parents come before their children
parents = [bones.index(b.parent.name) if b.parent else -1 for b in arm.data.bones]
rest = [local(b.parent.matrix_local.inverted() @ b.matrix_local if b.parent else b.matrix_local) for b in arm.data.bones]
drop(new, actions)

files, clips = {}, {}
for path in FILES:
    new, actions, arm = load(path)
    stem = os.path.splitext(os.path.basename(path))[0]; files[stem] = []
    fps = sc.render.fps / sc.render.fps_base
    arm.animation_data_create()
    for a in actions:
        for b in arm.pose.bones: b.matrix_basis.identity()
        arm.animation_data.action = a
        if getattr(a, 'slots', None): arm.animation_data.action_slot = a.slots[0]
        name = a.name.split('|')[-1]
        start, end = a.frame_range
        length = (end - start) / fps
        frames = []
        for i in range(int(round(length * 30)) + 1):
            t = start + i * fps / 30.0
            sc.frame_set(int(t), subframe=t - int(t))
            row = []
            for n, r in zip(bones, rest):
                b = arm.pose.bones.get(n)
                row += r if b is None else local(b.parent.matrix.inverted_safe() @ b.matrix if b.parent else b.matrix)
            frames.append(row)
        files[stem].append(name); clips[stem + '/' + name] = {'length': round(length, 6), 'frames': frames}
    drop(new, actions)

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT + '.part', 'w') as f:   # the first line holds the stamp, so the check above stays quick
    f.write('{"stamp":' + json.dumps(STAMP, separators=(',', ':')) + ',\n')
    f.write(json.dumps({'fps': 30, 'bones': bones, 'parents': parents, 'rest': rest, 'files': files, 'clips': clips}, separators=(',', ':'))[1:])
os.replace(OUT + '.part', OUT)
print('bones: %d clips -> %s' % (len(clips), OUT))
