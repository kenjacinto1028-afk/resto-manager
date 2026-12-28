using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 6.13 (Trends). See docs/specs/6.13-trends.md, section 4.</summary>
    internal static partial class Program
    {
        private static void CheckTrends()
        {
            CheckTrendsPlayedDay();
            CheckTrendsPlaces();
            CheckTrendsRanges();
            CheckTrendsTips();
            CheckTrendsSameDay();
            CheckTrendsSaves();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A made-up quiet day: 100 guests, $500 sales, five dishes, open 9 to 17, nothing wrong.</summary>
        private static TrendDay TrDay(int day, string place = "office")
        {
            TrendDay d = new TrendDay { Day = day, Place = place, Profit = 200, Sales = 500, Served = 100, Rating = 4, OpenHour = 9, CloseHour = 17 };
            for (int h = 9; h < 17; h++) d.ServedByHour[h] = 12;
            foreach (string id in new[] { Catalog.HotDog, Catalog.Soda, Catalog.Fries, Catalog.Burger })
                d.Dishes[id] = new TrendDish { Sold = 20, Price = 5, Cost = 1 };
            d.Dishes[Catalog.Lemonade] = new TrendDish { Sold = 20, Price = 5, Cost = 1 };
            return d;
        }

        private static TrendBook TrBook(int days, Action<TrendDay, int> change = null)
        {
            TrendBook b = new TrendBook();
            for (int i = 0; i < days; i++)
            {
                TrendDay d = TrDay(i + 1);
                if (change != null) change(d, i);
                b.Add(d);
            }
            return b;
        }

        private static List<TrendTip> TrTips(Action<TrendDay, int> change, int days = 7) { return TrBook(days, change).Tips("office"); }
        private static TrendTip TrTip(List<TrendTip> tips, string rule) { return tips.FirstOrDefault(t => t.Rule == rule); }
        private static string TrShow(List<TrendTip> tips) { return string.Join(" | ", tips.Select(t => t.Rule + " " + F(t.Cost) + " " + t.Text)); }

        // ------------------------------------------------------------------ a real day

        private static void CheckTrendsPlayedDay()
        {
            Simulation s = Simulation.NewGame(61301);
            s.State.Tutorial.On = false;
            s.State.Wallet.Cash = 2000;
            s.State.Ledger.OpenCash = 2000;
            Check("6.13: a new game has an empty book", s.State.Trends.Days.Count == 0, "");
            s.State.Stock.Receive(Catalog.HotDog, 60, 3, 60);
            s.State.Stock.Receive(Catalog.Soda, 60, 3, 15);
            s.BuyUpgrade(Catalog.UpSign);   // a one-off purchase during the day
            SiRun(s);
            DayReport r = s.LastReport;
            Check("6.13: one entry at midnight, for today and this place", s.State.Trends.Days.Count == 1 && s.State.Trends.Days[0].Day == r.Day && s.State.Trends.Days[0].Place == "corner", "");
            TrendDay d = s.State.Trends.Days[0];
            Check("6.13: guests per hour add up to the guests served", d.ServedByHour.Sum() == r.Served && d.Served == r.Served && r.Served > 0, d.ServedByHour.Sum() + " / " + r.Served);
            Check("6.13: lost guests per hour add up to line and table losses", d.LostByHour.Sum() == r.LeftInLine + r.LineTooLong + s.Stats.GuestsNoTable && d.LostLine == r.LeftInLine + r.LineTooLong,
                d.LostByHour.Sum() + " / " + (r.LeftInLine + r.LineTooLong));
            bool same = r.SoldByItem.Count > 0;
            foreach (KeyValuePair<string, int> kv in r.SoldByItem) same = same && d.Dishes.ContainsKey(kv.Key) && d.Dishes[kv.Key].Sold == kv.Value;
            Check("6.13: the dishes match the report", same && d.Dishes.Values.Sum(x => x.Sold) == r.SoldByItem.Values.Sum(), "");
            Check("6.13: a dish keeps its price and the unit cost the Menu shows", Near(d.Dishes[Catalog.HotDog].Price, s.State.Prices.Get(Catalog.HotDog), 1e-9)
                && Near(d.Dishes[Catalog.HotDog].Cost, s.PortionCost(Catalog.Item(Catalog.HotDog)), 1e-9) && d.Dishes[Catalog.HotDog].Cost > 0, F(d.Dishes[Catalog.HotDog].Cost));
            Check("6.13: waste is what was tossed and spoiled", Near(d.Waste, r.TossedCost + r.SpoiledCost, 1e-9), F(d.Waste));
            double want = r.Sales - r.StockUsedAtCost - r.SpoiledCost - r.OtherSpending + r.ExtraIncome - r.Wages - r.LoanPayment;
            Check("6.13: profit leaves out the sign bought today", r.AdsAndEquipment > 0 && r.LoanPayment == 0 && Near(d.Profit, want, 1e-6), F(d.Profit) + " want " + F(want));
            Check("6.13: the opening hours are kept", d.OpenHour == 9 && d.CloseHour == 17, d.OpenHour + "-" + d.CloseHour);

            Ledger l = new Ledger();
            l.Reset(100);
            l.Sales = 50; l.Rush = 10; l.Equipment = 20; l.Wages = 5;
            double today = l.ProfitToday(100 + 50 - 10 - 20 - 5);
            double running = Simulation.RunningProfit(today, l.Rush, l.Equipment, 12, 3);
            Check("6.13: running profit = profit today + rush + equipment - food used - waste", Near(today, 15, 1e-9) && Near(running, 30, 1e-9), F(today) + " " + F(running));

            // a waiter's restaurant: no-table guests are counted by the hour too
            Simulation w = KResto(9460);
            foreach (PlacedItem p in w.State.Furniture.Items.Where(p => p.Def.HasSeats).ToList()) w.Sell(p.Uid);
            WStaff(w, "w1", Stations.Waiter1);
            Restock(w);
            SiRun(w);
            int noTable = w.Stats.GuestsNoTable, lost = w.Stats.GuestsNoTable + w.Stats.LeftInLine + w.Stats.LineTooLong;
            TrendDay wd = w.State.Trends.Days[w.State.Trends.Days.Count - 1];
            Check("6.13: guests without a table are lost in their hour", noTable > 0 && wd.LostTable == noTable && wd.LostByHour.Sum() == lost, "no table " + noTable + ", by hour " + wd.LostByHour.Sum() + " / " + lost);
        }

        private static void CheckTrendsPlaces()
        {
            Simulation s = SiTwo(61303);
            CNextDay(s);
            NdStock(s);
            SiRun(s);
            DayReport r = s.LastReport;
            TrendDay d = s.State.Trends.Days[s.State.Trends.Days.Count - 1];
            TrendRow row = d.Row("park");
            Check("6.13: the parked place has a row with its net, sales and rating", row != null && r.Sites.Count == 1 && Near(row.Net, r.Sites[0].Net, 1e-9) && Near(row.Sales, r.Sites[0].Sales, 1e-9)
                && Near(row.Rating, r.Sites[0].Rating, 1e-9) && row.Sales > 0, d.Rows.Count + " rows");
            double total = r.Sales + r.SiteSales - r.Wages - r.SiteWages - r.Rent - r.SiteRent - r.Upkeep - r.SiteFood - r.StockUsedAtCost - r.SpoiledCost - r.OtherSpending + r.ExtraIncome - r.AppFees - r.LoanPayment;
            Check("6.13: profit of all places", r.LoanPayment == 0 && Near(d.Profit, total, 1e-6), F(d.Profit) + " want " + F(total));
            double own = r.Sales - r.Wages - r.Rent - r.StockUsedAtCost - r.SpoiledCost - r.OtherSpending + r.ExtraIncome - r.AppFees;
            Check("6.13: your place + the others = the total", Near(d.OwnProfit + row.Net, d.Profit, 1e-9) && Near(d.OwnProfit, own, 1e-6), F(d.OwnProfit) + " want " + F(own));

            Simulation st = CMove(61304, "office", true, new[] { "s1" }, x => CPerson(x, "s1"));
            st.State.City.StandHistory.Clear(); st.State.City.RecordStandDay(200);
            NdStock(st);
            SiRun(st);
            TrendDay sd = st.State.Trends.Days[st.State.Trends.Days.Count - 1];
            Check("6.13: the stand's own income is not your restaurant's profit", st.LastReport.StandSales > 0 && st.Stats.StandPay > 0 && Near(sd.Side, st.LastReport.StandSales - st.Stats.StandPay + st.LastReport.FranchiseFees, 1e-9)
                && Near(sd.OwnProfit, sd.Profit - sd.Side, 1e-9), F(sd.Side) + " / " + F(st.LastReport.StandSales));

            Check("6.13: the stars lost by topic (6.11) reach the book", st.Stats.StarsLost.Count > 0 && sd.StarsLost.Count == st.Stats.StarsLost.Count && st.Stats.StarsLost.All(kv => Near(sd.StarsLost[kv.Key], kv.Value, 1e-9)), sd.StarsLost.Count + " topics");

            TrendDay h = TrDay(1);
            h.Profit = 300; h.Side = 40;
            h.Rows.Add(new TrendRow { Place = "park", Net = 100, Sales = 180, Rating = 3.5 });
            h.Rows.Add(new TrendRow { Place = "uni", Net = -20 });
            double v;
            Check("6.13: hand-made day: own = total - others - stand and fees", Near(h.OwnProfit, 180, 1e-9), F(h.OwnProfit));
            Check("6.13: a parked place has profit, sales and rating only", TrendBook.TryValue(h, "park", TrendMetric.Profit, out v) && v == 100 && TrendBook.TryValue(h, "park", TrendMetric.Rating, out v) && v == 3.5
                && !TrendBook.TryValue(h, "park", TrendMetric.Guests, out v) && !TrendBook.TryValue(h, "park", TrendMetric.Waste, out v), "");
            Check("6.13: a closed parked place is a gap for sales and rating, but its rent is a loss", !TrendBook.TryValue(h, "uni", TrendMetric.Sales, out v) && !TrendBook.TryValue(h, "uni", TrendMetric.Rating, out v)
                && TrendBook.TryValue(h, "uni", TrendMetric.Profit, out v) && v == -20, "");
            TrendDay shut = new TrendDay { Day = 2, Place = "office" };
            Check("6.13: a day that never opened is a gap, not a zero", !TrendBook.TryValue(shut, "", TrendMetric.Guests, out v) && !TrendBook.TryValue(shut, "", TrendMetric.Profit, out v), "");
        }

        // ------------------------------------------------------------------ ranges

        private static void CheckTrendsRanges()
        {
            TrendBook b = TrBook(70, (d, i) => { d.Profit = d.Day; d.Served = d.Day; d.Rating = d.Day % 2 == 0 ? 4 : 0; d.Waste = 1; });
            Check("6.13: at most 56 days, the oldest dropped", b.Days.Count == 56 && b.Days[0].Day == 15 && b.LastDay == 70, b.Days.Count + " from " + b.Days[0].Day);
            b.Add(TrDay(70));
            Check("6.13: a day is kept once", b.Days.Count == 56 && b.LastDay == 70, "");
            b = TrBook(70, (d, i) => { d.Profit = d.Day; d.Served = d.Day; d.Rating = d.Day % 2 == 0 ? 4 : 0; d.Waste = 1; });
            List<TrendDay> week = b.TrendDays(TrendRange.Week), season = b.TrendDays(TrendRange.Season), year = b.TrendDays(TrendRange.Year);
            Check("6.13: 7 days, the season so far, the last 56 days", week.Count == 7 && week[0].Day == 64 && season.Count == 14 && season[0].Day == 57 && year.Count == 56, week.Count + " " + season.Count + " " + year.Count);
            TrendTotals t = b.Totals(TrendRange.Week, "");
            Check("6.13: totals and the 7 days before", t.Profit == 469 && t.Guests == 469 && t.Waste == 7 && t.Before != null && t.Before.Profit == 420 && t.Before.Waste == 7, F(t.Profit) + " " + (t.Before == null ? "-" : F(t.Before.Profit)));
            Check("6.13: the rating is averaged over rated days", Near(t.Rating, 4, 1e-9) && t.RatedDays == 4, F(t.Rating));
            TrendTotals st = b.Totals(TrendRange.Season, "");
            Check("6.13: the season compares with as many days before it", st.Before != null && st.Before.Profit == Enumerable.Range(43, 14).Sum(), "");
            Check("6.13: no comparison without the data", b.Totals(TrendRange.Year, "").Before == null && TrBook(10).Totals(TrendRange.Week, "").Before == null && TrBook(14).Totals(TrendRange.Week, "").Before != null, "");

            List<TrendPoint> days = b.Series(TrendRange.Week, "", TrendMetric.Profit);
            Check("6.13: a column per day", days.Count == 7 && days[0].FirstDay == 64 && days[0].Value == 64 && days[6].Value == 70, "");
            List<TrendPoint> weeks = b.Series(TrendRange.Year, "", TrendMetric.Profit), stars = b.Series(TrendRange.Year, "", TrendMetric.Rating);
            Check("6.13: the Year range has a column per week, summed", weeks.Count == 8 && weeks[0].FirstDay == 15 && weeks[0].LastDay == 21 && weeks[0].Value == 126 && weeks[7].LastDay == 70, weeks.Count + " " + F(weeks[0].Value));
            Check("6.13: the rating per week is an average of rated days", stars.Count == 8 && Near(stars[0].Value, 4, 1e-9), F(stars[0].Value));
            TrendBook gap = TrBook(3);
            gap.Add(TrDay(6));
            List<TrendPoint> g = gap.Series(TrendRange.Week, "", TrendMetric.Guests);
            Check("6.13: a missing day is a gap", g.Count == 6 && g[2].Has && !g[3].Has && !g[4].Has && g[5].Has, "");

            TrendBook two = TrBook(6, (d, i) => { if (i >= 3) d.Place = "park"; });
            Check("6.13: the places in the data", two.Places().SequenceEqual(new[] { "office", "park" }), string.Join(",", two.Places()));
            Check("6.13: dishes of one place only", two.Dishes(TrendRange.Week, "park").Sum(x => x.Sold) == 300 && two.Dishes(TrendRange.Week, "").Sum(x => x.Sold) == 600, "");
            TrendBook dishes = TrBook(3, (d, i) => { d.Dishes[Catalog.HotDog].Cost = 3; d.Dishes[Catalog.Soda].Price = 9; });
            List<TrendDishRow> rows = dishes.Dishes(TrendRange.Week, "");
            TrendDishRow dog = rows.First(x => x.Id == Catalog.HotDog), soda = rows.First(x => x.Id == Catalog.Soda);
            Check("6.13: earned = sold x (price - cost), each, cost share", dog.Sold == 60 && Near(dog.Earned, 120, 1e-9) && Near(dog.Each, 2, 1e-9) && Near(dog.CostShare, 0.6, 1e-9), F(dog.Earned));
            Check("6.13: best and worst dish", soda.Best && dog.Worst && rows.Count(x => x.Best) == 1 && rows.Count(x => x.Worst) == 1 && rows[0].Id == Catalog.Soda, "");
            TrendHourStats hours = TrBook(4, (d, i) => { d.LostByHour[13] = i; if (i == 0) d.CloseHour = 12; }).Hours(TrendRange.Week, "");
            Check("6.13: hours are an average day", hours.Days == 4 && Near(hours.Served[9], 12, 1e-9) && Near(hours.Lost[13], 1.5, 1e-9) && hours.OpenDays[9] == 4 && hours.OpenDays[13] == 3, F(hours.Lost[13]));
        }

        // ------------------------------------------------------------------ tips

        private static void CheckTrendsTips()
        {
            Check("6.13 tips: a good week has none", TrTips(null).Count == 0, TrShow(TrTips(null)));
            Action<TrendDay, int> line = (d, i) => { d.Served = 90; d.LostLine = 6; d.LostTable = 4; d.LostByHour[13] = 8; d.LostByHour[12] = 2; };
            TrendTip t = TrTip(TrTips(line), "line");
            Check("6.13 tips: line at 10%", t != null && t.Text == "70 guests gave up on the line this week, most around 13:00. Add people then." && t.Window == "staff" && t.Tab == "hours" && Near(t.Cost, 70 * 500.0 / 90, 1e-6), t == null ? "-" : t.Text);
            Check("6.13 tips: silent just below", TrTip(TrTips((d, i) => { d.Served = 91; d.LostLine = 6; d.LostTable = 4; }), "line") == null, "");
            t = TrTip(TrTips((d, i) => { d.Served = 95; d.LostSoldOut = 5; }), "soldout");
            Check("6.13 tips: sold out at 5%", t != null && t.Text == "35 guests found something sold out. Order more." && t.Window == "stock", t == null ? "-" : t.Text);
            Check("6.13 tips: sold out silent below", TrTip(TrTips((d, i) => { d.Served = 96; d.LostSoldOut = 5; }), "soldout") == null, "");
            t = TrTip(TrTips((d, i) => d.Waste = 40), "waste");
            Check("6.13 tips: waste at 8% of sales", t != null && t.Text == "You threw away " + Wallet.Money(280) + " of food. Order or prep less." && t.Window == "stock" && Near(t.Cost, 280, 1e-9), t == null ? "-" : t.Text);
            Check("6.13 tips: waste silent below", TrTip(TrTips((d, i) => d.Waste = 39.9), "waste") == null, "");

            Func<double, int, TrendTip> thin = (cost, sold) => TrTip(TrTips((d, i) => { foreach (TrendDish x in d.Dishes.Values) x.Sold = 3; d.Dishes[Catalog.Burger].Cost = cost; d.Dishes[Catalog.Burger].Sold = i == 0 ? sold : 0; }), "thin");
            t = thin(2.26, 10);
            Check("6.13 tips: thin dish", t != null && t.Text == Catalog.Item(Catalog.Burger).Name + " costs " + Wallet.Money(2.26) + " and sells for " + Wallet.Money(5) + ". Raise the price." && t.Window == "menu" && t.Tab == "prices", t == null ? "-" : t.Text);
            Check("6.13 tips: thin silent at 45% and under 10 sold", thin(2.25, 10) == null && thin(2.26, 9) == null, "");

            Func<int, TrendTip> slow = n => TrTip(TrTips((d, i) => d.Dishes[Catalog.Lemonade].Sold = i == 0 ? n : 0), "slow");
            t = slow(11);
            Check("6.13 tips: slow dish under 2%", t != null && t.Text == "Almost nobody orders " + Catalog.Item(Catalog.Lemonade).Name + ". Switch it off or make it cheaper." && t.Window == "menu", t == null ? "-" : t.Text);
            Check("6.13 tips: slow silent at 2%", slow(12) == null, "");
            Check("6.13 tips: slow needs 5 dishes on the menu", TrTip(TrTips((d, i) => { d.Dishes.Remove(Catalog.Burger); d.Dishes[Catalog.Lemonade].Sold = 0; }), "slow") == null, "");
            Check("6.13 tips: slow needs the dish on the menu every day", TrTip(TrTips((d, i) => { if (i == 2) d.Dishes.Remove(Catalog.Lemonade); else d.Dishes[Catalog.Lemonade].Sold = 0; }), "slow") == null, "");

            t = TrTip(TrTips((d, i) => d.ServedByHour[16] = i == 0 ? 6 : 0), "quiet");
            Check("6.13 tips: quiet last hour", t != null && t.Text == "Hardly anyone comes at 16:00. Close earlier." && t.Window == "staff" && t.Tab == "hours", t == null ? "-" : t.Text);
            Check("6.13 tips: quiet silent at 1 an hour", TrTip(TrTips((d, i) => d.ServedByHour[16] = i == 0 ? 7 : 0), "quiet") == null && TrTip(TrTips((d, i) => d.ServedByHour[16] = 1), "quiet") == null, "");
            t = TrTip(TrTips((d, i) => d.ServedByHour[9] = 0), "quiet");
            Check("6.13 tips: quiet first hour", t != null && t.Text == "Hardly anyone comes at 09:00. Open later.", t == null ? "-" : t.Text);
            Check("6.13 tips: a closed last day does not hide a quiet hour", TrTip(TrTips((d, i) => { d.ServedByHour[16] = 0; if (i == 6) { d.OpenHour = 0; d.CloseHour = 0; d.Served = 0; Array.Clear(d.ServedByHour, 0, 24); } }), "quiet") != null, "");
            Check("6.13 tips: a quiet hour in the middle is left alone", TrTip(TrTips((d, i) => d.ServedByHour[12] = 0), "quiet") == null, "");
            Func<int, TrendTip> late = n => TrTip(TrTips((d, i) => { d.CloseHour = i >= 7 - n ? 18 : 17; d.ServedByHour[17] = 0; }), "quiet");
            Check("6.13 tips: a quiet hour needs 3 open days", late(3) != null && late(2) == null, "");

            Action<TrendDay, int> grumpy = (d, i) => { d.Rating = 3.4; d.StarsLost["price"] = 3; d.StarsLost["clean"] = 1; };
            t = TrTip(TrTips(grumpy), "stars");
            Check("6.13 tips: low stars name the biggest topic", t != null && t.Text == "Your prices cost you the most stars." && t.Window == "menu", t == null ? "-" : t.Text);
            Check("6.13 tips: low stars silent at 3.5 and without the data", TrTip(TrTips((d, i) => { d.Rating = 3.5; d.StarsLost["price"] = 3; }), "stars") == null && TrTip(TrTips((d, i) => d.Rating = 3), "stars") == null, "");
            foreach (string[] want in new[] { new[] { "wait", "staff", "hours" }, new[] { "food", "stock", "onhand" }, new[] { "clean", "staff", "team" }, new[] { "place", "shop", "" } })
            {
                t = TrTip(TrTips((d, i) => { d.Rating = 3; d.StarsLost[want[0]] = 2; d.StarsLost["other"] = 9; }), "stars");
                Check("6.13 tips: stars lost to " + want[0] + " opens " + want[1], t != null && t.Window == want[1] && t.Tab == want[2], t == null ? "-" : t.Text);
            }

            Check("6.13 tips: need 3 days of data", TrTips(line, 2).Count == 0 && TrTips(line, 3).Count == 1 && !TrBook(2).HasTipData("office") && TrBook(3).HasTipData("office"), "");
            Check("6.13 tips: only the last 7 days", TrBook(14, (d, i) => { if (i < 7) d.Waste = 400; }).Tips("office").Count == 0, "");
            Check("6.13 tips: none for a place you did not work in", TrBook(7, line).Tips("park").Count == 0, "");

            List<TrendTip> wait = TrTips((d, i) => { line(d, i); d.Rating = 3; d.StarsLost["wait"] = 2; });
            Check("6.13 tips: line and waiting stars are one tip, the larger", wait.Count == 1 && wait[0].Cause == "wait" && wait[0].Rule == "line", TrShow(wait));
            List<TrendTip> bigWait = TrTips((d, i) => { d.Served = 40; d.Sales = 2000; d.LostLine = 5; d.Rating = 1; d.StarsLost["wait"] = 2; });
            Check("6.13 tips: ...also when the stars tip is larger", bigWait.Count == 1 && bigWait[0].Rule == "stars", TrShow(bigWait));
            List<TrendTip> all = TrTips((d, i) => { line(d, i); d.LostSoldOut = 6; d.Waste = 200; d.ServedByHour[16] = 0; d.Dishes[Catalog.Burger].Cost = 4; d.Rating = 3; d.StarsLost["price"] = 2; });
            bool sorted = true;
            for (int i = 1; i < all.Count; i++) sorted = sorted && all[i - 1].Cost >= all[i].Cost;
            Check("6.13 tips: at most 3, largest first, no cause twice", all.Count == 3 && sorted && all.Select(x => x.Cause).Distinct().Count() == 3 && all[0].Rule == "waste", TrShow(all));
            Check("6.13 tips: no em-dashes", all.All(x => x.Text.IndexOf('\u2014') < 0), "");
        }

        // ------------------------------------------------------------------ the book changes nothing

        private static string TrPlay(bool off, out int kept)
        {
            Simulation s = Simulation.NewGame(61305);
            s.State.Trends.Off = off;
            BotState bot = new BotState();
            string trace = "";
            for (int day = 0; day < 6 && !s.IsGameOver; day++)
            {
                RunBotDay(s, bot);
                trace += F(s.Cash) + " " + s.LastReport.Served + " " + s.State.Rng.State + " " + F(s.State.Reputation) + "; ";
                if (s.IsGameOver) break;
                BotRestock(s, bot);
                if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); }
                trace += F(s.Cash) + " " + s.State.Rng.State + "; ";
            }
            kept = s.State.Trends.Days.Count;
            return trace;
        }

        private static void CheckTrendsSameDay()
        {
            int with, without;
            string a = TrPlay(false, out with), b = TrPlay(true, out without);
            Check("6.13: days play out the same with and without the book", a == b && with > 1 && without == 0, with + " / " + without);
        }

        // ------------------------------------------------------------------ save

        private static string TrBlock(SaveState s) { return s.Trends == null ? "" : s.Trends.ToString(Newtonsoft.Json.Formatting.None); }

        private static TrendBook TrLoad(string trends, int day = 100)
        {
            Simulation s = Simulation.NewGame(61306);
            s.State.Day = day;
            string json = SiNow(s);
            int at = json.IndexOf('{', json.IndexOf("\"state\"", StringComparison.Ordinal)) + 1;
            return SiLoad(json.Insert(at, "\"trends\":" + trends + ",")).State.Trends;
        }

        private static void CheckTrendsSaves()
        {
            Simulation s = Simulation.NewGame(61307);
            Check("6.13 save: no block while the book is empty", !SiNow(s).Contains("\"trends\""), "");
            Check("6.13 save: an old save starts empty", SiLoad(SiNow(s)).State.Trends.Days.Count == 0, "");

            s.State.Day = 57;
            for (int i = 1; i <= 56; i++)
            {
                TrendDay d = TrDay(i);
                d.Waste = 1.25; d.LostLine = 2; d.LostRival = 1; d.LostByHour[13] = 3; d.Side = 4;
                d.StarsLost["wait"] = 1.5;
                d.Rows.Add(new TrendRow { Place = "park", Net = -12.5, Sales = 0, Rating = 0 });
                d.Rows.Add(new TrendRow { Place = "uni", Net = 101.25, Sales = 240, Rating = 4.2 });
                s.State.Trends.Add(d);
            }
            string json = SiNow(s);
            TrendBook back = SiLoad(json).State.Trends;
            SaveState x = new SaveState(), y = new SaveState();
            s.State.Save(x);
            SiLoad(json).State.Save(y);
            Check("6.13 save: round trip", back.Days.Count == 56 && TrBlock(x) == TrBlock(y) && back.Days[0].Profit == 200 && back.Days[0].ServedByHour.Sum() == 96 && back.Days[0].LostByHour[13] == 3
                && back.Days[0].Dishes[Catalog.Soda].Sold == 20 && back.Days[0].Row("park").Net == -12.5 && back.Days[0].StarsLost["wait"] == 1.5 && back.Days[0].LostRival == 1 && back.Days[0].CloseHour == 17, "");

            // a full book: a big menu, long days, four other places
            for (int i = 1; i <= 56; i++)
            {
                TrendDay d = s.State.Trends.Days[i - 1];
                d.Profit = 12345.67; d.Sales = 23456.78;
                for (int h = 0; h < 24; h++) { d.ServedByHour[h] = 100; d.LostByHour[h] = 20; }
                for (int k = 0; k < 60; k++) d.Dishes[Catalog.Items[k].Id] = new TrendDish { Sold = 120, Price = 12.25, Cost = 3.45 };
                d.Rows.Add(new TrendRow { Place = "harbor", Net = 1234.56, Sales = 2345.67, Rating = 4.25 });
                d.Rows.Add(new TrendRow { Place = "oldtown", Net = 1234.56, Sales = 2345.67, Rating = 4.25 });
            }
            SaveState full = new SaveState();
            s.State.Save(full);
            int with = System.Text.Encoding.UTF8.GetByteCount(SiNow(s));
            s.State.Trends.Days.Clear();
            int size = with - System.Text.Encoding.UTF8.GetByteCount(SiNow(s));
            Check("6.13 save: a full block is under 150 KB in the file", size > 0 && size < 150 * 1024, size / 1024 + " KB");

            Check("6.13 save: a block of the wrong kind is ignored", TrLoad("7").Days.Count == 0 && TrLoad("{\"days\":5}").Days.Count == 0 && TrLoad("\"x\"").Days.Count == 0, "");
            TrendBook bad = TrLoad("{\"days\":[null,3,{\"d\":\"x\"},{\"d\":0,\"p\":\"office\"},{\"d\":9},{\"d\":500,\"p\":\"office\"},"
                + "{\"d\":8,\"p\":\"office\",\"pr\":\"NaN\",\"s\":-5,\"r\":9,\"n\":-3,\"h\":[-1,4],\"lo\":[-2],\"di\":{\"nothing\":[1,2,3],\"soda\":[1],\"hotdog\":[2,3,1]},\"sl\":{\"wait\":-1},\"ro\":[null,{\"p\":\"park\",\"n\":5},{\"p\":\"park\",\"n\":9}]},"
                + "{\"d\":4,\"p\":\"office\",\"n\":1},{\"d\":4,\"p\":\"office\",\"n\":2}]}");
            Check("6.13 save: bad days are dropped, the rest sorted and unique", bad.Days.Count == 2 && bad.Days[0].Day == 4 && bad.Days[0].Served == 2 && bad.Days[1].Day == 8, string.Join(",", bad.Days.Select(d => d.Day)));
            TrendDay e = bad.Days.Count == 2 ? bad.Days[1] : new TrendDay();
            Check("6.13 save: bad numbers are dropped", e.Profit == 0 && e.Sales == 0 && e.Rating == 0 && e.Served == 0 && e.ServedByHour[0] == 0 && e.ServedByHour[1] == 4 && e.LostLine == 0
                && e.Dishes.Count == 1 && e.Dishes.ContainsKey(Catalog.HotDog) && e.StarsLost.Count == 0 && e.Rows.Count == 1 && e.Rows[0].Net == 5, e.Dishes.Count + " dishes");
            string many = "{\"days\":[" + string.Join(",", Enumerable.Range(1, 70).Reverse().Select(i => "{\"d\":" + i + ",\"p\":\"office\"}")) + "]}";
            TrendBook capped = TrLoad(many);
            Check("6.13 save: at most 56 days after loading, the newest", capped.Days.Count == 56 && capped.Days[0].Day == 15 && capped.LastDay == 70, capped.Days.Count + "");
        }
    }
}
