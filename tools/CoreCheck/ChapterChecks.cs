using System;
using System.Collections.Generic;
using Cafe.Core;
using Newtonsoft.Json;

namespace CoreCheck
{
    /// <summary>Checks for step 4.2 (Chapters 4 and 5, menu switches for the classic food). See docs/specs/4.2-chapters-4-5.md.</summary>
    internal static partial class Program
    {
        private static void CheckChapters42()
        {
            CheckChapter42Catalog();
            CheckChapter4Goals();
            CheckChapter5Goals();
            CheckChapter42Saves();
            CheckClassicSwitchRules();
            CheckClassicSwitchOrders();
            CheckClassicSwitchSpecialist();
        }

        private static void CheckChapter42Catalog()
        {
            Check("4.2: Chapter 4 is \"Neighbourhood name\" and Chapter 5 \"Talk of the town\", 4 goals each",
                ProgressCatalog.Chapters[3].Name == "Neighbourhood name" && ProgressCatalog.Chapters[4].Name == "Talk of the town"
                && ProgressCatalog.Chapters[3].Goals.Length == 4 && ProgressCatalog.Chapters[4].Goals.Length == 4, "");
            HashSet<string> ids = new HashSet<string>();
            int n = 0;
            foreach (ChapterDef c in ProgressCatalog.Chapters) foreach (GoalDef g in c.Goals) { ids.Add(g.Id); n++; }
            Check("4.2: every goal id is different", ids.Count == n, ids.Count + " / " + n);
            Check("4.2: unlocks: truck and Seasonal market at Chapter 4 done, HR stays at Chapter 3",
                Balance.Truck.ChaptersNeeded == 4 && Catalog.Supplier(Catalog.SupMarket).UnlockChapters == 4 && Balance.Hr.UnlockChapter == 3, "");
            Check("4.2: titles: none before Chapter 3, Street Legend after 3 and 4, Talk of the Town after 5",
                ProgressCatalog.TitleFor(2) == "" && ProgressCatalog.TitleFor(3) == "Street Legend" && ProgressCatalog.TitleFor(4) == "Street Legend" && ProgressCatalog.TitleFor(5) == "Talk of the Town", "");
            Check("4.2: the truck's locked text names Chapter 4", Simulation.TruckLockedText == "Unlocks with Chapter 4", Simulation.TruckLockedText);
        }

        /// <summary>A stand sim with Chapters 1-3 done.</summary>
        private static Simulation Ch3Done(uint seed)
        {
            Simulation sim = FreshSim(seed);
            sim.State.ChaptersCompleted = 3;
            return sim;
        }

        private static void CheckChapter4Goals()
        {
            Simulation early = FreshSim(4201);
            early.State.ChaptersCompleted = 2;
            early.State.BestDayServed = 200;
            early.CheckProgressNow();
            Check("4.2: Chapter 4 goals do not tick before Chapter 3 is done", !early.Progress.GoalDone("day120"), "");

            Simulation sim = Ch3Done(4202);
            GameState st = sim.State;
            Check("4.2: the stand is not a rented restaurant (rent14 = 0)", ProgressCatalog.Goal("rent14").Value(sim) == 0, "");
            st.BestDayServed = 119;
            Check("4.2: 119 guests is not enough for 'Serve 120'", ProgressCatalog.Goal("day120").Value(sim) < 120, "");
            string[] good = { MenuMixState.SpecialistPrefix + "american", MenuMixState.Diner, MenuMixState.TexMex, MenuMixState.ItalianCafe };
            string[] bad = { "", MenuMixState.Mixed, MenuMixState.MixedPoor, MenuMixState.FoodCourt };
            bool ok = true;
            foreach (string l in good) { st.MenuMix.Label = l; if (ProgressCatalog.Goal("known").Value(sim) != 1) ok = false; }
            foreach (string l in bad) { st.MenuMix.Label = l; if (ProgressCatalog.Goal("known").Value(sim) != 0) ok = false; }
            Check("4.2: 'Get known' counts Specialist and the three Good pairs, not Eatery or Food court", ok, "");

            Simulation r = IResto(4203, "office");
            r.State.ChaptersCompleted = 3;
            r.State.City.NightsRented = 13;
            Check("4.2: rent14 reads the nights at the restaurant", ProgressCatalog.Goal("rent14").Value(r) == 13, "");
            r.State.City.NightsRented = 14;
            r.State.BestDayServed = 120;
            r.State.Progress.BestProfit = 400;
            r.State.MenuMix.Label = MenuMixState.SpecialistPrefix + "american"; r.State.MenuMix.Name = "American Specialist";
            double cash = r.State.Wallet.Cash;
            bool marketBefore = r.SupplierUnlocked(Catalog.SupMarket), truckBefore = r.TruckUnlocked;
            r.CheckProgressNow();
            Check("4.2: finishing Chapter 4 pays $1,000 and opens the truck and the Seasonal market",
                r.State.ChaptersCompleted == 4 && Near(r.State.Wallet.Cash - cash, 1000, 1e-9) && !marketBefore && !truckBefore && r.SupplierUnlocked(Catalog.SupMarket) && r.TruckUnlocked,
                r.State.ChaptersCompleted + " " + F(r.State.Wallet.Cash - cash));
            Check("4.2: the Chapter 4 reward counts as a reward, not profit", r.State.Ledger.Rewards >= 1000 - 1e-9, F(r.State.Ledger.Rewards));
        }

        private static void CheckChapter5Goals()
        {
            Simulation sim = Ch3Done(4204);
            GameState st = sim.State;
            st.ChaptersCompleted = 4;
            st.Progress.TruckDayDone(49, 4.8);
            st.Progress.TruckDayDone(80, 3.9);
            Check("4.2: truck days count; 49 served or 3.9 stars is not a 4-star day", st.Progress.TruckTrips == 2 && !st.Progress.TruckStar, st.Progress.TruckTrips.ToString());
            st.Progress.TruckDayDone(50, 4.0);
            Check("4.2: 50 served at 4.0 stars is a 4-star truck day", st.Progress.TruckTrips == 3 && st.Progress.TruckStar, "");
            st.LifetimeServed = 5000;
            st.Wallet.Cash = 4999;
            sim.CheckProgressNow();
            Check("4.2: $4,999 is not enough to finish Chapter 5", st.ChaptersCompleted == 4 && st.Progress.GoalDone("truck3") && st.Progress.GoalDone("served5000"), "");
            st.Wallet.Cash = 5000;
            sim.CheckProgressNow();
            Check("4.2: finishing Chapter 5 pays $1,500 and gives the Talk of the Town title", st.ChaptersCompleted == 5 && Near(st.Wallet.Cash, 6500, 1e-9)
                && ProgressCatalog.TitleFor(st.ChaptersCompleted) == ProgressCatalog.TownTitle, F(st.Wallet.Cash));
            sim.CheckProgressNow();
            Check("4.2: nothing past Chapter 5 (no crash, no extra reward)", st.ChaptersCompleted == 5 && Near(st.Wallet.Cash, 6500, 1e-9), "");
        }

        private static void CheckChapter42Saves()
        {
            Simulation sim = FreshSim(4205);
            sim.State.Progress.TruckDayDone(60, 4.2);
            sim.State.Progress.TruckDayDone(20, 3.0);
            SaveState a = new SaveState();
            sim.State.Save(a);
            string json = JsonConvert.SerializeObject(a);
            Simulation b = Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(json));
            Check("4.2: truck trips and the 4-star truck day are saved", b.State.Progress.TruckTrips == 2 && b.State.Progress.TruckStar, b.State.Progress.TruckTrips.ToString());
            SaveState c = new SaveState();
            b.State.Save(c);
            Check("4.2: save -> load -> save is identical", JsonConvert.SerializeObject(c) == json, "");
            a.Progress.TruckTrips = -7; a.Progress.TruckStar = false;
            Simulation d = Simulation.FromSave(a);
            Check("4.2: a silly negative trip count loads as 0", d.State.Progress.TruckTrips == 0 && !d.State.Progress.TruckStar, d.State.Progress.TruckTrips.ToString());
            Simulation fresh = FreshSim(4206);
            SaveState e = new SaveState();
            fresh.State.Save(e);
            Check("4.2: a game with no truck days writes no new fields", !JsonConvert.SerializeObject(e).Contains("truckTrips") && !JsonConvert.SerializeObject(e).Contains("truckStar"), "");
        }

        private static void CheckClassicSwitchRules()
        {
            Simulation stand = Ch3Done(4207);
            stand.State.Wallet.Cash = 5000;
            stand.BuyUpgrade("fryer"); stand.BuyUpgrade("burger");
            Check("4.2: at the stand the hot dog cannot be switched off", !stand.SetOnMenu(Catalog.HotDog, false) && stand.OnMenuBlockReason(Catalog.HotDog, false).StartsWith("Only at a restaurant"), stand.OnMenuBlockReason(Catalog.HotDog, false));
            stand.State.MenuMix.Off.Add(Catalog.Burger);   // e.g. switched off at a restaurant, then back at the stand
            Check("4.2: a classic item switched off at a restaurant is on again at the stand", !stand.SwitchedOff(Catalog.Burger) && stand.Sellable(Catalog.Burger), "");

            Simulation r = IResto(4208, "office");
            r.BuyUpgrade("fryer"); r.BuyUpgrade("burger");
            Check("4.2: at a restaurant the hot dog can be switched off and is no longer sold", r.SetOnMenu(Catalog.HotDog, false) && !r.Sellable(Catalog.HotDog) && r.SwitchedOff(Catalog.HotDog), "");
            Check("4.2: the burger too", r.SetOnMenu(Catalog.Burger, false) && !r.Sellable(Catalog.Burger), "");
            Check("4.2: the last food on the menu (fries) cannot be switched off", !r.SetOnMenu(Catalog.Fries, false) && r.OnMenuBlockReason(Catalog.Fries, false) == "Keep at least one food on the menu.", r.OnMenuBlockReason(Catalog.Fries, false) ?? "null");
            Check("4.2: sodas still cannot be switched off", !r.SetOnMenu(Catalog.Soda, false), "");
            IMachines(r, "pasta");
            Check("4.2: with spaghetti on, the fries can go too", r.SetOnMenu(Catalog.Fries, false) && !r.Sellable(Catalog.Fries), r.OnMenuBlockReason(Catalog.Fries, false) ?? "");
            Check("4.2: and the spaghetti is then the last food", !r.SetOnMenu(Catalog.Spaghetti, false), r.OnMenuBlockReason(Catalog.Spaghetti, false) ?? "null");
            Check("4.2: switching back on works", r.SetOnMenu(Catalog.HotDog, true) && r.Sellable(Catalog.HotDog), "");

            r.State.Stock.Receive(Catalog.Burger, 20, 3.0, 10);
            Tray t = r.State.Warmer.Get(Catalog.Burger);
            t.PrepAhead = true; t.Target = 3;
            Check("4.2: nothing is prepped ahead for a dish that is off", !r.PrepWanted(t), "");
            r.SetOnMenu(Catalog.Burger, true);
            r.State.ChaptersCompleted = Balance.Deals.UnlockChapter;
            r.State.Deals.Combos.Add(new Combo { Main = Catalog.HotDog, Fries = true, Drink = false, Price = 6 });
            r.SetOnMenu(Catalog.Fries, true);
            bool before = r.ComboActive(r.State.Deals.Combos[0]);
            r.SetOnMenu(Catalog.Fries, false);
            Check("4.2: a combo with fries stops while the fries are off", before && !r.ComboActive(r.State.Deals.Combos[0]), "");
        }

        private static void CheckClassicSwitchOrders()
        {
            Simulation r = IResto(4209, "office");
            r.BuyUpgrade("fryer"); r.BuyUpgrade("burger");
            r.State.Stock.Receive(Catalog.HotDog, 400, 3.0, 100);
            r.State.Stock.Receive(Catalog.Burger, 400, 3.0, 100);
            r.State.Stock.Receive(Catalog.Fries, 400, 3.0, 100);
            r.State.Stock.Receive(Catalog.Soda, 400, 3.0, 100);
            r.SetOnMenu(Catalog.HotDog, false);
            int dogs = 0, burgers = 0, n = 0;
            for (int i = 0; i < 200; i++)
            {
                Guest g = IOrder(r);
                if (g == null) continue;
                n++;
                if (g.Order.Dog) dogs++;
                if (g.Order.Burger) burgers++;
            }
            Check("4.2: with the hot dog off, 200 guests order no hot dogs (burgers instead)", n > 150 && dogs == 0 && burgers > 0, n + " orders, " + dogs + " dogs, " + burgers + " burgers");

            Regular okafor = r.State.Regulars.All.Find(x => x.Def.UsualDog && !x.Def.UsualFries);
            Guest rg = new Guest { Regular = okafor };
            Employee e = r.State.Staff.People[0];
            bool rolled = r.Service.RollOrder(rg, e, e);
            Check("4.2: a regular whose usual is a hot dog gets a burger, and it is not 'usual ready'", rolled && !rg.Order.Dog && rg.Order.Burger && !rg.UsualReady, rolled + "");

            r.SetOnMenu(Catalog.HotDog, true);
            r.SetOnMenu(Catalog.Burger, false);
            r.SetOnMenu(Catalog.Fries, false);
            int other = 0; n = 0;
            for (int i = 0; i < 200; i++)
            {
                Guest g = IOrder(r);
                if (g == null) continue;
                n++;
                if (g.Order.Burger || g.Order.Fries) other++;
            }
            Check("4.2: with burger and fries off, 200 guests order only hot dogs", n > 150 && other == 0, n + " orders, " + other + " with burger or fries");
        }

        /// <summary>The 3.8 note: an Italian Specialist label without letting the classic food run out.</summary>
        private static void CheckClassicSwitchSpecialist()
        {
            Simulation s = IResto(4210, "park");
            s.State.ChaptersCompleted = 3;
            s.BuyUpgrade("fryer"); s.BuyUpgrade("burger");
            IMachines(s, "oven", "pasta");
            s.SetOnMenu(Catalog.HotDog, false);
            s.SetOnMenu(Catalog.Burger, false);
            s.SetOnMenu(Catalog.Fries, false);
            int served = 0, classic = 0;
            for (int d = 0; d < 4; d++)
            {
                ISupplies(s, 600);
                Restock(s);
                RunDay(s, null);
                served += s.LastReport.Served;
                int k;
                if (s.Stats.CuisineSold.TryGetValue(Catalog.American, out k)) classic += k;
                CNextDay(s);
            }
            Check("4.2: classic food off, pizza and pasta on: guests are served, no American food is sold, the town calls you an Italian Specialist",
                served > 40 && classic == 0 && s.KnownAsName == "Italian Specialist", served + " served, " + classic + " American, label '" + s.KnownAsName + "'");
        }
    }
}
