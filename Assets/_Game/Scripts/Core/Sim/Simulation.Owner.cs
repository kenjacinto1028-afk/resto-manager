using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 5B.1 owner skills (spec docs/specs/5b.1-owner-skills.md, section 9 wins): points, learning, the signature dish, starting
    /// again, and the one question every effect asks: <see cref="OwnerHas"/>. Numbers: <see cref="Balance.Owner"/>; state: <see cref="OwnerState"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string SkillOwnedText = "You already have it.";
        public const string SignatureNeedsSkillText = "Learn Signature dish first.";
        public const string SignatureNotMasteredText = "Master this food first, or learn Signature dish.";
        public const string SignatureMidnightText = "You can only change it at midnight.";
        public const string SignatureFoodText = "Pick a food, not a drink.";
        public const string SignatureOffText = "It is not on your menu.";
        public const string ResetMidnightText = "You can only start again at midnight.";
        public const string NoSkillsText = "You have no skills to give back.";
        public const string SkillPointNotice = "You earned a skill point. See Goals, My skills.";

        private int _pointsSeen;   // not saved: what was earned when the game was made or loaded, then as of last midnight

        public bool OwnerHas(string id) { return State.Owner.Skills.Contains(id); }

        public int PointsEarned { get { return OwnerCatalog.PointsFor(State.ChaptersCompleted, State.LifetimeServed); } }
        public int PointsSpent { get { return OwnerCatalog.CostOf(State.Owner.Skills); } }
        public int PointsFree { get { return Math.Max(0, PointsEarned - PointsSpent); } }

        // ---------- learning ----------

        public string SkillBlockReason(string id)
        {
            OwnerSkillDef d = OwnerCatalog.ById(id);
            if (d == null) return "Unknown skill.";
            if (OwnerHas(id)) return SkillOwnedText;
            OwnerSkillDef before = OwnerCatalog.Before(d);
            if (before != null && !OwnerHas(before.Id)) return "Learn " + before.Name + " first.";
            int need = d.Cost - PointsFree;
            if (need > 0) return "You need " + need + (need == 1 ? " more point." : " more points.");
            return Phase == DayPhase.GameOver ? "The game is over." : null;
        }

        /// <summary>Learn a skill, day or midnight. It works at once.</summary>
        public bool LearnSkill(string id)
        {
            if (SkillBlockReason(id) != null) return false;
            State.Owner.Skills.Add(id);
            return true;
        }

        // ---------- the signature dish ----------

        public string SignatureBlockReason(string itemId)
        {
            if (!OwnerHas(OwnerCatalog.Chef5) && !IsMastered(itemId)) return MasteryFoodsAtLeast(MasteryState.MaxLevel) > 0 ? SignatureNotMasteredText : SignatureNeedsSkillText;
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (Phase != DayPhase.Midnight) return SignatureMidnightText;
            if (!OwnerCatalog.IsFood(itemId)) return SignatureFoodText;
            return OnSale(itemId) ? null : SignatureOffText;
        }

        public bool SetSignature(string itemId)
        {
            if (SignatureBlockReason(itemId) != null) return false;
            State.Owner.Signature = itemId;
            return true;
        }

        /// <summary>The foods that can be picked as the signature dish: any with the skill, else the Mastered ones.</summary>
        public List<string> SignatureChoices()
        {
            List<string> l = new List<string>();
            for (int i = 0; i < Catalog.Items.Length; i++) if (OwnerCatalog.IsFood(Catalog.Items[i].Id) && OnSale(Catalog.Items[i].Id) && (OwnerHas(OwnerCatalog.Chef5) || IsMastered(Catalog.Items[i].Id))) l.Add(Catalog.Items[i].Id);
            return l;
        }

        /// <summary>The signature dish is chosen but not on sale: it does nothing until it is back.</summary>
        public bool SignatureOffMenu { get { return State.Owner.Signature.Length > 0 && !OnSale(State.Owner.Signature); } }

        /// <summary>Is this item the signature dish and does it count? (Needs the skill, or the food Mastered.)</summary>
        public bool IsSignature(string itemId) { return itemId != null && State.Owner.Signature == itemId && (OwnerHas(OwnerCatalog.Chef5) || IsMastered(itemId)); }

        /// <summary>How much more often guests pick this dish of the cuisine they want (exactly 1 unless it is the signature).</summary>
        internal double SignatureWeight(string itemId)
        {
            if (!IsSignature(itemId)) return 1.0;
            return OwnerHas(OwnerCatalog.Chef5) ? Balance.Owner.SignatureWeight : Balance.Mastery.SignatureWeight;
        }

        /// <summary>The hot dog, burger and fries are not picked from a list, so a Mastered signature raises their own chance. With the skill: as before.</summary>
        internal double ClassicPick(string itemId) { return !OwnerHas(OwnerCatalog.Chef5) && IsSignature(itemId) ? Balance.Mastery.SignatureWeight : 1.0; }

        private bool HoldsSignature(Order od)
        {
            return IsSignature(od.Dish) || IsSignature(od.Side) || IsSignature(od.Dessert)
                || (od.Dog && IsSignature(Catalog.HotDog)) || (od.Burger && IsSignature(Catalog.Burger)) || (od.Fries && IsSignature(Catalog.Fries));
        }

        /// <summary>Taste test and the signature dish on top of the food's own quality, never above the cap.</summary>
        internal double OwnerQuality(Order od, double quality)
        {
            double bonus = (OwnerHas(OwnerCatalog.Chef2) ? Balance.Owner.TasteQuality : 0.0) + (OwnerHas(OwnerCatalog.Chef5) && HoldsSignature(od) ? Balance.Owner.SignatureQuality : 0.0);
            return bonus > 0 ? Math.Min(Balance.Suppliers.QualityCap, quality + bonus) : quality;
        }

        // ---------- starting again ----------

        public string ResetSkillsBlockReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            if (State.Owner.Skills.Count == 0) return NoSkillsText;
            if (Phase != DayPhase.Midnight) return ResetMidnightText;
            int again = State.Owner.LastResetDay + Balance.Owner.ResetEveryDays;
            if (State.Owner.LastResetDay > 0 && State.Day < again) return "Once every " + Balance.Owner.ResetEveryDays + " days: again on day " + again + ".";
            return State.Wallet.CanAfford(Balance.Owner.ResetPrice) ? null : "You need " + Dollars(Balance.Owner.ResetPrice) + ".";
        }

        /// <summary>All points back for a fee. The signature dish goes too unless it is Mastered, and a menu that no longer fits is trimmed.</summary>
        public bool ResetSkills()
        {
            if (ResetSkillsBlockReason() != null) return false;
            State.Wallet.Spend(Balance.Owner.ResetPrice);
            State.Ledger.Equipment += Balance.Owner.ResetPrice;
            State.Owner.Skills.Clear();
            if (State.Mastery.Level(State.Owner.Signature) < MasteryState.MaxLevel) State.Owner.Signature = "";   // step 11.2
            State.Owner.LastResetDay = State.Day;
            FitNewItems(new HashSet<string>());
            return true;
        }

        // ---------- money ----------

        /// <summary>What you pay for a place with this list rent.</summary>
        public double RentNow(double listRent)
        {
            return OwnerHas(OwnerCatalog.Ty3) ? Math.Round(listRent * Balance.Owner.RentFactor, MidpointRounding.AwayFromZero) : listRent;
        }

        /// <summary>What you pay your own people for this much pay (temps, training and fees are not touched).</summary>
        public double PayNow(double pay) { return OwnerHas(OwnerCatalog.Ty4) ? pay * Balance.Owner.PayFactor : pay; }

        /// <summary>The share of an app order the delivery app keeps.</summary>
        public double AppFeeShare { get { return OwnerHas(OwnerCatalog.Ty2) ? Balance.Owner.AppFeeShare : Balance.Delivery.FeeShare; } }

        // ---------- midnight ----------

        /// <summary>Points earned since last midnight: a notice, and the number for the report.</summary>
        private int OwnerMidnight()
        {
            int gained = Math.Max(0, PointsEarned - _pointsSeen);
            _pointsSeen = PointsEarned;
            if (gained > 0) Events.RaiseNotice(gained == 1 ? SkillPointNotice : "You earned " + gained + " skill points. See Goals, My skills.");
            return gained;
        }
    }
}
