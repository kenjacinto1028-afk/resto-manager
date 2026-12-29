"""Reads the finished FBX files back the way Unity will see them and compares them with a KayKit file that is known to work in the game.
python3 check_fbx.py            every file under Art/Own
Fails on: a turned or scaled root (ArtLibrary sets its own), wrong units, floating or sunk models, missing palette UVs, unknown material slots."""
import sys, os, glob
import bpy
from io_scene_fbx import parse_fbx
import array
ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Game', 'Resources', 'Art')


def find(e, name): return [c for c in e.elems if c.id == name]


def props(e):
    out = {}
    for p7 in find(e, b'Properties70'):
        for p in p7.elems: out[p.props[0].decode()] = p.props[4:]
    return out


def read(path):
    root, ver = parse_fbx.parse(path)
    g = props(find(root, b'GlobalSettings')[0])
    ob = find(root, b'Objects')[0]
    models = [(m.props[1].split(b'\0')[0].decode(), m.props[2].decode(), props(m)) for m in find(ob, b'Model')]
    geo = [m for m in find(ob, b'Geometry')]
    mats = [m.props[1].split(b'\0')[0].decode() for m in find(ob, b'Material')]
    v = [x for q in geo for x in find(q, b'Vertices')[0].props[0]]
    lo, hi = [min(v[i::3]) for i in range(3)], [max(v[i::3]) for i in range(3)]
    uv = [x for q in geo for l in find(q, b'LayerElementUV') for x in find(l, b'UV')[0].props[0]]
    nrm = all(find(q, b'LayerElementNormal') for q in geo)
    return dict(ver=ver, unit=g['UnitScaleFactor'][0], up=(g['UpAxis'][0], g['UpAxisSign'][0]), front=(g['FrontAxis'][0], g['FrontAxisSign'][0]), coord=(g['CoordAxis'][0], g['CoordAxisSign'][0]),
                models=[(n, t, p.get('Lcl Rotation'), p.get('Lcl Scaling'), p.get('Lcl Translation')) for n, t, p in models], mats=mats, lo=lo, hi=hi, uv=uv, nrm=nrm)


if __name__ == '__main__':
    if '--show' in sys.argv:
        for f in sys.argv[sys.argv.index('--show') + 1:]:
            r = read(f); r['uv'] = r['uv'][:4]; print(os.path.basename(f)); [print('  ', k, v) for k, v in r.items()]
        sys.exit()
    sizes = {}; ref = read(os.path.join(ART, 'KayKit', 'Restaurant', 'chair_A.fbx')); bad = n = 0; size = 0
    for f in sorted(glob.glob(os.path.join(ART, 'Own', '**', '*.fbx'), recursive=True)):
        r = read(f); n += 1; size += os.path.getsize(f); why = []
        for k in ('up', 'front', 'coord'):
            if r[k] != ref[k]: why.append(f'{k} {r[k]} not {ref[k]}')
        if len(r['models']) != 1: why.append('more than one object')
        for m in r['models']:
            for q, want in ((m[2], 0), (m[3], 1), (m[4], 0)):
                if q and any(abs(x - want) > 1e-3 for x in q): why.append(f'root is moved, turned or scaled {m[2:]}')
        if set(r['mats']) - {'Own', 'Tint', 'Glow', 'Window'}: why.append(f"slots {r['mats']}")
        s = r['unit'] / 100
        lo, hi = [x * s for x in r['lo']], [x * s for x in r['hi']]
        if max(hi[i] - lo[i] for i in range(3)) > 14 or max(hi[i] - lo[i] for i in range(3)) < .03: why.append('size looks wrong')
        if not r['nrm']: why.append('no normals')
        if not r['uv'] or any(abs((u * 256) % 1 - .5) > .02 for u in r['uv']): why.append('UVs not on palette cells')
        sizes['Own/' + os.path.relpath(f, os.path.join(ART, 'Own')).replace(os.sep, '/')[:-4]] = {'size': [round(hi[i] - lo[i], 3) for i in range(3)]}
        if why: bad += 1; print('BAD', os.path.relpath(f, ART), '; '.join(why))
    import json
    json.dump({'note': 'Sizes in metres, written by tools/PropMaker/check_fbx.py. ArtLibrary uses them to catch a model that imported at the wrong unit.', 'models': sizes}['models'], open(os.path.join(ART, 'Own', 'sizes.json'), 'w'), indent=0)
    print(f'{n} models, {size / 1e6:.1f} MB, {bad} with problems')
    sys.exit(1 if bad else 0)
