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
            if (Catalog.Place(StartPlace) == null) StartPlace = Balance.City.CornerId;
            StartSeason = Math.Max(0, Math.Min(SeasonIds.Length - 1, StartSeason));
            if (Array.IndexOf(WeatherChoices, WeatherLock) < 0) WeatherLock = WeatherOff;
            double best = 1.0, gap = double.MaxValue;
            for (int i = 0; i < Balance.Modes.GuestChoices.Length && !double.IsNaN(Guests); i++)
            {
                double d = Math.Abs(Balance.Modes.GuestChoices[i] - Guests);
                if (d < gap) { gap = d; best = Balance.Modes.GuestChoices[i]; }
            }
            Guests = best;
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
            r.Fix();
            return r;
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

    /// <summary>Which mode this game is, and its rules. <c>State.Mode.Rules</c> are the rules in force today.</summary>
    public sealed class ModeState
    {
        public string Id = Modes.Story;
        public ModeRules Rules = new ModeRules();
        /// <summary>Rules changed today that start tomorrow morning (null = no change).</summary>
        public ModeRules Pending;
        /// <summary>The day number the game began on (1 unless a later season was picked).</summary>
        public int FirstDay = 1;

        public bool IsStory { get { return Id == Modes.Story; } }
        public bool IsSandbox { get { return Id == Modes.Sandbox; } }
        /// <summary>The rules tomorrow starts with.</summary>
        public ModeRules Upcoming { get { return Pending ?? Rules; } }

        /// <summary>The save block; null for Story, so a story save looks as it always did. A loaded game starts with the newest rules.</summary>
        internal JToken Write()
        {
            if (IsStory) return null;
            return new JObject { ["id"] = Id, ["firstDay"] = FirstDay, ["rules"] = Upcoming.Write() };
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
            return m;
        }
    }
}
