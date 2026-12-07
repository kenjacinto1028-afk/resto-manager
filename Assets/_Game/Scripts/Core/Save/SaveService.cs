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
        public string Label = "";
        public string SavedAtUtc = "";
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

        public static bool IsValidSlot(string name)
        {
            if (name == Balance.Save.AutoSlot) return true;
            for (int i = 0; i < Balance.Save.ManualSlots.Length; i++) if (Balance.Save.ManualSlots[i] == name) return true;
            return false;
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
            l.Add(Info(Balance.Save.AutoSlot));
            for (int i = 0; i < Balance.Save.ManualSlots.Length; i++) l.Add(Info(Balance.Save.ManualSlots[i]));
            return l;
        }

        private SlotInfo Info(string name)
        {
            SlotInfo si = new SlotInfo { Name = name };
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
            si.SavedAtUtc = f.SavedAtUtc;
            return si;
        }
    }
}
