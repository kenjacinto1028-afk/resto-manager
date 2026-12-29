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
own = json.load(open(os.path.join(res, 'Art', 'Own', 'sizes.json')))   # step 6.2: our own models (tools/PropMaker)
def model_file(m): return 'Art/' + m if m.startswith('Own/') else 'Art/KayKit/' + m
models = sorted({it['model'] for it in d['items'] if 'model' in it})
for m in models:
    if not has(model_file(m), ['.fbx']): print('MISSING model', m); fails += 1
    if m not in sizes and m not in own: print('NO SIZE for', m); fails += 1
for it in d['items']:
    if 'prim' in it and it['prim'] != 'box': print('UNKNOWN prim', it); fails += 1
    for f in (it.get('when') or '').split('|'):
        if f and f not in {'roof','sign','fryer','nofryer','lemonade','table2','specials','rival'}: print('UNKNOWN flag', f); fails += 1
for pack, tex in [('Restaurant','restaurantbits_texture'),('Furniture','furniturebits_texture'),('City','citybits_texture')]:
    if not has(f'Art/KayKit/{pack}/{tex}', ['.png']): print('MISSING texture', pack); fails += 1
for t in sorted({it['tex'] for it in d['items'] if 'tex' in it}):
    if not has('Art/Own/Textures/' + t, ['.png']): print('MISSING ground texture', t); fails += 1
# step 6.2: every own model and wall/floor texture named in the scripts, and a model and a picture for every dish on the menu
named, code = set(), ''
for dp, _, fs in os.walk(os.path.join(root, 'Assets', '_Game', 'Scripts', 'Unity')):
    for f in fs:
        if f.endswith('.cs'): code += open(os.path.join(dp, f)).read()
named = {'Own/' + n for n in re.findall(r'"Own/([A-Za-z]+/[a-z0-9_]+)"', code)} | {'Own/' + n for n in re.findall(r'\bOwn\("([A-Za-z]+/[a-z0-9_]+)"', code)}
for n in sorted(named):
    if n.endswith('_'): continue   # the rest of the name is added in code
    if not has('Art/' + n, ['.fbx']): print('MISSING own model', n); fails += 1
for t in sorted(set(re.findall(r'"(brick|panels|planks|wall_tiles|kitchen_floor|grass|paving|patio|plaster)"', code))):
    if not has('Art/Own/Textures/' + t, ['.png']): print('MISSING texture', t); fails += 1
rules = open(os.path.join(root, 'Assets', '_Game', 'Scripts', 'Core', 'Rules', 'Catalog.cs')).read()
rules += open(os.path.join(root, 'Assets', '_Game', 'Scripts', 'Core', 'City', 'CityGoods.cs')).read()   # step 9.3: the cities' dishes
rules += open(os.path.join(root, 'Assets', '_Game', 'Scripts', 'Core', 'Trips', 'TripCatalog.cs')).read()   # step 11.3: the rare dishes
dishes = json.load(open(os.path.join(root, 'tools', 'AssetCheck', 'dishes.json')))
for i in dishes:
    if '"' + i + '"' not in rules: print('dishes.json names a dish the game does not have', i); fails += 1
    if not has('Art/Own/Food/' + i, ['.fbx']): print('MISSING dish model', i); fails += 1
    if not has('UI/Dishes/' + i, ['.png']): print('MISSING dish picture', i); fails += 1
print(f'Own models named in code: {len(named)}, dishes: {len(dishes)}')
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
# step 12.8: every sound CitySounds names must exist in its own folder (beds, traffic, water, calls, street people)
table = open(os.path.join(root, 'Assets', '_Game', 'Scripts', 'Core', 'City', 'CitySounds.cs')).read()
city_sounds = {('Ambience', n) for n in re.findall(r'\b(?:Day|Night|Water) = "([a-z0-9_]+)"', table)}
city_sounds |= {('Ambience', n) for n in re.findall(r'TrafficLoop = "([a-z0-9_]+)"', table)}
city_sounds |= {('Calls', n) for n in re.findall(r'\bC\("([a-z0-9_]+)"', table)}
for folder, field in (('Spots', 'Spots'), ('Sfx', 'StreetSfx')):
    listed_here = re.search(r'string\[\] ' + field + r' = \{([^}]*)\}', table).group(1)
    city_sounds |= {(folder, n) for n in re.findall(r'"([a-z0-9_]+)"', listed_here)}
for folder, n in sorted(city_sounds):
    if not has(f'Audio/{folder}/{n}', ['.ogg', '.wav']): print('MISSING city sound', folder + '/' + n); fails += 1
print(f'City sounds: {len(city_sounds)}')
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
