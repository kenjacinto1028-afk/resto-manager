using System;
using System.Collections.Generic;
using Cafe.Core;
using Newtonsoft.Json;

namespace CoreCheck
{
    /// <summary>Save and continue later: a game restored in the middle of a day plays on exactly like the one it was copied from.</summary>
    internal static partial class Program
    {
        private sealed class MemoryStore : ISaveStore
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public bool Exists(string name) { return Files.ContainsKey(name); }
            public string Read(string name) { string t; return Files.TryGetValue(name, out t) ? t : null; }
            public string ReadBackup(string name) { return null; }
            public void Write(string name, string json) { Files[name] = json; }
            public void Delete(string name) { Files.Remove(name); }
        }

        private static string ResumePrint(Simulation s)
        {
            SaveState now = new SaveState();
            s.State.Save(now);
            string guests = "";
            foreach (Guest g in s.Guests) guests += JsonConvert.SerializeObject(g) + ";";
            return JsonConvert.SerializeObject(now) + guests + s.Phase + s.Clock.Hour + " " + s.Cash + " " + s.State.Rng.State;
        }

        private static void ResumeRound(string label, Simulation a, double seconds)
        {
            MemoryStore store = new MemoryStore();
            SaveService saves = new SaveService(store);
            for (double t = 0; t < seconds; t += 0.5) { a.Advance(0.5); if (a.PendingMoment != null) a.ChooseMoment(0); }
            Check(label + ": the mid-day save is written", saves.SaveResume(a), saves.LastError);
            bool exact;
            Simulation b = saves.LoadResume(a.Mode.Id, out exact);
            Check(label + ": it loads exactly", b != null && exact, saves.LastError);
            if (b == null || !exact) return;
            Check(label + ": the same right after loading", ResumePrint(a) == ResumePrint(b), "differs");
            for (int i = 0; i < 4000 && a.Phase == DayPhase.Open; i++)
            {
                a.Advance(0.5); b.Advance(0.5);
                if (a.PendingMoment != null) a.ChooseMoment(0);
                if (b.PendingMoment != null) b.ChooseMoment(0);
            }
            Check(label + ": the same at the end of the day", ResumePrint(a) == ResumePrint(b), a.Cash + " vs " + b.Cash);
            Console.WriteLine("  " + label + ": " + store.Files[saves.Slot("resume")].Length / 1024 + " KB");
        }

        private static void CheckResume()
        {
            Console.WriteLine("\n== Save and continue later ==");
            ResumeRound("stand, day 1", Simulation.NewGame(7), 60);
            Simulation r = IResto(11);
            r.State.ChaptersCompleted = 5;
            r.BuyUpgrade("fryer"); r.BuyUpgrade("burger");
            WStaff(r, "w1", Stations.Waiter1, 9, 20);
            ResumeRound("restaurant", r, 90);
            Simulation late = IResto(23);
            late.State.ChaptersCompleted = 7;
            late.State.Wallet.Cash = 50000;
            for (int d = 0; d < 12 && late.Phase != DayPhase.GameOver; d++)
            {
                IRun(late);
                late.ClearOrder();
                late.State.Wallet.Cash = 50000;
                late.StartNextDay();
            }
            ResumeRound("twelve days in", late, 120);
            IRun(late);
            ResumeRound("at midnight", late, 0);

            // a second process: write a file here, read it there (see tools/CoreCheck: RESUME_DIR)
            string dir = Environment.GetEnvironmentVariable("RESUME_DIR");
            if (dir != null)
            {
                SaveService disk = new SaveService(new Cafe.Unity.FileSaveStore(dir));
                bool same;
                Simulation read = disk.LoadResume(Modes.Story, out same);
                if (read != null) { Check("read in another run of the game", same, disk.LastError); for (int i = 0; i < 400; i++) read.Advance(0.5); }
                else { Simulation w = IResto(31); for (int i = 0; i < 180; i++) w.Advance(0.5); disk.SaveResume(w); }
            }

            MemoryStore store = new MemoryStore();
            SaveService saves = new SaveService(store);
            Simulation s = Simulation.NewGame(3);
            saves.SaveResume(s);
            store.Files["resume"] = store.Files["resume"].Replace("\"data\":\"", "\"data\":\"AAAA");
            bool exact;
            Simulation old = saves.LoadResume(Modes.Story, out exact);
            Check("a mid-day save from another version gives that morning", old != null && !exact && old.Day == s.Day, saves.LastError);
            Check("Continue would open the mid-day save", saves.NewestResume() == Modes.Story, "" + saves.NewestResume());
            saves.DeleteResume(Modes.Story);
            Check("and not after it is deleted", saves.NewestResume() == null, "");
        }
    }
}
