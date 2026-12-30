using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>The game modes (docs/specs/7.1-modes-sandbox.md). Ids are saved and never change.</summary>
    public static class Modes
    {
        public const string Story = "story", Sandbox = "sandbox", Challenge = "challenge";
        public static readonly string[] All = { Story, Sandbox, Challenge };

        /// <summary>What goes in front of this mode's save names. Story keeps the names it always had.</summary>
        public static string Prefix(string id) { return id == Story ? "" : (id == Challenge ? Challenge : Sandbox) + "-"; }

        public static string Name(string id) { return id == Story ? "Story" : id == Challenge ? "Challenge" : "Sandbox"; }

        /// <summary>
        /// The mode of a saved game. No block = Story. A block this version cannot read counts as Sandbox, so it can never
        /// be written over a story save.
        /// </summary>
        public static string IdOf(SaveState s)
        {
            if (s == null || s.Mode == null || s.Mode.Type == JTokenType.Null) return Story;
            JObject o = s.Mode as JObject;
            JToken id = o == null ? null : o["id"];
            string text = id != null && id.Type == JTokenType.String ? (string)id : null;
            return Array.IndexOf(All, text) >= 0 ? text : Sandbox;
        }
    }

    /// <summary>
    /// The rules of a game. The default values change nothing (that is the Story game). Step 7.3 adds its own rules here:
    /// a field, a line in <see cref="Write"/>, one in <see cref="Read"/> and (if it differs from Story) one in <see cref="Differences"/>.
    /// </summary>
    public sealed class ModeRules
    {
        public const string WeatherOff = "off", WeatherSunny = "sunny", WeatherRain = "rain", WeatherSnow = "snow";
        public static readonly string[] WeatherChoices = { WeatherOff, WeatherSunny, WeatherRain, WeatherSnow };
        public static readonly string[] SeasonIds = { "spring", "summer", "autumn", "winter" };

        // ---------- only at the start ----------
        public double StartCash = Balance.Start.Cash;
        public int StartChapter;
        public string StartPlace = Balance.City.CornerId;
        /// <summary>0 spring, 1 summer, 2 autumn, 3 winter.</summary>
        public int StartSeason;

        // ---------- can be changed later in Sandbox ----------
        public bool UnlimitedMoney;
        public bool AllUnlocked;
        public string WeatherLock = WeatherOff;
        public bool Rival = true, Inspector = true, Spoilage = true, Bankruptcy = true, StaffMood = true, NeedsAndMarket = true;
        public double Guests = 1.0;
        public bool FreeBuilding;
        /// <summary>Step 8.1: story cards, and the sandbox way to read them all at once.</summary>
        public bool Stories = true, FastStories;
        /// <summary>Step 11.2: dish mastery.</summary>
        public bool Mastery = true;
        /// <summary>For checks only: CoreCheck's older games compare numbers, so they play (and count) without mastery.</summary>
        public static bool ChecksWithoutMastery;
        /// <summary>For checks only: the same for tips all day.</summary>
        public static bool ChecksWithoutTips;
        /// <summary>Step 9.2: every city is open.</summary>
        public bool AllCities;

        // ---------- step 7.3: the extra rules of challenges, all off by default ----------

        /// <summary>Most hired people (temps count), 0 = no limit.</summary>
        public int MaxStaff;
        /// <summary>The hours you may be open (0 = as you like).</summary>
        public int OpenFrom, OpenUntil;
        /// <summary>Most foods on the menu, 0 = no limit.</summary>
        public int MaxMenu;
        /// <summary>Highest price of anything, 0 = no limit.</summary>
        public double MaxPrice;
        /// <summary>A loan you start out owing (its money is not given).</summary>
        public string StartLoan = "";
        public bool NoLoans, CriticEveryDay, NoPromotions, StandClosed, RivalAtStart;
        public string StartGrade = "";
        public double StartClean;
        /// <summary>The inspector comes every this many days, 0 = as usual.</summary>
        public int InspectorEvery;
        // the arrays are never changed in place
        public string[] StartUpgrades = new string[0];
        public string[] BlockedUpgrades = new string[0];
        public string StartTruck = "";
        /// <summary>The size of the cooler, 0.5 = half.</summary>
        public double CoolerFactor = 1.0;
        /// <summary>Days of the game (1 = the first) on which it snows.</summary>
        public int[] SnowDays = new int[0];

        public ModeRules Clone() { return (ModeRules)MemberwiseClone(); }

        /// <summary>These rules with the start rules of another set (start rules cannot change during a game).</summary>
        internal ModeRules WithStartOf(ModeRules other)
        {
            ModeRules r = Clone();
            r.StartCash = other.StartCash;
            r.StartChapter = other.StartChapter;
            r.StartPlace = other.StartPlace;
            r.StartSeason = other.StartSeason;
            return r;
        }

        /// <summary>Put every value on a choice that exists.</summary>
        public void Fix()
        {
            StartCash = double.IsNaN(StartCash) ? Balance.Start.Cash : Math.Max(Balance.Modes.MinStartCash, Math.Min(Balance.Modes.MaxStartCash, StartCash));
            StartChapter = Math.Max(0, Math.Min(ProgressCatalog.Chapters.Length, StartChapter));
            if (Catalog.Place(StartPlace) == null || (!AllCities && Catalog.Place(StartPlace).City != Balance.World.Home)) StartPlace = Balance.City.CornerId;
            StartSeason = Math.Max(0, Math.Min(SeasonIds.Length - 1, StartSeason));
            if (Array.IndexOf(WeatherChoices, WeatherLock) < 0) WeatherLock = WeatherOff;
            double best = 1.0, gap = double.MaxValue;
            for (int i = 0; i < Balance.Modes.GuestChoices.Length && !double.IsNaN(Guests); i++)
            {
                double d = Math.Abs(Balance.Modes.GuestChoices[i] - Guests);
                if (d < gap) { gap = d; best = Balance.Modes.GuestChoices[i]; }
            }
            Guests = best;
            MaxStaff = Math.Max(0, Math.Min(100, MaxStaff));
            OpenFrom = Math.Max(0, Math.Min(23, OpenFrom));
            OpenUntil = OpenUntil <= 0 ? 0 : Math.Max(Math.Max(Balance.Time.EarliestCloseHour, OpenFrom + 1), Math.Min(24, OpenUntil));
            MaxMenu = Math.Max(0, Math.Min(1000, MaxMenu));
            MaxPrice = double.IsNaN(MaxPrice) || MaxPrice <= 0 ? 0 : Math.Max(Balance.Modes.LowestMaxPrice, Math.Min(1000, MaxPrice));
            if (Catalog.Loan(StartLoan) == null) StartLoan = "";
            if (StartGrade != "A" && StartGrade != "B" && StartGrade != "C") StartGrade = "";
            StartClean = double.IsNaN(StartClean) ? 0 : Math.Max(0, Math.Min(100, StartClean));
            InspectorEvery = Math.Max(0, Math.Min(Balance.Inspector.MaxAheadDays, InspectorEvery));
            if (StartTruck != Balance.Truck.Used && StartTruck != Balance.Truck.New) StartTruck = "";
            CoolerFactor = double.IsNaN(CoolerFactor) ? 1.0 : Math.Max(0.25, Math.Min(1.0, CoolerFactor));
            StartUpgrades = StartUpgrades ?? new string[0];
            BlockedUpgrades = BlockedUpgrades ?? new string[0];
            SnowDays = SnowDays ?? new int[0];
        }

        /// <summary>The values that differ from Story, for the save file.</summary>
        internal JObject Write()
        {
            ModeRules d = new ModeRules();
            JObject o = new JObject();
            if (StartCash != d.StartCash) o["startCash"] = StartCash;
            if (StartChapter != d.StartChapter) o["startChapter"] = StartChapter;
            if (StartPlace != d.StartPlace) o["startPlace"] = StartPlace;
            if (StartSeason != d.StartSeason) o["startSeason"] = SeasonIds[StartSeason];
            if (UnlimitedMoney) o["unlimitedMoney"] = true;
            if (AllUnlocked) o["allUnlocked"] = true;
            if (WeatherLock != d.WeatherLock) o["weather"] = WeatherLock;
            if (!Rival) o["rival"] = false;
            if (!Inspector) o["inspector"] = false;
            if (!Spoilage) o["spoilage"] = false;
            if (!Bankruptcy) o["bankruptcy"] = false;
            if (!StaffMood) o["staffMood"] = false;
            if (!NeedsAndMarket) o["needsAndMarket"] = false;
            if (Guests != d.Guests) o["guests"] = Guests;
            if (FreeBuilding) o["freeBuilding"] = true;
            if (!Stories) o["stories"] = false;
            if (FastStories) o["fastStories"] = true;
            if (!Mastery) o["mastery"] = false;
            if (AllCities) o["allCities"] = true;
            if (MaxStaff > 0) o["maxStaff"] = MaxStaff;
            if (OpenFrom > 0) o["openFrom"] = OpenFrom;
            if (OpenUntil > 0) o["openUntil"] = OpenUntil;
            if (MaxMenu > 0) o["maxMenu"] = MaxMenu;
            if (MaxPrice > 0) o["maxPrice"] = MaxPrice;
            if (StartLoan.Length > 0) o["startLoan"] = StartLoan;
            if (NoLoans) o["noLoans"] = true;
            if (CriticEveryDay) o["criticEveryDay"] = true;
            if (NoPromotions) o["noPromotions"] = true;
            if (StandClosed) o["standClosed"] = true;
            if (RivalAtStart) o["rivalAtStart"] = true;
            if (StartGrade.Length > 0) o["startGrade"] = StartGrade;
            if (StartClean > 0) o["startClean"] = StartClean;
            if (InspectorEvery > 0) o["inspectorEvery"] = InspectorEvery;
            if (StartUpgrades.Length > 0) o["startUpgrades"] = new JArray(StartUpgrades);
            if (BlockedUpgrades.Length > 0) o["blockedUpgrades"] = new JArray(BlockedUpgrades);
            if (StartTruck.Length > 0) o["startTruck"] = StartTruck;
            if (CoolerFactor != d.CoolerFactor) o["coolerFactor"] = CoolerFactor;
            if (SnowDays.Length > 0) o["snowDays"] = new JArray(SnowDays);
            return o;
        }

        /// <summary>Unknown names are ignored, values of the wrong kind keep the default, out-of-range ones go to the nearest choice.</summary>
        internal static ModeRules Read(JObject o)
        {
            ModeRules r = new ModeRules();
            if (o == null) return r;
            r.StartCash = Num(o, "startCash", r.StartCash);
            r.StartChapter = (int)Math.Max(-1000, Math.Min(1000, Num(o, "startChapter", r.StartChapter)));
            r.StartPlace = Str(o, "startPlace", r.StartPlace);
            r.StartSeason = Math.Max(0, Array.IndexOf(SeasonIds, Str(o, "startSeason", SeasonIds[0])));
            r.UnlimitedMoney = Flag(o, "unlimitedMoney", r.UnlimitedMoney);
            r.AllUnlocked = Flag(o, "allUnlocked", r.AllUnlocked);
            r.WeatherLock = Str(o, "weather", r.WeatherLock);
            r.Rival = Flag(o, "rival", r.Rival);
            r.Inspector = Flag(o, "inspector", r.Inspector);
            r.Spoilage = Flag(o, "spoilage", r.Spoilage);
            r.Bankruptcy = Flag(o, "bankruptcy", r.Bankruptcy);
            r.StaffMood = Flag(o, "staffMood", r.StaffMood);
            r.NeedsAndMarket = Flag(o, "needsAndMarket", r.NeedsAndMarket);
            r.Guests = Num(o, "guests", r.Guests);
            r.FreeBuilding = Flag(o, "freeBuilding", r.FreeBuilding);
            r.Stories = Flag(o, "stories", r.Stories);
            r.FastStories = Flag(o, "fastStories", r.FastStories);
            r.Mastery = Flag(o, "mastery", r.Mastery);
            r.AllCities = Flag(o, "allCities", r.AllCities);
            r.MaxStaff = Int(o, "maxStaff");
            r.OpenFrom = Int(o, "openFrom");
            r.OpenUntil = Int(o, "openUntil");
            r.MaxMenu = Int(o, "maxMenu");
            r.MaxPrice = Num(o, "maxPrice", 0);
            r.StartLoan = Str(o, "startLoan", "");
            r.NoLoans = Flag(o, "noLoans", false);
            r.CriticEveryDay = Flag(o, "criticEveryDay", false);
            r.NoPromotions = Flag(o, "noPromotions", false);
            r.StandClosed = Flag(o, "standClosed", false);
            r.RivalAtStart = Flag(o, "rivalAtStart", false);
            r.StartGrade = Str(o, "startGrade", "");
            r.StartClean = Num(o, "startClean", 0);
            r.InspectorEvery = Int(o, "inspectorEvery");
            r.StartUpgrades = Strings(o, "startUpgrades");
            r.BlockedUpgrades = Strings(o, "blockedUpgrades");
            r.StartTruck = Str(o, "startTruck", "");
            r.CoolerFactor = Num(o, "coolerFactor", 1.0);
            List<int> snow = new List<int>();
            if (o["snowDays"] is JArray days) foreach (JToken t in days) if (t.Type == JTokenType.Integer) snow.Add((int)Math.Max(0, Math.Min(10000, (long)t)));
            r.SnowDays = snow.ToArray();
            r.Fix();
            return r;
        }

        private static int Int(JObject o, string key) { return (int)Math.Max(-1000, Math.Min(1000, Num(o, key, 0))); }
        private static string[] Strings(JObject o, string key)
        {
            List<string> l = new List<string>();
            if (o[key] is JArray a) foreach (JToken t in a) if (t.Type == JTokenType.String) l.Add((string)t);
            return l.ToArray();
        }
        private static bool Flag(JObject o, string key, bool d) { JToken t = o[key]; return t != null && t.Type == JTokenType.Boolean ? (bool)t : d; }
        private static double Num(JObject o, string key, double d) { JToken t = o[key]; return t != null && (t.Type == JTokenType.Integer || t.Type == JTokenType.Float) ? (double)t : d; }
        private static string Str(JObject o, string key, string d) { JToken t = o[key]; return t != null && t.Type == JTokenType.String ? (string)t : d; }

        /// <summary>The rules that differ from Story, in plain words (the top bar chip's tooltip).</summary>
        public List<string> Differences()
        {
            ModeRules d = new ModeRules();
            List<string> l = new List<string>();
            if (StartCash != d.StartCash) l.Add("Started with " + Simulation.Dollars(StartCash));
            if (StartChapter != 0) l.Add("Started at Chapter " + StartChapter);
            if (StartPlace != d.StartPlace) l.Add("Started in " + Catalog.Place(StartPlace).TheName);
            if (StartSeason != 0) l.Add("Started in " + SeasonIds[StartSeason]);
            if (UnlimitedMoney) l.Add("Unlimited money");
            if (AllUnlocked) l.Add("Everything unlocked");
            if (WeatherLock == WeatherSunny) l.Add("Always sunny");
            if (WeatherLock == WeatherRain) l.Add("Always rain");
            if (WeatherLock == WeatherSnow) l.Add("Always snow");
            if (!Rival) l.Add("No rivals");
            if (!Inspector) l.Add("No health inspector");
            if (!Spoilage) l.Add("Food never spoils");
            if (!Bankruptcy) l.Add("No bankruptcy");
            if (!StaffMood) l.Add("No staff trouble");
            if (!NeedsAndMarket) l.Add("No guest needs or market prices");
            if (Guests != 1.0) l.Add("Guests x" + Guests.ToString("0.##", CultureInfo.InvariantCulture));
            if (FreeBuilding) l.Add("Free building");
            if (!Stories) l.Add("No stories");
            if (FastStories) l.Add("Fast stories");
            if (!Mastery) l.Add("No dish mastery");
            if (AllCities) l.Add("All cities open");
            if (MaxStaff > 0) l.Add("At most " + MaxStaff + " hired people");
            if (OpenFrom > 0) l.Add("Open only from " + GameClock.Format(OpenFrom * 60));
            if (OpenUntil > 0) l.Add("Open only until " + GameClock.Format(OpenUntil * 60));
            if (MaxMenu > 0) l.Add(MaxMenu == 1 ? "One food on the menu" : "At most " + MaxMenu + " foods on the menu");
            if (MaxPrice > 0) l.Add("Nothing over " + Simulation.Dollars(MaxPrice));
            if (StartLoan.Length > 0 && Catalog.Loan(StartLoan) != null) l.Add("The " + Catalog.Loan(StartLoan).Name.ToLowerInvariant() + " is still to pay");
            if (NoLoans) l.Add("No loans");
            if (CriticEveryDay) l.Add("A critic every day");
            if (NoPromotions) l.Add("No promotions");
            if (StandClosed) l.Add("The stand stays closed");
            if (RivalAtStart) l.Add("Marco opens on day 1");
            if (StartGrade.Length > 0) l.Add("Health grade " + StartGrade + " at the start");
            if (StartClean > 0) l.Add("Cleanliness " + StartClean.ToString("0", CultureInfo.InvariantCulture) + " at the start");
            if (InspectorEvery > 0) l.Add("The inspector comes every " + InspectorEvery + " days");
            foreach (string id in StartUpgrades) if (Catalog.Upgrade(id) != null) l.Add("Starts with: " + Catalog.Upgrade(id).Name);
            foreach (string id in BlockedUpgrades) if (Catalog.Upgrade(id) != null) l.Add("Cannot be bought: " + Catalog.Upgrade(id).Name);
            if (StartTruck.Length > 0) l.Add("Starts with the " + StartTruck + " food truck and a crew of two");
            if (CoolerFactor < 1) l.Add(CoolerFactor == 0.5 ? "Half-size cooler" : "Cooler at " + (CoolerFactor * 100).ToString("0", CultureInfo.InvariantCulture) + "%");
            if (SnowDays.Length > 0) l.Add("Snow on days " + string.Join(", ", SnowDays));
            return l;
        }
    }

    /// <summary>Ready-made sandbox rule sets (the chips on the setup screen).</summary>
    public sealed class ModePreset
    {
        public string Name, Text;
        private Action<ModeRules> _set;

        /// <summary>A fresh set of rules with this preset applied.</summary>
        public ModeRules Make()
        {
            ModeRules r = new ModeRules();
            _set(r);
            return r;
        }

        public static readonly ModePreset[] All =
        {
            new ModePreset { Name = "Relaxed", Text = "No bankruptcy, no inspector, no staff trouble, $2,000.",
                _set = r => { r.Bankruptcy = false; r.Inspector = false; r.StaffMood = false; r.StartCash = 2000; } },
            new ModePreset { Name = "Creative", Text = "Unlimited money, everything unlocked, free building, food never spoils.",
                _set = r => { r.UnlimitedMoney = true; r.AllUnlocked = true; r.FreeBuilding = true; r.Spoilage = false; } },
            new ModePreset { Name = "Busy", Text = "Twice as many guests, $1,000.",
                _set = r => { r.Guests = 2.0; r.StartCash = 1000; } },
            new ModePreset { Name = "Tester", Text = "Chapter 5, $20,000, everything unlocked.",
                _set = r => { r.StartChapter = 5; r.StartCash = 20000; r.AllUnlocked = true; } }
        };
    }

    /// <summary>How far a challenge game has come. Saved in the "mode" block.</summary>
    public sealed class ChallengeRun
    {
        public string Id = "";
        public int Week;               // weekly challenges only
        public double RatingSum, Wages;
        public int RatingCount, TruckServed, AStreak;
        /// <summary>Set at the last midnight (never in a save: saves are mornings).</summary>
        public bool Finished;
        public double FinalScore;

        internal JObject Write()
        {
            return new JObject { ["id"] = Id, ["week"] = Week, ["ratingSum"] = RatingSum, ["ratingCount"] = RatingCount, ["wages"] = Wages, ["truckServed"] = TruckServed, ["aStreak"] = AStreak };
        }

        internal static ChallengeRun Read(JObject o)
        {
            if (o == null) return null;
            JToken id = o["id"];
            ChallengeRun r = new ChallengeRun { Id = id != null && id.Type == JTokenType.String ? (string)id : "" };
            r.Week = (int)Num(o, "week");
            if (ChallengeCatalog.Resolve(r.Id, r.Week) == null) return null;
            r.RatingSum = Num(o, "ratingSum");
            r.RatingCount = (int)Num(o, "ratingCount");
            r.Wages = Num(o, "wages");
            r.TruckServed = (int)Num(o, "truckServed");
            r.AStreak = (int)Num(o, "aStreak");
            return r;
        }

        private static double Num(JObject o, string key)
        {
            JToken t = o[key];
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float)) return 0;
            double v = (double)t;
            return double.IsNaN(v) ? 0 : Math.Max(0, Math.Min(1e9, v));
        }
    }

    /// <summary>Which mode this game is, and its rules. <c>State.Mode.Rules</c> are the rules in force today.</summary>
    public sealed class ModeState
    {
        public string Id = Modes.Story;
        public ModeRules Rules = new ModeRules();
        /// <summary>Rules changed today that start tomorrow morning (null = no change).</summary>
        public ModeRules Pending;
        /// <summary>The day number the game began on (1 unless a later season was picked).</summary>
        public int FirstDay = 1;
        /// <summary>The challenge being played (null outside Challenges).</summary>
        public ChallengeRun Run;

        public bool IsStory { get { return Id == Modes.Story; } }
        public bool IsSandbox { get { return Id == Modes.Sandbox; } }
        public bool IsChallenge { get { return Id == Modes.Challenge; } }
        /// <summary>The rules tomorrow starts with.</summary>
        public ModeRules Upcoming { get { return Pending ?? Rules; } }

        /// <summary>The save block; null for Story, so a story save looks as it always did. A loaded game starts with the newest rules.</summary>
        internal JToken Write()
        {
            if (IsStory) return null;
            JObject o = new JObject { ["id"] = Id, ["firstDay"] = FirstDay, ["rules"] = Upcoming.Write() };
            if (Run != null) o["run"] = Run.Write();
            return o;
        }

        internal static ModeState Read(SaveState s, int day)
        {
            ModeState m = new ModeState { Id = Modes.IdOf(s) };
            if (m.IsStory) return m;
            JObject o = s.Mode as JObject;
            if (o == null) return m;
            m.Rules = ModeRules.Read(o["rules"] as JObject);
            JToken first = o["firstDay"];
            if (first != null && first.Type == JTokenType.Integer) m.FirstDay = (int)Math.Max(1, Math.Min(day, (long)first));
            if (m.IsChallenge) m.Run = ChallengeRun.Read(o["run"] as JObject);
            return m;
        }
    }
}
