using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    /// <summary>
    /// The list of every window, its pages and tabs, and its dock button. The content of each tab lives in the
    /// other files of this folder (one partial file per subject: MenuViews, KitchenViews, StockViews...).
    ///
    /// Layout (step 6.8, docs/specs/6.8b-toy-box-build.md): eight windows (Food, Stock, Team, Build, Guests,
    /// Town, Money, Goals). Each old window id ("menu", "bank"...) is now a page inside one of them, so
    /// Open("menu", "prices") still works. Plus Paused (saves, sound, controls) and the end of the day in
    /// four steps, which opens by itself at midnight.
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
        // the windows of the bottom bar that are not also a page's name (stock and goals are both)
        public const string FoodWin = "food";
        public const string TeamWin = "team";
        public const string BuildWin = "build";
        public const string GuestsWin = "guests";
        public const string TownWin = "town";
        public const string MoneyWin = "money";
        public const string PhotoPage = "photo";
        public const string PetPage = "pet";

        private static readonly string[] Dock = { FoodWin, Stock, TeamWin, BuildWin, GuestsWin, TownWin, MoneyWin, Goals };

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

        private static WindowDef Area(string id, string title, string icon, string pic, string color, string help)
        {
            return new WindowDef { Id = id, Title = title, Icon = icon, Pic = pic, Color = color, Help = help, Wide = true };
        }

        public static void Register(WindowManager wm, UiRoot ui)
        {
            _ui = ui;
            Ui.OwnRecipe = id => { OwnDish own = Sim == null ? null : Sim.FindOwnDish(id); return own == null ? null : own.Recipe; };

            WindowDef food = Area(FoodWin, "Food", "fork", "button_food", "food", "Food: your menu and prices, new recipes, and the kitchen.");
            PageDef menu = food.Page(Menu, "Menu");
            menu.Help = "Menu: set your prices. Cheaper brings more guests, pricier earns more per sale.";
            menu.Subtitle = () => "Price label: " + Sim.PriceLabel;
            menu.Tab("prices", "Prices", BuildPrices, SigPrices);
            menu.Tab("knownas", "Known as", BuildKnownAsTab, SigKnownAs);   // step 5.3
            menu.Tab("deals", "Deals", BuildDeals, SigDeals);   // step 2.2
            menu.Tab("delivery", "Delivery", BuildDelivery, SigDelivery);   // step 4.3
            menu.Tab("needs", "Needs", BuildNeeds, SigNeeds);   // step 5B.3
            PageDef mine = food.Page(Menu, "My dishes");
            mine.Help = "My dishes: invent your own dish, test cook it and put it on the menu.";
            mine.Tab("mydishes", "My dishes", BuildOwnDishes, SigOwnDishes);   // step 6.14
            PageDef upg = food.Page(Upgrades, "Recipes");
            upg.Help = "Recipes: new food and drinks for your menu, and a pointer to the City map. Equipment, tables and decor are in the Shop (" + KeyBinds.Label(KeyAction.Shop) + ").";
            upg.Tab("recipes", "Recipes", (c, r) => BuildUpgrades(c, r, true), SigUpgrades);
            PageDef kitchen = food.Page(Kitchen, "Kitchen");
            kitchen.Help = "Kitchen: prep food ahead into the warmer, and turn leftovers into tomorrow's specials.";
            kitchen.Tab("prep", "Prep ahead", BuildPrep, SigPrep);
            kitchen.Tab("specials", "Specials board", BuildSpecials, SigOwnedItems);
            food.Footer = BuildOwnSteps;   // step 12.5: Back and Next on the kitchen bench
            wm.Register(food);

            WindowDef stock = Area(Stock, "Stock", "crate", "button_stock", "stock", "Stock: what you have on hand, and rush deliveries. Overnight orders are placed at midnight.");
            PageDef shelves = stock.Page(Stock, "Stock");
            shelves.Tab("onhand", "On hand", BuildOnHand, SigOwnedItems);
            shelves.Tab("rush", "Rush delivery", BuildRush, SigOwnedItems);
            shelves.Tab("standing", "Standing orders", BuildStanding, SigStanding);   // step 3.6
            shelves.Tab("market", "Market", BuildMarket, SigMarket);   // step 5B.2
            wm.Register(stock);

            WindowDef team = Area(TeamWin, "Team", "users", "button_team", "team", "Team: your people, job ads and applicants, and the hour-by-hour schedule.");
            team.Badge = () => Sim.Staff.Applicants.Count;
            PageDef staff = team.Page(Staff, "Team");
            staff.Subtitle = () => Sim.TeamText + " on the team" + (TwoPlaces(Sim) ? " in " + Sim.HerePlace.TheName : "");
            staff.Tab("team", "Team", BuildTeam, SigTeam);
            staff.Tab("hire", () => "Hire" + (Sim.Staff.Applicants.Count > 0 ? " (" + Sim.Staff.Applicants.Count + ")" : ""), BuildHire, SigHire);
            staff.Tab("hours", "Hours", BuildHours, SigHours);
            staff.Tab("hr", "HR", BuildHr, SigHr);   // step 3.5
            staff.Tab("trips", "Trips", BuildTrips, SigTrips).Available = () => Sim.TripsOn;   // step 11.3
            wm.Register(team);

            WindowDef build = Area(BuildWin, "Build", "armchair", "button_build", "build", "Build: the Shop (" + KeyBinds.Label(KeyAction.Shop) + "), the look of your place, and what you see of it.");
            build.Page(BuildWin, "Shop").Tab("shop", "Shop", BuildShopCard, () => "" + Sim.AtRestaurant);
            RegisterStyle(build);       // step 4.7b
            wm.Register(build);

            WindowDef guests = Area(GuestsWin, "Guests", "heart", "button_guests", "guests", "Guests: your regulars, their stories, the critics and your photos.");
            PageDef regs = guests.Page(Regulars, "Regulars");
            regs.Help = "Regulars: five locals who come by wherever you are, and five more on each street you rent in. Keep them happy and greet them to make friends.";
            regs.Subtitle = () => Sim.State.Regulars.MetCount + " of " + Sim.State.Regulars.All.Count + " met";
            regs.Tab("people", "Regulars", (c, r) => BuildRegulars(c, r, false), SigRegulars);
            RegisterScrapbook(guests);   // step 1.4
            PageDef reviews = guests.Page(Goals, "Reviews");
            reviews.Help = "Reviews: what the critics wrote about each street you work on.";
            reviews.Tab("reviews", "Reviews", BuildReviews, SigReviews);   // step 4.4
            guests.Page(PhotoPage, "Photo").Tab("photo", "Photo", BuildPhotoCard).Available = () => Sim.PhotoModeUnlocked;
            PageDef pet = guests.Page(PetPage, "Pet");   // step 8.8
            pet.Help = "Pet: your caf\u00e9 cat or dog, its mood and its food.";
            pet.Tab(PetPage, "Pet", BuildPetTab, SigPetTab).Available = () => Sim.PetPageOn;
            wm.Register(guests);

            WindowDef town = Area(TownWin, "Town", "building", "button_town", "town", "Town: the map and your places, the food truck, the rivals and the calendar.");
            PageDef city = RegisterCity(town);        // step 3.2
            PageDef venue = town.Page(Upgrades, city.Group);
            venue.Help = city.Help;
            venue.Tab("venue", "Rent a restaurant", BuildVenue, null);
            RegisterTruck(town);       // step 4.1
            PageDef rivals = town.Page(Goals, "Rivals");
            rivals.Help = "Rivals: how you are doing against the other food sellers.";
            rivals.Tab("rival", "Rivals", BuildRivals, SigRival);
            PageDef calendar = town.Page(Goals, "Calendar");
            calendar.Help = "Calendar: seasons and holidays.";
            calendar.Tab("calendar", "Calendar", BuildCalendar, SigCalendar);
            wm.Register(town);

            WindowDef money = Area(MoneyWin, "Money", "coins", "button_money", "money", "Money: the last day's report, trends and loans.");
            PageDef last = money.Page(MoneyWin, "Last day");
            last.Subtitle = () => Sim.LastReport != null ? "Day " + Sim.LastReport.Day : "";
            last.Tab("report", "Last day", BuildLastDay, () => Sim.LastReport != null ? Sim.LastReport.Day + " " + SigReport() : "");
            RegisterTrends(money);   // step 6.13
            PageDef bank = money.Page(BankWin, "Loans");
            bank.Help = "Loans: cash, loans and payments. Below $0 at midnight two nights in a row means bankruptcy.";
            bank.Subtitle = () => "Cash " + Ui.Money(Sim.Cash);
            bank.Tab("loans", "Loans", BuildBank, SigBank);
            wm.Register(money);

            WindowDef goals = Area(Goals, "Goals", "trophy", "button_goals", "goals", "Goals: chapters with rewards, your skills and achievements.");
            PageDef chapters = goals.Page(Goals, "Goals");
            chapters.Subtitle = () => Sim.Challenge != null ? "Day " + System.Math.Min(Sim.Challenge.Days, Sim.DaysPlayed) + " of " + Sim.Challenge.Days : "Chapter " + System.Math.Min(ProgressCatalog.Chapters.Length, Sim.State.ChaptersCompleted + 1) + " of " + ProgressCatalog.Chapters.Length;
            chapters.Tab("chapters", () => Sim.Challenge != null ? "Challenge" : "Chapters", BuildChapters, SigChapters);
            chapters.Tab("skills", () => "My skills" + (Sim.PointsFree > 0 ? " (" + Sim.PointsFree + ")" : ""), BuildSkills, SigSkills);   // step 5B.1
            chapters.Tab("achievements", () => "Achievements " + Sim.Progress.EarnedCount + "/" + ProgressCatalog.Achievements.Length, BuildAchievements, SigAchievements);
            chapters.Tab("cookoff", "Cook-off", BuildCookOffTab, SigCookOffTab).Available = () => Sim.CookOffsOn;   // step 8.7
            wm.Register(goals);

            WindowDef game = new WindowDef { Id = Game, Title = "Paused", Icon = "game", Centered = true, InDock = false, Wide = true, Help = "Save and load, sound volume, and the controls." };
            game.Tab("saves", "Saves", BuildSaves, SigSaves);
            game.Tab("rules", "Rules", BuildRules, SigRules).Available = () => Sim.Mode.IsSandbox;   // step 7.2
            game.Tab("sound", "Sound", BuildSound, null);
            game.Tab("display", "Display", BuildDisplay, null);   // step 10.1
            game.Tab("controls", "Controls", BuildControls, null);
            game.Footer = BuildPausedFooter;   // step 10.1
            wm.Register(game);
            RegisterMenuWindows(wm);

            RegisterModes(wm);
            RegisterChallenges(wm);   // step 7.1 and 7.2

            RegisterEndOfDay(wm);
        }

        private static void RegisterEndOfDay(WindowManager wm)
        {
            WindowDef eod = new WindowDef { Id = EndOfDay, Icon = "news", Closable = false, Centered = true, InDock = false, Steps = true };
            eod.DynamicTitle = DayTitle;
            eod.Path = () =>
            {
                DayReport r = Sim.LastReport;
                return r == null ? "" : r.Season + " \u203A Day " + r.Day + (r.Holiday != null ? " (" + r.Holiday + ")" : "");
            };
            eod.Subtitle = () => "Plan tomorrow (" + Calendar.Describe(Sim.Day + 1).ToLowerInvariant() + "), then open the " + (Sim.AtRestaurant ? "restaurant" + (TwoPlaces(Sim) ? " in " + Sim.HerePlace.TheName : "") : "stand");

            PageDef report = eod.Page(EndOfDay, "Report");
            report.Tab(TabReport, "Report", BuildReport, SigReport);
            report.Tab("bank", "Bank", BuildBank, SigBank);
            report.Tab("skills", "My skills", BuildSkills, SigSkills);   // step 5B.1: starting again is for midnight
            report.Tab("places", "Places", BuildCityMine, SigCity).Available = () => Sim.City.HasLease;   // step 5.1: move and end leases at midnight

            PageDef restock = eod.Page(EndOfDay, "Restock");
            restock.Tab("restock", "Restock", BuildOrder, SigRestock);
            restock.Tab("standing", "Standing orders", BuildStanding, SigStanding);   // step 3.6
            restock.Tab("market", "Market", BuildMarket, SigMarket);   // step 5B.2
            restock.Tab("kitchen", "Kitchen", BuildPrep, SigPrep);
            restock.Tab("menu", "Menu", BuildPrices, SigPrices);   // step 11.2: the signature dish is picked at midnight

            PageDef shifts = eod.Page(EndOfDay, "Shifts");
            shifts.Tab("hours", "Hours", BuildHours, SigHours);
            shifts.Tab("staff", "Team and hire", BuildTeamAndHire, SigTeamAndHire);
            shifts.Tab("trips", "Trips", BuildTrips, SigTrips).Available = () => Sim.TripsOn;   // step 11.3: midnight is when you book

            PageDef news = eod.Page(EndOfDay, "News");
            news.Tab("news", "News", BuildNews, null);
            news.Tab("rival", "Rival", BuildRivalToday, SigRival);
            news.Tab("regulars", "Regulars", (c, r) => BuildRegulars(c, r, true), SigRegulars);

            eod.Footer = BuildEndOfDayFooter;
            wm.Register(eod);
        }

        // ------------------------------------------------------------------ cards for the new tabs

        private static void BuildShopCard(UiCtx c, VisualElement root)
        {
            VisualElement card = Ui.Card();
            VisualElement top = Ui.Row();
            VisualElement hero = Ui.Hero(Ui.Pic("armchair"));
            hero.AddToClassList("city-venue-pic");
            top.Add(hero);
            VisualElement col = Ui.Col("grow");
            col.Add(Ui.BoldText("The Shop", "t-big"));
            col.Add(Ui.Lead("Buy and arrange equipment, tables, seats and decor. The game waits while you are in the Shop."));
            VisualElement boxes = Ui.Big3(c, ("Seats", () => c.Sim.Seats.Count.ToString()), ("Cozy", () => Simulation.PointsText(c.Sim.CozyPoints)), ("Cash", () => Ui.Money(c.Sim.Cash)));
            Tooltip.Add(boxes, () => c.Sim.CozyText());
            col.Add(boxes);
            Button open = Ui.Btn("Open the Shop (" + KeyBinds.Label(KeyAction.Shop) + ")", () => { if (ShopMode.Instance != null) ShopMode.Instance.Enter(); }, "primary", "plus");
            open.style.alignSelf = Align.FlexStart;
            col.Add(Ui.Why(c, open, () => c.Sim.ShopBlockReason()));
            top.Add(col);
            card.Add(top);
            root.Add(card);

            VisualElement view = Ui.Card();
            view.Add(Ui.BoldText("What you see", "t-big"));
            view.Add(Ui.Switch(c, "Roof (" + KeyBinds.Label(KeyAction.Roof) + ")", () => ViewToggles.RoofOn, ViewToggles.ToggleRoof));
            view.Add(Ui.Switch(c, "Walls (" + KeyBinds.Label(KeyAction.Walls) + ")", () => ViewToggles.WallsOn, ViewToggles.ToggleWalls));
            if (c.Sim.AtRestaurant) view.Add(Ui.Switch(c, "Kitchen heat map (" + KeyBinds.Label(KeyAction.HeatMap) + ")", () => HeatMapView.On, HeatMapView.Toggle));
            root.Add(view);
        }

        private static void BuildPhotoCard(UiCtx c, VisualElement root)
        {
            VisualElement card = Ui.Card();
            card.Add(Ui.BoldText("Photo mode", "t-big"));
            card.Add(Ui.Lead("The game pauses, the screen clears and you move the camera freely. Your pictures go in the Scrapbook."));
            Button take = Ui.Btn("Take photos (" + KeyBinds.Label(KeyAction.Photo) + ")", () => { if (PhotoMode.Instance != null) PhotoMode.Instance.Enter(); }, "primary", "camera");
            take.style.alignSelf = Align.FlexStart;
            card.Add(Ui.Why(c, take, () => c.Sim.Phase != DayPhase.Open ? "Photo mode works while the day is open." : c.Sim.Asking ? "Answer the question first." : null));
            root.Add(card);
        }

        private static void BuildLastDay(UiCtx c, VisualElement root)
        {
            if (c.Sim.LastReport != null) { BuildReport(c, root); return; }
            VisualElement card = Ui.Card();
            card.Add(Ui.Lead("No day has finished yet. Play today to the end and its report shows up here."));
            Button back = Ui.Btn("Back to the day", () => c.Root.Windows.Close(), "primary");
            back.style.alignSelf = Align.FlexStart;
            card.Add(back);
            root.Add(card);
        }

        // ------------------------------------------------------------------ the day's result

        private static DayReport _profitFor;
        private static double _profit;

        private static string DayTitle()
        {
            DayReport r = Sim.LastReport;
            if (r == null) return "End of day";
            DayProfit();
            if (_profit < 0) return "A hard day. You lost " + Ui.Money(-_profit);
            return (_profit < 50 ? "A quiet day" : "A good day") + ". You made " + Ui.Money(_profit);
        }

        /// <summary>Taken once at midnight, so shopping afterwards does not change the day's result.</summary>
        private static double DayProfit()
        {
            DayReport r = Sim.LastReport;
            if (r != _profitFor) { _profitFor = r; _profit = System.Math.Round(Sim.TotalProfitToday, 2); }
            return _profit;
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
