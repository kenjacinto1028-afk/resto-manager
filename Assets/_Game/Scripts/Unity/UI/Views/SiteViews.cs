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
            root.Add(Ui.SectionTitle("Your places"));
            BuildPlanCard(c, root);
            BuildSiteToDo(root, sim);

            if (!city.HasLease)
            {
                VisualElement none = Ui.Card();
                none.Add(Ui.BoldText("No restaurant yet", "t-big"));
                none.Add(Ui.Text(sim.CityRentReason("office") == null || sim.State.ChaptersCompleted >= Balance.City.ChaptersNeeded ? "Open the map and pick a neighbourhood." : "Finish Chapter " + Balance.City.ChaptersNeeded + " first. Then you can rent a restaurant.", "t-wrap"));
                none.Add(Ui.Btn("Open the map", () => c.Root.Windows.Open(City, "map"), "primary"));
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
            stand.Add(Ui.BoldText("The stand on the corner street", "t-big"));
            if (!city.HasLease)
            {
                stand.Add(Ui.Chip("You are here", "check", "good"));
                stand.Add(Ui.Text("You run it yourself. Rent a restaurant to open a second place.", "t-wrap"));
            }
            else if (!city.AtRestaurant)
            {
                stand.Add(Ui.Chip("You are here until you move in", "check", "good"));
                stand.Add(Ui.Text("You can choose who minds the stand once you have moved in.", "t-small", "t-soft", "t-wrap"));
            }
            else
            {
                stand.Add(Ui.Text("You are at your restaurant in " + sim.HerePlace.TheName + ".", "t-wrap"));
                BuildStandControls(c, stand);
            }
            root.Add(stand);

            if (city.HasLease && sim.State.ChaptersCompleted >= Balance.Sites.UnlockChapters && sim.SiteCount < sim.MaxSites)
            {
                root.Add(Ui.Note("You can rent another restaurant or buy a lot. Pick a street on the map."));
                root.Add(Ui.Btn("Open the map", () => c.Root.Windows.Open(City, "map"), ""));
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

        private static VisualElement CardHead(string name, VisualElement chip)
        {
            VisualElement head = Ui.Row("wrap");
            Label n = Ui.BoldText(name, "t-big");
            n.style.flexGrow = 1;
            head.Add(n);
            head.Add(chip);
            return head;
        }

        private static void YesterdayRows(VisualElement card, bool known, double sales, double profit, double stars)
        {
            if (!known) { Ui.KeyValue(card, "Yesterday", "No numbers yet", "Fills in after a night there."); return; }
            Ui.KeyValue(card, "Yesterday's sales", Ui.Money(sales), "What guests paid there.");
            Label p = Ui.KeyValue(card, "Yesterday's profit", Ui.Signed(profit), "Sales minus food, wages and rent or upkeep.");
            p.AddToClassList(profit < 0 ? "t-bad" : "t-good");
            Ui.KeyValue(card, "Yesterday's stars", stars > 0 ? Ui.StarsText(stars) : "no ratings", "The rating guests gave.");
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
            string team = sim.SiteDaysKnown(place) > 0 ? crew.ToString("0.#") + " of " + sim.CrewNeed(place) + " people" : crew.ToString("0.#") + " people";
            Ui.KeyValue(card, "Team", team + (sim.ManagerOf(place) != null ? " and a manager" : ""), "People who work there against how many it needs, not counting the manager. Part-timers count half.");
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
                _selStaff = "";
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
            card.Add(CardHead(p.Name, city.AtRestaurant ? Ui.Chip("You are here", "check", "good") : Ui.Chip("Moving in tomorrow", "clock", "warm")));
            bool owned = sim.OwnsPlace(id);   // step 5.4
            if (owned) OwnedChip(card);

            DayReport r = sim.LastReport;
            SiteRow away = r != null ? r.Sites.Find(x => x.Place == id) : null;   // you came here at this midnight
            if (away != null) YesterdayRows(card, true, away.Sales, away.Net, away.Rating);
            else if (r != null && r.PlaceName == p.Name) YesterdayRows(card, true, r.Sales, OwnProfit(r), r.AverageRating);
            else YesterdayRows(card, false, 0, 0, 0);
            LeaseRows(sim, card, id, city.Deposit, city.NightsRented);
            if (TwoPlaces(sim) || sim.State.ChaptersCompleted >= Balance.Sites.UnlockChapters)
            {
                Label earn = Ui.Text("", "t-small", "t-soft", "t-wrap");
                c.Text(earn, () => "Without you, this place should earn: " + EarnText(c.Sim.SiteForecast(id)));
                card.Add(earn);
            }

            VisualElement row = Ui.Row("wrap");
            row.style.marginTop = 6;
            row.Add(TeamButton(c, id));
            if (owned)
            {
                row.Add(ReasonBtn(c, "Change the building", () => { if (ShopMode.Instance != null) ShopMode.Instance.EnterBuild(); }, () => c.Sim.BuildBlockReason(), "primary", "Opens the Shop's Build tab: add or remove floor."));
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
        private static void OwnedChip(VisualElement card)
        {
            VisualElement chip = Ui.Chip("Your building", "check", "good");
            chip.style.alignSelf = Align.FlexStart;
            card.Add(chip);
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
            card.Add(CardHead(p.Name, chip));
            bool owned = s.LotPaid > 0;   // step 5.4
            if (owned) OwnedChip(card);

            DayReport r = sim.LastReport;
            if (s.Last != null) YesterdayRows(card, true, s.Last.Sales, s.Last.Net, s.Last.Rating);
            else if (r != null && r.PlaceName == p.Name) YesterdayRows(card, true, r.Sales, OwnProfit(r), r.AverageRating);
            else YesterdayRows(card, false, 0, 0, 0);
            LeaseRows(sim, card, id, s.Deposit, s.NightsRented);
            Label earn = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(earn, () => (s.Closed ? "If you open it, it should earn: " : "It should earn: ") + EarnText(c.Sim.SiteForecast(id)));
            card.Add(earn);

            System.Func<string> modeReason = () => c.Sim.SiteModeReason(id, Balance.Sites.ModeRun);
            VisualElement mode = Ui.Segmented(c, new[] { "Open", "Closed" }, i => (i == 1) == s.Closed, i => c.Sim.SetSiteMode(id, i == 0 ? Balance.Sites.ModeRun : Balance.Sites.ModeClosed), true);
            c.Enabled(mode, () => modeReason() == null);
            card.Add(LabeledRow("While you are away", mode, "Closed: it sells nothing and pays no wages. " + (owned ? "Upkeep" : "Rent") + " is still taken."));
            ReasonLine(c, card, modeReason);

            VisualElement row = Ui.Row("wrap");
            row.style.marginTop = 6;
            Button go = ReasonBtn(c, sim.Phase == DayPhase.Midnight ? "Go there now" : "Go there tonight", () => OpenLeaveCard(id, false), () => c.Sim.SwitchReason(id), "primary", "Choose who comes along. Nothing happens until you confirm.");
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
            card.Add(Ui.BoldText(lot ? "Buy the building in " + p.TheName : newLease ? "Sign the lease for " + p.TheName : "Go to " + p.Name, "t-big"));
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
            else card.Add(Small("Click a person to take them along. Everyone else stays at " + hereName + "."));
            for (int i = 0; i < people.Count; i++)
            {
                Employee e = people[i];
                string id = e.Id;
                bool on = _leaveComing.Contains(id);
                Button b = Ui.Btn(e.Name + " (" + (e.Title == Balance.Growth.TitleManager ? "Manager" : e.Role) + "): " + (on ? "comes with you" : "stays"),
                    () => { if (_leaveComing.Contains(id)) _leaveComing.Remove(id); else _leaveComing.Add(id); }, "", on ? "check" : null);
                if (on) b.AddToClassList("btn-on");
                b.style.marginTop = 2;
                card.Add(b);
            }
            if (always.Count > 0) card.Add(Small("Always with you: " + string.Join(", ", always.ToArray()) + "."));

            System.Func<List<string>> staying = () =>
            {
                List<string> l = new List<string>();
                for (int i = 0; i < people.Count; i++) if (!_leaveComing.Contains(people[i].Id)) l.Add(people[i].Id);
                return l;
            };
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
                for (int i = 0; i < r.SiteLines.Count; i++) card.Add(Ui.Text(r.SiteLines[i], "t-wrap"));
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
                Sub = e => e.MovesTo.Length > 0 ? "moves tonight" : e.SiteId.Length > 0 ? "" : StatusText(c.Sim, e),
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
                Button b = ReasonBtn(c, "Move to " + Catalog.PlaceName(place), () => c.Sim.MoveStaff(id, place), () => c.Sim.MoveReason(id, place), "",
                    c.Sim.Phase == DayPhase.Midnight ? "Moves them right now." : "They move at the end of tonight.");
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
            card.Add(MoveButtons(c, e, true));
        }
    }
}
