using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 7.1 and 7.2: the New game window, the Sandbox setup and Game > Rules (docs/specs/7.1-modes-sandbox.md).
    public static partial class GameWindows
    {
        /// <summary>The rules picked on the setup screen (kept while the game runs).</summary>
        private static ModeRules _setup = new ModeRules();

        private static void RegisterModes(WindowManager wm)
        {
            WindowDef fresh = new WindowDef { Id = NewGame, Title = "New game", Icon = "game", Centered = true, InDock = false, Wide = true };
            fresh.Tab("modes", "New game", BuildNewGame, null);
            fresh.Footer = (c, foot) =>
            {
                foot.Add(Ui.Btn("Back", () => CloseNewGame(c)));
                foot.Add(Ui.Spacer());
            };
            wm.Register(fresh);

            WindowDef setup = new WindowDef { Id = SandboxSetup, Title = "Sandbox setup", Icon = "game", Centered = true, InDock = false, Wide = true };
            setup.Tab("start", "Start", BuildSetupStart, null);
            setup.Tab("rules", "Rules", BuildSetupRules, null);
            setup.Tab("world", "World", BuildSetupWorld, null);
            setup.Footer = (c, foot) =>
            {
                foot.Add(Ui.Btn("Back", () => c.Root.Windows.Open(NewGame)));
                foot.Add(Ui.Spacer());
                Button start = ConfirmBtn(c, "Start", "Replace your sandbox autosave?", "primary",
                    () => c.Runner.StartNewGame(Modes.Sandbox, _setup.Clone()),
                    () => c.Runner.Saves.HasAutosave(Modes.Sandbox), "Start this sandbox game. Your Story saves are not touched.");
                foot.Add(start);
            };
            wm.Register(setup);
        }

        private static void CloseNewGame(UiCtx c) { c.Root.Windows.Close(); }

        private static void BuildNewGame(UiCtx c, VisualElement root)
        {
            VisualElement row = Ui.Row("mode-row");

            VisualElement story = ModeCard(row, "book", "red", "Story", "Start with a small stand and grow it chapter by chapter.");
            story.Add(ConfirmBtn(c, "Start", "Replace your story autosave?", "primary",
                () => c.Runner.StartNewGame(Modes.Story, null),
                () => c.Runner.Saves.HasAutosave(Modes.Story), "A new story from day 1. Your manual saves are kept."));

            VisualElement sandbox = ModeCard(row, "gear", "blue", "Sandbox", "Your rules. Money, streets and seasons are yours to pick.");
            sandbox.Add(Ui.Btn("Set up", () => c.Root.Windows.Open(SandboxSetup, "start")));

            VisualElement challenges = ModeCard(row, "trophy", "purple", "Challenges", "Short games with a goal and medals to win.");
            challenges.Add(Ui.Btn("Choose", () => c.Root.Windows.Open(ChallengesWin)));

            root.Add(row);
        }

        private static VisualElement ModeCard(VisualElement row, string icon, string colour, string title, string text)
        {
            VisualElement card = Ui.Card("mode-card");
            VisualElement pic = Ui.Pic("mode_" + title.ToLowerInvariant(), colour, icon);
            pic.AddToClassList("mode-pic");
            card.Add(pic);
            card.Add(Ui.TitleText(title, "detail-title"));
            card.Add(Ui.Text(text, "t-soft", "t-wrap", "mode-text"));
            row.Add(card);
            return card;
        }

        // ---------- the sandbox setup ----------

        private static void PresetChips(VisualElement root)
        {
            VisualElement row = Ui.Row("wrap", "preset-row");
            row.Add(Ui.Text("Presets", "t-soft", "preset-label"));
            for (int i = 0; i < ModePreset.All.Length; i++)
            {
                ModePreset p = ModePreset.All[i];
                Button b = Ui.Btn(p.Name, () => _setup = p.Make());
                b.AddToClassList("btn-small");
                Tooltip.Add(b, p.Text);
                row.Add(b);
            }
            Button plain = Ui.Btn("Reset", () => _setup = new ModeRules(), "ghost");
            plain.AddToClassList("btn-small");
            Tooltip.Add(plain, "Back to the Story rules.");
            row.Add(plain);
            root.Add(row);
        }

        /// <summary>A card with a title, its choices and an optional one-line explanation.</summary>
        private static VisualElement ChoiceCard(VisualElement root, string title, VisualElement choice, string note = null)
        {
            VisualElement card = Ui.Card("choice-card");
            card.Add(Ui.SectionTitle(title));
            card.Add(choice);
            if (note != null) card.Add(Ui.Note(note));
            root.Add(card);
            return card;
        }

        private static void BuildSetupStart(UiCtx c, VisualElement root)
        {
            PresetChips(root);
            string[] cash = new string[Balance.Modes.CashChoices.Length];
            for (int i = 0; i < cash.Length; i++) cash[i] = Ui.Money(Balance.Modes.CashChoices[i]).Replace(".00", "");
            ChoiceCard(root, "Starting money", Ui.Segmented(c, cash, i => _setup.StartCash == Balance.Modes.CashChoices[i], i => _setup.StartCash = Balance.Modes.CashChoices[i], true));

            string[] chapters = new string[ProgressCatalog.Chapters.Length + 1];
            for (int i = 0; i < chapters.Length; i++) chapters[i] = i.ToString();
            ChoiceCard(root, "Start at chapter", Ui.Segmented(c, chapters, i => _setup.StartChapter == i, i => _setup.StartChapter = i, true),
                "Chapters before it count as done, without their rewards. From Chapter " + Balance.Modes.KitchenFromChapter + " you start with the fryer, burgers and lemonade.");

            PlaceDef[] places = System.Array.FindAll(Catalog.Neighbourhoods, p => p.City == Balance.World.Home);   // step 9.2: a game always starts at home
            string[] names = new string[places.Length];
            for (int i = 0; i < names.Length; i++) names[i] = places[i].Name;
            ChoiceCard(root, "Start on", Ui.Segmented(c, names, i => _setup.StartPlace == places[i].Id, i => _setup.StartPlace = places[i].Id, true),
                "Off the corner you start in a rented restaurant, first week paid, with your stand closed.");

            ChoiceCard(root, "Season", Ui.Segmented(c, new[] { "Spring", "Summer", "Autumn", "Winter" }, i => _setup.StartSeason == i, i => _setup.StartSeason = i, true));

            VisualElement unlocks = Ui.Col();
            RuleRow(c, unlocks, "Everything unlocked", "Every chapter lock is open and suppliers treat you as a Partner.", () => _setup.AllUnlocked, v => _setup.AllUnlocked = v);
            ChoiceCard(root, "Unlocks", unlocks);
        }

        private static void BuildSetupRules(UiCtx c, VisualElement root)
        {
            PresetChips(root);
            VisualElement grid = Ui.Row("wrap", "rule-grid");
            RuleSwitches(c, grid, () => _setup, f => f(_setup));
            ChoiceCard(root, "Rules", grid);
        }

        private static void BuildSetupWorld(UiCtx c, VisualElement root)
        {
            PresetChips(root);
            WorldChoices(c, root, () => _setup, f => f(_setup));
        }

        // ---------- shared with Game > Rules ----------

        private static void RuleRow(UiCtx c, VisualElement root, string label, string tip, Func<bool> get, Action<bool> set)
        {
            VisualElement s = Ui.Switch(c, label, get, () => set(!get()));
            Tooltip.Add(s, tip);
            root.Add(s);
        }

        private static void RuleSwitches(UiCtx c, VisualElement root, Func<ModeRules> get, Action<Action<ModeRules>> change)
        {
            RuleRow(c, root, "Unlimited money", "Buying always works and your cash stays put.", () => get().UnlimitedMoney, v => change(r => r.UnlimitedMoney = v));
            RuleRow(c, root, "Free building", "Furniture, machines, decor and looks cost nothing and sell for nothing.", () => get().FreeBuilding, v => change(r => r.FreeBuilding = v));
            RuleRow(c, root, "Rivals", "Other food sellers open near you.", () => get().Rival, v => change(r => r.Rival = v));
            RuleRow(c, root, "Health inspector", "Inspections and grades.", () => get().Inspector, v => change(r => r.Inspector = v));
            RuleRow(c, root, "Food spoils", "Off: stock keeps for ever.", () => get().Spoilage, v => change(r => r.Spoilage = v));
            RuleRow(c, root, "Bankruptcy", "Off: you can stay below $0 and the game goes on.", () => get().Bankruptcy, v => change(r => r.Bankruptcy = v));
            RuleRow(c, root, "Staff trouble", "Morale, stress, raises and sick days.", () => get().StaffMood, v => change(r => r.StaffMood = v));
            RuleRow(c, root, "Guest needs and market", "What guests wish for, and changing supplier prices.", () => get().NeedsAndMarket, v => change(r => r.NeedsAndMarket = v));
            RuleRow(c, root, "Dish mastery", "Foods cook faster and taste better the more you sell them.", () => get().Mastery, v => change(r => r.Mastery = v));
            RuleRow(c, root, "Stories", "Regulars tell you their news and ask what you think.", () => get().Stories, v => change(r => r.Stories = v));
            RuleRow(c, root, "All cities open", "Every city on the world map is yours from the start. Off: open them one by one.", () => get().AllCities, v => change(r => r.AllCities = v));   // step 9.2
            RuleRow(c, root, "Fast stories", "No waiting: one story card after another, each morning, whatever the hearts.", () => get().FastStories, v => change(r => r.FastStories = v));
        }

        private static void WorldChoices(UiCtx c, VisualElement root, Func<ModeRules> get, Action<Action<ModeRules>> change)
        {
            double[] g = Balance.Modes.GuestChoices;
            string[] labels = new string[g.Length];
            for (int i = 0; i < g.Length; i++) labels[i] = "x" + g[i].ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            ChoiceCard(root, "Guests", Ui.Segmented(c, labels, i => get().Guests == g[i], i => change(r => r.Guests = g[i]), true), "How many people walk past.");

            ChoiceCard(root, "Weather", Ui.Segmented(c, new[] { "As it comes", "Always sunny", "Always rain", "Always snow" },
                i => get().WeatherLock == ModeRules.WeatherChoices[i], i => change(r => r.WeatherLock = ModeRules.WeatherChoices[i]), true), "Holidays still happen.");
        }

        // ---------- Game > Rules (sandbox only) ----------

        private static string SigRules() { return _ui.Runner.Generation + "|" + Sim.Phase; }

        private static void BuildRules(UiCtx c, VisualElement root)
        {
            Func<ModeRules> get = () => c.Sim.Mode.Upcoming;
            Action<Action<ModeRules>> change = f =>
            {
                ModeRules r = c.Sim.Mode.Upcoming.Clone();
                f(r);
                c.Runner.SetRules(r);
            };
            BackToGame(c, root);
            root.Add(Ui.Note("Guests and unlimited money change at once. Everything else counts from tomorrow morning."));

            VisualElement grid = Ui.Row("wrap", "rule-grid");
            RuleSwitches(c, grid, get, change);
            RuleRow(c, grid, "Everything unlocked", "Every chapter lock is open and suppliers treat you as a Partner.", () => get().AllUnlocked, v => change(r => r.AllUnlocked = v));
            ChoiceCard(root, "Rules", grid);
            WorldChoices(c, root, get, change);

            root.Add(Ui.SectionTitle("Only at the start"));
            ModeRules now = c.Sim.Mode.Rules;
            VisualElement card = Ui.Card("card-sunken");
            Ui.KeyValue(card, "Starting money", Ui.Money(now.StartCash), "Only at the start");
            Ui.KeyValue(card, "Start at chapter", now.StartChapter.ToString(), "Only at the start");
            Ui.KeyValue(card, "Start on", Catalog.Place(now.StartPlace).Name, "Only at the start");
            Ui.KeyValue(card, "Season", new[] { "Spring", "Summer", "Autumn", "Winter" }[now.StartSeason], "Only at the start");
            card.SetEnabled(false);
            root.Add(card);
        }
    }
}
