using System;
using System.Collections.Generic;
using System.Text;

namespace Cafe.Core
{
    /// <summary>
    /// Supplier relationships (step 2.3, spec docs/specs/2.3-supplier-relationships.md): loyalty points,
    /// levels with discounts, quality tiers, the Partner's free sample and bad batches. Points are counted
    /// from day 1, but levels, discounts and tiers only work once Chapter 2 is done. The bad batch and
    /// free sample dice are separate (built from the seed, the day and the supplier), so the main random
    /// numbers are not touched and a loaded morning gives the same result.
    /// </summary>
    public sealed partial class Simulation
    {
        // ---------- levels ----------

        /// <summary>Do levels, discounts and tiers work yet? (Chapter 2 done.)</summary>
        public bool LoyaltyOn { get { return State.UnlockChapters >= Balance.Loyalty.UnlockChapter; } }

        public int SupplierPoints(string supplierId) { return State.Suppliers.Points(supplierId); }

        /// <summary>The level that counts right now: 0 New customer ... 3 Partner (always 0 before Chapter 2).</summary>
        public int SupplierLevel(string supplierId)
        {
            if (Rules.AllUnlocked) return Balance.Loyalty.ReserveLevel;   // step 7.2: everything unlocked = Partner
            return LoyaltyOn ? SupplierBook.LevelForPoints(SupplierPoints(supplierId)) : 0;
        }

        public static string LevelName(int level) { return Balance.Loyalty.LevelNames[Math.Max(0, Math.Min(Balance.Loyalty.LevelNames.Length - 1, level))]; }
        public static string LevelShort(int level) { return Balance.Loyalty.LevelShort[Math.Max(0, Math.Min(Balance.Loyalty.LevelShort.Length - 1, level))]; }

        /// <summary>Points needed for the next level, or -1 at Partner.</summary>
        public int NextLevelPoints(string supplierId)
        {
            int l = SupplierBook.LevelForPoints(SupplierPoints(supplierId));
            return l + 1 < Balance.Loyalty.LevelPoints.Length ? Balance.Loyalty.LevelPoints[l + 1] : -1;
        }

        /// <summary>Points where the current level started (for the progress bar).</summary>
        public int CurrentLevelPoints(string supplierId)
        {
            return Balance.Loyalty.LevelPoints[SupplierBook.LevelForPoints(SupplierPoints(supplierId))];
        }

        /// <summary>The discount on this supplier's pack prices (0 before Chapter 2).</summary>
        public double SupplierDiscount(string supplierId) { return Balance.Loyalty.Discount[SupplierLevel(supplierId)]; }

        /// <summary>The chance that one delivered product line from this supplier is a bad batch (before the day and gap rules).</summary>
        public double BadBatchChance(string supplierId)
        {
            double b = Balance.Loyalty.IsWholesale(supplierId) ? Balance.Loyalty.BadBulk : Balance.Loyalty.BadBase;
            return b * Balance.Loyalty.BadFactor[SupplierLevel(supplierId)];
        }

        // ---------- tiers and prices ----------

        /// <summary>Why this tier cannot be picked for this product (null when it can). Standard is always fine.</summary>
        public string TierBlockReason(ProductDef p, int tier)
        {
            if (p == null || tier <= 0) return null;
            if (tier >= Balance.Loyalty.TierPrice.Length) return "Unknown tier.";
            if (p.SupplierId == Balance.CashCarry.Supplier) return "Standard only";   // step 3.6
            if (!OwnsBuilding)   // step 5.4: with a building of your own every tier is open at any level
            {
                if (!LoyaltyOn) return "Loyalty levels unlock with Chapter 2";
                int need = tier == 1 ? Balance.Loyalty.SelectLevel : Balance.Loyalty.ReserveLevel;
                if (SupplierLevel(p.SupplierId) < need) return tier == 1 ? "Valued customers only" : "Partners only";
            }
            if (p.Quality >= 5) return "Already 5 stars";
            return null;
        }

        /// <summary>True when this product has any tier to choose from (so the picker is useful).</summary>
        public bool HasTierChoice(ProductDef p) { return p != null && p.Quality < 5 && p.SupplierId != Balance.CashCarry.Supplier; }

        /// <summary>The tier picked for tonight's order (0 Standard, 1 Select, 2 Reserve).</summary>
        public int TierOf(string productId)
        {
            int t;
            if (!State.PendingTiers.TryGetValue(productId, out t)) return 0;
            return TierBlockReason(Catalog.Product(productId), t) == null ? t : 0;
        }

        /// <summary>Pick the tier for a product (ignored when the level does not allow it). Only at midnight.</summary>
        public void SetTier(string productId, int tier)
        {
            ProductDef p = Catalog.Product(productId);
            if (p == null || Phase != DayPhase.Midnight || !CanOrderProduct(p)) return;
            if (tier < 0 || tier >= Balance.Loyalty.TierPrice.Length || TierBlockReason(p, tier) != null) return;
            if (tier == 0) State.PendingTiers.Remove(productId); else State.PendingTiers[productId] = tier;
        }

        /// <summary>Stars a delivery of this tier arrives at (capped at 5).</summary>
        public static int TierQuality(ProductDef p, int tier)
        {
            return Math.Min(5, p.Quality + Balance.Loyalty.TierStars[Math.Max(0, Math.Min(Balance.Loyalty.TierStars.Length - 1, tier))]);
        }

        /// <summary>The pack price at a tier: price x tier factor x tonight's market, then the level discount, in whole cents.</summary>
        public double PackPriceFor(ProductDef p, int tier) { return PackPriceFor(p, tier, 0.0); }

        private double PackPriceFor(ProductDef p, int tier, double extraDiscount) { return PackPriceFor(p, tier, extraDiscount, MarketFactor(p)); }

        private double PackPriceFor(ProductDef p, int tier, double extraDiscount, double market)
        {
            double price = p.PackPrice * Balance.Loyalty.TierPrice[Math.Max(0, Math.Min(Balance.Loyalty.TierPrice.Length - 1, tier))] * market * DeliveryFactor(p.SupplierId);   // step 5B.2; step 9.2: further away costs more
            double haggle = OwnerHas(OwnerCatalog.Ty1) ? Balance.Owner.OrderDiscount : 0.0;   // step 5B.1
            return Math.Round(price * (1.0 - SupplierDiscount(p.SupplierId) - extraDiscount - haggle), 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>The pack price tonight (with the picked tier and the level discount).</summary>
        public double PackPriceNow(ProductDef p) { return PackPriceFor(p, TierOf(p.Id)); }

        // ---------- ordering: points, fading, level-ups ----------

        /// <summary>1 point per dollar paid to Bulk Foods Co., 2 per dollar to local suppliers (dollars actually paid to each supplier on tonight's order (day = the night's day number).</summary>
        private void LoyaltyEarn(List<KeyValuePair<string, int>> lines, int day, Dictionary<string, double> cost)
        {
            Dictionary<string, double> paid = new Dictionary<string, double>();
            for (int i = 0; i < lines.Count; i++)
            {
                ProductDef p = Catalog.Product(lines[i].Key);
                if (p == null) continue;
                double d;
                paid.TryGetValue(p.SupplierId, out d);
                paid[p.SupplierId] = d + cost[p.Id];
            }
            foreach (KeyValuePair<string, double> kv in paid)
            {
                SupplierRel r = State.Suppliers.Get(kv.Key);
                double rate = Balance.Loyalty.IsWholesale(kv.Key) ? Balance.Loyalty.PointsPerDollar : Balance.Loyalty.LocalPointsPerDollar;
                r.Points += (int)Math.Floor(kv.Value * rate + 1e-9);
                r.LastOrderDay = day;
            }
        }

        /// <summary>Midnight: every 7th day a supplier unused for 7 days loses 2% of its points, then level-ups are announced.</summary>
        private void LoyaltyMidnight()
        {
            int day = State.Day;
            if (day % Balance.Loyalty.FadeEveryDays == 0)
            {
                foreach (KeyValuePair<string, SupplierRel> kv in State.Suppliers.By)
                {
                    SupplierRel r = kv.Value;
                    if (r.Points > 0 && day - r.LastOrderDay >= Balance.Loyalty.FadeEveryDays)
                        r.Points -= (int)Math.Floor(r.Points * Balance.Loyalty.FadeShare + 1e-9);   // the 2% is rounded down: 999 loses 19
                }
            }
            LoyaltyCheckLevels(Stats.SupplierLines);
        }

        /// <summary>Announce new levels (once Chapter 2 is done) and quietly lower the remembered level when points fade.</summary>
        private void LoyaltyCheckLevels(List<string> lines)
        {
            if (!LoyaltyOn) return;
            for (int i = 0; i < Catalog.Suppliers.Length; i++)
            {
                SupplierDef s = Catalog.Suppliers[i];
                SupplierRel r;
                if (!State.Suppliers.By.TryGetValue(s.Id, out r)) continue;
                int lvl = SupplierBook.LevelForPoints(r.Points);
                if (lvl > r.Level)
                {
                    r.Level = lvl;
                    string extra = lvl >= Balance.Loyalty.ReserveLevel ? ", Reserve quality and the odd free sample"
                        : lvl >= Balance.Loyalty.SelectLevel ? ", and Select quality" : "";
                    Events.RaiseNotice(s.Name + " now counts you as " + (lvl == 1 ? "a Regular" : "a " + LevelShort(lvl)) + " customer: "
                        + Ui0(Balance.Loyalty.Discount[lvl]) + " off" + extra + ".");
                    lines.Add(s.Name + " is now " + LevelShort(lvl) + ".");
                }
                else if (lvl < r.Level) r.Level = lvl;
            }
        }

        private static string Ui0(double share) { return Math.Round(share * 100.0).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%"; }

        // ---------- the separate dice ----------

        /// <summary>Dice built from the seed state, the day and the supplier (never the main Rng), like the regulars' daily plan.</summary>
        private Rng LoyaltyDice(int day, string supplierId, uint salt)
        {
            uint h = 2166136261u;
            unchecked
            {
                for (int i = 0; i < supplierId.Length; i++) h = (h ^ supplierId[i]) * 16777619u;
                return new Rng(State.Rng.State ^ (uint)(day * 2654435761u) ^ h ^ salt);
            }
        }

        private const uint BadSalt = 0x0BADBA7Cu;
        private const uint SampleSalt = 0x5A3B1E5Du;

        /// <summary>
        /// Roll the bad batch for the delivery of the morning of <paramref name="morningDay"/>: each product line may be bad.
        /// Never in your first 5 days, never during the tutorial, at most 1 per supplier per 5 days, at most 1 per morning.
        /// Returns the held-back line, or null. Marks the supplier's last bad day.
        /// </summary>
        internal PendingBad PickBadBatch(List<KeyValuePair<string, int>> lines, int morningDay, Dictionary<string, double> cost = null)
        {
            if (morningDay - State.Mode.FirstDay + 1 < Balance.Loyalty.BadFirstDay || State.Tutorial.On) return null;   // days played
            for (int si = 0; si < Catalog.Suppliers.Length; si++)
            {
                SupplierDef s = Catalog.Suppliers[si];
                SupplierRel rel;
                if (State.Suppliers.By.TryGetValue(s.Id, out rel) && rel.LastBadDay > 0 && morningDay - rel.LastBadDay < Balance.Loyalty.BadGapDays) continue;
                double chance = BadBatchChance(s.Id);
                Rng dice = LoyaltyDice(morningDay, s.Id, BadSalt);
                for (int pi = 0; pi < Catalog.Products.Length; pi++)
                {
                    ProductDef p = Catalog.Products[pi];
                    if (p.SupplierId != s.Id) continue;
                    int packs = 0;
                    for (int li = 0; li < lines.Count; li++) if (lines[li].Key == p.Id) packs = lines[li].Value;
                    if (packs <= 0) continue;
                    if (!dice.Chance(chance)) continue;
                    State.Suppliers.Get(s.Id).LastBadDay = morningDay;
                    int tier = TierOf(p.Id);
                    return new PendingBad { Product = p.Id, Packs = packs, Tier = tier, Paid = Math.Round(cost != null ? cost[p.Id] : OrderLineCost(p.Id, packs), 2, MidpointRounding.AwayFromZero) };
                }
            }
            return null;
        }

        /// <summary>Does this Partner's morning include a free sample? (Own dice, 10%.)</summary>
        internal bool RollSample(string supplierId, int morningDay)
        {
            return SupplierLevel(supplierId) >= Balance.Loyalty.ReserveLevel && LoyaltyDice(morningDay, supplierId, SampleSalt).Chance(Balance.Loyalty.SampleChance);
        }

        /// <summary>The cheapest product of a supplier that can be ordered for tomorrow's season (null if none).</summary>
        private ProductDef CheapestProduct(string supplierId)
        {
            ProductDef best = null;
            for (int i = 0; i < Catalog.Products.Length; i++)
            {
                ProductDef p = Catalog.Products[i];
                if (p.SupplierId != supplierId || !CanOrderProduct(p) || IdleGrocery(p)) continue;   // step 4.7
                if (best == null || p.PackPrice < best.PackPrice) best = p;
            }
            return best;
        }

        /// <summary>The overnight delivery: points, the bad batch roll (held back), the stock, and the Partners' free samples. Runs before the day number goes up.</summary>
        private bool LoyaltyDeliver(List<KeyValuePair<string, int>> lines)
        {
            int night = State.Day;
            int morning = night + 1;
            bool any = false;
            // step 3.6: what each line costs is worked out once, before any level-up, so payment, points and stock cost agree
            Dictionary<string, double> cost = new Dictionary<string, double>();
            for (int i = 0; i < lines.Count; i++)
                if (Catalog.Product(lines[i].Key) != null) cost[lines[i].Key] = OrderLineCost(lines[i].Key, lines[i].Value);
            NoteStandingDelivery(lines);
            LoyaltyEarn(lines, night, cost);
            State.Suppliers.MorningLines.Clear();   // the lines of the overnight delivery (saved with the morning)
            LoyaltyCheckLevels(State.Suppliers.MorningLines);
            State.Suppliers.Pending = PickBadBatch(lines, morning, cost);
            if (lines.Count > 0) State.Suppliers.LastTiers.Clear();   // the tiers go with LastOrder, which only changes when something was ordered
            for (int i = 0; i < lines.Count; i++)
            {
                ProductDef p = Catalog.Product(lines[i].Key);
                if (p == null || lines[i].Value <= 0) continue;
                int tier = TierOf(p.Id);
                any = true;
                if (tier > 0) State.Suppliers.LastTiers[p.Id] = tier;
                if (State.Suppliers.Pending != null && State.Suppliers.Pending.Product == p.Id) continue;   // held back until the player answers
                AcceptStock(p.ItemId, p.Portions * lines[i].Value, TierQuality(p, tier), cost[p.Id]);
            }
            State.PendingTiers.Clear();
            for (int si = 0; si < Catalog.Suppliers.Length; si++)
            {
                SupplierDef s = Catalog.Suppliers[si];
                if (!RollSample(s.Id, morning)) continue;
                ProductDef p = CheapestProduct(s.Id);
                if (p == null) continue;
                AcceptStock(p.ItemId, p.Portions, p.Quality, 0.0);
                string text = s.Name + " added a free pack of " + p.Short + ". Thanks for being a partner!";
                Events.RaiseNotice(text);
                State.Suppliers.MorningLines.Add(s.Name + " added a free pack of " + p.Short + ".");
            }
            return any;
        }

        // ---------- the bad batch moment ----------

        private Moment BuildBadMoment()
        {
            PendingBad b = State.Suppliers.Pending;
            ProductDef p = b == null ? null : Catalog.Product(b.Product);
            if (p == null) { State.Suppliers.Pending = null; return null; }
            SupplierDef s = Catalog.Supplier(p.SupplierId);
            int portions = p.Portions * b.Packs;
            int toss = (int)Math.Ceiling(portions * Balance.Loyalty.DiscountWaste - 1e-9);
            Moment m = new Moment { Id = MomentIds.BadBatch, Subject = p.Id, Title = "This box of " + p.Short + " looks off.",
                Text = "The delivery from " + s.Name + " doesn't look right: a few are discoloured." };
            m.Options.Add(new MomentOption { Label = "Send it back", Detail = "Full refund of " + Wallet.Money(b.Paid) + ". Nothing goes into stock, so you may be short today." });
            m.Options.Add(new MomentOption { Label = "Use it anyway", Detail = "All " + portions + " go into stock at " + Math.Max(1, TierQuality(p, b.Tier) - 1) + " stars. The stand gets a bit dirtier." });
            m.Options.Add(new MomentOption { Label = "Ask for a discount",
                Detail = Wallet.Money(DiscountRefundOf(b.Paid)) + " back, " + toss + " thrown out, the rest at normal quality. " + s.Name + " remembers (-" + Balance.Loyalty.DiscountPointsLost + " points)." });
            return m;
        }

        /// <summary>"Ask for a discount" gives back this much of the line (to the cent). The moment text and the refund both use it.</summary>
        private static double DiscountRefundOf(double paid) { return Math.Round(paid * Balance.Loyalty.DiscountRefund, 2, MidpointRounding.AwayFromZero); }

        private void ApplyBadBatch(int index)
        {
            PendingBad b = State.Suppliers.Pending;
            ProductDef p = b == null ? null : Catalog.Product(b.Product);
            State.Suppliers.Pending = null;
            if (p == null) return;
            SupplierDef s = Catalog.Supplier(p.SupplierId);
            int portions = p.Portions * b.Packs;
            int stars = TierQuality(p, b.Tier);
            string line;
            if (index == 0)
            {
                State.Wallet.Add(b.Paid);
                State.Ledger.OpenCash += b.Paid;   // the refund undoes last night's payment, so it is not "profit"
                line = "Bad batch from " + s.Name + ": sent back (" + Wallet.Money(b.Paid) + " refunded).";
            }
            else if (index == 1)
            {
                AcceptStock(p.ItemId, portions, Math.Max(1.0, stars - Balance.Loyalty.UseAnywayStars), b.Paid, HalfNights(p.ItemId));
                Dirt(Balance.Loyalty.UseAnywayDirt);
                State.UsedBadBatchDay = State.Day;
                InspectorSooner();   // step 2.5
                line = "Bad batch from " + s.Name + ": used anyway (one star lower).";
            }
            else
            {
                double refund = DiscountRefundOf(b.Paid);
                State.Wallet.Add(refund);
                State.Ledger.OpenCash += refund;
                int toss = Math.Min(portions, (int)Math.Ceiling(portions * Balance.Loyalty.DiscountWaste - 1e-9));
                double net = b.Paid - refund;
                AcceptStock(p.ItemId, portions - toss, stars, net * (portions - toss) / portions, HalfNights(p.ItemId));
                Stats.Tossed += toss;
                Stats.TossedCost += net * toss / portions;
                Stats.BadBatchCost += net * toss / portions;   // step 6.13
                SupplierRel r = State.Suppliers.Get(s.Id);
                r.Points = Math.Max(0, r.Points - Balance.Loyalty.DiscountPointsLost);
                line = "Bad batch from " + s.Name + ": got " + Wallet.Money(refund) + " back, " + toss + " thrown out.";
                LoyaltyCheckLevels(Stats.SupplierLines);   // the remembered level drops quietly
            }
            Stats.SupplierLines.Add(line);
            Events.RaiseNotice(line);
        }

        /// <summary>The "Suppliers: ..." line of the day report ("" when nothing happened).</summary>
        private static string SuppliersLine(List<string> lines)
        {
            if (lines.Count == 0) return "";
            StringBuilder sb = new StringBuilder("Suppliers:");
            for (int i = 0; i < lines.Count; i++) sb.Append(' ').Append(lines[i]);
            return sb.ToString();
        }
    }
}
