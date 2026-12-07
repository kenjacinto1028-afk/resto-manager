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
        [JsonProperty("staff")] public List<EmployeeSave> Staff = new List<EmployeeSave>();
        [JsonProperty("applicants")] public List<EmployeeSave> Applicants = new List<EmployeeSave>();
        [JsonProperty("pendingAd")] public string PendingAd = "";
        [JsonProperty("nextStaffNumber")] public int NextStaffNumber = 1;
        /// <summary>Station id to 24 person ids ("" = nobody). Null in saves from before the schedule existed.</summary>
        [JsonProperty("schedule")] public SortedDictionary<string, List<string>> Schedule;

        /// <summary>Blocks this version does not know about (kept so nothing is lost).</summary>
        [JsonExtensionData] public Dictionary<string, JToken> Extra = new Dictionary<string, JToken>();
    }
}
