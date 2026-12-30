using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 5.5 (franchising and Chapter 8). See docs/specs/5.5-franchising.md, sections 9 and 11.</summary>
    internal static partial class Program
    {
        private static void CheckFranchise55()
        {
            CheckFranchiseNeeds();
            CheckFranchiseSign();
            CheckFranchiseFormula();
            CheckFranchisePatch();
            CheckFranchiseClose();
            CheckFranchiseVisitAndBrand();
            CheckFranchiseNightOrder();
            CheckFranchiseSaves();
            CheckFranchiseChapter();
        }

        private static readonly string[] FrMenu = { Catalog.HotDog, Catalog.Soda, Catalog.Fries, Catalog.Burger };

        /// <summary>Two places (the park side where you are, the office street parked), everything a franchise needs, at midnight.</summary>
        private static Simulation FrSim(uint seed)
        {
            Simulation s = SiMove(seed);
            SiHistory(s);
            SiMidnight(s);
            s.State.ChaptersCompleted = 7;
            s.State.Sites.Add(new Site { Place = "office" });
            s.State.Owned.Add(Catalog.UpFryer);
            s.State.Owned.Add(Catalog.UpBurger);
            s.State.Inspector.Grade = "A";
            for (int i = 0; i < 14; i++) s.State.Progress.Rating14.Add(4.5);
            s.State.Franchise.Items.AddRange(FrMenu);
            s.State.Wallet.Cash = 100000;
            return s;
        }

        private static Franchise FrAdd(Simulation s, string spot, double quality = 3.8, int opens = 1)
        {
            Franchise f = new Franchise { Spot = spot, OpensDay = opens, Quality = quality };
            s.State.Franchise.Add(f);
            return f;
        }

        private static void FrNight(Simulation s)
        {
            s.Stats.FranchiseStories.Clear();
            s.FranchiseMidnight();
        }

        private static void CheckFranchiseNeeds()
        {
            Simulation s = FrSim(5501);
            Check("5.5: with two places, 4.5 stars, grade A, and a brand you may sign", s.FranchiseReason() == null && s.FranchiseNeeds().All(n => n.Ok), s.FranchiseReason());

            s.State.ChaptersCompleted = 6;
            Check("5.5: before Chapter 7 is done", s.FranchiseReason() == "Finish Chapter 7 first." && s.FranchisingLocked, s.FranchiseReason());
            s.State.ChaptersCompleted = 7;

            List<Site> parked = s.State.Sites.Parked.ToList();
            s.State.Sites.Parked.Clear();
            Check("5.5: one place is not enough (the stand does not count)", s.FranchiseReason() == "Needs 2 places of your own.", s.FranchiseReason());
            s.State.Sites.Parked.AddRange(parked);

            List<double> h = s.State.Progress.Rating14;
            h.RemoveAt(0);
            Check("5.5: 13 days of ratings are not enough", s.FranchiseReason() == "Needs 14 days of ratings (has 13).", s.FranchiseReason());
            h.Clear();
            for (int i = 0; i < 14; i++) h.Add(4.29);
            Check("5.5: 4.29 is not 4.3 and never reads so", s.FranchiseReason() == "Needs an average of 4.3 stars over the last 14 days (now 4.2).", s.FranchiseReason());
            for (int i = 0; i < 14; i++) h[i] = 4.3;
            Check("5.5: 4.30 over 14 days is enough", s.FranchiseReason() == null, s.FranchiseReason());

            Site p = s.State.Sites.Parked[0];
            p.Room.Inspector = new InspectorSave { Grade = "B" };
            string name = Catalog.PlaceName(p.Place);
            Check("5.5: a B at the parked place is named", s.FranchiseReason() == "Needs health grade A everywhere (" + name + " has a B).", s.FranchiseReason());
            p.Room.Inspector = null;
            p.Room.Clean = new CleanSave { Score = 10 };
            Check("5.5: a place never inspected counts as its cleanliness grade", s.FranchiseReason() == "Needs health grade A everywhere (" + name + " has a Fail).", s.FranchiseReason());
            p.Room.Clean = null;
            s.State.Inspector.Grade = "";
            s.State.Clean.Score = 95;
            Check("5.5: ...also where you are", s.FranchiseReason() == null, s.FranchiseReason());

            s.State.Franchise.Items.Clear();
            Check("5.5: a brand is needed", s.FranchiseReason() == "Set up your brand first.", s.FranchiseReason());
            s.State.Franchise.Items.AddRange(FrMenu);

            s.State.Wallet.Cash = 0;
            Check("5.5: signing needs no cash, the new owner pays", s.FranchiseReason() == null, s.FranchiseReason());
            s.State.Wallet.Cash = 100000;

            s.State.Day = 20;
            FrAdd(s, "airport", 3.8, 20 + 3 - 6);
            Check("5.5: one new franchise a week", s.FranchiseReason() == "One new franchise a week: again on day 21.", s.FranchiseReason());
            s.State.Day = 21;
            Check("5.5: ...then the next", s.FranchiseReason() == null, s.FranchiseReason());
            Check("5.5: not twice on one spot", s.SignFranchiseReason("airport") == Simulation.FranchiseTakenText, s.SignFranchiseReason("airport"));
            foreach (FranchiseSpot x in FranchiseState.Spots) if (s.State.Franchise.At(x.Id) == null) FrAdd(s, x.Id);
            Check("5.5: five is all", s.FranchiseReason() == "You have all 5 franchises.", s.FranchiseReason());
        }

        private static void CheckFranchiseSign()
        {
            Simulation s = FrSim(5502);
            s.State.Day = 20;
            double cash = s.Cash, profit = s.ProfitToday;
            Check("5.5: signing pays you $5,000 once, and it is not in the day's profit",
                s.SignFranchise("harbour") && Near(s.Cash, cash + 5000, 1e-9) && Near(s.ProfitToday, profit, 1e-9) && !s.SignFranchise("harbour"), F(s.ProfitToday - profit));
            Franchise f = s.State.Franchise.At("harbour");
            Check("5.5: it starts at 3.8 and opens 3 days after signing", f != null && Near(f.Quality, 3.8, 1e-9) && f.OpensDay == 23 && s.FranchisesOpen == 0, "");
            Check("5.5: no visit before it opens", s.VisitReason("harbour") == "It opens on day 23.", s.VisitReason("harbour"));
            s.State.Day = 22;
            cash = s.Cash;
            FrNight(s);
            Check("5.5: no fee before it opens", Near(s.Cash, cash, 1e-9) && f.LastSales == 0, "");
            s.State.Day = 23;
            double before = s.State.Ledger.FranchiseFees;
            FrNight(s);
            Check("5.5: the first fee comes that night, into the till and the day's profit", f.LastFee > 0 && Near(s.Cash, cash + f.LastFee, 1e-9) && Near(s.State.Ledger.FranchiseFees - before, f.LastFee, 1e-9) && Near(f.Total, f.LastFee, 1e-9), F(f.LastFee));
            Check("5.5: ...with an opening story", s.Stats.FranchiseStories.Count == 1 && s.Stats.FranchiseStories[0].Section == "Around town", "");
            FrAdd(s, "airport");
            Check("5.5: the list keeps the spots' order", s.State.Franchise.List[0].Spot == "airport" && s.State.Franchise.List[1].Spot == "harbour", "");
        }

        private static void CheckFranchiseFormula()
        {
            const uint seed = 77;
            const int day = 6;   // a Saturday (the factor below uses the game's own calendar)
            Franchise f = new Franchise { Spot = "airport", OpensDay = 1, Quality = 3.0 };
            Simulation.FranchiseNight(f, FranchiseState.PriceHigh, FranchiseState.Strict, 1000, seed, day);
            uint h = 2166136261u;
            Rng rng;
            unchecked
            {
                foreach (char c in "airport") h = (h ^ c) * 16777619u;
                rng = new Rng(seed ^ h ^ ((uint)day * 0x9E3779B1u) ^ 0x7A4C1D55u);
            }
            double step = rng.Range(-Balance.Franchise.Step, Balance.Franchise.Step), swing = rng.Range(0.9, 1.1);
            double q = 3.0 + (4.4 - 0.1 - 3.0) * 0.10 + step;
            double sales = Math.Round(1000 * 1.3 * 0.88 * 1.05 * (0.6 + 0.1 * q) * (Demand.IsWeekend(day) ? 1.2 : 1.0) * swing, 2);
            Check("5.5: the night by hand: quality, then sales, 6% fee", Near(f.Quality, q, 1e-9) && Near(f.LastSales, sales, 0.011) && Near(f.LastFee, Math.Round(sales * 0.06, 2), 0.011), F(f.LastSales) + " " + F(sales));
            Franchise g = new Franchise { Spot = "airport", OpensDay = 1, Quality = 3.0 };
            Simulation.FranchiseNight(g, FranchiseState.PriceHigh, FranchiseState.Strict, 1000, seed, day);
            Franchise other = new Franchise { Spot = "mall", OpensDay = 1, Quality = 3.0 };
            Simulation.FranchiseNight(other, FranchiseState.PriceHigh, FranchiseState.Strict, 1000, seed, day);
            Check("5.5: the same seed, day and spot give the same night; another spot has its own dice", g.Quality == f.Quality && g.LastSales == f.LastSales && other.Quality != f.Quality, "");
            for (int d = 0; d < 30; d++) Simulation.FranchiseNight(g, 0, 1, 1000, seed, day + d);
            Check("5.5: 14 qualities are kept and quality stays in 1 to 5", g.Qualities.Count == 14 && g.Qualities.All(v => v >= 1 && v <= 5), "");

            Simulation s = FrSim(5503);
            SiHistory(s, 3, 100);
            s.State.Sites.Parked[0].History.Clear();
            Check("5.5: B is at least $400", Near(s.FranchiseBase, 400, 1e-9), F(s.FranchiseBase));
            SiHistory(s, 3, 3000);
            Check("5.5: ...at most $1,500", Near(s.FranchiseBase, 1500, 1e-9), F(s.FranchiseBase));
            SiHistory(s, 3, 700);
            s.State.Sites.Parked[0].History.Add(new SiteDay { Sales = 1100, Factor = 1 });
            Check("5.5: ...and the mean of your places' own averages", Near(s.FranchiseBase, 900, 1e-9), F(s.FranchiseBase));
        }

        private static void CheckFranchisePatch()
        {
            Simulation s = FrSim(5504);
            s.State.Day = 30;
            s.State.RepHistory.Clear();
            for (int i = 0; i < 3; i++) s.State.RepHistory.Add(4.0);
            Franchise a = FrAdd(s, "airport", 1.5);
            FrAdd(s, "mall", 1.5);
            FrNight(s);
            FranchiseState f = s.State.Franchise;
            Check("5.5: a franchise under 2.8 starts a bad patch: -0.1 for 7 days, one story", f.PatchUntil == 37 && Near(s.State.Reputation, 3.9, 1e-9) && s.Stats.FranchiseStories.Count(n => n.Headline.StartsWith("Bad patch", StringComparison.Ordinal)) == 1, F(s.State.Reputation));
            s.State.Day = 31; a.Quality = 1.5;
            FrNight(s);
            Check("5.5: two bad franchises or a second bad night add nothing", f.PatchUntil == 37 && Near(s.State.Reputation, 3.9, 1e-9), f.PatchUntil + "");

            s.State.Sites.Parked[0].History.Clear();
            for (int i = 0; i < 3; i++) s.State.Sites.Parked[0].History.Add(new SiteDay { Sales = 400, Cost = 100, Hours = 24, Rating = 4, Factor = 1 });
            SiPerson(s, "pm", 10, false, "manager").SiteId = s.State.Sites.Parked[0].Place;
            SiPerson(s, "pc").SiteId = s.State.Sites.Parked[0].Place;
            SiteRow row = SiNight(s);
            List<double> kept = s.State.Sites.Parked[0].Room.RepHistory;
            Check("5.5: it hits a parked place too, without counting twice later", row.Open && Near(row.Rating, 3.9, 1e-9) && Near(kept[kept.Count - 1], 4.0, 1e-9), F(row.Rating));

            s.State.Day = 37;
            Check("5.5: day 7 of the patch still counts", Near(s.State.Reputation, 3.9, 1e-9), F(s.State.Reputation));
            s.State.Day = 38;
            Check("5.5: ...the 8th does not", Near(s.State.Reputation, 4.0, 1e-9), F(s.State.Reputation));
            s.State.Day = 37; a.Quality = 1.5;
            FrNight(s);
            Check("5.5: the last night may start the next one, with no gap", f.PatchUntil == 44, f.PatchUntil + "");
            s.State.Day = 45; a.Quality = 4.5; f.At("mall").Quality = 4.5;
            FrNight(s);
            Check("5.5: none while they are fine", f.PatchUntil == 44, f.PatchUntil + "");
        }

        private static void CheckFranchiseClose()
        {
            Simulation s = FrSim(5505);
            Franchise a = FrAdd(s, "airport", 1.0);
            double paid = s.Cash;
            for (int d = 0; d < 20; d++) { s.State.Day = 30 + d; a.Quality = 1.0; FrNight(s); }
            Check("5.5: 20 bad nights: still open", s.State.Franchise.At("airport") != null && a.LowNights == 20, a.LowNights + "");
            a.Quality = 3.5;
            s.State.Day = 50; FrNight(s);
            Check("5.5: a night at 2.8 or better resets the count", a.LowNights == 0, a.LowNights + "");
            for (int d = 0; d < 21; d++) { s.State.Day = 51 + d; a.Quality = 1.0; FrNight(s); }
            Check("5.5: 21 bad nights in a row close it, with a story and no refund", s.State.Franchise.At("airport") == null && s.Stats.FranchiseStories.Any(n => n.Headline.Contains("closes")) && s.Cash > paid && s.Cash < paid + 5000, "");
            Check("5.5: the spot can be sold again", s.SignFranchiseReason("airport") == null, s.SignFranchiseReason("airport"));
        }

        private static void CheckFranchiseVisitAndBrand()
        {
            Simulation s = FrSim(5506);
            s.State.Day = 30;
            Franchise a = FrAdd(s, "airport", 2.5);
            Check("5.5: the to-do list names a struggling franchise", s.SiteToDoLines().Contains("Airport is struggling (2.5 stars): visit it"), string.Join("|", s.SiteToDoLines()));
            double cash = s.Cash, other = s.State.Ledger.Other;
            uint dice = s.State.Rng.State;
            Check("5.5: a visit costs $150 and adds 0.6 at once, with three lines", s.VisitFranchise("airport") && Near(s.Cash, cash - 150, 1e-9) && Near(s.State.Ledger.Other, other + 150, 1e-9) && Near(a.Quality, 3.1, 1e-9) && a.VisitLines.Count == 3 && s.State.Rng.State == dice, F(a.Quality));
            s.State.Day = 32;
            Check("5.5: once every 3 days", s.VisitReason("airport") == "You were just there: again on day 33.", s.VisitReason("airport"));
            s.State.Day = 33;
            Check("5.5: ...then again", s.VisitReason("airport") == null, s.VisitReason("airport"));
            s.State.Wallet.Cash = 100;
            Check("5.5: a visit needs $150", s.VisitReason("airport") == "You need $150.", s.VisitReason("airport"));
            s.State.Wallet.Cash = 100000;

            Check("5.5: a brand is 4 to 10 dishes you have", s.SetBrandReason(FrMenu.Take(3).ToList()) == "Tick 4 to 10 dishes." && s.SetBrandReason(new List<string> { Catalog.HotDog, Catalog.Soda, Catalog.Fries, "nothing" }) != null
                && s.BrandDishes().Contains(Catalog.HotDog), "");
            double q = a.Quality;
            Check("5.5: a new price or standard alone costs nothing", s.SetBrand(FrMenu.Reverse().ToList(), 1, 2) && a.Quality == q && s.State.Franchise.Standard == 2 && s.State.Franchise.Price == 1, F(a.Quality));
            s.State.Owned.Add(Catalog.UpLemonade);
            List<string> menu = FrMenu.ToList();
            menu.Add(Catalog.Lemonade);
            Check("5.5: changing the menu costs every franchise 0.2", s.SetBrand(menu, 1, 2) && Near(a.Quality, q - 0.2, 1e-9), F(a.Quality));
        }

        private static void CheckFranchiseNightOrder()
        {
            Simulation s = FrSim(5507);
            s.State.Day = 30;
            FrAdd(s, "airport", 4.6); FrAdd(s, "mall", 4.6);
            FrNight(s);
            Check("5.5: two at 4 stars are not enough for the goal", !s.State.Progress.FranchiseGood, "");
            FrAdd(s, "harbour", 3.0);
            FrNight(s);
            Check("5.5: nor three with one under 4", !s.State.Progress.FranchiseGood, "");
            foreach (Franchise x in s.State.Franchise.List) x.Quality = 4.6;
            FrNight(s);
            Check("5.5: three or more, all at 4 on one night: the flag stays", s.State.Progress.FranchiseGood, "");

            Simulation plain = SiMove(5508), with = SiMove(5508);
            foreach (Simulation x in new[] { plain, with }) { x.State.ChaptersCompleted = 7; SiStock(x); }
            with.State.Franchise.Items.AddRange(FrMenu);
            FrAdd(with, "airport", 3.8, with.State.Day);
            SiRun(plain); SiRun(with);
            Check("5.5: franchises leave the other dice and guests alone", plain.State.Rng.State == with.State.Rng.State && plain.LastReport.Served == with.LastReport.Served, plain.LastReport.Served + " " + with.LastReport.Served);
            DayReport r = with.LastReport;
            Check("5.5: the report has the fees, the paper the story, the fees are profit", r.FranchiseLine == "Franchises (1): +" + Simulation.Dollars(r.FranchiseFees) + " fees" && r.FranchiseFees > 0 && r.News.Any(n => n.Headline.Contains("at the airport"))
                && Near(with.ProfitToday - plain.ProfitToday, r.FranchiseFees, 1e-6), r.FranchiseLine);
            Check("5.5: a day with ratings adds one rating day", with.State.Progress.Rating14.Count == 1 && Near(with.State.Progress.Rating14[0], r.AverageRating, 1e-9), with.State.Progress.Rating14.Count + "");
            Check("5.5: without a franchise there is no block, no line and no fee", !SiNow(plain).Contains("\"franchise\"") && plain.LastReport.FranchiseLine == "" && plain.LastReport.FranchiseFees == 0, "");
        }

        private static string FrBlock(string json)
        {
            Newtonsoft.Json.Linq.JToken t = Newtonsoft.Json.Linq.JObject.Parse(json).SelectToken("$..franchise");
            return t == null ? "" : t.ToString(Newtonsoft.Json.Formatting.None);
        }

        private static void CheckFranchiseSaves()
        {
            Simulation s = FrSim(5509);
            s.State.Day = 30;
            Franchise a = FrAdd(s, "mall", 3.3);
            s.State.Franchise.Price = -1; s.State.Franchise.Standard = 0; s.State.Franchise.PatchUntil = 33;
            s.State.Progress.FranchiseGood = true;
            s.VisitFranchise("mall");
            FrNight(s);
            string json = SiNow(s);
            Simulation t = SiLoad(json);
            Franchise b = t.State.Franchise.At("mall");
            Check("5.5: save and load keep brand, franchise, patch and ratings", b != null && b.Quality == a.Quality && b.Total == a.Total && b.LastSales == a.LastSales && b.LastVisit == 30 && b.Qualities.Count == 1
                && t.State.Franchise.Price == -1 && t.State.Franchise.Standard == 0 && t.State.Franchise.PatchUntil == 33 && t.State.Franchise.Items.SequenceEqual(FrMenu)
                && t.State.Progress.Rating14.SequenceEqual(s.State.Progress.Rating14) && t.State.Progress.FranchiseGood && FrBlock(SiNow(t)) == FrBlock(json), FrBlock(SiNow(t)) + " / " + FrBlock(json));

            SaveState save = new SaveState();
            s.State.Save(save);
            save.Franchise.Items = new List<string> { Catalog.HotDog, Catalog.HotDog, "nothing", null, Catalog.Soda, Catalog.Lemonade, Catalog.Fries };
            save.Franchise.Standard = "silly"; save.Franchise.Price = null; save.Franchise.PatchUntil = 100000;
            save.Franchise.List = new List<FranchiseSpotSave>
            {
                new FranchiseSpotSave { Spot = "moon" }, null,
                new FranchiseSpotSave { Spot = "mall", Quality = double.NaN, Total = -5, Qualities = null },
                new FranchiseSpotSave { Spot = "mall", Quality = 2 },
                new FranchiseSpotSave { Spot = "airport", Quality = 99 }
            };
            FranchiseState f = Simulation.FromSave(save).State.Franchise;
            Check("5.5: silly values are fixed on load", f.Items.Count == 0 && f.Standard == 1 && f.Price == 0 && f.PatchUntil == 37 && f.List.Count == 2
                && f.List[0].Spot == "airport" && f.List[0].Quality == 5 && f.At("mall").Quality == 3.8 && f.At("mall").Total == 0, f.Items.Count + " " + f.List.Count + " " + f.PatchUntil);
        }

        private static void CheckFranchiseChapter()
        {
            ChapterDef c = ProgressCatalog.Chapters[7];
            Check("5.5: Chapter 8 Brand: +$10,000, Household Name and its four goals", ProgressCatalog.Chapters.Length == 8 && c.Name == "Brand" && c.Cash == 10000 && c.RewardText == "+$10,000 and the Household Name title"
                && ProgressCatalog.TitleFor(8) == "Household Name" && ProgressCatalog.TitleFor(7) == "Talk of the Town" && string.Join(",", c.Goals.Select(g => g.Id)) == "franchise3,franchisegood,served25000,cash50000"
                && c.Goals[2].Target == 14000     // 5.6: 22,000 (first 25,000); whole-story check: 14,000
                && c.Goals[3].Target == 75000,   // 5.6: 100,000 (first 50,000); whole-story check: 75,000
                "");
            Check("5.5: Chapter 7 now also gives franchising", ProgressCatalog.Chapters[6].RewardText == "+$5,000 and franchising", "");
            Simulation s = FrSim(5510);
            s.State.Day = 30;
            FrAdd(s, "airport"); FrAdd(s, "mall"); Franchise h = FrAdd(s, "harbour", 3.8, 31);
            s.State.LifetimeServed = Balance.Franchise.GoalServed - 1;
            s.State.Wallet.Cash = Balance.Franchise.GoalCash - 1;
            GoalDef three = c.Goals[0];
            Check("5.5: a signed franchise is not open yet", three.Value(s) == 2, F(three.Value(s)));
            h.OpensDay = 30;
            s.State.Progress.Check(s);
            Check("5.5: Chapter 8 waits for every goal", s.State.ChaptersCompleted == 7 && s.State.Progress.GoalDone("franchise3") && !s.State.Progress.GoalDone("served25000") && !s.State.Progress.GoalDone("cash50000"), "");
            s.State.Progress.FranchiseGood = true;
            s.State.LifetimeServed = Balance.Franchise.GoalServed;
            s.State.World.Open.Add(World.PortSol);
            Check("Economy: a city you paid for counts for the $75,000", Near(c.Goals[3].Value(s), s.CashNotCountingLoans + 50000, 1e-9), F(c.Goals[3].Value(s)));
            s.State.World.Open.Clear();
            s.State.Wallet.Cash = Balance.Franchise.GoalCash;
            s.State.Progress.Check(s);
            Check("5.5: ...then pays $10,000", s.State.ChaptersCompleted == 8 && Near(s.Cash, Balance.Franchise.GoalCash + 10000, 1e-9), F(s.Cash));
        }
    }
}
