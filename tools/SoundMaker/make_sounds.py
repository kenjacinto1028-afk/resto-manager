#!/usr/bin/env python3
"""Step 12.8: makes the city sounds (spec docs/specs/12.8-city-sounds.md): most from free recordings (recorded.py), the rest synthesised.

    python3 tools/SoundMaker/make_sounds.py                    write every file into Assets/_Game/Resources/Audio and measure it
    python3 tools/SoundMaker/make_sounds.py --only gull owl    only these files
    python3 tools/SoundMaker/make_sounds.py --preview <folder> a 30 s day and night mp3 per city, mixed with the game's numbers
    python3 tools/SoundMaker/make_sounds.py --measure          measure the files that are there

Recordings are fetched from freesound.org the first time. Needs numpy, scipy and ffmpeg (with libvorbis and libmp3lame). Every file has its own fixed seed.
The sounds are in loops.py (city beds, traffic, water), street.py (street people) and calls.py (passing sounds).
"""
import argparse, os, re, subprocess, sys, tempfile
from multiprocessing import Pool

os.environ.setdefault('OMP_NUM_THREADS', '1')
os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import numpy as np
from scipy import signal
from scipy.io import wavfile
from scipy.ndimage import maximum_filter1d, uniform_filter1d

import calls, loops, recorded, street
from blocks import SR, T, env, hp, on_loop, rng_for

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
AUDIO = os.path.join(ROOT, 'Assets', '_Game', 'Resources', 'Audio')
CITY = os.path.join(ROOT, 'Assets', '_Game', 'Scripts', 'Core', 'City')
# Vorbis quality: the spec says q4, but 17 loops at q4 pass the 6 MB budget by far.
QUALITY = '0.7'

# name: (folder, maker, loudness target in LUFS)
LOOPS = {name: ('Ambience', getattr(loops, name), -28) for name in [
    c + d for c in ('portsol', 'kirabashi', 'alpenhof', 'bellacosta', 'rivermouth') for d in ('_day', '_night')]}
LOOPS['traffic'] = ('Ambience', loops.traffic, -27)
LOOPS['waves'] = ('Ambience', loops.waves, -26)
LOOPS['river'] = ('Ambience', loops.river, -26)
LOOPS['busker_guitar'] = ('Spots', street.busker_guitar, -24)
LOOPS['busker_accordion'] = ('Spots', street.busker_accordion, -24)
LOOPS['busker_shamisen'] = ('Spots', street.busker_shamisen, -24)
LOOPS['kids_playing'] = ('Spots', street.kids_playing, -28)
SHOTS = {name: ('Calls', getattr(calls, name), -24) for name in [
    'birds', 'dog_far', 'gull', 'ship_horn', 'crossing_chirp', 'train', 'chime', 'cowbells', 'church_bell', 'owl',
    'swallows', 'scooter', 'tram_bell', 'siren_far']}
SHOTS['bike_bell'] = ('Sfx', calls.bike_bell, -24)
SHOTS['dog_bark'] = ('Sfx', calls.dog_bark, -24)
# a recording takes the place of the synthesised sound of the same name
for group in (LOOPS, SHOTS):
    for name in group:
        if name in recorded.MAKERS:
            group[name] = (group[name][0], recorded.MAKERS[name], group[name][2])
ALL = dict(LOOPS, **SHOTS)


def path_of(name):
    return os.path.join(AUDIO, ALL[name][0], name + '.ogg')


# ---------------------------------------------------------------- loudness, peaks, files

def k_weight(x):
    """ITU-R BS.1770 pre-filter."""
    f0, g, q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    k = np.tan(np.pi * f0 / SR)
    vh = 10 ** (g / 20)
    vb = vh ** 0.4996667741545416
    a0 = 1 + k / q + k * k
    x = signal.lfilter([(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0],
                       [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0], x, axis=-1)
    f0, q = 38.13547087602444, 0.5003270373238773
    k = np.tan(np.pi * f0 / SR)
    a0 = 1 + k / q + k * k
    return signal.lfilter([1, -2, 1], [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0], x, axis=-1)


def lufs(x):
    y = k_weight(np.atleast_2d(x))
    size, hop = T(0.4), T(0.1)
    if y.shape[1] < size:
        y = np.pad(y, ((0, 0), (0, size - y.shape[1])))
    total = np.concatenate([[0], np.cumsum(np.sum(y * y, axis=0))])
    starts = np.arange(0, y.shape[1] - size + 1, hop)
    power = (total[starts + size] - total[starts]) / size
    loud = lambda p: -0.691 + 10 * np.log10(p + 1e-20)
    power = power[loud(power) > -70]
    if len(power) == 0:
        return -70.0
    power = power[loud(power) > loud(power.mean()) - 10]
    return float(loud(power.mean()))


def true_peak(x):
    return float(20 * np.log10(np.max(np.abs(signal.resample_poly(np.atleast_2d(x), 4, 1, axis=-1))) + 1e-12))


def limit(x, ceiling, wrap):
    """Holds the peaks under the ceiling with a short, smooth dip in the gain."""
    up = np.abs(signal.resample_poly(x, 4, 1, axis=-1))
    peak = up[..., :x.shape[-1] * 4].max(axis=0).reshape(-1, 4).max(axis=1)
    w = T(0.008) | 1
    mode = 'wrap' if wrap else 'nearest'
    need = np.minimum(1.0, ceiling / (maximum_filter1d(peak, 2 * w + 1, mode=mode) + 1e-12))
    return x * uniform_filter1d(need, w, mode=mode)


def master(name, x):
    """Cleans, trims and brings a take to its loudness with the peaks under -3 dBTP."""
    target = ALL[name][2]
    loop = name in LOOPS
    x = np.atleast_2d(np.asarray(x, dtype=float))
    if loop:   # no rumble below hearing
        x = on_loop(x, lambda a: hp(a, 25))
    else:
        x = hp(x, 40)
        loud = np.where(np.abs(x[0]) > np.max(np.abs(x)) * 10 ** (-46 / 20))[0]
        x = x[:, loud[0]:min(x.shape[1], loud[-1] + T(0.05), loud[0] + T(9.5))]
        if x.shape[1] < T(1.0):
            x = np.pad(x, ((0, 0), (0, T(1.0) - x.shape[1])))
        x = x * env(x.shape[1], 0.006, min(0.3, x.shape[1] / SR * 0.2), 1.0)
    ceiling = 10 ** (-4.2 / 20)   # leaves room for what the encoder adds
    gain = 10 ** ((target - lufs(x)) / 20)
    for _ in range(6):
        y = x * gain
        if true_peak(y) > -4.2:
            y = limit(y, ceiling, loop)
        miss = target - lufs(y)
        if abs(miss) < 0.15:
            break
        gain *= 10 ** (miss / 20)
    return y


def write_wav(path, x):
    wavfile.write(path, SR, np.atleast_2d(x).T.astype(np.float32))


def ffmpeg(*args):
    r = subprocess.run(['ffmpeg', '-hide_banner', '-nostdin', '-y'] + list(args), capture_output=True)
    if r.returncode:
        raise RuntimeError(r.stderr.decode(errors='replace')[-2000:])
    return r


def read(path):
    """Decoded samples, shape (channels, n)."""
    probe = subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=channels', '-of', 'csv=p=0', path], capture_output=True, check=True)
    ch = int(probe.stdout.decode().split()[0])
    raw = ffmpeg('-i', path, '-f', 'f32le', '-acodec', 'pcm_f32le', '-ar', str(SR), '-').stdout
    return np.frombuffer(raw, np.float32).reshape(-1, ch).T.astype(float)


def encode(y, out):
    with tempfile.TemporaryDirectory() as d:
        wav = os.path.join(d, 'a.wav')
        write_wav(wav, y)
        # bitexact: no random stream number, so the same seed gives the same bytes
        ffmpeg('-i', wav, '-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', QUALITY, '-fflags', '+bitexact', '-flags:a', '+bitexact', out)


def seam_step(x):
    """The step from the last sample to the first, against a large step inside the file (1 = as large as one in a hundred)."""
    steps = np.percentile(np.abs(np.diff(x, axis=1)), 99, axis=1)
    return float(np.max(np.abs(x[:, 0] - x[:, -1]) / (steps + 1e-9)))


def make(name):
    y = master(name, ALL[name][1](rng_for(name)))
    out = path_of(name)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    if name not in LOOPS:
        encode(y, out)
        return measure(name)
    # the encoder's noise can leave a tick at the seam: a loop may start anywhere, so try a few starts a few ms apart
    best, chosen = None, 0
    for k in range(12):
        encode(np.roll(y, -k * 173, axis=1), out)
        step = seam_step(read(out))
        if best is None or step < best:
            best, chosen = step, k
        if step < 0.6:
            break
    if chosen != k:
        encode(np.roll(y, -chosen * 173, axis=1), out)
    return measure(name)


def tone_prominence(x):
    """The most any narrow tone that is there most of the time stands over its surroundings, in dB, and at which pitch."""
    f, _, spec = signal.stft(x.mean(axis=0), SR, nperseg=8192, noverlap=4096, boundary=None, padded=False)
    db = 10 * np.log10(np.median(np.abs(spec) ** 2, axis=1) + 1e-20)
    best, at = 0.0, 0.0
    for i in np.where((f > 60) & (f < 12000))[0]:
        lo, hi = np.searchsorted(f, [f[i] * 2 ** (-1 / 3), f[i] * 2 ** (1 / 3)])
        d = db[i] - np.median(db[max(0, min(lo, i - 8)):max(hi, i + 9)])
        if d > best:
            best, at = d, f[i]
    return float(best), float(at)


def measure(name):
    path = path_of(name)
    r = ffmpeg('-nostats', '-i', path, '-af', 'ebur128=peak=true', '-f', 'null', '-').stderr.decode(errors='replace')
    summary = r[r.rindex('Summary:'):]
    x = read(path)
    row = {'name': name, 'folder': ALL[name][0], 'seconds': x.shape[1] / SR, 'ch': x.shape[0], 'bytes': os.path.getsize(path),
           'lufs': float(re.search(r'I:\s+(-?[\d.]+) LUFS', summary).group(1)),
           'peak': float(re.search(r'Peak:\s+(-?[\d.]+) dBFS', summary).group(1))}
    if name in LOOPS:
        # the step from the last sample to the first, and the share of the steps in the whole file that are smaller
        steps = np.abs(np.diff(x, axis=1))
        jump = np.abs(x[:, 0] - x[:, -1])
        row['jump'] = float(jump.max())
        row['jump_pct'] = float(max((steps[c] < jump[c]).mean() for c in range(x.shape[0])) * 100)
        # the change in level over the seam (100 ms each side), against the same change anywhere else
        w = T(0.1)
        wrapped = np.concatenate([x, x[:, :w]], axis=1)
        level = lambda a: 10 * np.log10(np.mean(wrapped[:, a:a + w] ** 2) + 1e-20)
        row['seam_db'] = float(level(x.shape[1]) - level(x.shape[1] - w))
        others = np.array([level(a + w) - level(a) for a in range(0, x.shape[1] - 2 * w, w // 2)])
        row['seam_pct'] = float((np.abs(others) < abs(row['seam_db'])).mean() * 100)
        row['tone'], row['tone_hz'] = tone_prominence(x)
    return row


def report(rows):
    print('%-18s %-9s %5s %2s %6s %6s %6s %7s %5s %7s %4s %s' % ('file', 'folder', 'sec', 'ch', 'KB', 'LUFS', 'dBTP', 'jump', 'pct', 'seam dB', 'pct', 'tone dB @Hz'))
    for r in rows:
        line = '%-18s %-9s %5.1f %2d %6.0f %6.1f %6.1f' % (r['name'], r['folder'], r['seconds'], r['ch'], r['bytes'] / 1024, r['lufs'], r['peak'])
        if 'jump' in r:
            line += ' %7.4f %5.1f %7.2f %4.0f %5.1f @%.0f' % (r['jump'], r['jump_pct'], r['seam_db'], r['seam_pct'], r['tone'], r['tone_hz'])
        print(line)
    print('total of these files: %.2f MB (%d files)' % (sum(r['bytes'] for r in rows) / 1e6, len(rows)))


# ---------------------------------------------------------------- previews with the game's numbers

def parse_table():
    """The numbers of Core/City/CitySounds.cs, so that the preview mixes as the game does."""
    src = open(os.path.join(CITY, 'CitySounds.cs'), encoding='utf-8').read()
    num = {k: float(v) for k, v in re.findall(r'const double (\w+) = ([-\d.]+);', src)}
    for key in ('TrafficHours', 'TrafficLevels'):
        num[key] = [float(v) for v in re.search(key + r' = \{([^}]*)\}', src).group(1).split(',')]
    ids = dict(re.findall(r'(\w+) = "(\w+)"', open(os.path.join(CITY, 'World.cs'), encoding='utf-8').read()))
    passing = lambda s: [(n, float(lo), float(hi), float(v)) for n, _, lo, hi, v in re.findall(r'C\("(\w+)", (true|false), ([\d.]+), ([\d.]+), ([\d.]+)\)', s)]
    cities = []
    for row in src.split('new CitySound {')[1:]:
        who = re.search(r'City = ([\w.]+)', row).group(1)
        day, night = row.split('NightCalls')
        water = re.search(r'Water = "(\w*)"', row)
        z = re.search(r'WaterZ = ([-\d.]+)', row)
        cities.append({
            'city': 'home' if who == 'Balance.World.Home' else ids[who.split('.')[-1]],
            'day': re.search(r'Day = "(\w+)"', row).group(1), 'night': re.search(r'Night = "(\w+)"', row).group(1),
            'traffic': float(re.search(r'Traffic = ([\d.]+)', row).group(1)),
            'water': water.group(1) if water else '', 'water_z': float(z.group(1)) if z else 0.0,
            'day_calls': passing(day), 'night_calls': passing(night)})
    if len(cities) != 6 or not all(c['day_calls'] and c['night_calls'] for c in cities):
        raise RuntimeError('CitySounds.cs could not be read: keep its table in the shape it has')
    return num, cities


def traffic_level(num, city, hour):
    hours, levels = num['TrafficHours'], num['TrafficLevels']
    xs = [hours[-1] - 24] + hours + [hours[0] + 24]
    ys = [levels[-1]] + levels + [levels[0]]
    level = np.interp(hour % 24, xs, ys) * city['traffic']
    if city['city'] == 'bellacosta' and num['PauseFrom'] <= hour < num['PauseUntil']:
        level *= num['PauseFactor']
    return float(level)


def water_level(num, city, target_z):
    d = abs(city['water_z'] - target_z)
    share = np.clip((d - num['WaterNear']) / (num['WaterFar'] - num['WaterNear']), 0, 1)
    return float(1 - (1 - num['WaterFarLevel']) * share)


def preview_one(job):
    folder, city, day = job
    num, _ = parse_table()
    rng = rng_for('preview_' + city['city'] + str(day))
    n = T(30)
    start_z = 4.5   # where the camera looks when the game starts (IsoCameraRig)

    def loop(name):
        x = read(os.path.join(AUDIO, 'Ambience', name + '.ogg'))
        return np.tile(x, (1, n // x.shape[1] + 1))[:, :n]
    mix = loop(city['day'] if day else city['night'])
    hour = 13.0 if day else 22.0
    if city['traffic'] > 0:
        mix = mix + loop('traffic') * traffic_level(num, city, hour)
    if city['water']:
        mix = mix + loop(city['water']) * water_level(num, city, start_z)
    passing = city['day_calls' if day else 'night_calls']
    # each call is heard at least once in the 30 s; after that its own pauses apply; never two at once
    due = [2.0 + i * 11.0 + rng.uniform(0, 3) for i in range(len(passing))]
    quiet, now = 0.0, 0.0
    while now < 30:
        for i, (name, lo, hi, volume) in enumerate(passing):
            if now < due[i] or now < quiet:
                continue
            x = read(os.path.join(AUDIO, 'Calls', name + '.ogg'))[0]
            length = len(x) / SR
            if now + length > 30:
                due[i] = 99
                continue
            pan = rng.uniform(0.2, 0.8) * rng.choice([-1, 1])
            s = T(now)
            mix[0, s:s + len(x)] += x * volume * min(1.0, 1 - pan)   # as Unity pans a mono source
            mix[1, s:s + len(x)] += x * volume * min(1.0, 1 + pan)
            due[i] = now + length + rng.uniform(lo, hi)
            quiet = now + length + 1.5
        now += 0.1
    mix = np.clip(mix * env(n, 0.3, 0.6, 1.0), -1, 1)
    out = os.path.join(folder, '%s_%s.mp3' % (city['city'], 'day' if day else 'night'))
    with tempfile.TemporaryDirectory() as d:
        wav = os.path.join(d, 'a.wav')
        write_wav(wav, mix)
        ffmpeg('-i', wav, '-c:a', 'libmp3lame', '-q:a', '2', out)
    return '%s  %.1f LUFS  %.1f dBTP' % (out, lufs(mix), true_peak(mix))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('--preview', metavar='FOLDER')
    ap.add_argument('--measure', action='store_true')
    ap.add_argument('--only', nargs='+', metavar='NAME')
    args = ap.parse_args()
    names = args.only or list(ALL)
    unknown = [n for n in names if n not in ALL]
    if unknown:
        sys.exit('unknown: ' + ', '.join(unknown))
    with Pool() as pool:
        if args.preview:
            os.makedirs(args.preview, exist_ok=True)
            _, cities = parse_table()
            for line in pool.map(preview_one, [(args.preview, c, d) for c in cities for d in (True, False)], chunksize=1):
                print(line)
        else:
            report(pool.map(measure if args.measure else make, names, chunksize=1))


if __name__ == '__main__':
    main()
