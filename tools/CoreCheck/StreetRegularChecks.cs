using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    internal static partial class Program
    {
        /// <summary>Step 4.5b: take the street regulars out of a game, for checks recorded before they existed.</summary>
        private static void CornerRegularsOnly(Simulation s) { s.State.Regulars.All.RemoveAll(r => r.Def.Street != null); }

        private static void CheckStreetRegulars()
        {
            CheckStreetRegularData();
            CheckStreetRegularPlans();
            CheckStreetRegularUsual();
            CheckStreetRegularVisits();
            CheckStreetRegularStories();
            CheckStreetRegularAchievements();
            CheckStreetRegularSaves();
        }

        private static readonly string[] SrStreets = { "office", "lowrent", "nightlife", "park", "station", "theatre" };

        private static void CheckStreetRegularData()
        {
            RegularDef[] all = RegularCatalog.All;
            Check("4.5b: 35 regulars with unique ids, the corner five first in their old order",
                all.Length == 35 && all.Select(d => d.Id).Distinct().Count() == 35 && string.Join(",", all.Take(5).Select(d => d.Id).ToArray()) == "okafor,dev,pip,sal,nina"
                && all.Take(5).All(d => d.Street == null) && all.Skip(5).All(d => d.Street != null), "");
            Check("4.5b: each rented street has exactly 5", SrStreets.All(p => Catalog.Place(p) != null && all.Count(d => d.Street == p) == 5), "");
            bool items = all.Skip(5).All(d => d.Dishes.Length > 0 && d.Drinks.Length > 0
                && d.Dishes.All(i => Catalog.Item(i) != null && !Catalog.Item(i).IsDrink) && d.Drinks.All(i => Catalog.Item(i) != null && Catalog.Item(i).IsDrink));
            Check("4.5b: every dish and drink id is an item of the right sort", items, "");
            Check("4.5b: 3 hello lines, 3 story lines and a wish each; only Jade and the Novaks are weekends only",
                all.Skip(5).All(d => d.Hello.Length == 3 && d.Story.Length == 3 && !string.IsNullOrEmpty(d.Wish) && (d.FavSeat == RegularDef.ToGo || d.FavSeat == RegularDef.AnySeat))
                && string.Join(",", all.Where(d => d.WeekendsOnly).Select(d => d.Id).ToArray()) == "jade,novak", "");
            Check("4.5b: their looks differ", all.Skip(5).Select(d => d.Look).Distinct().Count() == 30 && all.All(d => d.Look >= 0 && d.Look <= 1), "");
        }

        private static void CheckStreetRegularPlans()
        {
            bool elsewhere = true, weekdays = true;
            Dictionary<string, int> came = new Dictionary<string, int>();
            string[] streets = { null, "corner", "office", "lowrent", "nightlife", "park" };
            foreach (string street in streets)
                for (int day = 1; day <= 140; day++)
                {
                    RegularBook b = RegularBook.NewGame();
                    b.PlanDay(4711u, day, 1.0, street);
                    foreach (Regular r in b.All)
                    {
                        if (!r.Plan || r.Def.Street == null) continue;
                        if (r.Def.Street != street) elsewhere = false;
                        if (r.Def.WeekendsOnly && (day - 1) % 7 < 5) weekdays = false;
                        came[r.Def.Id] = 1;
                    }
                }
            Check("4.5b: a street regular never plans to come at another street or the corner", elsewhere, "");
            Check("4.5b: weekends-only never on days 1-5, and everybody does come in their own street", weekdays && came.Count == 20, came.Count + " came");

            bool same = true;
            for (int day = 1; day <= 30; day++)
            {
                RegularBook a = RegularBook.NewGame(), b = RegularBook.NewGame();
                a.PlanDay(99u, day);
                b.PlanDay(99u, day, 1.0, "park");
                for (int i = 0; i < 5; i++) if (a.All[i].Plan != b.All[i].Plan || a.All[i].ArriveAt != b.All[i].ArriveAt) same = false;
            }
            Check("4.5b: the corner five plan the same whatever the street", same, "");

            Simulation s = KResto(9601);
            Check("4.5b: a real restaurant morning plans only this street's people (and the five)",
                s.State.Regulars.All.All(r => !r.Plan || r.Def.Street == null || r.Def.Street == "office"), "");

            RegularBook f = RegularBook.NewGame();
            foreach (Regular r in f.All) if (r.Def.Street == "park" || r.Def.Id == "dev") r.Hearts = 5;
            Check("4.5b: friends draw passersby only on their own street; the goal still counts the corner five",
                f.Friends == 6 && f.FriendsAt("corner") == 1 && f.FriendsAt("park") == 6 && f.FriendsAt("office") == 1 && f.FriendsAt(null) == 1, "");
        }

        /// <summary>A restaurant morning in this street with full shelves and nobody planned.</summary>
        private static Simulation SrSim(uint seed, string place)
        {
            Simulation s = KResto(seed, place);
            CQuietSky(s);
            Restock(s);
            s.State.Wallet.Cash = 9000;
            s.BuyUpgrade("burger");
            foreach (Regular r in s.State.Regulars.All) r.Plan = false;
            return s;
        }

        private static void SrStock(Simulation s, string itemId, int n)
        {
            MenuItemDef d = Catalog.Item(itemId);
            string[] uses = d.Uses ?? new[] { itemId };
            for (int i = 0; i < uses.Length; i++) s.State.Stock.Receive(uses[i], n, 4.0, n);
        }

        private static void CheckStreetRegularUsual()
        {
            Simulation s = SrSim(9602, "office");
            RegularDef priya = RegularCatalog.ById("priya");   // chow mein, burger, burrito; iced coffee, soda
            SrStock(s, Catalog.Burger, 5);
            SrStock(s, Catalog.Soda, 5);
            Order o = s.StreetUsual(priya);
            Check("4.5b: the usual is the first dish on their list you can sell (no chow mein yet: the burger) with the first drink that fits",
                !s.Sellable(Catalog.ChowMein) && o != null && o.Burger && !o.Dog && o.Dish == null && o.Drink == Catalog.Soda && s.UsualText(priya) == "Cheeseburger + soda", s.UsualText(priya));
            s.State.MenuMix.Off.Add(Catalog.Burger);
            RegularDef tom = RegularCatalog.ById("tom");       // burrito, burger, pepperoni pizza
            Check("4.5b: a dish switched off the menu is skipped, and with nothing left on the list there is no usual",
                s.StreetUsual(priya) == null && s.StreetUsual(tom) == null && s.UsualText(priya) == "Nothing on their list today", s.UsualText(priya));
            s.State.MenuMix.Off.Remove(Catalog.Burger);

            // at the window: the fitting usual
            Guest g = s.Ai.Spawn(s.State.Regulars.Get("priya"));
            bool rolled = s.Service.RollOrder(g, Employee.NewRelative(), Employee.NewRelative());
            Check("4.5b: they order exactly that, cooked to order is not 'ready'", rolled && !g.OffList && g.Order.Burger && g.Order.FoodCount == 1 && g.Order.Drink == Catalog.Soda && !g.UsualReady, g.Order.Text);

            Tray t = s.State.Warmer.Get(Catalog.Burger);
            t.Items.Add(new WarmerItem { Quality = 4, Cost = 1 });
            int before = s.State.Regulars.UsualReadyTotal;
            Guest g2 = s.Ai.Spawn(s.State.Regulars.Get("priya"));
            s.Service.RollOrder(g2, Employee.NewRelative(), Employee.NewRelative());
            Check("4.5b: out of the warmer it counts as usual ready", g2.UsualReady && s.State.Regulars.UsualReadyTotal == before + 1, "");

            // nothing fits: a stranger's order, never 'ready'
            s.State.MenuMix.Off.Add(Catalog.Burger);
            t.Items.Clear();
            s.State.Warmer.Get(Catalog.HotDog).Items.Add(new WarmerItem { Quality = 4, Cost = 1 });
            SrStock(s, Catalog.HotDog, 10);
            Guest g3 = s.Ai.Spawn(s.State.Regulars.Get("tom"));
            bool ok = s.Service.RollOrder(g3, Employee.NewRelative(), Employee.NewRelative());
            Check("4.5b: nothing on their list: they order like a stranger and nothing is 'ready'",
                ok && g3.OffList && g3.Order.FoodCount > 0 && !g3.Order.Burger && !g3.UsualReady && s.State.Regulars.UsualReadyTotal == before + 1, ok ? g3.Order.Text : "left");

            // a side as the usual, and the hot dog for the gate guard
            Simulation p = SrSim(9603, "office");
            SrStock(p, Catalog.HotDog, 5);
            SrStock(p, Catalog.Coffee, 5);
            Order gus = p.StreetUsual(RegularCatalog.ById("gus"));
            Check("4.5b: Gus gets his hot dog", gus != null && gus.Dog && gus.FoodCount == 1, gus == null ? "none" : gus.Text);
        }

        private static void CheckStreetRegularVisits()
        {
            Simulation s = SrSim(9604, "office");
            SrStock(s, Catalog.HotDog, 40);
            SrStock(s, Catalog.Burger, 40);
            Regular gus = s.State.Regulars.Get("gus");
            gus.Plan = true;
            gus.ArriveAt = (int)s.State.Clock.Minute + 30;
            for (int i = 0; i < 40000 && s.Phase == DayPhase.Open && gus.RatingToday == 0; i++)
            {
                if (s.PendingMoment != null) s.ChooseMoment(s.PendingMoment.Options.Count - 1);
                s.Tick(0.1);
            }
            Check("4.5b: a planned street regular walks up, is served their usual and is met", gus.Came && gus.Met && gus.Visits == 1 && gus.RatingToday > 0, gus.Note);

            Simulation q = SrSim(9605, "office");
            RegularSeenSave a = RegularRules.Snapshot(q, RegularCatalog.ById("tom"));
            q.State.Prices.Set(Catalog.Burger, q.State.Prices.Get(Catalog.Burger) + 1.5);
            RegularSeenSave up = RegularRules.Snapshot(q, RegularCatalog.ById("tom"));
            q.State.Prices.Set(Catalog.HotDog, q.State.Prices.Get(Catalog.HotDog) + 1.0);
            RegularSeenSave dog = RegularRules.Snapshot(q, RegularCatalog.ById("tom"));
            Check("4.5b: they notice prices over their own dishes, not the hot dog's or the stand's table",
                RegularRules.NoticeChange(a, up, Cares.LowPrices, true) == "Prices went up a bit, huh." && RegularRules.NoticeChange(up, a, Cares.Chat, true) == "Cheaper than last time!"
                && RegularRules.NoticeChange(up, dog, Cares.Chat, true) == null
                && RegularRules.NoticeChange(new RegularSeenSave(), new RegularSeenSave { Sign = true, Special = true, OrigGone = true, Buns = true }, Cares.Chat, true) == null
                && RegularRules.NoticeChange(new RegularSeenSave(), new RegularSeenSave { Espresso = true }, Cares.Chat, true) != null, "");
        }

        private static void CheckStreetRegularStories()
        {
            Simulation s = Simulation.NewGame(9606);
            List<string> notes = new List<string>();
            s.Events.Notice += n => notes.Add(n);
            Regular mei = s.State.Regulars.Get("mei");
            mei.Met = true;
            string lines = "";
            for (int h = 1; h <= 5; h++) { s.GainHeart(mei); lines += s.StreetStoryLines("mei"); }
            Check("4.5b: story lines unlock at 2, 4 and 5 hearts", lines == "01123", lines);
            mei.Hearts = 0;
            for (int h = 1; h <= 5; h++) s.GainHeart(mei);
            Check("4.5b: each line is announced once, and there is no keepsake",
                notes.Count(n => n == "Mei Chen told you something new. See Guests, Scrapbook.") == 3 && s.Stats.NewStories.Count == 3
                && !s.HasKeepsake("mei") && s.StoriesFinished == 0, notes.Count + " notes");
        }

        private static void CheckStreetRegularAchievements()
        {
            Simulation s = Simulation.NewGame(9607);
            Progress p = s.State.Progress;
            foreach (Regular r in s.State.Regulars.All) r.Met = r.Def.Street != null;
            s.State.Regulars.All[0].Met = true;
            s.CheckProgressNow();
            bool none = !p.Earned("metall") && !p.Earned("streets");
            for (int i = 0; i < 5; i++) s.State.Regulars.All[i].Met = true;
            s.State.Regulars.Get("ana").Met = false;
            s.CheckProgressNow();
            bool cornerOnly = p.Earned("metall") && !p.Earned("streets");
            s.State.Regulars.Get("ana").Met = true;
            s.CheckProgressNow();
            Check("4.5b: 'Meet all 5' is still the corner five; 'Know every street' needs all 25", none && cornerOnly && p.Earned("streets"), "");
        }

        private static void CheckStreetRegularSaves()
        {
            MemorySaveStore mem = new MemorySaveStore();
            SaveService svc = new SaveService(mem, delegate { return "2026-12-22T10:00:00Z"; });
            Simulation s = Simulation.NewGame(9608);
            foreach (Regular r in s.State.Regulars.All) r.Plan = false;
            Regular lupe = s.State.Regulars.Get("lupe");
            lupe.Met = true;
            for (int h = 0; h < 4; h++) s.GainHeart(lupe);
            s.State.Regulars.Get("kiko").Met = true;
            RunDay(s, null);
            s.StartNextDay();   // a save holds the morning
            svc.Save("slot1", s);
            Simulation l = svc.Load("slot1");
            Regular back = l.State.Regulars.Get("lupe");
            Check("4.5b: save round trip keeps the met street regulars, their hearts and story lines",
                back.Met && back.Hearts == 4 && l.State.Regulars.Get("kiko").Met && !l.State.Regulars.Get("bea").Met && l.StreetStoryLines("lupe") == 2, "");
        }
    }
}
