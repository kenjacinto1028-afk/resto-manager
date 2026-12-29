"""The ambience loops of make_sounds.py: each city's bed by day and night, traffic and the two waters. All stereo."""
from blocks import *


def crickets(rng, seconds, count, level):
    n = T(seconds)
    buf = np.zeros((2, n))
    for i in range(count):
        carrier = 3900 + 1200 * (i + rng.random()) / count
        every = rng.uniform(0.55, 1.1)
        pulses = int(rng.integers(3, 5))
        gap = rng.uniform(0.028, 0.036)
        pan = rng.uniform(-0.9, 0.9)
        loud = wander(rng, n, 0.12, 0.15, 1.0)
        at = rng.uniform(0, every)
        while at < seconds:
            m = T(0.017)
            f = carrier * (1 + rng.uniform(-0.025, 0.025))
            p = np.sin(TAU * f * tt(m) + 2.0 * np.sin(TAU * rng.uniform(25, 60) * tt(m))) * np.hanning(m)
            chirp = np.zeros(T(gap * pulses + 0.02))
            for k in range(pulses):
                s = T(gap * k)
                chirp[s:s + m] += p * (0.7 + 0.3 * k / pulses)
            place(buf, chirp, at, level * loud[int(at * SR) % n] * (0.5 + 0.5 / (1 + i * 0.4)), pan)
            at += every * rng.uniform(0.85, 1.2) + (rng.uniform(0.6, 2.5) if rng.random() < 0.08 else 0)
    return reverb_loop(rng, buf, 0.5, 0.25, 6000)


def cicadas(rng, seconds, count, level, lo=3600, hi=6800):
    """Each one: a narrow band of noise, buzzed on and off some 150 times a second, swelling and resting."""
    def make(n):
        out = np.zeros((2, n))
        t = tt(n)
        for i in range(count):
            centre = lo + (hi - lo) * (i + rng.random()) / count
            x = under(reson(band(rng, n, centre * 0.8, centre * 1.2), centre, 7), 1.0)
            rate = rng.uniform(110, 210) * (1 + 0.04 * wander(rng, n, 0.3))
            pulse = (0.5 + 0.5 * np.sin(TAU * np.cumsum(rate) / SR)) ** 3
            swell = np.clip(wander(rng, n, 0.22, -0.45, 1.0), 0.04, 1) ** 1.6
            wave = 1 + 0.35 * np.sin(TAU * rng.uniform(0.8, 2.2) * t + rng.uniform(0, TAU)) * wander(rng, n, 0.15)
            l, r = pan_gains(rng.uniform(-0.9, 0.9))
            y = level * x * pulse * swell * wave
            out[0] += l * y
            out[1] += r * y
        return out
    return looped(make, seconds)


def buzz(n, seconds, base, amps):
    """A mains hum whose frequencies fit the loop a whole number of times."""
    t = tt(n)
    out = np.zeros(n)
    for k, a in enumerate(amps, 1):
        f = round(base * k * seconds) / seconds
        out += a * np.sin(TAU * f * t + k * k)
    return out


def waves(rng):
    seconds = 48.0
    n = T(seconds)
    # the far surf that never stops
    out = under(looped(lambda m: bands(rng, m, [(60, 250, 1.0, 0.12, 0.35), (250, 900, 0.55, 0.15, 0.45), (900, 3000, 0.16, 0.2, 0.55)]), seconds), 0.3)
    # swells, each with its own time: irregular periods of 6 to 11 s that fill the loop exactly
    while True:
        periods = rng.uniform(6.2, 10.6, 6)
        periods *= seconds / periods.sum()
        if periods.min() >= 6 and periods.max() <= 11 and periods.std() > 0.9:
            break
    start = 0.0
    for period in periods:
        build, total = rng.uniform(2.2, 3.4), rng.uniform(8.0, 9.5)
        m = T(total)
        t = tt(m)
        size = rng.uniform(0.6, 1.0)
        pan = rng.uniform(-0.5, 0.5)
        travel = rng.uniform(-0.35, 0.35)
        rise = np.clip(t / build, 0, 1)
        since = np.clip(t - build, 0, None)
        after = (t >= build).astype(float)
        fade = env(m, 0.3, 2.0, 1.0)
        for ch in range(2):
            side = pan_gains(np.clip(pan + (ch - 0.5) * 0.3, -1, 1))[ch]
            late = np.clip(since - 0.12 * max(0.0, travel * (1 - 2 * ch)) * 3, 0, None)   # the wave reaches one end first
            swell = band(rng, m, 50, 350) * (rise ** 2.2) * np.exp(-since / 1.8) * 0.85
            lift = band(rng, m, 300, 1400) * (rise ** 3) * np.exp(-since / 0.9) * 0.7
            hit = np.clip((t - build) / 0.7 + 0.55, 0, 1) ** 1.5 * np.exp(-since / 0.85) * rise ** 3
            crash = (band(rng, m, 200, 2500) * 0.95 + band(rng, m, 1800, 8000) * 0.45) * hit * wander(rng, m, 14, 0.65, 1.0)
            # backwash: water running back over sand and stones, hissing and fizzing
            run = after * (1 - np.exp(-late / 0.8)) * np.exp(-np.clip(late - 1.2, 0, None) / 1.6)
            fizz = wander(rng, m, 35, 0.25, 1.0) * wander(rng, m, 6, 0.6, 1.0)
            hiss = band(rng, m, 3000, 10000) * 0.34 * fizz + band(rng, m, 900, 3000) * 0.22 * wander(rng, m, 9, 0.5, 1.0)
            wrap_add(out[ch], (swell + lift + crash + hiss * run) * fade * size * side, T(start))
        # spray and pebbles
        for _ in range(int(70 * size)):
            at = start + build + rng.gamma(2.0, 0.6)
            place(out, bubble(rng, rng.uniform(700, 3500), rng.uniform(0.008, 0.025), rng.uniform(0.1, 0.5)), at,
                  0.12 * size * rng.random() ** 2, np.clip(pan + rng.uniform(-0.5, 0.5), -1, 1))
        start += period
    return on_loop(out, lambda x: lp(x, 11000))


def river(rng):
    seconds = 40.0

    def make(n):
        flow = bands(rng, n, [(90, 300, 0.7, 0.2, 0.3), (300, 900, 0.75, 0.5, 0.5), (900, 2600, 0.3, 1.3, 0.6), (2600, 6000, 0.07, 2.0, 0.6)])
        lap = np.zeros((2, n))
        for ch in range(2):   # slow slaps against the quay
            gate = np.clip(wander(rng, n, 1.1, -1.4, 1.0), 0, 1) ** 2
            lap[ch] = band(rng, n, 180, 1100) * gate
        return under(flow, 0.2) + under(lap, 0.08)
    out = looped(make, seconds)
    out += under(bubbles(rng, seconds, 14, 220, 900, 0.03, 0.09, 0.9), 0.055)
    out += under(bubbles(rng, seconds, 9, 900, 2200, 0.01, 0.035, 0.9), 0.018)
    return out


def traffic(rng):
    seconds = 40.0

    def make(n):
        return bands(rng, n, [(28, 90, 1.0, 0.15, 0.25), (90, 300, 0.55, 0.2, 0.3), (300, 900, 0.14, 0.25, 0.4)])
    out = under(looped(make, seconds), 0.11)
    cars = np.zeros_like(out)
    count = 34
    for i in range(count):
        at = (i + rng.uniform(-0.45, 0.45)) * seconds / count
        width = rng.uniform(0.6, 1.5)
        m = T(width * 8)
        t = tt(m) - width * 4
        shape = 1 / (1 + (t / width) ** 2) ** 1.4 * env(m, width, width)
        heavy = rng.random() < 0.18
        tyre = band(rng, m, 120, 750 if heavy else 950)
        bright = band(rng, m, 700, 2600)
        car = tyre * shape + 0.3 * bright * shape ** 2.2 * rng.uniform(0.4, 1.0)
        f = rng.uniform(38, 55) if heavy else rng.uniform(65, 110)
        doppler = f * (1.0 - 0.07 * np.tanh(t / width))
        motor = harmonics(doppler, [1.0, 0.7, 0.45, 0.25, 0.12]) * (0.7 + 0.3 * wander(rng, m, 12))
        car += motor * shape * (0.5 if heavy else 0.14)
        direction = 1 if rng.random() < 0.5 else -1
        l, r = pan_gains(direction * np.tanh(t / (width * 1.3)) * 0.85)
        loud = rng.uniform(0.35, 1.0) * (1.25 if heavy else 1.0)
        start = T(at - width * 4)
        wrap_add(cars[0], car * l * loud, start)
        wrap_add(cars[1], car * r * loud, start)
    out += under(cars, 0.13)
    return on_loop(out, lambda x: lp(x, 5000))


def portsol_day(rng):
    seconds = 40.0

    def make(n):
        gust = np.clip(wander(rng, n, 0.22) * 1.3 - 0.1, 0.05, 1)
        air = bands(rng, n, [(90, 350, 0.7, 0.2, 0.4), (350, 1100, 0.5, 0.3, 0.55), (1100, 2600, 0.16, 0.45, 0.6)]) * (0.45 + 0.75 * gust)
        palms = np.zeros((2, n))
        for ch in range(2):
            own = np.clip(0.75 * gust + 0.35 * wander(rng, n, 0.6), 0, 1)
            flutter = wander(rng, n, 22, 0.1, 1.0) * wander(rng, n, 5, 0.4, 1.0)
            palms[ch] = (band(rng, n, 2200, 5200) + 0.5 * band(rng, n, 5200, 9500)) * flutter * own ** 2.2
        return under(air, 0.13) + under(palms, 0.06)
    out = looped(make, seconds)
    leaves = np.zeros_like(out)   # dry fronds ticking against each other
    for _ in range(90):
        at, side = rng.uniform(0, seconds), rng.uniform(-0.8, 0.8)
        for _ in range(int(rng.integers(3, 12))):
            m = T(rng.uniform(0.004, 0.018))
            place(leaves, band(rng, m, 1800, 7000) * decay(m, m / SR / 3, 0.001), at + rng.uniform(0, 0.35), rng.random() ** 2, side)
    return out + under(leaves, 0.012)


def portsol_night(rng):
    seconds = 40.0
    out = under(looped(lambda n: bands(rng, n, [(70, 300, 1.0, 0.1, 0.35), (300, 900, 0.35, 0.15, 0.5), (900, 3000, 0.07, 0.2, 0.5), (3000, 9000, 0.025, 0.1, 0.4)]), seconds), 0.09)
    out += under(crickets(rng, seconds, 7, 1.0), 0.023)
    boats = np.zeros_like(out)   # halyards tapping on masts, in little runs when a boat rocks
    masts = [(rng.uniform(1500, 2700), rng.uniform(-0.8, 0.8)) for _ in range(5)]
    at = 0.8
    while at < seconds:
        base, pan = masts[int(rng.integers(len(masts)))]
        when = at
        for _ in range(int(rng.integers(2, 6))):
            clink = partials(rng, 0.7, base * rng.uniform(0.99, 1.01), [(1, 1.0, 0.09), (2.32, 0.55, 0.06), (3.9, 0.3, 0.035), (0.52, 0.2, 0.12)])
            place(boats, clink, when, rng.uniform(0.3, 1.0), pan)
            when += rng.uniform(0.18, 0.5)
        at += rng.uniform(2.2, 5.5)
    return out + under(reverb_loop(rng, on_loop(boats, lambda x: lp(x, 6000)), 1.1, 0.35, 5000), 0.011)


def kirabashi_day(rng):
    seconds = 40.0
    n = T(seconds)
    out = under(looped(lambda m: bands(rng, m, [(45, 180, 1.0, 0.15, 0.3), (180, 600, 0.6, 0.3, 0.45), (600, 1600, 0.25, 0.5, 0.55), (1600, 4000, 0.07, 0.3, 0.4)]), seconds), 0.11)
    out += under(cicadas(rng, seconds, 6, 1.0, 3400, 6600), 0.038)
    for ch, base in enumerate((100.0, 120.0)):   # shop signs, very soft
        out[ch] += 0.003 * buzz(n, seconds, base, [0.5, 1.0, 0.4, 0.6, 0.2, 0.3, 0.1, 0.2])
    crowd = np.zeros((2, n))   # a murmur of people a street away
    for _ in range(420):
        place(crowd, syllable(rng, rng.uniform(110, 260)), rng.uniform(0, seconds), rng.uniform(0.2, 1.0), rng.uniform(-0.9, 0.9))
    return out + under(reverb_loop(rng, on_loop(crowd, lambda x: lp(x, 1300)), 1.2, 0.6, 1500), 0.022)


def kirabashi_night(rng):
    seconds = 40.0
    n = T(seconds)
    out = under(looped(lambda m: bands(rng, m, [(40, 150, 1.0, 0.1, 0.3), (150, 500, 0.45, 0.2, 0.4), (500, 1500, 0.14, 0.3, 0.5), (2500, 8000, 0.03, 0.15, 0.4)]), seconds), 0.09)
    for ch in range(2):   # neon tubes: a soft hum, and a fizz that flickers now and then
        hum = buzz(n, seconds, 100.0, [0.7, 1.0, 0.45, 0.35, 0.25, 0.18, 0.12, 0.1, 0.07, 0.05])
        out[ch] += under(hum, 0.014) * (0.85 + 0.15 * np.sin(TAU * round(0.2 * seconds) / seconds * tt(n) + 2 * ch))
    fizz = looped(lambda m: np.stack([band(rng, m, 3000, 7000) * np.clip(wander(rng, m, 3.0, -2.5, 1.0), 0, 1) * (0.5 + 0.5 * np.sin(TAU * 100 * tt(m))) ** 4 for _ in range(2)]), seconds)
    return out + 0.012 * fizz


def alpenhof_day(rng):
    seconds = 40.0

    def make(n):
        gust = np.clip(wander(rng, n, 0.18) * 1.4 - 0.2, 0.05, 1)
        wind = bands(rng, n, [(100, 320, 0.9, 0.2, 0.4), (320, 520, 0.5, 0.35, 0.8), (520, 800, 0.4, 0.45, 0.85),
                              (800, 1300, 0.2, 0.55, 0.85), (1300, 4000, 0.07, 0.4, 0.6)]) * (0.4 + 0.8 * gust)
        rush = np.stack([(band(rng, n, 500, 1800) + 0.5 * band(rng, n, 1800, 5000)) * wander(rng, n, 7, 0.55, 1.0) * side for side in (0.55, 1.0)])
        return under(wind, 0.11) + under(rush, 0.032)
    out = looped(make, seconds)
    out += under(bubbles(rng, seconds, 45, 500, 2600, 0.008, 0.035, 0.35, 0.45), 0.026)
    birds_ = np.zeros_like(out)
    at = 1.0
    while at < seconds:
        place(birds_, bird_phrase(rng), at, rng.uniform(0.25, 1.0), rng.uniform(-0.9, 0.6))
        at += rng.uniform(1.6, 4.5)
    return out + under(reverb_loop(rng, on_loop(birds_, lambda x: lp(x, 7500)), 1.4, 0.35, 5000), 0.012)


def alpenhof_night(rng):
    seconds = 40.0

    def make(n):
        low = bands(rng, n, [(60, 220, 1.0, 0.09, 0.55), (220, 420, 0.55, 0.12, 0.8), (420, 650, 0.25, 0.16, 0.9), (650, 1100, 0.09, 0.2, 0.9)])
        snow = bands(rng, n, [(3500, 10000, 1.0, 0.25, 0.7)], shared=0.15)   # dry snow sliding over snow
        return under(low, 0.1) + under(snow, 0.006)
    return looped(make, seconds)


def bellacosta_day(rng):
    seconds = 40.0
    out = under(looped(lambda n: bands(rng, n, [(80, 300, 1.0, 0.12, 0.35), (300, 1000, 0.45, 0.2, 0.45), (1000, 2800, 0.13, 0.3, 0.5)]), seconds), 0.085)
    return out + under(cicadas(rng, seconds, 8, 1.0, 3300, 7200), 0.055)


def bellacosta_night(rng):
    seconds = 40.0
    out = under(looped(lambda n: bands(rng, n, [(60, 250, 1.0, 0.1, 0.3), (250, 800, 0.3, 0.15, 0.4), (3000, 9000, 0.03, 0.15, 0.3)]), seconds), 0.06)

    def splash(n):
        x = np.stack([(band(rng, n, 700, 2500) + 0.75 * band(rng, n, 2500, 7500)) * wander(rng, n, 11, 0.6, 1.0) * wander(rng, n, 0.7, 0.8, 1.0) for _ in range(2)])
        return x * np.array([[1.0], [0.6]])
    fountain = under(looped(splash, seconds), 0.038) + under(bubbles(rng, seconds, 55, 700, 3200, 0.007, 0.028, 0.25, -0.35), 0.022)
    out += reverb_loop(rng, fountain, 0.7, 0.22, 5000)
    return out + under(crickets(rng, seconds, 8, 1.0), 0.029)


def rivermouth_day(rng):
    seconds = 40.0

    def make(n):
        roar = bands(rng, n, [(30, 110, 1.0, 0.15, 0.25), (110, 320, 0.8, 0.2, 0.3), (320, 800, 0.45, 0.3, 0.4),
                              (800, 1800, 0.22, 0.4, 0.45), (1800, 4500, 0.08, 0.3, 0.4)], shared=0.25)
        works = np.zeros((2, n))   # doors, carts, pallets somewhere
        for _ in range(int(n / SR * 1.4)):
            m = T(rng.uniform(0.05, 0.3))
            f = rng.uniform(150, 1200)
            x = band(rng, m, f * 0.6, f * 1.8) * decay(m, m / SR / 4, 0.004)
            place(works, x, rng.uniform(0, n / SR), rng.random() ** 2, rng.uniform(-1, 1))
        return under(roar, 0.14) + under(reverb_loop(rng, lp(works, 1800), 1.6, 0.6, 1800), 0.018)
    return looped(make, seconds)


def rivermouth_night(rng):
    seconds = 40.0
    out = under(looped(lambda n: bands(rng, n, [(30, 120, 1.0, 0.08, 0.3), (120, 350, 0.55, 0.12, 0.4), (350, 1000, 0.15, 0.2, 0.5), (3000, 8000, 0.02, 0.15, 0.4)], shared=0.25), seconds), 0.085)
    drips = np.zeros_like(out)
    for _ in range(4):   # each drip keeps its own slow time
        f, pan, every = rng.uniform(800, 2100), rng.uniform(-0.8, 0.8), rng.uniform(1.7, 4.3)
        every = seconds / round(seconds / every)
        at = rng.uniform(0, every)
        for k in range(int(round(seconds / every))):
            m = T(0.004)
            tick = bp(rng.standard_normal(m), 2000, 8000) * decay(m, 0.0008, 0.0002)
            place(drips, np.concatenate([tick * 0.3, bubble(rng, f * rng.uniform(0.94, 1.06), 0.07, 0.6)]), at + k * every + rng.uniform(-0.2, 0.2), rng.uniform(0.5, 1.0), pan)
    return out + under(reverb_loop(rng, drips, 1.4, 0.4, 4000), 0.01)
