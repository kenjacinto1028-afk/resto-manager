using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 9.2: the world map (Town > City > World), the card of a city, and which city the City map shows.
    // Only reads Simulation and calls OpenCity; every rule and every refusal text lives in Core.
    public static partial class GameWindows
    {
        private static string _cityMap = "";       // the city whose streets the Map tab shows ("" = the one you are in)
        private static string _worldPick = "";     // the city whose card is open on the world map ("" = the one you are in)
        private static int _worldTab;              // that card's tab

        private const double HomeX = 0.47, HomeY = 0.56;

        private static string CityShown(Simulation sim) { return _cityMap.Length > 0 ? _cityMap : sim.CityHere; }
        private static string WorldPick(Simulation sim) { return _worldPick.Length > 0 ? _worldPick : sim.CityHere; }

        private static void SigWorld(StringBuilder sb)
        {
            Simulation sim = Sim;
            sb.Append('|').Append(_cityMap).Append(_worldPick).Append(_worldTab).Append(sim.CityHere).Append(sim.CitiesOpen).Append(sim.CityTickets).Append(sim.State.World.Finished);
            CityProgress p = sim.CityProgress(WorldPick(sim));
            sb.Append(p.Served).Append(p.Local);
        }

        // ------------------------------------------------------------------ the world map

        private static void BuildWorldMap(UiCtx c, VisualElement root)
        {
            Simulation sim = c.Sim;
            VisualElement map = Ui.El("world-map");
            Texture2D t = Ui.PictureTexture("UI/Pics/world_map");
            if (t != null) map.style.backgroundImage = new StyleBackground(t);
            map.Add(WorldPin(c, Balance.World.Home, HomeX, HomeY));
            foreach (CityDef d in World.Cities) map.Add(WorldPin(c, d.Id, d.X, d.Y));
            root.Add(map);

            root.Add(Ui.Note(sim.State.UnlockChapters < Balance.World.UnlockChapters
                ? "Five cities wait for you once Chapter " + Balance.World.UnlockChapters + " is done. Port Sol comes first."
                : sim.State.World.Open.Count == 0 ? "Port Sol comes first. Finishing a city's goals gives you a ticket to the next one."
                : sim.CitiesOpen >= World.Cities.Length ? "The whole world is open."
                : sim.CityTickets > 0 ? "You have " + sim.CityTickets + (sim.CityTickets == 1 ? " city ticket" : " city tickets") + ". The next city costs " + Simulation.Dollars(sim.CityPrice) + "."
                : "No ticket yet. Finish a city's goals or sign a franchise to get one."));

            WindowManager wm = c.Root.Windows;
            string open = wm.PendingDetailKey;
            if (open != null ? open.StartsWith("world/") : wm.FreshBuild && !wm.DetailOpen) ShowCity(c, WorldPick(sim));
        }

        private static VisualElement WorldPin(UiCtx c, string id, double x, double y)
        {
            Simulation sim = c.Sim;
            CityDef d = World.City(id);
            bool open = sim.CityOpen(id);
            VisualElement pin = Ui.El("world-pin");
            pin.style.left = Length.Percent((float)(x * 100.0));
            pin.style.top = Length.Percent((float)(y * 100.0));
            if (!open) pin.AddToClassList("shut");
            c.Class(pin, "on", () => WorldPick(c.Sim) == id);
            VisualElement head = Ui.Row("world-pin-head");
            head.Add(Ui.Icon(sim.CityHere == id ? "check" : open ? "building" : "lock", "world-pin-icon"));
            head.Add(Ui.BoldText(World.Name(id), "world-pin-name"));
            pin.Add(head);
            pin.Add(Ui.Text(PinLine(sim, id), "world-pin-sub"));
            string today = sim.CityDayText(id);
            if (open && today.Length > 0) pin.Add(Ui.Text(today, "world-pin-sub", "t-warn"));
            pin.RegisterCallback<ClickEvent>(ev => { Ui.Click(); _worldPick = id; _worldTab = 0; ShowCity(c, id); UiRoot.MarkDirty(); });
            Tooltip.Add(pin, (d == null ? "Where you started" : d.Feel) + ". Click to see the city.");
            return pin;
        }

        private static string PinLine(Simulation sim, string id)
        {
            if (!sim.CityOpen(id)) return sim.State.UnlockChapters < Balance.World.UnlockChapters ? "After Chapter " + Balance.World.UnlockChapters : Simulation.Dollars(sim.CityPrice);
            int n = sim.PlacesIn(id).Count;
            string places = n == 0 ? "No place yet" : n + (n == 1 ? " place" : " places");
            return sim.CityHere == id ? "You are here" : places;
        }

        private static void ShowCity(UiCtx c, string id)
        {
            c.Root.Windows.ShowDetail("world/" + id, (dc, root) => BuildCityCard(dc, root, id));
        }

        // ------------------------------------------------------------------ the card of a city

        private static void BuildCityCard(UiCtx c, VisualElement root, string id)
        {
            Simulation sim = c.Sim;
            CityDef d = World.City(id);
            TownCardTop(root, CityPic(id), World.Name(id), d == null ? "Where it all began." : d.Feel + ".");
            string today = sim.CityDayText(id);
            VisualElement chips = Ui.Row("wrap");
            if (sim.CityHere == id) chips.Add(Ui.Chip("You are here", "check", "good"));
            if (today.Length > 0) chips.Add(Ui.Chip(today, "sun", "warm"));
            if (d != null && sim.CityProgress(id).Done) chips.Add(Ui.Chip("Goals done", "trophy", "good"));
            root.Add(chips);

            if (sim.CityOpen(id))
            {
                Button go = Ui.Btn("See its streets", () => OpenCityMap(c, id), "primary");
                Tooltip.Add(go, "Opens the map of " + World.Name(id) + ".");
                root.Add(go);
            }
            else
            {
                Button buy = ConfirmBtn(c, "Open for " + Simulation.Dollars(sim.CityPrice), "Sure? Pays " + Simulation.Dollars(sim.CityPrice), "primary", () => { c.Sim.OpenCity(id); }, null,
                    "Paid once. You can then rent two streets there, order from its supplier and cook its dishes.");
                root.Add(Ui.Why(c, buy, () => c.Sim.OpenCityReason(id)));
            }

            List<string> tabs = new List<string> { "About", "Streets", "People" };
            if (d != null) tabs.Add("Goals");
            if (_worldTab >= tabs.Count) _worldTab = 0;
            VisualElement seg = Ui.Segmented(c, tabs.ToArray(), i => _worldTab == i, i => _worldTab = i, true);
            seg.AddToClassList("world-tabs");
            root.Add(seg);
            if (_worldTab == 1) CityStreets(c, root, id);
            else if (_worldTab == 2) CityPeople(c, root, id);
            else if (_worldTab == 3) CityGoals(c, root, id);
            else CityOverview(c, root, d);
        }

        internal static VisualElement CityPic(string id)
        {
            string colour = id == World.PortSol ? "gold" : id == World.Kirabashi ? "purple" : id == World.Alpenhof ? "blue" : id == World.Bellacosta ? "orange" : id == World.Rivermouth ? "mint" : "green";
            return Ui.Pic("city_" + id, colour, "building");
        }

        private static void CityOverview(UiCtx c, VisualElement root, CityDef d)
        {
            if (d == null)
            {
                Ui.KeyValue(root, "Streets", World.Streets(Balance.World.Home).Count.ToString(), "The corner street and every neighbourhood of your home town.");
                Ui.KeyValue(root, "Your places", c.Sim.PlacesIn(Balance.World.Home).Count.ToString());
                root.Add(Ui.Text("Moving inside one town is free. A trip to another city costs " + Simulation.Dollars(Balance.World.YourTrip) + ", and " + Simulation.Dollars(Balance.World.StaffTrip) + " for each person who comes along.", "t-small", "t-soft", "t-wrap"));
                return;
            }
            root.Add(Ui.SectionTitle(d.Rule));
            root.Add(Ui.Text(d.RuleText, "t-wrap"));
            root.Add(Ui.Tip(d.Tip));
            root.Add(Ui.SectionTitle("Through the year"));
            VisualElement year = Ui.Row("city-strip", "world-year");
            for (int i = 0; i < 4; i++)
            {
                VisualElement col = Ui.Col("city-strip-col", "world-year-col");
                VisualElement bar = Ui.El("city-strip-bar", "world-year-bar");
                bar.style.height = Mathf.Max(2f, (float)(d.SeasonTraffic[i] / 1.9 * 40.0));
                if ((int)c.Sim.Season == i) bar.AddToClassList("now");
                col.Add(Ui.BoldText(TownTimes(d.SeasonTraffic[i]), "city-strip-name"));
                col.Add(bar);
                col.Add(Ui.Text(Calendar.Name((Season)i), "city-strip-name"));
                year.Add(col);
            }
            Tooltip.Add(year, "Walkers in each season, compared with a normal day.");
            root.Add(year);
            root.Add(Ui.Text(d.Weather, "t-small", "t-soft", "t-wrap"));
            root.Add(Ui.SectionTitle(d.Festival));
            root.Add(Ui.Text(d.FestivalText, "t-wrap"));
            root.Add(Ui.Text("Day " + d.FestivalFrom + (d.FestivalDays > 1 ? " to " + (d.FestivalFrom + d.FestivalDays - 1) : "") + " of the year, " + TownTimes(d.FestivalFactor) + " the walkers.", "t-small", "t-soft", "t-wrap"));
            root.Add(Ui.SectionTitle("What they eat here"));
            VisualElement dishes = Ui.Row("wrap");
            foreach (MenuItemDef m in Catalog.Items)
            {
                if (m.City != d.Id) continue;
                VisualElement dish = Ui.Col("world-dish");
                dish.Add(Ui.DishPic(m.Id));
                dish.Add(Ui.Text(m.Name, "t-small", "t-wrap"));
                Tooltip.Add(dish, m.Name + ", usually " + Simulation.Dollars(m.DefaultPrice) + ". You can cook it once " + d.Name + " is open.");
                dishes.Add(dish);
            }
            root.Add(dishes);
            SupplierDef sup = Catalog.Supplier(d.Supplier);
            Ui.KeyValue(root, "Supplier", sup.Name, sup.Blurb);
        }

        private static void CityStreets(UiCtx c, VisualElement root, string id)
        {
            Simulation sim = c.Sim;
            foreach (PlaceDef raw in World.Streets(id))
            {
                if (raw.IsCorner) continue;
                PlaceDef p = sim.PlaceNow(raw.Id);
                VisualElement card = Ui.Card("card-sunken");
                VisualElement head = Ui.Row();
                head.Add(PlacePic(p.Id));
                VisualElement col = Ui.Col("grow");
                col.style.marginLeft = 8;
                col.Add(Ui.BoldText(p.Name, "t-wrap"));
                col.Add(Ui.Text(p.Crowd, "t-small", "t-soft", "t-wrap"));
                col.Add(Ui.Text(Simulation.Dollars(sim.RentNow(p.RentPerNight)) + " a night \u00B7 " + TownTimes(p.Traffic) + " walkers", "t-small"));
                head.Add(col);
                card.Add(head);
                List<VisualElement> chips = PlaceChips(sim, p);
                if (chips.Count > 0) card.Add(TownChips(chips.ToArray()));
                string street = p.Id;
                if (sim.CityOpen(id))
                {
                    card.AddToClassList("city-pick");
                    card.RegisterCallback<ClickEvent>(ev => { Ui.Click(); PickPlace(street); OpenCityMap(c, id, street); });
                    Tooltip.Add(card, "Click to see it on the map.");
                }
                root.Add(card);
            }
        }

        private static void CityPeople(UiCtx c, VisualElement root, string id)
        {
            Simulation sim = c.Sim;
            foreach (PlaceDef p in World.Streets(id))
            {
                root.Add(Ui.SectionTitle(p.Name));
                foreach (RivalDef r in Catalog.StreetRivals)
                    foreach (RivalSpot s in r.Spots)
                        if (s.Street == p.Id) { root.Add(PersonLine(Ui.Pic("rival_" + r.Id, "red", "shop"), r.Shop, r.Style)); break; }
                foreach (Regular r in sim.State.Regulars.All)
                    if (StreetOf(r.Def) == p.Id) root.Add(PersonLine(PersonTile(r.Def, r.Met), r.Met ? r.Name : "???", r.Met ? r.Def.Blurb : "Comes about " + GameClock.Format(r.Def.ArriveMinute)));
            }
            foreach (CriticDef k in Catalog.Critics)
                if (k.City == id)
                {
                    root.Add(Ui.SectionTitle("The critic"));
                    root.Add(PersonLine(CriticPic(), k.Name, "Writes for " + k.Outlet));
                }
        }

        private static VisualElement PersonLine(VisualElement pic, string name, string sub)
        {
            VisualElement row = TownNameCell(pic, name, null);
            row.AddToClassList("world-person");
            row[1].Add(Ui.Text(sub, "t-small", "t-soft", "t-wrap"));
            return row;
        }

        private static void CityGoals(UiCtx c, VisualElement root, string id)
        {
            CityProgress p = c.Sim.CityProgress(id);
            root.Add(Ui.Text(p.Done ? "You have finished this city. Its ticket is yours." : "Reach all three while you work here yourself. You get " + Simulation.Dollars(Balance.World.GoalCash) + " and a ticket to the next city.", "t-wrap"));
            GoalLine(root, "Guests served", p.Served + " of " + Balance.World.GoalServed, (float)p.Served / Balance.World.GoalServed, p.Done || p.ServedDone);
            string days = p.Ratings.Count < Balance.World.GoalDays ? "day " + p.Ratings.Count + " of " + Balance.World.GoalDays : "last " + Balance.World.GoalDays + " days";
            GoalLine(root, "Average of " + Balance.World.GoalRating.ToString("0.0") + " stars", (p.Ratings.Count == 0 ? "-" : p.Average.ToString("0.0")) + " (" + days + ")",
                (float)(p.Ratings.Count / (double)Balance.World.GoalDays * System.Math.Min(1.0, p.Average / Balance.World.GoalRating)), p.Done || p.RatingDone);
            GoalLine(root, "Local dishes sold", p.Local + " of " + Balance.World.GoalLocal, (float)p.Local / Balance.World.GoalLocal, p.Done || p.LocalDone);
        }

        private static void GoalLine(VisualElement root, string name, string value, float share, bool done)
        {
            VisualElement row = Ui.Row();
            row.style.marginTop = 10;
            row.Add(Ui.BoldText(name, "grow"));
            if (done) row.Add(Ui.Chip("Done", "check", "good"));
            root.Add(row);
            if (!done) root.Add(Ui.Text(value, "t-small", "t-soft", "t-wrap"));
            root.Add(Ui.Bar(Mathf.Clamp01(done ? 1f : share), done ? "good" : "warm"));
        }

        // ------------------------------------------------------------------ the City map: which city, and the path above it

        private static void OpenCityMap(UiCtx c, string id, string street = null)
        {
            _cityMap = id;
            _frPick = "";
            PlaceDef p = Catalog.Place(street ?? _cityPick);
            if (p == null || p.City != id) p = World.Streets(id).Find(x => !x.IsCorner);
            PickPlace(p.Id);
            c.Root.Windows.Open(City, "map");
        }

        /// <summary>"World > Port Sol > The Boardwalk", with the open cities as buttons.</summary>
        private static void BuildCityPath(UiCtx c, VisualElement root, string shown)
        {
            Simulation sim = c.Sim;
            if (sim.State.UnlockChapters < Balance.World.UnlockChapters && sim.CitiesOpen == 0) return;
            VisualElement row = Ui.Row("wrap", "world-path");
            Button world = Ui.Btn("World", () => { _worldPick = shown; c.Root.Windows.Open(City, "world"); }, "", "arrowleft");
            world.AddToClassList("btn-small");
            Tooltip.Add(world, "Back to the world map.");
            row.Add(world);
            List<string> ids = new List<string> { Balance.World.Home };
            foreach (CityDef d in World.Cities) if (sim.CityOpen(d.Id)) ids.Add(d.Id);
            string[] names = new string[ids.Count];
            for (int i = 0; i < names.Length; i++) names[i] = World.Name(ids[i]);
            row.Add(Ui.Segmented(c, names, i => CityShown(c.Sim) == ids[i], i => OpenCityMap(c, ids[i]), true));
            root.Add(row);
            CityDef city = World.City(shown);
            if (city == null) return;
            VisualElement card = Ui.Card("card-tip");
            card.Add(Ui.BoldText(city.Rule));
            card.Add(Ui.Text(city.RuleText, "t-small", "t-wrap"));
            string today = sim.CityDayText(shown);
            if (today.Length > 0) card.Add(TownChips(Ui.Chip(today, "sun", "warm")));
            root.Add(card);
        }

        // ------------------------------------------------------------------ trips

        /// <summary>What a trip costs, written before you confirm; nothing inside one city.</summary>
        private static void TripLine(UiCtx c, VisualElement card, string place, System.Func<IList<string>> coming)
        {
            if (c.Sim.TripCost(place) <= 0) return;
            Label l = Ui.BoldText("", "t-wrap");
            c.Text(l, () => "The trip to " + World.Name(World.CityOf(place)) + " costs " + Simulation.Dollars(c.Sim.TripCost(place, coming())) + ": " + Simulation.Dollars(Balance.World.YourTrip) + " for you and "
                + Simulation.Dollars(Balance.World.StaffTrip) + " for each person who comes along.");
            card.Add(l);
        }

        // ------------------------------------------------------------------ the end-of-day report: other places by city

        private static readonly HashSet<string> _reportCity = new HashSet<string>();   // opened by hand

        private static void ReportByCity(UiCtx c, VisualElement card, DayReport r)
        {
            List<string> cities = new List<string>();
            foreach (SiteRow s in r.Sites) { string id = World.CityOf(s.Place); if (!cities.Contains(id)) cities.Add(id); }
            bool folded = r.Sites.Count > 3;
            foreach (string id in cities)
            {
                List<SiteRow> rows = r.Sites.FindAll(s => World.CityOf(s.Place) == id);
                double net = 0;
                foreach (SiteRow s in rows) net += s.Net;
                VisualElement lines = Ui.Col();
                foreach (SiteRow s in rows) lines.Add(Ui.Text(s.Line, "t-wrap"));
                VisualElement head = Ui.Row();
                head.Add(Ui.BoldText(World.Name(id) + ", " + rows.Count + (rows.Count == 1 ? " place" : " places"), "grow"));
                head.Add(Ui.BoldText(Ui.Signed(net), net < 0 ? "t-bad" : "t-good"));
                card.Add(head);
                if (folded)
                {
                    Button b = null;
                    Ui.Show(lines, _reportCity.Contains(id));
                    b = Ui.Btn(_reportCity.Contains(id) ? "Hide" : "Show", () =>
                    {
                        if (!_reportCity.Remove(id)) _reportCity.Add(id);
                        Ui.Show(lines, _reportCity.Contains(id));
                        Ui.SetBtnText(b, _reportCity.Contains(id) ? "Hide" : "Show");
                    });
                    b.AddToClassList("btn-small");
                    head.Add(b);
                }
                card.Add(lines);
            }
        }
    }
}
