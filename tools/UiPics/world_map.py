"""Draws Resources/UI/Pics/world_map.png, the background of Town > City > World (step 9.2). Needs numpy and Pillow.
The pins are placed by the game from CityDef.X/Y; keep CITIES here the same as Core/City/World.cs.   python3 tools/UiPics/world_map.py"""
import os
import numpy as np
from PIL import Image, ImageDraw

W, H, S = 1000, 560, 2
CITIES = {"home": (.47, .56), "portsol": (.20, .74), "kirabashi": (.85, .28), "alpenhof": (.56, .16), "bellacosta": (.68, .66), "rivermouth": (.36, .36)}
rng = np.random.default_rng(9)
w, h = W * S, H * S


def noise(cells, seed):
    g = np.random.default_rng(seed).random((int(cells * H / W) + 3, cells + 3)).astype(np.float32)
    im = Image.fromarray(g, "F").resize((w, h), Image.BICUBIC)
    return np.asarray(im) - .5


fbm = sum(noise(c, i + 3) / (1.8 ** i) for i, c in enumerate((6, 12, 24, 48, 96)))
yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
u, v = xx / w, yy / h * H / W                      # both in units of the width
k = H / W


def blob(x, y, r, a=1.0):
    return a * np.exp(-((u - x) ** 2 + (v - y * k) ** 2) / (2 * r * r))


land = (blob(.47, .52, .13) + blob(.36, .36, .10) + blob(.56, .18, .11) + blob(.22, .70, .075) + blob(.68, .62, .085) + blob(.80, .32, .075) + blob(.68, .30, .07, .6)
        + blob(.92, .80, .022, .9) + blob(.10, .22, .028, .9) + blob(.44, .93, .02, .7))
high = land + .55 * fbm - .52                       # above 0 is land
# keep a rim of sea round the picture
rim = np.minimum(np.minimum(u, 1 - u), np.minimum(v, k - v))
high -= np.clip((.075 - rim) / .075, 0, 1) ** 2 * 1.5

rgb = lambda s: np.array([int(s[i:i + 2], 16) for i in (1, 3, 5)], np.float32)
deep, shoal, foam, sand = rgb("#4FA9B8"), rgb("#8AD0CE"), rgb("#E9F7F1"), rgb("#F6E3B4")
tint = {"home": "#B7D08A", "portsol": "#F0D491", "kirabashi": "#B9B4DC", "alpenhof": "#EEF5F8", "bellacosta": "#DDC27F", "rivermouth": "#9DBB9A"}

img = deep + (shoal - deep) * np.clip((high + .30) / .28, 0, 1)[..., None]
for at in (-.05, -.115):                             # two lines of surf
    ring = np.clip(1 - np.abs(high - at) / .010, 0, 1)[..., None] * .55
    img = img * (1 - ring) + foam * ring
ws, mix = 0, 0
for c, (x, y) in CITIES.items():
    d = np.sqrt((u - x) ** 2 + (v - y * k) ** 2) + .025 * fbm
    a = (1 / (d + .02) ** 5)[..., None]
    ws, mix = ws + a, mix + a * rgb(tint[c])
ground = mix / ws
t = np.clip(high / .07, 0, 1)[..., None]
ground = sand * (1 - t) + ground * t
mount = blob(.56, .10, .075, .9) + blob(.63, .20, .05, .5) + blob(.49, .20, .04, .35)
relief = high * .8 + mount * (1 + 1.6 * np.abs(noise(40, 21)) + noise(80, 22)) + .10 * fbm
gy, gx = np.gradient(relief)
shade = np.clip((gx + gy) * 28, -.20, .20)[..., None]
ground = ground * (1 - shade * .8)
isl = np.clip(high / .012, 0, 1)[..., None]
img = img * (1 - isl) + ground * isl
im = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGB")
d = ImageDraw.Draw(im, "RGBA")   # see-through shadows
P = lambda x, y: (x * w, y * h)
onland = lambda x, y: 0 <= x < 1 and 0 <= y < 1 and high[int(y * h), int(x * w)] > .05


def curve(pts, n=80):
    out = []
    for i in range(len(pts) - 1):
        a, b = pts[max(i - 1, 0)], pts[i]
        c, e = pts[i + 1], pts[min(i + 2, len(pts) - 1)]
        for j in range(n):
            s = j / n
            out.append(tuple(.5 * (2 * b[q] + (c[q] - a[q]) * s + (2 * a[q] - 5 * b[q] + 4 * c[q] - e[q]) * s * s + (3 * b[q] - a[q] - 3 * c[q] + e[q]) * s ** 3) for q in (0, 1)))
    return out


# the river of Rivermouth, from the mountains to the western sea
river = curve([(.53, .20), (.47, .29), (.40, .345), (.35, .42), (.29, .42), (.22, .47), (.12, .50)])
for i, p in enumerate(river):
    r = (3 + 6 * i / len(river)) * S
    if high[min(h - 1, int(p[1] * h)), int(p[0] * w)] > -.02:
        x, y = P(*p); d.ellipse((x - r, y - r, x + r, y + r), fill="#74C3C9")
# roads (dashed) from home to every city
for c, mid in (("portsol", (.33, .70)), ("bellacosta", (.58, .64)), ("rivermouth", (.43, .45)), ("alpenhof", (.53, .37)), ("kirabashi", (.70, .40))):
    pts = curve([CITIES["home"], mid, CITIES[c]], 26)
    for i in range(0, len(pts) - 1, 2):
        land_here = high[int(pts[i][1] * h), int(pts[i][0] * w)] > 0
        d.line([P(*pts[i]), P(*pts[i + 1])], fill="#FFF8E6" if land_here else "#D9F1EE", width=4 * S)


def tree(x, y, kind):
    x, y = P(x, y); s = S * rng.uniform(.8, 1.15)
    d.ellipse((x - 7 * s, y + 3 * s, x + 11 * s, y + 9 * s), fill="#6F8F6455")
    if kind == "pine":
        for dy, r in ((0, 8), (-6, 6)):
            d.polygon([(x - r * s, y + (6 + dy) * s), (x + r * s, y + (6 + dy) * s), (x, y + (dy - 9) * s)], fill="#5F9279" if dy else "#4E7F69")
    elif kind == "palm":
        d.line([(x, y + 7 * s), (x + 3 * s, y - 6 * s)], fill="#A97B4E", width=int(3 * s))
        for q in range(6):
            an = q * 1.047 + .3
            d.line([(x + 3 * s, y - 6 * s), (x + (3 + 9 * np.cos(an)) * s, y + (-6 + 6 * np.sin(an)) * s)], fill="#4F9D6B", width=int(3.4 * s))
    elif kind == "cypress":
        d.ellipse((x - 3.5 * s, y - 13 * s, x + 3.5 * s, y + 7 * s), fill="#5F8A55")
    else:
        d.ellipse((x - 7 * s, y - 8 * s, x + 7 * s, y + 6 * s), fill="#7FAE68"); d.ellipse((x - 5 * s, y - 8 * s, x + 2 * s, y - 1 * s), fill="#97C27E")


def far(x, y, r=.05):
    return all((x - a) ** 2 + ((y - b) * k) ** 2 > r * r for a, b in CITIES.values()) and min((x - p[0]) ** 2 + ((y - p[1]) * k) ** 2 for p in river[::8]) > .012 ** 2


spots = sorted(((rng.random(), rng.random()) for _ in range(1500)), key=lambda p: p[1])
placed = []
for x, y in spots:
    if not onland(x, y) or not far(x, y) or any((x - a) ** 2 + ((y - b) * k) ** 2 < .017 ** 2 for a, b in placed): continue
    if fbm[int(y * h), int(x * w)] < -.02: continue
    near = min(CITIES, key=lambda c: (CITIES[c][0] - x) ** 2 + ((CITIES[c][1] - y) * k) ** 2)
    if near == "alpenhof" and mount[int(y * h), int(x * w)] > .75: continue
    placed.append((x, y)); tree(x, y, {"alpenhof": "pine", "portsol": "palm", "bellacosta": "cypress", "kirabashi": "pine"}.get(near, "round"))


def house(x, y, bw, bh, wall, roof, flat=False, lit=None):
    """x, y in map pixels of the foot's middle."""
    b = S
    d.ellipse((x - bw * .6 * b, y - 3 * b, x + bw * .85 * b, y + 5 * b), fill="#00000028")
    d.rectangle((x - bw / 2 * b, y - bh * b, x + bw / 2 * b, y), fill=wall)
    d.rectangle((x + bw / 4 * b, y - bh * b, x + bw / 2 * b, y), fill="#00000018")
    if flat: d.rectangle((x - (bw / 2 + 1) * b, y - (bh + 3) * b, x + (bw / 2 + 1) * b, y - bh * b), fill=roof)
    else: d.polygon([(x - (bw / 2 + 2) * b, y - bh * b), (x + (bw / 2 + 2) * b, y - bh * b), (x, y - (bh + bw * .55) * b)], fill=roof)
    for wy in range(5, int(bh) - 3, 7):
        for wx in ((-bw / 4, bw / 5) if bw > 9 else (0,)):
            d.rectangle((x + (wx - 1.4) * b, y - (wy + 3) * b, x + (wx + 1.4) * b, y - wy * b), fill=lit or "#FFF3C9")


def town(c, parts):
    cx, cy = P(*CITIES[c])
    for dx, dy, *rest in sorted(parts, key=lambda p: p[1]): house(cx + dx * S, cy + dy * S, *rest)


town("home", [(-26, 0, 13, 14, "#FFF1D6", "#E4573D"), (-10, -5, 12, 20, "#F6D9B0", "#C94B36"), (8, -4, 14, 16, "#FFF7E8", "#5CB8A5"), (24, 1, 12, 13, "#F9E2C0", "#E8A33D"), (0, 9, 13, 11, "#FFFFFF", "#E4573D")])
town("portsol", [(-24, 0, 12, 10, "#FFF6DD", "#F08A5D"), (-8, -4, 12, 22, "#FFFFFF", "#4FB3BF", True), (8, -2, 12, 13, "#FFE3C2", "#F2C14E"), (24, 2, 13, 10, "#FFFFFF", "#F08A5D")])
town("kirabashi", [(-24, 0, 10, 26, "#6B5CA8", "#4B3F82", True, "#FF9BD2"), (-12, -4, 11, 40, "#7F6FC2", "#4B3F82", True, "#8CF0F0"), (1, -2, 10, 31, "#5A4F96", "#3D3470", True, "#FFD36B"), (13, -5, 11, 46, "#8B7BD0", "#4B3F82", True, "#FF9BD2"), (25, 1, 10, 24, "#6B5CA8", "#3D3470", True, "#8CF0F0")])
town("alpenhof", [(-22, 1, 16, 11, "#A8774E", "#FFFFFF"), (-3, -5, 17, 13, "#B98658", "#FFFFFF"), (18, 2, 16, 11, "#94683F", "#FFFFFF")])
town("bellacosta", [(-25, 1, 12, 14, "#F3CBA2", "#C8643C"), (-11, -4, 12, 19, "#F9DDB4", "#D2714A"), (4, -3, 9, 33, "#F3CBA2", "#C8643C"), (17, 0, 13, 16, "#FBE7C8", "#D2714A"), (30, 4, 11, 11, "#F3CBA2", "#C8643C")])
town("rivermouth", [(-30, 0, 12, 24, "#B8685A", "#5C6B75", True), (-16, -5, 12, 34, "#C98472", "#5C6B75", True), (-2, -3, 11, 27, "#A9B7BD", "#5C6B75", True), (12, -5, 12, 38, "#8FA1AA", "#4D5B64", True), (26, 0, 13, 22, "#B8685A", "#5C6B75", True)])


def boat(x, y, sail):
    x, y = P(x, y); b = S
    d.polygon([(x - 11 * b, y), (x + 11 * b, y), (x + 7 * b, y + 6 * b), (x - 7 * b, y + 6 * b)], fill="#FFFFFF")
    d.polygon([(x, y - 2 * b), (x, y - 19 * b), (x + 11 * b, y - 2 * b)], fill=sail)
    d.polygon([(x - 2 * b, y - 2 * b), (x - 2 * b, y - 14 * b), (x - 9 * b, y - 2 * b)], fill="#FFFFFF")


for x, y, s in ((.09, .56, "#E4573D"), (.31, .90, "#E8A33D"), (.79, .86, "#5CB8A5"), (.93, .55, "#E4573D"), (.24, .14, "#E8A33D")): boat(x, y, s)
big, im = im, im.resize((W, H), Image.LANCZOS)
out = os.path.join(os.path.dirname(__file__), "../../Assets/_Game/Resources/UI/Pics/world_map.png")
im.save(out, optimize=True)
print(out, os.path.getsize(out) // 1024, "KB")
