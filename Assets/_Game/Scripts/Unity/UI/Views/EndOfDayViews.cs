using System.Collections.Generic;
using System.Text;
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

        private static void BuildReport(UiCtx c, VisualElement root)
        {
            DayReport r = c.Sim.LastReport;
            if (r == null) { root.Add(Ui.Note("No report yet.")); return; }
            Simulation sim = c.Sim;
            BuildRescueCard(c, root);   // step 1.6: Money trouble

            VisualElement cols = Ui.El("two-col");
            cols.style.marginTop = 6;

            VisualElement money = Ui.Card();
            money.Add(Ui.BoldText(r.Sites.Count > 0 ? "Money, all your places" : "Money", "t-big"));
            bool unlimited = c.Sim.State.Wallet.Unlimited;   // step 7.2
            Kv(money, "Opening cash", unlimited ? "\u221E" : Ui.Money(r.OpenCash), "What you had when the day began.");
            Kv(money, "Sales", "+" + Ui.Money(r.Sales), "Everything guests paid you today.");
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

            Button trends = Ui.Btn("See trends", () => c.Root.Windows.Open(Trends, "overview"), "", "chart");   // step 6.13
            trends.style.alignSelf = Align.FlexStart;
            trends.style.marginTop = 6;
            Tooltip.Add(trends, "How your days went, which dishes earn and when people come. Closing it brings this report back.");
            root.Add(trends);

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
            t.Col(new Column<SoldRow>("Left on shelf", 110) { Right = true, DescFirst = true, SortKey = x => x.Left, Text = x => x.Left < 0 ? "-" : x.Left.ToString(), Tip = "Portions still in stock tonight." });
            root.Add(t.Build(c, () => rows));

            // kitchen and cozy
            VisualElement kit = Ui.Card("card-sunken");
            if (!string.IsNullOrEmpty(r.KnownAsLine)) kit.Add(Ui.Text(r.KnownAsLine, "t-wrap"));   // step 3.7
            if (!string.IsNullOrEmpty(r.TriviaLine)) kit.Add(Ui.Text(r.TriviaLine, "t-wrap"));   // step 4.8
            if (!string.IsNullOrEmpty(r.SpiceLine)) kit.Add(Ui.Text(r.SpiceLine, "t-wrap"));   // menu pack 6
            if (!string.IsNullOrEmpty(r.CuisineLine)) kit.Add(Ui.Text(r.CuisineLine, "t-wrap"));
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
                Tooltip.Add(kw, "Staff walk between the counter and the machines. Each tile past the first two adds 0.3 s to an order. Move the machines closer to the counter in the Shop (B), Kitchen tab.");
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

            if (r.RedWarning != null)
            {
                VisualElement warn = Ui.Card("card-warn");
                warn.style.marginTop = 6;
                warn.Add(Ui.Text(r.RedWarning, "t-wrap", "t-bad"));
                root.Add(warn);
            }

            VisualElement bite = Ui.Card("card-tip");
            bite.style.marginTop = 6;
            bite.Add(Ui.BoldText("The Daily Bite: " + r.NextEventHeadline, "t-wrap"));
            bite.Add(Ui.Text("Tomorrow: " + r.NextEventText + (r.ShowerTomorrow ? " " + Newspaper.ShowerHint : ""), "t-small", "t-soft", "t-wrap"));
            root.Add(bite);

            VisualElement chips = Ui.Row("wrap");
            chips.style.marginTop = 6;
            for (int i = 0; i < r.ChaptersDone.Count; i++) chips.Add(Ui.Chip("Chapter complete: " + r.ChaptersDone[i] + "!", "goals", "good"));
            for (int i = 0; i < r.GoalsReached.Count; i++) chips.Add(Ui.Chip("Goal reached: " + r.GoalsReached[i], "check", "warm"));
            for (int i = 0; i < r.Achievements.Count; i++) chips.Add(Ui.Chip("Achievement: " + ProgressCatalog.Achievement(r.Achievements[i]).Name, "star", "cool"));
            if (chips.childCount > 0) root.Add(chips);
            if (r.SkillPoints > 0) root.Add(Ui.Text(r.SkillPoints == 1 ? Simulation.SkillPointNotice : "You earned " + r.SkillPoints + " skill points. See Goals, My skills.", "t-small", "t-wrap"));   // step 5B.1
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
            for (int i = 0; i < r.News.Count; i++)
            {
                NewsStory n = r.News[i];
                VisualElement card = Ui.Card();
                card.AddToClassList("news-story");
                card.Add(Ui.Text(n.Section.ToUpperInvariant(), "news-section"));
                card.Add(Ui.BoldText(n.Headline, "news-head"));
                card.Add(Ui.Text(n.Text, "news-text"));
                root.Add(card);
            }
        }

        private static void BuildEndOfDayFooter(UiCtx c, VisualElement foot)
        {
            WindowManager wm = c.Root.Windows;
            System.Func<bool> last = () => wm.GroupIndex >= wm.GroupCount - 1;
            System.Func<bool> canStart = () => c.Sim.CanStartNextDay && !c.Sim.RescueOpen;
            System.Func<string> startTip = () => c.Sim.RescueOpen ? "Choose in Money trouble first (or press I'll manage)." : c.Sim.CanStartNextDay ? "Start the next day." : (c.Sim.OrderBlockReason() ?? "Lower tonight's order in the Restock step so you can pay for it.");

            Label hint = Ui.Text("", "t-wrap");
            c.Text(hint, () => c.Sim.ChallengeFinished ? "The challenge is over." : c.Sim.RescueOpen ? "Money trouble: pick an option on the Report step first." : !c.Sim.CanStartNextDay ? (c.Sim.OrderBlockReason() ?? "The order costs more than your cash.") : c.Sim.OrderTotal() <= 0 ? "Tip: order stock in the Restock step first." : "");
            c.Class(hint, "t-bad", () => !c.Sim.ChallengeFinished && (!c.Sim.CanStartNextDay || c.Sim.RescueOpen));
            c.Class(hint, "t-soft", () => c.Sim.ChallengeFinished || (c.Sim.CanStartNextDay && !c.Sim.RescueOpen));
            hint.style.flexShrink = 1;
            foot.Add(hint);
            foot.Add(Ui.Spacer());
            // step 5.4: your own building can be changed now; this window comes back when the Shop closes
            Button build = Ui.Btn("Change the building", () => { if (ShopMode.Instance != null) ShopMode.Instance.EnterBuild(); }, "", "plus");
            c.Visible(build, () => c.Sim.OwnsHere);
            Tooltip.Add(build, "Add or remove floor before you open tomorrow. You come back here when you press Done.");
            foot.Add(build);
            Button back = Ui.Btn("Back", () => wm.OpenGroup(wm.GroupIndex - 1));
            c.Visible(back, () => wm.GroupIndex > 0);
            foot.Add(back);
            Button skip = Ui.Btn("Skip to open", () => c.Sim.StartNextDay(), "ghost");
            c.Enabled(skip, canStart);
            c.Visible(skip, () => !last() && !c.Sim.ChallengeFinished);
            Tooltip.Add(skip, startTip);
            foot.Add(skip);
            Button next = Ui.Btn("Next", () => wm.OpenGroup(wm.GroupIndex + 1, true), "primary");
            c.BtnText(next, () => "Next: " + wm.GroupName(wm.GroupIndex + 1).ToLowerInvariant());
            c.Class(next, "btn-primary", () => !c.Sim.ChallengeFinished);   // "Show the result" is the main button then
            c.Visible(next, () => !last());
            foot.Add(next);
            Button go = Ui.Btn("Open tomorrow", () => c.Sim.StartNextDay(), "primary");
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
