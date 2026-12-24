using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Step 4.6 changing neighbourhoods (spec docs/specs/4.6-changing-neighbourhoods.md). Changes are planned a week before a season,
    /// with their own dice, only from Chapter 5 on and only on rented streets. Rent follows the street's traffic.
    /// </summary>
    public sealed partial class Simulation
    {
        public StreetChangeBook StreetChanges { get { return State.StreetChanges; } }

        /// <summary>The street as it is today: the catalogue row, or a changed copy while a change runs.</summary>
        public PlaceDef PlaceNow(string id)
        {
            PlaceDef p = Catalog.Place(id);
            if (p == null) return null;
            StreetChange c = State.StreetChanges.All.Count == 0 ? null : State.StreetChanges.Running(p.Id, State.Day);
            return OnThisDay(c == null ? p : c.Place(p.Id == City.Here && State.TodayEventId == Catalog.EventRoadWorks));   // step 9.1
        }

        /// <summary>Rent with this change: it follows a week's walkers, at most 15% up or down, in $5 steps.</summary>
        public static double ChangedRent(PlaceDef p, ChangeDef d)
        {
            double before = WeekWalkers(p);
            if (before <= 0) return p.RentPerNight;
            double swing = Balance.StreetChange.RentSwing, step = Balance.StreetChange.RentStep;
            double ratio = Math.Max(1.0 - swing, Math.Min(1.0 + swing, WeekWalkers(d.ApplyTo(p)) / before));
            double rent = Math.Round(p.RentPerNight * ratio / step, MidpointRounding.AwayFromZero) * step;
            double min = Math.Ceiling(p.RentPerNight * (1.0 - swing) / step - 1e-9) * step;
            double max = Math.Floor(p.RentPerNight * (1.0 + swing) / step + 1e-9) * step;
            return Math.Max(min, Math.Min(max, rent));
        }

        private static double WeekWalkers(PlaceDef p)
        {
            double sum = 0;
            for (int h = 0; h < 24; h++) sum += 5.0 * TrafficAt(p, h + 0.5, false) + 2.0 * TrafficAt(p, h + 0.5, true);
            return sum;
        }

        /// <summary>Midnight: a week before a season starts, one or two changes are planned.</summary>
        private void StreetChangesMidnight()
        {
            if (State.UnlockChapters < Balance.StreetChange.ChaptersNeeded) return;
            if (Calendar.DayOfSeason(State.Day) != Balance.StreetChange.AnnounceDayOfSeason) return;
            int from = State.Day + Calendar.DaysPerSeason - Balance.StreetChange.AnnounceDayOfSeason + 1;
            Rng rng;
            unchecked { rng = new Rng(_tasteSeed ^ (uint)(State.Day * 2654435761u) ^ 0x57524545u); }
            int want = rng.Chance(Balance.StreetChange.TwoChangesChance) ? 2 : 1;
            List<string> used = new List<string>();
            bool bad = false;
            for (int n = 0; n < want; n++)
            {
                List<string> free = new List<string>();
                for (int i = 0; i < Catalog.Neighbourhoods.Length; i++)
                {
                    PlaceDef p = Catalog.Neighbourhoods[i];
                    if (!p.IsCorner && p.City == Balance.World.Home && (i < Balance.Places.OldStreets || p.UnlockChapters <= State.UnlockChapters) && State.StreetChanges.Free(p.Id, from, int.MaxValue)) free.Add(p.Id);
                }
                if (free.Count == 0) return;
                string street = rng.Pick(free);
                List<ChangeDef> fits = new List<ChangeDef>();
                for (int i = 0; i < StreetChangeBook.Defs.Length; i++)
                {
                    ChangeDef d = StreetChangeBook.Defs[i];
                    if (Array.IndexOf(d.Streets, street) >= 0 && !used.Contains(d.Id) && (d.Good || !bad)) fits.Add(d);
                }
                if (fits.Count == 0) continue;
                ChangeDef pick = rng.Pick(fits);
                int days = pick.Days > 0 ? pick.Days : rng.Int(1, pick.MaxSeasons) * Calendar.DaysPerSeason;
                State.StreetChanges.All.Add(new StreetChange { Def = pick, Street = street, From = from, Until = from + days - 1 });
                used.Add(pick.Id);
                if (!pick.Good) bad = true;
            }
        }

        /// <summary>A new morning: tell you when your street changes or goes back, and forget finished changes.</summary>
        private void StreetChangesMorning()
        {
            List<StreetChange> all = State.StreetChanges.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Until < State.Day && City.Rented == all[i].Street)
                    Events.RaiseNotice(all[i].Def.Name + " is over." + (State.StreetChanges.Running(all[i].Street, State.Day) == null ? " Your street is back to normal." : ""));
            all.RemoveAll(c => c.Until < State.Day);
            for (int i = 0; i < all.Count; i++)
                if (all[i].From == State.Day && City.Rented == all[i].Street)
                    Events.RaiseNotice(all[i].Def.Name + " on your street from today. " + all[i].Def.Effect + "." + (OwnsPlace(all[i].Street) ? "" : " Rent is now " + Dollars(RentNow(PlaceNow(all[i].Street).RentPerNight)) + " a night."));
        }

        /// <summary>"New office \u00b7 12 days left", "Soon: Bar closes (in 8 days)", both, or "".</summary>
        public string StreetChangeText(string street)
        {
            StreetChange now = State.StreetChanges.Running(street, State.Day), next = State.StreetChanges.Coming(street, State.Day);
            string text = "";
            if (now != null)
            {
                int left = now.Until - State.Day + 1;
                text = now.Def.Name + " \u00b7 " + left + (left == 1 ? " day left" : " days left");
            }
            if (next != null)
            {
                int to = next.From - State.Day;
                text += (now != null ? ". " : "") + "Soon: " + next.Def.Name + " (in " + to + (to == 1 ? " day)" : " days)");
            }
            return text;
        }
    }
}
