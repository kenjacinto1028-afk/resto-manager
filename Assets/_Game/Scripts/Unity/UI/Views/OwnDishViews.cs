using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 6.14: Food > My dishes. Your dishes on top, the kitchen bench below, the plate (or one dish) in the card beside. Every rule is the game's
    // (Simulation.OwnDish.cs): this file only shows what it says.
    public static partial class GameWindows
    {
        // what is on the bench (kept while the game runs, so leaving the tab loses nothing)
        private static int _ownGame = -1;
        private static OwnDishDraft _ownDraft;
        private static string _ownName = "";
        private static bool _ownTyped;          // the player wrote a name, so the suggestion stays out
        private static int _ownStep;            // 0 cuisine, 1 base, 2 main, 3 extras, 4 cooking
        private static string _ownTaste;        // the taste filter over mains and extras, null = all
        private static readonly List<string> _ownLayers = new List<string>();   // what the plate showed last, so only a new part drops in
        private static readonly string[] OwnStepNames = { "Cuisine", "Base", "Main", "Extras", "Cooking" };
        private static readonly string[] OwnTastes = { "rich", "fresh", "spicy", "sour", "sweet", "savoury", "creamy" };
        // one well known dish stands for each cuisine
        private static readonly Dictionary<string, string> OwnCuisineDish = new Dictionary<string, string>
        {
            { "italian", "margherita" }, { "mexican", "tacos" }, { "filipino", "adobo" }, { "chinese", "dim_sum" }, { "korean", "bibimbap" },
            { "indian", "butter_chicken" }, { "japanese", "shoyu_ramen" }, { "pub", "fish_chips" }, { "thai", "pad_thai" }, { "vietnamese", "pho" },
            { "mideast", "falafel_wrap" }, { "cafe", "pancakes" }
        };
        private static string _ownEdit, _ownRename, _ownRemove;   // dish id being changed, renamed or asked about
        private static string _ownRenameText = "";

        private static void OwnFreshBench()
        {
            _ownDraft = new OwnDishDraft { Cuisine = OwnDishCatalog.Cuisines[0] };
            _ownName = "";
            _ownTyped = false;
            _ownEdit = null;
            _ownStep = 0;
            _ownTaste = null;
            _ownLayers.Clear();
        }

        /// <summary>Another game loaded: start again. A dish that is gone is no longer changed or renamed.</summary>
        private static void OwnSync()
        {
            if (_ownDraft == null || _ownGame != _ui.Runner.Generation)
            {
                _ownGame = _ui.Runner.Generation;
                _ownRename = _ownRemove = null;
                OwnFreshBench();
            }
            if (_ownEdit != null && Sim.FindOwnDish(_ownEdit) == null) OwnFreshBench();
            if (_ownRename != null && Sim.FindOwnDish(_ownRename) == null) _ownRename = null;
            if (_ownRemove != null && Sim.FindOwnDish(_ownRemove) == null) _ownRemove = null;
        }

        /// <summary>Only what changes the shape: never the typed name or the picked parts (a rebuild would drop the keyboard).</summary>
        private static string SigOwnDishes()
        {
            OwnSync();
            string s = _ownGame + "|" + Sim.OwnBenchBlockReason() + "|" + Sim.OwnDishSlots + "|" + _ownEdit + "|" + _ownRename + "|" + _ownRemove + "|" + _ownStep + "|" + _ownTaste;
            foreach (OwnDish d in Sim.OwnDishes) s += "|" + d.Id + d.Recipe.Key();   // a new recipe is a new picture
            return s;
        }

        private const string OwnPlateKey = "own/bench";
        private static string OwnDishKey(string id) { return "own/dish/" + id; }

        private static void BuildOwnDishes(UiCtx c, VisualElement root)
        {
            OwnSync();
            BuildOwnCards(c, root);
            BuildOwnBench(c, root);
            if (c.Root.Windows.FreshBuild && c.Sim.OwnBenchBlockReason() == null) OwnShowPlate(c);
        }

        private static void OwnShowPlate(UiCtx c)
        {
            c.Root.Windows.ShowDetail(OwnPlateKey, BuildOwnPlate, () => Sim.OwnBenchBlockReason() == null);
        }

        private static void OwnShowDish(UiCtx c, string id)
        {
            c.Root.Windows.ShowDetail(OwnDishKey(id), (dc, root) => BuildOwnDish(dc, root, id), () => Sim.FindOwnDish(id) != null);
        }

        // ------------------------------------------------------------------ your dishes

        private static void BuildOwnCards(UiCtx c, VisualElement root)
        {
            Label heading = Ui.SectionTitle("Your dishes");
            heading.AddToClassList("own-heading");
            root.Add(heading);
            VisualElement row = Ui.El("own-places");
            int made = 0;
            foreach (OwnDish d in c.Sim.OwnDishes) { row.Add(OwnCard(c, d.Id)); made++; }
            for (int i = made; i < c.Sim.OwnDishSlots; i++)
            {
                Button free = OwnPlace(() =>
                {
                    if (c.Sim.OwnBenchBlockReason() != null) return;
                    if (_ownEdit != null) OwnFreshBench();
                    OwnShowPlate(c);
                }, Ui.Pic("dish_any_food", "gold", "plus"), "Free place", "Cook a new dish");
                row.Add(free);
            }
            for (int i = c.Sim.OwnDishSlots; i < c.Sim.OwnDishPlaces; i++)
            {
                Button locked = OwnPlace(null, Ui.Pic("lock", "none", "lock"), "Locked", "Finish Chapter " + c.Sim.OwnDishSlotChapter(i));
                locked.SetEnabled(false);
                row.Add(locked);
            }
            root.Add(row);
        }

        /// <summary>One small card of the row: picture, name and up to a few short lines.</summary>
        private static Button OwnPlace(Action click, VisualElement pic, string name, string line)
        {
            Button b = Ui.Btn(null, click);
            b.AddToClassList("own-place");
            b.Add(pic);
            VisualElement col = Ui.Col("own-place-text");
            col.Add(Ui.BoldText(name, "own-place-name"));
            if (line != null) col.Add(Ui.Text(line, "tbl-sub", "t-wrap"));
            b.Add(col);
            return b;
        }

        private static Button OwnCard(UiCtx c, string id)
        {
            OwnDish first = c.Sim.FindOwnDish(id);
            Button b = OwnPlace(() =>
            {
                _ownRename = _ownRemove = null;
                OwnShowDish(c, id);
            }, Ui.OwnPlate(first.Recipe), first.Name, null);
            VisualElement col = b.Q(className: "own-place-text");
            Label taste = Ui.Text("", "tbl-sub", "t-wrap");
            c.Text(taste, () => { OwnDish d = c.Sim.FindOwnDish(id); return d == null ? "" : OwnDishCatalog.Word(d.Score) + ", taste " + d.Score; });
            col.Add(taste);
            Label stars = Ui.Text("", "tbl-sub", "t-wrap");
            c.Text(stars, () =>
            {
                OwnDish d = c.Sim.FindOwnDish(id);
                if (d == null) return "";
                if (!c.Sim.OwnsItem(id)) return "Not sold here";
                if (c.Sim.SwitchedOff(id)) return "Off menu";
                string s = c.Sim.OwnDishStarsText(d);
                return s.Length == 0 ? "No ratings yet" : "Stars " + s;
            });
            col.Add(stars);
            c.Class(b, "sel", () => c.Root.Windows.DetailKey == OwnDishKey(id));
            return b;
        }

        // ------------------------------------------------------------------ one dish (the card beside)

        /// <summary>Buttons that stay in sight: under the scrolling part of the card.</summary>
        private static VisualElement OwnFoot(VisualElement root)
        {
            VisualElement foot = Ui.Col("own-foot");
            ScrollView scroll = root.GetFirstAncestorOfType<ScrollView>();
            if (scroll != null && scroll.parent != null) scroll.parent.Add(foot);
            else root.Add(foot);
            return foot;
        }

        private static VisualElement OwnHero(VisualElement picture)
        {
            VisualElement h = Ui.Hero(picture);
            h.AddToClassList("own-hero");
            return h;
        }

        /// <summary>The recipe in words, for the plate's tooltip.</summary>
        private static string OwnPlateTip(OwnDishDraft d)
        {
            string parts = OwnRecipeText(d);
            return Catalog.CuisineName(d.Cuisine) + (parts.Length > 0 ? ": " + parts : ". An empty plate.");
        }

        /// <summary>Every taste of the main and the extras, once each, as picture and word.</summary>
        private static void OwnTasteRow(VisualElement row, OwnDishDraft d)
        {
            row.Clear();
            string tags = "";
            OwnPart m = OwnDishCatalog.MainPart(d.Main);
            if (m != null) tags += m.Tags;
            foreach (string e in d.Extras) { OwnPart p = OwnDishCatalog.ExtraPart(e); if (p != null) tags += p.Tags; }
            List<string> words = OwnDishCatalog.TagWords(tags);
            for (int i = 0; i < words.Count; i++)
            {
                if (words.IndexOf(words[i]) != i) continue;
                VisualElement one = Ui.Row("own-taste");
                one.Add(Ui.Pic("food_w_" + words[i]));
                one.Add(Ui.Text(words[i], "t-small"));
                row.Add(one);
            }
        }

        private static void BuildOwnDish(UiCtx c, VisualElement root, string id)
        {
            Func<OwnDish> dish = () => c.Sim.FindOwnDish(id);
            if (dish() == null) return;
            double cost = c.Sim.PreviewOwnDish(dish().Recipe).Cost;

            VisualElement made = OwnHero(Ui.OwnPlate(dish().Recipe));
            made.AddToClassList("own-hero-made");
            Tooltip.Add(made, () => dish() == null ? "" : OwnPlateTip(dish().Recipe));
            root.Add(made);
            VisualElement tastes = Ui.Row("own-tastes");
            OwnTasteRow(tastes, dish().Recipe);
            root.Add(tastes);
            Label name = Ui.TitleText(dish().Name, "detail-title");
            c.Text(name, () => dish() == null ? "" : dish().Name);
            root.Add(name);
            Label taste = Ui.Lead("");
            c.Text(taste, () =>
            {
                OwnDish d = dish();
                return d == null ? "" : Catalog.CuisineName(d.Recipe.Cuisine) + ". " + OwnDishCatalog.Word(d.Score) + ", taste " + d.Score + ".";
            });
            Tooltip.Add(taste, "Taste score out of 100. Better dishes are picked more often, rated higher and have a higher fair price.");
            root.Add(taste);
            Label stars = Ui.Text("", "t-small", "t-wrap");
            c.Text(stars, () =>
            {
                OwnDish d = dish();
                if (d == null) return "";
                string s = c.Sim.OwnDishStarsText(d);
                return (s.Length == 0 ? "No guest ratings yet" : "Stars " + s) + " \u00b7 " + c.Sim.OwnDishSold(d) + " sold";
            });
            Tooltip.Add(stars, "The stars guests gave after eating it, and how many plates were sold in total.");
            root.Add(stars);
            Label away = Ui.Text("", "why", "t-wrap");
            c.Text(away, () =>
            {
                OwnDish d = dish();
                if (d == null || c.Sim.OwnsItem(id)) return "";
                OwnStyleOption style = c.Sim.OwnStyleOptions(d.Recipe).Find(o => o.Id == d.Recipe.Style);
                return "Not sold here. " + ((style == null ? null : style.BlockReason) ?? Simulation.OwnRestaurantText);
            });
            c.Visible(away, () => !c.Sim.OwnsItem(id));
            root.Add(away);

            Func<double> price = () => c.Sim.State.Prices.Get(id);
            VisualElement boxes = Ui.Big3(c,
                ("Costs you", () => Ui.Money(cost)),
                ("Price", () => dish() == null ? "" : Ui.Money(price())),
                ("You keep", () => dish() == null ? "" : Ui.Signed(price() - cost).TrimStart('+')));
            Tooltip.Add(boxes, "Per plate. Costs you: the cheapest listed pack of every part; today's market may be dearer.");
            root.Add(boxes);

            Func<bool> canDown = () => dish() != null && price() > Catalog.Item(id).MinPrice + 1e-9;
            Func<bool> canUp = () => dish() != null && price() < Catalog.Item(id).MaxPrice - 1e-9 && c.Sim.PriceUpBlockReason(price()) == null;
            VisualElement priceRow = LabeledRow("Price", Ui.Stepper(c, () => dish() == null ? "" : Ui.Money(price()),
                () => c.Sim.StepPrice(id, -1), () => c.Sim.StepPrice(id, 1), canDown, canUp, "Cheaper", "Pricier"));
            root.Add(priceRow);
            Label priceWhy = Ui.Text("", "why", "t-wrap");
            c.Text(priceWhy, () => dish() == null ? "" : !canDown() ? "This is the lowest price." : !canUp() ? c.Sim.PriceUpBlockReason(price()) ?? "This is the highest price." : "");
            c.Visible(priceWhy, () => dish() != null && (!canDown() || !canUp()));
            root.Add(priceWhy);
            Label fair = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(fair, () => dish() == null ? "" : "Guests think " + Ui.Money(Catalog.Item(id).DefaultPrice) + " is fair.");
            Tooltip.Add(fair, "What guests think is a fair price. It follows the parts and the taste.");
            root.Add(fair);

            VisualElement onOff = Ui.Switch(c, "On the menu", () => !c.Sim.SwitchedOff(id), () => c.Sim.SetOnMenu(id, c.Sim.SwitchedOff(id)));
            root.Add(Ui.Why(c, (Button)onOff, () => dish() == null ? null : c.Sim.OnMenuBlockReason(id, c.Sim.SwitchedOff(id))));

            VisualElement foot = OwnFoot(root);
            if (_ownRename == id) BuildOwnRename(c, foot, id);
            else if (_ownRemove == id)
            {
                foot.Add(Ui.Text(c.Sim.RemoveOwnDishQuestion(id), "t-small", "t-wrap"));
                foot.Add(Small("No money comes back."));
                Button remove = Ui.Btn("Remove", () =>
                {
                    if (!c.Sim.RemoveOwnDish(id)) return;
                    _ownRemove = null;
                    if (c.Sim.OwnBenchBlockReason() == null) OwnShowPlate(c);
                }, "danger");
                foot.Add(Ui.Why(c, remove, () => c.Sim.RemoveOwnDishBlockReason(id)));
                foot.Add(Ui.Btn("Keep", () => _ownRemove = null));
            }
            else
            {
                if (_ownEdit != id)
                {
                    Button change = Ui.Btn("Change recipe", () =>
                    {
                        OwnDish d = dish();
                        if (d == null) return;
                        _ownEdit = id;
                        _ownDraft = d.Recipe.Copy();
                        _ownTyped = false;
                        _ownStep = 1;
                        _ownTaste = null;
                        _ownLayers.Clear();
                        OwnShowPlate(c);
                    }, "primary");
                    Tooltip.Add(change, "New recipe for this dish (" + Ui.Money(Balance.OwnDish.ChangePrice) + " after a test cook). Name, sales and reviews stay.");
                    foot.Add(Ui.Why(c, change, () => c.Sim.OwnBenchBlockReason()));
                }
                else foot.Add(Ui.Btn("Back to the bench", () => OwnShowPlate(c), "primary"));
                VisualElement acts = Ui.Row("own-pair");
                Button rename = ReasonBtn(c, "Rename", () =>
                {
                    OwnDish d = dish();
                    if (d == null) return;
                    _ownRename = id;
                    _ownRenameText = d.Name;
                }, () => { OwnDish d = dish(); return d == null ? Simulation.OwnGoneText : c.Sim.RenameOwnDishBlockReason(id, d.Name); }, "", "Renaming is free.");
                acts.Add(rename);
                acts.Add(ReasonBtn(c, "Remove", () => _ownRemove = id, () => c.Sim.RemoveOwnDishBlockReason(id), "", "Free this place."));
                foot.Add(acts);
            }
        }

        private static string OwnRecipeText(OwnDishDraft d)
        {
            List<string> parts = new List<string>();
            OwnPart p = OwnDishCatalog.BasePart(d.Base);
            if (p != null) parts.Add(p.Name);
            p = OwnDishCatalog.MainPart(d.Main);
            if (p != null) parts.Add(p.Name);
            foreach (string e in d.Extras) { p = OwnDishCatalog.ExtraPart(e); if (p != null) parts.Add(p.Name); }
            OwnStyle s = OwnDishCatalog.Style(d.Style);
            if (s != null) parts.Add(s.Name);
            return string.Join(" \u00b7 ", parts.ToArray());
        }

        private static void BuildOwnRename(UiCtx c, VisualElement card, string id)
        {
            Action save = () => { if (c.Sim.RenameOwnDish(id, _ownRenameText)) _ownRename = null; UiRoot.MarkDirty(); };
            card.Add(Small("New name"));
            TextField field = OwnTextField(c, _ownRenameText, v => _ownRenameText = v, save);
            field.maxLength = Balance.OwnDish.NameMax;
            card.Add(field);
            card.Add(Ui.Why(c, Ui.Btn("Save name", save, "primary"), () => c.Sim.RenameOwnDishBlockReason(id, _ownRenameText)));
            card.Add(Ui.Btn("Cancel", () => _ownRename = null));
            field.schedule.Execute(() => field.Focus());
        }

        /// <summary>A white text box. Enter or Esc leaves it, so the game gets its keys back.</summary>
        internal static TextField OwnTextField(UiCtx c, string value, Action<string> changed, Action onEnter = null)
        {
            TextField t = new TextField();
            t.AddToClassList("build-name");
            t.SetValueWithoutNotify(value);
            t.RegisterValueChangedCallback(ev => { changed(ev.newValue ?? ""); UiRoot.MarkDirty(); });
            t.RegisterCallback<KeyDownEvent>(ev =>
            {
                bool enter = ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter;
                if (!enter && ev.keyCode != KeyCode.Escape) return;
                t.schedule.Execute(() =>
                {
                    c.Root.DropTextFocus();
                    if (enter && onEnter != null) onEnter();
                });
            }, TrickleDown.TrickleDown);
            return t;
        }

        // ------------------------------------------------------------------ the kitchen bench

        /// <summary>The parts and ways of cooking, read once per refresh.</summary>
        private sealed class OwnBench
        {
            public List<OwnPartOption> Bases, Mains, Extras;
            public List<OwnStyleOption> Styles;
        }

        private static void BuildOwnBench(UiCtx c, VisualElement root)
        {
            VisualElement head = Ui.Row("own-bench-head");
            Label title = Ui.SectionTitle(_ownEdit == null ? "Kitchen bench" : "Kitchen bench: changing " + c.Sim.FindOwnDish(_ownEdit).Name);
            title.AddToClassList("own-bench-title");
            head.Add(title);
            root.Add(head);
            string blocked = c.Sim.OwnBenchBlockReason();
            if (blocked != null)
            {
                VisualElement warn = Ui.Card("card-warn");
                warn.Add(Ui.Text(blocked, "t-wrap"));
                root.Add(warn);
                return;
            }
            Button show = Ui.Btn("Show the plate", () => OwnShowPlate(c), "warm");
            show.AddToClassList("btn-small");
            c.Visible(show, () => c.Root.Windows.DetailKey != OwnPlateKey);
            head.Add(show);

            OwnBench bench = new OwnBench();
            Action read = () =>
            {
                bench.Bases = c.Sim.OwnBaseOptions();
                bench.Mains = c.Sim.OwnMainOptions();
                bench.Extras = c.Sim.OwnExtraOptions();
                bench.Styles = c.Sim.OwnStyleOptions(_ownDraft);
            };
            read();
            c.Add(read);   // first, so every binding below sees fresh numbers

            VisualElement bar = Ui.Row("own-steps");
            for (int i = 0; i < OwnStepNames.Length; i++) bar.Add(OwnStepTab(c, i));
            root.Add(bar);

            if (_ownStep == 2 || _ownStep == 3) OwnFilter(c, root);
            VisualElement tiles = Ui.El("own-tiles");
            root.Add(tiles);
            if (_ownStep == 0)
                foreach (string cuisine in c.Sim.OwnDishCuisines)
                {
                    string id = cuisine, dish;
                    VisualElement pic = OwnCuisineDish.TryGetValue(id, out dish) ? Ui.DishPic(dish) : Ui.Pic("dish_any_food", "gold", "fork");
                    Button tile = OwnTile(c, pic, Catalog.CuisineName(id), () => _ownDraft.Cuisine == id, () => _ownDraft.Cuisine = id,
                        () => null, () => "The cuisine decides which guests want the dish and what it counts for in \"Known as\".", null);
                    tile.AddToClassList("own-tile-cuisine");   // twelve of them: two even rows of six
                    tiles.Add(tile);
                }
            else if (_ownStep == 1)
                for (int i = 0; i < bench.Bases.Count; i++)
                {
                    int at = i;
                    string id = bench.Bases[i].Id;
                    Button tile = OwnPartTile(c, "b", () => bench.Bases[at], () => _ownDraft.Base == id, () => _ownDraft.Base = id, () => bench.Bases[at].BlockReason);
                    tile.AddToClassList("own-tile-base");   // nineteen of them: ten a row keeps it to two rows
                    tiles.Add(tile);
                }
            else if (_ownStep == 2)
                for (int i = 0; i < bench.Mains.Count; i++)
                {
                    int at = i;
                    string id = bench.Mains[i].Id;
                    Button tile = OwnPartTile(c, "i", () => bench.Mains[at], () => _ownDraft.Main == id, () => _ownDraft.Main = id, () => bench.Mains[at].BlockReason);
                    c.Visible(tile, () => _ownDraft.Main == id || OwnHasTaste(bench.Mains[at]));
                    tiles.Add(tile);
                }
            else if (_ownStep == 3)
                for (int i = 0; i < bench.Extras.Count; i++)
                {
                    int at = i;
                    string id = bench.Extras[i].Id;
                    Button tile = OwnPartTile(c, "i", () => bench.Extras[at], () => _ownDraft.Extras.Contains(id),
                        () => { if (!_ownDraft.Extras.Remove(id)) _ownDraft.Extras.Add(id); },
                        () => bench.Extras[at].BlockReason
                            ?? (!_ownDraft.Extras.Contains(id) && _ownDraft.Extras.Count >= Balance.OwnDish.MaxExtras ? Simulation.OwnExtrasText : null));
                    // picked extras stay in sight whatever you filter by
                    c.Visible(tile, () => _ownDraft.Extras.Contains(id) || OwnHasTaste(bench.Extras[at]));
                    tiles.Add(tile);
                }
            else
            {
                for (int i = 0; i < bench.Styles.Count; i++)
                {
                    int at = i;
                    string id = bench.Styles[i].Id;
                    Button tile = OwnTile(c, Ui.Pic("item_m_" + bench.Styles[i].Machine, "gold", "fork"), bench.Styles[i].Name, () => _ownDraft.Style == id, () => _ownDraft.Style = id,
                        () => bench.Styles[at].BlockReason, () => "A way of cooking. It uses that machine in your kitchen.",
                        () => OwnStyleShort(bench.Styles[at].BlockReason));
                    tile.AddToClassList("own-tile-style");   // six of them, wide enough for the reason
                    tiles.Add(tile);
                }
                Label hint = Ui.Text("", "why", "t-wrap");
                c.Text(hint, () => c.Sim.OwnDishMachineHint ?? "");
                c.Visible(hint, () => c.Sim.OwnDishMachineHint != null);
                root.Add(hint);
            }
        }

        /// <summary>The picked part of a step: its picture ("" = nothing yet) and its name.</summary>
        private static string OwnPicked(UiCtx c, int step, out string name)
        {
            OwnDishDraft d = _ownDraft;
            OwnPart part;
            name = "";
            if (step == 0)
            {
                string dish;
                name = Catalog.CuisineName(d.Cuisine);
                return OwnCuisineDish.TryGetValue(d.Cuisine, out dish) ? "dish_" + dish : "dish_any_food";
            }
            if (step == 1) { part = OwnDishCatalog.BasePart(d.Base); if (part == null) return ""; name = part.Name; return Ui.FoodArt("b", d.Base); }
            if (step == 2) { part = OwnDishCatalog.MainPart(d.Main); if (part == null) return ""; name = part.Name; return Ui.FoodArt("i", d.Main); }
            if (step == 3)
            {
                if (d.Extras.Count == 0) return "";
                part = OwnDishCatalog.ExtraPart(d.Extras[d.Extras.Count - 1]);
                name = d.Extras.Count == 1 ? part.Name : d.Extras.Count + " picked";
                return Ui.FoodArt("i", part.Id);
            }
            OwnStyle s = OwnDishCatalog.Style(d.Style);
            if (s == null) return "";
            name = s.Name;
            return "item_m_" + s.Machine;
        }

        /// <summary>One of the five wide tabs: the pick's picture with a tick, or a pale number.</summary>
        private static Button OwnStepTab(UiCtx c, int step)
        {
            Button b = Ui.Btn(null, () => _ownStep = step);
            b.AddToClassList("own-step-tab");
            b.EnableInClassList("on", _ownStep == step);
            VisualElement slot = Ui.El("own-step-pic");
            slot.pickingMode = PickingMode.Ignore;
            b.Add(slot);
            VisualElement words = Ui.Col("own-step-words");
            words.pickingMode = PickingMode.Ignore;
            words.Add(Ui.BoldText(OwnStepNames[step], "own-step-word"));
            Label pick = Ui.Text("", "own-step-pick", "t-wrap");
            words.Add(pick);
            b.Add(words);
            string shown = null;
            Action draw = () =>
            {
                string name, pic = OwnPicked(c, step, out name);
                if (pick.text != name) pick.text = name;
                Ui.Show(pick, name.Length > 0);
                if (pic == shown) return;
                shown = pic;
                slot.Clear();
                if (pic.Length == 0) { slot.Add(Ui.Title(Ui.Text((step + 1).ToString(), "own-step-num"))); return; }
                slot.Add(Ui.Pic(pic, "gold", "fork"));
                VisualElement tick = Ui.El("own-tick", "own-tick-small");
                tick.Add(Ui.Icon("check"));
                slot.Add(tick);
            };
            draw();
            c.Add(draw);
            return b;
        }

        private static void OwnFilter(UiCtx c, VisualElement root)
        {
            VisualElement row = Ui.Row("own-filter");
            for (int i = -1; i < OwnTastes.Length; i++)
            {
                string taste = i < 0 ? null : OwnTastes[i];
                Button b = Ui.Btn(null, () => _ownTaste = taste);
                b.AddToClassList("own-filter-btn");
                b.EnableInClassList("on", _ownTaste == taste);
                if (taste != null) b.Add(Ui.Pic("food_w_" + taste));
                Label l = new Label(taste == null ? "All" : char.ToUpperInvariant(taste[0]) + taste.Substring(1));
                l.AddToClassList("btn-label");
                l.pickingMode = PickingMode.Ignore;
                b.Add(l);
                row.Add(b);
            }
            root.Add(row);
        }

        private static bool OwnHasTaste(OwnPartOption o) { return _ownTaste == null || o.TagWords.Contains(_ownTaste); }

        private static string OwnStyleShort(string reason)
        {
            if (reason == null) return "";
            if (reason == Simulation.OwnDoughText) return "Not for pizza dough";
            if (reason == Simulation.OwnPastryText) return "Not for pastry";
            if (reason == Simulation.OwnCrumbsText) return "Not with breadcrumbs";
            return reason.StartsWith("You need ", StringComparison.Ordinal) ? "Needs " + reason.Substring(9).Replace(" here.", "") : reason;
        }

        /// <summary>A base, main or extra: price and taste pictures, or why not.</summary>
        private static Button OwnPartTile(UiCtx c, string art, Func<OwnPartOption> part, Func<bool> on, Action pick, Func<string> blocked)
        {
            OwnPartOption p = part();
            Button b = OwnTile(c, Ui.Pic(Ui.FoodArt(art, p.Id), "gold", "fork"), p.Name, on, pick, blocked,
                () => Ui.Money(part().Price) + " a portion (the cheapest listed pack). "
                    + (part().TagWords.Count == 0 ? "No taste of its own." : "Tastes " + string.Join(", ", part().TagWords.ToArray()) + "."),
                () => part().BlockReason != null ? "No supplier yet" : "");
            VisualElement foot = b.Q(className: "own-tile-foot");
            Label price = Ui.Text("", "own-tile-price");
            price.pickingMode = PickingMode.Ignore;
            c.Text(price, () => Ui.Money(part().Price));
            c.Visible(price, () => part().BlockReason == null);
            foot.Add(price);
            foreach (string word in p.TagWords)
            {
                VisualElement taste = Ui.Pic("food_w_" + word);
                taste.AddToClassList("own-tile-taste");
                taste.pickingMode = PickingMode.Ignore;
                c.Visible(taste, () => part().BlockReason == null);
                foot.Add(taste);
            }
            return b;
        }

        /// <summary>
        /// One tile: picture, name and a foot line; gold with a tick when picked, greyed when it cannot be picked. A pick shows the plate,
        /// and a cuisine, base or main goes on to the next step while that one is still empty.
        /// </summary>
        private static Button OwnTile(UiCtx c, VisualElement pic, string name, Func<bool> on, Action pick, Func<string> blocked, Func<string> tip, Func<string> why)
        {
            Button b = Ui.Btn(null, () =>
            {
                pick();
                OwnShowPlate(c);
                if (on() && (_ownStep == 0 && _ownDraft.Base == null || _ownStep == 1 && _ownDraft.Main == null
                    || _ownStep == 2 && _ownDraft.Extras.Count == 0 && _ownDraft.Style == null)) _ownStep++;
            });
            b.AddToClassList("own-tile");
            if (why == null) b.AddToClassList("own-tile-short");
            pic.AddToClassList("own-tile-pic");
            pic.pickingMode = PickingMode.Ignore;
            b.Add(pic);
            Label l = new Label(name);   // no "t" class: it takes the button's colour
            l.AddToClassList("own-tile-name");
            l.pickingMode = PickingMode.Ignore;
            b.Add(Ui.Bold(l));
            if (why != null)
            {
                VisualElement foot = Ui.Row("own-tile-foot");
                foot.pickingMode = PickingMode.Ignore;
                Label reason = Ui.Text("", "own-tile-why", "t-wrap");
                reason.pickingMode = PickingMode.Ignore;
                c.Text(reason, why);
                c.Visible(reason, () => why().Length > 0);
                foot.Add(reason);
                b.Add(foot);
            }
            VisualElement tick = Ui.El("own-tick");
            tick.pickingMode = PickingMode.Ignore;
            tick.Add(Ui.Icon("check"));
            b.Add(tick);
            c.Class(b, "sel", on);
            c.Enabled(b, () => on() || blocked() == null);   // a picked one can always be taken off again
            Tooltip.Add(b, () => blocked() ?? tip());
            return b;
        }

        /// <summary>Back and Next under the Food window, only while the kitchen bench is on screen.</summary>
        private static void BuildOwnSteps(UiCtx c, VisualElement foot)
        {
            foot.AddToClassList("own-nav");
            Button back = Ui.Btn("Back", () => _ownStep = Math.Max(0, _ownStep - 1), "", "arrowleft");
            Button next = Ui.Btn("Next", () => _ownStep = Math.Min(OwnStepNames.Length - 1, _ownStep + 1), "primary");
            next.AddToClassList("own-next");
            next.Add(Ui.Icon("arrowright"));   // the arrow points where it leads, after the word
            Label where = Ui.Text("", "t-small", "t-soft", "own-nav-where");
            foot.Add(back);
            foot.Add(where);
            foot.Add(next);
            c.Visible(foot, () => c.Root.Windows.TabId == "mydishes" && c.Sim.OwnBenchBlockReason() == null);
            c.Text(where, () => _ownStep == 3 && _ownDraft != null
                ? _ownDraft.Extras.Count + " of " + Balance.OwnDish.MaxExtras + " extras picked" + (_ownDraft.Extras.Count >= Balance.OwnDish.MaxExtras ? ". Take one off to pick another." : "")
                : "Step " + (_ownStep + 1) + " of " + OwnStepNames.Length);
            c.Add(() =>
            {
                back.style.visibility = _ownStep > 0 ? Visibility.Visible : Visibility.Hidden;
                next.style.visibility = _ownStep < OwnStepNames.Length - 1 ? Visibility.Visible : Visibility.Hidden;
            });
        }

        // ------------------------------------------------------------------ the plate: result, test cook, add

        private static void BuildOwnPlate(UiCtx c, VisualElement root)
        {
            OwnSync();
            OwnDishPreview p = c.Sim.PreviewOwnDish(_ownDraft);
            c.Add(() => p = c.Sim.PreviewOwnDish(_ownDraft));
            string edit = _ownEdit;

            VisualElement hero = OwnHero(new VisualElement());
            VisualElement tasteRow = Ui.Row("own-tastes");
            string shownPlate = null;
            Action plate = () =>
            {
                string key = _ownDraft.Base + "|" + _ownDraft.Main + "|" + string.Join(",", _ownDraft.Extras.ToArray());
                if (key == shownPlate) return;
                shownPlate = key;
                hero.Clear();
                hero.Add(OwnDropPlate(_ownDraft));
                OwnTasteRow(tasteRow, _ownDraft);
            };
            plate();
            c.Add(plate);
            Tooltip.Add(hero, () => OwnPlateTip(_ownDraft));
            root.Add(hero);
            root.Add(tasteRow);

            TextField name = null;
            if (edit == null)
            {
                root.Add(Small("Name of your dish"));
                name = OwnTextField(c, _ownTyped ? _ownName : p.SuggestedName, v => { _ownName = v; _ownTyped = true; });
                name.maxLength = Balance.OwnDish.NameMax;
                // left empty: the suggestion comes back
                name.RegisterCallback<FocusOutEvent>(ev => { if (_ownName.Trim().Length == 0) _ownTyped = false; });
                TextField box = name;
                c.Add(() =>
                {
                    if (_ownTyped) return;
                    _ownName = p.SuggestedName;
                    if (box.value != _ownName) box.SetValueWithoutNotify(_ownName);
                });
                if (!_ownTyped) _ownName = p.SuggestedName;
                root.Add(name);
            }
            else root.Add(Ui.TitleText(c.Sim.FindOwnDish(edit).Name, "detail-title"));

            Label taste = Ui.BoldText("", "t", "t-wrap", "own-taste-line");
            c.Text(taste, () => p.TasteText.Length > 0 ? p.TasteText : "Pick a base and a main ingredient.");
            Tooltip.Add(taste, "Good pairs of tastes and a cooking style that suits the main raise it, clashes lower it. A secret part shows only after a test cook.");
            root.Add(taste);
            Label sentence = Ui.Text("", "t-small", "t-wrap");
            c.Text(sentence, () => p.Sentence);
            c.Visible(sentence, () => p.Sentence.Length > 0);
            root.Add(sentence);

            VisualElement boxes = Ui.Big3(c,
                ("Costs you", () => p.Cost > 0 ? Ui.Money(p.Cost) : "-"),
                ("Price", () => p.FairPrice > 0 ? Ui.Money(p.FairPrice) : "-"),
                ("You keep", () => p.FairPrice > 0 ? Ui.Money(p.FairPrice - p.Cost) : "-"));
            Tooltip.Add(boxes, "Per plate. Costs you: the cheapest listed pack of every part. Price: what guests will think is fair, and what the dish starts at.");
            root.Add(boxes);
            root.Add(Small(edit == null ? "Starts at the fair price. Change it once it is on the menu." : "Saving sets the price to the new fair price."));
            Label time = OwnValue(root, "Cooking time", "At your best cook. Slower ways of cooking and more extras take longer.");
            c.Text(time, () => p.CookSeconds > 0 ? p.CookSeconds.ToString("0.0") + " s" : "-");
            Label diet = OwnValue(root, "Diet", "Who can eat it, worked out from the ingredients.");
            c.Text(diet, () => p.DietWords.Count > 0 ? string.Join(", ", p.DietWords.ToArray()) : "-");

            VisualElement foot = OwnFoot(root);
            Button cook = ConfirmBtn(c, "Test cook (" + Ui.Money(Balance.OwnDish.TestPrice) + ")", "Pay " + Ui.Money(Balance.OwnDish.TestPrice) + "?", "warm", () => c.Sim.TestCook(_ownDraft));
            Tooltip.Add(cook, "Cook it once to see its real taste score.");
            foot.Add(Ui.Why(c, cook, () => p.Tested ? "You have test-cooked this recipe." : c.Sim.TestCookBlockReason(_ownDraft)));

            Func<string> reason = () => edit == null ? c.Sim.AddOwnDishBlockReason(_ownDraft, _ownName) : c.Sim.ChangeOwnDishBlockReason(edit, _ownDraft);
            Button act;
            if (edit == null)
                act = ConfirmBtn(c, "Add to menu (" + Ui.Money(Balance.OwnDish.AddPrice) + ")", "Pay " + Ui.Money(Balance.OwnDish.AddPrice) + "?", "primary", () =>
                {
                    OwnDish d = c.Sim.AddOwnDish(_ownDraft, _ownName);
                    if (d == null) return;
                    string cuisine = _ownDraft.Cuisine;
                    OwnFreshBench();
                    _ownDraft.Cuisine = cuisine;
                    OwnShowDish(c, d.Id);
                });
            else
                act = ConfirmBtn(c, "Save change (" + Ui.Money(Balance.OwnDish.ChangePrice) + ")", "Pay " + Ui.Money(Balance.OwnDish.ChangePrice) + "?", "primary", () =>
                {
                    if (!c.Sim.ChangeOwnDish(edit, _ownDraft)) return;
                    OwnFreshBench();
                    OwnShowDish(c, edit);
                });
            Tooltip.Add(act, edit == null ? "Put it on the menu like any other dish." : "The price goes to the new fair price.");
            foot.Add(Ui.Why(c, act, reason));
            if (edit != null) foot.Add(Ui.Btn("Cancel", () => { OwnFreshBench(); OwnShowDish(c, edit); }));
        }

        /// <summary>The plate on the card: a part that was not on it a moment ago drops in with a small bounce.</summary>
        private static VisualElement OwnDropPlate(OwnDishDraft d)
        {
            VisualElement plate = Ui.OwnPlate(d);
            List<VisualElement> added = new List<VisualElement>();
            foreach (VisualElement layer in plate.Children())
                if (layer.name != "empty" && !_ownLayers.Contains(layer.name)) added.Add(layer);
            _ownLayers.Clear();
            foreach (VisualElement layer in plate.Children()) _ownLayers.Add(layer.name);
            foreach (VisualElement layer in added)
            {
                VisualElement fresh = layer;
                fresh.AddToClassList("drop");
                fresh.schedule.Execute(() => fresh.RemoveFromClassList("drop")).ExecuteLater(30);   // one frame later, so the move is seen
            }
            return plate;
        }

        private static Label OwnValue(VisualElement parent, string key, string tip)
        {
            Label v = Ui.KeyValue(parent, key, "-", tip);
            v.style.whiteSpace = WhiteSpace.Normal;
            v.style.flexShrink = 1;
            return v;
        }
    }
}
