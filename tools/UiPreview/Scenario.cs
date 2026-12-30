// Ready-made games to look at, played with the real Simulation (the daily routine is the balance bot's).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cafe.Core;

namespace UiPreview
{
    internal static class Scenario
    {
        public static readonly string[] Names = { "day2", "mid", "midnight", "late", "stories", "story", "story2", "reply", "team", "paircard", "onecard", "rivalcard", "familycard", "towncard", "partner", "cookoff", "cookcard", "cookproblem", "cookpast", "petcard", "petname", "petpage", "petnone", "rushchip", "rushcook", "rushpour", "rushserve", "rushresult", "rushreport", "rushperfect", "rushmissed", "rushwait", "rushcookhot", "world", "worldnight", "mastery", "masterynight", "ending", "endingbare", "trips", "tripbooked", "postcard", "triphome", "tripfound", "tripaway", "landmarknew", "landmark" };

        /// <summary>What happens once the UI has seen the game (step 12.4: a press whose result the view must notice), or null.</summary>
        public static Action Then;

        public static Simulation Make(string name)
        {
            Then = null;
            switch (name)
            {
                case "day2": return Day2();
                case "mid": return Mid();
                case "midnight": { Simulation s = Mid(); ToMidnight(s); return s; }
                case "late": return Late();
                case "stories": return Stories(null, false);
                case "story": return Stories("pip", false);
                case "story2": return Stories("okafor", false);
                case "reply": return Stories("okafor", true);
                case "team": return Team(null);
                case "paircard": return Team("pair_friends");
                case "onecard": return Team("one_exam");
                case "rivalcard": return Card("marco_4");
                case "familycard": return Card("fam_3");
                case "towncard": return Card("tram_1");
                case "partner": return Partner();
                case "cookoff": return CookOffGame(0);
                case "cookcard": return CookOffGame(1);
                case "cookproblem": return CookOffGame(2);
                case "cookpast": return CookOffGame(3);
                case "petcard": return PetGame(0);
                case "petname": return PetGame(1);
                case "petpage": return PetGame(2);
                case "petnone": return PetGame(3);
                case "mastery": return Mastery(false);
                case "masterynight": return Mastery(true);
                case "world": return WorldGame(false);
                case "worldnight": return WorldGame(true);
                case "rushchip": return Rush(0);
                case "rushcook": return Rush(1);
                case "rushpour": return Rush(2);
                case "rushserve": return Rush(3);
                case "rushresult": return Rush(4);
                case "rushperfect": return RushMoment(5);
                case "rushmissed": return RushMoment(6);
                case "rushwait": return RushMoment(7);
                case "rushcookhot": return RushMoment(8);
                case "rushreport": { Simulation s = Rush(4); s.CloseJumpInResult(); ToMidnight(s); return s; }
                case "ending": return Ending(true);
                case "endingbare": return Ending(false);
                case "trips": return TripGame(0);
                case "tripbooked": return TripGame(1);
                case "postcard": return TripGame(2);
                case "triphome": return TripGame(3);
                case "tripfound": return TripGame(4);
                case "tripaway": return TripGame(5);
                case "landmarknew": return LandmarkGame(0);
                case "landmark": return LandmarkGame(4);
                default: throw new ArgumentException("unknown scenario " + name + " (" + string.Join(", ", Names) + ")");
            }
        }

        // ---------- the balance bot (tools/BalanceSim), through reflection ----------

        private static readonly Type BotType = typeof(Simulation).Assembly.GetType("BalanceSim.Program");
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static void Bot(string method, Simulation s) { BotType.GetMethod(method, Any).Invoke(null, new object[] { s }); }
        private static void BotSet(string field, object value) { BotType.GetField(field, Any).SetValue(null, value); }

        public static void ToMidnight(Simulation s) { Bot("RunDay", s); }

        /// <summary>Play on until the clock shows this time (manager moments take the first answer).</summary>
        public static void Until(Simulation s, int hour, int minute)
        {
            for (int i = 0; i < 300000 && s.Phase == DayPhase.Open && s.Clock.Minute < hour * 60 + minute; i++)
            {
                if (s.PendingMoment != null) s.ChooseMoment(0);
                s.Tick(0.1);
            }
            if (s.PendingMoment != null) s.ChooseMoment(0);
        }

        private static void Night(Simulation s)
        {
            Bot("Restock", s);
            if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); }
        }

        private static void HireAll(Simulation s)
        {
            while (s.Staff.Applicants.Count > 0 && s.TeamCount < s.TeamMax)
                if (!s.Hire(s.Staff.Applicants[0].Id)) break;
            s.AutoFillSchedule();
        }

        /// <summary>Step 11.1: the mid game at lunch: 0 the button, 1 to 3 a timing game, 4 the result card.</summary>
        private static Simulation Rush(int what)
        {
            Simulation s = Mid();
            for (int day = 0; day < 8 && !s.JumpInOffered; day++)
            {
                ToMidnight(s); Night(s);
                for (int t = 0; t < 9000 && !s.JumpInOffered && s.Clock.Hour < 19.5; t++) { if (s.PendingMoment != null) s.ChooseMoment(0); s.Tick(0.05); }
            }
            if (!s.JumpInOffered) throw new InvalidOperationException("no rush offered: " + s.Clock.Text + " " + s.Queue.Count);
            if (what == 0) return s;
            s.StartJumpIn();
            int played = 0;
            for (int t = 0; t < 4000 && s.JumpInRunning; t++)
            {
                JumpInGame g = s.JumpInGameNow;
                if (g != null && played >= 4 && what < 4 && (int)g.Kind == what - 1)
                {
                    for (int i = 0; i < 20; i++) s.Tick(0.05);   // past the last game's pop
                    if (g.Kind == JumpInKind.Pour) { s.JumpInAct(JumpInKind.Pour, -1); for (int i = 0; i < 16; i++) s.Tick(0.05); }
                    if (s.JumpInGameNow == g) return s;
                }
                else if (g != null && g.Elapsed >= 0.6)
                {
                    if (g.Kind == JumpInKind.Cook) s.JumpInAct(g.Kind, g.Target);
                    else if (g.Kind == JumpInKind.Pour) { s.JumpInAct(g.Kind, -1); s.JumpInAct(g.Kind, g.Target); }
                    else s.JumpInAct(g.Kind, g.Kind == JumpInKind.Serve ? Array.IndexOf(g.Choices, g.Choices[0]) : 0);
                    played++;
                }
                s.Tick(0.05);
            }
            if (what < 4) throw new InvalidOperationException("no such game came up");
            return s;
        }

        /// <summary>Step 12.4: 5 just after a Perfect cook, 6 just after a miss, 7 between games, 8 a cook with the marker near the target.</summary>
        private static Simulation RushMoment(int what)
        {
            Simulation s = Rush(1);
            JumpInGame g = s.JumpInGameNow;
            if (what == 8)
            {
                for (int t = 0; t < 400 && s.JumpInGameNow == g && Math.Abs(g.Marker - g.Target) > 0.06; t++) s.Tick(0.02);
                if (s.JumpInGameNow != g) throw new InvalidOperationException("the cook game ran out");
                return s;
            }
            if (what != 7)
            {
                Then = () =>
                {
                    s.JumpInAct(JumpInKind.Cook, what == 6 ? (g.Target < 0.5 ? 0.99 : 0.01) : g.Target);
                    for (int i = 0; i < (what == 6 ? 3 : 6); i++) s.Tick(0.05);
                };
                return s;
            }
            s.JumpInAct(JumpInKind.Cook, g.Target);
            for (int t = 0; t < 4000 && s.JumpInRunning && (s.JumpInGameNow != null || s.JumpIn.LastWordAge < 1.3); t++)
            {
                JumpInGame next = s.JumpInGameNow;
                if (next != null && next.Kind != JumpInKind.Pour) s.JumpInAct(next.Kind, next.Kind == JumpInKind.Cook ? next.Target : 0);
                else if (next != null) { s.JumpInAct(next.Kind, -1); s.JumpInAct(next.Kind, next.Target); }
                s.Tick(0.05);
            }
            if (!s.JumpInRunning || s.JumpInGameNow != null) throw new InvalidOperationException("no quiet moment");
            return s;
        }

        private static Simulation Day2()
        {
            Simulation s = Simulation.NewGame(7919);
            s.RunAd(StaffCatalog.AdWindow);
            Until(s, 24, 0);
            ToMidnight(s);
            Night(s);
            Until(s, 12, 48);
            return s;
        }

        /// <summary>Step 11.2: the mid game with foods at different mastery levels, a Mastered signature; or a midnight with new levels.</summary>
        private static Simulation Mastery(bool night)
        {
            Simulation s = Mid();
            string[] foods = Catalog.Items.Where(d => !d.IsDrink && s.OwnsItem(d.Id)).Select(d => d.Id).ToArray();
            int[] counts = { 1210, 212, 462, 1003, 61, 12, 150, 0 };
            for (int i = 0; i < foods.Length; i++) if (!night) s.State.Mastery.Sold[foods[i]] = counts[i % counts.Length];
            s.State.Owner.Signature = Catalog.HotDog;
            if (night) { s.State.Mastery.Sold[Catalog.HotDog] = 999; s.State.Mastery.Sold[Catalog.Fries] = 399; }
            if (night) ToMidnight(s);
            else s.SkipStory();   // no story card over the pictures
            return s;
        }

        /// <summary>Step 14.0: the tester's restaurant with the landmark at this stage, one gala held and food to choose from.</summary>
        private static Simulation LandmarkGame(int stage)
        {
            Simulation s = Mid();
            s.State.ChaptersCompleted = 8;
            s.State.Wallet.Cash = 400000;
            s.State.Mastery.Add(Catalog.HotDog, 900);
            s.State.Mastery.Add(Catalog.Burger, 300);
            s.State.Mastery.Add(Catalog.Fries, 40);
            s.State.Landmark.Stage = stage;
            if (stage > 0) { s.PlanGala(Catalog.HotDog, 1); ToMidnight(s); }
            return s;
        }

        private static Simulation Mid()
        {
            ModeRules r = ModePreset.All.First(p => p.Name == "Tester").Make();
            r.StartChapter = 3;
            r.StartPlace = "park";
            Simulation s = Simulation.NewGame(4242, Modes.Sandbox, r);
            foreach (string role in new[] { FurnitureDef.MachineFryer, FurnitureDef.MachineOven, FurnitureDef.MachinePlancha, FurnitureDef.MachineWok })
                s.BuyMachineCopy(role);
            foreach (string id in new[] { Catalog.UpCalzone, Catalog.UpTiramisu, Catalog.UpQuesadilla, Catalog.UpChurros, Catalog.UpSisig, Catalog.UpHaloHalo })
                s.BuyUpgrade(id);
            for (int day = 1; day < 20; day++)
            {
                if (s.TeamCount < 4 && s.Staff.PendingAdId == "" && s.Staff.Applicants.Count == 0) s.RunAd(StaffCatalog.AdPaper);
                if (s.TeamCount < 4) HireAll(s);
                s.AutoFillSchedule();
                ToMidnight(s);
                if (s.IsGameOver) break;
                Order(s, day < 19 ? 1.0 : 0.3);   // the last night orders too little: stock is partly low
                if (!s.StartNextDay()) { s.ClearOrder(); s.StartNextDay(); }
            }
            s.RunAd(StaffCatalog.AdPaper);
            Until(s, 13, 0);
            return s;
        }

        /// <summary>Step 8.1: the mid game with many story cards answered; then perhaps one person's card up, or its reply.</summary>
        private static Simulation Stories(string open, bool answered)
        {
            Simulation s = Mid();
            s.State.ChaptersCompleted = 5;
            s.Mode.Rules.FastStories = true;
            s.State.Wallet.Cash = 5000;
            string only = open == null ? null : open + "_";
            for (int day = 0; day < 6; day++)
            {
                if (day > 0) { ToMidnight(s); Night(s); }
                for (int i = 0; i < 14; i++)
                {
                    for (int t = 0; t < 20; t++) { if (s.PendingMoment != null) s.ChooseMoment(0); s.Tick(0.1); }
                    StoryCardView v = s.StoryCardNow;
                    if (v == null) break;
                    if (only != null && day == 5 && v.Card.StartsWith(only)) break;
                    // leave the asked-for story's next card for the end
                    if (only != null && v.Card.StartsWith(only) && s.StoryOf(open) != null) { s.SkipStory(); continue; }
                    s.ChooseStory(v.Options.FindIndex(o => o.DisabledReason == null));
                    s.CloseStory();
                }
                if (s.StoryCardNow != null) break;
            }
            if (open == null) s.StoryHold = true;
            Until(s, 13, 0);
            if (open != null && answered) s.ChooseStory(0);
            if (open == null) { s.SkipStory(); s.State.Stories.Away["okafor"] = new[] { s.Day, 0 }; }
            return s;
        }

        /// <summary>Step 8.3: the mid game with friends, a clash and a friend's place; or one staff card up.</summary>
        private static Simulation Team(string card)
        {
            Simulation s = Mid();
            s.State.ChaptersCompleted = 5;
            s.State.Wallet.Cash = 5000;
            var hands = s.State.Staff.People.Where(e => !e.IsRelative && !e.IsTemp).ToList();
            foreach (Employee e in hands) { e.RestToday = 0; e.NoticeDays = 0; e.DaysWorked = 30; }
            void Set(int a, int b, int v)
            {
                if (a < hands.Count && b < hands.Count) typeof(BondState).GetMethod("Change", Any).Invoke(s.State.Bonds, new object[] { hands[a].Id, hands[b].Id, v - s.State.Bonds.Value(hands[a].Id, hands[b].Id) });
            }
            Set(0, 1, 62); Set(0, 2, -45); Set(1, 2, 12);
            s.State.Bonds.Places.Add(new StaffVenture { Emp = "gone", Name = "Marta" });
            s.SkipStory();   // one that came up while the game was played
            s.State.Stories.Snoozed.Clear();
            s.State.Stories.LastDay = 0;
            foreach (Regular r in s.State.Regulars.All) r.Hearts = 0;   // no regular gets in first
            if (card == null) { s.StoryHold = true; Until(s, 13, 0); return s; }
            for (int i = 0; i < Balance.Stories.Offered.Length; i++) Balance.Stories.Offered[i] = StoryGroup.Staff;   // family, rivals and town would come first
            // every other staff card is used up, so the one asked for is the only one that can come
            foreach (StoryArc arc in new[] { StoryCards.Arc("staffpair"), StoryCards.Arc("staffone") })
                foreach (StoryCard c in arc.Cards)
                    if (c.Id != card)
                        foreach (Employee a in hands)
                        {
                            s.State.Stories.Done.Add(new StoryDone { Card = c.Id, A = a.Id, NameA = a.Name, B = hands[0].Id, NameB = hands[0].Name, Day = s.Day });
                            foreach (Employee b in hands) s.State.Stories.Done.Add(new StoryDone { Card = c.Id, A = a.Id, NameA = a.Name, B = b.Id, NameB = b.Name, Day = s.Day });
                        }
            for (int day = 0; day < 60 && s.StoryCardNow == null; day++)
            {
                for (int t = 0; t < 40 && s.StoryCardNow == null; t++) { if (s.PendingMoment != null) s.ChooseMoment(0); s.Tick(0.1); }
                if (s.StoryCardNow != null) break;
                ToMidnight(s); Night(s);
                foreach (Employee e in hands) { e.RestToday = 0; e.NoticeDays = 0; }
                foreach (Regular r in s.State.Regulars.All) r.Hearts = 0;
            }
            if (s.StoryCardNow == null || s.StoryCardNow.Card != card) throw new InvalidOperationException("no staff card came: " + card + " " + s.StoryCardNow?.Card + " fast " + s.FastStories + " hands " + string.Join(",", s.State.Staff.People.Select(e => e.Id + e.Name)) + " bonds " + s.State.Bonds.Pairs.Count);
            return s;
        }

        /// <summary>Steps 8.4 to 8.6: the mid game with Marco known and this card up (the cards before it answered).</summary>
        private static Simulation Card(string id)
        {
            Simulation s = Mid();
            s.State.ChaptersCompleted = 7;
            s.State.Wallet.Cash = 5000;
            Know(s);
            s.SkipStory();
            s.State.Stories.Snoozed.Clear();
            StoryCard c = StoryCards.Card(id);
            foreach (StoryCard before in c.Arc.Cards)
            {
                if (before.Id == id) break;
                s.State.Stories.Done.Add(new StoryDone { Card = before.Id, Option = 0, Day = s.Day - 30 });
            }
            for (int day = 0; day < 6 && s.StoryCardNow == null; day++)
            {
                s.State.Stories.Ready.Clear();
                s.State.Stories.Ready[id] = s.Day;
                s.State.Stories.LastDay = 0;
                for (int t = 0; t < 40 && s.StoryCardNow == null; t++) { if (s.PendingMoment != null) s.ChooseMoment(0); s.Tick(0.1); }
                if (s.StoryCardNow == null) { ToMidnight(s); Night(s); }
            }
            if (s.StoryCardNow == null || s.StoryCardNow.Card != id) throw new InvalidOperationException("no card came: " + id + " " + s.StoryCardNow?.Card);
            return s;
        }

        /// <summary>Step 8.4: the night after becoming Marco's partner.</summary>
        private static Simulation Partner()
        {
            Simulation s = Mid();
            Know(s);
            s.SkipStory();
            s.State.Stories.Done.Add(new StoryDone { Card = "marco_4", Option = 0, Day = s.Day - 1 });
            typeof(StoryState).GetField("MarcoEnd").SetValue(s.State.Stories, "partner");
            s.StoryHold = true;
            ToMidnight(s);
            return s;
        }

        /// <summary>Step 11.3: the mid game ready to book (0), booked (1), the postcard (2), the morning home (3), a few found (4).</summary>
        private static Simulation TripGame(int stage)
        {
            Simulation s = Mid();
            s.State.ChaptersCompleted = 5;
            s.State.Wallet.Cash = 5000;
            s.StoryHold = true;
            ToMidnight(s);
            var hands = s.State.Staff.People.Where(e => !e.IsRelative && !e.IsTemp).ToList();
            foreach (Employee e in hands) { e.Cook = Math.Max(e.Cook, 4); e.NoticeDays = 0; e.ForcedRest = 0; e.Morale = 80; }
            s.AutoFillSchedule();
            if (stage == 0) return s;
            string who = hands.Select(e => e.Id).FirstOrDefault(id => s.TripPersonReason("portsol", id) == null)
                ?? throw new InvalidOperationException("nobody can go: " + string.Join(" | ", hands.Select(e => s.TripPersonReason("portsol", e.Id))));
            if (stage == 4)
            {
                s.State.Trips.Found.Add("coconut_shrimp");
                s.State.Trips.Found.Add("gnocchi");
                s.State.Trips.Postcards.Add(new TripPostcard { Day = s.Day - 9, City = "portsol", Name = hands[0].Name, Card = "market", First = true });
                s.State.Trips.Postcards.Add(new TripPostcard { Day = s.Day - 2, City = "bellacosta", Name = hands[0].Name, Card = "bakery", First = false });
                s.State.Trips.Postcards.Add(new TripPostcard { Day = s.Day, City = "alpenhof", Name = hands[0].Name, Card = "notebook", First = true });
                return s;
            }
            if (!s.BookTrip("portsol", who, TripCatalog.Recipe, "jerk_chicken")) throw new InvalidOperationException(s.BookTripReason("portsol", who, TripCatalog.Recipe, "jerk_chicken"));
            if (stage == 1) return s;
            Night(s);
            if (stage == 5) { Until(s, 13, 0); return s; }
            if (stage == 2)
            {
                ToMidnight(s); Night(s);
                s.StoryHold = false;
                for (int m = 10 * 60; m < 22 * 60 && s.PostcardNow == null; m += 15) { Until(s, m / 60, m % 60); if (s.StoryCardNow != null) s.SkipStory(); }
                if (s.PostcardNow == null) throw new InvalidOperationException("no postcard");
                return s;
            }
            for (int d = 0; d < 8 && s.TripHomeNow == null; d++) { ToMidnight(s); Night(s); }
            if (s.TripHomeNow == null) throw new InvalidOperationException("nobody came home");
            return s;
        }

        /// <summary>Step 9.2: two cities open, you are on the Boardwalk with places at home and in Alpenhof.</summary>
        private static Simulation WorldGame(bool night)
        {
            Simulation s = Mid();
            s.State.ChaptersCompleted = 7;
            s.Mode.Rules.UnlimitedMoney = false;
            s.State.Wallet.Cash = 260000;
            string why = null;
            Action<bool, string> must = (ok, what) => { if (!ok) why = why ?? what; };
            must(s.OpenCity("portsol"), "open: " + s.OpenCityReason("portsol"));
            s.State.World.Tickets = 2;
            must(s.OpenCity("alpenhof"), "open 2");
            foreach (string street in new[] { "stadium", "oldtown", "village", "boardwalk" })
            {
                for (int d = 0; d < 3; d++) { ToMidnight(s); Night(s); }   // the team learns the place
                ToMidnight(s);
                List<string> all = s.PeopleAt("").Where(e => !e.IsTemp).Select(e => e.Id).ToList();
                must(s.RentRestaurant(street, false, null, all), street + ": " + s.CityRentReason(street, false, null, all));
                Night(s);
            }
            CityProgress p = s.CityProgress("portsol");
            p.Served = 640; p.Local = 48;
            p.Ratings.AddRange(new[] { 4.1, 4.3, 4.4, 4.2, 4.5, 4.3 });
            if (why != null) throw new Exception(why);
            if (night) ToMidnight(s); else Until(s, 13, 0);
            return s;
        }

        /// <summary>Step 8.7: 0 = the eve, entry open; 1 = the contest is on screen; 2 = at the small problem; 3 = two results behind you.</summary>
        private static Simulation CookOffGame(int stage)
        {
            Simulation s = Mid();
            for (int round = 0; ; round++)
            {
                while (!(s.CookOffAnnounced && s.Day == s.CookOff.Day - 1)) { ToMidnight(s); Night(s); }
                foreach (Employee e in s.State.Staff.People) if (!e.IsRelative) e.RestSetting = Balance.Growth.RestManual;
                if (stage == 0) { Until(s, 13, 0); return s; }
                foreach (Employee e in s.CookOffCooks().OrderByDescending(x => x.Cook))
                    if (s.CookOffDishes().Any(d => s.EnterCookOff(e.Id, d.Id))) break;
                ToMidnight(s);
                Night(s);
                for (int i = 0; i < 300000 && s.CookOffNow == null && s.Phase == DayPhase.Open; i++)
                {
                    if (s.PendingMoment != null) s.ChooseMoment(0);
                    if (s.StoryCardNow != null) s.SkipStory();
                    s.Tick(0.1);
                }
                if (s.CookOffNow == null) { if (round > 6) throw new InvalidOperationException("no cook-off came up"); continue; }
                if (stage == 1) return s;
                s.ChooseCookOff(0);
                if (stage == 2) return s;
                s.ChooseCookOff(0);
                s.CloseCookOff();
                if (s.CookOff.History.Count >= 2) return s;
            }
        }

        /// <summary>Step 8.8 at a rented restaurant: 0 = the cat's card, 1 = the naming pop-up, 2 = a dog fed by hand, 3 = you said no.</summary>
        private static Simulation PetGame(int stage)
        {
            Simulation s = Mid();
            if (!s.AtRestaurant)
            {
                ToMidnight(s);
                s.State.Wallet.Cash = 20000;
                if (!s.RentRestaurant("park", false)) throw new InvalidOperationException("rent refused: " + s.CityRentReason("park", false));
                Night(s);
            }
            ToMidnight(s);
            Night(s);
            s.State.Wallet.Cash = 5000;
            s.State.Moments2.CatFed = 3;
            if (stage <= 1)
            {
                for (int i = 0; i < 300000 && (s.StoryCardNow == null || s.StoryCardNow.Arc != "pet") && s.Phase == DayPhase.Open; i++)
                {
                    if (s.PendingMoment != null) s.ChooseMoment(0);
                    if (s.StoryCardNow != null) s.SkipStory();
                    s.Tick(0.1);
                }
                if (s.StoryCardNow == null) throw new InvalidOperationException("no pet card");
                if (stage == 1) { s.ChooseStory(0); s.CloseStory(); }
                return s;
            }
            s.State.Pet.RefusedCat = true;
            if (stage == 3) { s.StoryHold = true; Until(s, 13, 0); return s; }
            s.GetPet(PetBook.Dog);
            s.NamePet("Biscuit III", 1);
            s.SetPetAuto(false);
            s.State.Pet.SatBy["okafor"] = 6;
            s.AddPhoto("a.png", "none");
            s.AddPhoto("b.png", "warm");
            s.StoryHold = true;
            Until(s, 13, 0);
            return s;
        }

        private static void Know(Simulation s)
        {
            foreach (string p in new[] { "Announced", "Active", "Known" }) typeof(Rival).GetProperty(p).SetValue(s.State.Rival, true);
        }

        /// <summary>About a day and a half of food for every dish that can be bought.</summary>
        private static void Order(Simulation s, double share)
        {
            s.ClearOrder();
            var done = new HashSet<string>();
            foreach (ProductDef p in Catalog.Products)
            {
                if (!s.OwnsItem(p.ItemId) || !done.Add(p.ItemId)) continue;
                int want = (int)(24 * share) - s.State.Stock.Qty(p.ItemId);
                if (want > 0) s.SetPacks(p.Id, (int)Math.Ceiling(want / (double)p.Portions));
            }
        }

        /// <summary>The balance bot plays the whole game from day 1: chapters 7 and 8, more places, truck, franchises.</summary>
        /// <summary>Step 13.4: the midnight the ending plays, with a lived-in scrapbook or with nothing in it.</summary>
        private static Simulation Ending(bool full)
        {
            Simulation s = Simulation.NewGame(7);
            GameState st = s.State;
            st.ChaptersCompleted = 8;
            if (full)
            {
                st.Day = 212; st.LifetimeServed = 26480; st.BestDayServed = 214;
                st.Rescue.TotalEarned = 412350;
                foreach (string id in new[] { "okafor", "dev", "pip", "sal", "nina" })
                {
                    Regular r = st.Regulars.Get(id);
                    Set(r, "Met", true); Set(r, "Hearts", 5);
                }
                foreach (var c in new[] { (9, "Milestones", "Corner stand serves its 100th guest"), (31, "Grand opening", "A new restaurant opens downtown"),
                                          (96, "Critic's corner", "Four stars: \"I came back twice\""), (150, "Cook-off", "Gold at the harbour cook-off") })
                    st.Scrapbook.Clips.Add(new Clipping { Day = c.Item1, Section = c.Item2, Headline = c.Item3, Text = "" });
                for (int i = 0; i < 9; i++) st.Scrapbook.Photos.Add(new PhotoRecord { File = "p" + i + ".png", Day = 4 + i * 23, Minute = 720 + i * 37, Filter = "none" });
            }
            ToMidnight(s);
            return s;
        }

        private static void Set(object o, string prop, object v) { o.GetType().GetProperty(prop).SetValue(o, v); }

        private static Simulation Late()
        {
            BotSet("Full", true); BotSet("Tidy", true); BotSet("WalkIn", true); BotSet("Menu", "indian");
            Type game = BotType.GetNestedType("EmpireGame", Any);
            object g = game.GetConstructors(Any)[0].Invoke(new object[] { 2, 200, false });
            game.GetMethod("Play", Any).Invoke(g, null);
            var s = (Simulation)game.GetField("_sim", Any).GetValue(g);
            Until(s, 13, 0);
            return s;
        }
    }
}
