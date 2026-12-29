using System;
using System.Collections.Generic;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    internal static partial class Program
    {
        private static NewsStory Story(DayReport r, string section)
        {
            for (int i = 0; i < r.News.Count; i++) if (r.News[i].Section == section) return r.News[i];
            return null;
        }

        private static void CheckCritic()
        {
            int criticDays = 0, doneDays = 0, multi = 0, nonRegular = 0, served = 0, patienceOk = 0, patienceBad = 0, reviewOk = 0;
            for (uint seed = 1200; seed < 1230; seed++)
            {
                Simulation sim = FreshSim(seed);
                HashSet<int> critics = new HashSet<int>();
                sim.Events.GuestSpawned += delegate (Guest g)
                {
                    if (!g.IsCritic) return;
                    critics.Add(g.Id);
                    if (g.Regular == null) nonRegular++;
                    if (g.PatienceLeft >= Balance.Guests.PatienceMin * 1.3 - 1e-9 && g.PatienceLeft <= Balance.Guests.PatienceMax * 1.3 + 1e-9) patienceOk++; else patienceBad++;
                };
                Guest seen = null;
                RunDay(sim, delegate (Simulation s) { for (int i = 0; i < s.Guests.Count; i++) if (s.Guests[i].IsCritic) seen = s.Guests[i]; });
                if (critics.Count > 1) multi++;
                if (critics.Count == 1) criticDays++;
                if (sim.Critic.State == CriticState.Done) doneDays++;
                if (seen != null && seen.Order != null) served++;
                NewsStory cc = Story(sim.LastReport, "Critic's corner");
                if (cc != null && (sim.Critic.State == CriticState.Done
                    ? cc.Headline == "Critic's corner: " + Newspaper.CriticHeadlines[sim.Critic.Rating] && cc.Text.Contains("Our verdict: " + sim.Critic.Rating)
                    : cc.Headline.Contains("Couldn't get a bite"))) reviewOk++;
            }
            Check("Day 1 has exactly one food critic, never a regular (30 seeds)", criticDays == 30 && multi == 0 && nonRegular == criticDays, criticDays + " days with a critic");
            Check("The critic waits 1.3x longer than others (patience x1.3)", patienceOk == 30 && patienceBad == 0, patienceOk + " ok");
            Check("The critic always stops: almost always served and rated", doneDays >= 26 && served >= 26, doneDays + " reviewed, " + served + " served");
            Check("The paper prints the right review for their stars, or 'Couldn't get a bite'", reviewOk == 30, reviewOk + " of 30");

            // day 2 has no critic
            Simulation d2 = FreshSim(1231);
            RunDay(d2, null);
            d2.ClearOrder();
            d2.StartNextDay();
            bool any = false;
            RunDay(d2, delegate (Simulation s) { for (int i = 0; i < s.Guests.Count; i++) if (s.Guests[i].IsCritic) any = true; });
            Check("No critic after day 1, and no critic story in the paper", !any && Story(d2.LastReport, "Critic's corner") == null && !d2.Critic.Active, "");

            // sold out: the critic could not get a bite
            Simulation none = FreshSim(1232);
            foreach (MenuItemDef d in Catalog.Items) none.State.Stock.Get(d.Id).Qty = 0;
            RunDay(none, null);
            NewsStory nb = Story(none.LastReport, "Critic's corner");
            Check("Sold out on day 1: 'Couldn't get a bite ... found the stand sold out'", nb != null && nb.Headline.Contains("Couldn't get a bite") && nb.Text.Contains("sold out"), nb == null ? "none" : nb.Text);

            // a critic who never reached the window
            Simulation lost = FreshSim(1233);
            lost.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            lost.Tick(0.1);
            NewsStory eb = Story(lost.LastReport, "Critic's corner");
            Check("A critic who never made it to the window: 'Couldn't get a bite ... never made it to the window'", eb != null && eb.Headline.Contains("Couldn't get a bite") && eb.Text.Contains("never made it to the window"), eb == null ? "none" : eb.Text);

            // the critic never goes to the rival
            int wentCritic = 0;
            for (uint seed = 1240; seed < 1250; seed++)
            {
                Simulation sim = RivalSim(seed);
                sim.State.Rival.Rating = 4.6;
                sim.State.Prices.Set(Catalog.HotDog, 6.0);
                RunDay(sim, delegate (Simulation s)
                {
                    for (int i = 0; i < s.Guests.Count; i++) if (s.Guests[i].IsCritic && (s.Guests[i].State == GuestState.ToRival || s.Guests[i].State == GuestState.AtRival)) wentCritic++;
                });
            }
            Check("The critic never crosses the road to the rival", wentCritic == 0, wentCritic.ToString());
        }

        private static void CheckNewspaper()
        {
            // day 1: forecast, grand opening, critic, first-sale milestone
            Simulation sim = FreshSim(1260);
            RunDay(sim, null);
            DayReport r = sim.LastReport;
            Check("Every paper has tomorrow's forecast from the event", Story(r, "Tomorrow") != null && Story(r, "Tomorrow").Headline == sim.NextEvent.Headline && Story(r, "Tomorrow").Text == sim.NextEvent.Text, "");
            NewsStory go = Story(r, "Grand opening");
            Check("Day 1 has the grand opening story with the number of guests", go != null && go.Text.Contains(r.Served + " guest"), go == null ? "none" : go.Text);
            Check("Day 1 has the critic's corner", Story(r, "Critic's corner") != null, "");
            NewsStory ms = Story(r, "Milestones");
            Check("Earning an achievement prints a milestone story ('First sale')", ms != null && ms.Headline.StartsWith("Corner stand hits ") && ms.Text.Contains("served its very first customer"), ms == null ? "none" : ms.Text);
            sim.ClearOrder();
            sim.StartNextDay();
            RunDay(sim, null);
            Check("Day 2: no grand opening, no critic", Story(sim.LastReport, "Grand opening") == null && Story(sim.LastReport, "Critic's corner") == null, "");

            // several achievements at once: plural headline, nice list
            Simulation many = FreshSim(1261);
            many.State.LifetimeServed = 99;
            many.Stats.Served = 1;
            many.State.Regulars.Greetings = 10;
            many.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            many.Tick(0.1);
            NewsStory mm = Story(many.LastReport, "Milestones");
            Check("Two or more milestones: plural headline, items joined with 'and'", mm != null && mm.Headline.StartsWith("Corner stand hits ") && mm.Headline.EndsWith(" milestones") && mm.Text.Contains(" and "), mm == null ? "none" : mm.Headline + " | " + mm.Text);

            // chapter story
            Simulation ch = FreshSim(1262);
            ch.State.Wallet.Cash = 700; ch.State.BestDayServed = 40;
            ch.State.Owned.Add(Catalog.UpFryer); ch.State.Owned.Add(Catalog.UpBurger); ch.State.Owned.Add(Catalog.UpLemonade);
            ch.Stats.FullCrewMinutes = 720;
            ch.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            ch.Tick(0.1);
            Check("Finishing a chapter prints a story", ch.LastReport.ChaptersDone.Count == 1 && Story(ch.LastReport, "Milestones") != null && Story(ch.LastReport, "Milestones").Headline.Contains("Street stand"), "");

            // rival: announcement on day 3, then daily stories
            Simulation flow = Simulation.NewGame(1263);
            flow.EndTutorial();
            bool noStory1 = true, noStory2 = true, announce = false, daily = false;
            for (int d = 1; d <= 6; d++)
            {
                RunDay(flow, null);
                NewsStory rs = Story(flow.LastReport, "Across the street");
                if (d == 1 && rs != null) noStory1 = false;
                if (d == 2 && rs != null) noStory2 = false;
                if (d == 3 && rs != null && rs.Headline == "New hot dog stand opens tomorrow" && rs.Text.Contains("Marco")) announce = true;
                if (d >= 4 && rs != null && (rs.Headline == "Locals still favour your stand" || rs.Headline.Contains("wins the lunch crowd"))) daily = true;
                flow.ClearOrder();
                flow.State.Wallet.Cash = Math.Max(flow.State.Wallet.Cash, 100);
                flow.StartNextDay();
            }
            Check("The rival is in the paper: announced at the end of day 3, then a story each day he is open", noStory1 && noStory2 && announce && daily, "");
            NewsStory last = null;
            Simulation rsim = RivalSim(1264);
            rsim.State.Rival.HasLast = false;
            rsim.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            rsim.Tick(0.1);
            last = Story(rsim.LastReport, "Across the street");
            Check("A rival story reports how many of your guests tried him", last != null && (last.Text.Contains("would-be guests tried them") || last.Text.Contains("Hardly anyone crossed the street")), last == null ? "none" : last.Text);
        }
    }
}
