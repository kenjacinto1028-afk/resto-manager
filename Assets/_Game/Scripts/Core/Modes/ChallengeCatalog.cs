using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>What a challenge counts. A higher score is always better.</summary>
    public enum ChallengeScore { Cash, Profit, DaysWon, CriticStars, AStreak, Guests, TruckGuests, Rating }

    /// <summary>One challenge (docs/specs/7.3-challenges.md): a fixed start, extra rules, a number of days and a score with three medals.</summary>
    public sealed class ChallengeDef
    {
        public string Id, Name, Text;
        public int Days;
        public ChallengeScore Score;
        public string ScoreName;
        public double Bronze, Silver, Gold;
        /// <summary>You pick the street yourself ("Fresh start").</summary>
        public bool PickPlace;
        /// <summary>The week number of a weekly challenge, else 0.</summary>
        public int Week;
        internal Action<ModeRules> SetRules;

        /// <summary>A fresh set of rules. <paramref name="placeId"/> counts only when you pick the street.</summary>
        public ModeRules Rules(string placeId = null)
        {
            ModeRules r = new ModeRules();
            SetRules(r);
            if (PickPlace && placeId != null && Catalog.Place(placeId) != null && !Catalog.Place(placeId).IsCorner) r.StartPlace = placeId;
            r.Fix();
            return r;
        }

        /// <summary>Where it starts, for the list ("Corner street", "Your choice").</summary>
        public string PlaceName { get { return PickPlace ? "Your choice" : Catalog.Place(Rules().StartPlace).Name; } }

        /// <summary>0 none, 1 bronze, 2 silver, 3 gold.</summary>
        public int MedalFor(double score)
        {
            const double eps = 1e-9;
            return score >= Gold - eps ? 3 : score >= Silver - eps ? 2 : score >= Bronze - eps ? 1 : 0;
        }

        public double MedalScore(int medal) { return medal >= 3 ? Gold : medal == 2 ? Silver : Bronze; }

        /// <summary>A score as the screens show it.</summary>
        public string ScoreText(double v)
        {
            switch (Score)
            {
                case ChallengeScore.Cash:
                case ChallengeScore.Profit: return (v < 0 ? "-$" : "$") + Math.Abs(Math.Round(v)).ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture);
                case ChallengeScore.CriticStars:
                case ChallengeScore.Rating: return v.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture) + " stars";
                case ChallengeScore.DaysWon: return Math.Round(v) + (Math.Round(v) == 1 ? " day won" : " days won");
                case ChallengeScore.AStreak: return Math.Round(v) + (Math.Round(v) == 1 ? " A in a row" : " A's in a row");
                default: return Math.Round(v).ToString("#,##0", System.Globalization.CultureInfo.InvariantCulture) + " guests";
            }
        }

        public static string MedalName(int medal) { return medal >= 3 ? "Gold" : medal == 2 ? "Silver" : medal == 1 ? "Bronze" : "No medal"; }
    }

    public static class ChallengeCatalog
    {
        public const string Weekly = "weekly";

        private static ChallengeDef C(string id, string name, string text, int days, ChallengeScore score, string scoreName, double bronze, double silver, double gold, Action<ModeRules> rules)
        {
            return new ChallengeDef { Id = id, Name = name, Text = text, Days = days, Score = score, ScoreName = scoreName, Bronze = bronze, Silver = silver, Gold = gold, SetRules = rules };
        }

        private static void Start(ModeRules r, double cash, int chapter = 0, string place = null)
        {
            r.StartCash = cash;
            r.StartChapter = chapter;
            if (place != null) r.StartPlace = place;
        }

        // Medal numbers: tools/BalanceSim "challenge 5" (bronze 80%, silver 105%, gold 135% of the bot's median, rounded).
        // Chosen by hand: critics (the bot staffs a new restaurant late) and gradec (the bot gets all three A's).
        public static readonly ChallengeDef[] All =
        {
            C("winter", "Survive winter", "Cold days, few walkers. Come out ahead.", 14, ChallengeScore.Cash, "Cash at the end", 310, 410, 550,
                r => { Start(r, 300); r.StartSeason = 3; r.SnowDays = new[] { 3, 6, 9, 12 }; }),
            C("debt", "Inherited debt", "The stand came with a loan. Pay it back and keep something for yourself.", 20, ChallengeScore.Cash, "Cash at the end, loan paid", 240, 320, 410,
                r => { Start(r, 1100); r.StartLoan = Catalog.LoanExpansion; r.NoLoans = true; }),
            C("nightowl", "Night owl", "You only open when it gets dark.", 14, ChallengeScore.Profit, "Money made", 270, 350, 450,
                r => { Start(r, 3000, 3, "nightlife"); r.OpenFrom = 18; r.OpenUntil = 24; }),
            C("skeleton", "Skeleton crew", "Three pairs of hands, counting family.", 14, ChallengeScore.Profit, "Money made", 1950, 2600, 3300,
                r => { Start(r, 3000, 3, "lowrent"); r.MaxStaff = 2; r.NoPromotions = true; }),
            C("rival", "Beat Marco", "He opened on the same day as you. Win the street.", 10, ChallengeScore.DaysWon, "Days won", 5, 6, 8,
                r => { Start(r, 500, 1); r.RivalAtStart = true; }),
            C("critics", "Critic week", "The papers all come in one week.", 7, ChallengeScore.CriticStars, "Average critic stars", 2.5, 3.2, 4,
                r => { Start(r, 4000, 3, "office"); r.CriticEveryDay = true; }),
            C("gradec", "Grade C rescue", "The last owner left a mess. Win back the A.", 15, ChallengeScore.AStreak, "A grades in a row", 1, 2, 3,
                r => { Start(r, 2500, 3, "park"); r.StartGrade = "C"; r.StartClean = 40; r.InspectorEvery = 5; }),
            C("budget", "Budget bites", "Good food, nothing over five dollars.", 7, ChallengeScore.Guests, "Guests served", 310, 410, 500,
                r => { Start(r, 3000, 3, "lowrent"); r.MaxPrice = 5; }),
            C("rain", "Rainy season", "It never stops. Give people a reason to stay.", 10, ChallengeScore.Guests, "Guests served", 350, 460, 600,
                r => { Start(r, 600, 2); r.WeatherLock = ModeRules.WeatherRain; }),
            C("onedish", "One-dish wonder", "Do one thing, and do it well.", 14, ChallengeScore.Profit, "Money made", 600, 800, 1050,
                r => { Start(r, 300); r.MaxMenu = 1; r.BlockedUpgrades = new[] { Catalog.UpFryer, Catalog.UpBurger, Catalog.UpHerbFries }; }),
            C("truck", "Truck tour", "No fixed address. Follow the crowds.", 14, ChallengeScore.TruckGuests, "Guests served from the truck", 360, 470, 600,
                r => { Start(r, 2000, 5); r.StartTruck = Balance.Truck.Used; r.StandClosed = true; }),
            new ChallengeDef
            {
                Id = "fresh", Name = "Fresh start", Text = "Small fridge, big plans.", Days = 10, Score = ChallengeScore.Profit, ScoreName = "Money made",
                Bronze = 950, Silver = 1300, Gold = 1650, PickPlace = true,
                SetRules = r => { Start(r, 2500, 3, "office"); r.CoolerFactor = 0.5; }
            }
        };

        public static ChallengeDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>What "Try again" starts: the same challenge, but for the weekly one always this week's.</summary>
        public static ChallengeDef Again(ChallengeDef def, int thisWeek) { return def.Id == Weekly ? WeeklyChallenge.For(thisWeek) : def; }

        /// <summary>The challenge a saved game belongs to (null when this version does not know it).</summary>
        public static ChallengeDef Resolve(string id, int week) { return id == Weekly ? (week > 0 ? WeeklyChallenge.For(week) : null) : Get(id); }
    }

    /// <summary>
    /// Step 7.4: one challenge a week, the same for everybody. The week number is made from the PC's date in the Unity layer
    /// and passed in; everything here follows from that number.
    /// </summary>
    public static class WeeklyChallenge
    {
        /// <summary>Weeks start on Monday. 1970-01-05 (day 4 after 1970-01-01) was one.</summary>
        public static int WeekOf(int daysSince1970) { return (daysSince1970 - 4) / 7; }
        public static int DaysLeft(int daysSince1970) { return 7 - ((daysSince1970 - 4) % 7 + 7) % 7; }

        private sealed class Twist
        {
            public string Id, Text;
            public bool Hard;
            public Action<ModeRules> Apply;
        }

        private static Twist T(string id, string text, bool hard, Action<ModeRules> apply) { return new Twist { Id = id, Text = text, Hard = hard, Apply = apply }; }

        private static List<Twist> Twists(int staffCap)
        {
            return new List<Twist>
            {
                T("rain", "rain every day", true, r => r.WeatherLock = ModeRules.WeatherRain),
                T("staff", "at most " + staffCap + " hired people", true, r => r.MaxStaff = staffCap),
                T("price", "nothing over $6", true, r => r.MaxPrice = 6),
                T("busy", "half as many guests again", false, r => r.Guests = 1.5),
                T("quiet", "a quarter fewer guests", true, r => r.Guests = 0.75),
                T("noloans", "no loans", false, r => r.NoLoans = true),
                T("critic", "a critic every day", false, r => r.CriticEveryDay = true),
                T("until18", "open only until 18:00", true, r => r.OpenUntil = 18),
                T("cooler", "half-size cooler", true, r => r.CoolerFactor = 0.5)
            };
        }

        /// <summary>The ids of this week's two twists, for the checks.</summary>
        public static string[] TwistIds(int week)
        {
            List<Twist> picked;
            Make(week, out picked);
            return new[] { picked[0].Id, picked[1].Id };
        }

        public static ChallengeDef For(int week)
        {
            List<Twist> picked;
            return Make(week, out picked);
        }

        private static ChallengeDef Make(int week, out List<Twist> picked)
        {
            Rng rng = new Rng(unchecked((uint)week * 2654435761u ^ 0x7E3A91C5u));
            PlaceDef place = Catalog.Neighbourhoods[rng.Int(0, Catalog.Neighbourhoods.Length - 1)];
            int season = rng.Int(0, 3);
            int days = rng.Chance(0.5) ? 7 : 10;
            int kind = rng.Int(0, 2);
            ChallengeScore score = kind == 0 ? ChallengeScore.Profit : kind == 1 ? ChallengeScore.Guests : ChallengeScore.Rating;

            List<Twist> pool = Twists(rng.Int(2, 3));
            if (place.Id == "nightlife") pool.RemoveAll(t => t.Id == "until18");
            if (score == ChallengeScore.Profit && place.RentPerNight > 100) pool.RemoveAll(t => t.Id == "price");
            Twist first = pool[rng.Int(0, pool.Count - 1)];
            pool.Remove(first);
            if (first.Id == "busy" || first.Id == "quiet") pool.RemoveAll(t => t.Id == "busy" || t.Id == "quiet");   // one guest factor
            Twist second = pool[rng.Int(0, pool.Count - 1)];
            List<Twist> two = new List<Twist> { first, second };
            picked = two;

            int hard = (first.Hard ? 1 : 0) + (second.Hard ? 1 : 0);
            double bronze, silver, gold;
            double baseScore = Balance.Weekly.Base(place.Id, score, days);
            if (score == ChallengeScore.Rating)
            {
                double mid = baseScore - hard * Balance.Weekly.HardStars;
                bronze = Math.Round(mid - Balance.Weekly.StarStep, 1);
                silver = Math.Round(mid, 1);
                gold = Math.Round(Math.Min(Balance.Weekly.MaxStars, mid + Balance.Weekly.StarStep), 1);
            }
            else
            {
                double mid = baseScore * Math.Pow(Balance.Weekly.HardFactor, hard);
                bronze = Friendly(mid * 0.8);
                silver = Friendly(mid);
                gold = Friendly(mid * 1.3);
            }

            string seasonName = ModeRules.SeasonIds[season];
            return new ChallengeDef
            {
                Id = ChallengeCatalog.Weekly,
                Week = week,
                Name = "Weekly challenge",
                Text = place.Name + " in " + seasonName + ": " + first.Text + " and " + second.Text + ".",
                Days = days,
                Score = score,
                ScoreName = score == ChallengeScore.Profit ? "Money made" : score == ChallengeScore.Guests ? "Guests served" : "Average rating (100 guests or more)",
                Bronze = bronze,
                Silver = silver,
                Gold = gold,
                SetRules = r =>
                {
                    r.StartPlace = place.Id;
                    r.StartSeason = season;
                    r.StartChapter = place.IsCorner ? Balance.Weekly.CornerChapter : Balance.Weekly.StreetChapter;
                    r.StartCash = place.IsCorner ? Balance.Weekly.CornerCash : Balance.Weekly.StreetCash;
                    for (int i = 0; i < two.Count; i++) two[i].Apply(r);
                }
            };
        }

        /// <summary>Round to a number that looks like a target.</summary>
        private static double Friendly(double v)
        {
            double a = Math.Abs(v);
            double step = a >= 2000 ? 100 : a >= 500 ? 50 : a >= 100 ? 10 : 5;
            return Math.Round(v / step) * step;
        }
    }
}
