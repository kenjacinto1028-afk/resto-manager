using System;
using System.Collections.Generic;
using System.Globalization;

namespace Cafe.Core
{
    /// <summary>One line of the franchising checklist: met or not, and what it says (the refusal text while not met).</summary>
    public sealed class FranchiseNeed
    {
        public string Text;
        public bool Ok;
    }

    /// <summary>
    /// Step 5.5 franchising (spec docs/specs/5.5-franchising.md, section 11 wins): the requirements, signing, visiting, the brand and the
    /// franchises' midnight. Numbers: <see cref="Balance.Franchise"/>; state: <see cref="FranchiseState"/>.
    /// </summary>
    public sealed partial class Simulation
    {
        public const string FranchiseLockedText = "Finish Chapter 7 first.";
        public const string SetBrandFirstText = "Set up your brand first.";
        public const string AllFranchisesText = "You have all 5 franchises.";
        public const string FranchiseTakenText = "You already have a franchise there.";
        public const string NoFranchiseText = "There is no franchise there.";

        public bool FranchisingLocked { get { return State.UnlockChapters < Balance.Franchise.UnlockChapters; } }

        public int FranchisesOpen
        {
            get { int n = 0; for (int i = 0; i < State.Franchise.List.Count; i++) if (State.Franchise.List[i].OpenOn(State.Day)) n++; return n; }
        }

        /// <summary>When franchises may be signed, visited and the brand changed (D9): null = now.</summary>
        private string FranchisePhaseReason()
        {
            if (Phase == DayPhase.GameOver) return "The game is over.";
            return RescueOpen ? "Sort out the money trouble first." : null;
        }

        private static string OneDecimalDown(double v) { return (Math.Floor(v * 10.0 + 1e-9) / 10.0).ToString("0.0", CultureInfo.InvariantCulture); }   // D6: 4.29 never reads 4.3

        private int PlacesOfYourOwn { get { return (City.AtRestaurant ? 1 : 0) + State.Sites.Parked.Count; } }   // a lease you have not moved into yet does not count

        /// <summary>The average of the last 14 days' ratings (0 = fewer than 14 days).</summary>
        public double FranchiseRating
        {
            get
            {
                List<double> h = State.Progress.Rating14;
                if (h.Count < Balance.Franchise.RatingDays) return 0;
                double sum = 0;
                for (int i = 0; i < h.Count; i++) sum += h[i];
                return sum / h.Count;
            }
        }

        /// <summary>The first place without a grade A ("" = all A). A place never inspected counts as its cleanliness grade (D7).</summary>
        private string NotGradeAPlace(out string grade)
        {
            if (City.AtRestaurant)
            {
                grade = State.Inspector.Grade.Length > 0 ? State.Inspector.Grade : InspectionResult.GradeFor((int)Math.Round(State.Clean.Score));
                if (grade != "A") return City.Rented;
            }
            for (int i = 0; i < State.Sites.Parked.Count; i++)
            {
                SiteRoomSave room = State.Sites.Parked[i].Room;
                grade = room.Inspector != null && !string.IsNullOrEmpty(room.Inspector.Grade) ? room.Inspector.Grade
                    : InspectionResult.GradeFor((int)Math.Round(room.Clean != null ? room.Clean.Score : Balance.Clean.Start));
                if (grade != "A") return State.Sites.Parked[i].Place;
            }
            grade = "A";
            return "";
        }

        private static void Need(List<FranchiseNeed> l, bool ok, string done, string missing) { l.Add(new FranchiseNeed { Ok = ok, Text = ok ? done : missing }); }

        /// <summary>Everything a new franchise needs, in the order the refusals come in.</summary>
        public List<FranchiseNeed> FranchiseNeeds()
        {
            List<FranchiseNeed> l = new List<FranchiseNeed>();
            FranchiseState f = State.Franchise;
            Need(l, !FranchisingLocked, "Chapter 7 finished.", FranchiseLockedText);
            Need(l, PlacesOfYourOwn >= Balance.Franchise.MinPlaces, "2 places of your own.", "Needs 2 places of your own.");

            int days = State.Progress.Rating14.Count;
            double rating = FranchiseRating;
            string min = Balance.Franchise.MinRating.ToString("0.0", CultureInfo.InvariantCulture);
            Need(l, days >= Balance.Franchise.RatingDays && rating >= Balance.Franchise.MinRating - 1e-9,
                min + " stars over the last " + Balance.Franchise.RatingDays + " days (now " + OneDecimalDown(rating) + ").",
                days < Balance.Franchise.RatingDays ? "Needs " + Balance.Franchise.RatingDays + " days of ratings (has " + days + ")."
                    : "Needs an average of " + min + " stars over the last " + Balance.Franchise.RatingDays + " days (now " + OneDecimalDown(rating) + ").");

            string grade;
            string bad = NotGradeAPlace(out grade);
            Need(l, bad.Length == 0, "Health grade A everywhere.",
                bad.Length == 0 ? "" : "Needs health grade A everywhere (" + Catalog.PlaceName(bad) + " has a " + InspectorState.GradeText(grade) + ").");
            Need(l, f.BrandSet, "Your brand is set up.", SetBrandFirstText);

            int newest = 0;
            for (int i = 0; i < f.List.Count; i++) newest = Math.Max(newest, f.List[i].OpensDay - Balance.Franchise.OpenAfterDays);
            int again = newest + Balance.Franchise.SignEveryDays;
            Need(l, f.List.Count == 0 || State.Day >= again, "No other franchise signed this week.", "One new franchise a week: again on day " + again + ".");
            Need(l, f.List.Count < FranchiseState.Spots.Length, "A free spot.", AllFranchisesText);
            return l;
        }

        /// <summary>Why you cannot sign a new franchise at all now (null = you can).</summary>
        public string FranchiseReason()
        {
            string phase = FranchisePhaseReason();
            if (phase != null) return phase;
            List<FranchiseNeed> l = FranchiseNeeds();
            for (int i = 0; i < l.Count; i++) if (!l[i].Ok) return l[i].Text;
            return null;
        }

        public string SignFranchiseReason(string spot)
        {
            if (FranchiseState.SpotById(spot) == null) return "Unknown spot.";
            if (State.Franchise.At(spot) != null) return FranchiseTakenText;
            return FranchiseReason();
        }

        /// <summary>Sell the right to use your name at this spot: $5,000 for you now (property sold, not the day's profit), open in 3 days.</summary>
        public bool SignFranchise(string spot)
        {
            if (SignFranchiseReason(spot) != null) return false;
            State.Wallet.Add(Balance.Franchise.SignPrice);   // the new owner pays you (D8)
            State.Ledger.Property -= Balance.Franchise.SignPrice;
            State.Ledger.FranchiseSigned += Balance.Franchise.SignPrice;
            Franchise f = new Franchise { Spot = spot, OpensDay = State.Day + Balance.Franchise.OpenAfterDays };
            State.Franchise.Add(f);
            if (State.World.Open.Count > 0) State.World.Tickets++;   // step 9.2
            Events.RaiseNotice("Franchise signed: " + f.Name + ". You get " + Dollars(Balance.Franchise.SignPrice) + ". It opens on day " + f.OpensDay + ".");
            return true;
        }

        // ---------- visiting ----------

        public string VisitReason(string spot)
        {
            Franchise f = State.Franchise.At(spot);
            if (f == null) return NoFranchiseText;
            string phase = FranchisePhaseReason();
            if (phase != null) return phase;
            if (!f.OpenOn(State.Day)) return "It opens on day " + f.OpensDay + ".";
            int again = f.LastVisit + Balance.Franchise.VisitEveryDays;
            if (f.LastVisit > 0 && State.Day < again) return "You were just there: again on day " + again + ".";
            if (!State.Wallet.CanAfford(Balance.Franchise.VisitPrice)) return "You need " + Dollars(Balance.Franchise.VisitPrice) + ".";
            return null;
        }

        private static readonly string[][] VisitTexts =
        {
            new[] { "The fries were cold and nobody wiped the tables.", "Two of the staff did not know the menu.", "The queue moved slowly and nobody said hello." },
            new[] { "The food was fine, but not the way you make it.", "The counter was sticky by lunch.", "Half the signs still show last month's prices." },
            new[] { "Almost right: the buns could be fresher.", "Friendly team, a slow afternoon.", "The windows could use a clean." },
            new[] { "Spotless, and the food tasted like yours.", "Everyone knew the menu by heart.", "All you could find was a crooked sign." }
        };

        /// <summary>$150: quality +0.6 at once; three lines about what was wrong stay on the card until the next morning (D10).</summary>
        public bool VisitFranchise(string spot)
        {
            if (VisitReason(spot) != null) return false;
            Franchise f = State.Franchise.At(spot);
            State.Wallet.Spend(Balance.Franchise.VisitPrice);
            State.Ledger.Other += Balance.Franchise.VisitPrice;
            int band = f.Quality < Balance.Franchise.PatchQuality ? 0 : f.Quality < 3.5 ? 1 : f.Quality < 4.25 ? 2 : 3;   // only picks the words
            f.VisitLines.Clear();
            f.VisitLines.AddRange(VisitTexts[band]);
            f.Quality = Math.Min(Balance.Franchise.MaxQuality, f.Quality + Balance.Franchise.VisitGain);
            f.LastVisit = State.Day;
            return true;
        }

        // ---------- the brand ----------

        private bool BrandDish(string id)
        {
            MenuItemDef d = Catalog.Item(id);
            return d != null && d.RequiresUpgrade != Catalog.UpSpecial && (OwnsItem(id) || State.Franchise.Items.Contains(id));   // D11
        }

        /// <summary>The dishes the brand menu may hold.</summary>
        public List<string> BrandDishes()
        {
            List<string> l = new List<string>();
            for (int i = 0; i < Catalog.Items.Length; i++) if (BrandDish(Catalog.Items[i].Id)) l.Add(Catalog.Items[i].Id);
            return l;
        }

        /// <summary>Would saving this menu change it (and cost every franchise 0.2)?</summary>
        public bool BrandMenuChanges(IList<string> items)
        {
            List<string> now = State.Franchise.Items;
            if (now.Count == 0) return false;
            if (items.Count != now.Count) return true;
            for (int i = 0; i < items.Count; i++) if (!now.Contains(items[i])) return true;
            return false;
        }

        public string SetBrandReason(IList<string> items)
        {
            string phase = FranchisePhaseReason();
            if (phase != null) return phase;
            if (FranchisingLocked) return FranchiseLockedText;
            if (items == null || items.Count < Balance.Franchise.MinItems || items.Count > Balance.Franchise.MaxItems)
                return "Tick " + Balance.Franchise.MinItems + " to " + Balance.Franchise.MaxItems + " dishes.";
            for (int i = 0; i < items.Count; i++) if (!BrandDish(items[i]) || items.IndexOf(items[i]) != i) return "You do not have that dish.";
            return null;
        }

        /// <summary>Menu, price level (-1, 0, 1) and standard (0 Relaxed, 1 Good, 2 Strict). Counts from tonight.</summary>
        public bool SetBrand(IList<string> items, int price, int standard)
        {
            if (SetBrandReason(items) != null) return false;
            FranchiseState f = State.Franchise;
            bool changed = BrandMenuChanges(items);
            f.Items.Clear();
            f.Items.AddRange(items);
            f.Price = Math.Max(FranchiseState.PriceLow, Math.Min(FranchiseState.PriceHigh, price));
            f.Standard = Math.Max(FranchiseState.Relaxed, Math.Min(FranchiseState.Strict, standard));
            if (changed)
                for (int i = 0; i < f.List.Count; i++) f.List[i].Quality = Math.Max(Balance.Franchise.MinQuality, f.List[i].Quality - Balance.Franchise.MenuChangeCost);
            return true;
        }

        // ---------- the night ----------

        /// <summary>D3: the average daily sales of one of your own places (the days you ran them), between $400 and $1,500.</summary>
        public double FranchiseBase
        {
            get
            {
                double sum = 0;
                int places = 0;
                if (City.HasLease) AddPlaceSales(State.Sites.Active, ref sum, ref places);
                for (int i = 0; i < State.Sites.Parked.Count; i++) AddPlaceSales(State.Sites.Parked[i].History, ref sum, ref places);
                return Math.Max(Balance.Franchise.MinBase, Math.Min(Balance.Franchise.MaxBase, places == 0 ? 0 : sum / places));
            }
        }

        private static void AddPlaceSales(List<SiteDay> h, ref double sum, ref int places)
        {
            if (h.Count == 0) return;
            double s = 0;
            for (int i = 0; i < h.Count; i++) s += h[i].Sales;
            sum += s / h.Count;
            places++;
        }

        /// <summary>
        /// One night of one franchise (spec section 4): quality first, then the sales. Its own dice from seed, day and spot. Changes the
        /// franchise only (quality, history, sales, total, bad nights); the money is the caller's. Also run by BalanceSim.
        /// </summary>
        public static void FranchiseNight(Franchise f, int price, int standard, double b, uint seed, int day)
        {
            uint h = 2166136261u;
            double step, swing;
            unchecked
            {
                for (int i = 0; i < f.Spot.Length; i++) h = (h ^ f.Spot[i]) * 16777619u;
                Rng rng = new Rng(seed ^ h ^ ((uint)day * 0x9E3779B1u) ^ 0x7A4C1D55u);
                step = rng.Range(-Balance.Franchise.Step, Balance.Franchise.Step);
                swing = 1.0 + rng.Range(-Balance.Franchise.SalesSwing, Balance.Franchise.SalesSwing);
            }
            double target = Balance.Franchise.Target[standard] - price * Balance.Franchise.PriceTarget;
            f.Quality = Math.Max(Balance.Franchise.MinQuality, Math.Min(Balance.Franchise.MaxQuality, f.Quality + (target - f.Quality) * Balance.Franchise.Pull + step));
            f.Qualities.Add(f.Quality);
            while (f.Qualities.Count > Balance.Franchise.HistoryDays) f.Qualities.RemoveAt(0);
            f.LowNights = f.Quality < Balance.Franchise.PatchQuality - 1e-9 ? f.LowNights + 1 : 0;
            f.LastSales = Math.Round(b * FranchiseState.SpotById(f.Spot).Factor * Balance.Franchise.StandardSales[standard] * (1.0 + price * Balance.Franchise.PriceSales)
                * (Balance.Franchise.SalesBase + Balance.Franchise.SalesPerStar * f.Quality) * (Demand.IsWeekend(day) ? Balance.Franchise.Weekend : 1.0) * swing, 2);
            f.Total += f.LastFee;
        }

        private static NewsStory FranchiseStory(string headline, string text) { return new NewsStory { Section = "Around town", Headline = headline, Text = text }; }

        /// <summary>D2: the rating day, then each franchise's night, the "all at 4 stars" flag, the bad patch and the closings.</summary>
        internal void FranchiseMidnight()
        {
            FranchiseState f = State.Franchise;
            int day = State.Day;
            RecordRatingDay();
            int open = 0;
            bool allGood = true;
            Franchise struggling = null;
            for (int i = 0; i < f.List.Count; i++)
            {
                Franchise x = f.List[i];
                if (!x.OpenOn(day)) continue;
                if (x.OpensDay == day)
                    Stats.FranchiseStories.Add(FranchiseStory(BrandName + " opens " + x.Where, (Brand.Set ? "A new " + BrandName + " franchise" : "A new franchise under your name") + " served its first guests " + x.Where + " today."));
                FranchiseNight(x, f.Price, f.Standard, FranchiseBase, _tasteSeed, day);
                State.Wallet.Add(x.LastFee);
                State.Ledger.FranchiseFees += x.LastFee;
                open++;
                allGood &= x.Quality >= Balance.Franchise.GoodStars - 1e-9;
                if (x.LowNights > 0 && struggling == null) struggling = x;
            }
            Stats.FranchiseCount = open;
            if (open >= Balance.Franchise.GoodCount && allGood) State.Progress.FranchiseGood = true;
            if (struggling != null && f.PatchUntil <= day)   // D4: one at a time, a new one may start on the last night
            {
                f.PatchUntil = day + Balance.Franchise.PatchDays;
                Stats.FranchiseStories.Add(FranchiseStory("Bad patch " + struggling.Where, "Guests complain about the franchise " + struggling.Where + ", and people remember " + (Brand.Set ? "that it says " + BrandName : "whose name is") + " on the door. Your rating drops " + Balance.Franchise.PatchStars.ToString("0.0", CultureInfo.InvariantCulture) + " for " + Balance.Franchise.PatchDays + " days."));
                Events.RaiseNotice("The franchise " + struggling.Where + " is doing badly. Your rating suffers for a week.");
            }
            for (int i = f.List.Count - 1; i >= 0; i--)
            {
                Franchise x = f.List[i];
                if (x.LowNights >= Balance.Franchise.CloseNights)
                {
                    f.List.RemoveAt(i);
                    Stats.FranchiseStories.Add(FranchiseStory("The franchise " + x.Where + " closes", "After " + Balance.Franchise.CloseNights + " bad nights in a row the owner gave up. The spot can be sold again."));
                    Events.RaiseNotice("The franchise " + x.Where + " has closed.");
                }
                else if (x.LowNights == Balance.Franchise.CloseNights - Balance.Franchise.CloseWarning && x.OpenOn(day))
                    Events.RaiseNotice("The owner " + x.Where + " will close in " + Balance.Franchise.CloseWarning + " days unless it gets better: visit it.");
            }
        }

        /// <summary>D5: from Chapter 5 done, one number a night: the average over where you are and your open parked places.</summary>
        private void RecordRatingDay()
        {
            if (State.UnlockChapters < Balance.Lot.UnlockChapters) return;
            double sum = 0;
            int n = 0;
            if (Stats.Ratings.Count > 0) { sum += Stats.AverageRating + State.Franchise.DeltaOn(State.Day); n++; }
            for (int i = 0; i < Stats.SiteRows.Count; i++) if (Stats.SiteRows[i].Rating > 0) { sum += Stats.SiteRows[i].Rating; n++; }
            if (n == 0) return;
            List<double> h = State.Progress.Rating14;
            h.Add(sum / n);
            while (h.Count > Balance.Franchise.RatingDays) h.RemoveAt(0);
        }

        /// <summary>"Airport is struggling (2.7 stars): visit it".</summary>
        private void AddFranchiseToDo(List<string> l)
        {
            for (int i = 0; i < State.Franchise.List.Count; i++)
            {
                Franchise x = State.Franchise.List[i];
                if (x.OpenOn(State.Day) && x.Quality < Balance.Franchise.PatchQuality - 1e-9) l.Add(x.Name + " is struggling (" + OneDecimalDown(x.Quality) + " stars): visit it");
            }
        }
    }
}
