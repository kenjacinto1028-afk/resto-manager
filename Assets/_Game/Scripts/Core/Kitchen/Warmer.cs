using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One portion sitting in the warmer: how long it has been there, and what it is worth.</summary>
    public sealed class WarmerItem
    {
        /// <summary>Game minutes since it was cooked.</summary>
        public double Age;
        public double Quality;
        public double Cost;
    }

    /// <summary>
    /// The warmer tray of ONE item (hot dog, burger or fries), plus the player's settings for it
    /// (RULES §8). The settings are saved; the food in the tray is not (the tray is emptied every
    /// closing time, so a morning save never needs it).
    /// </summary>
    public sealed class Tray
    {
        public const string RefillWhenEmpty = "empty";
        public const string RefillTopUp = "top";

        public string ItemId;
        /// <summary>False = "Cook to order" (default). True = "Prep ahead".</summary>
        public bool PrepAhead;
        /// <summary>How many to keep in the warmer (1-8).</summary>
        public int Target;
        /// <summary>"empty" = batch when empty (default); "top" = keep topped up.</summary>
        public string Refill = RefillWhenEmpty;

        /// <summary>True while a batch is being made ("when empty" mode keeps filling until the target, then waits for empty).</summary>
        internal bool Filling = true;
        /// <summary>Seconds spent on the portion being made right now.</summary>
        internal double CookTimer;
        /// <summary>True during this tick if someone is busy making one (for the view).</summary>
        public bool Busy { get; internal set; }

        public readonly List<WarmerItem> Items = new List<WarmerItem>();

        public Tray(string itemId)
        {
            ItemId = itemId;
            Target = itemId == Catalog.Fries ? Balance.Warmer.TargetDefaultFries : Balance.Warmer.TargetDefault;
        }

        public int Count { get { return Items.Count; } }

        /// <summary>Game minutes the food stays fresh (without a Tidy cook).</summary>
        public static double FreshMinutes(string itemId)
        {
            if (itemId == Catalog.Fries) return Balance.Warmer.FreshFriesMinutes;
            if (itemId == Catalog.Burger) return Balance.Warmer.FreshBurgerMinutes;
            return Balance.Warmer.FreshDogMinutes;
        }

        /// <summary>Game minutes after which it is thrown out (without a Tidy cook).</summary>
        public static double TossMinutes(string itemId)
        {
            if (itemId == Catalog.Fries) return Balance.Warmer.TossFriesMinutes;
            if (itemId == Catalog.Burger) return Balance.Warmer.TossBurgerMinutes;
            return Balance.Warmer.TossDogMinutes;
        }

        public static double TidyMinutes(string itemId)
        {
            return itemId == Catalog.Fries ? Balance.Warmer.TidyExtraFriesMinutes : Balance.Warmer.TidyExtraMinutes;
        }

        public static string ItemWord(string itemId, bool plural)
        {
            if (itemId == Catalog.Fries) return plural ? "portions of fries" : "portion of fries";
            if (itemId == Catalog.Burger) return plural ? "burgers" : "burger";
            return plural ? "hot dogs" : "hot dog";
        }
    }

    /// <summary>The three trays of the stand (hot dog, burger, fries).</summary>
    public sealed class Warmer
    {
        public static readonly string[] ItemIds = { Catalog.HotDog, Catalog.Burger, Catalog.Fries };

        private readonly Dictionary<string, Tray> _trays = new Dictionary<string, Tray>();

        public Warmer()
        {
            for (int i = 0; i < ItemIds.Length; i++) _trays[ItemIds[i]] = new Tray(ItemIds[i]);
        }

        public Tray Get(string itemId)
        {
            Tray t;
            return _trays.TryGetValue(itemId, out t) ? t : null;
        }

        public static bool IsWarmerItem(string itemId) { return Array.IndexOf(ItemIds, itemId) >= 0; }

        /// <summary>How many portions wait in the warmer, all three trays together.</summary>
        public int TotalCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < ItemIds.Length; i++) n += _trays[ItemIds[i]].Count;
                return n;
            }
        }

        /// <summary>Empty all trays (a fresh morning).</summary>
        public void ClearFood()
        {
            for (int i = 0; i < ItemIds.Length; i++)
            {
                Tray t = _trays[ItemIds[i]];
                t.Items.Clear();
                t.CookTimer = 0;
                t.Filling = true;
                t.Busy = false;
            }
        }

        public void Save(SaveState s)
        {
            s.Prep.Clear();
            for (int i = 0; i < ItemIds.Length; i++)
            {
                Tray t = _trays[ItemIds[i]];
                s.Prep[t.ItemId] = new PrepSave { PrepAhead = t.PrepAhead, Target = t.Target, Refill = t.Refill };
            }
        }

        public void Load(SaveState s)
        {
            ClearFood();
            foreach (KeyValuePair<string, PrepSave> kv in s.Prep)
            {
                Tray t = Get(kv.Key);
                if (t == null || kv.Value == null) continue;
                t.PrepAhead = kv.Value.PrepAhead;
                t.Target = Math.Max(Balance.Warmer.TargetMin, Math.Min(Balance.Warmer.TargetMax, kv.Value.Target));
                t.Refill = kv.Value.Refill == Tray.RefillTopUp ? Tray.RefillTopUp : Tray.RefillWhenEmpty;
            }
        }
    }

    /// <summary>
    /// The day-old specials board (RULES §15). Hot dogs and fries left in the warmer at closing are
    /// saved and sold the next day as a cheap chili dog / loaded fries. They are served instantly
    /// at quality 3.8. Whatever is unsold at the next closing is thrown out.
    /// </summary>
    public sealed class Specials
    {
        /// <summary>"Turn leftovers into specials" (true, default) or "Throw leftovers out".</summary>
        public bool On = true;
        /// <summary>On the board today.</summary>
        public int Dog;
        public int Fries;
        public double DogCost;
        public double FriesCost;
        public double DogPrice = Balance.Specials.DogPrice;
        public double FriesPrice = Balance.Specials.FriesPrice;

        // saved at tonight's closing, goes on the board tomorrow morning
        public int NextDog { get; internal set; }
        public int NextFries { get; internal set; }
        internal double NextDogCost;
        internal double NextFriesCost;

        public int Total { get { return Dog + Fries; } }
        public bool AnyOnBoard { get { return On && Total > 0; } }

        /// <summary>Step 7.3: nothing costs more than this (0 = no limit).</summary>
        internal double Cap;
        public double PriceOf(string specialId) { double p = specialId == Catalog.SpecialFries ? FriesPrice : DogPrice; return Cap > 0 ? Math.Min(Cap, p) : p; }

        public static double ClampPrice(double p)
        {
            double v = Math.Floor(p * 4.0 + 0.5) / 4.0;   // the $0.25 grid
            return Math.Max(Balance.Specials.MinPrice, Math.Min(Balance.Specials.MaxPrice, v));
        }

        public void SetPrice(string specialId, double price)
        {
            if (specialId == Catalog.SpecialFries) FriesPrice = ClampPrice(price);
            else DogPrice = ClampPrice(price);
        }

        /// <summary>The next morning: what was saved last night goes on the board.</summary>
        internal void RollOver()
        {
            Dog = NextDog; Fries = NextFries;
            DogCost = NextDogCost; FriesCost = NextFriesCost;
            NextDog = 0; NextFries = 0; NextDogCost = 0; NextFriesCost = 0;
        }

        internal void SaveForTomorrow(string itemId, int count, double avgCost)
        {
            if (count <= 0) return;
            if (itemId == Catalog.Fries) { NextFries += count; NextFriesCost = avgCost; }
            else { NextDog += count; NextDogCost = avgCost; }
        }

        public void Save(SaveState s)
        {
            s.Specials = new SpecialsSave
            {
                On = On, Dog = Dog, Fries = Fries, DogCost = DogCost, FriesCost = FriesCost,
                DogPrice = DogPrice, FriesPrice = FriesPrice
            };
        }

        public void Load(SaveState s)
        {
            if (s.Specials == null) return;   // old save: defaults
            On = s.Specials.On;
            Dog = Math.Max(0, s.Specials.Dog);
            Fries = Math.Max(0, s.Specials.Fries);
            DogCost = Math.Max(0, s.Specials.DogCost);
            FriesCost = Math.Max(0, s.Specials.FriesCost);
            DogPrice = ClampPrice(s.Specials.DogPrice);
            FriesPrice = ClampPrice(s.Specials.FriesPrice);
            NextDog = 0; NextFries = 0; NextDogCost = 0; NextFriesCost = 0;
        }
    }
}
