using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// Marco's Dogs, the rival stand across the road (RULES §13). This class holds his numbers and
    /// the day-by-day rules (opening, daily appeal, how he adapts at midnight). The part that sends
    /// passersby across the road lives in <see cref="GuestAI"/>.
    /// </summary>
    public sealed class Rival
    {
        public const string Owner = "Marco";
        public const string ShopName = "Marco's Dogs";
        public static readonly string[] Dishes = { "Spicy jalapeño dog", "Chili cheese dog", "Corn dog", "Loaded nachos", "Bacon-wrapped dog" };

        /// <summary>The paper announced him; he opens on <see cref="OpensDay"/>.</summary>
        public bool Announced { get; internal set; }
        /// <summary>Open for business (the stand across the road is there).</summary>
        public bool Active { get; internal set; }
        public int OpensDay { get; internal set; }
        public double Price { get; internal set; }
        public double Rating { get; internal set; }
        /// <summary>His signature dish, or null while he has none.</summary>
        public string Signature { get; internal set; }
        /// <summary>Today is a day he features the signature dish (+0.25 appeal). Rolled each morning.</summary>
        public bool SignatureToday { get; internal set; }
        /// <summary>Marco will stop by this morning (a moment, about 1 day in 4). Rolled each morning.</summary>
        public bool StopsByToday { get; internal set; }
        /// <summary>How much he likes you, 0-5 (starts at 2).</summary>
        public int Mood { get; internal set; }
        /// <summary>You bought one of his hot dogs, so you know his real rating.</summary>
        public bool Known { get; internal set; }
        /// <summary>Days left of the shared lunch special (he sends no lunch guests away from you).</summary>
        public int PactDays { get; internal set; }
        public int Wins { get; internal set; }
        public int Losses { get; internal set; }
        /// <summary>Days won in a row, now.</summary>
        public int Streak { get; internal set; }
        public int BestStreak { get; internal set; }

        // the last midnight, for the newspaper
        public bool HasLast { get; internal set; }
        public bool LastWon { get; internal set; }
        public double LastMine { get; internal set; }
        public double LastTheirs { get; internal set; }
        public int LastLost { get; internal set; }
        public double LastPrice { get; internal set; }
        public string LastSignature { get; internal set; }

        public Rival()
        {
            Price = Balance.Rival.StartPrice;
            Rating = Balance.Rival.StartRating;
            Mood = Balance.Rival.StartMood;
        }

        /// <summary>His appeal today: his rating, +0.25 on signature-dish days (RULES §13).</summary>
        public double Appeal { get { return Rating + (Signature != null && SignatureToday ? Balance.Rival.SignatureBonus : 0.0); } }

        /// <summary>His rating as the player sees it: exact once you tasted his food, otherwise rounded to the nearest half star.</summary>
        public double ShownRating { get { return Known ? Rating : Math.Round(Rating * 2.0) / 2.0; } }

        public static bool IsLunch(double minute)
        {
            return minute >= Balance.Rival.LunchStartMinute && minute < Balance.Rival.LunchEndMinute;
        }

        /// <summary>
        /// Share of interested passersby who go to him (RULES §13): 8% + 30% x (theirs - yours),
        /// kept between 2% and 40%, x1.4 at lunch, and none at lunch while the shared special runs.
        /// </summary>
        public double StealChance(double myAppeal, double minute)
        {
            if (!Active) return 0.0;
            bool lunch = IsLunch(minute);
            if (lunch && PactDays > 0) return 0.0;
            double p = Balance.Rival.StealBase + Balance.Rival.StealSlope * (Appeal - myAppeal);
            p = Math.Max(Balance.Rival.StealMin, Math.Min(Balance.Rival.StealMax, p));
            return p * (lunch ? Balance.Rival.LunchMultiplier : 1.0);
        }

        /// <summary>
        /// Start of a morning. Opens the stand when it is time, then rolls today's signature-dish and
        /// "stops by" dice from their own generator (seed + day) so a loaded morning plays the same.
        /// Returns true on the morning he opens.
        /// </summary>
        internal bool Morning(uint seedState, int day)
        {
            bool opened = false;
            if (Announced && !Active && day >= OpensDay) { Active = true; opened = true; }
            SignatureToday = false;
            StopsByToday = false;
            if (!Active) return opened;
            unchecked
            {
                Rng rng = new Rng(seedState ^ (uint)(day * 2246822519u) ^ 0x51ED270Bu);
                SignatureToday = Signature != null && rng.Chance(Balance.Rival.SignatureDayChance);
                StopsByToday = rng.Chance(Balance.Rival.StopsByChance);
            }
            return opened;
        }

        /// <summary>The paper announces him at the end of a day (RULES §13). Returns true if it just happened.</summary>
        internal bool MaybeAnnounce(int day, bool tutorialOn = false, int daysPlayed = -1)
        {
            int from = tutorialOn ? Math.Max(Balance.Rival.AnnounceFromDay, Balance.Tutorial.RivalWaitsUntilDay) : Balance.Rival.AnnounceFromDay;
            if (Active || Announced || (daysPlayed < 0 ? day : daysPlayed) < from) return false;
            Announced = true;
            OpensDay = day + 1;
            return true;
        }

        /// <summary>
        /// Midnight: the higher appeal wins the day, then Marco adapts (RULES §13): losing makes him cut
        /// his price or launch a signature dish, winning makes him greedy. His rating always drifts 10%
        /// toward 3.9, kept between 3.2 and 4.6.
        /// </summary>
        internal void Midnight(Rng rng, double myAppealToday, int lostToHim, bool contest = true)
        {
            if (!Active) return;
            double theirs = Appeal;
            bool won = myAppealToday >= theirs;
            HasLast = true;
            LastWon = won;
            LastMine = myAppealToday;
            LastTheirs = theirs;
            LastLost = lostToHim;
            LastPrice = Price;
            LastSignature = SignatureToday ? Signature : null;
            if (contest && won) { Wins++; Streak++; BestStreak = Math.Max(BestStreak, Streak); }   // step 8.4: your partner now, so his record stays as it was
            else if (contest) { Losses++; Streak = 0; }
            if (PactDays > 0) PactDays--;

            if (won)
            {
                if (rng.Chance(Balance.Rival.WinCutPriceChance)) Price = Math.Max(Balance.Rival.MinPrice, Price - Balance.Rival.PriceStep);
                else if (Signature == null || rng.Chance(Balance.Rival.WinNewDishChance))
                {
                    List<string> others = new List<string>();
                    for (int i = 0; i < Dishes.Length; i++) if (Dishes[i] != Signature) others.Add(Dishes[i]);
                    Signature = rng.Pick(others);
                }
                Rating = Math.Min(Balance.Rival.MaxRating, Rating + rng.Range(0.0, Balance.Rival.WinRatingGainMax));
            }
            else
            {
                if (rng.Chance(Balance.Rival.LoseRaisePriceChance)) Price = Math.Min(Balance.Rival.MaxPrice, Price + Balance.Rival.PriceStep);
                Rating += rng.Range(Balance.Rival.LoseRatingDriftMin, Balance.Rival.LoseRatingDriftMax);
            }
            Rating = Math.Max(Balance.Rival.MinRating, Math.Min(Balance.Rival.MaxRating, Rating + (Balance.Rival.RatingHome - Rating) * Balance.Rival.RatingPull));
        }

        public void ChangeMood(int delta) { Mood = Math.Max(0, Math.Min(Balance.Rival.MaxMood, Mood + delta)); }

        public void Save(SaveState s)
        {
            s.Rival = new RivalSave
            {
                Announced = Announced, Active = Active, OpensDay = OpensDay, Price = Price, Rating = Rating, Signature = Signature ?? "",
                Mood = Mood, Known = Known, Pact = PactDays, Wins = Wins, Losses = Losses, Streak = Streak, BestStreak = BestStreak,
                HasLast = HasLast, LastWon = LastWon, LastMine = LastMine, LastTheirs = LastTheirs, LastLost = LastLost, LastPrice = LastPrice,
                LastSignature = LastSignature ?? ""
            };
        }

        public void Load(SaveState s)
        {
            if (s.Rival == null) return;   // old save: no rival yet
            RivalSave r = s.Rival;
            Announced = r.Announced;
            Active = r.Active;
            OpensDay = Math.Max(0, r.OpensDay);
            Price = Math.Max(Balance.Rival.MinPrice, Math.Min(Balance.Rival.MaxPrice, r.Price));
            Rating = Math.Max(Balance.Rival.MinRating, Math.Min(Balance.Rival.MaxRating, r.Rating));
            Signature = string.IsNullOrEmpty(r.Signature) ? null : r.Signature;
            Mood = Math.Max(0, Math.Min(Balance.Rival.MaxMood, r.Mood));
            Known = r.Known;
            PactDays = Math.Max(0, Math.Min(Balance.Rival.PactDays, r.Pact));
            Wins = Math.Max(0, r.Wins);
            Losses = Math.Max(0, r.Losses);
            Streak = Math.Max(0, r.Streak);
            BestStreak = Math.Max(Streak, Math.Max(0, r.BestStreak));
            HasLast = r.HasLast;
            LastWon = r.LastWon;
            LastMine = r.LastMine;
            LastTheirs = r.LastTheirs;
            LastLost = Math.Max(0, r.LastLost);
            LastPrice = r.LastPrice;
            LastSignature = string.IsNullOrEmpty(r.LastSignature) ? null : r.LastSignature;
        }
    }
}
