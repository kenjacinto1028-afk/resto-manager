using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Game window: saves, sound, controls.
    public static partial class GameWindows
    {
        private static int _savesBump;

        /// <summary>Goes up when a save is written or deleted here (the start menu redraws its buttons).</summary>
        internal static int SavesVersion { get { return _savesBump; } }

        /// <summary>Step 10.1: on every tab of the Paused window.</summary>
        private static void BuildPausedFooter(UiCtx c, VisualElement root)
        {
            const string tip = "A save is the morning, so you come back to this morning.";
            root.Add(Ui.Spacer());
            root.Add(ConfirmBtn(c, "Main menu", "Lose today's progress?", "", () => c.Runner.OpenMenu(), null, tip));
            root.Add(ConfirmBtn(c, "Exit game", "Lose today's progress?", "", GameRunner.Quit, null, tip));
        }

        private static string SigSaves()
        {
            GameRunner r = _ui != null ? _ui.Runner : null;
            // the files only change when a day starts, a game is loaded or a button here is pressed
            return _savesBump + "|" + (r != null ? r.Generation : 0) + "|" + (r != null && r.Sim != null ? r.Sim.Day + "" + r.Sim.Phase : "");
        }

        private static void BackToGame(UiCtx c, VisualElement root)
        {
            if (c.Runner.InMenu) return;   // step 10.1: there is no game to go back to
            Button back = Ui.Btn("Back to the game", () => c.Root.Windows.Close(), "primary", "play");
            back.AddToClassList("pause-back");
            root.Add(back);
        }

        private static void BuildSaves(UiCtx c, VisualElement root)
        {
            GameRunner runner = c.Runner;
            BackToGame(c, root);
            root.Add(Ui.SectionTitle("Save"));
            Label info = Ui.Note("");
            c.Text(info, () => "A save keeps this morning (Day " + c.Sim.Day + "). Loading starts that morning again.");
            Tooltip.Add(info, "A save keeps your stand as it was this morning: cash, stock, prices, upgrades. The autosave updates every morning. Manual saves are kept until you delete them. Story, Sandbox and Challenges each have their own saves.");
            root.Add(info);

            List<SlotInfo> slots = runner.Saves.List();   // this mode's autosave and slots
            VisualElement row = Ui.Row("slot-row");
            for (int i = 0; i < slots.Count; i++)
            {
                SlotInfo s = slots[i];
                string name = s.Name;
                if (SaveService.BaseOf(name) == Balance.Save.AutoSlot) continue;

                VisualElement card = Ui.Card("slot-card");
                card.Add(Ui.TitleText(GameRunner.SlotTitle(name), "t-big", "t-wrap"));
                if (s.Exists && s.BrandName.Length > 0) card.Add(Ui.BoldText(s.BrandName, "t-wrap", "slot-brand"));
                card.Add(Ui.Text(s.Exists ? s.Label + (s.Damaged ? " (damaged)" : "") : "Empty", "t-soft", "t-wrap", "slot-what"));
                card.Add(ConfirmBtn(c, "Save here", "Overwrite?", "warm", () => { runner.SaveSlot(name); _savesBump++; }, () => s.Exists,
                    "Save your stand as it was this morning in this slot."));
                row.Add(card);
            }
            root.Add(row);

            root.Add(Ui.SectionTitle("Load"));
            LoadTable(c, root);

            Button fresh = Ui.Btn("New game", () => c.Root.Windows.Open(NewGame), "", "plus");
            fresh.AddToClassList("pause-new");
            root.Add(fresh);
        }

        /// <summary>Every save of every mode, with Load and Delete (the Paused window and the start menu).</summary>
        private static void LoadTable(UiCtx c, VisualElement root)
        {
            GameRunner runner = c.Runner;
            List<SlotInfo> all = runner.Saves.ListAll();
            DataTable<SlotInfo> t = new DataTable<SlotInfo>("game.saves") { Empty = "No saves yet. Use Save here above." };
            t.Filter("All", s => true);
            t.Filter("Story", s => s.Mode == Modes.Story);
            t.Filter("Sandbox", s => s.Mode == Modes.Sandbox);
            t.Filter("Challenges", s => s.Mode == Modes.Challenge);
            t.Col(new Column<SlotInfo>("Save") { Text = s => SaveService.BaseOf(s.Name) == Balance.Save.AutoSlot ? "Autosave" : GameRunner.SlotTitle(SaveService.BaseOf(s.Name)), Sub = s => (s.BrandName.Length > 0 ? s.BrandName + ", " : "") + Modes.Name(s.Mode) + (s.Damaged ? ", damaged" : ""), BoldText = true, SortKey = s => s.Mode });
            t.Col(new Column<SlotInfo>("Day", 56) { Right = true, DescFirst = true, SortKey = s => s.Day, Text = s => s.Damaged ? "" : s.Day.ToString() });
            t.Col(new Column<SlotInfo>("Cash", 116) { Right = true, DescFirst = true, SortKey = s => s.Cash, Text = s => s.Damaged ? "" : s.Unlimited ? "Unlimited" : Ui.Money(s.Cash) });
            t.Col(new Column<SlotInfo>("Saved", 150) { Right = true, DescFirst = true, SortKey = s => s.SavedAtUtc ?? "", Text = s => SavedText(s.SavedAtUtc) });
            t.Col(new Column<SlotInfo>("", 180)
            {
                Right = true,
                Cell = (cx, s) =>
                {
                    VisualElement buttons = Ui.Row();
                    Button load = ConfirmBtn(cx, "Load", "Sure?", "", () => { if (!runner.LoadSlot(s.Name)) _savesBump++; }, () => !runner.InMenu);
                    load.AddToClassList("btn-small");
                    load.SetEnabled(!s.Damaged);
                    Tooltip.Add(load, s.Damaged ? "This save cannot be read." : runner.InMenu ? "Start from the morning of this save." : "Go back to the morning of this save. Today's progress is lost.");
                    buttons.Add(load);
                    if (SaveService.BaseOf(s.Name) != Balance.Save.AutoSlot)
                    {
                        Button del = ConfirmBtn(cx, "Delete", "Sure?", "", () => { runner.DeleteSlot(s.Name); _savesBump++; }, null, "Delete this save for good.");
                        del.AddToClassList("btn-small");
                        buttons.Add(del);
                    }
                    return buttons;
                }
            });
            t.DefaultSort = 3;
            t.DefaultDesc = true;
            root.Add(t.Build(c, () => all));
        }

        /// <summary>"2026-12-23T10:15:00Z" as your local "2026-12-23 11:15".</summary>
        private static string SavedText(string utc)
        {
            System.DateTime d;
            return System.DateTime.TryParse(utc, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out d)
                ? d.ToLocalTime().ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "";
        }

        private static void BuildSound(UiCtx c, VisualElement root)
        {
            BackToGame(c, root);
            root.Add(Ui.SectionTitle("Sound"));
            if (AudioDirector.Instance == null)
            {
                root.Add(Ui.Note("Sound is not available right now."));
                return;
            }
            VisualElement card = Ui.Card("sound-card");
            card.Add(Ui.Switch(c, "Sound on (M)", () => AudioDirector.Instance != null && !AudioDirector.Instance.Muted, () => { if (AudioDirector.Instance != null) AudioDirector.Instance.ToggleMute(); }));
            card.Add(Ui.Slider01(c, "Master", () => AudioDirector.Instance != null ? AudioDirector.Instance.Master : 0f, v => { if (AudioDirector.Instance != null) AudioDirector.Instance.Master = v; }));
            card.Add(Ui.Slider01(c, "Music", () => AudioDirector.Instance != null ? AudioDirector.Instance.MusicVolume : 0f, v => { if (AudioDirector.Instance != null) AudioDirector.Instance.MusicVolume = v; }));
            card.Add(Ui.Slider01(c, "Ambience", () => AudioDirector.Instance != null ? AudioDirector.Instance.AmbienceVolume : 0f, v => { if (AudioDirector.Instance != null) AudioDirector.Instance.AmbienceVolume = v; }));
            card.Add(Ui.Slider01(c, "Effects", () => AudioDirector.Instance != null ? AudioDirector.Instance.EffectsVolume : 0f, v => { if (AudioDirector.Instance != null) AudioDirector.Instance.EffectsVolume = v; }));
            Tooltip.Add(card, "Master changes everything. Music, Ambience (street noise, rain) and Effects (clicks, sizzle) can be set one by one.");
            root.Add(card);
        }

        private static void BuildControls(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Rush hour"));   // step 11.1
            VisualElement rush = Ui.Card();
            rush.Add(Ui.Switch(c, "Easier timing: all zones twice as wide, same rewards", () => PlayerPrefs.GetInt(RushView.EasyKey, 0) != 0,
                () => PlayerPrefs.SetInt(RushView.EasyKey, PlayerPrefs.GetInt(RushView.EasyKey, 0) != 0 ? 0 : 1)));
            root.Add(rush);
            root.Add(Ui.SectionTitle("Keys"));
            VisualElement card = Ui.Card();
            Ui.KeyValue(card, "1 - 5", "Game speed", "1 is normal speed, 5 is the fastest.");
            Ui.KeyValue(card, "Space", "Pause", "Stops the clock so you can think.");
            Ui.KeyValue(card, "J", "Jump in (rush hour)", "When the button shows at lunch or dinner. During a rush: Space for cooking and pouring, 1 to 4 to pick a dish.");
            Ui.KeyValue(card, "X", "Show or hide roofs", "Hides roofs and awnings so you can see inside.");
            Ui.KeyValue(card, "V", "Show or hide walls", "Hides walls so you can see inside buildings. Works in the Shop too.");   // step 4.7c
            Ui.KeyValue(card, "T in the Shop", "Turn furniture", "Turns what you hold, or the selected item, a quarter round.");   // step 6.15
            Ui.KeyValue(card, "B", "The Shop", "Opens the Shop (also in Build).");
            Ui.KeyValue(card, "H", "Kitchen heat map", "Shows where staff walked, in a restaurant (also in Build).");
            Ui.KeyValue(card, "C", "City map", "Opens Town, City: the neighbourhoods, renting a restaurant and your places.");
            Ui.KeyValue(card, "T", "Food truck", "Opens Town, Truck: events, setup and past trips (once Chapter " + Balance.Truck.ChaptersNeeded + " is done).");
            Ui.KeyValue(card, "P", "Photo mode", "Pause, hide the screen furniture and take pictures (opens after the tutorial or on day 3). Keys 1-5 pick a filter, Space takes the photo.");
            Ui.KeyValue(card, "G", "Follow or find", "With a guest card open, the camera stays with that person until they leave (moving the view yourself stops it). Otherwise it opens Find anything: type to jump to any screen, dish or person.");   // step 6.11
            Ui.KeyValue(card, "M", "Mute sound", "Turns all sound off and on.");
            Ui.KeyValue(card, "W A S D / arrows", "Move the camera", "Slide the view around the street.");
            Ui.KeyValue(card, "Mouse wheel", "Zoom", "Zoom in towards the mouse pointer, or out. Zoom right in to stand inside the stand.");
            Ui.KeyValue(card, "Q / E", "Turn the view", "Hold to turn the camera left and right.");
            Ui.KeyValue(card, "R / F", "Tilt the view", "Hold to raise or lower the camera.");
            Ui.KeyValue(card, "Home", "Normal view", "Brings back the usual angle, zoom and place.");
            Ui.KeyValue(card, "Right-drag", "Move the camera", "Pulls the ground along with the mouse.");
            Ui.KeyValue(card, "Middle-drag", "Turn and tilt", "Turns and tilts the camera with the mouse.");
            Ui.KeyValue(card, "Esc", "Close or pause", "Closes Find anything, then the guest card, then the window. With nothing open, pauses and opens the menu.");
            Ui.KeyValue(card, "Backspace", "Go back", "Back to the window or tab you saw before, like a web browser.");
            Ui.KeyValue(card, "Shift + Backspace", "Go forward", "Forward again after going back.");
            Ui.KeyValue(card, "F12", "Switch to the old panel", "Swaps between this window design and the old plain panel.");
            root.Add(card);
            root.Add(Ui.Note("Click a guest in the street to see who they are, what they are doing and what they ordered."));
        }
    }
}
