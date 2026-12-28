using System;
using System.Collections.Generic;
using Cafe.Core;
using Cafe.Unity.UI;
using UnityEngine;

namespace Cafe.Unity
{
    public enum Severity { Red, Amber, Green }

    /// <summary>One thing waiting for the player.</summary>
    public sealed class Need
    {
        public Severity Level;
        public string Icon, Title, Sub, Button;
        /// <summary>The bottom button that gets a badge.</summary>
        public string Window;
        public Action<UiRoot> Go;
        /// <summary>Optional: the line can be closed for good.</summary>
        public Action<UiRoot> Dismiss;
    }

    /// <summary>The "Needs you" list (step 6.8b §5): read from the game, one line per kind, worst first.</summary>
    public static class NeedsYou
    {
        private const int LowPortions = 5;

        private static List<Need> _cache = new List<Need>();
        private static Simulation _for;
        private static float _next;

        /// <summary>The list, worked out again about once a second (or after <see cref="Invalidate"/>).</summary>
        public static List<Need> Current(Simulation sim)
        {
            if (sim != _for || Time.unscaledTime >= _next)
            {
                _for = sim;
                _next = Time.unscaledTime + 1f;
                _cache = Collect(sim);
            }
            return _cache;
        }

        public static void Invalidate() { _next = 0f; }

        public static List<Need> Collect(Simulation sim)
        {
            List<Need> l = new List<Need>();
            if (sim == null || sim.Phase != DayPhase.Open) return l;
            Money(sim, l);
            Stock(sim, l);
            Shifts(sim, l);
            People(sim, l);
            Rest(sim, l);
            // stable: the order above breaks ties
            List<Need> sorted = new List<Need>();
            for (Severity s = Severity.Red; s <= Severity.Green; s++) sorted.AddRange(l.FindAll(n => n.Level == s));
            return sorted;
        }

        private static void Add(List<Need> l, Severity level, string icon, string title, string sub, string button, string window, Action<UiRoot> go)
        {
            l.Add(new Need { Level = level, Icon = icon, Title = title, Sub = sub, Button = button, Window = window, Go = go });
        }

        private static Action<UiRoot> Open(string page, string tab) { return ui => ui.Windows.Open(page, tab); }

        private static string AndMore(string first, int n) { return n > 1 ? first + " and " + (n - 1) + " more" : first; }

        private static void Money(Simulation sim, List<Need> l)
        {
            if (sim.State.Wallet.Unlimited) return;
            bool red = sim.State.Bank.RedNights > 0;
            if (sim.Cash >= 0 && !red) return;
            Add(l, Severity.Red, "coins", sim.Cash < 0 ? "You are below $0" : "You were in the red",
                red ? "Be above $0 at midnight or you go bankrupt" : "Cash " + Ui.Money(sim.Cash), "Loans",
                GameWindows.MoneyWin, Open(GameWindows.BankWin, "loans"));
        }

        private static void Stock(Simulation sim, List<Need> l)
        {
            List<MenuItemDef> gone = new List<MenuItemDef>(), low = new List<MenuItemDef>();
            for (int i = 0; i < Catalog.Items.Length; i++)
            {
                MenuItemDef d = Catalog.Items[i];
                if (!sim.Sellable(d.Id)) continue;
                int n = sim.Avail(d.Id);
                bool coming = false;
                for (int k = 0; k < sim.RushOrders.Count; k++)
                {
                    string r = sim.RushOrders[k].ItemId;
                    if (r == d.Id || (d.Uses != null && Array.IndexOf(d.Uses, r) >= 0)) coming = true;
                }
                if (coming) continue;
                if (n <= 0) gone.Add(d);
                else if (n <= LowPortions) low.Add(d);
            }
            Action<UiRoot> rush = Open(GameWindows.Stock, "rush");
            if (gone.Count > 0)
            {
                int asked = sim.Stats.SoldOut;
                Add(l, Severity.Red, "package", gone.Count == 1 ? gone[0].Name + " is sold out" : AndMore(gone[0].Name, gone.Count) + " are sold out",
                    asked > 0 ? asked + (asked == 1 ? " guest left: sold out" : " guests left: sold out") : "Guests cannot order it", "Restock", GameWindows.Stock, rush);
            }
            if (low.Count > 0 && !sim.Clock.Closed)
                Add(l, Severity.Amber, "package", AndMore(low[0].Name, low.Count) + " running low", "Only " + sim.Avail(low[0].Id) + " left", "Restock", GameWindows.Stock, rush);

            string use = sim.UseTodayText();
            if (use.Length > 0)
                Add(l, Severity.Amber, "timer", "Food on its last day", use.Replace("Use today: ", ""), "Look", GameWindows.Stock, Open(GameWindows.Stock, "onhand"));

            if (!sim.PotSimmering && sim.State.Stock.Qty(Catalog.Broth) < Balance.Broth.AutoBelow && sim.BrothBlockReason() == null)
            {
                bool wanted = false;
                for (int i = 0; i < Catalog.Items.Length; i++)
                    if (Catalog.Items[i].Uses != null && Array.IndexOf(Catalog.Items[i].Uses, Catalog.Broth) >= 0 && sim.Sellable(Catalog.Items[i].Id)) wanted = true;
                if (wanted) Add(l, Severity.Amber, "kitchen", "Start a pot of broth", sim.State.Stock.Qty(Catalog.Broth) + " bowls left", "Stock pot", GameWindows.Stock, Open(GameWindows.Stock, "onhand"));
            }
        }

        private static void Shifts(Simulation sim, List<Need> l)
        {
            if (GameWindows.HoursNotConfirmed(sim))
                Add(l, Severity.Amber, "clock", "New hours not confirmed", "Nothing changes until you confirm", "Look", GameWindows.TeamWin, Open(GameWindows.Staff, "hours"));
            if (sim.StandClosedReason != null) return;
            Action<UiRoot> hours = Open(GameWindows.Staff, "hours");
            GameClock c = sim.Clock;
            if (!c.Closed)
            {
                int open = c.OpenMinute / 60, close = Math.Min(Schedule.Hours, (c.CloseMinute + 59) / 60), now = (int)Math.Floor(c.Hour);
                string[] posts = { Stations.Grill, Stations.Counter, Stations.Fryer };
                string[] words = { "cook", "counter help", "fryer cook" };
                Schedule today = sim.State.Staff.Schedule;
                Schedule live = sim.State.Staff.Today;
                int gapAt = int.MaxValue, gaps = 0;
                string word = "", before = "";
                for (int p = 0; p < posts.Length; p++)
                {
                    if (!sim.State.Staff.IsActive(posts[p], sim.HasFryer)) continue;
                    for (int h = Math.Max(open, now); h < close; h++)
                    {
                        if (live.At(posts[p], h) != "") continue;
                        // the counter and the fryer may be empty all day; only a post that was filled counts
                        string last = "";
                        for (int k = open; k < h; k++) if (live.At(posts[p], k) != "") last = live.At(posts[p], k);
                        if (p > 0 && last == "" && today.At(posts[p], h) == "") break;
                        gaps++;
                        if (h < gapAt) { gapAt = h; word = words[p]; Employee e = sim.State.Staff.Find(last); before = e != null ? e.Name : ""; }
                        break;
                    }
                }
                if (gaps > 0)
                {
                    bool isNow = gapAt <= now;
                    Add(l, isNow ? Severity.Red : Severity.Amber, "clock", "No " + word + (isNow ? " right now" : " after " + GameClock.Format(gapAt * 60)),
                        gaps > 1 ? "Other posts have gaps too" : before.Length > 0 ? before + " goes home" : "Nobody is scheduled", "Plan shift", GameWindows.TeamWin, hours);
                }
            }
            if (c.WantedCloseMinute > c.CloseMinute && !c.Closed)
                Add(l, Severity.Amber, "clock", "Closing early, at " + GameClock.Format(c.CloseMinute), "Nobody is scheduled later", "Plan shift", GameWindows.TeamWin, hours);
        }

        private static void People(Simulation sim, List<Need> l)
        {
            List<Employee> team = sim.State.Staff.People;
            List<Employee> idle = team.FindAll(e => !e.IsRelative && !e.IsTemp && !e.AtStand && !e.OnTruck && e.SiteId.Length == 0 && sim.State.Staff.Schedule.HoursOf(e.Id) == 0);
            if (idle.Count > 0)
            {
                string who = idle[0].Id;
                Add(l, Severity.Amber, "clock", AndMore(idle[0].Name, idle.Count) + (idle.Count > 1 ? " have" : " has") + " no hours yet", "They only work once you plan a shift",
                    "Plan shift", GameWindows.TeamWin, ui => { GameWindows.PickBrush(who); ui.Windows.Open(GameWindows.Staff, "hours"); });
            }

            List<Employee> raise = team.FindAll(e => e.RaiseAsk > 0);
            if (raise.Count > 0) Person(l, raise, AndMore(raise[0].Name, raise.Count) + (raise.Count > 1 ? " ask" : " asks") + " for a raise", Ui.Money(raise[0].RaiseAsk) + " an hour", "Answer");
            List<Employee> tired = team.FindAll(e => !e.IsRelative && !e.IsTemp && (e.RestToday == 3 || e.Stress >= Balance.Growth.StressStressedFrom));
            if (tired.Count > 0) Person(l, tired, AndMore(tired[0].Name, tired.Count) + (tired.Count > 1 ? " are" : " is") + (tired[0].RestToday == 3 ? " burned out" : " stressed"), tired[0].RestToday == 3 ? "Resting today" : "A day off would help", "Look");

            string temp = sim.TempSuggestion();
            if (temp.Length > 0) Add(l, Severity.Amber, "users", "Nobody can cover", temp.Replace(" Book a temp?", ""), "Book temp", GameWindows.TeamWin, Open(GameWindows.Staff, "hire"));

            List<Employee> a = sim.State.Staff.Applicants;
            if (a.Count > 0)
                Add(l, Severity.Green, "userplus", AndMore(a[0].Name, a.Count) + (a.Count > 1 ? " want" : " wants") + " a job", a[0].Role + ", " + Ui.Money(a[0].Wage) + " an hour",
                    "Meet", GameWindows.TeamWin, Open(GameWindows.Staff, "hire"));
        }

        private static void Person(List<Need> l, List<Employee> who, string title, string sub, string button)
        {
            string id = who[0].Id;
            Add(l, Severity.Amber, "staff", title, sub, button, GameWindows.TeamWin, ui => { GameWindows.PickStaff(id); ui.Windows.Open(GameWindows.Staff, "team"); });
        }

        private static void Rest(Simulation sim, List<Need> l)
        {
            if (sim.PostcardNow != null && !sim.PostcardAsking)   // step 11.3
                Add(l, Severity.Green, "news", "A postcard is waiting", "Answer before closing", "Read", GameWindows.TeamWin, ui => { sim.PostcardRead(); UiRoot.MarkDirty(); });
            if (sim.BrandInviteOpen)   // step 6.10
            {
                Add(l, Severity.Green, "style", "Give your place a name", "Free: name, logo and colours", "Make a brand", GameWindows.BuildWin, GameWindows.OpenBrand);
                l[l.Count - 1].Dismiss = ui => ui.Runner.CloseBrandInvite();
            }

            List<string> sites = sim.SiteToDoLines();
            if (sites.Count > 0)
                Add(l, Severity.Amber, "building", AndMore(sites[0], sites.Count), "Your other places", "Open", GameWindows.TownWin, Open(GameWindows.City, "mine"));

            if (sim.TruckUnlocked && sim.Truck.Owned)
            {
                TruckBooking b = sim.Truck.BookingOn(sim.Day + 1);
                string why = b == null ? null : sim.TruckCrewReason();
                if (why != null) Add(l, Severity.Amber, "truck", "The truck needs a crew", "Tomorrow: " + why, "Set up", GameWindows.TownWin, Open(GameWindows.TruckWin, "setup"));
            }

            if (sim.Cleanliness < Balance.Clean.MessyChipBelow)
                Add(l, Severity.Amber, "alert", "Tables are messy", "Keep someone free to wipe", "Shifts", GameWindows.TeamWin, Open(GameWindows.Staff, "hours"));

            if (sim.SpecialNeedsPick)
                Add(l, Severity.Green, "menu", "Pick the chef's special", "Or the first one is used", "Pick", GameWindows.FoodWin, Open(GameWindows.Menu, "prices"));

            if (sim.CookOffOpen && !sim.CookOff.Entered && sim.CookOff.Day == sim.Day + 1)   // step 8.7: the last day to enter
                Add(l, Severity.Green, "trophy", "Cook-off tomorrow", "Enter today, or skip it", "Look", GameWindows.Goals, Open(GameWindows.Goals, "cookoff"));

            int points = sim.PointsFree;
            if (points > 0)
                Add(l, Severity.Green, "star", points + (points == 1 ? " skill point" : " skill points") + " to spend", "Make yourself better at something", "Choose", GameWindows.Goals, Open(GameWindows.Goals, "skills"));
        }
    }
}
