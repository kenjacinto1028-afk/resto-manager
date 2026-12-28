using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Step 6.11: one thing that moved a guest's score up or down, in plain words.</summary>
    public sealed class RatingReason
    {
        public const string Wait = "wait", Food = "food", Price = "price", Clean = "clean", Place = "place", Staff = "staff", Other = "other", Luck = "luck";
        /// <summary>"Smooth it over" is added after the score, so it is not part of the sum that makes it.</summary>
        public const string SmoothedText = "You smoothed it over";
        public const string GaveUpText = "We gave up.";

        public string Topic;
        public string Text;
        public double Delta;

        /// <summary>Note a change of the score (nothing when nobody asks or nothing changed).</summary>
        internal static void Add(List<RatingReason> why, string topic, double delta, string good, string bad = null)
        {
            if (why == null || delta == 0.0) return;
            why.Add(new RatingReason { Topic = topic, Delta = delta, Text = delta > 0 || bad == null ? good : bad });
        }
    }

    /// <summary>
    /// How a guest turns their visit into 1-5 stars (RULES §9). Start at 5, then add and subtract:
    /// waiting, food quality, price, a little luck, the server's charm, substitutions.
    /// Parts of §9 that need later systems (regulars, tidy tables, musician...) arrive in later phases.
    /// </summary>
    public static class Rating
    {
        /// <summary>The unrounded score. <paramref name="rng"/> is used for the 22% bad-luck roll.</summary>
        public static double Raw(double waitedSeconds, double quality, double priceRatio, Employee server, bool tookSecondChoice, bool drinkSwapped, Rng rng, double extra = 0.0, double highRatio = Balance.Rating.PriceHighRatio, bool mood = true, List<RatingReason> why = null)
        {
            double r = Balance.Rating.Start;
            double d = Math.Floor(waitedSeconds / Balance.Rating.SecondsPerStarLost);
            r -= d;
            if (d != 0.0) RatingReason.Add(why, RatingReason.Wait, -d, "Waited " + (int)Math.Floor(waitedSeconds) + " seconds");   // step 6.11
            d = (quality - Balance.Rating.QualityBaseline) * Balance.Rating.QualityWeight;
            r += d;
            RatingReason.Add(why, RatingReason.Food, d, quality >= 4.5 ? "Food was very good" : "Food was good", "Food was not very good");
            if (priceRatio > highRatio) { r -= Balance.Rating.PriceHighPenalty; RatingReason.Add(why, RatingReason.Price, -Balance.Rating.PriceHighPenalty, "A bit pricey"); }
            else if (priceRatio < Balance.Rating.PriceLowRatio) { r += Balance.Rating.PriceLowBonus; RatingReason.Add(why, RatingReason.Price, Balance.Rating.PriceLowBonus, "Great value"); }
            if (rng.Chance(Balance.Rating.RandomPenaltyChance)) { r -= 1.0; RatingReason.Add(why, RatingReason.Luck, -1.0, "Bad mood today"); }
            if (server != null)
            {
                d = (server.Charm - Balance.Rating.CharmBaseline) * Balance.Rating.CharmWeight;
                r += d;
                RatingReason.Add(why, RatingReason.Staff, d, "Charming service", "The service was flat");
                if (mood && GrowthRules.MoodOf(server) == Mood.Happy)   // step 2.1: a happy server counts as Charm +0.5
                {
                    d = Balance.Growth.HappyCharm * Balance.Rating.CharmWeight;
                    r += d;
                    RatingReason.Add(why, RatingReason.Staff, d, "A happy server");
                }
                if (server.Quirk == "chatty") { r += Balance.Rating.ChatterboxBonus; RatingReason.Add(why, RatingReason.Staff, Balance.Rating.ChatterboxBonus, "A friendly chat"); }
                else if (server.Quirk == "blunt") { r -= Balance.Rating.NoSmallTalkPenalty; RatingReason.Add(why, RatingReason.Staff, -Balance.Rating.NoSmallTalkPenalty, "No small talk"); }
            }
            if (tookSecondChoice) { r -= Balance.Rating.SecondChoicePenalty; RatingReason.Add(why, RatingReason.Food, -Balance.Rating.SecondChoicePenalty, "Had to take their second choice"); }
            if (drinkSwapped) { r -= Balance.Rating.DrinkSwapPenalty; RatingReason.Add(why, RatingReason.Food, -Balance.Rating.DrinkSwapPenalty, "Their drink was out"); }
            return r + extra;   // extra: regulars' likes and bonuses (RULES §12), later tidy tables, musician, sing-along
        }

        /// <summary>Rounded to a whole number of stars, kept between 1 and 5.</summary>
        public static int Stars(double raw)
        {
            double rounded = Math.Floor(raw + 0.5); // like JavaScript Math.round (halves go up)
            return (int)Math.Max(Balance.Rating.Min, Math.Min(Balance.Rating.Max, rounded));
        }
    }
}
