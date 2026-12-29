using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for step 5B.3 (guest needs). See docs/specs/5b.3-guest-needs.md, sections 7 and 9.</summary>
    internal static partial class Program
    {
        private static void CheckNeeds()
        {
            CheckNeedsFood();
            CheckNeedsStand();
            CheckNeedsShares();
            CheckNeedsStopping();
            CheckNeedsLongGame();
            CheckNeedsRunOut();
            CheckNeedsFamily();
            CheckNeedsFoodie();
            CheckNeedsAllergy();
            CheckNeedsUntouched();
            CheckNeedsScreens();
            CheckNeedsSaves();
        }

        // ------------------------------------------------------------------ helpers

        private static readonly string[] NdFoodNeeds = { "vegetarian", "vegan", "gluten", "dairy" };

        /// <summary>A rented restaurant with an oven, pasta cooker, wok, tandoor and fryer, several recipes and full shelves.</summary>
        private static Simulation NdResto(uint seed, string place = "office")
        {
            Simulation s = IResto(seed, place);
            s.State.Suppliers.Get(Catalog.SupSpice).Points = 400;
            if (!s.HasFryer) s.BuyUpgrade("fryer");
            IMachines(s, "oven", "pasta", "tandoor", "wok");
            foreach (string u in new[] { "dal_recipe", "biryani_recipe", "naan_recipe", "fried_rice_recipe", "spring_rolls_recipe", "chow_mein_recipe", "mapo_tofu_recipe", "panna_cotta_recipe", "tiramisu_recipe" })
                if (!s.BuyUpgrade(u)) throw new Exception("refused " + u + " " + s.BuyBlockReason(u));
            NdStock(s);
            s.State.Deals.StampOn = false;
            return s;
        }

        private static void NdStock(Simulation s, double quality = 4.0)
        {
            foreach (IngredientDef i in Catalog.Ingredients) { s.State.Stock.Get(i.Id).Qty = 0; s.State.Stock.Receive(i.Id, 3000, quality, 1500); }
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Soda, Catalog.Lemonade })
            {
                s.State.Stock.Get(id).Qty = 0;
                s.State.Stock.Receive(id, 3000, quality, 1500);
            }
        }

        private static Guest NdGuest(Simulation s, string need, int id = 1) { return new Guest { Id = id, Need = need }; }

        private static bool NdOrder(Simulation s, Guest g)
        {
            Employee e = s.State.Staff.People[0];
            return s.Service.RollOrder(g, e, e);
        }

        private static IEnumerable<string> NdFood(Order o)
        {
            if (o.Dog) yield return Catalog.HotDog;
            if (o.Burger) yield return Catalog.Burger;
            if (o.Fries) yield return Catalog.Fries;
            if (o.Dish != null) yield return o.Dish;
            if (o.Side != null) yield return o.Side;
            if (o.Dessert != null) yield return o.Dessert;
            if (o.Kids != null) yield return o.Kids;
        }

        // ------------------------------------------------------------------ the food

        private static void CheckNeedsFood()
        {
            const FoodFlags M = FoodFlags.Meat, D = FoodFlags.Dairy, E = FoodFlags.Egg, G = FoodFlags.Gluten, N = FoodFlags.None;
            // every ingredient has been looked at: a new one fails here until it is added
            string list = "dough:G mozzarella:D tomato_sauce:N pepperoni:M pasta:G mascarpone:DEG tortillas:N taco_meat:M avocados:N rice_beans:N churro_mix:G cheese:D buns:G "
                + "pancetta:M cream:D masa:N corn:N tres_leches_cake:DEG chicken:M pork_belly:M jasmine_rice:N pancit_noodles:G lumpia_wrappers:G tapa:M sinigang_base:N halo_halo_mix:D "
                + "egg_noodles:EG wonton_wrappers:G bok_choy:N tofu:N duck:M bao_buns:G egg_tart_box:DEG kimchi:N bulgogi_beef:M gochujang:G rice_cakes:N glass_noodles:N namul:N bingsu_mix:D "
                + "curry_spices:N lentils:N basmati:N paneer:D naan_dough:DG samosa_pastry:G gulab_mix:DG ramen_noodles:G pork_bones:M broth:M eggs:E miso:G gyoza_box:MG mochi_box:N "
                + "chicken_wings:M white_fish:M steak:M whole_chicken:M vegetables:N beer_keg:N house_keg:N rice_noodles:N shrimp:M thai_curry_paste:N coconut_milk:N stewing_beef:M "
                + "peanut_sauce:N thai_herbs:N green_papaya:N mango:N rice_paper:N viet_herbs:N banh_xeo_batter:N che_mix:N beef_brisket:M baguette:G wagyu:M flatbread:G chickpea_mix:N "
                + "port_catch:M port_ice_syrup:N kira_sushi_rice:N kira_salmon:M kira_tuna:M alp_cheese:D alp_potatoes:N bella_orecchiette:G bella_olive_oil:N bella_aubergines:N bella_granita_mix:N river_sourdough:G river_scone_mix:DG "
                + "tahini:N lamb:M zaatar_cheese:D baklava_box:DG knafeh_mix:DG butter_pastry:DG bagel_dough:G cake_mix:DEG cream_cheese:D ribs:M macaroni:G batter_mix:DEG udon_noodles:G panko:G takoyaki_mix:MGE taiyaki_mix:GE lasagna_sheets:GE arborio:N gelato:DE hominy:N longganisa:M bibingka_mix:DE ube_cake_box:DEG sweet_sour:N sausages:MG potatoes_mash:N puff_beef:MDG";
            Dictionary<string, FoodFlags> want = new Dictionary<string, FoodFlags>();
            foreach (string pair in list.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = pair.Split(':');
                want[p[0]] = (p[1].Contains("M") ? M : N) | (p[1].Contains("D") ? D : N) | (p[1].Contains("E") ? E : N) | (p[1].Contains("G") ? G : N);
            }
            Dictionary<string, FoodFlags> have = new Dictionary<string, FoodFlags>();
            foreach (IngredientDef i in Catalog.Ingredients) have[i.Id] = i.Has;
            foreach (ExtraDef x in Catalog.Extras) have[x.Id] = x.Has;
            string wrong = string.Join(" ", have.Keys.Where(k => !want.ContainsKey(k)).Select(k => k + " not reviewed")
                .Concat(want.Keys.Where(k => !have.ContainsKey(k)).Select(k => k + " gone"))
                .Concat(have.Keys.Where(k => want.ContainsKey(k) && want[k] != have[k]).Select(k => k + " " + have[k])));
            Check("5B.3: every ingredient is reviewed and has its flags", wrong.Length == 0, wrong);

            var ten = new[]
            {
                new { Id = "hotdog", F = M | G }, new { Id = "burger", F = M | D | G }, new { Id = "fries", F = N }, new { Id = "margherita", F = D | G },
                new { Id = "tiramisu", F = D | E | G }, new { Id = "fish_chips", F = M | G }, new { Id = "butter_chicken", F = M | D }, new { Id = "garlic_bread", F = D | G },
                new { Id = "wagyu_burger", F = M | G }, new { Id = "dal", F = N }
            };
            string bad = string.Join(" ", ten.Where(t => Catalog.Item(t.Id) == null || Simulation.FlagsOf(t.Id) != t.F).Select(t => t.Id + "=" + (Catalog.Item(t.Id) == null ? "missing" : Simulation.FlagsOf(t.Id).ToString())));
            Check("5B.3: the flags of ten known dishes", bad.Length == 0, bad);
            string meaty = string.Join(" ", Catalog.Items.Where(d => d.Vegetarian && (Simulation.FlagsOf(d.Id) & M) != 0).Select(d => d.Id));
            Check("5B.3: no dish marked vegetarian holds meat or fish", meaty.Length == 0, meaty);
            Check("5B.3: the hot dog fits only the milk allergy, the cheeseburger none, plain fries all four",
                NdFoodNeeds.Where(n => Simulation.Fits("hotdog", n)).SequenceEqual(new[] { "dairy" }) && !NdFoodNeeds.Any(n => Simulation.Fits("burger", n)) && NdFoodNeeds.All(n => Simulation.Fits("fries", n)), "");
            Check("5B.3: an unflagged main never fits a vegetarian, pub fries follow their ingredients, desserts too",
                !Simulation.Fits("kimchi_fried_rice", "vegetarian") && !Simulation.Fits("tteokbokki", "vegan") && Simulation.Fits("pub_fries", "vegan") && Simulation.Fits("churros", "vegetarian")
                && !Simulation.Fits("tiramisu", "vegan") && !Simulation.Fits("margherita", "vegan") && Simulation.Fits("margherita", "vegetarian"), "");
            Check("5B.3: drinks are ignored; a family and a food lover eat anything", Simulation.Fits("mango_lassi", "vegan") && Simulation.Fits("burger", "family") && Simulation.Fits("burger", "foodie"), "");
        }

        // ------------------------------------------------------------------ the stand

        private static string NdStandDays(bool frozen, out bool none)
        {
            Simulation s = Simulation.NewGame(6001);
            s.EndTutorial();
            s.State.Needs.Frozen = frozen;
            bool clean = true;
            s.Events.GuestSpawned += g => clean = clean && g.Need == null;
            StringBuilder log = new StringBuilder();
            for (int d = 0; d < 20; d++)
            {
                if (s.PendingMoment != null) s.ChooseMoment(0);
                Restock(s);
                SiRun(s);
                log.Append(F(s.Cash)).Append('/').Append(s.LastReport.Served).Append('/').Append(s.State.Rng.State).Append(' ').Append(SiNow(s)).Append('\n');
                clean = clean && s.LastReport.NeedsLine == "";
                if (s.Phase != DayPhase.Midnight) break;
                s.AddPacks("bulk_hotdog", 1);
                if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); }
            }
            none = clean;
            return log.ToString();
        }

        private static void CheckNeedsStand()
        {
            bool a, b;
            string normal = NdStandDays(false, out a), frozen = NdStandDays(true, out b);
            Check("5B.3: at the stand nobody has a need", a && b, "");
            Check("5B.3: ...and a 20-day stand game is identical with and without needs", normal == frozen, "");
            Simulation s = CSim(6002);
            Check("5B.3: ...no kids' menu there", !s.SetKidsMenu(true) && !s.State.Needs.KidsMenu && s.NeedShare("vegan") == 0, "");
        }

        // ------------------------------------------------------------------ who

        private static Dictionary<string, double> NdShares(Simulation s, int n)
        {
            Dictionary<string, double> c = Needs.All.ToDictionary(x => x.Id, x => 0.0);
            for (int i = 1; i <= n; i++) { string need = s.RollNeed(i); if (need != null) c[need] += 1.0 / n; }
            return c;
        }

        private static void CheckNeedsShares()
        {
            Simulation s = IResto(6003);   // office, a weekday
            uint rng = s.State.Rng.State;
            Dictionary<string, double> c = NdShares(s, 200000);
            Check("5B.3: the shares of walkers over many guests", !Demand.IsWeekend(s.State.Day) && Near(c["vegetarian"], 0.04, 0.003) && Near(c["vegan"], 0.015, 0.002) && Near(c["gluten"], 0.015, 0.002)
                && Near(c["dairy"], 0.015, 0.002) && Near(c["family"], 0.04, 0.003) && Near(c["foodie"], 0.03, 0.003), string.Join(" ", c.Select(kv => kv.Key + " " + F(kv.Value * 100))));
            Check("5B.3: ...the main dice are never touched", s.State.Rng.State == rng, "");
            Check("5B.3: ...and the same guest gets the same need", Enumerable.Range(1, 500).All(i => s.RollNeed(i) == s.RollNeed(i)), "");
            s.State.Day = 6;
            Check("5B.3: more families at the weekend", Demand.IsWeekend(6) && Near(s.NeedShare("family"), 0.07, 1e-9) && Near(NdShares(s, 100000)["family"], 0.07, 0.004), F(s.NeedShare("family")));

            string got = "";
            foreach (string[] p in new[] { new[] { "park", "1.8", "1" }, new[] { "office", "1", "1.5" }, new[] { "theatre", "0.5", "2" }, new[] { "nightlife", "0.2", "1" }, new[] { "station", "0.6", "1" }, new[] { "lowrent", "1", "1" } })
            {
                double fam = Balance.Needs.StreetFactor(p[0], "family"), food = Balance.Needs.StreetFactor(p[0], "foodie"), veg = Balance.Needs.StreetFactor(p[0], "vegan");
                if (fam != double.Parse(p[1]) || food != double.Parse(p[2]) || veg != 1.0) got += p[0] + " ";
            }
            Simulation park = IResto(6004, "park");
            Check("5B.3: the street factors", got.Length == 0 && Near(park.NeedShare("family"), 0.04 * 1.8, 1e-9) && Near(park.NeedShare("foodie"), 0.02, 1e-9), got);
        }

        // ------------------------------------------------------------------ stopping

        private static void CheckNeedsStopping()
        {
            Simulation s = IResto(6005);
            NdStock(s);
            Check("5B.3: the stand's hot dog and fries count: one dish fits a vegan, two a milk allergy",
                s.FitCount("vegan", false) == (s.HasFryer ? 1 : 0) && s.FitCount("dairy", false) == (s.HasFryer ? 2 : 1), s.FitCount("vegan", false) + " " + s.FitCount("dairy", false));
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries }) if (s.OwnsItem(id)) s.State.Stock.Get(id).Qty = 0;
            Guest v = NdGuest(s, "vegan");
            Check("5B.3: nothing fits: the chance is the usual one (only a guest who would stop is turned away)", s.FitCount("vegan", false) == 0 && s.NeedStopFactor("vegan") == 1.0, "");
            Check("5B.3: ...but with nothing at all left it is a normal Sold out", !s.FoodLeft() && !s.NothingFits(v, false), "");

            s = NdResto(6006);
            s.SetOnMenu("fries", false);
            foreach (MenuItemDef d in Catalog.Items) if (d.Uses != null && d.Kind == "main" && d.Id != "dal") s.SetOnMenu(d.Id, false);
            Check("5B.3: one fitting dish: the normal chance", s.FitCount("vegan", false) == 1 && s.NeedStopFactor("vegan") == 1.0, s.FitCount("vegan", false).ToString());
            s.SetOnMenu("mapo_tofu", true);
            s.SetOnMenu("fries", true);
            Check("5B.3: three or more fitting dishes: x1.35", s.FitCount("vegetarian", false) >= 2 && s.FitCount("vegan", false) == 2 && s.NeedStopFactor("vegan") == 1.0, s.FitCount("vegan", false).ToString());
            s.SetOnMenu("spaghetti", true);
            Check("5B.3: ...(spaghetti is the third)", s.FitCount("vegan", false) == 3 && Near(s.NeedStopFactor("vegan"), 1.35, 1e-9), s.FitCount("vegan", false).ToString());
            s.State.Stock.Get(Catalog.Lentils).Qty = 0;
            Check("5B.3: ...sold out dishes do not count", s.FitCount("vegan", false) == 2 && s.NeedStopFactor("vegan") == 1.0, "");

            Guest nobody = NdGuest(s, "dairy", 9);
            Check("5B.3: no need, no change", s.NeedStopFactor(null) == 1.0 && !s.NothingFits(NdGuest(s, null), false) && !s.NothingFits(nobody, false), "");
            foreach (string id in new[] { "dal", "spaghetti", "fries", "hotdog" }) s.SetOnMenu(id, false);
            s.SetOnMenu("margherita", true);
            NdStock(s);
            s.State.Stock.Get(Catalog.Tofu).Qty = 0;
            int said = 0;
            for (int i = 1; i <= 2000; i++) { Guest g = NdGuest(s, "vegan", i); s.NothingForMe(g); if (g.Bubble == Simulation.NothingForMeText) said++; }
            Check("5B.3: turned away: counted, and about half say so", s.NothingFits(NdGuest(s, "vegan"), false) && s.Stats.NeedMissed["vegan"] == 2000 && said > 900 && said < 1100, said.ToString());

            // live: a day with nothing for vegans
            int vegans = 0, served = 0;
            s.Events.GuestSpawned += g => { if (g.Need == "vegan") vegans++; };
            s.Events.Served += (g, bill) => { if (g.Need == "vegan") served++; };
            s.Stats.NeedMissed.Clear();
            for (int d = 0; d < 8 && !s.Stats.NeedMissed.ContainsKey("vegan"); d++) { if (d > 0) { CNextDay(s); NdStock(s); s.State.Stock.Get(Catalog.Tofu).Qty = 0; } SiRun(s); }   // vegans are few
            Check("5B.3: ...in a real day they walk on and none is served", vegans > 0 && served == 0 && s.LastReport.NeedsLine.Contains("vegan"), vegans + " " + s.LastReport.NeedsLine);
        }

        // ------------------------------------------------------------------ 14 days

        private static void CheckNeedsLongGame()
        {
            Simulation s = NdResto(6007, "park");
            WStaff(s, "w1", Stations.Waiter1, 9, 18);
            s.SetKidsMenu(true);
            s.BuyUpgrade("lemonade");
            string wrong = "";
            Dictionary<string, int> served = new Dictionary<string, int>();
            int kids = 0, kidRatings = 0, counterFamilies = 0;
            s.Events.Served += (g, bill) =>
            {
                Order o = g.Order;
                if (g.Need != null) Simulation.Count(served, g.Need);
                if (Needs.IsFood(g.Need))
                {
                    foreach (string id in NdFood(o)) if (!Simulation.Fits(id, g.Need)) wrong += g.Need + ":" + id + " ";
                    if (o.Fries && Simulation.PlainFries(g.Need) && o.FriesPre) wrong += g.Need + ":warmer fries ";
                    if (o.Herb || o.Chili || o.Loaded || g.IsComboBuyer) wrong += g.Need + ":special ";
                }
                if (g.IsKid)
                {
                    kids++;
                    if (o.Drink != null && o.Drink != Catalog.Soda && o.Drink != Catalog.Lemonade) wrong += "kid:" + o.Drink + " ";
                    if (g.IsComboBuyer || o.Chili || o.Loaded || o.Dish == Catalog.WagyuBurger) wrong += "kid:extra ";
                    if (g.Group == null) wrong += "kid alone ";
                }
                if (g.Need == "family" && g.Group == null && o.Kids != null) counterFamilies++;
            };
            for (int d = 0; d < 14; d++)
            {
                NdStock(s);
                SiRun(s);
                kidRatings += s.Guests.Count(g => g.IsKid && g.RatingGiven != 0);
                CNextDay(s);
            }
            Check("5B.3: over 14 restaurant days nobody gets a dish that does not fit", wrong.Length == 0, wrong.Length > 300 ? wrong.Substring(0, 300) : wrong);
            Check("5B.3: ...every need was served, and kids at the tables too", Needs.All.All(n => served.ContainsKey(n.Id)) && kids > 0 && kidRatings == 0,
                string.Join(" ", served.Select(kv => kv.Key + " " + kv.Value)) + " kids " + kids + " counter families " + counterFamilies);
        }

        // ------------------------------------------------------------------ run out

        private static void CheckNeedsRunOut()
        {
            Simulation s = IResto(6008);
            NdStock(s);
            foreach (string id in new[] { Catalog.Fries }) s.State.Stock.Get(id).Qty = 0;
            // a vegan joins the line, but hot dogs are all that is left
            Guest g = s.Ai.Spawn();
            g.Need = "vegan";
            g.Decided = true;
            g.Path.Clear();
            g.State = GuestState.Queued;
            g.AtSlot = true;
            g.Slot = 0;
            s.QueueList.Insert(0, g);
            int before = s.Stats.SoldOut;
            s.Tick(0.1);
            Check("5B.3: run out while waiting: they leave with their own words", g.State == GuestState.Leaving && g.Bubble == Simulation.RanOutText, g.State + " " + g.Bubble);
            Check("5B.3: ...counted as walked on, not as sold out, and not rated", s.Stats.NeedMissed["vegan"] == 1 && s.Stats.SoldOut == before && g.RatingGiven == 0, "");
            Check("5B.3: ...and the order failed without taking stock", !NdOrder(s, NdGuest(s, "vegan")) && s.State.Stock.Qty(Catalog.HotDog) == 3000, "");

            s.BuyUpgrade("fryer");
            s.State.Stock.Get(Catalog.Fries).Qty = 0;
            s.State.Warmer.Get(Catalog.Fries);
            Tray t = s.State.Warmer.Get(Catalog.Fries);
            if (t != null) t.Items.Add(new WarmerItem { Quality = 4 });
            Check("5B.3: fries from the warmer may have cheese: not for a vegan", t != null && !NdOrder(s, NdGuest(s, "vegan")) && NdOrder(s, NdGuest(s, "gluten")), "");
            s.State.Stock.Receive(Catalog.Fries, 1, 4.0, 1);
            s.State.Stock.Receive(Catalog.Cheese, 1, 4.0, 1);
            Guest v = NdGuest(s, "vegan");
            Check("5B.3: ...theirs are made plain", NdOrder(s, v) && v.Order.Fries && !v.Order.FriesPre && s.State.Stock.Qty(Catalog.Cheese) == 1, "");
        }

        // ------------------------------------------------------------------ families

        private static void CheckNeedsFamily()
        {
            Simulation s = NdResto(6009);
            WStaff(s, "w1", Stations.Waiter1, 9, 18);
            s.SetKidsMenu(true);
            bool sizes = true;
            int biggest = 0;
            for (int i = 0; i < 200; i++)
            {
                Guest first = s.Ai.Spawn();
                first.Need = "family";
                s.StartGroup(first);
                TableGroup grp = first.Group;
                biggest = Math.Max(biggest, grp.Size);
                sizes = sizes && grp.Size >= 2 && grp.Members[grp.Size - 1].IsKid && grp.Members.Count(m => m.IsKid) == 1 && grp.Members.Skip(1).All(m => m.Need == null);
            }
            Check("5B.3: a family is at least two, the last one is the kid, the others have no need", sizes && biggest == 4, "");

            string plate = s.KidsPlate();
            double cheapest = Catalog.Items.Where(d => (d.Id == "hotdog" || d.Id == "burger" || (d.Uses != null && d.Kind == "main" && !d.TableOnly)) && s.Sellable(d.Id) && s.Avail(d.Id) > 0).Min(d => s.State.Prices.Get(d.Id));
            Check("5B.3: the kids' plate is the cheapest main in stock", plate != null && s.State.Prices.Get(plate) == cheapest, plate + " " + cheapest);
            Guest kid = new Guest { Id = 5, IsKid = true };
            MenuItemDef pd = Catalog.Item(plate);
            int left = s.Avail(plate);
            bool ok = NdOrder(s, kid);
            Order o = kid.Order;
            Check("5B.3: the kid's order is one full portion of it", ok && o.Kids == plate && o.FoodCount == 1 && o.Dish == null && !o.Dog && !o.Burger && s.Avail(plate) == left - 1 && o.Text.StartsWith("Kids' plate"), ok ? o.Text : "");
            double drink = o.Drink != null ? s.State.Prices.Get(o.Drink) : 0;
            double cash = s.Cash, bill = s.Service.Charge(kid);
            Check("5B.3: ...at 60% of the price", Near(bill, 0.6 * s.State.Prices.Get(plate) + drink, 1e-9) && Near(s.Cash - cash, bill, 1e-9) && Near(kid.FoodFair, 0.6 * Pricing.Fair(plate), 1e-9), F(bill));
            Crew crew = new Crew { Lead = s.State.Staff.People[0] };
            double half = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Kids = "dal" }, crew), full = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = "dal" }, crew);
            Check("5B.3: ...and cooks quicker", Near(half, Math.Max(Balance.Service.MinCookSeconds, full * 0.7), 1e-9), F(half) + " " + F(full));
            kid.State = GuestState.EatingAtSeat;
            int ratings = s.Stats.Ratings.Count;
            s.Ai.Rate(kid);
            Check("5B.3: the kid does not rate", kid.RatingGiven == 0 && s.Stats.Ratings.Count == ratings, "");

            bool soft = true;
            s.State.Owned.Add(Catalog.UpEspresso);   // grown-up drinks are on offer too
            s.State.Stock.Receive(Catalog.Coffee, 500, 4.0, 250);
            s.State.Stock.Receive(Catalog.IcedCoffee, 500, 4.0, 250);
            s.State.Clock.Minute = 20 * 60;
            for (int i = 0; i < 300; i++)
            {
                Guest k = new Guest { Id = 100 + i, IsKid = true };
                if (!NdOrder(s, k)) continue;
                soft = soft && (k.Order.Drink == null || k.Order.Drink == Catalog.Soda || k.Order.Drink == Catalog.Lemonade);
            }
            Check("5B.3: the kid only ever drinks soda or lemonade", soft, "");

            Check("5B.3: kids' menu on: families stop x1.3", Near(s.NeedStopFactor("family"), 1.3, 1e-9), "");
            Guest counter = NdGuest(s, "family", 7);
            int food = 0;
            ok = NdOrder(s, counter);
            if (ok) food = counter.Order.FoodCount;
            Check("5B.3: at the counter a family orders one kids' plate on top", ok && counter.Order.Kids == s.KidsPlate() && food >= 2 && counter.Order.Text.Contains("kids' plate"), ok ? counter.Order.Text : "");
            s.SetKidsMenu(false);
            Guest off = NdGuest(s, "family", 8), offKid = new Guest { Id = 9, IsKid = true };
            Check("5B.3: kids' menu off: x0.7, no extra plate, the kid orders like anybody else", Near(s.NeedStopFactor("family"), 0.7, 1e-9) && s.KidsPlate() == null
                && NdOrder(s, off) && off.Order.Kids == null && NdOrder(s, offKid) && offKid.Order.Kids == null && offKid.Order.FoodCount > 0, "");
        }

        // ------------------------------------------------------------------ food lovers

        private static int NdRate(Simulation s, string need, double quality, out string comment, out bool happy)
        {
            s.State.Rng.State = 4242;
            s.Stats.Comments.Clear();
            int before = s.Stats.HappyFoodies;
            Guest g = new Guest { Id = 3, Need = need, Order = new Order { Dog = true }, Quality = quality, FoodFair = 4, FoodPaid = 12, Waited = 40 };
            g.State = GuestState.EatingStanding;
            s.Ai.Rate(g);
            comment = s.Stats.Comments.Count > 0 ? s.Stats.Comments[s.Stats.Comments.Count - 1].Text : "";
            happy = s.Stats.HappyFoodies > before;
            return g.RatingGiven;
        }

        private static void CheckNeedsFoodie()
        {
            Simulation s = IResto(6010);
            NdStock(s, 4.6);
            Check("5B.3: great food on the menu: food lovers stop x1.3", Near(s.MenuFoodQuality(), 4.6, 0.01) && Near(s.NeedStopFactor("foodie"), 1.3, 1e-9), F(s.MenuFoodQuality()));
            NdStock(s, 4.0);
            Check("5B.3: ...middling food: the normal chance", s.NeedStopFactor("foodie") == 1.0, "");
            NdStock(s, 3.0);
            Check("5B.3: ...poor food: x0.6", Near(s.NeedStopFactor("foodie"), 0.6, 1e-9), "");

            string good, bad, plain;
            bool h1, h2, h3;
            int great = NdRate(s, "foodie", 4.8, out good, out h1), poor = NdRate(s, "foodie", 3.9, out bad, out h2), normal = NdRate(s, null, 3.9, out plain, out h3);
            Check("5B.3: 4.5+ stars food: they recommend you", h1 && good.Contains("They recommend you.") && !good.Contains("pricey"), good);
            Check("5B.3: under 4.3: they expected more", !h2 && bad.Contains("Expected more from the kitchen.") && !bad.Contains("pricey"), bad);
            int cheapLover = NdRate(s, "foodie", 4.4, out plain, out h3), cheapGuest = NdRate(s, null, 4.4, out plain, out h3);
            Check("5B.3: the too expensive penalty does not apply to them", cheapLover > cheapGuest && plain.Contains("pricey") && great >= cheapLover && poor <= normal + 1, cheapLover + " vs " + cheapGuest);

            s.Stats.HappyFoodies = 12;
            double walkers = s.WalkerFactor();
            SiRun(s);
            s.State.Needs.Frozen = true;
            int buzz = s.State.Needs.FoodieBuzz;
            CNextDay(s);
            double with = s.BuzzWalkerMultiplier();
            Check("5B.3: tomorrow 1% more walkers each, 5% at most", buzz == 5 && Near(with, 1.05, 1e-9) && walkers > 0, buzz + " " + F(with));
            s.State.Needs.BuzzDay = s.State.Day - 1;
            Check("5B.3: ...for one day only", s.BuzzWalkerMultiplier() == 1.0, "");
        }

        // ------------------------------------------------------------------ allergies

        private static void CheckNeedsAllergy()
        {
            Simulation s = NdResto(6011);
            int n = Enumerable.Range(1, 50000).Count(i => s.RollAllergyMistake(NdGuest(s, "gluten", i)));
            uint rng = s.State.Rng.State;
            Check("5B.3: 4% of gluten and milk allergy meals go wrong", Near(n / 50000.0, 0.04, 0.004)
                && Enumerable.Range(1, 2000).All(i => !s.RollAllergyMistake(NdGuest(s, "vegan", i)) && !s.RollAllergyMistake(NdGuest(s, null, i)))
                && s.State.Rng.State == rng, n.ToString());

            s.State.Deals.StampOn = true;
            Guest g = null;
            for (int i = 1; i < 2000 && g == null; i++)
            {
                Guest t = NdGuest(s, "gluten", i);
                if (NdOrder(s, t) && t.Mistake) g = t;
            }
            s.State.Inspector.NextDay = s.State.Day + 15;
            s.State.Inspector.MovedSooner = false;
            s.State.Owner.Skills.AddRange(OwnerCatalog.Skills.Where(k => k.Path == "host").Select(k => k.Id));
            int free = s.Stats.FreeMeals;
            double cash = s.Cash, bill = g == null ? -1 : s.Service.Charge(g);
            Check("5B.3: a mistake: the whole meal is free, but not a stamp card meal", bill == 0 && s.Cash == cash && !g.Free && s.Stats.FreeMeals == free, F(bill));
            if (g != null) { g.State = GuestState.EatingStanding; s.Ai.Rate(g); }
            Check("5B.3: ...1 star, nothing softens it, and they say why", g != null && g.RatingGiven == 1 && s.Stats.Smoothed == 0 && s.Stats.Comments.Last().Text == "There was gluten in my food!", g == null ? "" : g.RatingGiven.ToString());
            Check("5B.3: ...the inspector comes sooner", s.State.Inspector.NextDay - s.State.Day < 15, (s.State.Inspector.NextDay - s.State.Day).ToString());

            double before = s.NeedStopFactor("gluten"), veganBefore = s.NeedStopFactor("vegan");
            s.State.ChaptersCompleted = 2;
            bool locked = s.BuyBlockReason("allergy_corner") != null;
            s.State.ChaptersCompleted = 3;
            double money = s.Cash;
            Check("5B.3: the allergy-safe corner: $300 after Chapter 3, restaurant only", locked && s.BuyUpgrade("allergy_corner") && Near(money - s.Cash, 300, 1e-9) && CSim(6012).BuyBlockReason("allergy_corner") == "Only at a restaurant.", "");
            Check("5B.3: ...no more mistakes", Enumerable.Range(1, 5000).All(i => !s.RollAllergyMistake(NdGuest(s, "dairy", i))), "");
            Check("5B.3: ...and allergy guests stop x1.15 more", Near(s.NeedStopFactor("gluten"), before * 1.15, 1e-9) && Near(s.NeedStopFactor("vegan"), veganBefore, 1e-9), F(before) + " " + F(s.NeedStopFactor("gluten")));
        }

        // ------------------------------------------------------------------ untouched

        private static void CheckNeedsUntouched()
        {
            Simulation s = IResto(6013);
            bool regulars = true, critics = true, strangers = false;
            for (int i = 0; i < 2000; i++)
            {
                Guest g = s.Ai.Spawn();
                strangers = strangers || g.Need != null;
                Guest r = s.Ai.Spawn(s.State.Regulars.All[0]);
                regulars = regulars && r.Need == null;
            }
            for (int i = 0; i < 100; i++)
            {
                s.State.Clock.Minute = 22 * 60;
                s.Critic.Active = true; s.Critic.State = CriticState.Waiting;
                Guest c = s.Ai.Spawn();
                critics = critics && c.IsCritic && c.Need == null;
            }
            Check("5B.3: regulars and critics have no needs; strangers can", regulars && critics && strangers, regulars + " " + critics + " " + strangers);
        }

        // ------------------------------------------------------------------ screens

        private static void CheckNeedsScreens()
        {
            Simulation s = NdResto(6014);
            foreach (MenuItemDef d in Catalog.Items) if (d.Uses != null && d.Kind == "main") s.SetOnMenu(d.Id, false);
            s.SetOnMenu("fries", false);
            for (int i = 0; i < 12; i++) s.NothingForMe(NdGuest(s, "vegan", i));
            string hint = s.NeedsHint();
            Check("5B.3: the hint names who walked on and up to two dishes", hint.StartsWith("Vegans walked on 12 times this week. Try: ") && hint.Split(',').Length <= 2, hint);
            s.Stats.NeedServed["family"] = 9;
            s.Stats.NeedMissed["dairy"] = 2;
            s.State.Needs.KidsMenu = false;
            SiRun(s);
            string line = s.LastReport.NeedsLine;
            Check("5B.3: the report line", line.StartsWith("Needs: ") && line.Contains("served") && line.Contains("walked on (") && line.Contains("vegan") && line.Contains("milk allergy"), line);
            Check("5B.3: the week keeps the numbers", s.NeedMissedWeek("vegan") >= 12 && s.NeedServedWeek("family") >= 9, s.NeedMissedWeek("vegan") + " " + s.NeedServedWeek("family"));
            for (int d = 0; d < 7; d++) { CNextDay(s); s.State.Needs.Frozen = true; SiRun(s); }
            Check("5B.3: ...for seven days only", s.State.Needs.Week.Count == 7 && s.NeedMissedWeek("vegan") == 0, s.NeedMissedWeek("vegan").ToString());

            s = IResto(6015);
            Guest g = s.Ai.Spawn();
            string cards = "";
            foreach (NeedDef n in Needs.All) { g.Need = n.Id; cards += s.InspectGuest(g.Id).Need + "|"; }
            g.Need = null;
            Check("5B.3: the guest card says the need", cards == "Vegetarian|Vegan|Gluten allergy|Milk allergy|Here with a kid|Picky food lover|" && s.InspectGuest(g.Id).Need == null, cards);

            AchievementDef a = ProgressCatalog.Achievement("everyone");
            foreach (NeedDef n in Needs.All.Take(5)) s.Stats.NeedServed[n.Id] = 1;
            bool five = a.Check(s);
            s.Stats.NeedServed["foodie"] = 1;
            Check("5B.3: Something for everyone: all six needs in one day", a.Name == "Something for everyone" && !five && a.Check(s), "");

            // a tour group has no needs
            s = IResto(6016);
            NdStock(s);
            typeof(Simulation).GetField("_tourLeft", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(s, 50);
            Guest w = s.Ai.Spawn();
            w.Need = "vegan";
            for (int i = 0; i < 600 && !w.Decided; i++) s.Tick(0.1);
            Check("5B.3: a waiting tour group clears the need", w.Decided && w.Need == null, w.Need ?? "");
        }

        // ------------------------------------------------------------------ saves

        private static void CheckNeedsSaves()
        {
            Simulation plain = Simulation.NewGame(6017);
            SiRun(plain);
            Check("5B.3: no needs block at the stand", !SiNow(plain).Contains("\"needs\""), "");

            Simulation s = IResto(6018);
            s.SetKidsMenu(true);
            s.State.Needs.FoodieBuzz = 3;
            s.State.Needs.BuzzDay = s.State.Day;
            NeedsDay d = new NeedsDay();
            d.Served["vegan"] = 4;
            d.Missed["gluten"] = 2;
            s.State.Needs.Week.Add(d);
            s.State.Owned.Add("allergy_corner");
            string json = SiNow(s);
            Simulation t = SiLoad(json);
            Check("5B.3: save and load keep the needs and the corner", json.Contains("\"needs\"") && t.State.Needs.KidsMenu && t.State.Needs.FoodieBuzz == 3 && t.State.Needs.BuzzDay == s.State.Day
                && t.State.Needs.Week.Last().Served["vegan"] == 4 && t.State.Needs.Week.Last().Missed["gluten"] == 2 && t.Owns("allergy_corner") && SiNow(SiLoad(SiNow(t))) == SiNow(t), "");

            SaveState old = new SaveState();
            s.State.Save(old);
            old.Needs = null;
            Simulation o = SiLoad(SiJson(old));
            Check("5B.3: an old save loads with the kids' menu off and an empty week", !o.State.Needs.KidsMenu && o.State.Needs.FoodieBuzz == 0 && o.State.Needs.Week.Count == 0, "");

            NeedsSave silly = new NeedsSave { FoodieBuzz = 999, BuzzDay = s.State.Day };
            for (int i = 0; i < 20; i++) silly.Week.Add(new NeedsDaySave { Served = new Dictionary<string, int> { { "vegan", i == 19 ? 1000000 : -3 }, { "martian", 5 } }, Missed = null });
            silly.Week[18] = null;
            old.Needs = silly;
            Simulation x = SiLoad(SiJson(old));
            Check("5B.3: silly values: counts 0 to 9999, unknown needs dropped, 7 days, buzz 5 at most", x.State.Needs.Week.Count == 7 && x.State.Needs.FoodieBuzz == 5
                && x.State.Needs.Week[6].Served["vegan"] == 9999 && x.State.Needs.Week.Take(6).All(w => w.Served.Count == 0 && w.Missed.Count == 0), "");
            silly.BuzzDay = s.State.Day - 2;
            silly.Week = null;
            Simulation y = SiLoad(SiJson(old));
            Check("5B.3: ...a buzz for another day is dropped, and a missing week is fine", y.State.Needs.FoodieBuzz == 0 && y.State.Needs.Week.Count == 0, "");
        }
    }
}
