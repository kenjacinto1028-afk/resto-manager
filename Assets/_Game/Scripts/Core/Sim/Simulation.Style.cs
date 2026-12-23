using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 4.7b: buying and wearing cosmetics. Looks only: nothing here touches the day, the guests or the dice.
    /// Allowed by day and at midnight.
    /// </summary>
    public sealed partial class Simulation
    {
        public StyleState Style { get { return State.Style; } }

        /// <summary>Why this item cannot be bought, or null when it can.</summary>
        public string StyleBlockReason(string id)
        {
            StyleItem i = StyleCatalog.Get(id);
            if (i == null) return "Unknown item.";
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (State.Style.Owns(id)) return "You already own it.";
            if (i.IsMedal) return i.Description;   // step 7.3: won, not bought
            if (State.UnlockChapters < i.UnlockChapters) return "Unlocks after Chapter " + i.UnlockChapters + ".";
            if (i.Season.HasValue && Calendar.SeasonOf(State.Day) != i.Season.Value) return "Sold in " + Calendar.Name(i.Season.Value).ToLowerInvariant() + " only.";
            if (i.Kind == StyleKinds.Truck && !State.Truck.Owned) return "Needs a food truck.";
            if (i.Kind == StyleKinds.Room && !State.City.HasLease) return "Needs a rented restaurant.";
            if (i.Kind == StyleKinds.Paint && !OwnsBuilding) return "Needs a building you own.";   // step 5.4b
            if (State.Wallet.Cash < BuildCost(i.Price) && BuildCost(i.Price) > 0) return "You need " + Wallet.Money(BuildCost(i.Price) - State.Wallet.Cash) + " more.";
            return null;
        }

        /// <summary>Step 7.3: the rewards your medals have earned, in every mode.</summary>
        public void SetMedalRewards(IEnumerable<string> ids)
        {
            State.Style.Medals.Clear();
            foreach (string id in ids) State.Style.Medals.Add(id);
        }

        /// <summary>Pay for an item and keep it for ever. It is not put on.</summary>
        public bool BuyStyle(string id)
        {
            if (StyleBlockReason(id) != null) return false;
            StyleItem i = StyleCatalog.Get(id);
            State.Wallet.Spend(BuildCost(i.Price));
            State.Ledger.Equipment += BuildCost(i.Price);
            State.Style.Owned.Add(id);
            Events.RaiseNotice(i.Name + " bought.");
            return true;
        }

        private StyleItem UsableStyle(string id, int color)
        {
            StyleItem i = StyleCatalog.Get(id);
            if (i == null || Phase == DayPhase.GameOver || !State.Style.Owns(id) || color < 0 || color >= i.ColorNames.Length) return null;
            return i;
        }

        /// <summary>Put a uniform on a crew ("cook", "counter", "waiter"), or on everyone ("").</summary>
        public bool WearUniform(string crew, string id, int color)
        {
            StyleItem i = UsableStyle(id, color);
            if (i == null || i.Kind != StyleKinds.Uniform) return false;
            if (crew == StyleCrews.Everyone)
                for (int k = 0; k < StyleCrews.All.Length; k++) State.Style.SetUniform(StyleCrews.All[k], new StylePick(id, color));
            else if (System.Array.IndexOf(StyleCrews.All, crew) >= 0) State.Style.SetUniform(crew, new StylePick(id, color));
            else return false;
            BrandGivesWay(BrandCatalog.Uniforms, "Your team now wears " + i.Name);
            return true;
        }

        /// <summary>Choose the awning, the truck paint, the dining room or (in your own building) the outside paint.</summary>
        public bool SetStyle(string id, int color)
        {
            StyleItem i = UsableStyle(id, color);
            if (i == null) return false;
            switch (i.Kind)
            {
                case StyleKinds.Awning:
                    State.Style.Awning = new StylePick(id, color);
                    BrandGivesWay(BrandCatalog.Awning, "Your awning now shows " + i.Name);
                    return true;
                case StyleKinds.Truck:
                    State.Style.Truck = new StylePick(id, color);
                    BrandGivesWay(BrandCatalog.Truck, "Your food truck now shows " + i.Name);
                    return true;
                case StyleKinds.Room: State.Style.Room = new StylePick(id, color); return true;
                case StyleKinds.Paint: return SetPaint(id);   // step 5.4b
                default: return false;
            }
        }

        /// <summary>Put an extra up or take it down.</summary>
        public bool SetExtra(string id, bool on, int color)
        {
            StyleItem i = UsableStyle(id, color);
            if (i == null || i.Kind != StyleKinds.Extra) return false;
            State.Style.SetExtra(id, new StyleExtra(on, color));
            return true;
        }
    }
}
