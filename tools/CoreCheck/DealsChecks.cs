using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Step 2.2: stamp card and combos (spec docs/specs/2.2-loyalty-combos.md section 5).</summary>
    internal static partial class Program
    {
        private static void CheckDeals()
        {
            CheckDealsUnlock();
            CheckDealsCardRules();
            CheckDealsStrangers();
            CheckDealsComboRules();
            CheckDealsComboFlow();
            CheckDealsRegularCombo();
            CheckDealsReport();
            CheckDealsRng();
            CheckDealsSaves();
            CheckDealsBot();
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>What one served guest looked like when they paid.</summary>
        private sealed class DealServed
        {
            public double Bill, Paid, Fair;
            public bool Dog, Burger, Fries, Chili, Loaded, Combo, Free;
            public string Drink, RegId;
        }

        private static FieldInfo _dOrder, _dPaid, _dFair, _dOnCard;

        private static List<DealServed> WatchDeals(Simulation sim)
        {
            if (_dOrder == null)
            {
                BindingFlags f = BindingFlags.NonPublic | BindingFlags.Instance;
                _dOrder = typeof(Guest).GetField("Order", f);
                _dPaid = typeof(Guest).GetField("FoodPaid", f);
                _dFair = typeof(Guest).GetField("FoodFair", f);
                _dOnCard = typeof(Guest).GetField("OnCard", f);
            }
            List<DealServed> list = new List<DealServed>();
            sim.Events.Served += delegate (Guest g, double bill)
            {
                Order o = (Order)_dOrder.GetValue(g);
                list.Add(new DealServed
                {
                    Bill = bill, Paid = (double)_dPaid.GetValue(g), Fair = (double)_dFair.GetValue(g),
                    Dog = o.Dog, Burger = o.Burger, Fries = o.Fries, Chili = o.Chili, Loaded = o.Loaded, Drink = o.Drink,
                    Combo = g.IsComboBuyer, Free = g.IsFreeMeal, RegId = g.Regular == null ? null : g.Regular.Def.Id
                });
            };
            return list;
        }

        /// <summary>A fresh game with Chapter 2 done, the fryer, and plenty on the shelves (no regulars unless asked).</summary>
        private static Simulation DealsSim(uint seed, bool fryer, bool burger, int chapters)
        {
            Simulation sim = FreshSim(seed);
            sim.State.ChaptersCompleted = chapters;
            if (fryer) sim.State.Owned.Add(Catalog.UpFryer);
            if (burger) sim.State.Owned.Add(Catalog.UpBurger);
            Restock(sim);
            return sim;
        }

        private static void Restock(Simulation sim)
        {
            sim.State.Stock.Receive(Catalog.HotDog, 200, 3, 100);
            sim.State.Stock.Receive(Catalog.Soda, 200, 3, 50);
            if (sim.HasFryer) sim.State.Stock.Receive(Catalog.Fries, 200, 3, 60);
            if (sim.HasBurger) sim.State.Stock.Receive(Catalog.Burger, 200, 3, 200);
        }

        private static void EmptyShelf(Simulation sim, string itemId) { sim.State.Stock.Get(itemId).Qty = 0; }

        private static double DealsTotal(Simulation sim, bool burger, bool fries, bool drink)
        {
            Combo c = new Combo { Main = burger ? Catalog.Burger : Catalog.HotDog, Fries = fries, Drink = drink };
            return sim.ComboTotal(c);
        }

        // ------------------------------------------------------------------ unlock

        private static void CheckDealsUnlock()
        {
            Check("Deals numbers: unlock at Chapter 2, 10 stamps, x1.10 / x1.08, 15% card, 10% free, 2 combos, 50-110%, take 0.35 + 2.0 x saving in 0.10-0.90",
                Balance.Deals.UnlockChapter == 2 && Balance.Deals.StampsNeeded == 10 && Balance.Deals.RegularComeMultiplier == 1.10 && Balance.Deals.StopMultiplier == 1.08
                && Balance.Deals.StrangerCardChance == 0.15 && Balance.Deals.StrangerFreeChance == 0.10 && Balance.Deals.MaxCombosStand == 2
                && Balance.Deals.PriceMinFactor == 0.50 && Balance.Deals.PriceMaxFactor == 1.10 && Balance.Deals.TakeBase == 0.35 && Balance.Deals.TakePerSaving == 2.0
                && Balance.Deals.TakeMin == 0.10 && Balance.Deals.TakeMax == 0.90, "");

            Simulation sim = DealsSim(11000, true, true, 0);
            string reason = sim.DealsBlockReason();
            Check("Before Chapter 2 the Deals are locked with a reason: 'Unlocks with Chapter 2'", !sim.DealsUnlocked && reason == "Unlocks with Chapter 2" && sim.DealsLockedText == "Unlocks with Chapter 2", reason);
            bool card = sim.SetStampCard(true);
            bool add = sim.AddCombo(Catalog.HotDog, true, true);
            Check("...the card cannot be switched on and no combo can be added", !card && !add && !sim.Deals.StampOn && sim.Deals.Combos.Count == 0 && sim.AddComboBlockReason(Catalog.HotDog, true, true) != null, "");
            sim.State.ChaptersCompleted = 1;
            Check("...still locked after Chapter 1", !sim.DealsUnlocked && !sim.SetStampCard(true), "");
            sim.State.ChaptersCompleted = 2;
            Check("After Chapter 2 the card switches on and off and combos can be added", sim.DealsUnlocked && sim.DealsBlockReason() == null && sim.SetStampCard(true) && sim.Deals.StampOn && sim.SetStampCard(false) && !sim.Deals.StampOn
                && sim.AddCombo(Catalog.HotDog, true, true) && sim.Deals.Combos.Count == 1, "");

            // a card switched on in a save but not unlocked does nothing
            Simulation loc = DealsSim(11001, true, false, 1);
            double baseStop = loc.StopChance();
            loc.State.Deals.StampOn = true;
            Check("A card that is on but locked (Chapter 1) has no effect on the stop chance", !loc.StampActive && Near(loc.StopChance(), baseStop, 1e-12), "");
        }

        // ------------------------------------------------------------------ stamp card: regulars

        private static void CheckDealsCardRules()
        {
            // the 10th visit is free and the card resets
            bool freeOk = true, resetOk = true, billOk = true, servedOk = true, stockOk = true, ratioOk = true, totalOk = true;
            string why = "";
            for (uint seed = 11100; seed < 11106; seed++)
            {
                Simulation sim = RegSim(seed, "okafor", 10 * 60);
                sim.State.ChaptersCompleted = 2;
                Restock(sim);
                sim.SetStampCard(true);
                sim.State.Deals.Stamps["okafor"] = 9;
                int dogsBefore = sim.State.Stock.Qty(Catalog.HotDog);
                List<DealServed> seen = WatchDeals(sim);
                RegRun run = RunRegularDay(sim, false);
                DealServed okafor = seen.Find(d => d.RegId == "okafor");
                if (okafor == null) { freeOk = false; why = "seed " + seed + ": she was not served"; continue; }
                if (!okafor.Free || !run.Guest.IsFreeMeal) freeOk = false;
                if (sim.StampsOf("okafor") != 0) resetOk = false;
                if (okafor.Bill != 0.0 || okafor.Paid != 0.0 || okafor.Fair <= 0.0) billOk = false;   // paid 0 against the fair price = ratio 0, a "cheap" rating
                if (sim.LastReport.Served != seen.Count) servedOk = false;
                int dogs = 0;
                for (int i = 0; i < seen.Count; i++) if (seen[i].Dog && !seen[i].Chili) dogs++;
                if (sim.State.Stock.Qty(Catalog.HotDog) != dogsBefore - dogs) stockOk = false;   // the free dog still came off the shelf
                int sold; sim.LastReport.SoldByItem.TryGetValue(Catalog.HotDog, out sold);
                if (sold != dogs) ratioOk = false;
                if (sim.State.Deals.FreeMealsTotal < 1 || sim.LastReport.FreeMeals < 1) totalOk = false;
            }
            Check("A regular's 10th visit (card at 9) is free: the guest is marked free (6 seeds)", freeOk, why);
            Check("...and the card goes back to 0", resetOk, "");
            Check("...the bill is $0 and the price part is 0 against a fair price (counts as a low price in the rating)", billOk, "");
            Check("...a free meal still counts as served", servedOk, "");
            Check("...and still uses stock (hot dogs on the shelf go down by every hot dog served)", stockOk, "");
            Check("...and is counted in the items sold", ratioOk, "");
            Check("...the free meals total and today's report count it", totalOk, "");

            // stamps add up by one per served visit, card off adds nothing
            Simulation s3 = RegSim(11110, "okafor", 10 * 60);
            s3.State.ChaptersCompleted = 2;
            Restock(s3);
            s3.SetStampCard(true);
            s3.State.Deals.Stamps["okafor"] = 3;
            List<DealServed> w3 = WatchDeals(s3);
            RunRegularDay(s3, false);
            DealServed o3 = w3.Find(d => d.RegId == "okafor");
            Check("A served visit adds one stamp (3 to 4) and is paid in full", o3 != null && !o3.Free && s3.StampsOf("okafor") == 4 && Near(o3.Bill, s3.State.Prices.Get(Catalog.HotDog), 1e-9), o3 == null ? "no visit" : F(o3.Bill) + " / " + s3.StampsOf("okafor"));

            Simulation s4 = RegSim(11111, "okafor", 10 * 60);
            s4.State.ChaptersCompleted = 2;
            Restock(s4);
            s4.State.Deals.Stamps["okafor"] = 9;   // stamps are there but the card is off
            List<DealServed> w4 = WatchDeals(s4);
            RunRegularDay(s4, false);
            DealServed o4 = w4.Find(d => d.RegId == "okafor");
            Check("With the card off nothing is stamped and nothing is free (card kept at 9, full price)", o4 != null && !o4.Free && s4.StampsOf("okafor") == 9 && o4.Bill > 0 && s4.LastReport.FreeMeals == 0, "");

            // review fix: the card is judged when the order is taken. Card off at the order, switched on while she waits: no stamp.
            Simulation s5 = RegSim(11112, "okafor", 10 * 60);
            s5.State.ChaptersCompleted = 2;
            Restock(s5);
            s5.State.Deals.Stamps["okafor"] = 3;
            List<DealServed> w5 = WatchDeals(s5);
            bool switchedOn = false;
            RunDay(s5, delegate (Simulation s)
            {
                if (switchedOn) return;
                for (int i = 0; i < s.Guests.Count; i++)
                {
                    Guest g = s.Guests[i];
                    if (g.Regular == null || _dOrder.GetValue(g) == null || (bool)_dOnCard.GetValue(g)) continue;
                    s.SetStampCard(true);
                    switchedOn = true;
                    return;
                }
            });
            DealServed o5 = w5.Find(d => d.RegId == "okafor");
            Check("A visit ordered with the card off is not stamped even if the card is switched on before she is served (3 stays 3)", switchedOn && o5 != null && s5.StampsOf("okafor") == 3, switchedOn + " / " + (o5 == null ? "no visit" : s5.StampsOf("okafor") + ""));

            // come chance x1.10 only while on: same dice, so the plan with the card is a superset
            int more = 0, fewer = 0;
            for (uint seed = 11120; seed < 11160; seed++)
            {
                Simulation a = DealsSim(seed, false, false, 2);
                Simulation b = DealsSim(seed, false, false, 2);
                b.SetStampCard(true);
                RunDay(a, null); RunDay(b, null);
                b.State.Rng.State = a.State.Rng.State;
                a.StartNextDay(); b.StartNextDay();
                for (int i = 0; i < a.State.Regulars.All.Count; i++)
                {
                    bool pa = a.State.Regulars.All[i].Plan, pb = b.State.Regulars.All[i].Plan;
                    if (pb && !pa) more++;
                    if (pa && !pb) fewer++;
                }
            }
            Check("Regulars' come chance is x1.10 while the card is on: same dice, never fewer come, some extra ones do (" + more + " extra, " + fewer + " fewer)", more >= 5 && fewer == 0, more + " / " + fewer);

            RegularBook book = RegularBook.NewGame();
            book.All[0].Hearts = 5;
            int offN = 0, onN = 0, days = 4000;
            for (int d = 1; d <= days; d++)
            {
                RegularBook b1 = RegularBook.NewGame(); RegularBook b2 = RegularBook.NewGame();
                b1.PlanDay(777, d); b2.PlanDay(777, d, Balance.Deals.RegularComeMultiplier);
                for (int i = 0; i < b1.All.Count; i++) { if (b1.All[i].Plan) offN++; if (b2.All[i].Plan) onN++; }
            }
            double offRate = offN / (days * 5.0), onRate = onN / (days * 5.0);
            Check("At 0 hearts a regular comes 50% of days, 55% with the card (x1.10)", Near(offRate, 0.50, 0.02) && Near(onRate, 0.55, 0.02), F(offRate) + " / " + F(onRate));

            // stop chance x1.08
            Simulation st = DealsSim(11170, false, false, 2);
            double stop0 = st.StopChance();
            st.SetStampCard(true);
            Check("Passersby stop x1.08 while the card is on", Near(st.StopChance() / stop0, 1.08, 1e-9), F(st.StopChance() / stop0));
            st.SetStampCard(false);
            Check("...and x1 again when it is off", Near(st.StopChance(), stop0, 1e-12), "");
        }

        // ------------------------------------------------------------------ stamp card: strangers

        private static void CheckDealsStrangers()
        {
            int guests = 0, free = 0, freeReported = 0, billNonZeroFree = 0;
            double worth = 0, reportedWorth = 0;
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation sim = DealsSim(11200 + seed, true, false, 2);
                sim.SetStampCard(true);
                for (int d = 0; d < 12; d++)
                {
                    List<DealServed> seen = WatchDeals(sim);
                    RunDay(sim, null);
                    for (int i = 0; i < seen.Count; i++)
                    {
                        guests++;
                        if (seen[i].Free) { free++; if (seen[i].Bill != 0.0) billNonZeroFree++; }
                    }
                    freeReported += sim.LastReport.FreeMeals;
                    reportedWorth += sim.LastReport.FreeWorth;
                    if (sim.IsGameOver) break;
                    Restock(sim);
                    sim.StartNextDay();
                }
            }
            double share = guests == 0 ? 0 : free / (double)guests;
            double want = Balance.Deals.StrangerCardChance * Balance.Deals.StrangerFreeChance;   // 1.5% since the 2.6 balance pass
            Check("Strangers: about " + F(want * 100) + "% eat free over many guests (" + free + " of " + guests + ")", guests > 1000 && share > want * 0.5 && share < want * 1.6, F(share * 100) + "%");
            Check("...free guests always pay $0, and the report counts the same number of free meals", billNonZeroFree == 0 && freeReported == free && reportedWorth > 0, freeReported + " reported, worth " + F(reportedWorth));
        }

        // ------------------------------------------------------------------ combos: rules

        private static void CheckDealsComboRules()
        {
            Simulation none = DealsSim(11300, false, false, 2);
            Check("A hot dog + fries combo needs the fryer, a burger combo needs the burger",
                none.AddComboBlockReason(Catalog.HotDog, true, false) == "You need the fryer first." && !none.AddCombo(Catalog.HotDog, true, true)
                && none.AddComboBlockReason(Catalog.Burger, false, true) == "You need the burger recipe first." && !none.AddCombo(Catalog.Burger, false, true), "");
            Check("A combo needs at least two parts (a main alone is refused, an unknown main too)",
                none.AddComboBlockReason(Catalog.HotDog, false, false) == "A combo needs at least two parts." && !none.AddCombo(Catalog.HotDog, false, false) && !none.AddCombo("pizza", false, true)
                && none.Deals.Combos.Count == 0, "");
            Check("A hot dog + drink combo is fine without a fryer", none.AddCombo(Catalog.HotDog, false, true) && none.Deals.Combos[0].Name == "Dog + drink", "");

            Simulation sim = DealsSim(11301, true, true, 2);
            Check("Names come from the parts: 'Dog + fries + drink', 'Burger + drink', 'Burger + fries'",
                sim.AddCombo(Catalog.HotDog, true, true) && sim.Deals.Combos[0].Name == "Dog + fries + drink"
                && new Combo { Main = Catalog.Burger, Drink = true }.Name == "Burger + drink" && new Combo { Main = Catalog.Burger, Fries = true }.Name == "Burger + fries", "");
            Check("At most 2 combos at the stand", sim.AddCombo(Catalog.Burger, true, false) && sim.Deals.Combos.Count == 2 && !sim.AddCombo(Catalog.HotDog, false, true) && sim.AddComboBlockReason(Catalog.HotDog, false, true) != null && sim.Deals.Combos.Count == 2, "");

            double total = sim.ComboTotal(sim.Deals.Combos[0]);
            Check("The usual total is the current menu prices of the parts (dog + fries + soda)", Near(total, sim.State.Prices.Get(Catalog.HotDog) + sim.State.Prices.Get(Catalog.Fries) + sim.State.Prices.Get(Catalog.Soda), 1e-9), F(total));
            Check("A new combo starts at about 90% of the usual total, on the $0.25 grid", Near(sim.Deals.Combos[0].Price, Math.Floor(total * 0.9 / 0.25 + 0.5) * 0.25, 1e-9), F(sim.Deals.Combos[0].Price));
            sim.SetComboPrice(0, 0.25);
            double lo = sim.Deals.Combos[0].Price;
            sim.SetComboPrice(0, 99);
            double hi = sim.Deals.Combos[0].Price;
            Check("Price limits: not below 50% and not above 110% of the usual total", lo >= total * 0.5 - 1e-9 && lo < total * 0.5 + 0.25 && hi <= total * 1.1 + 1e-9 && hi > total * 1.1 - 0.25 && Near(lo, sim.ComboMinPrice(sim.Deals.Combos[0]), 1e-9) && Near(hi, sim.ComboMaxPrice(sim.Deals.Combos[0]), 1e-9), F(lo) + " / " + F(hi));
            sim.SetComboPrice(0, 6.13);
            Check("Prices move in $0.25 steps", Near(sim.Deals.Combos[0].Price * 4, Math.Round(sim.Deals.Combos[0].Price * 4), 1e-9) && sim.StepComboPrice(0, -1) && Near(sim.Deals.Combos[0].Price, 6.0, 1e-9), F(sim.Deals.Combos[0].Price));

            // when the menu prices move, the price paid stays inside today's limits
            sim.SetComboPrice(0, 99);
            sim.State.Prices.Set(Catalog.HotDog, 2.0);
            Check("The price paid is kept inside the limits when menu prices fall", sim.ComboPriceNow(sim.Deals.Combos[0]) <= sim.ComboTotal(sim.Deals.Combos[0]) * 1.1 + 1e-9, F(sim.ComboPriceNow(sim.Deals.Combos[0])));
            sim.State.Prices.Set(Catalog.HotDog, 4.0);

            // take chance
            Combo c = sim.Deals.Combos[0];
            sim.SetComboPrice(0, total * 0.87);
            double saving = sim.ComboSaving(c);
            Check("Take chance = clamp(0.35 + 2.0 x saving, 0.10, 0.90): saving 13% = 61%", Near(sim.ComboTakeChance(c), 0.35 + 2.0 * saving, 1e-9) && Near(DealsState.TakeChance(0.13), 0.61, 1e-9), F(sim.ComboTakeChance(c)));
            Check("...at 90% of the total (saving 10%) it is 55%, at 100% it is 35%", Near(DealsState.TakeChance(0.10), 0.55, 1e-9) && Near(DealsState.TakeChance(0.0), 0.35, 1e-9), "");
            Check("...at 110% (saving -10%) it is 15%", Near(DealsState.TakeChance(-0.10), 0.15, 1e-9), "");
            Check("...capped at 0.90 for a big saving and 0.10 for a bad one", Near(DealsState.TakeChance(0.5), 0.90, 1e-9) && Near(DealsState.TakeChance(0.9), 0.90, 1e-9) && Near(DealsState.TakeChance(-0.5), 0.10, 1e-9) && Near(DealsState.TakeChance(-3), 0.10, 1e-9), "");
            sim.SetComboPrice(0, 0.1);
            Check("At the 50% price limit the chance is at the 0.90 cap", Near(sim.ComboTakeChance(c), 0.90, 1e-9), F(sim.ComboTakeChance(c)));

            // two combos, the same main: the bigger saving is tried first
            Simulation two = DealsSim(11302, true, false, 2);
            two.AddCombo(Catalog.HotDog, false, true);   // dog + drink
            two.AddCombo(Catalog.HotDog, true, true);    // dog + fries + drink
            two.SetComboPrice(0, DealsTotal(two, false, false, true) * 0.9);
            two.SetComboPrice(1, DealsTotal(two, false, true, true) * 0.6);
            List<Combo> m = two.MatchingCombos(Catalog.HotDog);
            Check("Two matching combos: the one with the bigger saving comes first", m.Count == 2 && m[0] == two.Deals.Combos[1] && m[1] == two.Deals.Combos[0], m.Count + " matches");
            two.SetComboPrice(1, DealsTotal(two, false, true, true) * 1.0);
            m = two.MatchingCombos(Catalog.HotDog);
            Check("...and the order flips when the other saves more", m.Count == 2 && m[0] == two.Deals.Combos[0], "");
            two.SetComboOn(1, false);
            Check("A combo switched off is not offered", two.MatchingCombos(Catalog.HotDog).Count == 1 && !two.ComboActive(two.Deals.Combos[1]), "");
            two.SetComboOn(1, true);
            two.State.Owned.Remove(Catalog.UpFryer);
            Check("Selling the fryer takes a fries combo out of play without deleting it", !two.ComboActive(two.Deals.Combos[1]) && two.Deals.Combos.Count == 2 && two.MatchingCombos(Catalog.HotDog).Count == 1, "");
            two.State.Owned.Add(Catalog.UpFryer);
            Check("A burger guest does not match a hot dog combo", two.MatchingCombos(Catalog.Burger).Count == 0, "");

            // out of stock: no match, no dice
            EmptyShelf(two, Catalog.Fries);
            Check("No fries left: the fries combo is not offered (only the dog + drink one)", two.MatchingCombos(Catalog.HotDog).Count == 1 && two.MatchingCombos(Catalog.HotDog)[0] == two.Deals.Combos[0], "");
            EmptyShelf(two, Catalog.Soda);
            Check("No drink of any kind left: no combo is offered", two.MatchingCombos(Catalog.HotDog).Count == 0 && !two.AnyDrinkInStock(), "");
        }

        // ------------------------------------------------------------------ combos: guests

        private static void CheckDealsComboFlow()
        {
            // a 50% combo (take chance 0.90): every buyer gets a dog, fries and a drink and pays the combo price
            int buyers = 0, dogGuests = 0, allParts = 0, wrongBill = 0, wrongFair = 0, special = 0;
            double price = 0;
            int soldReport = 0, soldCountSeen = 0;
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation sim = DealsSim(11400 + seed, true, false, 2);
                sim.AddCombo(Catalog.HotDog, true, true);
                price = sim.Deals.Combos[0].Price;
                double fair = Pricing.Fair(Catalog.HotDog) + Pricing.Fair(Catalog.Fries);
                List<DealServed> seen = WatchDeals(sim);
                RunDay(sim, null);
                for (int i = 0; i < seen.Count; i++)
                {
                    DealServed d = seen[i];
                    if (d.Dog) dogGuests++;
                    if (!d.Combo) continue;
                    buyers++;
                    if (d.Dog && d.Fries && d.Drink != null) allParts++;
                    if (Math.Abs(d.Bill - price) > 1e-9) wrongBill++;
                    if (Math.Abs(d.Paid - price) > 1e-9 || Math.Abs(d.Fair - (fair + Pricing.Fair(d.Drink))) > 1e-9) wrongFair++;
                    if (d.Chili || d.Loaded) special++;
                }
                int n; sim.LastReport.CombosSold.TryGetValue("Dog + fries + drink", out n);
                soldReport += n;
                soldCountSeen += seen.FindAll(x => x.Combo).Count;
            }
            Check("Combo buyers exist and every one gets the dog, fries and a drink (" + buyers + " buyers)", buyers > 20 && allParts == buyers, allParts + " of " + buyers);
            Check("...they pay exactly the combo price (" + F(price) + ")", wrongBill == 0, wrongBill + " wrong");
            Check("...for the rating the combo counts as combo price / the parts' fair prices", wrongFair == 0, wrongFair + " wrong");
            Check("...the day report counts combos sold per combo ('Dog + fries + drink')", soldReport == soldCountSeen && soldReport == buyers, soldReport + " vs " + buyers);
            Check("...most dog guests take it at the 50% price (the take chance there is 0.90)", buyers > 0 && buyers > dogGuests / 3, buyers + " of " + dogGuests);
            Check("...none of them took a day-old special", special == 0, "");

            // stranger's drink: soda when they had not asked for one; the combo never leaves the guest without a drink
            // out of stock fries: nobody gets a combo, dogs still sell
            Simulation nf = DealsSim(11410, true, false, 2);
            nf.AddCombo(Catalog.HotDog, true, true);
            EmptyShelf(nf, Catalog.Fries);
            List<DealServed> nfSeen = WatchDeals(nf);
            RunDay(nf, null);
            int nfCombo = nfSeen.FindAll(x => x.Combo).Count;
            Check("Out of fries: nobody is offered the combo, they keep their normal order", nfSeen.Count > 5 && nfCombo == 0 && nfSeen.FindAll(x => x.Dog).Count > 0, nfSeen.Count + " served, " + nfCombo + " combos");

            Simulation nd = DealsSim(11411, true, false, 2);
            nd.AddCombo(Catalog.HotDog, true, true);
            EmptyShelf(nd, Catalog.Soda);
            List<DealServed> ndSeen = WatchDeals(nd);
            RunDay(nd, null);
            Check("Out of drinks: nobody is offered the combo", ndSeen.Count > 5 && ndSeen.FindAll(x => x.Combo).Count == 0, "");

            // dice are only rolled when a combo matches: with no fries the day is the same as a day with no combo at all
            Simulation withC = DealsSim(11412, true, false, 2);
            Simulation withoutC = DealsSim(11412, true, false, 2);
            withC.AddCombo(Catalog.HotDog, true, true);
            EmptyShelf(withC, Catalog.Fries); EmptyShelf(withoutC, Catalog.Fries);
            RunDay(withC, null); RunDay(withoutC, null);
            Check("A combo that cannot be served rolls no dice (same random numbers, cash and guests as no combo)", withC.State.Rng.State == withoutC.State.Rng.State && withC.Cash == withoutC.Cash && withC.LastReport.Served == withoutC.LastReport.Served, "");

            // day-old specials are never combos
            int chili = 0, chiliCombo = 0, comboSeen = 0;
            for (uint seed = 1; seed <= 4; seed++)
            {
                Simulation sp = DealsSim(11420 + seed, true, false, 2);
                sp.AddCombo(Catalog.HotDog, true, true);
                sp.State.Specials.On = true;
                sp.State.Specials.Dog = 40;
                sp.State.Specials.Fries = 40;
                List<DealServed> seen = WatchDeals(sp);
                RunDay(sp, null);
                for (int i = 0; i < seen.Count; i++)
                {
                    if (seen[i].Chili || seen[i].Loaded) { chili++; if (seen[i].Combo) chiliCombo++; }
                    if (seen[i].Combo) comboSeen++;
                }
            }
            Check("A guest who picked a chili dog or loaded fries never takes a combo (" + chili + " specials, " + comboSeen + " combos)", chili > 5 && comboSeen > 5 && chiliCombo == 0, chiliCombo + " combos on specials");

            // burger combo
            Simulation bg = DealsSim(11430, false, true, 2);
            bg.AddCombo(Catalog.Burger, false, true);
            double bprice = bg.Deals.Combos[0].Price;
            List<DealServed> bgSeen = WatchDeals(bg);
            RunDay(bg, null);
            int bc = 0, bcOk = 0;
            for (int i = 0; i < bgSeen.Count; i++) if (bgSeen[i].Combo) { bc++; if (bgSeen[i].Burger && !bgSeen[i].Dog && bgSeen[i].Drink != null && Near(bgSeen[i].Bill, bprice, 1e-9)) bcOk++; }
            Check("A burger + drink combo sells to burger guests only, with a drink, at its price (" + bc + " sold)", bc > 0 && bc == bcOk, bc + " / " + bcOk);
        }

        // ------------------------------------------------------------------ combos: regulars

        private static void CheckDealsRegularCombo()
        {
            // Dev's usual is dog + fries + soda: with the combo on he pays the combo price
            bool devOk = true, noDice = true;
            string why = "";
            for (uint seed = 11500; seed < 11504; seed++)
            {
                Simulation sim = RegSim(seed, "dev", 9 * 60 + 30);
                sim.State.ChaptersCompleted = 2;
                sim.State.Owned.Add(Catalog.UpFryer);
                Restock(sim);
                sim.AddCombo(Catalog.HotDog, true, true);
                sim.SetComboPrice(0, DealsTotal(sim, false, true, true) * 0.9);
                double price = sim.Deals.Combos[0].Price;
                List<DealServed> seen = WatchDeals(sim);
                RunRegularDay(sim, false);
                DealServed dev = seen.Find(d => d.RegId == "dev");
                if (dev == null) { devOk = false; why = "seed " + seed + ": not served"; continue; }
                if (!dev.Combo || !Near(dev.Bill, price, 1e-9)) { devOk = false; why = "bill " + F(dev.Bill) + " vs " + F(price); }
                if (!dev.Dog || !dev.Fries || dev.Drink != Catalog.Soda) devOk = false;
            }
            Check("Dev's usual (dog + fries + soda) exactly matches the combo: he pays the combo price", devOk, why);

            // Okafor's usual (a plain dog) matches no combo: normal price, never a combo, even at a 90% take chance
            for (uint seed = 11510; seed < 11514; seed++)
            {
                Simulation sim = RegSim(seed, "okafor", 10 * 60);
                sim.State.ChaptersCompleted = 2;
                sim.State.Owned.Add(Catalog.UpFryer);
                Restock(sim);
                sim.AddCombo(Catalog.HotDog, true, true);
                sim.SetComboPrice(0, 0.1);
                List<DealServed> seen = WatchDeals(sim);
                RunRegularDay(sim, false);
                DealServed o = seen.Find(d => d.RegId == "okafor");
                if (o == null || o.Combo || o.Fries || o.Drink != null || !Near(o.Bill, sim.State.Prices.Get(Catalog.HotDog), 1e-9)) noDice = false;
            }
            Check("A regular whose usual matches no combo keeps the usual and pays the normal price (never rolls for a combo)", noDice, "");

            // Sal: dog + soda; a dog + drink combo matches, a fries combo does not
            Simulation sal = RegSim(11520, "sal", 15 * 60);
            sal.State.ChaptersCompleted = 2;
            Restock(sal);
            sal.AddCombo(Catalog.HotDog, false, true);
            double sp = sal.Deals.Combos[0].Price;
            List<DealServed> salSeen = WatchDeals(sal);
            RunRegularDay(sal, false);
            DealServed ds = salSeen.Find(d => d.RegId == "sal");
            Check("Old Sal's usual (dog + soda) matches a Dog + drink combo and pays its price", ds != null && ds.Combo && Near(ds.Bill, sp, 1e-9) && sp < sal.ComboTotal(sal.Deals.Combos[0]), ds == null ? "not served" : F(ds.Bill) + " vs " + F(sp));

            // a free visit beats the combo price
            Simulation fr = RegSim(11521, "sal", 15 * 60);
            fr.State.ChaptersCompleted = 2;
            Restock(fr);
            fr.AddCombo(Catalog.HotDog, false, true);
            fr.SetStampCard(true);
            fr.State.Deals.Stamps["sal"] = 9;
            List<DealServed> frSeen = WatchDeals(fr);
            RunRegularDay(fr, false);
            DealServed fs = frSeen.Find(d => d.RegId == "sal");
            Check("A regular's free 10th visit is $0 even when the usual is a combo, and the card resets", fs != null && fs.Free && fs.Bill == 0.0 && fr.StampsOf("sal") == 0, "");
        }

        // ------------------------------------------------------------------ day report

        private static void CheckDealsReport()
        {
            Simulation sim = RegSim(11600, "okafor", 10 * 60);
            sim.State.ChaptersCompleted = 2;
            sim.State.Owned.Add(Catalog.UpFryer);
            Restock(sim);
            sim.AddCombo(Catalog.HotDog, true, true);
            sim.SetComboPrice(0, 0.1);
            sim.SetStampCard(true);
            sim.State.Deals.Stamps["okafor"] = 9;
            RunRegularDay(sim, false);
            DayReport r = sim.LastReport;
            Check("Day report: 'Deals: N combos, M free meals ($X given away).'", Regex.IsMatch(r.DealsLine, @"^Deals: \d+ combos?, \d+ free meals? \(\$\d+\.\d\d given away\)\.$"), r.DealsLine);
            Check("...free meals line: 'N free meals on stamp cards, $X given away'", Regex.IsMatch(r.FreeMealsLine, @"^\d+ free meals? on stamp cards, \$\d+\.\d\d given away$") && r.FreeMeals >= 1 && r.FreeWorth > 0, r.FreeMealsLine);
            Check("...combos sold are listed per combo and add up", r.CombosSold.ContainsKey("Dog + fries + drink") && r.CombosTotal == r.CombosSold["Dog + fries + drink"] && r.CombosTotal > 0, r.CombosTotal + " combos");

            Simulation quiet = FreshSim(11601);
            RunDay(quiet, null);
            Check("A day without deals has empty deals lines", quiet.LastReport.DealsLine == "" && quiet.LastReport.FreeMealsLine == "" && quiet.LastReport.CombosTotal == 0, "");
        }

        // ------------------------------------------------------------------ random numbers

        private static void CheckDealsRng()
        {
            // golden values taken from the game before this step: the same 3 days with the card off and no combos
            string[] golden =
            {
                "3475309504/76.00/15/76.00 2685470425/132.00/24/114.00 98929637/124.00/26/157.00",
                "3531819435/82.00/15/82.00 3333686872/71.00/24/122.00 607463008/200.00/37/198.00",
                "3623250135/80.00/15/80.00 1445568465/61.00/24/114.00 2592114171/145.00/24/123.00"
            };
            bool same = true; string why = "";
            for (uint seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Simulation.NewGame(seed * 7001);
                BotState bot = new BotState();
                string s = "";
                for (int d = 1; d <= 3; d++)
                {
                    RunBotDay(sim, bot);
                    s += sim.State.Rng.State + "/" + F(sim.Cash) + "/" + sim.LastReport.Served + "/" + F(sim.LastReport.Sales) + " ";
                    if (sim.IsGameOver) break;
                    BotRestock(sim, bot);
                    if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                }
                if (s.Trim() != golden[seed - 1]) { same = false; why = "seed " + seed + ": " + s; }
            }
            Check("Card off and no combos: 3 seeds x 3 days give exactly the random numbers, cash, guests served and sales of the game before this step", same, why);

            // the card on with chapter 2 changes the dice; unlocked but off does not
            Simulation off = DealsSim(11700, true, false, 2);
            Simulation plain = DealsSim(11700, true, false, 2);
            off.SetStampCard(true); off.SetStampCard(false);
            RunDay(off, null); RunDay(plain, null);
            Check("Switching the card on and off again again leaves the dice alone", off.State.Rng.State == plain.State.Rng.State && off.Cash == plain.Cash, "");
            // the generator only counts how many numbers were drawn, so look at a few seeds: the card makes two more draws per stranger served
            int moved = 0;
            for (uint seed = 11700; seed < 11706; seed++)
            {
                Simulation a = DealsSim(seed, true, false, 2);
                Simulation b = DealsSim(seed, true, false, 2);
                b.SetStampCard(true);
                RunDay(a, null); RunDay(b, null);
                if (a.State.Rng.State != b.State.Rng.State) moved++;
            }
            Check("With the card on the two stranger rolls are made (the dice move on in " + moved + " of 6 seeds)", moved >= 5, moved + " of 6");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckDealsSaves()
        {
            Func<string> fixedTime = delegate { return "2026-12-08T10:00:00Z"; };
            Simulation sim = DealsSim(11800, true, true, 2);
            RunDay(sim, null);
            sim.SetStampCard(true);
            sim.State.Deals.Stamps["dev"] = 7;
            sim.State.Deals.Stamps["pip"] = 2;
            sim.State.Deals.FreeMealsTotal = 5;
            sim.AddCombo(Catalog.HotDog, true, true);
            sim.AddCombo(Catalog.Burger, false, true);
            sim.SetComboOn(1, false);
            sim.SetComboPrice(0, 6.5);
            sim.StartNextDay();
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, fixedTime);
            svc.Save("slot1", sim);
            string json1 = mem.Read("slot1");
            Simulation loaded = svc.Load("slot1");
            SaveService svc2 = new SaveService(new MemorySaveStore(), fixedTime);
            svc2.Save("slot1", loaded);
            string json2 = ((MemorySaveStore)GetStore(svc2)).Read("slot1");
            Check("Deals save: save -> load -> save gives identical JSON, with a deals block", json1 == json2 && json1.Contains("\"deals\"") && json1.Contains("\"stampOn\"") && json1.Contains("\"stamps\""), "");
            Check("Load keeps the switch, stamps, free meals total and both combos",
                loaded.Deals.StampOn && loaded.StampsOf("dev") == 7 && loaded.StampsOf("pip") == 2 && loaded.Deals.FreeMealsTotal == 5 && loaded.Deals.Combos.Count == 2
                && loaded.Deals.Combos[0].Main == Catalog.HotDog && loaded.Deals.Combos[0].Fries && loaded.Deals.Combos[0].Drink && Near(loaded.Deals.Combos[0].Price, 6.5, 1e-9) && loaded.Deals.Combos[0].On
                && loaded.Deals.Combos[1].Main == Catalog.Burger && !loaded.Deals.Combos[1].Fries && loaded.Deals.Combos[1].Drink && !loaded.Deals.Combos[1].On, "");

            Simulation fresh = FreshSim(11801);
            SaveService svc3 = new SaveService(new MemorySaveStore(), fixedTime);
            svc3.Save("slot1", fresh);
            Check("A default deals state writes no deals block (no version bump)", !((MemorySaveStore)GetStore(svc3)).Read("slot1").Contains("\"deals\"") && fresh.State.Deals.IsDefault, "");

            string old = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"cash\":80}}";
            Simulation oldSim = Simulation.FromSave(svc.FromJson(old).State);
            Check("Old save without a deals block: card off, no stamps, no combos", !oldSim.Deals.StampOn && oldSim.Deals.Combos.Count == 0 && oldSim.StampsOf("dev") == 0 && oldSim.Deals.FreeMealsTotal == 0, "");

            string silly = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"chaptersCompleted\":2,\"owned\":[\"fryer\"],\"deals\":{\"stampOn\":true,"
                + "\"stamps\":{\"okafor\":14,\"dev\":-3,\"nobody\":4,\"pip\":6},\"freeMealsTotal\":-9,"
                + "\"combos\":[{\"main\":\"pizza\",\"fries\":true,\"drink\":true,\"price\":5,\"on\":true},"
                + "{\"main\":\"burger\",\"fries\":false,\"drink\":true,\"price\":99,\"on\":true},"
                + "{\"main\":\"hotdog\",\"fries\":true,\"drink\":true,\"price\":0.01,\"on\":true},"
                + "{\"main\":\"hotdog\",\"fries\":false,\"drink\":false,\"price\":5,\"on\":true}]}}}";
            Simulation s1 = Simulation.FromSave(svc.FromJson(silly).State);
            Check("Silly deals block: stamps fixed to 0-9, unknown regulars dropped, negative free meals to 0",
                s1.StampsOf("okafor") == 9 && s1.StampsOf("dev") == 0 && s1.StampsOf("pip") == 6 && s1.StampsOf("nobody") == 0 && !s1.Deals.Stamps.ContainsKey("nobody") && s1.Deals.FreeMealsTotal == 0, "");
            Check("...combos cut to 2, the unknown main dropped, a burger combo without the burger switched off (not deleted)",
                s1.Deals.Combos.Count == 2 && s1.Deals.Combos[0].Main == Catalog.Burger && !s1.Deals.Combos[0].On && s1.Deals.Combos[1].Main == Catalog.HotDog && s1.Deals.Combos[1].On, s1.Deals.Combos.Count + " combos");
            Combo b = s1.Deals.Combos[0], d = s1.Deals.Combos[1];
            Check("...prices clamped to the limits (50-110% of the usual total)", Near(b.Price, s1.ComboMaxPrice(b), 1e-9) && Near(d.Price, s1.ComboMinPrice(d), 1e-9), F(b.Price) + " / " + F(d.Price));

            string silly2 = "{\"format\":\"isocafe-save\",\"version\":1,\"state\":{\"day\":5,\"deals\":{\"combos\":[{\"main\":\"hotdog\",\"fries\":true,\"drink\":false}]}}}";
            Simulation s2 = Simulation.FromSave(svc.FromJson(silly2).State);
            Check("A fries combo in a save without the fryer is switched off but kept", s2.Deals.Combos.Count == 1 && !s2.Deals.Combos[0].On && !s2.ComboActive(s2.Deals.Combos[0]), "");
        }

        // ------------------------------------------------------------------ bot

        private static void CheckDealsBot()
        {
            double offItems = 0, onItems = 0; int offGuests = 0, onGuests = 0; bool broke = false; int onCombos = 0; bool nan = false;
            for (uint seed = 1; seed <= 3; seed++)
            {
                for (int arm = 0; arm < 2; arm++)
                {
                    Simulation sim = Simulation.NewGame(seed * 9187);
                    sim.State.ChaptersCompleted = 2;
                    BotState bot = new BotState();
                    for (int d = 1; d <= 20; d++)
                    {
                        if (arm == 1 && sim.HasFryer && sim.Deals.Combos.Count == 0)
                        {
                            sim.AddCombo(Catalog.HotDog, true, true);
                            sim.SetComboPrice(0, sim.ComboTotal(sim.Deals.Combos[0]) * 0.9);   // 90% of the usual total
                        }
                        RunBotDay(sim, bot);
                        DayReport r = sim.LastReport;
                        double items = 0;
                        if (sim.HasFryer)   // count only once the fryer is there, in both arms
                        {
                            int n;
                            if (r.SoldByItem.TryGetValue(Catalog.Fries, out n)) items += n;
                            if (r.SoldByItem.TryGetValue(Catalog.Soda, out n)) items += n;
                            if (r.SoldByItem.TryGetValue(Catalog.Lemonade, out n)) items += n;
                            if (arm == 0) { offItems += items; offGuests += r.Served; }
                            else { onItems += items; onGuests += r.Served; onCombos += r.CombosTotal; }
                        }
                        if (double.IsNaN(sim.Cash)) nan = true;
                        if (sim.IsGameOver) { if (arm == 1) broke = true; break; }
                        BotRestock(sim, bot);
                        if (!sim.StartNextDay()) { sim.ClearOrder(); sim.StartNextDay(); }
                    }
                }
            }
            double offPer = offGuests == 0 ? 0 : offItems / offGuests, onPer = onGuests == 0 ? 0 : onItems / onGuests;
            Console.WriteLine("Deals bot: fries and drinks per guest " + F(offPer) + " without the combo, " + F(onPer) + " with it (" + onCombos + " combos sold)");
            Check("20-day bot with a 'Dog + fries + drink' combo at 90% sells more fries and drinks per guest than without (" + F(onPer) + " vs " + F(offPer) + ")", onGuests > 100 && offGuests > 100 && onPer > offPer && onCombos > 0, F(onPer) + " vs " + F(offPer));
            Check("...and the combo bot does not go bankrupt, no NaN", !broke && !nan, "");
        }
    }
}
