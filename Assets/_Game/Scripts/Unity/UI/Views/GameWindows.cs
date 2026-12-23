using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The list of every window, its tabs and its dock button. The content of each tab lives in the other
    /// files of this folder (one partial file per subject: MenuViews, KitchenViews, StockViews...).
    ///
    /// Layout (step 0.4b, docs/UI-STYLE.md):
    ///   Menu (Prices) · Kitchen (Prep ahead, Specials) · Stock (On hand, Rush delivery, Market) ·
    ///   Staff (Team, Hire, Hours) · Trends (Overview, Dishes, Hours) · Recipes (id "upgrades": Recipes, Rent a restaurant) · Style (Uniforms, Awning, Food truck, Dining room, Extras) · City (Map, Listings, Your places; key C) ·
    ///   Truck (Events, Setup, Trips; key T) · Bank (Loans) ·
    ///   Regulars (Regulars) · Goals (Chapters, Achievements, Rivals, Reviews, Calendar) · Scrapbook (Regulars, Moments, Photos) · Game (Saves, Sound, Controls)
    ///   End of day (Report, News, Restock, Market, Kitchen, Staff, Hours, Bank, Regulars, Rival): opens by itself at midnight.
    /// </summary>
    public static partial class GameWindows
    {
        public const string Menu = "menu";
        public const string Kitchen = "kitchen";
        public const string Stock = "stock";
        public const string Staff = "staff";
        public const string Upgrades = "upgrades";
        public const string StyleWin = "style";
        public const string BankWin = "bank";
        public const string Regulars = "regulars";
        public const string Goals = "goals";
        public const string Game = "game";
        public const string NewGame = "newgame";        // step 7.1
        public const string SandboxSetup = "sandbox";   // step 7.2
        public const string ChallengesWin = "challenges";   // step 7.3
        public const string EndOfDay = "eod";
        public const string TabReport = "report";

        private static readonly string[] Dock = { Menu, Kitchen, Stock, Staff, Upgrades, StyleWin, BankWin, Trends, Regulars, Goals, Scrapbook, City, TruckWin, Game };

        private static UiRoot _ui;
        private static Simulation Sim { get { return _ui != null ? _ui.Sim : null; } }

        public static IEnumerable<WindowDef> DockOrder(WindowManager wm)
        {
            for (int i = 0; i < Dock.Length; i++)
            {
                WindowDef d = wm.Def(Dock[i]);
                if (d != null && d.InDock) yield return d;
            }
        }

        public static void Register(WindowManager wm, UiRoot ui)
        {
            _ui = ui;

            WindowDef menu = new WindowDef { Id = Menu, Title = "Menu", Icon = "menu", Help = "Menu: set your prices. Cheaper brings more guests, pricier earns more per sale." };
            menu.Subtitle = () => "Price label: " + Sim.PriceLabel;
            menu.Tab("prices", "Prices", BuildPrices, SigPrices);
            menu.Tab("mydishes", "My dishes", BuildOwnDishes, SigOwnDishes);   // step 6.14
            menu.Tab("knownas", "Known as", BuildKnownAsTab, SigKnownAs);   // step 5.3
            menu.Tab("deals", "Deals", BuildDeals, SigDeals);   // step 2.2
            menu.Tab("delivery", "Delivery", BuildDelivery, SigDelivery);   // step 4.3
            menu.Tab("needs", "Needs", BuildNeeds, SigNeeds);   // step 5B.3
            menu.Wide = true;   // play test 1: its columns no longer fit 600 px
            wm.Register(menu);

            WindowDef kitchen = new WindowDef { Id = Kitchen, Title = "Kitchen", Icon = "kitchen", Help = "Kitchen: prep food ahead into the warmer, and turn leftovers into tomorrow's specials." };
            kitchen.Tab("prep", "Prep ahead", BuildPrep, SigPrep);
            kitchen.Tab("specials", "Specials board", BuildSpecials, SigOwnedItems);
            wm.Register(kitchen);

            WindowDef stock = new WindowDef { Id = Stock, Title = "Stock", Icon = "stock", Help = "Stock: what you have on hand, and rush deliveries. Overnight orders are placed at midnight." };
            stock.Tab("onhand", "On hand", BuildOnHand, SigOwnedItems);
            stock.Tab("rush", "Rush delivery", BuildRush, SigOwnedItems);
            stock.Tab("standing", "Standing orders", BuildStanding, SigStanding);   // step 3.6
            stock.Tab("market", "Market", BuildMarket, SigMarket);   // step 5B.2
            stock.Wide = true;   // step 3.6: the standing orders table needs the room
            wm.Register(stock);

            WindowDef staff = new WindowDef { Id = Staff, Title = "Staff", Icon = "staff", Help = "Staff: your team, job ads and applicants, and the hour-by-hour schedule.", Wide = true };
            staff.Subtitle = () => Sim.TeamText + " on the team" + (TwoPlaces(Sim) ? " in " + Sim.HerePlace.TheName : "");
            staff.Badge = () => Sim.Staff.Applicants.Count;
            staff.Tab("team", "Team", BuildTeam, SigTeam);
            staff.Tab("hire", () => "Hire" + (Sim.Staff.Applicants.Count > 0 ? " (" + Sim.Staff.Applicants.Count + ")" : ""), BuildHire, SigHire);
            staff.Tab("hours", "Hours", BuildHours, SigHours);
            staff.Tab("hr", "HR", BuildHr, SigHr);   // step 3.5
            wm.Register(staff);

            WindowDef upg = new WindowDef { Id = Upgrades, Title = "Recipes", Icon = "shop", Help = "Recipes: new food and drinks for your menu, and a pointer to the City map. Equipment, tables and decor are in the Shop (B)." };
            upg.Tab("recipes", "Recipes", (c, r) => BuildUpgrades(c, r, true), SigUpgrades);
            upg.Tab("venue", "Rent a restaurant", BuildVenue, null);
            wm.Register(upg);

            RegisterStyle(wm);       // step 4.7b

            WindowDef bank = new WindowDef { Id = BankWin, Title = "Bank", Icon = "bank", Help = "Bank: cash, loans and payments. Below $0 at midnight two nights in a row means bankruptcy." };
            bank.Subtitle = () => "Cash " + Ui.Money(Sim.Cash);
            bank.Tab("loans", "Loans", BuildBank, SigBank);
            wm.Register(bank);
            RegisterTrends(wm);   // step 6.13

            WindowDef regs = new WindowDef { Id = Regulars, Title = "Regulars", Icon = "people", Wide = true, Help = "Regulars: five locals who come by wherever you are, and five more on each street you rent in. Keep them happy and greet them to make friends." };
            regs.Subtitle = () => Sim.State.Regulars.MetCount + " of " + Sim.State.Regulars.All.Count + " met";
            regs.Tab("people", "Regulars", (c, r) => BuildRegulars(c, r, false), SigRegulars);
            wm.Register(regs);

            WindowDef goals = new WindowDef { Id = Goals, Title = "Goals", Icon = "goals", Wide = true, Help = "Goals: chapters with rewards, achievements, how you are doing against the rivals, the critics' reviews, and the calendar of seasons and holidays." };
            goals.Subtitle = () => Sim.Challenge != null ? "Day " + System.Math.Min(Sim.Challenge.Days, Sim.DaysPlayed) + " of " + Sim.Challenge.Days : "Chapter " + System.Math.Min(ProgressCatalog.Chapters.Length, Sim.State.ChaptersCompleted + 1) + " of " + ProgressCatalog.Chapters.Length;
            goals.Tab("chapters", () => Sim.Challenge != null ? "Challenge" : "Chapters", BuildChapters, SigChapters);
            goals.Tab("skills", () => "My skills" + (Sim.PointsFree > 0 ? " (" + Sim.PointsFree + ")" : ""), BuildSkills, SigSkills);   // step 5B.1
            goals.Tab("achievements", () => "Achievements " + Sim.Progress.EarnedCount + "/" + ProgressCatalog.Achievements.Length, BuildAchievements, SigAchievements);
            goals.Tab("rival", "Rivals", BuildRivals, SigRival);
            goals.Tab("reviews", "Reviews", BuildReviews, SigReviews);   // step 4.4
            goals.Tab("calendar", "Calendar", BuildCalendar, SigCalendar);
            wm.Register(goals);

            RegisterScrapbook(wm);   // step 1.4
            RegisterCity(wm);        // step 3.2
            RegisterTruck(wm);       // step 4.1

            WindowDef game = new WindowDef { Id = Game, Title = "Game", Icon = "game", Help = "Game: save and load, sound volume, and the controls." };
            game.Wide = true;   // step 7.1: the Load table needs the room
            game.Tab("saves", "Saves", BuildSaves, SigSaves);
            game.Tab("rules", "Rules", BuildRules, SigRules).Available = () => Sim.Mode.IsSandbox;   // step 7.2
            game.Tab("sound", "Sound", BuildSound, null);
            game.Tab("controls", "Controls", BuildControls, null);
            wm.Register(game);

            RegisterModes(wm);
            RegisterChallenges(wm);   // step 7.1 and 7.2

            WindowDef eod = new WindowDef { Id = EndOfDay, Icon = "news", Closable = false, Centered = true, InDock = false };
            eod.DynamicTitle = () => Sim.LastReport != null ? "Day " + Sim.LastReport.Day + " is over" + (Sim.LastReport.Holiday != null ? " (" + Sim.LastReport.Holiday + ")" : "") : "End of day";
            eod.Subtitle = () => "Plan tomorrow (" + Calendar.Describe(Sim.Day + 1).ToLowerInvariant() + "), then open the " + (Sim.AtRestaurant ? "restaurant" + (TwoPlaces(Sim) ? " in " + Sim.HerePlace.TheName : "") : "stand");
            eod.Tab(TabReport, "Report", BuildReport, SigReport);
            eod.Tab("news", "News", BuildNews, null);
            eod.Tab("places", "Places", BuildCityMine, SigCity).Available = () => Sim.City.HasLease;   // step 5.1: move and end leases at midnight
            eod.Tab("restock", "Restock", BuildOrder, SigRestock);
            eod.Tab("market", "Market", BuildMarket, SigMarket);   // step 5B.2
            eod.Tab("standing", "Standing orders", BuildStanding, SigStanding);   // step 3.6
            eod.Tab("kitchen", "Kitchen", BuildPrep, SigPrep);
            eod.Tab("staff", "Staff", BuildTeamAndHire, SigTeamAndHire);
            eod.Tab("hours", "Hours", BuildHours, SigHours);
            eod.Tab("bank", "Bank", BuildBank, SigBank);
            eod.Tab("regulars", "Regulars", (c, r) => BuildRegulars(c, r, true), SigRegulars);
            eod.Tab("rival", "Rival", BuildRivalToday, SigRival);
            eod.Footer = BuildEndOfDayFooter;
            wm.Register(eod);
        }

        // ------------------------------------------------------------------ tutorial "Show me"

        /// <summary>Where a tutorial step's panel name ("Menu", "Hours"...) lives in the new UI: window id and tab id.</summary>
        public static string[] ForTutorial(string panel)
        {
            switch (panel)
            {
                case "Menu": return new[] { Menu, "prices" };
                case "Restock": return new[] { Stock, "onhand" };   // the order itself is the Restock tab at midnight
                case "Staff": return new[] { Staff, "hire" };
                case "Hours": return new[] { Staff, "hours" };
                case "Kitchen": return new[] { Kitchen, "prep" };
                case "Upgrades": return new[] { Upgrades, "recipes" };   // the tutorial step is about a recipe (lemonade)
                case "Regulars": return new[] { Regulars, "people" };
                default: return null;
            }
        }

        public static bool CanOpenForTutorial(Simulation sim, string panel)
        {
            string[] t = ForTutorial(panel);
            if (t == null) return false;
            // the overnight order only exists at midnight; the normal windows only during the day
            return t[0] == EndOfDay ? sim.Phase == DayPhase.Midnight : sim.Phase == DayPhase.Open;
        }

        public static void OpenForTutorial(WindowManager wm, string panel)
        {
            string[] t = ForTutorial(panel);
            if (t != null) wm.Open(t[0], t[1]);
        }

        // ------------------------------------------------------------------ shared signatures

        /// <summary>Step 3.6: the Restock tab also changes shape with the walk-in, the lease and the standing lines.</summary>
        private static string SigRestock()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(SigOwnedItems());
            sb.Append(Sim.AtRestaurant).Append(Sim.HasWalkIn).Append(Sim.OwnsBuilding);
            for (int i = 0; i < Sim.State.Standing.Lines.Count; i++) sb.Append(Sim.State.Standing.Lines[i].Product).Append(',');
            return sb.ToString();
        }

        /// <summary>Step 5.3: the prices table, and new choices for the chef's special.</summary>
        private static string SigPrices() { return SigOwnedItems() + Sim.SpecialUnlocked + string.Join(",", Sim.SpecialOffers); }

        private static string SigKnownAs() { return "" + Sim.AtRestaurant + (Sim.State.UnlockChapters >= Balance.Chef.UnlockChapters); }

        /// <summary>Changes when an item is bought (new rows in item lists).</summary>
        private static string SigOwnedItems()
        {
            Simulation sim = Sim;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < Catalog.Items.Length; i++) if (sim.OwnsItem(Catalog.Items[i].Id)) sb.Append(Catalog.Items[i].Id).Append(',');
            sb.Append(sim.Phase).Append(sim.AtRestaurant);
            return sb.ToString();
        }
    }
}
