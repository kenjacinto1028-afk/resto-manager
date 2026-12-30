"""City music: makes Resources/Audio/Music/<name>.ogg from downloaded CC0 songs (docs/CREDITS.md lists where each comes from).

  python3 music.py <folder with the downloads>            all songs of PICKS
  python3 music.py <folder> --preview <out folder>        mp3s of picks and spares, same loudness as in the game

To swap a song: exchange its line in PICKS with one from SPARES and run it again. Needs only ffmpeg.
"""
import json, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor

LUFS, PEAK = -19.5, -2.0   # as loud as the five home songs
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/_Game/Resources/Audio/Music")

# name in the game: downloaded file
PICKS = {
    "portsol_day": "Bleu.mp3",
    "portsol_day_2": "Ukulele Song.mp3",
    "portsol_evening": "vintage_hawaii.mp3",
    "kirabashi_day": "Tatami Tea.mp3",
    "kirabashi_day_2": "hot_spring_town_1.ogg",
    "kirabashi_evening": "midnight_cruiser_0.mp3",
    "alpenhof_day": "Dancing at the Inn.mp3",
    "alpenhof_day_2": "Icicles Melting.mp3",
    "alpenhof_evening": "snow_city.mp3",
    "bellacosta_day": "Champ de tournesol.mp3",
    "bellacosta_day_2": "GypsyAlex _0.mp3",
    "bellacosta_evening": "Night in Venice.mp3",
    "rivermouth_day": "Study and Relax.mp3",
    "rivermouth_day_2": "Martini Sunset.mp3",
    "rivermouth_evening": "Bass Meant Jazz.mp3",
}
SPARES = {
    "portsol_spare_1": "Reggae (Sketch).mp3",
    "portsol_spare_2": "Oceanside_0.mp3",
    "kirabashi_spare_1": "tyhosigarden3_0.ogg",
    "kirabashi_spare_2": "City Sunshine.mp3",
    "alpenhof_spare_1": "Windy Old Weather.mp3",
    "alpenhof_spare_2": "the_accordion_sample_iv_0.ogg",
    "bellacosta_spare_1": "La Citadelle.mp3",
    "bellacosta_spare_2": "Just you and me_2.mp3",
    "rivermouth_spare_1": "Compy Jazz.mp3",
    "rivermouth_spare_2": "Bartender_0.mp3",
}
CUT = {"Bleu.mp3": 203}   # seconds; after this only silence and a stray noise
# no silence at either end, so the crossfade never fades into nothing
TRIM = "silenceremove=start_periods=1:start_threshold=-50dB,areverse,silenceremove=start_periods=1:start_threshold=-50dB,areverse"


def ffmpeg(*args):
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostdin", "-y", *args], capture_output=True, text=True)
    if r.returncode:
        raise RuntimeError(r.stderr[-800:])
    return r.stderr


def make(src, dst, codec):
    src_args = ["-t", str(CUT.get(os.path.basename(src), 9999)), "-i", src]
    log = ffmpeg(*src_args, "-map", "0:a:0", "-af", TRIM + ",loudnorm=print_format=json", "-f", "null", "-")
    m = json.loads(re.search(r"\{[^{}]*\}\s*$", log[:log.rindex("}") + 1]).group(0))
    gain = LUFS - float(m["input_i"])
    # one fixed gain keeps the song's own dynamics; the limiter only catches the few peaks above PEAK
    ffmpeg(*src_args, "-map", "0:a:0", "-map_metadata", "-1", "-af",
           f"{TRIM},aresample=176400,volume={gain:.2f}dB,alimiter=limit={10 ** (PEAK / 20):.4f}:level=0,aresample=44100,afade=t=in:d=0.05",
           "-ac", "2", *codec, dst)
    print(f"{os.path.basename(dst):28} {gain:+5.1f} dB, highest peak was {float(m['input_tp']) + gain:+5.1f}")


if __name__ == "__main__":
    folder = sys.argv[1]
    if "--preview" in sys.argv:
        out, songs, ext, codec = sys.argv[sys.argv.index("--preview") + 1], {**PICKS, **SPARES}, ".mp3", ["-b:a", "96k"]
    else:
        out, songs, ext, codec = OUT, PICKS, ".ogg", ["-c:a", "libvorbis", "-q:a", "1"]
    os.makedirs(out, exist_ok=True)
    with ThreadPoolExecutor(4) as pool:
        list(pool.map(lambda n: make(os.path.join(folder, songs[n]), os.path.join(out, n + ext), codec), songs))
