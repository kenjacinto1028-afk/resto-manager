using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>What a guest is doing right now. The view uses this to colour the capsule.</summary>
    public enum GuestState
    {
        Walking,         // strolling along the sidewalk, may decide to stop
        ToQueue,         // walking to a spot in the line
        Queued,          // standing in line
        Ordering,        // at the window: order, cook, drink, hand-off
        ToSeat,          // walking to a free seat
        EatingAtSeat,
        ToStandSpot,     // walking to a standing spot nearby
        EatingStanding,
        Leaving,         // walking off the street (possibly still "eating" to go)
        ToRival,         // crossing the road to the rival stand (RULES §13)
        AtRival,         // buying at the rival stand
        Lingering,       // finished eating at a seat but staying a while (RULES §15)
        ToInspect,       // the health inspector walking up to the stand (step 2.5)
        Inspecting,      // the health inspector standing by the stand with a clipboard (step 2.5)
        ToWindow2,       // step 3.4: left the line and walking to window 2
        WaitingForTable, // step 3.4: with the group at the restaurant door, waiting for a table big enough
        SeatedWaiting    // step 3.4: sitting at a table waiting for the waiter (to take the order, then to bring the food)
    }

    /// <summary>What a seated guest is doing for show (step 1.5, spec 1.5-seated-moments.md). Looks only: never changes how the game plays.</summary>
    public enum SeatActivity
    {
        Eat, Chat, Laugh, ReadPaper, Photo, FeedPigeon, PlayCards, ShareFries, ShakeUmbrella
    }

    /// <summary>What a guest ordered: which food and which drink.</summary>
    public sealed class Order
    {
        public bool Dog;
        public bool Burger;
        public bool Fries;
        /// <summary>Id of the drink ("soda", "lemonade", "coffee", "iced_coffee", "cocoa"), or null for no drink.</summary>
        public string Drink;
        /// <summary>Soda is the drink (kept as a switch so older code keeps working).</summary>
        public bool Soda
        {
            get { return Drink == Catalog.Soda; }
            set { if (value) Drink = Catalog.Soda; else if (Drink == Catalog.Soda) Drink = null; }
        }
        /// <summary>Lemonade is the drink.</summary>
        public bool Lemon
        {
            get { return Drink == Catalog.Lemonade; }
            set { if (value) Drink = Catalog.Lemonade; else if (Drink == Catalog.Lemonade) Drink = null; }
        }
        public bool Cocoa { get { return Drink == Catalog.Cocoa; } }
        public bool Coffee { get { return Drink == Catalog.Coffee; } }
        public bool IcedCoffee { get { return Drink == Catalog.IcedCoffee; } }
        /// <summary>The hot dog is the day-old chili dog special (RULES §15).</summary>
        public bool Chili;
        /// <summary>The fries are the day-old loaded fries special (RULES §15).</summary>
        public bool Loaded;
        /// <summary>The fries are spring herb fries (step 1.2, spring only).</summary>
        public bool Herb;
        /// <summary>This food came out of the warmer (RULES §8), so it is served almost instantly.</summary>
        public bool DogPre;
        public bool BurgerPre;
        public bool FriesPre;
        /// <summary>Step 3.7: an Italian or Mexican order: the main dish id (null = the classic order), how many (tacos: 2-3), a side and a dessert.</summary>
        public string Dish;
        public int DishCount = 1;
        public string Side;
        public string Dessert;
        /// <summary>Step 5B.3: the kids' plate (an item id) for the kid at a table, or the extra plate of a family at the counter.</summary>
        public string Kids;
        public bool KidsPre;   // it came out of the warmer
        internal OwnDish OwnMain, OwnKids;   // step 6.14: the own dish behind Dish or Kids

        /// <summary>The machines the new dishes are made on, each once (step 3.7).</summary>
        public List<string> DishMachines()
        {
            List<string> l = new List<string>();
            string[] ids = { Dish, Side, Dessert, Kids };
            for (int i = 0; i < ids.Length; i++)
            {
                MenuItemDef d = ids[i] != null ? Catalog.Item(ids[i]) : null;
                if (d != null && d.Machine != null && !l.Contains(d.Machine)) l.Add(d.Machine);
            }
            return l;
        }

        /// <summary>The lower-case word for a drink in a speech bubble.</summary>
        public static string DrinkWord(string drinkId)
        {
            switch (drinkId)
            {
                case Catalog.Cocoa: return "hot cocoa";
                case Catalog.IcedCoffee: return "iced coffee";
                case Catalog.BerryTea: return "berry iced tea";
                case Catalog.PumpkinLemonade: return "pumpkin lemonade";
                case Catalog.PeppermintCocoa: return "peppermint cocoa";
                default:   // "soda", "lemonade", "coffee", "jasmine tea", "mango lassi"...: the catalogue name, never the raw id
                    MenuItemDef d = Catalog.Item(drinkId);
                    return d == null ? drinkId : d.Name.ToLowerInvariant();
            }
        }

        public int FoodCount { get { return (Dog ? 1 : 0) + (Burger ? 1 : 0) + (Fries ? 1 : 0) + (Dish != null ? 1 : 0) + (Side != null ? 1 : 0) + (Dessert != null ? 1 : 0) + (Kids != null ? 1 : 0); } }

        /// <summary>Text for a speech bubble, e.g. "Hot dog + fries + soda".</summary>
        public string Text
        {
            get
            {
                List<string> parts = new List<string>();
                if (Dog) parts.Add(Chili ? "Chili dog" : "Hot dog");
                if (Burger) parts.Add("Cheeseburger");
                if (Fries) parts.Add(Herb ? (Dog || Burger ? "herb fries" : "Herb fries") : Loaded ? (Dog || Burger ? "loaded fries" : "Loaded fries") : (Dog || Burger ? "fries" : "Fries"));
                if (Dish != null) parts.Add(Dish == Catalog.Tacos ? DishCount + (DishCount == 1 ? " taco" : " tacos") : OwnMain != null ? OwnMain.Name : Catalog.Item(Dish).Name);
                if (Side != null) parts.Add(Catalog.Item(Side).Name.ToLowerInvariant());
                if (Dessert != null) parts.Add(Catalog.Item(Dessert).Name.ToLowerInvariant());
                if (Kids != null) parts.Add(parts.Count == 0 ? "Kids' plate" : "kids' plate");   // step 5B.3
                if (Drink != null) parts.Add(DrinkWord(Drink));
                return string.Join(" + ", parts.ToArray());
            }
        }
    }

    /// <summary>
    /// One passerby / customer. The view reads Id, State, Pos, Bubble (and Look for a colour variety).
    /// Everything else is private bookkeeping of the simulation: do not change anything from the view.
    /// </summary>
    public sealed class Guest
    {
        /// <summary>Unique number, never reused during a day. Use it to match a capsule to a guest.</summary>
        public int Id { get; internal set; }
        internal JumpInOrder Jump;   // step 11.1: your timing games on this guest's order (null = none)
        public GuestState State { get; internal set; }
        /// <summary>Ground position in metres (x east, z south).</summary>
        public Vec2 Pos { get; internal set; }
        /// <summary>Speech bubble text, or null/empty when the guest says nothing.</summary>
        public string Bubble { get; internal set; }
        /// <summary>A number 0..1 for picking a clothes colour, so guests do not all look the same.</summary>
        public double Look { get; internal set; }
        /// <summary>The direction the guest is facing (unit-ish vector), for turning the capsule.</summary>
        public Vec2 Heading { get; internal set; }
        /// <summary>1-5 once the guest has rated the visit, else 0.</summary>
        public int RatingGiven { get; internal set; }

        /// <summary>Set when this guest is one of the five regulars (RULES §12), else null.</summary>
        public Regular Regular { get; internal set; }
        /// <summary>True for a regular (met or not). The view can show a wave button over them.</summary>
        public bool IsRegular { get { return Regular != null; } }
        /// <summary>The name to show above the guest: a regular's name once you have met them, otherwise null.</summary>
        public string Name { get { return IsInspector ? "Health inspector" : IsCritic ? (CriticName != null ? "Food critic · " + CriticName : "Food critic") : (Regular != null && Regular.Met ? Regular.Name : null); } }
        /// <summary>The day-1 food critic from The Daily Bite (RULES §14).</summary>
        public bool IsCritic { get; internal set; }
        /// <summary>Step 4.4: the street critic's name (null for the day-1 critic).</summary>
        public string CriticName { get; internal set; }
        /// <summary>The health inspector (step 2.5): never queues or orders.</summary>
        public bool IsInspector { get; internal set; }
        /// <summary>The player has greeted this regular during this visit.</summary>
        public bool Greeted { get; internal set; }
        /// <summary>The whole usual came out of the warmer (RULES §12, +0.6 rating).</summary>
        public bool UsualReady { get; internal set; }
        /// <summary>Step 4.5b: nothing on this street regular's list could be sold, so they ordered like a stranger.</summary>
        public bool OffList { get; internal set; }
        /// <summary>The regular is sitting in their favourite seat (+0.2 rating).</summary>
        public bool OwnSeat { get; internal set; }
        /// <summary>Their taste in decor: "modern", "rustic" or "cute" (step 3.1). Decor of that style counts x1.5 for their rating.</summary>
        public string Taste { get; internal set; }
        /// <summary>Carries an umbrella (65% of people who arrive while it rains).</summary>
        public bool Umbrella { get; internal set; }
        /// <summary>Step 9.1, looks only: share of their patience left while they wait to order, for a table or at the table (0..1), else -1.</summary>
        public double PatienceShare
        {
            get
            {
                if (Group != null && (State == GuestState.WaitingForTable || State == GuestState.SeatedWaiting)) return Group.WaitShare < 0 ? 1.0 : System.Math.Min(1.0, Group.WaitShare);   // step 12.3
                bool waiting = State == GuestState.ToQueue || State == GuestState.Queued;
                return waiting && MaxPatience > 0 ? PatienceLeft / MaxPatience : -1.0;
            }
        }
        /// <summary>Step 9.1, looks only: walking off with food they have not finished yet.</summary>
        public bool EatingToGo { get { return ToGo && State == GuestState.Leaving && EatTimer > 0 && Order != null; } }
        /// <summary>What they are doing while lingering ("Reading a book", "Waiting out the rain"...), else null.</summary>
        public string LingerText { get; internal set; }
        /// <summary>Mrs. Okafor reading the morning paper at her table.</summary>
        public bool ReadingPaper { get; internal set; }
        /// <summary>Ducked in from a rain shower.</summary>
        public bool DuckedIn { get; internal set; }
        /// <summary>Step 5B.3: this guest's need ("vegan", "family"...), or null.</summary>
        public string Need { get; internal set; }
        /// <summary>Step 5B.3: the child of a family: drawn small, never rates.</summary>
        public bool IsKid { get; internal set; }
        internal bool Mistake;   // step 5B.3: the allergy was not respected

        // step 6.11: why they gave their stars (null until they rate), the unrounded score, and "went to the rival"
        internal List<RatingReason> Why;
        internal double RawScore;
        internal bool WentAcross;
        public IReadOnlyList<RatingReason> Reasons { get { return Why; } }

        /// <summary>What a seated guest is doing right now (view state, not saved). Eat when not seated.</summary>
        public SeatActivity Activity
        {
            get { return SeatIndex >= 0 && (State == GuestState.EatingAtSeat || State == GuestState.Lingering) ? _activity : SeatActivity.Eat; }
            internal set { _activity = value; }
        }
        private SeatActivity _activity;
        /// <summary>Sim seconds left before the activity may change.</summary>
        public double ActivityTimer { get; internal set; }

        /// <summary>True if the order includes a soda (the view plays a pop sound when it is served).</summary>
        public bool OrderedSoda { get { return Order != null && Order.Soda; } }

        /// <summary>Step 6.2, looks only: the menu item ids of this guest's order (food first, the drink last), added to <paramref name="ids"/>.</summary>
        public void DishIds(List<string> ids)
        {
            if (Order == null) return;
            if (Order.Dish != null) ids.Add(Order.Dish);
            if (Order.Burger) ids.Add(Catalog.Burger);
            if (Order.Dog) ids.Add(Catalog.HotDog);
            if (Order.Fries) ids.Add(Order.Herb ? Catalog.HerbFries : Catalog.Fries);
            if (Order.Side != null) ids.Add(Order.Side);
            if (Order.Kids != null) ids.Add(Order.Kids);
            if (Order.Dessert != null) ids.Add(Order.Dessert);
            if (Order.Drink != null) ids.Add(Order.Drink);
        }

        internal int Dir;                 // +1 walking east, -1 west
        internal double Speed;
        internal List<Vec2> Path = new List<Vec2>();
        internal double BubbleTimer;
        internal double PatienceLeft;
        internal double Waited;           // seconds in line + ordering
        internal bool Decided;
        internal bool SawSign;
        internal bool Noticed;
        internal int Slot;
        internal bool AtSlot;
        internal Order Order;
        internal double Quality = Balance.Rating.FoodQualityFallback;
        internal string SubFrom;          // "dog" or "burger" if they took their second choice
        internal bool DrinkSub;
        internal Employee Server;
        /// <summary>Step 2.1: a burned-out person got this order wrong (rating -1).</summary>
        internal bool WrongOrder;
        /// <summary>Menu pack 6: the order holds a Hot dish, and this guest finds it too hot.</summary>
        internal bool HotFood, TooHot;
        /// <summary>Step 2.2: the combo this guest bought (null = none), the price taken for it, and a free meal on the stamp card.</summary>
        internal Combo Combo;
        internal double ComboPrice;
        internal bool Free;
        /// <summary>Step 2.2 review: the stamp card was on when the order was taken (a visit counts for the card only then).</summary>
        internal bool OnCard;
        public bool IsComboBuyer { get { return Combo != null; } }
        public bool IsFreeMeal { get { return Free; } }
        internal int SeatIndex = -1;
        internal bool PrivateSeat;        // step 5.4b: sat down in a private room (kept after they stand up, for the rating)
        /// <summary>Which seat the guest has (index into <see cref="Simulation.Seats"/>), or -1. For the view.</summary>
        public int Seat { get { return SeatIndex; } }
        internal double EatTimer;
        internal bool Rated;
        internal bool ToGo;
        /// <summary>Some of the food had sat too long in the warmer ("Tasted like it sat in a warmer").</summary>
        internal bool Stale;
        internal double MenuBill;         // the whole order at menu prices, also when the meal was free (for the tip)
        internal double FoodPaid;         // food part of the bill (for the price rating)
        internal double FoodFair;         // fair price of the same food
        internal double LingerTimer;      // seconds left at the table
        internal double ExtraAt = -1;     // when LingerTimer drops below this they may buy one more soda (-1 = done)
        internal bool RainLinger;         // started lingering because of the rain
        internal double SatFor;           // seconds seated (step 1.5)
        internal bool ActInit;            // the sit-down activity was picked
        internal GuestState ActState;     // state when the activity was last picked
        internal double MaxPatience;      // patience when they joined (for the guest card)
        // ---- step 3.4 ----
        internal double SlotSince;        // sim time when they reached their slot in the line (a window picks the longer wait, a counter guest or a ticket)
        internal bool OnTicket;           // this guest's order is a ticket in the kitchen (table service)
        internal double TicketAt;         // sim time the ticket reached the pass (set when the waiter hands it in); the oldest is cooked first
        internal bool TicketReady;        // the food is ready at the pass
        internal int TicketLane;          // which window cooked it
        internal TableGroup Group;        // the group this guest belongs to (table service), or null
        internal bool TakeAway;           // decided to take away when table service was on: no seat after the order
        internal bool Quick;              // served within a minute of ordering at the table (rating bonus)
        // ---- step 4.3: a delivery order (never on the street, never in the guest list) ----
        internal bool Delivery;
        internal double DeliveryInMinute;     // clock minute the order arrived
        internal double PackedAtMinute = -1;  // clock minute the bag was packed (-1 = not yet)
        internal double CourierAt;            // clock minute the courier reaches the door
        /// <summary>The group this guest came with (step 3.4), or null when alone / at the counter. For the view.</summary>
        public int GroupId { get { return Group == null ? 0 : Group.Id; } }
        public int GroupSize { get { return Group == null ? 1 : Group.Members.Count; } }
    }
}
