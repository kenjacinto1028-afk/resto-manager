using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>One line of the Load screen.</summary>
    public sealed class SlotInfo
    {
        public string Name;       // "autosave", "slot1" ...
        public bool Exists;
        public bool Damaged;      // there is a file but it cannot be read
        public int Day;
        public double Cash;
        public int Chapter;
        /// <summary>Which game mode this save belongs to (step 7.1).</summary>
        public string Mode = Modes.Story;
        public bool Unlimited;    // a save with unlimited money shows the infinity sign
        public string Label = "";
        public string SavedAtUtc = "";
        /// <summary>Step 6.10: the name of the business in this save, "" while it has none.</summary>
        public string BrandName = "";
    }

    /// <summary>
    /// Turns the morning snapshot of the game into a save file and back (ARCHITECTURE §4).
    /// A save is the state at the START of the current day, so loading restarts that morning.
    /// Uses Newtonsoft JSON. Disk access goes through <see cref="ISaveStore"/>.
    /// </summary>
    public sealed class SaveService
    {
        private readonly ISaveStore _store;
        private readonly Func<string> _utcNow;

        /// <summary>The reason the last load failed (for showing to the player), or "".</summary>
        public string LastError { get; private set; }

        public SaveService(ISaveStore store) : this(store, null) { }

        /// <summary>The second argument supplies the timestamp text (tests pass a fixed one).</summary>
        public SaveService(ISaveStore store, Func<string> utcNow)
        {
            _store = store;
            _utcNow = utcNow ?? DefaultNow;
            LastError = "";
        }

        private static string DefaultNow() { return DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture); }

        // ---------- save names per mode (step 7.1) ----------

        /// <summary>
        /// The current mode's prefix ("" for Story, "sandbox-", "challenge-"). The lists and "Restart from last week" stay
        /// inside it. A game of one mode can never be written under another mode's name (see <see cref="SaveSnapshot"/>).
        /// </summary>
        public string Prefix = "";

        /// <summary>The mode prefix a save name starts with, "" for story names.</summary>
        public static string PrefixOf(string name)
        {
            for (int i = 0; name != null && i < Modes.All.Length; i++)
            {
                string p = Modes.Prefix(Modes.All[i]);
                if (p.Length > 0 && name.StartsWith(p, StringComparison.Ordinal)) return p;
            }
            return "";
        }

        /// <summary>The name without its mode prefix: "autosave", "slot1", "day-3".</summary>
        public static string BaseOf(string name) { return name == null ? null : name.Substring(PrefixOf(name).Length); }

        /// <summary>The current mode's name for "autosave", "slot1" ...</summary>
        public string Slot(string baseName) { return Prefix + baseName; }

        public static bool IsValidSlot(string name)
        {
            name = BaseOf(name);
            if (name == Balance.Save.AutoSlot) return true;
            if (DailyIndex(name) > 0) return true;
            for (int i = 0; i < Balance.Save.ManualSlots.Length; i++) if (Balance.Save.ManualSlots[i] == name) return true;
            return false;
        }

        // ---------- the daily autosaves (step 1.6) ----------

        /// <summary>1-7 for "day-1" ... "day-7", else 0.</summary>
        public static int DailyIndex(string name)
        {
            name = BaseOf(name);
            if (name == null || !name.StartsWith(Balance.Save.DailyPrefix, StringComparison.Ordinal)) return 0;
            int n;
            if (!int.TryParse(name.Substring(Balance.Save.DailyPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out n)) return 0;
            return n >= 1 && n <= Balance.Save.DailySlots && name == Balance.Save.DailyPrefix + n.ToString(CultureInfo.InvariantCulture) ? n : 0;
        }

        /// <summary>The ring slot a day goes into: day d uses slot ((d - 1) mod 7) + 1, so the oldest day is always the one replaced.</summary>
        public static string DailySlotFor(int day)
        {
            int i = ((Math.Max(1, day) - 1) % Balance.Save.DailySlots) + 1;
            return Balance.Save.DailyPrefix + i.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Write this morning into the daily ring (replaces the day from a week ago).</summary>
        public bool SaveDaily(Simulation sim)
        {
            SaveState m = sim.MorningSnapshot;
            return SaveSnapshot(Modes.Prefix(Modes.IdOf(m)) + DailySlotFor(m.Day), m);
        }

        /// <summary>A new sandbox or challenge game starts with an empty daily ring of its own. Story saves are never touched.</summary>
        public void ClearDaily(string modeId)
        {
            string prefix = Modes.Prefix(modeId);
            if (prefix.Length == 0) return;
            for (int i = 1; i <= Balance.Save.DailySlots; i++) Delete(prefix + Balance.Save.DailyPrefix + i.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>The daily autosaves that exist and can be read, oldest day first.</summary>
        public List<SlotInfo> DailyList()
        {
            List<SlotInfo> l = new List<SlotInfo>();
            for (int i = 1; i <= Balance.Save.DailySlots; i++)
            {
                SlotInfo si = Info(Slot(Balance.Save.DailyPrefix) + i.ToString(CultureInfo.InvariantCulture));
                if (si.Exists && !si.Damaged) l.Add(si);
            }
            l.Sort((a, b) => a.Day.CompareTo(b.Day));
            return l;
        }

        /// <summary>
        /// "Restart from last week": load the oldest daily autosave (about 7 days back; with fewer saves, the oldest there is).
        /// Daily saves from days after it are dropped so the ring stays in order. Null if there is none.
        /// </summary>
        public Simulation RestartFromLastWeek()
        {
            List<SlotInfo> l = DailyList();
            for (int i = 0; i < l.Count; i++)
            {
                Simulation sim = Load(l[i].Name);
                if (sim == null) continue;
                for (int k = i + 1; k < l.Count; k++) Delete(l[k].Name);
                return sim;
            }
            return null;
        }

        // ---------- save and continue later (the middle of a day) ----------

        private const string ResumeFormat = "cafe-resume";
        private string ResumeName(string modeId) { return Modes.Prefix(modeId) + "resume"; }

        /// <summary>Keep the running game exactly as it is now, one per mode. False when there is nothing to keep or it failed.</summary>
        public bool SaveResume(Simulation sim)
        {
            if (sim == null || sim.MorningSnapshot == null) return false;
            if (sim.IsGameOver) { DeleteResume(Modes.IdOf(sim.MorningSnapshot)); return false; }
            try
            {
                SaveFile morning = CreateFile(sim.MorningSnapshot);
                JObject root = new JObject
                {
                    ["format"] = ResumeFormat,
                    ["savedAt"] = morning.SavedAtUtc,
                    ["day"] = sim.Day,
                    ["cash"] = sim.Cash,
                    ["morning"] = ToJson(morning),
                    ["data"] = ResumeCodec.Write(sim)
                };
                _store.Write(ResumeName(Modes.IdOf(sim.MorningSnapshot)), root.ToString(Formatting.None));
                return true;
            }
            catch (Exception e)
            {
                LastError = "Could not save: " + e.Message;
                return false;
            }
        }

        private JObject ReadResume(string modeId)
        {
            try
            {
                string name = ResumeName(modeId);
                if (!_store.Exists(name)) return null;
                return ParseResume(() => _store.Read(name)) ?? ParseResume(() => _store.ReadBackup(name));
            }
            catch (Exception) { return null; }
        }

        private static JObject ParseResume(Func<string> read)
        {
            try
            {
                string text = read();
                JObject root = text == null ? null : JObject.Parse(text);
                return root != null && (string)root["format"] == ResumeFormat ? root : null;
            }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// Load the mid-day save of a mode. If the game was updated since (or the file is damaged) this gives that day's
        /// morning instead, with <paramref name="exact"/> false. Null when there is no usable file.
        /// </summary>
        public Simulation LoadResume(string modeId, out bool exact)
        {
            exact = false;
            JObject root = ReadResume(modeId);
            if (root == null) return null;
            SaveFile morning = FromJson((string)root["morning"]);
            if (morning == null) return null;
            Simulation fromMorning = Simulation.FromSave(morning.State);   // also readies anything the rules fill in on loading
            try
            {
                Simulation sim = (Simulation)ResumeCodec.Read((string)root["data"]);
                exact = true;
                return sim;
            }
            catch (Exception e)
            {
                LastError = "The middle of the day could not be restored (" + e.Message + ").";
                return fromMorning;
            }
        }

        /// <summary>The Continue button's line for a mid-day save, or null.</summary>
        public SlotInfo ResumeInfo(string modeId)
        {
            JObject root = ReadResume(modeId);
            SaveFile f = root == null ? null : FromJson((string)root["morning"]);
            if (f == null) return null;
            double cash = (double?)root["cash"] ?? f.Summary.Cash;
            int day = (int?)root["day"] ?? f.Summary.Day;
            return new SlotInfo
            {
                Name = ResumeName(modeId), Mode = modeId, Exists = true, BrandName = BrandCatalog.CleanName(f.State.Brand == null ? null : f.State.Brand.Name), Day = day, Cash = cash, Chapter = f.Summary.Chapter,
                Label = "Day " + day.ToString(CultureInfo.InvariantCulture) + " · $" + Math.Round(cash).ToString("0", CultureInfo.InvariantCulture),
                Unlimited = modeId != Modes.Story && cash == Balance.Modes.UnlimitedCash, SavedAtUtc = (string)root["savedAt"] ?? ""
            };
        }

        public void DeleteResume(string modeId)
        {
            try { _store.Delete(ResumeName(modeId)); } catch (Exception) { }
        }

        /// <summary>The mode whose mid-day save is newer than every other save, or null when Continue should open a morning.</summary>
        public string NewestResume()
        {
            string best = null, when = null;
            for (int m = 0; m < Modes.All.Length; m++)
            {
                JObject root = ReadResume(Modes.All[m]);
                if (root == null) continue;
                string at = (string)root["savedAt"] ?? "";
                if (best == null || string.CompareOrdinal(at, when) > 0) { best = Modes.All[m]; when = at; }
            }
            if (best == null) return null;
            string auto = NewestAutosave();
            if (auto == null) return best;
            string mode = PrefixOf(auto).Length == 0 ? Modes.Story : PrefixOf(auto).TrimEnd('-');
            SlotInfo last = Info(auto);
            // the same mode: a mid-day save from an earlier day than the autosave is a leftover that could not be deleted
            if (mode == best) return (int?)ReadResume(best)["day"] >= last.Day ? best : null;
            return string.CompareOrdinal(when, last.SavedAtUtc ?? "") >= 0 ? best : null;
        }

        // ---------- converting ----------

        /// <summary>Wrap a morning snapshot into a save file with header and summary.</summary>
        public SaveFile CreateFile(SaveState morning)
        {
            SaveFile f = new SaveFile();
            f.SavedAtUtc = _utcNow();
            f.State = morning;
            f.Summary.Day = morning.Day;
            f.Summary.Cash = morning.Cash;
            f.Summary.Chapter = Balance.Start.FirstChapter + morning.ChaptersCompleted;
            f.Summary.Label = "Day " + morning.Day.ToString(CultureInfo.InvariantCulture) + " · $" + Math.Round(morning.Cash).ToString("0", CultureInfo.InvariantCulture);
            return f;
        }

        public string ToJson(SaveFile file) { return JsonConvert.SerializeObject(file, Formatting.Indented); }

        /// <summary>Parse and migrate. Returns null (and sets LastError) when the text is not a usable save.</summary>
        public SaveFile FromJson(string json)
        {
            LastError = "";
            if (string.IsNullOrEmpty(json)) { LastError = "The save file is empty."; return null; }
            try
            {
                JObject root = JObject.Parse(json);
                JToken fmt = root["format"];
                if (fmt == null || (string)fmt != Balance.Save.Format) { LastError = "This is not a cafe save file."; return null; }
                if (!Migrations.Upgrade(root)) { LastError = "This save was made by a newer version of the game."; return null; }
                SaveFile f = root.ToObject<SaveFile>();
                if (f == null || f.State == null) { LastError = "The save file has no game data."; return null; }
                return f;
            }
            catch (Exception e)
            {
                LastError = "The save file is damaged (" + e.Message + ").";
                return null;
            }
        }

        // ---------- slots ----------

        /// <summary>Write the current morning of a simulation into a slot.</summary>
        public bool Save(string slot, Simulation sim)
        {
            return SaveSnapshot(slot, sim.MorningSnapshot);
        }

        /// <summary>Write a morning snapshot into a slot ("autosave", "slot1", "slot2", "slot3").</summary>
        public bool SaveSnapshot(string slot, SaveState morning)
        {
            if (!IsValidSlot(slot) || morning == null) return false;
            if (PrefixOf(slot) != Modes.Prefix(Modes.IdOf(morning)))
            {
                LastError = "Could not save: that slot belongs to another game mode.";
                return false;
            }
            try
            {
                _store.Write(slot, ToJson(CreateFile(morning)));
                return true;
            }
            catch (Exception e)
            {
                LastError = "Could not save: " + e.Message;
                return false;
            }
        }

        /// <summary>Read a slot (falls back to the .bak copy if the main file is damaged). Null if none works.</summary>
        public SaveFile ReadFile(string slot)
        {
            if (!IsValidSlot(slot)) return null;
            string text = null;
            try { text = _store.Read(slot); } catch (Exception) { text = null; }
            SaveFile f = text == null ? null : FromJson(text);
            if (f != null) return f;
            string bak = null;
            try { bak = _store.ReadBackup(slot); } catch (Exception) { bak = null; }
            return bak == null ? null : FromJson(bak);
        }

        /// <summary>Load a slot into a fresh Simulation (the morning of that day). Null if it cannot be read.</summary>
        public Simulation Load(string slot)
        {
            SaveFile f = ReadFile(slot);
            if (f == null) return null;
            // A story game found under another mode's name becomes a game of that mode, so it can never save over the story.
            string prefix = PrefixOf(slot);
            if (prefix.Length > 0 && Modes.Prefix(Modes.IdOf(f.State)) != prefix)
                f.State.Mode = new JObject { ["id"] = prefix.TrimEnd('-') };
            return Simulation.FromSave(f.State);
        }

        public bool Delete(string slot)
        {
            if (!IsValidSlot(slot)) return false;
            try { _store.Delete(slot); return true; } catch (Exception) { return false; }
        }

        /// <summary>The Load screen list: autosave first, then slots 1-3.</summary>
        public List<SlotInfo> List()
        {
            List<SlotInfo> l = new List<SlotInfo>();
            l.Add(Info(Slot(Balance.Save.AutoSlot)));
            for (int i = 0; i < Balance.Save.ManualSlots.Length; i++) l.Add(Info(Slot(Balance.Save.ManualSlots[i])));
            return l;
        }

        /// <summary>The autosaves and slots of every mode that hold a file (the Load table).</summary>
        public List<SlotInfo> ListAll()
        {
            List<SlotInfo> l = new List<SlotInfo>();
            for (int m = 0; m < Modes.All.Length; m++)
            {
                string prefix = Modes.Prefix(Modes.All[m]);
                for (int i = -1; i < Balance.Save.ManualSlots.Length; i++)
                {
                    SlotInfo si = Info(prefix + (i < 0 ? Balance.Save.AutoSlot : Balance.Save.ManualSlots[i]));
                    if (si.Exists) l.Add(si);
                }
            }
            return l;
        }

        /// <summary>Would a new game of this mode replace an autosave?</summary>
        public bool HasAutosave(string modeId)
        {
            try { return _store.Exists(Modes.Prefix(modeId) + Balance.Save.AutoSlot); } catch (Exception) { return false; }
        }

        /// <summary>The newest readable autosave of any mode (what the game opens with), or null.</summary>
        public string NewestAutosave()
        {
            string best = null, when = null;
            for (int m = 0; m < Modes.All.Length; m++)
            {
                SlotInfo si = Info(Modes.Prefix(Modes.All[m]) + Balance.Save.AutoSlot);
                if (!si.Exists || si.Damaged) continue;
                if (best == null || string.CompareOrdinal(si.SavedAtUtc ?? "", when) > 0) { best = si.Name; when = si.SavedAtUtc ?? ""; }
            }
            return best;
        }

        private SlotInfo Info(string name)
        {
            string prefix = PrefixOf(name);
            SlotInfo si = new SlotInfo { Name = name, Mode = prefix.Length == 0 ? Modes.Story : prefix.TrimEnd('-') };
            bool exists = false;
            try { exists = _store.Exists(name); } catch (Exception) { exists = false; }
            if (!exists) return si;
            SaveFile f = ReadFile(name);
            si.Exists = true;
            if (f == null) { si.Damaged = true; si.Label = "Damaged save"; return si; }
            si.Day = f.Summary.Day;
            si.Cash = f.Summary.Cash;
            si.Chapter = f.Summary.Chapter;
            si.Label = f.Summary.Label;
            si.Unlimited = prefix.Length > 0 && f.Summary.Cash == Balance.Modes.UnlimitedCash;
            si.SavedAtUtc = f.SavedAtUtc;
            si.BrandName = BrandCatalog.CleanName(f.State.Brand == null ? null : f.State.Brand.Name);
            return si;
        }
    }
}
