using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cafe.Core;
using Cafe.Unity.UI;

namespace Cafe.Unity
{
    // Step 6.14: Menu > My dishes. Your dishes on the left, the kitchen bench on the right. Every rule is the game's
    // (Simulation.OwnDish.cs): this file only shows what it says.
    public static partial class GameWindows
    {
        // what is on the bench (kept while the game runs, so leaving the tab loses nothing)
        private static int _ownGame = -1;
        private static OwnDishDraft _ownDraft;
        private static string _ownName = "";
        private static bool _ownTyped;          // the player wrote a name, so the suggestion stays out
        private static string _ownSearch = "";
        private static string _ownEdit, _ownRename, _ownRemove;   // dish id being changed, renamed or asked about
        private static string _ownRenameText = "";

        private static void OwnFreshBench()
        {
            _ownDraft = new OwnDishDraft { Cuisine = OwnDishCatalog.Cuisines[0] };
            _ownName = "";
            _ownTyped = false;
            _ownEdit = null;
        }

        /// <summary>Another game loaded: start again. A dish that is gone is no longer changed or renamed.</summary>
        private static void OwnSync()
        {
            if (_ownDraft == null || _ownGame != _ui.Runner.Generation)
            {
                _ownGame = _ui.Runner.Generation;
                _ownSearch = "";
                _ownRename = _ownRemove = null;
                OwnFreshBench();
            }
            if (_ownEdit != null && Sim.FindOwnDish(_ownEdit) == null) OwnFreshBench();
            if (_ownRename != null && Sim.FindOwnDish(_ownRename) == null) _ownRename = null;
            if (_ownRemove != null && Sim.FindOwnDish(_ownRemove) == null) _ownRemove = null;
        }

        /// <summary>Only what changes the shape: never the search text, the typed name or the picked chips (a rebuild would drop the keyboard).</summary>
        private static string SigOwnDishes()
        {
            OwnSync();
            string s = _ownGame + "|" + Sim.OwnBenchBlockReason() + "|" + Sim.OwnDishSlots + "|" + _ownEdit + "|" + _ownRename + "|" + _ownRemove;
            foreach (OwnDish d in Sim.OwnDishes) s += "|" + d.Id;
            return s;
        }

        private static void BuildOwnDishes(UiCtx c, VisualElement root)
        {
            OwnSync();
            VisualElement cols = Ui.El();
            cols.style.flexDirection = FlexDirection.Row;
            cols.style.alignItems = Align.FlexStart;
            VisualElement left = Ui.Col();
            left.style.width = 300;
            left.style.flexShrink = 0;
            left.style.marginRight = 12;
            VisualElement right = Ui.Col();
            right.style.flexGrow = 1;
            right.style.flexShrink = 1;
            right.style.flexBasis = 0;
            cols.Add(left);
            cols.Add(right);
            root.Add(cols);
            BuildOwnCards(c, left);
            BuildOwnBench(c, right);
        }

        // ------------------------------------------------------------------ your dishes

        private static void BuildOwnCards(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle("Your dishes"));
            int made = 0;
            foreach (OwnDish d in c.Sim.OwnDishes) { BuildOwnCard(c, root, d.Id); made++; }
            for (int i = made; i < c.Sim.OwnDishSlots; i++)
            {
                VisualElement free = Ui.Card("card-sunken");
                free.Add(Small("Free place. Cook something up on the bench."));
                root.Add(free);
            }
            for (int i = c.Sim.OwnDishSlots; i < c.Sim.OwnDishPlaces; i++)
            {
                VisualElement locked = Ui.Card("card-sunken");
                locked.style.opacity = 0.55f;
                locked.Add(Small("Locked place: finish Chapter " + c.Sim.OwnDishSlotChapter(i) + "."));
                root.Add(locked);
            }
        }

        private static void BuildOwnCard(UiCtx c, VisualElement root, string id)
        {
            Func<OwnDish> dish = () => c.Sim.FindOwnDish(id);
            if (dish() == null) return;
            VisualElement card = Ui.Card();

            Label name = Ui.BoldText("", "t", "t-wrap");
            c.Text(name, () => { OwnDish d = dish(); return d == null ? "" : d.Name; });
            card.Add(name);
            Label taste = Ui.Text("", "t-small", "t-wrap");
            c.Text(taste, () =>
            {
                OwnDish d = dish();
                return d == null ? "" : Catalog.CuisineName(d.Recipe.Cuisine) + " · " + OwnDishCatalog.Word(d.Score) + ", taste " + d.Score;
            });
            Tooltip.Add(taste, "Taste score out of 100. Better dishes are picked more often, rated higher and have a higher fair price.");
            card.Add(taste);
            Label stars = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(stars, () =>
            {
                OwnDish d = dish();
                if (d == null) return "";
                string s = c.Sim.OwnDishStarsText(d);
                return (s.Length == 0 ? "No guest ratings yet" : "Stars " + s) + " · " + c.Sim.OwnDishSold(d) + " sold";
            });
            Tooltip.Add(stars, "The stars guests gave after eating it, and how many plates were sold in total.");
            card.Add(stars);
            Label away = Ui.Text("", "t-small", "t-warn", "t-wrap");
            c.Text(away, () =>
            {
                OwnDish d = dish();
                if (d == null || c.Sim.OwnsItem(id)) return "";
                OwnStyleOption style = c.Sim.OwnStyleOptions(d.Recipe).Find(o => o.Id == d.Recipe.Style);
                return "Not sold here. " + ((style == null ? null : style.BlockReason) ?? Simulation.OwnRestaurantText);
            });
            c.Visible(away, () => !c.Sim.OwnsItem(id));
            card.Add(away);

            VisualElement priceRow = Ui.Row();
            priceRow.Add(Ui.Stepper(c,
                () => Ui.Money(c.Sim.State.Prices.Get(id)),
                () => c.Sim.StepPrice(id, -1),
                () => c.Sim.StepPrice(id, 1),
                () => dish() != null && c.Sim.State.Prices.Get(id) > Catalog.Item(id).MinPrice + 1e-9,
                () => dish() != null && c.Sim.State.Prices.Get(id) < Catalog.Item(id).MaxPrice - 1e-9 && c.Sim.PriceUpBlockReason(c.Sim.State.Prices.Get(id)) == null,
                "Cheaper", "Pricier"));
            Button onOff = Ui.Btn("", () => c.Sim.SetOnMenu(id, c.Sim.SwitchedOff(id)));
            onOff.AddToClassList("btn-small");
            onOff.style.marginLeft = 8;
            c.BtnText(onOff, () => c.Sim.SwitchedOff(id) ? "Off menu" : "On menu");
            c.Enabled(onOff, () => c.Sim.OnMenuBlockReason(id, c.Sim.SwitchedOff(id)) == null);
            Tooltip.Add(onOff, () => c.Sim.OnMenuBlockReason(id, c.Sim.SwitchedOff(id)) ?? (c.Sim.SwitchedOff(id) ? "Put it back on the menu." : "Take it off the menu."));
            priceRow.Add(onOff);
            Label fair = Ui.Text("", "t-small", "t-soft");
            fair.style.marginLeft = 8;
            c.Text(fair, () => dish() == null ? "" : "fair " + Ui.Money(Catalog.Item(id).DefaultPrice));
            Tooltip.Add(fair, "What guests think is a fair price. It follows the parts and the taste.");
            priceRow.Add(fair);
            card.Add(priceRow);

            if (_ownRename == id) BuildOwnRename(c, card, id);
            else if (_ownRemove == id)
            {
                card.Add(Ui.Text(c.Sim.RemoveOwnDishQuestion(id), "t-small", "t-wrap"));
                card.Add(Small("No money comes back."));
                VisualElement ask = Ui.Row();
                ask.Add(OwnSmall(ReasonBtn(c, "Remove", () => { c.Sim.RemoveOwnDish(id); _ownRemove = null; }, () => c.Sim.RemoveOwnDishBlockReason(id), "danger")));
                ask.Add(OwnSmall(Ui.Btn("Keep", () => _ownRemove = null)));
                card.Add(ask);
            }
            else
            {
                VisualElement acts = Ui.Row();
                if (_ownEdit == id) acts.Add(Ui.Text("On the bench now", "t-small", "t-warn"));
                else acts.Add(OwnSmall(ReasonBtn(c, "Change", () =>
                {
                    OwnDish d = dish();
                    if (d == null) return;
                    _ownEdit = id;
                    _ownDraft = d.Recipe.Copy();
                    _ownTyped = false;
                }, () => c.Sim.OwnBenchBlockReason(), "", "New recipe for this dish (" + Ui.Money(Balance.OwnDish.ChangePrice) + " after a test cook). Name, sales and reviews stay.")));
                acts.Add(OwnSmall(ReasonBtn(c, "Rename", () =>
                {
                    OwnDish d = dish();
                    if (d == null) return;
                    _ownRename = id;
                    _ownRenameText = d.Name;
                }, () => { OwnDish d = dish(); return d == null ? Simulation.OwnGoneText : c.Sim.RenameOwnDishBlockReason(id, d.Name); }, "", "Renaming is free.")));
                acts.Add(OwnSmall(ReasonBtn(c, "Remove", () => _ownRemove = id, () => c.Sim.RemoveOwnDishBlockReason(id), "", "Free this place.")));
                card.Add(acts);
            }
            root.Add(card);
        }

        private static Button OwnSmall(Button b)
        {
            b.AddToClassList("btn-small");
            b.style.marginRight = 6;
            b.style.marginTop = 4;
            return b;
        }

        private static void BuildOwnRename(UiCtx c, VisualElement card, string id)
        {
            Action save = () => { if (c.Sim.RenameOwnDish(id, _ownRenameText)) _ownRename = null; UiRoot.MarkDirty(); };
            TextField field = OwnTextField(c, _ownRenameText, v => _ownRenameText = v, save);
            field.maxLength = Balance.OwnDish.NameMax;
            card.Add(field);
            Label why = Ui.Text("", "t-small", "t-bad", "t-wrap");
            c.Text(why, () => c.Sim.RenameOwnDishBlockReason(id, _ownRenameText) ?? "");
            card.Add(why);
            VisualElement row = Ui.Row();
            row.Add(OwnSmall(ReasonBtn(c, "Save name", save, () => c.Sim.RenameOwnDishBlockReason(id, _ownRenameText), "primary")));
            row.Add(OwnSmall(Ui.Btn("Cancel", () => _ownRename = null)));
            card.Add(row);
            field.schedule.Execute(() => field.Focus());
        }

        /// <summary>A white text box. Enter or Esc leaves it, so the game gets its keys back.</summary>
        private static TextField OwnTextField(UiCtx c, string value, Action<string> changed, Action onEnter = null)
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

        /// <summary>The chips and the result, read once per refresh.</summary>
        private sealed class OwnBench
        {
            public List<OwnPartOption> Bases, Mains, Extras;
            public List<OwnStyleOption> Styles;
            public OwnDishPreview Preview;
        }

        private static void BuildOwnBench(UiCtx c, VisualElement root)
        {
            root.Add(Ui.SectionTitle(_ownEdit == null ? "Kitchen bench" : "Kitchen bench: changing " + c.Sim.FindOwnDish(_ownEdit).Name));
            string blocked = c.Sim.OwnBenchBlockReason();
            if (blocked != null)
            {
                VisualElement warn = Ui.Card("card-warn");
                warn.Add(Ui.Text(blocked, "t-wrap"));
                root.Add(warn);
                return;
            }

            OwnBench bench = new OwnBench();
            Action read = () =>
            {
                bench.Bases = c.Sim.OwnBaseOptions();
                bench.Mains = c.Sim.OwnMainOptions();
                bench.Extras = c.Sim.OwnExtraOptions();
                bench.Styles = c.Sim.OwnStyleOptions(_ownDraft);
                bench.Preview = c.Sim.PreviewOwnDish(_ownDraft);
            };
            read();
            c.Add(read);   // first, so every binding below sees fresh numbers

            string[] cuisines = c.Sim.OwnDishCuisines;
            string[] cuisineNames = new string[cuisines.Length];
            for (int i = 0; i < cuisines.Length; i++) cuisineNames[i] = Catalog.CuisineName(cuisines[i]);
            VisualElement seg = Ui.Segmented(c, cuisineNames, i => _ownDraft.Cuisine == cuisines[i], i => _ownDraft.Cuisine = cuisines[i], true);
            Tooltip.Add(seg, "The cuisine decides which guests want the dish and what it counts for in \"Known as\".");
            root.Add(seg);

            // base
            VisualElement bases = OwnChipRow(root, "1. Base");
            for (int i = 0; i < bench.Bases.Count; i++)
            {
                int at = i;
                string id = bench.Bases[i].Id;
                bases.Add(OwnPartChip(c, () => bench.Bases[at], () => _ownDraft.Base == id, () => _ownDraft.Base = id, () => bench.Bases[at].BlockReason));
            }

            // main
            VisualElement mains = OwnChipRow(root, "2. Main ingredient");
            for (int i = 0; i < bench.Mains.Count; i++)
            {
                int at = i;
                string id = bench.Mains[i].Id;
                mains.Add(OwnPartChip(c, () => bench.Mains[at], () => _ownDraft.Main == id, () => _ownDraft.Main = id, () => bench.Mains[at].BlockReason));
            }

            // extras, with a search box and their own scroll so Cooking and the buttons stay close
            VisualElement head = Ui.Row();
            head.style.marginTop = 8;
            Label count = Ui.BoldText("", "t-small");
            count.style.flexGrow = 1;
            c.Text(count, () => "3. Extras (" + _ownDraft.Extras.Count + " of " + Balance.OwnDish.MaxExtras + ")");
            head.Add(count);
            head.Add(Ui.Icon("search", "icon-soft"));
            TextField search = OwnTextField(c, _ownSearch, v => _ownSearch = v);
            search.style.width = 160;
            Tooltip.Add(search, "Search the extras by name or taste word.");
            head.Add(search);
            root.Add(head);
            ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.maxHeight = 170;
            VisualElement extras = OwnWrap();
            scroll.Add(extras);
            root.Add(scroll);
            for (int i = 0; i < bench.Extras.Count; i++)
            {
                int at = i;
                string id = bench.Extras[i].Id;
                Button chip = OwnPartChip(c, () => bench.Extras[at], () => _ownDraft.Extras.Contains(id),
                    () => { if (!_ownDraft.Extras.Remove(id)) _ownDraft.Extras.Add(id); },
                    () => bench.Extras[at].BlockReason
                        ?? (!_ownDraft.Extras.Contains(id) && _ownDraft.Extras.Count >= Balance.OwnDish.MaxExtras ? Simulation.OwnExtrasText : null));
                // picked extras stay in sight whatever you search for
                c.Visible(chip, () => _ownDraft.Extras.Contains(id) || OwnMatches(bench.Extras[at], _ownSearch));
                extras.Add(chip);
            }

            // cooking
            VisualElement styles = OwnChipRow(root, "4. Cooking");
            for (int i = 0; i < bench.Styles.Count; i++)
            {
                int at = i;
                string id = bench.Styles[i].Id;
                styles.Add(OwnChip(c, () => bench.Styles[at].Name, null, () => _ownDraft.Style == id, () => _ownDraft.Style = id,
                    () => bench.Styles[at].BlockReason, () => "A way of cooking. It uses that machine in your kitchen."));
            }
            Label hint = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(hint, () => c.Sim.OwnDishMachineHint ?? "");
            c.Visible(hint, () => c.Sim.OwnDishMachineHint != null);
            root.Add(hint);

            BuildOwnResult(c, root, bench);
        }

        private static bool OwnMatches(OwnPartOption o, string search)
        {
            string q = (search ?? "").Trim().ToLowerInvariant();
            return q.Length == 0 || (o.Name + " " + string.Join(" ", o.TagWords.ToArray())).ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) >= 0;
        }

        private static VisualElement OwnWrap()
        {
            VisualElement w = Ui.El();
            w.style.flexDirection = FlexDirection.Row;
            w.style.flexWrap = Wrap.Wrap;
            return w;
        }

        private static VisualElement OwnChipRow(VisualElement root, string title)
        {
            Label l = Ui.BoldText(title, "t-small");
            l.style.marginTop = 8;
            root.Add(l);
            VisualElement w = OwnWrap();
            root.Add(w);
            return w;
        }

        private static Button OwnPartChip(UiCtx c, Func<OwnPartOption> part, Func<bool> on, Action pick, Func<string> blocked)
        {
            return OwnChip(c, () => part().Name, () => Ui.Money(part().Price) + " " + string.Join(", ", part().TagWords.ToArray()), on, pick, blocked,
                () => Ui.Money(part().Price) + " a portion (the cheapest listed pack). "
                    + (part().TagWords.Count == 0 ? "No taste of its own." : "Tastes " + string.Join(", ", part().TagWords.ToArray()) + "."));
        }

        /// <summary>One chip: the name, a small second line, lit when picked, greyed with the reason when it cannot be picked.</summary>
        private static Button OwnChip(UiCtx c, Func<string> name, Func<string> small, Func<bool> on, Action pick, Func<string> blocked, Func<string> tip)
        {
            Button b = Ui.Btn(null, pick);
            b.AddToClassList("btn-small");
            b.style.flexDirection = FlexDirection.Column;
            b.style.marginRight = 4;
            b.style.marginBottom = 4;
            b.style.paddingTop = 2;
            b.style.paddingBottom = 2;
            Label l = new Label(name());   // no "t" class: it takes the button's colour
            l.pickingMode = PickingMode.Ignore;
            b.Add(l);
            if (small != null)
            {
                Label s = new Label(small());
                s.pickingMode = PickingMode.Ignore;
                s.style.fontSize = 11;
                c.Text(s, small);
                b.Add(s);
            }
            c.Class(b, "btn-on", on);
            c.Enabled(b, () => on() || blocked() == null);   // a picked one can always be taken off again
            Tooltip.Add(b, () => blocked() ?? tip());
            return b;
        }

        // ------------------------------------------------------------------ result, test cook, add

        private static void BuildOwnResult(UiCtx c, VisualElement root, OwnBench bench)
        {
            VisualElement card = Ui.Card("card-sunken");
            card.style.marginTop = 8;

            Label taste = Ui.BoldText("", "t", "t-wrap");
            c.Text(taste, () => bench.Preview.TasteText.Length > 0 ? bench.Preview.TasteText : "Pick a base and a main ingredient.");
            Tooltip.Add(taste, "Good pairs of tastes and a cooking style that suits the main raise it, clashes lower it. A secret part shows only after a test cook.");
            card.Add(taste);
            Label sentence = Ui.Text("", "t-small", "t-wrap");
            c.Text(sentence, () => bench.Preview.Sentence);
            c.Visible(sentence, () => bench.Preview.Sentence.Length > 0);
            card.Add(sentence);

            Label cost = OwnValue(card, "Cost of a plate", "The cheapest listed pack price of every part. Today's market may be dearer.");
            c.Text(cost, () => bench.Preview.Cost > 0 ? Ui.Money(bench.Preview.Cost) : "-");
            Label fair = OwnValue(card, "Fair price", "What guests will think is fair. It follows the parts and the taste, and is the price the dish starts at.");
            c.Text(fair, () => bench.Preview.FairPrice > 0 ? Ui.Money(bench.Preview.FairPrice) : "-");
            Label time = OwnValue(card, "Cooking time", "At your best cook. Slower ways of cooking and more extras take longer.");
            c.Text(time, () => bench.Preview.CookSeconds > 0 ? bench.Preview.CookSeconds.ToString("0.0") + " s" : "-");
            Label diet = OwnValue(card, "Diet", "Who can eat it, worked out from the ingredients.");
            c.Text(diet, () => bench.Preview.DietWords.Count > 0 ? string.Join(", ", bench.Preview.DietWords.ToArray()) : "-");

            VisualElement test = Ui.Row();
            test.style.marginTop = 6;
            Button cook = ReasonBtn(c, "Test cook (" + Ui.Money(Balance.OwnDish.TestPrice) + ")", () => c.Sim.TestCook(_ownDraft),
                () => bench.Preview.Tested ? "You have test-cooked this recipe." : c.Sim.TestCookBlockReason(_ownDraft), "warm",
                "Cook it once to see its real taste score.");
            test.Add(cook);
            card.Add(test);

            TextField name = null;
            if (_ownEdit == null)
            {
                card.Add(Small("Name"));
                name = OwnTextField(c, _ownTyped ? _ownName : bench.Preview.SuggestedName, v => { _ownName = v; _ownTyped = true; });
                name.maxLength = Balance.OwnDish.NameMax;
                // left empty: the suggestion comes back
                name.RegisterCallback<FocusOutEvent>(ev => { if (_ownName.Trim().Length == 0) _ownTyped = false; });
                TextField box = name;
                c.Add(() =>
                {
                    if (_ownTyped) return;
                    _ownName = bench.Preview.SuggestedName;
                    if (box.value != _ownName) box.SetValueWithoutNotify(_ownName);
                });
                if (!_ownTyped) _ownName = bench.Preview.SuggestedName;
                card.Add(name);
            }

            string edit = _ownEdit;
            Func<string> reason = () => edit == null ? c.Sim.AddOwnDishBlockReason(_ownDraft, _ownName) : c.Sim.ChangeOwnDishBlockReason(edit, _ownDraft);
            VisualElement act = Ui.Row();
            act.style.marginTop = 6;
            if (edit == null)
                act.Add(ReasonBtn(c, "Add to menu (" + Ui.Money(Balance.OwnDish.AddPrice) + ")", () =>
                {
                    if (c.Sim.AddOwnDish(_ownDraft, _ownName) == null) return;
                    string cuisine = _ownDraft.Cuisine;
                    OwnFreshBench();
                    _ownDraft.Cuisine = cuisine;
                    if (name != null) name.SetValueWithoutNotify("");
                }, reason, "primary", "Put it on the menu like any other dish."));
            else
            {
                act.Add(ReasonBtn(c, "Save change (" + Ui.Money(Balance.OwnDish.ChangePrice) + ")", () =>
                {
                    if (c.Sim.ChangeOwnDish(edit, _ownDraft)) OwnFreshBench();
                }, reason, "primary", "The price goes to the new fair price."));
                Button cancel = Ui.Btn("Cancel", OwnFreshBench);
                cancel.style.marginLeft = 8;
                act.Add(cancel);
            }
            card.Add(act);
            Label why = Ui.Text("", "t-small", "t-soft", "t-wrap");
            c.Text(why, () => reason() ?? "");
            card.Add(why);
            root.Add(card);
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
