"""Checks that every model named in scene_dressing.json and every sound named in the Unity scripts
exists in Assets/_Game/Resources. Run: python3 tools/AssetCheck/check_assets.py  (exit code 1 on a problem)."""
import json, os, re, sys
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
res = os.path.join(root, 'Assets', '_Game', 'Resources')
fails = 0
def has(path_no_ext, exts):
    return any(os.path.isfile(os.path.join(res, path_no_ext + e)) for e in exts)
d = json.load(open(os.path.join(res, 'Art', 'scene_dressing.json')))
sizes = json.load(open(os.path.join(res, 'Art', 'model_sizes.json')))['models']
models = sorted({it['model'] for it in d['items'] if 'model' in it})
for m in models:
    if not has('Art/KayKit/' + m, ['.fbx']): print('MISSING model', m); fails += 1
    if m not in sizes: print('NO SIZE for', m); fails += 1
for it in d['items']:
    if 'prim' in it and it['prim'] != 'box': print('UNKNOWN prim', it); fails += 1
    for f in (it.get('when') or '').split('|'):
        if f and f not in {'roof','sign','fryer','nofryer','lemonade','table2','specials','rival'}: print('UNKNOWN flag', f); fails += 1
for pack, tex in [('Restaurant','restaurantbits_texture'),('Furniture','furniturebits_texture'),('City','citybits_texture')]:
    if not has(f'Art/KayKit/{pack}/{tex}', ['.png']): print('MISSING texture', pack); fails += 1
# every "Audio/..." string in the Unity scripts must exist
scripts = os.path.join(root, 'Assets', '_Game', 'Scripts', 'Unity')
names = set()
for dp, _, fs in os.walk(scripts):
    for f in fs:
        if f.endswith('.cs'):
            src = open(os.path.join(dp, f)).read()
            names |= set(re.findall(r'Play\("([a-z0-9_]+)"', src))                  # one-shot sounds and jingles
            names |= set(re.findall(r'Folder \+ "([a-z0-9_]+)"', src))              # loops (ambience, sizzle)
            names |= set(re.findall(r'Snd\("([a-z0-9_]+)"', src))                    # DebugHud sounds
            names |= set(re.findall(r'return "((?:morning|day|evening|night)_[a-z0-9_]+)"', src))  # music
audio_files = {os.path.splitext(f)[0] for dp, _, fs in os.walk(os.path.join(res, 'Audio')) for f in fs if f.endswith(('.ogg', '.wav'))}
for n in sorted(names):
    if n not in audio_files: print('MISSING sound', n); fails += 1
# every people model named in CharacterLooks.cs must exist in Art/People
looks = open(os.path.join(scripts, 'Views', 'CharacterLooks.cs')).read()
people = set(re.findall(r'Model = "([A-Za-z_]+)"', looks)) | set(re.findall(r'"(Guest_[A-Za-z]+)"', looks))
for m in sorted(people):
    if not has('Art/People/' + m, ['.fbx']): print('MISSING people model', m); fails += 1
print(f'People models: {len(people)}')
# step 4.7b: every uniform needs its model (named in StyleLooks.cs) and its picture (UI/Style/<id>.png)
style = open(os.path.join(scripts, 'Views', 'StyleLooks.cs')).read()
uniforms = re.findall(r'U\(("u_[a-z]+"|StyleCatalog\.Classic), new UniformLook \{ Model = "([A-Za-z_]+)"', style)
catalog = open(os.path.join(root, 'Assets', '_Game', 'Scripts', 'Core', 'Style', 'StyleCatalog.cs')).read()
ids = re.findall(r'U\("(u_[a-z]+)"', catalog) + ['u_classic']
listed = {('u_classic' if i.startswith('StyleCatalog') else i.strip('"')): m for i, m in uniforms}
for i in sorted(ids):
    if i not in listed: print('NO LOOK for uniform', i); fails += 1; continue
    if not has('Art/People/' + listed[i], ['.fbx']): print('MISSING uniform model', listed[i]); fails += 1
    if not has('UI/Style/' + i, ['.png']): print('MISSING uniform picture', i); fails += 1
print(f'Uniforms: {len(ids)}')
print(f'Models: {len(models)}, sounds named in code: {len(names)}, problems: {fails}')
sys.exit(1 if fails else 0)
