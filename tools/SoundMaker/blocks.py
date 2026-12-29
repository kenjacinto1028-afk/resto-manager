"""Building blocks of make_sounds.py: noise, filters, loops, throats and strings."""
import zlib

import numpy as np
from scipy import signal

SR = 44100
TAU = 2 * np.pi


def rng_for(name):
    return np.random.default_rng(zlib.crc32(name.encode()) + 1208)


def T(seconds):
    return int(round(seconds * SR))


def tt(n):
    return np.arange(n) / SR


def sos(kind, freq, order=2):
    return signal.butter(order, freq, kind, fs=SR, output='sos')


def lp(x, f, order=2):
    return signal.sosfilt(sos('lowpass', f, order), x, axis=-1)


def hp(x, f, order=2):
    return signal.sosfilt(sos('highpass', f, order), x, axis=-1)


def bp(x, lo, hi, order=2):
    return signal.sosfilt(sos('bandpass', [lo, hi], order), x, axis=-1)


def reson(x, f, q):
    b, a = signal.iirpeak(f, q, fs=SR)
    return signal.lfilter(b, a, x, axis=-1)


def rms(x):
    return float(np.sqrt(np.mean(x * x)) + 1e-12)


def under(x, level):
    """The layer at this RMS."""
    return x * (level / rms(x))


def band(rng, n, lo, hi, order=2):
    """Noise in one band with an RMS of 1."""
    pre = T(0.3)
    return under(bp(rng.standard_normal(n + pre), lo, hi, order)[pre:], 1.0)


def brown(rng, n, lo=20.0, hi=400.0):
    pre = T(0.5)
    x = signal.lfilter([1.0], [1.0, -0.995], rng.standard_normal(n + pre))
    return under(bp(x, lo, hi)[pre:], 1.0)


def wander(rng, n, rate, lo=0.0, hi=1.0):
    """A smooth random curve between lo and hi that turns about <rate> times a second."""
    k = max(4, int(n / SR * rate) + 3)
    pts = rng.random(k)
    x = np.linspace(0, k - 1.001, n)
    i = x.astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    return lo + (hi - lo) * (pts[i] * (1 - f) + pts[i + 1] * f)


def bands(rng, n, rows, shared=0.35):
    """Stereo noise made of several bands, each moving slowly on its own. A row: (low, high, level, turns/s, depth).
    Each channel has its own noise (and a little of a common one), so the two ears never hear the same thing."""
    out = np.zeros((2, n))
    for lo, hi, level, rate, depth in rows:
        common = band(rng, n, lo, hi)
        together = wander(rng, n, rate)
        for ch in range(2):
            own = band(rng, n, lo, hi)
            move = 0.7 * together + 0.3 * wander(rng, n, rate * 1.3)
            out[ch] += level * (1 - depth + 2 * depth * move) * (np.sqrt(1 - shared) * own + np.sqrt(shared) * common)
    return out


def looped(make, seconds, overlap=3.0):
    """A loop of this length: make(n) gives a longer take, whose tail is laid over its head with equal power."""
    n, x = T(seconds), T(overlap)
    long = make(n + x)
    out = long[..., :n].copy()
    w = np.linspace(0, np.pi / 2, x)
    out[..., :x] = long[..., :x] * np.sin(w) + long[..., n:n + x] * np.cos(w)
    return out


def on_loop(x, fn):
    """Filters a loop on its own repeat, so that the seam stays closed."""
    pre = min(x.shape[-1], 2 * SR)
    return fn(np.concatenate([x[..., -pre:], x], axis=-1))[..., pre:]


def pan_gains(p):
    """p from -1 (left) to 1 (right), equal power."""
    a = (p + 1) * np.pi / 4
    return np.cos(a), np.sin(a)


def wrap_add(buf, x, start):
    """Adds x into a mono loop from sample <start>, running over the end into the start."""
    np.add.at(buf, (start + np.arange(len(x))) % len(buf), x)


def place(buf, sound, at, gain=1.0, pan=0.0):
    """Adds a mono sound into a stereo loop at <at> seconds."""
    l, r = pan_gains(pan)
    idx = (T(at) + np.arange(len(sound))) % buf.shape[-1]
    if len(sound) <= buf.shape[-1]:
        buf[0, idx] += gain * l * sound
        buf[1, idx] += gain * r * sound
    else:
        np.add.at(buf[0], idx, gain * l * sound)
        np.add.at(buf[1], idx, gain * r * sound)


def env(n, attack, release, curve_=2.0):
    """Rises in <attack> seconds, falls in the last <release> seconds."""
    e = np.ones(n)
    a, r = min(n, max(1, T(attack))), min(n, max(1, T(release)))
    e[:a] = np.sin(np.linspace(0, np.pi / 2, a)) ** curve_
    e[-r:] *= np.sin(np.linspace(np.pi / 2, 0, r)) ** curve_
    return e


def decay(n, tau, attack=0.002):
    e = np.exp(-tt(n) / tau)
    a = min(n, max(1, T(attack)))
    e[:a] *= np.linspace(0, 1, a)
    e[-min(n, 200):] *= np.linspace(1, 0, min(n, 200))
    return e


def curve(n, points):
    """Straight lines through (share of the length, value) points."""
    x, y = zip(*points)
    return np.interp(np.linspace(0, 1, n), x, y)


def harmonics(freq, amps, formants=None, width=0.25):
    """A tone that follows the pitch curve <freq>, with harmonics; formants = [(Hz, level)] shape them like a throat."""
    phase = TAU * np.cumsum(freq) / SR
    out = np.zeros(len(freq))
    for k, a in enumerate(amps, 1):
        f = freq * k
        g = a
        if formants:
            g = a * (0.08 + sum(level * np.exp(-0.5 * ((f - c) / (c * width)) ** 2) for c, level in formants))
        out += g * np.sin(k * phase) * (f < SR * 0.45)
    return out


def partials(rng, seconds, base, table):
    """A struck thing: inharmonic partials, each (ratio, level, decay seconds), with a slow beat."""
    n = T(seconds)
    t = tt(n)
    out = np.zeros(n)
    for ratio, level, tau in table:
        f = base * ratio * (1 + rng.uniform(-0.002, 0.002))
        if f > SR * 0.45:
            continue
        beat = rng.uniform(0.3, 2.0)
        out += level * np.exp(-t / tau) * (np.sin(TAU * f * t + rng.uniform(0, TAU)) + 0.45 * np.sin(TAU * (f + beat) * t))
    a = T(0.003)
    out[:a] *= np.linspace(0, 1, a)
    out[-T(0.05):] *= np.linspace(1, 0, T(0.05))
    return out


def reverb(rng, x, seconds, wet, damp=4000.0, predelay=0.02, circular=False):
    """A small synthetic room or hillside: decaying noise."""
    n = T(seconds)
    ir = lp(rng.standard_normal(n), damp) * np.exp(-tt(n) * 6.9 / seconds)
    ir = np.concatenate([np.zeros(T(predelay)), ir])
    ir /= np.sqrt(np.sum(ir * ir))
    tail = signal.fftconvolve(x, ir)
    if circular:
        y = np.zeros(len(x))
        wrap_add(y, tail, 0)
        return (1 - wet) * x + wet * y
    y = wet * tail
    y[:len(x)] += (1 - wet) * x
    return y


def reverb_loop(rng, buf, seconds, wet, damp=3000.0):
    return np.stack([reverb(rng, buf[ch], seconds, wet, damp, 0.015 + 0.007 * ch, circular=True) for ch in range(2)])


def far(rng, x, cutoff, seconds, wet):
    """Distance: the top goes and the room comes."""
    return reverb(rng, lp(x, cutoff), seconds, wet, damp=cutoff, predelay=0.03)


def chirp_note(rng, f0, f1, dur, bend=0.0, rough=0.0):
    n = T(dur)
    x = np.linspace(0, 1, n)
    f = f0 + (f1 - f0) * x + bend * np.sin(np.pi * x)
    f *= 1 + 0.008 * np.sin(TAU * rng.uniform(25, 45) * tt(n))
    y = harmonics(f, [1.0, 0.22, 0.06])
    if rough:
        y *= 1 - rough * (0.5 + 0.5 * np.sin(TAU * rng.uniform(70, 110) * tt(n)))
    return y * np.sin(np.pi * x) ** 1.3


def bird_phrase(rng):
    """One small bird: a few quick swept notes, some repeated."""
    parts = []
    base = rng.uniform(2600, 4800)
    for _ in range(int(rng.integers(2, 5))):
        f0 = base * rng.uniform(0.8, 1.35)
        f1 = base * rng.uniform(0.75, 1.3)
        bend = rng.uniform(-700, 900)
        dur = rng.uniform(0.04, 0.13)
        for _ in range(int(rng.integers(1, 4))):
            parts.append(chirp_note(rng, f0 * rng.uniform(0.98, 1.02), f1, dur * rng.uniform(0.9, 1.1), bend))
            parts.append(np.zeros(T(rng.uniform(0.02, 0.07))))
        parts.append(np.zeros(T(rng.uniform(0.03, 0.14))))
    return np.concatenate(parts)


def bubble(rng, f, dur, rise=0.5):
    """A water bubble: a short note whose pitch rises as it dies."""
    n = T(dur)
    x = np.linspace(0, 1, n)
    return np.sin(TAU * np.cumsum(f * (1 + rise * x)) / SR) * decay(n, dur / 4, 0.001)


def bubbles(rng, seconds, rate, lo, hi, short, long, spread, pan_mid=0.0):
    buf = np.zeros((2, T(seconds)))
    for _ in range(int(rate * seconds)):
        f = lo * (hi / lo) ** rng.random()
        place(buf, bubble(rng, f, rng.uniform(short, long), rng.uniform(0.1, 0.7)), rng.uniform(0, seconds),
              rng.random() ** 2.5, np.clip(pan_mid + rng.uniform(-spread, spread), -1, 1))
    return buf


VOWELS = [(800, 1300), (600, 1000), (450, 2100), (350, 2600), (500, 900), (700, 1700)]


def syllable(rng, f0, dur=None, vowel=None, breath=0.04):
    """A voice-like blip with no words in it: a pitched source through two mouth resonances."""
    n = T(dur or rng.uniform(0.09, 0.24))
    f = f0 * curve(n, [(0, rng.uniform(0.9, 1.1)), (0.4, rng.uniform(1.0, 1.25)), (1, rng.uniform(0.8, 1.15))])
    a, b = VOWELS[int(rng.integers(len(VOWELS))) if vowel is None else vowel]
    src = harmonics(f, [1 / k ** 0.9 for k in range(1, 14)]) + breath * rng.standard_normal(n)
    y = reson(src, a, 4) + 0.6 * reson(src, b, 6) + 0.05 * src
    return y * env(n, 0.02, n / SR * 0.4, 1.5)
