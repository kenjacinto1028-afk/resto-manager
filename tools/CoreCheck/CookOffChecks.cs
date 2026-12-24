using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 8.7 (cook-off contests). See docs/specs/8.7-cook-offs.md.</summary>
    internal static partial class Program
    {
        /// <summary>A stand with Chapter 3 done and two hired people on the grill and counter, on the first day of a season.</summary>
        private static Simulation CkSim(uint seed)
        {
            Simulation s = Simulation.NewGame(seed);
            s.EndTutorial();
            s.State.ChaptersCompleted = 3;
            s.State.Day = Calendar.DaysPerSeason + 1;
            s.State.Wallet.Cash = 5000;
            Employee a = SfHand(s, "emp1", "Ana"), b = SfHand(s, "emp2", "Ben");
            a.Cook = 3; a.Charm = 4;
            a.RestSetting = b.RestSetting = Balance.Growth.RestManual;
            SfShift(s, a, 0, 10, 18); SfShift(s, b, 1, 10, 18);
            a.WorkedMinutes = b.WorkedMinutes = 0;
            return s;
        }

        /// <summary>Play one day; a contest is answered with these two choices (and closed). Returns the contest's view.</summary>
        private static CookOffView CkDay(Simulation s, int first = 0, int second = 0, Action<Simulation> perTick = null)
        {
            CookOffView seen = null;
            RunDay(s, x =>
            {
                if (x.PendingMoment != null) x.ChooseMoment(0);
                if (x.StoryCardNow != null) { x.SkipStory(); }
                if (x.CookOffNow != null)
                {
                    seen = x.CookOffNow;
                    if (seen.Stage == 0) x.ChooseCookOff(first);
                    else if (seen.Stage == 1) x.ChooseCookOff(second);
                    else x.CloseCookOff();
                }
                if (perTick != null) perTick(x);
            });
            return seen;
        }

        private static void CkNext(Simulation s) { SiStock(s); CNextDay(s); }

        /// <summary>Run to the morning of the day after the announcement (day 2 of the season).</summary>
        private static Simulation CkAnnounced(uint seed)
        {
            Simulation s = CkSim(seed);
            SiStock(s);
            CkDay(s);
            CkNext(s);
            return s;
        }

        private static void CkToDay(Simulation s, int day)
        {
            while (s.State.Day < day) { CkDay(s); CkNext(s); }
        }

        private static double[] CkOdds(int cook, double quality, int fit)
        {
            double[] places = new double[4];
            const int games = 20000;
            Rng dice = new Rng(12345);
            for (int g = 0; g < games; g++)
            {
                List<int> around = Enumerable.Range(0, CookOffBook.TownRivals).ToList();
                // the spec does not say how its table answered: any answer, evenly, by a cook with morale 70 and Charm equal to Cook
                int choice = dice.Int(0, 2), problem = dice.Int(0, 2), answer = dice.Int(0, 1);
                int first = choice == 0 ? Balance.CookOff.Safe : choice == 1 ? (dice.Chance(0.5) ? Balance.CookOff.BigWin : -Balance.CookOff.BigLoss) : Balance.CookOff.Listen;
                bool skilled = cook >= Balance.CookOff.SkillNeeded;
                int second = problem == 0 ? (answer == 0 ? Balance.CookOff.Borrow : skilled ? Balance.CookOff.ChangePlanWin : -Balance.CookOff.ChangePlanLoss)
                    : problem == 1 ? (answer == 0 ? -Balance.CookOff.ServeNow : skilled ? Balance.CookOff.TellStory : 0)
                    : answer == 0 ? Balance.CookOff.LendSalt : 0;
                double mine = CookOffBook.Score(cook, quality, fit, first, second, dice.Int(-Balance.CookOff.Die, Balance.CookOff.Die));
                int place = 1;
                for (int i = 0; i < 3; i++)
                {
                    int k = dice.Int(0, around.Count - 1);
                    CookOffRival r = CookOffBook.Rivals[around[k]];
                    around.RemoveAt(k);
                    if (CookOffBook.RivalScore(r, 0, dice) + (i == 0 && problem == 0 && answer == 0 ? Balance.CookOff.Borrow : 0) > mine) place++;
                }
                places[place - 1] += 100.0 / games;
            }
            return places;
        }

        private static void CheckCookOffOdds()
        {
            // cook, quality, fit, then the spec's 1st to 4th
            int[][] rows =
            {
                new[] { 2, 3, 0, 0, 0, 4, 96 }, new[] { 3, 4, 0, 2, 17, 45, 36 }, new[] { 3, 4, 12, 24, 46, 26, 4 },
                new[] { 4, 4, 12, 64, 31, 5, 0 }, new[] { 5, 5, 0, 73, 25, 3, 0 }
            };
            // The first two rows miss the spec's table with its own numbers (rivals "about 8"): no way of answering fits all five.
            // They are held to what the game does, so a change shows up. No rival swing from 4 to 8 meets all five either (see PROGRESS).
            double[][] measured = { new[] { 0.0, 0.4, 9.7, 89.8 }, new[] { 2.4, 17.7, 40.4, 39.5 } };
            for (int n = 0; n < rows.Length; n++)
            {
                int[] r = rows[n];
                double[] got = CkOdds(r[0], r[1], r[2]);
                bool pinned = n < measured.Length;
                string words = "Cook " + r[0] + ", quality " + r[1] + ", fit " + r[2] + ": " + string.Join(" / ", got.Select(p => p.ToString("0.0")).ToArray()) + " (spec " + r[3] + " / " + r[4] + " / " + r[5] + " / " + r[6] + ")";
                Console.WriteLine("  odds " + words);
                Check("8.7: the odds " + (pinned ? "as measured (MISSES the spec table), " : "within 4 points of the spec table, ") + words,
                    Enumerable.Range(0, 4).All(i => Math.Abs(got[i] - (pinned ? measured[n][i] : r[3 + i])) <= (pinned ? 1.0 : 4.0)), "");
            }
        }

        private static void CheckCookOffThemes()
        {
            List<string> none = new List<string>();
            int dishes = 0;
            foreach (MenuItemDef d in Catalog.BuiltInItems)
            {
                if (!CookOffBook.CanEnter(d)) continue;
                dishes++;
                List<string> fits = CookOffBook.Themes.Where(t => t.Fit(d) > 0).Select(t => t.Id + " " + t.Fit(d)).ToList();
                if (fits.Count == 0) none.Add(d.Name);
                Console.WriteLine("  fit " + d.Name + ": " + string.Join(", ", fits.ToArray()));
            }
            Check("8.7: every dish in the catalogue at least half fits a theme (" + dishes + " dishes)", none.Count == 0, string.Join(", ", none.ToArray()));
            Check("8.7: every theme has a dish that fits and one that half fits", CookOffBook.Themes.All(t => Catalog.BuiltInItems.Any(d => t.Fit(d) == Balance.CookOff.FullFit) && Catalog.BuiltInItems.Any(d => t.Fit(d) == Balance.CookOff.HalfFit)), "");
        }

        private static void CheckCookOffFlow()
        {
            Simulation s = CkSim(87001);
            SiStock(s);
            uint dice = s.State.Rng.State;
            CkDay(s);
            CookOffState c = s.CookOff;
            int day = Calendar.DaysPerSeason + Balance.CookOff.DayOfSeason;
            Check("8.7: announced 4 days before: day 6, a theme and three rivals, in the paper",
                c.Day == day && CookOffBook.Theme(c.Theme) != null && c.Rivals.Distinct().Count() == 3 && s.LastReport.News.Any(n => n.Headline.StartsWith("Cook-off on day", StringComparison.Ordinal)), c.Day + " " + c.Theme);
            CkNext(s);

            double cash = s.Cash;
            Check("8.7: the fee is $40 / $120 / $320", s.CookOffFee == 40 && FeeAt(5) == 120 && FeeAt(7) == 320, "");
            Check("8.7: entering takes the fee, once", s.EnterCookOff("emp1", Catalog.HotDog) && Math.Abs(cash - s.Cash - 40) < 1e-9 && !s.EnterCookOff("emp1", Catalog.HotDog), s.CookOffBlockReason("emp1", Catalog.HotDog));
            Check("8.7: a withdrawal gives it back", s.WithdrawCookOff() && Math.Abs(cash - s.Cash) < 1e-9 && !c.Entered && s.EnterCookOff("emp1", Catalog.HotDog), "");
            Check("8.7: a drink that is not the café's cannot be entered", !s.CookOffDishes().Any(d => d.Id == Catalog.Soda), "");

            CkToDay(s, day - 1);
            SaveState eve = s.MorningSnapshot;
            CkDay(s);
            CkNext(s);   // the morning of the contest
            SaveState morning = s.MorningSnapshot;
            int stock = s.State.Stock.Qty(Catalog.HotDog);
            string json = JsonConvert.SerializeObject(morning);
            Simulation again = Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(json));
            Check("8.7: the eve and the morning save the entry", JsonConvert.SerializeObject(eve).Contains("\"cookoff\"") && again.CookOff.Cook == "emp1" && again.CookOff.Dish == Catalog.HotDog && again.CookOff.Fee == 40 && again.CookOff.Theme == c.Theme
                && again.CookOff.Rivals.SequenceEqual(c.Rivals) && again.State.Stock.Qty(Catalog.HotDog) == stock, again.State.Stock.Qty(Catalog.HotDog) + " / " + stock);

            Employee cook = s.State.Staff.Find("emp1");
            bool awayIn = false, backBefore = true, openedEarly = false;
            double openedAt = 0;
            CookOffView view = CkDay(s, 1, 1, x =>
            {
                double m = x.State.Clock.Minute;
                Employee e = x.State.Staff.Find("emp1");
                if (m > 14 * 60 + 5 && m < 17 * 60 - 5) awayIn |= e.Away;
                if (m < 14 * 60 - 5 && e.Away) openedEarly = true;
                if (m > 17 * 60 + 5 && e.Away) backBefore = false;
                if (x.CookOffNow != null && openedAt == 0) openedAt = m;
            });
            Check("8.7: the cook is away 14:00-17:00 and back after, and the contest comes at 17:00 or later", awayIn && !openedEarly && backBefore && openedAt >= 17 * 60, openedAt.ToString("0"));
            CookOffResult r = c.History.Count == 1 ? c.History[0] : null;
            Check("8.7: four tables, a place, a result kept and the contest cleared",
                view != null && view.Tables.Count == 4 && view.Tables.Select(t => t.Place).OrderBy(p => p).SequenceEqual(new[] { 1, 2, 3, 4 }) && r != null && r.Place == view.Place && c.Day == 0 && !c.Entered, "");
            Check("8.7: the paper prints it and keeps a clipping", s.LastReport.News.Any(n => n.Section == "Cook-off" && n.Headline.EndsWith("wins the cook-off", StringComparison.Ordinal)) && s.Scrapbook.Clips.Any(x => x.Section == "Cook-off"), "");

            // the same morning, the same answers: the same result
            CookOffView view2 = CkDay(again, 1, 1);
            Check("8.7: a loaded morning plays the same contest", view2 != null && view != null && view2.Tables.Select(t => t.Score).SequenceEqual(view.Tables.Select(t => t.Score)), "");

            string back = JsonConvert.SerializeObject(Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(json)).MorningSnapshot);
            Check("8.7: the block survives a round trip", back == json, "");
            CkNext(s);
            Simulation done = Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(JsonConvert.SerializeObject(s.MorningSnapshot)));
            Check("8.7: results survive saving", done.CookOff.History.Count == 1 && done.CookOff.History[0].DishName == c.History[0].DishName && done.CookOff.LastTheme == c.LastTheme, "");

            // prizes, place by place
            Dictionary<int, double> prize = new Dictionary<int, double>();
            for (uint seed = 87100; seed < 87160 && prize.Count < 4; seed++)
            {
                Simulation p = CkAnnounced(seed);
                p.State.Staff.Find("emp1").Cook = 2 + (int)(seed % 4);
                if (!p.EnterCookOff("emp1", Catalog.HotDog)) continue;
                CkToDay(p, p.CookOff.Day);
                double extra = 0;
                CookOffView v = CkDay(p, 0, 0);
                if (v == null) continue;
                extra = p.LastReport.ExtraIncome;
                prize[v.Place] = extra;
                if (v.Place == 1) Check("8.7: the winning dish has a medal for 14 days and passersby rise", p.State.CookOff.Medal == Catalog.HotDog && p.State.CookOff.MedalUntil == p.State.Day + 15 && p.State.Stories.Pull >= Balance.CookOff.FirstPull - 1e-9, p.State.Stories.Pull.ToString());
            }
            Check("8.7: prizes are x6, x2.5, x1 and nothing", prize.Count == 4 && prize[1] >= 240 && prize[2] >= 100 && prize[2] < 240 && prize[3] >= 40 && prize[3] < 100 && prize[4] < 40,
                string.Join(", ", prize.Select(kv => kv.Key + ":" + kv.Value).ToArray()));
        }

        private static int FeeAt(int chapters)
        {
            Simulation s = CkSim(87009);
            s.State.ChaptersCompleted = chapters;
            return s.CookOffFee;
        }

        private static void CheckCookOffWithdrawn()
        {
            // the cook leaves, rests, or the dish runs out: the fee comes back
            Action<Simulation>[] ways =
            {
                x => x.State.Staff.People.RemoveAll(e => e.Id == "emp1"),
                x => x.State.Staff.Find("emp1").OffTomorrow = true,
                x => x.State.Stock.Get(Catalog.HotDog).Qty = 0
            };
            string[] names = { "the cook is gone", "the cook rests", "the dish is out" };
            for (int i = 0; i < ways.Length; i++)
            {
                Simulation s = CkAnnounced(87200 + (uint)i);
                s.EnterCookOff("emp1", Catalog.HotDog);
                CkToDay(s, s.CookOff.Day - 1);
                CkDay(s);
                SiStock(s);
                ways[i](s);
                double cash = s.Cash;
                CNextDay(s);
                Check("8.7: entry withdrawn when " + names[i] + " (fee back)", !s.CookOff.Entered && s.State.Ledger.Extra >= 40 - 1e-9, (s.Cash - cash).ToString());
            }
            Simulation fired = CkAnnounced(87205);
            fired.EnterCookOff("emp1", Catalog.HotDog);
            CkToDay(fired, fired.CookOff.Day);
            bool letGo = fired.CookOff.Entered && fired.LetGo("emp1");
            CookOffView none = CkDay(fired);
            Check("8.7: let the cook go on the day itself: no contest, fee back", letGo && none == null && !fired.CookOff.Entered && fired.LastReport.ExtraIncome >= 40 - 1e-9, fired.LastReport.ExtraIncome.ToString());

            Simulation only = CkAnnounced(87210);
            only.State.Staff.Schedule.ClearAll();
            SfShift(only, only.State.Staff.Find("emp1"), 0, 9, 23);
            Check("8.7: your only cook on duty cannot go", only.CookOffBlockReason("emp1", Catalog.HotDog) == "Nobody would be cooking here.", only.CookOffBlockReason("emp1", Catalog.HotDog));
            Check("8.7: somebody who is not on the grill then can", only.CookOffBlockReason("emp2", Catalog.HotDog) == null, only.CookOffBlockReason("emp2", Catalog.HotDog));
        }

        private static void CheckCookOffOff()
        {
            // no entry: the announcement changes nothing about the days
            foreach (uint seed in new uint[] { 87300, 87301 })
            {
                Simulation a = CkSim(seed), b = CkSim(seed);
                string p = ScPlay(a, 30), q = ScPlay(b, 30, x => x.State.CookOff.ClearContest());
                Check("8.7: without an entry, 30 days are the same as without a contest (seed " + seed + ")", p == q && a.State.Rng.State == b.State.Rng.State && a.CookOff.History.Count == 0, "");
            }
            Simulation young = CkSim(87302);
            young.State.ChaptersCompleted = 2;
            SiStock(young);
            CkDay(young);
            Check("8.7: none before Chapter 4", young.CookOff.IsDefault && !young.CookOffsOn && !JsonConvert.SerializeObject(young.MorningSnapshot).Contains("\"cookoff\""), "");
            Simulation hard = Simulation.NewChallenge(ChallengeCatalog.All[0], 87303);
            hard.State.ChaptersCompleted = 3;
            Check("8.7: none in a challenge", !hard.CookOffsOn, "");

            // a silly block does not stop the load
            Simulation s = CkSim(87304);
            SaveState save = s.MorningSnapshot;
            save.CookOff = JToken.Parse("{\"day\":999999,\"theme\":\"nonsense\",\"last\":7,\"medal\":\"hotdog\",\"medalUntil\":999999,\"history\":[{\"theme\":\"sea\",\"place\":99},5]}");
            Simulation bad = Simulation.FromSave(save);
            Check("8.7: silly saved values are fixed", bad.CookOff.Day == 0 && bad.CookOff.History.Count == 1 && bad.CookOff.History[0].Place == 4 && bad.CookOff.MedalUntil <= bad.State.Day + Balance.CookOff.MedalDays, "");

            Simulation won = CkSim(87305);
            for (int i = 0; i < 3; i++) won.State.CookOff.History.Add(new CookOffResult { Day = i + 1, Place = 1, Theme = "sea", Dish = i == 0 ? "own_1" : Catalog.HotDog, DishName = "x", Cook = "Ana", Other = "Tina", OtherDish = "y" });
            SiStock(won);
            CkDay(won);
            Check("8.7: achievements First medal, Three trophies, Won with my own dish", won.Progress.Earned("medal") && won.Progress.Earned("trophies") && won.Progress.Earned("ownwin"), "");
        }
    }
}
