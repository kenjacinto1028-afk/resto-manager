"""Makes the repeating pictures (Art/Own/Textures) and the night-window map. python3 textures.py   (needs numpy and pillow)
All are seamless. "white" ones are multiplied by a colour in the game; the others have their own colours."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Game', 'Resources', 'Art', 'Own')
T = os.path.join(OUT, 'Textures'); os.makedirs(T, exist_ok=True)
N = 512; rng = np.random.default_rng(7)


def hexc(h): return np.array([(h >> 16) & 255, (h >> 8) & 255, h & 255], float)


def noise(cells, seed):
    """Smooth seamless noise 0..1."""
    r = np.random.default_rng(seed).random((cells, cells))
    x = np.arange(N) * cells / N; i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f); j = (i + 1) % cells
    a = r[np.ix_(i, i)] * (1 - f)[None] + r[np.ix_(i, j)] * f[None]
    b = r[np.ix_(j, i)] * (1 - f)[None] + r[np.ix_(j, j)] * f[None]
    return a * (1 - f)[:, None] + b * f[:, None]


def save(a, name): Image.fromarray(np.clip(a, 0, 255).astype('uint8')).save(os.path.join(T, name + '.png'), optimize=True)


def slabs(name, cols, rows, joint, base, var, gap, shift=.5, edge=.06, seed=1, stagger=None):
    """Rows of rounded rectangles: bricks, planks, paving. base = colours to pick from."""
    S = 2; im = Image.new('RGB', (N * S, N * S), tuple(int(v) for v in hexc(joint))); d = ImageDraw.Draw(im); r = np.random.default_rng(seed)
    h = N * S / rows
    for j in range(rows):
        w = N * S / cols; off = (stagger[j % len(stagger)] if stagger else (j % 2) * shift) * w
        for i in range(-1, cols + 1):
            r2 = np.random.default_rng(seed * 1000 + j * 50 + (i % cols))
            c = hexc(base[r2.integers(len(base))]) * (1 + r2.uniform(-var, var))
            x0, y0, x1, y1 = i * w + off + gap * S, j * h + gap * S, (i + 1) * w + off - gap * S, (j + 1) * h - gap * S
            d.rounded_rectangle((x0, y0, x1, y1), radius=5 * S, fill=tuple(int(min(255, v * (1 - edge))) for v in c))
            d.rounded_rectangle((x0, y0, x1, y1 - 3 * S), radius=5 * S, fill=tuple(int(min(255, v)) for v in c))
    save(np.asarray(im.resize((N, N), Image.LANCZOS)).astype(float), name)


# grass: two soft greens and small tufts (own colours, the target picture's green)
g = noise(6, 1) * .6 + noise(16, 2) * .4
a = hexc(0x7DB85C) * (1 - g[..., None]) + hexc(0x8FC96B) * g[..., None]
im = Image.fromarray(a.astype('uint8')); d = ImageDraw.Draw(im)
for k in range(110):
    x, y = rng.integers(0, N, 2); c = tuple(int(v) for v in hexc([0x9AD276, 0x6FAA50][k % 2]))
    for ox in (-N, 0, N):
        for oy in (-N, 0, N):
            for q in (-3, 0, 3): d.line((x + ox + q, y + oy, x + ox + q * 1.7, y + oy - 8 - (q == 0) * 3), fill=c, width=2)
save(np.asarray(im).astype(float), 'grass')


def season_grass(name, low, high, tufts, seed, bits):
    """The same lawn in another season. bits(draw, x, y, random, index) scatters flowers or leaves, one per square so they stay even."""
    a = hexc(low) * (1 - g[..., None]) + hexc(high) * g[..., None]
    im = Image.fromarray(a.astype('uint8')); d = ImageDraw.Draw(im); r = np.random.default_rng(seed)
    for k in range(110):
        x, y = r.integers(0, N, 2); c = tuple(int(v) for v in hexc(tufts[k % 2]))
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                for q in (-3, 0, 3): d.line((x + ox + q, y + oy, x + ox + q * 1.7, y + oy - 8 - (q == 0) * 3), fill=c, width=2)
    S = 3; im = im.resize((N * S, N * S), Image.BICUBIC); d = ImageDraw.Draw(im)
    bits(lambda x, y, shape, c: [d.polygon([((x + ox + u) * S, (y + oy + v) * S) for u, v in shape], fill=tuple(int(q) for q in hexc(c))) for ox in (-N, 0, N) for oy in (-N, 0, N)], r)
    save(np.asarray(im.resize((N, N), Image.LANCZOS)).astype(float), name)


def round_(x, y, rad): return [(x + rad * np.cos(t), y + rad * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 10)]


def flowers(put, r):
    for j in range(6):
        for i in range(6):
            x, y = (i + r.uniform(.1, .9)) * N / 6, (j + r.uniform(.1, .9)) * N / 6; c = [0xFFFDF4, 0xFFA8CC, 0xFFE24D][r.integers(3)]
            for k in range(int(r.integers(1, 3))):
                u, v = k * r.uniform(9, 14), k * r.uniform(-9, 9)
                for t in range(5): put(x + u, y + v, round_(3.1 * np.cos(t * 1.257), 3.1 * np.sin(t * 1.257), 2.6), c)
                put(x + u, y + v, round_(0, 0, 1.8), 0xF2A91E if c != 0xFFE24D else 0xE07B1A)


def fallen(put, r):
    for j in range(11):
        for i in range(11):
            x, y = (i + r.uniform(0, 1)) * N / 11, (j + r.uniform(0, 1)) * N / 11; c = [0xE8862C, 0xD4562E, 0xF0BC33, 0xC4702C][r.integers(4)]
            t = r.uniform(0, 2 * np.pi); L = r.uniform(5.5, 8.5); u, v = np.cos(t), np.sin(t)
            put(x, y, [(L * u, L * v), (L * .1 * u - L * .55 * v, L * .1 * v + L * .55 * u), (-L * u, -L * v), (L * .1 * u + L * .55 * v, L * .1 * v - L * .55 * u)], c)


season_grass('grass_spring', 0x80C456, 0x93D468, [0xA4E074, 0x70B44A], 11, flowers)
season_grass('grass_autumn', 0xA89E48, 0xB9AC52, [0xCBBE62, 0x95893C], 12, fallen)
slabs('paving', 2, 4, 0xB8A98C, [0xDCCBAA, 0xE3D4B6, 0xD6C4A2, 0xDFD0B2], .025, 4, seed=3)                 # sidewalk: 2 x 2 m
slabs('patio', 4, 4, 0xB08A62, [0xD2A77A, 0xDAB287, 0xCB9F72], .03, 4, shift=0, seed=4)                     # the stand's lot: warm square stones, 2 m
slabs('brick', 4, 8, 0xD9D2CB, [0xFFFFFF, 0xF1E9E6, 0xE4D8D4], .03, 3.5, seed=5)                            # white: 1 x 1 m
slabs('planks', 2, 6, 0xA98F76, [0xFFFFFF, 0xF3ECE4, 0xE6DACB, 0xFAF4EC], .03, 1.6, seed=6, edge=.05, stagger=[0, .55, .2, .75, .35, .9])   # white: 2.4 x 1.2? -> 2 m
slabs('panels', 6, 1, 0xBDB6AE, [0xFFFFFF], 0, 5, shift=0, edge=.08)                                        # wall panelling, white: 1.2 m
slabs('wall_tiles', 6, 6, 0xD5DCDD, [0xFFFFFF, 0xF8FBFB], .01, 2, shift=0, seed=8)                          # small kitchen wall tiles, white: 1.2 m
# kitchen floor: cream and teal checks with a thin joint (own colours, 1 m = 2 x 2 tiles)
a = np.zeros((N, N, 3)) + hexc(0xD8D2C4); h = N // 2
for j in range(2):
    for i in range(2): a[j * h + 4:(j + 1) * h - 4, i * h + 4:(i + 1) * h - 4] = hexc([0xF4ECDB, 0x7FB9AC][(i + j) % 2])
save(np.asarray(Image.fromarray(a.astype('uint8')).filter(ImageFilter.GaussianBlur(.8))).astype(float), 'kitchen_floor')
a = 246 + 9 * noise(20, 9)[..., None] * np.ones(3); save(a, 'plaster')

# which part of the KayKit city picture is window glass: warm there, black elsewhere
S = 256; m = Image.new('RGB', (S, S)); d = ImageDraw.Draw(m); d.rectangle((0, S * 3 // 4, S // 4 - 1, S - 1), fill=(255, 196, 104)); m.save(os.path.join(OUT, 'city_glow.png'), optimize=True)
print(os.listdir(T))
