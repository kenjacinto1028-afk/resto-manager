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
        private static readonly List<string> _cityRentStaff = new List<string>();
        private static bool _cityWeekend;                  // traffic chart: weekday or weekend
        private static readonly List<string> _cityStandPick = new List<string>();   // "Your places": staff picked to run the stand

        private static void RegisterCity(WindowManager wm)
        {
            WindowDef w = new WindowDef { Id = City, Title = "City", Icon = "truck", Wide = true, Help = "City: the neighbourhoods you can rent a restaurant in. Rent is $0 for the first 7 nights, then every night. Press C to open this." };
            w.Subtitle = () => Sim.AtRestaurant ? "You work in " + Sim.HerePlace.TheName : (Sim.City.HasLease ? Sim.MovingText : "You work at your stand on the corner street");
            w.Tab("map", "Map", BuildCityMap, SigCity);
            w.Tab("listings", "Listings", BuildCityListings, SigCity);
            w.Tab("changes", "Changes", BuildCityChanges, SigCity);
            w.Tab("mine", "Your places", BuildCityMine, SigCity);
            wm.Register(w);
        }

        private static string SigCity()
        {
            Simulation sim = Sim;
            CityState c = sim.City;
            StringBuilder sb = new StringBuilder();
            sb.Append(sim.Day).Append(sim.StreetChanges.All.Count);
            sb.Append(_cityStandPickOpen ? 'o' : '-').Append(_cityPick).Append(_cityConfirm ? 'c' : '-').Append(_cityKeep ? 'k' : '-').Append(_cityWeekend ? 'w' : '-').Append(sim.Phase).Append('|');
            sb.Append(c.Here).Append(c.Rented).Append(c.MovesInDay).Append(c.NightsRented).Append(c.StandMode).Append('|');
            for (int i = 0; i < _cityRentStaff.Count; i++) sb.Append(_cityRentStaff[i]).Append(',');
            sb.Append('|');
            for (int i = 0; i < _cityStandPick.Count; i++) sb.Append(_cityStandPick[i]).Append(',');
            sb.Append('|').Append(sim.State.ChaptersCompleted).Append(sim.TeamCount).Append(Mathf.FloorToInt((float)sim.Cash / 100f));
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
            card.Add(Ui.BoldText(p.Name));
            card.Add(Ui.Text(p.Crowd, "t-small", "t-soft", "t-wrap"));
            if (p.Fans.Length > 0) card.Add(Ui.Text(FansText(p), "t-small", "t-wrap"));   // step 3.7
            card.Add(Ui.Text(Simulation.Dollars(p.RentPerNight) + " a night", "t-small"));
            VisualElement chips = Ui.Row();
            if (c.Sim.City.Here == id) chips.Add(Ui.Chip("You are here", "check", "good"));
            else if (c.Sim.City.Rented == id) chips.Add(Ui.Chip("Rented", "check", "warm"));
            if (c.Sim.State.ChaptersCompleted < p.UnlockChapters) chips.Add(Ui.Chip("Opens with Chapter " + (p.UnlockChapters + 1), "clock", ""));
            card.Add(chips);
            string change = c.Sim.StreetChangeText(id);
            if (change.Length > 0) card.Add(Ui.Text(change, "t-small", ChangeClass(c.Sim, id), "t-wrap"));
            c.Class(card, "card-tip", () => _cityPick == id);
            card.RegisterCallback<ClickEvent>(ev => { Ui.Click(); _cityPick = id; _cityConfirm = false; UiRoot.MarkDirty(); });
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
            foreach (StreetChange ch in sim.StreetChanges.All)
                if (ch.Street == p.Id)
                    card.Add(Ui.Text(ch.Def.Name + " (day " + ch.From + " to " + ch.Until + "): " + ch.Def.Effect + ". Rent " + Simulation.Dollars(Simulation.ChangedRent(Catalog.Place(p.Id), ch.Def)) + " a night while it lasts.", ch.Def.Good ? "t-good" : "t-bad", "t-wrap"));
            Ui.KeyValue(card, "Rent", Simulation.RentSplitText(p), "Rent is not taken for your first 7 nights. From the 8th night it is taken at midnight.");
            Ui.KeyValue(card, "Deposit", Simulation.Dollars(p.DepositAmount) + " of the " + Simulation.Dollars(Balance.City.SignCost) + " comes back", "You pay " + Simulation.Dollars(Balance.City.SignCost) + " to sign. The deposit comes back when you end the lease.");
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

            if (!_cityConfirm || sim.City.HasLease)
            {
                string why = sim.CityRentReason(p.Id);
                Button rent = ReasonBtn(c, "Rent this restaurant", () => { _cityConfirm = true; _cityKeep = false; _cityRentStaff.Clear(); }, () => sim.CityRentReason(p.Id), "primary", "Opens the rent card. Nothing is paid yet.");
                rent.style.marginTop = 8;
                card.Add(rent);
                if (why != null) card.Add(Ui.Text(why, "t-small", "t-bad", "t-wrap"));
            }
            else card.Add(RentCard(c, p));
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
            card.Add(Ui.BoldText("Sign the lease for " + p.TheName));
            card.Add(Ui.Text("You pay " + Simulation.Dollars(Balance.City.SignCost) + " today and move in tomorrow morning. The first 7 nights have no rent. Then " + Simulation.Dollars(p.RentPerNight) + " each night. " + Simulation.Dollars(p.DepositAmount) + " comes back when you leave, and you can leave after night 7 at midnight.", "t-wrap"));
            card.Add(Ui.BoldText("What about your stand?"));
            card.Add(Ui.Segmented(c, new[] { "Close it", "Let staff run it" }, i => (i == 1) == _cityKeep, i => { _cityKeep = i == 1; if (!_cityKeep) _cityRentStaff.Clear(); }));
            if (_cityKeep)
            {
                card.Add(Ui.Text("Pick one or two people. They work at the stand all day: they cannot work at the restaurant, and they are paid 8 hours. The stand earns " + Ui.Pct(Balance.City.StandOnePerson) + " (one person) or " + Ui.Pct(Balance.City.StandTwoPeople) + " (two) of a usual day.", "t-small", "t-soft", "t-wrap"));
                card.Add(StaffPicker(c, _cityRentStaff));
            }
            else card.Add(Ui.Text("A closed stand earns nothing, and your hot dog stand stays as it is.", "t-small", "t-soft", "t-wrap"));
            VisualElement row = Ui.Row();
            row.style.marginTop = 6;
            Button sign = ReasonBtn(c, "Sign for " + Simulation.Dollars(Balance.City.SignCost), () =>
            {
                if (sim.RentRestaurant(p.Id, _cityKeep, _cityRentStaff.Count > 0 ? new List<string>(_cityRentStaff) : null)) { _cityConfirm = false; _cityRentStaff.Clear(); }
            }, () => sim.CityRentReason(p.Id, _cityKeep, _cityKeep ? _cityRentStaff : null), "warm", "Pays now. You move in tomorrow.");
            row.Add(sign);
            row.Add(Ui.Btn("Cancel", () => { _cityConfirm = false; _cityRentStaff.Clear(); }, "", "close"));
            card.Add(row);
            string reason = sim.CityRentReason(p.Id, _cityKeep, _cityKeep ? _cityRentStaff : null);
            if (reason != null) card.Add(Ui.Text(reason, "t-small", "t-bad", "t-wrap"));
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
                if (e.IsRelative) continue;
                any = true;
                string id = e.Id;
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
            t.Col(new Column<PlaceDef>("Rent", 80) { Right = true, DescFirst = true,SortKey = p => p.RentPerNight, Text = p => Simulation.Dollars(p.RentPerNight) + "/night", Tip = "Taken at midnight from the 8th night." });
            t.Col(new Column<PlaceDef>("Walkers", 70) { Right = true, DescFirst = true, SortKey = p => p.Traffic, Text = p => p.Traffic.ToString("0.0#") + "x", Tip = "People walking by, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Morning", 66) { Right = true, DescFirst = true, SortKey = p => p.Commute, Text = p => p.Commute.ToString("0.0#") + "x", Tip = "The breakfast commute crowd." });
            t.Col(new Column<PlaceDef>("Lunch", 56) { Right = true, DescFirst = true, SortKey = p => p.Lunch, Text = p => p.Lunch.ToString("0.0#") + "x", Tip = "The lunchtime crowd, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Evening", 62) { Right = true, DescFirst = true, SortKey = p => p.Evening, Text = p => p.Evening.ToString("0.0#") + "x", Tip = "The evening crowd, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Late", 52) { Right = true, DescFirst = true, SortKey = p => p.Late, Text = p => p.Late.ToString("0.0#") + "x", Tip = "The late-night crowd, compared with the corner street." });
            t.Col(new Column<PlaceDef>("Weekend", 66) { Right = true, DescFirst = true, SortKey = p => p.Weekend, Text = p => p.Weekend.ToString("0.0#") + "x", Tip = "Walkers on days 6 and 7 of each week." });
            t.Col(new Column<PlaceDef>("Price", 70) { Right = true, DescFirst = true, SortKey = p => p.PriceSense, Text = p => p.PriceSense > 1.05 ? "Sensitive" : p.PriceSense < 0.95 ? "Relaxed" : "Normal", Tip = "How much guests mind a high price here." });
            t.Col(new Column<PlaceDef>("Crowd") { Grow = 1.6f, Text = p => p.Crowd, Tip = "Who walks by, and when." });
            t.Col(new Column<PlaceDef>("", 90)
            {
                Cell = (cx, p) =>
                {
                    Button b = Ui.Btn(cx.Sim.City.Here == p.Id ? "Here" : "See", () => { _cityPick = p.Id; _cityConfirm = false; cx.Root.Windows.Open(City, "map"); }, "", null);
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
            t.Filter("Your street", ch => sim.City.Rented == ch.Street);
            t.Col(new Column<StreetChange>("Street") { Grow = 1.2f, SortKey = ch => Catalog.Place(ch.Street).Name, Text = ch => Catalog.Place(ch.Street).Name });
            t.Col(new Column<StreetChange>("What") { Grow = 1.4f, SortKey = ch => ch.Def.Name, Text = ch => ch.Def.Name, Sub = ch => ch.Def.Good ? "Good news" : "Bad news" });
            t.Col(new Column<StreetChange>("Effect") { Grow = 1.4f, Text = ch => ch.Def.Effect });
            t.Col(new Column<StreetChange>("Rent", 90) { Right = true, DescFirst = true, SortKey = ch => Simulation.ChangedRent(Catalog.Place(ch.Street), ch.Def), Text = ch => Simulation.Dollars(Simulation.ChangedRent(Catalog.Place(ch.Street), ch.Def)) + "/night", Sub = ch => "usually " + Simulation.Dollars(Catalog.Place(ch.Street).RentPerNight) });
            t.Col(new Column<StreetChange>("When", 110) { SortKey = ch => ch.From, Text = ch => ch.Running(sim.Day) ? "Now" : "Day " + ch.From, Sub = ch => "until day " + ch.Until });
            root.Add(t.Build(c, () => sim.StreetChanges.All.ToArray()));
        }

        // ------------------------------------------------------------------ Your places

        private static void BuildCityMine(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            CityState city = sim.City;
            root.Add(Ui.SectionTitle("Your places"));

            VisualElement stand = Ui.Card();
            stand.Add(Ui.BoldText("The stand on the corner street"));
            if (!city.HasLease) stand.Add(Ui.Text("You run it yourself. Rent a restaurant to open a second place.", "t-wrap"));
            else
            {
                stand.Add(Ui.Text(city.AtRestaurant ? "You are at the restaurant now." : "You work here until you move in tomorrow.", "t-wrap"));
                if (city.AtRestaurant) BuildStandControls(c, stand);
                else stand.Add(Ui.Text("You can choose who minds the stand once you have moved in.", "t-small", "t-soft", "t-wrap"));
            }
            root.Add(stand);

            VisualElement resto = Ui.Card();
            resto.style.marginTop = 8;
            if (!city.HasLease)
            {
                resto.Add(Ui.BoldText("No restaurant yet"));
                resto.Add(Ui.Text(sim.CityRentReason("office") == null || sim.State.ChaptersCompleted >= Balance.City.ChaptersNeeded ? "Open the Map tab and pick a neighbourhood." : "Finish Chapter 3 first. Then you can rent a restaurant.", "t-wrap"));
                resto.Add(Ui.Btn("Open the map", () => c.Root.Windows.Open(City, "map"), "primary"));
            }
            else
            {
                PlaceDef p = sim.PlaceNow(city.Rented);
                resto.Add(Ui.BoldText("Restaurant: " + p.Name));
                Ui.KeyValue(resto, "Status", city.AtRestaurant ? "You work here" : "Moving in tomorrow");
                Label nights = Ui.KeyValue(resto, "Nights here", city.NightsRented.ToString());
                c.Text(nights, () => city.NightsRented.ToString());
                Ui.KeyValue(resto, "Rent", Simulation.RentSplitText(p));
                Ui.KeyValue(resto, "Deposit", Simulation.Dollars(city.Deposit) + " (comes back)");
                Label tonight = Ui.KeyValue(resto, "Rent tonight", Ui.Money(sim.RentTonight));
                c.Text(tonight, () => Ui.Money(c.Sim.RentTonight));
                resto.Add(Ui.Text(sim.RentRuleText(p), "t-small", "t-soft", "t-wrap"));
                Button end = ConfirmBtn(c, "End the lease", "Sure? Sells the furniture", "danger", () => { c.Sim.EndLease(); }, null, "Ends the lease at midnight. The deposit comes back and the restaurant's furniture sells for half. You move back to the stand next morning.");
                c.Enabled(end, () => c.Sim.EndLeaseReason() == null);
                resto.Add(end);
                Label why = Ui.Text("", "t-small", "t-soft", "t-wrap");
                c.Text(why, () => c.Sim.EndLeaseReason() ?? "");
                c.Visible(why, () => c.Sim.EndLeaseReason() != null);
                resto.Add(why);
            }
            root.Add(resto);
        }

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
