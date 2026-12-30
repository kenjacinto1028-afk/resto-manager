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

        private static PageDef RegisterCity(WindowDef town)
        {
            PageDef w = town.Page(City, "City");
            w.Help = "City: the neighbourhoods you can rent a restaurant in, or buy a lot on. Rent is $0 for the first 7 nights, then every night; your own building costs no rent. Press C to open this.";
            w.Subtitle = () => Sim.AtRestaurant ? (TwoPlaces(Sim) ? "You run " + Sim.SiteCount + " restaurants. You are in " : "You work in ") + Sim.HerePlace.TheName : (Sim.City.HasLease ? Sim.MovingText : "You work at your stand on the corner street");
            w.Tab("map", "Map", BuildCityMap, SigCity);
            w.Tab("world", "World", BuildWorldMap, SigCity);   // step 9.2
            w.Tab("landmark", "Landmark", BuildLandmark, SigCity);   // step 14.0
            w.Tab("listings", "Listings", BuildCityListings, SigCity);
            w.Tab("changes", "Changes", BuildCityChanges, SigCity);
            w.Tab("mine", "Your places", BuildCityMine, SigCity);
            w.Tab("franchises", "Franchises", BuildFranchises, SigCity);   // step 5.5
            return w;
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
            sb.Append('|').Append(sim.State.UnlockChapters).Append(sim.TeamCount).Append(Mathf.FloorToInt((float)sim.Cash / 100f));
            SigSites(sb);   // step 5.1
            SigWorld(sb);   // step 9.2
            SigLandmark(sb);   // step 14.0
            SigFranchise(sb);   // step 5.5
            sb.Append(sim.Bonds.Places.Count);   // step 8.3
            sb.Append(sim.OwnerHas(OwnerCatalog.Ty3)).Append(sim.OwnerHas(OwnerCatalog.Ty4));   // step 5B.1: rent and wages shown
            return sb.ToString();
        }

        // ------------------------------------------------------------------ Map

        private static void BuildCityMap(UiCtx c, VisualElement root)
        {
            // step 4.6: drawn from the grid cells in the catalogue, so new streets only need data
            string city = CityShown(c.Sim);   // step 9.2: one city at a time
            BuildCityPath(c, root, city);
            int cols = 0, rows = 0;
            foreach (PlaceDef p in World.Streets(city)) { cols = Mathf.Max(cols, p.MapX + 1); rows = Mathf.Max(rows, p.MapY + 1); }
            for (int y = 0; y < rows; y++)
            {
                VisualElement line = Ui.Row("city-street");
                for (int x = 0; x < cols; x++)
                {
                    VisualElement cell = null;
                    foreach (PlaceDef p in World.Streets(city))
                        if (p.MapX == x && p.MapY == y) cell = p.IsCorner ? CornerCard(c) : MapCard(c, p.Id);
                    if (cell == null) cell = Ui.El("city-gap");
                    line.Add(cell);
                }
                root.Add(line);
            }
            if (city == Balance.World.Home) BuildEdgeOfMap(c, root);   // step 5.5
            else   // step 9.2
            {
                root.Add(Ui.SectionTitle("Goals of " + World.Name(city)));
                CityGoals(c, root, city);
            }

            // the card beside the map: it opens with the tab and survives a rebuild
            WindowManager wm = c.Root.Windows;
            string open = wm.PendingDetailKey;
            if (open != null ? open.StartsWith("city/") : wm.FreshBuild && !wm.DetailOpen)
            {
                if (FranchiseState.SpotById(_frPick) != null) ShowSpot(c, _frPick);
                else
                {
                    if (World.CityOf(_cityPick) != city) PickPlace(World.Streets(city).Find(p => !p.IsCorner).Id);
                    ShowPlace(c, c.Sim.PlaceNow(_cityPick) != null ? _cityPick : "office");
                }
            }
        }

        /// <summary>A street's picture, or a tile in the street's colour.</summary>
        private static VisualElement PlacePic(string id)
        {
            string colour = id == "office" ? "blue" : id == "nightlife" ? "purple" : id == "station" ? "gold" : id == "park" ? "green" : id == "theatre" ? "pink" : id == Balance.City.CornerId ? "red"
                : id == "campus" || id == "marina" || id == "towers" || id == "lift" ? "blue" : id == "quay" || id == "riverside" || id == "boardwalk" ? "mint" : id == "stadium" || id == "village" ? "green" : id == "neon" ? "purple" : id == "suburbs" || id == "piazza" ? "pink" : id == "oldtown" ? "gold" : "orange";
            return Ui.Pic("place_" + id, colour, id == Balance.City.CornerId ? "shop" : "building");
        }

        private static VisualElement TownBlock(string id, string name, VisualElement col)
        {
            VisualElement card = Ui.Card("city-block");
            card.Add(PlacePic(id));
            col.AddToClassList("city-block-text");
            col.Insert(0, Ui.BoldText(name, "t-wrap"));
            card.Add(col);
            return card;
        }

        private static VisualElement CornerCard(UiCtx c)
        {
            VisualElement col = Ui.Col();
            col.Add(Ui.Text("Your stand. " + Catalog.CornerStreet.Crowd, "t-small", "t-soft", "t-wrap"));
            if (!c.Sim.AtRestaurant) col.Add(TownChips(Ui.Chip("You are here", "check", "good")));
            VisualElement card = TownBlock(Balance.City.CornerId, "Corner street", col);
            Tooltip.Add(card, "Where you started. The stand is yours to keep.");
            return card;
        }

        private static VisualElement TownChips(params VisualElement[] chips)
        {
            VisualElement row = Ui.Row("wrap");
            for (int i = 0; i < chips.Length; i++) row.Add(chips[i]);
            return row;
        }

        private static string FansText(PlaceDef p)
        {
            string[] names = new string[p.Fans.Length];
            for (int i = 0; i < names.Length; i++) names[i] = Catalog.CuisineName(p.Fans[i]);
            return "Fans of: " + string.Join(", ", names);
        }

        private static List<VisualElement> PlaceChips(Simulation sim, PlaceDef p)
        {
            string id = p.Id;
            bool owned = sim.OwnsPlace(id);   // step 5.4
            List<VisualElement> l = new List<VisualElement>();
            if (owned) l.Add(Ui.Chip("Your building", "check", "good"));
            if (sim.City.Here == id) l.Add(Ui.Chip("You are here", "check", "good"));
            else if (!owned && sim.City.Rented == id) l.Add(Ui.Chip("Rented", "check", "warm"));
            else if (!owned && sim.ParkedSite(id) != null) l.Add(Ui.Chip("Yours", "check", "warm"));   // step 5.1
            if (sim.State.Sites.NewLease == id || sim.State.Sites.SwitchTo == id) l.Add(Ui.Chip("You move here tonight", "clock", "cool"));
            if (sim.State.UnlockChapters < p.UnlockChapters) l.Add(Ui.Chip("Opens after Chapter " + p.UnlockChapters, "lock"));
            return l;
        }

        private static VisualElement MapCard(UiCtx c, string id)
        {
            PlaceDef p = c.Sim.PlaceNow(id);
            VisualElement col = Ui.Col();
            col.Add(Ui.Text(p.Crowd, "t-small", "t-soft", "t-wrap"));
            col.Add(Ui.BoldText(c.Sim.OwnsPlace(id) ? Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep a night" : Simulation.Dollars(c.Sim.RentNow(p.RentPerNight)) + " a night", "t-small"));   // step 5B.1
            col.Add(TownChips(PlaceChips(c.Sim, p).ToArray()));
            string rhythm = c.Sim.StreetRhythmText(id);   // step 9.1
            if (rhythm.Length > 0) col.Add(Ui.BoldText(rhythm, "t-small", "t-wrap"));
            string change = c.Sim.StreetChangeText(id);
            if (change.Length > 0) col.Add(Ui.Text(change, "t-small", ChangeClass(c.Sim, id), "t-wrap"));
            VisualElement card = TownBlock(id, p.Name, col);
            card.AddToClassList("city-pick");
            c.Class(card, "on", () => _frPick.Length == 0 && _cityPick == id);
            card.RegisterCallback<ClickEvent>(ev => { Ui.Click(); PickPlace(id); ShowPlace(c, id); UiRoot.MarkDirty(); });
            Tooltip.Add(card, "Click to see the details.");
            return card;
        }

        private static void PickPlace(string id)
        {
            _frPick = "";
            _cityPick = id;
            _cityConfirm = false;
            _cityBuy = false;
            if (_leaveNew) OpenLeaveCard("", false);
        }

        private static void ShowPlace(UiCtx c, string id)
        {
            c.Root.Windows.ShowDetail("city/" + id, (dc, root) => BuildPlaceCard(dc, root, id));
        }

        // ------------------------------------------------------------------ the detail card: the street, traffic, rent, sign

        private static void BuildPlaceCard(UiCtx c, VisualElement root, string id)
        {
            Simulation sim = c.Sim;
            PlaceDef p = sim.PlaceNow(id);
            if (p == null) return;
            if (p.IsCorner)
            {
                TownCardTop(root, PlacePic(p.Id), p.Name, "Your stand is here. " + p.Crowd + ".");
                if (!sim.AtRestaurant) root.Add(TownChips(Ui.Chip("You are here", "check", "good")));
                root.Add(Ui.Big3(c, ("Rent a night", () => "$0"), ("Walkers", () => TownTimes(p.Traffic)), ("Weekend", () => TownTimes(p.Weekend))));
                TrafficBlock(c, root, p);
                root.Add(Ui.Btn("See it in Your places", () => c.Root.Windows.Open(City, "mine")));
                return;
            }
            bool owned = sim.OwnsPlace(p.Id);   // step 5.4
            bool rentedHere = sim.City.Rented == p.Id || sim.ParkedSite(p.Id) != null;
            bool picked = _cityPick == p.Id;

            // a card that is asking to confirm shows only that
            if (picked && _cityConfirm && !owned && (_cityBuy ? rentedHere : !rentedHere && !sim.City.HasLease))
            {
                root.Add(Ui.TitleText(p.Name, "detail-title"));
                root.Add(_cityBuy && rentedHere ? BuyHereCard(c, p) : RentCard(c, p));
                return;
            }
            if (!rentedHere && sim.City.HasLease && _leaveNew && _leaveFor == p.Id)
            {
                root.Add(Ui.TitleText(p.Name, "detail-title"));
                root.Add(BuildLeaveCard(c, p.Id, true));   // step 5.1
                return;
            }

            TownCardTop(root, PlacePic(p.Id), p.Name, p.Crowd + ". Good for: " + p.GoodFor + ".");
            root.Add(TownChips(PlaceChips(sim, p).ToArray()));
            string rhythm = sim.StreetRhythmText(p.Id);   // step 9.1
            if (rhythm.Length > 0) root.Add(Ui.BoldText(rhythm + ".", "t-wrap"));
            foreach (StreetChange ch in sim.StreetChanges.All)
                if (ch.Street == p.Id)
                    root.Add(Ui.Text(ch.Def.Name + " (day " + ch.From + " to " + ch.Until + "): " + ch.Def.Effect + "." + (owned ? "" : " Rent " + Simulation.Dollars(sim.RentNow(Simulation.ChangedRent(Catalog.Place(p.Id), ch.Def))) + " a night while it lasts."), ch.Def.Good ? "t-good" : "t-bad", "t-small", "t-wrap"));

            if (owned)
            {
                VisualElement boxes = Ui.Big3(c, ("Upkeep a night", () => Simulation.Dollars(Balance.Lot.Upkeep)), ("Sells for", () => Simulation.Dollars(c.Sim.SellLotMoney(p.Id))), ("Walkers", () => TownTimes(p.Traffic)));
                Tooltip.Add(boxes, "You bought this lot: no rent and no deposit. Upkeep is taken every midnight. Selling gives 80% of the lot price, half of the floor you added and half of the furniture there; sell it in Your places at midnight.");
                root.Add(boxes);
            }
            else
            {
                VisualElement boxes = Ui.Big3(c, ("Rent a night", () => Simulation.Dollars(c.Sim.RentNow(p.RentPerNight))), ("To sign", () => Simulation.Dollars(Balance.City.SignCost)), ("Comes back", () => Simulation.Dollars(p.DepositAmount)));
                Tooltip.Add(boxes, "Signing is " + Simulation.RentSplitText(p) + ". The deposit comes back when you end the lease. Rent is not taken for your first 7 nights; from the 8th night it is taken at midnight.");
                root.Add(boxes);
                Ui.KeyValue(root, "Lot price", Simulation.Dollars(Simulation.LotPrice(p.Id)), "Buy the lot and the building on it instead: no rent, " + Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep a night, and you can change its floor. Opens after Chapter " + Balance.Lot.UnlockChapters + ".");
            }
            Ui.KeyValue(root, "Walkers", TownTimes(p.Traffic) + " the corner", "How many people walk by compared with your corner street.");
            Ui.KeyValue(root, "Morning, lunch", TownTimes(p.Commute) + ", " + TownTimes(p.Lunch), "The breakfast commute crowd and the lunchtime crowd, compared with the corner street.");
            Ui.KeyValue(root, "Evening, late", TownTimes(p.Evening) + ", " + TownTimes(p.Late), "The evening and late-night crowds, compared with the corner street.");
            Ui.KeyValue(root, "Weekend", TownTimes(p.Weekend), "Walkers on days 6 and 7 of each week.");
            Ui.KeyValue(root, "Prices", PriceSenseText(p), "How much guests mind a high price here.");
            StreetRival rival = sim.State.StreetRivals.OnStreet(p.Id);
            if (rival != null && rival.Active) Ui.KeyValue(root, "Rival", rival.Def.Shop, "Who else sells food on this street. See Town, Rivals.");
            if (p.Fans.Length > 0) root.Add(Ui.Text(FansText(p), "t-small", "t-wrap"));   // step 3.7

            // the one main button, then the others
            if (rentedHere)
            {
                root.Add(Ui.Btn("See it in Your places", () => c.Root.Windows.Open(City, "mine"), "primary"));
                if (!owned) BuyButton(c, root, p);   // step 5.4
            }
            else
            {
                string label = !sim.City.HasLease ? "Rent this restaurant" : sim.SiteCount < 2 ? "Rent a second restaurant here" : "Rent another restaurant here";
                Button rent = Ui.Btn(label, () =>
                {
                    PickPlace(p.Id);
                    if (c.Sim.City.HasLease) OpenLeaveCard(p.Id, true);
                    else { _cityConfirm = true; _cityKeep = false; _cityRentStaff.Clear(); }
                }, "primary");
                Tooltip.Add(rent, "Opens the rent card. Nothing is paid yet.");
                root.Add(Ui.Why(c, rent, () => c.Sim.CityRentReason(p.Id)));
                BuyButton(c, root, p);   // step 5.4
            }
            TrafficBlock(c, root, p);
        }

        private static void TownCardTop(VisualElement root, VisualElement picture, string title, string lead)
        {
            VisualElement hero = Ui.Hero(picture);
            hero.AddToClassList("city-hero");
            root.Add(hero);
            root.Add(Ui.TitleText(title, "detail-title"));
            root.Add(Ui.Lead(lead));
        }

        private static string TownTimes(double v) { return v.ToString("0.0#") + "x"; }

        private static string PriceSenseText(PlaceDef p) { return p.PriceSense > 1.05 ? "Watch every dollar" : p.PriceSense < 0.95 ? "Relaxed" : "Normal"; }

        private static void TrafficBlock(UiCtx c, VisualElement root, PlaceDef p)
        {
            root.Add(Ui.SectionTitle("People walking by"));
            root.Add(Ui.Segmented(c, new[] { "Weekday", "Weekend" }, i => (i == 1) == _cityWeekend, i => _cityWeekend = i == 1, true));
            root.Add(TrafficChart(p));
            VisualElement axis = Ui.Row();
            axis.Add(Ui.Text("0:00", "t-small", "t-soft"));
            axis.Add(Ui.Spacer());
            axis.Add(Ui.Text("12:00", "t-small", "t-soft"));
            axis.Add(Ui.Spacer());
            axis.Add(Ui.Text("24:00", "t-small", "t-soft"));
            root.Add(axis);
        }

        /// <summary>Step 5.4: "Buy a lot" with why not under it. Opens the matching confirm card; nothing is paid yet.</summary>
        private static void BuyButton(UiCtx c, VisualElement card, PlaceDef p)
        {
            Button buy = Ui.Btn("Buy a lot for " + Simulation.Dollars(Simulation.LotPrice(p.Id)), () =>
            {
                Simulation sim = c.Sim;
                bool rentHere = sim.City.Rented == p.Id || sim.ParkedSite(p.Id) != null;
                PickPlace(p.Id);
                if (sim.City.HasLease && !rentHere) { OpenLeaveCard(p.Id, true); _leaveLot = true; }
                else { _cityConfirm = true; _cityBuy = true; _cityKeep = false; _cityRentStaff.Clear(); }
            }, "warm");
            Tooltip.Add(buy, "Opens the buy card. Nothing is paid yet.");
            buy.style.marginTop = 6;
            card.Add(Ui.Why(c, buy, () => c.Sim.BuyLotReason(p.Id)));
        }

        /// <summary>Step 5.4: you rent here already: the building becomes yours at once.</summary>
        private static VisualElement BuyHereCard(UiCtx c, PlaceDef p)
        {
            Simulation sim = c.Sim;
            Site parked = sim.ParkedSite(p.Id);
            double deposit = parked != null ? parked.Deposit : sim.City.Deposit;
            VisualElement card = Ui.Card("card-tip");
            card.style.marginTop = 8;
            card.Add(Ui.BoldText("Buy the building in " + p.TheName, "t-wrap"));
            card.Add(Ui.Text("You pay " + Simulation.Dollars(Simulation.LotPrice(p.Id)) + " and get your " + Simulation.Dollars(deposit) + " deposit back. Everything stays where it is. No rent from tonight: you pay " + Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep every midnight.", "t-wrap"));
            VisualElement row = Ui.Row("wrap");
            row.style.marginTop = 6;
            row.Add(ReasonBtn(c, "Buy for " + Simulation.Dollars(Simulation.LotPrice(p.Id)), () => { if (sim.BuyLot(p.Id)) { _cityConfirm = false; _cityBuy = false; } }, () => sim.BuyLotReason(p.Id), "primary", "Pays now. The building is yours at once."));
            row.Add(Ui.Btn("Cancel", () => { _cityConfirm = false; _cityBuy = false; }, "", "close"));
            card.Add(row);
            ReasonLine(c, card, () => sim.BuyLotReason(p.Id));
            return card;
        }

        private static VisualElement TrafficChart(PlaceDef p)
        {
            VisualElement chart = Ui.Row();
            chart.style.height = 56;
            chart.style.flexShrink = 0;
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
                bar.style.height = Mathf.Max(2f, (float)(v[h] / max * 52.0));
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
            card.Add(Ui.BoldText((buy ? "Buy the building in " : "Sign the lease for ") + p.TheName, "t-wrap"));
            if (buy) card.Add(Ui.Text("You pay " + price + " today and move in tomorrow morning. No rent and no deposit: just " + Simulation.Dollars(Balance.Lot.Upkeep) + " upkeep every midnight. It starts the size of a rented restaurant; grow it in the Shop, Build tab.", "t-wrap"));
            else card.Add(Ui.Text("You pay " + Simulation.Dollars(Balance.City.SignCost) + " today and move in tomorrow morning. The first 7 nights have no rent. Then " + Simulation.Dollars(sim.RentNow(p.RentPerNight)) + " each night. " + Simulation.Dollars(p.DepositAmount) + " comes back when you leave, and you can leave after night 7 at midnight.", "t-wrap"));
            card.Add(Ui.BoldText("What about your stand?", "t-wrap"));
            card.Add(Ui.Segmented(c, new[] { "Close it", "Let staff run it" }, i => (i == 1) == _cityKeep, i => { _cityKeep = i == 1; if (!_cityKeep) _cityRentStaff.Clear(); }));
            if (_cityKeep)
            {
                card.Add(Ui.Text("Pick one or two people. They work at the stand all day: they cannot work at a restaurant, and they are paid 8 hours. The stand earns " + Ui.Pct(Balance.City.StandOnePerson) + " (one person) or " + Ui.Pct(Balance.City.StandTwoPeople) + " (two) of a usual day.", "t-small", "t-soft", "t-wrap"));
                card.Add(StaffPicker(c, _cityRentStaff));
            }
            else card.Add(Ui.Text("A closed stand earns nothing, and your hot dog stand stays as it is.", "t-small", "t-soft", "t-wrap"));
            VisualElement row = Ui.Row("wrap");
            row.style.marginTop = 6;
            Button sign = ReasonBtn(c, (buy ? "Buy for " : "Sign for ") + price, () =>
            {
                List<string> staff = _cityRentStaff.Count > 0 ? new List<string>(_cityRentStaff) : null;
                bool ok = buy ? sim.BuyLot(p.Id, _cityKeep, staff) : sim.RentRestaurant(p.Id, _cityKeep, staff);
                if (ok) { _cityConfirm = false; _cityBuy = false; _cityRentStaff.Clear(); }
            }, reason, "primary", "Pays now. You move in tomorrow.");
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
                col.Add(Ui.Switch(c, e.Name + " (" + e.Role + ")", () => picked.Contains(id), () => { if (!picked.Remove(id)) picked.Add(id); }));
            }
            if (!any) col.Add(Ui.Text("You have nobody on the team yet. Hire someone first, or close the stand.", "t-small", "t-bad", "t-wrap"));
            return col;
        }

        // ------------------------------------------------------------------ Listings

        private static void BuildCityListings(UiCtx c, VisualElement root)
        {
            DataTable<PlaceDef> t = new DataTable<PlaceDef>("city.listings") { Empty = "No listings.", DetailFirst = true };
            t.Filter("All", p => true);
            t.Filter("Day crowd", p => p.Lunch >= 1.0 && p.Late < 1.0);
            t.Filter("Night crowd", p => p.Late >= 1.2 || p.AfterBars >= 1.0);
            t.Filter("Cheap rent", p => p.RentPerNight <= 70);
            t.Filter("Families", p => p.Weekend >= 1.3);
            t.Filter("Commuters", p => p.Commute >= 1.0);
            if (c.Sim.CitiesOpen > 0)   // step 9.2
            {
                t.SubFilter("Every city", p => true);
                t.SubFilter("Home", p => p.City == Balance.World.Home);
                foreach (CityDef d in World.Cities) if (c.Sim.CityOpen(d.Id)) { string id = d.Id; t.SubFilter(d.Name, p => p.City == id); }
            }
            t.Detail(p => p.Id, (cx, p, card) => BuildPlaceCard(cx, card, p.Id));
            t.RowClick = p => PickPlace(p.Id);
            t.Col(new Column<PlaceDef>("Neighbourhood")
            {
                SortKey = p => p.Name,
                Cell = (cx, p) => TownNameCell(PlacePic(p.Id), p.Name, (cx.Sim.City.Here == p.Id ? "You are here. " : cx.Sim.City.Rented == p.Id || cx.Sim.ParkedSite(p.Id) != null ? "Yours. " : "") + p.Crowd)
            });
            t.Col(new Column<PlaceDef>("Rent a night", 104) { Right = true, DescFirst = true, SortKey = p => c.Sim.OwnsPlace(p.Id) ? 0.0 : c.Sim.RentNow(p.RentPerNight), Text = p => c.Sim.OwnsPlace(p.Id) ? "Owned" : Simulation.Dollars(c.Sim.RentNow(p.RentPerNight)), Tip = "Taken at midnight from the 8th night. None where you own the building." });
            t.Col(new Column<PlaceDef>("Walkers", 74) { Right = true, DescFirst = true, SortKey = p => p.Traffic, Text = p => TownTimes(p.Traffic), Tip = "People walking by, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Through the day", 130) { Cell = (cx, p) => DayStrip(p), Tip = "Morning, lunch, evening and late crowds, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Weekend", 76) { Right = true, DescFirst = true, SortKey = p => p.Weekend, Text = p => TownTimes(p.Weekend), Tip = "Walkers on days 6 and 7 of each week." });
            t.Col(new Column<PlaceDef>("Price sense", 90) { Right = true, DescFirst = true, SortKey = p => p.PriceSense, Text = p => p.PriceSense > 1.05 ? "Careful" : p.PriceSense < 0.95 ? "Relaxed" : "Normal", Tip = "How much guests mind a high price here." });
            root.Add(t.Build(c, () =>
            {
                List<PlaceDef> now = new List<PlaceDef>();
                foreach (PlaceDef p in Catalog.Neighbourhoods) if (c.Sim.CityOpen(p.City)) now.Add(c.Sim.PlaceNow(p.Id));   // step 9.2: no street you cannot reach yet
                return now;
            }));
        }

        /// <summary>A table's name cell: picture, bold name, grey second line.</summary>
        private static VisualElement TownNameCell(VisualElement picture, string name, string sub)
        {
            VisualElement cell = Ui.Row("tbl-name");
            cell.Add(picture);
            VisualElement col = Ui.Col();
            col.Add(Ui.BoldText(name));
            if (!string.IsNullOrEmpty(sub)) col.Add(Ui.Text(sub, "tbl-sub"));
            cell.Add(col);
            return cell;
        }

        private static VisualElement DayStrip(PlaceDef p)
        {
            double[] v = { p.Commute, p.Lunch, p.Evening, p.Late };
            string[] names = { "am", "noon", "eve", "late" };
            VisualElement strip = Ui.Row("city-strip");
            for (int i = 0; i < v.Length; i++)
            {
                VisualElement col = Ui.Col("city-strip-col");
                VisualElement bar = Ui.El("city-strip-bar");
                bar.style.height = Mathf.Max(2f, (float)(v[i] / 2.4 * 24.0));
                col.Add(bar);
                col.Add(Ui.Text(names[i], "city-strip-name"));
                strip.Add(col);
            }
            Tooltip.Add(strip, "Morning " + TownTimes(p.Commute) + ", lunch " + TownTimes(p.Lunch) + ", evening " + TownTimes(p.Evening) + ", late " + TownTimes(p.Late));
            return strip;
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
            DataTable<StreetChange> t = new DataTable<StreetChange>("city.changes") { Empty = "Nothing is changing right now. From Chapter 5, one or two streets change each season, and the paper says so a week ahead.", EmptyButton = "Open the map", EmptyClick = () => c.Root.Windows.Open(City, "map") };
            t.Filter("All", ch => true);
            t.Filter("Now", ch => ch.Running(sim.Day));
            t.Filter("Coming", ch => ch.From > sim.Day);
            t.Filter("Your streets", ch => sim.City.Rented == ch.Street || sim.ParkedSite(ch.Street) != null);
            t.Detail(ch => ch.Street + ch.From, (cx, ch, card) => BuildPlaceCard(cx, card, ch.Street));
            t.RowClick = ch => PickPlace(ch.Street);
            t.Col(new Column<StreetChange>("Street") { Grow = 1.3f, SortKey = ch => Catalog.Place(ch.Street).Name, Cell = (cx, ch) => TownNameCell(PlacePic(ch.Street), Catalog.Place(ch.Street).Name, null) });
            t.Col(new Column<StreetChange>("What") { Grow = 1f, SortKey = ch => ch.Def.Name, Text = ch => ch.Def.Name, Sub = ch => ch.Def.Good ? "Good news" : "Bad news" });
            t.Col(new Column<StreetChange>("Effect") { Grow = 1.4f, Text = ch => ch.Def.Effect });
            t.Col(new Column<StreetChange>("Rent a night", 124) { Right = true, DescFirst = true, SortKey = ch => sim.RentNow(Simulation.ChangedRent(Catalog.Place(ch.Street), ch.Def)), Text = ch => Simulation.Dollars(sim.RentNow(Simulation.ChangedRent(Catalog.Place(ch.Street), ch.Def))), Sub = ch => sim.OwnsPlace(ch.Street) ? "you own: no rent" : "usually " + Simulation.Dollars(sim.RentNow(Catalog.Place(ch.Street).RentPerNight)) });
            t.Col(new Column<StreetChange>("When", 100) { SortKey = ch => ch.From, Text = ch => ch.Running(sim.Day) ? "Now" : "Day " + ch.From, Sub = ch => "until day " + ch.Until });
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
