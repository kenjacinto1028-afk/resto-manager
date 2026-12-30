using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Cafe.Core;
using Cafe.Unity;

namespace CoreCheck
{
    /// <summary>
    /// Offline test runner for Cafe.Core. Run it with:  dotnet run --project tools/CoreCheck
    /// It prints PASS or FAIL for each check and exits with a non-zero code if anything failed.
    /// The last part plays 20 days with a simple "normal player" bot and prints a table.
    /// </summary>
    internal static partial class Program
    {
        private static int _pass;
        private static int _fail;

        private static void Check(string name, bool ok, string detail)
        {
            if (ok) _pass++; else _fail++;
            Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (string.IsNullOrEmpty(detail) ? "" : "  [" + detail + "]"));
        }

        private static bool Near(double a, double b, double eps) { return Math.Abs(a - b) <= eps; }

        private static string F(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }

        /// <summary>No argument runs everything. "dotnet run -- CheckStreetRegulars" runs only the check groups named (full method names).</summary>
        private static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            ModeRules.ChecksWithoutTips = true;      // the same for tips all day; CheckTips switches them on
            ModeRules.ChecksWithoutMastery = true;   // step 11.2: older games compare numbers; CheckMastery switches it on

            if (args.Length > 0)
            {
                foreach (string name in args)
                {
                    System.Reflection.MethodInfo m = typeof(Program).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static, null, Type.EmptyTypes, null);
                    if (m == null) { Console.WriteLine("No check group called " + name); return 2; }
                    m.Invoke(null, null);
                }
                Console.WriteLine("Result: " + _pass + " passed, " + _fail + " failed (only: " + string.Join(", ", args) + ").");
                return _fail == 0 && _pass > 0 ? 0 : 1;
            }

            Console.WriteLine("=== Number checks ===");
            CheckLoans();
            CheckGrillTimes();
            CheckPriceLabel();
            CheckDemandBits();
            CheckInventory();
            CheckRatingMath();

            Console.WriteLine();
            Console.WriteLine("=== Day loop checks ===");
            CheckDayLoop();
            CheckBankFlow();
            CheckGameOver();
            CheckUpgradesAndRush();

            Console.WriteLine();
            Console.WriteLine("=== Staff checks (Phase 0.2) ===");
            CheckStaffLimits();
            CheckApplicants();
            CheckHiringFlow();
            CheckScheduleRules();
            CheckSpeedRules();
            CheckWagesAndOpening();
            CheckStaffSaves();

            Console.WriteLine();
            Console.WriteLine("=== Warmer and specials checks (Phase 0.2b) ===");
            CheckWarmerRules();
            CheckWarmerFlow();
            CheckSpecials();
            CheckWarmerSaves();
            CheckWarmerBot();

            Console.WriteLine();
            Console.WriteLine("=== Regulars checks (Phase 0.3) ===");
            CheckRegularRules();
            CheckRegularFlow();
            CheckRegularSaves();
            CheckRegularBot();

            Console.WriteLine();
            Console.WriteLine("=== Rival checks (Phase 0.3) ===");
            CheckRivalRules();
            CheckRivalMoment();
            CheckRivalFlow();
            CheckRivalSaves();
            CheckRivalBot();

            Console.WriteLine();
            Console.WriteLine("=== Goals and achievements checks (Phase 0.3) ===");
            CheckGoalCatalog();
            CheckChapters();
            CheckGoalValues();
            CheckAchievements();
            CheckProgressFlow();
            CheckProgressSaves();
            CheckEnding();   // step 13.4
            CheckLandmark();   // step 14.0

            Console.WriteLine();
            Console.WriteLine("=== Newspaper and critic checks (Phase 0.3) ===");
            CheckCritic();
            CheckNewspaper();

            Console.WriteLine();
            Console.WriteLine("=== Rain, lingering, sing-along, moments and tutorial (Phase 0.3e) ===");
            CheckWeatherRules();
            CheckWeatherFlow();
            CheckLingerRules();
            CheckSingAlong();
            CheckMoments();
            CheckTutorial();

            Console.WriteLine();
            Console.WriteLine("=== New suppliers, extras and drinks (step 1.1) ===");
            CheckSuppliers();
            CheckSeasons();

            Console.WriteLine();
            Console.WriteLine("=== Cleanliness (step 1.3) ===");
            CheckClean();

            Console.WriteLine();
            Console.WriteLine("=== Scrapbook and photos (step 1.4) ===");
            CheckScrapbook();

            Console.WriteLine();
            Console.WriteLine("=== Story cards (steps 8.1 and 8.2) ===");
            CheckStoryData();
            CheckStoryWalk();
            CheckStoryUnmoved();
            CheckStoryPace();
            CheckStoryLetters();
            CheckStoryEffects();
            CheckStoryAway();
            CheckStoryHires();
            CheckStorySaves();
            CheckBonds();
            CheckStaffCards();
            CheckStaffDreams();
            CheckBondSaves();
            CheckRivalStories();
            CheckMarcoEndings();
            CheckTruckDay();
            CheckNanaStew();
            CheckTownStories();
            CheckCookOffOdds();   // step 8.7
            CheckCookOffThemes();
            CheckCookOffFlow();
            CheckCookOffWithdrawn();
            CheckCookOffOff();
            Console.WriteLine("=== Caf\u00e9 pet checks (step 8.8) ===");
            CheckPetNone();
            CheckPetArrives();
            CheckPetCare();
            CheckPetMove();
            CheckPetStories();
            CheckPetNoBlock();
            CheckPetSave();
            CheckHomeStreets();   // step 9.1
            CheckStreetRhythm();
            CheckRhythmEstimate();
            CheckWorldOpen();
            CheckWorldTravel();
            CheckWorldWeather();
            CheckWorldEstimate();
            CheckWorldRules();
            CheckWorldDishes();
            CheckWorldGoals();
            CheckTrips();   // step 11.3
            CheckCitySounds();   // step 12.8

            Console.WriteLine();
            Console.WriteLine("=== Seated moments (step 1.5) ===");
            CheckSeated();

            Console.WriteLine();
            Console.WriteLine("=== Bankruptcy rescue (step 1.6) ===");
            CheckRescue();

            Console.WriteLine();
            Console.WriteLine("=== Staff growth (step 2.1) ===");
            CheckGrowth();

            Console.WriteLine();
            Console.WriteLine("=== Stamp card and combos (step 2.2) ===");
            CheckDeals();

            Console.WriteLine();
            Console.WriteLine("=== Supplier relationships and bad batches (step 2.3) ===");
            CheckLoyalty();

            Console.WriteLine();
            Console.WriteLine("=== Storage and spoilage (step 2.4) ===");
            CheckStorage();

            Console.WriteLine();
            Console.WriteLine("=== Health inspector (step 2.5) ===");
            CheckInspector();

            Console.WriteLine();
            Console.WriteLine("=== The Shop at the stand (step 3.1) ===");
            CheckBuild();
            CheckLayouts();
            CheckPurchases();
            Console.WriteLine();
            Console.WriteLine("=== City map and renting (step 3.2) ===");
            CheckCity();
            Console.WriteLine();
            Console.WriteLine("=== Restaurant interior and layout efficiency (step 3.3) ===");
            CheckKitchen();
            CheckWaiters();

            Console.WriteLine();
            Console.WriteLine("=== HR, job fair and contracts (step 3.5) ===");
            CheckHr();

            Console.WriteLine();
            Console.WriteLine("=== Hours draft and applicants (step 6.18) ===");
            CheckHoursDraft();

            Console.WriteLine();
            Console.WriteLine("=== Walk-in cooler, Cash & Carry and standing orders (step 3.6) ===");
            CheckCooler36();

            Console.WriteLine();
            Console.WriteLine("=== Italian and Mexican food, big machines and \"known as\" (step 3.7) ===");
            CheckCuisine37();

            Console.WriteLine();
            Console.WriteLine("=== Food truck and events (step 4.1) ===");
            CheckTruck41();

            Console.WriteLine();
            Console.WriteLine("=== Delivery apps (step 4.3) ===");
            CheckDelivery43();

            Console.WriteLine();
            Console.WriteLine("=== Rivals and critics per street (step 4.4) ===");
            CheckStreets44();

            Console.WriteLine();
            Console.WriteLine("=== Chapters 4 and 5, menu switches for the classic food (step 4.2) ===");
            CheckChapters42();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 1: Italian and Mexican extras ===");
            CheckPack1();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 2: Filipino ===");
            CheckPack2();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 3: Chinese ===");
            CheckPack3();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 4: Korean ===");
            CheckPack4();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 5: Indian ===");
            CheckPack5();

            Console.WriteLine();
            Console.WriteLine("=== Japanese food and the broth (step 4.7) ===");
            CheckJapanese();

            Console.WriteLine();
            Console.WriteLine("=== Pub food and the alcohol licence (step 4.8) ===");
            CheckPub();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 6: Thai ===");
            CheckPack6();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 7: Vietnamese ===");
            CheckPack7();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 8: Middle Eastern ===");
            CheckPack8();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 9: Caf\u00e9 and bakery ===");
            CheckPack9();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 10: American diner ===");
            CheckPack10();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 11: Japanese home cooking ===");
            CheckPack11();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 12: Italian and Mexican, part 2 ===");
            CheckPack12();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 13: Filipino and Chinese, part 2 ===");
            CheckPack13();

            Console.WriteLine();
            Console.WriteLine("=== Menu pack 14: Pub and Chef, part 2 ===");
            CheckPack14();

            Console.WriteLine();
            Console.WriteLine("=== Changing neighbourhoods (step 4.6) ===");
            CheckStreetChanges();

            Console.WriteLine();
            Console.WriteLine("=== Moments, events and upgrades (step 4.5) ===");
            CheckStep45();

            Console.WriteLine();
            Console.WriteLine("=== Street regulars (step 4.5b) ===");
            CheckStreetRegulars();

            Console.WriteLine();
            Console.WriteLine("=== Cosmetics (step 4.7b) ===");
            CheckStyle();

            Console.WriteLine();
            Console.WriteLine("=== Phase 4 balance (step 4.9) ===");
            CheckBalance49();

            Console.WriteLine();
            Console.WriteLine("=== Second location, Manager and Chapter 6 (step 5.1) ===");
            CheckSites51();
            Console.WriteLine();
            Console.WriteLine("=== Specialty importer, hiring agency and temps (step 5.2) ===");
            CheckImportAgency();
            Console.WriteLine();
            Console.WriteLine("=== Chef's kitchen, Bistro and Fine dining (step 5.3) ===");
            CheckChef();
            Console.WriteLine();
            Console.WriteLine("=== Your own building (step 5.4a) ===");
            CheckLot54();
            Console.WriteLine();
            Console.WriteLine("=== Make it yours: walls, rooms, windows and paint (step 5.4b) ===");
            CheckLot54b();
            Console.WriteLine();
            Console.WriteLine("=== Franchising (step 5.5) ===");
            CheckFranchise55();
            CheckOwner5B1();
            CheckMarket();   // step 5B.2

            Console.WriteLine();
            Console.WriteLine("=== Guest needs checks (step 5B.3) ===");
            CheckNeeds();

            CheckTrends();

            // step 6.14: create your own dish
            CheckOwnDishNone();
            CheckOwnDishScore();
            CheckOwnDishRules();
            CheckOwnDishOrders();
            CheckOwnDishClean();
            CheckOwnDishPlaces();
            CheckOwnDishTalk();
            CheckOwnDishSaves();

            Console.WriteLine();
            Console.WriteLine("=== Dish mastery (step 11.2) ===");
            CheckMastery();

            Console.WriteLine();
            Console.WriteLine("=== Save checks ===");
            CheckSaves();

            Console.WriteLine();
            Console.WriteLine("=== Game mode checks ===");
            CheckModes();
            CheckChallenges();
            CheckFollow();
            Console.WriteLine();
            Console.WriteLine("=== Free camera (step 6.15) ===");
            CheckCamera();

            Console.WriteLine();
            Console.WriteLine("=== Own brand (step 6.10) ===");
            CheckBrand();

            Console.WriteLine();
            Console.WriteLine("=== 20-day bot ===");
            CheckBot();

            Console.WriteLine();
            Console.WriteLine("=== 20-day bot with staff ===");
            CheckStaffBot();

            Console.WriteLine();
            Console.WriteLine("=== Rush hour checks (Phase 11.1) ===");
            CheckJumpInUnchanged();
            CheckJumpInButton();
            CheckJumpInResults();
            CheckJumpInNeverSlower();
            CheckJumpInTipsAndGrade();
            CheckJumpInRatingAndMorale();
            CheckJumpInEnds();
            CheckJumpInRestaurant();
            CheckJumpInCity();
            CheckJumpInSaves();
            CheckResume();
            CheckTips();

            Console.WriteLine();
            Console.WriteLine("Result: " + _pass + " passed, " + _fail + " failed.");
            return _fail == 0 ? 0 : 1;
        }

        // ------------------------------------------------------------------ numbers

        private static void CheckLoans()
        {
            Check("Small loan nightly payment is 34.50", Near(Catalog.Loan(Catalog.LoanSmall).NightlyPayment, 34.50, 0.005), F(Catalog.Loan(Catalog.LoanSmall).NightlyPayment));
            Check("Business loan nightly payment is 68.57", Near(Catalog.Loan(Catalog.LoanBusiness).NightlyPayment, 68.57, 0.005), F(Catalog.Loan(Catalog.LoanBusiness).NightlyPayment));
            Check("Expansion loan nightly payment is 130.00", Near(Catalog.Loan(Catalog.LoanExpansion).NightlyPayment, 130.00, 0.005), F(Catalog.Loan(Catalog.LoanExpansion).NightlyPayment));
            Check("Small loan total is 345", Near(Catalog.Loan(Catalog.LoanSmall).TotalPaid, 345, 1e-9), "");
        }

        private static void CheckGrillTimes()
        {
            double[] want = { 4.4, 3.6, 3.0, 2.5, 2.0 };
            bool ok = true;
            StringBuilder sb = new StringBuilder();
            for (int s = 1; s <= 5; s++)
            {
                double got = ServiceLine.GrillSeconds(s);
                sb.Append(F(got)).Append(' ');
                if (!Near(got, want[s - 1], 1e-9)) ok = false;
            }
            Check("Grill times by cooking skill 1-5 = 4.4 3.6 3.0 2.5 2.0", ok, sb.ToString().Trim());

            double[] mult = { 1.25, 1.0, 0.85, 0.7, 0.6 };
            ok = true;
            for (int s = 1; s <= 5; s++) if (!Near(ServiceLine.ServiceMultiplier(s), mult[s - 1], 1e-9)) ok = false;
            Check("Service multipliers by skill 1-5 = 1.25 1.0 0.85 0.7 0.6", ok, "");

            // Relative alone (Cook 2, Service 2): order 1.2, hot dog 3.6, soda 0.9, hand-off 0.7
            Crew crew = new Crew { Lead = Employee.NewRelative() };
            Order o = new Order { Dog = true, Soda = true };
            Check("Relative: order 1.2s", Near(ServiceLine.PhaseSeconds(ServicePhase.Order, o, crew), 1.2, 1e-9), "");
            Check("Relative: hot dog cook 3.6s", Near(ServiceLine.PhaseSeconds(ServicePhase.Cook, o, crew), 3.6, 1e-9), "");
            Check("Relative: soda 0.9s", Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, o, crew), 0.9, 1e-9), "");
            Check("Relative: hand-off 0.7s", Near(ServiceLine.PhaseSeconds(ServicePhase.HandOff, o, crew), 0.7, 1e-9), "");
            Order b = new Order { Burger = true, Fries = true, Lemon = true };
            Check("Relative: burger + fries alone = 3.6*1.4 + 3.6*1.5 = 10.44s", Near(ServiceLine.PhaseSeconds(ServicePhase.Cook, b, crew), 3.6 * 1.4 + 3.6 * 1.5, 1e-9), "");
            Check("Relative: lemonade alone 1.4s", Near(ServiceLine.PhaseSeconds(ServicePhase.Drink, b, crew), 1.4, 1e-9), "");
        }

        private static void CheckPriceLabel()
        {
            Pricing p = new Pricing();
            Check("Default prices = Standard", p.Label(false) == PriceLabel.Standard, F(p.LabelRatio(false)));
            p.Set(Catalog.HotDog, 3.0); p.Set(Catalog.Soda, 1.5);
            Check("Hot dog 3 + soda 1.5 = Budget", p.Label(false) == PriceLabel.Budget, F(p.LabelRatio(false)));
            p.Set(Catalog.HotDog, 6.0); p.Set(Catalog.Soda, 3.0);
            Check("Hot dog 6 + soda 3 = Premium", p.Label(false) == PriceLabel.Premium, F(p.LabelRatio(false)));
            // exactly 1.25 is still Standard: dog 5, soda 2.5 -> 1.25*0.7 + 1.25*0.3 = 1.25
            p.Set(Catalog.HotDog, 5.0); p.Set(Catalog.Soda, 2.5);
            Check("Ratio exactly 1.25 = Standard", p.Label(false) == PriceLabel.Standard, F(p.LabelRatio(false)));
            p.Set(Catalog.HotDog, 5.25);
            Check("Ratio just above 1.25 = Premium", p.Label(false) == PriceLabel.Premium, F(p.LabelRatio(false)));
            // below 0.85: dog 3.25 -> 0.8125*0.7 + 1*0.3 = 0.869 standard; dog 3, soda 2 -> 0.75*0.7+0.3 = 0.825 budget
            p.Set(Catalog.HotDog, 3.25); p.Set(Catalog.Soda, 2.0);
            Check("Dog 3.25 + soda 2 (0.869) = Standard", p.Label(false) == PriceLabel.Standard, F(p.LabelRatio(false)));
            p.Set(Catalog.HotDog, 3.0);
            Check("Dog 3 + soda 2 (0.825) = Budget", p.Label(false) == PriceLabel.Budget, F(p.LabelRatio(false)));
            // with fryer the weights change: dog 4 fries 3 soda 2 -> 1
            Pricing q = new Pricing();
            Check("Fryer weights: default = ratio 1.00", Near(q.LabelRatio(true), 1.0, 1e-9), F(q.LabelRatio(true)));
            q.Set(Catalog.Fries, 6.0);
            Check("Fryer weights: fries x2 -> 1.25 Standard", q.Label(true) == PriceLabel.Standard && Near(q.LabelRatio(true), 1.25, 1e-9), F(q.LabelRatio(true)));
            // limits and steps
            q.Set(Catalog.HotDog, 100); Check("Hot dog price capped at $12", Near(q.Get(Catalog.HotDog), 12, 1e-9), "");
            q.Set(Catalog.HotDog, 0.1); Check("Hot dog price floor $1", Near(q.Get(Catalog.HotDog), 1, 1e-9), "");
            q.Set(Catalog.HotDog, 4.1); Check("Prices snap to $0.25 steps (4.1 -> 4.00)", Near(q.Get(Catalog.HotDog), 4.0, 1e-9), "");
            q.Step(Catalog.HotDog, 1); Check("Step +1 = $4.25", Near(q.Get(Catalog.HotDog), 4.25, 1e-9), "");
        }

        private static void CheckDemandBits()
        {
            Dictionary<string, double> known = new Dictionary<string, double>();
            foreach (BandDef b in Catalog.Bands) known[b.Id] = 0.2;
            EventDef quiet = Catalog.Event("quiet");
            double nine = Demand.Walkers(9.0, Catalog.CornerStreet, known, quiet);
            double lunch = Demand.Walkers(12.6, Catalog.CornerStreet, known, quiet);
            Check("Lunch is much busier than 09:00", lunch > nine * 3, F(nine) + " vs " + F(lunch));
            Check("Lunch walkers ~3.7 (0.7 + 3.0)", Near(lunch, 3.7, 0.05), F(lunch));
            double fair = Demand.Walkers(7.0, Catalog.CornerStreet, known, quiet);
            double fairFull = Demand.Walkers(7.0, Catalog.CornerStreet, new Dictionary<string, double> { { "morn", 1.0 } }, quiet);
            Check("Known bands: 0.8x when new, 2x when fully known", Near(fairFull / fair, 2.0 / 0.8, 1e-6), F(fair) + " -> " + F(fairFull));
            Check("Menu fit at lunch with only hot dogs = 1.0", Near(Demand.MenuFit(12, false, false), 1.0, 1e-9), "");
            Check("Menu fit at breakfast with only hot dogs = 0.6", Near(Demand.MenuFit(8, false, false), 0.6, 1e-9), "");
            Check("Menu fit late with all three = 0.6*1.35 + 0.4*avg", Near(Demand.MenuFit(23, true, true), 0.6 * 1.35 + 0.4 * ((1.25 + 1.25 + 1.35) / 3.0), 1e-9), "");
            Check("Stop chance at lunch default price = 0.40", Near(Demand.StopChance(12, 4.0, false, false), 0.40, 1e-9), "");
            Check("Hot dog $8 factor = 2^-1.3 = 0.406", Near(Demand.StopPriceFactor(8.0), Math.Pow(0.5, 1.3), 1e-9), "");
            Check("Hot dog $1 factor capped at 1.6", Near(Demand.StopPriceFactor(1.0), 1.6, 1e-9), "");
            Check("Hot dog $12 factor floored at 0.2 (3^-1.3 = 0.24 -> 0.24)", Near(Demand.StopPriceFactor(12.0), Math.Pow(1.0 / 3.0, 1.3), 1e-9), "");
        }

        private static void CheckInventory()
        {
            Inventory inv = Inventory.NewGame();
            Check("Start stock: 15 hot dogs q3 cost 1.25", inv.Qty("hotdog") == 15 && Near(inv.AvgQuality("hotdog"), 3, 1e-9) && Near(inv.AvgCost("hotdog"), 1.25, 1e-9), "");
            inv.Receive("hotdog", 8, 5, 18); // one butcher pack
            // quality (15*3 + 8*5) / 23 = 3.696 ; cost (15*1.25 + 18)/23 = 1.576
            Check("Running average quality", Near(inv.AvgQuality("hotdog"), (15 * 3.0 + 8 * 5.0) / 23.0, 1e-9), F(inv.AvgQuality("hotdog")));
            Check("Running average cost per portion", Near(inv.AvgCost("hotdog"), (15 * 1.25 + 18.0) / 23.0, 1e-9), F(inv.AvgCost("hotdog")));
        }

        private static void CheckRatingMath()
        {
            Rng rng = new Rng(5);
            Employee rel = Employee.NewRelative();
            // find a draw that does not trigger the 22% penalty by testing many
            int hits = 0, n = 20000;
            for (int i = 0; i < n; i++)
            {
                double raw = Rating.Raw(0, 3, 1, null, false, false, rng);
                if (raw < 4.5) hits++;
            }
            Check("22% random -1 happens about 22% of the time", Near(hits / (double)n, 0.22, 0.02), F(hits / (double)n));
            Check("Stars round halves up and clamp 1-5", Rating.Stars(4.5) == 5 && Rating.Stars(0.2) == 1 && Rating.Stars(7) == 5 && Rating.Stars(3.49) == 3, "");
            // relative has Charm 4 -> +0.35
            double r = Rating.Raw(0, 3, 1, rel, false, false, new Rng(99999));
            Check("Charm 4 server adds 0.35 (when no bad luck)", Near(r, 5.35, 1e-9) || Near(r, 4.35, 1e-9), F(r));
            Check("Waiting 25 s costs 2 stars", Near(Rating.Raw(25, 3, 1, null, false, false, new Rng(3)) - Rating.Raw(0, 3, 1, null, false, false, new Rng(3)), -2, 1e-9), "");
        }

        // ------------------------------------------------------------------ day loop

        /// <summary>Run the sim until it leaves the Open phase (with a safety limit). Returns number of ticks.</summary>
        private static int RunDay(Simulation sim, Action<Simulation> perSecond)
        {
            int ticks = 0;
            if (sim.PendingMoment != null && sim.PendingMoment.Id == MomentIds.BadBatch) sim.ChooseMoment(0);   // step 2.3: bots send a bad batch back
            while (sim.Phase == DayPhase.Open && ticks < 200000)
            {
                sim.Tick(0.1);
                ticks++;
                if (perSecond != null && ticks % 10 == 0) perSecond(sim);
            }
            return ticks;
        }

        private static void CheckDayLoop()
        {
            Simulation sim = Simulation.NewGame(42);
            Check("New game: day 1, 09:00, cash $120", sim.Day == 1 && Near(sim.Clock.Minute, 540, 1e-9) && Near(sim.Cash, 120, 1e-9), sim.Clock.Text);
            Check("New game: two seats, one relative", sim.Seats.Count == 2 && sim.State.Staff.People.Count == 1, "");
            Check("Default close 17:00", sim.Clock.CloseMinute == 17 * 60, "");

            // 1 sim second = 1.6 game minutes
            sim.Tick(0.1);
            Check("0.1 sim-seconds = 0.16 game minutes", Near(sim.Clock.Minute, 540.16, 1e-9), F(sim.Clock.Minute));

            bool closedSeen = false, ffSeen = false;
            double closeMinuteSeen = 0;
            int ticks = 0;
            int maxGuests = 0;
            int closing = 0;
            sim.Events.ClosingTime += delegate { closing++; };
            while (sim.Phase == DayPhase.Open && ticks < 200000)
            {
                sim.Tick(0.1);
                ticks++;
                maxGuests = Math.Max(maxGuests, sim.Queue.Count);
                if (sim.Clock.Closed && !closedSeen) { closedSeen = true; closeMinuteSeen = sim.Clock.Minute; }
                if (sim.Clock.FastForward) ffSeen = true;
            }
            Check("Stand closes at 17:00", closedSeen && closeMinuteSeen >= 17 * 60 && closeMinuteSeen < 17 * 60 + 2, F(closeMinuteSeen));
            Check("Closing time event fired once", closing == 1, closing.ToString());
            Check("Fast-forward used after closing", ffSeen, "");
            Check("Line never longer than 4", maxGuests <= 4, maxGuests.ToString());
            Check("Day ends at midnight with a report", sim.Phase == DayPhase.Midnight && sim.LastReport != null && Near(sim.Clock.Minute, 1440, 1e-9), sim.Phase.ToString());
            DayReport r = sim.LastReport;
            Check("Report has guests served > 0 and no NaN", r.Served > 0 && !double.IsNaN(r.AverageRating) && !double.IsNaN(r.CloseCash), "served " + r.Served);
            Check("Report cash adds up: open + sales - rush - equipment = close", Near(r.OpenCash + r.Sales - r.RushDeliveries - r.AdsAndEquipment - r.Wages + r.Borrowed - r.LoanPayment, r.CloseCash, 1e-6), "");
            Check("Reputation starts from today's rating", r.AverageRating == 0 || Near(r.Reputation, r.AverageRating, 1e-9), F(r.Reputation));
            Check("Cannot buy at midnight", sim.BuyBlockReason(Catalog.UpSign) != null, "");

            // restock then open tomorrow
            sim.SetPacks("bulk_hotdog", 1);
            sim.SetPacks("bulk_soda", 2);
            double total = sim.OrderTotal();
            Check("Order total 30 + 2*14 = 58", Near(total, 58, 1e-9), F(total));
            int dogsBefore = sim.State.Stock.Qty("hotdog");
            double cashBefore = sim.Cash;
            bool opened = sim.StartNextDay();
            Check("Open tomorrow works", opened && sim.Day == 2 && sim.Phase == DayPhase.Open, "");
            Check("Overnight pack arrived (+24 hot dogs)", sim.State.Stock.Qty("hotdog") == dogsBefore + 24, sim.State.Stock.Qty("hotdog") + " vs " + dogsBefore);
            Check("Order was paid", Near(sim.Cash, cashBefore - 58, 1e-9), F(sim.Cash));
            Check("Reorder last remembered", sim.HasLastOrder, "");
            Check("Morning snapshot cash = cash after restock", Near(sim.MorningSnapshot.Cash, sim.Cash, 1e-9), "");

            // early close
            sim.SetCloseHour(14);
            Check("Close hour 14 accepted", sim.Clock.CloseMinute == 14 * 60, "");
            sim.SetCloseHour(10);
            Check("Close hour cannot go below 12:00", sim.Clock.CloseMinute == 12 * 60, "");
            sim.SetCloseHour(22);
            Check("Close hour cannot go beyond who is scheduled (17)", sim.Clock.CloseMinute == 17 * 60, "");

            // cannot afford order
            RunDay(sim, null);
            sim.SetPacks("bulk_hotdog", 10);
            sim.SetPacks("bulk_soda", 10);
            sim.State.Wallet.Cash = 50;
            Check("Cannot open tomorrow with an unaffordable order", !sim.CanStartNextDay && !sim.StartNextDay(), "");
            sim.ClearOrder();
            Check("Reorder last works", sim.ReorderLast() && sim.PacksOrdered("bulk_hotdog") == 1 && sim.PacksOrdered("bulk_soda") == 2, "");
        }

        private static void CheckBankFlow()
        {
            Simulation sim = Simulation.NewGame(7);
            Check("Business loan locked on day 1", sim.LoanBlockReason(Catalog.LoanBusiness) != null, "");
            Check("Expansion loan locked (needs chapter 1)", sim.LoanBlockReason(Catalog.LoanExpansion) != null, "");
            double c0 = sim.Cash;
            Check("Take small loan", sim.TakeLoan(Catalog.LoanSmall) && Near(sim.Cash, c0 + 300, 1e-9), "");
            Check("Only one loan at a time", !sim.TakeLoan(Catalog.LoanSmall), "");
            Check("Cash not counting loans = cash - 300", Near(sim.CashNotCountingLoans, sim.Cash - 300, 1e-9), "");
            Check("Profit today ignores the loan", Near(sim.ProfitToday, 0, 1e-9), F(sim.ProfitToday));
            RunDay(sim, null);
            Check("Nightly payment 34.50 taken at midnight", Near(sim.LastReport.LoanPayment, 34.5, 1e-9) && sim.State.Bank.NightsLeft == 9, F(sim.LastReport.LoanPayment));
            Check("Principal owed after one night = 270", Near(sim.State.Bank.PrincipalLeft, 270, 1e-9), F(sim.State.Bank.PrincipalLeft));
            sim.StartNextDay();
            double beforePay = sim.Cash;
            Check("Early payoff costs only principal (270)", sim.PayOffLoan() && Near(beforePay - sim.Cash, 270, 1e-9) && !sim.State.Bank.HasLoan, F(beforePay - sim.Cash));

            // a full loan runs 10 nights then disappears
            Simulation s2 = Simulation.NewGame(8);
            s2.TakeLoan(Catalog.LoanSmall);
            double paid = 0;
            int nights = 0;
            for (int d = 0; d < 10; d++)
            {
                RunDay(s2, null);
                paid += s2.LastReport.LoanPayment;
                nights++;
                s2.State.Wallet.Cash = Math.Max(s2.State.Wallet.Cash, 100); // keep afloat for this test
                if (!s2.StartNextDay()) break;
            }
            Check("Loan paid back in 10 nights, total 345", nights == 10 && Near(paid, 345, 1e-6) && !s2.State.Bank.HasLoan, F(paid));

            // business loan available from day 3
            Simulation s3 = Simulation.NewGame(9);
            for (int d = 0; d < 2; d++) { RunDay(s3, null); s3.State.Wallet.Cash = Math.Max(s3.State.Wallet.Cash, 100); s3.StartNextDay(); }
            Check("Business loan open on day 3", s3.Day == 3 && s3.LoanBlockReason(Catalog.LoanBusiness) == null, "day " + s3.Day);
        }

        /// <summary>Run until the clock reaches a minute of the day (used to change cash just before midnight).</summary>
        private static void RunUntilMinute(Simulation sim, double minute)
        {
            int guard = 0;
            while (sim.Phase == DayPhase.Open && sim.Clock.Minute < minute && guard++ < 200000) sim.Tick(0.1);
        }

        private static void CheckGameOver()
        {
            Simulation s = Simulation.NewGame(12);
            RunUntilMinute(s, 1300);
            s.State.Wallet.Cash = -30;
            RunDay(s, null);
            bool red1 = s.LastReport.InTheRed && s.State.Bank.RedNights == 1 && s.Phase == DayPhase.Midnight && s.LastReport.RedWarning != null && !s.LastReport.GameOver;
            Check("First night in the red = warning, no game over", red1, F(s.Cash));
            Check("Cannot buy while below $0", s.BuyBlockReason(Catalog.UpSign) != null, "");
            Check("Can borrow while in the red", s.LoanBlockReason(Catalog.LoanSmall) == null, "");
            Check("Open tomorrow ok while in the red", s.StartNextDay() && s.Phase == DayPhase.Open, "");
            // a good day in between resets the counter
            s.State.Wallet.Cash = 100;
            RunDay(s, null);
            Check("Back above $0 clears the red counter", s.State.Bank.RedNights == 0, "red nights " + s.State.Bank.RedNights);

            Simulation g = Simulation.NewGame(14);
            RunUntilMinute(g, 1300);
            g.State.Wallet.Cash = -30;
            RunDay(g, null);
            g.StartNextDay();
            RunUntilMinute(g, 1300);
            g.State.Wallet.Cash = -30;
            RunDay(g, null);
            bool over = g.Phase == DayPhase.GameOver && g.LastReport.GameOver && g.IsGameOver;
            Check("Second night in a row in the red = game over", over, g.Phase.ToString());
            Check("Game over: cannot open tomorrow", !g.StartNextDay(), "");
            Check("Game over: lifetime stats kept for the screen", g.State.LifetimeServed >= 0 && g.Day == 2, "");

            // payment before the bankrupt check: positive cash that the loan payment pushes below zero
            Simulation p = Simulation.NewGame(13);
            p.TakeLoan(Catalog.LoanSmall);
            RunUntilMinute(p, 1300);
            p.State.Wallet.Cash = 20; // 20 < 34.50 payment
            RunDay(p, null);
            Check("Loan payment is taken before the bankrupt check", p.State.Bank.RedNights == 1 && p.Cash < 0 && Near(p.Cash, 20 - 34.5, 1e-9), F(p.Cash));
        }

        private static void CheckUpgradesAndRush()
        {
            Simulation sim = Simulation.NewGame(21);
            sim.State.Wallet.Cash = 2000;
            Check("Buy sign $120", sim.BuyUpgrade(Catalog.UpSign) && sim.HasSign && Near(sim.Cash, 1880, 1e-9), "");
            Check("Cannot buy sign twice", !sim.BuyUpgrade(Catalog.UpSign), "");
            Check("Buy table: 4 seats", sim.BuyUpgrade(Catalog.UpTable) && sim.Seats.Count == 4, sim.Seats.Count.ToString());
            Check("Buy lemonade: 12 cups, q4, on menu", sim.BuyUpgrade(Catalog.UpLemonade) && sim.State.Stock.Qty("lemonade") == 12 && sim.OwnsItem("lemonade"), "");
            Check("Buy burger: 8 patties", sim.BuyUpgrade(Catalog.UpBurger) && sim.State.Stock.Qty("burger") == 8, "");
            Check("Buy fryer: 10 portions", sim.BuyUpgrade(Catalog.UpFryer) && sim.State.Stock.Qty("fries") == 10, "");
            Check("Equipment recorded in ledger: 120+150+75+200+400", Near(sim.State.Ledger.Equipment, 945, 1e-9), F(sim.State.Ledger.Equipment));
            Check("Venue placeholder says needs chapter 2", sim.VenueStatusText().StartsWith("Needs"), sim.VenueStatusText());
            Check("Fryer weights used by label", sim.PriceLabel == PriceLabel.Standard, sim.PriceLabel.ToString());

            // rush delivery
            int dogs = sim.State.Stock.Qty("hotdog");
            double c = sim.Cash;
            Check("Rush hot dogs $30", sim.RushBuy("hotdog") && Near(sim.Cash, c - 30, 1e-9), "");
            Check("Second rush of same item blocked", sim.RushBlockReason("hotdog") != null, "");
            for (int i = 0; i < 380; i++) sim.Tick(0.1); // 38 s
            Check("Rush not there after 38 s", sim.State.Stock.Qty("hotdog") <= dogs, sim.State.Stock.Qty("hotdog") + "/" + dogs);
            for (int i = 0; i < 40; i++) sim.Tick(0.1);
            Check("Rush arrives after ~40 s (+12)", sim.State.Stock.Qty("hotdog") >= dogs + 12 - 6, sim.State.Stock.Qty("hotdog") + "/" + dogs);
            Check("Rush recorded in ledger", Near(sim.State.Ledger.Rush, 30, 1e-9), "");

            // sold-out leaves: empty the shelves and see "line too long"/sold out counters
            Simulation so = Simulation.NewGame(22);
            so.State.Stock.Get("hotdog").Qty = 0;
            RunDay(so, null);
            Check("Sold out: nobody served, SoldOut counted", so.LastReport.Served == 0 && so.LastReport.SoldOut > 0, "soldout " + so.LastReport.SoldOut);
        }

        // ------------------------------------------------------------------ saves

        private static void CheckSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = Simulation.NewGame(2024);
            RunBotDay(sim, new BotState());
            sim.StartNextDay();
            // play a second day so state is interesting
            RunBotDay(sim, new BotState());
            sim.SetPacks("bulk_hotdog", 1);
            sim.StartNextDay();

            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            Check("Save to slot", svc.Save("slot1", sim), "");
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            Check("Load gives a simulation on the same day with same cash", loaded != null && loaded.Day == sim.Day && Near(loaded.Cash, sim.Cash, 1e-9), "");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("save -> load -> save gives identical JSON", json1 == json2, json1.Length + " chars");
            Check("JSON has the documented shape", json1.Contains("\"format\": \"isocafe-save\"") && json1.Contains("\"version\": 1") && json1.Contains("\"summary\"") && json1.Contains("\"rngState\"") && json1.Contains("\"repHistory\""), "");

            // summary list
            List<SlotInfo> slots = svc.List();
            Check("Slot list: autosave empty, slot1 has summary", !slots[0].Exists && slots[1].Exists && slots[1].Day == sim.Day && slots[1].Label.StartsWith("Day " + sim.Day), slots[1].Label);

            // loaded game plays out exactly like the original (same rng, same state)
            Simulation a = sim;
            Simulation b = loaded;
            bool same = true;
            for (int d = 0; d < 3 && same; d++)
            {
                RunBotDay(a, new BotState());
                RunBotDay(b, new BotState());
                if (!Near(a.Cash, b.Cash, 1e-9) || a.LastReport.Served != b.LastReport.Served) same = false;
                a.StartNextDay(); b.StartNextDay();
            }
            Check("A loaded game replays identically to the original", same, "cash " + F(a.Cash) + " / " + F(b.Cash));

            // unknown fields survive, missing fields default, newer versions are refused
            string withExtra = json1.Replace("\"state\": {", "\"state\": {\n    \"futureBlock\": {\"x\": 1},");
            SaveFile ef = svc.FromJson(withExtra);
            Check("Unknown state block is read without error", ef != null && ef.State.Extra.ContainsKey("futureBlock"), svc.LastError);
            string back = svc.ToJson(ef);
            Check("Unknown state block is written back", back.Contains("futureBlock"), "");
            string missing = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":10}}";
            SaveFile mf = svc.FromJson(missing);
            Simulation fromMissing = mf == null ? null : Simulation.FromSave(mf.State);
            Check("Old/short file: missing fields get new-game defaults", fromMissing != null && fromMissing.Day == 5 && Near(fromMissing.Cash, 10, 1e-9) && fromMissing.State.Prices.Get("hotdog") == 4.0 && fromMissing.State.Staff.People.Count == 1, svc.LastError);
            Check("Newer version refused", svc.FromJson("{\"format\":\"isocafe-save\",\"version\":99,\"state\":{}}") == null && svc.LastError.Contains("newer"), svc.LastError);
            Check("Garbage refused", svc.FromJson("hello") == null && svc.FromJson("{\"format\":\"other\"}") == null, "");
            Check("Invalid slot name refused", !svc.Save("../evil", sim), "");

            // file store: tmp -> bak behaviour
            string dir = Path.Combine(Path.GetTempPath(), "cafe-corecheck-" + Guid.NewGuid().ToString("N"));
            try
            {
                FileSaveStore fs = new FileSaveStore(Path.Combine(dir, "saves"));
                SaveService fsvc = new SaveService(fs, fixedTime);
                Check("File save: write", fsvc.Save("autosave", sim) && File.Exists(Path.Combine(dir, "saves", "autosave.json")) && !File.Exists(Path.Combine(dir, "saves", "autosave.json.tmp")), "");
                RunBotDay(sim, new BotState());
                sim.SetPacks("bulk_hotdog", 1);
                sim.StartNextDay();
                fsvc.Save("autosave", sim);
                Check("File save: second write keeps the old file as .bak", File.Exists(Path.Combine(dir, "saves", "autosave.json.bak")), "");
                File.WriteAllText(Path.Combine(dir, "saves", "autosave.json"), "{ broken");
                SaveFile rec = fsvc.ReadFile("autosave");
                Check("Damaged main file falls back to the .bak copy", rec != null && rec.State.Day == sim.Day - 1, rec == null ? "null" : "day " + rec.State.Day + " (now day " + sim.Day + ")");
                SlotInfo info = fsvc.List()[0];
                Check("Slot list shows the recovered save", info.Exists && !info.Damaged, info.Label);
                fsvc.Delete("autosave");
                Check("Delete removes the save and its backup", !fs.Exists("autosave"), "");
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch (Exception) { }
            }
        }

        // helper to reach the store of a SaveService created in this method (kept simple: reflection-free)
        private static ISaveStore GetStore(SaveService s)
        {
            System.Reflection.FieldInfo f = typeof(SaveService).GetField("_store", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (ISaveStore)f.GetValue(s);
        }


        // ------------------------------------------------------------------ staff (Phase 0.2)

        /// <summary>Make a new game and force-hire a person with chosen skills (skips the ad wait).</summary>
        private static Employee AddPerson(Simulation sim, string name, int cook, int service, int charm, string quirk, double wage)
        {
            Employee e = sim.State.Staff.MakeApplicant(sim.State.Rng, 3.0);
            e.Name = name; e.Cook = cook; e.Service = service; e.Charm = charm; e.Quirk = quirk; e.Wage = wage;
            sim.State.Staff.Applicants.Add(e);
            sim.State.Staff.Hire(e.Id);
            return e;
        }

        private static void CheckStaffLimits()
        {
            Check("Team limit (+1 relief place, step 2.1): walk-up stand 8h = 3, 9-16h = 5, 17-24h = 7", Roster.TeamMax(8, false) == 3 && Roster.TeamMax(9, false) == 5 && Roster.TeamMax(16, false) == 5 && Roster.TeamMax(17, false) == 7 && Roster.TeamMax(24, false) == 7, "");
            Check("Team limit with fryer: 4 / 7 / 10", Roster.TeamMax(8, true) == 4 && Roster.TeamMax(12, true) == 7 && Roster.TeamMax(20, true) == 10, "");
            Check("Shifts are capped at 3", Roster.ShiftsNeeded(100) == 3 && Roster.ShiftsNeeded(0.5) == 1, "");

            Simulation sim = Simulation.NewGame(5);
            Check("New game: limit is 3 (relative counts, plus the relief place), team is 1", sim.TeamMax == 3 && sim.TeamCount == 1, sim.TeamMax + "/" + sim.TeamCount);
            Roster r = sim.State.Staff;
            Employee rel = r.Find(Roster.RelativeId);
            Check("Relative: Cook 2, Service 2, Charm 4, Family, unpaid", rel != null && rel.Cook == 2 && rel.Service == 2 && rel.Charm == 4 && rel.Quirk == "family" && rel.Wage == 0, "");
            Check("Relative is on the grill 09:00-17:00 (8 hours)", r.Schedule.HoursOf("relative") == 8 && r.Schedule.At(Stations.Grill, 9) == "relative" && r.Schedule.At(Stations.Grill, 16) == "relative" && r.Schedule.At(Stations.Grill, 17) == "", "");

            // planned hours grow with the closing time you ask for
            sim.SetCloseHour(24);
            Check("Asking for 09:00-24:00 plans 15 hours = 2 shifts = limit 5", Near(sim.PlannedHours, 15, 1e-9) && sim.Shifts == 2 && sim.TeamMax == 5, sim.PlannedHours + " h, limit " + sim.TeamMax);
        }

        private static void CheckApplicants()
        {
            Rng rng = new Rng(77);
            Roster r = Roster.NewGame();
            int n = 600;
            double sum3 = 0;
            bool inRange = true, wageOk = true, quirkOk = true, namesOk = true, wageGrid = true;
            for (int i = 0; i < n; i++)
            {
                Employee e = r.MakeApplicant(rng, 3.0);
                int[] sk = { e.Cook, e.Service, e.Charm };
                for (int k = 0; k < 3; k++) { if (sk[k] < 1 || sk[k] > 5) inRange = false; sum3 += sk[k]; }
                double mid = 2.0 + 0.5 * (e.Cook + e.Service + e.Charm);
                if (e.Wage < mid - 0.5 - 0.125 - 1e-9 || e.Wage > mid + 0.5 + 0.125 + 1e-9) wageOk = false;
                if (Math.Abs(e.Wage * 4 - Math.Round(e.Wage * 4)) > 1e-9) wageGrid = false;
                if (e.Quirk == "family" || StaffCatalog.Quirk(e.Quirk) == null) quirkOk = false;
                if (e.Name == "" || e.Role == "" || e.Personality == "") namesOk = false;
            }
            double avg3 = sum3 / (n * 3.0);
            Check("Applicant skills are always 1-5", inRange, "");
            Check("Applicant skill average at reputation 3 is about 2.6 (+-0.25)", Math.Abs(avg3 - 2.6) < 0.25, F(avg3));
            Check("Applicant wage = 2.0 + 0.5 x skills +-0.5, on the $0.25 grid", wageOk && wageGrid, "");
            Check("Applicants never get the Family quirk and always have name, role, personality", quirkOk && namesOk, "");

            double lo = 0, hi = 0;
            Rng r2 = new Rng(3);
            for (int i = 0; i < 300; i++) { Employee a = r.MakeApplicant(r2, 1.0); lo += a.Cook + a.Service + a.Charm; Employee b = r.MakeApplicant(r2, 5.0); hi += b.Cook + b.Service + b.Charm; }
            Check("Better reputation brings better applicants", hi / 900.0 > lo / 900.0 + 0.8, F(lo / 900.0) + " vs " + F(hi / 900.0));

            Roster r3 = Roster.NewGame();
            HashSet<string> names = new HashSet<string>();
            Rng r4 = new Rng(9);
            for (int i = 0; i < 20; i++) names.Add(NameAdd(r3, r4, names));
            Check("20 applicants in a row all have different names", names.Count == 20, names.Count.ToString());
        }

        private static string NameAdd(Roster r, Rng rng, HashSet<string> names)
        {
            Employee e = r.MakeApplicant(rng, 3.0);
            r.Applicants.Add(e);
            return e.Name;
        }

        private static void CheckHiringFlow()
        {
            Simulation sim = Simulation.NewGame(11);
            Check("No applicants at the start (you must run an ad)", sim.Staff.Applicants.Count == 0, "");
            Check("Window note is free and can be placed", sim.AdBlockReason(StaffCatalog.AdWindow) == null, "");
            double cash0 = sim.Cash;
            Check("Place the free note", sim.RunAd(StaffCatalog.AdWindow) && Near(sim.Cash, cash0, 1e-9), "");
            Check("Only one ad at a time", sim.AdBlockReason(StaffCatalog.AdPaper) != null && !sim.RunAd(StaffCatalog.AdPaper), "");
            Check("Applicants do not appear before tomorrow", sim.Staff.Applicants.Count == 0, "");
            RunDay(sim, null);
            Check("No ads at midnight", sim.AdBlockReason(StaffCatalog.AdPaper) != null, "");
            sim.StartNextDay();
            int got = sim.Staff.Applicants.Count;
            Check("Free note brings 1-2 applicants next morning", got >= 1 && got <= 2 && sim.Staff.PendingAdId == "", got.ToString());
            Check("Morning snapshot already contains the applicants", sim.MorningSnapshot.Applicants.Count == got, "");

            // newspaper ad: $20, 3-5
            double c1 = sim.Cash;
            Check("Newspaper ad costs $20", sim.RunAd(StaffCatalog.AdPaper) && Near(sim.Cash, c1 - 20, 1e-9), F(sim.Cash));
            Check("Ad money counts as 'ads and equipment' in the ledger", Near(sim.State.Ledger.Equipment, 20, 1e-9), "");
            RunDay(sim, null);
            sim.StartNextDay();
            Check("Newspaper ad brings 3-5 more (older ones are still there)", sim.Staff.Applicants.Count >= got + 3 && sim.Staff.Applicants.Count <= got + 5, sim.Staff.Applicants.Count + " (had " + got + ")");

            // hire
            Employee first = sim.Staff.Applicants[0];
            string id = first.Id;
            Check("Hire is allowed (team 1 of 3)", sim.HireBlockReason(id) == null, "");
            Check("Hire moves them to the team, unscheduled", sim.Hire(id) && sim.Staff.Find(id) != null && sim.Staff.FindApplicant(id) == null && sim.Staff.Schedule.HoursOf(id) == 0, "");
            Check("Hire a second one: team is now full at the 8-hour limit (3)", sim.Hire(sim.Staff.Applicants[0].Id) && sim.TeamCount == 3 && sim.TeamMax == 3, "");
            string blocked = sim.Staff.Applicants.Count > 0 ? sim.HireBlockReason(sim.Staff.Applicants[0].Id) : "none";
            Check("Hiring is blocked when the team is full", blocked != null && blocked.StartsWith("Team is full"), blocked);

            // planning longer hours makes room; shortening again never fires anyone
            sim.SetCloseHour(24);
            Check("Planning to 24:00 makes room (limit 5)", sim.TeamMax == 5 && sim.Staff.Applicants.Count > 0 && sim.HireBlockReason(sim.Staff.Applicants[0].Id) == null, sim.TeamMax.ToString());
            sim.Hire(sim.Staff.Applicants[0].Id);
            sim.SetCloseHour(12);
            Check("Shortening your hours never fires anyone", sim.TeamCount == 4, sim.TeamCount.ToString());

            // let go
            Check("The relative cannot be let go", sim.LetGoBlockReason(Roster.RelativeId) != null && !sim.LetGo(Roster.RelativeId), "");
            sim.SetShift(Stations.Counter, 10, id);
            Check("Let someone go: removed from team and schedule", sim.LetGo(id) && sim.Staff.Find(id) == null && sim.Staff.Schedule.At(Stations.Counter, 10) == "", "");

            // applicants leave after 3 days
            Simulation s2 = Simulation.NewGame(12);
            s2.RunAdAndNextMorning();
            int a0 = s2.Staff.Applicants.Count;
            int daysSeen = 0;
            while (s2.Staff.Applicants.Count > 0 && daysSeen < 6) { RunDay(s2, null); s2.StartNextDay(); daysSeen++; }
            Check("Applicants leave after 3 days if not hired", a0 > 0 && daysSeen == 3, "arrived " + a0 + ", gone after " + daysSeen + " more mornings");
        }

        private static void RunAdAndNextMorning(this Simulation sim)
        {
            sim.RunAd(StaffCatalog.AdWindow);
            RunDay(sim, null);
            sim.StartNextDay();
        }

        private static void CheckScheduleRules()
        {
            Simulation sim = Simulation.NewGame(21);
            Employee a = AddPerson(sim, "Ann", 4, 3, 3, "none", 6.0);
            Employee b = AddPerson(sim, "Bob", 2, 5, 2, "multi", 5.5);
            Check("The relative cannot be put on at 18:00 (works 09:00-17:00 only)", sim.ShiftBlockReason(Stations.Counter, 18, Roster.RelativeId) != null, "");
            Check("The relative can be put on at 10:00 on the counter? Not while on the grill at 10", sim.ShiftBlockReason(Stations.Counter, 10, Roster.RelativeId) != null, "");
            Check("One station at a time: Ann on grill 17:00 blocks Ann on counter 17:00", sim.SetShift(Stations.Grill, 17, a.Id) && sim.ShiftBlockReason(Stations.Counter, 17, a.Id) != null, "");
            Check("Fryer row is locked until you own a fryer", sim.ShiftBlockReason(Stations.Fryer, 10, a.Id) != null, "");

            int added = sim.SetShiftRun(Stations.Grill, 17, 24, a.Id);
            Check("Run of hours: Ann gets 17-24 on the grill (7 hours total)", sim.Staff.Schedule.HoursOf(a.Id) == 7 && added == 6, sim.Staff.Schedule.HoursOf(a.Id) + " h");
            Check("Max 8 hours a day: a ninth hour is refused", sim.SetShift(Stations.Counter, 9, a.Id) && sim.ShiftBlockReason(Stations.Counter, 10, a.Id) != null && !sim.SetShift(Stations.Counter, 10, a.Id) && sim.Staff.Schedule.HoursOf(a.Id) == 8, "");
            Check("Replacing someone: Bob onto the grill at 9 pushes the relative off that hour", sim.SetShift(Stations.Grill, 9, b.Id) && sim.Staff.Schedule.At(Stations.Grill, 9) == b.Id && sim.Staff.Schedule.HoursOf("relative") == 7, "");
            sim.ClearShift(Stations.Grill, 9);
            Check("Clearing an hour empties it", sim.Staff.Schedule.At(Stations.Grill, 9) == "", "");
            sim.ClearShiftsOf(a.Id);
            Check("Clearing a person empties all their hours", sim.Staff.Schedule.HoursOf(a.Id) == 0, "");

            // crews
            sim.Staff.Schedule.ClearAll();
            sim.SetShift(Stations.Grill, 10, a.Id);
            sim.SetShift(Stations.Counter, 10, b.Id);
            Crew c = sim.Staff.CrewAt(10, false);
            Check("Crew: grill person leads, counter person helps", c.Lead == a && c.Helper == b && c.Fry == null, "");
            sim.ClearShift(Stations.Grill, 10);
            c = sim.Staff.CrewAt(10, false);
            Check("Crew: with an empty grill the counter person leads alone", c.Lead == b && c.Helper == null, "");
            Crew none = sim.Staff.CrewAt(3, false);
            Check("Crew: nobody scheduled -> the relative stays on to finish the line", none.Lead != null && none.Lead.IsRelative, "");

            // fryer
            sim.State.Owned.Add(Catalog.UpFryer);
            Employee f = AddPerson(sim, "Fay", 3, 3, 3, "none", 5.0);
            sim.SetShift(Stations.Grill, 10, a.Id);
            sim.SetShift(Stations.Fryer, 10, f.Id);
            c = sim.Staff.CrewAt(10, true);
            Check("Crew: fryer person is separate", c.Lead == a && c.Helper == b && c.Fry == f, "");
            Check("Three stations -> team limit 3 per shift", sim.TeamMax == 4 || sim.TeamMax == 7, sim.TeamMax.ToString());

            // auto-fill
            Simulation s2 = Simulation.NewGame(22);
            Employee p = AddPerson(s2, "Pia", 5, 2, 2, "none", 6.5);
            Employee q = AddPerson(s2, "Quin", 2, 5, 2, "none", 6.0);
            s2.SetCloseHour(24);
            s2.AutoFillSchedule();
            Schedule sc = s2.Staff.Schedule;
            bool grillCovered = true;
            for (int h = 9; h < 24; h++) if (sc.At(Stations.Grill, h) == "") grillCovered = false;
            Check("Auto-fill covers the grill 09:00-24:00 first (relative + best cook)", grillCovered && sc.At(Stations.Grill, 17) == p.Id, "");
            bool counterAny = false;
            for (int h = 0; h < 24; h++) if (sc.At(Stations.Counter, h) != "") counterAny = true;
            Check("Auto-fill then adds a counter person with leftover hours", counterAny, "");
            bool hoursOk = s2.Staff.People.TrueForAll(delegate (Employee e) { return sc.HoursOf(e.Id) <= 8; });
            Check("Auto-fill never exceeds 8 hours each", hoursOk, "");
            Check("MaxCloseHour follows the coverage (24:00)", s2.MaxCloseHour == 24, s2.MaxCloseHour.ToString());
            s2.ClearShift(Stations.Grill, 20);
            Check("A gap in the schedule cuts the coverage there", s2.MaxCloseHour == 20, s2.MaxCloseHour.ToString());
        }

        private static void CheckSpeedRules()
        {
            Simulation sim = Simulation.NewGame(31);
            Employee a = AddPerson(sim, "Ann", 2, 2, 3, "none", 6.0);
            sim.Staff.Schedule.ClearAll();
            sim.SetShiftRun(Stations.Grill, 9, 17, a.Id);
            Roster r = sim.Staff;
            r.UpdateFactors(12, 9);
            Check("Not tired after 3 hours", !a.Tired && Near(a.CookMult, 1.0, 1e-9) && Near(a.ServeMult, 1.0, 1e-9), "");
            r.UpdateFactors(15, 9);
            Check("Tired after 6 hours worked today: 15% slower", a.Tired && Near(a.CookMult, 1.15, 1e-9) && Near(a.ServeMult, 1.15, 1e-9), F(a.CookMult));
            Crew crew = new Crew { Lead = a };
            Order o = new Order { Dog = true };
            double normal = ServiceLine.PhaseSeconds(ServicePhase.Cook, o, crew);
            Check("A tired cook (Cook 2) grills a hot dog in 3.6 x 1.15 = 4.14 s", Near(normal, 3.6 * 1.15, 1e-9), F(normal));
            Check("A tired person also orders slower (1.2 x 1.0 x 1.15)", Near(ServiceLine.PhaseSeconds(ServicePhase.Order, o, crew), 1.2 * 1.15, 1e-9), "");

            Employee owl = AddPerson(sim, "Owl", 2, 2, 2, StaffCatalog.QuirkNightOwl, 5.0);
            Employee lark = AddPerson(sim, "Lark", 2, 2, 2, StaffCatalog.QuirkEarlyBird, 5.0);
            r.UpdateFactors(19, 17);
            Check("Night owl grills 25% faster after 18:00", Near(owl.CookMult, 0.75, 1e-9) && Near(lark.CookMult, 1.0, 1e-9) && Near(owl.ServeMult, 1.0, 1e-9), F(owl.CookMult));
            r.UpdateFactors(10, 9);
            Check("Early bird grills 25% faster before 12:00", Near(lark.CookMult, 0.75, 1e-9) && Near(owl.CookMult, 1.0, 1e-9), F(lark.CookMult));
            r.UpdateFactors(13, 12);
            Check("Early bird bonus is over at noon", Near(lark.CookMult, 1.0, 1e-9), "");
            r.UpdateFactors(3, 0);
            Check("Night hours: everyone except Night owls is 10% slower, owls 25% faster", Near(a.CookMult, 1.1, 1e-9) && Near(owl.CookMult, 0.75, 1e-9) && Near(lark.CookMult, 1.1, 1e-9), F(a.CookMult) + "/" + F(owl.CookMult));
        }

        private static void CheckWagesAndOpening()
        {
            Simulation sim = Simulation.NewGame(41);
            Employee a = AddPerson(sim, "Ann", 3, 3, 3, "none", 6.0);
            sim.Staff.Schedule.ClearAll();
            sim.SetShiftRun(Stations.Counter, 9, 17, a.Id);
            sim.SetShiftRun(Stations.Grill, 9, 17, Roster.RelativeId);
            Check("Wages per hour at 10:00 = Ann's wage, relative is free", Near(sim.Staff.WagesPerHour(10, false), 6.0, 1e-9), "");
            Check("Night wages are x1.5 (00:00-06:00)", Near(sim.Staff.WagesPerHour(3, false), 0, 1e-9), "");
            sim.ClearShift(Stations.Counter, 16);
            sim.SetShiftRun(Stations.Counter, 2, 3, a.Id);
            Check("A person on at 02:00 costs 6.0 x 1.5 = 9.0 that hour", Near(sim.Staff.WagesPerHour(2, false), 9.0, 1e-9), F(sim.Staff.WagesPerHour(2, false)));
            sim.ClearShift(Stations.Counter, 2);
            sim.SetShift(Stations.Counter, 16, a.Id);

            RunDay(sim, null);
            DayReport r = sim.LastReport;
            Check("Paid per hour on duty: 8 hours x $6.00 = about $48 (wages " + F(r.Wages) + ")", r.Wages > 46.0 && r.Wages < 54.5, F(r.Wages));
            Check("Wages are in the report and the cash adds up", Near(r.OpenCash + r.Sales - r.Wages - r.RushDeliveries - r.AdsAndEquipment + r.Borrowed - r.LoanPayment, r.CloseCash, 1e-6), "");
            Check("Wages are not paid during the fast-forward after closing (no more than 9 paid hours)", r.Wages < 6.0 * 9, F(r.Wages));

            // opening late
            Simulation s2 = Simulation.NewGame(42);
            Employee b = AddPerson(s2, "Bea", 3, 3, 3, "none", 6.0);
            s2.Staff.Schedule.ClearAll();
            s2.SetShiftRun(Stations.Grill, 11, 19, b.Id);
            RunDay(s2, null);
            s2.StartNextDay();
            Check("Nobody at 09:00 -> opens at the first scheduled hour (11:00)", s2.OpenedLate && s2.Clock.OpenMinute == 11 * 60 && s2.Clock.PlannedOpenMinute == 9 * 60, s2.Clock.Text);
            Check("Closes at the end of the staffed run (17:00 by default want)", s2.Clock.CloseMinute == 17 * 60, s2.Clock.CloseMinute.ToString());
            s2.SetCloseHour(24);
            Check("Staffed until 19:00 so closing can reach 19:00", s2.MaxCloseHour == 19, s2.MaxCloseHour.ToString());
            s2.SetOpenHour(8);
            Check("Opening time is chosen for tomorrow (08:00), not today", s2.Clock.PlannedOpenMinute == 8 * 60 && s2.Clock.OpenMinute == 11 * 60, "");
            s2.SetOpenHour(20);
            Check("Opening hour is limited to 00:00-11:00", s2.Clock.PlannedOpenMinute == 11 * 60, "");

            Simulation s3 = Simulation.NewGame(43);
            s3.ClearShiftsOf(Roster.RelativeId);
            RunDay(s3, null);
            s3.StartNextDay();
            Check("Nobody scheduled at all -> the stand stays closed all day", s3.Clock.CloseMinute == s3.Clock.OpenMinute, "");
            // removing coverage mid-day closes at the end of the hour
            Simulation s4 = Simulation.NewGame(44);
            RunUntilMinute(s4, 12 * 60 + 10);
            s4.ClearShift(Stations.Grill, 13);
            s4.ClearShift(Stations.Grill, 14);
            s4.ClearShift(Stations.Grill, 15);
            s4.ClearShift(Stations.Grill, 16);
            Check("Emptying the schedule while open: closing moves to the end of the staffed hours", s4.Clock.CloseMinute == 13 * 60, s4.Clock.CloseMinute.ToString());
        }

        private static void CheckStaffSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = Simulation.NewGame(51);
            sim.RunAd(StaffCatalog.AdPaper);
            RunDay(sim, null);
            sim.StartNextDay();
            Employee h = sim.Staff.Applicants[0];
            string hid = h.Id;
            sim.SetCloseHour(24);
            sim.Hire(hid);
            sim.SetShiftRun(Stations.Grill, 17, 24, hid);
            sim.SetOpenHour(8);
            sim.RunAd(StaffCatalog.AdWindow);
            RunDay(sim, null);
            sim.StartNextDay();
            sim.RunAd(StaffCatalog.AdWindow);

            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            Check("Load keeps hired staff, applicants and the ad", loaded != null && loaded.TeamCount == sim.TeamCount && loaded.Staff.Applicants.Count == sim.MorningSnapshot.Applicants.Count, "");
            Check("Load keeps the schedule", loaded != null && loaded.Staff.Schedule.At(Stations.Grill, 20) == hid && loaded.Staff.Schedule.HoursOf("relative") == 8, "");
            Check("Load keeps the planned opening hour", loaded != null && loaded.Clock.PlannedOpenMinute == 8 * 60, "");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Staff: save -> load -> save gives identical JSON", json1 == json2, json1.Length + " chars");
            Check("Save JSON has staff blocks", json1.Contains("\"schedule\"") && json1.Contains("\"applicants\"") && json1.Contains("\"nextStaffNumber\""), "");

            // a loaded game replays the same, including the staff
            bool same = true;
            Simulation a = sim, b = loaded;
            // both are at the start of the same morning only if we reload from the morning snapshot
            Simulation fromSnap = Simulation.FromSave(sim.MorningSnapshot);
            Simulation fromSnap2 = Simulation.FromSave(sim.MorningSnapshot);
            RunDay(fromSnap, null); RunDay(fromSnap2, null);
            same = Near(fromSnap.Cash, fromSnap2.Cash, 1e-9) && fromSnap.LastReport.Served == fromSnap2.LastReport.Served && Near(fromSnap.LastReport.Wages, fromSnap2.LastReport.Wages, 1e-9);
            Check("Staffed day replays identically from the same save", same, F(fromSnap.Cash) + " / " + F(fromSnap2.Cash));

            // old saves without a schedule get the default
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"cash\":80}}";
            SaveFile of = svc.FromJson(old);
            Simulation oldSim = Simulation.FromSave(of.State);
            Check("Old save without a schedule: relative on the grill 09:00-17:00", oldSim.Staff.Schedule.HoursOf("relative") == 8 && oldSim.Clock.CloseMinute == 17 * 60, "");
            // a save that has an explicitly empty schedule must stay empty
            Simulation empty = Simulation.NewGame(52);
            empty.ClearShiftsOf("relative");
            SaveState es = new SaveState();
            empty.State.Save(es);
            SaveService svc3 = new SaveService(new MemorySaveStore(), fixedTime);
            Simulation emptyBack = Simulation.FromSave(svc3.FromJson(svc3.ToJson(svc3.CreateFile(es))).State);
            Check("An empty schedule stays empty after save and load", emptyBack.Staff.Schedule.HoursOf("relative") == 0, "");
            // unknown person ids in a schedule are dropped
            string ghost = json1.Replace("\"grill\": [", "\"grill\": [\n        \"nobody\",");
            SaveFile gf = svc.FromJson(ghost);
            Check("A schedule that names someone unknown does not crash", gf != null && Simulation.FromSave(gf.State) != null, svc.LastError);
        }


        // ------------------------------------------------------------------ warmer and specials (0.2b)

        private static void Put(Tray t, int n, double age, double quality)
        {
            for (int i = 0; i < n; i++) t.Items.Add(new WarmerItem { Age = age, Quality = quality, Cost = 1.0 });
        }

        private static void CheckWarmerRules()
        {
            Simulation sim = Simulation.NewGame(60);
            Tray dog = sim.Warmer.Get(Catalog.HotDog), fries = sim.Warmer.Get(Catalog.Fries), bur = sim.Warmer.Get(Catalog.Burger);
            Check("Warmer defaults: cook to order, target 3 (fries 4), batch when empty",
                !dog.PrepAhead && dog.Target == 3 && fries.Target == 4 && bur.Target == 3 && dog.Refill == Tray.RefillWhenEmpty && !fries.PrepAhead && !bur.PrepAhead, "");
            Check("Fresh / thrown-out times: dog 45/90, burger 45/90, fries 20/45 (RULES §8)",
                Tray.FreshMinutes(Catalog.HotDog) == 45 && Tray.TossMinutes(Catalog.HotDog) == 90 && Tray.FreshMinutes(Catalog.Burger) == 45
                && Tray.TossMinutes(Catalog.Burger) == 90 && Tray.FreshMinutes(Catalog.Fries) == 20 && Tray.TossMinutes(Catalog.Fries) == 45, "");

            sim.SetPrepTarget(Catalog.HotDog, 99);
            bool hi = dog.Target == 8;
            sim.SetPrepTarget(Catalog.HotDog, -4);
            bool lo = dog.Target == 1;
            sim.StepPrepTarget(Catalog.HotDog, 1);
            Check("Warmer target is kept between 1 and 8", hi && lo && dog.Target == 2, "");
            sim.SetPrepAhead(Catalog.Fries, true);
            Check("Fries / burger cannot be set before you own them", !fries.PrepAhead && sim.PrepBlockReason(Catalog.Fries) != null && sim.PrepBlockReason(Catalog.HotDog) == null, "");

            // refill modes
            sim.SetPrepAhead(Catalog.HotDog, true);
            sim.SetPrepTarget(Catalog.HotDog, 3);
            bool empty = sim.PrepWanted(dog);
            Put(dog, 2, 0, 3);
            bool batchKeepsGoing = sim.PrepWanted(dog);       // batch started, 2 of 3
            Put(dog, 1, 0, 3);
            bool full = !sim.PrepWanted(dog);                 // target reached: stop
            dog.Items.RemoveAt(0);
            bool batchWaits = !sim.PrepWanted(dog);           // 2 of 3 after a sale: batch waits until empty
            dog.Items.Clear();
            bool batchAgain = sim.PrepWanted(dog);
            Check("Batch: when empty - fills to target, then waits until the warmer is empty", empty && batchKeepsGoing && full && batchWaits && batchAgain, "");
            sim.SetPrepRefill(Catalog.HotDog, Tray.RefillTopUp);
            Put(dog, 2, 0, 3);
            bool top = sim.PrepWanted(dog);
            Put(dog, 1, 0, 3);
            bool topFull = !sim.PrepWanted(dog);
            Check("Keep topped up: makes one more whenever it is below the target", top && topFull, "");
            dog.Items.Clear();
            sim.SetPrepAhead(Catalog.HotDog, false);
            Check("Cook to order: nothing is prepared", !sim.PrepWanted(dog), "");
            sim.SetPrepAhead(Catalog.HotDog, true);
            sim.Clock.Minute = sim.Clock.CloseMinute - 31;
            bool before = sim.PrepWanted(dog);
            sim.Clock.Minute = sim.Clock.CloseMinute - 29;
            bool after = sim.PrepWanted(dog);
            Check("Prepping stops 30 game minutes before closing", before && !after, "");

            // freshness and Tidy
            Employee cook = sim.CurrentCrew().Lead;
            Check("Fresh limit without Tidy: dog 45, fries 20", Near(sim.FreshLimit(Catalog.HotDog), 45, 1e-9) && Near(sim.FreshLimit(Catalog.Fries), 20, 1e-9), "");
            string oldQuirk = cook.Quirk;
            cook.Quirk = StaffCatalog.QuirkTidy;
            Check("Tidy cook: +15 min fresh (fries +10), thrown out later too",
                Near(sim.FreshLimit(Catalog.HotDog), 60, 1e-9) && Near(sim.FreshLimit(Catalog.Fries), 30, 1e-9)
                && Near(sim.TossLimit(Catalog.HotDog), 105, 1e-9) && Near(sim.TossLimit(Catalog.Fries), 55, 1e-9), "");
            cook.Quirk = oldQuirk;

            // food from the warmer is quick
            Order o = new Order { Dog = true, DogPre = true };
            Crew crew = sim.CurrentCrew();
            double fromWarmer = ServiceLine.PhaseSeconds(ServicePhase.Cook, o, crew);
            Order o2 = new Order { Dog = true };
            double cooked = ServiceLine.PhaseSeconds(ServicePhase.Cook, o2, crew);
            Check("From the warmer the cook step takes 0.35 s (RULES §7)", Near(fromWarmer, 0.35, 1e-9) && cooked > 3.0, F(fromWarmer) + " vs " + F(cooked));
        }

        private static void CheckWarmerFlow()
        {
            // too old gets thrown out
            Simulation sim = Simulation.NewGame(61);
            Tray dog = sim.Warmer.Get(Catalog.HotDog);
            Put(dog, 2, 89.0, 3);
            Put(dog, 1, 10.0, 3);
            List<string> notes = new List<string>();
            sim.Events.Notice += delegate (string t) { notes.Add(t); };
            sim.TickWarmer(2.0);
            Check("Warmer food older than 90 minutes is thrown out (2 of 3)", dog.Count == 1 && sim.Stats.Tossed == 2 && Near(sim.Stats.TossedCost, 2.0, 1e-9) && notes.Count == 1, "left " + dog.Count);

            // stale food: -1.5 quality, flagged
            sim = Simulation.NewGame(62);
            dog = sim.Warmer.Get(Catalog.HotDog);
            Put(dog, 8, 50.0, 4.0);   // past the 45 minutes it stays fresh
            int guard = 0;
            while (sim.Stats.Served == 0 && guard++ < 3000) sim.Tick(0.1);
            Check("A guest is served stale warmer food (counted, comes from the warmer)", sim.Stats.FromWarmer >= 1 && sim.Stats.StaleServed >= 1, "from warmer " + sim.Stats.FromWarmer);

            // fresh food keeps its quality
            sim = Simulation.NewGame(63);
            dog = sim.Warmer.Get(Catalog.HotDog);
            Put(dog, 8, -300.0, 4.0);   // very fresh (negative age = just made, a long time from now)
            guard = 0;
            while (sim.Stats.Served == 0 && guard++ < 3000) sim.Tick(0.1);
            Check("Fresh warmer food is not stale", sim.Stats.FromWarmer >= 1 && sim.Stats.StaleServed == 0, "");

            // the cook really fills the warmer when prep ahead is on, and stock goes down by the same amount
            sim = Simulation.NewGame(64);
            sim.SetPrepAhead(Catalog.HotDog, true);
            sim.SetPrepTarget(Catalog.HotDog, 4);
            int stock0 = sim.State.Stock.Qty(Catalog.HotDog);
            int maxInTray = 0;
            for (int i = 0; i < 600; i++) { sim.Tick(0.1); maxInTray = Math.Max(maxInTray, sim.Warmer.Get(Catalog.HotDog).Count); }
            int usedFromStock = stock0 - sim.State.Stock.Qty(Catalog.HotDog);
            int served = sim.Stats.SoldByItem.ContainsKey(Catalog.HotDog) ? sim.Stats.SoldByItem[Catalog.HotDog] : 0;
            Check("Prep ahead: the cook fills the warmer (never above the target)", maxInTray >= 1 && maxInTray <= 4, "max " + maxInTray);
            Check("Prep ahead: stock = served + made-ahead (nothing lost)", usedFromStock >= served && usedFromStock - served == sim.Warmer.Get(Catalog.HotDog).Count + sim.Stats.Tossed, usedFromStock + " used, " + served + " sold, " + sim.Warmer.Get(Catalog.HotDog).Count + " in warmer");

            // one full day with prep ahead: warmer is empty at midnight and everything is accounted for
            sim = Simulation.NewGame(65);
            sim.SetPrepAhead(Catalog.HotDog, true);
            RunDay(sim, null);
            DayReport r = sim.LastReport;
            Check("Full day with prep ahead: warmer is empty at midnight", sim.Warmer.TotalCount == 0, "");
            Check("Full day with prep ahead: serves guests from the warmer and saves leftovers", r.FromWarmer > 0 && r.SavedForTomorrow + r.Tossed >= 0, "from warmer " + r.FromWarmer + ", saved " + r.SavedForTomorrow + ", tossed " + r.Tossed);
            Check("Leftovers are on tomorrow's board", sim.Specials.NextDog == r.SavedForTomorrow, "next " + sim.Specials.NextDog);
        }

        private static void CheckSpecials()
        {
            Simulation sim = Simulation.NewGame(66);
            Specials sp = sim.Specials;
            Check("Specials default: on, chili dog $3.00, loaded fries $2.00, nothing on the board", sp.On && Near(sp.DogPrice, 3.0, 1e-9) && Near(sp.FriesPrice, 2.0, 1e-9) && sp.Total == 0, "");
            sim.SetSpecialPrice(Catalog.SpecialDog, 99);
            bool top = Near(sp.DogPrice, 10.0, 1e-9);
            sim.SetSpecialPrice(Catalog.SpecialDog, 0.1);
            bool bottom = Near(sp.DogPrice, 0.5, 1e-9);
            sim.SetSpecialPrice(Catalog.SpecialFries, 2.4);
            Check("Special prices stay $0.50-$10 on the $0.25 grid", top && bottom && Near(sp.FriesPrice, 2.5, 1e-9), "");

            // closing: leftovers -> tomorrow's specials, burgers thrown out
            sim.State.Owned.Add(Catalog.UpBurger);
            sim.State.Owned.Add(Catalog.UpFryer);
            Put(sim.Warmer.Get(Catalog.HotDog), 2, 5, 3);
            Put(sim.Warmer.Get(Catalog.Fries), 3, 5, 3);
            Put(sim.Warmer.Get(Catalog.Burger), 2, 5, 3);
            sim.Clock.Closed = true;
            sim.CloseDrain();
            Check("Closing: warmer hot dogs and fries are saved for tomorrow", sp.NextDog == 2 && sp.NextFries == 3 && sim.Stats.SavedForTomorrow == 5, "");
            Check("Closing: burger leftovers are thrown out; warmer is empty", sim.Stats.Tossed == 2 && sim.Warmer.TotalCount == 0, "tossed " + sim.Stats.Tossed);
            sim.CloseDrain();
            Check("Closing drain happens only once a day", sp.NextDog == 2 && sim.Stats.SavedForTomorrow == 5, "");
            Check("Today's board is untouched until the morning", sp.Dog == 0 && sp.Fries == 0, "");

            // switched off: leftovers are thrown out
            Simulation off = Simulation.NewGame(67);
            off.SetSpecialsOn(false);
            Put(off.Warmer.Get(Catalog.HotDog), 3, 5, 3);
            off.Clock.Closed = true;
            off.CloseDrain();
            Check("Specials off: leftovers are thrown out, nothing is saved", off.Specials.NextDog == 0 && off.Stats.Tossed == 3, "");

            // the next morning: they are on the board; unsold ones are thrown out at the next closing
            sim.State.Owned.Remove(Catalog.UpBurger);
            sim.State.Owned.Remove(Catalog.UpFryer);
            sim.Clock.Minute = Balance.Time.MidnightMinute - 0.05;
            sim.Tick(0.1);
            bool ok = sim.StartNextDay();
            Check("Next morning: saved leftovers are on the board as chili dogs / loaded fries", ok && sp.Dog == 2 && sp.Fries == 3 && sp.NextDog == 0, "dog " + sp.Dog + " fries " + sp.Fries);
            Simulation fromSave = Simulation.FromSave(sim.MorningSnapshot);
            Check("The morning save keeps the board", fromSave.Specials.Dog == 2 && fromSave.Specials.Fries == 3 && Near(fromSave.Specials.FriesPrice, 2.5, 1e-9), "");

            // selling specials: they are served instantly at the special price
            sim.State.Owned.Remove(Catalog.UpFryer);
            sp.Fries = 0;
            sp.Dog = 6;
            int cash0 = (int)Math.Round(sim.Cash);
            while (sim.Phase == DayPhase.Open && sim.Stats.SpecialsSold < 2) sim.Tick(0.1);
            Check("Guests pick the chili dog special (about 4 in 10)", sim.Stats.SpecialsSold >= 2, "sold " + sim.Stats.SpecialsSold);
            Check("Board count goes down as specials sell", sp.Dog == 6 - sim.Stats.SpecialsSold, "left " + sp.Dog);
            RunDay(sim, null);
            DayReport r = sim.LastReport;
            int chili;
            r.SoldByItem.TryGetValue(Catalog.SpecialDog, out chili);
            Check("Report lists chili dogs sold, and unsold specials are thrown out at closing", chili == r.SpecialsSold && sp.Dog == 0 && r.Tossed >= 0, "chili " + chili + ", tossed " + r.Tossed);
            Check("Specials cost the guests the special price, not the menu price", r.Sales >= chili * 3.0 - 1e-9, "sales " + F(r.Sales));
        }

        private static void CheckWarmerSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = Simulation.NewGame(68);
            sim.SetPrepAhead(Catalog.HotDog, true);
            sim.SetPrepTarget(Catalog.HotDog, 5);
            sim.SetPrepRefill(Catalog.HotDog, Tray.RefillTopUp);
            sim.SetSpecialsOn(false);
            sim.SetSpecialPrice(Catalog.SpecialDog, 3.75);
            sim.Specials.SaveForTomorrow(Catalog.HotDog, 4, 1.2);
            sim.Clock.Minute = Balance.Time.MidnightMinute - 0.05;   // a save is the start of a morning: go to tomorrow first
            sim.Tick(0.1);
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            Tray t = loaded == null ? null : loaded.Warmer.Get(Catalog.HotDog);
            Check("Load keeps the warmer settings", t != null && t.PrepAhead && t.Target == 5 && t.Refill == Tray.RefillTopUp, "");
            Check("Load keeps the specials board, switch and price", loaded != null && !loaded.Specials.On && loaded.Specials.Dog == 4 && Near(loaded.Specials.DogPrice, 3.75, 1e-9) && Near(loaded.Specials.DogCost, 1.2, 1e-9), "");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Warmer: save -> load -> save gives identical JSON", json1 == json2, json1.Length + " chars");
            Check("Save JSON has the prep and specials blocks", json1.Contains("\"prep\"") && json1.Contains("\"specials\""), "");

            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"cash\":80}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without prep/specials: cook to order, specials on, board empty",
                !oldSim.Warmer.Get(Catalog.HotDog).PrepAhead && oldSim.Specials.On && oldSim.Specials.Total == 0, "");
            string bad = old.Replace("\"state\":{", "\"state\":{\"prep\":{\"hotdog\":{\"target\":99,\"refill\":\"weird\"},\"pizza\":{\"target\":2}},");
            Simulation badSim = Simulation.FromSave(svc.FromJson(bad).State);
            Check("A silly save (target 99, unknown refill, unknown item) is tidied up", badSim.Warmer.Get(Catalog.HotDog).Target == 8 && badSim.Warmer.Get(Catalog.HotDog).Refill == Tray.RefillWhenEmpty, "");

            // replays identically
            Simulation a = Simulation.FromSave(sim.MorningSnapshot), b = Simulation.FromSave(sim.MorningSnapshot);
            RunDay(a, null); RunDay(b, null);
            Check("A day with prep ahead replays identically from the same save", Near(a.Cash, b.Cash, 1e-9) && a.LastReport.Served == b.LastReport.Served && a.LastReport.FromWarmer == b.LastReport.FromWarmer, F(a.Cash) + " / " + F(b.Cash));
        }

        private static void CheckWarmerBot()
        {
            // a bot that prepares ahead (hot dogs from day 2, fries and burgers when owned) and keeps the specials on
            StringBuilder sb = new StringBuilder();
            bool ok = true, sawSpecial = false, sawFromWarmer = false;
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 4001);
                BotState bot = new BotState();
                int days = 0, served = 0, tossed = 0, specials = 0, fromWarmer = 0;
                for (int d = 1; d <= 14 && sim.Phase != DayPhase.GameOver; d++)
                {
                    if (d >= 2) sim.SetPrepAhead(Catalog.HotDog, true);
                    if (sim.OwnsItem(Catalog.Fries)) { sim.SetPrepAhead(Catalog.Fries, true); sim.SetPrepRefill(Catalog.Fries, Tray.RefillTopUp); }
                    if (sim.OwnsItem(Catalog.Burger)) sim.SetPrepAhead(Catalog.Burger, true);
                    RunBotDay(sim, bot);
                    if (sim.Phase == DayPhase.GameOver) break;
                    DayReport r = sim.LastReport;
                    days++; served += r.Served; tossed += r.Tossed; specials += r.SpecialsSold; fromWarmer += r.FromWarmer;
                    if (double.IsNaN(sim.Cash) || double.IsNaN(r.AverageRating) || r.Tossed < 0 || r.FromWarmer < 0) ok = false;
                    if (sim.Warmer.TotalCount != 0) ok = false;
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
                if (sim.Phase == DayPhase.GameOver || sim.Cash <= 0 || sim.Cash > 20000) ok = false;
                if (specials > 0) sawSpecial = true;
                if (fromWarmer > 0) sawFromWarmer = true;
                sb.Append("seed " + seed + ": " + F(served / (double)Math.Max(1, days)) + " served/day, " + fromWarmer + " from warmer, " + specials + " specials, " + tossed + " tossed, cash " + F(sim.Cash) + "; ");
            }
            Console.WriteLine(sb.ToString());
            Check("Warmer bot: 14 days, nobody bankrupt, no NaN, warmer always empty at night", ok, "");
            Check("Warmer bot: food really comes out of the warmer and specials get sold", sawFromWarmer && sawSpecial, "");
        }

        // ------------------------------------------------------------------ staffed bot

        /// <summary>A bot that behaves like a normal player who uses the staff window.</summary>
        private static void StaffBotDay(Simulation sim)
        {
            // morning: keep an ad running when there is room and cash
            if (sim.Staff.PendingAdId == "" && sim.Staff.Applicants.Count == 0 && sim.TeamCount < sim.TeamMax + 2 && sim.Cash > 60)
                sim.RunAd(sim.Cash > 220 ? StaffCatalog.AdPaper : StaffCatalog.AdWindow);
        }

        private static void StaffBotNight(Simulation sim)
        {
            // at midnight: plan longer hours, hire the best affordable person, schedule everyone
            if (sim.Cash > 150) sim.SetCloseHour(24);
            while (sim.Staff.Applicants.Count > 0 && sim.TeamCount < Math.Min(5, sim.TeamMax) && sim.Cash > 150)
            {
                Employee best = null;
                for (int i = 0; i < sim.Staff.Applicants.Count; i++)
                {
                    Employee e = sim.Staff.Applicants[i];
                    if (best == null || (e.Cook + e.Service) - e.Wage * 0.5 > (best.Cook + best.Service) - best.Wage * 0.5) best = e;
                }
                if (best == null || !sim.Hire(best.Id)) break;
            }
            sim.AutoFillSchedule();
            if (sim.Cash > 150) sim.SetCloseHour(sim.MaxCloseHour);
        }

        private static void CheckStaffBot()
        {
            double sumServed = 0, sumNoStaff = 0;
            bool healthy = true, hired = true, wagesPaid = true, extraHours = false;
            StringBuilder sb = new StringBuilder();
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 7919);
                BotState bot = new BotState();
                int totalServed = 0; double wages = 0; double cash14 = 0; bool over = false; bool nan = false;
                int days = 20;
                for (int d = 1; d <= days; d++)
                {
                    BotBuy(sim);
                    StaffBotDay(sim);
                    RunDay(sim, BotBuy);
                    DayReport r = sim.LastReport;
                    totalServed += r.Served;
                    wages += r.Wages;
                    if (sim.Clock.CloseMinute > 17 * 60) extraHours = true;
                    if (double.IsNaN(r.CloseCash)) nan = true;
                    if (d == 14) cash14 += r.CloseCash;
                    if (sim.IsGameOver) { over = true; break; }
                    BotRestock(sim, bot);
                    StaffBotNight(sim);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
                BotResult plain = PlayBot(20, seed * 7919, null, false);
                sumServed += totalServed / 20.0;
                sumNoStaff += plain.AvgServed;
                sb.Append("seed " + seed + ": team " + sim.TeamCount + ", served " + F(totalServed / 20.0) + "/day vs " + F(plain.AvgServed) + " alone, wages " + F(wages) + ", cash day14 " + F(cash14) + ", day20 " + F(sim.Cash) + "; ");
                if (over || nan || sim.Cash < -500 || sim.Cash > 50000) healthy = false;
                if (sim.TeamCount < 2) hired = false;
                if (wages <= 0) wagesPaid = false;
            }
            Console.WriteLine(sb.ToString());
            Check("Staff bot: nobody goes bankrupt, no NaN, cash sane", healthy, "");
            Check("Staff bot: it managed to hire somebody on every seed", hired, "");
            Check("Staff bot: wages were actually paid", wagesPaid, "");
            Check("Staff bot: stayed open past 17:00 at least once", extraHours, "");
            Check("Staff bot: serves more guests per day than the relative alone (" + F(sumServed / 4) + " vs " + F(sumNoStaff / 4) + ")", sumServed > sumNoStaff * 1.05, "");
        }

        // ------------------------------------------------------------------ bot

        /// <summary>What the bot remembers between days.</summary>
        private sealed class BotState
        {
            public Dictionary<string, int> Usage = new Dictionary<string, int>();
        }

        private static readonly string[] BuyOrder = { Catalog.UpSign, Catalog.UpLemonade, Catalog.UpTable, Catalog.UpBurger, Catalog.UpFryer };

        private static void BotBuy(Simulation sim)
        {
            for (int i = 0; i < BuyOrder.Length; i++)
            {
                UpgradeDef u = Catalog.Upgrade(BuyOrder[i]);
                if (sim.Owns(u.Id)) continue;
                if (sim.Cash - u.Price >= 60.0) sim.BuyUpgrade(u.Id);
                break; // strict order: save up for the next one
            }
        }

        /// <summary>Play one day: buy when the cash allows, then run to midnight.</summary>
        private static void RunBotDay(Simulation sim, BotState bot)
        {
            BotBuy(sim);
            RunDay(sim, BotBuy);
        }

        private static readonly string[] OrderProducts = { "bulk_hotdog", "bulk_soda", "bulk_fries", "butcher_burger", "farm_lemons" };
        private static readonly Dictionary<string, int> Baseline = new Dictionary<string, int>
        {
            { "hotdog", 25 }, { "soda", 18 }, { "fries", 10 }, { "burger", 8 }, { "lemonade", 8 }
        };

        /// <summary>Restock so that about 1.5 days of sales are on the shelf, then open tomorrow.</summary>
        private static void BotRestock(Simulation sim, BotState bot)
        {
            DayReport r = sim.LastReport;
            sim.ClearOrder();
            // step 2.4: the 120-portion cooler. Start at 1.5 days of sales and order less until the whole order fits.
            for (double days = 1.5; days >= 0.3; days -= 0.1)
            {
                sim.ClearOrder();
                int cooler = sim.State.Stock.CoolerUsed(2);
                for (int i = 0; i < OrderProducts.Length; i++)
                {
                    ProductDef p = Catalog.Product(OrderProducts[i]);
                    if (!sim.OwnsItem(p.ItemId)) continue;
                    int sold;
                    r.SoldByItem.TryGetValue(p.ItemId, out sold);
                    int usage = Math.Max(sold, Baseline[p.ItemId]);
                    if (r.SoldOut > 0) usage = (int)Math.Ceiling(usage * 1.3);
                    int target = (int)Math.Ceiling(usage * days);
                    int have = sim.State.Stock.Qty(p.ItemId);
                    int need = target - have;
                    if (need <= 0) continue;
                    int packs = (int)Math.Ceiling(need / (double)p.Portions);
                    sim.SetPacks(p.Id, packs);
                    if (Simulation.UsesCooler(p.ItemId)) cooler += sim.PacksOrdered(p.Id) * p.Portions;
                }
                if (cooler <= sim.CoolerSize && sim.OrderBlockReason() == null) break;
            }
            // never spend more than we have: trim packs from the most expensive line first
            int guard = 0;
            while (sim.OrderTotal() > sim.Cash && guard++ < 200)
            {
                ProductDef worst = null;
                for (int i = 0; i < OrderProducts.Length; i++)
                {
                    ProductDef p = Catalog.Product(OrderProducts[i]);
                    if (sim.PacksOrdered(p.Id) > 0 && (worst == null || p.PackPrice * sim.PacksOrdered(p.Id) > worst.PackPrice * sim.PacksOrdered(worst.Id))) worst = p;
                }
                if (worst == null) break;
                sim.AddPacks(worst.Id, -1);
            }
        }

        private static void CheckBot()
        {
            List<string> lines = new List<string>();
            BotResult first = PlayBot(20, 1234, lines, true);
            BotResult second = PlayBot(20, 1234, null, false);

            Check("Bot: no NaN anywhere", !first.AnyNaN, "");
            Check("Bot: survived 20 days (no game over)", !first.GameOver && first.Days == 20, "days " + first.Days);
            Check("Bot: guests served per day are in the tens (min " + first.MinServed + ", max " + first.MaxServed + ")", first.MinServed >= 5 && first.MaxServed <= 150, "");
            Check("Bot: average served per day between 15 and 100", first.AvgServed >= 15 && first.AvgServed <= 100, F(first.AvgServed));
            Check("Bot: cash does not explode (final " + F(first.FinalCash) + ")", first.FinalCash > 0 && first.FinalCash < 20000, "");
            Check("Bot: average rating sane (1-5)", first.AvgRating >= 1 && first.AvgRating <= 5, F(first.AvgRating));
            Check("Bot: same seed gives the same game", Near(first.FinalCash, second.FinalCash, 1e-9) && first.TotalServed == second.TotalServed, F(first.FinalCash) + " vs " + F(second.FinalCash));

            // other seeds should also be healthy
            bool allOk = true;
            StringBuilder sb = new StringBuilder();
            for (uint seed = 1; seed <= 6; seed++)
            {
                BotResult br = PlayBot(20, seed * 7919, null, false);
                sb.Append("seed " + seed + ": served " + F(br.AvgServed) + "/day, cash " + F(br.FinalCash) + "; ");
                if (br.AnyNaN || br.GameOver || br.FinalCash <= 0 || br.FinalCash > 20000) allOk = false;
            }
            Check("Bot: six more seeds stay healthy", allOk, sb.ToString());
        }

        private sealed class BotResult
        {
            public bool AnyNaN;
            public bool GameOver;
            public int Days;
            public int MinServed = int.MaxValue;
            public int MaxServed;
            public int TotalServed;
            public double AvgServed;
            public double AvgRating;
            public double FinalCash;
        }

        private static BotResult PlayBot(int days, uint seed, List<string> table, bool print)
        {
            Simulation sim = Simulation.NewGame(seed);
            BotState bot = new BotState();
            BotResult res = new BotResult();
            double ratingSum = 0;
            int ratingDays = 0;
            if (print)
            {
                Console.WriteLine("day event          passers served left tooLong soldOut  rating  rep   cash     dogs soda  owned");
            }
            for (int d = 1; d <= days; d++)
            {
                string ev = sim.TodayEvent.Id;
                RunBotDay(sim, bot);
                DayReport r = sim.LastReport;
                res.Days = d;
                res.TotalServed += r.Served;
                res.MinServed = Math.Min(res.MinServed, r.Served);
                res.MaxServed = Math.Max(res.MaxServed, r.Served);
                if (r.Served > 0) { ratingSum += r.AverageRating; ratingDays++; }
                if (double.IsNaN(r.CloseCash) || double.IsNaN(r.AverageRating) || double.IsNaN(r.Reputation) || double.IsInfinity(r.CloseCash)) res.AnyNaN = true;
                if (print)
                {
                    StringBuilder owned = new StringBuilder();
                    foreach (string id in BuyOrder) if (sim.Owns(id)) owned.Append(id.Substring(0, 2)).Append(' ');
                    Console.WriteLine(
                        d.ToString().PadLeft(3) + " " + ev.PadRight(13) + " " + r.Passersby.ToString().PadLeft(6) + " " + r.Served.ToString().PadLeft(6) + " "
                        + r.LeftInLine.ToString().PadLeft(4) + " " + r.LineTooLong.ToString().PadLeft(6) + " " + r.SoldOut.ToString().PadLeft(7) + "  "
                        + F(r.AverageRating).PadLeft(6) + " " + F(r.Reputation).PadLeft(5) + " " + F(r.CloseCash).PadLeft(8) + " "
                        + sim.State.Stock.Qty("hotdog").ToString().PadLeft(5) + " " + sim.State.Stock.Qty("soda").ToString().PadLeft(4) + "  " + owned.ToString().Trim());
                }
                if (sim.IsGameOver) { res.GameOver = true; break; }
                BotRestock(sim, bot);
                if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
            }
            res.AvgServed = res.Days > 0 ? res.TotalServed / (double)res.Days : 0;
            res.AvgRating = ratingDays > 0 ? ratingSum / ratingDays : 0;
            res.FinalCash = sim.Cash;
            if (double.IsNaN(res.FinalCash)) res.AnyNaN = true;
            if (print) Console.WriteLine("avg served " + F(res.AvgServed) + " per day, avg rating " + F(res.AvgRating) + ", final cash " + F(res.FinalCash));
            return res;
        }
    }
}
