using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for steps 9.2 to 9.4 (cities). See docs/specs/9.2-9.5-cities.md sections 6 and 11.</summary>
    internal static partial class Program
    {
        private static readonly string[] CityIds = World.Cities.Select(c => c.Id).ToArray();

        /// <summary>Two restaurants at home (Park side with a manager and three cooks, you in the office), Chapter 7 done, rich, at midnight.</summary>
        private static Simulation WoSim(uint seed, params string[] open)
        {
            Simulation s = SiTwo(seed);
            s.State.ChaptersCompleted = 7;
            s.State.Wallet.Cash = 500000;
            s.State.World.Open.AddRange(open);
            CNextDay(s);
            SiHistory(s);
            SiMidnight(s);
            return s;
        }

        /// <summary>You moved into a new restaurant on this street, on the first morning there.</summary>
        private static Simulation WoIn(uint seed, string street, params string[] coming)
        {
            Simulation s = WoSim(seed, Catalog.Place(street).City);
            if (!s.RentRestaurant(street, false, null, coming)) throw new Exception(street + ": " + s.CityRentReason(street));
            CNextDay(s);
            return s;
        }

        private static void WoOn(Simulation s, int day, double hour = 12)
        {
            SiQuiet(s, day);
            s.State.Clock.Minute = hour * 60;
        }

        private static int WoDay(int dayOfYear, int year = 1) { return dayOfYear + year * 56; }

        private static void CheckWorldOpen()
        {
            Check("9.2: five cities, each with two streets, two rivals, a critic, six regulars, a supplier and four dishes", World.Cities.Length == 5 && CityIds.All(c =>
                World.Streets(c).Count == 2 && World.Streets(c).All(p => Catalog.StreetRivals.Count(r => r.SpotOn(p.Id) != null) == 1 && RegularCatalog.All.Count(r => r.Street == p.Id) == 3 && Catalog.StreetCritic(p.Id).City == c)
                && Catalog.Supplier(World.City(c).Supplier).City == c && Catalog.Items.Count(d => d.City == c) == 4), "");
            Simulation s = WoSim(9201);
            s.State.ChaptersCompleted = 6;
            string early = s.OpenCityReason("portsol");
            s.State.ChaptersCompleted = 7;
            Check("9.2: after Chapter 7, Port Sol first, $50,000", early == "Finish Chapter 7 first." && s.OpenCityReason("kirabashi") == "Port Sol comes first." && s.CityPrice == 50000 && s.OpenCityReason("portsol") == null, early);
            Check("9.2: its streets are shut until then", s.CityRentReason("boardwalk") == "Open Port Sol on the world map first." && s.BuyLotReason("oldport") == "Open Port Sol on the world map first." && !s.SupplierUnlocked("sup_portsol"), s.CityRentReason("boardwalk"));
            int max = s.MaxSites;
            double cash = s.Cash;
            s.State.Wallet.Cash = 49999;
            bool poor = !s.OpenCity("portsol");
            s.State.Wallet.Cash = cash;
            bool ok = s.OpenCity("portsol");
            Check("9.2: opening pays once, adds a place and its supplier, and the next one needs a ticket",
                poor && ok && Near(cash - s.Cash, 50000, 1e-6) && s.MaxSites == max + 1 && s.SupplierUnlocked("sup_portsol") && s.CityRentReason("boardwalk") == null && s.CityPrice == 50000 && s.OpenCityReason("alpenhof").StartsWith("You need a city ticket"), s.OpenCityReason("alpenhof"));
            s.State.World.Tickets = 1;
            Check("9.2: a ticket opens the city you choose", s.OpenCity("alpenhof") && s.CityTickets == 0 && s.CityPrice == 55000 && !s.CityOpen("bellacosta"), "");
            Simulation f = WoSim(9202, "portsol");
            f.State.Franchise.Items.AddRange(new[] { "hotdog", "burger", "fries", "soda" });
            f.State.ChaptersCompleted = 8; f.State.Owned.Add(Catalog.UpFryer);
            string spot = FranchiseState.Spots[0].Id, why = f.SignFranchiseReason(spot);
            f.State.Franchise.List.Add(new Franchise { Spot = FranchiseState.Spots[1].Id, OpensDay = 1 });
            Check("9.2: your name arrives before you: 3.6, +0.2 with a franchise, +0.1 per finished city, at most 4.2", Near(f.CityStartRating, 3.8, 1e-9) && Near(WoSim(9203).CityStartRating, 3.6, 1e-9), why ?? "");

            Simulation first = CMidnight(9204, 60000);
            first.State.ChaptersCompleted = 7; first.State.World.Open.Add("portsol");
            Check("9.2: the very first restaurant is at home", first.CityRentReason("boardwalk") == "Rent a restaurant at home first." && first.BuyLotReason("boardwalk") == "Rent a restaurant at home first.", first.CityRentReason("boardwalk"));

            Simulation all = Simulation.NewGame(9205, Modes.Sandbox, new ModeRules { AllCities = true, StartChapter = 8 });
            Check("9.2: the sandbox switch opens them all and is kept", all.CitiesOpen == 5 && SiLoad(SiNow(all)).CitiesOpen == 5 && all.MaxSites == 8 && new ModeRules { AllCities = true }.Differences().Contains("All cities open"), all.MaxSites.ToString());
            ModeRules start = new ModeRules { StartPlace = "boardwalk" };
            start.Fix();
            Check("9.2: a sandbox game starts at home, challenges stay at home", start.StartPlace == "corner" && ChallengeCatalog.All.All(c => World.CityOf(c.Rules("normal").StartPlace) == "home" && !c.Rules("normal").AllCities), start.StartPlace);
        }

        private static void CheckWorldTravel()
        {
            Simulation s = WoSim(9210, "portsol");
            Employee ann = s.State.Staff.Find("m1"), bob = s.State.Staff.Find("b1");
            SiDaytime(s);
            double cash = s.Cash;
            Check("9.2: sending somebody to another city needs a place there", s.MoveReason("b1", "boardwalk") != null, "");
            SiMidnight(s);
            bool rented = s.RentRestaurant("boardwalk", false, null, new string[0]);
            Check("9.2: you go to a new place for $150 on top of the lease", rented && Near(cash - s.Cash, 2150, 1e-6) && s.CityHere == "portsol", F(cash - s.Cash));
            Check("9.2: groceries cost 10% more there, except from its own supplier",
                Near(s.PackPriceNow(Catalog.Product("sup_portsol_port_catch")) / WoPrice(s, "sup_portsol_port_catch"), 1.0, 0.01) && Near(s.PackPriceNow(Catalog.Product("bulk_hotdog") ?? Catalog.Products[0]) / WoPrice(s, (Catalog.Product("bulk_hotdog") ?? Catalog.Products[0]).Id), 1.1, 0.01), "");
            Check("9.2: a new place there starts with your name", Near(s.State.Reputation, 3.6, 1e-9), F(s.State.Reputation));

            cash = s.Cash;
            bool sent = s.MoveStaff("b1", "boardwalk");
            Check("9.2: staff cost $60 and are 3 days on the road", sent && Near(cash - s.Cash, 60, 1e-6) && bob.Travelling && s.TravelText(bob) == "On the way to Port Sol, 3 days left" && !s.PeopleAt("").Contains(bob) && !s.PeopleAt("park").Contains(bob), s.TravelText(bob));
            Check("9.2: on the road nobody can move them", s.MoveReason("b1", "park") == bob.Name + " is on the road.", s.MoveReason("b1", "park"));
            int nights = 0;
            for (; bob.Travelling && nights < 10; nights++)
            {
                CNextDay(s);
                if (!bob.Travelling) break;
                double other = s.State.Ledger.Other;
                if (nights == 1) { s = SiLoad(SiNow(s)); bob = s.State.Staff.Find("b1"); Check("9.2: a loaded morning keeps them on the road", bob.Travelling && bob.OffGrid && s.CityHere == "portsol", ""); }
                SiStock(s);
                SiRun(s);
                Check("9.2: half pay on the road, day " + (nights + 1), s.LastReport.StaffLines.Any(x => x.Contains("half pay")) && bob.WorkedMinutes == 0, string.Join("|", s.LastReport.StaffLines));
            }
            Check("9.2: and they arrive after three days", nights == 3 && !bob.Travelling && s.PeopleAt("").Contains(bob), nights.ToString());

            // going home and calling it off
            SiRun(s);
            CNextDay(s);
            cash = s.Cash;
            bool plan = s.SwitchTo("office", new[] { "b1" });
            double paid = cash - s.Cash;
            bool off = s.CancelPlan();
            Check("9.2: the trip is paid when you plan it and given back when you change your mind", plan && Near(paid, 210, 1e-6) && off && Near(s.Cash, cash, 1e-6), F(paid));
            Check("9.2: inside a city moving is free", s.TripCost("oldport") == 0 && s.StaffTripCost(ann, "office") == 0 && s.StaffTripCost(ann, "boardwalk") == 60, "");
            s.State.Wallet.Cash = 100;
            Check("9.2: no money, no trip", s.SwitchReason("office") == "You need $150 for the trip.", s.SwitchReason("office"));

            bob.SiteId = "office"; bob.TravelUntil = 0;
            double there = s.CrewCount("office");
            bob.TravelUntil = s.Day + 3;
            Check("9.2: somebody on the road counts as on the way, not as missing", there > 0 && Near(s.CrewCount("office") + s.CrewOnTheWay("office"), there, 1e-9) && s.CrewOnTheWay("office") > 0
                && s.SiteToDoLines().Any(x => x.StartsWith(Catalog.PlaceName("office") + " is short of")) == (s.CrewNeed("office") > there + 1e-9), there + " " + s.CrewOnTheWay("office") + " " + string.Join("|", s.SiteToDoLines()));

            Simulation t = WoSim(9211, "portsol");
            t.State.Truck.Model = "used"; t.State.Truck.Crew.Add("b2");
            t.State.Staff.Find("b2").SiteId = "";
            t.RentRestaurant("boardwalk", false);
            Check("9.2: the truck and its crew stay at home", t.State.Truck.Crew.Count == 0 && t.State.Staff.Find("b2").SiteId == "office" && t.TruckBookReason(t.Day + 2, TruckEvents.All[0].Id).StartsWith("The truck is at home"), t.State.Staff.Find("b2").SiteId);
        }

        private static double WoPrice(Simulation s, string id)
        {
            string here = s.State.City.Here;
            double at;
            s.State.City.Here = Catalog.Supplier(Catalog.Product(id).SupplierId).City == null ? "office" : World.Streets(Catalog.Supplier(Catalog.Product(id).SupplierId).City)[1].Id;
            at = s.PackPriceNow(Catalog.Product(id));
            s.State.City.Here = here;
            return at;
        }

        private static void CheckWorldWeather()
        {
            string bad = "";
            Rng dice = new Rng(9220);
            int half = 0, rivers = 0, dry = 0, wet = 0;
            for (int day = 57; day <= 280; day++)
            {
                Season season = Calendar.SeasonOf(day);
                foreach (string raw in new[] { "quiet", "rain", "snow", "heat_wave" })
                    foreach (string city in CityIds)
                    {
                        if (raw == "snow" && season != Season.Winter) continue;
                        string to = World.Swap(city, day, raw, dice.NextDouble());
                        EventDef e = Catalog.Event(to);
                        if (e.Id != to) bad += "unknown " + to + " ";
                        bool special = to.StartsWith("fest_") || to == "kira_typhoon";
                        if (special) { if (e.City != city) bad += city + " " + to + " "; continue; }
                        if (e.Snow && city != "alpenhof" && city != "rivermouth") bad += "snow in " + city + " ";
                        if (e.HeatWave && city == "alpenhof") bad += "heat in alpenhof ";
                        if (city == "alpenhof" && raw == "rain" && e.Snow != (season == Season.Autumn || season == Season.Winter)) bad += "alp rain " + day + " ";
                        if (city == "portsol" && raw == "rain" && e.HeatWave != (season == Season.Summer)) bad += "port rain " + day + " ";
                        if (city == "rivermouth" && raw == "quiet") { rivers++; if (e.Rain) half++; }
                        if (city == "bellacosta" && raw == "rain") { if (e.Rain) wet++; else dry++; }
                    }
            }
            Check("9.2: the weather of every city over four years follows its table", bad == "", bad);
            Check("9.4: half of the quiet days in Rivermouth rain, half of the rain in Bellacosta stays away", Math.Abs((double)half / rivers - 0.5) < 0.12 && Math.Abs((double)wet / (wet + dry) - 0.5) < 0.12, half + "/" + rivers + " " + wet + "/" + (wet + dry));
            Check("9.2: a holiday is a holiday everywhere", CityIds.All(c => Enumerable.Range(57, 56).Where(d => Calendar.HolidayOn(d) != null).All(d => World.Swap(c, d, Calendar.HolidayOn(d).Id, 0.1) == Calendar.HolidayOn(d).Id)), "");
            int[] days = CityIds.Select(c => Enumerable.Range(1, 56).Count(d => World.Swap(c, d, "quiet", 0.9) == "fest_" + c)).ToArray();
            Check("9.2: every festival is on its days (a holiday in between wins)", days.Zip(World.Cities, (n, c) => n <= c.FestivalDays && n >= c.FestivalDays - 1).All(x => x), string.Join(" ", days));
            int most = 0, sum = 0, pass = 0, outside = 0;
            for (int y = 0; y < 100; y++)
            {
                int n = Enumerable.Range(y * 56 + 1, 56).Count(World.TyphoonOn);
                most = Math.Max(most, n); sum += n;
            }
            for (int d = 2; d <= 5600; d++) if (World.PassClosed(d)) { pass++; if (Calendar.SeasonOf(d) != Season.Winter) outside++; }
            Check("9.4: at most two typhoons a year; the pass is shut on about 12% of the winter days and never else", most == 2 && sum > 80 && outside == 0 && Math.Abs(pass / 1400.0 - 0.12) < 0.03, most + " " + sum + " " + pass);

            // the night you travel, tomorrow's weather is the other city's
            Simulation s = WoSim(9221, "alpenhof");
            SiDaytime(s);
            SiQuiet(s, WoDay(44));
            SiRun(s);
            s.State.NextEventId = "rain";
            typeof(Simulation).GetMethod("CityWeather", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, new object[] { true });
            bool home = s.State.NextEventId == "rain";
            s.State.Sites.MovedTonight = false;
            s.State.Wallet.Cash = 100000;
            SiHistory(s);
            bool moved = s.RentRestaurant("lift", false);
            string there = s.State.NextEventId;
            s.State.Sites.MovedTonight = false;
            s.SwitchTo("office");
            Check("9.2: moving tonight changes tomorrow's sky, and moving back changes it back", home && moved && there == "alp_snow" && s.State.NextEventId == "rain", there + " " + s.State.NextEventId + " " + moved + s.CityRentReason("lift"));
        }

        private static void CheckWorldEstimate()
        {
            Func<string, int, string, double> night = (street, day, ev) =>
            {
                Simulation s = SiMove(9230);
                s.State.ChaptersCompleted = 7;
                SiHistory(s);
                Site site = new Site { Place = street, Signed = 1, NightsRented = 20 };
                site.History.AddRange(s.State.Sites.Active);
                s.State.Sites.Add(site);
                for (int i = 0; i < 3; i++) SiPerson(s, "crew" + i, 6, false).SiteId = street;
                s.State.Day = day;
                s.State.Weather.Clear();
                s.State.TodayEventId = ev;
                s.SitesMidnight();
                return Math.Pow(s.Stats.SiteRows[0].Sales / s.SiteSwing(street), 1.0 / Balance.Sites.CrowdPower) / (Demand.IsWeekend(day) ? 1.25 : 1.0);   // economy pass: back from sales to people
            };
            double home = night("office", 59, "quiet") * Math.Pow(Balance.World.AwayShare / Balance.Sites.AwayShare, 1.0 / Balance.Sites.CrowdPower);
            int summer = WoDay(24), winter = WoDay(45), storm = Enumerable.Range(57, 560).First(World.TyphoonOn);
            Check("9.2: a place in another city earns by its season, not by your weather",
                Near(night("boardwalk", summer, "rain") / home, 1.9, 0.02) && Near(night("boardwalk", winter, "quiet") / home, 0.55, 0.02) && Near(night("village", winter, "snow") / home, 1.9, 0.02), night("boardwalk", summer, "rain") / home + "");
            Check("9.2: and by its festival or typhoon", Near(night("boardwalk", WoDay(18), "quiet") / home, 1.9 * 1.4, 0.03) && Near(night("neon", storm, "quiet") / home, 0.15 * (Calendar.SeasonOf(storm) == Season.Autumn ? 1.05 : 1.0), 0.02), night("boardwalk", WoDay(18), "quiet") / home + "");

            Simulation c = SiMove(9231);
            Site shut = new Site { Place = "boardwalk", Signed = 1, NightsRented = 20, Mode = Balance.Sites.ModeClosed };
            c.State.Sites.Add(shut);
            WoOn(c, WoDay(42)); double full = SiNight(c).Rent;
            WoOn(c, WoDay(43)); double less = SiNight(c).Rent;
            Check("9.3: closed in the dead of winter costs half the rent", full == 120 && less == 60, full + " " + less);
        }

        private static void CheckWorldRules()
        {
            // Port Sol
            Simulation p = WoIn(9240, "boardwalk");
            WoOn(p, WoDay(20), 13);
            int warm = p.FreshNights(Catalog.Gelato), cool = Catalog.GroupOf(Catalog.Gelato).Nights;
            p.State.TodayEventId = World.PortHeat;
            Check("9.3: heat in Port Sol: soda x2, lemonade and iced coffee x2, ices x2, hot dogs as ever", p.TodayEvent.SodaMultiplier == 2.0 && Near(p.CityDrinkFactor(Catalog.Lemonade) * 1.6, 2.0, 1e-9) && p.CityFrozenWeight("shaved_ice") == 2 && p.CityFrozenWeight("affogato") == 2 && p.CityFrozenWeight("brownie") == 1, p.CityFrozenWeight("affogato") + "");
            Check("9.3: ice cream keeps one night less in its summer", cool - warm == 1, cool + " " + warm);

            // Kirabashi
            Simulation k = WoIn(9241, "neon");
            BuildArea room = BuildArea.For(k.State.Furniture), own = BuildArea.OwnLot("neon", FloorPlan.Starter()), big = BuildArea.Restaurant("office");
            Check("9.4: a Kirabashi room is about half as deep, 24 seats; your own building 36", room.Zones[1].Z1 - room.Zones[1].Z0 == 4.0 && big.Zones[1].Z1 - big.Zones[1].Z0 == 8.5 && room.SeatCap == 24 && own.SeatCap == 36, "");
            Check("9.4: the two old tables fit in it, and every seat can be reached", k.State.Furniture.SeatCount == 4 && k.State.Furniture.Items.Where(i => !i.Def.IsMachine).All(i => { double a, b, c, d; i.Rect(out a, out b, out c, out d); return b >= room.Zones[1].Z0 - 1e-9 && d <= room.Zones[1].Z1 + 1e-9; })
                && DiningMap.Compute(k.State.Furniture.Items).BadSeats == 0, k.State.Furniture.SeatCount.ToString());
            string moved = SiNow(k);
            Check("9.4: a saved Kirabashi room comes back whole", SiLoad(moved).State.Furniture.SeatCount == 4, "");
            Check("9.4: less patient, but quick food pleases", k.CityPatience == 0.8 && k.CityFastRating(new Guest { Waited = 9 }) == 0.2 && k.CityFastRating(new Guest { Waited = 10 }) == 0, "");
            foreach (string id in new[] { "kira_sushi_rice", "kira_salmon", "kira_tuna" }) k.State.Stock.Receive(id, 20, 5, 20);
            foreach (Employee e in k.State.Staff.People) e.Cook = 2;
            WoOn(k, WoDay(3));
            string no = k.SushiReason("nigiri");
            bool sold = k.Sellable("nigiri");
            foreach (Employee e in k.State.Staff.People) e.Cook = 3;
            Check("9.4: sushi needs a cook with Cook 3 on duty", no == "No sushi cook today" && !sold && k.SushiReason("nigiri") == null && k.Sellable("nigiri") && k.SushiReason("yakitori") == null, no);

            Simulation gift = WoIn(9246, "neon");
            bool never = !gift.Sellable("tuna_roll") && gift.WaitsForNoodles("tuna_roll");
            foreach (string id in new[] { "kira_sushi_rice", "kira_tuna" }) { gift.State.Stock.Receive(id, 5, 4, 0); gift.State.Stock.Get(id).Qty = 0; }
            Check("9.3: a city dish stays on the menu (sold out) when the last of its groceries was a gift, also after a load",
                never && !gift.WaitsForNoodles("tuna_roll") && !SiLoad(SiNow(gift)).WaitsForNoodles("tuna_roll") && SiLoad(SiNow(gift)).WaitsForNoodles("nigiri"), "");

            // Alpenhof
            Simulation a = WoIn(9242, "village");
            int shut = Enumerable.Range(57, 1000).First(World.PassClosed);
            WoOn(a, shut - 1);
            SiMidnight(a);
            Check("9.4: the pass is closed: only the dairy delivers", a.PackBlockReason(Catalog.Products[0].Id) == "The pass is closed: only the Alpine dairy delivers." && a.PackBlockReason("sup_alpine_alp_cheese") == null, a.PackBlockReason(Catalog.Products[0].Id));
            a.SetPacks(Catalog.Products[0].Id, 1); a.SetPacks("sup_alpine_alp_cheese", 1);
            Check("9.4: an order for it is not taken", a.PacksOrdered(Catalog.Products[0].Id) == 0 && a.PacksOrdered("sup_alpine_alp_cheese") == 1, "");
            Check("9.4: fresh snow brings people and hot drinks", Catalog.Event(World.AlpSnow).GuestMultiplier == 1.2 && Catalog.Event(World.AlpSnow).CocoaMultiplier == 1.5, "");

            // Bellacosta
            Simulation b = WoIn(9243, "piazza");
            WoOn(b, WoDay(3), 14.4); double before = b.WalkerFactor();
            b.State.Clock.Minute = 14.6 * 60; double pause = b.WalkerFactor();
            Check("9.4: the long pause empties the street", pause < before * 0.25 && pause > 0, before + " " + pause);
            b.State.Inspector.Grade = "B"; double gb = b.InspectorStopMultiplier();
            b.State.Inspector.Grade = "A"; double ga = b.InspectorStopMultiplier();
            Check("9.4: a strict inspector: B counts as C, A is worth 5% more", gb == Balance.Inspector.StopC && Near(ga, Balance.Inspector.StopA * 1.05, 1e-9) && Near(b.StayFactor, 1.25, 1e-9), "");

            // Rivermouth
            Simulation r = WoIn(9244, "central");
            WoOn(r, WoDay(3));
            double stay = r.StayFactor;
            r.State.TodayEventId = World.RiverRain;
            Check("9.4: rain in Rivermouth: 15% fewer people who stay 20% longer, coffee x1.5", r.TodayEvent.GuestMultiplier == 0.85 && Near(r.StayFactor / stay, 1.2, 1e-9) && r.CityDrinkFactor(Catalog.Coffee) == 1.5, "");
            Simulation h = WoSim(9245, CityIds);
            Check("9.2: at home none of this is there", h.CityPatience == 1 && h.CityDrinkFactor(Catalog.Coffee) == 1 && h.CityDrink() == null && h.CityExtras("dessert", "").Count == 0 && h.CityChip == "", h.CityChip);
        }

        /// <summary>A full day in every city with its own dishes: they sell, and only with their groceries.</summary>
        private static void CheckWorldDishes()
        {
            foreach (string city in CityIds)
            {
                string street = World.Streets(city)[0].Id;
                Simulation s = WoIn(9250, street);
                MenuItemDef[] dishes = Catalog.Items.Where(d => d.City == city).ToArray();
                Check("9.3: " + city + ": without its groceries nothing of it is on the menu", dishes.All(d => !s.Sellable(d.Id) || d.Id == "yakitori"), "");
                foreach (Employee e in s.State.Staff.People) e.Cook = 4;
                foreach (string m in dishes.Select(d => d.Machine).Where(m => m != null).Distinct())
                    if (s.State.Furniture.MachineCount(m) == 0) IMachines(s, m);
                foreach (MenuItemDef d in dishes) foreach (string u in d.Uses ?? new[] { d.Id }) s.State.Stock.Receive(u, 400, 5, 400);
                foreach (MenuItemDef d in Catalog.Items) if (d.City != city && Simulation.CanSwitchOff(d.Id)) s.State.MenuMix.Off.Add(d.Id);
                Dictionary<string, int> sold = new Dictionary<string, int>();
                for (int day = 0; day < 4; day++)
                {
                    foreach (MenuItemDef d in dishes) foreach (string u in d.Uses ?? new[] { d.Id }) if (s.State.Stock.Qty(u) < 200) s.State.Stock.Receive(u, 300, 5, 300);
                    s.State.Stock.Receive(Catalog.Soda, 40, 3, 10);
                    SiRun(s);
                    foreach (KeyValuePair<string, int> kv in s.LastReport.SoldByItem) if (kv.Value > 0) { int n; sold.TryGetValue(kv.Key, out n); sold[kv.Key] = n + kv.Value; }
                    CNextDay(s);
                }
                string never = string.Join(" ", dishes.Where(d => !sold.ContainsKey(d.Id) && d.Id != "fondue").Select(d => d.Id));
                Check("9.3: " + city + ": its dishes sell", never == "", "never: " + never + " | " + string.Join(" ", sold.Select(x => x.Key + ":" + x.Value)));
                Check("9.2: " + city + ": they count for its goals", s.CityProgress(city).Local == dishes.Sum(d => sold.ContainsKey(d.Id) ? sold[d.Id] : 0) && s.CityProgress(city).Served > 0 && s.CityProgress(city).Ratings.Count == 4, s.CityProgress(city).Local.ToString());
                Simulation back = SiLoad(SiNow(s));
                Check("9.2: " + city + ": saved and loaded, the same place, city and goals", back.CityHere == city && back.City.Here == street && back.State.World.Open.SequenceEqual(s.State.World.Open) && back.CityProgress(city).Local == s.CityProgress(city).Local && back.State.Sites.Parked.Count == 2 && SiNow(back) == SiNow(SiLoad(SiNow(back))), "");
            }
            string cost = "";
            foreach (MenuItemDef d in Catalog.Items.Where(d => d.City != null))
            {
                double sum = (d.Uses ?? new[] { d.Id }).Sum(u => Catalog.Products.Where(p => p.ItemId == u).Min(p => p.PerPortion));
                if (sum < 0.08 * d.DefaultPrice || sum > 0.40 * d.DefaultPrice) cost += d.Id + " " + F(sum / d.DefaultPrice) + " ";
            }
            Check("9.3: food costs 8% to 40% of the price", cost == "", cost);
        }

        private static void CheckWorldGoals()
        {
            Simulation s = WoIn(9260, "boardwalk");
            CityProgress p = s.CityProgress("portsol");
            p.Served = 1499; p.Local = 150;
            for (int i = 0; i < 13; i++) p.Ratings.Add(5);
            SiStock(s);
            SiRun(s);
            bool done = p.Done;
            Check("9.2: the three goals pay $5,000, a ticket and a stamp, once", done && s.CityTickets == 1 && s.LastReport.Rewards >= 5000 && s.State.Scrapbook.Clips.Any(c => c.Section == "City stamp") && s.LastReport.News.Any(n => n.Headline == "Port Sol takes you in"), p.Served + " " + p.Average);
            CNextDay(s);
            SiStock(s);
            SiRun(s);
            Check("9.2: once", s.CityTickets == 1 && p.Ratings.Count == 14, s.CityTickets.ToString());
            Simulation plain = SiTwo(9261);
            CNextDay(plain);
            Check("9.2: a game without cities writes nothing about them", !SiNow(plain).Contains("\"world\"") && !SiNow(plain).Contains("travelUntil"), "");
            SaveState silly = new SaveState();
            s.State.Save(silly);
            silly.World = Newtonsoft.Json.Linq.JToken.Parse("{\"open\":[\"portsol\",\"atlantis\",7,\"portsol\"],\"tickets\":-4,\"cities\":{\"portsol\":{\"served\":\"x\",\"ratings\":[9,\"a\"]},\"oz\":3}}");
            Simulation t = Simulation.FromSave(silly);
            Check("9.2: a silly block: unknown cities dropped, numbers clamped", t.State.World.Open.Count == 1 && t.CityTickets == 0 && t.CityProgress("portsol").Served == 0 && t.CityProgress("portsol").Ratings.SequenceEqual(new[] { 5.0 }), "");
        }
    }
}
