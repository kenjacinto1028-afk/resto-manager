using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 11.3 (food trips). See docs/specs/11.3-food-trips.md section 7.</summary>
    internal static partial class Program
    {
        /// <summary>A restaurant with Chapter 4 done and two cooks on the same hours (Ana and Ben, Cooking 3), at midnight.</summary>
        private static Simulation TrSim(uint seed)
        {
            Simulation s = SiMove(seed);
            s.State.ChaptersCompleted = 4;
            TrClear(s);
            foreach (string[] who in new[] { new[] { "a", "Ana" }, new[] { "b", "Ben" } })
            {
                Employee e = SfHand(s, who[0], who[1]);
                e.Cook = 3; e.Contract = Contracts.Full; e.ContractDays = 14;
                e.RestSetting = Balance.Growth.RestManual;
            }
            SfShift(s, s.State.Staff.Find("a"), 0, 10, 18);
            SfShift(s, s.State.Staff.Find("b"), 1, 10, 18);
            s.State.Staff.Find("a").WorkedMinutes = s.State.Staff.Find("b").WorkedMinutes = 0;
            SiStock(s);
            s.State.Wallet.Cash = 20000;
            if (!s.BuyUpgrade(Catalog.UpFryer)) throw new Exception("no fryer: " + s.BuyBlockReason(Catalog.UpFryer));
            RunDay(s, TrAnswer);
            s.State.Wallet.Cash = 20000;
            s.State.Wallet.Cash = 20000;
            return s;
        }

        private static void TrClear(Simulation s)
        {
            foreach (string station in Stations.Every) for (int h = 0; h < Schedule.Hours; h++) s.State.Staff.Schedule.Put(station, h, "");
            s.State.Staff.MarkTodayDirty();
        }

        private static void TrAnswer(Simulation s)
        {
            if (s.PendingMoment != null) s.ChooseMoment(0);
            if (s.StoryCardNow != null) s.SkipStory();
            if (s.CookOffNow != null) { if (s.CookOffNow.Stage < 2) s.ChooseCookOff(0); else s.CloseCookOff(); }
            if (s.PetNaming) s.NamePet("Biscuit", 0);
            if (s.PostcardAsking) s.PostcardLater();
            if (s.TripHomeNow != null) s.CloseTripHome();
        }

        /// <summary>The next morning. Ben is kept cheerful: a two-person team that never rests would otherwise lose him.</summary>
        private static void TrNext(Simulation s)
        {
            SiStock(s);
            Employee ben = s.State.Staff.Find("b");
            if (ben != null) { ben.Morale = 80; ben.Stress = 0; }
            CNextDay(s);
        }

        private static void CheckTrips()
        {
            CheckTripCatalogue();
            CheckTripReasons();
            CheckTripRun();
            CheckTripSeasonAndSpice();
            CheckTripPostcards();
            CheckTripSaves();
            CheckTripNoChange();
        }

        private static void CheckTripCatalogue()
        {
            string bad = "", costs = "";
            Check("11.3: five cities with the spec's days and prices and two rare mains each",
                TripCatalog.Trips.Select(t => t.City + " " + t.Days + " " + t.Price).SequenceEqual(new[] { "portsol 3 400", "kirabashi 4 700", "alpenhof 3 500", "bellacosta 4 600", "rivermouth 3 450" })
                && TripCatalog.Trips.All(t => t.Dishes.Length == 2 && t.Dishes.All(d => Catalog.Item(d) != null && Catalog.Item(d).FoundIn == t.City)), "");
            foreach (string id in TripCatalog.Trips.SelectMany(t => t.Dishes))
            {
                MenuItemDef d = Catalog.Item(id);
                double cost = 0;
                foreach (string ing in d.Uses)
                {
                    double best = double.MaxValue;
                    foreach (ProductDef p in Catalog.Products) if (p.ItemId == ing) best = Math.Min(best, p.PerPortion);
                    if (best == double.MaxValue) bad += id + " " + ing + " not sold ";
                    else cost += best;
                }
                costs += id + " " + (cost / d.DefaultPrice * 100).ToString("0") + "% ";
                if (cost < 0.12 * d.DefaultPrice || cost > 0.32 * d.DefaultPrice) bad += id + " food cost " + F(cost) + " ";
                if (d.Kind != "main" || !d.RestaurantOnly || d.RequiresUpgrade != null || d.City != null || d.CityCook <= 0 || d.Machine == null || !Simulation.CanSwitchOff(id)) bad += id + " flags ";
            }
            Check("11.3: the ten dishes are restaurant mains without a recipe price, food cost 12 to 32%", bad == "", bad + "| " + costs);
            Check("11.3: the catalogue's 'Used by' text does not name a rare dish", !Catalog.UsedByText(Catalog.Chicken).Contains("Schnitzel"), "");
            Check("11.3: six postcards, the second answer is always free", TripCatalog.Cards.Length == 6 && TripCatalog.Cards.All(c => c.Second.Cost == 0 && c.Second.Morale >= 0), "");
        }

        private static void CheckTripReasons()
        {
            Simulation s = TrSim(11301);
            const string city = World.PortSol;
            Employee ana = s.State.Staff.Find("a"), ben = s.State.Staff.Find("b");
            Func<string> why = () => s.TripPersonReason(city, "a") ?? "";
            Check("11.3: a cook can go, at midnight, and the screen says the days", s.TripsReason() == null && why() == "" && s.BookTripReason(city, "a", "recipe", "coconut_shrimp") == null
                && s.TripDaysText(city) == "Away day " + (s.State.Day + 1) + " to " + (s.State.Day + 3) + ". Back on day " + (s.State.Day + 4) + ".", why() + " " + s.TripsReason());

            s.State.ChaptersCompleted = 3; string chapters = s.TripsReason(); s.State.ChaptersCompleted = 4;
            SiDaytime(s); string day = s.TripsReason(); SiMidnight(s);
            Check("11.3: not before Chapter 4, not during the day", chapters == "Finish Chapter 4 first." && day == "You can book a trip at midnight.", chapters + " / " + day);
            Simulation stand = CMidnight(11302);
            stand.State.ChaptersCompleted = 4;
            Check("11.3: not without a restaurant", stand.TripsReason() == "Rent a restaurant first.", stand.TripsReason());
            Simulation challenge = Simulation.NewChallenge(ChallengeCatalog.All[0], 11303);
            Check("11.3: not in a challenge, fine in the sandbox", !challenge.TripsOn && challenge.TripsReason() != null && Simulation.NewGame(1, Modes.Sandbox, new ModeRules { StartChapter = 4 }).TripsOn, challenge.TripsReason());

            Check("11.3: not the relative", s.TripPersonReason(city, "relative") == "Your relative stays with you.", s.TripPersonReason(city, "relative"));
            ana.IsTemp = true; bool temp = why() != ""; ana.IsTemp = false;
            ana.Title = Balance.Growth.TitleManager; string manager = why(); ana.Title = "";
            ana.Cook = 2; string green = why(); ana.Cook = 3;
            ana.TrainSkill = "cook"; string training = why(); ana.TrainSkill = "";
            ana.NoticeDays = 2; string notice = why(); ana.NoticeDays = 0;
            ana.ForcedRest = 1; string rest = why(); ana.ForcedRest = 0;
            ana.Renew = false; ana.ContractDays = 3; s.State.ChaptersCompleted = 4; string contract = s.HrUnlocked ? why() : "n/a"; ana.Renew = true; ana.ContractDays = 14;
            ana.SiteId = "park"; string site = why(); ana.SiteId = "";
            ana.AtStand = true; string atStand = why(); ana.AtStand = false;
            s.State.CookOff.Day = s.State.Day + 2; s.State.CookOff.Cook = "a"; string contest = why();
            s.State.CookOff.Day = s.State.Day + 9; string later = why(); s.State.CookOff.ClearContest();
            Check("11.3: every reason to refuse a person", temp && manager == "Ana is a manager and stays." && green == "Ana needs Cooking 3 or higher." && training == "Ana has training booked."
                && notice == "Ana has handed in their notice." && rest == "Ana is resting (burned out)." && contract != "" && site == "Ana works somewhere else." && atStand == "Ana works somewhere else."
                && contest.StartsWith("Ana cooks at the cook-off") && later == "" && why() == "",
                string.Join(" | ", new[] { manager, green, training, notice, rest, contract, site, atStand, contest, later }));

            TrClear(s);
            SfShift(s, ana, 0, 10, 18);
            string alone = why();
            SfShift(s, ben, 1, 10, 14);
            string partly = why();
            SfShift(s, ben, 1, 10, 18);
            ben.ForcedRest = 1; string benRests = why(); ben.ForcedRest = 0;
            Check("11.3: somebody else must be cooking at every one of their hours, on every day", alone == Simulation.CookAloneText && partly == Simulation.CookAloneText && benRests == Simulation.CookAloneText && why() == "",
                alone + " | " + partly + " | " + benRests);

            Check("11.3: a recipe must be one of the city's two, not yet found; a crate needs a cuisine you have food of",
                s.BookTripReason(city, "a", "recipe", "omurice") == "Pick a recipe." && s.BookTripReason(city, "a", "spice", "thai") == "Pick a cuisine for the crate."
                && s.BookTripReason(city, "a", "spice", Catalog.American) == null, s.BookTripReason(city, "a", "spice", Catalog.American));
            s.State.Trips.Found.Add("coconut_shrimp"); s.State.Trips.Found.Add("jerk_chicken");
            string both = s.BookTripReason(city, "a", "recipe", "jerk_chicken");
            Check("11.3: both recipes found: that goal is done, the crate is left", both == "You have both recipes from Port Sol." && s.RecipesFound(city) == 2 && s.BookTripReason(city, "a", "spice", Catalog.American) == null, both);
            s.State.Trips.Found.Clear();
            s.State.Wallet.Cash = 399;
            string poor = s.BookTripReason(city, "a", "recipe", "jerk_chicken");
            Check("11.3: and you must be able to pay", poor == "You need " + Simulation.Dollars(400) + "." && !s.BookTrip(city, "a", "recipe", "jerk_chicken"), poor);

            s.State.Wallet.Cash = 20000;
            double cash = s.Cash;
            uint dice = s.State.Rng.State;
            bool ok = s.BookTrip(city, "a", "recipe", "jerk_chicken");
            bool paid = Near(cash - s.Cash, 400, 1e-9);
            string second = s.BookTripReason(city, "b", "recipe", "coconut_shrimp");
            Check("11.3: booking pays once, one trip at a time, the main dice are not touched", ok && paid && second == "Ana is booked already." && s.State.Rng.State == dice && s.TripText(ana).StartsWith("Leaves for Port Sol"), second);
            Check("11.3: the traveller cannot be let go into another job: truck and places", !s.State.Sites.Coming.Contains("a") && s.GoesWithYou(ana), "");
            bool back = s.TakeBackTrip();
            Check("11.3: taken back before the day starts, money back", back && Near(s.Cash, cash, 1e-9) && !s.State.Trips.On && s.State.Trips.IsDefault, F(s.Cash - cash));
            s.BookTrip(city, "a", "recipe", "jerk_chicken");
            double before = s.Cash, fee = s.LetGoFee("a");
            Check("11.3: letting go a booked traveller ends the trip and pays it back", s.LetGo("a") && !s.State.Trips.On && Near(s.Cash, before + 400 - fee, 1e-6), F(s.Cash - before));
        }

        private static void CheckTripRun()
        {
            Simulation s = TrSim(11310);
            Employee ana = s.State.Staff.Find("a");
            ana.Morale = 60; ana.XpCook = 0; ana.Streak = 3; ana.Stress = 20;
            int booked = s.State.Day;
            s.BookTrip(World.PortSol, "a", "recipe", "coconut_shrimp");
            bool away = true, offGrid = true, notDayOff = true, back = true;
            string detail = "";
            for (int i = 0; i < 3; i++)
            {
                TrNext(s);
                ana = s.State.Staff.Find("a");
                if (ana.RestToday != 6 || !ana.Resting) away = false;
                if (s.State.Staff.Today.HoursOf("a") != 0 || s.State.Staff.Schedule.HoursOf("a") == 0) offGrid = false;
                if (s.TakeBackTrip() || s.LetGoBlockReason("a") != "Ana is away on a trip.") back = false;
                detail += s.TripText(ana) + "; ";
                RunDay(s, TrAnswer);
                ana = s.State.Staff.Find("a");
                if (ana.Streak != 3 || Math.Abs(ana.Stress - 20) > 1e-9 || ana.WorkedMinutes > 0) notDayOff = false;
                if (i == 0 && s.TrainBlockReason("a", "cook") != "Ana is on a trip tomorrow." && s.HrUnlocked) detail += "train: " + s.TrainBlockReason("a", "cook");
            }
            Check("11.3: away all three days, off the hours grid, the plan is kept", away && offGrid && back, detail);
            Check("11.3: no wage hours, no stress and not a day off (the streak stays)", notDayOff, ana.Streak + " " + ana.Stress);
            Check("11.3: the dish cannot be sold before they are back", !s.OwnsItem("coconut_shrimp"), "");
            int morale = ana.Morale;
            double xp = ana.XpCook; int cook = ana.Cook;
            TrNext(s);
            ana = s.State.Staff.Find("a");
            TripHome home = s.TripHomeNow;
            Check("11.3: back on the fourth morning with the recipe, hours, morale and a card", s.State.Day == booked + 4 && !s.State.Trips.On && ana.RestToday == 0 && s.State.Trips.Found.SequenceEqual(new[] { "coconut_shrimp" })
                && s.OwnsItem("coconut_shrimp") && s.SwitchedOff("coconut_shrimp") && home != null && home.Pick == "coconut_shrimp" && s.Asking && s.State.Staff.Today.HoursOf("a") > 0
                && ana.Morale == Math.Min(100, morale + 10) && (ana.Cook > cook || Near(ana.XpCook, xp + 12, 1e-9)), (s.State.Day - booked) + " " + ana.Morale + " " + ana.XpCook);
            Simulation noFryer = s;
            string block = s.OnMenuBlockReason("coconut_shrimp", true);
            bool on = s.SetOnMenu("coconut_shrimp", true);
            s.CloseTripHome();
            Check("11.3: Put on the menu works that morning, and the card is gone", block == null && on && !s.SwitchedOff("coconut_shrimp") && s.TripHomeNow == null && !s.Asking && noFryer.OwnsItem("coconut_shrimp"), block ?? "");

            // no raise request for 7 days, then it comes
            ana.LevelsPending = 1; ana.RaiseAsk = 0;
            int until = s.State.Trips.Calm["a"];
            RunDay(s, TrAnswer);
            bool quiet = s.State.Staff.Find("a").RaiseAsk <= 0 && s.State.Staff.Find("a").LevelsPending == 1;
            while (s.State.Day < until) { TrNext(s); RunDay(s, TrAnswer); }
            ana = s.State.Staff.Find("a");
            Check("11.3: no raise request for 7 days after a recipe trip, the level still counts later", quiet && until == booked + 11 && ana.RaiseAsk > 0, quiet + " " + (until - booked) + " " + ana.RaiseAsk);

            // the second recipe, then the goal is done
            ana.Stress = 0; ana.ForcedRest = 0;
            SiMidnight(s);
            s.State.Wallet.Cash = 20000;
            s.BookTrip(World.PortSol, "a", "recipe", "jerk_chicken");
            for (int i = 0; i < 4; i++) { TrNext(s); RunDay(s, TrAnswer); }
            Check("11.3: both recipes found", s.RecipesFound(World.PortSol) == 2 && s.OwnsItem("jerk_chicken") && s.BookTripReason(World.PortSol, "a", "recipe", "jerk_chicken") == "You have both recipes from Port Sol.", s.RecipesFound(World.PortSol) + " " + s.State.Trips.Who + " " + s.BookTripReason(World.PortSol, "a", "recipe", "jerk_chicken"));

            // orders: a guest really gets the new dish
            TrNext(s);
            s.SetOnMenu("jerk_chicken", true);
            foreach (string ing in Catalog.Item("jerk_chicken").Uses) s.State.Stock.Receive(ing, 200, 4, 100);
            RunDay(s, TrAnswer);
            int sold;
            s.LastReport.SoldByItem.TryGetValue("jerk_chicken", out sold);
            Check("11.3: guests order the rare dish", sold > 0, sold.ToString());

            Simulation mill = TrSim(11312);
            mill.BookTrip(World.Bellacosta, "a", "recipe", "cacciatore");
            for (int i = 0; i < 5; i++) { TrNext(mill); RunDay(mill, TrAnswer); }
            Check("11.3: found without the machine: yours, but not sold until you buy it", mill.State.Trips.Found.Contains("cacciatore") && mill.State.Furniture.MachineCount(FurnitureDef.MachineOven) == 0 && !mill.OwnsItem("cacciatore"), "");
        }

        private static void CheckTripSeasonAndSpice()
        {
            Simulation s = TrSim(11320);
            s.State.Day = Calendar.DaysPerSeason - 1;
            SiMidnight(s);
            int booked = s.State.Day;
            s.BookTrip(World.Kirabashi, "a", "spice", Catalog.American);
            int days = 0;
            do { TrNext(s); if (s.State.Staff.Find("a").RestToday == 6) days++; if (s.State.Trips.On) RunDay(s, TrAnswer); } while (s.State.Trips.On && days < 9);
            Check("11.3: four days away across a season change, home on the right morning", days == 4 && s.State.Day == booked + 5 && Calendar.SeasonOf(booked) != Calendar.SeasonOf(s.State.Day), days + " " + (s.State.Day - booked));
            Order dog = new Order { Dog = true }, drink = new Order { Drink = Catalog.Soda }, other = new Order { Dish = Catalog.Margherita };
            Check("11.3: the crate starts that day: food of its cuisine +0.3, at most 5, nothing else", s.CrateDaysLeft == 7 && Near(s.TripQuality(dog, 3), 3.3, 1e-9) && Near(s.TripQuality(dog, 4.9), 5, 1e-9)
                && Near(s.TripQuality(drink, 3), 3, 1e-9) && Near(s.TripQuality(other, 3), 3, 1e-9), s.CrateDaysLeft + " " + s.TripQuality(dog, 3));
            int back = s.State.Day;
            for (int i = 0; i < 6; i++) { RunDay(s, TrAnswer); TrNext(s); }
            bool last = s.CrateDaysLeft == 1 && s.State.Day == back + 6;
            RunDay(s, TrAnswer); TrNext(s);
            Check("11.3: seven days, then it is used up", last && s.CrateDaysLeft == 0 && s.State.Trips.CrateCuisine == "" && Near(s.TripQuality(dog, 3), 3, 1e-9), s.CrateDaysLeft.ToString());
            s.State.Trips.CrateCuisine = Catalog.American; s.State.Trips.CrateUntil = s.State.Day + 3;
            RunDay(s, TrAnswer);
            s.State.Wallet.Cash = 20000;
            s.BookTrip(World.PortSol, "a", "spice", Catalog.American);
            for (int i = 0; i < 4; i++) { TrNext(s); RunDay(s, TrAnswer); }
            Check("11.3: a new crate replaces the old one [" + string.Join(",", s.State.Staff.People.Select(x => x.Id + ":" + s.State.Staff.Schedule.HoursOf(x.Id) + ":" + x.NoticeDays + ":" + x.ForcedRest)) + "]", s.State.Trips.CrateUntil == s.State.Day + 7, (s.State.Trips.CrateUntil - s.State.Day).ToString());
        }

        private static void CheckTripPostcards()
        {
            Simulation s = TrSim(11330);
            string last = "";
            bool never = true, second = true, free = true;
            HashSet<string> seen = new HashSet<string>();
            for (int n = 0; n < 8; n++)
            {
                s.State.Wallet.Cash = 20000;
                if (!s.BookTrip(World.PortSol, "a", "spice", Catalog.American)) { Check("11.3: postcard trips book", false, n + " " + s.BookTripReason(World.PortSol, "a", "spice", Catalog.American) + " " + string.Join(",", s.State.Staff.People.Select(x => x.Id + ":" + s.State.Staff.Schedule.HoursOf(x.Id) + ":n" + x.NoticeDays + ":f" + x.ForcedRest + ":m" + x.Morale + ":st" + x.Stress))); return; }
                if (s.State.Trips.Card == last) never = false;
                last = s.State.Trips.Card;
                seen.Add(last);
                TrNext(s);
                if (s.PostcardNow != null) second = false;
                RunDay(s, TrAnswer);
                TrNext(s);
                int count = s.State.Trips.Postcards.Count;
                RunDay(s, x => { TrAnswer(x); if (x.PostcardNow == null && x.State.Trips.CardDone == false && x.State.Clock.Closed) free = false; });
                if (s.State.Trips.Postcards.Count != count + 1 || s.State.Trips.Postcards.Last().First || s.State.Trips.Postcards.Last().Card != last) free = false;
                TrNext(s); RunDay(s, TrAnswer); TrNext(s); RunDay(s, TrAnswer);
                s.State.Staff.Find("a").Morale = 70; s.State.Staff.Find("a").Cook = 3;
            }
            Check("11.3: one postcard on the second morning, never the same twice in a row", never && second && seen.Count >= 4, seen.Count + " different");
            Check("11.3: no answer until closing: the free one is taken and kept for the scrapbook", free && s.State.Trips.Postcards.Count == 8, s.State.Trips.Postcards.Count.ToString());

            Simulation p = TrSim(11331);
            p.BookTrip(World.PortSol, "a", "spice", Catalog.American);
            p.State.Trips.Card = "lesson";
            TrNext(p); RunDay(p, TrAnswer); TrNext(p);
            for (int i = 0; i < 200 && p.PostcardNow == null && p.Phase == DayPhase.Open; i++) { if (p.PendingMoment != null) p.ChooseMoment(0); if (p.StoryCardNow != null) p.SkipStory(); p.Advance(0.5); }
            Employee ana = p.State.Staff.Find("a");
            bool asking = p.PostcardAsking && p.Asking;
            double cash = p.Cash, xp = ana.XpCook;
            int cook = ana.Cook;
            p.PostcardLater();
            bool later = !p.Asking && p.PostcardNow != null;
            p.PostcardRead();
            bool again = p.Asking;
            Check("11.3: the postcard stops the game, can wait, and Pay costs $60 for 8 hours", asking && later && again && p.AnswerPostcard(true) && Near(cash - p.Cash, 60, 1e-9) && (ana.Cook > cook || Near(ana.XpCook, xp + 8, 1e-9)) && !p.Asking,
                asking + " " + later + " " + (cash - p.Cash) + " " + (ana.XpCook - xp));
        }

        private static void CheckTripSaves()
        {
            Simulation s = TrSim(11340);
            string plain = SiNow(s);
            Check("11.3: no trip, no trips block (old saves load as they were)", !plain.Contains("\"trips\"") && !SiLoad(plain).State.Trips.On, "");
            s.BookTrip(World.Alpenhof, "a", "recipe", "spaetzle");
            string bad = "";
            for (int day = 0; day < 6; day++)
            {
                // the midnight before, then the morning
                Simulation night = SiLoad(SiNow(s));
                if (night.State.Trips.Who != s.State.Trips.Who || night.State.Trips.BackDay != s.State.Trips.BackDay || !night.State.Trips.Found.SequenceEqual(s.State.Trips.Found)) bad += "night " + day + " ";
                TrNext(s);
                SaveState snap = s.MorningSnapshot;
                Simulation l = Simulation.FromSave(snap);
                Employee a = l.State.Staff.Find("a"), b = s.State.Staff.Find("a");
                if (a.RestToday != b.RestToday || l.State.Trips.On != s.State.Trips.On || l.State.Trips.Found.Count != s.State.Trips.Found.Count || l.State.Staff.Today.HoursOf("a") != s.State.Staff.Today.HoursOf("a")
                    || (l.TripHomeNow != null) != (s.State.Trips.Home != null)) bad += "morning " + day + " (" + a.RestToday + "/" + b.RestToday + ") ";
                s = SiLoad(SiNow(s));   // keep playing on a loaded copy of the midnight or morning
                if (s.State.Staff.Find("a").RestToday != b.RestToday) bad += "reload " + day + " ";
                s = l;
                RunDay(s, TrAnswer);
            }
            Check("11.3: save and load on every day of a trip", bad == "" && s.State.Trips.Found.Contains("spaetzle"), bad);

            Simulation g = TrSim(11341);
            g.BookTrip(World.PortSol, "a", "recipe", "jerk_chicken");
            JObject o = JObject.Parse(SiNow(g));
            JObject t = (JObject)o.SelectToken("$..trips");
            t["who"] = "nobody";
            double cash = g.Cash;
            Simulation gone = SiLoad(o.ToString());
            Check("11.3: a save with a traveller who does not exist ends the trip and pays it back", !gone.State.Trips.On && Near(gone.Cash, cash + 400, 1e-6), F(gone.Cash - cash));
            t["who"] = "a"; t["leave"] = 99999; t["paid"] = -5; t["pick"] = "nonsense"; t["card"] = "x"; t["crate"] = "mars"; t["found"] = new JArray("hotdog", "gnocchi", "gnocchi"); t["calm"] = new JObject { ["a"] = 1e12 };
            Simulation silly = SiLoad(o.ToString());
            Check("11.3: silly values are put right on load", silly.State.Trips.LeaveDay == g.State.Day + 1 && silly.State.Trips.Paid == 0 && silly.State.Trips.Pick == "coconut_shrimp" && silly.State.Trips.Card == ""
                && silly.State.Trips.CrateCuisine == "" && silly.State.Trips.Found.SequenceEqual(new[] { "gnocchi" }) && silly.State.Trips.Calm["a"] == g.State.Day + 7,
                silly.State.Trips.LeaveDay + " " + silly.State.Trips.Pick);
            t["city"] = "atlantis";
            Check("11.3: an unknown city ends the trip", !SiLoad(o.ToString()).State.Trips.On, "");
        }

        /// <summary>Without a trip the game is the same: the same days, with and without a booking that was taken back.</summary>
        private static void CheckTripNoChange()
        {
            Simulation a = TrSim(11350), b = TrSim(11350);
            b.BookTrip(World.PortSol, "a", "recipe", "coconut_shrimp");
            b.TakeBackTrip();
            for (int i = 0; i < 3; i++) { TrNext(a); RunDay(a, TrAnswer); TrNext(b); RunDay(b, TrAnswer); }
            Check("11.3: an identical game without a trip (also after a booking that was taken back)", SiNow(a) == SiNow(b), "");
            Check("11.3: rare dishes are not yours until found", TripCatalog.Trips.SelectMany(t => t.Dishes).All(d => !a.OwnsItem(d)), "");
        }
    }
}
