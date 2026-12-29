import bpy, bmesh, math
from mathutils import Vector
from chars import *

SKIN = [hexc(0xF2C9A0), hexc(0xD9A27A), hexc(0xA86F4C), hexc(0x6E4630)]
EYE = (40, 34, 38)
CHEEK = (240, 150, 140)

def cut_shell(o, keep):
    """delete vertices of mesh o (world coords, no rotation) where keep(v) is False"""
    bpy.context.view_layer.update()
    bm = bmesh.new(); bm.from_mesh(o.data)
    mw = o.matrix_world
    dead = [v for v in bm.verts if not keep(mw @ v.co)]
    bmesh.ops.delete(bm, geom=dead, context='VERTS')
    bm.to_mesh(o.data); bm.free()
    md = o.modifiers.new('sol', 'SOLIDIFY'); md.thickness = 0.02; md.offset = 1

# ------------------------------------------------------------------ shared limbs
def limbs(s, top, bottom, skin, shoes, armr, legr, handr, long_sleeve=True, blocky=False):
    for side, sx in (('l', 1), ('r', -1)):
        sh = (sx * 0.20, 0, 1.107); el = (sx * 0.454, 0.007, 1.107); wr = (sx * 0.72, 0, 1.107)
        if blocky:
            box(((sh[0] + el[0]) / 2, 0, 1.107), (0.27, armr * 2, armr * 2), 'upperarm.' + side, top, 0.02)
            box(((el[0] + wr[0]) / 2, 0, 1.107), (0.27, armr * 1.9, armr * 1.9), 'lowerarm.' + side, top if long_sleeve else skin, 0.02)
            box((sx * 0.80, 0, 1.107), (handr * 2, handr * 2, handr * 2), 'hand.' + side, skin, 0.02)
        else:
            tube(sh, el, armr, 'upperarm.' + side, top)
            tube(el, wr, armr * 0.92, 'lowerarm.' + side, top if long_sleeve else skin)
            sphere((sx * 0.79, 0, 1.105), (handr * 1.05, handr * 0.9, handr), 'hand.' + side, skin)
        hip = (sx * 0.171, 0, 0.47); kn = (sx * 0.171, -0.004, 0.29); an = (sx * 0.171, 0.01, 0.15)
        if blocky:
            box((hip[0], 0, 0.385), (legr * 2, legr * 2, 0.22), 'upperleg.' + side, bottom, 0.02)
            box((hip[0], 0, 0.20), (legr * 1.9, legr * 1.9, 0.18), 'lowerleg.' + side, bottom, 0.02)
            box((hip[0], -0.05, 0.055), (legr * 2.1, 0.30, 0.11), 'foot.' + side, shoes, 0.02)
        else:
            tube(hip, kn, legr, 'upperleg.' + side, bottom)
            tube(kn, an, legr * 0.95, 'lowerleg.' + side, bottom)
            rbox((hip[0], -0.055, 0.065), (legr * 2.0, 0.30, 0.13), 'foot.' + side, shoes, sub=2)

# ------------------------------------------------------------------ style A: toy (KayKit-like proportions)
def style_toy(p):
    skin, hair = mat('Skin', p['skin']), mat('Hair', p['hair'])
    top, bottom = mat('Top', p['top']), mat('Bottom', p['bottom'])
    shoes, eye = mat('Shoes', p['shoes']), mat('Eyes', EYE)
    hc = Vector((0, 0, 1.66)); hr = (0.40, 0.37, 0.38)
    sphere(hc, hr, 'head', skin, 28)
    for sx in (1, -1):
        x = 0.14 * sx; z = 1.67
        y = -hr[1] * math.sqrt(max(0, 1 - (x / hr[0]) ** 2 - ((z - hc.z) / hr[2]) ** 2)) + 0.012
        sphere((x, y, z), (0.04, 0.02, 0.055), 'head', eye, 12)
        sphere((0.24 * sx, -0.30, 1.585), (0.06, 0.02, 0.035), 'head', mat('Cheek', CHEEK), 10)
    # torso: pants (hips) + shirt (spine, chest)
    rbox((0, 0, 0.53), (0.50, 0.36, 0.26), 'hips', bottom)
    rbox((0, 0, 0.80), (0.52, 0.38, 0.42), 'spine', top)
    rbox((0, 0, 1.08), (0.56, 0.38, 0.34), 'chest', top)
    limbs(p, top, bottom, skin, shoes, 0.085, 0.10, 0.095, p.get('long', True))
    hair_and_hats(p, hc, hr, hair, 'toy')
    extras(p, hc, hr, 'toy')

# ------------------------------------------------------------------ style B: storybook (smaller head, more detail)
def style_story(p):
    skin, hair = mat('Skin', p['skin']), mat('Hair', p['hair'])
    top, bottom = mat('Top', p['top']), mat('Bottom', p['bottom'])
    shoes, eye = mat('Shoes', p['shoes']), mat('Eyes', EYE)
    hc = Vector((0, 0, 1.52)); hr = (0.25, 0.25, 0.29)
    sphere(hc, hr, 'head', skin, 28)
    tube((0, 0, 1.20), (0, 0, 1.32), 0.085, 'head', skin, caps=False)
    for sx in (1, -1):
        x = 0.085 * sx; z = 1.54
        y = -hr[1] * math.sqrt(max(0, 1 - (x / hr[0]) ** 2 - ((z - hc.z) / hr[2]) ** 2)) + 0.008
        sphere((x, y, z), (0.022, 0.012, 0.034), 'head', eye, 12)
        box((x, y - 0.005, z + 0.075), (0.07, 0.015, 0.018), 'head', hair, 0.006, rot=(0, -0.15 * sx, 0))
        sphere((0.25 * sx, 0.0, 1.52), (0.035, 0.05, 0.06), 'head', skin, 12)
        sphere((0.13 * sx, -0.19, 1.465), (0.04, 0.012, 0.025), 'head', mat('Cheek', CHEEK), 10)
    sphere((0, -0.255, 1.49), (0.035, 0.03, 0.035), 'head', skin, 12)
    # torso: tapered chest, belt line
    cyl((0, 0, 0.53), 0.25, 0.24, 'hips', bottom, 24, bevel=0.04)
    cyl((0, 0, 0.82), 0.255, 0.40, 'spine', top, 24, r2=0.27)
    cyl((0, 0, 1.08), 0.27, 0.30, 'chest', top, 24, r2=0.17, bevel=0.06)
    for o in PARTS[-3:]: o.scale = (1, 0.72, 1)
    limbs(p, top, bottom, skin, shoes, 0.065, 0.085, 0.07, p.get('long', True))
    hair_and_hats(p, hc, hr, hair, 'story')
    extras(p, hc, hr, 'story')

# ------------------------------------------------------------------ style C: chunky blocks
def style_block(p):
    skin, hair = mat('Skin', p['skin']), mat('Hair', p['hair'])
    top, bottom = mat('Top', p['top']), mat('Bottom', p['bottom'])
    shoes, eye = mat('Shoes', p['shoes']), mat('Eyes', EYE)
    hc = Vector((0, 0, 1.58)); hs = (0.56, 0.50, 0.52)
    box(hc, hs, 'head', skin, 0.05)
    for sx in (1, -1):
        box((0.13 * sx, -0.255, 1.60), (0.07, 0.02, 0.10), 'head', eye, 0.01)
        box((0.20 * sx, -0.255, 1.50), (0.09, 0.015, 0.045), 'head', mat('Cheek', CHEEK), 0.01)
    box((0, 0, 0.52), (0.50, 0.34, 0.24), 'hips', bottom, 0.03)
    box((0, 0, 0.80), (0.52, 0.36, 0.40), 'spine', top, 0.03)
    box((0, 0, 1.08), (0.56, 0.36, 0.32), 'chest', top, 0.03)
    limbs(p, top, bottom, skin, shoes, 0.08, 0.10, 0.09, p.get('long', True), blocky=True)
    # hair / hats as blocks
    h = p.get('hairstyle')
    hair_m = mat('Hair', p['hair'])
    if h != 'bald' and p.get('hat') != 'chef':
        box((0, 0.03, hc.z + hs[2] / 2 + 0.03), (hs[0] + 0.04, hs[1] + 0.02, 0.10), 'head', hair_m, 0.03)
        box((0, hs[1] / 2 + 0.01, hc.z + 0.05), (hs[0] + 0.04, 0.06, hs[2] * 0.85), 'head', hair_m, 0.02)
        box((0, -hs[1] / 2 - 0.005, hc.z + hs[2] / 2 - 0.05), (hs[0] + 0.02, 0.05, 0.10), 'head', hair_m, 0.02)
        if h == 'ponytail':
            box((0, hs[1] / 2 + 0.10, hc.z - 0.02), (0.14, 0.14, 0.34), 'head', hair_m, 0.03)
        if h == 'bun':
            box((0, 0.04, hc.z + hs[2] / 2 + 0.14), (0.18, 0.18, 0.14), 'head', hair_m, 0.03)
    hat = p.get('hat')
    white = mat('Hat', (250, 248, 240))
    if hat == 'chef':
        box((0, 0, hc.z + hs[2] / 2 + 0.04), (hs[0] + 0.03, hs[1] + 0.03, 0.12), 'head', white, 0.02)
        box((0, 0, hc.z + hs[2] / 2 + 0.24), (0.46, 0.42, 0.30), 'head', white, 0.05)
    if hat == 'cap':
        cm = mat('Hat', p['hatc'])
        box((0, 0, hc.z + hs[2] / 2 + 0.05), (hs[0] + 0.05, hs[1] + 0.05, 0.12), 'head', cm, 0.03)
        box((0, -hs[1] / 2 - 0.10, hc.z + hs[2] / 2 - 0.01), (0.40, 0.20, 0.03), 'head', cm, 0.01)
    if p.get('apron'):
        am = mat('Apron', p['apron'])
        box((0, -0.19, 0.70), (0.44, 0.03, 0.46), 'spine', am, 0.01)
        box((0, -0.19, 1.06), (0.30, 0.03, 0.24), 'chest', am, 0.01)
    if p.get('mustache'):
        box((0, -0.26, 1.49), (0.20, 0.03, 0.05), 'head', hair_m, 0.01)

# ------------------------------------------------------------------ shared hair, hats, extras (round styles)
def hair_and_hats(p, hc, hr, hair, kind):
    h = p.get('hairstyle'); hat = p.get('hat')
    big = (hr[0] * 1.07, hr[1] * 1.09, hr[2] * 1.07)
    if h == 'sides':   # bald on top: soft tufts from ear to ear around the back, and three combed-over strands
        for z, r, n, lo in ((.16, .27, 9, -.12), (-.12, .30, 9, -.02), (-.40, .24, 7, .32)):   # height, size, how many, how far to the front
            for i in range(n):
                a = lo + (math.pi - 2 * lo) * i / (n - 1); c = math.sqrt(max(0, 1 - z * z)) * (.93 if z < 0 else .9)
                sphere(hc + Vector((math.cos(a) * hr[0] * c, math.sin(a) * hr[1] * c, hr[2] * (z + (.05 if i % 2 else 0)))), (hr[0] * r * .8, hr[1] * r * .8, hr[2] * r), 'head', hair, 12)
        for y in (-.22, .02, .26):
            q = [Vector((math.sin(b) * hr[0] * 1.01, (y + .10 * math.sin(b)) * hr[1], math.sqrt(max(0, 1 - y * y)) * math.cos(b) * hr[2] * 1.01)) for b in (-.75, -.45, -.15, .15, .45, .75)]
            for u, v in zip(q, q[1:]): tube(hc + u, hc + v, hr[0] * .035, 'head', hair, seg=8)
    elif h != 'bald' and hat != 'chef':
        o = sphere(hc + Vector((0, 0.015, 0.02)), big, 'head', hair, 28)
        fz = hc.z + hr[2] * 0.42; bz = hc.z - hr[2] * 0.55
        def keep(v, fz=fz, bz=bz):
            t = (v.y - (hc.y - big[1])) / (2 * big[1])  # 0 front .. 1 back
            return v.z > fz + (bz - fz) * min(1, max(0, t * 1.4 - 0.1))
        cut_shell(o, keep)
        if h == 'ponytail':
            sphere(hc + Vector((0, hr[1] * 1.05, hr[2] * 0.15)), hr[0] * 0.28, 'head', hair, 16)
            tube(hc + Vector((0, hr[1] * 1.2, hr[2] * 0.05)), hc + Vector((0, hr[1] * 1.15, -hr[2] * 0.75)), hr[0] * 0.18, 'head', hair, r2=hr[0] * 0.08)
        if h == 'bun':
            sphere(hc + Vector((0, hr[1] * 0.35, hr[2] * 1.05)), hr[0] * 0.38, 'head', hair, 18)
        if h == 'curly':
            for i in range(9):
                a = i / 9 * math.tau
                sphere(hc + Vector((math.cos(a) * hr[0] * 0.8, math.sin(a) * hr[1] * 0.7 + 0.04, hr[2] * 0.75)), hr[0] * 0.3, 'head', hair, 12)
    if hat == 'chef':
        white = mat('Hat', (250, 248, 240))
        cyl(hc + Vector((0, 0, hr[2] * 0.95)), hr[0] * 0.98, hr[2] * 0.4, 'head', white, 24)
        sphere(hc + Vector((0, 0, hr[2] * 1.45)), (hr[0] * 1.05, hr[1] * 1.05, hr[2] * 0.55), 'head', white, 24)
        # a little hair peeking out on the back
        o = sphere(hc + Vector((0, 0.02, 0)), big, 'head', hair, 24)
        cut_shell(o, lambda v: v.y > hc.y + hr[1] * 0.25 and v.z > hc.z - hr[2] * 0.5)
    if hat == 'beanie':
        cm = mat('Hat', p['hatc'])
        o = sphere(hc + Vector((0, 0.01, 0.05)), (big[0] * 1.03, big[1] * 1.03, big[2] * 1.08), 'head', cm, 24)
        cut_shell(o, lambda v: v.z > hc.z + hr[2] * 0.30)
        cyl(hc + Vector((0, 0.01, hr[2] * 0.36)), big[0] * 1.04, hr[2] * 0.22, 'head', cm, 24, bevel=0.02)
        PARTS[-1].scale = (1, big[1] / big[0], 1)
        sphere(hc + Vector((0, 0.02, hr[2] * 1.15)), hr[0] * 0.17, 'head', cm, 12)
    if hat == 'cap':
        cm = mat('Hat', p['hatc'])
        o = sphere(hc + Vector((0, 0.01, 0.03)), (big[0] * 1.02, big[1] * 1.02, big[2] * 1.02), 'head', cm, 24)
        cut_shell(o, lambda v: v.z > hc.z + hr[2] * 0.35)
        cyl(hc + Vector((0, -hr[1] * 1.05, hr[2] * 0.42)), hr[0] * 0.55, 0.025, 'head', cm, 24, rot=(-0.15, 0, 0))
        PARTS[-1].scale = (1, 0.7, 1)

def extras(p, hc, hr, kind):
    if p.get('apron'):
        am = mat('Apron', p['apron'])
        if kind == 'toy':
            rbox((0, -0.18, 0.72), (0.44, 0.05, 0.48), 'spine', am, sub=1)
            rbox((0, -0.18, 1.05), (0.30, 0.05, 0.26), 'chest', am, sub=1)
        else:
            rbox((0, -0.19, 0.74), (0.36, 0.04, 0.46), 'spine', am, sub=1)
            rbox((0, -0.18, 1.04), (0.24, 0.04, 0.22), 'chest', am, sub=1)
    if p.get('mustache'):
        hm = mat('Hair', p['hair'])
        for sx in (1, -1):
            if kind == 'toy':
                sphere((0.06 * sx, -hr[1] - 0.005, hc.z - 0.1), (0.075, 0.03, 0.035), 'head', hm, 12, rot=(0, 0.3 * sx, 0))
            else:
                sphere((0.045 * sx, -hr[1] + 0.005, hc.z - 0.085), (0.05, 0.02, 0.022), 'head', hm, 12, rot=(0, 0.3 * sx, 0))
    if p.get('glasses'):
        gm = mat('Frame', EYE)   # not 'Eyes': those close when the person blinks
        for sx in (1, -1):
            z = hc.z + (0.01 if kind == 'toy' else 0.02)
            x = (0.14 if kind == 'toy' else 0.085) * sx
            r = 0.075 if kind == 'toy' else 0.05
            bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=0.01, location=(x, -hr[1] - 0.02, z), rotation=(math.pi / 2, 0, 0))
            from chars import _finish
            _finish(bpy.context.object, 'head', gm)
    if p.get('tie'):
        tm = mat('Accent', p['tie'])
        y = -0.20 if kind == 'toy' else -0.19
        box((0, y, 1.13), (0.07, 0.02, 0.07), 'chest', tm, 0.01)
        box((0, y, 0.96), (0.08, 0.02, 0.26), 'chest', tm, 0.01)
    if p.get('scarf'):
        sm = mat('Accent', p['scarf'])
        cyl((0, 0, 1.24), 0.24 if kind == 'toy' else 0.16, 0.08, 'chest', sm, 24, bevel=0.03)

STYLES = {'toy': style_toy, 'story': style_story, 'block': style_block}

CAST = [
    dict(name='Guest', skin=SKIN[0], hair=hexc(0x7A4A2B), hairstyle='ponytail', top=hexc(0xD9544F), bottom=hexc(0x3F5A8A), shoes=(245, 242, 235)),
    dict(name='Guest2', skin=SKIN[2], hair=hexc(0x2A2220), hairstyle='short', top=hexc(0x6BA370), bottom=hexc(0xC9B18A), shoes=hexc(0x5A4636), hat='cap', hatc=hexc(0xF0C24A)),
    dict(name='Cook', skin=SKIN[1], hair=hexc(0x2E2522), hairstyle='short', top=(250, 248, 240), bottom=hexc(0x33363D), shoes=hexc(0x2A2A2E), hat='chef', apron=hexc(0x8FB7D9), long=False),
    dict(name='Marco', skin=SKIN[1], hair=hexc(0x4A3326), hairstyle='short', top=hexc(0x5B84C9), bottom=hexc(0x6B6F78), shoes=hexc(0x5A3D2B), mustache=True, long=False),
    dict(name='Regular', skin=SKIN[3], hair=hexc(0x1E1A1A), hairstyle='bun', top=hexc(0xF0C24A), bottom=hexc(0x8A5A44), shoes=hexc(0x3A3A3A), glasses=True, scarf=hexc(0xC24A5A)),
]
EXTRA = [
    # generic guests: colours are set by the game, these are only preview colours
    dict(name='Guest_Short', skin=SKIN[0], hair=hexc(0x4A3326), hairstyle='short', top=hexc(0x8FB8F0), bottom=hexc(0x3F5A8A), shoes=(245, 242, 235)),
    dict(name='Guest_Ponytail', skin=SKIN[1], hair=hexc(0x7A4A2B), hairstyle='ponytail', top=hexc(0xF29A9A), bottom=hexc(0x3F5A8A), shoes=(245, 242, 235)),
    dict(name='Guest_Bun', skin=SKIN[2], hair=hexc(0x2A2220), hairstyle='bun', top=hexc(0xC6A6F0), bottom=hexc(0x6B6F78), shoes=hexc(0x3A3A3A)),
    dict(name='Guest_Curly', skin=SKIN[3], hair=hexc(0x1E1A1A), hairstyle='curly', top=hexc(0x9EDB8A), bottom=hexc(0xC9B18A), shoes=hexc(0x5A4636)),
    dict(name='Guest_Cap', skin=SKIN[1], hair=hexc(0x2A2220), hairstyle='short', top=hexc(0xF2C46D), bottom=hexc(0x3F5A8A), shoes=(245, 242, 235), hat='cap', hatc=hexc(0xD9544F)),
    dict(name='Guest_Beanie', skin=SKIN[0], hair=hexc(0xC98A4B), hairstyle='short', top=hexc(0x8FD3E8), bottom=hexc(0x33363D), shoes=hexc(0x3A3A3A), hat='beanie', hatc=hexc(0xE8A0C8)),
    dict(name='Guest_Sides', skin=SKIN[1], hair=hexc(0xBDB6AE), hairstyle='sides', top=hexc(0xB8D86B), bottom=hexc(0x6B6F78), shoes=hexc(0x5A4636)),
    # named people
    dict(name='Okafor', skin=SKIN[3], hair=hexc(0xC9C4BE), hairstyle='bun', top=hexc(0xA78BCA), bottom=hexc(0x5A4E6E), shoes=hexc(0x3A3A3A), glasses=True, scarf=hexc(0xE07A5F)),
    dict(name='Dev', skin=SKIN[2], hair=hexc(0x1E1A1A), hairstyle='short', top=(240, 244, 250), bottom=hexc(0x33363D), shoes=hexc(0x2A2A2E), tie=hexc(0x6C8EAD)),
    dict(name='Pip', skin=SKIN[0], hair=hexc(0xD9773F), hairstyle='curly', top=hexc(0x81B29A), bottom=hexc(0x8A5A44), shoes=hexc(0xF2C46D), scarf=hexc(0xF5D76E), long=False),
    dict(name='Sal', skin=SKIN[1], hair=hexc(0xD8D4CE), hairstyle='sides', top=hexc(0x8A5A3C), bottom=hexc(0x55504A), shoes=hexc(0x3A2A20), mustache=True, glasses=True),
    dict(name='Critic', skin=SKIN[0], hair=hexc(0x2A2220), hairstyle='short', top=hexc(0x8A8F98), bottom=hexc(0x44474F), shoes=hexc(0x1E1E22), glasses=True, scarf=hexc(0x8B2E3C)),
    dict(name='Musician', skin=SKIN[2], hair=hexc(0x2A2220), hairstyle='short', top=hexc(0xC98A5B), bottom=hexc(0x3F5A8A), shoes=hexc(0x5A3D2B), hat='beanie', hatc=hexc(0x3F7A6A)),
]
