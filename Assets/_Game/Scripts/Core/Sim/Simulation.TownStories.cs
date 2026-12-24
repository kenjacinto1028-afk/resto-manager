using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cafe.Core
{
    /// <summary>Steps 8.4 to 8.6 (spec docs/specs/8.4-8.6-rivals-family-town.md): what the rival, family and town stories change.</summary>
    public sealed partial class Simulation
    {
        /// <summary>How Marco's story ended, from the day after you chose: "", "partner", "closed" or "fight".</summary>
        public string MarcoDeal
        {
            get
            {
                if (Stories.MarcoEnd == "") return "";
                StoryDone d = Stories.Find("marco_4");
                return d != null && d.Day < State.Day ? Stories.MarcoEnd : "";
            }
        }

        /// <summary>Partner or bought out: there is no contest left to lose.</summary>
        internal bool MarcoBeaten { get { return MarcoDeal == "partner" || MarcoDeal == "closed"; } }

        private bool RainyToday { get { return State.TodayEvent.Rain || State.Weather.AnyRainToday; } }

        /// <summary>A rival's story starts once you know them: Marco's food tasted, a street rival after enough nights (Tina: or truck events).</summary>
        private bool KnowsRival(string who)
        {
            if (!Rules.Rival) return false;
            if (who == "marco") return State.Rival.Active && State.Rival.Known;
            StreetRival r = State.StreetRivals.Get(who);
            if (r == null || !r.Known) return false;
            if (r.Active && r.DaysSeen >= Balance.Stories.RivalNights) return true;
            return who == Catalog.RivalTina && State.Progress.TruckTrips >= Balance.Stories.TinaTrips;
        }

        private bool ApplyTownEffect(string[] p)
        {
            string code = p[0];
            if (code.StartsWith("mood", StringComparison.Ordinal)) State.Rival.ChangeMood(Whole(code.Substring(4)));
            else if (code == "marco") Stories.MarcoEnd = p[1];
            else if (code == "festival") Stories.TruckDay = true;
            else if (code == "change") StartStoryChange(p[1], p[2]);
            else if (code == "dish")
            {
                if (p[1] != Catalog.NanaStew || Owns(Catalog.UpNanaStew)) return true;
                HashSet<string> before = SellableSet(), foods = FoodsNowOn();
                State.Owned.Add(Catalog.UpNanaStew);
                FitNewItems(before);
                FitMenuCap(foods);
            }
            else return false;
            return true;
        }

        /// <summary>A step 4.6 change from tomorrow, or after whatever that street already has.</summary>
        private void StartStoryChange(string id, string street)
        {
            ChangeDef d = StreetChangeBook.Def(id);
            if (d == null || Array.IndexOf(d.Streets, street) < 0) return;
            int from = State.Day + 1;
            List<StreetChange> all = State.StreetChanges.All;
            for (int i = 0; i < all.Count; i++) if (all[i].Street == street) from = Math.Max(from, all[i].Until + 1);
            all.Add(new StreetChange { Def = d, Street = street, From = from, Until = from + Balance.Stories.ChangeSeasons * Calendar.DaysPerSeason - 1 });
        }

        /// <summary>Midnight: the partner's money, and the note the flood story needs.</summary>
        private void TownStoriesMidnight()
        {
            if (MarcoDeal == "partner" && Rules.Rival)
            {
                State.Wallet.Add(Balance.Stories.MarcoShare);
                State.Ledger.MarcoShare += Balance.Stories.MarcoShare;
            }
            if (StoriesOn && State.UnlockChapters >= StoryCards.Card("flood_1").Chapter && Stories.Find("flood_1") == null && RainyToday) Stories.RainDay = State.Day;
        }

        internal double NanaStewBonus(Guest g, List<RatingReason> why)
        {
            if (g.Order == null || g.Order.Dish != Catalog.NanaStew || g.Regular == null || g.Regular.Hearts < Balance.Stories.NanaHearts) return 0.0;
            return Because(why, Balance.Stories.NanaRating, "Nana's stew, like it used to be");
        }

        /// <summary>Truck Day comes once a year, from the year after the story.</summary>
        private bool TruckDayOn(int day)
        {
            StoryDone d = Stories.TruckDay ? Stories.Find("tina_3") : null;
            return d != null && Calendar.YearOf(day) > Calendar.YearOf(d.Day) && TruckEvents.TruckDay.IsOn(day);
        }

        private string RelativeTitle()
        {
            Employee e = State.Staff.Find(Roster.RelativeId);
            return e != null ? e.Name : "Your relative phones";
        }
    }
}
