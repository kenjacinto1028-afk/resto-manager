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
            VisualElement row = Ui.Row();
            row.style.alignItems = Align.Stretch;

            VisualElement story = ModeCard(row, "Story", "Start with a small stand and grow.");
            story.Add(ConfirmBtn(c, "Start", "Replace your story autosave?", "primary",
                () => c.Runner.StartNewGame(Modes.Story, null),
                () => c.Runner.Saves.HasAutosave(Modes.Story), "A new story from day 1. Your manual saves are kept."));

            VisualElement sandbox = ModeCard(row, "Sandbox", "Your rules. Play how you like.");
            sandbox.Add(Ui.Btn("Set up", () => c.Root.Windows.Open(SandboxSetup, "start"), "primary"));

            VisualElement challenges = ModeCard(row, "Challenges", "Short games with a goal and medals.");
            Button soon = Ui.Btn("Coming soon", null);
            soon.SetEnabled(false);
            challenges.Add(soon);

            root.Add(row);
        }

        private static VisualElement ModeCard(VisualElement row, string title, string text)
        {
            VisualElement card = Ui.Card();
            card.style.flexGrow = 1;
            card.style.flexBasis = 0;
            card.style.marginRight = 8;
            card.style.minHeight = 200;
            card.Add(Ui.BoldText(title, "t-big"));
            Label l = Ui.Text(text, "t-soft", "t-wrap");
            l.style.flexGrow = 1;
            card.Add(l);
            row.Add(card);
            return card;
        }

        // ---------- the sandbox setup ----------

        private static void PresetChips(VisualElement root)
        {
            VisualElement row = Ui.Row();
            row.style.flexWrap = Wrap.Wrap;
            row.Add(Ui.Text("Presets", "t-soft"));
            for (int i = 0; i < ModePreset.All.Length; i++)
            {
                ModePreset p = ModePreset.All[i];
                Button b = Ui.Btn(p.Name, () => _setup = p.Make());
                b.AddToClassList("btn-small");
                b.style.marginLeft = 6;
                Tooltip.Add(b, p.Text);
                row.Add(b);
            }
            Button plain = Ui.Btn("Reset", () => _setup = new ModeRules(), "ghost");
            plain.AddToClassList("btn-small");
            Tooltip.Add(plain, "Back to the Story rules.");
            row.Add(plain);
            root.Add(row);
        }

        private static void BuildSetupStart(UiCtx c, VisualElement root)
        {
            PresetChips(root);
            root.Add(Ui.SectionTitle("Starting money"));
            string[] cash = new string[Balance.Modes.CashChoices.Length];
            for (int i = 0; i < cash.Length; i++) cash[i] = Ui.Money(Balance.Modes.CashChoices[i]);
            root.Add(Ui.Segmented(c, cash, i => _setup.StartCash == Balance.Modes.CashChoices[i], i => _setup.StartCash = Balance.Modes.CashChoices[i], true));

            root.Add(Ui.SectionTitle("Start at chapter"));
            string[] chapters = new string[ProgressCatalog.Chapters.Length + 1];
            for (int i = 0; i < chapters.Length; i++) chapters[i] = i.ToString();
            root.Add(Ui.Segmented(c, chapters, i => _setup.StartChapter == i, i => _setup.StartChapter = i, true));
            root.Add(Ui.Note("Chapters before it count as done, without their rewards. From Chapter " + Balance.Modes.KitchenFromChapter + " you start with the fryer, burgers and lemonade."));

            root.Add(Ui.SectionTitle("Start on"));
            PlaceDef[] places = Catalog.Neighbourhoods;
            string[] names = new string[places.Length];
            for (int i = 0; i < names.Length; i++) names[i] = places[i].Name;
            root.Add(Ui.Segmented(c, names, i => _setup.StartPlace == places[i].Id, i => _setup.StartPlace = places[i].Id, true));
            root.Add(Ui.Note("On a street other than the corner you start in a rented restaurant, first week paid, with your stand closed."));

            root.Add(Ui.SectionTitle("Season"));
            root.Add(Ui.Segmented(c, new[] { "Spring", "Summer", "Autumn", "Winter" }, i => _setup.StartSeason == i, i => _setup.StartSeason = i, true));

            root.Add(Ui.SectionTitle("Unlocks"));
            RuleRow(c, root, "Everything unlocked", "Every chapter lock is open and suppliers treat you as a Partner.", () => _setup.AllUnlocked, v => _setup.AllUnlocked = v);
        }

        private static void BuildSetupRules(UiCtx c, VisualElement root)
        {
            PresetChips(root);
            root.Add(Ui.SectionTitle("Rules"));
            RuleSwitches(c, root, () => _setup, f => f(_setup));
        }

        private static void BuildSetupWorld(UiCtx c, VisualElement root)
        {
            PresetChips(root);
            WorldChoices(c, root, () => _setup, f => f(_setup));
        }

        // ---------- shared with Game > Rules ----------

        private static void RuleRow(UiCtx c, VisualElement root, string label, string tip, Func<bool> get, Action<bool> set)
        {
            root.Add(LabeledRow(label, Ui.Segmented(c, new[] { "On", "Off" }, i => get() == (i == 0), i => set(i == 0), true), tip));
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
        }

        private static void WorldChoices(UiCtx c, VisualElement root, Func<ModeRules> get, Action<Action<ModeRules>> change)
        {
            root.Add(Ui.SectionTitle("Guests"));
            double[] g = Balance.Modes.GuestChoices;
            string[] labels = new string[g.Length];
            for (int i = 0; i < g.Length; i++) labels[i] = "x" + g[i].ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            root.Add(Ui.Segmented(c, labels, i => get().Guests == g[i], i => change(r => r.Guests = g[i]), true));
            root.Add(Ui.Note("How many people walk past."));

            root.Add(Ui.SectionTitle("Weather"));
            root.Add(Ui.Segmented(c, new[] { "As it comes", "Always sunny", "Always rain", "Always snow" },
                i => get().WeatherLock == ModeRules.WeatherChoices[i], i => change(r => r.WeatherLock = ModeRules.WeatherChoices[i]), true));
            root.Add(Ui.Note("Holidays still happen."));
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
            root.Add(Ui.Note("Guests and unlimited money change at once. Everything else counts from tomorrow morning."));

            root.Add(Ui.SectionTitle("Rules"));
            RuleSwitches(c, root, get, change);
            RuleRow(c, root, "Everything unlocked", "Every chapter lock is open and suppliers treat you as a Partner.", () => get().AllUnlocked, v => change(r => r.AllUnlocked = v));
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
