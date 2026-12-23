using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 5B.2 (living ingredient prices). See docs/specs/5b.2-ingredient-prices.md, sections 7 and 9.</summary>
    internal static partial class Program
    {
        private static void CheckMarket()
        {
            CheckMarketGroups();
            CheckMarketBeforeChapter2();
            CheckMarketStart();
            CheckMarketPrices();
            CheckMarketAverages();
            CheckMarketShocks();
            CheckMarketLocks();
            CheckMarketOrders();
            CheckMarketScreens();
            CheckMarketSaves();
        }

        // ------------------------------------------------------------------ helpers

        private static ProductDef MkP(string id) { return Catalog.Product(id); }

        /// <summary>Midnight of day 1 with Chapter 2 done and the market started (silently, every drift at 1).</summary>
        private static Simulation MkSim(uint seed)
        {
            Simulation s = CSim(seed);
            s.State.ChaptersCompleted = 0;
            RunDay(s, null);
            s.State.ChaptersCompleted = 2;
            s.State.Wallet.Cash = 6000;
            s.MarketMidnight();
            return s;
        }

        /// <summary>Set tonight's percent of a group.</summary>
        private static void MkSet(Simulation s, string group, int percent)
        {
            List<int> h = s.State.Market.Of(group).History;
            if (h.Count == 0) h.Add(percent); else h[h.Count - 1] = percent;
        }

        private static double MkCents(double v) { return Math.Round(v, 2, MidpointRounding.AwayFromZero); }

        // ------------------------------------------------------------------ groups

        private static void CheckMarketGroups()
        {
            string missing = string.Join(",", Catalog.Products.Where(p => !MarketCatalog.IsListed(p.ItemId) || MarketCatalog.Group(MarketCatalog.GroupOf(p.ItemId)) == null).Select(p => p.ItemId).Distinct());
            Check("5B.2: every product has a market group", missing.Length == 0, missing);
            Check("5B.2: ...by common sense", MarketCatalog.GroupOf(Catalog.Burger) == "meat" && MarketCatalog.GroupOf("shrimp") == "fish" && MarketCatalog.GroupOf("berry_tea") == "veg"
                && MarketCatalog.GroupOf("mint_tea") == "coffee" && MarketCatalog.GroupOf("coconut_milk") == "steady" && MarketCatalog.GroupOf("something new") == "steady", "");
            Check("5B.2: eight groups and eleven shocks, each shock on a group that moves", MarketCatalog.Groups.Length == 8 && MarketCatalog.Shocks.Length == 11
                && MarketCatalog.Shocks.All(x => x.Group != "steady" && MarketCatalog.Group(x.Group) != null && x.MinNights <= x.MaxNights), "");
        }

        // ------------------------------------------------------------------ before Chapter 2

        private static string MkTwentyDays(bool frozen, out bool quiet)
        {
            Simulation s = Simulation.NewGame(5981);
            s.EndTutorial();
            s.State.Market.Frozen = frozen;
            StringBuilder log = new StringBuilder();
            quiet = true;
            for (int d = 0; d < 20; d++)
            {
                if (s.PendingMoment != null) s.ChooseMoment(0);
                Restock(s);
                SiRun(s);
                quiet = quiet && s.State.ChaptersCompleted < 2 && !s.State.Market.Started && s.MarketFactor(MkP("bulk_hotdog")) == 1.0
                    && s.PackPriceNow(MkP("bulk_hotdog")) == 30.0 && s.LastReport.MarketLine == "" && s.LastReport.News.All(n => n.Section != "Market");
                log.Append(F(s.Cash)).Append('/').Append(s.LastReport.Served).Append('/').Append(s.State.Rng.State).Append(' ').Append(SiNow(s)).Append('\n');
                if (s.Phase != DayPhase.Midnight) break;
                s.AddPacks("bulk_hotdog", 1);
                if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); }
            }
            return log.ToString();
        }

        private static void CheckMarketBeforeChapter2()
        {
            bool a, b;
            string free = MkTwentyDays(false, out a), frozen = MkTwentyDays(true, out b);
            Check("5B.2: before Chapter 2 nothing is rolled or changed", a && !free.Contains("\"market\""), "");
            Check("5B.2: ...a 20-day game is identical with and without the market", free == frozen && b, "");
            Simulation s = Simulation.NewGame(5982);
            RunDay(s, null);
            Check("5B.2: ...and no price can be locked", s.LockBlockReason("veg") == Simulation.MarketNotOpenText && !s.LockPrice("veg") && s.State.Market.Locks.Count == 0, s.LockBlockReason("veg"));
        }

        // ------------------------------------------------------------------ the start

        private static void CheckMarketStart()
        {
            Simulation s = CSim(5983);
            s.State.ChaptersCompleted = 0;
            RunDay(s, null);
            s.State.ChaptersCompleted = 2;
            s.State.Progress.ChaptersToday.Add("Chapter 2");
            List<string> notices = new List<string>();
            s.Events.Notice += t => notices.Add(t);
            uint rng = s.State.Rng.State;
            s.MarketMidnight();
            bool flat = s.State.Market.Started && s.State.Market.Shock == null && s.State.Market.Groups.Count == 7
                && s.State.Market.Groups.Values.All(g => g.Drift == 1.0 && g.History.Count == 1);
            Check("5B.2: the night Chapter 2 is done the drifts start at 1, with no shock", flat && s.State.Rng.State == rng, "");
            Check("5B.2: ...seasons already count", (s.MarketPercent("veg") == 92) == (s.DeliverySeason == Season.Summer) && s.MarketPercent("grain") == (s.DeliverySeason == Season.Spring ? 102 : 100), s.MarketPercent("veg") + " " + s.DeliverySeason);
            Check("5B.2: ...the paper and a notice say so", s.MarketStories.Count == 1 && s.MarketStories[0].Section == "Market" && s.MarketStories[0].Headline == "Market prices now move"
                && s.MarketStories[0].Text == "From tonight your suppliers' prices go up and down with the weather and the season. See Stock, Market."
                && notices.Count(n => n.Contains("Market prices now move")) == 1, "");

            Simulation old = CSim(5984);
            old.State.ChaptersCompleted = 2;
            List<string> silent = new List<string>();
            old.Events.Notice += t => silent.Add(t);
            RunDay(old, null);
            Check("5B.2: a game that already had Chapter 2 starts silently at its first midnight, before the paper and the order", old.State.Market.Started && old.LastReport.News.All(n => n.Section != "Market")
                && !silent.Any(n => n.Contains("Market prices")) && old.LastReport.MarketLine == "", "");

            Simulation over = CSim(5985);
            over.State.ChaptersCompleted = 2;
            over.MarketMidnight(true);
            Check("5B.2: nothing happens when the game is over", !over.State.Market.Started && over.MarketStories.Count == 0, "");

            bool seasons = true;
            string seen = "";
            for (int k = 0; k < 4; k++)
            {
                // the last day of the season before: its night already prices the new season's delivery
                Simulation t = CSim(5986);
                t.State.ChaptersCompleted = 2;
                t.State.Day = Calendar.DaysPerYear + k * Calendar.DaysPerSeason;
                if (t.State.Day % Calendar.DaysPerSeason != 0) seasons = false;
                t.MarketMidnight();
                Season se = t.DeliverySeason;
                foreach (MarketGoodDef d in MarketCatalog.Groups)
                    if (d.Id != "steady" && t.MarketPercent(d.Id) != (int)Math.Round(d.Season[(int)se] * 100.0)) { seasons = false; seen += d.Id + " " + se + " " + t.MarketPercent(d.Id) + "; "; }
            }
            Check("5B.2: each season's factors, taken from the season of the delivery day", seasons && MarketCatalog.Group("veg").Season[1] == 0.92 && MarketCatalog.Group("veg").Season[3] == 1.12, seen);
        }

        // ------------------------------------------------------------------ prices

        private static void CheckMarketPrices()
        {
            Simulation s = MkSim(5987);
            MkSet(s, "veg", 130);
            MkSet(s, "meat", 85);
            Check("5B.2: the pack price is multiplied by tonight's factor, in whole cents", Near(s.PackPriceNow(MkP("bulk_fries")), 19.50, 1e-9) && Near(s.PackPriceNow(MkP("bulk_hotdog")), 25.50, 1e-9), F(s.PackPriceNow(MkP("bulk_fries"))));
            Check("5B.2: ...before the discounts", Near(s.PackPriceFor(MkP("farm_fries"), 1), MkCents(10 * Balance.Loyalty.TierPrice[1] * 1.3), 1e-9), F(s.PackPriceFor(MkP("farm_fries"), 1)));
            s.State.Owner.Skills.Add(OwnerCatalog.Ty1);
            Check("5B.2: ...rounded once at the end", Near(s.PackPriceNow(MkP("bulk_fries")), MkCents(15 * 1.3 * 0.97), 1e-9), F(s.PackPriceNow(MkP("bulk_fries"))));
            s.State.Owner.Skills.Clear();
            Check("5B.2: Cash & Carry moves half as much", Near(s.MarketFactor(MkP("cc_fries")), 1.15, 1e-9) && Near(s.MarketFactor(MkP("cc_hotdog")), 0.925, 1e-9)
                && Near(s.PackPriceNow(MkP("cc_fries")), MkCents(MkP("cc_fries").PackPrice * 1.15), 1e-9), F(s.MarketFactor(MkP("cc_fries"))));
            Check("5B.2: steady goods never move", s.MarketFactor(MkP("bulk_soda")) == 1.0 && s.MarketPercent("steady") == 100, "");
            s.State.Market.Frozen = true;
            Check("5B.2: frozen (tests, BalanceSim): every factor is 1", s.MarketFactor(MkP("bulk_fries")) == 1.0 && s.MarketPercent("veg") == 100, "");
            s.State.Market.Frozen = false;

            // range and whole percents
            Simulation r = MkSim(5988);
            bool range = true;
            uint rng = r.State.Rng.State;
            for (int d = 2; d <= 600; d++)
            {
                r.State.Day = d;
                r.MarketMidnight();
                foreach (MarketGroupState g in r.State.Market.Groups.Values)
                    if (g.Drift < 0.90 - 1e-12 || g.Drift > 1.10 + 1e-12 || g.Tonight < 75 || g.Tonight > 145 || g.History.Count > 14) range = false;
            }
            Check("5B.2: drift stays in 0.90-1.10 and the factor in 75%-145%, with 14 nights kept", range && r.State.Market.Of("veg").History.Count == 14, "");
            Check("5B.2: ...and the main dice are never touched", r.State.Rng.State == rng, "");

            r.State.Day = 3 * Calendar.DaysPerSeason + 2;   // winter
            r.State.Market.Of("veg").Drift = 1.10;
            r.State.Market.Shock = new MarketShock { Id = "frost", From = r.State.Day, Until = r.State.Day + 4 };
            r.MarketMidnight();
            bool high = r.MarketPercent("veg") == 145;
            r.State.Day = 2 * Calendar.DaysPerSeason + 2;   // autumn
            r.State.Market.Of("veg").Drift = 0.90;
            r.State.Market.Shock = new MarketShock { Id = "harvest", From = r.State.Day, Until = r.State.Day + 4 };
            r.MarketMidnight();
            Check("5B.2: ...clamped at both ends", high && r.MarketPercent("veg") == 75, high + " " + r.MarketPercent("veg"));
        }

        // ------------------------------------------------------------------ the long run

        private static void CheckMarketAverages()
        {
            Simulation s = SiMove(5989);
            s.State.ChaptersCompleted = 8;
            s.State.Owned.Add(Catalog.UpFishChips);
            bool fish = s.CanOrderProduct(MkP("fish_white"));
            Check("5B.2: (the long run can order fish, so storms are in it)", fish, "");
            Dictionary<string, double> sum = new Dictionary<string, double>(), want = new Dictionary<string, double>();
            Dictionary<string, int> shocks = new Dictionary<string, int>();
            const int seeds = 60, days = 112;
            for (int seed = 1; seed <= seeds; seed++)
            {
                s.State.Market.Started = false; s.State.Market.Shock = null; s.State.Market.Groups.Clear();
                s.State.Rng.State = (uint)seed * 7919u + 3u;
                for (int d = 1; d <= days; d++)
                {
                    s.State.Day = d;
                    s.MarketMidnight();
                    MarketShock sh = s.State.Market.Shock;
                    if (sh != null && sh.From == d + 2) { int n; shocks.TryGetValue(sh.Id, out n); shocks[sh.Id] = n + 1; }
                    foreach (MarketGoodDef g in MarketCatalog.Groups)
                    {
                        if (g.Id == "steady") continue;
                        double a, b;
                        sum.TryGetValue(g.Id, out a); want.TryGetValue(g.Id, out b);
                        sum[g.Id] = a + s.MarketPercent(g.Id) / 100.0;
                        want[g.Id] = b + g.Season[(int)s.DeliverySeason];
                    }
                }
            }
            foreach (string id in sum.Keys)
            {
                double off = sum[id] / want[id] - 1.0;
                Check("5B.2: over 60 seeds x 112 days " + id + " averages within 3% of its season average", Math.Abs(off) <= 0.03,
                    (sum[id] / (seeds * days)).ToString("0.000") + " vs " + (want[id] / (seeds * days)).ToString("0.000") + " (" + (off * 100).ToString("+0.0;-0.0") + "%)");
            }
            Check("5B.2: ...and every shock happens", shocks.Count == MarketCatalog.Shocks.Length, string.Join(" ", shocks.Select(k => k.Key + ":" + k.Value)));
        }

        // ------------------------------------------------------------------ shocks

        private static void CheckMarketShocks()
        {
            Simulation s = MkSim(5990);
            MarketState m = s.State.Market;
            bool notice = true, charged = true, one = true, season = true, back = true, stories = true, noFish = true;
            int rolled = 0, lastUntil = -10;
            MarketShock prev = null;
            for (int d = 2; d <= 900; d++)
            {
                s.State.Day = d;
                s.MarketMidnight();
                MarketShock sh = m.Shock;
                if (prev != null && d == prev.Until + 1)
                    back = back && s.MarketStories.Any(n => n.Headline == "Prices back to normal: " + MarketCatalog.Group(MarketCatalog.Shock(prev.Id).Group).Short + ".");
                if (sh != null && (prev == null || sh.From != prev.From))
                {
                    rolled++;
                    MarketShockDef def = MarketCatalog.Shock(sh.Id);
                    int len = sh.Until - sh.From + 1;
                    notice = notice && sh.From == d + 2 && len >= def.MinNights && len <= def.MaxNights;
                    one = one && (prev == null || d > prev.Until) && sh.From > lastUntil;
                    season = season && (def.Seasons == null || def.Seasons.Contains(Calendar.SeasonOf(sh.From + 1)));
                    stories = stories && s.MarketStories.Any(n => n.Section == "Market" && n.Headline == def.Headline && n.Text == def.Text);
                    noFish = noFish && def.Group != "fish";
                    lastUntil = sh.Until;
                }
                foreach (MarketGoodDef g in MarketCatalog.Groups)
                {
                    if (g.Id == "steady") continue;
                    double shock = sh != null && sh.From <= d && d <= sh.Until && MarketCatalog.Shock(sh.Id).Group == g.Id ? MarketCatalog.Shock(sh.Id).Factor : 1.0;
                    double f = Math.Max(0.75, Math.Min(1.45, m.Of(g.Id).Drift * g.Season[(int)Calendar.SeasonOf(d + 1)] * shock));
                    charged = charged && s.MarketPercent(g.Id) == (int)Math.Round(f * 100.0, MidpointRounding.AwayFromZero);
                }
                prev = sh == null ? null : new MarketShock { Id = sh.Id, From = sh.From, Until = sh.Until };
            }
            Check("5B.2: a shock is warned two nights ahead and lasts as long as its row says", notice && rolled > 30, rolled + " shocks");
            Check("5B.2: ...tonight's and tomorrow night's orders are still at the old price, the shock is charged from the right delivery", charged, "");
            Check("5B.2: ...never two at once", one, "");
            Check("5B.2: ...only in its seasons", season, "");
            Check("5B.2: ...printed the night it is rolled, and 'back to normal' the night after its last", stories && back, "");
            Check("5B.2: fish shocks wait until you can order fish", noFish && !s.CanOrderProduct(MkP("fish_white")), "");

            // in the real paper
            Simulation p = CSim(5991);
            p.State.ChaptersCompleted = 2;
            p.State.Tutorial.On = false;
            bool printed = false;
            for (int i = 0; i < 40 && !printed; i++)
            {
                RunDay(p, x => { if (x.PendingMoment != null) x.ChooseMoment(0); });
                MarketShock sh = p.State.Market.Shock;
                if (sh != null && sh.From == p.State.Day + 2)
                {
                    printed = p.LastReport.News.Any(n => n.Section == "Market" && n.Headline == MarketCatalog.Shock(sh.Id).Headline);
                    string group = MarketCatalog.Shock(sh.Id).Group;
                    Check("5B.2: the News column announces it", p.MarketNewsText(group) == MarketCatalog.Shock(sh.Id).Short + " from the night after tomorrow, about " + (sh.Until - sh.From + 1) + " nights", p.MarketNewsText(group));
                    Check("5B.2: ...and it cannot be locked any more", p.LockBlockReason(group) == "Too late, the news is out." && !p.LockPrice(group), p.LockBlockReason(group));
                    p.State.Day = sh.From;
                    Check("5B.2: ...running: nights left, and it can be locked again", p.MarketNewsText(group) == MarketCatalog.Shock(sh.Id).Short + ", about " + (sh.Until - sh.From + 1) + " more nights"
                        && p.LockBlockReason(group) == null, p.MarketNewsText(group));
                    break;
                }
                CNextDay(p);
            }
            Check("5B.2: the warning is in the Daily Bite", printed, "");
        }

        // ------------------------------------------------------------------ locks

        private static void CheckMarketLocks()
        {
            Simulation s = MkSim(5992);
            MkSet(s, "veg", 103);
            Check("5B.2: a lock is offered at tonight's factor plus 3 points", s.LockOffer("veg") == 106 && s.LockBlockReason("veg") == null, s.LockOffer("veg").ToString());
            Check("5B.2: steady goods cannot be locked", s.LockBlockReason("steady") == "Prices never move." && !s.LockPrice("steady"), "");
            int night = s.State.Day;
            Check("5B.2: locking: 14 nights with tonight", s.LockPrice("veg") && s.State.Market.Locks[0].Factor == 106 && s.State.Market.Locks[0].Until == night + 13 && s.LockNightsLeft("veg") == 14, "");
            Check("5B.2: ...it is what you pay", Near(s.MarketFactor(MkP("bulk_fries")), 1.06, 1e-9) && Near(s.PackPriceNow(MkP("bulk_fries")), 15.90, 1e-9), F(s.PackPriceNow(MkP("bulk_fries"))));
            MkSet(s, "veg", 140);
            bool up = Near(s.MarketFactor(MkP("bulk_fries")), 1.06, 1e-9);
            MkSet(s, "veg", 80);
            Check("5B.2: ...whether the market goes up or down", up && Near(s.MarketFactor(MkP("bulk_fries")), 1.06, 1e-9), "");
            Check("5B.2: ...Cash & Carry never honours a lock", Near(s.MarketFactor(MkP("cc_fries")), 0.90, 1e-9), F(s.MarketFactor(MkP("cc_fries"))));
            Check("5B.2: not twice", s.LockBlockReason("veg") == "Already locked.", s.LockBlockReason("veg"));
            Check("5B.2: at most 2 locks", s.LockPrice("meat") && s.LockBlockReason("dairy") == "You can hold 2 locks at a time." && !s.LockPrice("dairy") && s.State.Market.Locks.Count == 2, s.LockBlockReason("dairy"));
            bool held = true;
            for (int d = night + 1; d <= night + 13; d++) { s.State.Day = d; s.MarketMidnight(); held = held && Near(s.MarketFactor(MkP("bulk_fries")), 1.06, 1e-9) && s.LockNightsLeft("veg") == night + 14 - d; }
            s.State.Day = night + 14;
            s.MarketMidnight();
            Check("5B.2: the lock holds to its last night and then ends", held && s.State.Market.Locks.Count == 0 && Near(s.MarketFactor(MkP("bulk_fries")), s.MarketPercent("veg") / 100.0, 1e-9) && s.LockBlockReason("veg") != "Already locked.", "");

            Simulation day = MkSim(5993);
            CNextDay(day);
            Check("5B.2: by day you cannot lock", day.LockBlockReason("veg") == "You can lock a price at midnight." && !day.LockPrice("veg"), day.LockBlockReason("veg"));
        }

        // ------------------------------------------------------------------ one price everywhere

        private static void CheckMarketOrders()
        {
            Simulation s = MkSim(5994);
            MkSet(s, "veg", 130);
            s.AddPacks("bulk_fries", 0);
            s.State.Owned.Add(Catalog.UpFryer);
            s.AddPacks("bulk_fries", 2);
            Check("5B.2: the order total uses tonight's price", s.PacksOrdered("bulk_fries") == 2 && Near(s.OrderTotal(), 39.00, 1e-9), F(s.OrderTotal()));
            s.State.Suppliers.Get("bulk").Points = Balance.Loyalty.LevelPoints[Balance.Loyalty.ReserveLevel];   // a Partner can set a standing order
            bool added = s.AddStanding("bulk_fries", 1);
            StandingLine line = s.State.Standing.Find("bulk_fries");
            double each = MkCents(15 * 1.3 * (1.0 - s.SupplierDiscount("bulk") - Balance.Standing.PartnerExtraDiscount));
            Check("5B.2: ...so do standing orders", added && Near(s.StandingCost(line), each * line.Packs, 1e-9), added ? F(s.StandingCost(line)) : "no line");
            s.RemoveStanding("bulk_fries");
            s.State.Suppliers.Get("bulk").Points = 0;
            double want = s.OrderLineCost("bulk_fries", 2);
            double cash = s.Cash;
            s.State.Day = 20;
            s.State.Suppliers.Get("bulk").LastBadDay = 0;
            PendingBad bad = null;
            for (uint k = 1; k < 3000 && bad == null; k++)
            {
                s.State.Rng.State = k;
                s.State.Suppliers.Get("bulk").LastBadDay = 0;
                bad = s.PickBadBatch(new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("bulk_fries", 2) }, 21);
            }
            Check("5B.2: ...and a bad batch refunds that price", bad != null && Near(bad.Paid, want, 1e-9), bad == null ? "none rolled" : F(bad.Paid));
            s.State.Day = 1;
            s.State.Suppliers.Get("bulk").LastBadDay = 0;
            bool started = s.StartNextDay();
            Check("5B.2: ...which is what is paid", started && Near(cash - s.Cash, want, 1e-9), F(cash - s.Cash));
        }

        // ------------------------------------------------------------------ screens

        private static void CheckMarketScreens()
        {
            Simulation s = MkSim(5995);
            Check("5B.2: groups you use: in stock or on your menu", s.UsesMarketGroup("meat") && !s.UsesMarketGroup("coffee") && !s.UsesMarketGroup("fish"), "");
            s.State.Stock.Receive(Catalog.Coffee, 5, 4, 5);
            Check("5B.2: ...stock counts", s.UsesMarketGroup("coffee"), "");

            double price = s.State.Prices.Get(Catalog.HotDog);
            Check("5B.2: no 'dear' hint at usual prices", s.DearIngredientCost(Catalog.HotDog) == null, "");
            s.State.Prices.Set(Catalog.HotDog, 2.50);
            MkSet(s, "meat", 101);
            bool small = s.DearIngredientCost(Catalog.HotDog) == null;
            MkSet(s, "meat", 120);
            double? cost = s.DearIngredientCost(Catalog.HotDog);
            Check("5B.2: the hint needs both: over 45% of your price and 3% dearer because of the market", small && cost != null && Near(cost.Value, 36.0 / 24, 1e-9), cost == null ? "none" : F(cost.Value));
            s.State.Prices.Set(Catalog.HotDog, price);

            // the report line
            Simulation r = CSim(5996);
            r.State.ChaptersCompleted = 2;
            RunDay(r, null);
            Check("5B.2: no report line on the first night", r.LastReport.MarketLine == "", r.LastReport.MarketLine);
            string line = "";
            for (int i = 0; i < 40 && line == ""; i++)
            {
                CNextDay(r);
                r.State.Market.Shock = new MarketShock { Id = "cattle", From = r.State.Day, Until = r.State.Day + 6 };
                RunDay(r, x => { if (x.PendingMoment != null) x.ChooseMoment(0); });
                line = r.LastReport.MarketLine;
            }
            Check("5B.2: a big move in a group you use makes the report line", line.StartsWith("Market since last night: ") && line.Contains("beef and pork +") && line.EndsWith("%."), line);
        }

        // ------------------------------------------------------------------ saves

        private static string MkBlock(Simulation s)
        {
            SaveState save = new SaveState();
            s.State.Save(save);
            return Newtonsoft.Json.JsonConvert.SerializeObject(save.Market);
        }

        private static void CheckMarketSaves()
        {
            Simulation plain = Simulation.NewGame(5997);
            SiRun(plain);
            Check("5B.2: no market block before Chapter 2", !SiNow(plain).Contains("\"market\""), "");

            Simulation s = MkSim(5998);
            for (int d = 2; d <= 20; d++) { s.State.Day = d; s.MarketMidnight(); }
            s.State.Market.Shock = new MarketShock { Id = "beans", From = 22, Until = 30 };
            s.LockPrice("veg");
            string json = SiNow(s);
            Simulation t = SiLoad(json);
            Check("5B.2: save and load keep the market", json.Contains("\"market\"") && MkBlock(t) == MkBlock(s) && t.State.Market.Started && t.State.Market.Shock.Id == "beans"
                && t.State.Market.LockOf("veg").Until == 33 && t.MarketPercent("meat") == s.MarketPercent("meat") && t.State.Market.Of("veg").History.Count == 14, "");
            s.State.Day = 21; s.MarketMidnight(); t.State.Day = 21; t.MarketMidnight();
            Check("5B.2: ...and the next night comes out the same", MkBlock(s) == MkBlock(t), "");

            SaveState old = new SaveState();
            s.State.Save(old);
            old.Market = null;
            Simulation o = SiLoad(SiJson(old));
            Check("5B.2: an old save with Chapter 2 done has usual prices until its first midnight", !o.State.Market.Started && o.MarketFactor(MkP("bulk_fries")) == 1.0, "");
            o.MarketMidnight();
            Check("5B.2: ...then starts with every drift at 1 and no notice", o.State.Market.Started && o.State.Market.Groups.Values.All(g => g.Drift == 1.0) && o.MarketStories.Count == 0, "");

            old.ChaptersCompleted = 1;
            s.State.Save(old);
            old.ChaptersCompleted = 1;
            Check("5B.2: without Chapter 2 the block is dropped", !SiLoad(SiJson(old)).State.Market.Started, "");

            SaveState silly = new SaveState();
            s.State.Save(silly);
            MarketSave ms = silly.Market;
            ms.Groups.Clear();
            ms.Groups.Add(new MarketGroupSave { Id = "veg", Drift = 9, History = Enumerable.Range(0, 30).Select(i => i == 29 ? 999 : -5).ToList() });
            ms.Groups.Add(new MarketGroupSave { Id = "veg", Drift = 0.95 });
            ms.Groups.Add(new MarketGroupSave { Id = "meat", Drift = -3 });
            ms.Groups.Add(new MarketGroupSave { Id = "gold", Drift = 1 });
            ms.Groups.Add(new MarketGroupSave { Id = "steady", Drift = 1.05 });
            ms.Groups.Add(null);
            ms.Shock = new MarketShockSave { Id = "frost", From = silly.Day + 9, Until = silly.Day + 12 };
            ms.Locks.Clear();
            ms.Locks.Add(new MarketLockSave { Group = "steady", Factor = 90, Until = silly.Day + 3 });
            ms.Locks.Add(new MarketLockSave { Group = "dairy", Factor = 90, Until = silly.Day - 1 });
            ms.Locks.Add(new MarketLockSave { Group = "veg", Factor = 5000, Until = silly.Day + 500 });
            ms.Locks.Add(new MarketLockSave { Group = "veg", Factor = 100, Until = silly.Day + 2 });
            ms.Locks.Add(new MarketLockSave { Group = "meat", Factor = 1, Until = silly.Day });
            ms.Locks.Add(new MarketLockSave { Group = "fish", Factor = 100, Until = silly.Day + 2 });
            MarketState l = SiLoad(SiJson(silly)).State.Market;
            Check("5B.2: a silly save is cleaned: range, last 14, unknown and repeated ids", l.Groups.Count == 2 && l.Of("veg").Drift == 1.10 && l.Of("meat").Drift == 0.90
                && l.Of("veg").History.Count == 14 && l.Of("veg").History[0] == 75 && l.Of("veg").Tonight == 145, l.Groups.Count.ToString());
            Check("5B.2: ...at most 2 locks and 14 nights", l.Locks.Count == 2 && l.LockOf("veg").Factor == 148 && l.LockOf("veg").Until == silly.Day + 13 && l.LockOf("meat").Factor == 78, l.Locks.Count.ToString());
            bool gone = l.Shock == null;
            ms.Shock = new MarketShockSave { Id = "frost", From = silly.Day - 30, Until = silly.Day - 2 };
            gone = gone && SiLoad(SiJson(silly)).State.Market.Shock == null;
            ms.Shock = new MarketShockSave { Id = "frost", From = silly.Day, Until = silly.Day + 40 };
            gone = gone && SiLoad(SiJson(silly)).State.Market.Shock == null;
            ms.Shock = new MarketShockSave { Id = "meteor", From = silly.Day, Until = silly.Day + 4 };
            gone = gone && SiLoad(SiJson(silly)).State.Market.Shock == null;
            Check("5B.2: ...a shock that ended or whose dates are nonsense is dropped", gone, "");
        }
    }
}
