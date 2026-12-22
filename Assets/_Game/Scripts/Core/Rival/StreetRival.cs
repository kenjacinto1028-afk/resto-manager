using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Where and when a street rival stands (step 4.4): a street, its hours, and its busy window.</summary>
    public sealed class RivalSpot
    {
        public string Street;
        public int From, To;                 // game minutes
        public int PeakFrom, PeakTo;         // game minutes; equal = no hour window
        public double Peak = 1.0;            // steal chance x this in the window (or at weekends)
        public bool PeakWeekends;            // the peak is every weekend, all day
    }

    /// <summary>One of the three rivals of the rented streets (step 4.4). The data is in <see cref="Catalog.StreetRivals"/>.</summary>
    public sealed class RivalDef
    {
        public string Id, Shop, Owner, Style;
        public string Item;                  // the item whose price they show
        public string ItemPlural;            // "Burgers", for the paper
        public double StartLevel, MinLevel, MaxLevel;
        public double Home;                  // start rating, and where it drifts back to
        public RivalSpot[] Spots;
        public string[] Dishes;
        public bool Events;                  // turns up at your truck's events
        public bool Fast;                    // busy line: steal chance up
        public bool Premium;                 // price-sensitive streets are not affected
        public string AnnounceHeadline, AnnounceText;

        public RivalSpot SpotOn(string street)
        {
            for (int i = 0; i < Spots.Length; i++) if (Spots[i].Street == street) return Spots[i];
            return null;
        }

        public double MinRating { get { return Math.Max(1.0, Home - Balance.StreetRival.RatingSpread); } }
        public double MaxRating { get { return Math.Min(5.0, Home + Balance.StreetRival.RatingSpread); } }
    }

    /// <summary>The numbers of one street rival in this game (step 4.4). Same rules as Marco, but prices are a price level.</summary>
    public sealed class StreetRival
    {
        public RivalDef Def { get; private set; }
        public string Id { get { return Def.Id; } }

        public bool Announced { get; internal set; }
        public bool Active { get; internal set; }
        public int OpensDay { get; internal set; }
        /// <summary>Nights you have spent in one of their streets.</summary>
        public int DaysSeen { get; internal set; }
        public double Level { get; internal set; }
        public double Rating { get; internal set; }
        public string Signature { get; internal set; }
        public bool SignatureToday { get; internal set; }
        /// <summary>You have seen them (their street opened or they turned up at an event): the rating is exact.</summary>
        public bool Known { get; internal set; }
        public int Wins { get; internal set; }
        public int Losses { get; internal set; }
        public int Streak { get; internal set; }
        public int BestStreak { get; internal set; }

        public bool HasLast { get; internal set; }
        public bool LastWon { get; internal set; }
        public double LastMine { get; internal set; }
        public double LastTheirs { get; internal set; }
        public int LastLost { get; internal set; }
        public double LastLevel { get; internal set; }
        /// <summary>The street id or truck event id of the last competition.</summary>
        public string LastWhere { get; internal set; }

        public StreetRival(RivalDef def)
        {
            Def = def;
            Level = def.StartLevel;
            Rating = def.Home;
        }

        public double Appeal { get { return Rating + (Signature != null && SignatureToday ? Balance.Rival.SignatureBonus : 0.0); } }
        public double ShownRating { get { return Known ? Rating : Math.Round(Rating * 2.0) / 2.0; } }

        /// <summary>What they charge for their headline item: fair price x level, to $0.05.</summary>
        public double PriceAtLevel(double level) { return Math.Round(Pricing.Fair(Def.Item) * level * 20.0, MidpointRounding.AwayFromZero) / 20.0; }
        public double Price { get { return PriceAtLevel(Level); } }

        public bool Untouched
        {
            get
            {
                return !Announced && !Active && DaysSeen == 0 && !Known && Signature == null && Wins == 0 && Losses == 0 && !HasLast
                    && Level == Def.StartLevel && Rating == Def.Home;
            }
        }

        /// <summary>
        /// Share of interested passersby who go to them: 8% + 30% x (theirs - yours), plus Big Bun's busy-line bonus,
        /// kept 2-40%, then x the peak factor of this street at this time.
        /// </summary>
        public double StealChance(double myAppeal, RivalSpot spot, double minute, int day, int line = 0, double priceSense = 1.0)
        {
            if (Def.Premium && priceSense > 1.0) return 0.0;
            double p = Balance.Rival.StealBase + Balance.Rival.StealSlope * (Appeal - myAppeal);
            if (Def.Fast && line >= Balance.StreetRival.FastLine) p += Balance.StreetRival.FastBonus;
            p = Math.Max(Balance.Rival.StealMin, Math.Min(Balance.Rival.StealMax, p));
            if (spot != null)
            {
                bool peak = spot.PeakWeekends ? Demand.IsWeekend(day) : minute >= spot.PeakFrom && minute < spot.PeakTo;
                if (peak) p *= spot.Peak;
            }
            return p;
        }

        /// <summary>Opens them when it is time and rolls today's signature dish from its own dice. True on the opening morning.</summary>
        internal bool Morning(uint seedState, int day, int index)
        {
            bool opened = false;
            if (Announced && !Active && day >= OpensDay) { Active = true; Known = true; opened = true; }
            SignatureToday = false;
            if (Signature == null) return opened;
            unchecked
            {
                Rng rng = new Rng(seedState ^ (uint)(day * 2654435761u) ^ (0x6A09E667u + (uint)index * 0x9E3779B9u));
                SignatureToday = rng.Chance(Balance.Rival.SignatureDayChance);
            }
            return opened;
        }

        /// <summary>Midnight of a day they competed with you: record it, then react like Marco does.</summary>
        internal void Midnight(Rng rng, double myAppealToday, int lostToThem, string where)
        {
            double theirs = Appeal;
            bool won = myAppealToday >= theirs;
            HasLast = true;
            LastWon = won;
            LastMine = myAppealToday;
            LastTheirs = theirs;
            LastLost = lostToThem;
            LastLevel = Level;
            LastWhere = where;
            if (won) { Wins++; Streak++; BestStreak = Math.Max(BestStreak, Streak); }
            else { Losses++; Streak = 0; }

            double r = Rating;
            if (won)
            {
                if (rng.Chance(Balance.Rival.WinCutPriceChance)) Level = Step(Level - Balance.StreetRival.LevelStep);
                else if (Signature == null || rng.Chance(Balance.Rival.WinNewDishChance))
                {
                    List<string> others = new List<string>();
                    for (int i = 0; i < Def.Dishes.Length; i++) if (Def.Dishes[i] != Signature) others.Add(Def.Dishes[i]);
                    Signature = rng.Pick(others);
                }
                r += rng.Range(0.0, Balance.Rival.WinRatingGainMax);
            }
            else
            {
                if (rng.Chance(Balance.Rival.LoseRaisePriceChance)) Level = Step(Level + Balance.StreetRival.LevelStep);
                r += rng.Range(Balance.Rival.LoseRatingDriftMin, Balance.Rival.LoseRatingDriftMax);
            }
            r = Math.Min(Def.MaxRating, r);
            Rating = Math.Max(Def.MinRating, Math.Min(Def.MaxRating, r + (Def.Home - r) * Balance.Rival.RatingPull));
        }

        private double Step(double level) { return Math.Max(Def.MinLevel, Math.Min(Def.MaxLevel, Math.Round(level, 2))); }
    }

    /// <summary>The three street rivals of a game (step 4.4), saved in the optional "streetRivals" block.</summary>
    public sealed class StreetRivalBook
    {
        public readonly List<StreetRival> All = new List<StreetRival>();

        public StreetRivalBook()
        {
            for (int i = 0; i < Catalog.StreetRivals.Length; i++) All.Add(new StreetRival(Catalog.StreetRivals[i]));
        }

        public StreetRival Get(string id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>The rival who has this street (open or not), or null (the corner is Marco's).</summary>
        public StreetRival OnStreet(string street)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Def.SpotOn(street) != null) return All[i];
            return null;
        }

        internal void Save(SaveState s)
        {
            List<StreetRivalSave> list = new List<StreetRivalSave>();
            for (int i = 0; i < All.Count; i++)
            {
                StreetRival r = All[i];
                if (r.Untouched) continue;
                list.Add(new StreetRivalSave
                {
                    Id = r.Id, Announced = r.Announced, Active = r.Active, OpensDay = r.OpensDay, DaysSeen = r.DaysSeen, Level = r.Level, Rating = r.Rating,
                    Signature = r.Signature ?? "", Known = r.Known, Wins = r.Wins, Losses = r.Losses, Streak = r.Streak, BestStreak = r.BestStreak,
                    HasLast = r.HasLast, LastWon = r.LastWon, LastMine = r.LastMine, LastTheirs = r.LastTheirs, LastLost = r.LastLost,
                    LastLevel = r.LastLevel, LastWhere = r.LastWhere ?? ""
                });
            }
            s.StreetRivals = list.Count > 0 ? list : null;
        }

        /// <summary>Restore from a save: unknown ids are dropped, numbers kept in range.</summary>
        internal void Load(SaveState s)
        {
            if (s.StreetRivals == null) return;
            for (int i = 0; i < s.StreetRivals.Count; i++)
            {
                StreetRivalSave o = s.StreetRivals[i];
                StreetRival r = o == null ? null : Get(o.Id);
                if (r == null) continue;
                RivalDef d = r.Def;
                r.Announced = o.Announced;
                r.Active = o.Active;
                r.OpensDay = Math.Max(0, o.OpensDay);
                r.DaysSeen = Math.Max(0, o.DaysSeen);
                r.Level = Clamp(o.Level, d.MinLevel, d.MaxLevel, d.StartLevel);
                r.Rating = Clamp(o.Rating, d.MinRating, d.MaxRating, d.Home);
                r.Signature = o.Signature != null && Array.IndexOf(d.Dishes, o.Signature) >= 0 ? o.Signature : null;
                r.Known = o.Known;
                r.Wins = Math.Max(0, o.Wins);
                r.Losses = Math.Max(0, o.Losses);
                r.Streak = Math.Max(0, o.Streak);
                r.BestStreak = Math.Max(r.Streak, Math.Max(0, o.BestStreak));
                r.HasLast = o.HasLast;
                r.LastWon = o.LastWon;
                r.LastMine = o.LastMine;
                r.LastTheirs = o.LastTheirs;
                r.LastLost = Math.Max(0, o.LastLost);
                r.LastLevel = Clamp(o.LastLevel, 0.0, d.MaxLevel, 0.0);
                r.LastWhere = string.IsNullOrEmpty(o.LastWhere) ? null : o.LastWhere;
            }
        }

        private static double Clamp(double v, double min, double max, double fallback)
        {
            return double.IsNaN(v) || double.IsInfinity(v) ? fallback : Math.Max(min, Math.Min(max, v));
        }
    }
}
