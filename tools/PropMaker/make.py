"""Builds the models. python3 make.py <file> [names...] [options]
  <file>     dishes_*.py / buttons.py / machines.py ... : any file here with a MODELS = {'name': function} table and FOLDER, SCALE, ICONS
  --sheet out.png   one picture with all of them in a grid, for checking the look (nothing is written to the game)
  --export          write Art/Own/<FOLDER>/<name>.fbx (and the icon picture when the file sets ICONS)
A function takes nothing and returns a finished P."""
import sys, os, importlib, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

args = sys.argv[1:]
sheet = args[args.index('--sheet') + 1] if '--sheet' in args else None
doexp = '--export' in args
names = [a for a in args[1:] if not a.startswith('--') and a != sheet]
if not os.path.exists(PALETTE): write_palette()
mod = importlib.import_module(args[0].replace('.py', ''))
names = names or list(mod.MODELS)
LIMIT = getattr(mod, 'LIMIT', 3000)
if sheet:
    clear()
    n = len(names); cols = math.ceil(math.sqrt(n * 1.5)); rows = math.ceil(n / cols)
    objs = []
    for k in names:
        o = mod.MODELS[k]().finish(k); objs.append(o)
        t = tris(o); print(f'{k}: {t} triangles' + ('  TOO MANY' if t > LIMIT else ''))
    size = max(max(b[i] - a[i] for i in range(3)) for a, b in map(bounds, objs)) * 1.15
    for i, o in enumerate(objs):
        a, b = bounds(o)
        o.location = ((i % cols) * size - (a[0] + b[0]) / 2, -(i // cols) * size * 1.05 - (a[1] + b[1]) / 2, 0)
    g = bpy.data.meshes.new('g'); W = size * (cols + 6); g.from_pydata([(-W, -W, -.002), (W, -W, -.002), (W, W, -.002), (-W, W, -.002)], [], [(0, 1, 2, 3)])
    go = bpy.data.objects.new('g', g); bpy.context.scene.collection.objects.link(go)
    m = bpy.data.materials.new('g'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.75, .62, .45, 1); g.materials.append(m)
    H = max(bounds(o)[1][2] for o in objs)
    studio((1500, int(1500 * rows / cols * .92) + 60), (-size / 2, -(rows - 1) * size * 1.05 - size / 2, 0), ((cols - .5) * size, size / 2, H), transparent=False, samples=16, pitch=48, yaw=0)
    shoot(os.path.abspath(sheet))
    print('order (left to right, top to bottom):', ', '.join(names))
if doexp:
    for k in names:
        clear()
        o = mod.MODELS[k]().finish(k, getattr(mod, 'SCALE', 1.0))
        t = tris(o); print(f'{k}: {t} triangles' + ('  TOO MANY' if t > LIMIT else ''))
        export(o, mod.FOLDER, k)
        if getattr(mod, 'ICONS', None):
            if getattr(mod, 'PICTURE', None):   # the picture uses other colours than the model (parts the game paints)
                keep = {a: getattr(mod, a) for a in mod.PICTURE}; [setattr(mod, a, b) for a, b in mod.PICTURE.items()]
                clear(); o = mod.MODELS[k]().finish(k, mod.SCALE); [setattr(mod, a, b) for a, b in keep.items()]
            icon(o, os.path.join(HERE, '..', '..', 'Assets', '_Game', 'Resources', mod.ICONS, k + '.png'), 256)
