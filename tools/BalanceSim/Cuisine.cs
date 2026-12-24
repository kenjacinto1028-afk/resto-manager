using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace BalanceSim
{
    /// <summary>
    /// Step 3.8 restaurant player: on the first restaurant morning the bot buys the big machines and recipes of a cuisine and orders their ingredients every night.
    /// CITYMENU = american (nothing new, the 3.7 default) | italian | mexican | both | filipino (menu pack 2: the wok burner and every Filipino recipe) | chinese (menu pack 3: wok burner, bamboo steamer and every Chinese recipe) | korean (menu pack 4: wok burner, Korean grill, fryer, table ventilation and every Korean recipe) | indian (menu pack 5: tandoor, fryer and every Indian recipe) | japanese (step 4.7: stock pot, noodle boiler, fryer and every Japanese recipe; the night order buys pork bones for the broth) | japanese2 (menu pack 11: japanese plus udon and every Japanese home cooking recipe) | italian2 / mexican2 (menu pack 12: italian or mexican with PACK=1, plus every pack 12 recipe; compare with PACK=1; the full menu needs NOSTAND=1 FOCUS=1: no hot dogs, burgers, fries or lemonade, so that 16 places hold it) | filipino2 / chinese2 (menu pack 13: filipino or chinese plus every pack 13 recipe; PREDAYS=42 moves the 14 days into winter, for bibingka) | pub (step 4.8: bar counter, taps, fryer, licence, fish & chips and house brew; 4 chapters done; the night order buys kegs for the drafts) | thai (menu pack 6: wok burner and every Thai recipe; SPICE=range sets pad thai Mild and green curry Hot, SPICE=hot sets every spicy dish Hot, otherwise all stay Medium) | vietnamese (menu pack 7: stock pot and every Vietnamese recipe; the night order buys pork bones for the phở broth) | mideast (menu pack 8: vertical rotisserie, fryer and every Middle Eastern recipe) | cafe (menu pack 9: pizza oven, espresso machine, cocoa pot and every Café recipe; the night order also buys coffee, cold brew and cocoa) | pub2 / chef2 / finedining2 (menu pack 14: pub, chef or finedining plus the pack 14 recipes; both pub arms buy the pizza oven; use CHAPTERS=5 for the importer; SOLDCOUNTS=1 prints portions sold) | diner (menu pack 10: fryer and every American diner recipe; the hot dog order also covers the corn dogs) | chef (step 5.3: range, wine fridge, licence, fryer, every Chef recipe, decor until the room is cozy; 5 chapters done) | finedining (step 5.3: as chef, but only Chef foods on the menu, prices 1.15x fair until Fine dining is earned and 1.5x after, decor for the doubled cozy cap, and a head cook trained to Cook 5). CHAPTERS=5 sets 5 chapters done for the other menus too, to compare them with chef and finedining. WAITERALL=1 (with CITYLAYOUT=full) keeps a waiter on from 8 to 24, two people taking half each. bistro (step 5.6: Chef's kitchen + Italian + American with the best ingredients; use FOCUS=1 WAITERALL=1). KEEP=n lets finedining keep n other foods on. WALKIN=1 also buys the walk-in cooler. Used with CITYLAYOUT=tidy or full.
    /// The machines, recipes and walk-in count as the one-time purchase (Capex), paid from a gift that is taken back out of the profit, as in BuyFull.
    /// </summary>
    internal static partial class Program
    {
        private static string Menu = Environment.GetEnvironmentVariable("CITYMENU") ?? "american";
        private static readonly bool Focus = Environment.GetEnvironmentVariable("FOCUS") == "1";   // stop buying hot dogs, burgers and fries once the new cuisine is in
        private static bool WalkIn = Environment.GetEnvironmentVariable("WALKIN") == "1";
        private static readonly bool Pack1 = Environment.GetEnvironmentVariable("PACK") == "1" || Environment.GetEnvironmentVariable("CITYMENU") == "italian2" || Environment.GetEnvironmentVariable("CITYMENU") == "mexican2";   // menu pack 1: also the cuisine's pack recipes (family recipes once the supplier counts you as Regular)
        private static readonly bool NoStand = Environment.GetEnvironmentVariable("NOSTAND") == "1";   // menu pack 12: no stand food
        private static bool Bistro { get { return Menu == "bistro"; } }   // step 5.6: Chef + Italian + American, the best ingredients
        private static bool Italian { get { return Menu == "italian" || Menu == "italian2" || Menu == "both" || Menu == "needs" || Bistro; } }
        private static bool Mexican { get { return Menu == "mexican" || Menu == "mexican2" || Menu == "both"; } }
        private static bool Filipino { get { return Menu == "filipino" || Menu == "filipino2"; } }
        private static bool Chinese { get { return Menu == "chinese" || Menu == "chinese2"; } }
        private static bool Korean { get { return Menu == "korean"; } }
        private static bool Indian { get { return Menu == "indian" || Menu == "needs"; } }
        // step 5B.3: "needs" = a pasta cooker and a tandoor with dal and biryani (3+ mains for every food need); "meat" = hot dogs and burgers only
        private static bool NeedsMenu { get { return Menu == "needs"; } }
        private static bool MeatMenu { get { return Menu == "meat"; } }
        private static bool Japanese { get { return Menu == "japanese" || JapaneseHome; } }
        private static bool JapaneseHome { get { return Menu == "japanese2"; } }   // menu pack 11
        private static bool PubMenu { get { return Menu == "pub" || Menu == "pub2"; } }   // menu pack 14: pub2
        private static bool Thai { get { return Menu == "thai"; } }
        private static bool Vietnamese { get { return Menu == "vietnamese"; } }
        private static bool Mideast { get { return Menu == "mideast"; } }
        private static bool CafeMenu { get { return Menu == "cafe"; } }   // menu pack 9
        private static bool Diner { get { return Menu == "diner"; } }   // menu pack 10
        private static bool FineMenu { get { return Menu == "finedining" || Menu == "finedining2"; } }
        private static bool ChefMenu { get { return Menu == "chef" || Menu == "chef2" || FineMenu || Bistro; } }   // step 5.3
        private static readonly int ChaptersSet = int.Parse(Environment.GetEnvironmentVariable("CHAPTERS") ?? "0");
        private static readonly int KeepFoods = int.Parse(Environment.GetEnvironmentVariable("KEEP") ?? "0");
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
            { Catalog.RicePaper, "asian_rice_paper" }, { Catalog.VietHerbs, "asian_herbs" }, { Catalog.BanhXeoBatter, "asian_batter" }, { Catalog.CheMix, "asian_che" }, { Catalog.BeefBrisket, "butcher_brisket" }, { Catalog.Baguette, "bakery_baguette" }, { Catalog.VietCoffee, "asian_viet_coffee" },
            { Catalog.Flatbread, "medit_flatbread" }, { Catalog.ChickpeaMix, "medit_chickpeas" }, { Catalog.Tahini, "medit_tahini" }, { Catalog.Lamb, "medit_lamb" }, { Catalog.ZaatarCheese, "medit_zaatar" }, { Catalog.BaklavaBox, "medit_baklava" }, { Catalog.KnafehMix, "medit_knafeh" }, { Catalog.MintTea, "medit_mint_tea" },
            { Catalog.ButterPastry, "bakery_pastry" }, { Catalog.BagelDough, "bakery_bagels" }, { Catalog.CakeMix, "bakery_cake_mix" }, { Catalog.CreamCheese, "dairy_cream_cheese" }, { Catalog.MatchaLatte, "roaster_matcha" },
            { Catalog.Coffee, "roaster_beans" }, { Catalog.IcedCoffee, "roaster_coldbrew" }, { Catalog.Cocoa, "dairy_cocoa" },
            { Catalog.Ribs, "butcher_ribs" }, { Catalog.Macaroni, "bulk_macaroni" }, { Catalog.BatterMix, "bulk_batter" }, { Catalog.RootBeerFloat, "corner_root_beer" },
            { Catalog.LasagnaSheets, "deli_lasagna" }, { Catalog.Arborio, "deli_arborio" }, { Catalog.Gelato, "deli_gelato" }, { Catalog.Hominy, "mercado_hominy" }, { Catalog.AguaFresca, "mercado_agua" },   // menu pack 12
            { Catalog.Longganisa, "sarisari_longganisa" }, { Catalog.BibingkaMix, "sarisari_bibingka" }, { Catalog.UbeCakeBox, "sarisari_ube_cake" }, { Catalog.SweetSourSauce, "asian_sweet_sour" },   // menu pack 13
            { Catalog.Sausages, "butcher_sausages" }, { Catalog.MashPotatoes, "farm_mash" }, { Catalog.PuffBeef, "import_wellington" }, { Catalog.Cocktail, "import_cocktails" },   // menu pack 14
            { Catalog.UdonNoodles, "asian_udon" }, { Catalog.Panko, "asian_panko" }, { Catalog.TakoyakiMix, "asian_takoyaki" }, { Catalog.TaiyakiMix, "asian_taiyaki" },
            { Catalog.Steak, "butcher_steak" }, { Catalog.WholeChicken, "butcher_whole_chicken" }, { Catalog.Vegetables, "farm_vegetables" }, { Catalog.HouseWine, "import_wine" }
        };

        public static int CuisineCooler, CuisineNights;   // nights the cooler cut the ingredient order (printed at the end)
        public static Dictionary<string, double> SoldTotal = new Dictionary<string, double>();

        /// <summary>Buys the machines and recipes for <see cref="Menu"/> (and the walk-in) once. Returns what it cost; the gift is added to <see cref="Gift"/>.</summary>
        private static double BuyCuisine(Simulation sim)
        {
            if (!sim.AtRestaurant) return 0;
            if (ChaptersSet > 0 || ChefMenu) sim.State.ChaptersCompleted = Math.Max(sim.State.ChaptersCompleted, ChaptersSet > 0 ? ChaptersSet : Balance.Chef.UnlockChapters);
            List<string> roles = new List<string>(), recipes = new List<string>();
            if (MeatMenu) sim.SetOnMenu(Catalog.Fries, false);
            if (NeedsMenu) { roles.Add(FurnitureDef.MachinePasta); roles.Add(FurnitureDef.MachineTandoor); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpDal, Catalog.UpBiryani }); }
            if (Italian && !NeedsMenu) { roles.Add(FurnitureDef.MachineOven); roles.Add(FurnitureDef.MachinePasta); recipes.Add(Catalog.UpCalzone); recipes.Add(Catalog.UpTiramisu); }
            if (Mexican) { roles.Add(FurnitureDef.MachinePlancha); roles.Add(FurnitureDef.MachineSteamer); recipes.Add(Catalog.UpQuesadilla); recipes.Add(Catalog.UpChurros); recipes.Add(Catalog.UpHorchata); }
            if (Pack1 && Italian) recipes.AddRange(new[] { Catalog.UpCarbonara, Catalog.UpMinestrone, Catalog.UpBruschetta, Catalog.UpPannaCotta });
            if (Pack1 && Mexican) recipes.AddRange(new[] { Catalog.UpEnchiladas, Catalog.UpTamales, Catalog.UpElote, Catalog.UpGuacamole, Catalog.UpTresLeches });
            if (Menu == "italian2") recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpRisotto, Catalog.UpLasagna, Catalog.UpArancini, Catalog.UpFocaccia, Catalog.UpAffogato });   // menu pack 12
            if (Menu == "mexican2") recipes.AddRange(new[] { Catalog.UpPozole, Catalog.UpTortas, Catalog.UpAguaFresca });
            if (Menu == "italian" && NoStand) recipes.Add(Catalog.UpFryer);   // menu pack 12: the same machines in both arms
            if (Filipino) { roles.Add(FurnitureDef.MachineWok); recipes.AddRange(new[] { Catalog.UpLechonKawali, Catalog.UpSisig, Catalog.UpSinigang, Catalog.UpTapsilog, Catalog.UpHaloHalo, Catalog.UpCalamansi }); }   // menu pack 2
            if (Chinese) { roles.Add(FurnitureDef.MachineWok); roles.Add(FurnitureDef.MachineBamboo); recipes.AddRange(new[] { Catalog.UpFriedRice, Catalog.UpChowMein, Catalog.UpSpringRolls, Catalog.UpMapoTofu, Catalog.UpPekingDuck, Catalog.UpCharSiuBao, Catalog.UpDimSum, Catalog.UpEggTarts, Catalog.UpJasmineTea }); }   // menu pack 3
            if (Filipino && NoStand) roles.Add(FurnitureDef.MachineOven);   // menu pack 13: bibingka's oven, in both arms
            if (Menu == "filipino2") recipes.AddRange(new[] { Catalog.UpLongsilog, Catalog.UpKareKare, Catalog.UpUbeCake, Catalog.UpBibingka });
            if (Menu == "chinese2") recipes.AddRange(new[] { Catalog.UpSweetSourPork, Catalog.UpWontonSoup, Catalog.UpCongee });
            if (Korean) { roles.Add(FurnitureDef.MachineWok); roles.Add(FurnitureDef.MachineKoreanGrill); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpVentilation, Catalog.UpKimchiFriedRice, Catalog.UpTteokbokki, Catalog.UpKimchiPlate, Catalog.UpKoreanChicken, Catalog.UpBulgogi, Catalog.UpJapchae, Catalog.UpKoreanBbq, Catalog.UpBingsu, Catalog.UpBarleyTea }); }   // menu pack 4
            if (Indian && !NeedsMenu) { roles.Add(FurnitureDef.MachineTandoor); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpDal, Catalog.UpNaan, Catalog.UpSamosas, Catalog.UpBiryani, Catalog.UpPaneerTikka, Catalog.UpThali, Catalog.UpGulabJamun, Catalog.UpMangoLassi, Catalog.UpMasalaChai }); }   // menu pack 5
            if (Japanese) { roles.Add(FurnitureDef.MachineStockPot); roles.Add(FurnitureDef.MachineNoodle); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpMisoRamen, Catalog.UpKaraage, Catalog.UpMochi }); }   // step 4.7
            if (JapaneseHome) recipes.AddRange(new[] { Catalog.UpKatsuCurry, Catalog.UpOkonomiyaki, Catalog.UpTempura, Catalog.UpTakoyaki, Catalog.UpOnigiri, Catalog.UpTaiyaki });   // menu pack 11
            if (PubMenu) { roles.Add(FurnitureDef.MachineBar); roles.Add(FurnitureDef.MachineTaps); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpFishChips, Catalog.UpHouseBrew }); sim.State.ChaptersCompleted = Math.Max(sim.State.ChaptersCompleted, Balance.Pub.LicenceChapters); }   // step 4.8
            if (PubMenu) roles.Add(FurnitureDef.MachineOven);   // menu pack 14: the pie's oven, in both arms
            if (Menu == "pub2") recipes.AddRange(new[] { Catalog.UpBangersMash, Catalog.UpBeefPie, Catalog.UpLoadedWedges, Catalog.UpCocktail });
            if (Thai) { roles.Add(FurnitureDef.MachineWok); recipes.AddRange(new[] { Catalog.UpPadThai, Catalog.UpGreenCurry, Catalog.UpTomYum, Catalog.UpMassaman, Catalog.UpSatay, Catalog.UpSomTam, Catalog.UpMangoStickyRice, Catalog.UpThaiIcedTea }); }   // menu pack 6
            if (Vietnamese) { roles.Add(FurnitureDef.MachineStockPot); recipes.AddRange(new[] { Catalog.UpBanhMi, Catalog.UpSummerRolls, Catalog.UpBunCha, Catalog.UpBanhXeo, Catalog.UpChe, Catalog.UpVietCoffee }); }   // menu pack 7
            if (Mideast) { roles.Add(FurnitureDef.MachineRotisserie); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpFalafelWrap, Catalog.UpHummus, Catalog.UpManakish, Catalog.UpMixedGrill, Catalog.UpBaklava, Catalog.UpKnafeh, Catalog.UpMintTea }); }   // menu pack 8
            if (CafeMenu) { roles.Add(FurnitureDef.MachineOven); recipes.AddRange(new[] { Catalog.UpEspresso, Catalog.UpCocoaPot, Catalog.UpQuiche, Catalog.UpClubSandwich, Catalog.UpCheeseBagel, Catalog.UpCroissant, Catalog.UpCheesecake, Catalog.UpBrownie, Catalog.UpBananaBread, Catalog.UpMatchaLatte }); }   // menu pack 9
            if (Diner) recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpFriedChicken, Catalog.UpBbqRibs, Catalog.UpCheesesteak, Catalog.UpPancakes, Catalog.UpCornDog, Catalog.UpMacCheese, Catalog.UpRootBeerFloat });   // menu pack 10
            if (ChefMenu) { roles.Add(FurnitureDef.MachineRange); roles.Add(FurnitureDef.MachineWineFridge); recipes.AddRange(new[] { Catalog.UpFryer, Catalog.UpSteak, Catalog.UpSpecial, Catalog.UpBrulee }); }   // step 5.3
            if (Menu == "chef2" || Menu == "finedining2") recipes.AddRange(new[] { Catalog.UpDuckConfit, Catalog.UpWellington, Catalog.UpFondant });   // menu pack 14
            if (WalkIn && !sim.HasWalkIn) roles.Add(FurnitureDef.MachineWalkIn);
            // menu pack 12: the whole Italian menu with the pack needs every place but soda's (lemonade cannot be switched off, so it is not owned)
            if (NoStand) { sim.State.Owned.Remove(Catalog.UpLemonade); foreach (string id in new[] { Catalog.HotDog, Catalog.Burger, Catalog.Fries }) sim.SetOnMenu(id, false); }
            roles = roles.Where(r => sim.State.Furniture.MachineCount(r) == 0).ToList();
            recipes = recipes.Where(u => !sim.Owns(u) && !(Catalog.Upgrade(u).NeedsSupplierLevel > 0 && sim.SupplierLevel(Catalog.Upgrade(u).NeedsSupplier) < Catalog.Upgrade(u).NeedsSupplierLevel)).ToList();
            if (roles.Count == 0 && recipes.Count == 0) { SetSpice(sim); return 0; }
            double before = sim.Cash;
            double wallet = ChefMenu || NoStand ? 7000 : 5000;   // menu pack 12: without stand food the first nights need the cash, or the bot cannot pay its order
            if (sim.Cash < wallet) { double g = wallet - sim.Cash; Gift += g; sim.State.Wallet.Cash += g; before += g; }
            if ((PubMenu || ChefMenu) && !sim.Owns(Catalog.UpLicence) && !sim.BuyUpgrade(Catalog.UpLicence)) Console.WriteLine("could not buy the licence: " + sim.BuyBlockReason(Catalog.UpLicence));   // step 4.8: before the taps
            foreach (string r in roles)
            {
                int uid = r == FurnitureDef.MachineWalkIn ? sim.BuyWalkIn() : sim.BuyMachineCopy(r);
                if (uid == 0) Console.WriteLine("could not buy " + r + ": " + (r == FurnitureDef.MachineWalkIn ? "" : sim.CopyBlockReason(r)));
            }
            if (Chinese || Korean || Thai) foreach (string id in new[] { Catalog.Adobo, Catalog.Pancit, Catalog.Lumpia, Catalog.GarlicRice }) sim.SetOnMenu(id, false);   // menu pack 3: the wok burner's Filipino starters go off before the recipes fill the menu
            if (CafeMenu || PubMenu) foreach (string id in new[] { Catalog.Margherita, Catalog.PepperoniPizza, Catalog.GarlicBread }) sim.SetOnMenu(id, false);   // menu pack 9: the oven's Italian starters go off: the Café number is Café food
            if (Japanese) sim.SetOnMenu(Catalog.Pho, false);   // menu pack 7: the stock pot holds phở too; the Japanese number is Japanese food only
            if (JapaneseHome || (Menu == "japanese" && Environment.GetEnvironmentVariable("STANDOFF") == "1")) foreach (string id in new[] { Catalog.Lemonade, Catalog.Fries }) sim.SetOnMenu(id, false);   // menu pack 11: the 16 places have to hold the whole Japanese menu (udon too)
            if (Menu == "japanese") sim.SetOnMenu(Catalog.Udon, false);   // menu pack 11: plain Japanese is the menu from before the pack
            if (Filipino && NoStand) foreach (string id in new[] { Catalog.Margherita, Catalog.PepperoniPizza, Catalog.GarlicBread }) sim.SetOnMenu(id, false);   // menu pack 13: the oven's Italian starters go off
            foreach (string u in recipes) if (!sim.BuyUpgrade(u)) Console.WriteLine("could not buy " + u);
            SetSpice(sim);
            if (Environment.GetEnvironmentVariable("MENUDEBUG") == "1") Console.WriteLine("menu " + sim.MenuCount + "/" + sim.MenuSlots + ": " + string.Join(" ", Catalog.Items.Where(m => sim.Sellable(m.Id)).Select(m => m.Id)) + " | off: " + string.Join(" ", sim.State.MenuMix.Off));
            double spent = before - sim.Cash;
            return ChefMenu ? spent + Decorate(sim) : spent;
        }

        /// <summary>Step 5.3: decor until the room is cozy enough (for Fine dining: up to the doubled cap).</summary>
        private static double Decorate(Simulation sim)
        {
            double cap = FineMenu ? Balance.Chef.FineCozyCap * Balance.Build.RatingMax : Balance.Chef.CozyShare * Balance.Build.RatingMax;
            double before = sim.Cash;
            foreach (string id in new[] { "floor_lamp", "plant_pot" })
                for (double z = 1.0; z > -6.5; z -= 0.5)
                    for (double x = 11.5; x > -1; x -= 0.5)
                    {
                        if (sim.State.Furniture.CozyPointsFor(null) * Balance.Build.RatingPerPoint >= cap - 1e-9) return before - sim.Cash;
                        if (sim.Cash < 1000) { Gift += 1000; sim.State.Wallet.Cash += 1000; before += 1000; }
                        sim.Place(id, x, z, 0);
                    }
            return before - sim.Cash;
        }

        /// <summary>Step 5.3 finedining: a short menu at Fine dining prices, and a head cook with Cook 5.</summary>
        private static double FineDay(Simulation sim)
        {
            if (!FineMenu || !sim.AtRestaurant) return 0;
            int kept = 0;
            foreach (MenuItemDef m in Catalog.Items)
            {
                if (!sim.OwnsItem(m.Id) || m.IsDrink) continue;
                if (m.Cuisine != Catalog.Chef) { if (kept < KeepFoods) kept++; else sim.SetOnMenu(m.Id, false); continue; }
                sim.SetOnMenu(m.Id, true);
                double want = Pricing.Fair(m.Id) * (sim.FineDining ? 1.5 : 1.15);
                for (int i = 0; i < 40 && sim.State.Prices.Get(m.Id) < want - 0.01; i++) sim.StepPrice(m.Id, 1);
                for (int i = 0; i < 40 && sim.State.Prices.Get(m.Id) > want + 0.99; i++) sim.StepPrice(m.Id, -1);
            }
            if (sim.State.Staff.People.Any(e => e.Title == Balance.Growth.TitleHead && e.Cook >= Balance.Chef.HeadCookSkill)) return 0;
            double before = sim.Cash;
            foreach (Employee e in sim.State.Staff.People.Where(x => !x.IsRelative && !x.IsTemp).OrderByDescending(x => x.Cook).ThenBy(x => x.Id).ToList())
            {
                if (e.Cook >= Balance.Chef.HeadCookSkill)
                {
                    if (e.Title != "") sim.RemoveTitle(e.Id);
                    if (sim.Promote(e.Id, Balance.Growth.TitleHead)) return 0;
                    continue;
                }
                if (sim.Cash < Balance.Hr.TrainingCost) { Gift += Balance.Hr.TrainingCost; sim.State.Wallet.Cash += Balance.Hr.TrainingCost; before += Balance.Hr.TrainingCost; }
                if (e.TrainSkill != "" || sim.BookTraining(e.Id, Skills.Ids[0])) break;
            }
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
                bool diner = Diner && m.Cuisine == Catalog.American && m.RestaurantOnly && m.Id != Catalog.WagyuBurger && m.Id != Catalog.CraftSoda;   // menu pack 10
                if (!sim.OwnsItem(m.Id) || (Array.IndexOf(Catalog.DishCuisines, m.Cuisine) < 0 && !diner)) continue;
                if (!CafeMenu && m.Cuisine == Catalog.Cafe && !m.RestaurantOnly) continue;   // menu pack 9: coffee and cocoa are restocked for the Café menu only
                if (Menu == "japanese" && m.Id == Catalog.Udon) continue;   // menu pack 11: no udon noodles for plain Japanese
                if (m.Id == OwnDrop) continue;   // step 6.14: the replaced main is off, nothing is bought for it
                int n; r.SoldByItem.TryGetValue(m.Id, out n);
                double t; SoldTotal.TryGetValue(m.Id, out t); SoldTotal[m.Id] = t + n;
                string[] parts = m.Uses ?? new[] { m.Id };
                foreach (string ing in parts) { if (ing == Catalog.HotDog) continue;   // menu pack 10: in the hot dog order (Restock)
                    int u; use.TryGetValue(ing, out u); use[ing] = u + n; }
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
                int n = (int)Math.Ceiling(usage * 1.4) - sim.State.Stock.Qty(kv.Key) - open - (kv.Key == Catalog.PorkBones ? brothHave : 0) - (IngredientProduct.ContainsKey(kv.Key) ? sim.PacksOrdered(IngredientProduct[kv.Key]) * Catalog.Product(IngredientProduct[kv.Key]).Portions : 0) - ((FineMenu || Bistro) && BestProduct(sim, kv.Key) != null && BestProduct(sim, kv.Key).Id != IngredientProduct[kv.Key] ? sim.PacksOrdered(BestProduct(sim, kv.Key).Id) * BestProduct(sim, kv.Key).Portions : 0);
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
                if (FineMenu || Bistro) p = BestProduct(sim, kv.Key) ?? p;   // step 5.3: Fine dining buys the best
                double n = Simulation.UsesCooler(kv.Key) ? kv.Value * scale : kv.Value;
                int packs = (int)Math.Ceiling(n / p.Portions - 0.25);
                if (packs > 0 && sim.OrderTotal() + p.PackPrice <= sim.Cash) sim.AddPacks(p.Id, packs);
                while (sim.OrderTotal() > sim.Cash && sim.PacksOrdered(p.Id) > 0) sim.AddPacks(p.Id, -1);
            }
        }

        private static int ChefArmDays, FineDays, BistroDays;
        private static readonly List<double> FineFirst = new List<double>();
        private static readonly Dictionary<string, int> Missed = new Dictionary<string, int>();

        private static void CountLabel(Simulation sim)
        {
            if (!ChefMenu || !sim.AtRestaurant) return;
            ChefArmDays++;
            if (sim.SoldQuality > 0) { QualitySeen += sim.SoldQuality; QualityDays++; }
            if (sim.State.MenuMix.Label == MenuMixState.FineDining) FineDays++;
            if (sim.State.MenuMix.Label == MenuMixState.Bistro) BistroDays++;
            foreach (LabelRule r in sim.LabelRules(FineMenu ? MenuMixState.FineDining : MenuMixState.Bistro))
            {
                if (r.Met) continue;
                int n; Missed.TryGetValue(r.Text, out n); Missed[r.Text] = n + 1;
            }
        }

        private static ProductDef BestProduct(Simulation sim, string item)
        {
            return Catalog.Products.Where(p => p.ItemId == item && sim.SupplierUnlocked(p.SupplierId)).OrderByDescending(p => p.Quality).ThenBy(p => p.PackPrice / p.Portions).FirstOrDefault();
        }

        private static double QualitySeen;
        private static int QualityDays;

        private static void PrintCuisine()
        {
            if (Menu == "american") return;
            double all = SoldTotal.Values.Sum();
            Console.WriteLine("Menu " + Menu + (WalkIn ? " + walk-in" : "") + ": new dishes sold (all arms) " + string.Join(", ", SoldTotal.Where(k => k.Value > 0).OrderByDescending(k => k.Value).Select(k => k.Key + " " + (100 * k.Value / Math.Max(1, all)).ToString("0") + "%"))
                + "; cooler cut the ingredient order on " + CuisineCooler + " of " + CuisineNights + " nights");
            if (Environment.GetEnvironmentVariable("SOLDCOUNTS") == "1") Console.WriteLine("Sold counts: " + string.Join(", ", SoldTotal.Where(k => k.Value > 0).OrderByDescending(k => k.Value).Select(k => k.Key + " " + k.Value)));
            if (!ChefMenu) return;
            Console.WriteLine("Label days (of " + ChefArmDays + " arm days at the restaurant): Fine dining " + FineDays + ", Bistro " + BistroDays + "; first arm day with Fine dining " + (FineFirst.Count == 0 ? "never" : FineFirst.Average().ToString("0.0") + " (" + FineFirst.Count + " arms)") + "; food quality " + (QualitySeen / Math.Max(1, QualityDays)).ToString("0.00"));
            foreach (KeyValuePair<string, int> kv in Missed.OrderByDescending(k => k.Value)) Console.WriteLine("  " + (FineMenu ? "Fine dining" : "Bistro") + " rule missed on " + kv.Value + " days: " + kv.Key);
        }
    }
}
