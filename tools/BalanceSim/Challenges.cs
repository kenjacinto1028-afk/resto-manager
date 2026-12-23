using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 7.3: the normal bot plays every challenge and prints the median score and the medal numbers it gives
    /// (bronze 80%, silver 105%, gold 135%), then the weekly table (step 7.4).
    /// Run: dotnet run -c Release --project tools/BalanceSim -- challenge [seeds]
    /// </summary>
    internal static partial class Program
    {
        private sealed class ChallengeGame
        {
            public double Score, Cash, Profit, Guests, Rating;
            public bool Bankrupt;
        }

        private static int ChallengeMain(int seeds)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            string only = Environment.GetEnvironmentVariable("ONLY");
            PlaceDef[] streets = Catalog.Neighbourhoods.Where(p => !p.IsCorner).ToArray();
            Console.WriteLine("challenge      median   bankrupt  extra cash  bronze/silver/gold (from the median)   scores");
            foreach (ChallengeDef def in ChallengeCatalog.All.Where(d => only == null || only.Split(',').Contains(d.Id)))
            {
                double extra = 0;
                ChallengeGame[] games;
                while (true)
                {
                    games = new ChallengeGame[seeds];
                    double add = extra;
                    Parallel.For(0, seeds, i => games[i] = PlayChallenge(def, (uint)(i + 1) * 7919 + 3, def.PickPlace ? streets[i % streets.Length].Id : null, add));
                    if (games.Count(g => g.Bankrupt) <= seeds * 2 / 5 || extra >= 3000) break;
                    extra += 200;
                }
                double median = Median(games.Where(g => !g.Bankrupt).Select(g => g.Score));
                Console.WriteLine(def.Id.PadRight(10) + median.ToString("0.##").PadLeft(10) + games.Count(g => g.Bankrupt).ToString().PadLeft(10) + extra.ToString("0").PadLeft(12) + "  "
                    + (Round(median * 0.8) + "/" + Round(median * 1.05) + "/" + Round(median * 1.35)).PadRight(36)
                    + string.Join(" ", games.Select(g => g.Bankrupt ? "bust" : g.Score.ToString("0.##"))));
            }
            if (only == null) WeeklyTable(seeds);
            return 0;
        }

        private static double Median(IEnumerable<double> values)
        {
            double[] v = values.OrderBy(x => x).ToArray();
            return v.Length == 0 ? 0 : v.Length % 2 == 1 ? v[v.Length / 2] : (v[v.Length / 2 - 1] + v[v.Length / 2]) / 2;
        }

        private static string Round(double v)
        {
            double a = Math.Abs(v);
            double step = a >= 2000 ? 100 : a >= 500 ? 50 : a >= 100 ? 10 : a >= 10 ? 5 : 0.1;
            return (Math.Round(v / step) * step).ToString("0.#");
        }

        private static ChallengeGame PlayChallenge(ChallengeDef def, uint seed, string place, double extraCash)
        {
            Simulation sim = Market(Simulation.NewChallenge(def, seed, place));
            sim.State.Wallet.Cash += extraCash;
            sim.State.Mode.Rules.StartCash += extraCash;
            int guard = 0;
            while (!sim.IsGameOver && !sim.ChallengeFinished && guard++ < 60) BotChallengeDay(sim);
            return new ChallengeGame { Score = sim.ChallengeScoreNow(), Cash = sim.Cash, Bankrupt = sim.IsGameOver };
        }

        /// <summary>One day of the normal player under whatever rules the game has: the day itself, the night, and on to the next morning.</summary>
        private static void BotChallengeDay(Simulation sim)
        {
            bool truck = sim.State.Mode.Rules.StandClosed;
            ChallengeBuy(sim);
            if (!truck && sim.Staff.PendingAdId == "" && sim.Staff.Applicants.Count == 0 && sim.TeamCount < sim.TeamMax && sim.Cash > 60)
                sim.RunAd(sim.Cash > 220 ? StaffCatalog.AdPaper : StaffCatalog.AdWindow);
            RunDay(sim);
            DayReport r = sim.LastReport;
            if (sim.IsGameOver || sim.ChallengeFinished) return;
            if (truck)
            {
                foreach (Employee e in sim.State.Staff.People) if (e.RaiseAsk > 0) sim.AcceptRaise(e.Id);
                TruckEvening(sim);
            }
            else
            {
                Evening(sim, true);
                AdjustPrices(sim, r);
                Restock(sim);
            }
            if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
        }

        private static void ChallengeBuy(Simulation sim)
        {
            foreach (string id in BuyOrder)
            {
                UpgradeDef u = Catalog.Upgrade(id);
                if (sim.Owns(u.Id) || Array.IndexOf(sim.State.Mode.Rules.BlockedUpgrades, id) >= 0) continue;
                if (sim.Cash - u.Price >= 100.0) sim.BuyUpgrade(u.Id);
                break;
            }
        }

        /// <summary>The truck player: every stand food on the menu that fits, a full load, the best event of each day booked, stock for one trip.</summary>
        private static void TruckEvening(Simulation sim)
        {
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Burger, Catalog.Soda, Catalog.Lemonade })
                if (!sim.Truck.Menu.Contains(id)) sim.TruckSetMenu(id, true);
            sim.TruckFillEvenly();
            sim.TruckSetLevel(1.3);
            string[] best = { "festival", "stadium", "night", "lights", "pumpkin", "farmers" };
            foreach (TruckDate d in sim.TruckUpcoming().OrderBy(x => x.Day).ThenBy(x => Array.IndexOf(best, x.Event.Id)))
                if (sim.TruckNeedProblem(d.Event) == null) sim.TruckBook(d.Day, d.Event.Id);
            sim.ClearOrder();
            foreach (string pid in OrderProducts)
            {
                ProductDef p = Catalog.Product(pid);
                if (!sim.Truck.Menu.Contains(p.ItemId) || sim.Truck.BookingOn(sim.Day + 1) == null) continue;
                int n = sim.Truck.LoadOf(p.ItemId) - sim.State.Stock.Qty(p.ItemId);
                if (n > 0) sim.SetPacks(p.Id, (int)Math.Ceiling(n / (double)p.Portions));
            }
            int guard = 0;
            while (sim.OrderTotal() > Math.Max(0, sim.Cash - 150) && guard++ < 200)
            {
                ProductDef worst = OrderProducts.Select(Catalog.Product).Where(p => sim.PacksOrdered(p.Id) > 0).OrderByDescending(p => p.PackPrice * sim.PacksOrdered(p.Id)).FirstOrDefault();
                if (worst == null) break;
                sim.AddPacks(worst.Id, -1);
            }
        }

        /// <summary>Step 7.4: what the bot makes in 7 and in 10 days on each street, for <c>Balance.Weekly.Base</c>.</summary>
        private static void WeeklyTable(int seeds)
        {
            Console.WriteLine();
            Console.WriteLine("weekly    profit 7d  profit 10d  guests 7d  guests 10d  rating   (bankrupt)");
            foreach (PlaceDef place in Catalog.Neighbourhoods)
            {
                double[][] rows = new double[seeds][];
                int bust = 0;
                Parallel.For(0, seeds, i =>
                {
                    ModeRules rules = new ModeRules
                    {
                        StartPlace = place.Id, StartSeason = i % 4,
                        StartChapter = place.IsCorner ? Balance.Weekly.CornerChapter : Balance.Weekly.StreetChapter,
                        StartCash = place.IsCorner ? Balance.Weekly.CornerCash : Balance.Weekly.StreetCash
                    };
                    Simulation sim = Market(Simulation.NewGame((uint)(i + 1) * 7919 + 3, Modes.Sandbox, rules));
                    double[] row = new double[5];
                    double stars = 0;
                    int n = 0;
                    for (int d = 1; d <= 10 && !sim.IsGameOver; d++)
                    {
                        BotChallengeDay(sim);
                        stars += sim.LastReport.AverageRating * sim.LastReport.Served;
                        n += sim.LastReport.Served;
                        if (d == 7) { row[0] = sim.Cash - rules.StartCash; row[2] = sim.State.LifetimeServed; }
                    }
                    if (sim.IsGameOver) System.Threading.Interlocked.Increment(ref bust);
                    row[1] = sim.Cash - rules.StartCash;
                    row[3] = sim.State.LifetimeServed;
                    row[4] = n == 0 ? 0 : stars / n;
                    rows[i] = row;
                });
                Console.WriteLine(place.Id.PadRight(10) + Median(rows.Select(x => x[0])).ToString("0").PadLeft(9) + Median(rows.Select(x => x[1])).ToString("0").PadLeft(12)
                    + Median(rows.Select(x => x[2])).ToString("0").PadLeft(11) + Median(rows.Select(x => x[3])).ToString("0").PadLeft(12) + Median(rows.Select(x => x[4])).ToString("0.00").PadLeft(8) + "   (" + bust + ")");
            }
        }
    }
}
