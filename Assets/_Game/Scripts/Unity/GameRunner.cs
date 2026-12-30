using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// The bridge between Unity and the game brain. It owns the <see cref="Simulation"/>, turns real
    /// time into simulation time (with the speed buttons), keeps the autosave going and collects short
    /// messages ("toasts") for the screen. Everything the player sees is drawn by other scripts that
    /// read <see cref="Sim"/> from here.
    /// </summary>
    public sealed class GameRunner : MonoBehaviour
    {
        /// <summary>A short message shown on screen for a few seconds.</summary>
        public sealed class Toast
        {
            public string Text;
            public float ExpiresAt;
        }

        /// <summary>The running game (null for a moment before Start).</summary>
        public Simulation Sim { get; private set; }
        /// <summary>Reads and writes saves.</summary>
        public SaveService Saves { get; private set; }
        /// <summary>Step 7.3: best scores and medals (records.json, outside the saves).</summary>
        public Records Records { get; private set; }
        private ISaveStore _store;

        /// <summary>Step 7.4: today on the PC, in days since 1970 (UTC). The only place the date is read for the weekly challenge.</summary>
        private static int TodayNumber { get { return (int)(DateTime.UtcNow.Date - new DateTime(1970, 1, 1)).TotalDays; } }
        public static int ThisWeek { get { return WeeklyChallenge.WeekOf(TodayNumber); } }
        public static int DaysLeftThisWeek { get { return WeeklyChallenge.DaysLeft(TodayNumber); } }

        /// <summary>Goes up by one every time a different game is loaded or started (views reset themselves).</summary>
        public int Generation { get; private set; }
        /// <summary>Index into Balance.Time.SpeedSteps: 1 = 1x ... 5 = 16x.</summary>
        public int SpeedIndex = 1;
        public bool Paused;
        public readonly List<Toast> Toasts = new List<Toast>();
        /// <summary>Set when the tutorial is finished: the HUD opens the Goals window once and clears it.</summary>
        public bool GoalsRequested;
        /// <summary>Step 10.1: the start menu is up and <see cref="Sim"/> is the show behind it, which is never saved.</summary>
        public bool InMenu { get; private set; }

        /// <summary>Simulation seconds per real second right now (0 when paused).</summary>
        public double SpeedMultiplier
        {
            get
            {
                if (Paused) return 0.0;
                // step 11.1: a rush hour runs at 1x (your own speed is kept for after), and waits while a window is open
                if (Sim != null && !InMenu && Sim.JumpInRunning) return UiRoot.Instance != null && UiRoot.Instance.Active && (UiRoot.Instance.Windows.AnyOpen || UiRoot.Instance.Find.IsOpen) ? 0.0 : 1.0;
                return Balance.Time.SpeedSteps[Mathf.Clamp(SpeedIndex, 1, Balance.Time.SpeedSteps.Length - 1)];
            }
        }

        private static GameRunner _current;

        private void OnApplicationQuit() { SaveResume(); }

        private void Start()
        {
            _current = this;
            string folder = Path.Combine(Application.persistentDataPath, "saves");
            _store = new FileSaveStore(folder);
            Saves = new SaveService(_store);
            Records = Records.Load(_store);
            QualitySettings.vSyncCount = PlayerPrefs.GetInt(GameWindows.VSyncKey, QualitySettings.vSyncCount);
            OpenMenu();
            if (Records.Notice != null) AddToast(Records.Notice);
        }

        // ---------- the start menu (step 10.1) ----------

        /// <summary>Show the start menu. The game you were in is kept as "continue later" first.</summary>
        public void OpenMenu()
        {
            SaveResume();
            Unsubscribe();
            Saves.Prefix = "";
            InMenu = true;
            Sim = MenuShow.Create();   // subscribe to nothing: the show can never autosave or set a record
            Generation++;
            Paused = false;
            SpeedIndex = 1;
            GoalsRequested = false;
            Toasts.Clear();
        }

        /// <summary>A fresh evening behind the menu.</summary>
        public void RestartShow()
        {
            if (!InMenu) return;
            Sim = MenuShow.Create();
            Generation++;
        }

        /// <summary>Keep the game exactly as it is now, to continue later. Nothing happens in the menu.</summary>
        public bool SaveResume()
        {
            if (InMenu || Sim == null || Saves == null) return false;
            _resumeTimer = 0f;
            return Saves.SaveResume(Sim);
        }

        private float _resumeTimer;
        private const float ResumeEverySeconds = 60f;   // so a crash loses a minute, not the day

        /// <summary>Load the newest mid-day save or autosave of any mode. False when there is nothing to load.</summary>
        public bool Continue()
        {
            string mode = Saves.NewestResume();
            if (mode != null)
            {
                bool exact;
                Simulation kept = Saves.LoadResume(mode, out exact);
                if (kept != null)
                {
                    Attach(kept, false);
                    Paused = exact && kept.Phase != DayPhase.Midnight;   // at the day report nothing runs, and the next day must not start paused
                    AddToast(exact ? "Welcome back. Day " + kept.Day + " goes on where you left it" + (Paused ? " (paused)." : ".") : "The game was updated, so day " + kept.Day + " starts again from the morning.");
                    return true;
                }
            }
            string newest = Saves.NewestAutosave();   // step 7.1: of any mode
            Simulation loaded = newest != null ? Saves.Load(newest) : null;
            if (loaded == null) return false;
            Attach(loaded, false);
            return true;
        }

        /// <summary>What <see cref="Continue"/> would load, or null.</summary>
        public SlotInfo ContinueInfo()
        {
            string mode = Saves.NewestResume();
            if (mode != null) { SlotInfo kept = Saves.ResumeInfo(mode); if (kept != null) return kept; }
            string newest = Saves.NewestAutosave();
            if (newest == null) return null;
            List<SlotInfo> all = Saves.ListAll();
            for (int i = 0; i < all.Count; i++) if (all[i].Name == newest) return all[i];
            return null;
        }

        /// <summary>Only when the window UI cannot start: the old panel has no menu, so go straight into a game.</summary>
        public void StartWithoutMenu()
        {
            if (!Continue()) StartNewGame(Modes.Story, null);
        }

        public static void Quit()
        {
            if (_current != null) _current.SaveResume();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            if (Sim == null) return;
            if (InMenu) MenuShow.Tick(Sim, Time.unscaledDeltaTime);
            else
            {
                double speed = SpeedMultiplier;
                if (speed > 0.0) Sim.Advance(Time.unscaledDeltaTime * speed);
                _resumeTimer += Time.unscaledDeltaTime;
                if (_resumeTimer >= ResumeEverySeconds) SaveResume();
            }

            for (int i = Toasts.Count - 1; i >= 0; i--)
            {
                if (Time.unscaledTime > Toasts[i].ExpiresAt) Toasts.RemoveAt(i);
            }
        }

        // ---------- speed ----------

        public void SetSpeed(int index)
        {
            if (Sim != null && !InMenu && Sim.JumpInRunning) { Paused = false; return; }   // step 11.1: 1x until the rush ends
            SpeedIndex = Mathf.Clamp(index, 1, Balance.Time.SpeedSteps.Length - 1);
            Paused = false;
            if (SpeedIndex > 1 && Sim != null) Sim.NoteSpeedUsed();   // tutorial step "Speed up time"
        }

        public void TogglePause() { Paused = !Paused; }

        // ---------- game lifecycle ----------

        /// <summary>Start over in the mode you are playing, with the same start rules.</summary>
        public void StartNewGame()
        {
            if (Sim == null || InMenu) StartNewGame(Modes.Story, null);
            else if (Sim.Mode.IsChallenge)   // try again (a challenge that cannot be read starts the first one)
                StartChallenge(Sim.Challenge != null ? ChallengeCatalog.Again(Sim.Challenge, ThisWeek) : ChallengeCatalog.All[0], Sim.Mode.Rules.StartPlace);
            else StartNewGame(Sim.Mode.Id, Sim.Mode.Upcoming);
        }

        public void StartNewGame(string modeId, ModeRules rules)
        {
            uint seed = (uint)(DateTime.UtcNow.Ticks & 0x7FFFFFFF);
            SaveResume();
            Saves.ClearDaily(modeId);   // only ever a sandbox or challenge ring
            Attach(Simulation.NewGame(seed, modeId, rules), true);
        }

        public void StartChallenge(ChallengeDef def, string placeId)
        {
            uint seed = (uint)(DateTime.UtcNow.Ticks & 0x7FFFFFFF);
            SaveResume();
            Saves.ClearDaily(Modes.Challenge);
            Attach(Simulation.NewChallenge(def, seed, placeId), true);
        }

        /// <summary>A finished challenge goes on as a Sandbox game, saved under the sandbox names from now on.</summary>
        public void KeepPlaying()
        {
            if (InMenu || Sim == null || !Sim.KeepPlaying()) return;
            Saves.Prefix = Modes.Prefix(Modes.Sandbox);
            Saves.ClearDaily(Modes.Sandbox);
            Saves.Save(Saves.Slot(Balance.Save.AutoSlot), Sim);
            Saves.SaveDaily(Sim);
            Generation++;
        }

        private void OnDayEnded(DayReport report)
        {
            if (Records.Offer(Sim, DateTime.Now.ToString("yyyy-MM-dd")))
            {
                if (!Records.Save(_store)) AddToast("Could not save your challenge record.");
                Sim.SetMedalRewards(Records.Rewards());
            }
        }

        /// <summary>Change the sandbox rules and keep them in the autosave.</summary>
        public void SetRules(ModeRules rules)
        {
            if (!InMenu && Sim != null && Sim.SetRules(rules)) Saves.Save(Saves.Slot(Balance.Save.AutoSlot), Sim);
        }

        /// <summary>Step 6.10: your brand changes at once and is kept in the autosave (the save takes it even mid-day).</summary>
        public bool UseBrand(BrandState draft)
        {
            if (InMenu || Sim == null || !Sim.UseBrand(draft)) return false;
            Saves.Save(Saves.Slot(Balance.Save.AutoSlot), Sim);
            return true;
        }

        public void SetBrandUse(string place, bool on)
        {
            if (!InMenu && Sim != null && Sim.SetBrandUse(place, on)) Saves.Save(Saves.Slot(Balance.Save.AutoSlot), Sim);
        }

        public void CloseBrandInvite()
        {
            if (InMenu || Sim == null || !Sim.BrandInviteOpen) return;
            Sim.CloseBrandInvite();
            Saves.Save(Saves.Slot(Balance.Save.AutoSlot), Sim);
        }

        public bool LoadSlot(string slot)
        {
            SaveResume();   // the game being left (another mode keeps it)
            Simulation s = Saves.Load(slot);
            if (s == null)
            {
                AddToast("Could not load: " + Saves.LastError);
                return false;
            }
            // Rewrite the autosave unless this mode's own autosave was just loaded (the other mode's is rewritten so it counts as newest).
            // from the menu there is no mode yet: the one that counts as loaded unchanged is the one Continue would open
            string current = InMenu ? Saves.NewestAutosave() : Saves.Slot(Balance.Save.AutoSlot);
            Attach(s, slot != current);
            AddToast("Loaded. Day " + s.Day + " starts now.");
            return true;
        }

        /// <summary>Game over: load the oldest daily autosave (about a week back).</summary>
        public bool RestartFromLastWeek()
        {
            Simulation s = Saves.RestartFromLastWeek();
            if (s == null)
            {
                AddToast("No daily autosave to go back to.");
                return false;
            }
            Attach(s, true);
            AddToast("Back to day " + s.Day + ". A fresh start.");
            return true;
        }

        public bool HasDailySaves { get { return Saves != null && Saves.DailyList().Count > 0; } }

        public bool SaveSlot(string slot)
        {
            if (InMenu || Sim == null) return false;
            bool ok = Saves.Save(slot, Sim);
            AddToast(ok ? "Saved to " + SlotTitle(slot) + ". Day " + Sim.Day + ", morning." : "Could not save. " + Saves.LastError);
            return ok;
        }

        public void DeleteSlot(string slot)
        {
            Saves.Delete(slot);
        }

        public static string SlotTitle(string slot)
        {
            string prefix = SaveService.PrefixOf(slot);
            if (prefix.Length > 0) return Modes.Name(prefix.TrimEnd('-')) + " " + SlotTitle(SaveService.BaseOf(slot)).ToLowerInvariant();
            switch (slot)
            {
                case "autosave": return "Autosave";
                case "slot1": return "Slot 1";
                case "slot2": return "Slot 2";
                case "slot3": return "Slot 3";
                default: return slot;
            }
        }

        private void Attach(Simulation sim, bool autosaveNow)
        {
            Unsubscribe();
            InMenu = false;
            Sim = sim;
            Sim.SetMedalRewards(Records.Rewards());
            Sim.Events.DayEnded += OnDayEnded;
            Saves.Prefix = Modes.Prefix(sim.Mode.Id);   // step 7.1: each mode has its own save files
            Sim.Events.TutorialFinished += OnTutorialFinished;
            Generation++;
            Sim.Events.DayStarted += OnDayStarted;
            Sim.Events.Notice += AddToast;
            Paused = false;
            _resumeTimer = 0f;
            if (autosaveNow) { Saves.DeleteResume(Sim.Mode.Id); Saves.Save(Saves.Slot(Balance.Save.AutoSlot), Sim); Saves.SaveDaily(Sim); }
        }

        private void Unsubscribe()
        {
            if (Sim == null) return;
            Sim.Events.DayStarted -= OnDayStarted;
            Sim.Events.DayEnded -= OnDayEnded;
            Sim.Events.Notice -= AddToast;
            Sim.Events.TutorialFinished -= OnTutorialFinished;
        }

        private void OnTutorialFinished() { GoalsRequested = true; }

        private void OnDayStarted(int day)
        {
            Saves.Save(Saves.Slot(Balance.Save.AutoSlot), Sim); // autosave each morning
            Saves.SaveDaily(Sim);                   // step 1.6: and into the rolling daily ring (last 7 mornings)
            Saves.DeleteResume(Sim.Mode.Id);        // yesterday's "continue later" is used up
            EventDef ev = Sim.TodayEvent;
            AddToast("Day " + day + " starts. " + (ev.Id == Catalog.EventQuiet ? "Doors open at " + GameClock.Format(Sim.Clock.OpenMinute) + "." : ev.TodayTitle + "."));   // step 4.5: the short name
        }

        public void AddToast(string text)
        {
            Toasts.Add(new Toast { Text = text, ExpiresAt = Time.unscaledTime + 6f });
            while (Toasts.Count > 4) Toasts.RemoveAt(0);
        }

        private void OnDestroy() { Unsubscribe(); }
    }
}
