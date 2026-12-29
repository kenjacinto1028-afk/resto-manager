"""Step 12.8: the sounds that are real recordings. All from freesound.org, each one CC0 (public domain).

The table says which recording, where the good piece starts (found by measuring for the steadiest stretch) and how it is cleaned.
The recordings themselves are not in the project: they are fetched into a temp folder when a sound is made again (the 128+ kbps previews).
"""
import os, subprocess, tempfile
import numpy as np
from blocks import SR, T, env, far, hp, looped, lp, rms

CACHE = os.path.join(tempfile.gettempdir(), 'cafe-freesound')

# id: (who made it, title)
SOURCES = {
    610325: ('jackmichaelking', 'Gentle ocean waves fizzing bubbles 2'), 692542: ('DangerLaef', 'Water Lapping Windy Day Gore Creek 2'),
    360632: ('Pfannkuchn', 'Calm wind at a marina, rattling at masts and rigging'), 75271: ('markystar', 'busy tokyo street evening rush'),
    42195: ('markystar', 'TokyoStreetAtNight 120'), 454841: ('Tonmeister88', 'Mountain Meadow Switzerland Birds Insects distant cowbells'),
    117513: ('klangfabrik', 'winter wind 01c'), 539790: ('denkmal', 'Cicadas Mediterranean'), 175020: ('sengjinn', 'AMBIENCE NIGHT FIELD CRICKET 01'),
    415027: ('roman_cgr', 'small fountain'), 352152: ('Kinoton', 'Hamburg City Traffic Ambience'), 385104: ('softwalls', 'XY City hum Night River ambience'),
    110310: ('nickpursehouse', 'Traffic medium city dry road'), 162318: ('Mxsmanic', 'Playground noises in Luxembourg Gardens'),
    166707: ('Snapper4298', 'seagull 2'), 626174: ('JKata', 'Sparrows'), 440865: ('v23', 'Angry big dog barking - Far'), 208714: ('monotraum', 'ship horn'),
    380671: ('simgo', 'Distant Train Passing'), 501168: ('ayustat2001', 'Furin japanese wind chime'), 98154: ('hrhk', 'CuckooSignal'),
    824588: ('TicAshfield', 'St Peters Church, Kinver - Distant Tolling Bell'), 184477: ('nawerwohl02', 'cowbell mountain pastures'),
    745208: ('Patrick_Corra', 'Tawny owl hooting'), 509522: ('nickpursehouse', 'Scooter drive by'), 497561: ('16HPanskaWillheimova_Sara', '11-3 Tram bell'),
    469363: ('brunoboselli', 'Distant Ambulance Siren'), 378911: ('13gkopeckak', 'bell'), 630648: ('haulaway', 'single bark - small to medium dog')}
# the account numbers in the preview addresses
OWNER = {610325: 6089496, 692542: 16473, 360632: 627541, 75271: 384438, 42195: 384438, 454841: 8698364, 117513: 181941, 539790: 2396346, 175020: 2979997, 415027: 639300, 352152: 2247456, 385104: 6070740, 110310: 1665834, 162318: 630368, 166707: 33044, 626174: 966329, 440865: 1751509, 208714: 1756543, 380671: 5734792, 501168: 4648939, 98154: 1301136, 824588: 2047664, 184477: 740418, 745208: 8711646, 509522: 1665834, 497561: 10809263, 469363: 300738, 378911: 7026513, 630648: 7228277}


def fetch(i):
    path = os.path.join(CACHE, '%d.mp3' % i)
    if not os.path.exists(path):
        os.makedirs(CACHE, exist_ok=True)
        subprocess.run(['curl', '-sSf', '-m', '90', '-o', path + '.part', 'https://cdn.freesound.org/previews/%d/%d_%d-hq.mp3' % (i // 1000, i, OWNER[i])], check=True)
        os.replace(path + '.part', path)
    return path


def piece(i, start, n):
    """n samples from <start> seconds, stereo."""
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-nostdin', '-ss', str(start), '-i', fetch(i), '-t', str(n / SR + 0.1), '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-'],
                         capture_output=True, check=True).stdout
    x = np.frombuffer(raw, np.float32).reshape(-1, 2).T.astype(float)
    if x.shape[1] < n - T(0.1):
        raise RuntimeError('recording %d is too short from %s s' % (i, start))
    return np.pad(x, ((0, 0), (0, max(0, n - x.shape[1]))))[:, :n]


def bed(i, start, seconds=40, low=60, high=12000, overlap=3.0, smooth=0.0):
    """A loop. smooth 0..1: how much the slow ups and downs are evened out, so that no single car stands out each time round."""
    def make(n):
        x = lp(hp(piece(i, start, n), low), high, 8 if high < 9000 else 2)
        if smooth:
            w = T(0.4)
            level = np.sqrt(np.convolve(np.pad((x ** 2).mean(axis=0), w, mode='edge'), np.hanning(2 * w + 1) / w, mode='valid')) + 1e-9
            x = x * np.minimum(4.0, np.median(level) / level) ** smooth
        return x
    return lambda rng: looped(make, seconds, overlap)


def shot(i, start, seconds, low, high, fade_in=0.3, fade_out=0.8, distance=0.0):
    """One passing sound, mono (left microphone: one of the takes has its right side turned over)."""
    def make(rng):
        n = T(seconds)
        x = lp(hp(piece(i, start, n)[0], low), high) * env(n, fade_in, fade_out)
        return far(rng, np.concatenate([x, np.zeros(T(0.8))]), distance, 1.6, 0.35) if distance else x
    return make


def bellacosta_night(rng):
    crickets, water = bed(175020, 12)(rng), bed(415027, 1.5, high=6000)(rng)
    return crickets / rms(crickets) + 0.4 * water / rms(water)


MAKERS = {
    'portsol_night': bed(360632, 47.5), 'kirabashi_day': bed(75271, 150.5, smooth=0.6), 'kirabashi_night': bed(42195, 106, smooth=0.4),
    'alpenhof_day': bed(454841, 7), 'alpenhof_night': bed(117513, 54), 'bellacosta_day': bed(539790, 2.5), 'bellacosta_night': bellacosta_night,
    'rivermouth_day': bed(352152, 104, smooth=0.4), 'rivermouth_night': bed(385104, 89, high=7500, smooth=0.3),
    'traffic': bed(110310, 6.5, smooth=0.3), 'waves': bed(610325, 25, 48, low=50), 'river': bed(692542, 0.5, 36, smooth=0.4),
    'kids_playing': bed(162318, 76, 24, low=150, high=6000, smooth=0.4),
    'gull': shot(166707, 0, 6, 700, 9000, 0.05), 'birds': shot(626174, 5, 5, 1500, 12000), 'dog_far': shot(440865, 8.3, 4.9, 200, 5000),
    'ship_horn': shot(208714, 11.1, 5.2, 60, 3000, 0.1, 0.8, 1200), 'train': shot(380671, 17, 9, 60, 6000, 2.5, 3), 'chime': shot(501168, 0.2, 4, 1000, 12000, 0.02),
    'crossing_chirp': shot(98154, 2, 5, 500, 6000), 'church_bell': shot(824588, 1.7, 5.0, 120, 5000, 0.02, 0.5, 2200), 'cowbells': shot(184477, 14.5, 6, 500, 9000, 0.6, 1.2),
    'owl': shot(745208, 22, 6.6, 350, 2500, 0.4), 'scooter': shot(509522, 1, 8.5, 90, 5000, 1.5, 2.5), 'tram_bell': shot(497561, 0.25, 2.1, 300, 9000, 0.02, 0.5),
    'siren_far': shot(469363, 10, 9, 300, 2500, 2.5, 3, 1800), 'bike_bell': shot(378911, 0.72, 1.6, 700, 12000, 0.01, 0.4), 'dog_bark': shot(630648, 0.72, 0.75, 150, 9000, 0.01, 0.15)}
