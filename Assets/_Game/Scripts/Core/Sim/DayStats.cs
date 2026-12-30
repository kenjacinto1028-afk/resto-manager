using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>Counters for the current day. Cleared every morning; copied into the <see cref="DayReport"/> at midnight.</summary>
    public sealed class DayStats
    {
        public int Passersby;            // people who walked past (spawned)
        public double StandSales;        // step 3.2: what the stand earned by itself tonight (staff ran it)
        public double StandPay;          // step 6.13: ...and what its staff were paid for it
        public string StandLine = "";    // step 3.2: "Stand (run by staff): +$84 sales", "Stand closed" or ""
        public int TilesWalked;          // step 3.3: tiles staff walked in the restaurant kitchen today (there and back)
        public double WalkSeconds;       // step 3.3: the seconds those walks added to orders
        public int Window2Served;        // step 3.4: guests served at window 2
        public int HotGuests;            // menu pack 6: guests whose order held a Hot dish...
        public int TooHotGuests;         // ...and those who found it too hot
        public bool TriviaRan;           // step 4.8: trivia night was on today...
        public int TriviaServed;         // ...and the guests served while it ran
        public int TableGroups;          // step 3.4: groups seated at a table
        public int TableGuests;          // ...and the people in them
        public int GroupsNoTable;        // groups that left the door without a table ("No table for 3.")
        public int GuestsNoTable;
        public int GroupsGaveUp;         // seated groups that gave up waiting ("We gave up.")
        // step 4.3: delivery orders
        public int DeliveryOrders;       // picked up
        public double DeliverySales;     // their bills
        public double DeliveryFees;
        public int DeliveryLate;         // picked up and packed late
        public int DeliveryMissed;       // sold out, dropped
        public int DeliveryCancelled;    // not picked up by midnight
        public readonly List<DeliveryOrder> DeliveryList = new List<DeliveryOrder>();   // every order taken today
        public bool OwnTallied;          // step 6.14: today's own-dish sales are in the totals
        public readonly List<string> MasteryLines = new List<string>();   // step 11.2: levels reached at midnight
        public readonly List<string> LandmarkLines = new List<string>();   // step 14.0
        public string FirstMastered;                                     // ...the name of the first food ever Mastered, if that was tonight
        public int Smoothed;             // step 5B.1: bad ratings lifted by "Smooth it over"
        /// <summary>Step 6.11: stars lost today by topic (positive numbers); luck is left out.</summary>
        public readonly Dictionary<string, double> StarsLost = new Dictionary<string, double>();

        internal void CountStarsLost(List<RatingReason> why)
        {
            for (int i = 0; i < why.Count; i++)
            {
                RatingReason r = why[i];
                if (r.Delta >= 0 || r.Topic == RatingReason.Luck) continue;
                double had;
                StarsLost.TryGetValue(r.Topic, out had);
                StarsLost[r.Topic] = had - r.Delta;
            }
        }
        public int Served;
        public int RushRuns;             // step 11.1: rush hours you worked today...
        public double RushTips;          // ...the tips you earned in them
        public int RushGrade;            // ...and the best grade (1 C, 2 B, 3 A)
        public int LeftInLine;           // ran out of patience ("Left the line")
        public int LineTooLong;          // saw a line of 4 and walked on
        public int SoldOut;              // food sold out
        public int SignNoticed;          // passersby who noticed the sign
        public int Substitutions;        // took a second choice
        public int FromWarmer;           // portions served out of the warmer (RULES §8)
        public int StaleServed;          // warmer food served past "fresh"
        public int SpecialsSold;         // chili dogs + loaded fries (RULES §15)
        public int Tossed;               // portions thrown in the bin (too old, unsold specials, burgers at closing)
        public double TossedCost;        // what those portions cost
        public int SavedForTomorrow;     // leftovers kept as tomorrow's specials
        public readonly List<SpoilLine> SpoiledOver = new List<SpoilLine>();   // thrown out because the cooler was full (step 2.4)
        public int ServedCheap;          // served while the hot dog cost $3 or less
        public int ServedLunch;          // served 12:00-14:00 (RULES §18)
        public int ServedNight;          // served after 23:00
        public int ServedRain;           // served while it was raining
        public double QualitySum;        // step 5.3: food quality of the served orders...
        public int QualityCount;         // ...and how many
        public bool WaiterOnShift;       // step 5.3: table service ran today
        public int Lingered;             // guests who stayed at the tables after eating (RULES §15)
        public int ExtraSodas;           // "one more soda" bought while lingering
        public int DuckedIn;             // passersby who ducked in from a shower (RULES §11)
        public bool SingAlong;           // the evening sing-along happened today
        public int MomentsShown;         // manager moments offered today
        public double FullCrewMinutes;   // game minutes (while open) with every station staffed
        public int WentToRival;          // interested passersby who crossed the road to Marco's
        public int Greetings;            // regulars greeted today
        public double CleanOpen;         // cleanliness at opening (step 1.3)
        public double CleanClose;        // cleanliness at closing time / midnight
        public double CleanLowest = 100; // lowest today
        public int Spills;               // spills today
        public int MessesWiped;          // messes wiped today
        public bool ClosingCleanUp;      // the closing clean-up happened
        public readonly List<string> NewStories = new List<string>();   // "New story: Mrs. Okafor, part 3" (step 1.4)
        public int UsualReady;           // regulars whose whole usual came from the warmer
        public int FreeMeals;            // free meals on the stamp card today (step 2.2)
        public double FreeWorth;         // what they would have cost
        public readonly Dictionary<string, int> CombosSold = new Dictionary<string, int>();   // combo name to number sold
        public readonly Dictionary<string, int> CuisineSold = new Dictionary<string, int>();   // step 3.7: cuisine to sales
        public readonly Dictionary<string, int> NeedServed = new Dictionary<string, int>();   // step 5B.3: need id to guests served
        public readonly Dictionary<string, int> NeedMissed = new Dictionary<string, int>();   // ...and turned away for want of a fitting dish
        public int HappyFoodies;                                                             // ...food lovers who recommend you
        public InspectionResult Inspection;   // today's health inspection, or null (step 2.5)
        public int LevelUps;             // skill level-ups today (step 2.1)
        public int RaisesAsked;          // raise requests made at midnight
        public int ContractsRenewed;     // step 3.5: contracts that renewed at midnight
        public int InTraining;           // step 3.5: people who were at a training day today
        public readonly List<string> StaffLines = new List<string>();   // level-ups, raises, rests, sick days, notices, promotions
        public readonly List<string> SupplierLines = new List<string>();   // level-ups and bad batches (step 2.3)
        public readonly List<string> RestTomorrow = new List<string>();
        public readonly List<GuestComment> Comments = new List<GuestComment>();
        public readonly List<int> Ratings = new List<int>();
        public readonly Dictionary<string, int> SoldByItem = new Dictionary<string, int>();
        public readonly Dictionary<string, int> ExtrasUsed = new Dictionary<string, int>();   // "buns" / "cheese" used today (step 1.1)
        public readonly Dictionary<string, int> ServedByBand = new Dictionary<string, int>();
        public readonly int[] ServedByHour = new int[24];   // step 6.13
        public readonly int[] LostByHour = new int[24];     // step 6.13: left the line, line too long, no table
        public double BadBatchCost;                         // step 6.13: a bad batch thrown out (not in the food used)

        public double AverageRating
        {
            get
            {
                if (Ratings.Count == 0) return 0.0;
                double s = 0;
                for (int i = 0; i < Ratings.Count; i++) s += Ratings[i];
                return s / Ratings.Count;
            }
        }

        public int CombosTotal { get { int n = 0; foreach (KeyValuePair<string, int> kv in CombosSold) n += kv.Value; return n; } }

        public void CountCombo(string name)
        {
            int n;
            CombosSold.TryGetValue(name, out n);
            CombosSold[name] = n + 1;
        }

        /// <summary>Step 5.1: what the parked restaurants did tonight.</summary>
        public readonly List<SiteRow> SiteRows = new List<SiteRow>();

        /// <summary>Step 5.5: franchises open tonight and what the paper says about them.</summary>
        public int FranchiseCount;
        public readonly List<NewsStory> FranchiseStories = new List<NewsStory>();

        public void CountCuisine(string itemId)
        {
            string c = Catalog.CuisineOf(itemId);
            if (c.Length == 0) return;
            int n;
            CuisineSold.TryGetValue(c, out n);
            CuisineSold[c] = n + 1;
        }

        public void CountItem(string itemId)
        {
            int n;
            SoldByItem.TryGetValue(itemId, out n);
            SoldByItem[itemId] = n + 1;
        }
    }

    /// <summary>Step 4.1: the food truck's trip, for the end-of-day window.</summary>
    public sealed class TruckReport
    {
        public string EventName;
        public string Line = "";
        public int Served, Loaded, LeftInLine, LineTooLong, SoldOut;
        public double Sales, Fee, Upkeep, CrewPay, FoodCost, Profit, Stars;
        public int CameBack, Spoiled;
        public string CameBackLine = "";
        public string SpoiledLine = "";
        public string BuzzLine = "";
    }

    /// <summary>
    /// The end-of-day report shown at midnight (RULES §21 report rows plus guests and ratings).
    /// It is a snapshot: later changes to the game do not alter it.
    /// </summary>
    /// <summary>How one regular's day went, for the report.</summary>
    public sealed class RegularDayInfo
    {
        public string Id;
        public string Name;
        public bool Met;
        public int Hearts;
        public string Note;       // "Came, 4 stars", "Found you closed", "Expected" ... or "" for "not today"
    }

    public sealed class DayReport
    {
        public int Day;
        public string TodayEventHeadline;
        /// <summary>Step 1.2: the season of this day, and the holiday's name (null on a normal day).</summary>
        public Season Season;
        public string Holiday;
        public double OpenCash;
        public double Sales;
        public double Tips;              // all tips; the rush hour's own are in RushLine
        public string RushLine = "";     // "Rush hour: grade A, $34 tips" or ""
        public double Wages;
        /// <summary>Step 5B.1: wages were paid with "Lean team", and how many skill points were new at midnight.</summary>
        public bool LeanTeam;
        public int SkillPoints;
        public double RushDeliveries;
        public double AdsAndEquipment;
        public double Borrowed;
        public double LoanPayment;
        /// <summary>Step 3.2: the restaurant's rent taken tonight, what the stand earned by itself, and the report line ("Stand closed", "" at the stand).</summary>
        public double Rent;
        /// <summary>Step 5.4: the upkeep of your own buildings tonight, and lots and floors bought minus refunds and sales (the "Building" line of the cash summary).</summary>
        public double Upkeep, Property;
        /// <summary>Step 4.1: the food truck's money today, its report line ("" without a trip) and the numbers behind it (null without a trip).</summary>
        public double TruckSales, TruckCosts, TruckWages, TruckSold;
        public string TruckLine = "";
        public TruckReport Truck;
        public double StandSales;
        public string StandLine = "";
        /// <summary>Step 3.7: "Known as: Tex-Mex Grill (American 52%, ...)." and "Italian: 23 sold. ..." ("" when nothing); the label's new name when it changed tonight.</summary>
        public string KnownAsLine = "";
        public string CuisineLine = "";
        public string NewKnownAs = "";
        /// <summary>Step 3.6: "Standing orders: 2 lines delivered ($88.20)." ("" when the morning's delivery had none).</summary>
        public string StandingLine = "";
        /// <summary>Step 3.3: tiles staff walked in the kitchen today, the seconds that added, and the report line ("" at the stand).</summary>
        public int TilesWalked;
        public double WalkSeconds;
        public string KitchenLine = "";
        /// <summary>Step 3.4: "Table service: 38 guests in 17 groups; 2 groups left waiting for a table." and "Window 2 served 41 guests." ("" when it does not apply).</summary>
        public string TableLine = "";
        public string Window2Line = "";
        /// <summary>Step 4.3: the delivery app's day and its report line ("" when no order came).</summary>
        public int DeliveryOrders, DeliveryLate, DeliveryMissed, DeliveryCancelled;
        public double DeliverySales, AppFees, AppRating;
        public string DeliveryLine = "";
        public int TableGroups, TableGuests, GroupsNoTable, GroupsGaveUp, Window2Served;
        /// <summary>The neighbourhood you worked in today.</summary>
        public string PlaceName = "";
        public double CloseCash;
        public double StockUsedAtCost;
        public double RestockPaidLastNight;
        public int Served;
        public int Passersby;
        public int LeftInLine;
        public int LineTooLong;
        public int SoldOut;
        public int SignNoticed;
        public double AverageRating;     // 0 when nobody rated
        public int[] StarCounts = new int[6]; // index 1..5
        public double Reputation;        // average of the last 3 days (after today)
        public int BestDayServed;
        public bool InTheRed;            // cash below $0 after the nightly loan payment
        public bool GameOver;
        public string RedWarning;        // text for the red banner, or null
        public string NextEventHeadline;
        public string NextEventText;
        public Dictionary<string, int> SoldByItem = new Dictionary<string, int>();
        public readonly List<string> MasteryLines = new List<string>();   // step 11.2
        public readonly List<string> LandmarkLines = new List<string>();   // step 14.0
        public readonly List<OwnDishDay> OwnDishes = new List<OwnDishDay>();   // step 6.14: the own dishes that sold today
        public Dictionary<string, int> ExtrasUsed = new Dictionary<string, int>();   // extras used today: "buns", "cheese"
        public Dictionary<string, int> StockLeft = new Dictionary<string, int>();
        public double LoanOwed;          // principal still owed after tonight's payment
        public int FromWarmer;
        public int SpecialsSold;
        public int Tossed;
        public double TossedCost;
        public int SavedForTomorrow;
        /// <summary>Step 2.4: spoiled tonight (and thrown out because the cooler was full today): portions and cost, by item.</summary>
        public Dictionary<string, int> SpoiledByItem = new Dictionary<string, int>();
        public Dictionary<string, double> SpoiledCostByItem = new Dictionary<string, double>();
        public int SpoiledPortions;
        public double SpoiledCost;
        /// <summary>Portions that will be on their last night tomorrow ("use today").</summary>
        public int UseTomorrow;
        /// <summary>"Spoiled overnight: 6 hot dogs, 4 buns ($7.80)." ("" when nothing).</summary>
        public string SpoiledLine = "";
        public int Greetings;
        public int UsualReady;
        public int Lingered;
        public double CleanOpen, CleanClose, CleanLowest;   // step 1.3
        public int Spills, MessesWiped;
        public bool ClosingCleanUp;
        /// <summary>The one-line cleanliness report: "Cleanliness 88 -> 93 (lowest 74), 1 spill, closing clean-up +30."</summary>
        public string CleanLine
        {
            get
            {
                string s = "Cleanliness " + (int)Math.Round(CleanOpen) + " \u2192 " + (int)Math.Round(CleanClose) + " (lowest " + (int)Math.Round(CleanLowest) + ")";
                s += ", " + Spills + (Spills == 1 ? " spill" : " spills");
                s += ClosingCleanUp ? ", closing clean-up +" + (int)Balance.Clean.ClosingBonus + "." : ", no closing clean-up.";
                return s;
            }
        }
        public int ExtraSodas;
        /// <summary>Step 3.1: cozy points of the patio at closing and the sentence for the report ("" when there is no decor).</summary>
        public double PatioCozy;
        public string PatioLine = "";
        public int DuckedIn;
        public bool SingAlong;
        public bool Rained;               // it rained at some point today
        public bool ShowerTomorrow;       // the weather desk expects a passing shower tomorrow
        public double OtherSpending;
        /// <summary>Step 4.5: money a manager moment brought in.</summary>
        public double ExtraIncome;
        public double FriendPlaces;   // step 8.3
        public double MarcoShare;     // step 8.4
        public double Rewards;
        public List<string> GoalsReached = new List<string>();
        public List<string> ChaptersDone = new List<string>();
        public List<string> Achievements = new List<string>();   // ids earned today
        public int WentToRival;
        public bool RivalActive;
        public bool RivalWon;
        public bool RivalAnnounced;       // the paper announced the rival tonight
        // step 4.4
        public bool MarcoToday;                    // Marco competed today (you were at the corner)
        public string StreetRivalId = "";          // the street rival who competed today
        public string RivalName = "";              // the shop you competed with ("" = none)
        public List<string> StreetAnnounced = new List<string>();
        public List<ReviewEffect> Reviews = new List<ReviewEffect>();
        public List<NewsStory> News = new List<NewsStory>();   // The Daily Bite
        public List<RegularDayInfo> Regulars = new List<RegularDayInfo>();
        /// <summary>Step 1.4: story parts unlocked today, e.g. "New story: Mrs. Okafor, part 3".</summary>
        public List<string> NewStories = new List<string>();
        public List<GuestComment> Comments = new List<GuestComment>();
        /// <summary>Step 2.1: what happened to the team today (level-ups, raises, rest days, sick days, notices, promotions).</summary>
        public List<string> StaffLines = new List<string>();
        /// <summary>Step 2.1: the short "Team: ..." line for the Day summary ("" when nothing happened).</summary>
        public string TeamLine = "";
        /// <summary>Step 2.2: free meals on stamp cards and combos sold today.</summary>
        public int FreeMeals;
        public double FreeWorth;
        public Dictionary<string, int> CombosSold = new Dictionary<string, int>();
        public int CombosTotal { get { int n = 0; foreach (KeyValuePair<string, int> kv in CombosSold) n += kv.Value; return n; } }
        /// <summary>"Deals: 12 combos, 3 free meals ($14.25 given away)." ("" when nothing happened.)</summary>
        public string DealsLine = "";
        public string TriviaLine = "";   // step 4.8
        public string SpiceLine = "";    // menu pack 6
        /// <summary>"3 free meals on stamp cards, $14.25 given away" ("" when none).</summary>
        public string FreeMealsLine = "";
        /// <summary>Step 2.3: "Suppliers: Rosa's Bakery is now Valued. Bad batch from Bulk Foods sent back." ("" when nothing happened).</summary>
        public string SuppliersLine = "";
        /// <summary>Step 5B.2: "Market since last night: ..." ("" when nothing you use moved much).</summary>
        public string MarketLine = "";
        /// <summary>Step 5B.3: "Needs: 9 served, 6 walked on (4 vegan, 2 milk allergy)." ("" when nobody with a need came).</summary>
        public string NeedsLine = "";
        public List<string> SupplierLines = new List<string>();
        /// <summary>Step 2.5: today's health inspection (null = no visit) and its Day summary line ("" = no visit).</summary>
        public InspectionResult Inspection;
        public string InspectionLine = "";
        /// <summary>Step 5.1: one row and one line for each restaurant you are not in, and their money together (food = paid in cash).</summary>
        public List<SiteRow> Sites = new List<SiteRow>();
        public List<string> SiteLines = new List<string>();
        public double SiteSales, SiteFood, SiteWages, SiteRent;
        /// <summary>Step 5.5: the franchises' fees tonight and the report line ("Franchises (3): +$164 fees", "" without one).</summary>
        public double FranchiseFees, FranchiseSigned;
        public string FranchiseLine = "";
    }
}
