using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>The saved part of step 4.3: the app switch, the last reviews and the orders ever delivered.</summary>
    public sealed class DeliveryState
    {
        public bool On;
        public readonly List<double> Reviews = new List<double>();   // oldest first
        public int Total;                                           // lifetime orders delivered

        /// <summary>Average of the kept reviews; the start rating while there are none.</summary>
        public double Rating
        {
            get
            {
                if (Reviews.Count == 0) return Balance.Delivery.StartRating;
                double s = 0;
                for (int i = 0; i < Reviews.Count; i++) s += Reviews[i];
                return s / Reviews.Count;
            }
        }

        public void AddReview(double stars)
        {
            Reviews.Add(stars);
            while (Reviews.Count > Balance.Delivery.ReviewsKept) Reviews.RemoveAt(0);
        }

        internal void Save(SaveState s)
        {
            if (!On && Reviews.Count == 0 && Total == 0) { s.Delivery = null; return; }
            DeliverySave o = new DeliverySave { On = On, Total = Total };
            o.Reviews.AddRange(Reviews);
            s.Delivery = o;
        }

        /// <summary>Restore from a save. Silly values are clamped or dropped.</summary>
        internal void Restore(SaveState s)
        {
            On = false; Reviews.Clear(); Total = 0;
            DeliverySave o = s.Delivery;
            if (o == null) return;
            On = o.On;
            Total = Math.Max(0, o.Total);
            for (int i = 0; o.Reviews != null && i < o.Reviews.Count; i++)
                if (!double.IsNaN(o.Reviews[i])) AddReview(Math.Max(1.0, Math.Min(5.0, o.Reviews[i])));
        }
    }
}
