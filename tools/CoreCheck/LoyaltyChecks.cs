using System;
using System.Collections.Generic;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 2.3 (supplier relationships and bad batches). See docs/specs/2.3-supplier-relationships.md section 7.</summary>
    internal static partial class Program
    {
        private static void CheckLoyalty()
        {
            CheckLoyaltyPoints();
            CheckLoyaltyLevels();
            CheckLoyaltyTiers();
            CheckLoyaltySample();
            CheckBadBatchRules();
            CheckBadBatchChoices();
            CheckLoyaltySaves();
            CheckMorningLinesAndRefundText();
            CheckLoyaltyBot();
        }

        /// <summary>A sim at midnight (day <paramref name="day"/>, plenty of cash, tutorial off, one empty day played).</summary>
        private static Simulation LoySim(uint seed, int chapters, int day = 3)
        {
            Simulation sim = FreshSim(seed);
            sim.State.ChaptersCompleted = chapters;
            sim.State.Tutorial.On = false;
            Restock(sim);
            RunDay(sim, null);
            // step 2.4: the test stock above is bigger than the 120-portion cooler; clear the cooler food so the orders below fit
            foreach (MenuItemDef d in Catalog.Items) if (Simulation.UsesCooler(d.Id)) sim.State.Stock.Get(d.Id).Qty = 0;
            sim.State.Day = day;
            sim.State.Wallet.Cash = 5000;
            return sim;
        }

        private static List<KeyValuePair<string, int>> Lines(params string[] productIds)
        {
            List<KeyValuePair<string, int>> l = new List<KeyValuePair<string, int>>();
            for (int i = 0; i < productIds.Length; i++) l.Add(new KeyValuePair<string, int>(productIds[i], 1));
            return l;
        }

        /// <summary>Move the main generator to a state whose separate bad-batch dice hit the given line (night day = State.Day).</summary>
        private static bool ForceBad(Simulation sim, string productId)
        {
            SupplierRel rel = sim.State.Suppliers.Get(Catalog.Product(productId).SupplierId);
            int before = rel.LastBadDay;
            for (uint x = 1; x < 40000; x++)
            {
                sim.State.Rng.State = x * 7919u;
                PendingBad b = sim.PickBadBatch(Lines(productId), sim.State.Day + 1);
                rel.LastBadDay = before;
                if (b != null) return true;
            }
            return false;
        }

        private static int BadHits(Simulation sim, List<KeyValuePair<string, int>> lines, int morning, int tries)
        {
            int hits = 0;
            for (int i = 1; i <= tries; i++)
            {
                sim.State.Rng.State = (uint)i * 2246822519u;
                PendingBad b = sim.PickBadBatch(lines, morning);
                if (b != null) hits++;
                foreach (KeyValuePair<string, SupplierRel> kv in sim.State.Suppliers.By) kv.Value.LastBadDay = 0;
            }
            return hits;
        }

        // ------------------------------------------------------------------ points, fading

        private static void CheckLoyaltyPoints()
        {
            Simulation a = LoySim(23001, 2);
            a.SetPacks("bulk_hotdog", 2);
            a.StartNextDay();
            Check("Points: $1 paid = 1 point (2 packs of $30 = 60 points), the order day is remembered", a.SupplierPoints("bulk") == 60 && a.State.Suppliers.Get("bulk").LastOrderDay == 3, a.SupplierPoints("bulk").ToString());

            Simulation b = LoySim(23002, 2);
            b.State.Suppliers.Get("bulk").Points = 400;   // Regular: 3% off
            b.SetPacks("bulk_hotdog", 2);
            b.StartNextDay();
            Check("Points count the money actually paid, after the discount ($29.10 x 2 = $58.20 -> 58 more points)", b.SupplierPoints("bulk") == 458, b.SupplierPoints("bulk").ToString());

            Simulation c = LoySim(23003, 2);
            c.SetPacks("bulk_hotdog", 1); c.SetPacks("butcher_hotdog", 1);
            c.StartNextDay();
            Check("Each supplier keeps its own points", c.SupplierPoints("bulk") == 30 && c.SupplierPoints("butcher") == 36 && c.SupplierPoints("farm") == 0, "");

            Simulation loc = LoySim(23005, 2);
            loc.SetPacks("butcher_hotdog", 1); loc.SetPacks("bakery_buns", 1);
            double locPaid = loc.PackPriceNow(Catalog.Product("butcher_hotdog")) + loc.PackPriceNow(Catalog.Product("bakery_buns"));
            loc.StartNextDay();
            Check("Local suppliers earn 2 points per $1 (butcher $18 = 36 points, Bulk Foods keeps 1 per $1)", loc.SupplierPoints("butcher") == 36 && loc.SupplierPoints("bakery") == (int)Math.Floor(2 * loc.PackPriceNow(Catalog.Product("bakery_buns")) + 1e-9) && Balance.Loyalty.PointsPerDollar == 1.0 && Balance.Loyalty.LocalPointsPerDollar == 2.0, loc.SupplierPoints("butcher") + "/" + loc.SupplierPoints("bakery") + " " + F(locPaid));

            Simulation r = Simulation.NewGame(23004);
            r.State.Tutorial.On = false;
            r.State.Wallet.Cash = 500;
            Check("A rush delivery gives no points", r.RushBuy(Catalog.HotDog) && r.SupplierPoints("bulk") == 0 && r.SupplierPoints("butcher") == 0 && r.State.Suppliers.IsDefault, "");

            Simulation early = LoySim(23005, 0);
            early.SetPacks("bulk_hotdog", 2);
            early.StartNextDay();
            Check("Points are counted from day 1, even before Chapter 2", early.SupplierPoints("bulk") == 60, "");

            // fading: day 7, 14... only, only for suppliers unused for 7 days, 2% rounded down
            Simulation f7 = LoySim(23006, 2, 7);   // night of day 7 is the 7th midnight
            f7.State.Suppliers.Get("bulk").Points = 1000;
            f7.State.Suppliers.Get("butcher").Points = 1000; f7.State.Suppliers.Get("butcher").LastOrderDay = 2;
            f7.State.Suppliers.Get("farm").Points = 999;
            // LoySim already ran a day; play the 7th midnight again from a fresh morning
            Simulation m7 = Simulation.NewGame(23007);
            m7.State.ChaptersCompleted = 2; m7.State.Tutorial.On = false; Restock(m7);
            m7.State.Day = 7;
            m7.State.Suppliers.Get("bulk").Points = 1000;                                         // never ordered: fades
            m7.State.Suppliers.Get("butcher").Points = 1000; m7.State.Suppliers.Get("butcher").LastOrderDay = 2;   // 5 days ago: stays
            m7.State.Suppliers.Get("farm").Points = 999;                                          // fades, rounded down
            RunDay(m7, null);
            Check("The 7th midnight: an unused supplier loses 2% rounded down (1000 -> 980, 999 -> 980: it loses 19), a supplier ordered from 5 days ago keeps its points",
                m7.SupplierPoints("bulk") == 980 && m7.SupplierPoints("butcher") == 1000 && m7.SupplierPoints("farm") == 980, m7.SupplierPoints("bulk") + "/" + m7.SupplierPoints("butcher") + "/" + m7.SupplierPoints("farm"));

            Simulation m8 = Simulation.NewGame(23008);
            m8.State.ChaptersCompleted = 2; m8.State.Tutorial.On = false; Restock(m8);
            m8.State.Day = 8;
            m8.State.Suppliers.Get("bulk").Points = 1000;
            RunDay(m8, null);
            Check("Other midnights (day 8) fade nothing", m8.SupplierPoints("bulk") == 1000, "");

            Simulation f49 = Simulation.NewGame(23010);
            f49.State.ChaptersCompleted = 2; f49.State.Tutorial.On = false; Restock(f49);
            f49.State.Day = 7;
            f49.State.Suppliers.Get("farm").Points = 49;   // 2% of 49 is 0.98: rounded down, nothing is lost
            RunDay(f49, null);
            Check("A small balance is not faded by a whole point when 2% is under one point (49 stays 49)", f49.SupplierPoints("farm") == 49, f49.SupplierPoints("farm") + "");

            Simulation m14 = Simulation.NewGame(23009);
            m14.State.ChaptersCompleted = 2; m14.State.Tutorial.On = false; Restock(m14);
            m14.State.Day = 14;
            m14.State.Suppliers.Get("bulk").Points = 1000; m14.State.Suppliers.Get("bulk").LastOrderDay = 7;   // exactly 7 days ago: counts as unused
            m14.State.Suppliers.Get("farm").Points = 1000; m14.State.Suppliers.Get("farm").LastOrderDay = 8;
            RunDay(m14, null);
            Check("Day 14 is a fading midnight too (ordered 7 days ago fades, 6 days ago does not)", m14.SupplierPoints("bulk") == 980 && m14.SupplierPoints("farm") == 1000, m14.SupplierPoints("bulk") + "/" + m14.SupplierPoints("farm"));

            Simulation m0 = Simulation.NewGame(23010);
            m0.State.Tutorial.On = false; Restock(m0);
            m0.State.Day = 7;
            m0.State.Suppliers.Get("bulk").Points = 1000;
            RunDay(m0, null);
            Check("Fading happens before Chapter 2 as well (points are real from day 1)", m0.SupplierPoints("bulk") == 980, "");
        }

        // ------------------------------------------------------------------ levels, discounts, notices

        private static void CheckLoyaltyLevels()
        {
            int[] pts = { 0, 399, 400, 1499, 1500, 3999, 4000, 9000 };
            int[] lvl = { 0, 0, 1, 1, 2, 2, 3, 3 };
            bool ok = true; string why = "";
            Simulation s = LoySim(23101, 2);
            for (int i = 0; i < pts.Length; i++)
            {
                s.State.Suppliers.Get("bulk").Points = pts[i];
                if (s.SupplierLevel("bulk") != lvl[i]) { ok = false; why += pts[i] + "->" + s.SupplierLevel("bulk") + " "; }
            }
            Check("Levels: New 0, Regular 400, Valued 1500, Partner 4000 points", ok, why);

            double[] disc = { 0, 0.03, 0.06, 0.10 };
            ok = true;
            for (int l = 0; l < 4; l++)
            {
                s.State.Suppliers.Get("bulk").Points = Balance.Loyalty.LevelPoints[l];
                if (!Near(s.SupplierDiscount("bulk"), disc[l], 1e-9)) ok = false;
                if (!Near(s.PackPriceFor(Catalog.Product("bulk_hotdog"), 0), Math.Round(30 * (1 - disc[l]), 2), 1e-9)) ok = false;
            }
            Check("Discounts 0 / 3 / 6 / 10% on the pack price", ok, "");
            s.State.Suppliers.Get("bulk").Points = 1500;
            s.SetPacks("bulk_hotdog", 2); s.SetPacks("bulk_soda", 1);
            Check("The order total uses the discounted pack prices ($28.20 x 2 + $13.16 = $69.56)", Near(s.OrderTotal(), 28.2 * 2 + 13.16, 1e-9), F(s.OrderTotal()));

            double[] badF = { 1.0, 0.8, 0.6, 0.4 };
            ok = true;
            for (int l = 0; l < 4; l++)
            {
                s.State.Suppliers.Get("bulk").Points = Balance.Loyalty.LevelPoints[l];
                s.State.Suppliers.Get("butcher").Points = Balance.Loyalty.LevelPoints[l];
                if (!Near(s.BadBatchChance("bulk"), 0.04 * badF[l], 1e-9) || !Near(s.BadBatchChance("butcher"), 0.02 * badF[l], 1e-9)) ok = false;
            }
            Check("Bad batch chance: Bulk Foods 4%, everyone else 2%, times 1 / 0.8 / 0.6 / 0.4 by level", ok, "");

            // nothing works before chapter 2, but the points are kept and the level shows up when the chapter is done
            Simulation e = LoySim(23102, 1);
            e.State.Suppliers.Get("bulk").Points = 1700;
            ProductDef hd = Catalog.Product("bulk_hotdog");
            Check("Before Chapter 2: level 0, no discount, no tiers, but the 1700 points are kept",
                e.SupplierLevel("bulk") == 0 && e.SupplierDiscount("bulk") == 0 && Near(e.PackPriceFor(hd, 0), 30, 1e-9) && e.TierBlockReason(hd, 1) == "Loyalty levels unlock with Chapter 2" && e.SupplierPoints("bulk") == 1700, e.TierBlockReason(hd, 1));
            e.State.ChaptersCompleted = 2;
            Check("...and once Chapter 2 is done the 1700 points are a Valued customer at once", e.SupplierLevel("bulk") == 2 && Near(e.SupplierDiscount("bulk"), 0.06, 1e-9), "");

            // the level-up notice and the day report line
            Simulation up = LoySim(23103, 2);
            up.State.Suppliers.Get("bakery").Points = 1490;
            List<string> notes = new List<string>();
            up.Events.Notice += delegate (string t) { notes.Add(t); };
            up.SetPacks("bakery_buns", 2);   // Regular 3%: $5.82 x 2 = $11.64 -> 23 points (local, 2 per $1): 1513
            up.StartNextDay();
            Check("Level-up notice: \"Rosa's Bakery now counts you as a Valued customer: 6% off, and Select quality.\"", Has(notes, "Rosa's Bakery now counts you as a Valued customer: 6% off, and Select quality."), string.Join(" | ", notes.ToArray()));
            RunDay(up, null);
            Check("The day report has a Suppliers line with the level-up", up.LastReport.SuppliersLine == "Suppliers: Rosa's Bakery is now Valued.", up.LastReport.SuppliersLine);

            // no notice before Chapter 2, then one at the next level check
            Simulation pre = LoySim(23104, 1);
            pre.State.Suppliers.Get("bulk").Points = 390;
            List<string> n2 = new List<string>();
            pre.Events.Notice += delegate (string t) { n2.Add(t); };
            pre.SetPacks("bulk_hotdog", 1);
            pre.StartNextDay();
            Check("Before Chapter 2 crossing 400 points shows no notice", !Has(n2, "counts you as"), string.Join(" | ", n2.ToArray()));
            RunDay(pre, null);
            pre.State.ChaptersCompleted = 2;
            pre.SetPacks("bulk_hotdog", 1);
            pre.StartNextDay();
            Check("...the Regular notice comes with the first night after Chapter 2", Has(n2, "Bulk Foods Co. now counts you as a Regular customer: 3% off."), string.Join(" | ", n2.ToArray()));
        }

        // ------------------------------------------------------------------ tiers

        private static void CheckLoyaltyTiers()
        {
            Simulation s = LoySim(23201, 2);
            ProductDef hd = Catalog.Product("bulk_hotdog"), soda = Catalog.Product("corner_soda"), fries = Catalog.Product("farm_fries");
            Check("New customer: only Standard (Select 'Valued customers only', Reserve 'Partners only')", s.TierBlockReason(hd, 0) == null && s.TierBlockReason(hd, 1) == "Valued customers only" && s.TierBlockReason(hd, 2) == "Partners only", "");
            s.SetTier("bulk_hotdog", 1);
            Check("A tier the level does not allow is ignored", s.TierOf("bulk_hotdog") == 0, "");

            s.State.Suppliers.Get("bulk").Points = 1500;
            s.State.Suppliers.Get("corner").Points = 1500;
            s.State.Suppliers.Get("farm").Points = 1500;
            Check("Valued: Select is open, Reserve is not", s.TierBlockReason(hd, 1) == null && s.TierBlockReason(hd, 2) == "Partners only", "");
            Check("Select costs x1.25 then the 6% discount ($30 -> $35.25), Reserve x1.60 ($48 -> $45.12 at 6%)", Near(s.PackPriceFor(hd, 1), 35.25, 1e-9) && Near(s.PackPriceFor(hd, 2), 45.12, 1e-9), F(s.PackPriceFor(hd, 1)));
            Check("Tier stars: +1 and +2, capped at 5 (3 -> 4 / 5, a 4-star soda -> 5 / 5)", Simulation.TierQuality(hd, 1) == 4 && Simulation.TierQuality(hd, 2) == 5 && Simulation.TierQuality(soda, 1) == 5 && Simulation.TierQuality(soda, 2) == 5, "");
            Check("A 5-star product has no tier choice ('Already 5 stars')", s.TierBlockReason(fries, 1) == "Already 5 stars" && !s.HasTierChoice(fries) && s.HasTierChoice(hd), s.TierBlockReason(fries, 1));

            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            s.SetPacks("bulk_hotdog", 2);
            s.SetTier("bulk_hotdog", 1);
            Check("Picking Select puts the order total at 2 x $35.25", s.TierOf("bulk_hotdog") == 1 && Near(s.OrderTotal(), 70.5, 1e-9), F(s.OrderTotal()));
            double cash = s.Cash;
            s.StartNextDay();
            Check("The delivery arrives at Select quality (4 stars) and is charged at the tier price",
                Near(s.State.Stock.AvgQuality(Catalog.HotDog), 4.0, 1e-9) && s.State.Stock.Qty(Catalog.HotDog) == 48 && Near(cash - s.Cash, 70.5, 1e-9) && s.SupplierPoints("bulk") == 1500 + 70, s.State.Stock.AvgQuality(Catalog.HotDog) + " / " + F(cash - s.Cash));

            RunDay(s, null);
            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            Check("Reorder last: the same packs and the same tier", s.ReorderLast() && s.PacksOrdered("bulk_hotdog") == 2 && s.TierOf("bulk_hotdog") == 1 && Near(s.OrderTotal(), 2 * s.PackPriceFor(hd, 1), 1e-9), s.TierOf("bulk_hotdog") + "");
            s.ClearOrder();
            Check("Clear order forgets the tiers too", s.TierOf("bulk_hotdog") == 0, "");

            Simulation p = LoySim(23202, 2);
            p.State.Suppliers.Get("bulk").Points = 4000;
            p.State.Stock.Get(Catalog.HotDog).Qty = 0;
            p.SetPacks("bulk_hotdog", 1);
            p.SetTier("bulk_hotdog", 2);
            Check("Partner: Reserve at $48 less 10% = $43.20", p.TierOf("bulk_hotdog") == 2 && Near(p.OrderTotal(), 43.2, 1e-9), F(p.OrderTotal()));
            p.StartNextDay();
            Check("...arrives at 5 stars", Near(p.State.Stock.AvgQuality(Catalog.HotDog), 5.0, 1e-9), "");
        }

        // ------------------------------------------------------------------ free sample

        private static void CheckLoyaltySample()
        {
            Simulation s = LoySim(23301, 2, 9);
            int partner = 0, valued = 0, early = 0; int n = 4000;
            s.State.Suppliers.Get("bakery").Points = 4000;
            for (int i = 1; i <= n; i++)
            {
                s.State.Rng.State = (uint)i * 2654435769u;
                if (s.RollSample("bakery", 10)) partner++;
            }
            s.State.Suppliers.Get("bakery").Points = 1500;
            for (int i = 1; i <= n; i++) { s.State.Rng.State = (uint)i * 2654435769u; if (s.RollSample("bakery", 10)) valued++; }
            s.State.Suppliers.Get("bakery").Points = 4000; s.State.ChaptersCompleted = 1;
            for (int i = 1; i <= n; i++) { s.State.Rng.State = (uint)i * 2654435769u; if (s.RollSample("bakery", 10)) early++; }
            double share = partner / (double)n;
            Check("Free sample: a Partner gets one about 10% of mornings (" + F(share * 100) + "%)", share > 0.085 && share < 0.115, F(share * 100));
            Check("...never for a Valued customer, and not before Chapter 2", valued == 0 && early == 0, valued + "/" + early);

            Simulation w = LoySim(23302, 2, 9);
            w.State.Suppliers.Get("bakery").Points = 4000;
            bool found = false;
            for (uint x = 1; x < 4000 && !found; x++) { w.State.Rng.State = x * 40503u; found = w.RollSample("bakery", w.State.Day + 1); }
            List<string> notes = new List<string>();
            w.Events.Notice += delegate (string t) { notes.Add(t); };
            int buns = w.State.Stock.Qty(Catalog.Buns);
            double cash = w.Cash;
            uint rngBefore = w.State.Rng.State;
            w.StartNextDay();
            Check("A free sample adds one pack of the cheapest product (20 brioche buns, 5 stars) and costs nothing; no points",
                found && w.State.Stock.Qty(Catalog.Buns) == buns + 20 && Near(w.Cash, cash, 1e-9) && w.SupplierPoints("bakery") == 4000, w.State.Stock.Qty(Catalog.Buns) + "");
            Check("...with the notice \"Rosa's Bakery added a free pack of brioche buns. Thanks for being a partner!\"", Has(notes, "Rosa's Bakery added a free pack of brioche buns. Thanks for being a partner!"), string.Join(" | ", notes.ToArray()));
            RunDay(w, null);
            Check("...and a line in the day report", w.LastReport.SuppliersLine.Contains("Rosa's Bakery added a free pack of brioche buns."), w.LastReport.SuppliersLine);
        }

        // ------------------------------------------------------------------ bad batch rules

        private static void CheckBadBatchRules()
        {
            Simulation s = LoySim(23401, 2, 9);
            int tries = 20000;
            List<KeyValuePair<string, int>> bulk = Lines("bulk_hotdog"), butcher = Lines("butcher_hotdog");
            double pb = BadHits(s, bulk, 12, tries) / (double)tries, po = BadHits(s, butcher, 12, tries) / (double)tries;
            Check("Bad batch rate: Bulk Foods about 4% (" + F(pb * 100) + "%), Local butcher about 2% (" + F(po * 100) + "%) per delivered line", pb > 0.034 && pb < 0.046 && po > 0.015 && po < 0.025, F(pb * 100) + " / " + F(po * 100));

            s.State.Suppliers.Get("bulk").Points = 1500;
            double pv = BadHits(s, bulk, 12, tries) / (double)tries;
            s.State.Suppliers.Get("bulk").Points = 4000;
            double pp = BadHits(s, bulk, 12, tries) / (double)tries;
            s.State.Suppliers.Get("bulk").Points = 0;
            Check("...times the level factor: Valued x0.6 = 2.4% (" + F(pv * 100) + "%), Partner x0.4 = 1.6% (" + F(pp * 100) + "%)", pv > 0.018 && pv < 0.030 && pp > 0.010 && pp < 0.022, F(pv * 100) + " / " + F(pp * 100));

            int day5 = BadHits(s, bulk, 5, tries), day6 = BadHits(s, bulk, 6, tries);
            Check("Never on mornings of days 1-5, possible from day 6", day5 == 0 && day6 > 0, day5 + " / " + day6);

            s.State.Tutorial.On = true;
            int tut = BadHits(s, bulk, 12, tries);
            s.State.Tutorial.On = false;
            Check("Never while the tutorial is on", tut == 0, tut + "");

            // at most 1 per supplier per 5 days
            int gap4 = 0, gap5 = 0;
            for (int i = 1; i <= tries; i++)
            {
                s.State.Rng.State = (uint)i * 2246822519u;
                s.State.Suppliers.Get("bulk").LastBadDay = 8;
                if (s.PickBadBatch(bulk, 12) != null) gap4++;    // 4 days later: refused
                s.State.Suppliers.Get("bulk").LastBadDay = 7;
                if (s.PickBadBatch(bulk, 12) != null) gap5++;    // 5 days later: allowed
            }
            Check("At most 1 bad batch per supplier per 5 days (4 days later never, 5 days later again possible)", gap4 == 0 && gap5 > 0, gap4 + " / " + gap5);

            // at most 1 per morning: many lines from many suppliers, still one answer, and only that supplier is marked
            List<KeyValuePair<string, int>> many = Lines("bulk_hotdog", "bulk_soda", "bulk_fries", "butcher_hotdog", "butcher_burger", "corner_soda", "farm_fries", "farm_burger", "farm_lemons", "bakery_buns", "dairy_cheese");
            int mornings = 0, multi = 0;
            for (int i = 1; i <= 6000; i++)
            {
                s.State.Rng.State = (uint)i * 2246822519u;
                foreach (KeyValuePair<string, SupplierRel> kv in s.State.Suppliers.By) kv.Value.LastBadDay = 0;
                PendingBad b = s.PickBadBatch(many, 12);
                if (b == null) continue;
                mornings++;
                int marked = 0;
                foreach (KeyValuePair<string, SupplierRel> kv in s.State.Suppliers.By) if (kv.Value.LastBadDay == 12) marked++;
                if (marked != 1) multi++;
            }
            Check("At most 1 bad batch per morning: the first bad roll wins and rolling stops (" + mornings + " bad mornings, " + multi + " with more than one supplier hit)", mornings > 100 && multi == 0, mornings + "/" + multi);

            // the main random generator is untouched: the same numbers with and without a bad batch, and after every answer
            for (int choice = 0; choice < 3; choice++)
            {
                Simulation a = LoySim(23402, 2, 9), c = LoySim(23402, 2, 9);
                a.State.Stock.Get(Catalog.HotDog).Qty = 0; c.State.Stock.Get(Catalog.HotDog).Qty = 0;
                a.SetPacks("bulk_hotdog", 2); c.SetPacks("bulk_hotdog", 2);
                bool forced = ForceBad(a, "bulk_hotdog");
                c.State.Rng.State = a.State.Rng.State;
                c.State.Tutorial.On = true;   // the tutorial keeps the same morning free of bad batches
                a.StartNextDay(); c.StartNextDay();
                bool same = a.State.Rng.State == c.State.Rng.State;
                a.ChooseMoment(choice);
                Check("Main Rng untouched (answer " + (choice + 1) + "): same random numbers with and without a bad batch, before and after the answer",
                    forced && a.PendingMoment == null && c.PendingMoment == null && same && a.State.Rng.State == c.State.Rng.State, a.State.Rng.State + " vs " + c.State.Rng.State);
            }
        }

        // ------------------------------------------------------------------ bad batch choices

        private static Simulation BadMorning(uint seed, out List<string> notes, int points = 0, string product = "bulk_hotdog", int packs = 2)
        {
            Simulation s = LoySim(seed, 2, 9);
            s.State.Stock.Get(Catalog.HotDog).Qty = 0;
            s.State.Suppliers.Get(Catalog.Product(product).SupplierId).Points = points;
            s.SetPacks(product, packs);
            ForceBad(s, product);
            List<string> n = new List<string>();
            s.Events.Notice += delegate (string t) { n.Add(t); };
            notes = n;
            return s;
        }

        private static void CheckBadBatchChoices()
        {
            List<string> notes;
            Simulation s = BadMorning(23501, out notes);
            double before = s.Cash;
            s.StartNextDay();
            Moment m = s.PendingMoment;
            Check("A bad batch opens a morning moment: \"This box of hot dogs looks off.\"", m != null && m.Id == MomentIds.BadBatch && m.Title == "This box of hot dogs looks off." && m.Options.Count == 3, m == null ? "none" : m.Title);
            Check("...with the supplier named in the text", m != null && m.Text == "The delivery from Bulk Foods Co. doesn't look right: a few are discoloured.", m == null ? "" : m.Text);
            Check("...and the options Send it back / Use it anyway / Ask for a discount", m != null && m.Options[0].Label == "Send it back" && m.Options[1].Label == "Use it anyway" && m.Options[2].Label == "Ask for a discount", "");
            Check("The bad line is held back: nothing in stock yet, but the order is paid", s.State.Stock.Qty(Catalog.HotDog) == 0 && Near(before - s.Cash, 60, 1e-9), s.State.Stock.Qty(Catalog.HotDog) + "");
            double min = s.Clock.Minute;
            s.Advance(2.0);
            Check("The game waits for the answer (the clock does not move)", Near(s.Clock.Minute, min, 1e-9) && s.PendingMoment != null, "");
            Check("The supplier's last bad day is the morning", s.State.Suppliers.Get("bulk").LastBadDay == 10, "");

            // 1. send it back
            Check("Send it back: the line is refunded in full, nothing goes into stock, points stay", s.ChooseMoment(0) && Near(s.Cash, before, 1e-9) && s.State.Stock.Qty(Catalog.HotDog) == 0 && s.SupplierPoints("bulk") == 60 && s.PendingMoment == null && s.State.Suppliers.Pending == null && s.State.UsedBadBatchDay == 0, F(s.Cash));
            Check("...and notice and report line", Has(notes, "Bad batch from Bulk Foods Co.: sent back ($60.00 refunded).") && s.Stats.SupplierLines.Count == 1, string.Join(" | ", notes.ToArray()));
            RunDay(s, null);
            Check("Day report: \"Suppliers: Bad batch from Bulk Foods Co.: sent back ($60.00 refunded).\"", s.LastReport.SuppliersLine == "Suppliers: Bad batch from Bulk Foods Co.: sent back ($60.00 refunded).", s.LastReport.SuppliersLine);
            Check("...the refund is not counted as profit (the ledger opens with the refunded cash)", Near(s.State.Ledger.OpenCash, before, 1e-9), F(s.State.Ledger.OpenCash));

            // 2. use it anyway
            Simulation u = BadMorning(23502, out notes);
            u.StartNextDay();
            double dirtyBefore = u.State.Clean.Score;
            double cashU = u.Cash;
            Check("Use it anyway: all 48 go into stock at one star less (2), cleanliness -3 x stand factor, no refund, remembered for the inspector",
                u.ChooseMoment(1) && u.State.Stock.Qty(Catalog.HotDog) == 48 && Near(u.State.Stock.AvgQuality(Catalog.HotDog), 2.0, 1e-9)
                && Near(dirtyBefore - u.State.Clean.Score, 3.0 * Balance.Clean.StandDirtFactor, 1e-9) && Near(u.Cash, cashU, 1e-9) && u.State.UsedBadBatchDay == 10 && u.SupplierPoints("bulk") == 60,
                u.State.Stock.Qty(Catalog.HotDog) + " / " + F(u.State.Stock.AvgQuality(Catalog.HotDog)) + " / " + F(dirtyBefore - u.State.Clean.Score));

            Simulation lowq = BadMorning(23503, out notes, 0, "bulk_soda", 1);
            lowq.State.Stock.Get(Catalog.Soda).Qty = 0;
            lowq.StartNextDay();
            lowq.ChooseMoment(1);
            Check("...stars never go below 1 and a Select line comes in at its tier minus one (a 3-star soda case is 2)", Near(lowq.State.Stock.AvgQuality(Catalog.Soda), 2.0, 1e-9), F(lowq.State.Stock.AvgQuality(Catalog.Soda)));

            // 3. ask for a discount
            Simulation d = BadMorning(23504, out notes, 100);
            double cash0 = d.Cash;
            d.StartNextDay();
            double cashD = d.Cash;
            Check("Ask for a discount: half the line back ($30), a quarter of the portions thrown out (12 of 48, counted as waste), the other 36 at normal quality, -50 points",
                d.ChooseMoment(2) && Near(d.Cash - cashD, 30, 1e-9) && d.State.Stock.Qty(Catalog.HotDog) == 36 && Near(d.State.Stock.AvgQuality(Catalog.HotDog), 3.0, 1e-9)
                && d.Stats.Tossed == 12 && d.Stats.TossedCost > 0 && d.SupplierPoints("bulk") == 100 + 60 - 50 && d.State.UsedBadBatchDay == 0,
                d.State.Stock.Qty(Catalog.HotDog) + " / " + d.Stats.Tossed + " / " + d.SupplierPoints("bulk"));
            RunDay(d, null);
            Check("...the report says what happened and the waste shows in the thrown-out count", d.LastReport.SuppliersLine.Contains("Bad batch from Bulk Foods Co.: got $30.00 back, 12 thrown out.") && d.LastReport.Tossed >= 12, d.LastReport.SuppliersLine);

            Simulation z = BadMorning(23505, out notes, 20);
            z.StartNextDay();
            z.ChooseMoment(2);
            Check("...points never go below 0 (20 + 60 - 50 stays, and 10 - 50 would be 0)", z.SupplierPoints("bulk") == 30, z.SupplierPoints("bulk") + "");
            Simulation z2 = BadMorning(23506, out notes, 0, "bulk_hotdog", 1);
            z2.State.Suppliers.Get("bulk").Points = 0;
            z2.StartNextDay();
            z2.State.Suppliers.Get("bulk").Points = 10;
            z2.ChooseMoment(2);
            Check("...really clamped at 0", z2.SupplierPoints("bulk") == 0, z2.SupplierPoints("bulk") + "");

            // a level drops quietly when the discount costs the points
            Simulation lv = BadMorning(23507, out notes, 1500, "butcher_hotdog", 1);
            lv.StartNextDay();
            int levelBefore = lv.SupplierLevel("butcher");
            int noticesBefore = notes.Count;
            lv.ChooseMoment(2);
            bool quiet = true;
            for (int i = noticesBefore; i < notes.Count; i++) if (notes[i].Contains("counts you as")) quiet = false;
            Check("Losing points can lower the level (Valued -> Regular) without a notice", levelBefore == 2 && lv.SupplierLevel("butcher") == 1 && lv.State.Suppliers.Get("butcher").Level == 1 && quiet, levelBefore + " -> " + lv.SupplierLevel("butcher"));

            // survives a save and load of the morning
            Simulation sv = BadMorning(23508, out notes);
            sv.StartNextDay();
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sv);
            string json = mem.Read("slot1");
            Simulation ld = svc.Load("slot1");
            Moment a = sv.PendingMoment, b = ld.PendingMoment;
            Check("The morning save has the waiting bad batch and loading it shows the same moment again",
                json.Contains("\"pendingBad\"") && b != null && a != null && b.Id == a.Id && b.Title == a.Title && b.Text == a.Text && b.Options.Count == 3 && b.Options[0].Detail == a.Options[0].Detail && b.Options[2].Detail == a.Options[2].Detail,
                b == null ? "no moment" : b.Title);
            Check("...the held-back stock is still not on the shelf, the cash and points are the same, and the game still waits",
                ld.State.Stock.Qty(Catalog.HotDog) == 0 && Near(ld.Cash, sv.Cash, 1e-9) && ld.SupplierPoints("bulk") == sv.SupplierPoints("bulk") && Near(ld.Clock.Minute, ld.Clock.OpenMinute, 1e-9) && ld.PendingMoment != null, "");
            ld.ChooseMoment(0);
            Check("...and answering after the load works the same (refund)", Near(ld.Cash, sv.Cash + 60, 1e-9), F(ld.Cash));
        }

        // ------------------------------------------------------------------ saves

        private static void CheckMorningLinesAndRefundText()
        {
            // a level-up at the overnight delivery reaches the morning's day report, also after a load of that morning
            Simulation lu = LoySim(23611, 2, 9);
            lu.State.Suppliers.Get("butcher").Points = 1490;
            lu.SetPacks("butcher_hotdog", 1);   // 18 dollars = 36 points (local, 2 per $1): 1526, Valued
            lu.StartNextDay();
            Check("A level-up at the overnight delivery is in this morning's Stats", lu.Stats.SupplierLines.Exists(delegate (string x) { return x == "Local butcher is now Valued."; }), string.Join(" | ", lu.Stats.SupplierLines.ToArray()));
            SaveService luSvc = new SaveService(new MemorySaveStore(), delegate { return "2026-12-08T10:00:00Z"; });
            luSvc.Save("slot1", lu);
            Simulation luLoaded = luSvc.Load("slot1");
            Check("...and still after loading the morning (the day report line is not lost)", luLoaded.Stats.SupplierLines.Exists(delegate (string x) { return x == "Local butcher is now Valued."; }), string.Join(" | ", luLoaded.Stats.SupplierLines.ToArray()));
            RunDay(luLoaded, null);
            Check("...and the day report shows the Suppliers line after a load", luLoaded.LastReport.SuppliersLine == "Suppliers: Local butcher is now Valued.", luLoaded.LastReport.SuppliersLine);

            // the refund the moment promises is the refund that is paid, to the cent, for every product, level and pack count
            int tested = 0, mismatches = 0;
            string[] prods = { "bulk_hotdog", "butcher_burger", "corner_soda", "bakery_buns", "dairy_cocoa", "roaster_beans" };
            int[] pts = { 0, 1500 };
            uint seed = 23620;
            for (int pi = 0; pi < prods.Length; pi++)
            {
                for (int k = 0; k < pts.Length; k++)
                {
                    for (int packs = 1; packs <= 3; packs += 2)
                    {
                        seed++;
                        List<string> notes;
                        Simulation s = BadMorning(seed, out notes, pts[k], prods[pi], packs);
                        double before = s.Cash;
                        s.StartNextDay();
                        Moment m = s.PendingMoment;
                        if (m == null || m.Id != MomentIds.BadBatch) continue;
                        double cashBefore = s.Cash;
                        s.ChooseMoment(2);
                        double refund = s.Cash - cashBefore;
                        tested++;
                        if (!m.Options[2].Detail.StartsWith(Wallet.Money(refund) + " back", StringComparison.Ordinal)) mismatches++;
                    }
                }
            }
            Check("The discount option's text names the same refund that is paid (" + tested + " bad batches tried)", tested >= 10 && mismatches == 0, "mismatches " + mismatches);
        }

        private static void CheckLoyaltySaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            Simulation sim = LoySim(23601, 2, 9);
            sim.State.Suppliers.Get("bulk").Points = 1650;
            sim.State.Suppliers.Get("bakery").Points = 4100;
            sim.State.Suppliers.Get("bakery").Level = 3;
            sim.SetPacks("bulk_hotdog", 1); sim.SetTier("bulk_hotdog", 1);
            sim.SetPacks("butcher_burger", 1);
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Suppliers save: save -> load -> save gives identical JSON, with a suppliers block", json1 == json2 && json1.Contains("\"suppliers\"") && json1.Contains("\"lastTiers\"") && json1.Contains("\"lastOrderDay\""), "");
            Check("Load keeps points, order days, the remembered level and the tiers of the last order (reorder last works after loading)",
                loaded.SupplierPoints("bulk") == sim.SupplierPoints("bulk") && loaded.SupplierPoints("bakery") == 4100 && loaded.State.Suppliers.Get("bakery").Level == 3
                && loaded.State.Suppliers.Get("bulk").LastOrderDay == 9 && loaded.State.Suppliers.LastTiers.ContainsKey("bulk_hotdog") && loaded.State.Suppliers.LastTiers["bulk_hotdog"] == 1, "");

            Simulation fresh = FreshSim(23602);
            SaveService svc3 = new SaveService(new MemorySaveStore(), fixedTime);
            svc3.Save("slot1", fresh);
            Check("A default suppliers state writes no suppliers block (no version bump)", !((MemorySaveStore)GetStore(svc3)).Read("slot1").Contains("\"suppliers\"") && fresh.State.Suppliers.IsDefault, "");

            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without a suppliers block: 0 points everywhere, nothing pending, no moment", oldSim.SupplierPoints("bulk") == 0 && oldSim.State.Suppliers.Pending == null && oldSim.PendingMoment == null && oldSim.State.UsedBadBatchDay == 0, "");

            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"chaptersCompleted\":2,\"suppliers\":{\"bySupplier\":{"
                + "\"bulk\":{\"points\":-40,\"lastOrderDay\":-3,\"lastBadDay\":-1,\"level\":9},\"butcher\":{\"points\":450,\"level\":3},\"nobody\":{\"points\":999}},"
                + "\"lastTiers\":{\"bulk_hotdog\":1,\"farm_fries\":7,\"nothing\":1,\"bulk_soda\":-2},"
                + "\"pendingBad\":{\"product\":\"nothing\",\"packs\":2,\"tier\":0,\"paid\":10}}}}";
            Simulation s1 = Simulation.FromSave(svc.FromJson(silly).State);
            Check("Silly suppliers block: negative points and days fixed to 0, the level cannot be above the points, unknown suppliers dropped",
                s1.SupplierPoints("bulk") == 0 && s1.State.Suppliers.Get("bulk").LastOrderDay == 0 && s1.State.Suppliers.Get("bulk").LastBadDay == 0 && s1.State.Suppliers.Get("bulk").Level == 0
                && s1.SupplierPoints("butcher") == 450 && s1.State.Suppliers.Get("butcher").Level == 1 && !s1.State.Suppliers.By.ContainsKey("nobody"), s1.State.Suppliers.Get("butcher").Level + "");
            Check("...unknown products and tiers dropped (only the valid tier stays), a pending line for an unknown product is forgotten and no moment opens",
                s1.State.Suppliers.LastTiers.Count == 1 && s1.State.Suppliers.LastTiers["bulk_hotdog"] == 1 && s1.State.Suppliers.Pending == null && s1.PendingMoment == null, s1.State.Suppliers.LastTiers.Count + "");

            string silly2 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"suppliers\":{\"pendingBad\":{\"product\":\"bulk_hotdog\",\"packs\":99,\"tier\":5,\"paid\":10}}}}";
            Simulation s2 = Simulation.FromSave(svc.FromJson(silly2).State);
            Check("A pending line with an unknown tier is dropped", s2.State.Suppliers.Pending == null, "");
            string silly3 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"suppliers\":{\"pendingBad\":{\"product\":\"butcher_hotdog\",\"packs\":99,\"tier\":0,\"paid\":-5}}}}";
            Simulation s3 = Simulation.FromSave(svc.FromJson(silly3).State);
            Check("A pending line with a negative price is dropped", s3.State.Suppliers.Pending == null, "");
            string silly4 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"suppliers\":{\"pendingBad\":{\"product\":\"butcher_hotdog\",\"packs\":99,\"tier\":0,\"paid\":18}}}}";
            Simulation s4 = Simulation.FromSave(svc.FromJson(silly4).State);
            Check("A pending line with too many packs is cut to the order limit and still opens the moment", s4.State.Suppliers.Pending != null && s4.State.Suppliers.Pending.Packs == Balance.Stock.MaxPacksPerProduct && s4.PendingMoment != null && s4.PendingMoment.Id == MomentIds.BadBatch, "");
        }

        // ------------------------------------------------------------------ bot

        private static void CheckLoyaltyBot()
        {
            int bestLevel = 0; bool broke = false, nan = false; int bad = 0; int[] answers = new int[3];
            int bulkPointsMin = int.MaxValue;
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 6151);
                sim.State.ChaptersCompleted = 2;
                sim.State.Tutorial.On = false;   // the bot never does the tutorial steps; bad batches wait for it to end
                BotState bot = new BotState();
                for (int d = 1; d <= 30; d++)
                {
                    if (sim.PendingMoment != null && sim.PendingMoment.Id == MomentIds.BadBatch) { int k = bad % 3; answers[k]++; bad++; sim.ChooseMoment(k); }
                    RunBotDay(sim, bot);
                    if (double.IsNaN(sim.Cash)) nan = true;
                    if (sim.IsGameOver) { broke = true; break; }
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
                bestLevel = Math.Max(bestLevel, sim.SupplierLevel("bulk"));
                bulkPointsMin = Math.Min(bulkPointsMin, sim.SupplierPoints("bulk"));
            }
            Console.WriteLine("Loyalty bot: Bulk Foods level " + bestLevel + " after 30 nights, lowest bulk points " + bulkPointsMin + ", " + bad + " bad batches answered (" + answers[0] + "/" + answers[1] + "/" + answers[2] + ")");
            Check("30-day bot that orders every night reaches at least Regular with Bulk Foods in every run (lowest " + bulkPointsMin + " points)", bulkPointsMin >= 400, bulkPointsMin + "");
            Check("...never goes bankrupt, no NaN, and it met bad batches and answered them with all three choices (" + bad + ")", !broke && !nan && bad > 0 && answers[0] > 0 && answers[1] > 0 && answers[2] > 0, bad + "");
        }
    }
}
