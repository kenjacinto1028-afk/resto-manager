using System;

namespace Cafe.Core
{
    /// <summary>
    /// Step 4.7: the broth for ramen and phở (spec docs/specs/4.7-japanese.md §4). Pork bones go from the shelf into the stock pot, simmer for
    /// 6 open hours and come back as bowls of broth. No dice anywhere.
    /// </summary>
    public sealed partial class Simulation
    {
        private bool _bonesNoticed;   // the "no pork bones" notice was shown today (live)

        /// <summary>You own a stock pot in the restaurant you work in.</summary>
        public bool HasStockPot { get { return AtRestaurant && State.Furniture.MachineCount(FurnitureDef.MachineStockPot) > 0; } }
        public bool PotSimmering { get { return State.Broth.Bowls > 0; } }
        public int PotBowls { get { return State.Broth.Bowls; } }
        public bool BrothAuto { get { return State.Broth.Auto; } }
        public void SetBrothAuto(bool on) { State.Broth.Auto = on; }

        /// <summary>How far the pot is (0 to 1; 0 while it is empty).</summary>
        public double BrothProgress { get { return PotSimmering ? Math.Max(0.0, Math.Min(1.0, 1.0 - State.Broth.MinutesLeft / Balance.Broth.SimmerMinutes)) : 0.0; } }

        /// <summary>"ready at 13:00", or "ready tomorrow" when the pot will not be done before closing.</summary>
        public string BrothReadyText
        {
            get
            {
                GameClock c = State.Clock;
                double at = c.Minute + State.Broth.MinutesLeft + 1e-6;   // the small extra: tick sums may land a hair under the minute
                bool today = !c.Closed && at < c.CloseMinute;   // done exactly at closing is too late: the pot is off by then
                return today ? "ready at " + GameClock.Format(at) : "ready tomorrow";
            }
        }

        /// <summary>Why a pot cannot be started now (null = it can).</summary>
        public string BrothBlockReason()
        {
            if (!AtRestaurant) return "Only at a restaurant.";
            if (!HasStockPot) return "Needs the Stock pot.";
            if (Phase != DayPhase.Open || State.Clock.Closed || State.Clock.Minute >= State.Clock.CloseMinute) return "Only while you are open.";
            if (PotSimmering) return "A pot is already simmering.";
            if (CurrentCrew().Lead == null) return "Somebody has to be on shift to start it.";
            int bones = State.Stock.Qty(Catalog.PorkBones);
            return bones < Balance.Broth.MinBones ? "Needs at least " + Balance.Broth.MinBones + " pork bones (you have " + bones + ")." : null;
        }

        /// <summary>Put up to 60 bones in the pot. Nothing counts as used until a bowl is sold: quality and cost move with them.</summary>
        public bool StartBroth()
        {
            if (BrothBlockReason() != null) return false;
            BrothState b = State.Broth;
            int n = Math.Min(Balance.Broth.BowlsPerPot, State.Stock.Qty(Catalog.PorkBones));
            double quality = 0, total = 0;
            for (int i = 0; i < n; i++)
            {
                double cost;
                quality += State.Stock.TakeOne(Catalog.PorkBones, out cost);
                total += cost;
            }
            b.Bowls = n;
            b.MinutesLeft = Balance.Broth.SimmerMinutes;
            b.Quality = quality / n;
            b.Cost = total;
            Events.RaiseNotice("Broth started: " + n + " bowls, " + BrothReadyText + ".");
            return true;
        }

        /// <summary>One tick of open time: the pot simmers, and "keep the broth going" starts the next one.</summary>
        private void TickBroth(double minutes)
        {
            if (!HasStockPot) return;
            BrothState b = State.Broth;
            if (b.Bowls > 0)
            {
                b.MinutesLeft -= minutes;
                if (b.MinutesLeft > 1e-6) return;
                int bowls = b.Bowls;
                double quality = b.Quality, cost = b.Cost;
                b.Empty();   // first, so the cooler does not count the bowls twice
                Events.RaiseNotice("The broth is ready: " + bowls + " bowls.");
                AcceptStock(Catalog.Broth, bowls, quality, cost);
                return;
            }
            if (!b.Auto || State.Stock.Qty(Catalog.Broth) >= Balance.Broth.AutoBelow || !BrothDishSellable()) return;
            string why = BrothBlockReason();
            if (why == null) { StartBroth(); return; }
            // the bones are checked last: with them as the reason, nothing else is in the way
            if (!_bonesNoticed && CurrentCrew().Lead != null && State.Stock.Qty(Catalog.PorkBones) < Balance.Broth.MinBones)
            {
                _bonesNoticed = true;
                string dish = Sellable(Catalog.ShoyuRamen) || Sellable(Catalog.MisoRamen) ? "ramen" : Sellable(Catalog.Pho) ? "ph\u1edf" : "udon";   // menu packs 7 and 11
                Events.RaiseNotice("No pork bones for broth. No broth means no " + dish + ": order some from the Local butcher.");
            }
        }

        /// <summary>menu pack 7: is a dish that uses broth (ramen, phở, udon) on sale?</summary>
        private bool BrothDishSellable()
        {
            for (int i = 0; i < Catalog.Items.Length; i++)
                if (Catalog.Items[i].Uses != null && Array.IndexOf(Catalog.Items[i].Uses, Catalog.Broth) >= 0 && Sellable(Catalog.Items[i].Id)) return true;
            return false;
        }

        private void BrothMorning() { _bonesNoticed = false; }

        /// <summary>Why the stock pot cannot go, or null.</summary>
        private string PotSellReason() { return PotSimmering ? "Wait until the broth is ready." : null; }

        /// <summary>menu pack 8: does a Middle Eastern dish or drink you own need this? (The importer's chicken counts only for those dishes.)</summary>
        private bool UsedInOwnMideast(string itemId)
        {
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (d.Cuisine == Catalog.Mideast && (d.Id == itemId || (d.Uses != null && Array.IndexOf(d.Uses, itemId) >= 0)) && OwnsItem(d.Id)) return true;
            }
            return false;
        }

        /// <summary>
        /// Pork bones and eggs come from suppliers that are open from the start. Until one of your dishes needs them, nobody hands them
        /// out as a free sample (so a kitchen without ramen or phở plays as before).
        /// </summary>
        private bool IdleGrocery(ProductDef p)
        {
            if (p.ItemId == Catalog.PorkBones) return !HasStockPot;
            if (p.ItemId == Catalog.ChickenWings || p.ItemId == Catalog.WhiteFish) return !HasBar;   // step 4.8
            if (p.ItemId == Catalog.BeerKeg || p.ItemId == Catalog.HouseKeg) return !HasTaps;
            if (p.ItemId == Catalog.Wagyu) return !OwnsItem(Catalog.WagyuBurger);   // step 5.2
            if (p.ItemId == Catalog.CraftSoda) return !OwnsItem(Catalog.CraftSoda);
            if (p.ItemId == Catalog.HouseWine) return !OwnsItem(Catalog.HouseWine);   // step 5.3
            if (p.SupplierId == Catalog.SupMedit) return !UsedInOwnMideast(p.ItemId);   // menu pack 8
            if (IdleNewGrocery(p)) return true;   // menu packs 6 and 7
            if (p.ItemId != Catalog.Eggs) return false;
            for (int i = 0; i < Catalog.Items.Length; i++)
                if (Catalog.Items[i].Uses != null && Array.IndexOf(Catalog.Items[i].Uses, Catalog.Eggs) >= 0 && OwnsItem(Catalog.Items[i].Id)) return false;
            return true;
        }
    }
}
