"""The passing sounds of make_sounds.py and the street people's one-shots. All mono."""
from blocks import *


def join(events, seconds=0.0):
    """[(start second, sound, gain)] as one."""
    n = max(T(at) + len(x) for at, x, _ in events)
    out = np.zeros(max(n, T(seconds)))
    for at, x, g in events:
        out[T(at):T(at) + len(x)] += g * x
    return out


def birds(rng):
    events, at = [], 0.0
    for i in range(3):
        x = bird_phrase(rng)
        events.append((at, x, [1.0, 0.6, 0.8][i]))
        at += len(x) / SR + rng.uniform(0.15, 0.5)
    return far(rng, join(events)[:T(4.5)], 7500, 0.7, 0.2)


def gull_note(rng, dur, top, open_):
    n = T(dur)
    f = curve(n, [(0, top * 0.68), (0.18, top), (0.4, top * 0.97), (1, top * 0.66)])
    f *= 1 + 0.012 * np.sin(TAU * rng.uniform(28, 45) * tt(n)) + 0.015 * (wander(rng, n, 30) - 0.5)
    y = harmonics(f, [0.6, 1.0, 0.75, 0.55, 0.3, 0.2, 0.12], [(1700, 1.0), (3100, 0.7 * open_)], 0.2)
    y += 0.06 * band(rng, n, 1500, 5000) * np.max(np.abs(y))
    y *= 1 - 0.3 * (0.5 + 0.5 * np.sin(TAU * rng.uniform(55, 80) * tt(n))) * curve(n, [(0, 0.3), (1, 1)])
    return y * env(n, 0.025, dur * 0.45, 1.4)


def gull(rng):
    events = [(0.0, gull_note(rng, 0.6, 1350, 0.8), 0.7)]
    at = 0.75
    for k in range(int(rng.integers(4, 6))):
        d = rng.uniform(0.24, 0.32) * (1 - 0.04 * k)
        events.append((at, gull_note(rng, d, rng.uniform(1150, 1250) * (1 - 0.025 * k), 1.0), 1.0 - 0.11 * k))
        at += d + rng.uniform(0.04, 0.09)
    return far(rng, join(events), 5500, 1.2, 0.25)


def swallows(rng):
    events, at = [], 0.0
    for flight in range(3):
        for _ in range(int(rng.integers(4, 9))):
            f = rng.uniform(3800, 6200)
            x = chirp_note(rng, f, f * rng.uniform(0.7, 1.25), rng.uniform(0.025, 0.07), rng.uniform(-600, 1200), rng.uniform(0, 0.5))
            events.append((at, x, [0.6, 1.0, 0.5][flight] * rng.uniform(0.5, 1.0)))
            at += len(x) / SR + rng.uniform(0.01, 0.07)
        at += rng.uniform(0.2, 0.45)
    return far(rng, join(events), 8000, 0.8, 0.2)


def owl(rng):
    def hoo(dur, f, tremble):
        n = T(dur)
        pitch = f * curve(n, [(0, 0.93), (0.2, 1.0), (0.75, 0.99), (1, 0.92)])
        y = harmonics(pitch, [1.0, 0.18, 0.07, 0.02])
        y *= 1 - tremble * (0.5 + 0.5 * np.sin(TAU * 11 * tt(n))) * curve(n, [(0, 0), (0.3, 1), (1, 1)])
        y += 0.05 * bp(rng.standard_normal(n), f * 0.8, f * 2.2)
        return y * env(n, dur * 0.25, dur * 0.4, 1.3)
    events = [(0.0, hoo(0.75, 390, 0.05), 1.0), (1.55, hoo(0.18, 385, 0.0), 0.5), (1.85, hoo(0.26, 388, 0.1), 0.65), (2.2, hoo(1.1, 382, 0.5), 0.95)]
    return far(rng, join(events), 2500, 1.6, 0.35)


def bark(rng, f0, rough):
    n = T(rng.uniform(0.13, 0.18))
    f = f0 * curve(n, [(0, 0.8), (0.15, 1.2), (0.55, 1.0), (1, 0.62)]) * (1 + rough * 0.08 * (wander(rng, n, 90) - 0.5))
    src = harmonics(f, [1 / k ** 0.7 for k in range(1, 16)]) + rough * rng.standard_normal(n) * curve(n, [(0, 1.6), (0.2, 0.7), (1, 0.4)])
    y = reson(src, 750, 3) + 0.8 * reson(src, 1450, 4) + 0.35 * reson(src, 2800, 4) + 0.08 * src
    return y * env(n, 0.008, n / SR * 0.55, 1.5)


def dog_far(rng):
    events = [(0.0, bark(rng, 370, 0.7), 1.0), (0.34, bark(rng, 350, 0.8), 0.85), (1.45, bark(rng, 380, 0.6), 0.9), (2.5, bark(rng, 340, 0.8), 0.6), (2.82, bark(rng, 330, 0.8), 0.5)]
    return far(rng, join(events), 1500, 1.8, 0.45)


def dog_bark(rng):
    events = [(0.0, bark(rng, 440, 0.55), 1.0), (0.29, bark(rng, 470, 0.6), 0.9)]
    return reverb(rng, join(events, 1.0), 0.5, 0.15, 5000)


def bike_bell(rng):
    table = [(1.0, 1.0, 0.32), (1.51, 0.35, 0.16), (2.0, 0.25, 0.2), (2.71, 0.5, 0.11), (4.1, 0.18, 0.06), (0.5, 0.08, 0.3)]
    events = []
    for k, at in enumerate((0.0, 0.085, 0.36, 0.445)):   # brr-ring, brr-ring
        events.append((at, partials(rng, 1.3, 2150 * (1.0 if k % 2 == 0 else 1.008), table), [0.75, 1.0, 0.7, 0.95][k]))
    return join(events)


def ship_horn(rng):
    def blast(dur):
        n = T(dur)
        y = np.zeros(n)
        for f, g in ((98.0, 1.0), (123.5, 0.75), (98.7, 0.6)):
            pitch = f * curve(n, [(0, 0.95), (0.12, 1.0), (0.9, 1.0), (1, 0.97)]) * (1 + 0.004 * (wander(rng, n, 6) - 0.5))
            y += g * harmonics(pitch, [1.0, 0.8, 0.65, 0.5, 0.4, 0.3, 0.22, 0.16, 0.12, 0.09, 0.06])
        y += 0.08 * band(rng, n, 80, 600)
        return y * env(n, 0.35, 0.5, 1.4)
    return far(rng, join([(0.0, blast(2.6), 1.0), (3.1, blast(1.0), 0.8)]), 900, 2.2, 0.45)[:T(6.0)]


def church_bell(rng):
    # hum, prime, tierce, quint, nominal and the upper partials of a cast bell
    table = [(0.5, 0.45, 3.5), (1.0, 0.7, 2.6), (1.19, 0.6, 2.0), (1.5, 0.3, 1.4), (2.0, 1.0, 1.7), (2.51, 0.35, 0.9), (3.0, 0.3, 0.75), (4.17, 0.2, 0.4), (5.43, 0.1, 0.25)]
    events = [(k * 1.75, partials(rng, 4.2, 330.0, table), g) for k, g in enumerate((1.0, 0.85, 0.92))]
    return far(rng, join(events)[:T(6.0)], 3200, 2.0, 0.3)[:T(6.0)]


def chime(rng):
    table = [(1.0, 1.0, 1.4), (2.76, 0.4, 0.55), (5.4, 0.18, 0.2), (8.93, 0.06, 0.08)]
    tubes = [1046.5, 1174.7, 1396.9, 1568.0, 1760.0, 2093.0]
    events, at = [], 0.0
    for _ in range(11):
        events.append((at, partials(rng, 2.4, tubes[int(rng.integers(len(tubes)))], table), rng.uniform(0.3, 1.0)))
        at += rng.uniform(0.07, 0.5)
    return far(rng, join(events), 7000, 1.2, 0.25)[:T(6.0)]


def cowbells(rng):
    table = [(1.0, 1.0, 0.28), (1.48, 0.75, 0.2), (2.09, 0.45, 0.13), (2.66, 0.4, 0.1), (3.93, 0.2, 0.06), (5.1, 0.1, 0.04)]
    events = []
    for base, start, level in ((520.0, 0.0, 1.0), (690.0, 0.35, 0.65), (455.0, 1.1, 0.4)):
        at = start
        while at < 4.3:   # the cow moves: the clapper knocks unevenly
            events.append((at, partials(rng, 0.8, base * rng.uniform(0.985, 1.015), table), level * rng.uniform(0.3, 1.0)))
            at += rng.choice([0.17, 0.3, 0.45, 0.8, 1.1]) * rng.uniform(0.85, 1.2)
    return far(rng, join(events), 4500, 1.3, 0.3)


def tram_bell(rng):
    table = [(1.0, 1.0, 0.45), (1.79, 0.55, 0.3), (2.41, 0.4, 0.22), (3.83, 0.2, 0.12), (0.62, 0.15, 0.4)]
    events = [(at, partials(rng, 1.6, 880.0, table), g) for at, g in ((0.0, 0.9), (0.3, 1.0), (1.15, 0.6), (1.45, 0.7))]
    return far(rng, join(events), 6000, 1.0, 0.22)


def crossing_chirp(rng):
    events, at = [], 0.0
    for k in range(5):   # "pi-yo", then the answer from the other side
        g = 1.0 if k % 2 == 0 else 0.6
        base = 2400 if k % 2 == 0 else 2250
        events.append((at, chirp_note(rng, base, base * 1.04, 0.075), g))
        events.append((at + 0.11, chirp_note(rng, base * 0.93, base * 0.74, 0.16), g))
        at += 0.85
    return far(rng, join(events), 6000, 0.8, 0.22)


def train(rng):
    seconds = 5.8
    n = T(seconds)
    t = tt(n)
    near = np.exp(-0.5 * ((t - 2.7) / 1.35) ** 2)
    rumble = brown(rng, n, 30, 220) * 0.55 + band(rng, n, 200, 900) * 0.32 * wander(rng, n, 8, 0.6, 1.0) + band(rng, n, 1200, 3500) * 0.06 * near
    motor = harmonics(330 * (1 - 0.06 * np.tanh((t - 2.7) / 0.8)), [1.0, 0.3, 0.15]) * 0.05
    y = (rumble + motor) * near
    clacks = np.zeros(n)
    at = 0.35
    while at < seconds - 0.6:   # two bogies over a rail joint: da-dum ... da-dum
        for off, g in ((0.0, 1.0), (0.11, 0.8), (0.33, 0.75), (0.44, 0.6)):
            m = T(0.09)
            hit = band(rng, m, 250, 2200) * decay(m, 0.012, 0.001) + 0.8 * np.sin(TAU * 140 * tt(m)) * decay(m, 0.02, 0.001)
            s = T(at + off + rng.uniform(-0.006, 0.006))
            if s + m < n:
                clacks[s:s + m] += g * hit
        at += 0.78
    y = y + clacks * near * 0.75
    return far(rng, y * env(n, 1.0, 1.4), 2600, 1.3, 0.25)[:T(6.0)]


def scooter(rng):
    seconds = 5.5
    n = T(seconds)
    t = tt(n)
    x = (t - 2.6) / 1.1
    dist = 1 / (1 + x * x) ** 0.9
    rate = 92 * (1 - 0.11 * np.tanh(x)) * (1 + 0.06 * (wander(rng, n, 7) - 0.5)) * curve(n, [(0, 0.94), (0.35, 1.0), (0.42, 0.9), (0.55, 1.08), (1, 1.12)])
    pop = harmonics(rate, [1 / k ** 0.55 for k in range(1, 30)])
    firing = np.clip(np.sin(TAU * np.cumsum(rate) / SR), 0, 1) ** 2
    y = reson(pop, 420, 2) + 0.6 * reson(pop, 1100, 3) + 0.3 * pop + band(rng, n, 600, 3500) * firing * 6.0
    y = lp(y, 1200) * (1 - dist) + lp(y, 4200) * dist
    return far(rng, y * dist * env(n, 0.8, 1.2), 3800, 1.0, 0.2)[:T(6.0)]


def siren_far(rng):
    seconds = 5.5
    n = T(seconds)
    t = tt(n)
    step = 0.5 + 0.5 * np.tanh(5 * np.sin(TAU * t / 1.3))
    f = (610 + 190 * step) * (1 - 0.02 * t / seconds)
    y = harmonics(f, [1.0, 0.25, 0.3, 0.08]) * wander(rng, n, 1.2, 0.55, 1.0) * env(n, 1.5, 2.2)
    return far(rng, y, 1100, 2.5, 0.6)[:T(6.0)]
