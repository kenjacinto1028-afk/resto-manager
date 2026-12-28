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
    /// Step 11.1: rush hour. Every morning of a game is copied and the same day played three times: nobody presses Jump in, a player who
    /// always gets "good" and one who is always perfect; at the stand (the normal bot) and in a rented restaurant (two shifts, stock given).
    /// The player takes about a second per game, like a person. Run: dotnet run -c Release --project tools/BalanceSim -- rush [games days]
    /// (the games run side by side as child processes).
    /// </summary>
    internal static partial class Program
    {
        private static bool _rushPaired;                              // copy each morning
        private static readonly double[,] _rush = new double[3, 6];   // arm x (income, served, tips, rushes, games, days)

        /// <summary>One look at the screen: press Jump in, play the game after a human's reaction time, close the card.</summary>
        private static void RushHands(Simulation sim, bool perfect, int arm)
        {
            if (sim.JumpInResultNow != null) { _rush[arm, 3]++; _rush[arm, 4] += sim.JumpInResultNow.Games; sim.CloseJumpInResult(); }
            if (sim.JumpInOffered) sim.StartJumpIn();
            JumpInGame g = sim.JumpInGameNow;
            if (g == null) return;
            double off = perfect ? 0 : g.Kind == JumpInKind.Cook ? 0.15 : 0.09;
            double aim = g.Target + (g.Target + off > 1 ? -off : off);
            if (g.Kind == JumpInKind.Cook) { if (g.Elapsed >= 0.8) sim.JumpInAct(JumpInKind.Cook, aim); }
            else if (g.Kind == JumpInKind.Pour)
            {
                if (!g.Holding) { if (g.Elapsed >= 0.4) sim.JumpInAct(JumpInKind.Pour, -1); }
                else if (g.Fill >= aim - 0.03) sim.JumpInAct(JumpInKind.Pour, aim);
            }
            else if (g.Elapsed >= (perfect ? 0.8 : 1.5)) sim.JumpInAct(JumpInKind.Serve, g.Answer);
        }

        /// <summary>This morning, three times over.</summary>
        private static void RushDay(Simulation from)
        {
            SaveState save = new SaveState();
            from.State.Save(save);
            string json = JsonConvert.SerializeObject(save);
            for (int arm = 0; arm < 3; arm++)
            {
                Simulation sim = Market(Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(json)));
                for (int ticks = 0; sim.Phase == DayPhase.Open && ticks < 300000; ticks++)
                {
                    if (sim.PendingMoment != null) sim.ChooseMoment(0);
                    if (sim.CookOffNow != null) { while (sim.CookOffNow.Stage < 2) sim.ChooseCookOff(0); sim.CloseCookOff(); }
                    sim.Tick(0.1);
                    if (arm > 0) RushHands(sim, arm == 2, arm);
                }
                DayReport r = sim.LastReport;
                _rush[arm, 0] += r.Sales + r.Tips + r.ExtraIncome;
                _rush[arm, 1] += r.Served;
                _rush[arm, 2] += r.Tips;
                _rush[arm, 5]++;
            }
        }

        private static int RushWorker(string place, int seed, int days)
        {
            if (place == "stand")
            {
                _rushPaired = true;
                Play(Style.Normal, (uint)seed * 7919 + 3, days, new Stats());
            }
            else
            {
                Simulation sim = Market(Simulation.NewGame((uint)seed * 7919 + 3));
                sim.EndTutorial();
                sim.State.ChaptersCompleted = 3;
                sim.State.Wallet.Cash = 20000;
                RunDay(sim);
                if (!sim.RentRestaurant("office", false)) throw new Exception("rent refused");
                sim.StartNextDay();
                sim.State.Clock.WantedCloseMinute = 20 * 60;
                // two shifts, so nobody is worn out
                foreach (string station in new[] { Stations.Grill, Stations.Counter })
                    for (int shift = 0; shift < 2; shift++)
                    {
                        Employee e = new Employee { Id = "p" + station + shift, Name = "Pat " + station, Role = "Cook", Personality = "Calm", Cook = 3, Service = 3, Charm = 3, Quirk = "", Wage = 8 };
                        sim.State.Staff.People.Add(e);
                        for (int h = shift == 0 ? 8 : 14; h < (shift == 0 ? 14 : 20); h++) sim.State.Staff.Assign(station, h, e.Id, sim.HasFryer);
                    }
                sim.State.Staff.MarkTodayDirty();
                for (int d = 0; d < days; d++)
                {
                    sim.State.Stock.Receive(Catalog.HotDog, 80, 3, 40);
                    sim.State.Stock.Receive(Catalog.Soda, 80, 3, 10);
                    RushDay(sim);
                    RunDay(sim);
                    if (d < days - 1) { sim.ClearOrder(); sim.State.Wallet.Cash = Math.Max(sim.Cash, 5000); if (!sim.StartNextDay()) throw new Exception("no next day"); }
                }
            }
            for (int arm = 0; arm < 3; arm++)
                Console.WriteLine("RUSH " + string.Join(" ", Enumerable.Range(0, 6).Select(i => _rush[arm, i].ToString("R", CultureInfo.InvariantCulture))));
            return 0;
        }

        private static int RushMain(int seeds, int days)
        {
            string self = Environment.ProcessPath, dll = System.Reflection.Assembly.GetExecutingAssembly().Location;
            bool host = System.IO.Path.GetFileNameWithoutExtension(self) == "dotnet";
            Console.WriteLine("Rush hour, " + seeds + " games of " + days + " days, every day played three times from the same morning; per day:");
            foreach (string place in new[] { "stand", "restaurant" })
            {
                double[,] sum = new double[3, 6];
                for (int first = 1; first <= seeds; first += Environment.ProcessorCount)
                {
                    List<Process> runs = new List<Process>();
                    for (int seed = first; seed < first + Environment.ProcessorCount && seed <= seeds; seed++)
                        runs.Add(Process.Start(new ProcessStartInfo(self, (host ? "\"" + dll + "\" " : "") + "rush-worker " + place + " " + seed + " " + days) { RedirectStandardOutput = true, UseShellExecute = false }));
                    foreach (Process p in runs)
                    {
                        string[] lines = p.StandardOutput.ReadToEnd().Split('\n').Where(l => l.StartsWith("RUSH ")).ToArray();
                        p.WaitForExit();
                        if (lines.Length != 3) throw new Exception("a rush run failed");
                        for (int arm = 0; arm < 3; arm++)
                        {
                            string[] v = lines[arm].Split(' ');
                            for (int i = 0; i < 6; i++) sum[arm, i] += double.Parse(v[i + 1], CultureInfo.InvariantCulture);
                        }
                    }
                }
                for (int arm = 0; arm < 3; arm++)
                {
                    double n = sum[arm, 5];
                    Console.WriteLine("  " + place.PadRight(10) + " " + new[] { "none", "good", "perfect" }[arm].PadRight(7) + " income " + F(sum[arm, 0] / n)
                        + (arm == 0 ? "          " : " (" + ((sum[arm, 0] / sum[0, 0] - 1) * 100).ToString("+0.0;-0.0") + "%)")
                        + ", served " + F(sum[arm, 1] / n) + ", tips " + F(sum[arm, 2] / n) + ", rushes " + (sum[arm, 3] / n).ToString("0.00") + ", games per rush " + F(sum[arm, 4] / Math.Max(1, sum[arm, 3])));
                }
            }
            return 0;
        }
    }
}
