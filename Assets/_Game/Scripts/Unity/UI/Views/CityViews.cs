using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // City window (id "city", key C): the map of neighbourhoods, their listings, and your rented places (step 3.2).
    // Only reads Simulation and calls its rent / lease / stand methods; every rule and every refusal text lives in Core.
    public static partial class GameWindows
    {
        public const string City = "city";

        private static string _cityPick = "office";        // the neighbourhood whose card is open
        private static bool _cityConfirm;                  // the rent card (stand picker + sign button) is open
        private static bool _cityKeep;                     // rent card: keep the stand running with staff
        private static bool _cityBuy;                      // step 5.4: the card is for buying the lot, not renting
        private static readonly List<string> _cityRentStaff = new List<string>();
        private static bool _cityWeekend;                  // traffic chart: weekday or weekend
        private static readonly List<string> _cityStandPick = new List<string>();   // "Your places": staff picked to run the stand

        private static void RegisterCity(WindowManager wm)
        {
            WindowDef w = new WindowDef { Id = City, Title = "City", Icon = "map", Wide = true, Help = "City: the neighbourhoods you can rent a restaurant in, or buy a lot on. Rent is $0 for the first 7 nights, then every night; your own building costs no rent. Press C to open this." };
            w.Subtitle = () => Sim.AtRestaurant ? (TwoPlaces(Sim) ? "You run " + Sim.SiteCount + " restaurants. You are in " : "You work in ") + Sim.HerePlace.TheName : (Sim.City.HasLease ? Sim.MovingText : "You work at your stand on the corner street");
            w.Tab("map", "Map", BuildCityMap, SigCity);
            w.Tab("listings", "Listings", BuildCityListings, SigCity);
            w.Tab("changes", "Changes", BuildCityChanges, SigCity);
            w.Tab("mine", "Your places", BuildCityMine, SigCity);
            w.Tab("franchises", "Franchises", BuildFranchises, SigCity);   // step 5.5
            wm.Register(w);
        }

        private static string SigCity()
        {
            Simulation sim = Sim;
            CityState c = sim.City;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.Day).Append(sim.StreetChanges.All.Count);
            sb.Append(_cityStandPickOpen ? 'o' : '-').Append(_cityPick).Append(_cityConfirm ? 'c' : '-').Append(_cityKeep ? 'k' : '-').Append(_cityWeekend ? 'w' : '-').Append(sim.Phase).Append('|');
            sb.Append(_cityBuy ? 'b' : '-').Append(sim.State.Sites.NewLease).Append(c.LotPaid).Append('|');   // step 5.4
            sb.Append(c.Here).Append(c.Rented).Append(c.MovesInDay).Append(c.NightsRented).Append(c.StandMode).Append('|');
            for (int i = 0; i < _cityRentStaff.Count; i++) sb.Append(_cityRentStaff[i]).Append(',');
            sb.Append('|');
            for (int i = 0; i < _cityStandPick.Count; i++) sb.Append(_cityStandPick[i]).Append(',');
            sb.Append('|').Append(sim.State.ChaptersCompleted).Append(sim.TeamCount).Append(Mathf.FloorToInt((float)sim.Cash / 100f));
            SigSites(sb);   // step 5.1
            SigFranchise(sb);   // step 5.5
            sb.Append(sim.OwnerHas(OwnerCatalog.Ty3)).Append(sim.OwnerHas(OwnerCatalog.Ty4));   // step 5B.1: rent and wages shown
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Map

        private static void BuildCityMap(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Map"));
            root.Add(Ui.Note("Your stand is on the corner street. Pick a neighbourhood to see what its streets are like."));
            // step 4.6: drawn from the grid cells in the catalogue, so new streets only need data
            int cols = 0, rows = 0;
            foreach (PlaceDef p in Catalog.Neighbourhoods) { cols = Mathf.Max(cols, p.MapX + 1); rows = Mathf.Max(rows, p.MapY + 1); }
            for (int y = 0; y < rows; y++)
            {
                VisualElement line = Ui.Row();
                line.style.marginTop = 6;
                for (int x = 0; x < cols; x++)
                {
                    VisualElement cell = null;
                    foreach (PlaceDef p in Catalog.Neighbourhoods)
                        if (p.MapX == x && p.MapY == y) cell = p.IsCorner ? CornerCard(c) : MapCard(c, p.Id);
                    if (cell == null) cell = Ui.El();
                    cell.style.flexGrow = 1;
                    cell.style.flexBasis = 0;
                    line.Add(cell);
                }
                root.Add(line);
            }
            BuildEdgeOfMap(c, root);   // step 5.5
            root.Add(CityDetail(c, c.Sim.PlaceNow(_cityPick) ?? c.Sim.PlaceNow("office")));
        }

        private static VisualElement CornerCard(UiCtx c)
        {
            VisualElement card = Ui.Card();
            card.style.flexGrow = 1;
            card.style.marginLeft = 4; card.style.marginRight = 4;
            card.Add(Ui.BoldText("Corner street"));
            card.Add(Ui.Text("Your stand", "t-small", "t-soft"));
            if (!c.Sim.AtRestaurant) card.Add(Ui.Chip("You are here", "check", "good"));
            Tooltip.Add(card, "Where you started. The stand is yours to keep.");
            return card;
        }

        private static string FansText(PlaceDef p)
        {
            string[] names = new string[p.Fans.Length];
            for (int i = 0; i < names.Length; i++) names[i] = Catalog.CuisineName(p.Fans[i]);
            return "Fans: " + string.Join(", ", names);
        }

        private static VisualElement MapCard(UiCtx c, string id)
        {
            PlaceDef p = c.Sim.PlaceNow(id);
            VisualElement card = Ui.Card();
            card.style.flexGrow = 1;
            card.style.marginLeft = 4; card.style.marginRight = 4;
            card.Add(Ui.BoldText(p.Name, "t-wrap"));
            card.Add(Ui.Text(p.Crowd, "t-small", "t-soft", "t-wrap"));
            if (p.Fans.Length > 0) card.Add(Ui.Text(FansText(p), "t-small", "t-wrap"));   // step 3.7
            bool owned = c.Sim.OwnsPlace(id);   // step 5.4
            card.Add(Ui.Text(owned ? Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep a night" : Simulation.Dollars(c.Sim.RentNow(p.RentPerNight)) + " a night", "t-small"));   // step 5B.1
            if (!owned && c.Sim.State.ChaptersCompleted >= Balance.Lot.UnlockChapters) card.Add(Ui.Text("Lot " + Simulation.Dollars(Simulation.LotPrice(id)), "t-small", "t-soft"));
            VisualElement chips = Ui.Row();
            if (owned) chips.Add(Ui.Chip("Your building", "check", "good"));
            if (c.Sim.City.Here == id) chips.Add(Ui.Chip("You are here", "check", "good"));
            else if (!owned && c.Sim.City.Rented == id) chips.Add(Ui.Chip("Rented", "check", "warm"));
            else if (!owned && c.Sim.ParkedSite(id) != null) chips.Add(Ui.Chip("Yours", "check", "warm"));   // step 5.1
            if (c.Sim.State.Sites.NewLease == id || c.Sim.State.Sites.SwitchTo == id) chips.Add(Ui.Chip("You move here tonight", "clock", "cool"));
            if (c.Sim.State.ChaptersCompleted < p.UnlockChapters) chips.Add(Ui.Chip("Opens after Chapter " + p.UnlockChapters, "clock", ""));
            card.Add(chips);
            string change = c.Sim.StreetChangeText(id);
            if (change.Length > 0) card.Add(Ui.Text(change, "t-small", ChangeClass(c.Sim, id), "t-wrap"));
            c.Class(card, "card-tip", () => _cityPick == id);
            card.RegisterCallback<ClickEvent>(ev => { Ui.Click(); _cityPick = id; _cityConfirm = false; _cityBuy = false; if (_leaveNew) OpenLeaveCard("", false); UiRoot.MarkDirty(); });
            Tooltip.Add(card, "Click to see the details.");
            return card;
        }

        // ------------------------------------------------------------------ the side card: traffic, rent, sign

        private static VisualElement CityDetail(UiCtx c, PlaceDef p)
        {
            Simulation sim = c.Sim;
            VisualElement card = Ui.Card();
            card.style.marginTop = 8;
            card.Add(Ui.SectionTitle(p.Name));
            card.Add(Ui.Text(p.Crowd + ". Good for: " + p.GoodFor + ".", "t-wrap"));
            if (p.Fans.Length > 0) card.Add(Ui.Text(FansText(p), "t-wrap"));   // step 3.7
            bool owned = sim.OwnsPlace(p.Id);   // step 5.4
            foreach (StreetChange ch in sim.StreetChanges.All)
                if (ch.Street == p.Id)
                    card.Add(Ui.Text(ch.Def.Name + " (day " + ch.From + " to " + ch.Until + "): " + ch.Def.Effect + "." + (owned ? "" : " Rent " + Simulation.Dollars(sim.RentNow(Simulation.ChangedRent(Catalog.Place(p.Id), ch.Def))) + " a night while it lasts."), ch.Def.Good ? "t-good" : "t-bad", "t-wrap"));
            if (owned)
            {
                Ui.KeyValue(card, "Building", "Yours", "You bought this lot. No rent and no deposit.");
                Ui.KeyValue(card, "Upkeep", Simulation.Dollars(Balance.Lot.Upkeep) + " a night", "Taken every midnight instead of rent.");
                Label sells = Ui.KeyValue(card, "Sells for", "", "80% of the lot price, half of the floor you added and half of the furniture there. Sell it in Your places at midnight.");
                c.Text(sells, () => Simulation.Dollars(c.Sim.SellLotMoney(p.Id)));
            }
            else
            {
                Ui.KeyValue(card, "Rent", Simulation.RentSplitText(p), "Rent is not taken for your first 7 nights. From the 8th night it is taken at midnight.");
                Ui.KeyValue(card, "Deposit", Simulation.Dollars(p.DepositAmount) + " of the " + Simulation.Dollars(Balance.City.SignCost) + " comes back", "You pay " + Simulation.Dollars(Balance.City.SignCost) + " to sign. The deposit comes back when you end the lease.");
                Ui.KeyValue(card, "Lot price", Simulation.Dollars(Simulation.LotPrice(p.Id)), "Buy the lot and the building on it instead: no rent, " + Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep a night, and you can change its floor. Opens after Chapter " + Balance.Lot.UnlockChapters + ".");
            }
            Ui.KeyValue(card, "Walkers", p.Traffic.ToString("0.0#") + " x the corner street", "How many people walk by compared with your corner street.");
            Ui.KeyValue(card, "Price sense", p.PriceSense > 1.05 ? "Watch every dollar" : p.PriceSense < 0.95 ? "Relaxed about prices" : "Normal", "How much guests mind a high price here.");

            VisualElement tr = Ui.Row();
            tr.style.marginTop = 6;
            tr.Add(Ui.BoldText("People walking by"));
            tr.Add(Ui.Spacer());
            tr.Add(Ui.Segmented(c, new[] { "Weekday", "Weekend" }, i => (i == 1) == _cityWeekend, i => _cityWeekend = i == 1, true));
            card.Add(tr);
            card.Add(TrafficChart(p));
            VisualElement axis = Ui.Row();
            axis.Add(Ui.Text("0:00", "t-small", "t-soft"));
            axis.Add(Ui.Spacer());
            axis.Add(Ui.Text("12:00", "t-small", "t-soft"));
            axis.Add(Ui.Spacer());
            axis.Add(Ui.Text("24:00", "t-small", "t-soft"));
            card.Add(axis);

            if (sim.City.Rented == p.Id || sim.ParkedSite(p.Id) != null)
            {
                card.Add(Ui.Text(owned ? "Your building is here." : "You rent a restaurant here.", "t-wrap"));
                Button mine = Ui.Btn("See it in Your places", () => c.Root.Windows.Open(City, "mine"), "primary");
                mine.style.marginTop = 8;
                card.Add(mine);
                if (!owned && _cityConfirm && _cityBuy) card.Add(BuyHereCard(c, p));
                else if (!owned) BuyButton(c, card, p);   // step 5.4
            }
            else if (sim.City.HasLease && _leaveNew && _leaveFor == p.Id) card.Add(BuildLeaveCard(c, p.Id, true));   // step 5.1
            else if (!_cityConfirm || sim.City.HasLease)
            {
                string label = !sim.City.HasLease ? "Rent this restaurant" : sim.SiteCount < 2 ? "Rent a second restaurant here" : "Rent another restaurant here";
                Button rent = ReasonBtn(c, label, () =>
                {
                    if (c.Sim.City.HasLease) OpenLeaveCard(p.Id, true);
                    else { _cityConfirm = true; _cityBuy = false; _cityKeep = false; _cityRentStaff.Clear(); }
                }, () => c.Sim.CityRentReason(p.Id), "primary", "Opens the rent card. Nothing is paid yet.");
                rent.style.marginTop = 8;
                card.Add(rent);
                Label why = Ui.Text("", "t-small", "t-bad", "t-wrap");
                c.Text(why, () => c.Sim.CityRentReason(p.Id) ?? "");
                card.Add(why);
                BuyButton(c, card, p);   // step 5.4
            }
            else card.Add(RentCard(c, p));
            return card;
        }

        /// <summary>Step 5.4: "Buy a lot" with why not under it. Opens the matching confirm card; nothing is paid yet.</summary>
        private static void BuyButton(UiCtx c, VisualElement card, PlaceDef p)
        {
            Button buy = ReasonBtn(c, "Buy a lot for " + Simulation.Dollars(Simulation.LotPrice(p.Id)), () =>
            {
                Simulation sim = c.Sim;
                bool rentHere = sim.City.Rented == p.Id || sim.ParkedSite(p.Id) != null;
                if (sim.City.HasLease && !rentHere) { OpenLeaveCard(p.Id, true); _leaveLot = true; }
                else { _cityConfirm = true; _cityBuy = true; _cityKeep = false; _cityRentStaff.Clear(); }
            }, () => c.Sim.BuyLotReason(p.Id), "warm", "Opens the buy card. Nothing is paid yet.");
            buy.style.marginTop = 8;
            card.Add(buy);
            ReasonLine(c, card, () => c.Sim.BuyLotReason(p.Id));
        }

        /// <summary>Step 5.4: you rent here already: the building becomes yours at once.</summary>
        private static VisualElement BuyHereCard(UiCtx c, PlaceDef p)
        {
            Simulation sim = c.Sim;
            Site parked = sim.ParkedSite(p.Id);
            double deposit = parked != null ? parked.Deposit : sim.City.Deposit;
            VisualElement card = Ui.Card("card-tip");
            card.style.marginTop = 8;
            card.Add(Ui.BoldText("Buy the building in " + p.TheName));
            card.Add(Ui.Text("You pay " + Simulation.Dollars(Simulation.LotPrice(p.Id)) + " and get your " + Simulation.Dollars(deposit) + " deposit back. Everything stays where it is. No rent from tonight: you pay " + Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep every midnight.", "t-wrap"));
            VisualElement row = Ui.Row("wrap");
            row.style.marginTop = 6;
            row.Add(ReasonBtn(c, "Buy for " + Simulation.Dollars(Simulation.LotPrice(p.Id)), () => { if (sim.BuyLot(p.Id)) { _cityConfirm = false; _cityBuy = false; } }, () => sim.BuyLotReason(p.Id), "warm", "Pays now. The building is yours at once."));
            row.Add(Ui.Btn("Cancel", () => { _cityConfirm = false; _cityBuy = false; }, "", "close"));
            card.Add(row);
            ReasonLine(c, card, () => sim.BuyLotReason(p.Id));
            return card;
        }

        private static VisualElement TrafficChart(PlaceDef p)
        {
            VisualElement chart = Ui.Row();
            chart.style.height = 70;
            chart.style.alignItems = Align.FlexEnd;
            chart.style.marginTop = 4;
            double max = 0.0001;
            double[] v = new double[24];
            for (int h = 0; h < 24; h++) { v[h] = Simulation.TrafficAt(p, h + 0.5, _cityWeekend); if (v[h] > max) max = v[h]; }
            double corner = 0;
            for (int h = 0; h < 24; h++) corner = System.Math.Max(corner, Simulation.TrafficAt(Catalog.CornerStreet, h + 0.5, false));
            max = System.Math.Max(max, corner);   // the same scale for every neighbourhood, so they can be compared
            for (int h = 0; h < 24; h++)
            {
                VisualElement bar = Ui.El("city-bar");
                bar.style.flexGrow = 1;
                bar.style.marginLeft = 1; bar.style.marginRight = 1;
                bar.style.height = Mathf.Max(2f, (float)(v[h] / max * 66.0));
                bar.style.backgroundColor = new Color(0.36f, 0.72f, 0.65f);
                Tooltip.Add(bar, h + ":00 to " + (h + 1) + ":00: about " + v[h].ToString("0.0") + " walkers (the corner street's busiest hour is " + corner.ToString("0.0") + ")");
                chart.Add(bar);
            }
            return chart;
        }

        private static VisualElement RentCard(UiCtx c, PlaceDef p)
        {
            Simulation sim = c.Sim;
            VisualElement card = Ui.Card("card-tip");
            card.style.marginTop = 8;
            bool buy = _cityBuy;   // step 5.4: the same card buys the lot
            string price = Simulation.Dollars(buy ? Simulation.LotPrice(p.Id) : Balance.City.SignCost);
            System.Func<string> reason = () => buy ? sim.BuyLotReason(p.Id, _cityKeep, _cityKeep ? _cityRentStaff : null) : sim.CityRentReason(p.Id, _cityKeep, _cityKeep ? _cityRentStaff : null);
            card.Add(Ui.BoldText((buy ? "Buy the building in " : "Sign the lease for ") + p.TheName));
            if (buy) card.Add(Ui.Text("You pay " + price + " today and move in tomorrow morning. No rent and no deposit: just " + Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep every midnight. It starts the size of a rented restaurant; grow it in the Shop, Build tab.", "t-wrap"));
            else card.Add(Ui.Text("You pay " + Simulation.Dollars(Balance.City.SignCost) + " today and move in tomorrow morning. The first 7 nights have no rent. Then " + Simulation.Dollars(sim.RentNow(p.RentPerNight)) + " each night. " + Simulation.Dollars(p.DepositAmount) + " comes back when you leave, and you can leave after night 7 at midnight.", "t-wrap"));
            card.Add(Ui.BoldText("What about your stand?"));
            card.Add(Ui.Segmented(c, new[] { "Close it", "Let staff run it" }, i => (i == 1) == _cityKeep, i => { _cityKeep = i == 1; if (!_cityKeep) _cityRentStaff.Clear(); }));
            if (_cityKeep)
            {
                card.Add(Ui.Text("Pick one or two people. They work at the stand all day: they cannot work at a restaurant, and they are paid 8 hours. The stand earns " + Ui.Pct(Balance.City.StandOnePerson) + " (one person) or " + Ui.Pct(Balance.City.StandTwoPeople) + " (two) of a usual day.", "t-small", "t-soft", "t-wrap"));
                card.Add(StaffPicker(c, _cityRentStaff));
            }
            else card.Add(Ui.Text("A closed stand earns nothing, and your hot dog stand stays as it is.", "t-small", "t-soft", "t-wrap"));
            VisualElement row = Ui.Row();
            row.style.marginTop = 6;
            Button sign = ReasonBtn(c, (buy ? "Buy for " : "Sign for ") + price, () =>
            {
                List<string> staff = _cityRentStaff.Count > 0 ? new List<string>(_cityRentStaff) : null;
                bool ok = buy ? sim.BuyLot(p.Id, _cityKeep, staff) : sim.RentRestaurant(p.Id, _cityKeep, staff);
                if (ok) { _cityConfirm = false; _cityBuy = false; _cityRentStaff.Clear(); }
            }, reason, "warm", "Pays now. You move in tomorrow.");
            row.Add(sign);
            row.Add(Ui.Btn("Cancel", () => { _cityConfirm = false; _cityBuy = false; _cityRentStaff.Clear(); }, "", "close"));
            card.Add(row);
            string why = reason();
            if (why != null) card.Add(Ui.Text(why, "t-small", "t-bad", "t-wrap"));
            return card;
        }

        private static VisualElement StaffPicker(UiCtx c, List<string> picked)
        {
            VisualElement col = Ui.Col();
            bool any = false;
            List<Employee> people = c.Sim.State.Staff.People;
            for (int i = 0; i < people.Count; i++)
            {
                Employee e = people[i];
                if (e.IsRelative || e.IsTemp) continue;   // step 5.2
                any = true;
                string id = e.Id;
                if (e.SiteId.Length > 0)   // step 5.1: works at another of your restaurants
                {
                    Button away = Ui.Btn(e.Name + " works at " + Catalog.PlaceName(e.SiteId), () => { }, "");
                    away.style.marginTop = 2;
                    away.SetEnabled(false);
                    col.Add(away);
                    continue;
                }
                bool on = picked.Contains(id);
                Button b = Ui.Btn((on ? "Runs the stand: " : "") + e.Name + " (" + e.Role + ")", () => { if (picked.Contains(id)) picked.Remove(id); else picked.Add(id); }, on ? "primary" : "", on ? "check" : null);
                b.style.marginTop = 2;
                col.Add(b);
            }
            if (!any) col.Add(Ui.Text("You have nobody on the team yet. Hire someone first, or close the stand.", "t-small", "t-bad", "t-wrap"));
            return col;
        }

        // ------------------------------------------------------------------ Listings

        private static void BuildCityListings(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Listings"));
            root.Add(Ui.Note("All the streets side by side, with any change that is running. Rent is taken from the 8th night."));
            DataTable<PlaceDef> t = new DataTable<PlaceDef>("city.listings") { Empty = "No listings." };
            t.Filter("All", p => true);
            t.Filter("Day crowd", p => p.Lunch >= 1.0 && p.Late < 1.0);
            t.Filter("Night crowd", p => p.Late >= 1.2 || p.AfterBars >= 1.0);
            t.Filter("Cheap rent", p => p.RentPerNight <= 70);
            t.Filter("Families", p => p.Weekend >= 1.3);
            t.Filter("Commuters", p => p.Commute >= 1.0);
            t.Col(new Column<PlaceDef>("Neighbourhood") { Grow = 1.4f, SortKey = p => p.Name, Text = p => p.Name, Tip = "Click a row to see it on the map." });
            t.Col(new Column<PlaceDef>("Rent", 92) { Right = true, DescFirst = true,SortKey = p => c.Sim.OwnsPlace(p.Id) ? 0.0 : c.Sim.RentNow(p.RentPerNight), Text = p => c.Sim.OwnsPlace(p.Id) ? "Owned" : Simulation.Dollars(c.Sim.RentNow(p.RentPerNight)) + "/night", Tip = "Taken at midnight from the 8th night. None where you own the building." });
            t.Col(new Column<PlaceDef>("Walkers", 70) { Right = true, DescFirst = true, SortKey = p => p.Traffic, Text = p => p.Traffic.ToString("0.0#") + "x", Tip = "People walking by, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Morning", 66) { Right = true, DescFirst = true, SortKey = p => p.Commute, Text = p => p.Commute.ToString("0.0#") + "x", Tip = "The breakfast commute crowd." });
            t.Col(new Column<PlaceDef>("Lunch", 56) { Right = true, DescFirst = true, SortKey = p => p.Lunch, Text = p => p.Lunch.ToString("0.0#") + "x", Tip = "The lunchtime crowd, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Evening", 62) { Right = true, DescFirst = true, SortKey = p => p.Evening, Text = p => p.Evening.ToString("0.0#") + "x", Tip = "The evening crowd, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Late", 52) { Right = true, DescFirst = true, SortKey = p => p.Late, Text = p => p.Late.ToString("0.0#") + "x", Tip = "The late-night crowd, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Weekend", 66) { Right = true, DescFirst = true, SortKey = p => p.Weekend, Text = p => p.Weekend.ToString("0.0#") + "x", Tip = "Walkers on days 6 and 7 of each week." });
            t.Col(new Column<PlaceDef>("Price", 80) { Right = true, DescFirst = true, SortKey = p => p.PriceSense, Text = p => p.PriceSense > 1.05 ? "Sensitive" : p.PriceSense < 0.95 ? "Relaxed" : "Normal", Tip = "How much guests mind a high price here." });
            t.Col(new Column<PlaceDef>("Crowd") { Grow = 1.6f, Text = p => p.Crowd, Tip = "Who walks by, and when." });
            t.Col(new Column<PlaceDef>("", 90)
            {
                Cell = (cx, p) =>
                {
                    Button b = Ui.Btn(cx.Sim.City.Here == p.Id ? "Here" : cx.Sim.City.Rented == p.Id || cx.Sim.ParkedSite(p.Id) != null ? "Yours" : "See", () => { _cityPick = p.Id; _cityConfirm = false; _cityBuy = false; cx.Root.Windows.Open(City, "map"); }, "", null);
                    b.AddToClassList("btn-small");
                    return b;
                }
            });
            root.Add(t.Build(c, () =>
            {
                PlaceDef[] now = new PlaceDef[Catalog.Neighbourhoods.Length];
                for (int i = 0; i < now.Length; i++) now[i] = c.Sim.PlaceNow(Catalog.Neighbourhoods[i].Id);
                return now;
            }));
        }

        // ------------------------------------------------------------------ Changes (step 4.6)

        private static string ChangeClass(Simulation sim, string street)
        {
            StreetChange ch = sim.StreetChanges.Running(street, sim.Day) ?? sim.StreetChanges.Coming(street, sim.Day);
            return ch != null && ch.Def.Good ? "t-good" : "t-bad";
        }

        private static void BuildCityChanges(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            root.Add(Ui.SectionTitle("Changes"));
            root.Add(Ui.Note("From Chapter 5, one or two streets change each season. The paper says so a week ahead."));
            DataTable<StreetChange> t = new DataTable<StreetChange>("city.changes") { Empty = "Nothing is changing right now." };
            t.Filter("All", ch => true);
            t.Filter("Now", ch => ch.Running(sim.Day));
            t.Filter("Coming", ch => ch.From > sim.Day);
            t.Filter("Your streets", ch => sim.City.Rented == ch.Street || sim.ParkedSite(ch.Street) != null);
            t.Col(new Column<StreetChange>("Street") { Grow = 1.2f, SortKey = ch => Catalog.Place(ch.Street).Name, Text = ch => Catalog.Place(ch.Street).Name });
            t.Col(new Column<StreetChange>("What") { Grow = 1.4f, SortKey = ch => ch.Def.Name, Text = ch => ch.Def.Name, Sub = ch => ch.Def.Good ? "Good news" : "Bad news" });
            t.Col(new Column<StreetChange>("Effect") { Grow = 1.4f, Text = ch => ch.Def.Effect });
            t.Col(new Column<StreetChange>("Rent", 90) { Right = true, DescFirst = true, SortKey = ch => sim.RentNow(Simulation.ChangedRent(Catalog.Place(ch.Street), ch.Def)), Text = ch => Simulation.Dollars(sim.RentNow(Simulation.ChangedRent(Catalog.Place(ch.Street), ch.Def))) + "/night", Sub = ch => sim.OwnsPlace(ch.Street) ? "you own: no rent" : "usually " + Simulation.Dollars(sim.RentNow(Catalog.Place(ch.Street).RentPerNight)) });
            t.Col(new Column<StreetChange>("When", 110) { SortKey = ch => ch.From, Text = ch => ch.Running(sim.Day) ? "Now" : "Day " + ch.From, Sub = ch => "until day " + ch.Until });
            root.Add(t.Build(c, () => sim.StreetChanges.All.ToArray()));
        }

        // ------------------------------------------------------------------ Your places: the stand (the rest is in SiteViews.cs)

        private static void BuildStandControls(UiCtx c, VisualElement stand)
        {
            Simulation sim = c.Sim;
            CityState city = sim.City;
            stand.Add(Ui.Segmented(c, new[] { "Closed", "Run by staff" }, i => (i == 1) == (city.StandMode == Balance.City.ModeStaff), i =>
            {
                if (i == 0) sim.SetStand(Balance.City.ModeClosed, null);
                else
                {
                    _cityStandPick.Clear();
                    _cityStandPick.AddRange(city.StandStaff);
                    _cityStandPickOpen = true;
                }
            }));
            if (city.StandMode == Balance.City.ModeStaff && sim.StandStaffCount > 0 && !_cityStandPickOpen)
            {
                string names = "";
                List<Employee> run = sim.StandStaffPeople();
                for (int i = 0; i < run.Count; i++) names += (i > 0 ? " and " : "") + run[i].Name;
                stand.Add(Ui.Text(names + (run.Count > 1 ? " run" : " runs") + " the stand. It earns about " + Simulation.Dollars(city.Baseline * (run.Count > 1 ? Balance.City.StandTwoPeople : Balance.City.StandOnePerson)) + " a night, and they are paid 8 hours.", "t-wrap"));
                stand.Add(Ui.Btn("Change who runs it", () => { _cityStandPick.Clear(); _cityStandPick.AddRange(city.StandStaff); _cityStandPickOpen = true; }));
            }
            else if (city.StandMode == Balance.City.ModeClosed && !_cityStandPickOpen) stand.Add(Ui.Text("The stand is closed. It earns nothing and costs nothing.", "t-small", "t-soft", "t-wrap"));
            if (_cityStandPickOpen)
            {
                stand.Add(Ui.Text("Pick one or two people. They work at the stand all day and are paid 8 hours.", "t-small", "t-soft", "t-wrap"));
                stand.Add(StaffPicker(c, _cityStandPick));
                VisualElement row = Ui.Row();
                row.style.marginTop = 4;
                row.Add(ReasonBtn(c, "Done", () => { if (sim.SetStand(Balance.City.ModeStaff, new List<string>(_cityStandPick))) _cityStandPickOpen = false; }, () => sim.StandReason(Balance.City.ModeStaff, _cityStandPick), "warm"));
                row.Add(Ui.Btn("Cancel", () => { _cityStandPickOpen = false; }, "", "close"));
                stand.Add(row);
                string r = sim.StandReason(Balance.City.ModeStaff, _cityStandPick);
                if (r != null) stand.Add(Ui.Text(r, "t-small", "t-bad", "t-wrap"));
            }
        }

        private static bool _cityStandPickOpen;
    }
}
