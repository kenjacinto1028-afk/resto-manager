using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// All the sound of the game: music that changes with the time of day (crossfading), street / rain / grill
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
        // full paths of the loops, built once (no new strings every frame)
        private const string Path_street_day = AmbienceFolder + "street_day";
        private const string Path_street_night = AmbienceFolder + "street_night";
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
        private AudioSource _ambDay, _ambNight, _ambRain, _sizzle;
        private float _gDay, _gNight, _gRain, _gSizzle;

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
            _ambDay = NewSource("Ambience day", true);
            _ambNight = NewSource("Ambience night", true);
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
        private AudioClip Clip(string folder, string name)
        {
            string path = folder + name;
            AudioClip c;
            if (_clips.TryGetValue(path, out c)) return c;
            c = Resources.Load<AudioClip>(path);
            if (c == null && _warned.Add(path)) Debug.LogWarning("AudioDirector: sound not found: " + path);
            _clips[path] = c;
            return c;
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
            UpdateMusic(hour, dt);
            UpdateAmbience(sim, hour, dt);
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

        private void UpdateMusic(float hour, float dt)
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
            _musicCur.volume = _curGain * Out(_music);
            _musicOld.volume = _oldGain * Out(_music);
            if (_oldGain <= 0f && _musicOld.isPlaying) _musicOld.Stop();
        }

        private void UpdateAmbience(Simulation sim, float hour, float dt)
        {
            bool isDay = hour >= 6f && hour < 20f;
            Fade(_ambDay, Path_street_day, "street_day", ref _gDay, isDay ? 1f : 0f, dt / 3f, _ambience);
            Fade(_ambNight, Path_street_night, "street_night", ref _gNight, isDay ? 0f : 1f, dt / 3f, _ambience);
            Fade(_ambRain, Path_rain, "rain", ref _gRain, (float)sim.Weather.Intensity, dt / 2f, _ambience);
            bool cooking = !Show && sim.ServiceLine.Phase == ServicePhase.Cook;
            Fade(_sizzle, Path_grill_sizzle_loop, "grill_sizzle_loop", ref _gSizzle, cooking ? 1f : 0f, dt / 0.4f, _effects);
        }

        /// <summary>Moves a looping source's gain toward a target; starts the loop when it should be heard and stops it when silent.</summary>
        private void Fade(AudioSource src, string path, string name, ref float gain, float target, float step, float channel)
        {
            gain = Mathf.MoveTowards(gain, target, step);
            if (gain > 0.001f && !src.isPlaying)
            {
                int slash = path.LastIndexOf('/');
                AudioClip c = Clip(path.Substring(0, slash + 1), name);
                if (c == null) { gain = 0f; return; }
                src.clip = c;
                src.Play();
            }
            src.volume = gain * Out(channel);
            if (gain <= 0.001f && src.isPlaying) src.Stop();
        }
    }
}
