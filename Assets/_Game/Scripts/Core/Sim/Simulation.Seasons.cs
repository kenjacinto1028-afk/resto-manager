using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>This year's running totals for the New Year's Eve "year in review" (step 1.2). Saved in the "year" block.</summary>
    public sealed class YearTotals
    {
        public int Served;
        public double Sales;
        public int BestDay;          // most guests served in one day this year
        public int BestDayNumber;    // which game day that was

        internal void Clear() { Served = 0; Sales = 0; BestDay = 0; BestDayNumber = 0; }
    }

    /// <summary>
    /// Seasons, the seasonal menu and holidays (step 1.2, UNITY-PLAN B6, spec docs/specs/1.2-seasons-holidays.md).
    /// The season comes from the day number (see <see cref="Calendar"/>); a holiday replaces the random event of its day.
    /// </summary>
    public sealed partial class Simulation
    {
        private double _candyUntil;
        private bool _holidayMomentDone;
        private bool _countdownDone;

        // ---------- what the view can read ----------

        public Season Season { get { return Calendar.SeasonOf(State.Day); } }
        public int DayOfSeason { get { return Calendar.DayOfSeason(State.Day); } }
        public int Year { get { return Calendar.YearOf(State.Day); } }
        /// <summary>Today's holiday, or null.</summary>
        public EventDef Holiday { get { return State.TodayEvent.IsHoliday ? State.TodayEvent : null; } }
        /// <summary>It is a snow day: snow falls all day (the view draws it).</summary>
        public bool Snowing { get { return State.TodayEvent.Snow; } }
        /// <summary>The kids got candy: more passersby stop for the rest of the day.</summary>
        public bool CandyGiven { get { return State.Clock.Minute < _candyUntil; } }
        public YearTotals YearTotals { get { return State.Year; } }

        /// <summary>
        /// Can this item be sold today? You must own it, seasonal items only in their season, and it must not be
        /// switched off the menu. Hot dog and soda always; everything else after its upgrade (or machine).
        /// </summary>
        public bool Sellable(string itemId) { return OnSale(itemId) && !PowerOff(itemId) && SushiReason(itemId) == null; }   // step 4.5: not while the power is cut

        /// <summary>On the menu and in season (a power cut does not change what is on the menu).</summary>
        private bool OnSale(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            return d != null && OwnsItem(itemId) && Catalog.InSeason(d.OnlyIn, Season) && !SwitchedOff(itemId) && !WaitsForNoodles(itemId);   // step 3.7: not switched off (menu pack 11: udon waits for its noodles)
        }

        /// <summary>"Back in Winter" for a seasonal item out of season, null otherwise.</summary>
        public string OutOfSeasonText(string itemId)
        {
            MenuItemDef d = Catalog.Item(itemId);
            if (d == null || d.OnlyIn == null || d.OnlyIn.Value == Season) return null;
            return "Back in " + Calendar.Name(d.OnlyIn.Value);
        }

        /// <summary>True in the first 3 days of a season ("limited time!").</summary>
        public bool SeasonLaunch { get { return DayOfSeason <= Balance.Seasons.LaunchDays; } }

        /// <summary>A seasonal item is on sale and in stock right now.</summary>
        public bool SeasonalOnSale
        {
            get
            {
                for (int i = 0; i < Catalog.Items.Length; i++)
                {
                    MenuItemDef d = Catalog.Items[i];
                    if (d.OnlyIn != null && Sellable(d.Id) && (d.Uses != null ? Avail(d.Id) : State.Stock.Qty(d.Id)) > 0) return true;   // menu pack 13: a seasonal dish has ingredients, not stock
                }
                return false;
            }
        }

        // ---------- multipliers used by demand ----------

        /// <summary>Season x holiday walkers right now: summer x1.1 (evenings x1.2 more), winter x0.85, holidays' late crowd.</summary>
        internal double SeasonWalkerMultiplier()
        {
            int s = (int)Season;
            double h = State.Clock.Hour;
            double m = Balance.Seasons.Walkers[s];
            if (h >= Balance.Seasons.EveningFromHour && h < Balance.Seasons.EveningToHour) m *= Balance.Seasons.EveningWalkers[s];
            if (h >= 20.0) m *= LateMultiplierHere;
            return m;
        }

        /// <summary>Season x seasonal menu x candy on the stop chance: summer food x0.9, a seasonal item on sale x1.05, candy x1.15.</summary>
        internal double SeasonStopMultiplier()
        {
            double m = Balance.Seasons.FoodInterest[(int)Season];
            if (SeasonalOnSale) m *= Balance.Seasons.SeasonalStopBoost;
            if (CandyGiven) m *= Balance.Seasons.CandyStopBoost;
            return m;
        }

        internal double BurgerCrave { get { return Balance.Seasons.BurgerCrave[(int)Season]; } }

        /// <summary>
        /// Share of drinkers who pick a seasonal drink (berry tea, pumpkin lemonade, peppermint cocoa): band share x weather or
        /// holiday x "limited time" x price factor, capped at 60%.
        /// </summary>
        public double SeasonalDrinkChance(string drinkId)
        {
            int band = Demand.CraveIndex(State.Clock.Hour);
            EventDef ev = State.TodayEvent;
            double share, f = 1.0;
            switch (drinkId)
            {
                case Catalog.BerryTea:
                    share = Balance.Seasons.BerryTeaShare[band];
                    if (ev.HeatWave) f = Balance.Seasons.BerryHeatMultiplier;
                    break;
                case Catalog.PumpkinLemonade:
                    share = Balance.Seasons.PumpkinShare[band];
                    f = ev.PumpkinMultiplier;
                    break;
                case Catalog.PeppermintCocoa:
                    share = Balance.Seasons.PeppermintShare[band];
                    if (Raining || ev.Rain || ev.Snow) f = Balance.Seasons.PeppermintWeatherMultiplier;
                    f *= ev.CocoaMultiplier;
                    break;
                default:
                    return 0.0;
            }
            if (SeasonLaunch) f *= Balance.Seasons.LaunchBoost;
            double p = Pricing.Fair(drinkId) / GuestPrice(drinkId);
            p = Math.Max(Balance.Drinks.PriceFactorMin, Math.Min(Balance.Drinks.PriceFactorMax, p));
            return Math.Min(Balance.Drinks.ChanceCap, share * f * p);
        }

        /// <summary>Chance a fries eater switches to spring herb fries: 35% x price factor x "limited time", cap 60%.</summary>
        public double HerbFriesChance()
        {
            double p = Pricing.Fair(Catalog.HerbFries) / GuestPrice(Catalog.HerbFries);
            p = Math.Max(Balance.Drinks.PriceFactorMin, Math.Min(Balance.Drinks.PriceFactorMax, p));
            double c = Balance.Seasons.HerbPickChance * p * (SeasonLaunch ? Balance.Seasons.LaunchBoost : 1.0);
            return Math.Min(Balance.Seasons.HerbPickCap, c);
        }

        /// <summary>One line on what a season changes (toast and paper).</summary>
        public static string SeasonBlurb(Season s)
        {
            switch (s)
            {
                case Season.Summer: return "More people out, especially in the evening. Heat waves are twice as likely and cold drinks sell more; hot food a little less.";
                case Season.Autumn: return "Showers are more common. Comfort food is in: burgers and chili dogs sell more.";
                case Season.Winter: return "Fewer people out and snow days instead of heat waves. Hot drinks sell 1.5x, cold drinks much less.";
                default: return "Spring showers come and go. Blossoms on the street and a normal crowd.";
            }
        }

        // ---------- morning, midnight and moments ----------

        private void SeasonMorning()
        {
            FitWinterDishes();   // menu pack 13
            _candyUntil = 0;
            _holidayMomentDone = false;
            _countdownDone = false;
        }

        /// <summary>Tomorrow's event: 25% quiet, else a pick from this season's list; a holiday replaces it (the dice are still rolled).</summary>
        internal string RollEvent(int day)
        {
            Season s = Calendar.SeasonOf(day);
            string id = Rng.Chance(Balance.Events.QuietDayChance) ? Catalog.EventQuiet : Rng.Pick(Catalog.EventPool(s)).Id;
            EventDef hol = Calendar.HolidayOn(day);
            return hol != null ? hol.Id : id;
        }

        /// <summary>Midnight: add today to the year's totals (before the paper, so New Year's Eve counts itself).</summary>
        private void YearMidnight()
        {
            YearTotals y = State.Year;
            y.Served += Stats.Served;
            y.Sales += State.Ledger.Sales;
            if (Stats.Served > y.BestDay) { y.BestDay = Stats.Served; y.BestDayNumber = State.Day; }
        }

        /// <summary>The holiday moment (trick-or-treat, gifts) takes the day's first moment slot. True when one was offered.</summary>
        private bool TryHolidayMoment()
        {
            if (_holidayMomentDone) return false;
            EventDef h = Holiday;
            if (h == null) return false;
            if (h.Id == Catalog.HolHarvest || (h.Id == Catalog.HolWinter && MetRegulars().Count > 0) || (h.Id == Catalog.HolLunar && NewContentUnlocked))
            {
                bool shown = OfferMoment(h.Id == Catalog.HolHarvest ? MomentIds.TrickOrTreat : h.Id == Catalog.HolLunar ? MomentIds.LionDance : MomentIds.Gifts);
                if (shown) _holidayMomentDone = true;
                return shown;
            }
            return false;
        }

        /// <summary>New Year's Eve: "Happy New Year!" at 23:59 (once).</summary>
        private void TickSeasons()
        {
            if (_countdownDone || State.TodayEvent.Id != Catalog.HolNewYear) return;
            if (State.Clock.Minute < Balance.Seasons.NewYearCountdownMinute) return;
            _countdownDone = true;
            Events.RaiseNotice("3... 2... 1... Happy New Year! The whole street cheers.");
        }

        private List<Regular> MetRegulars()
        {
            List<Regular> l = new List<Regular>();
            for (int i = 0; i < State.Regulars.All.Count; i++) if (State.Regulars.All[i].Met && !IsAway(State.Regulars.All[i].Def.Id)) l.Add(State.Regulars.All[i]);
            return l;
        }

        private Moment BuildHolidayMoment(string id)
        {
            double cash = State.Wallet.Cash;
            if (id == MomentIds.TrickOrTreat)
            {
                Moment m = new Moment { Id = id, Title = "Trick or treat!", Text = "A little crowd of kids in costumes (a pumpkin, two ghosts and a very small dragon) lines up at the window: \"Trick or treat!\"" };
                m.Options.Add(new MomentOption { Label = "Hand out candy", Detail = Wallet.Money(Balance.Seasons.CandyCost) + ": parents remember. More passersby stop for the rest of the day", DisabledReason = cash < Balance.Seasons.CandyCost ? "Not enough cash." : null });
                m.Options.Add(new MomentOption { Label = "Sorry, no candy", Detail = "Nothing changes" });
                return m;
            }
            if (id == MomentIds.Gifts)
            {
                List<Regular> met = MetRegulars();
                if (met.Count == 0) return null;
                double cost = Balance.Seasons.GiftCostEach * met.Count;
                Moment m = new Moment { Id = id, Title = "Gifts for your regulars?", Text = "It's the winter holidays. A small wrapped treat by the till for each regular you know (" + met.Count + ") would go a long way." };
                m.Options.Add(new MomentOption { Label = "Wrap a gift for each", Detail = Wallet.Money(cost) + ": +1 heart with every regular you've met", DisabledReason = cash < cost ? "Not enough cash." : null });
                m.Options.Add(new MomentOption { Label = "Just a card this year", Detail = "Nothing changes" });
                return m;
            }
            return null;
        }

        /// <summary>Apply the answer to a holiday moment. Returns false if it was not one.</summary>
        private bool ApplyHolidayMoment(Moment m, int index)
        {
            if (m.Id == MomentIds.TrickOrTreat)
            {
                if (index == 0)
                {
                    Spend(Balance.Seasons.CandyCost);
                    _candyUntil = Balance.Time.MidnightMinute;
                    Events.RaiseNotice("Happy little monsters! Word gets around the parents.");
                }
                else Events.RaiseNotice("The kids shuffle on to the next door.");
                return true;
            }
            if (m.Id == MomentIds.Gifts)
            {
                if (index == 0)
                {
                    List<Regular> met = MetRegulars();
                    Spend(Balance.Seasons.GiftCostEach * met.Count);
                    for (int i = 0; i < met.Count; i++) GainHeart(met[i]);
                    Events.RaiseNotice("Gifts wrapped. Every regular gets one: +1 heart each.");
                }
                else Events.RaiseNotice("A card on the counter wishes everyone happy holidays.");
                return true;
            }
            return false;
        }
    }
}
