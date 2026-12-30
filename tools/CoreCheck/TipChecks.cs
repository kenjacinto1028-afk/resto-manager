using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for tips all day (Simulation.Tips.cs).</summary>
    internal static partial class Program
    {
        /// <summary>Every other group plays without tips (Main); this one switches them on and back off.</summary>
        private static void CheckTips()
        {
            bool was = ModeRules.ChecksWithoutTips;
            ModeRules.ChecksWithoutTips = false;
            try
            {
                Func<double, double, double> tip = Simulation.HappyTipFor;
                Check("tips: 3% of the bill at 5.0, 6% from 6.0 on, in steps of 5 cents, nothing below 5.0",
                    Near(tip(5, 20), 0.6, 1e-9) && Near(tip(5.5, 20), 0.9, 1e-9) && Near(tip(6, 20), 1.2, 1e-9) && Near(tip(9, 20), 1.2, 1e-9) && Near(tip(5, 7), 0.2, 1e-9) && tip(4.99, 20) == 0 && tip(1, 20) == 0, "");

                Simulation s = Simulation.NewGame(12001);
                s.EndTutorial();
                Restock(s);
                double sum = 0;
                List<Guest> tipped = new List<Guest>();
                s.Events.Tipped += (g, t) => { sum += t; tipped.Add(g); };
                SiRun(s);
                DayReport r = s.LastReport;
                Check("tips: happy guests tip on a normal day without a rush hour, each once, only with 5 stars",
                    tipped.Count > 0 && tipped.Distinct().Count() == tipped.Count && tipped.All(g => g.RatingGiven == 5) && tipped.Count < r.Served, tipped.Count + " of " + r.Served);
                Check("tips: in the report, the day's profit and Trends, but not in Sales or a rush line",
                    Near(r.Tips, sum, 1e-6) && Near(s.State.Trends.Days.Last().Sales, r.Sales + r.Tips, 1e-6) && r.RushLine == "", F(r.Tips) + " " + F(sum));
                Check("tips: the cash of the day adds up", Near(s.ProfitToday, r.Sales + r.Tips + r.ExtraIncome - r.Wages, 0.011), F(s.ProfitToday) + " " + F(r.Sales) + " " + F(r.Tips));

                // a free meal tips on the menu price; a dangerous mistake never
                foreach (bool mistake in new[] { false, true })
                {
                    Simulation f = JkStand(12002);
                    Guest g = new Guest { Id = 9001, Mistake = mistake, RawScore = 6, MenuBill = 10 };
                    double cash = f.Cash;
                    f.HappyTip(g);
                    Check("tips: " + (mistake ? "none after a dangerous mistake" : "on the menu price"), Near(f.Cash - cash, mistake ? 0 : 0.6, 1e-9), F(f.Cash - cash));
                }

                // the rush hour's line counts only what you earned in it
                Simulation j = JkRushing(12003);
                for (int i = 0; i < 1500 && j.JumpInRunning; i++) { if (j.Queue.Count < 2) JkLine(j, 2); JkPerfect(j); j.Tick(0.05); }
                double rush = j.JumpInResultNow.Tips;
                j.CloseJumpInResult();
                SiRun(j);
                Check("tips: with a rush hour both kinds count, and the rush line shows only its own",
                    rush > 0 && j.LastReport.Tips > rush && j.LastReport.RushLine == "Rush hour: grade A, " + Simulation.Dollars(rush) + " tips", j.LastReport.RushLine + " " + F(j.LastReport.Tips));

                // the stand's street pays for it; without tips and in challenges both are off
                foreach (Simulation w in new[] { JkStand(12004), KResto(12006) })
                {
                    double on = w.WalkerFactor();
                    ModeRules.ChecksWithoutTips = true;
                    double off = w.WalkerFactor();
                    ModeRules.ChecksWithoutTips = false;
                    Check("tips: " + (w.AtRestaurant ? "as many people as before pass a restaurant" : "6% fewer people pass the stand"), off > 0 && Near(on / off, w.AtRestaurant ? 1.0 : 0.94, 1e-9), F(on / off));
                }
                Simulation c = Simulation.NewChallenge(ChallengeCatalog.All[0], 12005);
                Guest cg = new Guest { Id = 9002, RawScore = 6, MenuBill = 10 };
                double before = c.Cash;
                c.HappyTip(cg);
                Check("tips: none in a challenge, so the medals stay fair", c.Mode.IsChallenge && c.Cash == before, "");
            }
            finally { ModeRules.ChecksWithoutTips = was; }
        }
    }
}
