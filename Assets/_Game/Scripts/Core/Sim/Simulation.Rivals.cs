using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 4.4 rivals and critics per street (spec docs/specs/4.4-rivals-critics.md). Marco keeps the corner; each rented street has
    /// its own rival and critic. Every new roll has its own dice (seed + day); only the existing "goes to the rival" roll uses the main dice.
    /// </summary>
    public sealed partial class Simulation
    {
        public StreetRivalBook StreetRivals { get { return State.StreetRivals; } }
        public CriticBook Critics { get { return State.Critics; } }

        /// <summary>Marco's stand is open for you: only while you are at the corner.</summary>
        public bool MarcoHere { get { return Rules.Rival && State.Rival.Active && !AtRestaurant && MarcoDeal != "closed"; } }

        /// <summary>Is this rival at your truck's event today?</summary>
        public bool AtYourEvent(StreetRival r) { return r.Def.Events && TruckToday != null && TruckToday.Day == State.Day && TruckToday.TinaHere; }

        /// <summary>The street rival standing on your street right now, or null.</summary>
        public StreetRival StreetRivalNow
        {
            get
            {
                if (!AtRestaurant || !Rules.Rival) return null;
                StreetRival r = State.StreetRivals.OnStreet(City.Here);
                if (r == null || !r.Active || AtYourEvent(r)) return null;
                RivalSpot spot = r.Def.SpotOn(City.Here);
                double m = State.Clock.Minute;
                return m >= spot.From && m < spot.To ? r : null;
            }
        }

        /// <summary>The shop across the road right now ("" = nobody).</summary>
        public string RivalShopNow
        {
            get
            {
                if (MarcoHere) return Rival.ShopName;
                StreetRival r = StreetRivalNow;
                return r == null ? "" : r.Def.Shop;
            }
        }

        /// <summary>
        /// Your price level: your price ÷ the fair price, averaged over everything on your menu (in stock or not).
        /// </summary>
        public double MyPriceLevel
        {
            get
            {
                double sum = 0;
                int n = 0;
                for (int i = 0; i < Catalog.Items.Length; i++)
                {
                    MenuItemDef d = Catalog.Items[i];
                    if (!OwnsItem(d.Id) || SwitchedOff(d.Id) || !Catalog.InSeason(d.OnlyIn, Season) || WaitsForNoodles(d.Id)) continue;
                    sum += FeltRatio(State.Prices.Get(d.Id) / Pricing.Fair(d.Id));   // step 5.3
                    n++;
                }
                return n > 0 ? sum / n : 1.0;
            }
        }

        /// <summary>Step 4.9: a restaurant with its own dishes is more interesting than a stand (+0.03 a dish on the menu, at most +0.30).</summary>
        private double AppealDishes()
        {
            int n = 0;
            for (int i = 0; i < Catalog.Items.Length; i++) if (Catalog.Items[i].Uses != null && OnSale(Catalog.Items[i].Id)) n++;
            return Math.Min(Balance.StreetRival.DishBonusMax, Balance.StreetRival.DishBonus * n);
        }

        /// <summary>Your appeal against a street rival: like <see cref="MyAppeal"/>, but your price level against theirs.</summary>
        public double MyAppealVs(StreetRival r, bool useToday)
        {
            return AppealRating(useToday) - Balance.StreetRival.PricePenalty * (MyPriceLevel / r.Level - 1.0) + AppealVariety() + AppealDishes() + AppealSpecials();
        }

        /// <summary>The share of interested passersby a street rival takes right now on your street (0 when they are not there).</summary>
        public double StreetStealChance(StreetRival r)
        {
            if (r == null || StreetRivalNow != r) return 0.0;
            return r.StealChance(MyAppealVs(r, false), r.Def.SpotOn(City.Here), State.Clock.Minute, State.Day, QueueList.Count, HerePlace.PriceSense);
        }

        /// <summary>Is somebody open across the road, and what share of guests do they take?</summary>
        internal bool RivalOpenHere(out double chance)
        {
            chance = 0.0;
            if (MarcoHere) { chance = MarcoDeal == "partner" ? 0.0 : State.Rival.StealChance(MyAppeal(false), State.Clock.Minute); return true; }   // step 8.4
            StreetRival r = StreetRivalNow;
            if (r == null) return false;
            chance = StreetStealChance(r);
            return true;
        }

        // ---------- the morning ----------

        /// <summary>Open rivals that are due, plan this street's critic and set up today's visit.</summary>
        private void StreetMorning()
        {
            uint seed = State.Rng.State;
            for (int i = 0; Rules.Rival && i < State.StreetRivals.All.Count; i++)
            {
                StreetRival r = State.StreetRivals.All[i];
                if (r.Morning(seed, State.Day, i) && r.Def.SpotOn(City.Here) != null)
                    Events.RaiseNotice(r.Def.Shop + " opened across the street. Keep your prices fair and your ratings high.");
            }
            if (!AtRestaurant) return;
            CriticDef c = Catalog.StreetCritic(City.Here);
            if (c == null) return;
            int day;
            if (!State.Critics.Next.TryGetValue(c.Id, out day))
            {
                day = State.Day + CriticRoll(seed, c, Balance.StreetCritic.FirstMin, Balance.StreetCritic.FirstMax);
                State.Critics.Next[c.Id] = day;
            }
            if (State.Day >= day) Critic.Visit(c);
        }

        private int CriticRoll(uint seed, CriticDef c, int min, int max)
        {
            unchecked
            {
                Rng rng = new Rng(seed ^ (uint)(State.Day * 3335557771u) ^ (0x510E527Fu + (uint)Array.IndexOf(Catalog.Critics, c) * 0x9E3779B9u));
                return rng.Int(min, max);
            }
        }

        // ---------- midnight ----------

        /// <summary>The rival who competed with you today reacts, and street days are counted. Returns that rival, or null.</summary>
        private StreetRival StreetRivalsMidnight(List<StreetRival> announced)
        {
            StreetRival competed = null;
            if (!Rules.Rival) return null;   // step 7.2
            for (int i = 0; i < State.StreetRivals.All.Count; i++)
            {
                StreetRival r = State.StreetRivals.All[i];
                double mine = 0;
                int lost = 0;
                string where = null;
                if (AtYourEvent(r))   // an event wins over the street: one competition a day
                {
                    TruckDay t = TruckToday;
                    mine = t.AppealVsTina;
                    lost = t.LostToTina;
                    where = t.Event.Id;
                }
                else if (AtRestaurant && r.Active)
                {
                    RivalSpot spot = r.Def.SpotOn(City.Here);
                    if (spot != null && Math.Min(State.Clock.CloseMinute, spot.To) - Math.Max(State.Clock.OpenMinute, spot.From) >= Balance.StreetRival.MinMinutes)
                    {
                        mine = MyAppealVs(r, true);
                        lost = Stats.WentToRival;
                        where = City.Here;
                    }
                }
                if (where != null)
                {
                    unchecked { r.Midnight(new Rng(_tasteSeed ^ (uint)(State.Day * 1812433253u) ^ (0x1F83D9ABu + (uint)i * 0x9E3779B9u)), mine, lost, where); }
                    competed = r;
                }

                if (!AtRestaurant || r.Def.SpotOn(City.Here) == null) continue;
                r.DaysSeen++;
                if (!r.Active && !r.Announced && r.DaysSeen >= Balance.StreetRival.OpenAfterNights)
                {
                    r.Announced = true;
                    r.OpensDay = State.Day + 1;
                    announced.Add(r);
                }
            }
            return competed;
        }

        /// <summary>Tonight's reviews: the street critic's and the festival critic's. Call after the "known as" label.</summary>
        private List<ReviewEffect> CriticsMidnight()
        {
            List<ReviewEffect> tonight = new List<ReviewEffect>();
            CriticDef c = Critic.Def;
            if (c != null && Critic.State != CriticState.Waiting)
            {
                tonight.Add(Review(c, Critic.State == CriticState.Done ? Critic.Rating : 0));
                int gap = CriticRoll(_tasteSeed, c, Balance.StreetCritic.GapMin, Balance.StreetCritic.GapMax);
                if (IsSpecialist) gap = (int)Math.Round(gap * Balance.StreetCritic.SpecialistGap);
                if (FineDining) gap = Balance.Chef.FineCriticGap;   // step 5.3: once a week
                if (InCity(World.Rivermouth)) gap = Math.Max(1, gap / 2);   // step 9.4
                State.Critics.Next[c.Id] = State.Day + gap;
            }
            if (TruckToday != null && TruckToday.Day == State.Day && TruckToday.CriticToday)
                tonight.Add(Review(Catalog.Critic(Catalog.CriticFestival), TruckToday.CriticStars));
            return tonight;
        }

        private ReviewEffect Review(CriticDef c, int stars)
        {
            ReviewEffect e = new ReviewEffect
            {
                Day = State.Day, CriticId = c.Id, Stars = stars, Delta = ReviewEffect.DeltaFor(stars), UntilDay = State.Day + Balance.StreetCritic.ReviewDays
            };
            State.Critics.Add(e);
            return e;
        }

        /// <summary>"Reviews: +0.2 (5 days left)" while any review runs, else "".</summary>
        public string ReviewsText
        {
            get
            {
                int day = State.Day + (Phase == DayPhase.Midnight ? 1 : 0), left = 0;
                for (int i = 0; i < State.Critics.Reviews.Count; i++)
                {
                    ReviewEffect e = State.Critics.Reviews[i];
                    if (e.Delta != 0) left = Math.Max(left, e.DaysLeft(day));
                }
                if (left == 0) return "";
                return "Reviews: " + SignedRep(State.Critics.DeltaOn(day)) + " (" + left + (left == 1 ? " day left)" : " days left)");
            }
        }

        public static string SignedRep(double v)
        {
            return (v > 0 ? "+" : "") + v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
