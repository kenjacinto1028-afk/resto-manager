using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>A critic of a rented street, or of the truck events (step 4.4). The data is in <see cref="Catalog.Critics"/>.</summary>
    public sealed class CriticDef
    {
        public string Id, Name;
        public string Outlet;            // "The Daily Bite", "the \"Cheap Eats\" guide": who they write for
        public string Column;            // the name of their column
        public string Street;            // "" = truck events (or a city's critic)
        public string City;              // step 9.2: set for a critic who visits every street of a city
        public int FromMinute;           // street critics: the first passerby after this
    }

    /// <summary>One review and what it does to your reputation.</summary>
    public sealed class ReviewEffect
    {
        public int Day;
        public string CriticId;
        public int Stars;                // 0 = could not get a bite
        public double Delta;
        public int UntilDay;

        public static double DeltaFor(int stars)
        {
            if (stars <= 0) return Balance.StreetCritic.MissedDelta;
            return Balance.StreetCritic.StarDelta * (Math.Min(5, stars) - 3);
        }

        /// <summary>Days the effect still has, counted from this day.</summary>
        public int DaysLeft(int day) { return Math.Max(0, Math.Min(Balance.StreetCritic.ReviewDays, UntilDay - day + 1)); }
    }

    /// <summary>Planned critic visits and the reviews so far (step 4.4), saved in the optional "critics" block.</summary>
    public sealed class CriticBook
    {
        /// <summary>Critic id to the day of their next visit.</summary>
        public readonly SortedDictionary<string, int> Next = new SortedDictionary<string, int>(StringComparer.Ordinal);
        /// <summary>Oldest first, at most 30.</summary>
        public readonly List<ReviewEffect> Reviews = new List<ReviewEffect>();

        public void Add(ReviewEffect e)
        {
            Reviews.Add(e);
            while (Reviews.Count > Balance.StreetCritic.ReviewsKept) Reviews.RemoveAt(0);
        }

        /// <summary>The sum of the reviews still running, kept within the cap.</summary>
        public double DeltaOn(int day)
        {
            double sum = 0;
            for (int i = 0; i < Reviews.Count; i++) if (Reviews[i].UntilDay >= day) sum += Reviews[i].Delta;
            return Math.Max(-Balance.StreetCritic.SumCap, Math.Min(Balance.StreetCritic.SumCap, sum));
        }

        internal void Save(SaveState s)
        {
            if (Next.Count == 0 && Reviews.Count == 0) { s.Critics = null; return; }
            CriticsSave o = new CriticsSave();
            foreach (KeyValuePair<string, int> kv in Next) o.Next[kv.Key] = kv.Value;
            for (int i = 0; i < Reviews.Count; i++)
                o.Reviews.Add(new ReviewSave { Day = Reviews[i].Day, Critic = Reviews[i].CriticId, Stars = Reviews[i].Stars, Delta = Reviews[i].Delta, Until = Reviews[i].UntilDay });
            s.Critics = o;
        }

        internal void Load(SaveState s)
        {
            Next.Clear(); Reviews.Clear();
            CriticsSave o = s.Critics;
            if (o == null) return;
            if (o.Next != null)
                foreach (KeyValuePair<string, int> kv in o.Next) if (Catalog.Critic(kv.Key) != null) Next[kv.Key] = Math.Max(0, kv.Value);
            for (int i = 0; o.Reviews != null && i < o.Reviews.Count; i++)
            {
                ReviewSave r = o.Reviews[i];
                if (r == null || Catalog.Critic(r.Critic) == null) continue;
                double cap = Balance.StreetCritic.MaxDelta;
                double delta = double.IsNaN(r.Delta) ? 0.0 : Math.Max(-cap, Math.Min(cap, r.Delta));
                Add(new ReviewEffect { Day = Math.Max(0, r.Day), CriticId = r.Critic, Stars = Math.Max(0, Math.Min(5, r.Stars)), Delta = delta, UntilDay = Math.Max(0, r.Until) });
            }
        }
    }
}
