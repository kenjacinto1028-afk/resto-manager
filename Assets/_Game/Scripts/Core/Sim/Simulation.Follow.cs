using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Step 6.11: one row of "What they think". Mood: +1 good, 0 fine, -1 bad.</summary>
    public sealed class GuestThought
    {
        public string Topic;
        public string Label;
        public string Text;
        public int Mood;
    }

    /// <summary>
    /// Step 6.11 (follow a guest): what the guest card says a person thinks, and why they rated. Only reads:
    /// no dice, and neither the guest nor the game changes.
    /// </summary>
    public sealed partial class Simulation
    {
        private const int WhyRows = 5;

        private void FillThoughts(GuestCard c, Guest g)
        {
            if (g.Why != null) c.Why = TopReasons(g.Why);
            // people who walk by, the inspector and the rival's visitors have no opinion of us
            if (g.IsInspector || g.WentAcross || g.State == GuestState.Walking) return;
            c.Thoughts.Add(PriceThought(g));
            c.Thoughts.Add(WaitThought(g));
            c.Thoughts.Add(FoodThought(g));
            c.Thoughts.Add(CleanThought(g));
        }

        /// <summary>Largest effect first (equal ones keep their order).</summary>
        private static List<RatingReason> TopReasons(List<RatingReason> why)
        {
            List<RatingReason> l = new List<RatingReason>();
            for (int i = 0; i < why.Count; i++)
            {
                int at = l.Count;
                while (at > 0 && Math.Abs(l[at - 1].Delta) < Math.Abs(why[i].Delta)) at--;
                l.Insert(at, why[i]);
            }
            if (l.Count > WhyRows) l.RemoveRange(WhyRows, l.Count - WhyRows);
            return l;
        }

        private static GuestThought Thought(string topic, string label, string text, int mood)
        {
            return new GuestThought { Topic = topic, Label = label, Text = text, Mood = mood };
        }

        private GuestThought PriceThought(Guest g)
        {
            if (g.Need == Needs.Foodie) return Thought(RatingReason.Price, "Price", "Doesn't mind the price", 0);
            if (g.FoodFair > 0)   // paid: the rating's own numbers
            {
                double ratio = g.FoodPaid / g.FoodFair;
                bool saver = g.Regular != null && g.Regular.Def.Cares == Cares.LowPrices;
                if (ratio > PriceHighRatio || (saver && FeltRatio(ratio) > Balance.Regulars.ValueBadRatio)) return Thought(RatingReason.Price, "Price", "A bit pricey", -1);
                if (ratio < Balance.Rating.PriceLowRatio) return Thought(RatingReason.Price, "Price", "Great value", 1);
                return Thought(RatingReason.Price, "Price", "A fair price", 0);
            }
            PriceLabel label = PriceLabel;
            if (label == PriceLabel.Premium) return Thought(RatingReason.Price, "Price", "Prices look high", -1);
            if (label == PriceLabel.Budget) return Thought(RatingReason.Price, "Price", "Prices look cheap", 1);
            return Thought(RatingReason.Price, "Price", "Prices look fair", 0);
        }

        private GuestThought WaitThought(Guest g)
        {
            double w = g.Waited;
            // a seated group's wait is only written down when the food arrives: count it the same way here
            TableGroup grp = g.Group;
            if (grp != null && !g.Rated && (grp.State == GroupState.WaitOrder || grp.State == GroupState.Cooking))
                w = Math.Max(0.0, Now - grp.SeatedAt - Balance.Waiters.WaitGraceSeconds);
            int mood = w >= Balance.Rating.SecondsPerStarLost ? -1 : w < Balance.Regulars.FastBelowSeconds ? 1 : 0;
            int s = (int)Math.Floor(w);
            string text = s < 1 ? "No wait so far" : "Waited " + s + (s == 1 ? " second" : " seconds");
            return Thought(RatingReason.Wait, "Wait", text, mood);
        }

        private GuestThought FoodThought(Guest g)
        {
            bool eating = g.State == GuestState.EatingAtSeat || g.State == GuestState.EatingStanding || g.State == GuestState.Lingering;
            if (!eating && !g.Rated) return Thought(RatingReason.Food, "Food", "Not tasted yet", 0);
            if (g.FoodFair <= 0 && g.Why != null && g.Why.Count > 0 && g.Why[0].Text == RatingReason.GaveUpText)
                return Thought(RatingReason.Food, "Food", "Never got any", -1);
            if (g.Mistake) return Thought(RatingReason.Food, "Food", MistakeText(g.Need), -1);
            double q = g.Quality;
            if (q >= 4.5) return Thought(RatingReason.Food, "Food", "Delicious", 1);
            if (q >= 3.5) return Thought(RatingReason.Food, "Food", "Very good", 1);
            if (q >= Balance.Rating.QualityBaseline) return Thought(RatingReason.Food, "Food", "It's okay", 0);
            return Thought(RatingReason.Food, "Food", "Not very good", -1);
        }

        private GuestThought CleanThought(Guest g)
        {
            double s = State.Clean.Score;
            string text = "Nice and clean";
            int mood = 1;
            if (g.SeatIndex >= 0 && SeatMessy(g.SeatIndex)) { text = "A spill on their table"; mood = -1; }
            else if (s < Balance.Clean.StickyFrom) { text = "The place is a mess"; mood = -1; }
            else if (s < Balance.Clean.OkFrom) { text = "Tables are sticky"; mood = -1; }
            else if (s < Balance.Clean.GoodFrom) { text = "Could be cleaner"; mood = 0; }
            return Thought(RatingReason.Clean, "Cleanliness", text, mood);
        }

        /// <summary>The toast when the person you follow has left the street.</summary>
        public static string GoneText(Guest g)
        {
            string who = g.Name ?? "They";
            if (g.RatingGiven <= 0) return who + " walked on.";
            return who + " left. " + g.RatingGiven + (g.RatingGiven == 1 ? " star." : " stars.");
        }
    }
}
