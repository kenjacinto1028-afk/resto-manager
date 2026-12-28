using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 6.14 balance of "Create your own dish" (spec section 10).
    /// Part A (pure): every main + extras + way of cooking, each with its best base and cuisine. The 200 best by score (without the secret part)
    /// and by (fair price - cost) x weight; no main or extra may be in more than half of either.
    /// Part B: the 3 best recipes by money that the city bot can cook (one per cuisine, different mains) replace the cuisine's weakest main
    /// (fewest sold in a pilot run). Same seeds with and without; station square 9-21, CITYLAYOUT=tidy, FOCUS=1; the dish gets the best secret
    /// part (+6); the $190 to make it is given to the bot. Seeds run in 4 processes. Japanese, Vietnamese and Café bots have the walk-in.
    /// Run: dotnet run -c Release --project tools/BalanceSim -- owndish [seeds]        (seeds 0 = part A only)
    /// "owndish all [seeds]": part B with the best recipe of every cuisine (12 seeds by default).
    /// </summary>
    internal static partial class Program
    {
        private const string OwnStreet = "station";
        private const int OwnPilot = 8, OwnWorkers = 4;
        private const double OwnLimit = 12.0;

        private static OwnDishDraft OwnRecipe;   // the arm's own dish (null = the menu without it)
        private static string OwnDrop;           // the main it replaces
        private static Dictionary<string, int> OwnArmSold;

        // the machines each cuisine's bot has: the shell's grill plus what BuyCuisine buys
        private static readonly Dictionary<string, string> OwnBotStyles = new Dictionary<string, string>
        {
            { "italian", "grilled baked" }, { "mexican", "grilled" }, { "filipino", "grilled stirfried" }, { "chinese", "grilled stirfried steamed" },
            { "korean", "grilled fried stirfried" }, { "indian", "grilled fried clayoven" }, { "japanese", "grilled fried" }, { "thai", "grilled stirfried" },
            { "vietnamese", "grilled" }, { "mideast", "grilled fried" }, { "pub", "grilled fried" }, { "cafe", "grilled baked" }
        };

        private sealed class Recipe
        {
            public OwnDishDraft Draft;
            public int Score;
            public double Cost, Fair, Money;
            public override string ToString()
            {
                return "score " + Score + "  fair $" + Fair.ToString("0.00") + "  cost $" + Cost.ToString("0.00") + "  money " + Money.ToString("0.00") + "  "
                    + Draft.Cuisine + ": " + Draft.Main + " + " + (Draft.Extras.Count == 0 ? "-" : string.Join(", ", Draft.Extras)) + ", " + Draft.Style + ", " + Draft.Base;
            }
        }

        private static int OwnDishMain(int seeds, bool all)
        {
            Stopwatch watch = Stopwatch.StartNew();
            bool ok = OwnPure(all, out List<Recipe> picks);
            if (seeds > 0) ok &= OwnBot(picks, seeds);
            Console.WriteLine((ok ? "OK" : "FAIL") + " (" + watch.Elapsed.TotalSeconds.ToString("0") + " s)");
            return ok ? 0 : 1;
        }

        // ---------- part A ----------

        private static bool OwnPure(bool all, out List<Recipe> picks)
        {
            string[] cuisines = OwnDishCatalog.Cuisines;
            // as OwnDishCatalog's home bonus: the ingredients the cuisine's built-in dishes use
            HashSet<string>[] home = cuisines.Select(c => new HashSet<string>(Catalog.BuiltInItems.Where(i => i.Cuisine == c && i.Uses != null).SelectMany(i => i.Uses))).ToArray();
            double[] baseCost = OwnDishCatalog.Bases.Select(b => OwnDishCatalog.PortionPrice(b.Id)).ToArray();
            List<List<string>> extraSets = new List<List<string>> { new List<string>() };
            for (int from = 0, size = 1; size <= Balance.OwnDish.MaxExtras; size++)
            {
                int to = extraSets.Count;
                for (int i = from; i < to; i++)
                {
                    int last = extraSets[i].Count == 0 ? -1 : Array.FindIndex(OwnDishCatalog.Extras, e => e.Id == extraSets[i][extraSets[i].Count - 1]);
                    for (int j = last + 1; j < OwnDishCatalog.Extras.Length; j++) extraSets.Add(new List<string>(extraSets[i]) { OwnDishCatalog.Extras[j].Id });
                }
                from = to;
            }
            List<Recipe> byScore = new List<Recipe>(), byMoney = new List<Recipe>();
            double foodLow = 1, foodHigh = 0;   // cost as a share of the fair price, over every recipe
            Dictionary<string, Recipe> botBest = new Dictionary<string, Recipe>();   // cuisine|main
            foreach (OwnPart main in OwnDishCatalog.Mains)
                foreach (List<string> extras in extraSets)
                    foreach (OwnStyle style in OwnDishCatalog.Styles)
                    {
                        OwnDishDraft d = new OwnDishDraft { Main = main.Id, Extras = extras, Style = style.Id };
                        int taste = OwnDishCatalog.TasteScore(d);
                        double extraCost = OwnDishCatalog.PortionPrice(main.Id) + extras.Sum(e => OwnDishCatalog.PortionPrice(e));
                        int homeParts0 = 0;
                        Recipe top = null, rich = null;
                        for (int c = 0; c < cuisines.Length; c++)
                        {
                            homeParts0 = (home[c].Contains(main.Id) ? 1 : 0) + extras.Count(home[c].Contains);
                            string botStyles;
                            bool bot = OwnBotStyles.TryGetValue(cuisines[c], out botStyles) && botStyles.Contains(style.Id);
                            for (int b = 0; b < baseCost.Length; b++)
                            {
                                string bas = OwnDishCatalog.Bases[b].Id;
                                if (bas == Catalog.Dough && style.Id != "baked") continue;
                                bool isHome = homeParts0 + (home[c].Contains(bas) ? 1 : 0) >= Balance.OwnDish.HomeParts;
                                int score = Math.Max(0, Math.Min(100, taste + (isHome ? Balance.OwnDish.HomeBonus : 0)));
                                double cost = extraCost + baseCost[b];
                                double fair = OwnDishCatalog.FairPrice(cost, score);
                                foodLow = Math.Min(foodLow, cost / fair); foodHigh = Math.Max(foodHigh, cost / fair);
                                double money = (fair - cost) * (Balance.OwnDish.WeightBase + Balance.OwnDish.WeightPerScore * score / 100.0);
                                string key = cuisines[c] + "|" + main.Id;
                                Recipe was;
                                bool betterBot = bot && (!botBest.TryGetValue(key, out was) || money > was.Money);
                                if (top != null && score <= top.Score && money <= rich.Money && !betterBot) continue;
                                Recipe r = new Recipe { Draft = new OwnDishDraft { Cuisine = cuisines[c], Base = bas, Main = main.Id, Extras = extras, Style = style.Id }, Score = score, Cost = cost, Fair = fair, Money = money };
                                if (top == null || score > top.Score) top = r;
                                if (rich == null || money > rich.Money) rich = r;
                                if (betterBot) botBest[key] = r;
                            }
                        }
                        byScore.Add(top);
                        byMoney.Add(rich);
                    }
            Console.WriteLine("=== Own dish, part A: " + byScore.Count + " recipes (main, extras, way of cooking; best base and cuisine; no secret part) ===");
            Console.WriteLine("food cost at the fair price: " + (100 * foodLow).ToString("0") + "% to " + (100 * foodHigh).ToString("0") + "%");
            bool ok = OwnList("score", byScore, r => r.Score);
            ok &= OwnList("(fair price - cost) x weight", byMoney, r => r.Money);

            // part B's recipes: the best money the bot can cook, one per cuisine, different mains
            picks = new List<Recipe>();
            foreach (Recipe r in botBest.Values.OrderByDescending(x => x.Money).ThenBy(x => x.Draft.Key(), StringComparer.Ordinal))
                if (all ? picks.All(p => p.Draft.Cuisine != r.Draft.Cuisine) : picks.Count < 3 && picks.All(p => p.Draft.Cuisine != r.Draft.Cuisine && p.Draft.Main != r.Draft.Main)) picks.Add(r);
            return ok;
        }

        private static bool OwnList(string what, List<Recipe> all, Func<Recipe, double> value)
        {
            List<Recipe> sorted = all.OrderByDescending(value).ThenBy(r => r.Draft.Key(), StringComparer.Ordinal).ToList();
            Console.WriteLine("10 best by " + what + " (" + sorted.Count(r => value(r) == value(sorted[0])) + " share the top value):");
            for (int i = 0; i < 10; i++) Console.WriteLine("  " + sorted[i]);
            // the 200 best; the recipes tied at the last value share the places left, so the order of ties does not matter
            double cut = value(sorted[199]);
            int above = sorted.Count(r => value(r) > cut), tied = sorted.Count(r => value(r) == cut);
            Dictionary<string, double> mains = new Dictionary<string, double>(), extras = new Dictionary<string, double>();
            foreach (Recipe r in sorted.Take(above + tied))
            {
                double w = (value(r) > cut ? 1.0 : (200.0 - above) / tied) / 200.0, v;
                mains.TryGetValue(r.Draft.Main, out v); mains[r.Draft.Main] = v + w;
                foreach (string e in r.Draft.Extras) { extras.TryGetValue(e, out v); extras[e] = v + w; }
            }
            bool ok = true;
            foreach (KeyValuePair<string, Dictionary<string, double>> part in new Dictionary<string, Dictionary<string, double>> { { "main", mains }, { "extra", extras } })
            {
                Console.WriteLine("  " + part.Key + "s in the 200 best: " + string.Join(", ", part.Value.OrderByDescending(k => k.Value).Select(k => k.Key + " " + (100 * k.Value).ToString("0") + "%")));
                foreach (KeyValuePair<string, double> k in part.Value.Where(k => k.Value > 0.5))
                {
                    ok = false;
                    Console.WriteLine("FAIL: " + part.Key + " " + k.Key + " is in " + (100 * k.Value).ToString("0") + "% of the 200 best by " + what);
                }
            }
            return ok;
        }

        // ---------- part B ----------

        /// <summary>The arm's morning with its own dish: test-cook, add, take the dropped main off. The bot gets the money for it.</summary>
        private static void AddOwn(Simulation sim)
        {
            if (OwnRecipe == null || !sim.AtRestaurant || sim.OwnDishes.Count > 0) return;
            uint salt = 1;
            while (OwnDishCatalog.Secret(salt, OwnRecipe) != Balance.OwnDish.SecretSpread) salt++;
            sim.State.OwnDishes.Salt = salt;
            sim.State.Wallet.Cash += Balance.OwnDish.TestPrice + Balance.OwnDish.AddPrice;
            sim.SetOnMenu(OwnDrop, false);
            OwnDish d = sim.TestCook(OwnRecipe) ? sim.AddOwnDish(OwnRecipe, "Bot special") : null;
            if (d == null) throw new Exception("own dish refused: " + (sim.TestCookBlockReason(OwnRecipe) ?? sim.AddOwnDishBlockReason(OwnRecipe, "Bot special")));
            sim.SetOnMenu(d.Id, true);
            if (sim.State.MenuMix.Off.Contains(d.Id) || !sim.State.MenuMix.Off.Contains(OwnDrop)) throw new Exception("own dish not on the menu in place of " + OwnDrop);
        }

        /// <summary>One process: the seeds from <paramref name="first"/> in steps of <see cref="OwnWorkers"/>; every arm of OWNARMS ("recipe key;dropped main") on each.</summary>
        private static int OwnDishWorker(uint first, int seeds)
        {
            string[] arms = Environment.GetEnvironmentVariable("OWNARMS").Split('#');
            for (uint seed = first; seed <= seeds; seed += OwnWorkers)
            {
                Menu = "american";
                OwnRecipe = null; OwnDrop = null;
                SaveState morning = PrepareMorning(seed * 7919 + 3);
                for (int a = 0; a < arms.Length; a++)
                {
                    string[] arm = arms[a].Split(';');   // "cuisine", or "cuisine|base|main|extras|style;dropped"
                    string[] k = arm[0].Split('|');
                    Menu = k[0];
                    WalkIn = Menu == "japanese" || Menu == "vietnamese" || Menu == "cafe";   // the stock pot's bones, or (menu pack 9) the café's eggs, cream and cream cheese, fill the cooler; without it the bot cannot stock a new dish
                    OwnDrop = arm.Length > 1 ? arm[1] : null;
                    OwnRecipe = OwnDrop == null ? null : new OwnDishDraft { Cuisine = k[0], Base = k[1], Main = k[2], Extras = k[3].Split(',').Where(x => x.Length > 0).ToList(), Style = k[4] };
                    OwnArmSold = new Dictionary<string, int>();
                    Cell cell = new Cell();
                    PlayArm(morning, OwnStreet, 9, 21, cell);
                    // the weakest main is picked from what was on the menu: the cuisine's own mains
                    string mains = string.Join(",", Catalog.BuiltInItems.Where(i => i.Cuisine == k[0] && i.Kind == "main").Select(i => { int n; return OwnArmSold.TryGetValue(i.Id, out n) && n > 0 ? i.Id + ":" + n : null; }).Where(x => x != null));
                    int own; OwnArmSold.TryGetValue(OwnDish.IdPrefix + 1, out own);
                    Console.WriteLine("ARM " + seed + " " + a + " " + ((cell.Profit + cell.Capex) / PlayDays).ToString("R", CultureInfo.InvariantCulture) + " " + own + " " + cell.Bankrupt + " " + mains);
                }
            }
            return 0;
        }

        private sealed class ArmResult
        {
            public double Profit;
            public int Own, Bankrupt;
            public Dictionary<string, int> Mains = new Dictionary<string, int>();
        }

        /// <summary>Plays every arm on seeds 1..seeds in parallel processes. [arm][seed - 1].</summary>
        private static ArmResult[][] OwnRun(List<string> arms, int seeds)
        {
            ArmResult[][] res = arms.Select(a => new ArmResult[seeds]).ToArray();
            string exe = Environment.ProcessPath, dll = System.Reflection.Assembly.GetExecutingAssembly().Location;
            List<Process> procs = new List<Process>();
            for (int w = 1; w <= Math.Min(OwnWorkers, seeds); w++)
            {
                ProcessStartInfo info = new ProcessStartInfo(exe) { RedirectStandardOutput = true };
                if (System.IO.Path.GetFileNameWithoutExtension(exe) == "dotnet") info.ArgumentList.Add(dll);
                foreach (string s in new[] { "owndish-worker", w.ToString(), seeds.ToString() }) info.ArgumentList.Add(s);
                info.Environment["OWNARMS"] = string.Join("#", arms);
                info.Environment["CITYLAYOUT"] = "tidy";
                info.Environment["DOTNET_TieredCompilation"] = "0";   // short runs: compiling once is quicker
                info.Environment["FOCUS"] = "1";
                procs.Add(Process.Start(info));
            }
            foreach (System.Threading.Tasks.Task<string> t in procs.Select(p => p.StandardOutput.ReadToEndAsync()).ToList())
                foreach (string line in t.Result.Split('\n').Where(l => l.StartsWith("ARM ")))
                {
                    string[] f = line.Trim().Split(' ');
                    ArmResult r = new ArmResult { Profit = double.Parse(f[3], CultureInfo.InvariantCulture), Own = int.Parse(f[4]), Bankrupt = int.Parse(f[5]) };
                    foreach (string m in (f.Length > 6 ? f[6] : "").Split(',').Where(x => x.Length > 0)) r.Mains[m.Split(':')[0]] = int.Parse(m.Split(':')[1]);
                    res[int.Parse(f[2])][int.Parse(f[1]) - 1] = r;
                }
            foreach (Process p in procs) { p.WaitForExit(); if (p.ExitCode != 0) throw new Exception("a worker failed"); }
            return res;
        }

        private static bool OwnBot(List<Recipe> picks, int seeds)
        {
            List<string> menus = picks.Select(p => p.Draft.Cuisine).ToList();
            ArmResult[][] pilot = OwnRun(menus, OwnPilot);
            List<string> arms = new List<string>(menus), drops = new List<string>();
            for (int i = 0; i < picks.Count; i++)
            {
                // fewest sold over the pilot seeds, among the mains that sold at all (= on the menu)
                string weak = pilot[i].SelectMany(r => r.Mains).GroupBy(m => m.Key).OrderBy(g => g.Sum(m => m.Value)).First().Key;
                drops.Add(weak);
                arms.Add(picks[i].Draft.Key() + ";" + weak);
            }
            ArmResult[][] res = OwnRun(arms, seeds);
            Console.WriteLine("=== Own dish, part B: city bot, " + OwnStreet + " 9-21, " + PlayDays + " days, " + seeds + " seeds; profit/day without the one-time buys ===");
            bool ok = true;
            for (int i = 0; i < picks.Count; i++)
            {
                ArmResult[] without = res[i], with = res[picks.Count + i];
                double[] diff = Enumerable.Range(0, seeds).Select(s => with[s].Profit - without[s].Profit).ToArray();
                double basis = without.Average(r => r.Profit), mean = diff.Average();
                double sd = Math.Sqrt(diff.Sum(x => (x - mean) * (x - mean)) / Math.Max(1, seeds - 1)), se = sd / Math.Sqrt(seeds);
                double percent = 100 * mean / basis;
                double own = with.Average(r => r.Own), dropped = without.Average(r => { int n; return r.Mains.TryGetValue(drops[i], out n) ? n : 0; });
                Console.WriteLine(picks[i].ToString());
                Console.WriteLine("  replaces " + drops[i] + ": profit/day " + basis.ToString("0.0") + " -> " + with.Average(r => r.Profit).ToString("0.0") + " = " + percent.ToString("+0.0;-0.0") + "% +- " + (100 * se / basis).ToString("0.0")
                    + " (one standard error; one seed spreads " + (100 * sd / basis).ToString("0.0") + "%); own dish sold " + own.ToString("0") + " in " + PlayDays + " days (" + (own / PlayDays).ToString("0.0") + "/day, fewest " + with.Min(r => r.Own) + "), " + drops[i] + " sold " + dropped.ToString("0") + " without it; bankrupt " + without.Sum(r => r.Bankrupt) + "+" + with.Sum(r => r.Bankrupt));
                if (with.Min(r => r.Own) == 0) { ok = false; Console.WriteLine("FAIL: the own dish was not sold on some seed"); }
                if (percent > OwnLimit) { ok = false; Console.WriteLine("FAIL: more than " + OwnLimit + "% above the menu without it"); }
            }
            return ok;
        }
    }
}
