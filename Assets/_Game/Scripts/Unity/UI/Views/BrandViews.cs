using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 6.10: Build > Style > My brand: the name, logo and colours of your business. Looks only; every rule is the game's (Simulation.Brand2.cs).
    // The left side (chips) edits a draft, the card beside shows it. The draft is kept while the game runs.
    public static partial class GameWindows
    {
        public const string BrandTab = "brand";
        private const string BrandCardKey = "style/brand";

        private static int _bGame = -1;
        private static int _bChip, _bContent, _bGroup, _bView;     // content: 0 picture, 1 letters, 2 both
        private static string _bName = "", _bShape, _bPicture, _bLetters = "", _bMain, _bSecond, _bBoard;
        private static bool _bTyped;                               // the player wrote the letters, so the initials stay out
        private static readonly HashSet<string> _bOff = new HashSet<string>();
        private static readonly System.Random _bDice = new System.Random();   // Surprise me: never the game's dice

        private static string _stageKey;
        private static string _waitKey;
        private static float _waitFrom;
        private static Texture _stageTex;

        private static readonly string[] BrandChips = { "1. Name and logo", "2. Colours", "3. Where it shows" };
        private static readonly string[] BrandContents = { "Picture", "Letters", "Both" };
        private static readonly string[] BrandViewNames = { "Shop", "Truck", "Team", "Cup and bag" };

        // ------------------------------------------------------------------ the draft

        /// <summary>Another game loaded: start from its brand. With a brand in use the switches work at once, so the draft follows them.</summary>
        private static void BrandSync()
        {
            if (_bGame != _ui.Runner.Generation)
            {
                _bGame = _ui.Runner.Generation;
                _bChip = _bView = _bGroup = 0;
                _bPicture = "fork-knife";
                _bLetters = "";
                BrandLoad(Sim.Brand);
            }
            else if (Sim.Brand.Set && !_bOff.SetEquals(Sim.Brand.Off))
            {
                _bOff.Clear();
                _bOff.UnionWith(Sim.Brand.Off);
            }
        }

        private static void BrandLoad(BrandState b)
        {
            _bName = b.Name; _bShape = b.Shape; _bMain = b.Main; _bSecond = b.Second; _bBoard = b.Board;
            _bContent = b.Picture.Length == 0 ? 1 : b.Letters.Length == 0 ? 0 : 2;
            if (b.Picture.Length > 0) _bPicture = b.Picture;
            if (b.Letters.Length > 0) _bLetters = b.Letters;
            _bTyped = b.Letters.Length > 0 && b.Letters != BrandCatalog.FirstLetters(b.Name);
            _bGroup = Math.Max(0, Array.FindIndex(BrandCatalog.Groups, g => Array.IndexOf(g.Pictures, _bPicture) >= 0));
            _bOff.Clear();
            _bOff.UnionWith(b.Off);
        }

        private static string BrandLetters()
        {
            string typed = _bTyped ? BrandCatalog.CleanLetters(_bLetters) : "";
            return typed.Length > 0 ? typed : BrandCatalog.FirstLetters(BrandCatalog.CleanName(_bName));
        }

        private static BrandState BrandDraft()
        {
            BrandState d = new BrandState
            {
                Name = BrandCatalog.CleanName(_bName), Shape = _bShape, Picture = _bContent == 1 && BrandLetters().Length > 0 ? "" : _bPicture,   // "!!" has no letters to show
                Letters = _bContent == 0 ? "" : BrandLetters(), Main = _bMain, Second = _bSecond, Board = _bBoard
            };
            d.Off.UnionWith(_bOff);
            return d;
        }

        private static bool BrandChanged() { BrandSync(); return !BrandDraft().SameAs(Sim.Brand); }

        private static string BrandTabTitle() { return Sim != null && BrandChanged() ? "My brand \u00b7 Not used yet" : "My brand"; }

        private static string SigBrand()
        {
            BrandSync();
            return _bGame + "|" + _bChip + "|" + _bContent + "|" + _bGroup + "|" + Sim.Brand.Set;
        }

        /// <summary>The "Needs you" button.</summary>
        public static void OpenBrand(UiRoot ui)
        {
            ui.Runner.CloseBrandInvite();
            ui.Windows.Open(StyleWin, BrandTab);
        }

        /// <summary>Every frame: the live picture goes when the screen does.</summary>
        public static void TickBrand(UiRoot ui)
        {
            if (_stageKey == null || (ui.Windows.OpenId == BuildWin && ui.Windows.TabId == BrandTab && _bGame == ui.Runner.Generation)) return;
            BrandStage.Close();
            _stageKey = null;
            _stageTex = null;
        }

        // ------------------------------------------------------------------ small parts

        private static void SetBackground(VisualElement e, Texture t)
        {
            Texture2D pic = t as Texture2D;
            if (e.userData == (object)t) return;
            e.userData = t;
            e.style.backgroundImage = pic != null ? new StyleBackground(pic) : new StyleBackground(StyleKeyword.None);
        }

        /// <summary>A logo, asked for again at every refresh (BrandArt may drop pictures nobody asks for).</summary>
        private static VisualElement BrandLogo(UiCtx c, Func<BrandState> brand, string cls)
        {
            VisualElement e = Ui.El("brand-logo", cls);
            e.pickingMode = PickingMode.Ignore;
            Action update = () => SetBackground(e, BrandArt.Logo(brand()));
            update();
            c.Add(update);
            return e;
        }

        private static Button BrandTile(Action click, params string[] classes)
        {
            Button b = new Button();
            for (int i = 0; i < classes.Length; i++) b.AddToClassList(classes[i]);
            b.text = "";
            b.clicked += () => { Ui.Click(); click(); UiRoot.MarkDirty(); };
            return b;
        }

        private static Label BrandTileName(string text)
        {
            Label l = Ui.Bold(Ui.Text(text, "brand-tile-name"));
            l.pickingMode = PickingMode.Ignore;
            return l;
        }

        private static VisualElement BrandSection(VisualElement root, string title, string note = null)
        {
            VisualElement sec = Ui.El("brand-sec");
            VisualElement head = Ui.Row("brand-head");
            head.Add(Ui.TitleText(title, "brand-h"));
            if (note != null) head.Add(Ui.Text(note, "brand-note"));
            sec.Add(head);
            root.Add(sec);
            return sec;
        }

        // ------------------------------------------------------------------ the left side

        private static void BuildBrand(UiCtx c, VisualElement root)
        {
            BrandSync();
            if (c.Root.Windows.FreshBuild) c.Runner.CloseBrandInvite();
            c.Add(BrandSync);
            VisualElement steps = Ui.Row("brand-steps");
            for (int i = 0; i < BrandChips.Length; i++)
            {
                int k = i;
                Button b = BrandTile(() => _bChip = k, "chip-btn");
                b.text = BrandChips[i];
                c.Class(b, "on", () => _bChip == k);
                steps.Add(b);
            }
            root.Add(steps);
            if (_bChip == 0) { BuildBrandName(c, root); BuildBrandLogo(c, root); }
            else if (_bChip == 1) BuildBrandColours(c, root);
            else BuildBrandWhere(c, root);
            c.Root.Windows.ShowDetail(BrandCardKey, BuildBrandCard);
        }

        private static void BuildBrandName(UiCtx c, VisualElement root)
        {
            VisualElement sec = BrandSection(root, "Name", "Goes on your sign, truck and in the paper");
            VisualElement wrap = Ui.El("brand-input");
            TextField box = null;
            box = OwnTextField(c, _bName, v =>
            {
                StringBuilder ok = new StringBuilder();
                foreach (char ch in v) if (BrandCatalog.NameChar(ch) || ch == '\u2019') ok.Append(ch == '\u2019' ? '\'' : ch);
                _bName = ok.ToString();
                if (_bName != v) box.SetValueWithoutNotify(_bName);
            });
            box.maxLength = BrandCatalog.NameMax;
            box.AddToClassList("brand-name");
            Ui.Title(box);
            c.Add(() => { if (box.value != _bName) box.SetValueWithoutNotify(_bName); });
            wrap.Add(box);
            Label count = Ui.Text("", "brand-count", "t-small", "t-soft");
            count.pickingMode = PickingMode.Ignore;
            c.Text(count, () => _bName.Length + " of " + BrandCatalog.NameMax);
            wrap.Add(count);
            sec.Add(wrap);
        }

        private static void BuildBrandLogo(UiCtx c, VisualElement root)
        {
            VisualElement shapes = BrandSection(root, "Logo shape");
            VisualElement row = Ui.Row("brand-shapes");
            foreach (string s in BrandCatalog.Shapes)
            {
                string shape = s;
                Button b = BrandTile(() => _bShape = shape, "brand-tile", "brand-shape");
                b.Add(BrandLogo(c, () => { BrandState d = BrandDraft(); d.Shape = shape; return d; }, "brand-logo-tile"));
                b.Add(BrandTileName(char.ToUpperInvariant(shape[0]) + shape.Substring(1)));
                c.Class(b, "on", () => _bShape == shape);
                row.Add(b);
            }
            shapes.Add(row);

            VisualElement on = Ui.El("brand-sec");
            VisualElement head = Ui.Row("brand-head");
            head.Add(Ui.TitleText("What's on it", "brand-h"));
            head.Add(Ui.Spacer());
            if (_bContent != 0) head.Add(BrandLettersBox(c));
            head.Add(Ui.Segmented(c, BrandContents, k => _bContent == k, k => _bContent = k, true));
            on.Add(head);
            root.Add(on);
            if (_bContent == 1)
            {
                on.Add(Ui.Text("Up to 3 letters or digits. Leave the box empty to use the first letters of your name.", "t-small", "t-soft", "t-wrap"));
                return;
            }

            VisualElement groups = Ui.Row("brand-groups");
            for (int i = 0; i < BrandCatalog.Groups.Length; i++)
            {
                int k = i;
                Button b = BrandTile(() => _bGroup = k, "chip-btn");
                b.text = BrandCatalog.Groups[i].Name + " " + BrandCatalog.Groups[i].Pictures.Length;
                c.Class(b, "on", () => _bGroup == k);
                groups.Add(b);
            }
            on.Add(groups);
            VisualElement grid = Ui.Row("wrap", "brand-grid");
            foreach (string id in BrandCatalog.Groups[_bGroup].Pictures)
            {
                string picture = id;
                Button b = BrandTile(() => _bPicture = picture, "brand-tile", "brand-pic");
                VisualElement img = Ui.El("brand-symbol");
                img.pickingMode = PickingMode.Ignore;
                SetBackground(img, BrandArt.Picture(picture));
                b.Add(img);
                Tooltip.Add(b, picture.Replace('-', ' '));
                c.Class(b, "on", () => _bPicture == picture);
                grid.Add(b);
            }
            on.Add(grid);
        }

        private static VisualElement BrandLettersBox(UiCtx c)
        {
            VisualElement wrap = Ui.Row("brand-letters-wrap");
            wrap.Add(Ui.Text("Letters", "t-small", "t-soft"));
            TextField box = null;
            box = OwnTextField(c, _bTyped ? _bLetters : BrandLetters(), v =>
            {
                _bLetters = BrandCatalog.CleanLetters(v);
                _bTyped = true;
                if (_bLetters != v) box.SetValueWithoutNotify(_bLetters);
            });
            box.maxLength = BrandCatalog.LettersMax;
            box.AddToClassList("brand-letters");
            Ui.Title(box);
            box.RegisterCallback<FocusOutEvent>(ev => { if (_bLetters.Length == 0) _bTyped = false; });
            c.Add(() => { string want = _bTyped ? _bLetters : BrandLetters(); if (box.value != want) box.SetValueWithoutNotify(want); });
            wrap.Add(box);
            return wrap;
        }

        private static void BuildBrandColours(UiCtx c, VisualElement root)
        {
            VisualElement pairs = BrandSection(root, "Ready-made pairs");
            VisualElement row = Ui.Row("brand-pairs");
            foreach (BrandPair p in BrandCatalog.Pairs)
            {
                BrandPair pair = p;
                Button b = BrandTile(() => { _bMain = pair.Main; _bSecond = pair.Second; }, "brand-tile", "brand-pair");
                VisualElement two = Ui.Row("brand-two");
                two.pickingMode = PickingMode.Ignore;
                VisualElement a = Ui.El("brand-two-main"), s = Ui.El("brand-two-second");
                a.style.backgroundColor = BrandArt.Rgb(BrandCatalog.Main(pair.Main).Rgb);
                s.style.backgroundColor = BrandArt.Rgb(BrandCatalog.Second(pair.Second).Rgb);
                two.Add(a);
                two.Add(s);
                b.Add(two);
                b.Add(BrandTileName(pair.Name));
                c.Class(b, "on", () => _bMain == pair.Main && _bSecond == pair.Second);
                row.Add(b);
            }
            pairs.Add(row);

            VisualElement cols = Ui.Row("brand-colour-cols");
            cols.Add(BrandSwatches(c, "Main colour", BrandCatalog.Mains, () => _bMain, id => _bMain = id, "brand-check-light"));
            cols.Add(BrandSwatches(c, "Second colour", BrandCatalog.Seconds, () => _bSecond, id => _bSecond = id, "brand-check-dark"));
            root.Add(cols);
        }

        private static VisualElement BrandSwatches(UiCtx c, string title, BrandColor[] colours, Func<string> picked, Action<string> pick, string check)
        {
            VisualElement box = Ui.El("brand-sec", "brand-colour-col");
            VisualElement head = Ui.Row("brand-head");
            head.Add(Ui.TitleText(title, "brand-h"));
            Label name = Ui.Text("", "brand-note");
            c.Text(name, () => Array.Find(colours, x => x.Id == picked())?.Name ?? "");
            head.Add(name);
            box.Add(head);
            VisualElement grid = Ui.Row("wrap");
            foreach (BrandColor k in colours)
            {
                BrandColor colour = k;
                Button b = BrandTile(() => pick(colour.Id), "brand-swatch");
                b.style.backgroundColor = BrandArt.Rgb(colour.Rgb);
                VisualElement tick = Ui.Icon("check", check);
                c.Visible(tick, () => picked() == colour.Id);
                b.Add(tick);
                Tooltip.Add(b, colour.Name);
                c.Class(b, "on", () => picked() == colour.Id);
                grid.Add(b);
            }
            box.Add(grid);
            return box;
        }

        private static void BuildBrandWhere(UiCtx c, VisualElement root)
        {
            VisualElement sec = BrandSection(root, "Use my brand on", "Switch one off to go back to what you picked before");
            VisualElement grid = Ui.Row("wrap", "brand-places");
            BrandPlace(c, grid, BrandCatalog.Sign, "Shop sign", () => "Your name and logo over the door");
            BrandPlace(c, grid, BrandCatalog.Awning, "Awning", () => "Now: " + StyleCatalog.Get(c.Sim.Style.Awning.Id).Name);
            BrandPlace(c, grid, BrandCatalog.Uniforms, "Uniforms", () => "Keeps the outfit, changes its colours");
            BrandPlace(c, grid, BrandCatalog.Truck, "Food truck", () => "Now: " + StyleCatalog.Get(c.Sim.Style.Truck.Id).Name);
            BrandPlace(c, grid, BrandCatalog.Cups, "Cups, bags and boxes", () => "Logo and colours");
            BrandPlace(c, grid, BrandCatalog.MenuBoard, "Menu board", () => "Logo on top");
            sec.Add(grid);

            VisualElement boards = BrandSection(root, "Menu board");
            VisualElement row = Ui.Row("brand-boards");
            string[] names = { "Chalkboard", "Paper", "Wood", "Light box" };
            for (int i = 0; i < BrandCatalog.Boards.Length; i++)
            {
                string id = BrandCatalog.Boards[i];
                Button b = BrandTile(() => _bBoard = id, "brand-tile", "brand-board");
                VisualElement face = Ui.El("brand-face");
                face.pickingMode = PickingMode.Ignore;
                face.style.backgroundColor = BrandArt.Rgb(id == BrandCatalog.Chalk ? 0x2E3A3A : id == BrandCatalog.Paper ? 0xFFF8E8 : id == BrandCatalog.Wood ? 0xA8703F : 0xFFFFFF);
                face.Add(BrandLogo(c, BrandDraft, "brand-logo-board"));
                VisualElement one = Ui.El("brand-line"), two = Ui.El("brand-line", "short");
                Action paint = () =>
                {
                    Color ink = id == BrandCatalog.Paper ? BrandArt.Ink : id == BrandCatalog.Lightbox ? BrandArt.Main(BrandDraft()) : BrandArt.Cream;
                    one.style.backgroundColor = ink;
                    two.style.backgroundColor = ink;
                };
                paint();
                c.Add(paint);
                face.Add(one);
                face.Add(two);
                b.Add(face);
                b.Add(BrandTileName(names[i]));
                c.Class(b, "on", () => _bBoard == id);
                row.Add(b);
            }
            boards.Add(row);
        }

        private static void BrandPlace(UiCtx c, VisualElement grid, string place, string title, Func<string> line)
        {
            VisualElement row = Ui.Row("brand-place");
            VisualElement col = Ui.Col("grow");
            col.Add(Ui.Bold(Ui.Text(title, "t-wrap")));
            Label sub = Ui.Text(line(), "brand-note", "t-wrap");
            c.Text(sub, line);
            col.Add(sub);
            row.Add(col);
            row.Add(Ui.Switch(c, "", () => !_bOff.Contains(place), () =>
            {
                bool on = _bOff.Contains(place);
                if (on) _bOff.Remove(place); else _bOff.Add(place);
                if (c.Sim.Brand.Set) c.Runner.SetBrandUse(place, on);   // in use: it changes at once
            }));
            grid.Add(row);
        }

        // ------------------------------------------------------------------ the card beside

        private static void BuildBrandCard(UiCtx c, VisualElement root)
        {
            // the card does not scroll: the picture takes whatever height is left
            ScrollView scroll = root.GetFirstAncestorOfType<ScrollView>();
            VisualElement card = scroll.parent;
            scroll.style.display = DisplayStyle.None;
            c.Add(BrandSync);

            VisualElement head = Ui.Row("brand-card-head");
            head.Add(Ui.TitleText("How it looks", "brand-card-title"));
            head.Add(Ui.Spacer());
            head.Add(Ui.Segmented(c, BrandViewNames, k => _bView == k, k => _bView = k, true));
            card.Add(head);
            card.Add(BrandPreview(c));

            VisualElement line = Ui.Row("brand-who");
            line.Add(BrandLogo(c, BrandDraft, "brand-logo-big"));
            VisualElement col = Ui.Col("grow");
            Label name = Ui.TitleText("", "brand-who-name", "t-wrap");
            c.Text(name, () => _bName.Trim().Length > 0 ? BrandDraft().Name : "No name yet");
            c.Add(() => name.style.color = BrandArt.Main(BrandDraft()));
            col.Add(name);
            col.Add(Ui.Text("Free to change, any time. Looks only: it doesn't change guests or money.", "t-small", "t-soft", "t-wrap"));
            line.Add(col);
            card.Add(line);

            VisualElement buttons = Ui.Row("brand-buttons");
            Button surprise = Ui.Btn("Surprise me", BrandSurprise, "", "star");
            Tooltip.Add(surprise, "A random logo, colours and menu board. Your name stays.");
            buttons.Add(surprise);
            Button undo = Ui.Btn("Undo", () => BrandLoad(c.Sim.Brand), "", "back");
            Tooltip.Add(undo, "Back to the brand in use.");
            c.Enabled(undo, BrandChanged);
            buttons.Add(undo);
            Button use = Ui.Btn("Use this brand", () =>
            {
                if (!c.Runner.UseBrand(BrandDraft())) return;
                BrandLoad(c.Sim.Brand);
                c.Runner.AddToast(c.Sim.BrandName + " is now your brand.");
            }, "primary", "check");
            VisualElement why = Ui.Col("brand-use");
            why.Add(use);
            Label reason = Ui.Text("", "why", "t-wrap");
            why.Add(reason);
            c.Add(() =>
            {
                BrandState d = BrandDraft();
                bool used = c.Sim.Brand.Set && d.SameAs(c.Sim.Brand);
                string no = c.Sim.BrandBlockReason(d);
                use.SetEnabled(!used && no == null);
                Ui.SetBtnText(use, used ? "In use" : "Use this brand");
                reason.text = no ?? "";
                Ui.Show(reason, no != null);
            });
            buttons.Add(why);
            card.Add(buttons);
        }

        private static void BrandSurprise()
        {
            BrandPair pair = BrandCatalog.Pairs[_bDice.Next(BrandCatalog.Pairs.Length)];
            _bMain = pair.Main;
            _bSecond = pair.Second;
            _bShape = BrandCatalog.Shapes[_bDice.Next(BrandCatalog.Shapes.Length)];
            _bBoard = BrandCatalog.Boards[_bDice.Next(BrandCatalog.Boards.Length)];
            _bGroup = _bDice.Next(BrandCatalog.Groups.Length);
            string[] pictures = BrandCatalog.Groups[_bGroup].Pictures;
            _bPicture = pictures[_bDice.Next(pictures.Length)];
            _bContent = BrandLetters().Length > 0 && _bDice.Next(4) == 0 ? 2 : 0;
        }

        /// <summary>The live picture from BrandStage; while it has none, a flat one: the sign over a striped awning.</summary>
        private static VisualElement BrandPreview(UiCtx c)
        {
            VisualElement shot = Ui.El("brand-shot");
            VisualElement flat = Ui.El("brand-flat");
            VisualElement sign = Ui.Row("brand-sign");
            sign.Add(BrandLogo(c, BrandDraft, "brand-logo-sign"));
            Label name = Ui.TitleText("", "brand-sign-name");
            sign.Add(name);
            flat.Add(sign);
            VisualElement awning = Ui.Row("brand-awning"), edge = Ui.Row("brand-scallops");
            for (int i = 0; i < 13; i++)
            {
                awning.Add(Ui.El("brand-stripe"));
                edge.Add(Ui.El("brand-scallop"));
            }
            flat.Add(awning);
            flat.Add(edge);
            shot.Add(flat);
            Action update = () =>
            {
                BrandState d = BrandDraft();
                string key = _bView + "|" + d.Name + "|" + d.Shape + "|" + d.Picture + "|" + d.Letters + "|" + d.Main + "|" + d.Second + "|" + d.Board + "|"
                    + string.Join(",", Array.FindAll(BrandCatalog.Places, d.Off.Contains));
                if (key != _waitKey) { _waitKey = key; _waitFrom = Time.realtimeSinceStartup; }
                // while typing, the picture is made again after a short stop, not for every letter
                if (key != _stageKey && (_stageTex == null || !c.Root.TextFocused || Time.realtimeSinceStartup - _waitFrom > 0.35f))
                {
                    _stageKey = key;
                    _stageTex = BrandStage.Show(d, _bView);
                }
                SetBackground(shot, _stageTex);
                Ui.Show(flat, _stageTex == null);
                if (_stageTex != null) return;
                Color main = BrandArt.Main(d), cream = BrandArt.Cream;
                sign.style.borderTopColor = sign.style.borderBottomColor = sign.style.borderLeftColor = sign.style.borderRightColor = main;
                name.text = d.Name.Length > 0 ? d.Name : "Your name";
                name.style.color = d.Name.Length > 0 ? main : BrandArt.Rgb(0xC9B8A8);
                for (int i = 0; i < awning.childCount; i++)
                    awning[i].style.backgroundColor = edge[i].style.backgroundColor = i % 2 == 0 ? main : cream;
            };
            update();
            c.Add(update);
            return shot;
        }
    }
}
