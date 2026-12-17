using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    internal static partial class Program
    {
        private static void CheckWaiters()
        {
            uint[] seeds = { 7, 42, 20261208 };
            for (int si = 0; si < seeds.Length; si++)
            {
                Simulation s = KResto(seeds[si]);
                string line = "BASE " + seeds[si] + ":";
                for (int d = 0; d < 3; d++)
                {
                    Restock(s);
                    RunDay(s, null);
                    line += " " + s.LastReport.Served + "/" + F(s.Cash) + "/" + s.LastReport.Passersby;
                    CNextDay(s);
                }
                Console.WriteLine(line);
            }
        }
    }
}
