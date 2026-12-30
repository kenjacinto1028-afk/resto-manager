using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>
    /// What a save file looks like on disk (ARCHITECTURE §4). A small header (format, version, time),
    /// a "summary" so the Load screen can list slots quickly, and the "state" with everything needed
    /// to restart the morning of that day. These classes are plain data: no game logic here.
    /// </summary>
    public sealed class SaveFile
    {
        [JsonProperty("format")] public string Format = Balance.Save.Format;
        [JsonProperty("version")] public int Version = Balance.Save.Version;
        [JsonProperty("gameVersion")] public string GameVersion = Balance.Save.GameVersion;
        [JsonProperty("savedAtUtc")] public string SavedAtUtc = "";
        [JsonProperty("summary")] public SaveSummary Summary = new SaveSummary();
        [JsonProperty("state")] public SaveState State = new SaveState();
    }

    /// <summary>The short block shown in the Load screen.</summary>
    public sealed class SaveSummary
    {
        [JsonProperty("day")] public int Day;
        [JsonProperty("cash")] public double Cash;
        [JsonProperty("chapter")] public int Chapter;
        [JsonProperty("label")] public string Label = "";
    }

    /// <summary>Stock of one menu item.</summary>
    public sealed class StockSave
    {
        [JsonProperty("qty")] public int Qty;
        [JsonProperty("avgQuality")] public double AvgQuality;
        [JsonProperty("avgCost")] public double AvgCost;
        [JsonProperty("had", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Had;   // empty now, and the last of it was free
        // step 2.4: batches, oldest first. Missing in an old save (then the pile is one batch with full nights).
        [JsonProperty("batches", NullValueHandling = NullValueHandling.Ignore)] public List<BatchSave> Batches;
    }

    /// <summary>One batch of stock (step 2.4).</summary>
    public sealed class BatchSave
    {
        [JsonProperty("qty")] public int Qty;
        [JsonProperty("quality")] public double Quality = 3.0;
        [JsonProperty("cost")] public double Cost;
        [JsonProperty("nights")] public int Nights = 1;
    }

    /// <summary>Step 6.10: your brand. "off" lists only the places switched off.</summary>
    public sealed class BrandSave
    {
        [JsonProperty("name")] public string Name;
        [JsonProperty("shape")] public string Shape;
        [JsonProperty("picture")] public string Picture;
        [JsonProperty("letters")] public string Letters;
        [JsonProperty("main")] public string Main;
        [JsonProperty("second")] public string Second;
        [JsonProperty("board")] public string Board;
        [JsonProperty("off", NullValueHandling = NullValueHandling.Ignore)] public List<string> Off;
    }

    /// <summary>The bank block (RULES §21).</summary>
    public sealed class BankSave
    {
        [JsonProperty("loanId")] public string LoanId;
        [JsonProperty("principalLeft")] public double PrincipalLeft;
        [JsonProperty("nightsLeft")] public int NightsLeft;
        [JsonProperty("redNights")] public int RedNights;
        [JsonProperty("loansTaken")] public int LoansTaken;
    }

    /// <summary>Counters that live across days.</summary>
    public sealed class LifetimeSave
    {
        [JsonProperty("served")] public int Served;
        [JsonProperty("bestDay")] public int BestDay;
    }

    /// <summary>One person: a staff member or an applicant (Phase 0.2).</summary>
    public sealed class EmployeeSave
    {
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("name")] public string Name = "";
        [JsonProperty("role")] public string Role = "";
        [JsonProperty("personality")] public string Personality = "Calm";
        [JsonProperty("cook")] public int Cook = 1;
        [JsonProperty("service")] public int Service = 1;
        [JsonProperty("charm")] public int Charm = 1;
        [JsonProperty("quirk")] public string Quirk = "";
        [JsonProperty("wage")] public double Wage;
        [JsonProperty("daysLeft")] public int DaysLeft;
        // step 2.1 staff growth: all optional; growthV is 1 when written (old saves have 0 and load with the defaults)
        [JsonProperty("growthV")] public int GrowthV;
        [JsonProperty("xpCook")] public double XpCook;
        [JsonProperty("xpService")] public double XpService;
        [JsonProperty("xpCharm")] public double XpCharm;
        [JsonProperty("morale")] public int Morale = 70;
        [JsonProperty("stress")] public double Stress;
        [JsonProperty("streak")] public int Streak;
        [JsonProperty("hours7")] public List<double> Hours7 = new List<double>();
        [JsonProperty("totalHours")] public double TotalHours;
        [JsonProperty("title")] public string Title = "";
        [JsonProperty("rest")] public string Rest = "after5";
        [JsonProperty("offTomorrow")] public bool OffTomorrow;
        [JsonProperty("forcedRest")] public int ForcedRest;
        [JsonProperty("noticeDays")] public int NoticeDays;
        [JsonProperty("raiseAsk")] public double RaiseAsk;
        [JsonProperty("raiseDays")] public int RaiseDays;
        /// <summary>0 working, 1 day off, 2 sick, 3 burned out: who rests this morning (so a loaded morning matches the saved one).</summary>
        [JsonProperty("restToday")] public int RestToday;
        // step 3.5 contracts and training: all optional (old saves keep these defaults)
        [JsonProperty("contract")] public string Contract = "full";
        [JsonProperty("contractDays")] public int ContractDays = Balance.Hr.ContractDays;
        [JsonProperty("renew")] public bool Renew = true;
        [JsonProperty("trainSkill")] public string TrainSkill = "";
        /// <summary>Levels gained at a training day's midnight, still to be turned into a raise request.</summary>
        [JsonProperty("levelsPending")] public int LevelsPending;
        // step 4.5: left out while zero
        [JsonProperty("daysWorked", DefaultValueHandling = DefaultValueHandling.Ignore)] public int DaysWorked;
        [JsonProperty("lastRaiseAskDay", DefaultValueHandling = DefaultValueHandling.Ignore)] public int LastRaiseAskDay;
        // step 5.1: the parked restaurant this person works at; left out for where you are
        [JsonProperty("travelUntil", DefaultValueHandling = DefaultValueHandling.Ignore)] public int TravelUntil;   // step 9.2
        [JsonProperty("siteId", NullValueHandling = NullValueHandling.Ignore)] public string SiteId;
        // step 5.2: a one-day temp; left out for everybody else
        [JsonProperty("temp", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Temp;
    }

    /// <summary>Step 5.2: temps booked for tomorrow.</summary>
    public sealed class AgencySave
    {
        [JsonProperty("cooks")] public int Cooks;
        [JsonProperty("servers")] public int Servers;
    }

    /// <summary>The warmer settings of one item (Phase 0.2b). The food in the tray is not saved.</summary>
    public sealed class PrepSave
    {
        [JsonProperty("prepAhead")] public bool PrepAhead;
        [JsonProperty("target")] public int Target = Balance.Warmer.TargetDefault;
        [JsonProperty("refill")] public string Refill = "empty";
    }

    /// <summary>The specials board (Phase 0.2b): what is on it this morning and the prices.</summary>
    public sealed class SpecialsSave
    {
        [JsonProperty("on")] public bool On = true;
        [JsonProperty("dog")] public int Dog;
        [JsonProperty("fries")] public int Fries;
        [JsonProperty("dogCost")] public double DogCost;
        [JsonProperty("friesCost")] public double FriesCost;
        [JsonProperty("dogPrice")] public double DogPrice = Balance.Specials.DogPrice;
        [JsonProperty("friesPrice")] public double FriesPrice = Balance.Specials.FriesPrice;
    }

    /// <summary>What a regular saw at the stand last time, so they can comment on what is new (RULES §12).</summary>
    public sealed class RegularSeenSave
    {
        [JsonProperty("sign")] public bool Sign;
        [JsonProperty("table")] public bool Table;
        [JsonProperty("fryer")] public bool Fryer;
        [JsonProperty("burger")] public bool Burger;
        [JsonProperty("lemon")] public bool Lemon;
        [JsonProperty("cocoa")] public bool Cocoa;
        [JsonProperty("espresso")] public bool Espresso;
        [JsonProperty("buns")] public bool Buns;
        [JsonProperty("dog")] public double Dog;
        [JsonProperty("special")] public bool Special;
        /// <summary>Step 3.1: what they saw of their own table (the original one). Missing in old saves = as it always was.</summary>
        [JsonProperty("origGone")] public bool OrigGone;
        [JsonProperty("origX")] public double OrigX = Balance.Build.OriginalX;
        [JsonProperty("origZ")] public double OrigZ = Balance.Build.OriginalZ;
        [JsonProperty("origRot")] public int OrigRot;
        [JsonProperty("origColor")] public int OrigColor;

        public RegularSeenSave Copy()
        {
            return new RegularSeenSave { Sign = Sign, Table = Table, Fryer = Fryer, Burger = Burger, Lemon = Lemon, Cocoa = Cocoa, Espresso = Espresso, Buns = Buns, Dog = Dog, Special = Special,
                OrigGone = OrigGone, OrigX = OrigX, OrigZ = OrigZ, OrigRot = OrigRot, OrigColor = OrigColor };
        }
    }

    /// <summary>One regular's saved story (Phase 0.3).</summary>
    public sealed class RegularSave
    {
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("hearts")] public int Hearts;
        [JsonProperty("met")] public bool Met;
        [JsonProperty("visits")] public int Visits;
        [JsonProperty("seen")] public RegularSeenSave Seen;
        /// <summary>They already shared their idea (the "Regular has an idea" moment comes once per regular).</summary>
        [JsonProperty("wished")] public bool Wished;
    }

    /// <summary>The regulars block (Phase 0.3): the five people plus lifetime counters.</summary>
    public sealed class RegularsSave
    {
        [JsonProperty("greetings")] public int Greetings;
        [JsonProperty("usualReady")] public int UsualReady;
        [JsonProperty("people")] public List<RegularSave> People = new List<RegularSave>();
    }

    /// <summary>Marco's Dogs, the rival (Phase 0.3, RULES §13).</summary>
    public sealed class RivalSave
    {
        [JsonProperty("announced")] public bool Announced;
        [JsonProperty("active")] public bool Active;
        [JsonProperty("opensDay")] public int OpensDay;
        [JsonProperty("price")] public double Price = Balance.Rival.StartPrice;
        [JsonProperty("rating")] public double Rating = Balance.Rival.StartRating;
        [JsonProperty("signature")] public string Signature = "";
        [JsonProperty("mood")] public int Mood = Balance.Rival.StartMood;
        [JsonProperty("known")] public bool Known;
        [JsonProperty("pact")] public int Pact;
        [JsonProperty("wins")] public int Wins;
        [JsonProperty("losses")] public int Losses;
        [JsonProperty("streak")] public int Streak;
        [JsonProperty("bestStreak")] public int BestStreak;
        [JsonProperty("hasLast")] public bool HasLast;
        [JsonProperty("lastWon")] public bool LastWon;
        [JsonProperty("lastMine")] public double LastMine;
        [JsonProperty("lastTheirs")] public double LastTheirs;
        [JsonProperty("lastLost")] public int LastLost;
        [JsonProperty("lastPrice")] public double LastPrice;
        [JsonProperty("lastSignature")] public string LastSignature = "";
    }

    /// <summary>Goals and achievements (Phase 0.3). Finished chapters are saved as chaptersCompleted.</summary>
    public sealed class ProgressSave
    {
        [JsonProperty("goals")] public List<string> Goals = new List<string>();
        [JsonProperty("achievements")] public SortedDictionary<string, int> Achievements = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("bestProfit")] public double BestProfit;
        [JsonProperty("midStreak")] public int MidStreak;
        [JsonProperty("star45")] public bool Star45;
        [JsonProperty("bestCrewHours")] public double BestCrewHours;
        [JsonProperty("truckTrips", DefaultValueHandling = DefaultValueHandling.Ignore)] public int TruckTrips;      // step 4.2
        [JsonProperty("truckStar", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool TruckStar;       // step 4.2
        // step 5.1, Chapter 6: left out while zero
        [JsonProperty("secondNights", DefaultValueHandling = DefaultValueHandling.Ignore)] public int SecondNights;
        [JsonProperty("managerRan", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool ManagerRan;
        [JsonProperty("bothProfit", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool BothProfit;
        // step 5.4, Chapter 7: left out while zero
        [JsonProperty("ownNights", DefaultValueHandling = DefaultValueHandling.Ignore)] public int OwnNights;
        [JsonProperty("bestTotalProfit", DefaultValueHandling = DefaultValueHandling.Ignore)] public double BestTotalProfit;
        // step 5.5: left out while empty
        [JsonProperty("rating14", NullValueHandling = NullValueHandling.Ignore)] public List<double> Rating14;
        [JsonProperty("franchiseGood", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool FranchiseGood;
        [JsonProperty("endingDay", DefaultValueHandling = DefaultValueHandling.Ignore)] public int EndingDay;   // step 13.4
    }

    /// <summary>Step 1.2: this year's running totals for the New Year's Eve "year in review".</summary>
    public sealed class YearSave
    {
        [JsonProperty("served")] public int Served;
        [JsonProperty("sales")] public double Sales;
        [JsonProperty("best")] public int BestDay;
        [JsonProperty("bestDay")] public int BestDayNumber;
    }

    /// <summary>Step 1.3: the cleanliness score, how many messes there are (which seats is not saved) and the spotless-days streak.</summary>
    public sealed class CleanSave
    {
        [JsonProperty("score")] public double Score = Balance.Clean.Start;
        [JsonProperty("messes")] public int Messes;
        [JsonProperty("spotlessStreak")] public int SpotlessStreak;
    }

    /// <summary>Step 1.6: the family loan, whether the rescue was offered in this red streak, the total earned.</summary>
    public sealed class RescueSave
    {
        [JsonProperty("familyLoanLeft")] public double FamilyLoanLeft;
        [JsonProperty("familyLoanStartsDay")] public int FamilyLoanStartsDay;
        [JsonProperty("familyLoanTaken")] public bool FamilyLoanTaken;
        [JsonProperty("rescueOffered")] public bool RescueOffered;
        [JsonProperty("belt")] public bool Belt;
        [JsonProperty("totalEarned")] public double TotalEarned;
    }

    /// <summary>Step 2.2: one combo.</summary>
    public sealed class ComboSave
    {
        [JsonProperty("main")] public string Main = "";
        [JsonProperty("fries")] public bool Fries;
        [JsonProperty("drink")] public bool Drink;
        [JsonProperty("price")] public double Price;
        [JsonProperty("on")] public bool On = true;
    }

    /// <summary>Step 2.2: the stamp card switch, each regular's stamps, free meals given so far and the combos.</summary>
    public sealed class DealsSave
    {
        [JsonProperty("stampOn")] public bool StampOn;
        [JsonProperty("stamps")] public SortedDictionary<string, int> Stamps = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("freeMealsTotal")] public int FreeMealsTotal;
        [JsonProperty("combos")] public List<ComboSave> Combos = new List<ComboSave>();
    }

    /// <summary>Step 2.3: one supplier's loyalty points and dates.</summary>
    public sealed class SupplierRelSave
    {
        [JsonProperty("points")] public int Points;
        [JsonProperty("lastOrderDay")] public int LastOrderDay;
        [JsonProperty("lastBadDay")] public int LastBadDay;
        [JsonProperty("level")] public int Level;
    }

    /// <summary>Step 2.3: a bad batch that is held back until the player answers the morning moment.</summary>
    public sealed class PendingBadSave
    {
        [JsonProperty("product")] public string Product = "";
        [JsonProperty("packs")] public int Packs;
        [JsonProperty("tier")] public int Tier;
        [JsonProperty("paid")] public double Paid;
    }

    /// <summary>Step 2.3: loyalty per supplier, the tiers of the last order and a bad batch waiting in the morning.</summary>
    public sealed class SuppliersSave
    {
        [JsonProperty("bySupplier")] public SortedDictionary<string, SupplierRelSave> BySupplier = new SortedDictionary<string, SupplierRelSave>(StringComparer.Ordinal);
        [JsonProperty("lastTiers")] public SortedDictionary<string, int> LastTiers = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("pendingBad", NullValueHandling = NullValueHandling.Ignore)] public PendingBadSave PendingBad;
        [JsonProperty("usedBadBatchDay")] public int UsedBadBatchDay;
        /// <summary>This morning's "Suppliers" lines (level-ups, free samples). Optional: absent means none.</summary>
        [JsonProperty("morningLines", NullValueHandling = NullValueHandling.Ignore)] public List<string> MorningLines;
    }

    /// <summary>Step 3.6: one standing order line. Days is a 7-bit mask (bit 0 Monday ... bit 6 Sunday).</summary>
    public sealed class StandingLineSave
    {
        [JsonProperty("product")] public string Product = "";
        [JsonProperty("packs")] public int Packs = 1;
        [JsonProperty("tier")] public int Tier;
        [JsonProperty("days")] public int Days = Balance.Standing.AllDays;
    }

    /// <summary>Step 3.6: standing orders. Optional: missing means none.</summary>
    public sealed class StandingSave
    {
        [JsonProperty("paused")] public bool Paused;
        [JsonProperty("lines")] public List<StandingLineSave> Lines = new List<StandingLineSave>();
        /// <summary>This morning's delivery: how many standing lines it held and what their packs cost (for the day report).</summary>
        [JsonProperty("deliveredLines")] public int DeliveredLines;
        [JsonProperty("deliveredCost")] public double DeliveredCost;
    }

    /// <summary>Step 3.7: the sales of the last 7 days per cuisine, and what you are known as.</summary>
    public sealed class MenuMixSave
    {
        [JsonProperty("days")] public List<SortedDictionary<string, int>> Days = new List<SortedDictionary<string, int>>();
        [JsonProperty("label")] public string Label = "";
        [JsonProperty("name")] public string Name = "";
        [JsonProperty("chef", NullValueHandling = NullValueHandling.Ignore)] public ChefSave Chef;   // step 5.3
    }

    /// <summary>Step 5.3: the weekly special and the last week's quality and waiters. Missing means nothing yet.</summary>
    public sealed class ChefSave
    {
        [JsonProperty("special", NullValueHandling = NullValueHandling.Ignore)] public string Special;
        [JsonProperty("offers", NullValueHandling = NullValueHandling.Ignore)] public List<string> Offers;
        [JsonProperty("week", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Week;
        [JsonProperty("until", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Until;
        [JsonProperty("picked", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Picked;
        [JsonProperty("days", NullValueHandling = NullValueHandling.Ignore)] public List<ChefDaySave> Days;
        [JsonProperty("missed", DefaultValueHandling = DefaultValueHandling.Ignore)] public int Missed;
    }

    /// <summary>Step 5.3: one day for the Bistro and Fine dining rules.</summary>
    public sealed class ChefDaySave
    {
        [JsonProperty("q")] public double Quality;   // sum over the served orders
        [JsonProperty("n")] public int Orders;
        [JsonProperty("w")] public bool Waiter;
    }

    /// <summary>Step 4.7: the stock pot. Missing means an empty pot with "keep the broth going" on.</summary>
    public sealed class BrothSave
    {
        [JsonProperty("bowls")] public int Bowls;
        [JsonProperty("minutes")] public double Minutes;
        [JsonProperty("quality")] public double Quality;
        [JsonProperty("cost")] public double Cost;
        [JsonProperty("auto")] public bool Auto = true;
    }

    /// <summary>Step 2.5: the health inspector's plan and the grade sticker.</summary>
    public sealed class InspectorSave
    {
        [JsonProperty("nextDay")] public int NextDay;
        [JsonProperty("nextMinute")] public int NextMinute;
        [JsonProperty("grade")] public string Grade = "";
        [JsonProperty("lastDay")] public int LastDay;
        [JsonProperty("movedSooner")] public bool MovedSooner;
    }

    /// <summary>Step 3.1: one placed piece of furniture.</summary>
    public sealed class FurnitureItemSave
    {
        [JsonProperty("uid")] public int Uid;
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("x")] public double X;
        [JsonProperty("z")] public double Z;
        [JsonProperty("rot")] public int Rot;
        [JsonProperty("color")] public int Color;
        [JsonProperty("paid")] public double Paid;
        [JsonProperty("original")] public bool Original;
        /// <summary>Step 3.2: which area it stands in ("resto_office"...). Missing = the stand's patio.</summary>
        [JsonProperty("area", NullValueHandling = NullValueHandling.Ignore)] public string Area;
    }

    /// <summary>Step 3.2: where you are and the rented restaurant. Optional: missing means you are at the corner and rent nothing.</summary>
    public sealed class CitySave
    {
        [JsonProperty("here")] public string Here = Balance.City.CornerId;
        [JsonProperty("rented")] public string Rented = "";
        [JsonProperty("movesInDay")] public int MovesInDay;
        [JsonProperty("nightsRented")] public int NightsRented;
        [JsonProperty("deposit")] public double Deposit;
        [JsonProperty("standMode")] public string StandMode = Balance.City.ModeYou;
        [JsonProperty("standStaff")] public List<string> StandStaff = new List<string>();
        [JsonProperty("standHistory")] public List<double> StandHistory = new List<double>();
        [JsonProperty("lot", NullValueHandling = NullValueHandling.Ignore)] public LotSave Lot;   // step 5.4: left out when rented
    }

    /// <summary>Step 5.4: an own building: what the lot cost and the floor, one string of 0 and 1 per row (no rows before you moved in).</summary>
    public sealed class LotSave
    {
        [JsonProperty("paid")] public double Paid;
        [JsonProperty("kitchen", NullValueHandling = NullValueHandling.Ignore)] public List<string> Kitchen;
        [JsonProperty("dining", NullValueHandling = NullValueHandling.Ignore)] public List<string> Dining;

        // step 5.4b: all left out without walls, names or paint
        [JsonProperty("down", NullValueHandling = NullValueHandling.Ignore)] public List<string> Down;
        [JsonProperty("across", NullValueHandling = NullValueHandling.Ignore)] public List<string> Across;
        [JsonProperty("rooms", NullValueHandling = NullValueHandling.Ignore)] public List<RoomSave> Rooms;
        [JsonProperty("paint", NullValueHandling = NullValueHandling.Ignore)] public string Paint;

        /// <summary>The block for this lot (null when rented).</summary>
        internal static LotSave Of(double paid, FloorPlan plan)
        {
            if (paid <= 0) return null;
            LotSave l = new LotSave { Paid = paid, Kitchen = plan == null ? null : plan.KitchenRows(), Dining = plan == null ? null : plan.DiningRows() };
            if (plan != null) plan.SaveExtras(l);   // step 5.4b
            return l;
        }

        /// <summary>What was paid, kept between 0 (rented) and the street's price.</summary>
        internal static double PaidOf(LotSave l, string place)
        {
            return l == null || double.IsNaN(l.Paid) || double.IsInfinity(l.Paid) ? 0.0 : Math.Max(0.0, Math.Min(Balance.Lot.Price(place), l.Paid));
        }
    }

    /// <summary>Step 5.4b: the look of one room, held by a dining cell of it.</summary>
    public sealed class RoomSave
    {
        [JsonProperty("x")] public int X;
        [JsonProperty("z")] public int Z;
        [JsonProperty("name")] public string Name = "";
        [JsonProperty("style")] public string Style = "";
        [JsonProperty("color")] public int Color;
    }

    /// <summary>Step 3.1: everything placed at the stand, in placement order.</summary>
    public sealed class FurnitureSave
    {
        [JsonProperty("nextUid")] public int NextUid = 1;
        [JsonProperty("items")] public List<FurnitureItemSave> Items = new List<FurnitureItemSave>();
    }

    /// <summary>Step 1.4: a newspaper cutting in the scrapbook.</summary>
    public sealed class ClipSave
    {
        [JsonProperty("day")] public int Day;
        [JsonProperty("section")] public string Section = "";
        [JsonProperty("headline")] public string Headline = "";
        [JsonProperty("text")] public string Text = "";
    }

    /// <summary>Step 1.4: a photo record (the picture itself is a PNG file on the Unity side).</summary>
    public sealed class PhotoSave
    {
        [JsonProperty("file")] public string File = "";
        [JsonProperty("day")] public int Day;
        [JsonProperty("minute")] public int Minute;
        [JsonProperty("filter")] public string Filter = "none";
        [JsonProperty("pinnedTo")] public string PinnedTo;
        [JsonProperty("pet", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Pet;   // step 8.8
    }

    /// <summary>Step 1.4: story levels (regular id to highest hearts ever, 0-5), clippings and photo records.</summary>
    public sealed class ScrapbookSave
    {
        [JsonProperty("stories")] public SortedDictionary<string, int> Stories = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("clips")] public List<ClipSave> Clips = new List<ClipSave>();
        [JsonProperty("photos")] public List<PhotoSave> Photos = new List<PhotoSave>();
    }

    /// <summary>Today's rain plan (Phase 0.3e). Null when it stays dry.</summary>
    public sealed class WeatherSave
    {
        [JsonProperty("start")] public double Start;
        [JsonProperty("end")] public double End;
        [JsonProperty("shower")] public bool Shower;
    }

    /// <summary>The tutorial (Phase 0.3e). Null in older saves: on for day 1, off otherwise.</summary>
    public sealed class TutorialSave
    {
        [JsonProperty("on")] public bool On = true;
        [JsonProperty("step")] public int Step;
        [JsonProperty("hidden")] public bool Hidden;
        [JsonProperty("doneDay")] public int DoneDay;
        [JsonProperty("flags")] public List<string> Flags = new List<string>();
    }

    /// <summary>Step 4.1: the food truck. Optional: missing means no truck and nothing booked.</summary>
    public sealed class TruckBookingSave
    {
        [JsonProperty("day")] public int Day;
        [JsonProperty("event")] public string Event = "";
    }

    public sealed class TruckBuzzSave
    {
        [JsonProperty("untilDay")] public int UntilDay;
        [JsonProperty("pct")] public double Pct;
    }

    public sealed class TruckTripSave
    {
        [JsonProperty("day")] public int Day;
        [JsonProperty("event")] public string Event = "";
        [JsonProperty("served")] public int Served;
        [JsonProperty("sales")] public double Sales;
        [JsonProperty("profit")] public double Profit;
        [JsonProperty("stars")] public double Stars;
    }

    public sealed class DeliverySave
    {
        [JsonProperty("on")] public bool On;
        [JsonProperty("reviews")] public List<double> Reviews = new List<double>();
        [JsonProperty("total")] public int Total;
    }

    public sealed class TruckSave
    {
        [JsonProperty("model")] public string Model = "";
        [JsonProperty("menu")] public List<string> Menu = new List<string>();
        [JsonProperty("load")] public SortedDictionary<string, int> Load = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("crew")] public List<string> Crew = new List<string>();
        [JsonProperty("level")] public double Level = Balance.Truck.LevelDefault;
        [JsonProperty("bookings")] public List<TruckBookingSave> Bookings = new List<TruckBookingSave>();
        [JsonProperty("buzz")] public List<TruckBuzzSave> Buzz = new List<TruckBuzzSave>();
        [JsonProperty("history")] public List<TruckTripSave> History = new List<TruckTripSave>();
    }

    /// <summary>Step 4.4: one street rival.</summary>
    public sealed class StreetRivalSave
    {
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("announced")] public bool Announced;
        [JsonProperty("active")] public bool Active;
        [JsonProperty("opensDay")] public int OpensDay;
        [JsonProperty("daysSeen")] public int DaysSeen;
        [JsonProperty("level")] public double Level;
        [JsonProperty("rating")] public double Rating;
        [JsonProperty("signature")] public string Signature = "";
        [JsonProperty("known")] public bool Known;
        [JsonProperty("wins")] public int Wins;
        [JsonProperty("losses")] public int Losses;
        [JsonProperty("streak")] public int Streak;
        [JsonProperty("bestStreak")] public int BestStreak;
        [JsonProperty("hasLast")] public bool HasLast;
        [JsonProperty("lastWon")] public bool LastWon;
        [JsonProperty("lastMine")] public double LastMine;
        [JsonProperty("lastTheirs")] public double LastTheirs;
        [JsonProperty("lastLost")] public int LastLost;
        [JsonProperty("lastLevel")] public double LastLevel;
        [JsonProperty("lastWhere")] public string LastWhere = "";
    }

    /// <summary>Step 4.5: a multi-day event (road works, school holidays) and the days it runs, both included.</summary>
    public sealed class SpellSave
    {
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("fromDay")] public int FromDay;
        [JsonProperty("untilDay")] public int UntilDay;
    }

    /// <summary>Step 4.7b: an item and one of its colours.</summary>
    public sealed class StylePickSave
    {
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("color")] public int Color;
    }

    /// <summary>Step 4.7b: an extra that is up, or has a colour chosen.</summary>
    public sealed class StyleExtraSave
    {
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("on")] public bool On;
        [JsonProperty("color")] public int Color;
    }

    /// <summary>Step 4.7b: the cosmetics bought and in use. Every part is left out while it is default.</summary>
    public sealed class StyleSave
    {
        [JsonProperty("owned", NullValueHandling = NullValueHandling.Ignore)] public List<string> Owned;
        [JsonProperty("cook", NullValueHandling = NullValueHandling.Ignore)] public StylePickSave Cook;
        [JsonProperty("counter", NullValueHandling = NullValueHandling.Ignore)] public StylePickSave Counter;
        [JsonProperty("waiter", NullValueHandling = NullValueHandling.Ignore)] public StylePickSave Waiter;
        [JsonProperty("awning", NullValueHandling = NullValueHandling.Ignore)] public StylePickSave Awning;
        [JsonProperty("truck", NullValueHandling = NullValueHandling.Ignore)] public StylePickSave Truck;
        [JsonProperty("room", NullValueHandling = NullValueHandling.Ignore)] public StylePickSave Room;
        [JsonProperty("extras", NullValueHandling = NullValueHandling.Ignore)] public List<StyleExtraSave> Extras;
    }

    /// <summary>Step 4.6: one change on one street, days both included.</summary>
    public sealed class StreetChangeSave
    {
        [JsonProperty("id")] public string Id = "";
        [JsonProperty("street")] public string Street = "";
        [JsonProperty("from")] public int From;
        [JsonProperty("until")] public int Until;
    }

    /// <summary>Step 4.5: what manager moments leave behind.</summary>
    public sealed class Moments2Save
    {
        [JsonProperty("boostDay")] public int BoostDay;
        [JsonProperty("boostStop")] public double BoostStop;
        [JsonProperty("catFed")] public int CatFed;
        [JsonProperty("roadSign")] public bool RoadSign;
    }

    /// <summary>Step 4.4: one critic's review.</summary>
    public sealed class ReviewSave
    {
        [JsonProperty("day")] public int Day;
        [JsonProperty("critic")] public string Critic = "";
        [JsonProperty("stars")] public int Stars;
        [JsonProperty("delta")] public double Delta;
        [JsonProperty("until")] public int Until;
    }

    /// <summary>Step 4.4: planned critic visits and the reviews.</summary>
    public sealed class CriticsSave
    {
        [JsonProperty("next")] public SortedDictionary<string, int> Next = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("reviews")] public List<ReviewSave> Reviews = new List<ReviewSave>();
    }

    /// <summary>
    /// Everything needed to restart a morning. Each system (stock, prices, bank, ...) has a
    /// Save(SaveState)/Load(SaveState) pair that fills / reads its own part of this object.
    /// Fields missing from an old file keep the value they have here (the new-game default).
    /// Unknown fields from a NEWER game are kept in <see cref="Extra"/> and written back.
    /// </summary>
    public sealed class SaveState
    {
        [JsonProperty("day")] public int Day = 1;
        [JsonProperty("openMin")] public int OpenMin = Balance.Time.DefaultOpenMinute;
        [JsonProperty("closeWantMin")] public int CloseWantMin = Balance.Time.DefaultCloseMinute;
        [JsonProperty("cash")] public double Cash = Balance.Start.Cash;
        [JsonProperty("rngState")] public uint RngState = 1;
        [JsonProperty("prices")] public SortedDictionary<string, double> Prices = new SortedDictionary<string, double>(StringComparer.Ordinal);
        [JsonProperty("stock")] public SortedDictionary<string, StockSave> Stock = new SortedDictionary<string, StockSave>(StringComparer.Ordinal);
        [JsonProperty("owned")] public List<string> Owned = new List<string>();
        [JsonProperty("known")] public SortedDictionary<string, double> Known = new SortedDictionary<string, double>(StringComparer.Ordinal);
        [JsonProperty("repHistory")] public List<double> RepHistory = new List<double>();
        [JsonProperty("todayEvent")] public string TodayEvent = Catalog.EventQuiet;
        [JsonProperty("nextEvent")] public string NextEvent = Catalog.EventQuiet;
        [JsonProperty("pendingOrder")] public SortedDictionary<string, int> PendingOrder = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("lastOrder")] public SortedDictionary<string, int> LastOrder = new SortedDictionary<string, int>(StringComparer.Ordinal);
        [JsonProperty("bank")] public BankSave Bank = new BankSave();
        [JsonProperty("lifetime")] public LifetimeSave Lifetime = new LifetimeSave();
        [JsonProperty("chaptersCompleted")] public int ChaptersCompleted;
        // step 7.1: the game mode and its rules; left out for Story
        [JsonProperty("mode", NullValueHandling = NullValueHandling.Ignore)] public JToken Mode;
        [JsonProperty("staff")] public List<EmployeeSave> Staff = new List<EmployeeSave>();
        [JsonProperty("applicants")] public List<EmployeeSave> Applicants = new List<EmployeeSave>();
        [JsonProperty("pendingAd")] public string PendingAd = "";
        [JsonProperty("nextStaffNumber")] public int NextStaffNumber = 1;
        /// <summary>HR office level 0-3 (step 3.5).</summary>
        [JsonProperty("hrLevel")] public int HrLevel;
        /// <summary>Station id to 24 person ids ("" = nobody). Null in saves from before the schedule existed.</summary>
        [JsonProperty("schedule")] public SortedDictionary<string, List<string>> Schedule;

        /// <summary>Warmer settings per item id (Phase 0.2b). Missing in older saves: everything "Cook to order".</summary>
        [JsonProperty("prep")] public SortedDictionary<string, PrepSave> Prep = new SortedDictionary<string, PrepSave>(StringComparer.Ordinal);
        /// <summary>The specials board (Phase 0.2b). Null in older saves: board on, nothing on it.</summary>
        [JsonProperty("specials")] public SpecialsSave Specials;

        /// <summary>The five regulars (Phase 0.3). Null in older saves: nobody met yet.</summary>
        [JsonProperty("regulars")] public RegularsSave Regulars;

        /// <summary>The rival stand (Phase 0.3). Null in older saves: no rival yet.</summary>
        [JsonProperty("rival")] public RivalSave Rival;

        /// <summary>Step 4.4: the rivals of the rented streets. Null while all of them are untouched.</summary>
        [JsonProperty("streetRivals", NullValueHandling = NullValueHandling.Ignore)] public List<StreetRivalSave> StreetRivals;
        /// <summary>Step 4.4: critic visits and reviews. Null while there are none.</summary>
        [JsonProperty("critics", NullValueHandling = NullValueHandling.Ignore)] public CriticsSave Critics;

        /// <summary>Goals and achievements (Phase 0.3). Null in older saves: nothing ticked.</summary>
        [JsonProperty("progress")] public ProgressSave Progress;

        /// <summary>Step 5.5: brand and franchises. Null without any.</summary>
        [JsonProperty("franchise", NullValueHandling = NullValueHandling.Ignore)] public FranchiseSave Franchise;
        /// <summary>Step 6.10: your own brand. Null without one.</summary>
        [JsonProperty("brand", NullValueHandling = NullValueHandling.Ignore)] public BrandSave Brand;
        /// <summary>Step 6.10: the day 2 invitation was opened or closed without making a brand. Missing otherwise.</summary>
        [JsonProperty("brandInviteClosed", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool BrandInviteClosed;
        /// <summary>Step 5B.1: the owner's skills. Null without any.</summary>
        [JsonProperty("owner", NullValueHandling = NullValueHandling.Ignore)] public OwnerSave Owner;
        /// <summary>Step 5B.2: the supplier market. Null until prices start to move.</summary>
        [JsonProperty("market", NullValueHandling = NullValueHandling.Ignore)] public MarketSave Market;
        /// <summary>Step 5B.3: guest needs. Null while there is nothing to keep.</summary>
        [JsonProperty("needs", NullValueHandling = NullValueHandling.Ignore)] public NeedsSave Needs;
        /// <summary>Step 6.12: saved room layouts. Null while there is none.</summary>
        [JsonProperty("layouts", NullValueHandling = NullValueHandling.Ignore)] public List<LayoutSave> Layouts;
        /// <summary>Step 6.14: your own dishes (OwnDishesSave, kept loose so a broken block cannot stop the load). Null while unused.</summary>
        [JsonProperty("ownDishes", NullValueHandling = NullValueHandling.Ignore)] public Newtonsoft.Json.Linq.JToken OwnDishes;
        /// <summary>Step 11.2: dish mastery, sold per food (loose so a broken block cannot stop the load). Null while empty.</summary>
        [JsonProperty("mastery", NullValueHandling = NullValueHandling.Ignore)] public Newtonsoft.Json.Linq.JToken Mastery;
        /// <summary>Step 6.13: the Trends days (TrendsSave, kept loose so a broken block cannot stop the load). Null while empty.</summary>
        [JsonProperty("trends", NullValueHandling = NullValueHandling.Ignore), JsonConverter(typeof(OneLineJson))] public Newtonsoft.Json.Linq.JToken Trends;

        /// <summary>Today's rain (Phase 0.3e). Null: dry all day.</summary>
        [JsonProperty("weather", NullValueHandling = NullValueHandling.Ignore)] public WeatherSave Weather;
        [JsonProperty("year", NullValueHandling = NullValueHandling.Ignore)] public YearSave Year;
        /// <summary>Step 1.3: cleanliness. Null in older saves: score 90, no messes, streak 0.</summary>
        [JsonProperty("clean", NullValueHandling = NullValueHandling.Ignore)] public CleanSave Clean;
        /// <summary>Step 1.4: scrapbook. Null in older saves: story levels come from the hearts, no clippings or photos.</summary>
        [JsonProperty("scrapbook", NullValueHandling = NullValueHandling.Ignore)] public ScrapbookSave Scrapbook;

        /// <summary>Step 1.6: bankruptcy rescue. Null in older saves: nothing borrowed from the family, nothing offered.</summary>
        [JsonProperty("rescue", NullValueHandling = NullValueHandling.Ignore)] public RescueSave Rescue;

        /// <summary>Step 2.2: stamp card and combos. Null in older saves: card off, no stamps, no combos.</summary>
        [JsonProperty("deals", NullValueHandling = NullValueHandling.Ignore)] public DealsSave Deals;

        /// <summary>Step 2.3: supplier loyalty and bad batches. Null in older saves: 0 points everywhere, nothing pending.</summary>
        [JsonProperty("suppliers", NullValueHandling = NullValueHandling.Ignore)] public SuppliersSave Suppliers;

        /// <summary>Step 3.6: standing orders. Null in older saves: none.</summary>
        [JsonProperty("standing", NullValueHandling = NullValueHandling.Ignore)] public StandingSave Standing;

        /// <summary>Step 3.7: dishes switched off the menu, and the "known as" mix. Null in older saves: all on, no label.</summary>
        [JsonProperty("menuOff", NullValueHandling = NullValueHandling.Ignore)] public List<string> MenuOff;
        [JsonProperty("menuMix", NullValueHandling = NullValueHandling.Ignore)] public MenuMixSave MenuMix;

        /// <summary>Step 4.7: the stock pot. Null while it is empty and "keep it going" is on (and in older saves).</summary>
        [JsonProperty("broth", NullValueHandling = NullValueHandling.Ignore)] public BrothSave Broth;

        /// <summary>Menu pack 6: spicy dish id to "mild" or "hot". Left out when every dish is Medium.</summary>
        [JsonProperty("spice", NullValueHandling = NullValueHandling.Ignore)] public SortedDictionary<string, string> Spice;

        /// <summary>Step 4.8: the trivia night weekday (1-7). Missing while it is off.</summary>
        [JsonProperty("triviaDay", DefaultValueHandling = DefaultValueHandling.Ignore)] public int TriviaDay;

        /// <summary>Step 2.5: health inspector. Null in older saves: nothing planned, no sticker.</summary>
        [JsonProperty("inspector", NullValueHandling = NullValueHandling.Ignore)] public InspectorSave Inspector;

        /// <summary>Step 3.1: furniture on the patio. Null in older saves: one classic table (two with the old Extra table).</summary>
        [JsonProperty("furniture", NullValueHandling = NullValueHandling.Ignore)] public FurnitureSave Furniture;

        /// <summary>Step 3.2: city map and renting. Null in older saves: at the corner, nothing rented.</summary>
        [JsonProperty("city", NullValueHandling = NullValueHandling.Ignore)] public CitySave City;

        /// <summary>Step 5.1: parked restaurants and the current one's history. Null when there are neither.</summary>
        [JsonProperty("sites", NullValueHandling = NullValueHandling.Ignore)] public SitesSave Sites;

        /// <summary>Step 5.2: booked temps. Null while none are booked.</summary>
        [JsonProperty("agency", NullValueHandling = NullValueHandling.Ignore)] public AgencySave Agency;

        /// <summary>Guests who lingered at the tables yesterday (+2% stop chance each today, max +15%).</summary>
        [JsonProperty("lingeredYesterday")] public int LingeredYesterday;

        /// <summary>The tutorial (Phase 0.3e). Null in older saves.</summary>
        [JsonProperty("tutorial")] public TutorialSave Tutorial;

        /// <summary>Step 4.1: the food truck. Null when there is none.</summary>
        [JsonProperty("truck", NullValueHandling = NullValueHandling.Ignore)] public TruckSave Truck;
        /// <summary>Step 4.3: the delivery app. Null when it was never switched on.</summary>
        [JsonProperty("delivery", NullValueHandling = NullValueHandling.Ignore)] public DeliverySave Delivery;
        /// <summary>Step 4.5: the multi-day event that is running. Null when nothing runs.</summary>
        [JsonProperty("spell", NullValueHandling = NullValueHandling.Ignore)] public SpellSave Spell;
        /// <summary>Step 4.5: tomorrow's passerby boost, the cat and the road works sign. Null while all are zero.</summary>
        [JsonProperty("moments2", NullValueHandling = NullValueHandling.Ignore)] public Moments2Save Moments2;
        /// <summary>Step 4.6: street changes, planned or running. Null while there are none.</summary>
        [JsonProperty("streetChanges", NullValueHandling = NullValueHandling.Ignore)] public List<StreetChangeSave> StreetChanges;
        /// <summary>Step 4.7b: cosmetics. Null while everything is default.</summary>
        [JsonProperty("style", NullValueHandling = NullValueHandling.Ignore)] public StyleSave Style;
        /// <summary>Step 8.1: the story cards (StoryState, kept loose so a broken block cannot stop the load). Null while unused.</summary>
        [JsonProperty("stories", NullValueHandling = NullValueHandling.Ignore)] public JToken Stories;
        [JsonProperty("bonds", NullValueHandling = NullValueHandling.Ignore)] public JToken Bonds;   // step 8.3
        [JsonProperty("cookoff", NullValueHandling = NullValueHandling.Ignore)] public JToken CookOff;   // step 8.7
        [JsonProperty("pet", NullValueHandling = NullValueHandling.Ignore)] public JToken Pet;   // step 8.8
        [JsonProperty("jumpIn", NullValueHandling = NullValueHandling.Ignore)] public JToken JumpIn;   // step 11.1
        [JsonProperty("world", NullValueHandling = NullValueHandling.Ignore)] public JToken World;   // step 9.2
        [JsonProperty("trips", NullValueHandling = NullValueHandling.Ignore)] public JToken Trips;   // step 11.3
        [JsonProperty("landmark", NullValueHandling = NullValueHandling.Ignore)] public JToken Landmark;   // step 14.0
        /// <summary>Blocks this version does not know about (kept so nothing is lost).</summary>
        [JsonExtensionData] public Dictionary<string, JToken> Extra = new Dictionary<string, JToken>();
    }
}
