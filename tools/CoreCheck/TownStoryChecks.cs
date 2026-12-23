using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;

namespace CoreCheck
{
    /// <summary>Checks for steps 8.4 to 8.6 (rival, family and town stories). See docs/specs/8.4-8.6-rivals-family-town.md, section 4.</summary>
    internal static partial class Program
    {
        /// <summary>A story game with Marco open across the street and his food tasted.</summary>
        private static Simulation TsSim(uint seed, int chapters = 7)
        {
            Simulation s = ScSim(seed);
            s.State.ChaptersCompleted = chapters;
            s.State.Rival.Announced = true;
            s.State.Rival.Active = true;
            s.State.Rival.Known = true;
            return s;
        }

        /// <summary>Make this card ready now (the cards before it answered with their first choice) and open it.</summary>
        private static StoryCardView TsCard(Simulation s, string card)
        {
            StoryCard c = StoryCards.Card(card);
            foreach (StoryCard before in c.Arc.Cards.TakeWhile(x => x.Id != card))
                if (s.State.Stories.Find(before.Id) == null)
                    s.State.Stories.Done.Add(new StoryDone { Card = before.Id, Option = Math.Max(0, Array.FindIndex(before.Options, o => c.AfterFlag != null && o.Flag == c.AfterFlag)), Day = s.Day - 30 });
            s.State.Stories.Ready.Clear();
            s.State.Stories.Ready[card] = s.Day;
            s.State.Stories.LastDay = 0;
            foreach (Regular r in s.State.Regulars.All) r.Hearts = 0;
            s.TickStories();
            return s.StoryCardNow;
        }

        private static bool TsReady(Simulation s, string card)
        {
            s.StoryMorning();
            return s.State.Stories.Ready.ContainsKey(card);
        }

        private static void CheckRivalStories()
        {
            Simulation s = TsSim(84001, 3);
            s.State.Rival.Known = false;
            bool unknown = TsReady(s, "marco_1");
            s.State.Rival.Known = true;
            s.State.ChaptersCompleted = 2;
            bool early = TsReady(s, "marco_1");
            s.State.ChaptersCompleted = 3;
            Check("8.4: Marco's story needs his stand known and Chapter 3", !unknown && !early && TsReady(s, "marco_1"), unknown + " " + early);

            s = TsSim(84002, 6);
            StreetRival bun = s.State.StreetRivals.Get(Catalog.RivalBigBun);
            bun.Active = true; bun.Known = true; bun.DaysSeen = 13;
            bool thirteen = TsReady(s, "bun_1");
            bun.DaysSeen = 14;
            Check("8.4: a street rival's story needs them open, known and 14 nights on their street", !thirteen && TsReady(s, "bun_1"), "");

            s = TsSim(84003, 5);
            StreetRival tina = s.State.StreetRivals.Get(Catalog.RivalTina);
            tina.Known = true;
            s.State.Progress.TruckTrips = 4;
            bool four = TsReady(s, "tina_1");
            s.State.Progress.TruckTrips = 5;
            Check("8.4: Tina's story also starts after 5 truck events", !four && TsReady(s, "tina_1"), "");

            s = TsSim(84004);
            StoryCardView v = TsCard(s, "marco_1");
            int mood = s.State.Rival.Mood;
            string title = v.Title;
            s.ChooseStory(0); s.CloseStory();
            int up = s.State.Rival.Mood;
            for (int i = 0; i < 10; i++) ScApply(s, "mood+2");
            int top = s.State.Rival.Mood;
            for (int i = 0; i < 10; i++) ScApply(s, "mood-2");
            Check("8.4: the card is titled Marco; mood codes move his mood, kept 0-5", title == "Marco" && up == mood + 1 && top == 5 && s.State.Rival.Mood == 0, title + " " + mood + "->" + up);

            foreach (string id in new[] { "marco", "dale" })
            {
                s = TsSim(84005);
                ScApply(s, "hire:" + id);
                s.StoryApplicants();
                Employee e = s.State.Staff.FindApplicant(id);
                bool skills = e != null && (id == "marco" ? e.Cook == 5 && e.Service == 2 && e.Charm == 3 && e.Quirk == StaffCatalog.QuirkMultitasker : e.Cook == 1 && e.Service == 4 && e.Charm == 5 && e.Quirk == StaffCatalog.QuirkChatterbox);
                Check("8.4: " + id + " applies for a job at the normal wage", skills && e.Wage == Roster.RoundWage(Roster.WageForSkills(e.Cook + e.Service + e.Charm)), e == null ? "none" : F(e.Wage));
            }
        }

        private static void CheckMarcoEndings()
        {
            Simulation plain = TsSim(84100);
            double basis = plain.WalkerFactor();
            string[] ends = { "partner", "closed", "fight" };
            for (int i = 0; i < ends.Length; i++)
            {
                Simulation s = TsSim(84100);
                s.State.Wallet.Cash = 6000;
                StoryCardView v = TsCard(s, "marco_4");
                double cash = s.State.Wallet.Cash;
                s.ChooseStory(i); s.CloseStory();
                bool paid = Near(cash - s.State.Wallet.Cash, i == 1 ? 2500 : 0, 0.001);
                bool today = s.MarcoDeal == "" && s.MarcoHere;
                double shares = 0, lost = 0;
                int papers = 0, days = 28, went = 0, nights = 0;
                bool walkers = true;
                for (int d = 0; d < days; d++)
                {
                    SiStock(s);
                    s.State.Wallet.Cash = Math.Max(s.State.Wallet.Cash, 500);
                    RunDay(s, x => { if (x.PendingMoment != null) x.ChooseMoment(0); });
                    DayReport r = s.LastReport;
                    shares += r.MarcoShare;
                    if (d > 0) { lost += r.WentToRival; if (r.RivalActive) went++; }
                    if (r.News.Any(n => n.Headline == "Marco's side did well too")) papers++;
                    if (r.News.Any(n => n.Section == "Across the street" && (n.Headline.Contains("Marco") || n.Headline.StartsWith("Locals still")))) nights++;
                    CNextDay(s);
                    if (d == 0)
                    {
                        Simulation t = TsSim(84100);
                        t.State.Day = s.State.Day;
                        t.State.Weather.Clear();
                        s.State.Weather.Clear();
                        t.State.Clock.Minute = s.State.Clock.Minute;
                        t.State.TodayEventId = s.State.TodayEventId;
                        walkers = Near(s.WalkerFactor() / t.WalkerFactor(), i == 0 ? 1.0 : 1.05, 0.001);
                    }
                }
                string what = "share " + F(shares) + ", went " + F(lost) + ", paper " + nights + "/" + papers;
                Check("8.4 " + ends[i] + ": chosen today, from tomorrow", paid && today && s.MarcoDeal == ends[i], what);
                if (i == 0) Check("8.4 partner, 28 days: $60 a night after the first, nobody crosses, the stand stays, the paper says so", shares == 60 * (days - 1) && lost == 0 && went == 0 && s.MarcoHere && papers == days - 1 && walkers, what);
                if (i == 1) Check("8.4 bought out, 28 days: no stand, no money, nobody crosses, 5% more passersby, no nightly contest", shares == 0 && lost == 0 && went == 0 && !s.MarcoHere && papers == 0 && nights == 1 && walkers && s.State.Rival.Wins + s.State.Rival.Losses <= 1, what);
                if (i == 2) Check("8.4 fight, 28 days: the contest goes on, with 5% more passersby", shares == 0 && lost > 0 && went == days - 1 && s.MarcoHere && papers == 0 && nights == days && walkers, what);
                GoalDef goal = ProgressCatalog.Goal("rival5");
                Check("8.4 " + ends[i] + ": the beat-the-rival goal counts as done for a partner or a buy-out", i == 2 ? goal.Value(s) == s.State.Rival.BestStreak : goal.Value(s) >= goal.Target, goal.Value(s).ToString());

                Simulation loaded = SiLoad(SiNow(s));
                Check("8.4 " + ends[i] + ": saved and loaded", loaded.MarcoDeal == ends[i] && loaded.MarcoHere == s.MarcoHere && loaded.State.Stories.MarcoEnd == ends[i], loaded.MarcoDeal);
            }
            Check("8.4: a challenge afterwards starts fresh", Ch(ChallengeCatalog.All[0].Id).MarcoDeal == "" && basis > 0, "");
        }

        private static void CheckTruckDay()
        {
            Simulation s = TsSim(84200, 5);
            s.State.Day = 20;
            s.TruckBuy(Balance.Truck.Used);
            ScGive(s, "tina_1", 0); ScGive(s, "tina_2", 0); ScGive(s, "tina_3", 0);
            ScApply(s, "festival:truckday");
            List<int> found = new List<int>();
            bool early = false;
            for (int day = 20; day <= 56 * 4; day += 14)
            {
                s.State.Day = day;
                foreach (TruckDate d in s.TruckUpcoming())
                    if (d.Event.Id == "truckday" && !found.Contains(d.Day)) found.Add(d.Day);
            }
            early = found.Any(d => d <= 56);
            Check("8.4: Truck Day is on summer day 11, once a year from the next year on", !early && string.Join(",", found) == "81,137,193", string.Join(",", found));

            s.State.Day = 70;
            string free = s.TruckBookReason(81, "truckday");
            s.State.Day = 20;
            string before = s.TruckBookReason(25, "truckday");
            s.State.Day = 70;
            bool booked = s.TruckBook(81, "truckday"), twice = s.TruckBook(81, "truckday");
            Check("8.4: Truck Day can be booked then, not in the first year and not twice", free == null && before != null && booked && !twice, free + " | " + before);
            Check("8.4: a booked Truck Day is kept by a save", SiLoad(SiNow(s)).State.Truck.BookingOn(81) != null, "");

            Simulation t = TsSim(84201, 5);
            t.State.Day = 75;
            t.TruckBuy(Balance.Truck.Used);
            Check("8.4: without the story there is no Truck Day", !t.TruckUpcoming().Any(d => d.Event.Id == "truckday") && t.TruckBookReason(81, "truckday") != null, "");
        }

        private static void CheckNanaStew()
        {
            MenuItemDef d = Catalog.Item(Catalog.NanaStew);
            double cost = 0;
            foreach (string u in d.Uses) cost += Catalog.Products.Where(p => p.ItemId == u).Min(p => p.PackPrice / p.Portions);
            ProductDef pack = Catalog.Product(Catalog.NanaStewPack);
            Check("8.5: Nana's stew is a $12 American main off the grill; its food costs about 23%",
                d.DefaultPrice == 12 && d.Cuisine == Catalog.American && d.Kind == "main" && d.RestaurantOnly && d.Machine == FurnitureDef.MachineGrill && cost / 12 > 0.19 && cost / 12 < 0.27, F(cost));
            Check("8.5: it has meat and gluten; the butcher's beef is 20 portions for $34", (Simulation.FlagsOf(d.Id) & (FoodFlags.Meat | FoodFlags.Gluten)) == (FoodFlags.Meat | FoodFlags.Gluten) && !d.Vegetarian && pack.Portions == 20 && pack.PackPrice == 34 && pack.SupplierId == "butcher", Simulation.FlagsOf(d.Id).ToString());

            Simulation s = P10Resto(85001, "lowrent", false);
            Check("8.5: before the card there is no stew and no beef pack", !s.Owns(Catalog.UpNanaStew) && !s.Sellable(Catalog.NanaStew) && !s.CanOrderProduct(pack), "");
            ScApply(s, "dish:nana_stew");
            ISupplies(s, 3000);
            P10ClassicsOff(s);
            int ordered = 0;
            for (int i = 0; i < 200; i++) { Guest g = P10Order(s); if (g != null && g.Order.Dish == Catalog.NanaStew) ordered++; }
            Check("8.5: after it the stew is on the menu, guests who want American order it, and the beef can be ordered", s.Sellable(Catalog.NanaStew) && ordered > 0 && s.CanOrderProduct(pack), ordered + " of 200");
            bool back = s.SetOnMenu(Catalog.HotDog, true);
            Check("8.5: it can be switched off and on", back && s.SetOnMenu(Catalog.NanaStew, false) && !s.Sellable(Catalog.NanaStew) && s.SetOnMenu(Catalog.NanaStew, true) && s.SetOnMenu(Catalog.HotDog, false), "");
            Regular r = s.State.Regulars.All.First();
            Guest eat = null;
            for (int i = 0; i < 200 && (eat == null || eat.Order.Dish != Catalog.NanaStew); i++) eat = P10Order(s);
            eat.Regular = r;
            r.Hearts = 2;
            double two = s.NanaStewBonus(eat, null);
            r.Hearts = 3;
            Check("8.5: people with 3 hearts rate the stew 0.2 higher", eat.Order.Dish == Catalog.NanaStew && two == 0 && Near(s.NanaStewBonus(eat, null), 0.2, 1e-9), eat.Order.Dish);
            Check("8.5: the dish is kept by a save", SiLoad(SiNow(s)).Owns(Catalog.UpNanaStew), "");

            Simulation f = TsSim(85002, 7);
            foreach (string id in new[] { "fam_1", "fam_2", "fam_3", "fam_4", "fam_5", "fam_6" }) ScGive(f, id, 0);
            bool none = TsReady(f, "fam_7");
            f.State.Franchise.Add(new Franchise { Spot = "a", OpensDay = f.Day + 1 });
            bool signed = TsReady(f, "fam_7");
            f.State.Day++;
            Check("8.5: the last family card waits for the first franchise to open", !none && !signed && TsReady(f, "fam_7"), none + " " + signed);

            f = TsSim(85003, 7);
            StoryCardView v = TsCard(f, "fam_1");
            Check("8.5: the family card carries your relative's name", v != null && v.Title == f.State.Staff.Find(Roster.RelativeId).Name, v == null ? "no card" : v.Title);
        }

        private static void CheckTownStories()
        {
            Simulation s = TsSim(86001);
            StoryCardView v = TsCard(s, "tram_1");
            Check("8.6: a town card is titled Around town", v != null && v.Title == "Around town" && v.Who == "paper", v == null ? "no card" : v.Title);
            int day = s.Day;
            s.ChooseStory(0); s.CloseStory();
            StreetChange c = s.StreetChanges.Coming("station", day);
            Check("8.6: the tram stop opens on the station square tomorrow, for 2 seasons", c != null && c.Def.Id == "tram_stop" && c.From == day + 1 && c.Until - c.From + 1 == 2 * Calendar.DaysPerSeason, "");
            ScApply(s, "change:tram_stop:station");
            StreetChange next = s.StreetChanges.All.Last();
            Check("8.6: on a street with a change already it follows after it, one at a time", next != c && next.From == c.Until + 1 && !s.StreetChanges.Free("station", next.From, next.Until), next.From + " after " + c.Until);
            s.State.Day = next.From;
            Check("8.6: the changes are kept by a save", SiLoad(SiNow(s)).StreetChanges.All.Count > 0, "");

            s = TsSim(86002);
            s.State.TodayEventId = "quiet";
            s.State.Weather.Clear();
            StoryCardView dry = TsCard(s, "flood_1");
            s.State.TodayEventId = Balance.Modes.RainEvent;
            s.State.Stories.RainDay = s.Day - 2;
            StoryCardView gap = TsCard(s, "flood_1");
            s.State.Stories.RainDay = s.Day - 1;
            StoryCardView two = TsCard(s, "flood_1");
            Check("8.6: the flood card comes on a rainy day after a rainy day", dry == null && gap == null && two != null, "");

            s = TsSim(86003, 5);
            s.State.TodayEventId = Balance.Modes.RainEvent;
            SiRun(s);
            int noted = s.State.Stories.RainDay;
            Check("8.6: a rainy day is noted for the flood card", noted == 10 && SiLoad(SiNow(s)).State.Stories.RainDay == 10, noted.ToString());

            s = ScSim(86004);
            s.State.Stories.Load(Newtonsoft.Json.Linq.JToken.Parse("{\"marcoEnd\":\"gone\",\"truckDay\":\"yes\",\"rainDay\":999}"), 10);
            Check("8.4-8.6: silly save values are put right", s.State.Stories.MarcoEnd == "" && !s.State.Stories.TruckDay && s.State.Stories.RainDay == 10, "");
            s.State.Stories.Load(null, 10);
            Check("8.4-8.6: nothing answered writes nothing", !SiNow(s).Contains("marcoEnd") && !SiNow(s).Contains("truckDay") && s.State.Stories.IsDefault, "");
        }
    }
}
