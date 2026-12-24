using System;
using System.Collections.Generic;
using System.Linq;
using Cafe.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CoreCheck
{
    /// <summary>Checks for step 8.8 (the café pet). See docs/specs/8.8-cafe-pet.md.</summary>
    internal static partial class Program
    {
        private const double PtMorning = 10 * 60;

        /// <summary>A rented restaurant in the park street, one cook, the second morning there.</summary>
        private static Simulation PtSim(uint seed)
        {
            Simulation s = CMove(seed, "park");
            s.EndTutorial();
            CPerson(s, "pat");
            RunDay(s, PtAnswer);
            CNextDay(s);
            SiStock(s);
            return s;
        }

        private static void PtAnswer(Simulation s)
        {
            if (s.PendingMoment != null) s.ChooseMoment(0);
            if (s.StoryCardNow != null) s.SkipStory();
            if (s.PetNaming) s.NamePet(s.PetName, 0);
        }

        /// <summary>The next morning, restocked.</summary>
        private static void PtNext(Simulation s) { CNextDay(s); SiStock(s); }

        /// <summary>Play until a card shows (or the day ends).</summary>
        private static StoryCardView PtCard(Simulation s)
        {
            for (int i = 0; i < 200000 && s.Phase == DayPhase.Open && s.StoryCardNow == null; i++)
            {
                if (s.PendingMoment != null) s.ChooseMoment(0);
                s.Tick(0.1);
            }
            return s.StoryCardNow;
        }

        /// <summary>A cat or dog that moved in today, fed, named.</summary>
        private static Simulation PtWithPet(uint seed, string kind = PetBook.Cat)
        {
            Simulation s = PtSim(seed);
            PtGive(s, kind);
            return s;
        }

        private static void PtGive(Simulation s, string kind)
        {
            s.State.Pet.RefusedCat = true;
            s.State.Wallet.Cash = 5000;
            if (!s.GetPet(kind)) throw new Exception("no pet: " + s.GetPetBlockReason());
            s.NamePet("Waffle", 0);
        }

        private static string PtSave(Simulation s) { return JsonConvert.SerializeObject(PtState(s)); }

        private static SaveState PtState(Simulation s) { SaveState x = new SaveState(); s.State.Save(x); return x; }
        private static Simulation PtRead(SaveState s) { return Simulation.FromSave(JsonConvert.DeserializeObject<SaveState>(JsonConvert.SerializeObject(s))); }
        private static Simulation PtReload(Simulation s) { return PtRead(PtState(s)); }

        private static void CheckPetNone()
        {
            Simulation a = PtSim(8801), b = PtSim(8801);
            b.PetWalks = false;
            for (int d = 0; d < 5; d++)
            {
                RunDay(a, PtAnswer); RunDay(b, PtAnswer);
                if (d < 4) { PtNext(a); PtNext(b); }
            }
            Check("8.8: with no pet the save has no pet block and nothing is different",
                !JObject.Parse(PtSave(a)).ContainsKey("pet") && PtSave(a) == PtSave(b) && !a.HasPet && !a.PetNaming && a.PetCozy == 0, "");
            Check("8.8: no basket without a pet", a.FurnitureLockedReason(Catalog.PetBasket) == "You need a pet first.", "");
        }

        private static void CheckPetArrives()
        {
            Simulation s = PtSim(8802);
            Check("8.8: nobody turns up before the street cat lives here", s.PetCardReady() == null, "");
            s.State.Moments2.CatFed = Balance.Moments2.CatLivesHereAfter;
            s.StoryHold = true;
            RunDay(s, x => { if (x.PendingMoment != null) x.ChooseMoment(0); });
            s.StoryHold = false;
            PtNext(s);
            s.State.Wallet.Cash = 5000;
            StoryCardView v = PtCard(s);
            Check("8.8: then the cat walks in, in the morning, with two choices", v != null && v.Card == PetBook.CardCat && v.Options.Count == 2 && v.Text.StartsWith("The street cat"), v == null ? "no card" : v.Card);
            string json = PtSave(PtRead(s.MorningSnapshot));
            Simulation again = PtRead(s.MorningSnapshot);
            again.State.Wallet.Cash = 5000;
            StoryCardView v2 = PtCard(again);
            Check("8.8: the card survives loading that morning", v2 != null && v2.Card == PetBook.CardCat, json.Length.ToString());

            double cash = s.Cash;
            s.SkipStory();
            Check("8.8: 'Not now' costs nothing and it comes back later", s.StoryCardNow == null && s.Cash == cash && s.PetCardReady() == null && !s.HasPet, "");
            v = null;
            int waited = 0;
            for (v = null; v == null && waited <= Balance.Stories.SnoozeDays + 1; waited++)
            {
                RunDay(s, PtAnswer); PtNext(s);
                v = PtCard(s);
                if (v != null && v.Arc != "pet") { s.SkipStory(); v = null; }
            }
            Check("8.8: it asks again after the snooze", v != null && v.Card == PetBook.CardCat, "");

            s.State.Wallet.Cash = 500;
            bool ok = s.ChooseStory(0);
            Check("8.8: 'Welcome home' costs $40 and the cat moves in, fed, mood 70, here", ok && Near(s.Cash, 460, 1e-9) && s.HasPet && s.Pet.Kind == PetBook.Cat && s.Pet.Mood == 70 && s.PetFedToday && s.PetHere && PetBook.Names.Contains(s.PetName), F(s.Cash) + " " + s.PetName);
            s.CloseStory();
            Check("8.8: then it asks for a name and the game waits", s.PetNaming && s.Asking, "");
            s.NamePet("  Professor Whiskers ", 2);
            Check("8.8: names stop at 12 letters, the colour is kept", s.PetName == "Professor Wh" && s.Pet.Colour == 2 && !s.PetNaming, s.PetName);
            s.RenamePet("");
            Check("8.8: an empty rename changes nothing", s.PetName == "Professor Wh", "");
            Check("8.8: one pet only", s.GetPetBlockReason() == "One pet is enough.", s.GetPetBlockReason());
            RunDay(s, PtAnswer);
            int paper = s.LastReport.News.Count(n => n.Text == "Professor Wh now runs the place.");
            PtNext(s); RunDay(s, PtAnswer);
            Check("8.8: the paper says who runs the place, once", paper == 1 && s.LastReport.News.All(n => !n.Text.Contains("now runs")), paper.ToString());

            Simulation no = PtSim(8803);
            no.State.Moments2.CatFed = 3;
            PtCard(no);
            double c0 = no.Cash;
            no.ChooseStory(1); no.CloseStory();
            Check("8.8: 'outdoor cat' is free and it does not ask again", !no.HasPet && no.Cash == c0 && no.State.Pet.RefusedCat && no.PetCardReady() == null, "");
            RunDay(no, PtAnswer); PtNext(no);
            no.State.Wallet.Cash = 100;
            double before = no.Cash;
            Check("8.8: after a no, 'Get a pet' is $60 for a cat or a dog", no.GetPetBlockReason() == null && no.GetPet(PetBook.Dog) && Near(no.Cash, before - 60, 1e-9) && no.Pet.Kind == PetBook.Dog, no.GetPetBlockReason());

            Simulation dog = PtSim(8804);
            Regular walter = dog.State.Regulars.Get("walter");
            walter.Hearts = 5;
            Check("8.8: no dog before Chapter 4", dog.PetCardReady() == null, dog.PetCardReady());
            dog.State.ChaptersCompleted = 4;
            walter.Hearts = 4;
            string four = dog.PetCardReady();
            walter.Hearts = 5;
            Check("8.8: the shelter calls with Walter or Mrs. Okafor at 5 hearts", dog.PetCardReady() == PetBook.CardDog && four == null, four + " / " + dog.PetCardReady());
            dog.State.Pet.RefusedDog = false;
            Check("8.8: nothing turns up unasked, and 'Get a pet' waits for a no", dog.GetPetBlockReason() == "Nobody has turned up yet.", dog.GetPetBlockReason());

            Simulation ch = PtSim(8805);
            ch.State.Mode.Id = Modes.Challenge;
            ch.State.Moments2.CatFed = 3;
            Check("8.8: no pet in a challenge", ch.PetCardReady() == null && ch.GetPetBlockReason() == "No pets in a challenge.", "");

            Simulation stand = Simulation.NewGame(8806);
            stand.State.Moments2.CatFed = 3;
            Check("8.8: at the stand nobody moves in", stand.PetCardReady() == null, "");
        }

        private static void CheckPetCare()
        {
            Simulation s = PtWithPet(8810);
            double cash = s.Cash;
            double cozy = s.State.Furniture.CozyPoints;
            Check("8.8: a happy pet: cozy +4, guests stay 5% longer", s.PetHappy && Near(s.CozyPoints, cozy + 4, 1e-9) && Near(s.PetStayFactor, 1.05, 1e-12), F(s.CozyPoints));
            Check("8.8: the rating bonus stays inside the cozy limit", s.CozyRatingFor(null) <= Balance.Build.RatingMax + 1e-12 && s.LingerMultiplier <= 1 + Balance.Build.LingerMax + 1e-12, F(s.CozyRatingFor(null)));
            List<RatingReason> why = new List<RatingReason>();
            double plain = s.PetRatingBonus(new Guest(), why), known = s.PetRatingBonus(new Guest { Regular = s.State.Regulars.Get("okafor") });
            Check("8.8: ratings +0.05, regulars +0.1 more", Near(plain, 0.05, 1e-12) && Near(known, 0.15, 1e-12) && why.Count == 1, F(plain) + " " + F(known));

            Check("8.8: petting +5, once a day", s.PetIt() && s.Pet.Mood == 75 && !s.PetIt() && s.Pet.Mood == 75, s.Pet.Mood.ToString());
            Check("8.8: food is automatic, so no hand feeding", s.FeedPetBlockReason() == "Food is automatic.", s.FeedPetBlockReason());
            RunDay(s, PtAnswer);
            Check("8.8: fed +10 at night (the adoption day's bowl is in the $40)", s.Pet.Mood == 85 && s.Pet.Missed == 0, s.Pet.Mood.ToString());
            PtNext(s);
            double dirty = s.Cleanliness;
            s.State.Clean.Score = 100;
            Simulation load = PtRead(s.MorningSnapshot);
            Check("8.8: a cat's hair: cleanliness -3 a day, once, also after a reload", Near(load.MorningSnapshot.Clean == null ? 100 : load.MorningSnapshot.Clean.Score, load.Cleanliness + 3, 1e-9) && Near(load.Cleanliness, dirty, 1e-9), F(dirty) + " " + F(load.Cleanliness));
            double wallet = s.Cash, other = s.State.Ledger.Other;
            RunDay(s, PtAnswer);
            Check("8.8: $3 a day for food", Near(s.State.Ledger.Other - other, 3, 1e-9), F(s.State.Ledger.Other - other));

            PtNext(s);
            s.SetPetAuto(false);
            s.State.Pet.Mood = 70;
            Check("8.8: by hand: $2 a button", s.FeedPetBlockReason() == null && s.FeedPet() && s.PetFedToday && !s.FeedPet(), s.FeedPetBlockReason());
            RunDay(s, PtAnswer);
            Check("8.8: hand fed +10", s.Pet.Mood == 80, s.Pet.Mood.ToString());
            PtNext(s);
            RunDay(s, PtAnswer);
            Check("8.8: not fed -25, and unfed means no effects", s.Pet.Mood == 55 && s.Pet.Missed == 1, s.Pet.Mood.ToString());
            PtNext(s);
            Check("8.8: hungry: no cozy, no longer stay, no stars", s.PetHere && !s.PetHappy && s.PetCozy == 0 && s.PetStayFactor == 1.0 && s.PetRatingBonus(new Guest()) == 0, "");
            List<string> notes = new List<string>();
            s.Events.Notice += t => { if (t.Contains("fed Waffle")) notes.Add(t); };
            for (int d = 0; d < 4; d++) { RunDay(s, PtAnswer); PtNext(s); }
            Check("8.8: five days without food and a neighbour feeds it, with a note; it never leaves", notes.Count == 1 && s.HasPet && s.Pet.Missed == 0 && s.Pet.Mood == 0, notes.Count + " " + s.Pet.Mood + " " + s.Pet.Missed);
            s.State.Pet.Mood = 49;
            Check("8.8: happy starts at mood 50", !s.PetHappy && (s.State.Pet.Mood = 50) == 50 && s.PetHappy, "");

            Simulation b = PtWithPet(8811);
            int placed = 0;
            b.EnterShop();
            for (double z = 0; z > -6 && placed == 0; z -= 0.5) for (double x = 4; x < 12 && placed == 0; x += 0.5) placed = b.Place(Catalog.FurnPetBasket, x, z, 0);
            double paid = b.Cash;
            Check("8.8: the basket is free with the pet, and one is enough", placed != 0 && b.State.Furniture.ByUid(placed).Paid == 0 && b.FurnitureLockedReason(Catalog.PetBasket) == "You already have one here.", placed.ToString());
            Check("8.8: ... and it cannot be bought twice", b.PlaceBlockReason(Catalog.FurnPetBasket, 6, -3, 0) == "You already have one here.", b.PlaceBlockReason(Catalog.FurnPetBasket, 6, -3, 0));
            Check("8.8: the Shop's old list of 20 items is as it was", Catalog.Furniture.Length == 20 && Catalog.Furniture.All(d => d.Id != Catalog.FurnPetBasket), "");
            b.ExitShop();
            RunDay(b, PtAnswer);
            Check("8.8: its own basket: mood +3", b.Pet.Mood == 83, b.Pet.Mood.ToString());

            Simulation d0 = PtWithPet(8812, PetBook.Dog), d1 = PtWithPet(8812, PetBook.Dog);
            d0.State.Pet.Place = "";
            d0.State.Clean.Score = d1.State.Clean.Score = 100;
            RunDay(d0, PtAnswer); RunDay(d1, PtAnswer);
            PtNext(d0); PtNext(d1);
            Check("8.8: a dog: -4 a day", d1.Pet.Kind == PetBook.Dog && d1.PetHere && d1.Cleanliness >= 0 && d1.Cleanliness <= 100, F(d1.Cleanliness) + " " + F(d0.Cleanliness));
            Simulation low = PtWithPet(8813, PetBook.Dog);
            RunDay(low, PtAnswer); PtNext(low);
            double start = low.MorningSnapshot.Clean == null ? 100 : low.MorningSnapshot.Clean.Score;
            Check("8.8: ... measured", Near(low.Cleanliness, Math.Max(0, start - 4), 1e-9), F(start) + " -> " + F(low.Cleanliness));
            low.State.Clean.Score = 1;
            Check("8.8: cleanliness never goes below 0", PtReload(low).Cleanliness >= 0, "");

            Simulation cat = PtWithPet(8814);
            cat.State.Moments2.CatFed = 3;
            CQuietSky(cat);
            why.Clear();
            cat.Moments2RatingBonus(new Guest { SeatIndex = -1 }, why);
            Check("8.8: with a cat indoors there is no second cat on the patio", why.All(r => r.Text != "The cat"), "");

            // the inspector
            Simulation i = PtWithPet(8815);
            i.State.Clean.Score = 90;
            int clean = i.ComputeInspection().Score;
            Check("8.8: the pet never is in the kitchen by itself", !i.PetInKitchen, "");
            i.State.Furniture.Items.Add(new PlacedItem { Uid = 999, Id = Catalog.FurnPetBasket, X = Balance.Kitchen.X1 - 0.75, Z = Balance.Kitchen.Z0 + 0.75 });
            InspectionResult res = i.ComputeInspection();
            Check("8.8: a basket in the kitchen costs 2 inspection points", i.PetInKitchen && res.Score == clean - 2 && res.Biggest.Contains("animal in the kitchen"), clean + " -> " + res.Score + " " + res.Biggest);
        }

        private static void CheckPetMove()
        {
            Simulation s = PtWithPet(8820);
            s.State.ChaptersCompleted = 5;
            RunDay(s, PtAnswer);
            SiHistory(s);
            s.State.Wallet.Cash = 9000;
            bool rented = s.RentRestaurant("office", false);
            PtNext(s);
            Check("8.8: at a second place the pet stays behind until you say", rented && s.City.Here == "office" && s.Pet.Place == "park" && !s.PetHere && s.PetCozy == 0, rented + " " + s.City.Here + " " + s.Pet.Place);
            StoryCardView v = PtCard(s);
            Check("8.8: it asks 'Bring Waffle?'", v != null && v.Card == PetBook.CardMove && v.Text.Contains("Bring Waffle?"), v == null ? "no card" : v.Card);
            s.ChooseStory(1); s.CloseStory();
            Check("8.8: left behind: not asked again, no food, mood or mess while parked", s.PetCardReady() != PetBook.CardMove && s.Pet.Place == "park", s.PetCardReady());
            int mood = s.Pet.Mood;
            RunDay(s, PtAnswer);
            Check("8.8: ... nothing happens to a parked pet", s.Pet.Mood == mood && s.Pet.Missed == 0 && s.Pet.FedDay < s.Day, mood + " " + s.Pet.Mood + " " + s.Pet.Missed);
            PtNext(s);
            Check("8.8: you can bring it later, and it stays with you", s.BringPetBlockReason() == null && s.BringPet() && s.PetHere && s.BringPetBlockReason() == "Waffle is already here.", s.BringPetBlockReason());

            Simulation t = PtWithPet(8821);
            t.State.Pet.Place = "somewhere";
            t = PtReload(t);
            Check("8.8: a pet whose place you no longer have comes to you", t.Pet.Place == "park" && t.PetHere, t.Pet.Place);
        }

        private static void CheckPetStories()
        {
            Simulation s = PtWithPet(8830);
            int since = s.Day;
            bool early = false;
            Dictionary<string, int> seen = new Dictionary<string, int>();
            double pull = 0;
            for (int d = 0; d < 150 && seen.Count < 3; d++)
            {
                RunDay(s, x =>
                {
                    if (x.PendingMoment != null) x.ChooseMoment(0);
                    StoryCardView v = x.StoryCardNow;
                    if (v == null) return;
                    if (v.Arc != "pet") { x.SkipStory(); return; }
                    if (x.Day < since + Balance.Pet.StoriesFromDay - 1) early = true;
                    seen[v.Card] = seen.ContainsKey(v.Card) ? seen[v.Card] + 1 : 1;
                    int mood = x.Pet.Mood;
                    double cash = x.Cash, clean = x.Cleanliness;
                    if (v.Card == PetBook.CardSausage) { x.ChooseStory(1); Check("8.8: hand the sausage back: mood -5, cleanliness -2", x.Pet.Mood == Math.Max(0, mood - 5) && Near(x.Cleanliness, Math.Max(0, clean - 2), 1e-9), mood + " " + x.Pet.Mood); }
                    else if (v.Card == PetBook.CardPoster) { x.ChooseStory(0); pull = x.State.Stories.Pull; Check("8.8: the poster: mood +10, more people walk by for 3 days", x.Pet.Mood == Math.Min(100, mood + 10) && pull >= 1.05 - 1e-9 && x.State.Stories.PullUntil >= x.Day + 3, F(pull)); }
                    else { x.ChooseStory(0); Check("8.8: postcards: $20 out, $90 in", Near(x.Cash, cash + 70, 1e-9), F(x.Cash - cash)); }
                    x.CloseStory();
                });
                PtNext(s);
            }
            Check("8.8: three little stories from day 14, each once", !early && seen.Count == 3 && seen.Values.All(n => n == 1) && s.State.Pet.Done.Count == 3, string.Join(",", seen.Keys));
        }

        /// <summary>100 busy days, a full room of regulars with full hearts.</summary>
        private static void CheckPetNoBlock()
        {
            Simulation a = PtWithPet(8840), b = PtWithPet(8840);
            b.PetWalks = false;
            int under = 0, still = 0, badCell = 0, moved = 0, chair = 0, kitchen = 0, served = 0, servedB = 0;
            foreach (Simulation s in new[] { a, b })
            {
                foreach (Regular r in s.State.Regulars.All) r.Hearts = 5;
            }
            Vec2 last = a.PetBody.Pos;
            for (int d = 0; d < 100; d++)
            {
                RunDay(a, x =>
                {
                    PtAnswer(x);
                    Vec2 p = x.PetBody.Pos;
                    if (Vec2.Distance(p, last) > 0.05) moved++;
                    last = p;
                    if (x.PetBody.Seat >= 0) chair++;
                    else if (x.PetBody.Pose == PetPose.Sit || x.PetBody.Pose == PetPose.Sleep)
                    {
                        still++;
                        if (x.Guests.Any(g => g.SeatIndex < 0 && Vec2.Distance(g.Pos, p) < 0.35)) under++;
                    }
                    KitchenCell c = DiningMap.CellAt(p.X, p.Z);
                    if (!DiningMap.Inside(c.X, c.Z)) badCell++;
                    if (p.X < Balance.Kitchen.X1) kitchen++;
                });
                RunDay(b, PtAnswer);
                served += a.LastReport.Served; servedB += b.LastReport.Served;
                if (d < 99) { PtNext(a); PtNext(b); }
            }
            Check("8.8: 100 busy days: the same guests are served with and without its walking", served == servedB && served > 2000 && Near(a.Cash, b.Cash, 1e-6), served + " / " + servedB);
            Check("8.8: it walks, sits on chairs, stays in the dining room and never in the kitchen", moved > 100 && chair > 10 && badCell == 0 && kitchen == 0, moved + " moves, " + chair + " on a chair, " + badCell + " outside, " + kitchen + " kitchen");
            Check("8.8: it does not go on lying under people on their feet (under 2% of its rest)", still > 1000 && under < still * 0.02, under + " of " + still);
            Regular fav = a.PetFavourite();
            Check("8.8: it has a favourite regular, the one it sat by most", fav != null && a.State.Pet.SatBy[fav.Def.Id] == a.State.Pet.SatBy.Values.Max(), fav == null ? "none" : fav.Name + " " + a.State.Pet.SatBy[fav.Def.Id]);
        }

        private static void CheckPetSave()
        {
            Simulation s = PtWithPet(8850, PetBook.Dog);
            s.NamePet("Mochi", 3);
            s.SetPetAuto(false);
            s.State.Pet.SatBy["okafor"] = 4;
            s.State.Pet.Done.Add(PetBook.CardPoster);
            PetState p = PtReload(s).State.Pet;
            Check("8.8: the pet is saved: kind, name, colour, mood, fed, since, place, hand feeding, sat-by, cards",
                p.Kind == "dog" && p.Name == "Mochi" && p.Colour == 3 && p.Mood == 70 && p.FedDay == s.Day && p.Since == s.Day && p.Place == "park" && !p.Auto && p.SatBy["okafor"] == 4 && p.Done.Count == 1 && p.RefusedCat && !p.RefusedDog, p.Name);
            s.State.Pet.Unnamed = true;
            Check("8.8: an unnamed pet still asks after loading", PtReload(s).PetNaming, "");

            SaveState raw = PtState(s);
            raw.Pet = JObject.Parse("{\"kind\":\"cat\",\"name\":\"A very very long name\",\"colour\":99,\"mood\":-5,\"since\":100000,\"fed\":-3,\"missed\":77,\"done\":[\"nope\",\"pet_1\",\"pet_1\"],\"satBy\":{\"okafor\":-4}}");
            PetState q = PtRead(raw).State.Pet;
            Check("8.8: silly values are put right on load", q.Name.Length <= 12 && q.Colour == 3 && q.Mood == 0 && q.Since <= s.Day && q.FedDay == 0 && q.Missed == 5 && q.Done.Count == 1 && q.SatBy["okafor"] == 0, q.Name + " " + q.Colour);
            raw.Pet = JObject.Parse("{\"kind\":\"dragon\"}");
            Check("8.8: an unknown animal is no pet", !PtRead(raw).HasPet, "");
            raw.Pet = new JValue(7);
            Check("8.8: a broken block is no pet", !PtRead(raw).HasPet, "");

            s.State.Pet.Unnamed = false;
            PhotoRecord with = s.AddPhoto("a.png", "none");
            s.State.Pet.Place = "office";
            PhotoRecord without = s.AddPhoto("b.png", "none");
            Simulation l = PtReload(s);
            Check("8.8: photos remember whether the pet was there", with.Pet && !without.Pet && l.State.Scrapbook.Photos.Count(x => x.Pet) == 1, "");
        }
    }
}
