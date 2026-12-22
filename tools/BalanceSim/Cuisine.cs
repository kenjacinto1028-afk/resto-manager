using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 3.8 restaurant player: on the first restaurant morning the bot buys the big machines and recipes of a cuisine and orders their ingredients every night.
    /// CITYMENU = american (nothing new, the 3.7 default) | italian | mexican | both | filipino (menu pack 2: the wok burner and every Filipino recipe) | chinese (menu pack 3: wok burner, bamboo steamer and every Chinese recipe) | korean (menu pack 4: wok burner, Korean grill, fryer, table ventilation and every Korean recipe) | indian (menu pack 5: tandoor, fryer and every Indian recipe) | japanese (step 4.7: stock pot, noodle boiler, fryer and every Japanese recipe; the night order buys pork bones for the broth) | pub (step 4.8: bar counter, taps, fryer, licence, fish & chips and house brew; 4 chapters done; the night order buys kegs for the drafts) | thai (menu pack 6: wok burner and every Thai recipe; SPICE=range sets pad thai Mild and green curry Hot, SPICE=hot sets every spicy dish Hot, otherwise all stay Medium) | vietnamese (menu pack 7: stock pot and every Vietnamese recipe; the night order buys pork bones for the phở broth). WALKIN=1 also buys the walk-in cooler. Used with CITYLAYOUT=tidy or full.
    /// The machines, recipes and walk-in count as the one-time purchase (Capex), paid from a gift that is taken back out of the profit, as in BuyFull.
    /// </summary>
    internal static partial class Program
    {
        private static readonly string Menu = Environment.GetEnvironmentVariable("CITYMENU") ?? "american";
        private static readonly bool Focus = Environment.GetEnvironmentVariable("FOCUS") == "1";   // stop buying hot dogs, burgers and fries once the new cuisine is in
        private static readonly bool WalkIn = Environment.GetEnvironmentVariable("WALKIN") == "1";
        private static readonly bool Pack1 = Environment.GetEnvironmentVariable("PACK") == "1";   // menu pack 1: also the cuisine's pack recipes (family recipes once the supplier counts you as Regular)
        private static bool Italian { get { return Menu == "italian" || Menu == "both"; } }
        private static bool Mexican { get { return Menu == "mexican" || Menu == "both"; } }
        private static bool Filipino { get { return Menu == "filipino"; } }
        private static bool Chinese { get { return Menu == "chinese"; } }
        private static bool Korean { get { return Menu == "korean"; } }
        private static bool Indian { get { return Menu == "indian"; } }
        private static bool Japanese { get { return Menu == "japanese"; } }
        private static bool PubMenu { get { return Menu == "pub"; } }
        private static bool Thai { get { return Menu == "thai"; } }
        private static bool Vietnamese { get { return Menu == "vietnamese"; } }
        private static readonly string SpiceChoice = Environment.GetEnvironmentVariable("SPICE") ?? "";   // menu pack 6: "" | range | hot

        /// <summary>Menu pack 6: the spice levels SPICE asks for, on the dishes owned by now.</summary>
        private static void SetSpice(Simulation sim)
        {
            if (SpiceChoice == "range") { sim.SetSpice(Catalog.PadThai, SpiceLevel.Mild); sim.SetSpice(Catalog.GreenCurry, SpiceLevel.Hot); }
            if (SpiceChoice == "hot") foreach (MenuItemDef d in Catalog.Items) if (d.Spicy) sim.SetSpice(d.Id, SpiceLevel.Hot);
        }

        /// <summary>Ingredient (or own-stock item) → the product the bot orders it from (the cheapest pack per portion).</summary>
        private static readonly Dictionary<string, string> IngredientProduct = new Dictionary<string, string>
        {
            { Catalog.Dough, "deli_dough" }, { Catalog.Mozzarella, "deli_mozzarella" }, { Catalog.TomatoSauce, "deli_sauce" }, { Catalog.Pepperoni, "deli_pepperoni" },
            { Catalog.Pasta, "deli_pasta" }, { Catalog.Mascarpone, "deli_mascarpone" }, { Catalog.Tortillas, "mercado_tortillas" }, { Catalog.TacoMeat, "mercado_pork" },
            { Catalog.Avocados, "mercado_avocados" }, { Catalog.RiceBeans, "mercado_rice_beans" }, { Catalog.ChurroMix, "mercado_churro" }, { Catalog.Horchata, "mercado_horchata" },
            { Catalog.Cheese, "dairy_cheese" },
            { Catalog.Pancetta, "deli_pancetta" }, { Catalog.Cream, "deli_cream" }, { Catalog.Masa, "mercado_masa" }, { Catalog.Corn, "mercado_corn" }, { Catalog.TresLechesCake, "mercado_tres_leches" },
            { Catalog.Chicken, "sarisari_chicken" }, { Catalog.PorkBelly, "sarisari_pork_belly" }, { Catalog.JasmineRice, "sarisari_rice" }, { Catalog.PancitNoodles, "sarisari_noodles" },
            { Catalog.LumpiaWrappers, "sarisari_wrappers" }, { Catalog.Tapa, "sarisari_tapa" }, { Catalog.SinigangBase, "sarisari_sinigang" }, { Catalog.HaloHaloMix, "sarisari_halo_halo" }, { Catalog.Calamansi, "sarisari_calamansi" },
            { Catalog.EggNoodles, "asian_noodles" }, { Catalog.WontonWrappers, "asian_wrappers" }, { Catalog.BokChoy, "asian_bok_choy" }, { Catalog.Tofu, "asian_tofu" },
            { Catalog.Duck, "asian_duck" }, { Catalog.BaoBuns, "asian_bao" }, { Catalog.EggTartBox, "asian_egg_tarts" }, { Catalog.JasmineTea, "asian_jasmine_tea" },
            { Catalog.Kimchi, "korean_kimchi" }, { Catalog.BulgogiBeef, "korean_beef" }, { Catalog.Gochujang, "korean_gochujang" }, { Catalog.RiceCakes, "korean_rice_cakes" },
            { Catalog.GlassNoodles, "korean_glass_noodles" }, { Catalog.Namul, "korean_namul" }, { Catalog.BingsuMix, "korean_bingsu" }, { Catalog.BarleyTea, "korean_barley_tea" },
            { Catalog.CurrySpices, "spice_curry" }, { Catalog.Lentils, "spice_lentils" }, { Catalog.Basmati, "spice_basmati" }, { Catalog.Paneer, "spice_paneer" },
            { Catalog.NaanDough, "spice_naan" }, { Catalog.SamosaPastry, "spice_samosa" }, { Catalog.GulabMix, "spice_gulab" }, { Catalog.MangoLassi, "spice_lassi" }, { Catalog.MasalaChai, "spice_chai" },
            { Catalog.RamenNoodles, "asian_ramen" }, { Catalog.PorkBones, "butcher_bones" }, { Catalog.Eggs, "farm_eggs" }, { Catalog.Miso, "asian_miso" }, { Catalog.GyozaBox, "asian_gyoza" }, { Catalog.MochiBox, "asian_mochi" }, { Catalog.GreenTea, "asian_green_tea" },
            { Catalog.ChickenWings, "butcher_wings" }, { Catalog.WhiteFish, "fish_white" }, { Catalog.Fries, "bulk_fries" }, { Catalog.BeerKeg, "brew_beer" }, { Catalog.HouseKeg, "brew_house" }, { Catalog.Cider, "brew_cider" },
            { Catalog.RiceNoodles, "asian_rice_noodles" }, { Catalog.Shrimp, "asian_shrimp" }, { Catalog.ThaiCurryPaste, "asian_curry_paste" }, { Catalog.CoconutMilk, "asian_coconut_milk" }, { Catalog.StewingBeef, "asian_beef" },
            { Catalog.PeanutSauce, "asian_peanut_sauce" }, { Catalog.ThaiHerbs, "asian_thai_herbs" }, { Catalog.GreenPapaya, "asian_papaya" }, { Catalog.Mango, "asian_mango" }, { Catalog.ThaiIcedTea, "asian_thai_tea" },
            { Catalog.RicePaper, "asian_rice_paper" }, { Catalog.VietHerbs, "asian_herbs" }, { Catalog.BanhXeoBatter, "asian_batter" }, { Catalog.CheMix, "asian_che" }, { Catalog.BeefBrisket, "butcher_brisket" }, { Catalog.Baguette, "bakery_baguette" }, { Catalog.VietCoffee, "asian_viet_coffee" }
        };

        public static int CuisineCooler, CuisineNights;   // nights the cooler cut the ingredient order (printed at the end)
        public static Dictionary<string, double> SoldTotal = new Dictionary<string, double>();

        /// <summary>Buys the machines and recipes for <see cref="Menu"/> (and the walk-in) once. Returns what it cost; the gift is added to <see cref="Gift"/>.</summary>
        private static double BuyCuisine(Simulation sim)
        {
            if (!sim.AtRestaurant) return 0;
            List<string> roles = new List<string>(), recipes = new List<string>();
            if (Italian) { roles.Add(FurnitureDef.MachineOven); roles.Add(FurnitureDef.MachinePasta); recipes.Add(Catalog.UpCalzone); recipes.Add(Catalog.UpTiramisu); }
            if (Mexican) { roles.Add(FurnitureDef.MachinePlancha); roles.Add(FurnitureDef.MachineSteamer); recipes.Add(Catalog.UpQuesadilla); recipes.Add(Catalog.UpChurros); recipes.Add(Catalog.UpHorchata); }
            if (Pack1 && Italian) recipes.AddRange(new[] { Catalog.UpCarbonara, Catalog.UpMinestrone, Catalog.UpBruschetta, Catalog.UpPannaCotta });
            if (Pack1 && Mexican) recipes.AddRange(new[] { Catalog.UpEnchiladas, Catalog.UpTamales, Catalog.UpElote, Catalog.UpGuacamole, Catalog.UpTresLeches });
            if (Filipino) { roles.Add(FurnitureDef.MachineWok); recipes.AddRange(new[] { Catalog.UpLechonKawali, Catalog.UpSisig, Catalog.UpSinigang, Catalog.UpTapsilog, Catalog.UpHaloHalo, Catalog.UpCalamansi }); }   // menu pack 2
            if (Chinese) { roles.Add(FurnitureDef.MachineWok); roles.Add(FurnitureDef.MachineBamboo); recipes.AddRange(new[] { Catalog.UpFriedRice, Catalog.UpChowMein, Catalog.UpSpringRolls, Catalog.UpMapoTofu, Catalog.UpPekingDuck, Catalog.UpCharSiuBao, Catalog.UpDimSum, Catalog.UpEggTarts, Catalog.UpJasmineTea }); }   // menu pack 3
            if (Korean) { roles.Add(FurnitureDef.MachineWok); roles.Add(FurnitureDef.MachineKoreanGrill); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpVentilation, Catalog.UpKimchiFriedRice, Catalog.UpTteokbokki, Catalog.UpKimchiPlate, Catalog.UpKoreanChicken, Catalog.UpBulgogi, Catalog.UpJapchae, Catalog.UpKoreanBbq, Catalog.UpBingsu, Catalog.UpBarleyTea }); }   // menu pack 4
            if (Indian) { roles.Add(FurnitureDef.MachineTandoor); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpDal, Catalog.UpNaan, Catalog.UpSamosas, Catalog.UpBiryani, Catalog.UpPaneerTikka, Catalog.UpThali, Catalog.UpGulabJamun, Catalog.UpMangoLassi, Catalog.UpMasalaChai }); }   // menu pack 5
            if (Japanese) { roles.Add(FurnitureDef.MachineStockPot); roles.Add(FurnitureDef.MachineNoodle); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpMisoRamen, Catalog.UpKaraage, Catalog.UpMochi }); }   // step 4.7
            if (PubMenu) { roles.Add(FurnitureDef.MachineBar); roles.Add(FurnitureDef.MachineTaps); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpFishChips, Catalog.UpHouseBrew }); sim.State.ChaptersCompleted = Math.Max(sim.State.ChaptersCompleted, Balance.Pub.LicenceChapters); }   // step 4.8
            if (Thai) { roles.Add(FurnitureDef.MachineWok); recipes.AddRange(new[] { Catalog.UpPadThai, Catalog.UpGreenCurry, Catalog.UpTomYum, Catalog.UpMassaman, Catalog.UpSatay, Catalog.UpSomTam, Catalog.UpMangoStickyRice, Catalog.UpThaiIcedTea }); }   // menu pack 6
            if (Vietnamese) { roles.Add(FurnitureDef.MachineStockPot); recipes.AddRange(new[] { Catalog.UpBanhMi, Catalog.UpSummerRolls, Catalog.UpBunCha, Catalog.UpBanhXeo, Catalog.UpChe, Catalog.UpVietCoffee }); }   // menu pack 7
            if (WalkIn && !sim.HasWalkIn) roles.Add(FurnitureDef.MachineWalkIn);
            roles = roles.Where(r => sim.State.Furniture.MachineCount(r) == 0).ToList();
            recipes = recipes.Where(u => !sim.Owns(u) && !(Catalog.Upgrade(u).NeedsSupplierLevel > 0 && sim.SupplierLevel(Catalog.Upgrade(u).NeedsSupplier) < Catalog.Upgrade(u).NeedsSupplierLevel)).ToList();
            if (roles.Count == 0 && recipes.Count == 0) { SetSpice(sim); return 0; }
            double before = sim.Cash;
            if (sim.Cash < 5000) { double g = 5000 - sim.Cash; Gift += g; sim.State.Wallet.Cash += g; before += g; }
            if (PubMenu && !sim.Owns(Catalog.UpLicence) && !sim.BuyUpgrade(Catalog.UpLicence)) Console.WriteLine("could not buy the licence: " + sim.BuyBlockReason(Catalog.UpLicence));   // step 4.8: before the taps
            foreach (string r in roles)
            {
                int uid = r == FurnitureDef.MachineWalkIn ? sim.BuyWalkIn() : sim.BuyMachineCopy(r);
                if (uid == 0) Console.WriteLine("could not buy " + r + ": " + (r == FurnitureDef.MachineWalkIn ? "" : sim.CopyBlockReason(r)));
            }
            if (Chinese || Korean || Thai) foreach (string id in new[] { Catalog.Adobo, Catalog.Pancit, Catalog.Lumpia, Catalog.GarlicRice }) sim.SetOnMenu(id, false);   // menu pack 3: the wok burner's Filipino starters go off before the recipes fill the menu
            if (Japanese) sim.SetOnMenu(Catalog.Pho, false);   // menu pack 7: the stock pot holds phở too; the Japanese number is Japanese food only
            foreach (string u in recipes) if (!sim.BuyUpgrade(u)) Console.WriteLine("could not buy " + u);
            SetSpice(sim);
            return before - sim.Cash;
        }

        /// <summary>Orders 1.4 days of every ingredient the new dishes used yesterday (at least a starter amount), cut to the cooler room and the cash left.</summary>
        private static void RestockCuisine(Simulation sim)
        {
            if (!sim.AtRestaurant || Menu == "american") return;
            DayReport r = sim.LastReport;
            Dictionary<string, int> use = new Dictionary<string, int>();
            foreach (MenuItemDef m in Catalog.Items)
            {
                if (!sim.OwnsItem(m.Id) || Array.IndexOf(Catalog.DishCuisines, m.Cuisine) < 0) continue;
                int n; r.SoldByItem.TryGetValue(m.Id, out n);
                double t; SoldTotal.TryGetValue(m.Id, out t); SoldTotal[m.Id] = t + n;
                string[] parts = m.Uses ?? new[] { m.Id };
                foreach (string ing in parts) { int u; use.TryGetValue(ing, out u); use[ing] = u + n; }
            }
            // step 4.7: broth is not bought: its need is a need for pork bones (bowls on the shelf and in the pot count as bones)
            int brothHave = 0, brothUse;
            if (use.TryGetValue(Catalog.Broth, out brothUse))
            {
                use.Remove(Catalog.Broth);
                use[Catalog.PorkBones] = brothUse;
                brothHave = sim.State.Stock.Qty(Catalog.Broth) + sim.PotBowls;
            }
            // step 4.8: draft drinks are not bought: their need is a need for sealed kegs (tapped glasses count too)
            Dictionary<string, int> tapped = new Dictionary<string, int>();
            foreach (string[] k in new[] { new[] { Catalog.DraftBeer, Catalog.BeerKeg }, new[] { Catalog.HouseBrew, Catalog.HouseKeg } })
            {
                int glasses;
                if (!use.TryGetValue(k[0], out glasses)) continue;
                use.Remove(k[0]);
                use[k[1]] = glasses;
                tapped[k[1]] = sim.State.Stock.Qty(k[0]);
            }
            Dictionary<string, int> need = new Dictionary<string, int>();
            int coolerNeed = 0;
            foreach (KeyValuePair<string, int> kv in use)
            {
                int usage = Math.Max(kv.Value, 12);
                int open;
                tapped.TryGetValue(kv.Key, out open);
                int n = (int)Math.Ceiling(usage * 1.4) - sim.State.Stock.Qty(kv.Key) - open - (kv.Key == Catalog.PorkBones ? brothHave : 0) - (IngredientProduct.ContainsKey(kv.Key) ? sim.PacksOrdered(IngredientProduct[kv.Key]) * Catalog.Product(IngredientProduct[kv.Key]).Portions : 0);
                if (n <= 0) continue;
                need[kv.Key] = n;
                if (Simulation.UsesCooler(kv.Key)) coolerNeed += n;
            }
            int room = sim.CoolerSize - sim.State.Stock.CoolerUsed(2) - sim.OrderCoolerPortions();
            double scale = coolerNeed > room ? Math.Max(0, room) / (double)coolerNeed : 1.0;
            if (scale < 1.0) CuisineCooler++;
            CuisineNights++;
            foreach (KeyValuePair<string, int> kv in need)
            {
                ProductDef p = Catalog.Product(IngredientProduct[kv.Key]);
                double n = Simulation.UsesCooler(kv.Key) ? kv.Value * scale : kv.Value;
                int packs = (int)Math.Ceiling(n / p.Portions - 0.25);
                if (packs > 0 && sim.OrderTotal() + p.PackPrice <= sim.Cash) sim.AddPacks(p.Id, packs);
                while (sim.OrderTotal() > sim.Cash && sim.PacksOrdered(p.Id) > 0) sim.AddPacks(p.Id, -1);
            }
        }

        private static void PrintCuisine()
        {
            if (Menu == "american") return;
            double all = SoldTotal.Values.Sum();
            Console.WriteLine("Menu " + Menu + (WalkIn ? " + walk-in" : "") + ": new dishes sold (all arms) " + string.Join(", ", SoldTotal.Where(k => k.Value > 0).OrderByDescending(k => k.Value).Select(k => k.Key + " " + (100 * k.Value / Math.Max(1, all)).ToString("0") + "%"))
                + "; cooler cut the ingredient order on " + CuisineCooler + " of " + CuisineNights + " nights");
        }
    }
}
