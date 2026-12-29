using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;

namespace Cafe.Unity.UI
{
    /// <summary>
    /// Small building blocks for the window UI (UI Toolkit, made in code). Every screen is built from these,
    /// so the whole game shares one look. Classes refer to Resources/UI/Cafe.uss; the style guide is
    /// docs/UI-STYLE.md. Nothing here knows about the game rules.
    /// </summary>
    public static class Ui
    {
        // ------------------------------------------------------------------ assets

        private static readonly Dictionary<string, Texture2D> Icons = new Dictionary<string, Texture2D>();
        private static readonly HashSet<string> MissingIcons = new HashSet<string>();
        private static Font _regular, _bold;
        private static bool _fontsLoaded;

        /// <summary>One icon from Resources/UI/Icons (white PNG; the stylesheet tints it). Null if missing.</summary>
        public static Texture2D IconTexture(string name)
        {
            Texture2D t;
            if (Icons.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("UI/Icons/" + name);
            if (t == null && MissingIcons.Add(name)) Debug.LogWarning("[UI] missing icon UI/Icons/" + name);
            Icons[name] = t;
            return t;
        }

        private static readonly Dictionary<string, Texture2D> Pictures = new Dictionary<string, Texture2D>();

        /// <summary>A full colour picture from Resources (step 4.7b). Null, with one warning, if it is missing.</summary>
        public static Texture2D PictureTexture(string path)
        {
            Texture2D t;
            if (Pictures.TryGetValue(path, out t)) return t;
            t = Resources.Load<Texture2D>(path);
            if (t == null) Debug.LogWarning("[UI] missing picture " + path);
            Pictures[path] = t;
            return t;
        }

        private static void LoadFonts()
        {
            if (_fontsLoaded) return;
            _fontsLoaded = true;
            _regular = Resources.Load<Font>("UI/Fonts/Nunito-Regular");
            _bold = Resources.Load<Font>("UI/Fonts/Nunito-Bold");
            if (_regular == null)
            {
                Debug.LogWarning("[UI] Nunito font missing, using Unity's built-in font.");
                _regular = BuiltinFont();
            }
            if (_bold == null) _bold = _regular;
        }

        private static Font BuiltinFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (Exception) { }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (Exception) { } }
            return f;
        }

        /// <summary>Puts the regular game font on an element (its children inherit it).</summary>
        public static void UseRegularFont(VisualElement e)
        {
            LoadFonts();
            if (_regular != null) e.style.unityFontDefinition = FontDefinition.FromFont(_regular);
        }

        /// <summary>Makes text bold with the real bold font (not a fake, smeared bold).</summary>
        public static T Bold<T>(T e) where T : VisualElement
        {
            LoadFonts();
            if (_bold != null) e.style.unityFontDefinition = FontDefinition.FromFont(_bold);
            return e;
        }

        // ------------------------------------------------------------------ basic elements

        public static VisualElement El(params string[] classes)
        {
            VisualElement e = new VisualElement();
            for (int i = 0; i < classes.Length; i++) if (!string.IsNullOrEmpty(classes[i])) e.AddToClassList(classes[i]);
            return e;
        }

        public static VisualElement Row(params string[] classes) { VisualElement e = El(classes); e.AddToClassList("row"); return e; }
        public static VisualElement Col(params string[] classes) { VisualElement e = El(classes); e.AddToClassList("col"); return e; }
        public static VisualElement Spacer() { return El("spacer"); }

        /// <summary>A text label. Classes: t-soft, t-small, t-big, t-wrap, t-right, t-good, t-bad, t-money...</summary>
        public static Label Text(string text, params string[] classes)
        {
            Label l = new Label(text ?? "");
            l.AddToClassList("t");
            for (int i = 0; i < classes.Length; i++) if (!string.IsNullOrEmpty(classes[i])) l.AddToClassList(classes[i]);
            return l;
        }

        public static Label BoldText(string text, params string[] classes)
        {
            // the big card titles use the title font
            return System.Array.IndexOf(classes, "t-big") >= 0 ? Title(Text(text, classes)) : Bold(Text(text, classes));
        }

        /// <summary>Wrapped grey help text under a section.</summary>
        public static Label Note(string text) { Label l = Text(text, "note"); return l; }

        public static Label SectionTitle(string text) { return TitleText(text, "section-title"); }

        public static Label TitleText(string text, params string[] classes) { return Title(Text(text, classes)); }

        private static Font _title;

        /// <summary>The title font (Fredoka); the bold one if the file is missing.</summary>
        public static T Title<T>(T e) where T : VisualElement
        {
            if (_title == null)
            {
                LoadFonts();
                _title = Resources.Load<Font>("UI/Fonts/Fredoka-SemiBold");
                if (_title == null)
                {
                    Debug.LogWarning("[UI] Fredoka font missing, titles use Nunito Bold.");
                    _title = _bold;
                }
            }
            if (_title != null) e.style.unityFontDefinition = FontDefinition.FromFont(_title);
            return e;
        }

        public static VisualElement Icon(string name, params string[] classes)
        {
            VisualElement e = El("icon");
            for (int i = 0; i < classes.Length; i++) if (!string.IsNullOrEmpty(classes[i])) e.AddToClassList(classes[i]);
            Texture2D t = IconTexture(name);
            if (t != null) e.style.backgroundImage = new StyleBackground(t);
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        public static void SetIcon(VisualElement iconEl, string name)
        {
            Texture2D t = IconTexture(name);
            iconEl.style.backgroundImage = t != null ? new StyleBackground(t) : new StyleBackground(StyleKeyword.None);
        }

        /// <summary>A rounded button. kind: "" (white), "primary", "warm", "danger", "ghost". Plays the click sound.</summary>
        public static Button Btn(string text, Action onClick, string kind = "", string icon = null)
        {
            Button b = new Button();
            b.AddToClassList("btn");
            if (!string.IsNullOrEmpty(kind)) b.AddToClassList("btn-" + kind);
            b.text = "";
            if (icon != null) b.Add(Icon(icon));
            if (!string.IsNullOrEmpty(text))
            {
                Label l = new Label(text);   // no "t" class: it takes the button's colour
                l.AddToClassList("btn-label");
                l.pickingMode = PickingMode.Ignore;
                b.Add(l);
            }
            if (onClick != null)
            {
                b.clicked += () =>
                {
                    Click();
                    try { onClick(); }
                    catch (Exception ex) { Debug.LogException(ex); }
                    UiRoot.MarkDirty();
                };
            }
            return b;
        }

        /// <summary>A small square button with only an icon (and a tooltip).</summary>
        public static Button IconBtn(string icon, Action onClick, string tip, string kind = "")
        {
            Button b = Btn(null, onClick, kind, icon);
            b.AddToClassList("btn-square");
            if (tip != null) Tooltip.Add(b, tip);
            return b;
        }

        /// <summary>Sets a button's text (the label inside it).</summary>
        public static void SetBtnText(Button b, string text)
        {
            Label l = b.Q<Label>();
            if (l != null) { if (l.text != text) l.text = text; }
            else b.text = text;
        }

        public static void Click()
        {
            if (AudioDirector.Instance != null) AudioDirector.Instance.Play("ui_click");
        }

        /// <summary>A pill with an optional icon. kind: "", "good", "bad", "warm", "cool".</summary>
        public static VisualElement Chip(string text, string icon = null, string kind = "")
        {
            VisualElement c = Row("chip");
            if (!string.IsNullOrEmpty(kind)) c.AddToClassList("chip-" + kind);
            if (icon != null) c.Add(Icon(icon));
            Label l = new Label(text ?? "");   // takes the chip's colour
            l.AddToClassList("chip-text");
            l.pickingMode = PickingMode.Ignore;
            c.Add(l);
            return c;
        }

        public static void SetChipText(VisualElement chip, string text)
        {
            Label l = chip.Q<Label>();
            if (l != null && l.text != text) l.text = text;
        }

        /// <summary>A white rounded card (classes: card-sunken for a soft inset box, card-warn, card-tip).</summary>
        public static VisualElement Card(params string[] extra)
        {
            VisualElement c = El("card");
            for (int i = 0; i < extra.Length; i++) if (!string.IsNullOrEmpty(extra[i])) c.AddToClassList(extra[i]);
            return c;
        }

        /// <summary>Label on the left, value on the right; returns the value label so it can be bound.</summary>
        public static Label KeyValue(VisualElement parent, string key, string value, string tip = null)
        {
            VisualElement r = El("kv");
            Label k = Text(key, "kv-key");
            Label v = Bold(Text(value, "kv-val"));
            r.Add(k);
            r.Add(v);
            if (tip != null) Tooltip.Add(r, tip);
            parent.Add(r);
            return v;
        }

        /// <summary>A progress bar (0..1). kind: "", "warm", "good", "bad", "peach". Returns the bar; use SetBar to change it.</summary>
        public static VisualElement Bar(float value, string kind = "")
        {
            VisualElement bar = El("bar");
            if (!string.IsNullOrEmpty(kind)) bar.AddToClassList("bar-" + kind);
            VisualElement fill = El("bar-fill");
            bar.Add(fill);
            SetBar(bar, value);
            return bar;
        }

        public static void SetBar(VisualElement bar, float value)
        {
            VisualElement fill = bar.Q(className: "bar-fill");
            if (fill == null) return;
            float pct = Mathf.Clamp01(value) * 100f;
            fill.style.width = new Length(pct, LengthUnit.Percent);
        }

        /// <summary>Hearts (filled up to n of max).</summary>
        public static VisualElement Hearts(int n, int max)
        {
            VisualElement h = Row("hearts");
            for (int i = 0; i < max; i++) h.Add(Icon("heart", i < n ? "" : "off"));
            return h;
        }

        /// <summary>Stars for a 0-5 rating (rounded to whole stars).</summary>
        public static VisualElement Stars(double rating)
        {
            VisualElement h = Row("stars");
            int n = Mathf.Clamp(Mathf.RoundToInt((float)rating), 0, 5);
            for (int i = 0; i < 5; i++) h.Add(Icon("star", i < n ? "" : "off"));
            return h;
        }

        /// <summary>
        /// Segmented choice (tabs, filters, modes). Returns the container; the chosen one has class "on".
        /// isOn is read again on every refresh, so the highlight follows the game state.
        /// </summary>
        public static VisualElement Segmented(UiCtx c, string[] labels, Func<int, bool> isOn, Action<int> onPick, bool small = false)
        {
            VisualElement seg = Row("seg");
            if (small) seg.AddToClassList("seg-small");
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                Button b = new Button();
                b.AddToClassList("seg-item");
                b.text = labels[i];
                b.clicked += () => { Click(); onPick(idx); UiRoot.MarkDirty(); };
                seg.Add(b);
                if (c != null) c.Class(b, "on", () => isOn(idx));
                else b.EnableInClassList("on", isOn(idx));
            }
            return seg;
        }

        /// <summary>
        /// "- value +" stepper. valueText is refreshed live; canDown/canUp grey the buttons out.
        /// </summary>
        public static VisualElement Stepper(UiCtx c, Func<string> valueText, Action down, Action up, Func<bool> canDown, Func<bool> canUp, string tipDown = null, string tipUp = null)
        {
            VisualElement s = Row("stepper");
            Button minus = IconBtn("minus", down, tipDown);
            minus.AddToClassList("btn-small");
            Label val = Bold(Text(valueText(), "stepper-val"));
            Button plus = IconBtn("plus", up, tipUp);
            plus.AddToClassList("btn-small");
            s.Add(minus);
            s.Add(val);
            s.Add(plus);
            c.Text(val, valueText);
            if (canDown != null) c.Enabled(minus, canDown);
            if (canUp != null) c.Enabled(plus, canUp);
            return s;
        }

        /// <summary>A 0..1 slider with a label and a percent readout.</summary>
        public static VisualElement Slider01(UiCtx c, string label, Func<float> get, Action<float> set)
        {
            VisualElement r = Row("slider");
            Label k = Text(label, "t-soft");
            k.style.width = 100;
            Slider s = new Slider(0f, 1f);
            s.value = get();
            s.AddToClassList("grow");
            Label pct = Text("", "t-small", "t-right");
            pct.style.width = 48;
            s.RegisterValueChangedCallback(ev => set(ev.newValue));
            c.Text(pct, () => Mathf.RoundToInt(get() * 100f) + "%");
            c.Add(() => { float v = get(); if (Mathf.Abs(s.value - v) > 0.001f && s.panel != null && s.panel.focusController.focusedElement != s) s.SetValueWithoutNotify(v); });
            r.Add(k);
            r.Add(s);
            r.Add(pct);
            return r;
        }

        /// <summary>Adds or removes a class. The repaint is for Unity: a new border colour alone leaves the old one in round corners.</summary>
        public static void Class(VisualElement e, string cls, bool on)
        {
            if (e.ClassListContains(cls) == on) return;
            e.EnableInClassList(cls, on);
            e.MarkDirtyRepaint();
        }

        /// <summary>Shows or hides an element without removing it.</summary>
        public static void Show(VisualElement e, bool on)
        {
            DisplayStyle d = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (e.style.display != d) e.style.display = d;
        }

        /// <summary>A labelled on/off switch.</summary>
        public static VisualElement Switch(UiCtx c, string label, Func<bool> isOn, Action toggle)
        {
            Button b = new Button();
            b.AddToClassList("switch");
            b.text = "";
            b.clicked += () => { Click(); toggle(); UiRoot.MarkDirty(); };
            VisualElement track = El("switch-track");
            track.pickingMode = PickingMode.Ignore;
            VisualElement knob = El("switch-knob");
            knob.pickingMode = PickingMode.Ignore;
            track.Add(knob);
            b.Add(track);
            Label l = new Label(label);   // no "t" class: it takes the button's colour
            l.AddToClassList("switch-label");
            l.pickingMode = PickingMode.Ignore;
            b.Add(l);
            if (c != null) c.Class(b, "on", isOn);
            else b.EnableInClassList("on", isOn());
            return b;
        }

        // ------------------------------------------------------------------ pictures

        private static readonly Dictionary<string, Texture2D> Pics = new Dictionary<string, Texture2D>();

        /// <summary>Is there such a picture? For views that have something better than the tile when it is missing.</summary>
        public static bool HasPic(string name) { return PicTexture(name) != null; }

        /// <summary>The picture behind <see cref="Pic(string)"/>, or null. "food_x" is UI/Food/x.</summary>
        public static Texture2D PicTexture(string name)
        {
            Texture2D t;
            if (Pics.TryGetValue(name, out t)) return t;
            // "dish_burger" is the dish picture burger, "button_food" the bottom-bar picture; missing is expected: no warning
            string path = name.StartsWith("dish_") ? "UI/Dishes/" + name.Substring(5) : name.StartsWith("button_") ? "UI/Buttons/" + name.Substring(7) : name.StartsWith("food_") ? "UI/Food/" + name.Substring(5) : "UI/Pics/" + name;
            t = Resources.Load<Texture2D>(path);
            Pics[name] = t;
            return t;
        }

        /// <summary>The picture Resources/UI/Pics/name, or a coloured tile with a line icon.</summary>
        public static VisualElement Pic(string name)
        {
            string colour = "red", icon = "fork";
            switch (name)
            {
                case "crate": colour = "orange"; icon = "crate"; break;
                case "cook": colour = "blue"; icon = "users"; break;
                case "armchair": colour = "mint"; icon = "armchair"; break;
                case "regular": colour = "pink"; icon = "heart"; break;
                case "building": colour = "green"; icon = "building"; break;
                case "till": colour = "gold"; icon = "coins"; break;
                case "trophy": colour = "purple"; icon = "trophy"; break;
            }
            return Pic(name, colour, icon);
        }

        /// <summary>Like <see cref="Pic(string)"/> with your own tile colour (class pic-colour) and icon.</summary>
        public static VisualElement Pic(string name, string colour, string icon)
        {
            VisualElement e = El("pic");
            Texture2D t = PicTexture(name);
            e.AddToClassList("pic-tile");   // the size
            if (t != null)
            {
                e.style.backgroundColor = Color.clear;
                e.style.backgroundImage = new StyleBackground(t);
            }
            else
            {
                e.AddToClassList("pic-" + colour);
                e.Add(Icon(icon));
            }
            return e;
        }

        // one tile colour per cuisine, in the order of Catalog.Cuisines
        private static readonly string[] CuisineColours = { "red", "gold", "green", "orange", "gold", "red", "pink", "orange", "blue", "purple", "mint", "green", "purple", "orange", "mint" };

        /// <summary>The recipe of a dish the player made, for its picture. Set by GameWindows.Register.</summary>
        public static Func<string, OwnDishDraft> OwnRecipe;

        /// <summary>A dish's picture, or a tile coloured by its cuisine with an icon for its kind.</summary>
        public static VisualElement DishPic(string itemId)
        {
            OwnDishDraft own = OwnRecipe != null && OwnDishState.IsOwnId(itemId) ? OwnRecipe(itemId) : null;
            if (own != null) return OwnPlate(own);
            MenuItemDef d = Catalog.Item(itemId);
            string kind = d == null ? "main" : d.IsDrink ? "drink" : d.Kind;
            string icon = kind == "drink" ? "cup" : kind == "dessert" ? "cake" : kind == "side" ? "side" : "fork";
            if (PicTexture("dish_" + itemId) == null && d != null) itemId = d.IsDrink ? "any_drink" : "any_food";   // a covered plate or a cup
            int i = Catalog.CuisineIndex(Catalog.CuisineOf(itemId));
            return Pic("dish_" + itemId, i >= 0 && i < CuisineColours.Length ? CuisineColours[i] : "blue", icon);
        }

        /// <summary>The ingredient picture "food_i_x", "food_b_x" (a base) or "food_t_x" (a topping).</summary>
        public static string FoodArt(string prefix, string id)
        {
            return "food_" + prefix + "_" + id;
        }

        // extras that lie over the whole dish; the others each take a spot of their own
        private static readonly HashSet<string> OverAll = new HashSet<string>
        {
            "tomato_sauce", "cream", "curry_spices", "gochujang", "miso", "thai_curry_paste", "coconut_milk", "peanut_sauce", "tahini",
            "zaatar_cheese", "panko", "viet_herbs", "thai_herbs", "sweet_sour"
        };
        private static readonly float[] SpotX = { -19f, 19f, 0f }, SpotY = { 6f, 7f, -12f };

        /// <summary>
        /// Step 12.5: your own dish as it is made: the base, the main on it, then the extras. Square, sized like any dish picture.
        /// Each layer is named after its picture, so the kitchen bench can tell which one is new.
        /// </summary>
        public static VisualElement OwnPlate(OwnDishDraft d)
        {
            VisualElement plate = El("pic", "pic-tile", "own-plate");
            if (d.Base == null)
            {
                VisualElement disc = PlateLayer("empty", null, "own-disc");
                disc.Add(PlateLayer("well", null, "own-disc-well"));
                plate.Add(disc);
            }
            else if (HasPic(FoodArt("b", d.Base))) plate.Add(PlateLayer("b_" + d.Base, FoodArt("b", d.Base)));
            else
            {
                VisualElement old = OwnDishPic(d.Base);
                old.name = "b_" + d.Base;
                old.AddToClassList("own-layer");
                plate.Add(old);
            }
            if (d.Main != null) plate.Add(PlateLayer("t_" + d.Main, FoodArt("t", d.Main)));
            int over = 0, spot = 0;
            if (d.Extras == null) return plate;
            foreach (string e in d.Extras)
            {
                if (!OverAll.Contains(e)) continue;
                VisualElement layer = PlateLayer("t_" + e, FoodArt("t", e));
                layer.style.left = Length.Percent(3f * over++);
                plate.Add(layer);
            }
            foreach (string e in d.Extras)
            {
                if (OverAll.Contains(e)) continue;
                VisualElement layer = PlateLayer("t_" + e, FoodArt("t", e));
                layer.style.left = Length.Percent(SpotX[spot % 3]);
                layer.style.top = Length.Percent(SpotY[spot++ % 3]);
                plate.Add(layer);
            }
            return plate;
        }

        private static VisualElement PlateLayer(string key, string picture, string cls = "own-layer")
        {
            VisualElement e = El(cls);
            e.name = key;
            e.pickingMode = PickingMode.Ignore;
            Texture2D t = picture != null ? PicTexture(picture) : null;
            if (t != null) e.style.backgroundImage = new StyleBackground(t);
            return e;
        }

        /// <summary>The picture of a dish of your own: the shape of its base.</summary>
        public static VisualElement OwnDishPic(string baseId)
        {
            string b = (baseId ?? "").ToLowerInvariant(), shape = "wrap";
            if (b.Contains("noodle") || b.Contains("ramen") || b.Contains("spaghetti") || b.Contains("pasta")) shape = "noodles";
            else if (b.Contains("rice") || b.Contains("basmati")) shape = "rice";
            else if (b.Contains("pizza") || b == Catalog.Dough) shape = "pizza";
            else if (b.Contains("bao") || b.Contains("bun")) shape = "bao";
            else if (b.Contains("baguette")) shape = "baguette";
            else if (b.Contains("tortilla")) shape = "tortilla";
            else if (b.Contains("naan")) shape = "naan";
            return Pic("dish_own_" + shape, "gold", "fork");
        }

        // ------------------------------------------------------------------ detail card parts

        /// <summary>The big picture at the top of a detail card.</summary>
        public static VisualElement Hero(VisualElement picture)
        {
            VisualElement h = El("hero");
            h.Add(picture);
            return h;
        }

        /// <summary>Three number boxes (label over value), kept up to date when a context is given.</summary>
        public static VisualElement Big3(UiCtx c, params (string label, Func<string> value)[] boxes)
        {
            VisualElement r = Row("big3");
            for (int i = 0; i < boxes.Length; i++)
            {
                VisualElement box = Col("big3-box");
                box.Add(Text(boxes[i].label, "big3-key"));
                Label v = TitleText(boxes[i].value(), "big3-val");
                if (c != null) c.Text(v, boxes[i].value);
                box.Add(v);
                r.Add(box);
            }
            return r;
        }

        public static VisualElement Tip(string text)
        {
            VisualElement r = Row("tip");
            r.Add(Icon("bulb"));
            r.Add(Text(text, "tip-text", "t-wrap"));
            return r;
        }

        /// <summary>The plain sentence that opens a card.</summary>
        public static Label Lead(string text) { return Text(text, "lead", "t-wrap"); }

        /// <summary>Greys the button while reason() gives a text, and shows that text under it.</summary>
        public static VisualElement Why(UiCtx c, Button button, Func<string> reason)
        {
            VisualElement w = Col("why-wrap");
            w.Add(button);
            Label l = Text("", "why", "t-wrap");
            w.Add(l);
            c.Add(() =>
            {
                string s = reason();
                button.SetEnabled(s == null);
                Show(l, s != null);
                if (l.text != (s ?? "")) l.text = s ?? "";
            });
            return w;
        }

        // ------------------------------------------------------------------ formatting

        public static string Money(double v) { return Wallet.Money(v); }

        public static string Signed(double v) { return (v >= 0 ? "+" : "-") + Wallet.Money(Math.Abs(v)); }

        public static string Pct(double v) { return Mathf.RoundToInt((float)(v * 100.0)) + "%"; }

        public static string StarsText(double q) { return q.ToString("0.0") + " stars"; }
    }
}
