using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Standing orders (step 3.6): lines that are filled into tonight's order when the end-of-day screen opens. After that the
    /// order is a normal order. A Partner supplier gives 2% more off on the packs a standing line covers.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>What tonight's fill added, and what it cut or left out. Not saved.</summary>
        public readonly List<string> StandingFilledLines = new List<string>();
        public readonly List<string> StandingSkippedLines = new List<string>();

        public const string StandingLockedText = "Standing orders unlock with a rented restaurant, or at Partner level with this supplier.";

        /// <summary>0 = Monday ... 6 = Sunday; day 1 is a Monday.</summary>
        public static int Weekday(int day) { return (day - 1) % 7; }

        // ---------- what is allowed ----------

        /// <summary>Why this supplier takes no standing orders now (null = it does): at a restaurant every open one, at the stand only Partners.</summary>
        public string StandingSupplierReason(string supplierId)
        {
            bool restaurant = AtRestaurant && State.City.HasLease;
            if (SupplierUnlocked(supplierId) && (restaurant || SupplierLevel(supplierId) >= Balance.Loyalty.ReserveLevel)) return null;
            return StandingLockedText;
        }

        /// <summary>Is there any supplier that takes standing orders now?</summary>
        public bool StandingUnlocked
        {
            get
            {
                for (int i = 0; i < Catalog.Suppliers.Length; i++) if (StandingSupplierReason(Catalog.Suppliers[i].Id) == null) return true;
                return false;
            }
        }

        /// <summary>Why this product's standing line would not be delivered now (null = it would).</summary>
        private string StandingProductReason(ProductDef p)
        {
            string r = StandingSupplierReason(p.SupplierId) ?? WalkInNeededReason(p);
            if (r != null) return r;
            if (!OwnsItem(p.ItemId) && !Catalog.IsExtra(p.ItemId)) return "Not on your menu.";
            if (!Catalog.InSeason(p.OnlyIn, DeliverySeason)) return "Out of season.";
            return CanOrderProduct(p) ? null : "Not on offer.";
        }

        /// <summary>"Active", or why the line is not being delivered.</summary>
        public string StandingStatus(string productId)
        {
            ProductDef p = Catalog.Product(productId);
            if (p == null) return "Unknown product.";
            if (State.Standing.Paused) return "Paused.";
            return StandingProductReason(p) ?? "Active";
        }

        /// <summary>Products that can get a new standing line.</summary>
        public List<ProductDef> StandingCandidates()
        {
            List<ProductDef> l = new List<ProductDef>();
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                if (State.Standing.Find(p.Id) == null && StandingProductReason(p) == null) l.Add(p);
            }
            return l;
        }

        // ---------- editing (any time) ----------

        public bool AddStanding(string productId, int packs = 1)
        {
            ProductDef p = Catalog.Product(productId);
            if (p == null || Phase == DayPhase.GameOver || State.Standing.Find(productId) != null || StandingProductReason(p) != null) return false;
            State.Standing.Lines.Add(new StandingLine { Product = productId, Packs = ClampStandingPacks(packs) });
            return true;
        }

        public bool RemoveStanding(string productId)
        {
            StandingLine l = State.Standing.Find(productId);
            if (l == null || Phase == DayPhase.GameOver) return false;
            State.Standing.Lines.Remove(l);
            return true;
        }

        private static int ClampStandingPacks(int packs) { return Math.Max(Balance.Standing.MinPacks, Math.Min(Balance.Standing.MaxPacks, packs)); }

        public void SetStandingPacks(string productId, int packs)
        {
            StandingLine l = State.Standing.Find(productId);
            if (l != null && Phase != DayPhase.GameOver) l.Packs = ClampStandingPacks(packs);
        }

        public void SetStandingTier(string productId, int tier)
        {
            StandingLine l = State.Standing.Find(productId);
            if (l == null || Phase == DayPhase.GameOver || tier < 0 || tier >= Balance.Loyalty.TierPrice.Length || TierBlockReason(Catalog.Product(productId), tier) != null) return;
            l.Tier = tier;
        }

        public bool StandingHasDay(string productId, int weekday)
        {
            StandingLine l = State.Standing.Find(productId);
            return l != null && (l.Days & (1 << weekday)) != 0;
        }

        /// <summary>Switch a delivery day on or off. The last day cannot be switched off (remove the line or pause instead).</summary>
        public void SetStandingDay(string productId, int weekday, bool on)
        {
            StandingLine l = State.Standing.Find(productId);
            if (l == null || Phase == DayPhase.GameOver || weekday < 0 || weekday > 6) return;
            int days = on ? l.Days | (1 << weekday) : l.Days & ~(1 << weekday);
            if (days != 0) l.Days = days;
        }

        public void SetStandingPaused(bool paused) { if (Phase != DayPhase.GameOver) State.Standing.Paused = paused; }

        // ---------- prices ----------

        /// <summary>The tier a standing line gets now: the picked one while the level allows it, else Standard.</summary>
        public int StandingTier(StandingLine l) { return TierBlockReason(Catalog.Product(l.Product), l.Tier) == null ? l.Tier : 0; }

        private double StandingPackPrice(ProductDef p, int tier)
        {
            return PackPriceFor(p, tier, SupplierLevel(p.SupplierId) >= Balance.Loyalty.ReserveLevel ? Balance.Standing.PartnerExtraDiscount : 0.0);
        }

        /// <summary>What one delivery of this line costs (with tonight's level and Partner bonus).</summary>
        public double StandingCost(StandingLine l) { return StandingPackPrice(Catalog.Product(l.Product), StandingTier(l)) * l.Packs; }

        /// <summary>What all the lines of allowed suppliers cost in one week.</summary>
        public double StandingWeekCost()
        {
            double t = 0;
            for (int i = 0; i < State.Standing.Lines.Count; i++)
            {
                StandingLine l = State.Standing.Lines[i];
                if (StandingProductReason(Catalog.Product(l.Product)) != null) continue;
                for (int d = 0; d < 7; d++) if ((l.Days & (1 << d)) != 0) t += StandingCost(l);
            }
            return t;
        }

        /// <summary>How many of these packs tonight's standing line covers (0 when the line is not active for tomorrow).</summary>
        public int StandingCoveredPacks(string productId, int packs)
        {
            StandingLine l = State.Standing.Find(productId);
            if (l == null || State.Standing.Paused || (l.Days & (1 << Weekday(State.Day + 1))) == 0) return 0;
            if (StandingProductReason(Catalog.Product(productId)) != null) return 0;
            return Math.Max(0, Math.Min(packs, l.Packs));
        }

        /// <summary>Does tonight's line for this product get the Partner's extra 2%?</summary>
        public bool StandingBonusApplies(string productId)
        {
            ProductDef p = Catalog.Product(productId);
            return p != null && SupplierLevel(p.SupplierId) >= Balance.Loyalty.ReserveLevel && StandingCoveredPacks(productId, 1) > 0;
        }

        /// <summary>What this many packs cost tonight: the order total, the payment, the stock cost and the points all use this.</summary>
        public double OrderLineCost(string productId, int packs)
        {
            ProductDef p = Catalog.Product(productId);
            if (p == null || packs <= 0) return 0.0;
            int tier = TierOf(productId);
            int covered = StandingCoveredPacks(productId, packs);
            return (covered > 0 ? StandingPackPrice(p, tier) * covered : 0.0) + PackPriceFor(p, tier) * (packs - covered);
        }

        // ---------- the fill ----------

        private void ClearStandingResult() { StandingFilledLines.Clear(); StandingSkippedLines.Clear(); }

        /// <summary>Put tonight's standing lines into the (empty) order, in the product catalogue's order.</summary>
        private void FillStandingOrders()
        {
            ClearStandingResult();
            if (Phase != DayPhase.Midnight || State.Standing.Paused) return;
            List<string> added = new List<string>();
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                StandingLine l = State.Standing.Find(p.Id);
                if (l == null || (l.Days & (1 << Weekday(State.Day + 1))) == 0) continue;
                string name = char.ToUpperInvariant(p.Short[0]) + p.Short.Substring(1);
                string blocked = StandingProductReason(p);
                if (blocked != null) { StandingSkippedLines.Add(name + ": not added (" + Reason(blocked) + ")."); continue; }
                SetPacks(p.Id, l.Packs);   // the cooler limit keeps only what fits
                int fits = PacksOrdered(p.Id);
                SetTier(p.Id, StandingTier(l));
                int got = fits;
                while (got > 0 && OrderTotal() > State.Wallet.Cash + 1e-9) SetPacks(p.Id, --got);
                if (got > 0) added.Add(got + " " + PackWord(p, got) + " of " + p.Short);
                if (got < l.Packs)
                    StandingSkippedLines.Add(name + ": " + got + " of " + l.Packs + " " + PackWord(p, l.Packs) + " added (" + (got < fits ? "not enough cash" : "cooler full") + ").");
            }
            if (added.Count > 0) StandingFilledLines.Add("Standing orders added: " + string.Join(", ", added.ToArray()) + ".");
        }

        private static string Reason(string r) { return (char.ToLowerInvariant(r[0]) + r.Substring(1)).TrimEnd('.'); }

        private static string PackWord(ProductDef p, int n)
        {
            string w = p.Name.EndsWith("case", StringComparison.Ordinal) ? "case" : "pack";
            return n == 1 ? w : w + "s";
        }

        // ---------- the report ----------

        /// <summary>Called as the overnight order is delivered: how much of it was standing orders.</summary>
        private void NoteStandingDelivery(List<KeyValuePair<string, int>> lines)
        {
            int n = 0;
            double cost = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                int covered = StandingCoveredPacks(lines[i].Key, lines[i].Value);
                if (covered <= 0) continue;
                n++;
                ProductDef p = Catalog.Product(lines[i].Key);
                cost += StandingPackPrice(p, TierOf(p.Id)) * covered;
            }
            State.Standing.DeliveredLines = n;
            State.Standing.DeliveredCost = cost;
        }

        private string StandingReportLine()
        {
            int n = State.Standing.DeliveredLines;
            return n <= 0 ? "" : "Standing orders: " + n + (n == 1 ? " line" : " lines") + " delivered (" + Wallet.Money(State.Standing.DeliveredCost) + ").";
        }
    }
}
