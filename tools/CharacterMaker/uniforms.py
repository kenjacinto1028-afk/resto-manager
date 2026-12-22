"""Step 4.7b: the staff uniforms (Crew_*). Each is the toy-style person plus its own hat, apron and trimmings.
Colours here are only the preview (and picture) colours: the game sets them in StyleLooks.cs."""
from styles import *

W = (250, 247, 238)
def C(name, top, bottom, hat, apron, accent, skin=1, hair=0x2E2522, hairstyle='short', shoes=0x2A2A2E, long=False):
    h = lambda v: v if isinstance(v, tuple) else hexc(v)
    return dict(name=name, skin=SKIN[skin], hair=h(hair), hairstyle=hairstyle, top=h(top), bottom=h(bottom), shoes=h(shoes),
                hatc=h(hat), apronc=h(apron), accent=h(accent), long=long)

CREW = [
    C('Crew_Street', 0xD9544F, 0x3A4250, 0xD9544F, 0x3A4250, 0xF6EFE0, skin=2),
    C('Crew_Diner', W, 0x3A4250, W, 0xD6455A, 0xD6455A, skin=0, hair=0x7A4A2B, hairstyle='ponytail'),
    C('Crew_Barista', 0x3B3634, 0x4A4F5C, 0x3B3634, 0x3F7A5C, 0xC98A4B, skin=3, hair=0x1E1A1A, hairstyle='bun', long=True),
    C('Crew_Trattoria', W, 0x2F3A4F, 0xEBCF8E, W, 0xD0433F, skin=1, long=True),
    C('Crew_Taqueria', W, 0x5A3D2B, 0xE8743B, 0xE8743B, 0xF7CF4D, skin=2, hair=0x2A2220, hairstyle='ponytail'),
    C('Crew_Teahouse', 0xB8323A, 0x2B2B30, 0xB8323A, 0x2B2B30, 0xE9BE5A, skin=1, hair=0x1E1A1A, hairstyle='bun', long=True),
    C('Crew_Izakaya', 0x2F4A85, 0x2B2F3A, W, 0x23283A, W, skin=1, hair=0x1E1A1A, hairstyle='short', long=True),
    C('Crew_Farm', 0xF1DDB0, 0x4F78B0, 0xE8C878, 0x4F78B0, 0xD9544F, skin=0, hair=0xD9773F, hairstyle='ponytail', long=True),
    C('Crew_Cat', 0xFFF3DF, 0x8A6A74, 0xF29DB8, 0xF29DB8, 0xF4C152, skin=0, hair=0x4A3326, hairstyle='ponytail', long=True),
    C('Crew_Bistro', W, 0x26262B, 0x26262B, 0x26262B, 0x2E2E36, skin=3, hair=0x1E1A1A, hairstyle='short', long=True),
    C('Crew_Spooky', 0x3C2C52, 0x2A2436, 0x4A3170, 0xF08A2E, 0xF08A2E, skin=1, hair=0xBDB6AE, hairstyle='ponytail', long=True),
    C('Crew_Winter', 0xC93A3E, 0x3F5A46, 0xC93A3E, 0x3F7A56, W, skin=2, hair=0x2A2220, hairstyle='short', long=True),
]
HC = Vector((0, 0, 1.66)); HR = (0.40, 0.37, 0.38)

def ring(z, r, t, bone, m, y=0.015, sy=0.95, tilt=0.0):
    """a soft band around the head or neck (r = half width, t = half thickness)"""
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=t, major_segments=32, minor_segments=8, location=(0, y, z), rotation=(tilt, 0, 0))
    o = bpy.context.object; o.scale = (1, sy, 1)
    from chars import _finish
    return _finish(o, bone, m)

def dome(m, z0, grow=1.04, up=0.03, lift=1.0):
    """the top of the head covered by a cap from height z0 up"""
    o = sphere(HC + Vector((0, 0.012, up)), (HR[0] * 1.07 * grow, HR[1] * 1.09 * grow, HR[2] * 1.07 * grow * lift), 'head', m, 28)
    cut_shell(o, lambda v: v.z > z0)

def cone(z, r1, r2, h, bone, m, y=0.0, rot=(0, 0, 0), sy=1.0):
    o = cyl((0, y, z), r1, h, bone, m, 28, r2=r2, rot=rot); o.scale = (1, sy, 1); return o

def bib(m, wide=0.44, low=0.48):
    rbox((0, -0.18, 0.96 - low / 2), (wide, 0.05, low), 'spine', m, sub=1)
    rbox((0, -0.18, 1.05), (0.30, 0.05, 0.26), 'chest', m, sub=1)
    for sx in (1, -1): rbox((0.12 * sx, -0.175, 1.19), (0.05, 0.05, 0.14), 'chest', m, sub=1)

def waist(m, length=0.26, wide=0.48):
    """apron tied at the waist: a band all round and a panel hanging in front"""
    rbox((0, 0, 0.70), (0.555, 0.415, 0.07), 'spine', m, sub=1)
    rbox((0, -0.185, 0.70 - length / 2), (wide, 0.05, length), 'hips', m, sub=1)

def bow(m, z=1.17, s=1.0):
    for sx in (1, -1): cyl((0.062 * sx * s, -0.215, z), 0.055 * s, 0.10 * s, 'chest', m, 12, rot=(0, -sx * math.pi / 2, 0), r2=0.018 * s)
    sphere((0, -0.222, z), 0.026 * s, 'chest', m, 10)

def neckerchief(m):
    ring(1.235, 0.215, 0.045, 'chest', m, y=0.0, sy=0.80)
    cyl((0, -0.215, 1.15), 0.085, 0.03, 'chest', m, 3, rot=(math.pi / 2, math.pi, 0), smooth=False)

def button(m, x, z, r=0.02, bone='chest', y=-0.2): sphere((x, y, z), (r, 0.014, r), bone, m, 10)

def cuffs(m, r=0.1, x=0.66):
    for side, sx in (('l', 1), ('r', -1)):
        cyl((sx * x, 0, 1.107), r, 0.07, 'lowerarm.' + side, m, 16, rot=(0, math.pi / 2, 0), bevel=0.012)

def dress(p):
    n = p['name'][5:]
    hat, apron, acc, top = mat('Hat', p['hatc']), mat('Apron', p['apronc']), mat('Accent', p['accent']), mat('Top', p['top'])
    crown = HC.z + HR[2]
    if n == 'Street':
        dome(hat, HC.z + HR[2] * 0.35)
        cyl(HC + Vector((0, -HR[1] * 1.05, HR[2] * 0.42)), HR[0] * 0.55, 0.03, 'head', hat, 24, rot=(-0.15, 0, 0)); PARTS[-1].scale = (1, 0.7, 1)
        sphere((0, -0.355, 1.90), (0.08, 0.03, 0.07), 'head', acc, 14)
        rbox((0, -0.19, 1.19), (0.20, 0.04, 0.07), 'chest', acc, sub=1)
        waist(apron, 0.22)
        rbox((0.12, -0.212, 0.58), (0.14, 0.02, 0.10), 'hips', acc, sub=1)
    elif n == 'Diner':
        # folded paper hat, tipped a little to the side
        o = rbox((0.03, 0.0, crown + 0.05), (0.26, 0.60, 0.20), 'head', hat, sub=1, rot=(0, 0.12, 0))
        o = rbox((0.03, 0.0, crown + 0.02), (0.285, 0.625, 0.07), 'head', acc, sub=1, rot=(0, 0.12, 0))
        bow(acc); waist(apron, 0.26); cuffs(acc, 0.1, 0.40)
        for o in PARTS[-2:]: o['bone'] = o['bone'].replace('lowerarm', 'upperarm')
        rbox((0, -0.215, 0.47), (0.44, 0.02, 0.03), 'hips', mat('Top', p['top']), sub=1)
    elif n == 'Barista':
        o = sphere((0.06, 0.02, crown - 0.015), (0.42, 0.40, 0.13), 'head', hat, 24, rot=(0, 0.20, 0))
        cyl((0.08, 0.02, crown + 0.13), 0.02, 0.06, 'head', hat, 8)
        bib(apron, 0.46, 0.52)
        rbox((0, -0.215, 0.66), (0.24, 0.02, 0.15), 'spine', acc, sub=1)
        rbox((0.07, -0.21, 1.08), (0.08, 0.02, 0.05), 'chest', acc, sub=1)
        for sx in (1, -1): button(acc, 0.12 * sx, 1.15, 0.022, y=-0.205)
    elif n == 'Trattoria':
        cyl((0, 0.01, crown - 0.045), 0.52, 0.035, 'head', hat, 32, bevel=0.01)
        cyl((0, 0.01, crown + 0.06), 0.33, 0.18, 'head', hat, 32, bevel=0.02)
        cyl((0, 0.01, crown + 0.015), 0.338, 0.07, 'head', acc, 32)
        for z in (0.78, 0.88): rbox((0, 0, z), (0.538, 0.398, 0.04), 'spine', acc, sub=1)
        for z in (0.985, 1.08): rbox((0, 0, z), (0.572, 0.392, 0.04), 'chest', acc, sub=1)
        for side, sx in (('l', 1), ('r', -1)):
            for x, b in ((0.33, 'upperarm.'), (0.42, 'upperarm.'), (0.52, 'lowerarm.'), (0.61, 'lowerarm.')):
                cyl((sx * x, 0, 1.107), 0.091, 0.04, b + side, acc, 16, rot=(0, math.pi / 2, 0))
        neckerchief(acc); waist(apron, 0.27)
    elif n == 'Taqueria':
        dome(hat, HC.z + HR[2] * 0.32)
        for a in range(-2, 3): sphere((math.sin(a * 0.42) * 0.43, 0.015 - math.cos(a * 0.42) * 0.405, 1.835), 0.026, 'head', acc, 8)
        for sx in (1, -1): rbox((0.07 * sx, 0.45, 1.74), (0.08, 0.05, 0.17), 'head', hat, sub=1, rot=(0, 0.35 * sx, 0))
        bib(apron, 0.46, 0.50)
        for z, b in ((0.52, 'spine'), (0.60, 'spine')): rbox((0, -0.21, z), (0.45, 0.02, 0.025), b, acc, sub=1)
        for x in (-0.15, -0.05, 0.05, 0.15): sphere((x, -0.215, 0.56), (0.022, 0.012, 0.022), 'spine', acc, 8)
        for x, z in ((0, 1.10), (0.055, 1.055), (-0.055, 1.055), (0, 1.01)): sphere((x, -0.21, z), (0.03, 0.012, 0.03), 'chest', acc, 10)
        sphere((0, -0.213, 1.055), (0.022, 0.014, 0.022), 'chest', top, 10)
        cuffs(acc, 0.1, 0.40)
        for o in PARTS[-2:]: o['bone'] = o['bone'].replace('lowerarm', 'upperarm')
    elif n == 'Teahouse':
        sphere(HC + Vector((0, HR[1] * 0.35, HR[2] * 1.12)), (0.165, 0.165, 0.13), 'head', hat, 18)   # a silk wrap on the bun
        ring(crown + 0.0, 0.135, 0.028, 'head', acc, y=HR[1] * 0.33, sy=1.0)
        ring(1.245, 0.205, 0.04, 'chest', top, y=0.0, sy=0.8)
        rbox((0.06, -0.19, 1.05), (0.025, 0.025, 0.30), 'chest', acc, sub=1); rbox((0.06, -0.19, 0.83), (0.025, 0.025, 0.24), 'spine', acc, sub=1)
        for z, b in ((1.14, 'chest'), (1.02, 'chest'), (0.88, 'spine')):
            rbox((0.06, -0.202, z), (0.13, 0.02, 0.022), b, acc, sub=1); sphere((0.06, -0.21, z), 0.02, b, acc, 8)
        cuffs(acc); waist(apron, 0.30)
    elif n == 'Izakaya':
        ring(1.85, 0.405, 0.04, 'head', hat, y=0.01, sy=0.95, tilt=-0.12)
        for sx in (1, -1): rbox((0.10 * sx, -0.41, 1.90), (0.15, 0.05, 0.06), 'head', hat, sub=1, rot=(0, -0.5 * sx, 0))
        for sx in (1, -1):
            rbox((0.075 * sx, -0.19, 1.07), (0.06, 0.035, 0.34), 'chest', acc, sub=1, rot=(0, 0.22 * sx, 0))
            rbox((0.045 * sx, -0.19, 0.83), (0.06, 0.035, 0.24), 'spine', acc, sub=1)
        rbox((0, 0, 0.60), (0.56, 0.42, 0.15), 'hips', top)      # the coat's skirt
        for side, sx in (('l', 1), ('r', -1)): tube((sx * 0.44, 0, 1.09), (sx * 0.62, 0, 1.08), 0.12, 'lowerarm.' + side, top, r2=0.135, caps=False)
        for side, sx in (('l', 1), ('r', -1)): cyl((sx * 0.625, 0, 1.08), 0.138, 0.03, 'lowerarm.' + side, acc, 16, rot=(0, math.pi / 2, 0))
        rbox((0, 0, 0.72), (0.565, 0.425, 0.06), 'spine', apron, sub=1)
        rbox((0, -0.20, 0.57), (0.34, 0.05, 0.28), 'hips', apron, sub=1)
        sphere((0, -0.228, 0.57), (0.075, 0.012, 0.075), 'hips', acc, 18)
    elif n == 'Farm':
        cyl((0, 0.01, crown - 0.07), 0.60, 0.03, 'head', hat, 32, bevel=0.01)
        dome(hat, crown - 0.10, 1.0, 0.06)
        ring(crown - 0.045, 0.30, 0.035, 'head', acc, y=0.01, sy=0.98)
        bib(apron, 0.50, 0.46)
        rbox((0, 0, 0.68), (0.545, 0.40, 0.14), 'spine', apron)
        for sx in (1, -1):
            button(mat('Accent', p['accent']), 0.12 * sx, 1.14, 0.024, y=-0.205)
            rbox((0.12 * sx, 0.18, 0.98), (0.05, 0.05, 0.46), 'chest', apron, sub=1)
        neckerchief(acc)
        rbox((0, -0.21, 1.03), (0.15, 0.02, 0.10), 'chest', apron, sub=1)
    elif n == 'Cat':
        o = ring(HC.z + 0.02, 0.437, 0.024, 'head', hat, y=0.03, sy=1.0, tilt=math.pi / 2)
        cut_shell(o, lambda v: v.z > HC.z + 0.05)
        for sx in (1, -1):
            cyl((0.25 * sx, 0.02, 2.10), 0.15, 0.27, 'head', hat, 20, rot=(0, 0.36 * sx, 0), r2=0.018); PARTS[-1].scale = (1, 0.5, 1)
            cyl((0.247 * sx, -0.035, 2.085), 0.092, 0.18, 'head', top, 20, rot=(0, 0.36 * sx, 0), r2=0.012); PARTS[-1].scale = (1, 0.4, 1)
        bib(apron, 0.48, 0.44)
        for i in range(-2, 3): sphere((i * 0.095, -0.185, 0.505), (0.056, 0.03, 0.045), 'spine', apron, 12)   # scalloped hem
        # a paw print on the bib, a bell at the neck
        sphere((0, -0.21, 0.73), (0.055, 0.014, 0.045), 'spine', top, 12)
        for x, z in ((-0.065, 0.785), (-0.022, 0.81), (0.022, 0.81), (0.065, 0.785)): sphere((x, -0.21, z), (0.02, 0.012, 0.024), 'spine', top, 8)
        ring(1.24, 0.205, 0.028, 'chest', apron, y=0.0, sy=0.82); sphere((0, -0.20, 1.21), 0.042, 'chest', acc, 14)
    elif n == 'Bistro':
        for sx in (1, -1):
            rbox((0.165 * sx, -0.005, 1.04), (0.24, 0.40, 0.29), 'chest', acc)
            rbox((0.15 * sx, -0.005, 0.84), (0.25, 0.40, 0.24), 'spine', acc)
        bow(acc, 1.19, 1.05)
        for z, b in ((1.05, 'chest'), (0.96, 'chest'), (0.85, 'spine')): button(top, 0.06, z, 0.017, b, -0.212)
        waist(apron, 0.42, 0.50)
        rbox((0.16, -0.21, 1.10), (0.08, 0.02, 0.045), 'chest', top, sub=1)
        # a neat quiff of hair instead of a hat (uses Hair)
        sphere((0.06, -0.20, crown - 0.02), (0.24, 0.17, 0.10), 'head', mat('Hair', p['hair']), 18, rot=(0.3, 0.15, 0))
    elif n == 'Spooky':
        cyl((0, 0.01, crown - 0.075), 0.58, 0.03, 'head', hat, 32, bevel=0.01)
        cone(crown + 0.10, 0.33, 0.17, 0.36, 'head', hat)
        cyl((0.05, 0.03, crown + 0.38), 0.165, 0.30, 'head', hat, 24, r2=0.02, rot=(-0.2, 0.38, 0))
        sphere((0.012, 0.012, crown + 0.265), (0.175, 0.175, 0.07), 'head', hat, 20)
        cyl((0, 0, crown - 0.02), 0.338, 0.08, 'head', acc, 32, r2=0.305)
        bib(apron, 0.46, 0.46)
        eye = mat('Bottom', p['bottom'])     # a pumpkin face on the apron
        for sx in (1, -1): cyl((0.07 * sx, -0.21, 0.80), 0.045, 0.02, 'spine', eye, 3, rot=(math.pi / 2, 0, 0), smooth=False)
        rbox((0, -0.21, 0.69), (0.20, 0.02, 0.05), 'spine', eye, sub=1)
        for sx in (1, -1): rbox((0.035 * sx, -0.217, 0.705), (0.03, 0.02, 0.025), 'spine', apron, sub=1)
        ring(1.24, 0.215, 0.035, 'chest', acc, y=0.0, sy=0.8); cuffs(acc)
    elif n == 'Winter':
        ring(1.815, 0.415, 0.062, 'head', acc, y=0.015, sy=0.95)
        dome(hat, HC.z + HR[2] * 0.36, 1.02, 0.03)
        cyl((0.06, 0.05, crown + 0.06), 0.27, 0.26, 'head', hat, 24, r2=0.13, rot=(-0.15, 0.35, 0))
        tube((0.12, 0.07, crown + 0.17), (0.34, 0.10, crown + 0.10), 0.115, 'head', hat, r2=0.055)
        sphere((0.41, 0.10, crown + 0.05), 0.088, 'head', acc, 16)
        ring(1.24, 0.215, 0.05, 'chest', acc, y=0.0, sy=0.82); cuffs(acc, 0.105)
        for x in (-0.21, -0.105, 0, 0.105, 0.21): cyl((x, -0.196, 1.045 + (0.022 if int(abs(x) * 100) % 20 > 5 else -0.022)), 0.035, 0.02, 'chest', acc, 4, rot=(math.pi / 2, 0, 0), smooth=False)
        waist(apron, 0.25); rbox((0, -0.212, 0.475), (0.46, 0.02, 0.035), 'hips', acc, sub=1)

def style_crew(p):
    style_toy(p)
    dress(p)
