using System;

namespace Cafe.Core
{
    /// <summary>
    /// How a guest turns their visit into 1-5 stars (RULES §9). Start at 5, then add and subtract:
    /// waiting, food quality, price, a little luck, the server's charm, substitutions.
    /// Parts of §9 that need later systems (regulars, tidy tables, musician...) arrive in later phases.
    /// </summary>
    public static class Rating
    {
        /// <summary>The unrounded score. <paramref name="rng"/> is used for the 22% bad-luck roll.</summary>
        public static double Raw(double waitedSeconds, double quality, double priceRatio, Employee server, bool tookSecondChoice, bool drinkSwapped, Rng rng, double extra = 0.0, double highRatio = Balance.Rating.PriceHighRatio, bool mood = true)
        {
            double r = Balance.Rating.Start;
            r -= Math.Floor(waitedSeconds / Balance.Rating.SecondsPerStarLost);
            r += (quality - Balance.Rating.QualityBaseline) * Balance.Rating.QualityWeight;
            if (priceRatio > highRatio) r -= Balance.Rating.PriceHighPenalty;
            else if (priceRatio < Balance.Rating.PriceLowRatio) r += Balance.Rating.PriceLowBonus;
            if (rng.Chance(Balance.Rating.RandomPenaltyChance)) r -= 1.0;
            if (server != null)
            {
                r += (server.Charm - Balance.Rating.CharmBaseline) * Balance.Rating.CharmWeight;
                if (mood && GrowthRules.MoodOf(server) == Mood.Happy) r += Balance.Growth.HappyCharm * Balance.Rating.CharmWeight;   // step 2.1: a happy server counts as Charm +0.5
                if (server.Quirk == "chatty") r += Balance.Rating.ChatterboxBonus;
                else if (server.Quirk == "blunt") r -= Balance.Rating.NoSmallTalkPenalty;
            }
            if (tookSecondChoice) r -= Balance.Rating.SecondChoicePenalty;
            if (drinkSwapped) r -= Balance.Rating.DrinkSwapPenalty;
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
