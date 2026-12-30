using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 13.4: the ending (spec docs/specs/13.4-ending.md).</summary>
    internal static partial class Program
    {
        private static Simulation EndingGame(uint seed, int chapters)
        {
            Simulation sim = FreshSim(seed);
            sim.State.ChaptersCompleted = chapters;
            return sim;
        }

        private static void EndOfThisDay(Simulation sim)
        {
            for (int i = 0; i < 200000 && sim.Phase == DayPhase.Open; i++)
            {
                if (sim.PendingMoment != null) sim.ChooseMoment(0);
                sim.Tick(0.1);
            }
        }

        private static void CheckEnding()
        {
            Simulation early = EndingGame(13401, ProgressCatalog.BrandChapter - 1);
            EndOfThisDay(early);
            Check("13.4: no ending before the last chapter", early.Phase == DayPhase.Midnight && !early.EndingDue && !early.EndingTonight && !early.CanReplayEnding, early.Phase.ToString());

            Simulation sim = EndingGame(13402, ProgressCatalog.BrandChapter);
            Check("13.4: it waits for the night", sim.EndingTonight && !sim.EndingDue, "");
            sim.CloseEnding();
            Check("13.4: it cannot be closed during the day", sim.Progress.EndingDay == 0, "");
            EndOfThisDay(sim);
            Check("13.4: it is due at midnight", sim.EndingDue, sim.Phase.ToString());
            sim.CloseEnding();
            Check("13.4: once closed it never plays by itself again, and can be watched again", !sim.EndingDue && !sim.EndingTonight && sim.CanReplayEnding && sim.Progress.EndingDay == sim.Day, "" + sim.Progress.EndingDay);

            SaveState save = new SaveState();
            sim.State.Save(save);
            Progress loaded = new Progress();
            loaded.Load(save);
            Check("13.4: the save remembers that you saw it", loaded.EndingDay == sim.Progress.EndingDay, "" + loaded.EndingDay);

            Simulation bare = EndingGame(13403, ProgressCatalog.BrandChapter);
            EndingData empty = bare.EndingStory(f => true);
            Check("13.4: a game with nothing collected still has a story: first day, tonight, numbers and a paper",
                empty.Moments.Count == 2 && empty.Photos.Count == 0 && empty.People.Count == 0 && empty.TeamLine == "" && empty.PaperPhoto == null && empty.Stats.Count >= 4 && empty.Headline.Length > 0 && empty.Paper.Length > 0,
                empty.Moments.Count + " " + empty.Stats.Count);

            Simulation full = EndingGame(13404, ProgressCatalog.BrandChapter);
            ScrapbookState book = full.State.Scrapbook;
            for (int i = 0; i < 40; i++) book.Photos.Add(new PhotoRecord { File = "p" + i, Day = i + 1, Filter = "none" });
            book.Photos[1].PinnedTo = "dev";
            for (int i = 0; i < 20; i++) book.Clips.Add(new Clipping { Day = i + 2, Section = i == 7 ? "Grand opening" : "Around town", Headline = "h" + i, Text = "" });
            foreach (Regular r in full.State.Regulars.All) { r.Met = true; r.Hearts = 2; }
            full.State.Regulars.Get("nina").Hearts = 5;
            EndingData e = full.EndingStory(f => f != "p39");
            Check("13.4: six photos from the whole game, oldest first, the pinned one among them, missing files left out",
                e.Photos.Count == Balance.Ending.Photos && e.Photos[0] == book.Photos[1] && e.Photos[5].Day > 30 && !e.Photos.Exists(p => p.File == "p39"), "" + e.Photos.Count);
            Check("13.4: the paper uses the last pinned photo", e.PaperPhoto == book.Photos[1], "");
            bool inOrder = true;
            for (int i = 1; i < e.Moments.Count; i++) inOrder &= e.Moments[i].Day >= e.Moments[i - 1].Day || i == e.Moments.Count - 1;
            Check("13.4: first day, three clippings by day (the grand opening among them), tonight",
                e.Moments.Count == 5 && inOrder && e.Moments.Exists(m => m.Title == "h7"), "" + e.Moments.Count);
            HashSet<string> lines = new HashSet<string>();
            foreach (EndingPerson p in e.People) lines.Add(p.Line);
            Check("13.4: five closest regulars, best first, each with their own goodbye",
                e.People.Count == Balance.Ending.People && e.People[0].Who.Id == "nina" && lines.Count == e.People.Count, "" + lines.Count);
            Check("13.4: at most eight numbers", e.Stats.Count <= Balance.Ending.Stats, "" + e.Stats.Count);
            Check("13.4: telling the story changes nothing", full.Progress.EndingDay == 0 && book.Photos.Count == 40 && book.Clips.Count == 20, "");

            Simulation sandbox = EndingGame(13405, ProgressCatalog.BrandChapter);
            sandbox.State.Mode.Id = Modes.Sandbox;
            EndOfThisDay(sandbox);
            Check("13.4: Sandbox never plays it by itself but can watch it", !sandbox.EndingDue && sandbox.CanReplayEnding, "");
        }
    }
}
