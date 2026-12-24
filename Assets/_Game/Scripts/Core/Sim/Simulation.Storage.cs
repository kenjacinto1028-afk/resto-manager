using System;
using System.Collections.Generic;
using System.Text;

namespace Cafe.Core
{
    /// <summary>Step 2.4 storage and spoilage: the cooler, what goes in it, what spoils at midnight.</summary>
    public sealed partial class Simulation
    {
        // spoiled by things that happen at the start of a morning (before the day's counters exist): added to the day's counters in BeginMorning
        private readonly List<SpoilLine> _morningSpoil = new List<SpoilLine>();

        /// <summary>Step 3.6: the walk-in cooler is placed in the restaurant you work in.</summary>
        public bool HasWalkIn { get { return AtRestaurant && State.Furniture.MachineCount(FurnitureDef.MachineWalkIn) > 0; } }

        /// <summary>The stand's cooler and the Second fridge, plus the walk-in (step 3.6).</summary>
        public int CoolerSize { get { return StandCoolerSize + (HasWalkIn ? (int)(Balance.Storage.WalkInPortions * Rules.CoolerFactor) : 0); } }
        private int StandCoolerSize { get { return (int)((Balance.Storage.CoolerPortions + (Owns(Catalog.UpFridge2) ? Balance.Storage.Fridge2Portions : 0)) * Rules.CoolerFactor); } }

        /// <summary>Step 3.6: nights that food arriving now keeps (the walk-in makes it longer).</summary>
        public int FreshNights(string itemId)
        {
            SpoilGroup g = Catalog.GroupOf(itemId);
            int n = (HasWalkIn ? g.WalkInNights : g.Nights) + (g.Cooler && OwnerHas(OwnerCatalog.Chef3) ? Balance.Owner.ExtraNights : 0);   // step 5B.1
            return g.Id == "G" && !HasWalkIn && InCity(World.PortSol) && Season == Season.Summer ? Math.Max(1, n - 1) : n;   // step 9.3
        }

        /// <summary>Why the walk-in cannot go (the fresh food would not fit without it), or null.</summary>
        private string WalkInSellReason()
        {
            int have = CoolerNow();
            return have > StandCoolerSize ? "Use or sell some fresh food first: " + have + " / " + StandCoolerSize + " would not fit." : null;
        }

        /// <summary>Portions in the cooler right now.</summary>
        public int CoolerNow() { return State.Stock.CoolerUsed(); }

        /// <summary>Does this item use cooler space (groups A-F)?</summary>
        public static bool UsesCooler(string itemId) { return Catalog.GroupOf(itemId).Cooler; }

        /// <summary>Cooler portions of the order that is being put together now.</summary>
        public int OrderCoolerPortions()
        {
            int n = 0;
            foreach (KeyValuePair<string, int> kv in State.PendingOrder)
            {
                ProductDef p = Catalog.Product(kv.Key);
                if (p != null && kv.Value > 0 && UsesCooler(p.ItemId)) n += p.Portions * kv.Value;
            }
            return n;
        }

        /// <summary>The cooler after tomorrow's delivery: what is in the fridge now, minus what spoils tonight, plus the order.</summary>
        public int CoolerAfterDelivery() { return State.Stock.CoolerUsed(Rules.Spoilage ? 2 : 1) + OrderCoolerPortions() + State.Broth.Bowls; }   // step 4.7: simmering bowls need room too

        public string CoolerFullText(int after) { return "Not enough cooler space (" + after + " / " + CoolerSize + "). Order less or sell some first."; }

        /// <summary>Why the order cannot be placed (too much for the cooler), or null.</summary>
        public string OrderBlockReason()
        {
            if (OrderCoolerPortions() <= 0) return null;   // no cooler food ordered: nothing to refuse
            int after = CoolerAfterDelivery();
            return after > CoolerSize ? CoolerFullText(after) : null;
        }

        /// <summary>Why one more pack of this product cannot be added to the order (it would overflow the cooler), or null.</summary>
        public string PackBlockReason(string productId)
        {
            ProductDef p = Catalog.Product(productId);
            string pass = p == null ? null : PassReason(p.SupplierId);   // step 9.4
            if (pass != null) return pass;
            if (p == null || !UsesCooler(p.ItemId)) return null;
            int after = CoolerAfterDelivery() + p.Portions;
            return after > CoolerSize ? CoolerFullText(after) : null;
        }

        /// <summary>Cooler portions on their way by rush delivery.</summary>
        private int RushCoolerPortions()
        {
            int n = 0;
            for (int i = 0; i < _rush.Count; i++)
            {
                RushDef d = Catalog.RushFor(_rush[i].ItemId);
                if (d != null && UsesCooler(d.ItemId)) n += d.Portions;
            }
            return n;
        }

        /// <summary>Why a rush delivery would not fit in the cooler, or null.</summary>
        private string RushCoolerReason(RushDef d)
        {
            if (!UsesCooler(d.ItemId)) return null;
            int after = CoolerNow() + RushCoolerPortions() + d.Portions;
            return after > CoolerSize
                ? "Not enough cooler space (" + after + " / " + CoolerSize + "). Sell some first." : null;
        }

        /// <summary>
        /// A batch that is always accepted (recipe freebies, free samples, the butcher's sausages, bad-batch stock, rush arrivals):
        /// what does not fit in the cooler is thrown out, counted as spoiled, and a notice says so. Returns the portions kept.
        /// </summary>
        internal int AcceptStock(string itemId, int portions, double quality, double totalCost, int nights = 0)
        {
            if (portions <= 0) return 0;
            int keep = portions;
            if (UsesCooler(itemId)) keep = Math.Max(0, Math.Min(portions, CoolerSize - State.Stock.CoolerUsed()));
            int toss = portions - keep;
            if (nights <= 0) nights = FreshNights(itemId);   // step 3.6
            HashSet<string> before = CityGoods.IsCityGood(itemId) && NeverHad(itemId) ? SellableSet() : null;   // step 9.3
            bool firstUdon = itemId == Catalog.UdonNoodles && WaitsForNoodles(Catalog.Udon);   // menu pack 11
            if (keep > 0) State.Stock.Receive(itemId, keep, quality, totalCost * keep / portions, nights);
            if (firstUdon && keep > 0) FitUdon();
            if (before != null && keep > 0) FitNewItems(before);   // step 9.3
            if (toss > 0)
            {
                double cost = totalCost * toss / portions;
                // during the overnight delivery the new day's counters do not exist yet: BeginMorning folds this list in
                AddSpoil(Phase == DayPhase.Midnight ? _morningSpoil : Stats.SpoiledOver, itemId, toss, cost);
                Events.RaiseNotice("The cooler is full: " + toss + " " + Catalog.PluralName(itemId) + " had to be thrown out.");
            }
            return keep;
        }

        /// <summary>A bad batch that was kept keeps only half its group's nights (rounded up).</summary>
        internal int HalfNights(string itemId) { return (FreshNights(itemId) + 1) / 2; }

        internal static void AddSpoil(List<SpoilLine> list, string itemId, int qty, double cost)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].ItemId == itemId) { list[i].Qty += qty; list[i].Cost += cost; return; }
            list.Add(new SpoilLine { ItemId = itemId, Qty = qty, Cost = cost });
        }

        /// <summary>The night's ageing (called when the next day starts, before the delivery).</summary>
        private void AgeStock() { if (Rules.Spoilage) State.Stock.Age(); }

        /// <summary>Called from BeginMorning after the new counters exist: keep the overflow that happened during the delivery.</summary>
        private void FoldMorningSpoil()
        {
            for (int i = 0; i < _morningSpoil.Count; i++) AddSpoil(Stats.SpoiledOver, _morningSpoil[i].ItemId, _morningSpoil[i].Qty, _morningSpoil[i].Cost);
            _morningSpoil.Clear();
        }

        /// <summary>What the report shows as spoiled: overflow thrown out today plus what goes in the bin tonight.</summary>
        private void FillSpoilReport(DayReport r)
        {
            List<SpoilLine> all = new List<SpoilLine>();
            for (int i = 0; i < Stats.SpoiledOver.Count; i++) AddSpoil(all, Stats.SpoiledOver[i].ItemId, Stats.SpoiledOver[i].Qty, Stats.SpoiledOver[i].Cost);
            List<SpoilLine> tonight = Rules.Spoilage ? State.Stock.SpoilTonight() : new List<SpoilLine>();
            for (int i = 0; i < tonight.Count; i++) AddSpoil(all, tonight[i].ItemId, tonight[i].Qty, tonight[i].Cost);
            for (int i = 0; i < all.Count; i++)
            {
                r.SpoiledByItem[all[i].ItemId] = all[i].Qty;
                r.SpoiledCostByItem[all[i].ItemId] = all[i].Cost;
                r.SpoiledPortions += all[i].Qty;
                r.SpoiledCost += all[i].Cost;
            }
            r.SpoiledLine = SpoiledText(all);
            if (!Rules.Spoilage) return;   // step 7.2
            for (int i = 0; i < Catalog.Items.Length; i++) r.UseTomorrow += State.Stock.Get(Catalog.Items[i].Id).QtyWithNights(Balance.Storage.UseTodayNights + 1);
            for (int i = 0; i < Catalog.Extras.Length; i++) r.UseTomorrow += State.Stock.Get(Catalog.Extras[i].Id).QtyWithNights(Balance.Storage.UseTodayNights + 1);
            for (int i = 0; i < Catalog.Ingredients.Length; i++) r.UseTomorrow += State.Stock.Get(Catalog.Ingredients[i].Id).QtyWithNights(Balance.Storage.UseTodayNights + 1);
        }

        /// <summary>"Spoiled overnight: 6 hot dogs, 4 buns ($7.80)." or "" when nothing.</summary>
        public static string SpoiledText(List<SpoilLine> lines)
        {
            if (lines.Count == 0) return "";
            StringBuilder sb = new StringBuilder("Spoiled overnight: ");
            double cost = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(lines[i].Qty).Append(' ').Append(Catalog.PluralName(lines[i].ItemId));
                cost += lines[i].Cost;
            }
            sb.Append(" (").Append(Wallet.Money(cost)).Append(").");
            return sb.ToString();
        }

        /// <summary>Today's "use today" food: batches with 1 night left, by item ("8 hot dogs").</summary>
        public List<KeyValuePair<string, int>> UseToday()
        {
            List<KeyValuePair<string, int>> l = new List<KeyValuePair<string, int>>();
            for (int i = 0; i < Catalog.Items.Length; i++) AddUse(l, Catalog.Items[i].Id);
            for (int i = 0; i < Catalog.Extras.Length; i++) AddUse(l, Catalog.Extras[i].Id);
            for (int i = 0; i < Catalog.Ingredients.Length; i++) AddUse(l, Catalog.Ingredients[i].Id);
            return l;
        }

        private void AddUse(List<KeyValuePair<string, int>> l, string id)
        {
            int n = !Rules.Spoilage ? 0 : State.Stock.Get(id).QtyWithNights(Balance.Storage.UseTodayNights);
            if (n > 0) l.Add(new KeyValuePair<string, int>(id, n));
        }

        /// <summary>"Use today: 8 hot dogs, 4 buns" or "" when nothing is on its last night.</summary>
        public string UseTodayText()
        {
            List<KeyValuePair<string, int>> l = UseToday();
            if (l.Count == 0) return "";
            StringBuilder sb = new StringBuilder("Use today: ");
            for (int i = 0; i < l.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(l[i].Value).Append(' ').Append(Catalog.PluralName(l[i].Key));
            }
            return sb.ToString();
        }
    }
}
