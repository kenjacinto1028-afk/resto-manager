using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 11.2 balance of dish mastery (spec section 6): the same seeds with and without it; profit on day 60 at most 5% higher.
    /// Arms: the Normal and Deals players, 60 days at the stand; the city bot with an American and an Italian menu (24 days at the
    /// stand, then a restaurant on station square, 9-21, tidy kitchen, to day 60). With mastery the bot also makes its best selling
    /// Mastered food the signature. "Profit on day 60" is the average of days 51 to 60 (one day alone is mostly luck).
    /// Run: dotnet run -c Release --project tools/BalanceSim -- mastery [seeds]
    /// </summary>
    internal static partial class Program
    {
        private const int MasteryWorkers = 4, MasteryDays = 60, MasteryLastDays = 10;
        private const double MasteryLimit = 5.0;
        private static readonly string[] MasteryArms = { "stand", "deals", "american", "italian" };
        private static List<double> DayProfits;   // filled by Play and PlayArm while set

        /// <summary>At midnight: the best selling Mastered food becomes the signature (the skill's pick is PickSignature).</summary>
        private static void PickMasterySignature(Simulation sim)
        {
            if (!sim.MasteryOn || sim.OwnerHas(OwnerCatalog.Chef5)) return;
            string best = sim.SignatureChoices().OrderByDescending(id => { int n; sim.LastReport.SoldByItem.TryGetValue(id, out n); return n; }).FirstOrDefault();
            if (best != null) sim.SetSignature(best);
        }

        private static int MasteryWorker(bool on, int first, int seeds)
        {
            ModeRules.ChecksWithoutMastery = !on;
            for (int seed = first; seed <= seeds; seed += MasteryWorkers)
                foreach (string arm in MasteryArms)
                {
                    DayProfits = new List<double>();
                    MasteryMastered = 0;
                    uint s = (uint)seed * 7919 + 3;
                    if (arm == "stand" || arm == "deals") Play(arm == "stand" ? Style.Normal : Style.Deals, s, MasteryDays, new Stats());
                    else
                    {
                        Menu = "american";
                        SaveState morning = PrepareMorning(s);
                        Menu = arm;
                        PlayDays = MasteryDays - PreDays - 1;
                        DayProfits.Clear();
                        PlayArm(morning, "station", 9, 21, new Cell());
                        DayProfits.InsertRange(0, new double[PreDays]);   // so the last ten are days 51 to 60 here too
                    }
                    if (DayProfits.Count != MasteryDays) Console.WriteLine("note: " + arm + " seed " + seed + " ended on day " + DayProfits.Count);
                    Console.WriteLine("ARM " + (on ? 1 : 0) + " " + arm + " " + seed + " " + DayProfits.Skip(MasteryDays - MasteryLastDays).Sum().ToString("R", CultureInfo.InvariantCulture)
                        + " " + DayProfits.Sum().ToString("R", CultureInfo.InvariantCulture) + " " + MasteryMastered);
                }
            return 0;
        }

        private static int MasteryMastered;   // Mastered foods when the game ended

        private static int MasteryMain(int seeds)
        {
            Stopwatch watch = Stopwatch.StartNew();
            string exe = Environment.ProcessPath, dll = System.Reflection.Assembly.GetExecutingAssembly().Location;
            List<Process> procs = new List<Process>();
            foreach (int on in new[] { 0, 1 })
                for (int w = 1; w <= Math.Min(MasteryWorkers, seeds); w++)
                {
                    ProcessStartInfo info = new ProcessStartInfo(exe) { RedirectStandardOutput = true };
                    if (System.IO.Path.GetFileNameWithoutExtension(exe) == "dotnet") info.ArgumentList.Add(dll);
                    foreach (string a in new[] { "mastery-worker", on.ToString(), w.ToString(), seeds.ToString() }) info.ArgumentList.Add(a);
                    info.Environment["CITYLAYOUT"] = "tidy";
                    info.Environment["FOCUS"] = "1";
                    procs.Add(Process.Start(info));
                }
            List<string[]> rows = new List<string[]>();
            foreach (System.Threading.Tasks.Task<string> t in procs.Select(p => p.StandardOutput.ReadToEndAsync()).ToList())
                foreach (string line in t.Result.Split('\n'))
                    if (line.StartsWith("ARM ")) rows.Add(line.Trim().Split(' '));
                    else if (line.StartsWith("note:")) Console.WriteLine(line.Trim());
            foreach (Process p in procs) { p.WaitForExit(); if (p.ExitCode != 0) throw new Exception("a worker failed"); }

            Console.WriteLine("=== Dish mastery: " + seeds + " seeds, the same with and without ===");
            bool ok = true;
            Func<string[], int, double> num = (r, i) => double.Parse(r[i], CultureInfo.InvariantCulture);
            foreach (string arm in MasteryArms)
            {
                List<string[]> off = rows.Where(r => r[1] == "0" && r[2] == arm).ToList(), with = rows.Where(r => r[1] == "1" && r[2] == arm).ToList();
                if (off.Count != seeds || with.Count != seeds) throw new Exception("results missing for " + arm);
                double a = off.Average(r => num(r, 4)) / MasteryLastDays, b = with.Average(r => num(r, 4)) / MasteryLastDays;
                double ta = off.Average(r => num(r, 5)), tb = with.Average(r => num(r, 5));
                double more = 100 * (b / a - 1);
                ok &= more <= MasteryLimit;
                Console.WriteLine(arm.PadRight(9) + " profit a day, days 51-60: " + F(a) + " -> " + F(b) + " (" + (more >= 0 ? "+" : "") + more.ToString("0.0", CultureInfo.InvariantCulture) + "%)"
                    + "; days " + (arm == "stand" || arm == "deals" ? "1" : "25") + "-60 together: " + F(ta) + " -> " + F(tb) + " (" + (100 * (tb / ta - 1)).ToString("+0.0;-0.0", CultureInfo.InvariantCulture) + "%)"
                    + "; Mastered foods at the end " + with.Average(r => num(r, 6)).ToString("0.0", CultureInfo.InvariantCulture));
            }
            Console.WriteLine((ok ? "OK" : "FAIL") + ": at most " + MasteryLimit + "% more on day 60 (" + watch.Elapsed.TotalSeconds.ToString("0") + " s)");
            return ok ? 0 : 1;
        }
    }
}
