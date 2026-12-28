using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 11.2 (dish mastery). See docs/specs/11.2-dish-mastery.md, section 6.</summary>
    internal static partial class Program
    {
        /// <summary>Every group plays without mastery (Main); these switch it on and back off.</summary>
        private static void CheckMastery()
        {
            bool was = ModeRules.ChecksWithoutMastery;
            ModeRules.ChecksWithoutMastery = false;
            try
            {
                CheckMasteryLevels();
                CheckMasteryCooking();
                CheckMasterySignature();
                CheckMasteryOwnDish();
                CheckMasterySaves();
                CheckMasteryModes();
            }
            finally { ModeRules.ChecksWithoutMastery = was; }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Sell this many of a food "today" and run the midnight count.</summary>
        private static List<string> MaNight(Simulation s, string id, int n, bool clear = true)
        {
            if (clear) { s.Stats.MasteryLines.Clear(); s.Stats.SoldByItem.Clear(); }
            for (int i = 0; i < n; i++) s.Stats.CountItem(id);
            OwCall(s, "MasteryMidnight");
            return s.Stats.MasteryLines;
        }

        private static void MaSet(Simulation s, string id, int n) { s.State.Mastery.Sold[id] = n; }

        private static double MaCook(Simulation s, Order o) { return (double)OwCall(s.Service, o); }

        private static double OwCall(ServiceLine line, Order o)
        {
            return (double)typeof(ServiceLine).GetMethod("CookSeconds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(line, new object[] { o, ((Simulation)typeof(ServiceLine).GetField("_sim", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(line)).CurrentCrew(), null });
        }

        private static SaveState MaSave(Simulation s)
        {
            SaveState save = new SaveState();
            s.State.Save(save);
            return JsonConvert.DeserializeObject<SaveState>(JsonConvert.SerializeObject(save));
        }

        // ------------------------------------------------------------------ levels

        private static void CheckMasteryLevels()
        {
            Simulation s = Simulation.NewGame(11201);
            Check("11.2: on in a normal game, everything New", s.MasteryOn && s.MasteryLevel(Catalog.HotDog) == 0 && MaSave(s).Mastery == null, "");
            int[] marks = { 40, 150, 400, 1000 };
            bool all = true;
            for (int i = 0; i < marks.Length; i++)
                all &= MasteryState.LevelFor(marks[i] - 1) == i && MasteryState.LevelFor(marks[i]) == i + 1;
            Check("11.2: levels at 40, 150, 400 and 1,000 sold", all, "");

            MaSet(s, Catalog.HotDog, 39);
            s.Stats.CountItem(Catalog.HotDog);
            Check("11.2: a level never changes during the day", s.MasteryLevel(Catalog.HotDog) == 0 && s.MasterySold(Catalog.HotDog) == 39, "");
            s.Stats.SoldByItem.Clear();
            List<string> lines = MaNight(s, Catalog.HotDog, 1);
            Check("11.2: ...it does at midnight, with a line", s.MasteryLevel(Catalog.HotDog) == 1 && lines.Count == 1 && lines[0] == "Hot dog: Practised. 2% faster.", string.Join("|", lines));
            MaSet(s, Catalog.Tacos, 399);
            lines = MaNight(s, Catalog.Tacos, 1);
            Check("11.2: the line says what you get", lines.Count == 1 && lines[0] == "Tacos: Expert. 5% faster, tastes better.", string.Join("|", lines));
            MaSet(s, Catalog.Fries, 39);
            lines = MaNight(s, Catalog.Fries, 111);
            Check("11.2: two levels in one day, a line for each", s.MasteryLevel(Catalog.Fries) == 2 && lines.Count == 2 && lines[1] == "Fries: Skilled. 3% faster, tastes better.", string.Join("|", lines));
            lines = MaNight(s, Catalog.Burger, 400);
            Check("11.2: three lines are still shown", lines.Count == 3, string.Join("|", lines));
            lines = MaNight(s, Catalog.Margherita, 1000);
            Check("11.2: more than three: one line with the number", lines.Count == 1 && lines[0] == "4 new mastery levels today. See Food, My menu.", string.Join("|", lines));
            Check("11.2: text for the dish card", s.MasteryProgressText(Catalog.Fries) == "150 of 400 to Expert" && s.MasteryProgressText(Catalog.Margherita) == "1,000 sold", s.MasteryProgressText(Catalog.Fries));

            MaNight(s, Catalog.Soda, 50);
            Check("11.2: drinks are not counted", s.MasterySold(Catalog.Soda) == 0, "");
            MaNight(s, Catalog.SpecialDog, 5);
            MaNight(s, Catalog.SpecialFries, 5);
            Check("11.2: chili dog counts as hot dog, loaded fries as fries", s.MasterySold(Catalog.HotDog) == 45 && s.MasterySold(Catalog.Fries) == 155 && s.MasterySold(Catalog.SpecialDog) == 0, "");

            Check("11.2: achievements: first Expert and first Mastered", ProgressCatalog.Achievement("expert1").Check(s) && ProgressCatalog.Achievement("master1").Check(s) && !ProgressCatalog.Achievement("master5").Check(s), "");
            foreach (string id in new[] { Catalog.HotDog, Catalog.Fries, Catalog.Burger, Catalog.Tacos }) MaSet(s, id, 1000);
            Check("11.2: ...and five Mastered", ProgressCatalog.Achievement("master5").Check(s), "");

            Simulation day = Simulation.NewGame(11202);
            MaSet(day, Catalog.HotDog, 999);
            SiStock(day);
            SiRun(day);
            int sold = day.LastReport.SoldByItem.ContainsKey(Catalog.HotDog) ? day.LastReport.SoldByItem[Catalog.HotDog] : 0;
            Check("11.2: a real day adds its sales the next morning", sold > 0 && day.MasterySold(Catalog.HotDog) == 999 + sold && day.LastReport.MasteryLines.Contains("Hot dog: Mastered. 6% faster, tastes better."), sold + " " + day.MasterySold(Catalog.HotDog));
            Check("11.2: the first Mastered food makes a clipping", day.State.Scrapbook.Clips.Count(c => c.Headline == "First Mastered dish: Hot dog") == 1, "");
            CNextDay(day);
            MaSet(day, Catalog.Fries, 999);
            MaNight(day, Catalog.Fries, 1);
            Check("11.2: ...only the first", day.Stats.FirstMastered == null, day.Stats.FirstMastered ?? "");
        }

        // ------------------------------------------------------------------ cooking time and quality

        private static void CheckMasteryCooking()
        {
            Simulation s = Simulation.NewGame(11203);
            Crew crew = s.CurrentCrew();
            Order dog = new Order { Dog = true }, warm = new Order { Dog = true, DogPre = true };
            double plain = MaCook(s, dog), plainWarm = MaCook(s, warm);
            Check("11.2: New changes nothing", Near(plain, ServiceLine.PhaseSeconds(ServicePhase.Cook, dog, crew), 1e-9), F(plain));
            MaSet(s, Catalog.HotDog, 1000);
            Check("11.2: a Mastered hot dog cooks 6% faster", Near(MaCook(s, dog), plain * 0.94, 1e-9), F(MaCook(s, dog)) + " " + F(plain));
            Check("11.2: food from the warmer stays as it is", Near(MaCook(s, warm), plainWarm, 1e-9), "");
            MaSet(s, Catalog.Burger, 150);
            Order both = new Order { Dog = true, Burger = true };
            double want = plain * 0.94 + (ServiceLine.BurgerSeconds(crew.Lead.Cook) * crew.Lead.CookMult) * 0.97;
            Check("11.2: each food gets its own share", Near(MaCook(s, both), want, 1e-9), F(MaCook(s, both)) + " " + F(want));
            s.State.Owner.Skills.Add(OwnerCatalog.Chef1);
            Check("11.2: with Sharp knives on top, never under the minimum", MaCook(s, dog) >= Balance.Service.MinCookSeconds - 1e-9, "");

            Func<string, double> cut = (Func<string, double>)typeof(Simulation).GetProperty("MasteryCookTime", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(s);
            MaSet(s, Catalog.Tacos, 1000);
            Order tacos = new Order { Dish = Catalog.Tacos, DishCount = 3 };
            Check("11.2: restaurant dishes too", Near(ServiceLine.PhaseSeconds(ServicePhase.Cook, tacos, crew, null, cut), ServiceLine.PhaseSeconds(ServicePhase.Cook, tacos, crew) * 0.94, 1e-9), "");
            Check("11.2: never under the minimum", ServiceLine.PhaseSeconds(ServicePhase.Cook, warm, crew, null, cut) >= Balance.Service.MinCookSeconds - 1e-9, "");

            MenuItemDef[] far = Catalog.Items.Where(x => x.City != null && !x.IsDrink).ToArray();
            bool gain = far.Length > 0;
            foreach (MenuItemDef x in far)
            {
                MaSet(s, x.Id, 1000);
                double was = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = x.Id }, crew), now = ServiceLine.PhaseSeconds(ServicePhase.Cook, new Order { Dish = x.Id }, crew, null, cut);
                gain &= s.MasteryLevel(x.Id) == MasteryState.MaxLevel && (Near(now, was, 1e-9) ? Near(was, Balance.Service.MinCookSeconds, 1e-9) : now < was);
            }
            Check("11.2: the foods of the other cities gain mastery too", gain, far.Length + " foods");
            Func<Simulation, string, double, double> q = (g, id, v) => (double)typeof(Simulation).GetMethod("MasteryQuality", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(g, new object[] { id, v });
            Check("11.2: quality +0.1 Skilled, +0.2 Mastered, none below", Near(q(s, Catalog.Burger, 3.0), 3.1, 1e-9) && Near(q(s, Catalog.HotDog, 3.0), 3.2, 1e-9) && Near(q(s, Catalog.Fries, 3.0), 3.0, 1e-9), "");
            Check("11.2: never above 5", Near(q(s, Catalog.HotDog, 4.95), 5.0, 1e-9), "");

            // the same guests, the same dice: only the plate is better
            Simulation a = Simulation.NewGame(11204), b = Simulation.NewGame(11204);
            MaSet(b, Catalog.HotDog, 1000);
            Guest ga = MaOrder(a), gb = MaOrder(b);
            Check("11.2: a Mastered hot dog tastes better on the plate", ga != null && ga.Order.Dog && gb.Order.Dog && Near(gb.Quality - ga.Quality, 0.2 / ga.Order.FoodCount, 1e-9) && a.State.Rng.State == b.State.Rng.State,
                ga == null ? "no order" : F(ga.Quality) + " " + F(gb.Quality));
        }

        /// <summary>The first guest who orders a hot dog.</summary>
        private static Guest MaOrder(Simulation s)
        {
            SiStock(s);
            for (int i = 0; i < 200000 && s.Phase == DayPhase.Open; i++)
            {
                if (s.PendingMoment != null) s.ChooseMoment(0);
                s.Tick(0.1);
                Guest g = s.Guests.FirstOrDefault(x => x.Order != null && x.Order.Dog);
                if (g != null) return g;
            }
            return null;
        }

        // ------------------------------------------------------------------ the signature dish

        private static void CheckMasterySignature()
        {
            Simulation s = Simulation.NewGame(11205);
            OwUntil(s, () => false);
            Check("11.2: without skill or mastery, as before", s.SignatureBlockReason(Catalog.HotDog) == Simulation.SignatureNeedsSkillText && s.SignatureChoices().Count == 0, "");
            MaSet(s, Catalog.HotDog, 1000);
            Check("11.2: a Mastered food can be picked without the skill", s.SignatureChoices().SequenceEqual(new[] { Catalog.HotDog }) && s.SetSignature(Catalog.HotDog) && s.IsSignature(Catalog.HotDog), s.SignatureBlockReason(Catalog.HotDog) ?? "");
            MethodCheckWeights(s, "11.2: Mastered only: picked 1.25x, no quality bonus", 1.25, 1.25, 0.0);
            s.State.Owner.Skills.Add(OwnerCatalog.Chef5);
            MethodCheckWeights(s, "11.2: both: the skill's numbers, 1.25x not added", 1.5, 1.0, 0.5);
            MaSet(s, Catalog.HotDog, 0);
            MethodCheckWeights(s, "11.2: the skill alone: as before", 1.5, 1.0, 0.5);

            // starting again
            s.State.Wallet.Cash = 2000;
            MaSet(s, Catalog.HotDog, 1000);
            Check("11.2: a reset keeps a Mastered signature", s.ResetSkills() && s.State.Owner.Signature == Catalog.HotDog && s.IsSignature(Catalog.HotDog), s.ResetSkillsBlockReason() ?? "");
            s.State.Owner.Skills.Add(OwnerCatalog.Chef5);
            s.State.Owner.LastResetDay = 0;
            MaSet(s, Catalog.HotDog, 999);
            Check("11.2: a reset drops another one", s.ResetSkills() && s.State.Owner.Signature == "", s.State.Owner.Signature);

            // saved and loaded
            MaSet(s, Catalog.HotDog, 1000);
            s.State.Owner.Signature = Catalog.HotDog;
            Check("11.2: a Mastered signature is kept in the save without the skill", Simulation.FromSave(MaSave(s)).State.Owner.Signature == Catalog.HotDog, "");
            MaSet(s, Catalog.HotDog, 999);
            Check("11.2: ...one that is not Mastered is dropped, as before", Simulation.FromSave(MaSave(s)).State.Owner.Signature == "", "");
        }

        private static void MethodCheckWeights(Simulation s, string name, double weight, double classic, double quality)
        {
            const System.Reflection.BindingFlags F1 = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            double w = (double)typeof(Simulation).GetMethod("SignatureWeight", F1).Invoke(s, new object[] { Catalog.HotDog });
            double c = (double)typeof(Simulation).GetMethod("ClassicPick", F1).Invoke(s, new object[] { Catalog.HotDog });
            double q = (double)OwCall(s, "OwnerQuality", new Order { Dog = true }, 3.0) - 3.0;
            Check(name, Near(w, weight, 1e-9) && Near(c, classic, 1e-9) && Near(q, quality, 1e-9), w + " " + c + " " + q);
        }

        // ------------------------------------------------------------------ own dishes

        private static void CheckMasteryOwnDish()
        {
            Simulation s = OdResto(11206);
            s.State.ChaptersCompleted = 3;
            OdMake(s, OdBowl(), "Golden Bowl");
            MaNight(s, "own_1", 200);
            Check("11.2: own dishes are counted", s.MasteryLevel("own_1") == 2 && s.Stats.MasteryLines[0].StartsWith("Golden Bowl: Practised."), s.MasterySold("own_1").ToString());
            s.State.Wallet.Cash = 2000;
            OwnDishDraft other = OdR(Catalog.Mexican, Catalog.Tortillas, Catalog.Chicken, "grilled");
            s.TestCook(other);
            Check("11.2: a new recipe keeps the level", s.ChangeOwnDish("own_1", other) && s.MasteryLevel("own_1") == 2, s.ChangeOwnDishBlockReason("own_1", other) ?? "");
            s.RemoveOwnDish("own_1");
            OdMake(s, OdBowl(), "Second Try");
            Check("11.2: a removed dish takes its count with it", s.MasterySold("own_1") == 0 && !s.State.Mastery.Sold.ContainsKey("own_1"), s.MasterySold("own_1").ToString());
        }

        // ------------------------------------------------------------------ saves

        private static void CheckMasterySaves()
        {
            Simulation s = OdResto(11207);
            s.State.ChaptersCompleted = 3;
            OwnDish d = OdMake(s, OdBowl(), "Golden Bowl");
            d.Sold = 160;
            TrendDay day = new TrendDay { Day = 1, Place = s.State.City.Here };
            day.Dishes[Catalog.HotDog] = new TrendDish { Sold = 30 };
            day.Dishes[Catalog.SpecialDog] = new TrendDish { Sold = 15 };
            day.Dishes[Catalog.Soda] = new TrendDish { Sold = 90 };
            day.Dishes["own_1"] = new TrendDish { Sold = 7 };
            s.State.Trends.Days.Clear();
            s.State.Mastery.Sold.Clear();
            s.State.Trends.Add(day);
            SaveState old = MaSave(s);
            Check("11.2: nothing sold, no block in the save", old.Mastery == null, "");
            Simulation u = Simulation.FromSave(old);
            Check("11.2: an old save starts from own dish sales and the Trends days", u.MasterySold("own_1") == 160 && u.MasterySold(Catalog.HotDog) == 45 && u.MasterySold(Catalog.Soda) == 0, u.MasterySold("own_1") + " " + u.MasterySold(Catalog.HotDog));
            MaNight(u, Catalog.HotDog, 1);
            Simulation v = Simulation.FromSave(MaSave(u));
            Check("11.2: ...once: a new save is not seeded again", v.MasterySold(Catalog.HotDog) == 46 && v.MasterySold("own_1") == 160, v.MasterySold(Catalog.HotDog).ToString());

            SaveState broken = MaSave(u);
            broken.Mastery = JObject.Parse("{\"hotdog\":-5,\"fries\":1e30,\"burger\":\"many\",\"tacos\":12.9,\"soda\":null,\"space_cake\":50,\"nachos\":99999999999999999999}");
            v = Simulation.FromSave(broken);
            Check("11.2: silly numbers are dropped or capped", v.MasterySold(Catalog.HotDog) == 0 && v.MasterySold(Catalog.Fries) == MasteryState.MaxCount && v.MasterySold(Catalog.Burger) == 0 && v.MasterySold(Catalog.Tacos) == 12
                && v.MasterySold(Catalog.Nachos) == MasteryState.MaxCount, v.MasterySold(Catalog.Fries) + " " + v.MasterySold(Catalog.Tacos));
            Check("11.2: an unknown id is kept but not counted as a food", v.MasterySold("space_cake") == 50 && MaSave(v).Mastery["space_cake"] != null && v.MasteryFoodsAtLeast(1) == 2, v.MasteryFoodsAtLeast(1).ToString());
            broken.Mastery = new JArray(1, 2);
            Check("11.2: a broken block does not stop the load", Simulation.FromSave(broken).MasterySold(Catalog.HotDog) == 45, "");
        }

        // ------------------------------------------------------------------ modes

        private static void CheckMasteryModes()
        {
            Simulation c = Simulation.NewGame(11208, Modes.Challenge, new ModeRules());
            MaSet(c, Catalog.HotDog, 1000);
            MaNight(c, Catalog.HotDog, 50);
            Check("11.2: off in challenges", !c.MasteryOn && c.MasteryLevel(Catalog.HotDog) == 0 && c.MasterySold(Catalog.HotDog) == 1000 && c.Stats.MasteryLines.Count == 0, "");
            Simulation b = Simulation.NewGame(11209, Modes.Sandbox, new ModeRules { Mastery = false });
            MaNight(b, Catalog.HotDog, 50);
            Check("11.2: switched off in Sandbox: no levels, sales still counted", !b.MasteryOn && b.MasteryLevel(Catalog.HotDog) == 0 && b.Stats.MasteryLines.Count == 0 && b.MasterySold(Catalog.HotDog) == 50, "");
            Check("11.2: ...and it says so", b.Mode.Rules.Differences().Contains("No dish mastery") && !Simulation.FromSave(MaSave(b)).MasteryOn, "");
            Simulation on = Simulation.NewGame(11210, Modes.Sandbox, new ModeRules());
            Check("11.2: on in Sandbox unless switched off", on.MasteryOn, "");
        }
    }
}
