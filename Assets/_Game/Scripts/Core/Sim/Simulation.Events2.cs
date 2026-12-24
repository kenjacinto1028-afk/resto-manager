using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 4.5 new events and upgrades (spec docs/specs/4.5-moments-events-upgrades.md, sections 2 and 4). Every new roll has its own
    /// dice (seed + day). With no new event, no moment answered and no upgrade placed, every multiplier here is exactly 1.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Everything new in step 4.5 starts with Chapter 4.</summary>
        public bool NewContentUnlocked { get { return State.UnlockChapters >= Balance.Moments2.UnlockChapters; } }

        public Spell Spell { get { return State.Spell; } }
        public Moments2State Moments2 { get { return State.Moments2; } }

        private Rng Dice45(uint salt)
        {
            unchecked { return new Rng(_tasteSeed ^ (uint)(State.Day * 2971215073u) ^ salt); }
        }

        // ---------- events ----------

        /// <summary>
        /// The event of <paramref name="day"/> after the old roll: a holiday stays, then a running spell, then (from Chapter 4) a 15%
        /// chance of a new event, else what the old roll said.
        /// </summary>
        internal string NewEventFor(int day, string rolled)
        {
            if (Calendar.HolidayOn(day) != null) return rolled;
            if (State.Spell.Covers(day)) return State.Spell.Id;
            State.Spell.Clear();
            if (!NewContentUnlocked) return rolled;
            Rng rng;
            unchecked { rng = new Rng(_tasteSeed ^ (uint)(day * 2971215073u) ^ 0x4E455745u); }
            if (!rng.Chance(Balance.Events2.NewEventChance)) return rolled;
            Season s = Calendar.SeasonOf(day);
            List<EventDef> allowed = new List<EventDef>();
            for (int i = 0; i < Catalog.NewEvents.Length; i++)
            {
                EventDef e = Catalog.NewEvents[i];
                if (e.Seasons == null || Array.IndexOf(e.Seasons, s) >= 0) allowed.Add(e);
            }
            EventDef pick = rng.Pick(allowed);
            StreetChange dug = State.StreetChanges.Running(City.Here, day);   // step 4.6: your main road is dug up already
            if (pick.Id == Catalog.EventRoadWorks && dug != null && dug.Def.Id == StreetChangeBook.RoadDugUp) return rolled;
            if (pick.Days > 1)
            {
                State.Spell.Set(pick.Id, day, day + pick.Days - 1);
                State.Moments2.RoadSign = false;
            }
            return pick.Id;
        }

        /// <summary>Tomorrow's headline; the later days of a spell say "Road works, day 2 of 3".</summary>
        private string NextHeadline()
        {
            Spell s = State.Spell;
            int tomorrow = State.Day + 1;
            if (State.NextEventId == s.Id && s.Covers(tomorrow) && tomorrow > s.FromDay)
                return State.NextEvent.Name + ", day " + (tomorrow - s.FromDay + 1) + " of " + (s.UntilDay - s.FromDay + 1);
            return State.NextEvent.Headline;
        }

        /// <summary>"Road works · 2 days left" while a spell is today's event, else "".</summary>
        public string SpellText
        {
            get
            {
                Spell s = State.Spell;
                if (!s.Covers(State.Day) || State.TodayEventId != s.Id) return "";
                int left = s.UntilDay - State.Day + 1;
                return State.TodayEvent.Name + " \u00B7 " + left + (left == 1 ? " day left" : " days left");
            }
        }

        /// <summary>The power is cut and this item is made on the fryer (and you did not rent a generator).</summary>
        public bool PowerOff(string itemId) { return State.TodayEvent.PowerCut && !_generator && Catalog.IsFryerItem(itemId); }

        /// <summary>"Power cut" for an item that cannot be sold today for that reason, else null.</summary>
        public string PowerCutText(string itemId) { return PowerOff(itemId) ? "Power cut" : null; }

        private double LateMultiplierHere
        {
            get
            {
                EventDef ev = State.TodayEvent;
                return ev.NightlifeLateMultiplier > 0 && HerePlace.Id == Balance.Events2.NightlifePlace ? ev.NightlifeLateMultiplier : ev.LateMultiplier;
            }
        }

        // ---------- upgrades ----------

        /// <summary>Is at least one of this item placed where you are? (An upgrade counts once however many there are.)</summary>
        public bool HasPlaced(string furnitureId)
        {
            for (int i = 0; i < State.Furniture.Items.Count; i++) if (State.Furniture.Items[i].Id == furnitureId) return true;
            return false;
        }

        private bool ShadeDay { get { return Season == Season.Summer || State.TodayEvent.HeatWave; } }
        private bool HeaterDay { get { return Season == Season.Winter || State.TodayEvent.Snow; } }
        /// <summary>The music speaker is placed and playing.</summary>
        public bool SpeakerOn { get { return !_musicOff && HasPlaced(Catalog.FurnSpeaker); } }
        /// <summary>How much longer seated guests stay.</summary>
        internal double StayFactor { get { return (SpeakerOn ? Balance.Upgrades2.SpeakerStay : 1.0) * PetStayFactor * CityStay; } }

        // ---------- multipliers ----------

        /// <summary>Walkers: school holidays, office lunch, the road works sign, the film crew and the upgrades.</summary>
        internal double Moments2WalkerMultiplier()
        {
            double h = State.Clock.Hour, m = 1.0;
            EventDef ev = State.TodayEvent;
            if (h >= Balance.Events2.AfternoonFromHour && h < Balance.Events2.AfternoonToHour) m *= ev.AfternoonMultiplier;
            if (HerePlace.Id == Balance.Events2.OfficePlace && h >= Balance.Events2.OfficeLunchFromHour && h < Balance.Events2.OfficeLunchToHour) m *= ev.OfficeLunchMultiplier;
            if (ev.Id == Catalog.EventRoadWorks && State.Moments2.RoadSign) m *= Balance.Events2.RoadWorksSignWalkers / Balance.Events2.RoadWorksWalkers;
            if (State.Clock.Minute < _filmUntil) m *= Balance.Moments2.FilmWalkers;
            if (HasPlaced(Catalog.FurnAwning))
            {
                if (ShadeDay) m *= Balance.Upgrades2.ShadeWalkers;
                if (Raining) m *= Balance.Upgrades2.ShelterWalkers;
            }
            if (HeaterDay && HasPlaced(Catalog.FurnHeater)) m *= Balance.Upgrades2.HeaterWalkers;
            if (h >= Balance.Upgrades2.NeonFromHour && HasPlaced(Catalog.FurnNeon)) m *= Balance.Upgrades2.NeonWalkers;
            return m;
        }

        /// <summary>Stop chance: yesterday's post or charity, today's charity, the lion dance and lent umbrellas.</summary>
        internal double Moments2StopMultiplier()
        {
            double m = Math.Max(_boostToday, _storyPull);   // step 8.1: boosts do not add up, the strongest counts
            if (_charityToday) m *= Balance.Moments2.CharityStop;
            if (_lionDanced) m *= Balance.Moments2.LionStop;
            if (_umbrellasOut && Raining) m *= Balance.Moments2.UmbrellaStop;
            return m;
        }

        private bool Sunny { get { return !Raining && !Snowing && !State.TodayEvent.Rain; } }

        /// <summary>Extra stars: the cat, the lion dance, and for seated guests the awning, heater, speaker and umbrellas.</summary>
        internal double Moments2RatingBonus(Guest g, List<RatingReason> why = null)
        {
            double b = 0.0;
            if (Pet.Kind != PetBook.Cat && (_catFedToday || (State.Moments2.CatFed >= Balance.Moments2.CatLivesHereAfter && Sunny))) b += Because(why, Balance.Moments2.CatRating, "The cat");
            if (_lionDanced) b += Because(why, Balance.Moments2.LionRating, "The lion dance");
            if (g.SeatIndex < 0) return b;
            if (ShadeDay && HasPlaced(Catalog.FurnAwning)) b += Because(why, Balance.Upgrades2.ShadeRating, "Shade under the awning");
            if (HeaterDay && HasPlaced(Catalog.FurnHeater)) b += Because(why, Balance.Upgrades2.HeaterRating, "Warm by the heater");
            if (SpeakerOn) b += Because(why, Balance.Upgrades2.SpeakerRating, "Music from the speaker");
            if (_umbrellasOut) b += Because(why, Balance.Moments2.UmbrellaRating, "An umbrella to sit under");
            return b;
        }

        private static double Because(List<RatingReason> why, double delta, string text)   // step 6.11
        {
            RatingReason.Add(why, RatingReason.Place, delta, text);
            return delta;
        }

        // ---------- midnight ----------

        /// <summary>The neighbour's noise fine and the heater's gas, counted as "other" spending.</summary>
        private void Moments2Bills()
        {
            if (_noiseFine)
            {
                _noiseFine = false;
                Spend(Balance.Moments2.NoiseFine);
                Events.RaiseNotice("A council warning about the noise: " + Wallet.Money(Balance.Moments2.NoiseFine) + " fine.");
            }
            if (Season == Season.Winter && State.Clock.CloseMinute > State.Clock.OpenMinute && HasPlaced(Catalog.FurnHeater)) Spend(Balance.Upgrades2.HeaterGas);
        }

        /// <summary>Count the days people have worked, and let whoever went home ill recover a little.</summary>
        private void Moments2Staff()
        {
            for (int i = 0; i < State.Staff.People.Count; i++)
            {
                Employee e = State.Staff.People[i];
                if (e.IsRelative || e.IsTemp) continue;
                if (e.WorkedMinutes >= 1.0) e.DaysWorked++;
                if (e.SentHome) e.Stress = Math.Max(0, e.Stress - Balance.Moments2.RestStress);
            }
        }
    }
}
