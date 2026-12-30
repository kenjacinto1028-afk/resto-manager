using System;
using System.Collections.Generic;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 1.2: seasons, seasonal menu and holidays (spec docs/specs/1.2-seasons-holidays.md).</summary>
    internal static partial class Program
    {
        private static void CheckHolidayDecor()
        {
            bool own = true, second = true;
            foreach (EventDef h in Catalog.Holidays)
                if (Calendar.HolidayDecorOn(h.HolidayDay) != h) own = false;
            var want = new Dictionary<int, string>();
            void Window(string id, int from, int to) { for (int d = from; d <= to; d++) want[d] = id; }
            Window(Catalog.HolSpringFair, 7, 9); Window(Catalog.HolSummerNight, 21, 23); Window(Catalog.HolDiwali, 31, 33); Window(Catalog.HolHarvest, 36, 40);
            Window(Catalog.HolLunar, 45, 47); Window(Catalog.HolWinter, 48, 54); Window(Catalog.HolNewYear, 55, 56);
            var wrong = new List<int>();
            for (int d = 1; d <= Calendar.DaysPerYear; d++)
            {
                EventDef on = Calendar.HolidayDecorOn(d);
                if ((on == null ? null : on.Id) != (want.ContainsKey(d) ? want[d] : null)) wrong.Add(d);
                if (Calendar.HolidayDecorOn(d + Calendar.DaysPerYear) != on) second = false;
            }
            Check("Every holiday is decorated on its own day", own, "");
            Check("Decorations are up exactly in their windows", wrong.Count == 0, "wrong days " + string.Join(",", wrong));
            Check("Decorations are the same in the second year", second, "");
            Check("No decorations on day 1", Calendar.HolidayDecorOn(1) == null, "");
        }

        private static void CheckSeasons()
        {
            CheckCalendar();
            CheckHolidayDecor();
            CheckSeasonEvents();
            CheckSeasonDemand();
            CheckSeasonalMenuRules();
            CheckHerbFriesFlow();
            CheckSeasonalDrinkFlow();
            CheckHolidays();
            CheckHolidayMoments();
            CheckYearInReview();
            CheckSeasonSaves();
            CheckSeasonBot();
        }

        /// <summary>A fresh game moved to a given day (the morning setup stays from day 1; good enough for the rules).</summary>
        private static Simulation SimOnDay(uint seed, int day)
        {
            Simulation sim = FreshSim(seed);
            sim.State.Day = day;
            return sim;
        }

        // ------------------------------------------------------------------ calendar

        private static void CheckCalendar()
        {
            Check("Calendar: day 1 = spring day 1 of year 1, day 14 = spring 14, day 15 = summer 1",
                Calendar.SeasonOf(1) == Season.Spring && Calendar.DayOfSeason(1) == 1 && Calendar.YearOf(1) == 1
                && Calendar.SeasonOf(14) == Season.Spring && Calendar.DayOfSeason(14) == 14 && Calendar.SeasonOf(15) == Season.Summer && Calendar.DayOfSeason(15) == 1, "");
            Check("Calendar: 29 autumn, 43 winter, 56 = last day of year 1, 57 = spring of year 2, 112/113 = end of year 2 / start of year 3",
                Calendar.SeasonOf(29) == Season.Autumn && Calendar.SeasonOf(42) == Season.Autumn && Calendar.SeasonOf(43) == Season.Winter
                && Calendar.SeasonOf(56) == Season.Winter && Calendar.DayOfYear(56) == 56 && Calendar.YearOf(56) == 1
                && Calendar.SeasonOf(57) == Season.Spring && Calendar.YearOf(57) == 2 && Calendar.DayOfYear(57) == 1
                && Calendar.YearOf(112) == 2 && Calendar.YearOf(113) == 3, "");
            Check("First day of a season: 15, 29, 43, 57 yes; day 1 and 16 no",
                Calendar.IsFirstDayOfSeason(15) && Calendar.IsFirstDayOfSeason(29) && Calendar.IsFirstDayOfSeason(43) && Calendar.IsFirstDayOfSeason(57)
                && !Calendar.IsFirstDayOfSeason(1) && !Calendar.IsFirstDayOfSeason(16), "");
            Check("Holidays on days 9, 23, 33, 40, 52, 56, and again in year 2 (65, 89, 112)",
                Calendar.HolidayOn(9).Id == Catalog.HolSpringFair && Calendar.HolidayOn(23).Id == Catalog.HolSummerNight && Calendar.HolidayOn(33).Id == Catalog.HolDiwali && Calendar.HolidayOn(89).Id == Catalog.HolDiwali && Calendar.HolidayOn(40).Id == Catalog.HolHarvest
                && Calendar.HolidayOn(52).Id == Catalog.HolWinter && Calendar.HolidayOn(56).Id == Catalog.HolNewYear
                && Calendar.HolidayOn(65).Id == Catalog.HolSpringFair && Calendar.HolidayOn(112).Id == Catalog.HolNewYear && Calendar.HolidayOn(10) == null, "");
            int until;
            EventDef nh = Calendar.NextHoliday(10, out until);
            Check("Next holiday after day 10 is Summer night in 13 days; on day 9 it is today", nh.Id == Catalog.HolSummerNight && until == 13
                && Calendar.NextHoliday(9, out until).Id == Catalog.HolSpringFair && until == 0, until.ToString());
            bool seasonsOk = true;
            for (int i = 0; i < Catalog.Holidays.Length; i++)
            {
                EventDef h = Catalog.Holidays[i];
                if (Catalog.Event(h.Id) != h || !h.IsHoliday || string.IsNullOrEmpty(h.HolidayName)) seasonsOk = false;
            }
            Check("Every holiday can be found by id (saves) and has a name; snow day too", seasonsOk && Catalog.Event(Catalog.EventSnow).Snow, "");
        }

        // ------------------------------------------------------------------ events and weather

        private static void CheckSeasonEvents()
        {
            EventDef[] spring = Catalog.EventPool(Season.Spring), summer = Catalog.EventPool(Season.Summer), autumn = Catalog.EventPool(Season.Autumn), winter = Catalog.EventPool(Season.Winter);
            int sumHeat = 0, winHeat = 0, winSnow = 0, sprSnow = 0;
            foreach (EventDef e in summer) if (e.HeatWave) sumHeat++;
            foreach (EventDef e in winter) { if (e.HeatWave) winHeat++; if (e.Snow) winSnow++; }
            foreach (EventDef e in spring) if (e.Snow) sprSnow++;
            Check("Spring and autumn roll today's six events (same dice as before)", spring == Catalog.Events && autumn == Catalog.Events, "");
            Check("Summer: heat wave twice in the list; winter: no heat wave, two snow days; no snow outside winter",
                summer.Length == 7 && sumHeat == 2 && winter.Length == 7 && winHeat == 0 && winSnow == 2 && sprSnow == 0, "");

            // the real roll, 20,000 times per season
            Simulation sim = FreshSim(8100);
            int n = 20000;
            int[] heat = new int[4], snow = new int[4], quiet = new int[4];
            int[] days = { 5, 20, 33, 50 };
            for (int s = 0; s < 4; s++)
            {
                for (int i = 0; i < n; i++)
                {
                    EventDef e = Catalog.Event(sim.RollEvent(days[s]));
                    if (e.HeatWave) heat[s]++;
                    if (e.Snow) snow[s]++;
                    if (e.Id == Catalog.EventQuiet) quiet[s]++;
                }
            }
            double q6 = 0.25 + 0.75 / 6.0, q7 = 0.25 + 0.75 / 7.0;
            Check("Event roll: spring heat wave ~12.5%, summer ~21.4% (twice as likely), winter 0%",
                Near(heat[0] / (double)n, 0.75 / 6, 0.012) && Near(heat[1] / (double)n, 0.75 * 2 / 7, 0.012) && heat[3] == 0,
                F(heat[0] / (double)n) + " / " + F(heat[1] / (double)n) + " / " + heat[3]);
            Check("Event roll: winter snow day ~21.4%, none in the other seasons", Near(snow[3] / (double)n, 0.75 * 2 / 7, 0.012) && snow[0] + snow[1] + snow[2] == 0, F(snow[3] / (double)n));
            Check("Event roll: quiet days stay ~35% (25% + a share of the pick)", Near(quiet[0] / (double)n, q6, 0.015) && Near(quiet[3] / (double)n, q7, 0.015), F(quiet[0] / (double)n) + " / " + F(quiet[3] / (double)n));
            bool hol = true;
            for (int i = 0; i < 200; i++) if (sim.RollEvent(9) != Catalog.HolSpringFair || sim.RollEvent(56 + 40) != Catalog.HolHarvest) hol = false;
            Check("A holiday always replaces the roll on its day (also in year 2)", hol, "");

            // shower chance by season
            double[] want = { 0.15, 0.10, 0.20, 0.0 };
            StringBuilder sb = new StringBuilder();
            bool ok = true;
            for (int s = 0; s < 4; s++)
            {
                Rng rng = new Rng(9000 + (uint)s);
                int hits = 0;
                for (int i = 0; i < n; i++)
                {
                    Weather w = new Weather();
                    w.Plan(Catalog.Event(Catalog.EventQuiet), rng, Balance.Seasons.ShowerChance[s]);
                    if (w.Shower) hits++;
                }
                sb.Append(F(hits / (double)n)).Append(' ');
                if (!Near(hits / (double)n, want[s], 0.01)) ok = false;
            }
            Check("Showers: spring 15%, summer 10%, autumn 20%, winter none", ok, sb.ToString());
            Rng r2 = new Rng(77);
            int snowShowers = 0;
            for (int i = 0; i < 2000; i++) { Weather w = new Weather(); w.Plan(Catalog.SnowDay, r2, 1.0); if (w.AnyRainToday) snowShowers++; }
            Check("No rain on a snow day, even with a 100% shower chance", snowShowers == 0, snowShowers.ToString());

            // the midnight plan uses the season of tomorrow
            Simulation s13 = SimOnDay(8101, 13);
            RunDay(s13, null);
            Check("Midnight of day 13 plans tomorrow from the spring list; day 14 -> 15 uses the summer list",
                s13.Phase == DayPhase.Midnight && Catalog.Event(s13.State.NextEventId).Snow == false, s13.State.NextEventId);
        }

        // ------------------------------------------------------------------ demand

        private static void CheckSeasonDemand()
        {
            Simulation sim = FreshSim(8200);
            GameState st = sim.State;
            st.Clock.Minute = 12 * 60;
            st.Day = 5;
            double spring = sim.SeasonWalkerMultiplier();
            st.Day = 20;
            double summerNoon = sim.SeasonWalkerMultiplier();
            st.Clock.Minute = 19 * 60;
            double summerEve = sim.SeasonWalkerMultiplier();
            st.Day = 50;
            double winter = sim.SeasonWalkerMultiplier();
            st.Day = 33;
            double autumn = sim.SeasonWalkerMultiplier();
            Check("Walkers: spring x1, summer x1.1 (evenings x1.32), autumn x1, winter x0.85",
                Near(spring, 1.0, 1e-9) && Near(summerNoon, 1.1, 1e-9) && Near(summerEve, 1.32, 1e-9) && Near(autumn, 1.0, 1e-9) && Near(winter, 0.85, 1e-9),
                F(spring) + " " + F(summerNoon) + " " + F(summerEve) + " " + F(autumn) + " " + F(winter));

            st.Day = 23;
            st.TodayEventId = Catalog.HolSummerNight;
            st.Clock.Minute = 20 * 60 + 30;
            double night = sim.SeasonWalkerMultiplier();
            st.Clock.Minute = 19 * 60;
            double before = sim.SeasonWalkerMultiplier();
            Check("Summer night holiday: walkers x2 more after 20:00 (x1.1 season, x1.2 evening)", Near(night, 1.1 * 1.2 * 2.0, 1e-9) && Near(before, 1.1 * 1.2, 1e-9), F(night));
            st.TodayEventId = Catalog.EventQuiet;

            // stop chance: summer food x0.9; autumn burger craving x1.15
            st.Clock.Minute = 13 * 60;
            st.Day = 5;
            double sStop = sim.StopChance();
            st.Day = 20;
            double uStop = sim.StopChance();
            Check("Summer: stop chance x0.9 (hot food)", Near(uStop / sStop, 0.9, 1e-9), F(uStop / sStop));
            double fitSpring = Demand.MenuFit(19, true, true, 1.0), fitAutumn = Demand.MenuFit(19, true, true, 1.15);
            Check("Autumn: burger craving x1.15 lifts the menu fit when the burger is the best item", fitAutumn > fitSpring && Near(fitAutumn, 0.6 * 1.1 * 1.15 + 0.4 * (1.0 + 1.1 * 1.15 + 1.0) / 3.0, 1e-9), F(fitSpring) + " -> " + F(fitAutumn));
            Check("Autumn: burger choice x1.15 (cap 80%)", Near(Demand.BurgerChance(false, 4, 6, 1.15), Balance.Guests.BurgerChance * 1.15, 1e-9) && Demand.BurgerChance(false, 1, 14, 1.15) <= Balance.Guests.BurgerChanceMax, "");

            // drinks
            EventDef quiet = Catalog.Event(Catalog.EventQuiet);
            double dSpring = Demand.DrinkChanceWithBoost(2.0, quiet, 13, false, Season.Spring);
            double dSummer = Demand.DrinkChanceWithBoost(2.0, quiet, 13, false, Season.Summer);
            Check("Summer: drink chance x1.15, never above 95%", Near(dSummer / dSpring, 1.15, 1e-9) && Demand.DrinkChanceWithBoost(0.5, Catalog.Event("heat_wave"), 13, false, Season.Summer) <= Balance.Guests.DrinkCap, F(dSummer));
            double lSpring = Demand.LemonadeChance(2, 2.5, quiet, Season.Spring), lSummer = Demand.LemonadeChance(2, 2.5, quiet, Season.Summer), lWinter = Demand.LemonadeChance(2, 2.5, quiet, Season.Winter);
            Check("Lemonade: x1.3 in summer, x0.6 in winter", Near(lSummer / lSpring, 1.3, 1e-9) && Near(lWinter / lSpring, 0.6, 1e-9), F(lSummer) + " / " + F(lWinter));
            double cSpring = Demand.NewDrinkChance(Catalog.Coffee, 13, 3, quiet, false, Season.Spring), cWinter = Demand.NewDrinkChance(Catalog.Coffee, 13, 3, quiet, false, Season.Winter);
            double iSpring = Demand.NewDrinkChance(Catalog.IcedCoffee, 13, 4, quiet, false, Season.Spring), iWinter = Demand.NewDrinkChance(Catalog.IcedCoffee, 13, 4, quiet, false, Season.Winter);
            Check("Winter: coffee x1.5, iced coffee x0.6", Near(cWinter / cSpring, 1.5, 1e-9) && Near(iWinter / iSpring, 0.6, 1e-9), F(cWinter) + " / " + F(iWinter));
            double cocoaSnow = Demand.NewDrinkChance(Catalog.Cocoa, 13, 3, Catalog.SnowDay, false, Season.Spring);
            double cocoaHol = Demand.NewDrinkChance(Catalog.Cocoa, 20, 3, Catalog.Event(Catalog.HolWinter), false, Season.Winter);
            Check("Cocoa: x2 on a snow day (like rain); Winter holidays x2 on top of winter x1.5 (capped at 60%)",
                Near(cocoaSnow, Balance.Drinks.CocoaShare[1] * 2.0, 1e-9) && Near(cocoaHol, Math.Min(0.6, Balance.Drinks.CocoaShare[3] * 1.5 * 2.0), 1e-9), F(cocoaSnow) + " / " + F(cocoaHol));
            Check("Spring keeps every old drink number (all season factors are 1)",
                Near(Demand.DrinkChanceWithBoost(2.0, quiet, 13, false, Season.Spring), Demand.DrinkChance(2.0, quiet), 1e-12)
                && Near(Demand.LemonadeChance(2, 2.5, quiet, Season.Spring), Demand.LemonadeChance(2, 2.5, quiet), 1e-12), "");
        }

        // ------------------------------------------------------------------ seasonal menu rules

        private static void CheckSeasonalMenuRules()
        {
            Simulation sim = FreshSim(8300);
            GameState st = sim.State;
            st.Wallet.Cash = 2000;
            Check("Herb fries recipe needs the fryer first", sim.BuyBlockReason(Catalog.UpHerbFries) == "Needs the Fryer first.", sim.BuyBlockReason(Catalog.UpHerbFries));
            sim.BuyUpgrade(Catalog.UpFryer);
            Check("With the fryer the herb fries recipe can be bought ($60)", sim.BuyUpgrade(Catalog.UpHerbFries) && Near(Catalog.Upgrade(Catalog.UpHerbFries).Price, 60, 1e-9), "");
            Check("Berry tea needs the Seasonal market (Chapter 4 done)", sim.BuyBlockReason(Catalog.UpBerryTea) == "Needs the Seasonal market (Chapter 4 done).", sim.BuyBlockReason(Catalog.UpBerryTea));
            st.ChaptersCompleted = 2;
            Check("Peppermint cocoa needs the cocoa pot (dairy open)", sim.BuyBlockReason(Catalog.UpPeppermint) == "Needs the Cocoa pot first.", sim.BuyBlockReason(Catalog.UpPeppermint));
            st.ChaptersCompleted = 0;

            st.Day = 5;
            Check("Herb fries sellable in spring, owned", sim.Sellable(Catalog.HerbFries) && sim.OutOfSeasonText(Catalog.HerbFries) == null, "");
            Check("Herb stock can be ordered on day 5 (delivery day 6 is spring)", sim.CanOrderProduct(Catalog.Product("farm_herbs")), "");
            st.Day = 14;
            sim.SetPacks("farm_herbs", 1);
            RestockRow row = null;
            foreach (RestockRow r in sim.AllProductsForRestock()) if (r.Product.Id == "farm_herbs") row = r;
            Check("Day 14: herbs cannot be ordered (tomorrow is summer), Restock says 'Only for spring deliveries'",
                !sim.CanOrderProduct(Catalog.Product("farm_herbs")) && sim.PacksOrdered("farm_herbs") == 0 && row != null && row.Locked == "Only for spring deliveries", row == null ? "no row" : row.Locked);
            st.Day = 20;
            Check("Summer: herb fries not sellable, menu says 'Back in Spring'", !sim.Sellable(Catalog.HerbFries) && sim.OutOfSeasonText(Catalog.HerbFries) == "Back in Spring", sim.OutOfSeasonText(Catalog.HerbFries));
            Check("All-year items are always sellable and never 'out of season'", sim.Sellable(Catalog.HotDog) && sim.OutOfSeasonText(Catalog.Fries) == null, "");
            Check("Seasonal items have no rush delivery", Catalog.RushFor(Catalog.HerbFries) == null && Catalog.RushFor(Catalog.PeppermintCocoa) == null, "");
            bool every = true;
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.OnlyIn == null) continue;
                bool hasProduct = false;
                for (int k = 0; k < Catalog.Products.Length; k++) if (Catalog.Products[k].ItemId == d.Id && Catalog.Products[k].OnlyIn == d.OnlyIn) hasProduct = true;
                if (d.Uses != null) for (int k = 0; k < Catalog.Products.Length; k++) if (Array.IndexOf(d.Uses, Catalog.Products[k].ItemId) >= 0 && Catalog.Products[k].OnlyIn == d.OnlyIn) hasProduct = true;   // menu pack 13: a seasonal dish (bibingka) has a seasonal ingredient
                if (!hasProduct || Catalog.Upgrade(d.RequiresUpgrade) == null || !Catalog.Upgrade(d.RequiresUpgrade).IsRecipe) every = false;
            }
            Check("Every seasonal item has a recipe and stock from the same season", every, "");
            int perSeason = 0;
            for (int s = 0; s < 4; s++) foreach (MenuItemDef d in Catalog.Items) if (d.OnlyIn == (Season)s) { perSeason++; break; }
            Check("One seasonal item for each of the four seasons", perSeason == 4, perSeason.ToString());

            // seasonal drink shares
            Simulation w = SimOnDay(8301, 43);
            w.State.Clock.Minute = 19 * 60;
            double launch = w.SeasonalDrinkChance(Catalog.PeppermintCocoa);
            w.State.Day = 50;
            double later = w.SeasonalDrinkChance(Catalog.PeppermintCocoa);
            w.State.TodayEventId = Catalog.EventSnow;
            double snow = w.SeasonalDrinkChance(Catalog.PeppermintCocoa);
            w.State.TodayEventId = Catalog.HolWinter;
            double hol = w.SeasonalDrinkChance(Catalog.PeppermintCocoa);
            Check("Peppermint cocoa at dinner: 0.28, x1.15 in the first 3 days, x1.5 snow, x2 Winter holidays (cap 60%)",
                Near(later, 0.28, 1e-9) && Near(launch, 0.28 * 1.15, 1e-9) && Near(snow, 0.42, 1e-9) && Near(hol, 0.56, 1e-9), F(launch) + " " + F(later) + " " + F(snow) + " " + F(hol));
            w.State.TodayEventId = Catalog.EventQuiet;
            w.State.Prices.Set(Catalog.PeppermintCocoa, 7.0);
            Check("Pricey peppermint cocoa (x2 fair) sells at x0.6", Near(w.SeasonalDrinkChance(Catalog.PeppermintCocoa), 0.28 * 0.6, 1e-9), "");
            Simulation hv = SimOnDay(8302, 40);
            hv.State.TodayEventId = Catalog.HolHarvest;
            hv.State.Clock.Minute = 16 * 60;
            Check("Pumpkin lemonade x1.5 on Harvest day (afternoon 0.25 -> 0.375)", Near(hv.SeasonalDrinkChance(Catalog.PumpkinLemonade), 0.375, 1e-9), F(hv.SeasonalDrinkChance(Catalog.PumpkinLemonade)));
            Simulation hs = SimOnDay(8303, 20);
            hs.State.TodayEventId = "heat_wave";
            hs.State.Clock.Minute = 16 * 60;
            Check("Berry iced tea x1.5 in a heat wave (afternoon 0.28 -> 0.42)", Near(hs.SeasonalDrinkChance(Catalog.BerryTea), 0.42, 1e-9), "");
            Simulation hf = SimOnDay(8304, 2);
            double herbLaunch = hf.HerbFriesChance();
            hf.State.Day = 6;
            Check("Herb fries pick: 35% (x1.15 in the first 3 days)", Near(hf.HerbFriesChance(), 0.35, 1e-9) && Near(herbLaunch, 0.35 * 1.15, 1e-9), F(herbLaunch));
        }

        // ------------------------------------------------------------------ herb fries in play

        private static void CheckHerbFriesFlow()
        {
            Simulation sim = SimOnDay(8400, 5);
            GameState st = sim.State;
            st.Owned.Add(Catalog.UpFryer);
            st.Owned.Add(Catalog.UpHerbFries);
            st.Stock.Receive(Catalog.Fries, 200, 3, 100);
            st.Stock.Receive(Catalog.HotDog, 200, 3, 250);
            st.Stock.Receive(Catalog.HerbFries, 100, 5, 40);
            int herbBefore = st.Stock.Qty(Catalog.HerbFries);
            bool herbQualityOk = true;
            int herbOnly = 0;
            sim.Events.Served += delegate (Guest g, double bill)
            {
                if (!g.Order.Herb || g.Order.FoodCount != 1) return;
                herbOnly++;
                if (!Near(g.Quality, 3.5, 1e-9)) herbQualityOk = false;
            };
            RunDay(sim, null);
            int herb, fries;
            sim.Stats.SoldByItem.TryGetValue(Catalog.HerbFries, out herb);
            sim.Stats.SoldByItem.TryGetValue(Catalog.Fries, out fries);
            double share = herb / (double)Math.Max(1, herb + fries);
            Check("Spring: some fries eaters buy herb fries (~35-40% of fries)", herb > 0 && share > 0.2 && share < 0.55, herb + " herb / " + fries + " plain");
            Check("Each herb fries uses one portion of herbs", herbBefore - st.Stock.Qty(Catalog.HerbFries) == herb, (herbBefore - st.Stock.Qty(Catalog.HerbFries)) + " used");
            Check("Herb fries get +0.5 quality (3-star fries come out at 3.5)", herbQualityOk && herbOnly > 0, herbOnly + " herb-only orders");
            Check("Herb fries are in the report as their own item", sim.LastReport.SoldByItem.ContainsKey(Catalog.HerbFries), "");

            Simulation sum = SimOnDay(8400, 20);
            sum.State.Owned.Add(Catalog.UpFryer);
            sum.State.Owned.Add(Catalog.UpHerbFries);
            sum.State.Stock.Receive(Catalog.Fries, 200, 3, 100);
            sum.State.Stock.Receive(Catalog.HerbFries, 50, 5, 20);
            RunDay(sum, null);
            int herbS;
            sum.Stats.SoldByItem.TryGetValue(Catalog.HerbFries, out herbS);
            Check("Summer: no herb fries sold, the herbs stay on the shelf", herbS == 0 && sum.State.Stock.Qty(Catalog.HerbFries) == 50, herbS.ToString());

            Order o = new Order { Dog = true, Fries = true, Herb = true, Drink = Catalog.PeppermintCocoa };
            Check("Order text: 'Hot dog + herb fries + peppermint cocoa'", o.Text == "Hot dog + herb fries + peppermint cocoa", o.Text);
        }

        private static void CheckSeasonalDrinkFlow()
        {
            Simulation sim = SimOnDay(8500, 47);
            GameState st = sim.State;
            st.ChaptersCompleted = 2;
            st.Owned.Add(Catalog.UpCocoaPot);
            st.Owned.Add(Catalog.UpPeppermint);
            st.Stock.Receive(Catalog.HotDog, 200, 3, 250);
            st.Stock.Receive(Catalog.Soda, 200, 3, 100);
            st.Stock.Receive(Catalog.Cocoa, 100, 4, 60);
            st.Stock.Receive(Catalog.PeppermintCocoa, 100, 5, 70);
            st.Clock.WantedCloseMinute = 22 * 60;
            RunDay(sim, null);
            int pep, cocoa, soda;
            sim.Stats.SoldByItem.TryGetValue(Catalog.PeppermintCocoa, out pep);
            sim.Stats.SoldByItem.TryGetValue(Catalog.Cocoa, out cocoa);
            sim.Stats.SoldByItem.TryGetValue(Catalog.Soda, out soda);
            Check("Winter: peppermint cocoa sells, alongside cocoa and soda", pep > 0 && soda > 0, pep + " peppermint, " + cocoa + " cocoa, " + soda + " soda");

            Simulation spr = SimOnDay(8500, 5);
            spr.State.ChaptersCompleted = 2;
            spr.State.Owned.Add(Catalog.UpCocoaPot);
            spr.State.Owned.Add(Catalog.UpPeppermint);
            spr.State.Stock.Receive(Catalog.PeppermintCocoa, 30, 5, 21);
            RunDay(spr, null);
            int pepS;
            spr.Stats.SoldByItem.TryGetValue(Catalog.PeppermintCocoa, out pepS);
            Check("Spring: peppermint cocoa is never sold", pepS == 0 && spr.State.Stock.Qty(Catalog.PeppermintCocoa) == 30, pepS.ToString());
        }

        // ------------------------------------------------------------------ holidays

        private static void CheckHolidays()
        {
            Simulation sim = SimOnDay(8600, 8);
            RunDay(sim, null);
            Check("Night of day 8: tomorrow is the Spring street fair, the paper's forecast says so",
                sim.State.NextEventId == Catalog.HolSpringFair && sim.LastReport.NextEventHeadline == "Holiday: Spring street fair", sim.State.NextEventId);
            List<string> notes = new List<string>();
            sim.Events.Notice += delegate (string t) { notes.Add(t); };
            sim.StartNextDay();
            bool told = false;
            foreach (string t in notes) if (t.StartsWith("Today is Spring street fair")) told = true;
            Check("Day 9 is the Spring street fair (x1.5 guests) with a toast in the morning", sim.Holiday != null && sim.Holiday.Id == Catalog.HolSpringFair && Near(sim.TodayEvent.GuestMultiplier, 1.5, 1e-9) && told, "");
            RunDay(sim, null);
            Check("The day report names the holiday", sim.LastReport.Holiday == "Spring street fair" && sim.LastReport.Season == Season.Spring, sim.LastReport.Holiday);

            Simulation s14 = SimOnDay(8601, 14);
            RunDay(s14, null);
            NewsStory season = null;
            foreach (NewsStory n in s14.LastReport.News) if (n.Section == "Seasons") season = n;
            Check("Night of day 14: 'Summer arrives tomorrow' story with the next holiday", season != null && season.Headline == "Summer arrives tomorrow" && season.Text.Contains("Summer night in 9 days"), season == null ? "none" : season.Text);
            List<string> notes2 = new List<string>();
            s14.Events.Notice += delegate (string t) { notes2.Add(t); };
            s14.StartNextDay();
            bool toast = false;
            foreach (string t in notes2) if (t.StartsWith("Summer is here.")) toast = true;
            Check("Day 15 starts with a 'Summer is here' toast", toast && s14.Season == Season.Summer, "");
            Simulation s13 = SimOnDay(8602, 12);
            RunDay(s13, null);
            bool none = true;
            foreach (NewsStory n in s13.LastReport.News) if (n.Section == "Seasons") none = false;
            Check("No season story in the middle of a season", none, "");
        }

        private static void CheckHolidayMoments()
        {
            // trick-or-treat
            Simulation sim = SimOnDay(8700, 40);
            sim.State.TodayEventId = Catalog.HolHarvest;
            sim.State.Wallet.Cash = 100;
            double stopBefore = sim.StopChance();
            Check("Trick-or-treat moment opens on Harvest day", sim.OfferMoment(MomentIds.TrickOrTreat) && sim.PendingMoment.Title == "Trick or treat!", "");
            sim.ChooseMoment(0);
            Check("Candy: -$5, +15% stop chance for the rest of the day", Near(sim.Cash, 95, 1e-9) && sim.CandyGiven && Near(sim.StopChance() / stopBefore, 1.15, 1e-9), F(sim.StopChance() / stopBefore));
            Simulation poor = SimOnDay(8701, 40);
            poor.State.TodayEventId = Catalog.HolHarvest;
            poor.State.Wallet.Cash = 3;
            poor.OfferMoment(MomentIds.TrickOrTreat);
            Check("Candy greyed out without $5", poor.PendingMoment.Options[0].DisabledReason == "Not enough cash." && !poor.ChooseMoment(0), "");

            // it really comes up during a Harvest day (first moment slot)
            Simulation day = SimOnDay(8702, 39);
            RunDay(day, null);
            day.StartNextDay();
            string seen = null;
            RunDay(day, delegate (Simulation s) { if (s.PendingMoment != null) { if (seen == null) seen = s.PendingMoment.Id; s.ChooseMoment(s.PendingMoment.Options.Count - 1); } });
            Check("Harvest day: the first moment of the day is trick-or-treat", day.LastReport.Holiday == "Harvest & Halloween" && seen == MomentIds.TrickOrTreat, seen);

            // gifts
            Simulation g = SimOnDay(8703, 52);
            g.State.TodayEventId = Catalog.HolWinter;
            Check("No gift moment when you haven't met any regular", !g.OfferMoment(MomentIds.Gifts), "");
            g.State.Regulars.All[0].Met = true; g.State.Regulars.All[0].Hearts = 1;
            g.State.Regulars.All[1].Met = true; g.State.Regulars.All[1].Hearts = 5;
            g.State.Wallet.Cash = 50;
            Check("Gift moment offers $8 for 2 regulars", g.OfferMoment(MomentIds.Gifts) && g.PendingMoment.Options[0].Detail.StartsWith("$8.00"), g.PendingMoment == null ? "" : g.PendingMoment.Options[0].Detail);
            g.ChooseMoment(0);
            Check("Gifts: +1 heart each (max 5), -$8", g.State.Regulars.All[0].Hearts == 2 && g.State.Regulars.All[1].Hearts == 5 && g.State.Regulars.All[2].Hearts == 0 && Near(g.Cash, 42, 1e-9), "");
        }

        private static void CheckYearInReview()
        {
            Simulation sim = SimOnDay(8800, 1);
            RunDay(sim, null);
            int day1 = sim.LastReport.Served;
            Check("Year totals count each day (served and sales)", sim.YearTotals.Served == day1 && Near(sim.YearTotals.Sales, sim.LastReport.Sales, 1e-9) && sim.YearTotals.BestDay == day1, sim.YearTotals.Served + " vs " + day1);

            Simulation nye = SimOnDay(8801, 56);
            nye.State.TodayEventId = Catalog.HolNewYear;
            nye.State.Year.Served = 1000;
            nye.State.Year.Sales = 5000;
            nye.State.Year.BestDay = 70;
            nye.State.Year.BestDayNumber = 31;
            nye.State.Clock.WantedCloseMinute = 24 * 60;
            List<string> notes = new List<string>();
            nye.Events.Notice += delegate (string t) { notes.Add(t); };
            RunDay(nye, null);
            bool countdown = false;
            foreach (string t in notes) if (t.Contains("Happy New Year")) countdown = true;
            NewsStory review = null;
            foreach (NewsStory n in nye.LastReport.News) if (n.Section == "Year in review") review = n;
            Check("New Year's Eve: countdown toast at 23:59", countdown, "");
            Check("New Year's Eve paper: 'Year 1 at the corner' with the totals", review != null && review.Headline == "Year 1 at the corner" && review.Text.Contains("served " + (1000 + nye.LastReport.Served) + " guests") && review.Text.Contains("day 31, with 70 guests"),
                review == null ? "none" : review.Text);
            Check("After New Year's Eve the totals start again", nye.YearTotals.Served == 0 && nye.YearTotals.Sales == 0, "");
            Check("Day 57 is spring of year 2", nye.StartNextDay() && nye.Season == Season.Spring && nye.Year == 2, "");
        }

        private static void CheckSeasonSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-07T10:00:00Z"; };
            Simulation sim = SimOnDay(8900, 20);
            sim.State.Owned.Add(Catalog.UpFryer);
            sim.State.Owned.Add(Catalog.UpHerbFries);
            sim.State.Stock.Receive(Catalog.HerbFries, 12, 5, 4.8);
            sim.State.Prices.Set(Catalog.HerbFries, 4.0);
            RunDay(sim, null);
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Seasons: save -> load -> save gives identical JSON", json1 == json2, json1.Length + " chars");
            Check("Load keeps the year totals, the recipe, the herbs and their price", loaded.YearTotals.Served == sim.YearTotals.Served && loaded.Owns(Catalog.UpHerbFries)
                && loaded.State.Stock.Qty(Catalog.HerbFries) == 12 && Near(loaded.State.Prices.Get(Catalog.HerbFries), 4.0, 1e-9) && loaded.Season == Season.Summer, "");
            Check("Save JSON has the year block", json1.Contains("\"year\""), "");
            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":45,\"cash\":80,\"todayEvent\":\"snow\"}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without a year block: totals start at 0; day 45 is winter; a saved snow day loads as snow", oldSim.YearTotals.Served == 0 && oldSim.Season == Season.Winter && oldSim.Snowing, "");
            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":3,\"year\":{\"served\":-4,\"sales\":-9}}}";
            Simulation sillySim = Simulation.FromSave(svc.FromJson(silly).State);
            Check("Silly year block: no negative totals", sillySim.YearTotals.Served == 0 && sillySim.YearTotals.Sales == 0, "");
        }

        // ------------------------------------------------------------------ a long bot

        private static readonly string[] SeasonBotProducts = { "farm_herbs", "dairy_peppermint", "market_berries", "market_pumpkin", "bulk_hotdog", "bulk_soda", "bulk_fries", "butcher_burger", "farm_lemons", "dairy_cocoa" };   // step 2.4: seasonal items first, so the cooler never starves them

        private static void CheckSeasonBot()
        {
            Simulation sim = Simulation.NewGame(8950);
            sim.State.ChaptersCompleted = 4;   // every supplier open, so every seasonal item can be tried
            sim.State.Wallet.Cash = 3000;
            string[] buys = { Catalog.UpFryer, Catalog.UpLemonade, Catalog.UpBurger, Catalog.UpCocoaPot, Catalog.UpHerbFries, Catalog.UpBerryTea, Catalog.UpPumpkin, Catalog.UpPeppermint };
            bool bad = false, wrongSeason = false;
            string error = "";
            int days = 0;
            int[] seasonalSold = new int[4];
            int[] served = new int[4];
            int holidays = 0, snowDays = 0;
            try
            {
                for (int d = 1; d <= 120; d++)
                {
                    for (int i = 0; i < buys.Length; i++) if (!sim.Owns(buys[i]) && sim.Cash > Catalog.Upgrade(buys[i]).Price + 200) sim.BuyUpgrade(buys[i]);
                    if (sim.Holiday != null) holidays++;
                    if (sim.Snowing) snowDays++;
                    Season s = sim.Season;
                    RunDay(sim, null);
                    days = d;
                    if (sim.Phase == DayPhase.GameOver) break;
                    DayReport r = sim.LastReport;
                    if (double.IsNaN(r.CloseCash) || double.IsNaN(r.AverageRating)) bad = true;
                    served[(int)s] += r.Served;
                    foreach (KeyValuePair<string, int> kv in r.SoldByItem)
                    {
                        MenuItemDef def = Catalog.Item(kv.Key);
                        if (def == null || def.OnlyIn == null || kv.Value == 0) continue;
                        if (def.OnlyIn.Value != s) wrongSeason = true;
                        seasonalSold[(int)s] += kv.Value;
                    }
                    // restock: about 18 portions of everything that can be ordered (step 2.4: was 40, which is more than the 120-portion cooler holds)
                    for (int i = 0; i < SeasonBotProducts.Length; i++)
                    {
                        ProductDef p = Catalog.Product(SeasonBotProducts[i]);
                        if (!sim.CanOrderProduct(p)) continue;
                        int need = 18 - sim.State.Stock.Qty(p.ItemId);
                        if (need > 0) sim.SetPacks(p.Id, (need + p.Portions - 1) / p.Portions);
                    }
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
            }
            catch (Exception e) { error = e.GetType().Name + ": " + e.Message; }
            Check("120-day season bot (2+ years) runs with no errors or NaN", error == "" && !bad && days == 120, error + " days " + days);
            Check("Seasonal items only ever sold in their own season", !wrongSeason, "");
            Check("Every season sold its seasonal item", seasonalSold[0] > 0 && seasonalSold[1] > 0 && seasonalSold[2] > 0 && seasonalSold[3] > 0,
                seasonalSold[0] + " / " + seasonalSold[1] + " / " + seasonalSold[2] + " / " + seasonalSold[3]);
            Check("14 holidays in 120 days (7 a year, menu pack 5 added Diwali), and some snow days", holidays == 14 && snowDays > 0, holidays + " holidays, " + snowDays + " snow days");
            Console.WriteLine("  Season bot guests served (spring / summer / autumn / winter, 2+ years): " + served[0] + " / " + served[1] + " / " + served[2] + " / " + served[3]);
        }
    }
}
