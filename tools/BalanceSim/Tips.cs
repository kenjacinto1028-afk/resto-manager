using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json;

namespace BalanceSim
{
    /// <summary>
    /// Tips all day: every morning of a 60-day game is copied and the same day played without and with tips (and the smaller street that
    /// pays for them). Same players as the mastery run: two at the stand, two that move to a restaurant.
    /// Profit = sales and tips minus food, wages and rent. Run: dotnet run -c Release --project tools/BalanceSim -- tips [seeds]
    /// </summary>
    internal static partial class Program
    {
        private const int TipsCopies = 2;
        private static bool _tipsPaired;
        private static readonly List<double[]> _tipDays = new List<double[]>();   // place (0 stand, 1 restaurant), then profit, sales, tips, served, rating: without, with

        private static void TipsDay(Simulation from)
        {
            SaveState save = new SaveState();
            from.State.Save(save);
            string json = JsonConvert.SerializeObject(save);
            double[] row = new double[11];
            row[0] = from.AtRestaurant ? 1 : 0;
            _tipsPaired = false;
            for (int copy = 0; copy < TipsCopies; copy++)
                for (int on = 0; on < 2; on++)
                {
                    ModeRules.ChecksWithoutTips = on == 0;
                    Simulation sim = Market(Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(json)));
                    for (int i = 0; i < copy; i++) sim.State.Rng.NextUInt();   // other dice in every copy
                    RunDay(sim);
                    DayReport r = sim.LastReport;
                    double[] v = { r.Sales + r.Tips + r.ExtraIncome - r.StockUsedAtCost - r.Wages - r.Rent, r.Sales, r.Tips, r.Served, r.AverageRating };
                    for (int i = 0; i < 5; i++) row[1 + i + 5 * on] += v[i] / TipsCopies;
                }
            ModeRules.ChecksWithoutTips = false;
            _tipsPaired = true;
            _tipDays.Add(row);
        }

        private static int TipsWorker(int first, int step, int seeds)
        {
            _tipsPaired = true;
            for (int seed = first; seed <= seeds; seed += step)
                foreach (string arm in MasteryArms)
                {
                    _tipDays.Clear();
                    uint s = (uint)seed * 7919 + 3;
                    if (arm == "stand" || arm == "deals") Play(arm == "stand" ? Style.Normal : Style.Deals, s, MasteryDays, new Stats());
                    else
                    {
                        Menu = "american";
                        SaveState morning = PrepareMorning(s);
                        _tipDays.Clear();
                        Menu = arm;
                        PlayDays = MasteryDays - PreDays - 1;
                        PlayArm(morning, "station", 9, 21, new Cell());
                        _tipDays.RemoveAll(r => r[0] == 0);
                    }
                    foreach (double[] r in _tipDays) Console.WriteLine("TIPS " + arm + " " + string.Join(" ", r.Select(v => v.ToString("R", CultureInfo.InvariantCulture))));
                }
            return 0;
        }

        private static int TipsMain(int seeds)
        {
            string exe = Environment.ProcessPath, dll = System.Reflection.Assembly.GetExecutingAssembly().Location;
            int workers = Math.Min(Environment.ProcessorCount, seeds);
            List<Process> procs = new List<Process>();
            for (int w = 1; w <= workers; w++)
            {
                ProcessStartInfo info = new ProcessStartInfo(exe) { RedirectStandardOutput = true };
                if (System.IO.Path.GetFileNameWithoutExtension(exe) == "dotnet") info.ArgumentList.Add(dll);
                foreach (string a in new[] { "tips-worker", w.ToString(), workers.ToString(), seeds.ToString() }) info.ArgumentList.Add(a);
                info.Environment["CITYLAYOUT"] = "tidy";
                info.Environment["FOCUS"] = "1";
                procs.Add(Process.Start(info));
            }
            List<string[]> rows = procs.Select(p => p.StandardOutput.ReadToEndAsync()).ToList().SelectMany(t => t.Result.Split('\n')).Where(l => l.StartsWith("TIPS ")).Select(l => l.Trim().Split(' ')).ToList();
            foreach (Process p in procs) { p.WaitForExit(); if (p.ExitCode != 0) throw new Exception("a worker failed"); }
            Console.WriteLine("=== Tips all day: " + seeds + " seeds, every day played " + TipsCopies + " times without and with, from the same morning; per day ===");
            foreach (string arm in MasteryArms)
            {
                List<double[]> days = rows.Where(r => r[1] == arm).Select(r => r.Skip(3).Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray()).ToList();
                Func<int, double> mean = i => days.Average(d => d[i]);
                double diff = mean(5) - mean(0), sd = Math.Sqrt(days.Average(d => Math.Pow(d[5] - d[0] - diff, 2)) / days.Count);
                Console.WriteLine(arm.PadRight(9) + " " + days.Count + " days: profit " + F(mean(0)) + " -> " + F(mean(5)) + " (" + (100 * diff / mean(0)).ToString("+0.0;-0.0") + "%, give or take " + (100 * sd / mean(0)).ToString("0.0")
                    + "); sales " + F(mean(1)) + " -> " + F(mean(6)) + ", tips " + F(mean(7)) + ", served " + F(mean(3)) + " -> " + F(mean(8)) + ", stars " + F(mean(4)) + " -> " + F(mean(9)));
            }
            return 0;
        }
    }
}
