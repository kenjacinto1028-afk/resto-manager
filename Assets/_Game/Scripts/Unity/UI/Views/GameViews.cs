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

        private static string SigSaves()
        {
            string slots = "";
            if (_ui != null && _ui.Runner != null && _ui.Runner.Saves != null)
            {
                List<SlotInfo> l = _ui.Runner.Saves.List();
                for (int i = 0; i < l.Count; i++) slots += l[i].Name + (l[i].Exists ? l[i].Label : "-") + (l[i].Damaged ? "!" : "") + ";";
            }
            return _savesBump + "|" + (_ui != null && _ui.Runner != null ? _ui.Runner.Generation : 0) + "|" + slots;
        }

        private static void BuildSaves(UiCtx c, VisualElement root)
        {
            GameRunner runner = c.Runner;
            root.Add(Ui.SectionTitle("Save and load"));
            Label info = Ui.Note("");
            c.Text(info, () => "A save keeps your stand as it was this morning (Day " + c.Sim.Day + "): cash, stock, prices, upgrades. Loading starts that morning again. The autosave updates every morning.");
            root.Add(info);

            List<SlotInfo> slots = runner.Saves.List();
            for (int i = 0; i < slots.Count; i++)
            {
                SlotInfo s = slots[i];
                string name = s.Name;
                bool manual = name != Balance.Save.AutoSlot;

                VisualElement card = Ui.Card();
                card.style.marginTop = 6;
                VisualElement head = Ui.Row();
                Label title = Ui.BoldText(GameRunner.SlotTitle(name), "t-big");
                title.style.width = 120;
                head.Add(title);
                Label what = Ui.Text(s.Exists ? s.Label + (s.Damaged ? " (damaged)" : "") : "Empty", "t-soft");
                what.style.flexShrink = 1;
                head.Add(what);
                card.Add(head);

                VisualElement buttons = Ui.Row();
                buttons.style.marginTop = 6;
                if (manual)
                {
                    Button save = ConfirmBtn(c, "Save here", "Overwrite?", "warm", () => { runner.SaveSlot(name); _savesBump++; }, () => s.Exists,
                        "Save your stand as it was this morning in this slot.");
                    save.style.marginLeft = 0;
                    buttons.Add(save);
                }
                Button load = ConfirmBtn(c, "Load", "Sure?", "", () =>
                {
                    if (!runner.LoadSlot(name)) _savesBump++;
                }, () => true);
                load.SetEnabled(s.Exists && !s.Damaged);
                Tooltip.Add(load, s.Damaged ? "This save cannot be read." : s.Exists ? "Go back to the morning of this save. Today's progress is lost." : "This slot is empty.");
                buttons.Add(load);
                if (manual && s.Exists)
                {
                    Button del = ConfirmBtn(c, "Delete", "Sure?", "", () => { runner.DeleteSlot(name); _savesBump++; }, null, "Delete this save for good.");
                    buttons.Add(del);
                }
                card.Add(buttons);
                root.Add(card);
            }

            Button fresh = ConfirmBtn(c, "New game", "Start over? (click again)", "", () => runner.StartNewGame(), null, "Throw away this stand and begin again on day 1.");
            fresh.style.marginLeft = 0;
            fresh.style.marginTop = 12;
            fresh.style.alignSelf = Align.FlexStart;
            root.Add(fresh);
            root.Add(Ui.Note("Manual saves are kept until you delete them. New game starts over from day 1; your saves stay on disk."));
        }

        private static void BuildSound(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Sound"));
            if (AudioDirector.Instance == null)
            {
                root.Add(Ui.Note("Sound is not available right now."));
                return;
            }
            Label state = Ui.Text("", "t-soft");
            c.Text(state, () => AudioDirector.Instance != null && AudioDirector.Instance.Muted ? "Sound is muted (press M to turn it back on)." : "Sound is on (press M to mute everything).");
            root.Add(state);
            VisualElement card = Ui.Card();
            card.style.marginTop = 6;
            card.Add(Ui.Slider01(c, "Master", () => AudioDirector.Instance != null ? AudioDirector.Instance.Master : 0f, v => { if (AudioDirector.Instance != null) AudioDirector.Instance.Master = v; }));
            card.Add(Ui.Slider01(c, "Music", () => AudioDirector.Instance != null ? AudioDirector.Instance.MusicVolume : 0f, v => { if (AudioDirector.Instance != null) AudioDirector.Instance.MusicVolume = v; }));
            card.Add(Ui.Slider01(c, "Ambience", () => AudioDirector.Instance != null ? AudioDirector.Instance.AmbienceVolume : 0f, v => { if (AudioDirector.Instance != null) AudioDirector.Instance.AmbienceVolume = v; }));
            card.Add(Ui.Slider01(c, "Effects", () => AudioDirector.Instance != null ? AudioDirector.Instance.EffectsVolume : 0f, v => { if (AudioDirector.Instance != null) AudioDirector.Instance.EffectsVolume = v; }));
            Tooltip.Add(card, "Master changes everything. Music, Ambience (street noise, rain) and Effects (clicks, sizzle) can be set one by one.");
            root.Add(card);
        }

        private static void BuildControls(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Keys"));
            VisualElement card = Ui.Card();
            Ui.KeyValue(card, "1 - 5", "Game speed", "1 is normal speed, 5 is the fastest.");
            Ui.KeyValue(card, "Space", "Pause", "Stops the clock so you can think.");
            Ui.KeyValue(card, "R", "Show or hide roofs", "Hides roofs and awnings so you can see inside. In the Shop, R turns furniture instead.");
            Ui.KeyValue(card, "V", "Show or hide walls", "Hides walls so you can see inside buildings. Works in the Shop too.");   // step 4.7c
            Ui.KeyValue(card, "C", "City map", "Opens the City window: the neighbourhoods, renting a restaurant and your places.");
            Ui.KeyValue(card, "T", "Food truck", "Opens the Truck window: events, setup and past trips (once Chapter " + Balance.Truck.ChaptersNeeded + " is done).");
            Ui.KeyValue(card, "P", "Photo mode", "Pause, hide the screen furniture and take pictures (opens after the tutorial or on day 3). Keys 1-5 pick a filter, Space takes the photo.");
            Ui.KeyValue(card, "M", "Mute sound", "Turns all sound off and on.");
            Ui.KeyValue(card, "W A S D / arrows", "Move the camera", "Slide the view around the street.");
            Ui.KeyValue(card, "Mouse wheel", "Zoom", "Zoom in and out.");
            Ui.KeyValue(card, "Q / E", "Turn the view", "Rotate the camera left and right.");
            Ui.KeyValue(card, "Esc", "Close the window", "Closes the open window (or the guest card first).");
            Ui.KeyValue(card, "Backspace", "Go back", "Back to the window or tab you saw before, like a web browser.");
            Ui.KeyValue(card, "Shift + Backspace", "Go forward", "Forward again after going back.");
            Ui.KeyValue(card, "F12", "Switch to the old panel", "Swaps between this window design and the old plain panel.");
            root.Add(card);
            root.Add(Ui.Note("Click a guest in the street to see who they are, what they are doing and what they ordered."));
        }
    }
}
