using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// All the sound of the game: music that changes with the time of day (crossfading), the sound of the city you are
    /// in (step 12.8: bed, traffic, water, passing calls and street people, see <see cref="CitySounds"/>), rain and grill
    /// ambience, and sound effects that react to what happens in the game brain (a sale, the end of the day...).
    /// To swap a sound, replace the file under Resources/Audio and keep its name. A missing sound never breaks
    /// anything: it logs one warning and is skipped. Volumes (Master, Music, Ambience, Effects) are saved in PlayerPrefs.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        /// <summary>The one director (null before the game is set up).</summary>
        public static AudioDirector Instance { get; private set; }

        private const string MusicFolder = "Audio/Music/";
        private const string AmbienceFolder = "Audio/Ambience/";
        private const string SfxFolder = "Audio/Sfx/";
        private const string JingleFolder = "Audio/Jingles/";
        private const string CallFolder = "Audio/Calls/";
        private const string SpotFolder = "Audio/Spots/";
        // full paths of the loops, built once (no new strings every frame)
        private const string Path_traffic = AmbienceFolder + CitySounds.TrafficLoop;
        private const string Path_rain = AmbienceFolder + "rain";
        private const string Path_grill_sizzle_loop = SfxFolder + "grill_sizzle_loop";
        private const float MusicFade = 3f;

        // ---- volumes (0..1), saved between games
        private float _master = 0.8f, _music = 0.45f, _ambience = 0.6f, _effects = 0.8f;
        private bool _muted;

        public float Master { get { return _master; } set { _master = Mathf.Clamp01(value); PlayerPrefs.SetFloat("vol_master", _master); } }
        public float MusicVolume { get { return _music; } set { _music = Mathf.Clamp01(value); PlayerPrefs.SetFloat("vol_music", _music); } }
        public float AmbienceVolume { get { return _ambience; } set { _ambience = Mathf.Clamp01(value); PlayerPrefs.SetFloat("vol_ambience", _ambience); } }
        public float EffectsVolume { get { return _effects; } set { _effects = Mathf.Clamp01(value); PlayerPrefs.SetFloat("vol_effects", _effects); } }
        public bool Muted { get { return _muted; } }
        public void ToggleMute() { _muted = !_muted; }

        private GameRunner _runner;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly HashSet<string> _warned = new HashSet<string>();

        // ---- sources
        private AudioSource _sfx;
        private AudioSource _musicA, _musicB;
        private AudioSource _musicCur, _musicOld;
        private float _curGain, _oldGain;
        private string _period = "";
        private bool _dayFlip;
        private float _musicRetryAt;
        private AudioSource _ambRain, _sizzle;
        private float _gRain, _gSizzle;

        // ---- step 12.8: two bed sources to cross-fade between, traffic, water, one passing call, the street people
        private readonly AudioSource[] _bed = new AudioSource[2];
        private readonly string[] _bedName = new string[2];
        private readonly float[] _bedGain = new float[2];
        private AudioSource _traffic, _water, _call;
        private float _gTraffic, _trafficLevel, _gWater, _waterLevel, _nightMusic = 1f;
        private string _waterName = "", _waterPath = "";
        private CallDef[] _callList;
        private readonly float[] _callDue = new float[4];
        private string _callCity = "";
        private float _callGain, _callVolume, _callQuietUntil;
        private IsoCameraRig _rig;
        private readonly Dictionary<string, string> _ambPaths = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _callPaths = new Dictionary<string, string>();

        private sealed class SpotSound
        {
            public AudioSource Source;
            public string Path;
            public float Gain, Strength;
            public int Frame;
        }
        private readonly Dictionary<string, SpotSound> _spots = new Dictionary<string, SpotSound>();
        private readonly List<SpotSound> _spotList = new List<SpotSound>();

        // ---- event bookkeeping
        private GameEvents _events;
        private int _boundGeneration = -1;
        private bool _coinFlip;
        private float _pollAt;
        private int _lastEarned, _lastChapters;
        private bool _hadMoment, _hadSing;
        private readonly HashSet<int> _unhappySeen = new HashSet<int>();
        private float _lastUnhappyAt = -10f;

        private void Awake()
        {
            Instance = this;
            _master = PlayerPrefs.GetFloat("vol_master", 0.8f);
            _music = PlayerPrefs.GetFloat("vol_music", 0.45f);
            _ambience = PlayerPrefs.GetFloat("vol_ambience", 0.6f);
            _effects = PlayerPrefs.GetFloat("vol_effects", 0.8f);

            _sfx = NewSource("Sfx", false);
            _musicA = NewSource("Music A", false);
            _musicB = NewSource("Music B", false);
            _musicCur = _musicA;
            _musicOld = _musicB;
            _bed[0] = NewSource("Ambience bed A", true);
            _bed[1] = NewSource("Ambience bed B", true);
            _traffic = NewSource("Ambience traffic", true);
            _water = NewSource("Ambience water", true);
            _call = NewSource("Ambience call", false);
            _ambRain = NewSource("Ambience rain", true);
            _sizzle = NewSource("Grill sizzle", true);
        }

        public void Bind(GameRunner runner) { _runner = runner; }

        private AudioSource NewSource(string name, bool loop)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        // ------------------------------------------------------------------ clips

        /// <summary>Loads (once) a clip from a folder; warns once and returns null if it is missing.</summary>
        private AudioClip Clip(string folder, string name) { return ClipAt(folder + name); }

        private AudioClip ClipAt(string path)
        {
            AudioClip c;
            if (_clips.TryGetValue(path, out c)) return c;
            c = Resources.Load<AudioClip>(path);
            if (c == null && _warned.Add(path)) Debug.LogWarning("AudioDirector: sound not found: " + path);
            _clips[path] = c;
            return c;
        }

        /// <summary>folder + name, built the first time only.</summary>
        private static string PathIn(Dictionary<string, string> paths, string folder, string name)
        {
            string path;
            if (!paths.TryGetValue(name, out path)) paths[name] = path = folder + name;
            return path;
        }

        private float Out(float channel) { return _muted ? 0f : _master * channel; }

        /// <summary>Plays a sound effect or jingle by name (for example "ui_click" or "day_end").</summary>
        public void Play(string sfxName, float vol = 1f)
        {
            if (_sfx == null) return;
            AudioClip c = FindSfx(sfxName);
            if (c == null) return;
            _sfx.PlayOneShot(c, vol * Out(_effects));
        }

        private AudioClip FindSfx(string name)
        {
            // look in Sfx first, then Jingles, without warning for the first miss
            string p1 = SfxFolder + name;
            AudioClip c;
            if (_clips.TryGetValue(p1, out c) && c != null) return c;
            c = Resources.Load<AudioClip>(p1);
            if (c != null) { _clips[p1] = c; return c; }
            string p2 = JingleFolder + name;
            if (_clips.TryGetValue(p2, out c) && c != null) return c;
            c = Resources.Load<AudioClip>(p2);
            if (c != null) { _clips[p2] = c; return c; }
            if (_warned.Add("sfx:" + name)) Debug.LogWarning("AudioDirector: sound not found: " + p1 + " (or " + p2 + ")");
            return null;
        }

        /// <summary>
        /// A street person's loop (Audio/Spots, for example "busker_guitar"). Call it every frame while they are there, with how
        /// loud they are (0..1); it fades out by itself after the last call (so also when the caller stops for a pause). Under
        /// the Ambience volume. A busker without a file of their own plays the guitar.
        /// </summary>
        public void Spot(string name, float strength)
        {
            if (string.IsNullOrEmpty(name)) return;
            SpotSound s;
            if (!_spots.TryGetValue(name, out s))
            {
                string path = SpotFolder + name;
                if (ClipAt(path) == null && name.StartsWith("busker_", System.StringComparison.Ordinal)) path = SpotFolder + CitySounds.BuskerFallback;
                s = new SpotSound { Source = NewSource("Spot " + name, true), Path = path };
                _spots[name] = s;
                _spotList.Add(s);
            }
            s.Strength = Mathf.Clamp01(strength);
            s.Frame = Time.frameCount;
        }

        // ------------------------------------------------------------------ game events

        private void Subscribe()
        {
            Unsubscribe();
            if (_runner == null || _runner.Sim == null) return;
            _events = _runner.Sim.Events;
            _events.Served += OnServed;
            _events.DayEnded += OnDayEnded;
            _events.DayStarted += OnDayStarted;
            _events.GameOver += OnGameOver;
            _events.TutorialFinished += OnTutorialFinished;
            _boundGeneration = _runner.Generation;
            // start counting from what is true now, so loading a game does not play a jingle
            Simulation sim = _runner.Sim;
            _lastEarned = sim.Progress.EarnedCount;
            _lastChapters = sim.State.ChaptersCompleted;
            _hadMoment = sim.Asking;
            _hadSing = sim.SingAlongOn;
            _unhappySeen.Clear();
        }

        private void Unsubscribe()
        {
            if (_events == null) return;
            _events.Served -= OnServed;
            _events.DayEnded -= OnDayEnded;
            _events.DayStarted -= OnDayStarted;
            _events.GameOver -= OnGameOver;
            _events.TutorialFinished -= OnTutorialFinished;
            _events = null;
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (Instance == this) Instance = null;
        }

        /// <summary>Step 10.1: the show behind the start menu makes no sales or day sounds.</summary>
        private bool Show { get { return _runner != null && _runner.InMenu; } }

        private void OnServed(Guest g, double bill)
        {
            if (Show) return;
            _coinFlip = !_coinFlip;
            Play(_coinFlip ? "sale_coins" : "sale_coins_2");
            Play(_coinFlip ? "serve_plate" : "serve_plate_2", 0.8f);
            if (g.OrderedSoda) Play("soda_pop", 0.8f);
        }

        private void OnDayEnded(DayReport r) { if (Show) return; Play("day_end"); Play("newspaper"); }
        private void OnDayStarted(int day) { if (Show) return; Play("day_start"); }
        private void OnGameOver() { Play("game_over"); }
        private void OnTutorialFinished() { Play("chapter_complete"); }

        /// <summary>Things the brain does not announce with an event: checked once a second.</summary>
        private void Poll()
        {
            Simulation sim = _runner.Sim;
            int earned = sim.Progress.EarnedCount;
            if (earned > _lastEarned) Play("achievement");
            _lastEarned = earned;

            int chapters = sim.State.ChaptersCompleted;
            if (chapters > _lastChapters) Play("chapter_complete");
            _lastChapters = chapters;

            bool moment = sim.Asking;
            if (moment && !_hadMoment) Play("moment_popup");
            _hadMoment = moment;

            bool sing = sim.SingAlongOn;
            if (sing && !_hadSing) Play("sing_along");
            _hadSing = sing;

            // a guest walking away unhappy (rated 1-2 stars, or gave up waiting): quiet, at most one per 2 seconds
            IReadOnlyList<Guest> guests = sim.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                Guest g = guests[i];
                if (g.State != GuestState.Leaving || _unhappySeen.Contains(g.Id)) continue;
                _unhappySeen.Add(g.Id);
                bool unhappy = (g.RatingGiven >= 1 && g.RatingGiven <= 2) || g.Bubble == "Too slow...";
                if (unhappy && Time.unscaledTime - _lastUnhappyAt >= 2f)
                {
                    _lastUnhappyAt = Time.unscaledTime;
                    Play("guest_leaves_unhappy", 0.5f);
                }
            }
            if (_unhappySeen.Count > 400) _unhappySeen.Clear();
        }

        // ------------------------------------------------------------------ per frame

        private void Update()
        {
            if (_runner == null || _runner.Sim == null) return;
            if (_events == null || _boundGeneration != _runner.Generation) Subscribe();

            if (!Show && Time.unscaledTime >= _pollAt)
            {
                _pollAt = Time.unscaledTime + 1f;
                Poll();
            }

            float dt = Time.unscaledDeltaTime;
            Simulation sim = _runner.Sim;
            float hour = (float)((sim.Clock.Minute % 1440.0) / 60.0);
            // watching the food truck sounds like home
            CitySound city = CitySounds.For(TruckSceneView.Watching ? Balance.World.Home : sim.CityHere);
            UpdateMusic(city, hour, dt);
            UpdateAmbience(sim, city, hour, dt);
            UpdateCalls(sim, city, hour, dt);
            UpdateSpots(dt);
        }

        private static string PeriodOf(float hour)
        {
            if (hour >= 6f && hour < 11f) return "morning";
            if (hour >= 11f && hour < 17f) return "day";
            if (hour >= 17f && hour < 21f) return "evening";
            return "night";
        }

        private string TrackFor(string period)
        {
            switch (period)
            {
                case "morning": return "morning_families";
                case "day":
                    _dayFlip = !_dayFlip;
                    return _dayFlip ? "day_opinions" : "day_autumn";
                case "evening": return "evening_city_in_the_rearview";
                default: return "night_dream_pop";
            }
        }

        /// <summary>Starts a track on the free source and fades the old one out.</summary>
        private bool StartTrack(string trackName)
        {
            AudioClip c = Clip(MusicFolder, trackName);
            if (c == null) return false;
            AudioSource tmp = _musicOld;
            _musicOld = _musicCur;
            _oldGain = _curGain;
            _musicCur = tmp;
            _musicCur.clip = c;
            _musicCur.time = 0f;
            _musicCur.Play();
            _curGain = 0f;
            return true;
        }

        private void UpdateMusic(CitySound city, float hour, float dt)
        {
            string period = PeriodOf(hour);
            bool playing = _musicCur.isPlaying && _musicCur.clip != null;
            bool endingSoon = playing && _musicCur.clip.length - _musicCur.time < MusicFade;
            bool wantNew = period != _period || !playing || endingSoon;
            if (wantNew && Time.unscaledTime >= _musicRetryAt)
            {
                if (StartTrack(TrackFor(period))) _period = period;
                else _musicRetryAt = Time.unscaledTime + 5f;   // missing file: do not try every frame
            }

            _curGain = Mathf.MoveTowards(_curGain, 1f, dt / MusicFade);
            _oldGain = Mathf.MoveTowards(_oldGain, 0f, dt / MusicFade);
            _nightMusic = Mathf.MoveTowards(_nightMusic, (float)CitySounds.Music(city, hour), dt / MusicFade);
            _musicCur.volume = _curGain * _nightMusic * Out(_music);
            _musicOld.volume = _oldGain * _nightMusic * Out(_music);
            if (_oldGain <= 0f && _musicOld.isPlaying) _musicOld.Stop();
        }

        private void UpdateAmbience(Simulation sim, CitySound city, float hour, float dt)
        {
            float step = dt / (float)CitySounds.CrossFade;
            float rain = (float)sim.Weather.Intensity;
            UpdateBed(CitySounds.IsDay(hour) ? city.Day : city.Night, (float)CitySounds.Bed(rain), step, dt);

            _trafficLevel = Mathf.MoveTowards(_trafficLevel, (float)CitySounds.Traffic(city, hour, sim.Snowing), step);
            Fade(_traffic, Path_traffic, ref _gTraffic, city.Traffic > 0 ? 1f : 0f, step, _trafficLevel * Out(_ambience));

            // another water only starts when the old one has faded out
            if (city.Water != _waterName && _gWater <= 0f)
            {
                _waterName = city.Water;
                _waterPath = _waterName.Length > 0 ? PathIn(_ambPaths, AmbienceFolder, _waterName) : "";
                _water.Stop();
            }
            if (_rig == null && Camera.main != null) _rig = Camera.main.GetComponent<IsoCameraRig>();
            bool wet = _waterName.Length > 0 && city.Water == _waterName;
            if (wet) _waterLevel = Mathf.MoveTowards(_waterLevel, (float)CitySounds.Water(city, _rig != null ? _rig.Target.z : 0f), dt);
            Fade(_water, _waterPath, ref _gWater, wet ? 1f : 0f, step, _waterLevel * Out(_ambience));

            Fade(_ambRain, Path_rain, ref _gRain, rain, dt / 2f, Out(_ambience));
            bool cooking = !Show && sim.ServiceLine.Phase == ServicePhase.Cook;
            Fade(_sizzle, Path_grill_sizzle_loop, ref _gSizzle, cooking ? 1f : 0f, dt / 0.4f, Out(_effects));
        }

        /// <summary>Cross-fades to the wanted bed. If it changes again mid-fade, the quieter source is emptied quickly first, so nothing clicks.</summary>
        private void UpdateBed(string want, float level, float step, float dt)
        {
            int quiet = _bedGain[0] <= _bedGain[1] ? 0 : 1;
            int cur = _bedName[0] == want ? 0 : _bedName[1] == want ? 1 : -1;
            if (cur < 0 && _bedGain[quiet] <= 0f)
            {
                cur = quiet;
                _bedName[cur] = want;
                _bed[cur].Stop();
            }
            for (int i = 0; i < 2; i++)
            {
                if (_bedName[i] == null) continue;
                float speed = cur < 0 && i == quiet ? dt / 0.25f : step;
                Fade(_bed[i], PathIn(_ambPaths, AmbienceFolder, _bedName[i]), ref _bedGain[i], i == cur ? 1f : 0f, speed, level * Out(_ambience));
            }
        }

        /// <summary>Passing sounds: each has its own pause, never two at once, none behind the start menu.</summary>
        private void UpdateCalls(Simulation sim, CitySound city, float hour, float dt)
        {
            float now = Time.unscaledTime;
            CallDef[] list = Show ? null : CitySounds.IsDay(hour) ? city.DayCalls : city.NightCalls;
            if (list != _callList)
            {
                _callList = list;
                if (list != null)
                    for (int i = 0; i < list.Length && i < _callDue.Length; i++) _callDue[i] = now + Random.Range(2f, (float)list[i].MaxPause);
            }

            if (_call.isPlaying)
            {
                // a sound of the city you left (or of the game behind the menu) fades away
                _callGain = Mathf.MoveTowards(_callGain, Show || city.City != _callCity ? 0f : 1f, dt / 0.5f);
                _call.volume = _callGain * _callVolume * Out(_ambience);
                if (_callGain <= 0f) _call.Stop();
                return;
            }
            if (list == null || now < _callQuietUntil) return;
            for (int i = 0; i < list.Length && i < _callDue.Length; i++)
            {
                if (now < _callDue[i]) continue;
                CallDef call = list[i];
                _callDue[i] = now + Random.Range((float)call.MinPause, (float)call.MaxPause);
                if (!CitySounds.CallAllowed(call, sim.Weather.Intensity)) continue;
                AudioClip c = ClipAt(PathIn(_callPaths, CallFolder, call.Name));
                if (c == null) continue;
                _callDue[i] += c.length;
                _callQuietUntil = now + c.length + 1.5f;
                _callCity = city.City;
                _callGain = 1f;
                _callVolume = (float)call.Volume;
                _call.clip = c;
                _call.panStereo = Random.Range(0.2f, 0.8f) * (Random.value < 0.5f ? -1f : 1f);
                _call.volume = _callVolume * Out(_ambience);
                _call.Play();
                break;
            }
        }

        private void UpdateSpots(float dt)
        {
            for (int i = 0; i < _spotList.Count; i++)
            {
                SpotSound s = _spotList[i];
                // the caller may run after this script, so last frame's call still counts
                bool there = Time.frameCount - s.Frame <= 1;
                Fade(s.Source, s.Path, ref s.Gain, there ? s.Strength : 0f, dt / (float)CitySounds.SpotFade, Out(_ambience));
            }
        }

        /// <summary>Moves a looping source's gain toward a target; starts the loop when it should be heard and stops it when silent.</summary>
        private void Fade(AudioSource src, string path, ref float gain, float target, float step, float volume)
        {
            gain = Mathf.MoveTowards(gain, target, step);
            if (gain > 0.001f && !src.isPlaying)
            {
                AudioClip c = ClipAt(path);
                if (c == null) { gain = 0f; return; }
                src.clip = c;
                src.Play();
            }
            src.volume = gain * volume;
            if (gain <= 0.001f && src.isPlaying) src.Stop();
        }
    }
}
