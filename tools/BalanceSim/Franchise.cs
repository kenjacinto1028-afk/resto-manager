using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 5.5 balance numbers: 100 nights of 3 franchises on many seeds, without visits, through the real night function
    /// (<see cref="Simulation.FranchiseNight"/>). "bad" = a franchise under 2.8 on some night (a bad patch); "closed" = 21 such nights in a
    /// row; "3 good" = all three at 4.0 or better on one night. Fees are per franchise a night, while open.
    /// Run: dotnet run -c Release --project tools/BalanceSim -- franchise [seeds]
    /// </summary>
    internal static partial class Program
    {
        private static int FranchiseMain(int seeds)
        {
            const int Nights = 100;
            string[] standards = { "Relaxed", "Good", "Strict" }, prices = { "Low", "Normal", "High" };
            double[] bases = { 600, 1000, 1500 };
            Console.WriteLine("standard price | bad % | closed % | mean quality | fee/night at B=600 / 1000 / 1500 | 3 good %");
            for (int std = 0; std < 3; std++)
                for (int price = -1; price <= 1; price++)
                {
                    int bad = 0, closed = 0, good = 0, total = 0, nights = 0;
                    double quality = 0;
                    double[] fee = new double[3];
                    for (int b = 0; b < bases.Length; b++)
                        for (uint seed = 1; seed <= seeds; seed++)
                        {
                            List<Franchise> three = FranchiseState.Spots.Take(3).Select(s => new Franchise { Spot = s.Id, OpensDay = 1 }).ToList();
                            bool[] low = new bool[3];
                            bool allGood = false;
                            for (int day = 1; day <= Nights; day++)
                            {
                                bool all = true;
                                for (int i = 0; i < 3; i++)
                                {
                                    Franchise f = three[i];
                                    if (f.LowNights >= Balance.Franchise.CloseNights) { all = false; continue; }
                                    Simulation.FranchiseNight(f, price, std, bases[b], seed * 7919 + 3, day);
                                    fee[b] += f.LastFee / FranchiseState.SpotById(f.Spot).Factor;
                                    if (b == 0) { quality += f.Quality; nights++; }
                                    low[i] |= f.LowNights > 0;
                                    all &= f.Quality >= Balance.Franchise.GoodStars;
                                }
                                allGood |= all;
                            }
                            if (b != 0) continue;   // quality does not depend on B
                            total += 3;
                            bad += low.Count(x => x);
                            closed += three.Count(f => f.LowNights >= Balance.Franchise.CloseNights);
                            if (allGood) good++;
                        }
                    // the mean over the five spots' factors, so a fee is for an average spot
                    double factor = FranchiseState.Spots.Average(s => s.Factor);
                    Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0,-8} {1,-6} | {2,5:0.0} | {3,5:0.0} | {4:0.00} | ${5:0} / ${6:0} / ${7:0} | {8:0.0}",
                        standards[std], prices[price + 1], 100.0 * bad / total, 100.0 * closed / total, quality / nights,
                        fee[0] / nights * factor, fee[1] / nights * factor, fee[2] / nights * factor, 100.0 * good / seeds));
                }
            return 0;
        }
    }
}
