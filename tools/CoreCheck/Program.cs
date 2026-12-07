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
    internal static class Program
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

        private static int Main()
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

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
            Console.WriteLine("=== Save checks ===");
            CheckSaves();

            Console.WriteLine();
            Console.WriteLine("=== 20-day bot ===");
            CheckBot();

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
            for (int i = 0; i < OrderProducts.Length; i++)
            {
                ProductDef p = Catalog.Product(OrderProducts[i]);
                if (!sim.OwnsItem(p.ItemId)) continue;
                int sold;
                r.SoldByItem.TryGetValue(p.ItemId, out sold);
                int usage = Math.Max(sold, Baseline[p.ItemId]);
                if (r.SoldOut > 0) usage = (int)Math.Ceiling(usage * 1.3);
                int target = (int)Math.Ceiling(usage * 1.5);
                int have = sim.State.Stock.Qty(p.ItemId);
                int need = target - have;
                if (need <= 0) continue;
                int packs = (int)Math.Ceiling(need / (double)p.Portions);
                sim.SetPacks(p.Id, packs);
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
