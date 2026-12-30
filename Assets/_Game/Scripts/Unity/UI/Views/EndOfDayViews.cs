using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // End-of-day window: the report, the paper, and the "Open tomorrow" footer.
    public static partial class GameWindows
    {
        private sealed class SoldRow
        {
            public string Name;
            public int Sold;
            public int Left;   // -1 = not tracked (specials)
        }

        private static void Kv(VisualElement parent, string key, string value, string tip, bool bad = false)
        {
            Label v = Ui.KeyValue(parent, key, value, tip);
            if (bad) v.AddToClassList("t-bad");
        }

        private static bool _reportAll;   // "Show everything", remembered while the game runs

        private static void BuildReport(UiCtx c, VisualElement root)
        {
            DayReport r = c.Sim.LastReport;
            if (r == null) { root.Add(Ui.Note("No report yet.")); return; }
            BuildRescueCard(c, root);   // step 1.6: Money trouble

            if (r.RedWarning != null)
            {
                VisualElement warn = Ui.Card("card-warn");
                warn.Add(Ui.Text(r.RedWarning, "t-wrap", "t-bad"));
                root.Add(warn);
            }

            VisualElement chips = Ui.Row("wrap");
            for (int i = 0; i < r.ChaptersDone.Count; i++) chips.Add(Ui.Chip("Chapter complete: " + r.ChaptersDone[i] + "!", "goals", "good"));
            for (int i = 0; i < r.GoalsReached.Count; i++) chips.Add(Ui.Chip("Goal reached: " + r.GoalsReached[i], "check", "warm"));
            for (int i = 0; i < r.Achievements.Count; i++) chips.Add(Ui.Chip("Achievement: " + ProgressCatalog.Achievement(r.Achievements[i]).Name, "star", "cool"));
            if (chips.childCount > 0) root.Add(chips);
            if (r.SkillPoints > 0) root.Add(Ui.Text(r.SkillPoints == 1 ? Simulation.SkillPointNotice : "You earned " + r.SkillPoints + " skill points. See Goals, My skills.", "t-small", "t-wrap"));   // step 5B.1
            foreach (string line in r.MasteryLines) root.Add(Ui.BoldText(line, "t-small", "t-wrap"));   // step 11.2
            foreach (string line in r.LandmarkLines) root.Add(Ui.BoldText(line, "t-small", "t-wrap"));   // step 14.0

            VisualElement top = Ui.El("two-col", "eod-cols");
            top.Add(MoneyBars(c.Sim, r));
            top.Add(GuestsChart(c, r));
            root.Add(top);
            VisualElement low = Ui.El("two-col", "eod-cols");
            low.Add(BestSellers(r));
            low.Add(Tips(c, r));
            root.Add(low);

            VisualElement all = Ui.Col();
            Button fold = null;
            fold = Ui.Btn(_reportAll ? "Hide the details" : "Show everything", () =>
            {
                _reportAll = !_reportAll;
                Ui.Show(all, _reportAll);
                Ui.SetBtnText(fold, _reportAll ? "Hide the details" : "Show everything");
            });
            Button trends = Ui.Btn("See trends", () => c.Root.Windows.Open(Trends, "overview"), "", "chart");   // step 6.13
            Tooltip.Add(trends, "How your days went, which dishes earn and when people come. Closing it brings this report back.");
            VisualElement buttons = Ui.Row();
            buttons.style.marginTop = 4;
            buttons.Add(fold);
            buttons.Add(trends);
            root.Add(buttons);
            BuildReportDetails(c, all, r);
            Ui.Show(all, _reportAll);
            root.Add(all);
        }

        // ------------------------------------------------------------------ the four cards

        private static VisualElement ReportCard(string title)
        {
            VisualElement card = Ui.Card();
            card.Add(Ui.BoldText(title, "t-big"));
            return card;
        }

        /// <summary>Only the lines that count in the day's profit, so they add up to the title.</summary>
        private static VisualElement MoneyBars(Simulation sim, DayReport r)
        {
            VisualElement card = ReportCard(r.Sites.Count > 0 ? "Where the money went, all places" : "Where the money went");
            List<KeyValuePair<string, double>> lines = new List<KeyValuePair<string, double>>();
            double sum = 0;
            System.Action<string, double> add = (name, v) => { if (System.Math.Abs(v) >= 0.005) { lines.Add(new KeyValuePair<string, double>(name, v)); sum += v; } };
            add("Sales", r.Sales);
            add("Stand sales", r.StandSales);
            add("Truck sales", r.TruckSales);
            add("Other places: sales", r.SiteSales);
            add("Franchise fees", r.FranchiseFees);
            add("Tips and fees", r.ExtraIncome);
            add("Tips", r.Tips);
            add("Friends' places", r.FriendPlaces);   // step 8.3
            add("Marco's share", r.MarcoShare);       // step 8.4
            add("Wages", -r.Wages);
            add("Rent", -r.Rent);
            add("Building upkeep", -r.Upkeep);
            add("Truck costs", -r.TruckCosts);
            add("Truck crew", -r.TruckWages);
            add("Other places: food", -r.SiteFood);
            add("Other places: wages", -r.SiteWages);
            add("Other places: rent", -r.SiteRent);
            add("Rush deliveries", -r.RushDeliveries);
            add("Ads and equipment", -r.AdsAndEquipment);
            add("App fee", -r.AppFees);
            add("Other", -r.OtherSpending);
            // after the next day has started the game no longer has that number, so the lines are added up instead
            double profit = r == _profitFor || sim.Phase != DayPhase.Open ? DayProfit() : System.Math.Round(sum, 2);
            // a loan payment counts only for its interest
            double rest = System.Math.Round(profit - sum, 2);
            add(r.LoanPayment > 0 ? "Loan interest" : "Other changes", rest);

            double most = 0.01;
            for (int i = 0; i < lines.Count; i++) most = System.Math.Max(most, System.Math.Abs(lines[i].Value));
            for (int i = 0; i < lines.Count; i++)
            {
                double v = lines[i].Value;
                VisualElement row = Ui.Row("eod-money");
                row.Add(Ui.Text(lines[i].Key, "eod-money-key"));
                VisualElement bar = Ui.Bar((float)(System.Math.Abs(v) / most), v >= 0 ? "good" : "bad");
                row.Add(bar);
                row.Add(Ui.BoldText((v >= 0 ? "+" : "\u2212") + Ui.Money(System.Math.Abs(v)), "eod-money-val", "t-right"));
                card.Add(row);
            }
            if (lines.Count == 0) card.Add(Ui.Text("No money came in or went out.", "t-small", "t-soft"));
            VisualElement total = Ui.Row("eod-total");
            total.Add(Ui.BoldText("Profit", "t-big", "grow"));
            total.Add(Ui.BoldText((profit < 0 ? "\u2212" : "") + Ui.Money(System.Math.Abs(profit)), "t-big", profit < 0 ? "t-bad" : "t-good"));
            card.Add(total);
            Label food = Ui.Text("Food used: " + Ui.Money(r.StockUsedAtCost) + ", paid when you ordered it.", "t-small", "t-soft", "t-wrap");
            Tooltip.Add(food, "Stock is paid for on the night you order it, so it is not taken off again here.");
            card.Add(food);
            if (r.RushLine.Length > 0) card.Add(Ui.Text(r.RushLine, "t-small", "t-soft", "t-wrap"));   // step 11.1
            return card;
        }

        private static VisualElement GuestsChart(UiCtx c, DayReport r)
        {
            VisualElement card = ReportCard(r.Sites.Count > 0 ? "Guests each hour in " + r.PlaceName : "Guests served each hour");
            card.Add(Ui.Text(r.Served + " of " + r.Passersby + " people who walked by", "t-small", "t-soft", "t-wrap"));
            TrendDay day = c.Sim.State.Trends.Days.Find(d => d.Day == r.Day);
            int first = 24, last = -1, most = 0;
            for (int h = 0; day != null && h < 24; h++)
            {
                if (day.ServedByHour[h] == 0 && (h < day.OpenHour || h >= day.CloseHour)) continue;
                first = System.Math.Min(first, h);
                last = h;
                most = System.Math.Max(most, day.ServedByHour[h]);
            }
            if (most == 0)
            {
                card.Add(Ui.Big3(null,
                    ("Served", () => r.Served.ToString()),
                    ("Left the line", () => r.LeftInLine.ToString()),
                    ("Line too long", () => r.LineTooLong.ToString())));
                return card;
            }
            VisualElement chart = Ui.Row("eod-hours");
            for (int h = first; h <= last; h++)
            {
                int n = day.ServedByHour[h];
                VisualElement col = Ui.Col("eod-hour");
                col.Add(Ui.BoldText(n.ToString(), "eod-hour-n"));
                VisualElement bar = Ui.El("eod-hour-bar", n * 10 >= most * 9 ? "peak" : "");
                bar.style.height = 4f + 100f * n / most;
                col.Add(bar);
                col.Add(Ui.Text(h + ":00", "eod-hour-label"));
                Tooltip.Add(col, h + ":00: " + n + " served, " + day.LostByHour[h] + " lost to the line");
                chart.Add(col);
            }
            card.Add(chart);
            return card;
        }

        private static VisualElement BestSellers(DayReport r)
        {
            VisualElement card = ReportCard("Best sellers");
            List<KeyValuePair<string, int>> sold = new List<KeyValuePair<string, int>>();
            foreach (KeyValuePair<string, int> kv in r.SoldByItem) if (kv.Value > 0) sold.Add(kv);
            sold.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
            if (sold.Count == 0) { card.Add(Ui.Text("Nothing sold today.", "t-small", "t-soft")); return card; }
            VisualElement row = Ui.Row("eod-best-row");
            for (int i = 0; i < 3; i++)
            {
                VisualElement box = Ui.Col("eod-best");
                if (i < sold.Count)
                {
                    string id = sold[i].Key;
                    box.Add(Ui.DishPic(id == Catalog.SpecialDog ? Catalog.HotDog : id == Catalog.SpecialFries ? Catalog.Fries : id));
                    box.Add(Ui.BoldText(DishName(id), "t-wrap", "t-center"));
                    box.Add(Ui.Text(sold[i].Value + " sold", "tbl-sub"));
                }
                else box.style.visibility = Visibility.Hidden;
                row.Add(box);
            }
            card.Add(row);
            return card;
        }

        /// <summary>Up to two things to fix, read only from tonight's numbers.</summary>
        private static VisualElement Tips(UiCtx c, DayReport r)
        {
            VisualElement card = ReportCard("To do better tomorrow");
            int shown = 0;
            System.Action<string, string, string, string, string> tip = (icon, title, text, button, step) =>
            {
                if (shown >= 2) return;
                shown++;
                VisualElement row = Ui.Row("eod-tip");
                VisualElement tile = Ui.El("eod-tip-tile", icon == "crate" ? "bad" : "");
                tile.Add(Ui.Icon(icon));
                row.Add(tile);
                VisualElement col = Ui.Col("grow");
                col.Add(Ui.BoldText(title, "t-wrap"));
                col.Add(Ui.Text(text, "t-small", "t-soft", "t-wrap"));
                row.Add(col);
                row.Add(Ui.Btn(button, () => GoToStep(c, step)));
                card.Add(row);
            };

            int lost = r.LeftInLine + r.LineTooLong;
            System.Action line = () =>
            {
                if (lost > 0) tip("users", "The line was too long", r.LeftInLine + " left the line and " + r.LineTooLong + " walked past it.", "Shifts", "hours");
            };
            if (lost > r.SoldOut) line();
            if (r.SoldOut > 0)
            {
                string out1 = null;
                int most = 0;
                foreach (KeyValuePair<string, int> kv in r.SoldByItem)
                {
                    int left;
                    if (kv.Value > most && r.StockLeft.TryGetValue(kv.Key, out left) && left == 0 && Catalog.Item(kv.Key) != null && Catalog.Item(kv.Key).Uses == null) { most = kv.Value; out1 = Catalog.Item(kv.Key).Name; }
                }
                tip("crate", out1 != null ? out1 + " sold out: order more" : "Order more food",
                    r.SoldOut + (r.SoldOut == 1 ? " guest wanted" : " guests wanted") + " something you had run out of.", "Restock", "restock");
            }
            if (lost <= r.SoldOut) line();
            if (r.SpoiledPortions > 0) tip("crate", "Some food went off", r.SpoiledPortions + " portions thrown out (" + Ui.Money(r.SpoiledCost) + "). Order less of it.", "Restock", "restock");
            if (r.Tossed > 0) tip("fork", "Prep less", r.Tossed + " thrown out of the warmer (" + Ui.Money(r.TossedCost) + ").", "Kitchen", "kitchen");
            if (shown == 0) card.Add(Ui.Text("Nothing went badly wrong today.", "t-small", "t-soft", "t-wrap"));
            return card;
        }

        /// <summary>The end of the day's own step; from Money, the window that does the same by day.</summary>
        private static void GoToStep(UiCtx c, string step)
        {
            WindowManager wm = c.Root.Windows;
            if (wm.IsOpen(EndOfDay)) wm.Open(EndOfDay, step);
            else if (step == "restock") wm.Open(Stock, "onhand");
            else if (step == "hours") wm.Open(Staff, "hours");
            else wm.Open(Kitchen, "prep");
        }

        // ------------------------------------------------------------------ everything else

        private static void BuildReportDetails(UiCtx c, VisualElement root, DayReport r)
        {
            Simulation sim = c.Sim;
            VisualElement cols = Ui.El("two-col");

            VisualElement money = Ui.Card();
            money.Add(Ui.BoldText(r.Sites.Count > 0 ? "Money, all your places" : "Money", "t-big"));
            bool unlimited = c.Sim.State.Wallet.Unlimited;   // step 7.2
            Kv(money, "Opening cash", unlimited ? "\u221E" : Ui.Money(r.OpenCash), "What you had when the day began.");
            Kv(money, "Sales", "+" + Ui.Money(r.Sales), "Everything guests paid you today.");
            if (r.Tips > 0) Kv(money, "Tips", "+" + Ui.Money(r.Tips), "Guests who loved their visit tip 3 to 6% of the bill. Rush hour tips are in here too.");
            if (r.StandSales > 0) Kv(money, "Stand sales", "+" + Ui.Money(r.StandSales), "What the stand earned by itself while your staff ran it.");
            if (r.TruckSales > 0) Kv(money, "Truck sales", "+" + Ui.Money(r.TruckSales), "What the food truck took in at its event.");
            if (r.TruckCosts > 0) Kv(money, "Truck costs", "-" + Ui.Money(r.TruckCosts), "The event fee and fuel and parking, paid in the morning.");
            if (r.TruckWages > 0) Kv(money, "Truck crew", "-" + Ui.Money(r.TruckWages), "The truck crew's pay for the event hours plus one." + LeanTeamNote(r));
            if (r.TruckSold > 0) Kv(money, "Truck sold", "+" + Ui.Money(r.TruckSold), "Money back from selling the food truck.");
            if (r.Wages > 0) Kv(money, "Wages", "-" + Ui.Money(r.Wages), "What your team earned for today's hours." + LeanTeamNote(r));
            if (r.Rent > 0) Kv(money, "Rent", "-" + Ui.Money(r.Rent), "The restaurant's rent, taken at midnight from the 8th night.");
            if (r.Upkeep > 0) Kv(money, "Building upkeep", "-" + Ui.Money(r.Upkeep), "Your own buildings, taken at midnight instead of rent.");   // step 5.4
            // step 5.1: the restaurants you were not in
            if (r.SiteSales > 0) Kv(money, "Other places: sales", "+" + Ui.Money(r.SiteSales), "What your other restaurants sold without you. One line per place below.");
            if (r.SiteFood > 0) Kv(money, "Other places: food", "-" + Ui.Money(r.SiteFood), "Food your other restaurants paid for in cash.");
            if (r.SiteWages > 0) Kv(money, "Other places: wages", "-" + Ui.Money(r.SiteWages), "What the people at your other restaurants earned." + LeanTeamNote(r));
            if (r.SiteRent > 0) Kv(money, "Other places: rent", "-" + Ui.Money(r.SiteRent), "Rent of your other restaurants, taken at midnight.");
            if (r.MarcoShare > 0) Kv(money, "Marco's share", "+" + Ui.Money(r.MarcoShare), "What your partnership with Marco paid you tonight.");   // step 8.4
            if (r.FriendPlaces > 0) Kv(money, "Friends' places", "+" + Ui.Money(r.FriendPlaces), "What former employees' places paid you tonight.");   // step 8.3
            if (r.FranchiseFees > 0) Kv(money, "Franchise fees", "+" + Ui.Money(r.FranchiseFees), "Your share of what your franchises sold.");   // step 5.5
            if (r.RushDeliveries > 0) Kv(money, "Rush deliveries", "-" + Ui.Money(r.RushDeliveries), "Rush vans you ordered during the day.");
            if (r.OtherSpending > 0) Kv(money, "Other", "-" + Ui.Money(r.OtherSpending), "Manager moments, the rival's hot dog and franchise visits.");
            if (r.ExtraIncome > 0) Kv(money, "Tips and fees", "+" + Ui.Money(r.ExtraIncome), "Money a manager moment brought in.");   // step 4.5
            if (r.Rewards > 0) Kv(money, "Rewards", "+" + Ui.Money(r.Rewards), "Chapter and tutorial rewards.");
            if (r.AdsAndEquipment > 0) Kv(money, "Ads and equipment", "-" + Ui.Money(r.AdsAndEquipment), "Job ads, upgrades and recipes you bought today.");
            if (r.AppFees > 0) Kv(money, "App fee", "-" + Ui.Money(r.AppFees), "What the delivery app kept of its orders (their price is in Sales).");   // step 4.3
            if (r.Borrowed > 0) Kv(money, "Borrowed", "+" + Ui.Money(r.Borrowed), "Money you took from the bank today.");
            if (r.LoanPayment > 0) Kv(money, "Loan payment", "-" + Ui.Money(r.LoanPayment), "Tonight's loan payment, taken at midnight.");
            if (r.FranchiseSigned > 0) Kv(money, "Franchises signed", "+" + Ui.Money(r.FranchiseSigned), "What new owners paid for your name. It is a one-time sale, so it is not counted in the day's profit.");   // step 5.5
            double building = r.Property + r.FranchiseSigned;
            if (building != 0) Kv(money, "Building", (building > 0 ? "-" : "+") + Ui.Money(System.Math.Abs(building)), "Lots and floor you bought, minus refunds and sales. It is property, so it is not counted in the day's profit.");
            Kv(money, "Closing cash", unlimited ? "\u221E" : Ui.Money(r.CloseCash), "What you have now, before tonight's order.", r.CloseCash < 0);
            if (r.RestockPaidLastNight > 0) money.Add(Small("Stock bought last night: " + Ui.Money(r.RestockPaidLastNight) + " (already paid)"));
            money.Add(Small("Stock used, at cost: " + Ui.Money(r.StockUsedAtCost)));
            if (!string.IsNullOrEmpty(r.MarketLine))   // step 5B.2
            {
                Label ml = Small(r.MarketLine);
                Tooltip.Add(ml, "Supplier prices you use that moved a lot tonight. Tonight's order already has the new prices. See Market.");
                money.Add(ml);
            }
            if (!string.IsNullOrEmpty(r.StandLine)) money.Add(Small(r.StandLine));
            if (r.FranchiseLine.Length > 0) money.Add(Small(r.FranchiseLine));   // step 5.5
            if (r.LoanOwed > 0) money.Add(Small("Still owed to the bank: " + Ui.Money(r.LoanOwed)));
            cols.Add(money);

            VisualElement guests = Ui.Card();
            guests.Add(Ui.BoldText(r.Sites.Count > 0 ? "Guests in " + r.PlaceName : "Guests", "t-big"));
            Kv(guests, "Served", r.Served + " of " + r.Passersby + " passersby", "Guests you served out of everyone who walked by.");
            Kv(guests, "Left the line", r.LeftInLine.ToString(), "Guests who got tired of waiting and left.");
            Kv(guests, "Line too long", r.LineTooLong.ToString(), "Passersby who saw a long line and walked on.");
            Kv(guests, "Sold out", r.SoldOut.ToString(), "Guests who wanted something you had run out of.");
            if (r.RivalActive)
            {
                // step 4.4: a street rival's count also covers Taco Tina at your truck's event
                StreetRival sr = r.MarcoToday ? null : sim.State.StreetRivals.Get(r.StreetRivalId);
                Kv(guests, "Went to " + r.RivalName, (sr != null ? sr.LastLost : r.WentToRival).ToString(), "Guests who chose the rival today.");
            }
            if (sim.HasSign) Kv(guests, "Noticed the sign", r.SignNoticed.ToString(), "Guests who stopped because of your street sign.");
            Kv(guests, "Rating today", r.AverageRating > 0 ? Ui.StarsText(r.AverageRating) : "no ratings", "The average of the stars guests gave today.");
            Kv(guests, "Reputation", r.Reputation.ToString("0.0") + " (last 3 days)", "Your average rating over the last 3 days. It decides who applies for jobs.");
            StringBuilder sb = new StringBuilder("Stars: ");
            for (int s = 5; s >= 1; s--) sb.Append(s).Append("=").Append(r.StarCounts[s]).Append("  ");
            guests.Add(Small(sb.ToString()));
            guests.Add(Small("Best day so far: " + r.BestDayServed + " served"));
            cols.Add(guests);
            root.Add(cols);

            BuildReportPlaces(c, root, r);   // step 5.1

            BuildTruckBlock(c, root, r);   // step 4.1

            // sold and left on the shelf
            root.Add(Ui.SectionTitle("Sold and left on the shelf"));
            List<SoldRow> rows = new List<SoldRow>();
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!sim.OwnsItem(d.Id)) continue;
                int n;
                r.SoldByItem.TryGetValue(d.Id, out n);
                int left;
                r.StockLeft.TryGetValue(d.Id, out left);
                if (d.Uses != null) left = -1;   // step 3.7: a dish has no stock of its own
                rows.Add(new SoldRow { Name = d.Name, Sold = n, Left = left });
            }
            int chili, loaded;
            r.SoldByItem.TryGetValue(Catalog.SpecialDog, out chili);
            r.SoldByItem.TryGetValue(Catalog.SpecialFries, out loaded);
            if (chili > 0) rows.Add(new SoldRow { Name = "Chili dog (special)", Sold = chili, Left = -1 });
            if (loaded > 0) rows.Add(new SoldRow { Name = "Loaded fries (special)", Sold = loaded, Left = -1 });
            DataTable<SoldRow> t = new DataTable<SoldRow>("eod.sold") { Empty = "Nothing sold." };
            t.Col(new Column<SoldRow>("Item") { BoldText = true, SortKey = x => x.Name, Text = x => x.Name });
            t.Col(new Column<SoldRow>("Sold", 80) { Right = true, DescFirst = true, SortKey = x => x.Sold, Text = x => x.Sold.ToString(), Tip = "Portions sold today." });
            t.Col(new Column<SoldRow>("Left", 80) { Right = true, DescFirst = true, SortKey = x => x.Left, Text = x => x.Left < 0 ? "-" : x.Left.ToString(), Tip = "Portions still in stock tonight." });
            root.Add(t.Build(c, () => rows));

            // kitchen and cozy
            VisualElement kit = Ui.Card("card-sunken");
            if (!string.IsNullOrEmpty(r.KnownAsLine)) kit.Add(Ui.Text(r.KnownAsLine, "t-wrap"));   // step 3.7
            if (!string.IsNullOrEmpty(r.TriviaLine)) kit.Add(Ui.Text(r.TriviaLine, "t-wrap"));   // step 4.8
            if (!string.IsNullOrEmpty(r.SpiceLine)) kit.Add(Ui.Text(r.SpiceLine, "t-wrap"));   // menu pack 6
            if (!string.IsNullOrEmpty(r.CuisineLine)) kit.Add(Ui.Text(r.CuisineLine, "t-wrap"));
            foreach (OwnDishDay own in r.OwnDishes) kit.Add(Ui.Text(own.Line, "t-wrap"));   // step 6.14
            if (!string.IsNullOrEmpty(r.NeedsLine))   // step 5B.3
            {
                Label needs = Ui.Text(r.NeedsLine, "t-wrap");
                Tooltip.Add(needs, "Guests with special food wishes. See Food, Needs.");
                kit.Add(needs);
            }
            Label k1 = Ui.Text("Kitchen: " + r.FromWarmer + " served from the warmer, " + r.Tossed + " thrown out (" + Ui.Money(r.TossedCost) + "), " + r.SavedForTomorrow + " saved for tomorrow's specials", "t-wrap");
            Tooltip.Add(k1, "Food from the warmer is served at once. Thrown-out food is money lost. Hot dogs and fries can be kept as tomorrow's specials.");
            kit.Add(k1);
            if (!string.IsNullOrEmpty(r.KitchenLine))   // step 3.3: restaurant only
            {
                Label kw = Ui.Text(r.KitchenLine, "t-wrap");
                Tooltip.Add(kw, "Staff walk between the counter and the machines. Each tile past the first two adds 0.3 s to an order. Move the machines closer to the counter in the Shop (" + KeyBinds.Label(KeyAction.Shop) + "), Kitchen tab.");
                kit.Add(kw);
            }
            if (!string.IsNullOrEmpty(r.DeliveryLine))   // step 4.3
            {
                Label dv = Ui.Text(r.DeliveryLine, "t-wrap");
                Tooltip.Add(dv, "Orders from the delivery app. See Food, Delivery.");
                kit.Add(dv);
            }
            if (!string.IsNullOrEmpty(r.Window2Line)) kit.Add(Ui.Text(r.Window2Line, "t-wrap"));   // step 3.4
            if (!string.IsNullOrEmpty(r.TableLine))
            {
                Label tl = Ui.Text(r.TableLine, "t-wrap");
                Tooltip.Add(tl, "Groups who sat at a table with a waiter: how many were served, and how many left without a table or gave up waiting.");
                kit.Add(tl);
            }
            string cozy = "Cozy: " + r.Lingered + " lingered at the tables (" + r.ExtraSodas + " bought one more soda)";
            if (r.DuckedIn > 0) cozy += ", " + r.DuckedIn + " ducked in from the rain";
            if (r.SingAlong) cozy += ", evening sing-along";
            if (!string.IsNullOrEmpty(r.PatioLine)) cozy += ", " + r.PatioLine;   // step 3.1: the patio's cozy points
            Label k2 = Ui.Text(cozy, "t-wrap");
            Tooltip.Add(k2, "Guests who stayed to sit at your tables and what they bought while there.");
            kit.Add(k2);
            Label kc = Ui.Text(r.CleanLine, "t-wrap");   // step 1.3
            Tooltip.Add(kc, "How clean the stand was: opening score, closing score and the lowest point. Idle staff clean, spills need wiping, and closing time brings a clean-up if someone worked the last hour.");
            kit.Add(kc);
            if (!string.IsNullOrEmpty(r.StandingLine))   // step 3.6
            {
                Label so = Ui.Text(r.StandingLine, "t-wrap");
                Tooltip.Add(so, "What your standing orders brought this morning. See Stock, Standing orders.");
                kit.Add(so);
            }
            if (!string.IsNullOrEmpty(r.TeamLine))   // step 2.1
            {
                Label tl = Ui.Text(r.TeamLine, "t-wrap");
                Tooltip.Add(tl, "What happened to your team today. Team has the details.");
                kit.Add(tl);
            }
            if (!string.IsNullOrEmpty(r.DealsLine))   // step 2.2
            {
                Label dl = Ui.Text(r.DealsLine, "t-wrap");
                Tooltip.Add(dl, "Combos sold and free meals given on the stamp card today. See Food, Deals.");
                kit.Add(dl);
                foreach (KeyValuePair<string, int> kv in r.CombosSold) kit.Add(Small("  " + kv.Key + ": " + kv.Value + " sold"));
                if (!string.IsNullOrEmpty(r.FreeMealsLine)) kit.Add(Small("  " + r.FreeMealsLine));
            }
            if (!string.IsNullOrEmpty(r.SuppliersLine))   // step 2.3
            {
                Label sl = Ui.Text(r.SuppliersLine, "t-wrap");
                Tooltip.Add(sl, "Level-ups, free samples and bad batches from your suppliers today. See the Restock step.");
                kit.Add(sl);
            }
            if (!string.IsNullOrEmpty(r.SpoiledLine))   // step 2.4
            {
                Label sp = Ui.Text(r.SpoiledLine, "t-wrap");
                Tooltip.Add(sp, "Food that was past its last night, or did not fit in the cooler. The money was already spent. Order less of what spoils. See Stock.");
                kit.Add(sp);
            }
            if (!string.IsNullOrEmpty(r.InspectionLine))   // step 2.5
            {
                Label il = Ui.Text(r.InspectionLine, "t-wrap");
                Tooltip.Add(il, "The health inspector's visit: the score is your cleanliness minus messes on the tables, stale food in the warmer, a bad batch you used and old stock in the cooler. A is 85+, B 65-84, C 45-64, under 45 fails.");
                kit.Add(il);
            }
            if (r.ExtrasUsed.Count > 0)
            {
                List<string> used = new List<string>();
                for (int i = 0; i < Catalog.Extras.Length; i++)
                {
                    int n;
                    if (r.ExtrasUsed.TryGetValue(Catalog.Extras[i].Id, out n) && n > 0) used.Add(n + " " + Catalog.Extras[i].Name.ToLowerInvariant());
                }
                Label k3 = Ui.Text("Extras used: " + string.Join(", ", used.ToArray()), "t-wrap");
                Tooltip.Add(k3, "Brioche buns and cheese lift the quality of the food they go on, +0.5 each, while they are in stock.");
                kit.Add(k3);
            }
            root.Add(kit);

            VisualElement bite = Ui.Card("card-tip");
            bite.style.marginTop = 6;
            bite.Add(Ui.BoldText("The Daily Bite: " + r.NextEventHeadline, "t-wrap"));
            bite.Add(Ui.Text("Tomorrow: " + r.NextEventText + (r.ShowerTomorrow ? " " + Newspaper.ShowerHint : ""), "t-small", "t-soft", "t-wrap"));
            root.Add(bite);
        }

        private static string LeanTeamNote(DayReport r) { return r.LeanTeam ? " Paid after Lean team (" + Ui.Pct(1.0 - Balance.Owner.PayFactor) + " off)." : ""; }   // step 5B.1

        private static void BuildTruckBlock(UiCtx c, VisualElement root, DayReport r)
        {
            TruckReport t = r.Truck;
            if (t == null) return;
            root.Add(Ui.SectionTitle("Food truck"));
            VisualElement card = Ui.Card("card-tip");
            card.Add(Ui.Text(r.TruckLine, "t-wrap"));
            if (t.Served > 0) card.Add(Ui.Stars(t.Stars));
            card.Add(Small("Left the line: " + t.LeftInLine + ", line too long: " + t.LineTooLong + ", sold out: " + t.SoldOut));
            if (t.CameBackLine.Length > 0) card.Add(Ui.Text(t.CameBackLine, "t-small", "t-wrap"));
            if (t.SpoiledLine.Length > 0) card.Add(Ui.Text(t.SpoiledLine, "t-small", "t-wrap", "t-bad"));
            if (t.BuzzLine.Length > 0) card.Add(Ui.Text(t.BuzzLine, "t-small", "t-wrap", "t-good"));
            root.Add(card);
        }

        private static void BuildNews(UiCtx c, VisualElement root)
        {
            DayReport r = c.Sim.LastReport;
            root.Add(Ui.SectionTitle("The Daily Bite"));
            if (r == null || r.News.Count == 0) { root.Add(Ui.Note("No news today.")); return; }
            List<NewsStory> rest = new List<NewsStory>();
            NewsStory lead = null, tomorrow = null;
            for (int i = 0; i < r.News.Count; i++)
            {
                NewsStory n = r.News[i];
                if (tomorrow == null && n.Section == "Tomorrow") tomorrow = n;
                else if (lead == null) lead = n;
                else rest.Add(n);
            }
            if (lead != null) root.Add(NewsCard(lead, "news-lead"));
            if (tomorrow != null) root.Add(NewsCard(tomorrow, "card-tip"));
            VisualElement cols = Ui.El("two-col", "eod-cols");
            VisualElement left = Ui.Col(), right = Ui.Col();
            for (int i = 0; i < rest.Count; i++) (i % 2 == 0 ? left : right).Add(NewsCard(rest[i], null));
            cols.Add(left);
            cols.Add(right);
            if (rest.Count > 0) root.Add(cols);
        }

        private static VisualElement NewsCard(NewsStory n, string extra)
        {
            VisualElement card = Ui.Card(extra);
            card.Add(Ui.Text(n.Section.ToUpperInvariant(), "news-section"));
            card.Add(Ui.BoldText(n.Headline, "news-head", "t-wrap"));
            card.Add(Ui.Text(n.Text, "news-text"));
            return card;
        }

        /// <summary>Big stars and the day's rating at the right of the header.</summary>
        private static void AddHeaderRating(UiCtx c, VisualElement foot)
        {
            c.Add(() =>
            {
                VisualElement window = foot.parent;
                VisualElement head = window == null ? null : window.Q(className: "window-head");
                DayReport r = c.Sim.LastReport;
                if (head == null || r == null || r.AverageRating <= 0 || head.Q(className: "eod-rating") != null) return;
                VisualElement box = Ui.Row("eod-rating");
                box.Add(Ui.Stars(r.AverageRating));
                box.Add(Ui.TitleText(r.AverageRating.ToString("0.0"), "eod-rating-n"));
                Tooltip.Add(box, "The average of the stars guests gave today.");
                head.Insert(head.childCount - 1, box);
            });
        }

        /// <summary>
        /// Step 6.18: ConfirmBtn for a price that can change while the button is on screen: the label and the question are
        /// both read live. When needs says no, one click is enough.
        /// </summary>
        private static Button AskBtn(UiCtx c, string kind, Func<string> label, Func<string> question, Action action, Func<bool> needs = null)
        {
            float until = 0f;
            Button b = Ui.Btn(label(), () =>
            {
                if ((needs == null || needs()) && Time.unscaledTime > until) { until = Time.unscaledTime + 5f; return; }
                until = 0f;
                action();
            }, kind);
            c.Add(() =>
            {
                bool ask = Time.unscaledTime <= until && (needs == null || needs());
                Ui.SetBtnText(b, ask ? question() : label());
                b.EnableInClassList("btn-danger", ask);
            });
            return b;
        }

        /// <summary>
        /// Step 6.18: "Open tomorrow" and "Skip to open". New hours that are not confirmed send you to the Shifts step;
        /// an order that is not confirmed is asked about on the button itself.
        /// </summary>
        private static Button EodGuard(UiCtx c, string text, string kind)
        {
            Func<bool> empty = () => c.Sim.OrderTotal() <= 0 && !c.Sim.FoodLeft();
            return AskBtn(c, kind, () => text, () => empty() ? "Open with no food?" : "Order " + Ui.Money(c.Sim.OrderTotal()) + " and open?", () =>
            {
                if (!HoursNotConfirmed(c.Sim)) { c.Sim.StartNextDay(); return; }
                c.Root.Windows.Open(EndOfDay, "hours");
                c.Root.Runner.AddToast("Confirm the new hours first, or undo them.");
            }, () => !HoursNotConfirmed(c.Sim) && (empty() || OrderUnconfirmed(c.Sim)));
        }

        /// <summary>The tutorial card belongs to the day; at midnight its step shows as a line under the window's title.</summary>
        private static void AddTutorialLine(UiCtx c, VisualElement foot)
        {
            VisualElement card = Ui.Card("card-tip", "eod-tutorial");
            card.Add(Ui.Icon("help", "icon-mustard"));
            Label text = Ui.Text("", "t-wrap", "grow");
            c.Text(text, () => NightStep(c.Sim) == null ? "" : "Tutorial: " + NightStep(c.Sim));
            card.Add(text);
            c.Visible(card, () => NightStep(c.Sim) != null);
            c.Add(() =>
            {
                VisualElement window = foot.parent, head = window == null ? null : window.Q(className: "window-head");
                if (head != null && card.parent == null) head.parent.Insert(head.parent.IndexOf(head) + 1, card);
            });
        }

        private static string NightStep(Simulation sim) { return sim.Tutorial.Hidden ? null : sim.Tutorial.NightText(sim); }

        private static void BuildEndOfDayFooter(UiCtx c, VisualElement foot)
        {
            WindowManager wm = c.Root.Windows;
            System.Func<bool> last = () => wm.GroupIndex >= wm.GroupCount - 1;
            System.Func<bool> canStart = () => c.Sim.CanStartNextDay && !c.Sim.RescueOpen;
            System.Func<string> startTip = () => c.Sim.RescueOpen ? "Choose in Money trouble first (or press I'll manage)." : c.Sim.CanStartNextDay ? "Start the next day." : (c.Sim.OrderBlockReason() ?? "Lower tonight's order in the Restock step so you can pay for it.");

            AddHeaderRating(c, foot);
            AddTutorialLine(c, foot);
            Button back = Ui.Btn("Back", () => wm.OpenGroup(wm.GroupIndex - 1), "", "back");
            c.Visible(back, () => wm.GroupIndex > 0);
            foot.Add(back);

            VisualElement middle = Ui.Col("eod-foot-mid");
            Label cash = Ui.BoldText("");
            c.Text(cash, () => "Cash in the till: " + (c.Sim.State.Wallet.Unlimited ? "unlimited" : Ui.Money(c.Sim.Cash)));
            c.Visible(cash, () => wm.TabId == TabReport);
            middle.Add(cash);
            Label hint = Ui.Text("", "t-small", "t-wrap", "t-center");
            c.Text(hint, () => c.Sim.ChallengeFinished ? "The challenge is over." : c.Sim.RescueOpen ? "Money trouble: pick an option on the Report step first." : !c.Sim.CanStartNextDay ? (c.Sim.OrderBlockReason() ?? "The order costs more than your cash.") : HoursNotConfirmed(c.Sim) ? "New hours are not confirmed yet. See the Shifts step." : c.Sim.OrderTotal() <= 0 ? "Tip: order stock in the Restock step first." : "");
            c.Visible(hint, () => hint.text.Length > 0 && (wm.TabId == "news" || !hint.text.StartsWith("Tip:")));   // the reminder only on the last step
            c.Class(hint, "t-bad", () => !c.Sim.ChallengeFinished && (!c.Sim.CanStartNextDay || c.Sim.RescueOpen));
            c.Class(hint, "t-soft", () => c.Sim.ChallengeFinished || (c.Sim.CanStartNextDay && !c.Sim.RescueOpen));
            middle.Add(hint);
            foot.Add(middle);

            // step 5.4: your own building can be changed now; this window comes back when the Shop closes
            Button build = Ui.Btn("Change the building", () => { if (ShopMode.Instance != null) ShopMode.Instance.EnterBuild(); }, "", "plus");
            c.Visible(build, () => c.Sim.OwnsHere);
            Tooltip.Add(build, "Add or remove floor before you open tomorrow. You come back here when you press Done.");
            foot.Add(build);
            Button skip = EodGuard(c, "Skip to open", "ghost");
            c.Enabled(skip, canStart);
            c.Visible(skip, () => !last() && !c.Sim.ChallengeFinished);
            Tooltip.Add(skip, startTip);
            foot.Add(skip);
            Button next = Ui.Btn("Next", () => wm.OpenGroup(wm.GroupIndex + 1, true), "primary");
            c.BtnText(next, () => "Next: " + wm.GroupName(wm.GroupIndex + 1).ToLowerInvariant());
            c.Class(next, "btn-primary", () => !c.Sim.ChallengeFinished);   // "Show the result" is the main button then
            c.Visible(next, () => !last());
            foot.Add(next);
            Button go = EodGuard(c, "Open tomorrow", "primary");
            c.Enabled(go, canStart);
            Tooltip.Add(go, startTip);
            c.Visible(go, () => last() && !c.Sim.ChallengeFinished);
            foot.Add(go);
            Button result = Ui.Btn("Show the result", () => FloatingView.ShowResultAgain(), "primary");   // step 7.3
            c.Visible(result, () => c.Sim.ChallengeFinished);
            foot.Add(result);
        }
    }
}
