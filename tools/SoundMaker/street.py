"""The street people of make_sounds.py: three buskers and kids at play. Stereo loops; every melody is our own."""
from blocks import *


def hz(note):
    return 440.0 * 2 ** ((note - 69) / 12)


def pluck(rng, freq, seconds, bright, g=None):
    """A plucked string (Karplus-Strong), tuned with a fraction of a sample."""
    n = T(seconds)
    period = SR / freq - 0.5
    whole = int(period)
    frac = period - whole + 0.5
    if frac >= 1:
        whole, frac = whole + 1, frac - 1
    g = g or (0.994 if freq < 200 else 0.992)
    a = np.zeros(whole + 2)
    a[0], a[whole], a[whole + 1] = 1.0, -g * (1 - frac), -g * frac
    x = np.zeros(n)
    burst = lp(rng.standard_normal(whole), bright)
    burst -= np.roll(burst, max(1, whole // 7))   # where the finger plucks
    x[:whole] = burst - burst.mean()
    y = signal.lfilter([1.0], a, x)
    y[-T(0.08):] *= np.linspace(1, 0, T(0.08))
    return y / (np.max(np.abs(y)) + 1e-9)


def room(rng, mono, seconds, wet, damp):
    """A mono loop out in the street: a little room, different for each ear."""
    return np.stack([reverb(rng, mono, seconds, wet, damp, 0.012 + 0.011 * ch, circular=True) for ch in range(2)])


def busker_guitar(rng):
    """Our own eight bars in D, three beats each, at 1 s a beat of two quavers."""
    seconds = 24.0
    chords = [   # bass, then the three upper strings (MIDI notes)
        (50, 57, 62, 66), (47, 59, 62, 66), (43, 59, 62, 67), (45, 57, 61, 66),
        (52, 59, 62, 67), (54, 57, 61, 66), (43, 59, 62, 66), (45, 57, 62, 64)]
    patterns = [(0, 1, 2, 3, 2, 1), (0, 2, 1, 3, 1, 2)]
    mono = np.zeros(T(seconds))
    for bar, chord in enumerate(chords):
        for step, string in enumerate(patterns[1 if bar in (3, 7) else 0]):
            at = bar * 3.0 + step * 0.5 + rng.uniform(-0.012, 0.012) + (0.025 if step % 2 else 0)
            loud = (1.0 if step == 0 else 0.62) * rng.uniform(0.8, 1.0)
            y = pluck(rng, hz(chord[string]), 2.6 if step == 0 else 1.8, 3200 if step else 2400) * loud
            wrap_add(mono, y, T(max(0.0, at)))
        if bar in (1, 5, 7):   # a little turn at the end of the bar
            wrap_add(mono, pluck(rng, hz(chord[3] + 2), 1.4, 3000) * 0.4, T(bar * 3.0 + 2.75))
    body = on_loop(mono, lambda x: hp(lp(x * 0.7 + 0.5 * reson(x, 105, 4) + 0.45 * reson(x, 215, 5) + 0.2 * reson(x, 420, 6) + 0.1 * reson(x, 950, 4), 4200), 70))
    return room(rng, body, 0.9, 0.18, 3500)


def reed(rng, note, dur, cents):
    """One accordion note: two reeds a few cents apart, each a buzzy pulse, never quite steady."""
    n = T(dur)
    y = np.zeros(n)
    for side in (-0.5, 0.5):
        f = hz(note) * 2 ** (side * cents / 1200) * (1 + 0.0015 * (wander(rng, n, 5) - 0.5))
        y += harmonics(f, [np.sin(np.pi * k * 0.28) / k ** 0.9 for k in range(1, 19)])
    return y * env(n, 0.045, 0.09, 1.2)


def busker_accordion(rng):
    """Our own waltz in G, sixteen bars of 1.5 s: oom on the one, pah on two and three, a tune above."""
    seconds, beat = 24.0, 0.5
    # per bar: bass note, chord, tune as (note, beats); 0 is a rest
    G, C, D7, Em, Am = (55, 59, 62), (55, 60, 64), (54, 60, 62), (55, 59, 64), (57, 60, 64)
    bars = [
        (43, G, [(71, 2), (74, 1)]), (43, G, [(79, 2), (78, 1)]), (48, C, [(76, 1.5), (72, 0.5), (76, 1)]), (43, G, [(74, 3)]),
        (50, D7, [(72, 2), (69, 1)]), (50, D7, [(74, 1), (78, 1), (76, 1)]), (43, G, [(74, 2), (71, 1)]), (50, D7, [(69, 2), (0, 1)]),
        (52, Em, [(76, 2), (79, 1)]), (48, C, [(79, 1), (76, 1), (72, 1)]), (43, G, [(74, 1.5), (71, 0.5), (74, 1)]), (52, Em, [(76, 2), (71, 1)]),
        (45, Am, [(72, 1), (76, 1), (81, 1)]), (50, D7, [(78, 2), (72, 1)]), (43, G, [(71, 1), (69, 1), (66, 1)]), (43, G, [(67, 2), (0, 1)])]
    tune, left = np.zeros(T(seconds)), np.zeros(T(seconds))
    for i, (bass, chord, notes) in enumerate(bars):
        start = i * 3 * beat
        wrap_add(left, reed(rng, bass, 0.42, 6) * 0.75, T(start))
        for b in (1, 2):
            for note in chord:
                wrap_add(left, reed(rng, note, 0.24, 7) * 0.2 * (1.0 if b == 1 else 0.85), T(start + b * beat + rng.uniform(0, 0.012)))
        at = start
        for note, beats in notes:
            if note:
                wrap_add(tune, reed(rng, note, beats * beat * 0.97, 11) * rng.uniform(0.85, 1.0), T(at + rng.uniform(0, 0.01)))
            at += beats * beat
    mono = tune * 0.75 + left
    t = tt(len(mono))
    bellows = 0.8 + 0.2 * np.sin(np.pi * t / (6 * beat)) ** 2   # it breathes every two bars
    air = looped(lambda m: band(rng, m, 900, 4000), seconds)
    mono = (mono + 0.006 * air) * bellows
    mono = on_loop(mono, lambda x: hp(lp(0.6 * x + 0.5 * reson(x, 650, 2) + 0.4 * reson(x, 1600, 3), 4500), 90))
    return room(rng, mono, 1.0, 0.18, 3800)


def shamisen_note(rng, note, dur, loud, bend=0.0):
    """A sharp pluck with a plectrum: a bright string that buzzes against the neck, and a knock on the skin."""
    y = pluck(rng, hz(note), dur, 7500, 0.996)
    n = len(y)
    if bend:   # the finger pushes the string a little: read the note faster towards the end
        ratio = 2 ** (curve(n, [(0, 0), (0.08, 0), (0.3, bend), (1, bend)]) / 12)
        y = np.interp(np.clip(np.cumsum(ratio) - 1, 0, n - 1), np.arange(n), y)
    # sawari: the string touches near the nut while it swings widely, so the buzz follows the loudness
    buzzing = hp(np.tanh(6 * np.maximum(y - 0.12, 0)), 1500) * decay(n, 0.3, 0.001)
    m = T(0.09)
    knock = (np.sin(TAU * np.cumsum(curve(m, [(0, 260), (0.3, 180), (1, 170)])) / SR) * decay(m, 0.018, 0.001)
             + 0.5 * band(rng, m, 500, 2500) * decay(m, 0.006, 0.0005))
    y = y * decay(n, dur / 1.8, 0.001) + 0.55 * buzzing
    y[:m] += 0.7 * knock
    return y * loud


def busker_shamisen(rng):
    """Our own sparse phrase in the in scale on D (D Eb G A Bb), with room to breathe."""
    seconds = 24.0
    # (start second, note, loudness, length, bend in semitones)
    phrase = [
        (0.3, 50, 1.0, 2.2, 0), (1.5, 62, 0.8, 1.4, 0), (2.0, 63, 0.55, 0.8, 0), (2.35, 62, 0.75, 1.8, 0),
        (4.4, 67, 0.9, 1.6, 0), (5.1, 69, 0.7, 1.0, 0), (5.45, 70, 0.6, 0.7, 0), (5.75, 69, 0.85, 2.2, 0),
        (8.3, 62, 0.7, 0.8, 0), (8.6, 63, 0.65, 0.8, 0), (8.9, 67, 0.95, 2.4, 1),
        (11.6, 74, 0.9, 1.2, 0), (12.1, 70, 0.6, 0.8, 0), (12.4, 69, 0.7, 0.8, 0), (12.7, 67, 0.65, 0.8, 0), (13.1, 63, 0.85, 1.9, 0),
        (15.3, 50, 0.95, 1.4, 0), (15.75, 57, 0.7, 1.2, 0), (16.2, 62, 0.8, 1.6, 0),
        (17.9, 69, 0.75, 0.6, 0), (18.1, 69, 0.6, 0.6, 0), (18.3, 70, 0.9, 2.0, -1),
        (20.4, 67, 0.7, 0.8, 0), (20.9, 63, 0.75, 1.0, 0), (21.6, 62, 0.95, 2.6, 0), (22.5, 50, 0.5, 1.8, 0)]
    mono = np.zeros(T(seconds))
    for at, note, loud, dur, bend in phrase:
        wrap_add(mono, shamisen_note(rng, note, dur, loud, bend), T(at + rng.uniform(-0.01, 0.01)))
    mono = on_loop(mono, lambda x: hp(lp(0.7 * x + 0.5 * reson(x, 340, 3) + 0.4 * reson(x, 1250, 3) + 0.3 * reson(x, 2900, 4), 7000), 100))
    return room(rng, mono, 0.9, 0.16, 4500)


def kids_playing(rng):
    seconds = 24.0
    n = T(seconds)
    voices, laughs, steps, ball = (np.zeros((2, n)) for _ in range(4))
    kids = [(rng.uniform(270, 420), rng.uniform(-0.8, 0.8)) for _ in range(4)]
    at = 0.4
    while at < seconds:   # calls and chatter
        f0, pan = kids[int(rng.integers(4))]
        when = at
        lift = rng.uniform(0.9, 1.3)
        for _ in range(int(rng.integers(1, 6))):
            y = syllable(rng, f0 * lift * rng.uniform(0.92, 1.1))
            place(voices, y, when, rng.uniform(0.4, 1.0), pan)
            when += len(y) / SR + rng.uniform(0.0, 0.09)
        at += rng.uniform(0.9, 2.3)
    for at in (3.7, 9.9, 15.2, 21.4):
        f0, pan = kids[int(rng.integers(4))]
        for k in range(int(rng.integers(4, 7))):
            y = syllable(rng, f0 * 1.5 * (1 - 0.05 * k), rng.uniform(0.07, 0.11), int(rng.integers(0, 2)), 0.18)
            place(laughs, y, at + k * rng.uniform(0.14, 0.17), 1.0 - 0.1 * k, pan)
    for at in (1.5, 7.2, 12.4, 17.8, 22.6):   # running past
        pan, way, gap = rng.uniform(-0.9, 0.9), rng.choice([-1, 1]), rng.uniform(0.19, 0.26)
        for k in range(int(rng.integers(7, 13))):
            m = T(0.07)
            thud = band(rng, m, 70, 380) * decay(m, 0.014, 0.004) + 0.25 * band(rng, m, 900, 3000) * decay(m, 0.006, 0.001)
            place(steps, thud, at + k * gap * rng.uniform(0.92, 1.08), rng.uniform(0.5, 1.0) * np.sin(np.pi * (k + 1) / 14), np.clip(pan + way * 0.08 * k, -1, 1))
    for start, pan in ((5.6, -0.4), (13.9, 0.5), (19.6, 0.1)):   # a ball, bouncing to rest
        at, gap, loud = start, 0.52, 1.0
        while gap > 0.09:
            m = T(0.16)
            f = curve(m, [(0, 190), (0.25, 130), (1, 120)])
            knock = np.sin(TAU * np.cumsum(f) / SR) * decay(m, 0.035, 0.002) + 0.2 * band(rng, m, 500, 2000) * decay(m, 0.008, 0.001)
            place(ball, knock, at, loud, pan)
            at, gap, loud = at + gap, gap * 0.74, loud * 0.72
    mix = under(voices, 0.05) + under(laughs, 0.025) + under(steps, 0.018) + under(ball, 0.022)
    mix = reverb_loop(rng, on_loop(mix, lambda x: lp(x, 3600)), 1.1, 0.35, 3000)
    return mix + under(looped(lambda m: bands(rng, m, [(120, 500, 1.0, 0.2, 0.3), (500, 1800, 0.25, 0.3, 0.4)]), seconds), 0.004)
