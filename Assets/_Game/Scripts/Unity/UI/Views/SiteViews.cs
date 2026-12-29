using System.Collections.Generic;
using System.Text;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 5.1 second location: the "Your places" cards, the leaving card, the end-of-day lines and the Place column of the staff screens.
    // Only reads Simulation and calls its methods; every rule and every refusal text lives in Core.
    public static partial class GameWindows
    {
        private static string _leaveFor = "";              // the place the leaving card is open for ("" = closed)
        private static bool _leaveNew;                     // ... for signing a new lease (on the map), not a swap
        private static bool _leaveLot;                     // step 5.4: ... that buys the lot instead
        private static readonly List<string> _leaveComing = new List<string>();
        private static string _placeFilter = "";           // staff tables: "" = all places

        private static bool TwoPlaces(Simulation sim) { return sim.SiteCount >= 2; }

        private static void OpenLeaveCard(string place, bool newLease)
        {
            _leaveFor = place;
            _leaveNew = newLease;
            _leaveLot = false;
            _leaveComing.Clear();
        }

        private static void SigSites(StringBuilder sb)
        {
            Simulation sim = Sim;
            sb.Append('|').Append(sim.SiteCount).Append(sim.MaxSites).Append(_leaveFor).Append(_leaveNew).Append(_leaveLot);
            for (int i = 0; i < _leaveComing.Count; i++) sb.Append(_leaveComing[i]).Append(',');
            foreach (Site s in sim.ParkedSites)
            {
                Employee m = sim.ManagerOf(s.Place);
                sb.Append(s.LotPaid).Append(s.Place).Append(s.Mode).Append(s.NightsRented).Append(m != null ? m.Id : "-").Append(sim.CrewCount(s.Place)).Append(',');
            }
            sb.Append(sim.PlannedText).Append(string.Join("|", sim.SiteToDoLines().ToArray()));
            SigPeoplePlaces(sb);
        }

        /// <summary>Who works where, for every tab that lists people.</summary>
        private static void SigPeoplePlaces(StringBuilder sb)
        {
            Simulation sim = Sim;
            sb.Append('|').Append(sim.Phase).Append(sim.SiteCount).Append(sim.City.Here).Append(_placeFilter);
            foreach (Employee e in sim.Staff.People) sb.Append(e.Id).Append(e.SiteId).Append('>').Append(e.MovesTo).Append(e.Title).Append(e.AtStand).Append(e.OnTruck).Append(',');
        }

        // ------------------------------------------------------------------ City > Your places (also the end-of-day "Places" tab)

        private static void BuildCityMine(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            CityState city = sim.City;
            BuildPlanCard(c, root);
            BuildSiteToDo(root, sim);

            if (!city.HasLease)
            {
                VisualElement none = Ui.Card();
                none.Add(PlacePic("office"));
                none.Add(Ui.BoldText("No restaurant yet", "t-big"));
                none.Add(Ui.Text(sim.CityRentReason("office") == null || sim.State.UnlockChapters >= Balance.City.ChaptersNeeded ? "Open the map and pick a neighbourhood." : "Finish Chapter " + Balance.City.ChaptersNeeded + " first. Then you can rent a restaurant.", "t-wrap"));
                Button find = Ui.Btn("Open the map", () => c.Root.Windows.Open(City, "map"), "primary");
                find.style.alignSelf = Align.FlexStart;
                none.Add(find);
                root.Add(none);
            }
            else
            {
                List<string> places = sim.SitePlaces();
                places.Remove(city.Rented);
                places.Insert(0, city.Rented);   // where you are comes first
                for (int i = 0; i < places.Count; i++) root.Add(places[i] == city.Rented ? HereCard(c) : ParkedCard(c, places[i]));
            }

            VisualElement stand = Ui.Card();
            stand.style.marginTop = 8;
            stand.Add(CardHead(Balance.City.CornerId, "The stand on the corner street", null));
            if (!city.HasLease)
            {
                stand.Add(TownChips(Ui.Chip("You are here", "check", "good")));
                stand.Add(Ui.Text("You run it yourself. Rent a restaurant to open a second place.", "t-wrap"));
            }
            else if (!city.AtRestaurant)
            {
                stand.Add(TownChips(Ui.Chip("You are here until you move in", "check", "good")));
                stand.Add(Ui.Text("You can choose who minds the stand once you have moved in.", "t-small", "t-soft", "t-wrap"));
            }
            else
            {
                stand.Add(Ui.Text("You are at your restaurant in " + sim.HerePlace.TheName + ".", "t-wrap"));
                BuildStandControls(c, stand);
            }
            root.Add(stand);

            if (city.HasLease && sim.State.UnlockChapters >= Balance.Sites.UnlockChapters && sim.SiteCount < sim.MaxSites)
            {
                root.Add(Ui.Note("You can rent another restaurant or buy a lot. Pick a street on the map."));
                Button more = Ui.Btn("Open the map", () => c.Root.Windows.Open(City, "map"));
                more.style.alignSelf = Align.FlexStart;
                root.Add(more);
            }
        }

        /// <summary>What happens at the end of tonight, with a way to call it off.</summary>
        private static void BuildPlanCard(UiCtx c, VisualElement root)
        {
            List<string> planned = c.Sim.PlannedLines();
            if (planned.Count == 0) return;
            VisualElement card = Ui.Card("card-tip");
            card.Add(Ui.BoldText("Planned for tonight"));
            for (int i = 0; i < planned.Count; i++) card.Add(Ui.Text(planned[i], "t-wrap"));
            Button undo = ReasonBtn(c, "Change my mind", () => c.Sim.CancelPlan(), () => c.Sim.CancelPlanReason(), "", "Calls off the planned moves. A signed lease stays.");
            undo.style.alignSelf = Align.FlexStart;
            card.Add(undo);
            ReasonLine(c, card, () => c.Sim.CancelPlanReason());
            root.Add(card);
        }

        private static void BuildSiteToDo(VisualElement root, Simulation sim)
        {
            List<string> l = sim.SiteToDoLines();
            if (l.Count == 0) return;
            VisualElement card = Ui.Card("card-warn");
            card.Add(Ui.BoldText("To do"));
            for (int i = 0; i < l.Count; i++) card.Add(Ui.Text(l[i] + ".", "t-wrap"));
            root.Add(card);
        }

        /// <summary>Why a button is greyed out, written under it.</summary>
        private static void ReasonLine(UiCtx c, VisualElement card, System.Func<string> reason)
        {
            Label l = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(l, () => reason() ?? "");
            c.Visible(l, () => reason() != null);
            card.Add(l);
        }

        private static VisualElement CardHead(string place, string name, VisualElement chip)
        {
            VisualElement head = Ui.Row("wrap");
            head.Add(PlacePic(place));
            Label n = Ui.BoldText(name, "t-big");
            n.AddToClassList("city-head-name");
            head.Add(n);
            if (chip != null) head.Add(chip);
            return head;
        }

        /// <summary>Yesterday as three big numbers.</summary>
        private static void YesterdayRows(VisualElement card, bool known, double sales, double profit, double stars)
        {
            VisualElement boxes = Ui.Big3(null,
                ("Sales yesterday", () => known ? Ui.Money(sales) : "-"),
                ("After costs", () => known ? Ui.Signed(profit) : "-"),
                ("Stars yesterday", () => known && stars > 0 ? stars.ToString("0.0") : "-"));
            if (known) boxes[1].AddToClassList(profit < 0 ? "city-loss" : "good");
            Tooltip.Add(boxes, known ? "Sales: what guests paid there. After costs: sales minus the food used, wages and rent or upkeep. The day report counts food when you order it, so its profit can differ. Stars: the rating guests gave." : "Fills in after a night there.");
            card.Add(boxes);
        }

        /// <summary>The body of a place card: the numbers on the left, the lease on the right.</summary>
        private static void PlaceColumns(VisualElement card, out VisualElement left, out VisualElement right)
        {
            VisualElement cols = Ui.El("city-cols");
            left = Ui.Col("city-col");
            right = Ui.Col("city-col", "city-col-side");
            cols.Add(left);
            cols.Add(right);
            card.Add(cols);
        }

        /// <summary>A day's profit of the restaurant you were in.</summary>
        private static double OwnProfit(DayReport r)
        {
            double upkeep = r.Upkeep;   // step 5.4: the report's upkeep covers every own building; take the others off
            for (int i = 0; i < r.Sites.Count; i++) if (r.Sites[i].Owned) upkeep -= r.Sites[i].Rent;
            return r.Sales - r.AppFees - r.StockUsedAtCost - r.Wages - r.Rent - upkeep;
        }

        private static void LeaseRows(Simulation sim, VisualElement card, string place, double deposit, int nights)
        {
            PlaceDef p = sim.PlaceNow(place);
            if (sim.OwnsPlace(place))   // step 5.4
            {
                Ui.KeyValue(card, "Upkeep", Simulation.Dollars(Balance.Lot.Upkeep) + " a night", "Your own building: no rent, only upkeep at midnight.");
                Ui.KeyValue(card, "Nights here", nights.ToString(), "Nights this restaurant has been open to you.");
            }
            else
            {
                Ui.KeyValue(card, "Rent", Simulation.Dollars(sim.RentNow(p.RentPerNight)) + " a night" + (nights + 1 < Balance.City.RentFromNight ? " (free first week)" : ""), "Taken at midnight from the 8th night.");
                Ui.KeyValue(card, "Deposit", Simulation.Dollars(deposit) + " (comes back)", "Paid back when you end the lease.");
                Ui.KeyValue(card, "Nights rented", nights.ToString(), "Nights since you signed this lease.");
            }
            double crew = sim.CrewCount(place);
            string team = sim.SiteDaysKnown(place) > 0 ? crew.ToString("0.#") + " people, needs " + sim.CrewNeed(place) : crew.ToString("0.#") + " people";
            double road = sim.CrewOnTheWay(place), extra = crew + road - sim.CrewNeed(place);
            if (road > 0) team += ", " + road.ToString("0.#") + " on the way";
            Ui.KeyValue(card, "Team", team + (sim.ManagerOf(place) != null ? " and a manager" : ""), "People who work there against how many it needs, not counting the manager. Part-timers count half.");
            if (sim.ParkedSite(place) != null && sim.SiteDaysKnown(place) >= Balance.Sites.MinHistoryDays && extra >= 1)
                card.Add(Ui.Text((int)extra + " more than it needs: they cost wages but sell nothing extra. Move them to another place.", "t-small", "t-warn", "t-wrap"));
        }

        private static string EarnText(SiteEstimate e)
        {
            if (!e.Known) return "Run it yourself for " + (Balance.Sites.MinHistoryDays - e.DaysKnown) + (Balance.Sites.MinHistoryDays - e.DaysKnown == 1 ? " more day" : " more days") + ", or it stays closed without you.";
            string rent = e.Owned ? " upkeep" : " rent";   // step 5.4
            if (e.Sales <= 0) return "Nobody would work there: it sells nothing and still pays " + Ui.Money(e.Rent) + rent + ".";
            return "about " + Ui.Signed(e.Net) + " a day (" + Ui.Money(e.Sales) + " sales, minus " + Ui.Money(e.Food) + " food, " + Ui.Money(e.Wages) + " wages and " + Ui.Money(e.Rent) + rent + ").";
        }

        private static Button TeamButton(UiCtx c, string place)
        {
            Button b = Ui.Btn("Team", () =>
            {
                _placeFilter = c.Sim.SiteCount >= 2 ? place : "";
                if (c.Sim.Phase == DayPhase.Midnight) c.Root.Windows.Open(EndOfDay, "staff");
                else c.Root.Windows.Open(Staff, "team");
            }, "", "staff");
            Tooltip.Add(b, "See the people who work there.");
            return b;
        }

        private static VisualElement HereCard(UiCtx c)
        {
            Simulation sim = c.Sim;
            CityState city = sim.City;
            string id = city.Rented;
            PlaceDef p = sim.PlaceNow(id);
            VisualElement card = Ui.Card();
            card.style.marginTop = 8;
            VisualElement head = CardHead(id, p.Name, city.AtRestaurant ? Ui.Chip("You are here", "check", "good") : Ui.Chip("Moving in tomorrow", "clock", "warm"));
            card.Add(head);
            bool owned = sim.OwnsPlace(id);   // step 5.4
            if (owned) OwnedChip(head);
            VisualElement left, right;
            PlaceColumns(card, out left, out right);

            DayReport r = sim.LastReport;
            SiteRow away = r != null ? r.Sites.Find(x => x.Place == id) : null;   // you came here at this midnight
            if (away != null) YesterdayRows(left, true, away.Sales, away.Net, away.Rating);
            else if (r != null && r.PlaceName == p.Name) YesterdayRows(left, true, r.Sales, OwnProfit(r), r.AverageRating);
            else YesterdayRows(left, false, 0, 0, 0);
            LeaseRows(sim, right, id, city.Deposit, city.NightsRented);
            if (TwoPlaces(sim) || sim.State.UnlockChapters >= Balance.Sites.UnlockChapters)
            {
                Label earn = Ui.Text("", "t-small", "t-soft", "t-wrap");
                c.Text(earn, () => "Without you, this place should earn: " + EarnText(c.Sim.SiteForecast(id)));
                left.Add(earn);
            }

            VisualElement row = Ui.Row("wrap");
            row.style.marginTop = 6;
            row.Add(TeamButton(c, id));
            if (owned)
            {
                row.Add(ReasonBtn(c, "Change the building", () => { if (ShopMode.Instance != null) ShopMode.Instance.EnterBuild(); }, () => c.Sim.BuildBlockReason(), "", "Opens the Shop's Build tab: add or remove floor."));
                row.Add(SellButton(c, id, sim.ParkedSites.Count > 0
                    ? "Sells the building at midnight. You and your people go to " + Catalog.PlaceName(sim.ParkedSites[0].Place) + " at once. Dry goods come along; fresh food is lost."
                    : "Sells the building at midnight. You move back to the stand next morning."));
                card.Add(row);
                ReasonLine(c, card, () => { string why = c.Sim.SellLotReason(id); return why == null ? null : "Sell: " + why; });
                return card;
            }
            string other = sim.ParkedSites.Count > 0 ? Catalog.PlaceName(sim.ParkedSites[0].Place) : null;
            Button end = ConfirmBtn(c, "End the lease", "Sure? Sells the furniture", "danger", () => { c.Sim.EndLease(); }, null, other == null
                ? "Ends the lease at midnight. The deposit comes back and the restaurant's furniture sells for half. You move back to the stand next morning."
                : "Ends the lease at midnight. The deposit comes back and the furniture sells for half. You and your people go to " + other + " at once. Dry goods come along; fresh food is lost.");
            c.Enabled(end, () => c.Sim.EndLeaseReason() == null);
            row.Add(end);
            card.Add(row);
            ReasonLine(c, card, () => c.Sim.EndLeaseReason());
            return card;
        }

        /// <summary>Step 5.4: "Your building" under the card's name.</summary>
        private static void OwnedChip(VisualElement head)
        {
            head.Add(Ui.Chip("Your building", "check", "good"));
        }

        /// <summary>Step 5.4: "Sell the building (+$19,200)", asked twice.</summary>
        private static Button SellButton(UiCtx c, string id, string tip)
        {
            System.Func<string> money = () => Simulation.Dollars(c.Sim.SellLotMoney(id));
            Button b = ConfirmBtn(c, "Sell the building (+" + money() + ")", "Sure? You get " + money() + " back", "danger", () => { c.Sim.SellLot(id); }, null, tip,
                () => "Sell the building (+" + money() + ")");
            c.Enabled(b, () => c.Sim.SellLotReason(id) == null);
            return b;
        }

        private static VisualElement ParkedCard(UiCtx c, string id)
        {
            Simulation sim = c.Sim;
            Site s = sim.ParkedSite(id);
            PlaceDef p = sim.PlaceNow(id);
            VisualElement card = Ui.Card();
            card.style.marginTop = 8;
            Employee m = sim.ManagerOf(id);
            VisualElement chip = s.Closed ? Ui.Chip("Closed", "lock", "") : m != null ? Ui.Chip("Run by " + m.Name + " (manager)", "people", "cool") : Ui.Chip("Nobody manages it", "info", "bad");
            VisualElement head = CardHead(id, p.Name, chip);
            card.Add(head);
            bool owned = s.LotPaid > 0;   // step 5.4
            if (owned) OwnedChip(head);
            VisualElement left, right;
            PlaceColumns(card, out left, out right);

            DayReport r = sim.LastReport;
            if (s.Last != null) YesterdayRows(left, true, s.Last.Sales, s.Last.Net, s.Last.Rating);
            else if (r != null && r.PlaceName == p.Name) YesterdayRows(left, true, r.Sales, OwnProfit(r), r.AverageRating);
            else YesterdayRows(left, false, 0, 0, 0);
            LeaseRows(sim, right, id, s.Deposit, s.NightsRented);
            Label earn = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(earn, () => (s.Closed ? "If you open it, it should earn: " : "It should earn: ") + EarnText(c.Sim.SiteForecast(id)));
            left.Add(earn);

            System.Func<string> modeReason = () => c.Sim.SiteModeReason(id, Balance.Sites.ModeRun);
            VisualElement mode = Ui.Switch(c, "Open while you are away", () => !s.Closed, () => c.Sim.SetSiteMode(id, s.Closed ? Balance.Sites.ModeRun : Balance.Sites.ModeClosed));
            c.Enabled(mode, () => modeReason() == null);
            Tooltip.Add(mode, "Closed: it sells nothing and pays no wages. " + (owned ? "Upkeep" : "Rent") + " is still taken.");
            right.Add(mode);
            ReasonLine(c, right, modeReason);

            VisualElement row = Ui.Row("wrap");
            row.style.marginTop = 6;
            Button go = ReasonBtn(c, sim.Phase == DayPhase.Midnight ? "Go there now" : "Go there tonight", () => OpenLeaveCard(id, false), () => c.Sim.SwitchReason(id), "warm", "Choose who comes along. Nothing happens until you confirm.");
            row.Add(go);
            row.Add(TeamButton(c, id));
            double money = sim.EndSiteLeaseMoney(id);
            Button end;
            if (owned) end = SellButton(c, id, "Sells the building at midnight. Its people and dry goods come to you.");
            else
            {
                end = ConfirmBtn(c, "End the lease", "Sure? You get " + Simulation.Dollars(money) + " back", "danger", () => { c.Sim.EndSiteLease(id); }, null,
                    "At midnight, after night " + Balance.City.MinNightsToLeave + ". You get the deposit and half the furniture back. Its people and dry goods come to you.");
                c.Enabled(end, () => c.Sim.EndSiteLeaseReason(id) == null);
            }
            row.Add(end);
            card.Add(row);
            ReasonLine(c, card, () => c.Sim.SwitchReason(id));
            ReasonLine(c, card, () => { string why = c.Sim.EndSiteLeaseReason(id); return why == null ? null : (owned ? "Sell: " : "End the lease: ") + why; });
            if (!_leaveNew && _leaveFor == id) card.Add(BuildLeaveCard(c, id, false));
            return card;
        }

        // ------------------------------------------------------------------ the leaving card (a swap, or a second lease)

        private static VisualElement BuildLeaveCard(UiCtx c, string target, bool newLease)
        {
            Simulation sim = c.Sim;
            PlaceDef p = sim.PlaceNow(target);
            string here = sim.City.Rented;
            string hereName = Catalog.PlaceName(here);
            bool now = sim.Phase == DayPhase.Midnight;

            bool lot = newLease && _leaveLot;   // step 5.4: the second-lease road, buying instead
            string price = Simulation.Dollars(lot ? Simulation.LotPrice(target) : Balance.City.SignCost);

            VisualElement card = Ui.Card("card-tip");
            card.style.marginTop = 8;
            card.Add(Ui.BoldText(lot ? "Buy the building in " + p.TheName : newLease ? "Sign the lease for " + p.TheName : "Go to " + p.Name, "t-big", "t-wrap"));
            if (lot)
                card.Add(Ui.Text("You pay " + price + " today and move there " + (now ? "right now" : "tonight") + ". No rent and no deposit: just " + Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep every midnight. Your stand stays as it is.", "t-wrap"));
            else if (newLease)
                card.Add(Ui.Text("You pay " + Simulation.Dollars(Balance.City.SignCost) + " today and move there " + (now ? "right now" : "tonight") + ", not tomorrow morning. The first 7 nights have no rent. Then "
                    + Simulation.Dollars(sim.RentNow(p.RentPerNight)) + " each night. " + Simulation.Dollars(p.DepositAmount) + " comes back when you leave. Your stand stays as it is.", "t-wrap"));
            else card.Add(Ui.Text(now ? "You move there right now." : "You move there tonight, after closing.", "t-wrap"));

            card.Add(Ui.BoldText("Who comes with you?"));
            _leaveComing.RemoveAll(x => sim.Staff.Find(x) == null || sim.Staff.Find(x).SiteId.Length > 0);   // let go or moved since they were picked
            List<Employee> people = new List<Employee>();
            List<string> always = new List<string>(), leaving = new List<string>();
            foreach (Employee e in sim.PeopleAt(""))
            {
                if (e.IsTemp) continue;   // step 5.2
                if (sim.GoesWithYou(e)) always.Add(e.Name);
                else if (e.MovesTo.Length > 0) leaving.Add(e.Id);
                else if (e.Title == Balance.Growth.TitleManager) people.Insert(0, e);   // the manager first
                else people.Add(e);
            }
            if (people.Count == 0) card.Add(Small("Nobody else works here."));
            else card.Add(Small("Switch on who comes along. Everyone else stays at " + hereName + "."));
            for (int i = 0; i < people.Count; i++)
            {
                Employee e = people[i];
                string id = e.Id;
                VisualElement pick = Ui.Switch(c, e.Name + " (" + (e.Title == Balance.Growth.TitleManager ? "Manager" : e.Role) + "): " + (_leaveComing.Contains(id) ? "comes with you" : "stays"),
                    () => _leaveComing.Contains(id), () => { if (!_leaveComing.Remove(id)) _leaveComing.Add(id); });
                card.Add(pick);
            }
            if (always.Count > 0) card.Add(Small("Always with you: " + string.Join(", ", always.ToArray()) + "."));

            System.Func<List<string>> staying = () =>
            {
                List<string> l = new List<string>();
                for (int i = 0; i < people.Count; i++) if (!_leaveComing.Contains(people[i].Id)) l.Add(people[i].Id);
                return l;
            };
            TripLine(c, card, target, () => _leaveComing);   // step 9.2
            Label forecast = Ui.Text("", "t-wrap");
            forecast.style.marginTop = 6;
            c.Text(forecast, () => "Without you, " + hereName + " should earn: " + EarnText(c.Sim.SiteForecast("", staying())));
            Tooltip.Add(forecast, sim.OwnsPlace(here) ? "A normal weekday, with the building's upkeep." : "A normal weekday. Rent is counted even in the free first week.");
            card.Add(forecast);

            VisualElement warn = Ui.Card("card-warn");
            Label wl = Ui.Text("", "t-wrap");
            System.Func<List<string>> warnings = () =>
            {
                List<string> gone = new List<string>(_leaveComing);
                gone.AddRange(leaving);
                return c.Sim.LeaveWarnings(gone);
            };
            c.Text(wl, () => string.Join("\n", warnings().ToArray()));
            warn.Add(wl);
            c.Visible(warn, () => warnings().Count > 0);
            card.Add(warn);

            System.Func<string> reason = () => lot ? c.Sim.BuyLotReason(target, false, null, _leaveComing) : newLease ? c.Sim.CityRentReason(target, false, null, _leaveComing) : c.Sim.SwitchReason(target, _leaveComing);
            string go = newLease ? (lot ? "Buy for " : "Sign for ") + price + " and move " + (now ? "now" : "tonight") : now ? "Go there now" : "Go there tonight";
            VisualElement row = Ui.Row("wrap");
            row.style.marginTop = 6;
            row.Add(ReasonBtn(c, go, () =>
            {
                List<string> coming = new List<string>(_leaveComing);
                bool ok = lot ? c.Sim.BuyLot(target, false, null, coming) : newLease ? c.Sim.RentRestaurant(target, false, null, coming) : c.Sim.SwitchTo(target, coming);
                if (ok) OpenLeaveCard("", false);
            }, reason, "primary"));
            row.Add(Ui.Btn("Cancel", () => OpenLeaveCard("", false), "", "close"));
            card.Add(row);
            ReasonLine(c, card, reason);
            return card;
        }

        // ------------------------------------------------------------------ the end-of-day report

        private static void BuildReportPlaces(UiCtx c, VisualElement root, DayReport r)
        {
            if (r.SiteLines.Count > 0)
            {
                root.Add(Ui.SectionTitle("Your other places"));
                VisualElement card = Ui.Card();
                if (r.Sites.Exists(s => World.CityOf(s.Place) != Balance.World.Home)) ReportByCity(c, card, r);   // step 9.2
                else for (int i = 0; i < r.SiteLines.Count; i++) card.Add(Ui.Text(r.SiteLines[i], "t-wrap"));
                root.Add(card);
            }
            BuildPlanCard(c, root);
            BuildSiteToDo(root, c.Sim);
        }

        // ------------------------------------------------------------------ staff screens

        private static VisualElement PlaceFilterBar(UiCtx c)
        {
            List<string> ids = c.Sim.SitePlaces();
            if (_placeFilter.Length > 0 && !ids.Contains(_placeFilter)) _placeFilter = "";
            ids.Insert(0, "");
            string[] labels = new string[ids.Count];
            for (int i = 0; i < ids.Count; i++) labels[i] = ids[i].Length == 0 ? "All places" : Catalog.PlaceName(ids[i]);
            return LabeledRow("Place", Ui.Segmented(c, labels, i => _placeFilter == ids[i], i => _placeFilter = ids[i], true), "Show the people of one restaurant.");
        }

        private static string PlaceIdOf(Simulation sim, Employee e) { return e.SiteId.Length > 0 ? e.SiteId : sim.City.Rented; }

        private static IEnumerable<Employee> PeopleShown(Simulation sim)
        {
            if (!TwoPlaces(sim) || _placeFilter.Length == 0) return sim.Staff.People;
            List<Employee> l = new List<Employee>();
            foreach (Employee e in sim.Staff.People) if (PlaceIdOf(sim, e) == _placeFilter) l.Add(e);
            return l;
        }

        private static Column<Employee> PlaceCol(UiCtx c, float width)
        {
            return new Column<Employee>("Place", width)
            {
                SortKey = e => Catalog.PlaceName(PlaceIdOf(c.Sim, e)),
                Text = e => e.AtStand ? "The stand" : e.OnTruck ? "The truck" : Catalog.PlaceName(PlaceIdOf(c.Sim, e)),
                Sub = e => e.MovesTo.Length > 0 ? "moves tonight" : e.Travelling ? c.Sim.TravelText(e) : e.SiteId.Length > 0 ? "" : StatusText(c.Sim, e),
                Tip = "Where this person works."
            };
        }

        /// <summary>"Move to Park side" buttons for one person; with <paramref name="reasons"/> the refusal is written under each.</summary>
        private static VisualElement MoveButtons(UiCtx c, Employee e, bool reasons)
        {
            VisualElement col = Ui.Col();
            string id = e.Id;
            if (e.MovesTo.Length > 0)
            {
                col.Add(Ui.Text("Moves tonight to " + Catalog.PlaceName(e.MovesTo) + ".", "t-small", "t-wrap"));
                return col;
            }
            List<string> places = c.Sim.SitePlaces();
            for (int i = 0; i < places.Count; i++)
            {
                string place = places[i];
                if (place == PlaceIdOf(c.Sim, e)) continue;
                Button b = ReasonBtn(c, "Move to " + Catalog.PlaceName(place) + (c.Sim.StaffTripCost(e, place) > 0 ? " (" + Simulation.Dollars(c.Sim.StaffTripCost(e, place)) + ")" : ""), () => c.Sim.MoveStaff(id, place), () => c.Sim.MoveReason(id, place), "",
                    c.Sim.StaffTripCost(e, place) > 0 ? "Another city: " + Simulation.Dollars(c.Sim.StaffTripCost(e, place)) + " and " + Balance.World.StaffDays + " days on the way."
                    : c.Sim.Phase == DayPhase.Midnight ? "Moves them right now." : "They move at the end of tonight.");
                b.AddToClassList("btn-small");
                b.style.alignSelf = Align.FlexStart;
                col.Add(b);
                if (reasons) ReasonLine(c, col, () => c.Sim.MoveReason(id, place));
            }
            return col;
        }

        private static void BuildPersonPlace(UiCtx c, VisualElement card, Employee e)
        {
            card.Add(Ui.SectionTitle("Place"));
            card.Add(Ui.Text("Works at " + (e.AtStand ? "the stand" : e.OnTruck ? "the truck" : Catalog.PlaceName(PlaceIdOf(c.Sim, e))) + ".", "t-soft"));
            if (e.Travelling) card.Add(Ui.Text(c.Sim.TravelText(e) + ". Half pay until then.", "t-warn", "t-wrap"));   // step 9.2
            card.Add(MoveButtons(c, e, true));
        }
    }
}
