using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    public enum KeyAction
    {
        Pause, JumpIn, Roof, Walls, Shop, TurnFurniture, HeatMap, City, Truck, Photo, Follow, Mute,
        Forward, Back, Left, Right, TurnLeft, TurnRight, TiltUp, TiltDown, Home
    }

    /// <summary>
    /// The keys the player can change (Settings, Controls). The key handlers keep comparing with the usual keys:
    /// <see cref="Canon"/> turns the key that was pressed into the usual one for whatever it is bound to.
    /// Numbers 1-5, the arrows, Enter, Esc, Backspace and F12 are fixed.
    /// </summary>
    public static class KeyBinds
    {
        private struct Bind
        {
            public KeyAction Action;
            public string Name, Tip;
            public KeyCode Usual;
            public Bind(KeyAction a, KeyCode usual, string name, string tip) { Action = a; Usual = usual; Name = name; Tip = tip; }
        }

        private static readonly Bind[] All =
        {
            new Bind(KeyAction.Pause, KeyCode.Space, "Pause", "Stops the clock so you can think. In a rush, Space still cooks and pours."),
            new Bind(KeyAction.JumpIn, KeyCode.J, "Jump in (rush hour)", "When the button shows at lunch or dinner. During a rush: Space for cooking and pouring, 1 to 4 to pick a dish."),
            new Bind(KeyAction.Roof, KeyCode.X, "Show or hide roofs", "Hides roofs and awnings so you can see inside."),
            new Bind(KeyAction.Walls, KeyCode.V, "Show or hide walls", "Hides walls so you can see inside buildings. Works in the Shop too."),
            new Bind(KeyAction.Shop, KeyCode.B, "The Shop", "Opens the Shop (also in Build)."),
            new Bind(KeyAction.TurnFurniture, KeyCode.T, "Turn furniture (in the Shop)", "Turns what you hold, or the selected item, a quarter round."),
            new Bind(KeyAction.HeatMap, KeyCode.H, "Kitchen heat map", "Shows where staff walked, in a restaurant (also in Build)."),
            new Bind(KeyAction.City, KeyCode.C, "City map", "Opens Town, City: the neighbourhoods, renting a restaurant and your places."),
            new Bind(KeyAction.Truck, KeyCode.T, "Food truck", "Opens Town, Truck: events, setup and past trips."),
            new Bind(KeyAction.Photo, KeyCode.P, "Photo mode", "Pause, hide the screen furniture and take pictures. Keys 1-5 pick a filter, Space takes the photo."),
            new Bind(KeyAction.Follow, KeyCode.G, "Follow or find", "With a guest card open the camera stays with that person. Otherwise it opens Find anything."),
            new Bind(KeyAction.Mute, KeyCode.M, "Mute sound", "Turns all sound off and on."),
            new Bind(KeyAction.Forward, KeyCode.W, "Camera forward", "The up arrow always works too."),
            new Bind(KeyAction.Back, KeyCode.S, "Camera back", "The down arrow always works too."),
            new Bind(KeyAction.Left, KeyCode.A, "Camera left", "The left arrow always works too."),
            new Bind(KeyAction.Right, KeyCode.D, "Camera right", "The right arrow always works too."),
            new Bind(KeyAction.TurnLeft, KeyCode.Q, "Turn view left", "Hold to turn the camera."),
            new Bind(KeyAction.TurnRight, KeyCode.E, "Turn view right", "Hold to turn the camera."),
            new Bind(KeyAction.TiltUp, KeyCode.R, "Tilt view up", "Hold to raise the camera."),
            new Bind(KeyAction.TiltDown, KeyCode.F, "Tilt view down", "Hold to lower the camera."),
            new Bind(KeyAction.Home, KeyCode.Home, "Normal view", "Brings back the usual angle, zoom and place."),
        };

        private static readonly Dictionary<KeyAction, KeyCode> Cache = new Dictionary<KeyAction, KeyCode>();

        /// <summary>The action waiting for its new key (Settings, Controls), or null.</summary>
        public static KeyAction? Waiting;

        public static int Count { get { return All.Length; } }
        public static KeyAction At(int i) { return All[i].Action; }
        public static string Title(KeyAction a) { return All[(int)a].Name; }
        public static string Tip(KeyAction a) { return All[(int)a].Tip; }

        public static KeyCode Key(KeyAction a)
        {
            KeyCode k;
            if (Cache.TryGetValue(a, out k)) return k;
            k = (KeyCode)PlayerPrefs.GetInt("key_" + a, (int)All[(int)a].Usual);
            Cache[a] = k;
            return k;
        }

        /// <summary>The key's name as shown on buttons and hints.</summary>
        public static string Label(KeyAction a)
        {
            KeyCode k = Key(a);
            string s = k.ToString();
            if (s.StartsWith("Alpha")) return s.Substring(5);
            switch (k)
            {
                case KeyCode.LeftShift: return "Left Shift";
                case KeyCode.RightShift: return "Right Shift";
                case KeyCode.LeftControl: return "Left Ctrl";
                case KeyCode.RightControl: return "Right Ctrl";
                case KeyCode.BackQuote: return "`";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.Slash: return "/";
                case KeyCode.Backslash: return "\\";
                default: return s;
            }
        }

        /// <summary>
        /// The pressed key as the game's handlers know it: bound to one of these actions, that action's usual key;
        /// the usual key of an action that has moved elsewhere, nothing; any other key, itself.
        /// </summary>
        public static KeyCode Canon(KeyCode pressed, params KeyAction[] actions)
        {
            for (int i = 0; i < actions.Length; i++) if (Key(actions[i]) == pressed) return All[(int)actions[i]].Usual;
            for (int i = 0; i < actions.Length; i++) if (All[(int)actions[i]].Usual == pressed) return KeyCode.None;
            return pressed;
        }

        /// <summary>Every action's key except Turn furniture, which only counts inside the Shop.</summary>
        public static KeyCode CanonGame(KeyCode pressed) { return Canon(pressed, Game); }

        private static readonly KeyAction[] Game = BuildGame();

        private static KeyAction[] BuildGame()
        {
            List<KeyAction> list = new List<KeyAction>();
            for (int i = 0; i < All.Length; i++) if (All[i].Action != KeyAction.TurnFurniture) list.Add(All[i].Action);
            return list.ToArray();
        }

        public static bool CanBind(KeyCode k)
        {
            if (k >= KeyCode.Alpha1 && k <= KeyCode.Alpha5) return false;
            if (k >= KeyCode.Keypad1 && k <= KeyCode.Keypad5) return false;
            switch (k)
            {
                case KeyCode.None: case KeyCode.Escape: case KeyCode.Backspace: case KeyCode.Return: case KeyCode.KeypadEnter:
                case KeyCode.F12: case KeyCode.UpArrow: case KeyCode.DownArrow: case KeyCode.LeftArrow: case KeyCode.RightArrow:
                    return false;
                default: return true;
            }
        }

        /// <summary>Gives an action a new key. Whoever had that key gets the old one (only Turn furniture and Food truck may share).</summary>
        public static void Set(KeyAction a, KeyCode k)
        {
            KeyCode old = Key(a);
            if (!CanBind(k) || k == old) return;
            for (int i = 0; i < All.Length; i++)
            {
                KeyAction other = All[i].Action;
                if (other != a && Key(other) == k && !MayShare(a, other)) Store(other, Used(old, a, other) ? FreeLetter(k) : old);
            }
            Store(a, k);
        }

        /// <summary>Is the key still held by a third action that may not share it with this one? (Turn furniture and Food truck share T.)</summary>
        private static bool Used(KeyCode k, KeyAction leaving, KeyAction taking)
        {
            for (int i = 0; i < All.Length; i++)
            {
                KeyAction x = All[i].Action;
                if (x != leaving && x != taking && Key(x) == k && !MayShare(x, taking)) return true;
            }
            return false;
        }

        private static KeyCode FreeLetter(KeyCode taken)
        {
            for (KeyCode k = KeyCode.A; k <= KeyCode.Z; k++)
            {
                bool free = k != taken;
                for (int i = 0; free && i < All.Length; i++) if (Key(All[i].Action) == k) free = false;
                if (free) return k;
            }
            return KeyCode.None;
        }

        public static void ResetAll()
        {
            for (int i = 0; i < All.Length; i++) Store(All[i].Action, All[i].Usual);
            Waiting = null;
        }

        /// <summary>While a key is being changed: the next key press is the new one (Esc keeps the old).</summary>
        public static bool Capture(Event e)
        {
            if (Waiting == null || e.type != EventType.KeyDown || e.keyCode == KeyCode.None) return false;
            if (e.keyCode == KeyCode.Escape) Waiting = null;
            else if (CanBind(e.keyCode)) { Set(Waiting.Value, e.keyCode); Waiting = null; }
            e.Use();
            return true;
        }

        private static bool MayShare(KeyAction a, KeyAction b)
        {
            return (a == KeyAction.Truck && b == KeyAction.TurnFurniture) || (a == KeyAction.TurnFurniture && b == KeyAction.Truck);
        }

        private static void Store(KeyAction a, KeyCode k)
        {
            Cache[a] = k;
            PlayerPrefs.SetInt("key_" + a, (int)k);
        }
    }
}
