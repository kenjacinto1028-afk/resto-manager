using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 10.1: the windows of the start menu (Load game, Settings, Credits) and the Display tab.
    public static partial class GameWindows
    {
        public const string LoadGame = "loadgame";
        public const string SettingsWin = "settings";
        public const string CreditsWin = "credits";
        public const string VSyncKey = "vsync";
        private const int WindowedWidth = 1600, WindowedHeight = 900;

        private static void RegisterMenuWindows(WindowManager wm)
        {
            WindowDef load = MenuWindow(LoadGame, "Load game", "book");
            load.Tab("load", "Load game", LoadTable, () => "" + _savesBump);
            wm.Register(load);

            WindowDef settings = MenuWindow(SettingsWin, "Settings", "gear");
            settings.Tab("sound", "Sound", BuildSound, null);
            settings.Tab("display", "Display", BuildDisplay, null);
            settings.Tab("controls", "Controls", BuildControls, null);
            wm.Register(settings);

            WindowDef credits = MenuWindow(CreditsWin, "Credits", "heart");
            credits.Tab("credits", "Credits", BuildCredits, null);
            wm.Register(credits);
        }

        private static WindowDef MenuWindow(string id, string title, string icon)
        {
            WindowDef w = new WindowDef { Id = id, Title = title, Icon = icon, Centered = true, InDock = false, Wide = true };
            w.Footer = (c, foot) =>
            {
                foot.Add(Ui.Btn("Back", () => c.Root.Windows.Close()));
                foot.Add(Ui.Spacer());
            };
            return w;
        }

        private static void BuildDisplay(UiCtx c, VisualElement root)
        {
            BackToGame(c, root);
            root.Add(Ui.SectionTitle("Display"));
            VisualElement card = Ui.Card();
            VisualElement full = Ui.Switch(c, "Full screen", () => Screen.fullScreen, ToggleFullScreen);
            card.Add(full);
            if (Application.isEditor)
            {
                full.SetEnabled(false);
                card.Add(Ui.Note("Works in the finished game, not inside Unity."));
            }
            card.Add(Ui.Switch(c, "Smooth motion (VSync)", () => QualitySettings.vSyncCount > 0, ToggleVSync));
            root.Add(card);

            root.Add(Ui.SectionTitle("Text size"));
            VisualElement text = Ui.Card();
            text.Add(Ui.Segmented(c, Comfort.TextNames, i => Comfort.TextSize == i, i => { Comfort.TextSize = i; c.Root.ApplyTextSize(); }));
            text.Add(Ui.Note("Makes the words, buttons and icons on screen bigger."));
            root.Add(text);

            root.Add(Ui.SectionTitle("Picture quality"));
            VisualElement picture = Ui.Card();
            picture.Add(Ui.Segmented(c, Comfort.PictureNames, i => Comfort.Picture == i, i => Comfort.Picture = i));
            picture.Add(Ui.Note("High is the full look. Medium has softer-edged shadows. Low turns off shadows, lamp glow and edge smoothing, for slower computers."));
            root.Add(picture);
        }

        private static void ToggleFullScreen()
        {
            if (Screen.fullScreen) Screen.SetResolution(WindowedWidth, WindowedHeight, FullScreenMode.Windowed);
            else
            {
                Resolution desktop = Screen.currentResolution;
                Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
            }
        }

        private static void ToggleVSync()
        {
            int v = QualitySettings.vSyncCount > 0 ? 0 : 1;
            QualitySettings.vSyncCount = v;
            PlayerPrefs.SetInt(VSyncKey, v);
        }

        private static void BuildCredits(UiCtx c, VisualElement root)
        {
            VisualElement top = Ui.Card();
            top.Add(Ui.TitleText("Isometric Cafe", "t-huge"));
            top.Add(Ui.Lead("A game by Kenneth"));
            root.Add(top);
            Credit(root, "3D models and animation", "Kay Lousberg, KayKit (CC0). People, dishes, props and pictures made for this game in Blender.");
            Credit(root, "Music", "HoliznaCC0, from the album Chill Beats, via OpenGameArt (CC0). City songs by Kevin MacLeod, Komiku, CinematicWaves, Tarush Singhal, Kistol, Zane Little Music and Pro Sensory, via FreePD and OpenGameArt (CC0).");
            Credit(root, "Sounds", "Kenney, kenney.nl (CC0). City recordings by many people on freesound.org (CC0). Home street, rain, grill and soda sounds made for this game.");
            Credit(root, "Fonts", "Nunito by Vernon Adams, Cyreal and Jacques Le Bailly. Fredoka by The Fredoka Project Authors. Both SIL Open Font License 1.1.");
            Credit(root, "Icons", "Lucide (ISC, some from Feather, MIT). Phosphor Icons for brand logos (MIT). The rest made for this game.");
        }

        private static void Credit(VisualElement root, string title, string text)
        {
            VisualElement card = Ui.Card();
            card.Add(Ui.BoldText(title));
            card.Add(Ui.Text(text, "t-soft", "t-wrap"));
            root.Add(card);
        }
    }
}
