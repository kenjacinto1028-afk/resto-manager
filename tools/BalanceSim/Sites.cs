using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json;

namespace BalanceSim
{
    /// <summary>
    /// Step 5.1 balance numbers. The "Normal" player plays 24 days at the stand, rents a restaurant (Chapter 5 done) and runs it for 10 days,
    /// hiring a team and making a Manager. From that morning two arms copy the game for 28 days: ALONE stays; SECOND signs another street on
    /// day 8 and leaves the first place parked with the manager and as many people as it needs (the others come along). Everything is per day,
    /// from the same things on both sides: sales - food used - wages - rent (the active place also loses app fees and spoiled food).
    /// The last table is the bad case: one person, no manager, parked on a street that costs $90 or more.
    /// Run: dotnet run -c Release --project tools/BalanceSim -- sites [seeds]
    /// </summary>
    internal static partial class Program
    {
        private const int SiteWarmDays = 10, SiteDays = 28, SiteOpenDay = 8;

        private sealed class SiteCell
        {
            public double Alone, AloneSales, Parked, ParkedSales, ParkedWages, ParkedRent, Active, Need, Crew;
            public int AloneDays, ParkedDays, ActiveDays, N;
        }

        private static double DayProfit(DayReport r) { return r.Sales - r.AppFees - r.StockUsedAtCost - r.SpoiledCost - r.Wages - r.Rent; }

        private static Simulation CopyOf(SaveState s) { return Market(Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(JsonConvert.SerializeObject(s)))); }

        /// <summary>One whole day with the Normal player's routine, up to midnight (the report is up).</summary>
        private static DayReport SiteDayPlay(Simulation sim)
        {
            Routine(sim, true);
            RunDay(sim);
            return sim.LastReport;
        }

        private static void SiteNextMorning(Simulation sim)
        {
            DayReport r = sim.LastReport;
            Evening(sim, true);
            AdjustPrices(sim, r);
            sim.SetOpenHour(9);
            Fill(sim);
            Restock(sim);
            if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
        }

        /// <summary>Make the best hired person a Manager (given the skills and hours it takes).</summary>
        private static Employee MakeManager(Simulation sim)
        {
            Employee m = sim.ManagerOf("");
            if (m != null) return m;
            m = sim.PeopleAt("").Where(e => !e.IsRelative).OrderByDescending(e => e.Service + e.Charm).FirstOrDefault();
            if (m == null) return null;
            if (m.Title != "") sim.RemoveTitle(m.Id);
            m.Service = Math.Max(m.Service, Balance.Sites.ManagerSkill);
            m.Charm = Math.Max(m.Charm, Balance.Sites.ManagerSkill);
            m.TotalHours = Math.Max(m.TotalHours, Balance.Sites.ManagerHours);
            return sim.Promote(m.Id, Balance.Growth.TitleManager) ? m : null;
        }

        /// <summary>A game at its restaurant on the street, 10 days in, with Chapter 5 done.</summary>
        private static SaveState SiteWarm(SaveState stand, string place)
        {
            Simulation sim = CopyOf(stand);
            SiteDayPlay(sim);
            sim.State.ChaptersCompleted = Balance.Sites.UnlockChapters;
            if (sim.CashNotCountingLoans < 8000) sim.State.Wallet.Cash += 8000 - sim.CashNotCountingLoans;
            if (!sim.RentRestaurant(place, false)) throw new Exception("rent refused: " + sim.CityRentReason(place));
            SiteNextMorning(sim);
            for (int d = 0; d < SiteWarmDays; d++) { SiteDayPlay(sim); SiteNextMorning(sim); }
            return sim.MorningSnapshot;
        }

        /// <summary>Play the 28 days. <paramref name="second"/> null = stay; else rent it on day 8. <paramref name="lone"/> = leave one person and no manager.</summary>
        private static void SiteArm(SaveState warm, string home, string second, bool lone, SiteCell c)
        {
            Simulation sim = CopyOf(warm);
            sim.State.Wallet.Cash += 5000;   // the lease money is not the thing measured
            c.N++;
            for (int d = 1; d <= SiteDays; d++)
            {
                if (second == null) MakeManager(sim);
                DayReport r = SiteDayPlay(sim);
                if (sim.IsGameOver) return;
                if (second == null) { c.Alone += DayProfit(r); c.AloneSales += r.Sales; c.AloneDays++; }
                else if (d >= SiteOpenDay)
                {
                    if (r.Sites.Count > 0)
                    {
                        SiteRow row = r.Sites[0];
                        c.Parked += row.Sales - row.Food - row.FromCredit - row.Wages - row.Rent;
                        c.ParkedSales += row.Sales; c.ParkedWages += row.Wages; c.ParkedRent += row.Rent; c.ParkedDays++;
                        c.Active += DayProfit(r); c.ActiveDays++;
                    }
                    if (d == SiteOpenDay)
                    {
                        List<string> coming = new List<string>();
                        Employee m = lone ? null : MakeManager(sim);
                        List<Employee> others = sim.PeopleAt("").Where(e => !e.IsRelative && e != m && !sim.GoesWithYou(e)).OrderByDescending(e => e.Cook + e.Service).ToList();
                        int keep = lone ? 1 : sim.CrewNeed("");
                        double kept = 0;
                        foreach (Employee e in others)
                        {
                            if (kept < keep) kept += Math.Min(8.0, Contracts.MaxHours(e)) / 8.0;
                            else coming.Add(e.Id);
                        }
                        foreach (Employee e in sim.PeopleAt(""))
                            if (lone && e.Title == Balance.Growth.TitleManager && !coming.Contains(e.Id)) coming.Add(e.Id);
                        // too few for "full crew": hire what is missing for the parked place
                        while (!lone && kept < keep && sim.Staff.Applicants.Count > 0)
                        {
                            Employee a = sim.Staff.Applicants[0];
                            if (!sim.Hire(a.Id)) break;
                            kept += 1;
                        }
                        c.Need += sim.CrewNeed(""); c.Crew += kept;
                        sim.State.Wallet.Cash = Math.Max(sim.Cash, 3000);
                        if (!sim.RentRestaurant(second, false, null, coming)) throw new Exception("second rent refused: " + sim.CityRentReason(second, false, null, coming));
                    }
                }
                SiteNextMorning(sim);
            }
        }

        private static string Money(double v, int n) { return n == 0 ? "-" : (v / n).ToString("0"); }
        private static string Share(double part, int pn, double whole, int wn) { return pn == 0 || wn == 0 || whole / wn <= 0 ? "-" : (100.0 * (part / pn) / (whole / wn)).ToString("0") + "%"; }

        private static int SitesMain(int seeds)
        {
            string[] homes = World.Streets(Balance.World.Home).Where(p => !p.IsCorner).Select(p => p.Id).ToArray();   // step 9.1: the new ones too
            Dictionary<string, SiteCell> full = homes.ToDictionary(h => h, h => new SiteCell());
            Dictionary<string, SiteCell> bad = homes.ToDictionary(h => h, h => new SiteCell());
            string[] dear = homes.Where(h => Catalog.Place(h).RentPerNight >= 90).ToArray();
            for (uint seed = 1; seed <= seeds; seed++)
            {
                SaveState stand = PrepareMorning(seed * 7919 + 3);
                // each street has its own cell and its own copy of the game, so they run side by side
                System.Threading.Tasks.Parallel.ForEach(homes, home =>
                {
                    string second = home == "park" ? "station" : "park";
                    SaveState warm = SiteWarm(stand, home);
                    SiteArm(warm, home, null, false, full[home]);
                    SiteArm(warm, home, second, false, full[home]);
                    if (dear.Contains(home)) SiteArm(warm, home, second, true, bad[home]);
                });
            }
            Console.WriteLine("Parked place with a manager and full crew (" + seeds + " seeds, " + SiteDays + " days, second place on day " + SiteOpenDay + "), $/day:");
            Console.WriteLine("parked street  alone profit  alone sales  parked profit  parked sales  wages  rent  new place profit  crew/need   parked/alone  parked/new");
            SiteCell all = new SiteCell();
            foreach (string h in homes)
            {
                SiteCell c = full[h];
                Console.WriteLine(h.PadRight(14) + Money(c.Alone, c.AloneDays).PadLeft(13) + Money(c.AloneSales, c.AloneDays).PadLeft(13) + Money(c.Parked, c.ParkedDays).PadLeft(15) + Money(c.ParkedSales, c.ParkedDays).PadLeft(14)
                    + Money(c.ParkedWages, c.ParkedDays).PadLeft(7) + Money(c.ParkedRent, c.ParkedDays).PadLeft(6) + Money(c.Active, c.ActiveDays).PadLeft(18)
                    + ((c.Crew / (c.N / 2)).ToString("0.0") + "/" + (c.Need / (c.N / 2)).ToString("0.0")).PadLeft(11) + Share(c.Parked, c.ParkedDays, c.Alone, c.AloneDays).PadLeft(15) + Share(c.Parked, c.ParkedDays, c.Active, c.ActiveDays).PadLeft(12));
                all.Alone += c.Alone; all.AloneDays += c.AloneDays; all.Parked += c.Parked; all.ParkedDays += c.ParkedDays; all.Active += c.Active; all.ActiveDays += c.ActiveDays;
                all.AloneSales += c.AloneSales; all.ParkedSales += c.ParkedSales;
            }
            Console.WriteLine("All streets: parked profit / profit of the same place run by you = " + Share(all.Parked, all.ParkedDays, all.Alone, all.AloneDays)
                + " (target 35-60%); parked sales / sales when run by you = " + Share(all.ParkedSales, all.ParkedDays, all.AloneSales, all.AloneDays)
                + "; parked profit / the new place's profit = " + Share(all.Parked, all.ParkedDays, all.Active, all.ActiveDays));
            Console.WriteLine("One person, no manager, on a $90+ street (target: loses money), $/day:");
            foreach (string h in dear)
            {
                SiteCell c = bad[h];
                Console.WriteLine(h.PadRight(14) + " profit " + Money(c.Parked, c.ParkedDays).PadLeft(6) + "  sales " + Money(c.ParkedSales, c.ParkedDays).PadLeft(5) + "  wages " + Money(c.ParkedWages, c.ParkedDays).PadLeft(4) + "  rent " + Money(c.ParkedRent, c.ParkedDays).PadLeft(4));
            }
            return 0;
        }
    }
}
