using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 8.8 (spec docs/specs/8.8-cafe-pet.md): a cat or a dog moves in. Its own dice only; a game without a pet plays exactly as before.
    /// Its cards use the same one-a-day slot as the story cards.
    /// </summary>
    public sealed partial class Simulation
    {
        public PetState Pet { get { return State.Pet; } }
        /// <summary>Where it is and what it does, for the view.</summary>
        public readonly PetBrain PetBody = new PetBrain();
        /// <summary>The checks switch the walking off to show that no rule depends on it.</summary>
        public bool PetWalks = true;

        public bool PetsOn { get { return !State.Mode.IsChallenge; } }
        public bool HasPet { get { return PetsOn && Pet.Has; } }
        /// <summary>The pet is in the restaurant you are working in.</summary>
        public bool PetHere { get { return HasPet && AtRestaurant && Pet.Place == City.Here; } }
        /// <summary>Here, fed and in a good mood: only then does it help.</summary>
        public bool PetHappy { get { return PetHere && Pet.Mood >= Balance.Pet.HappyFrom && Pet.Missed == 0; } }
        public bool PetFedToday { get { return Pet.FedDay == State.Day; } }
        public double PetCozy { get { return PetHappy ? Balance.Pet.Cozy : 0.0; } }
        public string PetName { get { return Pet.Name; } }
        /// <summary>It has just moved in: waiting for a name and a colour.</summary>
        public bool PetNaming { get { return HasPet && Pet.Unnamed && StoryCardNow == null; } }
        /// <summary>The pet may turn up (for the Pet page): you have had a restaurant.</summary>
        public bool PetPageOn { get { return PetsOn && (Pet.Has || Pet.RefusedCat || Pet.RefusedDog || City.HasLease || State.Mode.IsSandbox); } }

        // live, set every morning
        private int _petGuestSeen, _petSitGuest, _petCrowd;
        private bool _petGreeted, _petNewsTonight;
        private string _petToday = "";   // the little story that may come today

        private uint PetSeed(uint salt) { unchecked { return State.Rng.State ^ (uint)(State.Day * 2654435761u) ^ salt; } }

        // ---------- the morning ----------

        /// <summary>Before the save snapshot: where it lives, and whether a little story is due today (own dice, so a reload agrees).</summary>
        private void PetMorning()
        {
            _petSitGuest = 0; _petCrowd = 0; _petGreeted = false; _petNewsTonight = false; _petToday = "";
            _petGuestSeen = 0;
            if (!HasPet) return;
            if (Pet.Place != "" && City.Rented != Pet.Place && State.Sites.Find(Pet.Place) == null) Pet.Place = "";   // that place is no longer yours
            if (Pet.Place == "" && AtRestaurant) Pet.Place = City.Here;
            if (State.Day - Pet.Since + 1 < Balance.Pet.StoriesFromDay) return;
            Rng dice = new Rng(PetSeed(0x7E77A11u));
            if (!dice.Chance(Balance.Pet.StoryChance)) return;
            List<string> left = new List<string>();
            foreach (string id in PetBook.LittleCards) if (!Pet.Done.Contains(id)) left.Add(id);
            if (left.Count > 0) _petToday = left[dice.Int(0, left.Count - 1)];
        }

        /// <summary>After the save snapshot: the hair it leaves (redone when the morning is loaded again).</summary>
        private void PetDayStart()
        {
            if (PetHere) AddClean(-(Pet.Kind == PetBook.Dog ? Balance.Pet.DogMess : Balance.Pet.CatMess));
            if (PetHere && PetWalks) { PetRoom room = SeeRoom(); PetBody.Reset(PetSeed(0x9A75u), room); if (PetFedToday || Pet.Auto) PetBody.Eat(); }
        }

        private PlacedItem PetBasketPlaced()
        {
            List<PlacedItem> items = State.Furniture.Items;
            for (int i = 0; i < items.Count; i++) if (items[i].Id == Catalog.FurnPetBasket) return items[i];
            return null;
        }

        private PetRoom SeeRoom()
        {
            PlacedItem basket = PetBasketPlaced();
            PetRoom room = new PetRoom { Floor = _dining, Dog = Pet.Kind == PetBook.Dog, Unwell = !PetHappy, Seats = _seatPositions, Taken = _seatTaken };
            if (basket != null) { room.HasBasket = true; room.Basket = new Vec2(basket.X, basket.Z); }
            for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].SeatIndex < 0) room.People.Add(GuestList[i].Pos);
            for (int i = 0; i < _waiters.Count; i++) room.People.Add(_waiters[i].Pos);
            return room;
        }

        private void TickPet(double dt)
        {
            if (!PetHere) return;
            int inside = QueueList.Count;
            for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].SeatIndex >= 0) inside++;
            _petCrowd = Math.Max(_petCrowd, inside);
            if (!PetWalks) return;
            PetRoom room = SeeRoom();
            if (QueueList.Count > 0 && QueueList[QueueList.Count - 1].Id > _petGuestSeen)
            {
                _petGuestSeen = QueueList[QueueList.Count - 1].Id;
                room.Door = true;
                room.FirstGuest = !_petGreeted;
                _petGreeted = true;
            }
            if (_petSitGuest != 0)
                for (int i = 0; i < GuestList.Count; i++)
                    if (GuestList[i].Id == _petSitGuest && GuestList[i].State == GuestState.EatingAtSeat) room.FavouriteSeat = GuestList[i].SeatIndex;
            PetBody.Tick(dt, room);
        }

        /// <summary>A guest sat down to eat: the pet may choose to sit by a good friend of the house.</summary>
        internal void PetSeated(Guest g)
        {
            if (g.Regular == null || g.Regular.Hearts < Balance.Pet.SitHearts || g.SeatIndex < 0 || !PetHappy) return;
            if (!new Rng(PetSeed((uint)g.Id * 40503u)).Chance(Balance.Pet.SitChance)) return;
            _petSitGuest = g.Id;
            string id = g.Regular.Def.Id;
            int n;
            Pet.SatBy.TryGetValue(id, out n);
            Pet.SatBy[id] = n + 1;
        }

        /// <summary>The regular it has sat by most, or null.</summary>
        public Regular PetFavourite()
        {
            string best = null;
            foreach (KeyValuePair<string, int> kv in Pet.SatBy) if (kv.Value > 0 && (best == null || kv.Value > Pet.SatBy[best])) best = kv.Key;
            return best == null ? null : State.Regulars.Get(best);
        }

        // ---------- what it does for the café ----------

        internal double PetRatingBonus(Guest g, List<RatingReason> why = null)
        {
            if (!PetHappy) return 0.0;
            double b = Because(why, Balance.Pet.Rating, "The café pet");
            if (g.Regular != null) b += Because(why, Balance.Pet.RegularRating, "Saying hello to " + Pet.Name);
            return b;
        }

        internal double PetStayFactor { get { return PetHappy ? Balance.Pet.StayFactor : 1.0; } }

        /// <summary>The inspector does not like an animal in the kitchen. It never walks there; only a basket put there would count.</summary>
        public bool PetInKitchen
        {
            get
            {
                PlacedItem b = PetHere ? PetBasketPlaced() : null;
                return b != null && b.X < Balance.Kitchen.X1 && b.Z >= Balance.Kitchen.Z0 && b.Z < Balance.Kitchen.Z1;
            }
        }

        // ---------- you and the pet ----------

        public string PetItBlockReason()
        {
            if (!HasPet) return "You have no pet.";
            if (!PetHere) return Pet.Name + " is not here.";
            return Pet.PettedDay == State.Day ? Pet.Name + " has had a good fuss today." : null;
        }

        public bool PetIt()
        {
            if (PetItBlockReason() != null) return false;
            Pet.PettedDay = State.Day;
            Pet.Mood = Math.Min(100, Pet.Mood + Balance.Pet.PetMood);
            return true;
        }

        public string FeedPetBlockReason()
        {
            if (!HasPet) return "You have no pet.";
            if (!PetHere) return Pet.Name + " is not here.";
            if (Pet.Auto) return "Food is automatic.";
            if (PetFedToday) return Pet.Name + " has eaten today.";
            return State.Wallet.CanAfford(Balance.Pet.HandFood) ? null : "Not enough cash.";
        }

        public bool FeedPet()
        {
            if (FeedPetBlockReason() != null) return false;
            Spend(Balance.Pet.HandFood);
            Pet.FedDay = State.Day;
            Pet.Missed = 0;
            PetBody.Eat();
            return true;
        }

        public void SetPetAuto(bool on) { if (HasPet) Pet.Auto = on; }

        public void RenamePet(string name)
        {
            string s = PetState.Short(name);
            if (HasPet && s.Length > 0) Pet.Name = s;
        }

        /// <summary>The naming card's "Done".</summary>
        public void NamePet(string name, int colour)
        {
            if (!HasPet) return;
            RenamePet(name);
            Pet.Colour = Math.Max(0, Math.Min(PetBook.Colours(Pet.Kind).Length - 1, colour));
            Pet.Unnamed = false;
        }

        /// <summary>"Get a pet" on the Pet page: after you have said no once (in the sandbox, any time).</summary>
        public string GetPetBlockReason()
        {
            if (!PetsOn) return "No pets in a challenge.";
            if (Pet.Has) return "One pet is enough.";
            if (!Pet.RefusedCat && !Pet.RefusedDog && !State.Mode.IsSandbox) return "Nobody has turned up yet.";
            if (!AtRestaurant) return "Only at a restaurant.";
            return State.Wallet.CanAfford(Balance.Pet.GetPrice) ? null : "Not enough cash.";
        }

        public bool GetPet(string kind)
        {
            if (GetPetBlockReason() != null || (kind != PetBook.Cat && kind != PetBook.Dog)) return false;
            Spend(Balance.Pet.GetPrice);
            Adopt(kind);
            return true;
        }

        private void Adopt(string kind)
        {
            bool noCat = Pet.RefusedCat, noDog = Pet.RefusedDog;
            Pet.Clear();
            Pet.RefusedCat = noCat; Pet.RefusedDog = noDog;
            Pet.Kind = kind;
            Pet.Name = PetBook.Names[new Rng(PetSeed(0x4A11u)).Int(0, PetBook.Names.Length - 1)];
            Pet.Since = State.Day;
            Pet.FedDay = State.Day;
            Pet.Place = AtRestaurant ? City.Here : "";
            Pet.Unnamed = true;
            if (PetHere && PetWalks) PetBody.Reset(PetSeed(0x9A75u), SeeRoom());
        }

        public string BringPetBlockReason()
        {
            if (!HasPet) return "You have no pet.";
            if (!AtRestaurant) return Pet.Name + " stays at home while you are at the stand or on the truck.";
            return Pet.Place == City.Here ? Pet.Name + " is already here." : null;
        }

        public bool BringPet()
        {
            if (BringPetBlockReason() != null) return false;
            Pet.Place = City.Here;
            Pet.Asked = "";
            if (PetWalks) PetBody.Reset(PetSeed(0x9A75u), SeeRoom());
            return true;
        }

        // ---------- the cards ----------

        /// <summary>The pet card that would come up at a quiet moment now, or null.</summary>
        public string PetCardReady()
        {
            if (!PetsOn || !Rules.Stories || !AtRestaurant) return null;
            for (int i = 0; i < GuestList.Count; i++) if (GuestList[i].IsInspector) return null;
            if (Pet.Has && Pet.Place != "" && Pet.Place != City.Here && Pet.Asked != City.Here) return PetBook.CardMove;
            if (Stories.LastDay >= State.Day) return null;   // one card a day
            if (!Pet.Has)
            {
                if (City.NightsRented == 0 || Holiday != null) return null;
                if (!Pet.RefusedCat && State.Moments2.CatFed >= Balance.Moments2.CatLivesHereAfter && Rested(PetBook.CardCat)) return PetBook.CardCat;
                if (!Pet.RefusedDog && State.UnlockChapters >= Balance.Pet.DogChapters && (BestFriend("walter") || BestFriend("okafor")) && Rested(PetBook.CardDog)) return PetBook.CardDog;
                return null;
            }
            return PetHere && _petToday != "" && !Pet.Done.Contains(_petToday) && Rested(_petToday) ? _petToday : null;
        }

        private bool BestFriend(string id)
        {
            Regular r = State.Regulars.Get(id);
            return r != null && r.Hearts >= Balance.Pet.DogHearts;
        }

        private bool Rested(string card)
        {
            int day;
            return !Pet.Snoozed.TryGetValue(card, out day) || State.Day >= day + Balance.Stories.SnoozeDays;
        }

        private bool OpenPetCard()
        {
            string id = PetCardReady();
            if (id == null) return false;
            PetCard c = PetBook.Card(id);
            if (id != PetBook.CardMove) Stories.LastDay = State.Day;
            Pet.Snoozed.Remove(id);
            StoryCardView v = new StoryCardView { Card = id, Arc = "pet", Who = "pet", Title = Named(c.Title), Text = Named(c.Text) };
            for (int i = 0; i < c.Labels.Length; i++)
            {
                double cost = PetCost(id, i);
                v.Options.Add(new MomentOption { Label = Named(c.Labels[i]), Detail = Named(c.Details[i]), DisabledReason = cost > 0 && !State.Wallet.CanAfford(cost) ? "Not enough cash." : null });
            }
            StoryCardNow = v;
            return true;
        }

        private string Named(string text) { return text.Replace("{0}", Pet.Name); }

        private static double PetCost(string card, int option)
        {
            if (option != 0) return 0.0;
            if (card == PetBook.CardCat || card == PetBook.CardDog) return Balance.Pet.WelcomePrice;
            return card == PetBook.CardWindow ? Balance.Pet.PostcardCost : 0.0;
        }

        private bool ChoosePet(StoryCardView v, int index)
        {
            PetCard c = PetBook.Card(v.Card);
            double cost = PetCost(v.Card, index);
            string name = Pet.Name;
            if (cost > 0) Spend(cost);
            switch (v.Card)
            {
                case PetBook.CardCat: if (index == 0) Adopt(PetBook.Cat); else Pet.RefusedCat = true; break;
                case PetBook.CardDog: if (index == 0) Adopt(PetBook.Dog); else Pet.RefusedDog = true; break;
                case PetBook.CardMove: if (index == 0) BringPet(); else Pet.Asked = City.Here; break;
                case PetBook.CardSausage:
                    Pet.Mood = Math.Max(0, Math.Min(100, Pet.Mood + (index == 0 ? Balance.Pet.SausageMood : -Balance.Pet.SausageSulk)));
                    if (index == 1) AddClean(-Balance.Pet.SausageMess);
                    break;
                case PetBook.CardPoster:
                    if (index == 0)
                    {
                        Pet.Mood = Math.Min(100, Pet.Mood + Balance.Pet.PosterMood);
                        AddBoost(ref Stories.Pull, ref Stories.PullUntil, Balance.Pet.PosterPull, Balance.Pet.BoostDays);
                    }
                    break;
                case PetBook.CardWindow:
                    if (index == 0) Receive(Balance.Pet.PostcardIncome);
                    else AddBoost(ref Stories.Pull, ref Stories.PullUntil, Balance.Pet.WindowPull, Balance.Pet.BoostDays);
                    break;
            }
            if (Array.IndexOf(PetBook.LittleCards, v.Card) >= 0) Pet.Done.Add(v.Card);
            v.Reply = c.Replies[index].Replace("{0}", name);
            return true;
        }

        // ---------- midnight ----------

        /// <summary>Food, mood and the paper. Nothing happens while it is parked or at home.</summary>
        private void PetMidnight()
        {
            if (!HasPet) return;
            if (!Pet.Announced) { Pet.Announced = true; _petNewsTonight = true; }
            if (!PetHere) return;
            if (Pet.Auto && !PetFedToday && State.Wallet.CanAfford(Balance.Pet.AutoFood)) { Spend(Balance.Pet.AutoFood); Pet.FedDay = State.Day; }
            bool fed = PetFedToday;
            int mood = Pet.Mood + (fed ? Balance.Pet.FedMood : -Balance.Pet.HungryMood);
            if (_petCrowd > Balance.Pet.Crowd) mood -= Balance.Pet.CrowdMood;
            if (PetBasketPlaced() != null) mood += Balance.Pet.BasketMood;
            Pet.Mood = Math.Max(0, Math.Min(100, mood));
            Pet.Missed = fed ? 0 : Pet.Missed + 1;
            if (Pet.Missed >= Balance.Pet.NeighbourAfter)
            {
                Pet.Missed = 0;
                Regular r = State.Regulars.Get("okafor");
                string who = r != null && r.Met ? r.Name : RelativeFirstName();
                Events.RaiseNotice(who + " fed " + Pet.Name + " for you, and left a note: \"Somebody looked hungry. No trouble at all.\"");
            }
        }

        private string RelativeFirstName()
        {
            Employee e = State.Staff.Find(Roster.RelativeId);
            return e != null ? e.Name : "Your relative";
        }

        internal void AddPetStories(List<NewsStory> paper)
        {
            if (!_petNewsTonight) return;
            string place = State.Brand.Set ? State.Brand.Name : "the place";
            paper.Add(new NewsStory { Section = "Around town", Headline = "New management", Text = Pet.Name + " now runs " + place + "." });
        }
    }
}
