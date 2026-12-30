using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 5.6 (docs/specs/5.6-late-game-balance.md): one long game per seed, from the first day at the stand through all eight chapters,
    /// with no money given at any time. The stand days use the Normal player; then the bot rents a restaurant, equips a cuisine
    /// (CITYMENU, default indian), grows a Manager, opens a second place, buys its lot, grows it to 50+ seats, opens a third place and franchises.
    /// Only the two truck goals are set by hand (15 days after a used truck is paid for).
    /// Run: dotnet run -c Release --project tools/BalanceSim -- empire [seeds] [days]      (DAYTRACE=seed prints every day of that seed)
    /// </summary>
    internal static partial class Program
    {
        private static bool _worldBot;   // step 9.5: the same player goes on to the five cities

        private static int EmpireMain(int seeds, int days, bool world = false)
        {
            _worldBot = world;
            string cityPrices = Environment.GetEnvironmentVariable("CITYPRICES");   // step 9.5: try other prices, in thousands: 60,45,50,55,60
            if (cityPrices != null) { string[] c = cityPrices.Split(','); for (int i = 0; i < c.Length; i++) Balance.World.Prices[i] = 1000.0 * int.Parse(c[i]); }
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            // the same player as CITYLAYOUT=full with WALKIN=1, without having to say so (set before any game starts)
            Full = true; Tidy = true; WalkIn = true;
            if (Environment.GetEnvironmentVariable("CITYMENU") == null) Menu = "indian";
            EmpireGame[] games = new EmpireGame[seeds];
            int trace;
            int.TryParse(Environment.GetEnvironmentVariable("DAYTRACE"), out trace);
            System.Threading.Tasks.Parallel.For(0, seeds, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) }, i =>
            {
                EmpireGame g = new EmpireGame(i + 1, days, trace == i + 1);
                g.Play();
                games[i] = g;
            });
            Console.WriteLine("Empire: " + seeds + " seeds, " + days + " days, menu " + Menu + ", no money given.");
            foreach (EmpireGame g in games) Console.Write(g.Out.ToString());
            EmpireSummary(games);
            if (world) WorldSummary(games);
            return 0;
        }

        private static string Num(double v) { return v.ToString("0", CultureInfo.InvariantCulture); }

        private static string Spread(IEnumerable<double> values, int of)
        {
            List<double> l = values.OrderBy(v => v).ToList();
            if (l.Count == 0) return "never (0/" + of + ")";
            double median = l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2.0;
            return "median " + median.ToString("0.#", CultureInfo.InvariantCulture) + ", " + Num(l[0]) + "-" + Num(l[l.Count - 1]) + " (" + l.Count + "/" + of + ")";
        }

        private static void EmpireSummary(EmpireGame[] games)
        {
            int n = games.Length;
            Func<Func<EmpireGame, int>, Func<EmpireGame, int>, string> gap = (from, to) => Spread(games.Where(g => from(g) > 0 && to(g) > 0).Select(g => (double)(to(g) - from(g))), n);
            Console.WriteLine("=== Summary over " + n + " seeds ===");
            for (int c = 1; c <= 8; c++) { int k = c; Console.WriteLine("chapter " + k + " done on day: " + Spread(games.Where(g => g.ChapterDay[k] > 0).Select(g => (double)g.ChapterDay[k]), n)); }
            Console.WriteLine("days ch5 -> ch6:       " + gap(g => g.ChapterDay[5], g => g.ChapterDay[6]));
            Console.WriteLine("days ch5 -> first lot: " + gap(g => g.ChapterDay[5], g => g.LotDay));
            Console.WriteLine("days ch6 -> ch7:       " + gap(g => g.ChapterDay[6], g => g.ChapterDay[7]));
            Console.WriteLine("days ch7 -> ch8:       " + gap(g => g.ChapterDay[7], g => g.ChapterDay[8]));
            Console.WriteLine("shares of operating profit, last 30 days:  " + Shares(games.Select(g => g.Rows.Skip(Math.Max(0, g.Rows.Count - 30)))));
            Console.WriteLine("shares of operating profit, 30 days after ch7: " + Shares(games.Where(g => g.ChapterDay[7] > 0).Select(g => g.Rows.Where(r => r.Day > g.ChapterDay[7] && r.Day <= g.ChapterDay[7] + 30))));
            Console.WriteLine("loss days per 30 days after ch5: " + Spread(games.Where(g => g.DaysAfter5 > 0).Select(g => 30.0 * g.LossDays / g.DaysAfter5), n));
            Console.WriteLine("cash growth in the last 60 days, in days of profit: " + Spread(games.Select(g => g.GrowthInDays()), n));
        }

        private static void WorldSummary(EmpireGame[] games)
        {
            int n = games.Length;
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                Console.WriteLine("city " + (k + 1) + " opened, days after chapter 7: " + Spread(games.Where(g => g.CityDays.Count > k).Select(g => (double)(g.CityDays[k] - g.ChapterDay[7])), n)
                    + "; goals done " + Spread(games.Where(g => g.CityDone.Count > k).Select(g => (double)(g.CityDone[k] - g.ChapterDay[7])), n));
            }
            Console.WriteLine("target: the first 10-20 days after chapter 7, the fifth 80-160 days after the first");
            Console.WriteLine("by street, days there yourself: guests, profit, stars | days run by staff: profit");
            foreach (PlaceDef p in Catalog.Neighbourhoods)
            {
                List<EmpireRow> here = games.SelectMany(g => g.Rows).Where(r => r.Here == p.Id).ToList();
                List<double> away = games.SelectMany(g => g.Rows).SelectMany(r => r.Away).Where(a => a.Key == p.Id).Select(a => a.Value).ToList();
                if (here.Count + away.Count == 0) continue;
                Console.WriteLine("  " + p.Id.PadRight(11) + here.Count.ToString().PadLeft(5) + (here.Count == 0 ? "" : Num(here.Average(r => r.Served)).PadLeft(7) + Num(here.Average(r => r.Active)).PadLeft(8) + here.Average(r => r.Rating).ToString("0.00").PadLeft(7)).PadLeft(22)
                    + " |" + away.Count.ToString().PadLeft(6) + (away.Count == 0 ? "" : Num(away.Average()).PadLeft(8)));
                List<double[]> parts = games.SelectMany(g => g.Rows).SelectMany(r => r.Away.Select((x, i) => x.Key == p.Id ? r.Parts[i] : null)).Where(x => x != null).ToList();
                if (here.Count > 0) Console.WriteLine("      yourself: sales " + Num(here.Average(r => r.Sales)) + ", wages " + Num(here.Average(r => r.Wages)));
                if (parts.Count > 0) Console.WriteLine("      by staff, open " + parts.Count + " days: sales " + Num(parts.Average(x => x[0])) + ", food " + Num(parts.Average(x => x[1])) + ", wages " + Num(parts.Average(x => x[2])) + ", rent " + Num(parts.Average(x => x[3]))
                    + ", crew " + parts.Average(x => x[4]).ToString("0.0") + " of " + parts.Average(x => x[5]).ToString("0.0") + ", people " + parts.Average(x => x[6]).ToString("0.0") + ", pay an hour " + parts.Average(x => x[7]).ToString("0.0")
                    + "; by season " + string.Join(" ", parts.GroupBy(x => x[8]).OrderBy(g => g.Key).Select(g => (Season)(int)g.Key + " " + Num(g.Average(x => x[0] - x[1] - x[2] - x[3])))));
            }
        }

        private static string Shares(IEnumerable<IEnumerable<EmpireRow>> sets)
        {
            double a = 0, p = 0, f = 0, v = 0;
            int days = 0;
            foreach (IEnumerable<EmpireRow> set in sets) foreach (EmpireRow r in set) { a += r.Active; p += r.Parked; f += r.Fees; v += r.Visits; days++; }
            double t = a + p + f - v;
            if (days == 0 || t <= 0) return "-";
            return "active " + Num(100 * a / t) + "%, parked " + Num(100 * p / t) + "%, franchises (fees - visits) " + Num(100 * (f - v) / t) + "%  [$/day " + Num(a / days) + " / " + Num(p / days) + " / " + Num((f - v) / days) + ", total " + Num(t / days) + "]";
        }

        private sealed class EmpireRow
        {
            public int Day, Served;
            public double Cash, Active, Parked, Fees, Visits, OneTime, Rating;
            public string Here;
            public double Sales, Wages;
            public readonly List<double[]> Parts = new List<double[]>();   // per place without you: sales, food, wages, rent, crew, crew needed, people, average pay, season
            public List<KeyValuePair<string, double>> Away;
            public double Operating { get { return Active + Parked + Fees - Visits; } }
        }

        private sealed partial class EmpireGame
        {
            private const double Cushion = 400, PriceCap = 1.3;
            private static readonly int WaiterCount = int.Parse(Environment.GetEnvironmentVariable("WAITERS") ?? "0", CultureInfo.InvariantCulture);
            private readonly double _slack = double.Parse(Environment.GetEnvironmentVariable("SLACK") ?? "1.15", CultureInfo.InvariantCulture);
            private readonly int _seed, _days;
            private readonly bool _trace;
            private Simulation _sim;
            private int _day;
            private int _truckDay, _movedDay = 1, _shortSeats, _waited;
            private string _third;      // the third street, while we are setting it up there
            private bool _handTruck;
            private readonly Dictionary<string, Queue<Dictionary<string, int>>> _sold = new Dictionary<string, Queue<Dictionary<string, int>>>();

            public readonly StringBuilder Out = new StringBuilder();
            public readonly int[] ChapterDay = new int[9];
            public readonly List<EmpireRow> Rows = new List<EmpireRow>();
            public int SecondDay, LotDay, ThirdDay, FranchiseDay, Seats50Day, LossDays, DaysAfter5;
            public double LowestCash = double.MaxValue;

            public EmpireGame(int seed, int days, bool trace) { _seed = seed; _days = days; _trace = trace; }

            private void Say(string s) { Out.AppendLine("  day " + _day + ": " + s); if (_trace) Console.WriteLine("# seed " + _seed + " day " + _day + ": " + s); }
            private double Cash { get { return _sim.Cash; } }
            private bool Restaurant { get { return _sim.AtRestaurant; } }
            private int Chapters { get { return _sim.State.ChaptersCompleted; } }

            public void Play()
            {
                Out.AppendLine("--- seed " + _seed + " ---");
                _sim = Market(Simulation.NewGame((uint)_seed * 7919 + 3));
                _sim.EndTutorial();
                for (_day = 1; _day <= _days; _day++)
                {
                    Morning();
                    if (_storyBot) { StoryMorning(); StoryDay(); } else RunDay(_sim);
                    DayReport r = _sim.LastReport;
                    Record(r);
                    if (_storyBot) StoryRecord(r);
                    if (_sim.IsGameOver) { Say("GAME OVER (bankrupt)"); break; }
                    if (_until) break;
                    Night(r);
                    if (!_sim.StartNextDay()) { _sim.ClearOrder(); if (!_sim.StartNextDay()) { Say("cannot start the next day"); break; } }
                }
                Report();
            }

            // ---------- the morning: buying and big decisions ----------

            private void Morning()
            {
                if (!Restaurant)
                {
                    Routine(_sim, true);
                    if (Chapters >= 3 && !_sim.City.HasLease && Cash >= Balance.City.SignCost + 500)
                    {
                        string place = "park";
                        if (_sim.RentRestaurant(place, false)) Say("rented a restaurant in " + place + " (cash after " + Num(Cash) + ")");
                    }
                    return;
                }
                if (_sim.Staff.PendingAdId == "" && _sim.Staff.Applicants.Count == 0 && WantMore()) RunAd();
                Buy(_sim);   // the stand's upgrades that also count here (sign, fridge, bin...)
                Equip();
                LotTables();
                TidyKitchen(_sim);
                Menus();
                Truck();
                GrowManager();
                Expand();
                Franchises();
                if (_worldBot) Cities();
                if (Environment.GetEnvironmentVariable("LANDMARK") == "1") LandmarkNight();
            }

            // ---------- step 14.0: the landmark ----------

            private int _stages;

            /// <summary>Buys the next stage as soon as it can pay with $10,000 to spare, and holds a Fine gala whenever one may be held.</summary>
            private void LandmarkNight()
            {
                if (_stages < _sim.Landmark.Stage) { _stages = _sim.Landmark.Stage; Say("landmark stage " + _stages + " finished"); }
                if (_sim.BuyStageReason() == null && Cash >= _sim.NextStage.Price + 10000) { double price = _sim.NextStage.Price; _sim.BuyStage(); Say("landmark: paid " + Num(price) + ", cash after " + Num(Cash)); }
                string dish = _sim.GalaDishes().OrderByDescending(d => _sim.GalaScore(d, 1)).FirstOrDefault();
                if (dish != null && Cash > 10000) _sim.PlanGala(dish, 1);
            }

            // ---------- step 9.5: the five cities ----------

            public readonly List<int> CityDays = new List<int>(), CityDone = new List<int>();

            /// <summary>Opens the next city as soon as it can pay with $10,000 to spare, rents its cheaper street, and stays until its goals are done.</summary>
            private void Cities()
            {
                if (Chapters < Balance.World.UnlockChapters || ThirdDay == 0 || _third != null || _sim.State.Sites.Moving) return;
                while (CityDone.Count < _sim.State.World.Finished) { CityDone.Add(_day); Say("city goals done (" + _sim.CityHere + ")"); }
                foreach (CityDef c in World.Cities)
                    if (_sim.OpenCityReason(c.Id) == null && Cash >= _sim.CityPrice + 10000)
                    {
                        double price = _sim.CityPrice;
                        _sim.OpenCity(c.Id); CityDays.Add(_day);
                        Say("opened " + c.Name + " (" + Num(price) + ", cash after " + Num(Cash) + ")");
                        break;
                    }
                CityDef here = World.City(_sim.CityHere);
                if (here != null && _day % 20 == 0)
                {
                    CityProgress p = _sim.CityProgress(here.Id);
                    Say("goals in " + here.Id + ": served " + p.Served + ", rating " + p.Average.ToString("0.00") + " over " + p.Ratings.Count + " days, local dishes " + p.Local);
                    foreach (SiteRow w in _sim.LastReport.Sites) Say("  " + w.Place + ": sales " + Num(w.Sales) + ", food " + Num(w.Food) + ", wages " + Num(w.Wages) + ", rent " + Num(w.Rent) + ", rating " + w.Rating.ToString("0.0") + " " + w.Note + ", crew needed " + _sim.CrewNeed(w.Place));
                }
                if (here != null && !_sim.CityProgress(here.Id).Done) return;
                CityDef next = World.Cities.FirstOrDefault(c => _sim.CityOpen(c.Id) && !_sim.CityProgress(c.Id).Done);
                if (next == null || Cash < 8000 || _sim.ManagerOf("") == null || _sim.SiteDaysKnown("") < Balance.Sites.MinHistoryDays) return;
                string street = World.Streets(next.Id).OrderBy(p => p.RentPerNight).First().Id;
                List<string> coming = Surplus();
                if (coming.Count < 6 && _waited < 5) { _waited++; return; }
                _waited = 0;
                string old = _sim.City.Rented, why = _sim.CityRentReason(street, false, null, coming);
                if (why != null) { Say(street + " refused: " + why); return; }
                if (_sim.RentRestaurant(street, false, null, coming)) Say("opened a place in " + street + ", " + coming.Count + " people come along, " + old + " runs by itself");
            }

            private bool WantMore()
            {
                if (_sim.TeamCount < TeamTarget()) return true;
                return _sim.TeamCount < _sim.TeamMax && _sim.ParkedSites.Any(s => _sim.CrewCount(s.Place) < _sim.CrewNeed(s.Place) - 1e-9);
            }

            private void RunAd()
            {
                bool needManager = Chapters >= 4 && _sim.ManagerOf("") == null && Candidate() == null;
                if (needManager && Cash > 3000 && _sim.RunAd(StaffCatalog.AdAgency)) return;
                if (Cash > 1500 && !Casual && _sim.RunAd(StaffCatalog.AdFair)) return;
                if (Cash > 220 && _sim.RunAd(StaffCatalog.AdPaper)) return;
                _sim.RunAd(StaffCatalog.AdWindow);
            }

            /// <summary>Buys one thing after another while the cash cushion stays; stops at the first thing that has to wait.</summary>
            private void Equip()
            {
                if (!_sim.HasTill2) { if (Cash - Balance.Kitchen.Till2Price >= Cushion) _sim.BuyTill2(); if (!_sim.HasTill2) return; }
                if (_sim.State.Furniture.MachineCount(FurnitureDef.MachineGrill) < 2) { if (!Copy(FurnitureDef.MachineGrill)) return; }
                if (_sim.HasFryer && _sim.State.Furniture.MachineCount(FurnitureDef.MachineFryer) < 2) { if (!Copy(FurnitureDef.MachineFryer)) return; }
                if (!_sim.OwnsHere) Tables();
                if (Menu == "indian")
                {
                    if (_sim.State.Furniture.MachineCount(FurnitureDef.MachineTandoor) == 0 && !Copy(FurnitureDef.MachineTandoor)) return;
                }
                else if (CuisineMachine() != null && _sim.State.Furniture.MachineCount(CuisineMachine()) == 0 && !Copy(CuisineMachine())) return;
                foreach (string u in Recipes())
                {
                    if (_sim.Owns(u)) continue;
                    if (Cash - Catalog.Upgrade(u).Price < Cushion) return;
                    _sim.BuyUpgrade(u);
                }
                if (!_sim.HasWalkIn)
                {
                    if (Cash - Catalog.CopyPrice(FurnitureDef.MachineWalkIn) < Cushion) return;
                    _sim.BuyWalkIn();
                }
                Decor();
            }

            private bool Copy(string role)
            {
                if (Cash - Catalog.CopyPrice(role) < Cushion) return false;
                if (_sim.BuyMachineCopy(role) != 0) return true;
                return _sim.CopyBlockReason(role) == null;   // no room for it: go on with the list
            }

            private string CuisineMachine()
            {
                switch (Menu)
                {
                    case "italian": return FurnitureDef.MachineOven;
                    case "mexican": return FurnitureDef.MachinePlancha;
                    case "filipino": case "chinese": case "korean": case "thai": return FurnitureDef.MachineWok;
                    case "vietnamese": case "japanese": return FurnitureDef.MachineStockPot;
                    default: return null;
                }
            }

            private string[] Recipes()
            {
                switch (Menu)
                {
                    case "indian": return new[] { Catalog.UpFryer, Catalog.UpDal, Catalog.UpNaan, Catalog.UpSamosas, Catalog.UpBiryani, Catalog.UpPaneerTikka, Catalog.UpThali, Catalog.UpGulabJamun, Catalog.UpMangoLassi, Catalog.UpMasalaChai };
                    case "italian": return new[] { Catalog.UpCalzone, Catalog.UpTiramisu };
                    case "mexican": return new[] { Catalog.UpQuesadilla, Catalog.UpChurros, Catalog.UpHorchata };
                    case "filipino": return new[] { Catalog.UpLechonKawali, Catalog.UpSisig, Catalog.UpSinigang, Catalog.UpTapsilog, Catalog.UpHaloHalo, Catalog.UpCalamansi };
                    default: return new string[0];   // other menus: only the machine (the starter dishes)
                }
            }

            private void Tables()
            {
                int tables = _sim.TableCount;
                for (double z = 1.0; z > -6 && tables < TableCount; z -= 2.5)
                    for (double x = 11.0; x > 4 && tables < TableCount; x -= 2.5)
                    {
                        if (Cash - Catalog.FurnitureItem(Catalog.FurnTableSquare).Price < Cushion) return;
                        if (_sim.Place(Catalog.FurnTableSquare, x, z, 0) != 0) tables++;
                    }
            }

            /// <summary>Plants and lamps until the room's rating bonus is full.</summary>
            private void Decor()
            {
                if (Cash < 2000) return;
                double cap = Balance.Build.RatingMax / Balance.Build.RatingPerPoint;
                foreach (string id in new[] { "floor_lamp", "plant_pot" })
                    for (double z = 1.0; z > -6.0; z -= 0.5)
                        for (double x = 11.5; x > 3.5; x -= 0.5)
                        {
                            if (_sim.State.Furniture.CozyPointsFor(null) >= cap - 1e-9 || Cash < 1000) return;
                            _sim.Place(id, x, z, 0);
                        }
            }

            /// <summary>The new dishes go on; while "known for something" is still to do, the classic food comes off so one kitchen stands out.</summary>
            private void Menus()
            {
                if (Recipes().Length == 0 || !_sim.Owns(Recipes()[Recipes().Length - 1])) return;
                bool specialise = Specialist || (Chapters == 3 && !_sim.State.MenuMix.KnownForSomething && _day > _movedDay + 6);
                if (specialise) foreach (string id in new[] { Catalog.HotDog, Catalog.Burger, Catalog.Fries }) if (!_sim.SwitchedOff(id) && _sim.SetOnMenu(id, false)) Say("took " + id + " off the menu (to get known for something)");
                if (_worldBot)   // a full menu: the dishes of this city take the place of the ones that sold least
                    foreach (MenuItemDef m in Catalog.Items.Where(x => x.City != null && _sim.InCity(x.City) && _sim.OwnsItem(x.Id) && _sim.SwitchedOff(x.Id)).ToList())
                    {
                        MenuItemDef least = Catalog.Items.Where(x => x.City == null && x.Cuisine != null && _sim.Sellable(x.Id)).OrderBy(x => { int n; _sim.LastReport.SoldByItem.TryGetValue(x.Id, out n); return n; }).FirstOrDefault();
                        if (least != null) _sim.SetOnMenu(least.Id, false);
                        _sim.SetOnMenu(m.Id, true);
                    }
                foreach (MenuItemDef m in Catalog.Items) if (_sim.OwnsItem(m.Id) && !Catalog.DishCuisines.All(c => c != m.Cuisine) && _sim.SwitchedOff(m.Id) && !Simulation.IsClassic(m.Id)) _sim.SetOnMenu(m.Id, true);
            }

            private void Truck()
            {
                if (_storyBot) { StoryTruckBuy(); return; }
                if (Chapters != 4) return;
                if (_truckDay == 0)
                {
                    if (Cash >= Balance.Truck.PriceUsed + Cushion && _sim.TruckBuy(Balance.Truck.Used)) { _truckDay = _day; Say("paid for a used truck (" + Num(Balance.Truck.PriceUsed) + ")"); }
                }
                else if (!_handTruck && _day >= _truckDay + 15)
                {
                    _sim.State.Progress.TruckTrips = 3; _sim.State.Progress.TruckStar = true; _handTruck = true;
                    Say("SET BY HAND: 3 truck trips and the truck star day (no truck day was played)");
                }
            }

            // ---------- the manager ----------

            private IEnumerable<Employee> Possible()
            {
                return _sim.PeopleAt("").Where(e => !e.IsRelative && !e.IsTemp && e.Title != Balance.Growth.TitleManager && e.NoticeDays == 0);
            }

            /// <summary>The person closest to being a manager (null when nobody can get there soon).</summary>
            private Employee Candidate()
            {
                return Possible().OrderByDescending(e => Math.Min(e.Service, Balance.Sites.ManagerSkill) + Math.Min(e.Charm, Balance.Sites.ManagerSkill))
                    .ThenByDescending(e => e.TotalHours).FirstOrDefault(e => e.Service + e.Charm >= 5);
            }

            private bool NeedsManager()
            {
                if (Chapters < 4 || _sim.ManagerOf("") != null) return false;
                if (Chapters < Balance.Sites.ThirdChapters) return _sim.SiteCount < 2;
                if (_worldBot && ThirdDay > 0 && _third == null && Chapters >= Balance.World.UnlockChapters) return _sim.SiteCount < _sim.MaxSites || _sim.CitiesOpen < World.Cities.Length;
                return _sim.SiteCount == 2 && _sim.OwnsHere;
            }

            private void GrowManager()
            {
                if (!NeedsManager()) return;
                foreach (Employee e in Possible().Where(x => x.Service >= Balance.Sites.ManagerSkill && x.Charm >= Balance.Sites.ManagerSkill && x.TotalHours >= Balance.Sites.ManagerHours).OrderByDescending(x => x.Service + x.Charm).ToList())
                {
                    if (e.Title != "") _sim.RemoveTitle(e.Id);
                    if (_sim.Promote(e.Id, Balance.Growth.TitleManager)) { Say("made " + e.Name + " a Manager (service " + e.Service + ", charm " + e.Charm + ", " + Num(e.TotalHours) + " h)"); return; }
                }
                Employee c = Candidate();
                if (c == null || Cash < 1000 || c.TrainSkill != "") return;
                if (c.Charm < Balance.Sites.ManagerSkill && _sim.BookTraining(c.Id, Skills.Ids[2])) return;
                if (c.Service < Balance.Sites.ManagerSkill) _sim.BookTraining(c.Id, Skills.Ids[1]);
            }

            // ---------- second place, lot, third place ----------

            private static readonly string[] Streets = { "lowrent", "park", "station", "office", "theatre", "nightlife" };

            private void Expand()
            {
                if (Chapters >= Balance.Sites.UnlockChapters && _sim.SiteCount == 1 && Cash > 8000 && _sim.ManagerOf("") != null && !_sim.State.Sites.Moving)
                {
                    OpenPlace("second");
                    return;
                }
                if (Chapters >= Balance.Lot.UnlockChapters && LotDay == 0 && _sim.SiteCount == 2 && _sim.City.HasLease && !_sim.State.Sites.Moving)
                {
                    double price = Simulation.LotPrice(_sim.City.Rented);
                    if (Cash > price + 3000 && _sim.BuyLot(_sim.City.Rented)) { LotDay = _day; Say("bought the lot in " + _sim.City.Rented + " (" + Num(price) + ", cash after " + Num(Cash) + ")"); }
                    return;
                }
                if (Chapters >= Balance.Sites.ThirdChapters && Seats50Day > 0 && _sim.OwnsHere && _sim.SiteCount == 2 && Cash > 8000 && _sim.ManagerOf("") != null && !_sim.State.Sites.Moving)
                {
                    OpenPlace("third");
                    return;
                }
                // the third place runs long enough and has its health grade: back to the building, the second manager looks after it
                if (_third != null && _sim.City.Rented == _third && !_sim.State.Sites.Moving && _day >= _movedDay + 8 && _sim.State.Inspector.Grade == "A" && _day >= _movedDay + 14)
                {
                    Site home = _sim.ParkedSites.FirstOrDefault(s => s.LotPaid > 0);
                    Employee m = home == null ? null : _sim.ManagerOf(home.Place);
                    if (home == null) return;
                    if (m != null) _sim.MoveStaff(m.Id, _third);
                    List<string> coming = Surplus();
                    if (_sim.SwitchTo(home.Place, coming)) { Say("going back to " + home.Place + "; " + (m != null ? m.Name + " manages " + _third : "nobody manages " + _third)); _third = null; }
                }
            }

            /// <summary>The people here beyond the manager and the crew the place needs.</summary>
            private List<string> Surplus()
            {
                Employee m = _sim.ManagerOf("");
                List<string> coming = new List<string>();
                double kept = 0;
                int keep = _sim.CrewNeed("");
                foreach (Employee e in _sim.PeopleAt("").Where(e => !e.IsTemp && e != m && !_sim.GoesWithYou(e)).OrderByDescending(e => e.Cook + e.Service).ToList())
                {
                    if (kept < keep) kept += Math.Min(8.0, Contracts.MaxHours(e)) / 8.0;
                    else coming.Add(e.Id);
                }
                return coming;
            }

            private void OpenPlace(string which)
            {
                if (_sim.SiteDaysKnown("") < Balance.Sites.MinHistoryDays) return;
                string street = Streets.Where(p => p != _sim.City.Rented && _sim.ParkedSite(p) == null).OrderBy(p => Catalog.Place(p).RentPerNight).First();
                List<string> coming = Surplus();
                // a few days to hire people who can come along
                if (coming.Count < 6 && _waited < 5) { _waited++; return; }
                _waited = 0;
                if (_sim.CityRentReason(street, false, null, coming) != null) return;
                string old = _sim.City.Rented;
                Employee m = _sim.ManagerOf("");
                int need = _sim.CrewNeed("");
                if (!_sim.RentRestaurant(street, false, null, coming)) return;
                if (which == "second") SecondDay = _day; else { ThirdDay = _day; _third = street; }
                Say("opened the " + which + " place in " + street + "; " + m.Name + " manages " + old + " (crew needed " + need + "), " + coming.Count + " people come along");
            }

            // ---------- franchising ----------

            private void Franchises()
            {
                if (_sim.FranchisingLocked) return;
                if (!_sim.State.Franchise.BrandSet)
                {
                    List<string> dishes = _sim.BrandDishes().OrderByDescending(id => Catalog.Item(id).Cuisine == Menu ? 1 : 0).Take(8).ToList();
                    if (_sim.SetBrand(dishes, 0, FranchiseState.Good)) Say("brand set: " + string.Join(", ", dishes));
                }
                foreach (FranchiseSpot spot in FranchiseState.Spots.OrderByDescending(s => s.Factor))
                    if (Cash >= 0 && _sim.SignFranchise(spot.Id))
                    {
                        if (FranchiseDay == 0) FranchiseDay = _day;
                        Say("signed a franchise: " + spot.Id);
                    }
                bool wantStars = !_sim.State.Progress.FranchiseGood && _sim.FranchisesOpen >= Balance.Franchise.GoodCount;
                foreach (Franchise f in _sim.State.Franchise.List.ToList())
                    if ((f.Quality < 3.2 || (wantStars && f.Quality < 4.4)) && Cash > 1000) _sim.VisitFranchise(f.Spot);
            }

            // ---------- the night: team, hours, prices, order ----------

            private void Night(DayReport r)
            {
                if (_sim.State.Sites.MovedTonight) { _movedDay = _day + 1; }
                if (!Restaurant)
                {
                    Evening(_sim, true);
                    Restock(_sim);
                    return;
                }
                foreach (Employee e in _sim.State.Staff.People.ToList())
                    if (!e.IsRelative && e.RaiseAsk > 0) _sim.AcceptRaise(e.Id);
                _sim.SetOpenHour(7);
                Hire();
                StaffParked();
                Floor();
                Roster();
                _sim.SetCloseHour(Casual ? 22 : 24);
                if (!Casual) Prices(r);
                Order(r);
                if (_storyBot) StoryNight();
            }

            private int TeamTarget()
            {
                double hours = Demanded().Sum(x => x.Value.Count);
                int need = (int)Math.Round(hours / 8.0 * _slack);   // a little slack for the resting days
                // about to open another place: hire ahead, so some can come along and it does not start empty-handed
                bool expanding = Cash > 6000 && ((_worldBot && ThirdDay > 0 && _third == null && _sim.SiteCount < _sim.MaxSites) || (_sim.SiteCount == 1 && Chapters >= 4) || (_sim.SiteCount == 2 && Chapters >= Balance.Sites.ThirdChapters && _sim.OwnsHere));
                return Math.Min(need + (expanding ? 6 : 0), _sim.TeamMax);
            }

            private void Hire()
            {
                while (_sim.Staff.Applicants.Count > 0 && Cash > 150)
                {
                    bool wantManager = NeedsManager() && (Candidate() == null || Candidate().Service + Candidate().Charm < 7);
                    Employee best = _sim.Staff.Applicants.OrderByDescending(e => e.Cook + e.Service - e.Wage * 0.5 + (wantManager ? 2 * (e.Charm + e.Service) : 0)).First();
                    bool extra = wantManager && best.Service + best.Charm >= 7 && _sim.TeamCount < _sim.TeamMax;
                    if (_sim.TeamCount >= TeamTarget() && !extra) break;
                    if (!_sim.Hire(best.Id)) break;
                }
            }

            /// <summary>Fill the gaps of the parked places with applicants (hired here, moved there).</summary>
            private void StaffParked()
            {
                foreach (Site s in _sim.ParkedSites.ToList())
                {
                    while (_sim.CrewCount(s.Place) + _sim.CrewOnTheWay(s.Place) < _sim.CrewNeed(s.Place) - 1e-9 && _sim.Staff.Applicants.Count > 0 && Cash > 500)
                    {
                        Employee a = _sim.Staff.Applicants.OrderByDescending(e => e.Cook + e.Service - e.Wage * 0.5).First();
                        if (!_sim.Hire(a.Id)) break;
                        _sim.MoveStaff(a.Id, s.Place);
                    }
                    while (_sim.CrewCount(s.Place) + _sim.CrewOnTheWay(s.Place) < _sim.CrewNeed(s.Place) - 1e-9 && _sim.TeamCount > TeamTarget())
                    {
                        Employee spare = _sim.PeopleAt("").Where(e => !e.IsTemp && !_sim.GoesWithYou(e) && e.Title != Balance.Growth.TitleManager).OrderBy(e => _sim.State.Staff.Schedule.HoursOf(e.Id)).FirstOrDefault();
                        if (spare == null || !_sim.MoveStaff(spare.Id, s.Place)) break;
                    }
                }
            }

            /// <summary>The own building: more dining floor and tables until 50+ seats (painted and placed at midnight / in the morning).</summary>
            private void Floor()
            {
                if (!_sim.OwnsHere) return;
                if (_sim.State.Furniture.SeatCount >= Balance.Lot.GoalSeats + 2) { if (Seats50Day == 0) { Seats50Day = _day; Say("50+ seats (" + _sim.State.Furniture.SeatCount + ")"); } return; }
                if (_shortSeats == 1 && Cash > 5000 && _sim.PaintFloor(FloorTool.Dining, 12.25, -5.75, 15.75, 2.25)) { _shortSeats = 2; Say("dining floor extended east"); }
                else if (_shortSeats == 3 && Cash > 6000 && _sim.PaintFloor(FloorTool.Dining, 3.75, -9.75, 15.75, -6.25)) { _shortSeats = 4; Say("dining floor extended back"); }
            }

            /// <summary>Tables in the own building (needs the shop open: called in the morning).</summary>
            private void LotTables()
            {
                if (!_sim.OwnsHere || _sim.State.Furniture.SeatCount >= Balance.Lot.GoalSeats + 2 || Cash < 2500) return;
                int want = Balance.Lot.GoalSeats + 2;
                for (double z = -9.0; z <= 1.01; z += 2.5)
                    for (double x = 5.0; x <= 15.01; x += 2.5)
                        if (_sim.State.Furniture.SeatCount < want && Cash > 1500) _sim.Place(Catalog.FurnTableSquare, x, z, 0);
                foreach (string id in new[] { Catalog.FurnBooth, Catalog.FurnTableSquare, Catalog.FurnTableClassic, Catalog.FurnBench })
                    for (double z = -9.5; z <= 2.01; z += 0.5)
                        for (double x = 4.0; x <= 15.51; x += 0.5)
                            if (_sim.State.Furniture.SeatCount < want && Cash > 1500) _sim.Place(id, x, z, 0);
                if (_sim.State.Furniture.SeatCount < want && Cash > 1500 && (_shortSeats == 0 || _shortSeats == 2)) _shortSeats++;
            }

            /// <summary>
            /// Which hours each station wants a person, in the order they are filled: both windows all day. No waiters unless WAITERS=n
            /// (1-5 places, all day): measured, table service lost money and stars for this bot.
            /// </summary>
            private List<KeyValuePair<string, List<int>>> Demanded()
            {
                List<KeyValuePair<string, List<int>>> l = new List<KeyValuePair<string, List<int>>>();
                string[] act = _sim.ActiveStations();
                List<int> open = Enumerable.Range(7, 17).ToList();
                foreach (string st in new[] { Stations.Grill, Stations.Counter, Stations.Fryer, Stations.Grill2, Stations.Counter2, Stations.Fryer2 }.Concat(Stations.Waiters.Take(WaiterCount)))
                    if (act.Contains(st)) l.Add(new KeyValuePair<string, List<int>>(st, open));
                return l;
            }

            private void Roster()
            {
                Schedule s = _sim.State.Staff.Schedule;
                foreach (string st in Stations.Every) for (int h = 0; h < Schedule.Hours; h++) if (s.At(st, h) != "") _sim.ClearShift(st, h);
                Employee chosen = NeedsManager() ? Candidate() : null;
                List<Employee> people = _sim.State.Staff.People.Where(e => e.SiteId.Length == 0).ToList();
                foreach (KeyValuePair<string, List<int>> row in Demanded())
                {
                    bool front = row.Key == Stations.Counter || row.Key == Stations.Counter2 || Stations.IsWaiter(row.Key);
                    List<Employee> order = people.OrderByDescending(e => row.Key == Stations.Counter && e == chosen ? 100 : 0)
                        .ThenByDescending(e => e.IsRelative ? -100 : front ? e.Service : e.Cook).ThenBy(e => e.Id, StringComparer.Ordinal).ToList();
                    string last = "";
                    foreach (int h in row.Value)
                    {
                        if (last != "" && _sim.SetShift(row.Key, h, last)) continue;
                        foreach (Employee e in order.OrderBy(e => s.HoursOf(e.Id) == 0 ? 0 : 1))
                            if (_sim.SetShift(row.Key, h, e.Id)) { last = e.Id; break; }
                    }
                }
            }

            /// <summary>Up a step when the line is long, down when quiet; never past the price guests call dear (that costs a star).</summary>
            private void Prices(DayReport r)
            {
                double share = r.LineTooLong / (double)Math.Max(1, r.Served + r.LineTooLong);
                int step = share > 0.20 ? 1 : share < 0.05 ? -1 : 0;
                foreach (MenuItemDef m in Catalog.Items)
                {
                    if (!_sim.OwnsItem(m.Id) || m.OnlyIn != null) continue;
                    double now = _sim.State.Prices.Get(m.Id), fair = m.DefaultPrice;
                    if (now > fair * PriceCap + 1e-9) _sim.StepPrice(m.Id, -1);
                    else if (step > 0 && now + Balance.Menu.PriceStep <= fair * PriceCap + 1e-9) _sim.StepPrice(m.Id, 1);
                    else if (step < 0 && now > fair + 1e-9) _sim.StepPrice(m.Id, -1);
                }
            }

            /// <summary>1.6 days of what the busiest of the last 3 days used, for everything on the menu; more of what ran out.</summary>
            private void Order(DayReport r)
            {
                _sim.ClearOrder();
                Queue<Dictionary<string, int>> past;
                if (!_sold.TryGetValue("", out past)) _sold[""] = past = new Queue<Dictionary<string, int>>();
                past.Enqueue(new Dictionary<string, int>(r.SoldByItem));
                while (past.Count > 3) past.Dequeue();
                Dictionary<string, int> use = new Dictionary<string, int>();
                foreach (MenuItemDef m in Catalog.Items)
                {
                    if (!_sim.OwnsItem(m.Id) || _sim.SwitchedOff(m.Id)) continue;
                    int most = 0, n;
                    foreach (Dictionary<string, int> d in past) if (d.TryGetValue(m.Id, out n)) most = Math.Max(most, n);
                    foreach (string ing in m.Uses ?? new[] { m.Id }) { int u; use.TryGetValue(ing, out u); use[ing] = u + Math.Max(most, 8); }
                }
                foreach (MenuItemDef m in Catalog.Items)   // step 9.5: the first groceries of the city you are in
                    if (_worldBot && m.City != null && _sim.InCity(m.City)) foreach (string ing in m.Uses ?? new[] { m.Id }) if (!use.ContainsKey(ing)) use[ing] = 12;
                Dictionary<string, int> need = new Dictionary<string, int>();
                int coolerNeed = 0;
                foreach (KeyValuePair<string, int> kv in use)
                {
                    string pid = ProductFor(kv.Key);
                    if (pid == null) continue;
                    int left;
                    bool ranOut = r.StockLeft.TryGetValue(kv.Key, out left) && left == 0;
                    int want = (int)Math.Ceiling(kv.Value * (ranOut ? 2.2 : 1.6)) - _sim.State.Stock.Qty(kv.Key);
                    if (want <= 0) continue;
                    need[pid] = want;
                    if (Simulation.UsesCooler(kv.Key)) coolerNeed += want;
                }
                int room = _sim.CoolerSize - _sim.State.Stock.CoolerUsed(2) - _sim.OrderCoolerPortions();
                double scale = coolerNeed > room ? Math.Max(0, room) / (double)coolerNeed : 1.0;
                foreach (KeyValuePair<string, int> kv in need.OrderBy(k => k.Value))
                {
                    ProductDef p = Catalog.Product(kv.Key);
                    double n = Simulation.UsesCooler(p.ItemId) ? kv.Value * scale : kv.Value;
                    int packs = (int)Math.Ceiling(n / p.Portions - 0.25);
                    if (packs <= 0) continue;
                    _sim.SetPacks(p.Id, packs);
                    while (_sim.OrderTotal() > Cash && _sim.PacksOrdered(p.Id) > 0) _sim.AddPacks(p.Id, -1);
                }
            }

            private static string ProductFor(string item)
            {
                if (item == Catalog.HotDog) return "bulk_hotdog";
                if (item == Catalog.Soda) return "bulk_soda";
                if (item == Catalog.Fries) return "bulk_fries";
                if (item == Catalog.Burger) return "butcher_burger";
                if (item == Catalog.Lemonade) return "farm_lemons";
                string p;
                if (IngredientProduct.TryGetValue(item, out p)) return p;
                ProductDef q = _worldBot ? Catalog.Products.FirstOrDefault(x => x.ItemId == item) : null;
                return q == null ? null : q.Id;
            }

            // ---------- numbers ----------

            private void Record(DayReport r)
            {
                double parked = 0, ownedUpkeep = 0;
                foreach (SiteRow row in r.Sites) { parked += row.Net - row.FromCredit; if (row.Owned) ownedUpkeep += row.Rent; }
                EmpireRow x = new EmpireRow
                {
                    Here = _sim.City.Here, Away = r.Sites.Select(s => new KeyValuePair<string, double>(s.Place, s.Net)).ToList(),
                    Day = _day, Served = r.Served, Cash = Cash, Rating = r.AverageRating, Parked = parked, Fees = r.FranchiseFees,
                    Visits = _visitsToday(), OneTime = r.AdsAndEquipment + r.Property + r.FranchiseSigned,
                    Active = r.Sales - r.AppFees - r.StockUsedAtCost - r.SpoiledCost - r.Wages - r.Rent - (r.Upkeep - ownedUpkeep)
                };
                Rows.Add(x);
                foreach (SiteRow w in r.Sites) if (w.Open) x.Parts.Add(new[] { w.Sales, w.Food + w.FromCredit, w.Wages, w.Rent, _sim.CrewCount(w.Place), _sim.CrewNeed(w.Place), _sim.PeopleAt(w.Place).Count, _sim.PeopleAt(w.Place).Average(e => e.Wage), (int)_sim.Season }); else x.Parts.Add(null);
                x.Sales = r.Sales; x.Wages = r.Wages;
                for (int c = 1; c <= Chapters; c++) if (ChapterDay[c] == 0) { ChapterDay[c] = _day; Say("chapter " + c + " done (cash " + Num(Cash) + ")"); }
                if (ChapterDay[5] > 0 && _day > ChapterDay[5])
                {
                    DaysAfter5++;
                    if (x.Operating < 0) LossDays++;
                    LowestCash = Math.Min(LowestCash, Cash);
                }
                if (Seats50Day == 0 && _sim.OwnSeats >= Balance.Lot.GoalSeats) { Seats50Day = _day; Say("50+ seats (" + _sim.OwnSeats + ")"); }
                if (_trace)
                    Console.WriteLine("d" + _day + " " + (_sim.City.HasLease ? _sim.City.Here + (_sim.OwnsHere ? "(own)" : "") : "stand") + " cash " + Num(Cash) + " served " + r.Served + " sales " + Num(r.Sales) + " food " + Num(r.StockUsedAtCost)
                        + " wages " + Num(r.Wages) + " rent " + Num(r.Rent + r.Upkeep) + " rating " + r.AverageRating.ToString("0.00") + " soldout " + r.SoldOut + " tooLong " + r.LineTooLong + " left " + r.LeftInLine + " groups " + r.TableGroups + "/noTable " + r.GroupsNoTable + "/gaveUp " + r.GroupsGaveUp + " w2 " + r.Window2Served + " stars " + string.Join("", Enumerable.Range(1,5).Select(k => r.StarCounts[k] + ",")) + " tiles " + r.TilesWalked + " team " + _sim.TeamCount + "/" + _sim.TeamMax
                        + " crew " + (_sim.City.HasLease ? _sim.CrewNeed("") : 0) + " | seats " + _sim.State.Furniture.SeatCount + " spoiled " + Num(r.SpoiledCost) + " parked " + string.Join(" ", r.Sites.Select(s => s.Place + ":" + Num(s.Net) + "(crew " + _sim.CrewCount(s.Place) + "/" + _sim.CrewNeed(s.Place) + ",sales " + Num(s.Sales) + ",r " + s.Rating.ToString("0.0") + ")"))
                        + " fr " + string.Join(",", _sim.State.Franchise.List.Select(f => f.Quality.ToString("0.0"))) + " grade " + _sim.State.Inspector.Grade + " clean " + Num(_sim.Cleanliness) + " known " + _sim.State.MenuMix.Label + " ch " + Chapters + " factor " + (_sim.State.Sites.Active.Count > 0 ? _sim.State.Sites.Active[_sim.State.Sites.Active.Count - 1].Factor.ToString("0.00") : "-"));
            }

            private double _visitsToday()
            {
                return _sim.State.Franchise.List.Count(f => f.LastVisit == _day) * Balance.Franchise.VisitPrice;
            }

            public double GrowthInDays()
            {
                if (Rows.Count <= 60) return 0;
                List<EmpireRow> last = Rows.Skip(Rows.Count - 60).ToList();
                double profit = last.Average(r => r.Operating);
                return profit <= 0 ? 0 : (last[last.Count - 1].Cash - Rows[Rows.Count - 61].Cash) / profit;
            }

            private void Report()
            {
                Out.AppendLine("  chapters done on day: " + string.Join(", ", Enumerable.Range(1, 8).Select(c => c + ":" + (ChapterDay[c] == 0 ? "-" : ChapterDay[c].ToString()))));
                Out.AppendLine("  second place day " + Day(SecondDay) + ", first lot day " + Day(LotDay) + ", third place day " + Day(ThirdDay) + ", first franchise day " + Day(FranchiseDay) + ", 50 seats day " + Day(Seats50Day));
                Out.AppendLine("  days      cash  profit/day: active  parked  franchise fees  visits | one-time/day  served/day  rating");
                for (int i = 0; i < Rows.Count; i += 10)
                {
                    List<EmpireRow> b = Rows.Skip(i).Take(10).ToList();
                    Out.AppendLine("  " + (b[0].Day + "-" + b[b.Count - 1].Day).PadRight(8) + Num(b[b.Count - 1].Cash).PadLeft(6) + Num(b.Average(r => r.Active)).PadLeft(20) + Num(b.Average(r => r.Parked)).PadLeft(8)
                        + Num(b.Average(r => r.Fees)).PadLeft(16) + Num(b.Average(r => r.Visits)).PadLeft(8) + " |" + Num(b.Average(r => r.OneTime)).PadLeft(13) + Num(b.Average(r => r.Served)).PadLeft(12)
                        + (b.Any(r => r.Rating > 0) ? b.Where(r => r.Rating > 0).Average(r => r.Rating) : 0).ToString("0.00").PadLeft(8));
                }
                Out.AppendLine("  after ch5: loss days " + LossDays + " of " + DaysAfter5 + ", lowest cash " + (DaysAfter5 > 0 ? Num(LowestCash) : "-")
                    + "; cash growth in the last 60 days = " + GrowthInDays().ToString("0.0") + " days of profit; lifetime served " + _sim.State.LifetimeServed + "; best day " + _sim.State.BestDayServed);
                for (int c = Chapters; c < ProgressCatalog.Chapters.Length; c++)
                {
                    ChapterDef ch = ProgressCatalog.Chapters[c];
                    Out.AppendLine("  not reached: chapter " + (c + 1) + " " + ch.Name + ": " + string.Join(", ", ch.Goals.Select(g => g.Id + " " + Num(Math.Min(g.Value(_sim), g.Target)) + "/" + Num(g.Target) + (g.Value(_sim) >= g.Target ? " (ok)" : ""))));
                }
            }

            private static string Day(int d) { return d == 0 ? "-" : d.ToString(); }
        }
    }
}
